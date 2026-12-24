// CoI Designer Toolkit
// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
using System.Collections.Generic;
using System.Linq;
using Mafi;
using Mafi.Base.Prototypes.Sandbox;
using Mafi.Collections.ImmutableCollections;
using Mafi.Core;
using Mafi.Core.Entities;
using Mafi.Core.Entities.Blueprints;
using Mafi.Core.Entities.Static.Commands;
using Mafi.Core.Factory.Transports;
using Mafi.Core.Input;
using Mafi.Core.Products;
using Mafi.Core.Prototypes;
using UnityEngine;
using static CoIDesignerToolkit.RegressionFixture;

namespace CoIDesignerToolkit;

internal static partial class DesignerToolkitSettings
{
    internal static IEnumerator<int> RegressionEnvironment(Transport pipe)
    {
        bool legacy = LegacyBeltConfigurationsEnabled;
        int days = PollutionDaysToAverage;
        try
        {
            foreach (bool on in new[] { false, true })
            {
                LegacyBeltConfigurationsEnabled = on;
                var horizontal = new RelTile2i(1, 0);
                Require(LegacyBeltConfigurations.IsParallelToHook(ref horizontal, new RelTile2i(0, 1)) == on,
                    "Perpendicular ramp rule");
                var options = new TransportPathFinderOptions(flags: TransportPathFinderFlags.StartMustBeFlat
                    | TransportPathFinderFlags.GoalMustBeFlat | TransportPathFinderFlags.BanStartRampsInY);
                LegacyBeltConfigurations.InitPathFindingPrefix(ref options);
                Require((options.Flags == TransportPathFinderFlags.None) == on, "Legacy route flags");
            }

            var manager = PollutionManager.Instance!;
            int id = pipe.Id.Value;
            PollutionDaysToAverage = 2;
            foreach (int value in new[] { 10, 4, 2 })
            {
                manager.RecordPollution(id, value, PollutionManager.PollutionType.Air);
                manager.OnNewDay();
            }
            var air = manager.GetAllStates()[id];
            Require(air.HistoryCount == 3 && air.CachedAveragePollution == 90 && air.CurrentDaySum == 0,
                "Pollution history and units");
            PollutionDaysToAverage = 0;
            manager.OnNewDay();
            Require(!manager.GetAllStates().ContainsKey(id), "Disabled pollution history");

            var radiation = new EntityRadiationState { HistoryCount = 360, HistoryHead = 1 };
            radiation.DailyHistory[359] = 4;
            radiation.DailyHistory[0] = 2;
            radiation.RecalculateAverage(2);
            Require(radiation.CachedAverageRadiation == 3, "Radiation history wraparound");
            radiation.RecalculateAverage(0);
            Require(radiation.CachedAverageRadiation == 0, "Disabled radiation history");
        }
        finally
        {
            LegacyBeltConfigurationsEnabled = legacy;
            PollutionDaysToAverage = days;
        }
        yield return 1;
    }

    internal static IEnumerator<int> RegressionFluid(DependencyResolver resolver, Tile3i origin)
    {
        bool enabled = PreColorPipesEnabled;
        var entities = resolver.Resolve<EntitiesManager>();
        var context = resolver.Resolve<BlueprintsLibrary>().m_serializationContext;
        var db = resolver.Resolve<ProtosDb>();
        var scheduler = resolver.Resolve<IInputScheduler>();
        var product = db.GetOrThrow<ProductProto>(IdsCore.Products.CleanWater);
        var source = new EntityConfigData(db.All<ProductsSourceProto>().First(p => p.Id.Value == "PipeProductsSource"), context)
            { Transform = new TileTransform(origin) };
        source.SetProto<ProductProto>("Product", product);
        var sink = new EntityConfigData(db.All<ProductsSinkProto>().First(p => p.Id.Value == "PipeProductsSink"), context)
            { Transform = new TileTransform(origin.AddX(15)) };
        try
        {
            SetPreColorPipesEnabled(true);
            var pair = scheduler.ScheduleInputCmd(new BatchCreateStaticEntitiesCmd(ImmutableArray.Create(source, sink),
                BuildMiniZippersMode.Never, applyConfiguration: true));
            for (int i = 0; i < 80 && !pair.IsProcessedAndSynced; i++) yield return 1;
            Require(pair.IsProcessedAndSynced && pair.Result, "Source and sink placement");
            var output = entities.GetAllEntitiesOfType<ProductsSourceEntity>().Single().Ports[0];
            var input = entities.GetAllEntitiesOfType<ProductsSinkEntity>().Single().Ports[0];
            var proto = db.All<TransportProto>().First(p => p.Id.Value == "PipeT1");
            var start = output.ExpectedConnectedPortCoord;
            var end = input.ExpectedConnectedPortCoord;
            Require(TransportTrajectory.TryCreateFromPivots(proto, ImmutableArray.Create(start, end), null, null,
                out var path, out var error), $"Fluid route {start} to {end}: {error}");
            var line = new EntityConfigData(proto, context) { Trajectory = path };
            var build = scheduler.ScheduleInputCmd(new BatchCreateStaticEntitiesCmd(ImmutableArray.Create(line)));
            for (int i = 0; i < 80 && !build.IsProcessedAndSynced; i++) yield return 1;
            Require(build.IsProcessedAndSynced && build.Result, "Fluid route placement");
            var pipe = entities.GetAllEntitiesOfType<Transport>().Single();
            for (int i = 0; i < 40 && pipe.TransportColor != product.Graphics.TransportColor; i++) yield return 1;
            Require(output.IsConnected && input.IsConnected && pipe.TransportedProducts.Count == 0,
                "Expected an empty source-to-sink connection");
            Require(pipe.TransportColor == product.Graphics.TransportColor && pipe.TransportAccentColor == product.Graphics.TransportAccentColor,
                "Empty pipe did not inherit fluid colors");
        }
        finally { SetPreColorPipesEnabled(enabled); }
    }
}

public partial class LayoutBoxRendererMb
{
    internal static IEnumerator<int> Regression(Tile3i origin)
    {
        bool prior = DesignerToolkitSettings.LayoutBoxModeEnabled;
        try
        {
            var renderer = GameObject.Find("BDT.LayoutBoxRenderer").GetComponent<LayoutBoxRendererMb>();
            DesignerToolkitSettings.SetLayoutBoxModeEnabled(true);
            yield return 4;
            foreach (int offset in new[] { 0, 12, 24 })
            {
                var point = new Vector3((origin.X + offset + .5f) * 2f, origin.Z * 2f, (origin.Y + .5f) * 2f);
                var entry = renderer.m_cache.Single(e => e.Position == point);
                Require(entry.BodyMatrices.Length > 0 && entry.TopMatrices.Length > 0, "Layout geometry");
            }
        }
        finally { DesignerToolkitSettings.SetLayoutBoxModeEnabled(prior); }
    }
}
