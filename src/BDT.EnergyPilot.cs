// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Mafi;
using Mafi.Core;
using Mafi.Base;
using Mafi.Base.Prototypes.Buildings.ThermalStorages;
using Mafi.Collections;
using Mafi.Base.Prototypes.Machines.PowerGenerators;
using Mafi.Collections.ReadonlyCollections;
using Mafi.Core.Entities;
using Mafi.Core.Factory.ElectricPower;
using Mafi.Core.Factory.MechanicalPower;
using Mafi.Core.Ports.Io;
using Mafi.Core.Products;
using CoI.AutoHelpers.Logging;
using Turbine = Mafi.Base.Prototypes.Machines.PowerGenerators.MechPowerGeneratorFromProduct;

namespace CoIDesignerToolkit;

internal sealed partial class EnergyPilot
{
    private static readonly ModLogger Log = new("BDT.EnergyPilot");
    private static EnergyPilot? active;
    internal static void Stop() => active = null;

    // Called only by the UI syncer, while simulation updates are suspended.
    internal static EnergyHistory? HistoryForSync => active?.history;

    internal static void Start(Harmony harmony)
    {
        try
        {
            void Hook(Type type, string method, string after, string? before = null, Type[]? args = null)
            {
                harmony.Patch(AccessTools.Method(type, method, args),
                    prefix: before == null ? null : new HarmonyMethod(typeof(EnergyPilot), before),
                    postfix: new HarmonyMethod(typeof(EnergyPilot), after));
            }
            Hook(typeof(IoPortData), "SendAsMuchAs", nameof(Sent), args: new[]{typeof(ProductQuantity)});
            Hook(typeof(ProductsManager), "ReportRecipeTransformation", nameof(Recipe));
            Hook(typeof(Turbine), "Mafi.Core.Entities.IEntityWithSimUpdate.SimUpdate", nameof(Extracted), nameof(Before));
            Hook(typeof(ElectricityGeneratorFromMechPower), "GenerateAsMuchAs", nameof(Generated));
            Hook(typeof(ElectricityManager), "updateStart", nameof(Finish));
            active = new EnergyPilot();
            Log.Info("Tracking started");
        }
        catch (Exception e) { Fail(e); }
    }

    private static void Fail(Exception e)
    {
        Stop();
        Log.Warning($"Tracking disabled: {e}");
    }

    private sealed class Inventory : IConsumer<ProductQuantity>
    {
        internal readonly Dictionary<ProductProto, EnergyMix> Pools = new();
        internal readonly EnergyMix Pending = new();
        internal EnergyMix Pool(ProductProto product)
        {
            if (!Pools.TryGetValue(product, out var mix)) Pools.Add(product, mix = new());
            return mix;
        }
        public void Consume(in ProductQuantity item)
        {
            if (IsSteam(item.Product)) Pool(item.Product).Add(Origin.Unknown, item.Quantity.Value);
        }
    }

    private readonly ConditionalWeakTable<IEntity, Inventory> inventories = new();
    private readonly ConditionalWeakTable<IShaft, EnergyMix> shafts = new();
    private readonly EnergyMix batch = new();
    private int transfers;
    private static bool IsSteam(ProductProto product) =>
        product.Id == Ids.Products.SteamHi || product.Id == Ids.Products.SteamLo ||
        product.Id == Ids.Products.SteamSp || product.Id == Ids.Products.SteamDepleted;

    // A transfer postfix sees the destination after delivery. Remove that delivery
    // from the initial Unknown balance before crediting its measured composition.
    private Inventory Get(IEntity entity, ProductProto? received = null, int amount = 0)
    {
        if (inventories.TryGetValue(entity, out var inv)) return inv;
        inv = new();
        if (entity is IEntityWithProducts holder) holder.ForEachHeldProduct(inv);
        if (received != null)
        {
            var pool = inv.Pool(received);
            pool.Resize(pool.Amount - amount);
        }
        inventories.Add(entity, inv);
        return inv;
    }

    private static readonly AccessTools.FieldRef<ThermalStorage, int> PendingHeat =
        AccessTools.FieldRefAccess<ThermalStorage, int>("m_pendingHeat");

    private static void Sent(IoPortData __instance, ProductQuantity __0, Quantity __result)
    {
        var p = active;
        if (p == null || __0.Quantity == __result) return;
        try
        {
            var to = __instance.ConnectedTo.Value;
            int accepted = __0.Quantity.Value - __result.Value;
            // Thermal storage consumes water at discharge. Freeze the resulting
            // steam mix now so later charging cannot change the pending output.
            if (!IsSteam(__0.Product))
            {
                if (to is ThermalStorage store && store.AssignedProduct.HasValue &&
                    __0.Product == store.Prototype.ProductToCharge)
                {
                    var data = store.AssignedProduct.Value;
                    var storage = p.Get(store);
                    int remaining = store.HeatStored + PendingHeat(store);
                    storage.Pending.Resize(remaining + accepted * data.HeatConsumedPerOneOutput);
                    storage.Pending.CopyTo(storage.Pool(data.Product), accepted);
                    storage.Pending.Resize(remaining);
                }
                return;
            }
            var peer = to.Ports[__instance.ConnectedPortToken.PortIndex].ConnectedPort;
            if (!peer.HasValue) return;
            var from = peer.Value.OwnerEntity;
            var receiver = p.Get(to, __0.Product, accepted);
            var dest = to is ThermalStorage ? p.batch : receiver.Pool(__0.Product);
            var id = from.Prototype.Id.Value;
            if (id is "NuclearReactor" or "NuclearReactorT2" or "FastBreederReactor")
                dest.Add(new Origin("Nuclear", id), accepted);
            else
                p.Get(from).Pool(__0.Product).MoveTo(dest, accepted);
            if (to is ThermalStorage tank && tank.AssignedProduct.HasValue)
            {
                int charged = accepted * tank.AssignedProduct.Value.HeatCreatedPerOneInput;
                receiver.Pending.Resize(tank.HeatStored + PendingHeat(tank) - charged);
                dest.CopyTo(receiver.Pending, charged);
                dest.Resize(0);
            }
            p.transfers++;
        }
        catch (Exception e) { Fail(e); }
    }

    private static void Recipe(IEntity __0, IIndexable<ProductQuantity> __1, IIndexable<ProductQuantity> __2)
    {
        var p = active;
        if (p == null) return;
        try
        {
            Inventory? inv = null;
            string fuel = "";
            for (int i = 0; i < __1.Count; i++)
            {
                var input = __1[i];
                if (!IsSteam(input.Product))
                {
                    if (input.Product.Id != Ids.Products.Water) fuel = input.Product.Id.Value;
                    continue;
                }
                inv ??= p.Get(__0);
                inv.Pool(input.Product).MoveTo(p.batch, input.Quantity.Value);
            }
            for (int i = 0; i < __2.Count; i++)
            {
                var output = __2[i];
                if (!IsSteam(output.Product)) continue;
                var pool = p.Get(__0, output.Product, output.Quantity.Value).Pool(output.Product);
                int amount = output.Quantity.Value;
                if (inv != null) p.batch.CopyTo(pool, amount);
                else
                {
                    string id = __0.Prototype.Id.Value;
                    var origin = id switch
                    {
                        "BoilerCoal" or "BoilerGas" when fuel != "" => new Origin("Combustion", fuel),
                        "ArcFurnace" or "ArcFurnace2" or "ExhaustScrubber" or "IncinerationPlant" => new Origin("Energy recovery", id),
                        _ => new Origin("Other", id)
                    };
                    pool.Add(origin, amount);
                }
            }
            if (inv != null) p.batch.Resize(0);
        }
        catch (Exception e) { Fail(e); }
    }

    private static void Before(Turbine __instance, MechPower ___m_mechPowerToOutput, out (int Input, int Pending) __state)
        => __state = (__instance.InputBufferQuantity.Value, ___m_mechPowerToOutput.Value);

    private static void Extracted(Turbine __instance, IShaftBuffer ___m_shaftBuffer,
        MechPower ___m_mechPowerToOutput, (int Input, int Pending) __state)
    {
        var p = active;
        if (p == null) return;
        try
        {
            int consumed = __state.Input - __instance.InputBufferQuantity.Value;
            int power = __instance.PowerGeneratedLastTick.Value;
            if (consumed <= 0 && power <= 0) return;
            var inv = p.Get(__instance);
            var proto = __instance.Prototype;
            inv.Pending.Resize(__state.Pending);
            if (consumed > 0)
            {
                inv.Pool(proto.ConsumedProduct.Product).MoveTo(p.batch, consumed);
                if (proto.ProducedProduct.HasValue)
                {
                    var output = proto.ProducedProduct.Value;
                    p.batch.CopyTo(inv.Pool(output.Product), output.Quantity.Value);
                }
                p.batch.CopyTo(inv.Pending, proto.MechPowerOutput.Value * proto.RecipeDuration.Ticks, proto.Id.Value);
                p.batch.Resize(0);
            }
            if (power > 0)
            {
                var shaft = ___m_shaftBuffer.Shaft;
                var mix = p.shafts.GetOrCreateValue(shaft);
                mix.Resize(shaft.TotalAvailablePower.Value - power);
                inv.Pending.CopyTo(mix, power);
            }
            inv.Pending.Resize(___m_mechPowerToOutput.Value);
        }
        catch (Exception e) { Fail(e); }
    }

    private readonly EnergyHistory history = new();
    private double maxError, maxIslandError;

    private static void Generated(ElectricityGeneratorFromMechPower __instance, IShaftBuffer ___m_shaftBuffer, Electricity __result)
    {
        var p = active;
        if (p == null || !__result.IsPositive) return;
        try
        {
            string id = __instance.Prototype.Id.Value;
            if (!p.history.Current.TryGetValue(id, out var output)) p.history.Current.Add(id, output = new());
            p.shafts.GetOrCreateValue(___m_shaftBuffer.Shaft).CopyTo(output, __result.Value);
        }
        catch (Exception e) { Fail(e); }
    }

    private static void Finish(LystStruct<ElectricityManager.ProductionPerProto> ___m_productionStatsPerProto)
    {
        var p = active;
        if (p == null) return;
        try
        {
            double expected = 0;
            for (int i = 0; i < ___m_productionStatsPerProto.Count; i++)
            {
                var row = ___m_productionStatsPerProto[i];
                string id = row.ProducerProto.Id.Value;
                int kw = row.LastTick.Produced.Value;
                expected += kw;
                if (typeof(ElectricityGeneratorFromMechPower).IsAssignableFrom(row.ProducerProto.EntityType))
                {
                    p.history.Current.TryGetValue(id, out var measured);
                    p.maxError = Math.Max(p.maxError, Math.Abs(kw - (measured?.Amount ?? 0)));
                }
                else if (kw > 0)
                {
                    if (!p.history.Current.TryGetValue(id, out var direct)) p.history.Current.Add(id, direct = new());
                    direct.Add(id switch
                    {
                        "SolarPanel" or "SolarPanelMono" => new Origin("Solar", id),
                        "DieselGenerator" or "DieselGeneratorT2" => new Origin("Combustion", Ids.Products.Diesel.Value),
                        _ => new Origin("Other", id)
                    }, kw);
                }
            }
            double attributed = 0;
            foreach (var mix in p.history.Current.Values) attributed += mix.Amount;
            p.maxIslandError = Math.Max(p.maxIslandError, Math.Abs(expected - attributed));
            p.history.Complete();
#if DEBUG
            if (p.history.Ticks == 1 || p.history.Ticks % EnergyHistory.Week == 0 || p.history.Ticks == EnergyHistory.Month)
            {
                var report = p.history.Average(EnergyHistory.Week);
                Log.Info($"tick={p.history.Ticks} transfers={p.transfers} maxMechanicalErrorKw={p.maxError:F4} maxIslandErrorKw={p.maxIslandError:F4} avgTicks={Math.Min(EnergyHistory.Week, p.history.Ticks)} " +
                    string.Join("; ", report.Select(x => $"{x.Key.Generator}/{x.Key.Origin.Turbine}/{x.Key.Origin.Category}/{x.Key.Origin.Source}={x.Value:F2}kW")));
            }
#endif
        }
        catch (Exception e) { Fail(e); }
    }
}
