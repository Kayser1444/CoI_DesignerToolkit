// CoI Designer Toolkit
// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using CoI.AutoHelpers.Logging;
using Mafi;
using Mafi.Collections.ImmutableCollections;
using Mafi.Core;
using Mafi.Core.Buildings.Storages;
using Mafi.Core.Console;
using Mafi.Core.Entities;
using Mafi.Core.Entities.Blueprints;
using Mafi.Core.Entities.Static;
using Mafi.Core.Entities.Static.Commands;
using Mafi.Core.Factory.Transports;
using Mafi.Core.GameLoop;
using Mafi.Core.Input;
using Mafi.Core.Prototypes;
using Mafi.Core.Terrain;
using UnityEngine;

namespace CoIDesignerToolkit;

/// <summary>One run per process. Only built for tools/test-release.ps1.</summary>
internal sealed partial class RegressionFixture
{
    private readonly DependencyResolver resolver;
    private readonly RulerTool ruler;
    private readonly TransportCleanupTool cleanup;
    private readonly PillarRemovalTool redundant, force;
    private readonly ModLogger log = new("BDT.Regression");
    private bool started;
    private string stage = "setup";
    private Tile3i origin;
    private Transport[] pipes = Array.Empty<Transport>();

    internal RegressionFixture(DependencyResolver resolver, RulerTool ruler, TransportCleanupTool cleanup,
        PillarRemovalTool redundant, PillarRemovalTool force)
    {
        this.resolver = resolver;
        this.ruler = ruler;
        this.cleanup = cleanup;
        this.redundant = redundant;
        this.force = force;
    }

    [ConsoleCommand(true, true, "Run on the disposable paused BDT Baseline only.", "bdt_regression")]
    private void Run() => Begin(Exercise());

    private void Begin(IEnumerator<int> steps)
    {
        if (started) throw new InvalidOperationException("Tests already started");
        started = true;
        log.Info("MODULE " + typeof(RegressionFixture).Module.ModuleVersionId);
        var events = resolver.Resolve<IGameLoopEvents>();
        int due = 0;
        events.SyncUpdate.AddNonSaveable(this, Advance);

        void Advance(GameTime time)
        {
            if (Time.frameCount < due) return;
            try
            {
                Require(time.IsGamePaused && DesignerToolkitSettings.IsSandbox, "Expected paused Sandbox");
                if (steps.MoveNext())
                {
                    due = Time.frameCount + Math.Max(1, steps.Current);
                    return;
                }
                log.Info("COMPLETE");
            }
            catch (Exception ex)
            {
                log.Info($"FAIL {stage} {ex}");
            }
            events.SyncUpdate.RemoveNonSaveable(this, Advance);
            steps.Dispose();
        }
    }

    internal static void Require(bool pass, string message)
    {
        if (!pass) throw new InvalidOperationException(message);
    }

    private IEnumerable<int> Check(string name, IEnumerator<int> steps)
    {
        stage = name;
        log.Info("BEGIN " + name);
        using (steps)
            while (steps.MoveNext()) yield return steps.Current;
        log.Info("PASS " + name);
    }

    private IEnumerator<int> Exercise()
    {
        foreach (var delay in Check("library", new BlueprintLibraryFixture(resolver).Exercise(false))) yield return delay;
        foreach (var delay in Check("blueprints", DesignerToolkitSettings.RegressionBook(resolver))) yield return delay;
        foreach (var delay in Check("normalize", DesignerToolkitSettings.RegressionNormalization(resolver))) yield return delay;
        foreach (var delay in Check("research", ResearchSimulation.Regression())) yield return delay;
        foreach (var delay in Check("installation", Install())) yield return delay;
        foreach (var delay in Check("ruler", ruler.Regression(origin.Xy))) yield return delay;
        foreach (var delay in Check("placement", new PlacementSession.Fixture(resolver).Exercise(origin))) yield return delay;
        foreach (var delay in Check("transports", CheckTransports())) yield return delay;
        foreach (var delay in Check("height", HeightFilter.Regression(pipes[0], pipes[3]))) yield return delay;
        foreach (var delay in Check("markers", PipeDirections.Regression())) yield return delay;
        foreach (var delay in Check("layout", LayoutBoxRendererMb.Regression(origin))) yield return delay;
        foreach (var delay in Check("zoom", DesignerToolkitSettings.RegressionZoom())) yield return delay;
        foreach (var delay in Check("environment", DesignerToolkitSettings.RegressionEnvironment(pipes[0]))) yield return delay;
        foreach (var delay in Check("pillars", Pillars())) yield return delay;
        foreach (var delay in Check("undo", Undo())) yield return delay;
        foreach (var delay in Check("cut", CompletedBuildingCut.Regression(resolver, origin))) yield return delay;
        foreach (var delay in Check("fluid", DesignerToolkitSettings.RegressionFluid(resolver, origin.AddY(10)))) yield return delay;
        foreach (var delay in Check("replace", CompletedBuildingCut.RegressionReplace(resolver))) yield return delay;
        foreach (var delay in Check("cleanup", cleanup.Regression(resolver, origin))) yield return delay;
    }

    private EntitiesManager Entities => resolver.Resolve<EntitiesManager>();
    private IEnumerable<Transport> Lines => Entities.GetAllEntitiesOfType<Transport>();
    private IEnumerable<ILayoutEntity> Buildings => Entities.GetAllEntitiesOfType<ILayoutEntity>();

    private Tile3i FindPlot()
    {
        var terrain = resolver.Resolve<TerrainManager>();
        var min = terrain.MinOnLimits;
        var max = terrain.MaxOnLimitsIncl;
        // The small flat reference map has open ground away from its edges.
        for (int y = (min.Y + max.Y) / 2; y + 32 < max.Y; y += 8)
        for (int x = (min.X + max.X) / 2; x + 40 < max.X; x += 8)
        {
            var height = terrain.GetHeight(new Tile2i(x, y));
            if (height.Value.ToIntFloored() <= 0) continue;
            bool flat = true;
            for (int j = -6; j <= 30 && flat; j++)
            for (int i = -6; i <= 36; i++)
                if (terrain.GetHeight(new Tile2i(x+i, y+j)) != height) { flat = false; break; }
            if (flat) return new Tile3i(x, y, height.Value.ToIntFloored());
        }
        throw new InvalidOperationException($"No flat plot within {min} - {max}");
    }

    private IEnumerator<int> Install()
    {
        origin = FindPlot();
        var db = resolver.Resolve<ProtosDb>();
        var context = resolver.Resolve<BlueprintsLibrary>().m_serializationContext;
        var store = db.All<UnitStorageProto>().First(p => p.Id.Value == "StorageUnit");
        var configs = new List<EntityConfigData>();
        foreach (int x in new[] { 0, 12, 24 })
            configs.Add(new EntityConfigData(store, context) { Transform = new TileTransform(origin.AddX(x)) });
        int y = 10;
        foreach (string id in new[] { "FlatConveyorT1", "PipeT1", "PipeT2", "PipeT3", "PipeT4", "LooseMaterialConveyor" })
        {
            var proto = db.All<TransportProto>().First(p => p.Id.Value == id);
            var start = origin.AddY(y).AddZ(id == "PipeT4" ? 2 : 0);
            Require(TransportTrajectory.TryCreateFromPivots(proto,
                ImmutableArray.Create(start, start.AddX(15)), null, null, out var path, out var error),
                $"Cannot route {id}: {error}");
            configs.Add(new EntityConfigData(proto, context) { Trajectory = path });
            y += 3;
        }
        log.Info($"Plot {origin}, {configs.Count} orders, initial layout {Buildings.Count()} / {Lines.Count()}");
        // Exercise the mod's paused instant construction, with native instant construction disabled.
        DesignerToolkitSettings.RegressionBuild(false);
        resolver.Resolve<SandboxManager>().EnableInstantConstruction = false;
        var batch = new BatchCreateStaticEntitiesCmd(configs.ToImmutableArray(), BuildMiniZippersMode.Never);
        resolver.Resolve<IInputScheduler>().ScheduleInputCmd(batch);
        for (int i = 0; i < 80 && !batch.IsProcessedAndSynced; i++) yield return 1;
        Require(batch.IsProcessedAndSynced && batch.Result, $"Construction: {batch.ErrorMessage}");
        pipes = Lines.Where(t => t.Prototype.Id.Value.StartsWith("PipeT", StringComparison.Ordinal))
            .OrderBy(t => t.Prototype.Id.Value).ToArray();
        Require(pipes.Length == 4 && pipes.All(t => !t.IsConstructed), $"Expected four pipe ghosts, found {pipes.Length}");
        yield return 5;
        DesignerToolkitSettings.RegressionBuild(true);
        for (int i = 0; i < 80 && !pipes.All(t => t.IsConstructed); i++) yield return 1;
        Require(pipes.All(t => t.IsConstructed) && Lines.Any(t => t.IsConstructed && t.Prototype.Id.Value == "FlatConveyorT1")
            && Lines.Any(t => t.IsConstructed && t.Prototype.Id.Value == "LooseMaterialConveyor")
            && Buildings.Count(b => b.IsConstructed && b.Prototype == store) == 3, "Incomplete instant build");
        yield return 6;
    }

    private IEnumerator<int> CheckTransports()
    {
        TransportTierMatching.Regression(pipes);
        var entity = pipes[0];
        var manager = ThroughputManager.Instance!;
        var state = manager.GetOrCreateState(entity.Id.Value);
        state.DaysToAverage = 2;
        foreach (int value in new[] { 20, 2, 4 })
        {
            manager.RecordTransfer(entity.Id.Value, value);
            manager.OnNewDay();
        }
        Require(state.HistoryCount == 3 && state.CurrentDaySum == 0 && state.CachedAverageThroughput == 90,
            "Two-day throughput window");
        RateLimitManager.SetLimit(entity.Id, 5);
        Require(RateLimitManager.ConsumeTokens(entity, 3) == 3 && RateLimitManager.ConsumeTokens(entity, 3) == 2
            && RateLimitManager.ConsumeTokens(entity, 1) == 0, "Throughput limit at a fixed tick");
        RateLimitManager.RemoveLimit(entity.Id);
        Require(RateLimitManager.ConsumeTokens(entity, 12) == 12, "Removing the limit");
        yield return 1;
    }

    private IEnumerator<int> Pillars()
    {
        var attached = new Mafi.Collections.Lyst<TransportPillar>();
        var manager = resolver.Resolve<TransportsManager>();
        manager.FindAttachedPillars(pipes[3], attached);
        Require(attached.Count > 0, "Elevated pipe needs supports");
        Require(Enumerable.Any(attached, p => !PillarCleanup.CaptureSession!.IsRedundant(p)
            && !redundant.Matches(p, true, true)), "Area tool should protect necessary supports");

        // Add an expendable support for each tool. Forcing a necessary one would leave a floating pipe.
        var tiles = pipes[3].Trajectory.TilesSupportInfo;
        int index = Enumerable.Range(0, tiles.Length).First(i =>
            tiles[i].PillarAttachmentType != TransportPillarAttachmentType.NoAttachment
            && !manager.Pillars.ContainsKey(tiles[i].Position.Xy));
        var position = tiles[index].Position.Xy;
        foreach (var tool in new[] { redundant, force })
        {
            var add = new AddTransportPillarCmd(pipes[3].Id, index);
            resolver.Resolve<IInputScheduler>().ScheduleInputCmd(add);
            for (int i = 0; i < 80 && !add.IsProcessedAndSynced; i++) yield return 1;
            Require(add.IsProcessedAndSynced && add.Result, $"Extra support: {add.ErrorMessage}");
            var extra = manager.Pillars[position];
            Require(redundant.Matches(extra, true, true) && !redundant.Matches(extra, true, false)
                && !force.Matches(extra, true, true), "Pillar selection rules");
            // Queue the ID for simulation processing, bypassing physical point picking.
            var selected = new Mafi.Collections.Lyst<TransportPillar> { extra };
            tool.OnEntitiesSelected(selected, null!, default, default, true, true, null);
            for (int i = 0; i < 80 && !extra.IsDestroyed; i++) yield return 1;
            Require(extra.IsDestroyed && !manager.Pillars.ContainsKey(position) && !pipes[3].IsDestroyed
                && attached.All(p => !p.IsDestroyed), "Expected only the extra support to be removed");
        }
    }

    private IEnumerator<int> Undo()
    {
        UndoManager.RequestRegressionUndo();
        for (int i = 0; i < 80 && pipes.Any(t => !t.IsDestroyed); i++) yield return 1;
        Require(pipes.All(t => t.IsDestroyed) && !Lines.Any()
            && !Buildings.Any(b => b.Prototype.Id.Value == "StorageUnit"), "Undo left test entities");
        Require(!ThroughputManager.Instance!.GetAllStates().ContainsKey(pipes[0].Id.Value), "Stale throughput history");
    }
}
