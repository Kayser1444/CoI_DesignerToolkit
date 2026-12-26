// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using Mafi;
using Mafi.Base;
using Mafi.Base.Prototypes.Sandbox;
using Mafi.Core.Factory.MechanicalPower;
using Mafi.Base.Prototypes.Machines.PowerGenerators;
using Mafi.Collections.ImmutableCollections;
using Mafi.Core;
using Mafi.Core.Console;
using Mafi.Core.Entities;
using Mafi.Core.Entities.Blueprints;
using Mafi.Core.Entities.Static;
using Mafi.Core.Entities.Static.Commands;
using Mafi.Core.Entities.Static.Layout;
using Mafi.Core.Factory.Machines;
using Mafi.Core.Factory.NuclearReactors;
using Mafi.Core.Factory.Recipes;
using Mafi.Core.Factory.Transports;
using Mafi.Core.Factory.Zippers;
using Mafi.Core.Input;
using Mafi.Core.Ports.Io;
using Mafi.Core.Products;
using Mafi.Core.Prototypes;
using static CoIDesignerToolkit.RegressionFixture;

namespace CoIDesignerToolkit;

internal sealed partial class RegressionFixture
{
    [ConsoleCommand(true, true, "Meter three steam batches on a disposable paused baseline.", "bdt_energy_test")]
    private void EnergyTest() => Begin(EnergyNetwork(false));

    [ConsoleCommand(true, true, "Switch steam sources during flywheel charging on a disposable paused baseline.", "bdt_energy_blend")]
    private void EnergyBlend() => Begin(EnergyNetwork(true));

    private IEnumerator<int> EnergyNetwork(bool switchSources)
    {
        stage = "energy setup";
        var db = resolver.Resolve<ProtosDb>();
        var context = resolver.Resolve<BlueprintsLibrary>().m_serializationContext;
        var configs = new List<EntityConfigData>();
        var pipe = db.All<TransportProto>().First(p => p.Id.Value == "PipeT3");
        var junction = db.All<MiniZipperProto>().Single(p => p.Ports[0].Shape == pipe.PortsShape);
        var reactor = db.All<NuclearReactorProto>().Single(p => p.Id.Value == "NuclearReactor");
        var boiler = db.All<MachineProto>().Single(p => p.Id.Value == "BoilerCoal");
        var scrubber = db.All<MachineProto>().Single(p => p.Id.Value == "ExhaustScrubber");
        var hp = db.All<MechPowerGeneratorFromProductProto>().Single(x => x.Id.Value == "TurbineHighPress");
        var lp = db.All<MechPowerGeneratorFromProductProto>().Single(x => x.Id.Value == "TurbineLowPress");
        var center = FindPlot().AddX(10).AddY(10);
        Require(!Lines.Any() && !Entities.GetAllEntitiesOfType<MiniZipper>().Any(), "Use empty BDT reference game");
        var hub = new TileTransform(center);
        configs.Add(new EntityConfigData(junction, context) { Transform = hub });

        // Work radially outwards from the four connector ports. Match each
        // machine's actual template orientation and use a vertical pipe bend
        // where the turbine's elevated steam port meets a ground-level pipe.
        TileTransform Connect(LayoutEntityProto inner, TileTransform pose, char name,
            LayoutEntityProto outer, char other, bool outward = false)
        {
            var a = inner.Ports.ToArray().Single(t => t.Name == name);
            var b = outer.Ports.ToArray().Single(t => t.Name == other);
            var start = a.GetExpectedConnectedPortPosition(inner.Layout, pose);
            var dir = start - a.GetPosition(inner.Layout, pose);
            for (int angle = 0; angle < 4; angle++)
            {
                var rotation = new Rotation90(angle);
                var trial = new TileTransform(center, rotation);
                var at = b.GetPosition(outer.Layout, trial);
                if (at - b.GetExpectedConnectedPortPosition(outer.Layout, trial) != dir) continue;
                var end = (start + dir * 12).SetZ(at.Z);
                var transform = new TileTransform(center + (end + dir - at), rotation);
                configs.Add(new EntityConfigData(outer, context) { Transform = transform });
                var mid = start + dir * 6;
                var points = start.Z == end.Z ? new[] { start, end } : new[] { start, mid, mid.SetZ(end.Z), end };
                if (!outward) Array.Reverse(points);
                Require(TransportTrajectory.TryCreateFromPivots(pipe, points.ToImmutableArray(), null, null,
                    out var path, out var error), $"Pipe {start} -> {end}: {error}");
                configs.Add(new EntityConfigData(pipe, context) { Trajectory = path });
                return transform;
            }
            throw new InvalidOperationException("No matching port " + other);
        }
        var wheel = db.All<FlyWheelEntityProto>().Single(x => x.Id.Value == "Flywheel");
        var generator = db.All<ElectricityGeneratorFromMechPowerProto>().Single(x => x.Id.Value == "PowerGeneratorT1");
        var sink = db.All<ProductsSinkProto>().Single(x => x.Id.Value == "PipeProductsSink");
        TileTransform Couple(LayoutEntityProto left, TileTransform pose, LayoutEntityProto right)
        {
            var next = left.Ports.ToArray().Single(t => t.Name == 'Q')
                .GetExpectedConnectedPortPosition(left.Layout, pose);
            var input = right.Ports.ToArray().Single(t => t.Name == 'P');
            var transform = new TileTransform(pose.Position + (next - input.GetPosition(right.Layout, pose)), pose.Rotation);
            configs.Add(new EntityConfigData(right, context) { Transform = transform });
            return transform;
        }
        var lowPose = Connect(junction, hub, 'A', lp, 'A', true);
        Couple(wheel, Couple(lp, lowPose, wheel), generator);
        Connect(lp, lowPose, 'X', sink, sink.Ports[0].Name, true);
        var first = Connect(junction, hub, 'B', hp, 'Y');
        var second = Connect(junction, hub, 'D', hp, 'Y');
        Connect(junction, hub, 'C', scrubber, 'Y');
        // Give upstream turbines independent loads so they can process more batches.
        Couple(hp, first, generator);
        Couple(hp, second, generator);
        Connect(hp, first, 'A', reactor, reactor.SteamOutPorts[0]);
        Connect(hp, second, 'A', boiler, 'X');
        log.Info($"energy plot {center} orders {configs.Count}");
        var sandbox = resolver.Resolve<SandboxManager>();
        bool instant = sandbox.EnableInstantConstruction;
        bool workers = sandbox.IgnoreMissingWorkers;
        bool bdt = DesignerToolkitSettings.InstantBuildModeEnabled;
        try
        {
            sandbox.IgnoreMissingWorkers = true;
            DesignerToolkitSettings.RegressionBuild(false);
            sandbox.EnableInstantConstruction = false;
            var cmd = new BatchCreateStaticEntitiesCmd(configs.ToImmutableArray(), BuildMiniZippersMode.Never);
            resolver.Resolve<IInputScheduler>().ScheduleInputCmd(cmd);
            for (int i = 0; i < 100 && !cmd.IsProcessedAndSynced; i++) yield return 1;
            Require(cmd.IsProcessedAndSynced && cmd.Result, $"Construction: {cmd.ErrorMessage}");
            DesignerToolkitSettings.RegressionBuild(true);
            for (int i = 0; i < 100 && Lines.Any(x => !x.IsConstructed); i++) yield return 1;
            yield return 6;
            var node = Entities.GetAllEntitiesOfType<MiniZipper>().Single();
            var outlet = Lines.Single(x => x.StartInputPort.ConnectedPort.ValueOrNull?.OwnerEntity == node);
            foreach (var line in Lines)
                log.Info($"line {line.Id} {line.StartInputPort.ConnectedPort.ValueOrNull?.OwnerEntity} -> {line.EndOutputPort.ConnectedPort.ValueOrNull?.OwnerEntity} ready={line.CanReceiveProducts}");
            Require(Lines.Count() == 7 && node.OutputPortsConnected == 1 && Lines.All(x => x.CanReceiveProducts),
                "Incomplete steam network");
            Transport Feed(string id) => Lines.Single(x =>
                x.StartInputPort.ConnectedPort.ValueOrNull?.OwnerEntity.Prototype.Id.Value == id);
            stage = "energy measurement";
            EnergyPilot.Validate(db, resolver.Resolve<IProductsManager>(), resolver.Resolve<IShaftManager>(), node, Lines.ToArray(), outlet, new[] { Feed("NuclearReactor"), Feed("BoilerCoal"), Feed("ExhaustScrubber") }, switchSources);
            log.Info("PASS energy");
        }
        finally
        {
            DesignerToolkitSettings.RegressionBuild(bdt);
            sandbox.EnableInstantConstruction = instant;
            sandbox.IgnoreMissingWorkers = workers;
        }
    }
}

internal sealed partial class EnergyPilot
{
    // Script source batches only. Vanilla pipes, turbines and the connector
    // run in controlled order while the disposable world stays paused.
    internal static void Validate(ProtosDb db, IProductsManager products, IShaftManager manager, MiniZipper node, Transport[] lines, Transport outlet, Transport[] feeds, bool switchSources)
    {
        var p = active ?? throw new InvalidOperationException("Tracker inactive");
        var hi = db.GetOrThrow<ProductProto>(Ids.Products.SteamHi);
        var lo = db.GetOrThrow<ProductProto>(Ids.Products.SteamLo);
        var hp = db.All<MechPowerGeneratorFromProductProto>().Single(x => x.Id.Value == "TurbineHighPress");
        Require(hp.ConsumedProduct.Product == hi && hp.ProducedProduct.HasValue && hp.ProducedProduct.Value.Product == lo &&
            hp.ConsumedProduct.Quantity == hp.ProducedProduct.Value.Quantity, "HP stage conversion changed");
        var expected = new[] { new Origin("Nuclear", "NuclearReactor"),
            new Origin("Combustion", Ids.Products.Coal.Value), new Origin("Energy recovery", "ExhaustScrubber") };
        var accepted = new int[3];
        static void Step(IEntityWithSimUpdate entity) => entity.SimUpdate();
        static void Pump(Transport line)
        {
            for (int i = 0; i < 180; i++) Step(line);
        }
        void RecipeBatch(int i)
        {
            var source = feeds[i].StartInputPort.ConnectedPort.Value.OwnerEntity;
            var recipe = db.GetOrThrow<RecipeProto>(i == 1 ? Ids.Recipes.SteamGenerationCoal : Ids.Recipes.ExhaustFiltering);
            var inputs = new Mafi.Collections.Lyst<ProductQuantity>(8);
            var outputs = new Mafi.Collections.Lyst<ProductQuantity>(8);
            foreach (var x in recipe.AllInputs) inputs.Add(x.Product.WithQuantity(x.Quantity));
            foreach (var x in recipe.AllOutputs) outputs.Add(x.Product.WithQuantity(x.Quantity));
            Recipe(source, inputs, outputs);
        }
        int Send(int i, int n)
        {
            var port = feeds[i].StartInputPort.ConnectedPort.Value;
            var source = port.OwnerEntity;
            var product = i == 2 ? lo : hi;
            int sent = n - new IoPortData(port).SendAsMuchAs(product.WithQuantity(n.Quantity())).Value;
            products.ProductCreated(source, product, sent.Quantity(), CreateReason.Produced);
            return sent;
        }
        for (int i = 0; i < feeds.Length; i++)
        {
            if (i != 0) RecipeBatch(i);
            int initial = Send(i, i == 2 ? 1 : 5);
            Require(initial == (i == 2 ? 1 : 3), "Unexpected acceptance " + initial);
            int before = node.TotalQuantityInBuffers.Value;
            Pump(feeds[i]);
            if (i != 2)
            {
                var turbine = (MechPowerGeneratorFromProduct)feeds[i].EndOutputPort.ConnectedPort.Value.OwnerEntity;
                Require(turbine.InputBufferQuantity.Value == 3 && Send(i, 1) == 1, "HP first delivery");
                Pump(feeds[i]);
                Require(turbine.InputBufferQuantity.Value == 4, "HP batch incomplete");
                Step(turbine);
                Require(turbine.InputBufferQuantity.IsZero, "HP did not convert: " + turbine.CurrentState);
                Step(turbine);
                Pump(lines.Single(x => x.StartInputPort.ConnectedPort.Value.OwnerEntity == turbine));
            }
            accepted[i] = node.TotalQuantityInBuffers.Value - before;
        }
        Require(accepted.SequenceEqual(new[]{3,3,1}), "Unexpected acceptance " + string.Join(",", accepted));
        int total = accepted.Sum();
        void Check(string label, EnergyMix mix, int quantity)
        {
            var measured = mix.Shares().ToDictionary(x => x.Key, x => x.Value);
            Log.Info($"energy {label} actual={mix.Amount} expected={quantity} " + string.Join(", ",
                measured.Select(x => $"{x.Key.Category}/{x.Key.Source}={x.Value:F6}")));
            Require(measured.Count == 3 && Math.Abs(mix.Amount - quantity) < 1e-8, label + " total");
            for (int i = 0; i < 3; i++)
                Require(measured.TryGetValue(expected[i], out double units) &&
                    Math.Abs(units - (double)quantity * accepted[i] / total) < 1e-8, label + " " + expected[i].Category);
        }
        Log.Info("energy accepted=" + string.Join(",", accepted));
        var junction = p.Get(node).Pool(lo);
        Check("junction", junction, total);
        node.SimUpdate();
        int remaining = node.TotalQuantityInBuffers.Value;
        Require(remaining > 0 && remaining < total, $"Expected partial withdrawal, remaining {remaining}");
        Check("outlet", p.Get(outlet).Pool(lo), total - remaining);
        Check("residual", junction, remaining);
        node.SimUpdate();
        Require(node.TotalQuantityInBuffers.Value == remaining, "Expected blocked outlet");
        Check("blocked", junction, remaining);
        var low = (MechPowerGeneratorFromProduct)outlet.EndOutputPort.ConnectedPort.Value.OwnerEntity;
        Pump(outlet);
        Check("LP inlet", p.Get(low).Pool(lo), low.InputBufferQuantity.Value);
        Require(low.InputBufferQuantity.Value == total - remaining, "LP first delivery");
        node.SimUpdate();
        Pump(outlet);
        Require(low.InputBufferQuantity.Value == 4, "LP batch incomplete");
        Check("LP full", p.Get(low).Pool(lo), 4);
        var shaft = (Shaft)manager.GetCurrentShaftFor(low);
        var connected = shaft.ConnectedEntities.AsEnumerable().ToArray();
        Require(connected.Length == 3 && connected.OfType<FlyWheelEntity>().Count() == 1, "Missing shared flywheel");
        var generator = connected.OfType<ElectricityGeneratorFromMechPower>().Single();
        var exhaust = lines.Single(x => x.StartInputPort.ConnectedPort.Value.OwnerEntity == low);
        Require(shaft.TotalAvailablePower.IsZero, "Unexpected initial shaft charge");
        Log.Info($"energy shaft capacity={shaft.InertiaBuffer.Capacity.Value}");
        low.AutoBalance = false;
        shaft.UpdateStart();
        Step(low);
        Require(low.InputBufferQuantity.IsZero, "LP did not convert: " + low.CurrentState);
        var pending = p.Get(low).Pending;
        var shares = pending.Shares().ToArray();
        Log.Info($"energy LP state={low.CurrentState} pending={pending.Amount:R} " +
            string.Join(", ", shares.Select(x => $"{x.Key.Category}/{x.Key.Turbine}={x.Value:R}")));
        Require(shares.Length == 3 && pending.Amount > 0, "LP mechanical conversion missing");
        for (int i = 0; i < 3; i++)
        {
            var key = new Origin(expected[i].Category, expected[i].Source, low.Prototype.Id.Value);
            double fraction = shares.Single(x => x.Key.Equals(key)).Value / pending.Amount;
            Log.Info($"energy LP mechanical {key.Category} {fraction:P6}");
            Require(Math.Abs(fraction - (double)accepted[i] / total) < 1e-8, "LP conversion " + key.Category);
        }

        // Complete eight 7-unit fills, exactly fourteen 4-unit LP batches. Only
        // admit a fresh fill after the previous connector stock is exhausted.
        void Refill(int round)
        {
            Require(node.TotalQuantityInBuffers.IsZero, "Refilling nonempty connector");
            for (int i = 0; i < 3; i++)
            {
                int before = node.TotalQuantityInBuffers.Value;
                if (i == 2)
                {
                    Require(Send(i, 1) == 1, "Scrubber pulse refused");
                    Pump(feeds[i]);
                }
                else
                {
                    var upstream = (MechPowerGeneratorFromProduct)feeds[i].EndOutputPort.ConnectedPort.Value.OwnerEntity;
                    var branch = lines.Single(x => x.StartInputPort.ConnectedPort.Value.OwnerEntity == upstream);
                    var isolated = (Shaft)manager.GetCurrentShaftFor(upstream);
                    Require(isolated != shaft, "Upstream turbine shares LP shaft");
                    upstream.AutoBalance = false;
                    // An HP batch yields four units. Allow the remainder to
                    // stack with the next batch in the pipe before moving it.
                    // Three HP batches supply four three-unit connector pulses.
                    if (round % 4 != 0)
                    {
                        if (i == 1 && round % 8 is 3 or 6)
                            RecipeBatch(i);
                        Require(Send(i, 3) == 3, "HP refill rejected");
                        Pump(feeds[i]);
                        Require(Send(i, 1) == 1, "HP top-up rejected");
                        Pump(feeds[i]);
                    }
                    for (int step = 0; step < 220; step++)
                    {
                        isolated.UpdateStart();
                        Step(upstream);
                        if (branch.TransportedProducts.Count > 0 && branch.TransportedProducts[0].Quantity.Value == 3)
                            break;
                    }
                    Pump(branch);
                }
                int received = node.TotalQuantityInBuffers.Value - before;
                Require(received == accepted[i], $"Round {round} branch {i} received {received}");
            }
            Check("refill " + round, junction, total);
        }

        int generating = 0, coasting = 0;
        long activeKwTicks = 0, coastKwTicks = 0, withdrawn = 0;
        var activeEnergy = new double[expected.Length];
        var storedEnergy = new double[expected.Length];
        string Breakdown(double[] energy, long sum) => string.Join(", ",
            expected.Select((origin, i) => $"{origin.Category}={energy[i] / sum:P6}"));
        var fractions = accepted.Select(n => (double)n / total).ToArray();
        var lastShares = new double[expected.Length];
        double maxError = 0;
        int Draw(bool stopped)
        {
            int before = shaft.TotalAvailablePower.Value;
            var max = generator.GetCurrentMaxGeneration(out bool ready);
            Require(ready, "Generator disabled");
            var output = generator.GenerateAsMuchAs(stopped ? max : Electricity.FromKw(500), max);
            int used = generator.UsedMechPowerThisTick.Value;
            Require(before - shaft.TotalAvailablePower.Value == used, "Unbalanced shaft withdrawal");
            if (stopped) withdrawn += used;
            p.history.Complete();
            var measured = p.history.Average(1);
            if (output.IsZero)
            {
                Require(measured.Count == 0, "Attributed idle generation");
                return 0;
            }
            Require(used > 0 && measured.Count == 3 && Math.Abs(measured.Values.Sum() - output.Value) < 1e-8,
                "Generator output mismatch");
            for (int i = 0; i < expected.Length; i++)
            {
                var origin = new Origin(expected[i].Category, expected[i].Source, low.Prototype.Id.Value);
                double actual = measured[(generator.Prototype.Id.Value, origin)];
                (stopped ? storedEnergy : activeEnergy)[i] += actual;
                lastShares[i] = actual / output.Value;
                maxError = Math.Max(maxError, Math.Abs(lastShares[i] - fractions[i]));
            }
            Require(maxError < 1e-8, $"Electricity share error {maxError:R}");
            if (stopped)
            {
                coasting++;
                coastKwTicks += output.Value;
            }
            else
            {
                Require(low.PowerGeneratedLastTick.IsPositive, "Turbine not producing during active check");
                generating++;
                activeKwTicks += output.Value;
            }
            return output.Value;
        }

        int fills = 1;
        for (int batch = 0; batch < 14; batch++)
        {
            if (batch > 0)
            {
                for (int attempt = 0; attempt < 8 && low.InputBufferQuantity.Value < 4; attempt++)
                {
                    Pump(outlet);
                    if (low.InputBufferQuantity.Value == 4) break;
                    if (node.TotalQuantityInBuffers.IsZero) Refill(++fills);
                    node.SimUpdate();
                }
                Require(low.InputBufferQuantity.Value == 4, $"LP batch {batch} incomplete");
                shaft.UpdateStart();
                Step(low);
                Require(low.InputBufferQuantity.IsZero, $"LP batch {batch}: {low.CurrentState}");
            }
            Draw(false);
            for (int step = 1; step < low.Prototype.RecipeDuration.Ticks; step++)
            {
                shaft.UpdateStart();
                Step(low);
                if (step <= 3) Pump(exhaust);
                Draw(false);
            }
        }
        Require(fills == 8 && generating > 0 && pending.Amount == 0 && low.InputBufferQuantity.IsZero,
            $"Charge failed: fills={fills} active={generating} pending={pending.Amount} input={low.InputBufferQuantity}");
        foreach (var feed in feeds.Take(2))
        {
            var high = (MechPowerGeneratorFromProduct)feed.EndOutputPort.ConnectedPort.Value.OwnerEntity;
            var isolated = (Shaft)manager.GetCurrentShaftFor(high);
            for (int step = 0; step <= high.Prototype.RecipeDuration.Ticks; step++)
            {
                isolated.UpdateStart();
                Step(high);
                if (high.CurrentState == MechPowerGeneratorFromProduct.State.NotEnoughInput) break;
            }
            Require(high.PowerGeneratedLastTick.IsZero &&
                high.CurrentState == MechPowerGeneratorFromProduct.State.NotEnoughInput, "HP turbine still running");
        }
        var wheel = connected.OfType<FlyWheelEntity>().Single();
        Require(wheel.Prototype.TryGetParam<ShaftInertiaProtoParam>(out var inertia), "Missing flywheel inertia");
        int bareCapacity = shaft.InertiaBuffer.Capacity.Value - inertia.Inertia.Value;
        Log.Info($"energy active ticks={generating} kW-ticks={activeKwTicks} charge={shaft.TotalAvailablePower.Value} {Breakdown(activeEnergy, activeKwTicks)}");
        if (switchSources)
        {
            // The first scrubber recipe produced 16 units, eight already sent.
            // Two more LP batches use its balance. Then start a second recipe.
            int initialReserve = shaft.TotalAvailablePower.Value;
            Require(initialReserve > bareCapacity && initialReserve < shaft.InertiaBuffer.Capacity.Value,
                "Switch requires a partially charged flywheel");
            Require(node.TotalQuantityInBuffers.IsZero && outlet.TransportedProducts.Count == 0,
                "Old steam still in the common line");
            double originalFraction = 1;
            int firstTick = generating;
            for (int batch = 0; batch < 4; batch++)
            {
                if (batch == 2) RecipeBatch(2);
                for (int pulse = 0; pulse < 2; pulse++)
                {
                    Require(Send(2, 2) == 2, "Scrubber pulse rejected");
                    Pump(feeds[2]);
                    Require(node.TotalQuantityInBuffers.Value == 2, "Unexpected incoming steam after switch");
                    node.SimUpdate();
                    Pump(outlet);
                }
                Require(low.InputBufferQuantity.Value == 4 && node.TotalQuantityInBuffers.IsZero,
                    "Recovery-only LP batch incomplete");
                var steam = p.Get(low).Pool(lo).Shares().Single();
                Require(steam.Key.Equals(expected[2]) && steam.Value == 4, "Old ancestry in new LP input");

                for (int step = 0; step < low.Prototype.RecipeDuration.Ticks; step++)
                {
                    shaft.UpdateStart();
                    int prior = shaft.TotalAvailablePower.Value;
                    Step(low);
                    if (step is 1 or 2 or 3) Pump(exhaust);
                    int charged = shaft.TotalAvailablePower.Value;
                    Require(prior > 0 && charged > prior && charged - prior == low.PowerGeneratedLastTick.Value,
                        "Missing recovery input or unexpected shaft change");

                    // Independent mass balance. A proportional withdrawal keeps
                    // the fraction unchanged. Pure recovery dilutes the original
                    // stock by the ratio of pre- to post-deposit shaft readings.
                    originalFraction *= (double)prior / charged;
                    for (int i = 0; i < expected.Length; i++)
                        fractions[i] = originalFraction * accepted[i] / total + (i == 2 ? 1 - originalFraction : 0);
                    Require(Draw(false) > 0, "No electricity during source change");
                }
                Log.Info($"energy blend batch={batch + 1} charge={shaft.TotalAvailablePower.Value} " +
                    $"old={originalFraction:P6} measured={Breakdown(lastShares, 1)}");
            }
            Require(generating > firstTick && shaft.TotalAvailablePower.Value > initialReserve &&
                originalFraction > 0 && originalFraction < 0.9 && pending.Amount == 0 && low.InputBufferQuantity.IsZero,
                "Expected both retained and new energy before discharge");
            Log.Info($"energy blend reference={Breakdown(fractions, 1)} ticks={generating - firstTick}");
        }
        int start = shaft.TotalAvailablePower.Value;
        for (int tick = 0; tick < 5000; tick++)
        {
            int before = shaft.TotalAvailablePower.Value;
            shaft.UpdateStart();
            Step(low);
            Require(low.PowerGeneratedLastTick.IsZero && low.CurrentState == MechPowerGeneratorFromProduct.State.NotEnoughInput,
                "LP still supplying shaft");
            int kw = Draw(true);
            if (!shaft.OutputAllowed)
            {
                Require(kw == 0, "Generated below cutoff");
                break;
            }
            Require(kw > 0 && shaft.TotalAvailablePower.Value < before, "No flywheel discharge");
        }
        int end = shaft.TotalAvailablePower.Value;
        Require(!shaft.OutputAllowed && end < start && coasting > 1 && withdrawn > 0 && withdrawn <= start - end,
            $"Incomplete discharge: {coasting} ticks, {start} -> {end}, used={withdrawn}");
        Require(bareCapacity > 0 && withdrawn > bareCapacity, "Draw did not exceed bare shaft capacity");
        Log.Info($"energy discharge mix {Breakdown(storedEnergy, coastKwTicks)} bareCapacity={bareCapacity}");
        Log.Info($"energy discharge ticks={coasting} kW-ticks={coastKwTicks} used={withdrawn} charge={end} maxShareError={maxError:R}");
    }
}
