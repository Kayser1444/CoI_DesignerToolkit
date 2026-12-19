// CoI Designer Toolkit
// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Mafi;
using Mafi.Base.Prototypes.Trains;
using Mafi.Core;
using Mafi.Core.Buildings.Farms;
using Mafi.Core.Buildings.Storages.NuclearWaste;
using Mafi.Core.Entities;
using Mafi.Core.Entities.Static;
using Mafi.Core.Entities.Static.Commands;
using Mafi.Core.Factory.Machines;
using Mafi.Core.Factory.Recipes;
using Mafi.Core.Products;
using Mafi.Core.Prototypes;
using Mafi.Core.Trains;
using Mafi.Unity.Ui.Controllers.LayoutEntityPlacing;

namespace CoIDesignerToolkit;

internal sealed partial class ResearchSimulation
{
    // The cursor creates fresh config objects for the click. Quick replace can
    // split a batch and farmland preparation can rebuild it later using those
    // same configs. Keep the click's locks out of serialized commands and saves.
    private static readonly ConditionalWeakTable<EntityConfigData, HashSet<IProto>> s_defaults = new();

    private static BatchCreateStaticEntitiesCmd CaptureDefaults(BatchCreateStaticEntitiesCmd command, StaticEntityMassPlacer placer)
    {
        if (Active is { } sim && sim.m_blueprintPlacer == placer &&
            (!command.ApplyConfiguration || sim.Suppressed(IdsCore.Technology.CropRotation)))
        {
            foreach (var config in command.ConfigData) s_defaults.Add(config, sim.m_locked);
        }
        return command;
    }

    // Every config from a click has the same restrictions, even when only
    // the tail of that click is issued as a separate construction command.
    private static HashSet<IProto>? PlacementLocks(BatchCreateStaticEntitiesCmd command) =>
        !command.ConfigData.IsEmpty && s_defaults.TryGetValue(command.ConfigData[0], out var locked) ? locked : null;

    // Only new entities reach TryCreateEntity. Vanilla still controls whether
    // saved settings are applied and leaves existing entities alone on bare paste.
    private static void ApplyDefaults(BatchCreateStaticEntitiesCmd __instance, bool __result, StaticEntity resultEntity)
    {
        if (!__result || PlacementLocks(__instance) is not { } locked) return;
        switch (resultEntity)
        {
            case Farm farm when farm.Context.ProtosDb.TryGetProto<Proto>(IdsCore.Technology.CropRotation, out var rotation)
                && locked.Contains(rotation):
                var initial = farm.Context.UnlockedProtosDb.AllUnlocked<CropProto>()
                    .FirstOrDefault(c => c.PlantByDefault && !locked.Contains(c));
                if (initial != null) farm.AssignCropToSlot(initial, 0);
                break;
            case Machine machine when !__instance.ApplyConfiguration:
                var recipes = DefaultRecipes(machine.Prototype, locked);
                if (recipes != null)
                {
                    machine.ClearAssignedRecipes();
                    if (recipes.Count > 0) machine.AssignRecipes(recipes);
                }
                break;
            case TrainStationFuel station when !__instance.ApplyConfiguration && station.Prototype.AllowedFuels.Count > 1:
                station.AssignFuel(DefaultFuel(station, locked));
                break;
            case NuclearWasteStorage store when !__instance.ApplyConfiguration:
                var products = store.Prototype.StorableProducts
                    .Where(p => p.IsUnlockedAndAvailable && !locked.Contains(p)).Take(2).ToArray();
                if (products.Length == 1) store.TryAssignProduct(products[0]);
                else if (store.StoredProduct.HasValue) store.ClearAssignedProduct();
                break;
        }
    }

    // Vanilla starts with all supported recipes for some machines, and only
    // auto-selects a recipe on other machines if there is exactly one choice.
    private static List<RecipeProto>? DefaultRecipes(MachineProto machine, HashSet<IProto> locked)
    {
        if (!machine.Recipes.Any(r => locked.Contains(r))) return null;
        var available = new List<RecipeProto>();
        foreach (var recipe in machine.Recipes)
            if (recipe.IsUnlockedAndAvailable && !locked.Contains(recipe)) available.Add(recipe);
        if (!machine.UseAllRecipesAtStartOrAfterUnlock && available.Count != 1) available.Clear();
        return available;
    }

    private static TrainStationFuelProto.FuelDefinition? DefaultFuel(TrainStationFuel station, HashSet<IProto> locked)
    {
        bool Usable(ProductProto product) => product.IsUnlockedAndAvailable && !locked.Contains(product) &&
            station.Context.ProtosDb.All<LocomotiveProto>().Any(loco => loco.IsUnlockedAndAvailable && !locked.Contains(loco) &&
                loco.LocomotiveFuelTankProto.ValueOrNull is { } tank &&
                (tank.PrimaryProduct == product || tank.SecondaryProduct == product));

        TrainStationFuelProto.FuelDefinition? selected = null;
        foreach (var fuel in station.Prototype.AllowedFuels)
        {
            if (!Usable(fuel.PrimaryProduct.Product) || (fuel.SecondaryProduct is { } other && !Usable(other.Product))) continue;
            if (selected != null) return null;
            selected = fuel;
        }
        return selected;
    }
}
