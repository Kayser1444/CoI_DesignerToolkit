// CoI Designer Toolkit
// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
using System.Collections.Generic;
using System.Linq;
using Mafi;
using Mafi.Collections.ImmutableCollections;
using Mafi.Core;
using Mafi.Core.Entities;
using Mafi.Core.Entities.Blueprints;
using Mafi.Core.Entities.Static.Commands;
using Mafi.Core.Entities.Static.Layout;
using Mafi.Core.Factory.Transports;
using Mafi.Core.Factory.Zippers;
using Mafi.Core.Input;
using Mafi.Core.Prototypes;
using Mafi.Core.Terrain;
using static CoIDesignerToolkit.RegressionFixture;

namespace CoIDesignerToolkit;

internal static partial class DesignerToolkitSettings
{
    internal static void RegressionReplace(bool value) => QuickReplaceEnabled = value;
}

internal static partial class CompletedBuildingCut
{
    internal static IEnumerator<int> RegressionReplace(DependencyResolver resolver)
    {
        var entities = resolver.Resolve<EntitiesManager>();
        var context = resolver.Resolve<BlueprintsLibrary>().m_serializationContext;
        var line = entities.GetAllEntitiesOfType<Transport>().Single();
        var originalStart = line.Trajectory.Pivots.First;
        var originalEnd = line.Trajectory.Pivots.Last;
        var proto = resolver.Resolve<ProtosDb>().All<ZipperProto>().First(p => p.Id.Value == "Zipper_IoPortShape_Pipe");
        var transform = new TileTransform(originalStart.AddX(5));
        bool before = DesignerToolkitSettings.QuickReplaceEnabled;
        int depth = UndoManager.RegressionDepth;
        try
        {
            DesignerToolkitSettings.RegressionReplace(true);
            var groups = s_orders!.PlanGroups(new[] { ((ILayoutEntityProto)proto, transform) }, false);
            Require(groups.Count == 1 && groups[0].Valid && groups[0].Cuts.Count == 1
                && groups[0].Cuts[0].Belt == line.Id, "Quick replace did not identify a single cut");
            var config = new EntityConfigData(proto, context) { Transform = transform };
            var batch = new BatchCreateStaticEntitiesCmd(ImmutableArray.Create(config));
            s_replacements.Add(batch, new BuildingMoveOrders.Paste(groups, false, false));
            resolver.Resolve<IInputScheduler>().ScheduleInputCmd(batch);
            for (int i = 0; i < 80 && !batch.IsProcessedAndSynced; i++) yield return 1;
            Require(batch.IsProcessedAndSynced && batch.Result, "Quick replace command failed");
            yield return 5;
            var inserted = entities.GetAllEntitiesOfType<Zipper>().Single();
            Require(inserted.IsConstructed && inserted.Ports.ToArray().Count(p => p.IsConnected) == 2,
                "The inserted balancer lost a connection");
            UndoManager.RequestRegressionUndo(depth + 1);
            for (int i = 0; i < 80 && !inserted.IsDestroyed; i++) yield return 1;
            yield return 5;
            var restored = entities.GetAllEntitiesOfType<Transport>().ToArray();
            Require(inserted.IsDestroyed && restored.Length > 0
                && restored.Any(t => t.Trajectory.Pivots.First == originalStart)
                && restored.Any(t => t.Trajectory.Pivots.Last == originalEnd)
                && restored.All(t => t.IsConstructed && t.Ports.ToArray().Count(p => p.IsConnected) == 2),
                "Undo did not reconnect the water line");
        }
        finally { DesignerToolkitSettings.RegressionReplace(before); }
    }
}

internal sealed partial class TransportCleanupTool
{
    internal IEnumerator<int> Regression(DependencyResolver resolver, Tile3i origin)
    {
        var db = resolver.Resolve<ProtosDb>();
        var proto = db.All<TransportProto>().First(p => p.Id.Value == "FlatConveyorT1");
        var start = origin.AddY(18);
        Require(TransportTrajectory.TryCreateFromPivots(proto, ImmutableArray.Create(start, start.AddX(10)), null, null,
            out var path, out var error), "Cleanup route " + error);
        var config = new EntityConfigData(proto, resolver.Resolve<BlueprintsLibrary>().m_serializationContext) { Trajectory = path };
        var cmd = new BatchCreateStaticEntitiesCmd(ImmutableArray.Create(config));
        resolver.Resolve<IInputScheduler>().ScheduleInputCmd(cmd);
        for (int i = 0; i < 80 && !cmd.IsProcessedAndSynced; i++) yield return 1;
        Require(cmd.IsProcessedAndSynced && cmd.Result, "Cleanup test belt");
        var area = RectangleTerrainArea2i.FromTwoPositions(origin.Xy, origin.AddX(24).AddY(22).Xy);
        var belt = m_entitiesManager.GetAllEntitiesOfType<Transport>().Single(t => t.Prototype == proto);
        var matches = FindMatches(area);
        Require(matches.Count == 1 && matches[0].Id == belt.Id, "Preview should spare the connected water line");
        int depth = UndoManager.RegressionDepth;
        lock (m_pendingLock) m_pending.Enqueue(new[] { belt.Id });
        for (int i = 0; i < 80 && !belt.IsDestroyed; i++) yield return 1;
        Require(belt.IsDestroyed && FindMatches(area).Count == 0, "Disconnected belt cleanup");
        UndoManager.RequestRegressionUndo(depth + 1);
        for (int i = 0; i < 80 && FindMatches(area).Count == 0; i++) yield return 1;
        var replacement = FindMatches(area).Single() as Transport;
        Require(replacement != null && replacement.Prototype == proto && replacement.IsConstructed
            && replacement.Trajectory.Pivots.First == start && replacement.Trajectory.Pivots.Last == start.AddX(10),
            "Cleanup undo changed the belt");
    }
}
