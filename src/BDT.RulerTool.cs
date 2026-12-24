// CoI Designer Toolkit
// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
//
// Unofficial mod for Captain of Industry. Captain of Industry, MaFi Games, and
// related trademarks, code, and assets belong to MaFi Games. This repository is
// intended to contain only original mod code/configuration; if MaFi Games material
// is included by mistake, I intend to correct it promptly upon discovery or notice.
using System;
using System.Collections.Generic;
using Mafi.Core.Terrain;
using Mafi.Unity;
using Mafi.Unity.Terrain;
using CoI.AutoHelpers.InputControl;
using Mafi;
using Mafi.Core;
using Mafi.Localization;
using Mafi.Unity.InputControl;
using Mafi.Unity.Ui;
using Mafi.Unity.Ui.Hud;
using Mafi.Unity.UiStatic;
using Mafi.Unity.UiStatic.Cursors;
using Mafi.Unity.UiStatic.Toolbar;
using Mafi.Unity.UiToolkit;
using Mafi.Unity.UiToolkit.Component;
using Mafi.Unity.UiToolkit.Library;
using UnityEngine;
using UnityEngine.EventSystems;
using L = CoIDesignerToolkit.BdtLocalization;

namespace CoIDesignerToolkit;

/// <summary>Changing tools parks the guides without claiming any building input.</summary>
internal sealed partial class RulerTool : IToolbarItemController, IDisposable
{
    private readonly DependencyResolver m_resolver;
    private readonly UiContext m_context;
    private readonly TerrainCursor m_terrain;
    private readonly Cursoor m_cursor;
    private readonly FrostedPanel m_panel;
    private readonly Label m_values, m_hint;
    private readonly List<RulerGuide> m_guides = new();
    private TerrainAreaOutlineRenderer? m_hover;
    private RulerLabels? m_labels;
    private RulerGuide? m_selected, m_lastEdited;
    private RulerSpan.Grip? m_grip;
    private Tile2i m_down;
    private Tile2i? m_lastTile;
    private readonly Button m_button;
    private bool m_secondaryHandled;
    private bool m_active;

    public ControllerConfig Config => ControllerConfig.Tool;
    public bool IsVisible => true;
    public bool DeactivateShortcutsIfNotVisible => false;
    public event Action<IToolbarItemController> VisibilityChanged { add { } remove { } }

    internal RulerTool(DependencyResolver resolver)
    {
        m_resolver = resolver;
        m_context = resolver.Resolve<UiContext>();
        m_terrain = resolver.Resolve<TerrainCursor>();
        m_cursor = resolver.Resolve<CursorManager>().RegisterCursor(CursorsStyles.SelectArea);
        m_values = new Label().FontBold().TextCenterMiddle();
        m_hint = new Label().TextCenterMiddle();
        m_panel = new FrostedPanel(m_context.UiRoot)
            .Class(Cls.brightText)
            .Tint(Theme.BackgroundPanelLike.SetA(205))
            .BodyAdd(body => body.Padding(5.pt()).Gap(2.pt()), m_values, m_hint)
            .Hide();
        m_panel.IgnoreInputPicking(isIgnored: true, recursive: true);
        resolver.Resolve<HudController>().AddPriceDisplay(m_panel);
        m_button = resolver.Resolve<ToolbarHud>().AddToolButton(L.HotkeyRulerLabel.AsFormatted, this,
            "Assets/Unity/UserInterface/General/Width.svg", 1083f,
            CustomKeybindsInjector.GetHandle(nameof(HotkeysRegistry.Ruler)));
    }

    public void Activate()
    {
        if (m_hover == null)
        {
            m_hover = m_resolver.Resolve<NewInstanceOf<TerrainAreaOutlineRenderer>>().Instance;
            m_labels = new GameObject("BDT.RulerLabels").AddComponent<RulerLabels>();
            m_labels.WorldCamera = m_resolver.Resolve<Mafi.Unity.Camera.CameraController>().Camera;
            m_labels.Root = m_context.UiRoot;
            m_labels.Tool = this;
            m_hover.SnapToOceanLevel();
            m_hover.SetWidth(.15f);
        }
        m_active = true;
        m_cursor.Show();
        m_terrain.Activate();
        ShowMeasurement(m_lastEdited?.Span);
        m_panel.Show();
        HotkeysRegistry.PlayClickSound();
    }

    public void Deactivate()
    {
        if (m_grip.HasValue) CancelDrag();
        m_active = false;
        m_secondaryHandled = false;
        ResetPointer();
        m_cursor.Hide();
        m_terrain.Deactivate();
        m_panel.Hide();
    }

    public bool InputUpdate()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) return false;
        var keys = m_context.ShortcutsManager;
        bool overUi = EventSystem.current.IsPointerOverGameObject();
        Tile2i? hit = !overUi && m_terrain.TryComputeCurrentPosition(out var position)
            ? m_terrain.TerrainManager.ClampToTerrainLimits(position.Xy.Tile2i) : null;
        bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        if (HandleClearShortcut(keys.IsSecondaryActionDown, keys.IsSecondaryActionUp, shift,
            !overUi || (shift && keys.IsSecondaryActionDown && OverRulerButton()))) return true;
        return UpdatePointer(hit, keys.IsPrimaryActionDown, keys.IsPrimaryActionOn, keys.IsPrimaryActionUp,
            !overUi && keys.IsSecondaryActionUp, shift);
    }

    private bool OverRulerButton()
    {
        var button = m_button.RootElement;
        var panel = button.panel;
        if (panel == null) return false;
        var mouse = Input.mousePosition;
        var point = UnityEngine.UIElements.RuntimePanelUtils.ScreenToPanel(panel,
            new Vector2(mouse.x, Screen.height - mouse.y));
        var target = panel.Pick(point);
        return target == button || (target != null && button.Contains(target));
    }

    private bool HandleClearShortcut(bool down, bool up, bool shift, bool allowed)
    {
        // Shift can be released before the mouse. Consume the matching release so
        // it cannot also exit the tool or remove a guide after cancelling a drag.
        if (down)
        {
            m_secondaryHandled = shift && allowed && (m_guides.Count > 0 || m_grip.HasValue);
            if (m_secondaryHandled)
            {
                m_secondaryHandled = !up;
                return UpdatePointer(null, false, false, false, true, true);
            }
        }
        if (!up || !m_secondaryHandled) return false;
        m_secondaryHandled = false;
        return true;
    }

    private bool UpdatePointer(Tile2i? hit, bool down, bool held, bool up, bool clear, bool shift)
    {
        if (clear)
        {
            if (m_grip.HasValue) CancelDrag();
            else if (shift && m_guides.Count > 0)
            {
                ResetPointer();
                foreach (var guide in m_guides) guide.Dispose();
                m_guides.Clear();
                m_lastEdited = null;
                ShowMeasurement(null);
            }
            else if (hit.HasValue && FindGuide(hit.Value) is RulerGuide target)
            {
                ResetPointer();
                m_guides.Remove(target);
                target.Dispose();
                if (target == m_lastEdited)
                    m_lastEdited = m_guides.Count == 0 ? null : m_guides[m_guides.Count - 1];
                ShowMeasurement(m_lastEdited?.Span);
            }
            else m_context.InputMgr.DeactivateController(this);
            return true;
        }

        if (!m_grip.HasValue)
        {
            Hover(hit);
            if (!down || !hit.HasValue) return false;
            m_down = hit.Value;
            m_grip = m_selected?.Span.Pick(m_down, shift) ?? RulerSpan.Grip.Draw;
            m_selected ??= new RulerGuide(m_resolver);
            m_hover!.Hide();
            m_lastTile = null;
        }

        if ((up && !hit.HasValue) || (!up && !held && !down))
        {
            CancelDrag();
            return true;
        }
        if (hit.HasValue && (hit != m_lastTile || up))
        {
            var terrain = m_terrain.TerrainManager;
            var next = m_selected!.Span.Drag(m_grip.Value, m_down, hit.Value, terrain.MinOnLimits, terrain.MaxOnLimitsIncl);
            if (m_lastTile != hit)
            {
                m_selected.Draw(next, true);
                ShowMeasurement(next);
            }
            m_lastTile = hit;
            if (up)
            {
                if (m_grip == RulerSpan.Grip.Draw) m_guides.Add(m_selected);
                m_selected.Span = next;
                m_lastEdited = m_selected;
                m_grip = null;
                m_lastTile = null;
            }
        }
        return true;
    }

    private RulerGuide? FindGuide(Tile2i tile)
    {
        // Newest wins ties. A handle takes precedence over any crossing line.
        RulerGuide? nearest = null;
        double best = double.PositiveInfinity;
        for (int i = m_guides.Count - 1; i >= 0; --i)
        {
            double distance = m_guides[i].Span.PickDistance(tile);
            if (distance < 0) return m_guides[i];
            if (distance >= best) continue;
            best = distance;
            nearest = m_guides[i];
        }
        return nearest;
    }

    private void Hover(Tile2i? tile)
    {
        if (m_lastTile == tile && (tile.HasValue || m_selected == null)) return;
        var guide = tile.HasValue ? FindGuide(tile.Value) : null;
        if (guide != m_selected)
        {
            ResetPointer();
            m_selected = guide;
            guide?.Draw(guide.Span, true);
            ShowMeasurement((guide ?? m_lastEdited)?.Span);
        }
        if (tile.HasValue)
            m_hover!.SetArea(new RectangleTerrainArea2i(tile.Value, RelTile2i.One), new Color(.28f, .82f, .98f, .83f));
        else m_hover!.Hide();
        m_lastTile = tile;
    }

    private void ResetPointer()
    {
        m_hover?.Hide();
        m_selected?.Draw(m_selected.Span);
        m_selected = null;
        m_lastTile = null;
    }

    private void CancelDrag()
    {
        if (m_grip == RulerSpan.Grip.Draw)
        {
            m_selected!.Dispose();
            m_selected = null;
        }
        m_grip = null;
        ResetPointer();
        ShowMeasurement(m_lastEdited?.Span);
    }

    private void ShowMeasurement(RulerSpan? span)
    {
        if (span is not RulerSpan ruler)
        {
            m_values.Value(L.HotkeyRulerLabel.AsFormatted);
            m_hint.Value(L.RulerDraw.AsFormatted);
            return;
        }

        var length = ruler.Length.ToString("0.00", LocalizationManager.CurrentCultureInfo);
        var size = L.RulerFootprint.Format((ruler.X + 1).ToString(), (ruler.Y + 1).ToString());
        m_values.Value(new LocStrFormatted($"X {ruler.X}    Y {ruler.Y}    •    {L.RulerDistance.Format(length).Value}    •    {size.Value}"));
        m_hint.Value(L.RulerEdit.AsFormatted);
    }

    internal void DrawLengths(RulerLabels labels, Camera camera)
    {
        if (m_selected != null) labels.Draw(m_selected, camera, m_terrain.TerrainManager);
        foreach (var guide in m_guides)
            if (guide != m_selected) labels.Draw(guide, camera, m_terrain.TerrainManager);
    }

    public void Dispose()
    {
        if (m_active) m_context.InputMgr.DeactivateController(this);
        m_context.InputMgr.RemoveGlobalShortcut(this);
        m_panel.RemoveFromHierarchy();
        foreach (var guide in m_guides) guide.Dispose();
        m_hover?.Dispose();
        if (m_labels != null)
        {
            m_labels.ClearLabels();
            m_labels.Tool = null;
            UnityEngine.Object.Destroy(m_labels.gameObject);
        }
    }
}
