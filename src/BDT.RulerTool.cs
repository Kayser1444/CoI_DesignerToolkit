// CoI Designer Toolkit
// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
//
// Unofficial mod for Captain of Industry. Captain of Industry, MaFi Games, and
// related trademarks, code, and assets belong to MaFi Games. This repository is
// intended to contain only original mod code/configuration; if MaFi Games material
// is included by mistake, I intend to correct it promptly upon discovery or notice.
using System;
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

/// <summary>One local, editable guide. Changing tools parks it without claiming any building input.</summary>
internal sealed class RulerTool : IToolbarItemController, IDisposable
{
    private readonly DependencyResolver m_resolver;
    private readonly UiContext m_context;
    private readonly TerrainCursor m_terrain;
    private readonly Cursoor m_cursor;
    private readonly FrostedPanel m_panel;
    private readonly Label m_values, m_hint;
    private RulerGuide? m_guide;
    private RulerSpan? m_span;
    private RulerSpan.Grip? m_grip;
    private Tile2i m_down;
    private Tile2i? m_lastTile;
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
        resolver.Resolve<ToolbarHud>().AddToolButton(L.HotkeyRulerLabel.AsFormatted, this,
            "Assets/Unity/UserInterface/General/Width.svg", 1083f,
            CustomKeybindsInjector.GetHandle(nameof(HotkeysRegistry.Ruler)));
    }

    public void Activate()
    {
        m_guide ??= new RulerGuide(m_resolver);
        m_active = true;
        m_cursor.Show();
        m_terrain.Activate();
        ShowMeasurement(m_span);
        m_panel.Show();
        HotkeysRegistry.PlayClickSound();
    }

    public void Deactivate()
    {
        if (m_grip.HasValue) CancelDrag();
        m_active = false;
        Hover(null);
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
        return UpdatePointer(hit, keys.IsPrimaryActionDown, keys.IsPrimaryActionOn, keys.IsPrimaryActionUp,
            !overUi && keys.IsSecondaryActionUp, Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
    }

    private bool UpdatePointer(Tile2i? hit, bool down, bool held, bool up, bool clear, bool shift)
    {
        if (clear)
        {
            if (m_grip.HasValue) CancelDrag();
            else if (m_span.HasValue)
            {
                m_span = null;
                ShowMeasurement(null);
                m_lastTile = null;
            }
            else m_context.InputMgr.DeactivateController(this);
            return true;
        }

        if (!m_grip.HasValue)
        {
            Hover(hit);
            if (!down || !hit.HasValue) return false;
            m_down = hit.Value;
            m_grip = m_span?.Pick(m_down, shift) ?? RulerSpan.Grip.Draw;
            Hover(null);
        }

        if ((up && !hit.HasValue) || (!up && !held && !down))
        {
            CancelDrag();
            return true;
        }
        if (hit.HasValue && (hit != m_lastTile || up))
        {
            var terrain = m_terrain.TerrainManager;
            var next = m_span.GetValueOrDefault().Drag(m_grip.Value, m_down, hit.Value, terrain.MinOnLimits, terrain.MaxOnLimitsIncl);
            if (m_lastTile != hit) ShowMeasurement(next);
            m_lastTile = hit;
            if (up)
            {
                m_span = next;
                m_grip = null;
                m_lastTile = null;
            }
        }
        return true;
    }

    private void Hover(Tile2i? tile)
    {
        if (m_lastTile == tile) return;
        m_guide?.Hover(tile);
        m_lastTile = tile;
    }

    private void CancelDrag()
    {
        m_grip = null;
        m_lastTile = null;
        ShowMeasurement(m_span);
    }

    private void ShowMeasurement(RulerSpan? span)
    {
        if (span is not RulerSpan ruler)
        {
            m_guide!.Clear();
            m_values.Value(L.HotkeyRulerLabel.AsFormatted);
            m_hint.Value(L.RulerDraw.AsFormatted);
            return;
        }

        m_guide!.Draw(ruler);
        var length = ruler.Length.ToString("0.00", LocalizationManager.CurrentCultureInfo);
        var size = L.RulerFootprint.Format((ruler.X + 1).ToString(), (ruler.Y + 1).ToString());
        m_values.Value(new LocStrFormatted($"X {ruler.X}    Y {ruler.Y}    •    {L.RulerDistance.Format(length).Value}    •    {size.Value}"));
        m_hint.Value(L.RulerEdit.AsFormatted);
    }

    public void Dispose()
    {
        if (m_active) m_context.InputMgr.DeactivateController(this);
        m_context.InputMgr.RemoveGlobalShortcut(this);
        m_panel.RemoveFromHierarchy();
        m_guide?.Dispose();
    }
}
