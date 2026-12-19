// CoI Designer Toolkit
// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
using System.Collections.Generic;
using System.Reflection;
using Mafi;
using Mafi.Collections;
using Mafi.Collections.ImmutableCollections;
using Mafi.Collections.ReadonlyCollections;
using Mafi.Core;
using Mafi.Core.Buildings.Cargo.Modules;
using Mafi.Core.Buildings.Farms;
using Mafi.Core.Buildings.OreSorting;
using Mafi.Core.Entities;
using Mafi.Core.Factory.Machines;
using Mafi.Core.Factory.Recipes;
using Mafi.Core.Products;
using Mafi.Core.Prototypes;
using Mafi.Core.Research;
using Mafi.Core.UnlockingTree;
using Mafi.Core.Vehicles;
using Mafi.Unity.InputControl;

namespace CoIDesignerToolkit;

/// <summary>Per-world restrictions for blueprint copies. Never lock a real proto or change the research queue.</summary>
internal sealed partial class ResearchSimulation
{
    private static ResearchSimulation? s_current;
    private static ResearchSimulation? Active =>
        DesignerToolkitSettings.IsSandbox && s_current?.m_disabled.Count > 0 ? s_current : null;

    private readonly ResearchManager m_research;
    private readonly ConfigSerializationContext m_context;
    private readonly HashSet<ResearchNode> m_selected = new();
    private readonly HashSet<ResearchNode> m_disabled = new();
    // A scheduled placement retains the set that was current when the player clicked.
    // Never mutate it after Rebuild returns.
    private HashSet<IProto> m_locked = new();
    private int m_completedCount;
    private int m_revision;

    private ResearchSimulation(ResearchManager research, ConfigSerializationContext context)
    {
        m_research = research;
        m_context = context;
    }

    internal static void Initialize(DependencyResolver resolver) =>
        s_current = new ResearchSimulation(resolver.Resolve<ResearchManager>(), resolver.Resolve<ConfigSerializationContext>());

    internal static void Dispose() => s_current = null;

    internal static void RefreshResearch(GameTime time)
    {
        // A newly completed alternate prerequisite or shared unlock can restore an item.
        if (Active is { } sim && sim.m_completedCount != sim.m_research.ResearchedNodes.Count)
            sim.Rebuild();
    }

    private enum SuppressionAction { Hidden, Suppress, Restore, Prerequisite }

    private SuppressionAction ActionFor(ResearchNode? node)
    {
        if (!DesignerToolkitSettings.IsSandbox || node?.State != ResearchNodeState.Researched || node.CanBeDequeued)
            return SuppressionAction.Hidden;
        if (m_selected.Contains(node)) return SuppressionAction.Restore;
        return m_disabled.Contains(node) ? SuppressionAction.Prerequisite : SuppressionAction.Suppress;
    }

    private void Toggle(ResearchNode node)
    {
        switch (ActionFor(node))
        {
            case SuppressionAction.Suppress: m_selected.Add(node); break;
            case SuppressionAction.Restore: m_selected.Remove(node); break;
            default: return;
        }
        Rebuild();
    }

    private void Reset()
    {
        m_selected.Clear();
        Rebuild();
    }

    private void Rebuild()
    {
        m_revision++;
        m_completedCount = m_research.ResearchedNodes.Count;
        m_disabled.Clear();
        m_locked = new HashSet<IProto>();
        if (m_selected.Count == 0) return;

        m_disabled.UnionWith(m_selected);
        var pending = new Queue<ResearchNode>(m_selected);
        while (pending.Count > 0)
        {
            foreach (ResearchNode child in pending.Dequeue().Children)
            {
                if (child.TimesResearched == 0 || m_disabled.Contains(child)) continue;
                if (child.AnyParentCanUnlock && child.Parents.Any(p => p.TimesResearched > 0 && !m_disabled.Contains(p)))
                    continue;
                m_disabled.Add(child);
                pending.Enqueue(child);
            }
        }

        // Recipes often share their input/output products with other research. Only
        // suppress grants for which no remaining completed technology provides access.
        var retained = new HashSet<IProto>();
        foreach (ResearchNode node in m_research.AllNodes)
        {
            if (node.TimesResearched == 0) continue;
            var grants = m_disabled.Contains(node) ? m_locked : retained;
            foreach (var unit in node.Units)
            {
                if (unit is not IProtoUnlock unlock) continue;
                foreach (var proto in unlock.UnlockedProtos) grants.Add(proto);
                // Vanilla's unlock helper omits this machine if it is already unlocked.
                if (unit is RecipeUnlock { EnsureMachineIsUnlocked: true } recipe)
                    grants.Add(recipe.MachineProto);
            }
        }
        m_locked.ExceptWith(retained);
    }

    private static bool IsLocked(Proto proto) =>
        proto.IsLockedOrUnavailable || Active?.m_locked.Contains(proto) == true;

    private static Option<Proto> Downgrade(UnlockedProtosDbForUi db, IProto proto)
    {
        var tier = db.GetNearestUnlockedDowngradeFor(proto);
        while (tier.HasValue && Active?.m_locked.Contains(tier.Value) == true)
            tier = db.GetNearestUnlockedDowngradeFor(tier.Value);
        return tier;
    }

    private static IIndexable<EntityConfigData> ForPlacement(IIndexable<EntityConfigData> source, UnlockedProtosDbForUi db)
    {
        if (Active is not { } sim) return source;
        var items = new Lyst<EntityConfigData>(source.Count);
        foreach (var item in source)
        {
            if (item.Prototype.ValueOrNull is not Proto proto) continue;
            EntityConfigData copy;
            if (IsLocked(proto))
            {
                var tier = Downgrade(db, proto);
                if (tier.IsNone) continue;
                copy = item.CreateCopyWithNewProto(tier.Value);
            }
            else
                copy = item.CreateCopy();

            sim.FilterConfig(copy);
            items.Add(copy);
        }
        return items;
    }

    // Machine.ApplyConfig uses even locked recipes as hints. Microchip stages, for
    // example, have different IDs and quantities per tier. Restrict the destination
    // candidates before matching so a suppressed exact match cannot hide a valid one.
    private ImmutableArray<RecipeProto> MatchRecipes(MachineProto machine, ImmutableArray<RecipeProto> saved)
    {
        var candidates = new Lyst<RecipeProto>(machine.Recipes.Count);
        foreach (var recipe in machine.Recipes)
            if (!IsLocked(recipe)) candidates.Add(recipe);

        var assigned = new Lyst<RecipeProto>(saved.Length);
        foreach (var source in saved)
            if (!source.IsNotAvailable && RecipeMatcher.Match(source, candidates).ValueOrNull is { } match)
                assigned.AddIfNotPresent(match);
        return assigned.ToImmutableArray();
    }

    private static class RecipeMatcher
    {
        internal delegate Option<RecipeProto> Matcher(RecipeProto source, IIndexable<RecipeProto> candidates);
        private delegate Option<RecipeProto> MatcherWithLocks(RecipeProto source, IIndexable<RecipeProto> candidates, bool unlockedOnly);
        internal static readonly Matcher Match = Bind();

        // 0.8.9 added unlockedOnly. Bind once and let the running game score matches.
        private static Matcher Bind()
        {
            var method = typeof(MachineUtils).GetMethod(nameof(MachineUtils.GetBestRecipeMatch),
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)!;
            if (method.GetParameters().Length == 2) return (Matcher)method.CreateDelegate(typeof(Matcher));
            var match = (MatcherWithLocks)method.CreateDelegate(typeof(MatcherWithLocks));
            return (source, candidates) => match(source, candidates, unlockedOnly: true);
        }
    }

    // These config readers normally consult real unlocks when the placement is applied.
    // Remove simulated locks from the copy before handing it to the game.
    private void FilterConfig(EntityConfigData copy)
    {
        // Keep the indices of empty crop and fuel slots. Vanilla ignores the whole
        // saved schedule before rotation, leaving the new farm's initial crop intact.
        if (copy.GetCropSchedule() is { } crops)
        {
            if (Suppressed(IdsCore.Technology.CropRotation)) copy.SetCropSchedule(null);
            else copy.SetCropSchedule(crops.Map(FilterSlot));
        }
        if (copy.GetOptionProtoArray<ProductProto>("AssignedFuel", unlockedOnly: true) is { } fuel)
            copy.SetOptionProtoArray<ProductProto>("AssignedFuel", fuel.Map(FilterSlot));
        if (copy.GetProtoArray<VehicleGroupProto>("AllowedTruckGroups", unlockedOnly: true) is { } groups)
            copy.SetProtoArray<VehicleGroupProto>("AllowedTruckGroups", groups.Filter(g => !m_locked.Contains(g)));
        if (copy.GetInt("ComputingBoostStep") > 0 && Suppressed(IdsCore.Products.Computing))
            copy.SetInt("ComputingBoostStep", 0);

        if (copy.Prototype.ValueOrNull is MachineProto machine &&
            copy.GetProtoArray<RecipeProto>("Recipes", unlockedOnly: false) is { } saved)
            copy.Recipes = MatchRecipes(machine, saved);
        else if (copy.Recipes is { } recipes)
            copy.Recipes = recipes.Filter(r => !m_locked.Contains(r));
        if (copy.AssignedProducts is { } products)
            copy.AssignedProducts = products.Filter(p => !m_locked.Contains(p));
        if (copy.AllowedProducts is { } allowed)
            copy.AllowedProducts = allowed.Filter(p => !m_locked.Contains(p.Value));
        if (copy.AssignedVehicles is { } vehicles)
            copy.AssignedVehicles = vehicles.Filter(v => !m_locked.Contains(v));
        if (copy.GetProductsToNotify() is { } notifications)
            copy.SetProductsToNotify(notifications.Filter(p => !m_locked.Contains(p)));
        if (copy.GetProductAssignedToDepotModule().ValueOrNull is { } cargo && m_locked.Contains(cargo))
            copy.SetProductAssignedToDepotModule(Option.None);
        if (copy.GetContractAssigned().ValueOrNull is { } contract && m_locked.Contains(contract))
            copy.SetContractAssigned(Option.None);
    }

    private bool Suppressed(Proto.ID id) =>
        m_context.ProtosDb.TryGetProto<Proto>(id, out var proto) && m_locked.Contains(proto);

    private Option<T> FilterSlot<T>(Option<T> slot) where T : Proto =>
        slot.HasValue && m_locked.Contains(slot.Value) ? Option.None : slot;
}
