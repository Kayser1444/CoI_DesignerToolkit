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
using System.Runtime.CompilerServices;
using Mafi;
using Mafi.Collections.ImmutableCollections;
using Mafi.Core;
using Mafi.Core.Entities;
using Mafi.Core.Entities.Static;
using Mafi.Core.Entities.Static.Commands;
using Mafi.Core.Entities.Static.Layout;
using Mafi.Core.Factory.Transports;
using Mafi.Core.GameLoop;
using Mafi.Core.Input;
using Mafi.Core.Prototypes;
using Mafi.Core.Simulation;
using Mafi.Core.Terrain.Designation;
using Mafi.Localization;
using Mafi.Unity;
using Mafi.Unity.UiToolkit;
using Mafi.Unity.InputControl;
using CoI.AutoHelpers.Logging;

namespace CoIDesignerToolkit;

internal sealed class UndoRecord
{
    public Guid PasteId;
    public readonly List<EntityId> PlacedEntityIds = new List<EntityId>();
    public readonly List<EntityConfigData> OverwrittenConfigs = new List<EntityConfigData>();
    public readonly List<IStaticEntity> OverwrittenDeconstructedEntities = new List<IStaticEntity>();
    public Action? UndoBuildingMove;
    public object? BuildingMoveToken;
    public List<(EntityConfigData Config, bool WasConstructed)>? RemovedTransports;
    public readonly List<TileSurfaceCopyPasteData> PastedSurfaces = new List<TileSurfaceCopyPasteData>();
    public readonly List<TileSurfaceCopyPasteData> PastedDecals = new List<TileSurfaceCopyPasteData>();

    public bool HasChanges()
    {
        return PlacedEntityIds.Count > 0
            || OverwrittenConfigs.Count > 0
            || OverwrittenDeconstructedEntities.Count > 0
            || PastedSurfaces.Count > 0
            || PastedDecals.Count > 0;
    }
}

internal sealed partial class UndoManager : IDisposable
{
    private static readonly ModLogger s_log = new ModLogger("BDT.UndoManager");

    private readonly IEntitiesManager m_entitiesManager;
    private readonly IConstructionManager m_constructionManager;
    private readonly IInputScheduler m_inputScheduler;
    private readonly EntitiesCloneConfigHelper m_cloneConfigHelper;
    private readonly IAction<BatchCreateStaticEntitiesCmd> m_construct;
    private readonly IGameLoopEvents m_gameLoopEvents;
    private readonly ISimLoopEvents m_simLoopEvents;
    private readonly UiRoot m_uiRoot;

    private readonly List<UndoRecord> m_undoStack = new List<UndoRecord>();
    private const int MAX_UNDO_DEPTH = 20;

    private static UndoRecord? s_activeUndoRecord;
    private static int s_recordNestLevel;
    private static bool s_isUndoing;
    [ThreadStatic] private static HashSet<EntityId>? s_movePlacements;

    private static readonly ConditionalWeakTable<IInputCommand, object> s_restorations = new();
    private static readonly object s_restorationMarker = new();

    private readonly object m_lock = new object();
    private bool m_pendingUndo;
    private bool m_isSubscribed;

    public static bool IsRecording => s_activeUndoRecord != null && !s_isUndoing;

    public UndoManager(
        IEntitiesManager entitiesManager,
        IConstructionManager constructionManager,
        IInputScheduler inputScheduler,
        EntitiesCloneConfigHelper cloneConfigHelper,
        IAction<BatchCreateStaticEntitiesCmd> construct,
        IGameLoopEvents gameLoopEvents,
        ISimLoopEvents simLoopEvents,
        UiRoot uiRoot)
    {
        m_entitiesManager = entitiesManager;
        m_constructionManager = constructionManager;
        m_inputScheduler = inputScheduler;
        m_cloneConfigHelper = cloneConfigHelper;
        m_construct = construct;
        m_gameLoopEvents = gameLoopEvents;
        m_simLoopEvents = simLoopEvents;
        m_uiRoot = uiRoot;
    }

    public void Initialize()
    {
        if (m_isSubscribed)
            return;

        m_gameLoopEvents.InputUpdate.AddNonSaveable(this, OnInputUpdate);
        m_simLoopEvents.UpdateAfterCmdProc.AddNonSaveable(this, OnUpdateAfterCmdProc);
        m_isSubscribed = true;

        s_instance = this;
        s_log.Info("UndoManager initialized.");
    }

    public void Dispose()
    {
        if (!m_isSubscribed)
            return;

        try { m_gameLoopEvents.InputUpdate.RemoveNonSaveable(this, OnInputUpdate); }
        catch { }
        try { m_simLoopEvents.UpdateAfterCmdProc.RemoveNonSaveable(this, OnUpdateAfterCmdProc); }
        catch { }
        m_isSubscribed = false;

        if (s_instance == this)
        {
            s_instance = null;
        }

        Clear();
    }

    public void Clear()
    {
        lock (m_lock)
        {
            m_undoStack.Clear();
            m_pendingUndo = false;
        }
        s_activeUndoRecord = null;
        s_recordNestLevel = 0;
    }

    public static void BeginRecord()
    {
        if (s_isUndoing) return;

        if (s_recordNestLevel == 0)
        {
            s_activeUndoRecord = new UndoRecord();
        }
        s_recordNestLevel++;
    }

    public static void EndRecord()
    {
        if (s_isUndoing) return;

        s_recordNestLevel--;
        if (s_recordNestLevel <= 0)
        {
            s_recordNestLevel = 0;
            if (s_activeUndoRecord != null)
            {
                if (s_activeUndoRecord.HasChanges())
                {
                    PushRecord(s_activeUndoRecord);
                }
                s_activeUndoRecord = null;
            }
        }
    }

    private static void PushRecord(UndoRecord record)
    {
        if (s_instance != null)
        {
            s_instance.Push(record);
        }
    }

    private void Push(UndoRecord record)
    {
        lock (m_lock)
        {
            if (record.PasteId == Guid.Empty) record.PasteId = CurrentPaste;
            bool newStep = record.PasteId == Guid.Empty || m_undoStack.Count == 0
                || m_undoStack[m_undoStack.Count - 1].PasteId != record.PasteId;
            m_undoStack.Add(record);
            if (newStep && m_undoStack.Count > MAX_UNDO_DEPTH
                && m_undoStack.Count(r => r.PasteId == Guid.Empty)
                    + m_undoStack.Where(r => r.PasteId != Guid.Empty).Select(r => r.PasteId).Distinct().Count() > MAX_UNDO_DEPTH)
            {
                var oldest = m_undoStack[0].PasteId;
                if (oldest == Guid.Empty) m_undoStack.RemoveAt(0);
                else m_undoStack.RemoveAll(r => r.PasteId == oldest);
            }
            if (newStep) s_log.Info($"Pushed Undo record. Stack size: {m_undoStack.Count}");
        }
    }

    [ThreadStatic] internal static Guid CurrentPaste;

    public static void RecordBuildingMove(object token, Action undo, Guid pasteId = default) =>
        PushRecord(new UndoRecord { BuildingMoveToken = token, UndoBuildingMove = undo, PasteId = pasteId });

    public static EntityConfigData CaptureCleanupConfig(IStaticEntity entity)
    {
        var instance = s_instance ?? throw new InvalidOperationException("Undo manager is unavailable.");
        var config = instance.m_cloneConfigHelper.CreateConfigFrom(entity);
        if (entity is Transport ? !config.Trajectory.HasValue : !config.Transform.HasValue)
            throw new InvalidOperationException("The entity's placement could not be captured.");
        return config;
    }

    public static void RecordTransportCleanup(List<(EntityConfigData Config, bool WasConstructed)> removed)
    {
        if (removed.Count > 0)
            PushRecord(new UndoRecord { RemovedTransports = removed });
    }

    public static void RemoveBuildingMove(object token)
    {
        if (s_instance is not { } instance)
            return;
        lock (instance.m_lock)
            instance.m_undoStack.RemoveAll(record => ReferenceEquals(record.BuildingMoveToken, token));
    }

    public static void RunForBuildingMove(HashSet<EntityId> placed, Action action)
    {
        bool wasUndoing = s_isUndoing;
        s_isUndoing = true;
        s_movePlacements = placed;
        try { action(); }
        finally
        {
            s_movePlacements = null;
            s_isUndoing = wasUndoing;
        }
    }

    public static bool TakeRestoration(IInputCommand cmd) => s_restorations.Remove(cmd);

    public static void TrackMovePlacement(IEntity entity)
    {
        if (entity is IStaticEntity)
            s_movePlacements?.Add(entity.Id);
    }

    public static void RecordPlacedEntity(EntityId id)
    {
        if (s_activeUndoRecord != null && !s_activeUndoRecord.PlacedEntityIds.Contains(id))
        {
            s_activeUndoRecord.PlacedEntityIds.Add(id);
        }
    }

    public static void RecordRemovedEntity(IEntity entity)
    {
        if (s_activeUndoRecord != null && entity is IStaticEntity staticEntity)
        {
            try
            {
                if (s_instance != null)
                {
                    EntityConfigData config = s_instance.m_cloneConfigHelper.CreateConfigFrom(staticEntity);
                    s_activeUndoRecord.OverwrittenConfigs.Add(config);
                }
            }
            catch (Exception ex)
            {
                s_log.Exception(ex, $"Failed to clone config for removed entity: {staticEntity}");
            }
        }
    }

    public static void RecordDeconstructedEntity(IStaticEntity entity)
    {
        if (s_activeUndoRecord != null && !s_activeUndoRecord.OverwrittenDeconstructedEntities.Contains(entity))
        {
            s_activeUndoRecord.OverwrittenDeconstructedEntities.Add(entity);
            RecordRemovedEntity(entity);
        }
    }

    public static void RecordPastedSurfaces(ImmutableArray<TileSurfaceCopyPasteData> data)
    {
        if (s_activeUndoRecord != null)
        {
            foreach (var item in data)
            {
                s_activeUndoRecord.PastedSurfaces.Add(item);
            }
        }
    }

    public static void RecordPastedDecals(ImmutableArray<TileSurfaceCopyPasteData> data)
    {
        if (s_activeUndoRecord != null)
        {
            foreach (var item in data)
            {
                s_activeUndoRecord.PastedDecals.Add(item);
            }
        }
    }

    private void OnInputUpdate(GameTime _)
    {
        if (!HotkeysRegistry.IsPressed(HotkeysRegistry.UndoPlacement))
            return;

        bool undoingCut = false;
        lock (m_lock)
        {
            if (m_undoStack.Count > 0)
            {
                HotkeysRegistry.PlayClickSound();
                UndoRecord latest = m_undoStack[m_undoStack.Count - 1];
                undoingCut = latest.UndoBuildingMove != null;
            }
            m_pendingUndo = true;
        }

        if (undoingCut)
            CompletedBuildingCut.CancelActivePlacement();
    }

    private void OnUpdateAfterCmdProc()
    {
        bool performUndo = false;
        lock (m_lock)
        {
            if (m_pendingUndo)
            {
                m_pendingUndo = false;
                performUndo = true;
            }
        }

        if (performUndo)
        {
            PerformUndoSim();
        }
    }

    private void PerformUndoSim()
    {
        var records = new List<UndoRecord>();
        lock (m_lock)
        {
            if (m_undoStack.Count > 0)
            {
                var paste = m_undoStack[m_undoStack.Count - 1].PasteId;
                for (int i = m_undoStack.Count - 1; i >= 0; i--)
                {
                    if (m_undoStack[i].PasteId != paste) continue;
                    records.Add(m_undoStack[i]);
                    m_undoStack.RemoveAt(i);
                    if (paste == Guid.Empty) break;
                }
            }
        }
        if (records.Count == 0)
        {
            m_uiRoot.ToastNotifProvider.ShowFailure(BdtLocalization.UndoNoActionMessage.AsFormatted);
            return;
        }

        foreach (var item in records) UndoOne(item);
    }

    private void UndoOne(UndoRecord record)
    {
        if (record.UndoBuildingMove is { } undoMove)
        {
            undoMove();
            return;
        }

        s_isUndoing = true;
        try
        {
            if (record.RemovedTransports is { } removed)
            {
                string? error = RestoreTransportCleanup(removed);
                if (error == null)
                    m_uiRoot.ToastNotifProvider.ShowSuccess(BdtLocalization.UndoCleanupSuccessMessage.AsFormatted);
                else
                    m_uiRoot.ToastNotifProvider.ShowFailure(BdtLocalization.UndoCleanupFailureMessage.Format(error));
                return;
            }

            // Revert placed entities
            foreach (EntityId id in record.PlacedEntityIds)
            {
                if (m_entitiesManager.TryGetEntity<IStaticEntity>(id, out var entity) && !entity.IsDestroyed)
                {
                    if (entity.ConstructionState == ConstructionState.InConstruction)
                    {
                        m_constructionManager.StartDeconstruction(entity, doNotCreateProducts: true);
                    }
                    else
                    {
                        if (m_constructionManager.IsInstaBuildEnabled || DesignerToolkitSettings.IsSandbox)
                        {
                            m_entitiesManager.RemoveAndDestroyEntityNoChecks(entity, EntityRemoveReason.Remove);
                        }
                        else
                        {
                            m_constructionManager.StartDeconstruction(entity, doNotCreateProducts: false);
                        }
                    }
                }
            }

            // Restore overwritten pre-existing deconstructed entities
            foreach (IStaticEntity entity in record.OverwrittenDeconstructedEntities)
            {
                if (!entity.IsDestroyed && (entity.ConstructionState == ConstructionState.InDeconstruction || entity.ConstructionState == ConstructionState.PendingDeconstruction))
                {
                    entity.AbortDeconstruction();
                }
            }

            // Restore overwritten pre-existing completely destroyed entities
            var configsToRestore = new List<EntityConfigData>();
            foreach (EntityConfigData config in record.OverwrittenConfigs)
            {
                if (config.OriginalEntityId.HasValue && !m_entitiesManager.GetEntity(config.OriginalEntityId.Value).HasValue)
                {
                    configsToRestore.Add(config);
                }
            }

            if (configsToRestore.Count > 0)
            {
                var cmd = new BatchCreateStaticEntitiesCmd(
                    configsToRestore.ToImmutableArray(),
                    BuildMiniZippersMode.DeferToProto,
                    allowValidationSuppression: true,
                    applyConfiguration: true
                );
                s_restorations.Add(cmd, s_restorationMarker);
                m_inputScheduler.ScheduleInputCmd(cmd);
            }

            // Revert pasted surface designations
            if (record.PastedSurfaces.Count > 0)
            {
                var cmd = new BatchRemoveSurfacePlacingDesignationsCmd(record.PastedSurfaces.ToImmutableArray());
                m_inputScheduler.ScheduleInputCmd(cmd);
            }

            // Revert pasted decals
            if (record.PastedDecals.Count > 0)
            {
                var cmd = new BatchRemoveSurfaceDecalCmd(record.PastedDecals.ToImmutableArray());
                m_inputScheduler.ScheduleInputCmd(cmd);
            }

            s_log.Info("Undo executed successfully.");
            m_uiRoot.ToastNotifProvider.ShowSuccess(BdtLocalization.UndoSuccessMessage.AsFormatted);
        }
        catch (Exception ex)
        {
            s_log.Exception(ex, "Failed to perform undo.");
        }
        finally
        {
            s_isUndoing = false;
        }
    }

    private string? RestoreTransportCleanup(List<(EntityConfigData Config, bool WasConstructed)> removed)
    {
        // Restore layout entities first so the original connectors and their ports exist when routes are rebuilt.
        var configs = removed.OrderBy(item => item.Config.Prototype.ValueOrNull is TransportProto)
            .Select(item => item.Config).ToImmutableArray();
        var cmd = new BatchCreateStaticEntitiesCmd(configs, BuildMiniZippersMode.Never, applyConfiguration: true);
        var added = new List<IStaticEntity>();
        object listener = new object();
        m_entitiesManager.StaticEntityAdded.AddNonSaveable(listener, added.Add);
        try
        {
            m_construct.Invoke(cmd);
        }
        finally
        {
            m_entitiesManager.StaticEntityAdded.RemoveNonSaveable(listener, added.Add);
        }

        // Only complete replacements for entities that were built before cleanup. Native deletion
        // did not refund their construction cost, and ghosts or pre-existing entities are left alone.
        var built = removed.Where(item => item.WasConstructed).Select(item => item.Config).ToLookup(config => (
            config.Prototype.ValueOrNull as IEntityProto,
            config.Trajectory.ValueOrNull?.Pivots[0] ?? config.Transform?.Position));
        foreach (IStaticEntity entity in added)
        {
            if (entity.IsDestroyed || entity.ConstructionState != ConstructionState.InConstruction)
                continue;

            if (entity is Transport transport)
            {
                var route = transport.Trajectory;
                if (built[(entity.Prototype, route.Pivots[0])].Any(config =>
                    config.Trajectory.ValueOrNull is { } source && source.StartDirection == route.StartDirection &&
                    source.EndDirection == route.EndDirection && source.Pivots.AsEnumerable().SequenceEqual(route.Pivots.AsEnumerable())))
                    m_constructionManager.MarkConstructed(entity);
            }
            else if (entity is ILayoutEntity layout &&
                built[(entity.Prototype, layout.Transform.Position)].Any(config => config.Transform == layout.Transform))
            {
                m_constructionManager.MarkConstructed(entity);
            }
        }

        return cmd.Result ? null : cmd.ErrorMessage;
    }

    private static UndoManager? s_instance;
}
