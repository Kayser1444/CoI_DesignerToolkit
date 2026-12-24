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
using System.Linq;
using CoI.AutoHelpers.InputControl;
using CoI.AutoHelpers.Logging;
using Mafi;
using Mafi.Core;
using Mafi.Core.Entities;
using Mafi.Core.Factory.Lifts;
using Mafi.Core.Factory.Sorters;
using Mafi.Core.Factory.Transports;
using Mafi.Core.Factory.Zippers;
using Mafi.Core.Ports;
using Mafi.Core.Prototypes;
using Mafi.Core.Simulation;
using Mafi.Core.Terrain;
using Mafi.Localization;
using Mafi.Unity.Entities;
using Mafi.Unity.InputControl;
using Mafi.Unity.InputControl.AreaTool;
using Mafi.Unity.Terrain;
using Mafi.Unity.Ui;
using Mafi.Unity.Ui.Hud;
using Mafi.Unity.UiStatic;
using Mafi.Unity.UiStatic.Cursors;
using Mafi.Unity.UiToolkit;
using Mafi.Unity.UiToolkit.Component;
using Mafi.Unity.UiToolkit.Library;
using UnityEngine;
using UnityEngine.EventSystems;
using EntityId = Mafi.Core.EntityId;

namespace CoIDesignerToolkit;

/// <summary>
/// Selects disconnected transports and logistics entities in a terrain area.
/// Confirmed selections are removed on the simulation thread.
/// </summary>
internal sealed partial class TransportCleanupTool : IUnityInputController, IDisposable
{
    private const int MaxCleanupPasses = 20;
    private static readonly ModLogger s_log = new ModLogger("BDT.TransportCleanup");
    private static readonly ColorRgba s_cleanupHighlight = new ColorRgba(230, 80, 80);

    private readonly IEntitiesManager m_entitiesManager;
    private readonly ISimLoopEvents m_simLoopEvents;
    private readonly UiContext m_context;
    private readonly EntityHighlighter m_highlighter;
    private readonly AreaSelectionTool m_areaSelectionTool;
    private readonly Cursoor m_cursor;
    private readonly FrostedPanel m_removalPreview;
    private readonly Row m_previewGroups;
    private readonly object m_pendingLock = new object();
    private readonly Queue<IReadOnlyList<EntityId>> m_pending = new();
    private readonly HashSet<IEntityWithPorts> m_highlighted = new();
    private readonly HashSet<IEntityWithPorts> m_matches = new();
    private Vector3 m_dragStart;

    public ControllerConfig Config => ControllerConfig.Tool;

    private bool HasDragged => (Input.mousePosition - m_dragStart).sqrMagnitude >= 4f;

    public TransportCleanupTool(
        IEntitiesManager entitiesManager,
        ISimLoopEvents simLoopEvents,
        UiContext context,
        HudController hud,
        AreaSelectionToolFactory areaSelectionToolFactory,
        CursorManager cursorManager,
        NewInstanceOf<EntityHighlighter> highlighter,
        NewInstanceOf<TerrainAreaOutlineRenderer> terrainOutlineRenderer)
    {
        m_entitiesManager = entitiesManager;
        m_simLoopEvents = simLoopEvents;
        m_context = context;
        m_highlighter = highlighter.Instance;
        m_cursor = cursorManager.RegisterCursor(CursorsStyles.SelectArea);
        m_areaSelectionTool = areaSelectionToolFactory.CreateInstance(
            terrainOutlineRenderer.Instance, UpdateSelection, FinishSelection, DeactivateSelf, DeactivateSelf);
        m_areaSelectionTool.SetLeftClickColor(s_cleanupHighlight);

        m_previewGroups = new Row(8.pt()).Wrap().JustifyItemsCenter().MaxWidth(640.px());
        m_removalPreview = new FrostedPanel(context.UiRoot)
            .Class(Cls.brightText)
            .Tint(Theme.BackgroundPanelLike.SetA(180))
            .BodyAdd(body => body.Padding(4.pt()).Gap(2.pt()),
                new Label(Tr.Demolish.AsFormatted).FontBold().TextCenterMiddle(),
                m_previewGroups)
            .Hide();
        m_removalPreview.IgnoreInputPicking(isIgnored: true, recursive: true);
        hud.AddPriceDisplay(m_removalPreview);

        m_context.InputMgr.RegisterGlobalShortcut(
            CustomKeybindsInjector.GetHandle(nameof(HotkeysRegistry.TransportCleanup)), this);
        m_simLoopEvents.UpdateAfterCmdProc.AddNonSaveable(this, OnUpdateAfterCmdProc);
    }

    public void Dispose()
    {
        m_context.InputMgr.RemoveGlobalShortcut(this);
        DeactivateSelf();
        m_removalPreview.RemoveFromHierarchy();
        m_simLoopEvents.UpdateAfterCmdProc.RemoveNonSaveable(this, OnUpdateAfterCmdProc);
    }

    public void Activate()
    {
        m_cursor.Show();
        m_areaSelectionTool.TerrainCursor.Activate();
        HotkeysRegistry.PlayClickSound();
        s_log.Info("Transport cleanup mode armed.");
    }

    public void Deactivate()
    {
        m_areaSelectionTool.Deactivate();
        m_areaSelectionTool.TerrainCursor.Deactivate();
        m_cursor.Hide();
        m_highlighter.ClearAllHighlights();
        m_removalPreview.Hide();
        m_previewGroups.Clear();
        m_highlighted.Clear();
        m_matches.Clear();
    }

    public bool InputUpdate()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
            return false;

        if (m_context.ShortcutsManager.IsSecondaryActionUp)
        {
            DeactivateSelf();
            return true;
        }

        if (m_areaSelectionTool.IsActive)
        {
            m_removalPreview.Visible(HasDragged && m_matches.Count > 0);
            return true;
        }

        if (!m_context.ShortcutsManager.IsPrimaryActionDown ||
            EventSystem.current.IsPointerOverGameObject() ||
            !m_areaSelectionTool.TerrainCursor.HasValue)
        {
            return false;
        }

        m_dragStart = Input.mousePosition;
        m_areaSelectionTool.Activate(additionMode: true, m_dragStart);
        return true;
    }

    private void DeactivateSelf()
    {
        m_context.InputMgr.DeactivateController(this);
    }

    private IReadOnlyList<IEntityWithPorts> FindMatches(RectangleTerrainArea2i area)
    {
        var candidates = m_entitiesManager.GetAllEntitiesOfType<IEntityWithPorts>()
            .Where(entity => IsCleanupCandidate(entity) && entity.IsSelected(area))
            .ToList();
        var matches = new List<IEntityWithPorts>();
        var plannedIds = new HashSet<EntityId>();

        for (int pass = 0; pass < MaxCleanupPasses; pass++)
        {
            int firstInPass = matches.Count;
            foreach (IEntityWithPorts entity in candidates)
            {
                if (!plannedIds.Contains(entity.Id) && HasFewerThanTwoConnections(entity, plannedIds))
                    matches.Add(entity);
            }

            if (matches.Count == firstInPass)
                break;

            // A pass sees only the removals from earlier passes, regardless of entity order.
            for (int i = firstInPass; i < matches.Count; i++)
                plannedIds.Add(matches[i].Id);
        }

        return matches;
    }

    private void UpdateSelection(RectangleTerrainArea2i area, bool isLeftClick)
    {
        m_matches.Clear();
        m_matches.UnionWith(FindMatches(area));
        if (m_highlighted.SetEquals(m_matches))
            return;

        foreach (IEntityWithPorts entity in m_highlighted)
        {
            if (!m_matches.Contains(entity))
                m_highlighter.RemoveHighlight(entity);
        }

        foreach (IEntityWithPorts entity in m_matches)
        {
            if (!m_highlighted.Contains(entity))
                m_highlighter.Highlight(entity, s_cleanupHighlight);
        }

        m_highlighted.Clear();
        m_highlighted.UnionWith(m_matches);
        UpdateRemovalPreview();
    }

    private void UpdateRemovalPreview()
    {
        m_previewGroups.Clear();
        if (m_matches.Count == 0)
        {
            m_removalPreview.Hide();
            return;
        }

        foreach (var group in m_matches.GroupBy(entity => entity.Prototype)
                     .OrderBy(group => group.Key.Strings.Name.TranslatedString, StringComparer.CurrentCulture))
        {
            var proto = group.Key;
            var row = new Row(3.pt()).AlignItemsCenter();
            row.Add(
                new Label($"{group.Count()}×".AsLoc()).FontBold(),
                new Icon().Size(20.px()).Value(((IProtoWithIcon)proto).SomeOption(), noTooltip: true),
                new Label(proto.Strings.Name.AsFormatted));
            m_previewGroups.Add(row);
        }

        m_removalPreview.IgnoreInputPicking(isIgnored: true, recursive: true);
    }

    private void FinishSelection(RectangleTerrainArea2i area, bool isLeftClick)
    {
        // Require a drag so an ordinary click never confirms demolition.
        if (isLeftClick && HasDragged &&
            !EventSystem.current.IsPointerOverGameObject())
        {
            // The mouse can move and release before the final preview sync.
            var matches = FindMatches(area);
            if (matches.Count > 0)
            {
                EntityId[] ids = matches.Select(entity => entity.Id).ToArray();
                lock (m_pendingLock)
                    m_pending.Enqueue(ids);
                s_log.Info($"Transport cleanup queued {matches.Count} disconnected transport entities.");
            }
        }

        DeactivateSelf();
    }

    /// <summary>
    /// Processes enqueued deletion commands on the simulation thread to safely remove transport
    /// entities from the game world without causing threading or synchronization exceptions.
    /// </summary>
    private void OnUpdateAfterCmdProc()
    {
        List<IReadOnlyList<EntityId>> work;
        lock (m_pendingLock)
        {
            if (m_pending.Count == 0)
                return;

            work = new List<IReadOnlyList<EntityId>>(m_pending);
            m_pending.Clear();
        }

        foreach (IReadOnlyList<EntityId> selection in work)
            ApplyPending(selection);
    }

    /// <summary>
    /// Captures the entire selection before removing any entity, since removal can change neighboring ports and supports.
    /// </summary>
    private void ApplyPending(IReadOnlyList<EntityId> ids)
    {
        var snapshots = new List<(IEntityWithPorts Entity, EntityConfigData Config, bool WasConstructed)>();
        foreach (EntityId id in ids)
        {
            try
            {
                if (m_entitiesManager.TryGetEntity(id, out IEntityWithPorts entity) && IsCleanupCandidate(entity))
                    snapshots.Add((entity, UndoManager.CaptureCleanupConfig(entity), entity.IsConstructed));
            }
            catch (Exception ex)
            {
                s_log.Warning($"Skipped transport {id} because its cleanup undo data could not be captured: {ex.Message}");
            }
        }

        var removed = new List<(EntityConfigData Config, bool WasConstructed)>();
        foreach (var (entity, config, wasConstructed) in snapshots)
        {
            try
            {
                // Earlier removals can expose new ends. Check the live ports in case a
                // removal failed or a connection changed after confirmation.
                if (!IsCleanupCandidate(entity) || !HasFewerThanTwoConnections(entity))
                    continue;

                m_entitiesManager.RemoveAndDestroyEntityNoChecks(entity, EntityRemoveReason.Remove);
            }
            catch (Exception ex)
            {
                s_log.Warning($"Failed to remove disconnected transport {entity.Id}: {ex.Message}");
            }
            if (!m_entitiesManager.TryGetEntity(entity.Id, out IEntityWithPorts _))
                removed.Add((config, wasConstructed));
        }

        UndoManager.RecordTransportCleanup(removed);
        s_log.Info($"Transport cleanup removed {removed.Count}/{ids.Count} disconnected transport entities.");
    }

    private static bool IsCleanupCandidate(IEntityWithPorts entity) =>
        !entity.IsDestroyed && entity is Transport or Lift or Zipper or MiniZipper or Sorter;

    private static bool HasFewerThanTwoConnections(IEntityWithPorts entity, HashSet<EntityId>? plannedIds = null)
    {
        int connectedPorts = 0;
        foreach (var port in entity.Ports)
        {
            var connectedPort = port.ConnectedPort;
            if (connectedPort.HasValue &&
                (plannedIds == null || !plannedIds.Contains(connectedPort.Value.OwnerEntity.Id)) &&
                ++connectedPorts == 2)
                return false;
        }
        return true;
    }
}
