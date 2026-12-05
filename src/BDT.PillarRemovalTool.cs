using System;
using System.Collections.Generic;
using CoI.AutoHelpers.InputControl;
using Mafi;
using Mafi.Collections;
using Mafi.Collections.ImmutableCollections;
using Mafi.Collections.ReadonlyCollections;
using Mafi.Core;
using Mafi.Core.Entities;
using Mafi.Core.Factory.Transports;
using Mafi.Core.Simulation;
using Mafi.Core.Terrain;
using Mafi.Unity;
using Mafi.Unity.Audio;
using Mafi.Unity.Entities;
using Mafi.Unity.Factory.Transports;
using Mafi.Unity.InputControl;
using Mafi.Unity.InputControl.AreaTool;
using Mafi.Unity.InputControl.Factory;
using Mafi.Unity.Terrain;
using Mafi.Unity.Ui;
using Mafi.Unity.Ui.Controllers.Tools;
using Mafi.Unity.Ui.Hud;
using Mafi.Unity.UiStatic;
using Mafi.Unity.UiStatic.Cursors;
using UnityEngine;
using UnityEngine.EventSystems;
using EntityId = Mafi.Core.EntityId;

namespace CoIDesignerToolkit;

internal sealed class PillarRemovalTool : BaseEntityCursorInputController<TransportPillar>, IDisposable
{
    private static readonly ColorRgba s_red = new(230, 80, 80);
    private readonly PillarCleanup m_cleanup;
    private readonly ISimLoopEvents m_simLoopEvents;
    private readonly CursorPickingManager m_pointPicker;
    private readonly TransportPillarsRenderer m_renderer;
    private readonly EntityHighlighter m_pointHighlighter;
    private readonly bool m_forcePointRemoval;
    private readonly object m_pendingLock = new();
    private readonly List<EntityId[]> m_pending = new();
    private TransportPillar? m_highlighted;
    private bool m_collidersEnabled;

    public PillarRemovalTool(PillarCleanup cleanup, bool forcePointRemoval, ToolbarHud toolbar, UiContext context,
        CursorPickingManager picker, CursorManager cursorManager, AreaSelectionToolFactory areaSelectionToolFactory,
        IEntitiesManager entities, NewInstanceOf<EntityHighlighter> highlighter,
        NewInstanceOf<TerrainAreaOutlineRenderer> terrainOutlineRenderer, TransportPillarsRenderer renderer,
        ISimLoopEvents simLoopEvents)
        : base(toolbar, context, picker, cursorManager, areaSelectionToolFactory, terrainOutlineRenderer, entities,
            highlighter, Option<NewInstanceOf<TransportTrajectoryHighlighter>>.None, null,
            CursorsStyles.SelectArea, UiSound.Demolish, Option<FilterToolbox>.None)
    {
        m_cleanup = cleanup;
        m_forcePointRemoval = forcePointRemoval;
        m_simLoopEvents = simLoopEvents;
        m_pointPicker = picker;
        m_renderer = renderer;
        m_pointHighlighter = highlighter.Instance;
        InitHighlightColors(s_red, s_red);
        SetEdgeSizeLimit(new RelTile1i(512));

        var name = forcePointRemoval ? BdtLocalization.ForceRemovePillar : BdtLocalization.RemoveRedundantPillars;
        string hotkey = forcePointRemoval ? nameof(HotkeysRegistry.ForceRemovePillar) : nameof(HotkeysRegistry.RemoveRedundantPillars);
        string icon = forcePointRemoval ? "Assets/Unity/UserInterface/Toolbox/TrackAddRemovePillars.svg"
            : "Assets/Unity/UserInterface/Toolbox/SelectArea.svg";
        toolbar.AddToolButton(name.AsFormatted, this, icon,
            forcePointRemoval ? 1082f : 1081f, CustomKeybindsInjector.GetHandle(hotkey));
        m_simLoopEvents.UpdateAfterCmdProc.AddNonSaveable(this, ApplyPending);
    }

    public override void Activate()
    {
        base.Activate();
        if (m_forcePointRemoval && DesignerToolkitSettings.IsSandbox)
        {
            m_renderer.SetPillarCollidersEnabled(true);
            m_collidersEnabled = true;
        }
    }

    public override void Deactivate()
    {
        m_highlighted = null;
        if (m_collidersEnabled)
        {
            m_renderer.SetPillarCollidersEnabled(false);
            m_collidersEnabled = false;
        }
        base.Deactivate();
    }

    public override bool InputUpdate()
    {
        if (!m_forcePointRemoval)
            return base.InputUpdate();

        if (!DesignerToolkitSettings.IsSandbox)
        {
            Context.UiRoot.ToastNotifProvider.ShowFailure(BdtLocalization.ForceRemovePillarRequiresSandbox.AsFormatted);
            Context.InputMgr.DeactivateController(this);
            return true;
        }
        if (ShortcutsManager.IsSecondaryActionUp || Input.GetKeyDown(KeyCode.Escape))
        {
            Context.InputMgr.DeactivateController(this);
            return true;
        }

        var hovered = EventSystem.current.IsPointerOverGameObject() ? null : m_pointPicker.PickEntity<TransportPillar>().ValueOrNull;
        if (hovered is { IsDestroyed: true })
            hovered = null;
        if (hovered != m_highlighted)
        {
            if (m_highlighted != null)
                m_pointHighlighter.RemoveHighlight(m_highlighted);
            m_highlighted = hovered;
            if (hovered != null)
                m_pointHighlighter.Highlight(hovered, s_red);
        }
        if (hovered == null || !ShortcutsManager.IsPrimaryActionUp)
            return false;

        lock (m_pendingLock)
            m_pending.Add(new[] { hovered.Id });
        Context.UiSounds.Play(UiSound.Demolish);
        return true;
    }

    public override bool Matches(TransportPillar entity, bool isAreaSelection, bool isLeftClick) =>
        !m_forcePointRemoval && isAreaSelection && isLeftClick && m_cleanup.IsRedundant(entity);

    public override bool OnFirstActivated(TransportPillar hoveredEntity, Lyst<TransportPillar> selectedEntities,
        Lyst<SubTransport> selectedPartialTransports) => false;

    public override void OnEntitiesSelected(IIndexable<TransportPillar> selectedEntities,
        IIndexable<SubTransport> selectedPartialTransports, ImmutableArray<TileSurfaceCopyPasteData> selectedSurfaces,
        ImmutableArray<TileSurfaceCopyPasteData> selectedDecals, bool isAreaSelection, bool isLeftMouse,
        RectangleTerrainArea2i? area)
    {
        if (!isLeftMouse || !isAreaSelection || selectedEntities.Count == 0)
            return;

        var ids = new EntityId[selectedEntities.Count];
        for (int i = 0; i < ids.Length; i++)
            ids[i] = selectedEntities[i].Id;
        lock (m_pendingLock)
            m_pending.Add(ids);
        Context.UiSounds.Play(UiSound.Demolish);
    }

    private void ApplyPending()
    {
        List<EntityId[]> work;
        lock (m_pendingLock)
        {
            if (m_pending.Count == 0)
                return;
            work = new List<EntityId[]>(m_pending);
            m_pending.Clear();
        }

        foreach (EntityId[] ids in work)
            m_cleanup.Remove(ids, m_forcePointRemoval);
    }

    public void Dispose()
    {
        Context.InputMgr.RemoveGlobalShortcut(this);
        Context.InputMgr.DeactivateController(this);
        m_simLoopEvents.UpdateAfterCmdProc.RemoveNonSaveable(this, ApplyPending);
    }
}
