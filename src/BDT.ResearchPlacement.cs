// CoI Designer Toolkit
// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Mafi;
using Mafi.Collections.ImmutableCollections;
using Mafi.Collections.ReadonlyCollections;
using Mafi.Core.Entities;
using Mafi.Core.Entities.Static.Commands;
using Mafi.Core.Prototypes;
using Mafi.Core.Terrain;
using Mafi.Core.Terrain.Surfaces;
using Mafi.Unity.InputControl;
using Mafi.Unity.Ui.Controllers.LayoutEntityPlacing;

namespace CoIDesignerToolkit;

internal sealed partial class ResearchSimulation
{
    private StaticEntityMassPlacer? m_blueprintPlacer;

    private static void PatchPlacer(Harmony harmony)
    {
        static HarmonyMethod Patch(string name) => new(typeof(ResearchSimulation), name);
        var placer = typeof(StaticEntityMassPlacer);
        harmony.Patch(AccessTools.DeclaredMethod(placer, nameof(StaticEntityMassPlacer.SetEntitiesToClone)),
            prefix: Patch(nameof(PreparePlacement)));
        harmony.Patch(AccessTools.DeclaredMethod(placer, nameof(StaticEntityMassPlacer.Deactivate)),
            prefix: Patch(nameof(EndPlacement)));
        harmony.Patch(AccessTools.DeclaredMethod(placer, nameof(StaticEntityMassPlacer.InputUpdate)),
            transpiler: Patch(nameof(GuardPlacement)));
        harmony.Patch(AccessTools.DeclaredMethod(typeof(BatchCreateStaticEntitiesCmd), nameof(BatchCreateStaticEntitiesCmd.TryCreateEntity)),
            postfix: Patch(nameof(ApplyDefaults)));
    }

    // Only blueprint placement (including a folder and its history entries) uses
    // both normalized heights and optional settings. World copies and cuts do not.
    private static bool IsBlueprint(bool normalized, StaticEntityMassPlacer.ApplyConfigMode mode, bool removal) =>
        normalized && mode == StaticEntityMassPlacer.ApplyConfigMode.ApplyIfNotDisabled && !removal;

    private static bool PreparePlacement(StaticEntityMassPlacer __instance,
        ref IIndexable<EntityConfigData> configs, ref ImmutableArray<TileSurfaceCopyPasteData> surfaces,
        ref ImmutableArray<TileSurfaceCopyPasteData> decals, StaticEntityMassPlacer.ApplyConfigMode configApplyMode,
        bool isHeightNormalizedToZero, ref bool skipAddToHistory, bool removalMode)
    {
        if (s_current is not { } sim || !__instance.IsActive) return true;
        EndPlacement(__instance);
        if (!IsBlueprint(isHeightNormalizedToZero, configApplyMode, removalMode)) return true;
        sim.m_blueprintPlacer = __instance;
        if (Active == null) return true;

        // Vanilla has already resolved the library filters and world tile IDs.
        // Store those original inputs once. Ctrl+V and history navigation must
        // recalculate against today's restrictions, including after Restore all.
        var projected = ForPlacement(configs, __instance.m_context.UnlockedProtosDbForUi);
        var ground = surfaces.Filter(t => !IsLocked(t.SurfaceData.SurfaceSlimId.AsProtoOrPhantom(sim.m_context.TileSurfacesSlimIdManager)));
        var markings = decals.Filter(t => !IsLocked(t.SurfaceData.DecalSlimId.AsProtoOrPhantom(sim.m_context.TileSurfaceDecalsSlimIdManager)));
        if (projected.Count == 0 && ground.IsEmpty && markings.IsEmpty)
        {
            __instance.Deactivate();
            return false;
        }
        if (!skipAddToHistory)
        {
            __instance.m_historyController.Value.AddToHistory(new EntityPlacementHistoryEntry(
                configs.ToImmutableArray(x => x.CreateCopy()), surfaces, decals, configApplyMode, isHeightNormalizedToZero,
                __instance.m_historyController.Value.SerializationContext));
            skipAddToHistory = true;
        }
        configs = projected;
        surfaces = ground;
        decals = markings;
        return true;
    }

    private static void EndPlacement(StaticEntityMassPlacer __instance)
    {
        if (s_current is { } sim && sim.m_blueprintPlacer == __instance) sim.m_blueprintPlacer = null;
    }

    // Restrict only the tier switches in this cursor. The shared UI unlock DB
    // remains accurate for toolbar placement, normal copies and other tools.
    private static bool CanSwitchTier(UnlockedProtosDbForUi db, IProto target, StaticEntityMassPlacer placer) =>
        db.IsUnlocked(target) && !(Active is { } sim && sim.m_blueprintPlacer == placer && sim.m_locked.Contains(target));

    private static IEnumerable<CodeInstruction> GuardPlacement(IEnumerable<CodeInstruction> instructions)
    {
        var unlocked = AccessTools.DeclaredMethod(typeof(UnlockedProtosDbForUi), nameof(UnlockedProtosDbForUi.IsUnlocked));
        var switchTier = AccessTools.DeclaredMethod(typeof(ResearchSimulation), nameof(CanSwitchTier));
        var capture = AccessTools.DeclaredMethod(typeof(ResearchSimulation), nameof(CaptureDefaults));
        int switches = 0, batches = 0;
        foreach (var instruction in instructions)
        {
            if (instruction.Calls(unlocked))
            {
                yield return new CodeInstruction(OpCodes.Ldarg_0).MoveLabelsFrom(instruction);
                yield return new CodeInstruction(OpCodes.Call, switchTier);
                switches++;
                continue;
            }
            yield return instruction;
            if (instruction.opcode == OpCodes.Newobj && instruction.operand is ConstructorInfo ctor &&
                ctor.DeclaringType == typeof(BatchCreateStaticEntitiesCmd))
            {
                yield return new CodeInstruction(OpCodes.Ldarg_0);
                yield return new CodeInstruction(OpCodes.Call, capture);
                batches++;
            }
        }
        if (switches != 2 || batches != 1)
            throw new InvalidOperationException($"Unexpected placement code ({switches} tier checks, {batches} batches).");
    }
}
