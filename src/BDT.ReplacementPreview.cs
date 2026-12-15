// CoI Designer Toolkit
// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using Mafi;
using Mafi.Collections;
using Mafi.Collections.ImmutableCollections;
using Mafi.Core;
using Mafi.Core.Entities;
using Mafi.Core.Entities.Static;
using Mafi.Core.Entities.Static.Commands;
using Mafi.Core.Entities.Static.Layout;
using Mafi.Core.Factory.Lifts;
using Mafi.Core.Factory.Sorters;
using Mafi.Core.Factory.Transports;
using Mafi.Core.Factory.Zippers;
using Mafi.Core.Ports;
using Mafi.Core.Ports.Io;
using Mafi.Core.Prototypes;
using Mafi.Core.Terrain;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Mafi.Core.Input;
using Mafi.Core.Entities.Validators;
using Mafi.Unity.InputControl;
using Mafi.Unity;
using Mafi.Unity.InputControl.Factory;
using Mafi.Unity.Ports.Io;
using Mafi.Unity.Ui.Controllers.LayoutEntityPlacing;
using Mafi.Unity.Utils;
using Site = System.ValueTuple<Mafi.Core.Entities.Static.Layout.ILayoutEntityProto, Mafi.Core.TileTransform>;
using Edge = System.ValueTuple<Mafi.Tile3i, Mafi.Tile3i>;
using Prediction = CoIDesignerToolkit.BuildingMoveOrders.Prediction;
using Replacement = CoIDesignerToolkit.BuildingMoveOrders.Replacement;

namespace CoIDesignerToolkit;

internal static partial class CompletedBuildingCut
{
    private sealed class Stamp
    {
        public readonly Guid Id = Guid.NewGuid();
        public bool Shift;
    }
    private sealed class Origin { public bool Blueprint; }
    private static readonly ConditionalWeakTable<IInputCommand, Stamp> s_stamps = new();
    private static readonly ConditionalWeakTable<StaticEntityMassPlacer, Origin> s_origin = new();
    [ThreadStatic] private static Stamp? s_stamp;
    [ThreadStatic] private static ShortcutsManager? s_shortcuts;

    private sealed class Snapshot
    {
        public readonly List<(LayoutEntityPreview Preview, Site Site)> Items = new();
        public bool Blueprint;
    }

    private sealed class Forecast
    {
        public readonly Snapshot Input;
        public readonly List<Replacement> Groups;
        public readonly Dictionary<Site, Replacement> BySite = new();
        public readonly Dictionary<Edge, Prediction> Icons = new();
        public Forecast(Snapshot input, List<Replacement> groups)
        {
            Input = input;
            Groups = groups;
            foreach (var group in groups)
            {
                foreach (var site in group.Sites) BySite[site] = group;
                foreach (var pair in group.Icons) Icons[pair.Key] = pair.Value;
            }
        }
    }

    private static volatile Snapshot? s_input;
    private static volatile Forecast? s_forecast;
    private static StaticEntityMassPlacer? s_owner;
    private static int s_refresh;
    private static readonly AccessTools.FieldRef<LayoutEntityPreview, int> Processed =
        AccessTools.FieldRefAccess<LayoutEntityPreview, int>("m_simProcessedVersion");

    private static void PatchReplacementPreviews(Harmony harmony)
    {
        harmony.Patch(AccessTools.DeclaredMethod(MassPlacer, nameof(StaticEntityMassPlacer.InputUpdate)),
            prefix: Patch(nameof(BeginStamp)), postfix: Patch(nameof(CapturePlacement)), finalizer: Patch(nameof(EndStamp)));
        harmony.Patch(AccessTools.DeclaredMethod(MassPlacer, nameof(StaticEntityMassPlacer.SetEntitiesToClone)),
            postfix: Patch(nameof(CloneOrigin)));
        harmony.Patch(AccessTools.DeclaredMethod(MassPlacer, nameof(StaticEntityMassPlacer.SetLayoutEntityToPlace)),
            postfix: Patch(nameof(DirectOrigin)));
        harmony.Patch(AccessTools.DeclaredMethod(MassPlacer, nameof(StaticEntityMassPlacer.Deactivate)),
            prefix: Patch(nameof(EndPlacement)));
        var lift = MassPlacer.Assembly.GetType("Mafi.Unity.Ui.Controllers.LayoutEntityPlacing.LiftPlacementHelper",true);
        harmony.Patch(AccessTools.DeclaredMethod(lift, "InputUpdate"), transpiler: Patch(nameof(TagLiftCommands)));
        harmony.Patch(AccessTools.DeclaredMethod(typeof(LayoutEntityPreviewManager), "simUpdate"), prefix: Patch(nameof(UpdatePrediction)));
        harmony.Patch(AccessTools.DeclaredMethod(typeof(LayoutEntityPreview), "SimUpdate"), postfix: Patch(nameof(CheckIdentity)));
        harmony.Patch(AccessTools.DeclaredMethod(typeof(PortPreview), "SyncUpdate"), postfix: Patch(nameof(ColorPort)));
        harmony.Patch(AccessTools.DeclaredMethod(typeof(PortPreview), "DestroyAndReturnToPool"), prefix: Patch(nameof(ForgetIcon)));
        harmony.Patch(AccessTools.DeclaredMethod(typeof(MiniZipperValidator), "CanAdd"), postfix: Patch(nameof(CheckConnector)));
    }

    private static void CheckConnector(LayoutEntityAddRequest addRequest, ref EntityValidationResult __result)
    {
        // Vanilla's connector validator checks current occupancy separately from the collision filter.
        if (BuildingMoveOrders.s_previewIgnored is { } ignore && addRequest.Proto is MiniZipperProto
            && s_orders != null && s_orders.CoveredConnectorTile(addRequest.Transform.Position, ignore))
            __result = EntityValidationResult.Success;
    }

    private static void DirectOrigin(StaticEntityMassPlacer __instance) => s_origin.GetOrCreateValue(__instance).Blueprint = false;
    private static void CloneOrigin(StaticEntityMassPlacer __instance, bool isHeightNormalizedToZero,
        Mafi.Collections.ReadonlyCollections.IIndexable<EntityConfigData> configs) =>
        s_origin.GetOrCreateValue(__instance).Blueprint = configs.Count > 1 || isHeightNormalizedToZero;

    private static void BeginStamp(ShortcutsManager ___m_shortcutsManager) => s_shortcuts = ___m_shortcutsManager;
    private static void EndStamp()
    {
        s_stamp = null;
        s_shortcuts = null;
    }
    public static Guid PasteId(IInputCommand command) => s_stamps.TryGetValue(command, out var stamp) ? stamp.Id : Guid.Empty;

    private static IEnumerable<CodeInstruction> TagLiftCommands(IEnumerable<CodeInstruction> instructions)
    {
        var code = instructions.ToList();
        TagPlacementCommands(code);
        return code;
    }

    private static void TagPlacementCommands(List<CodeInstruction> code)
    {
        var schedule = AccessTools.Method(typeof(IInputScheduler), nameof(IInputScheduler.ScheduleInputCmd));
        var tag = AccessTools.Method(typeof(CompletedBuildingCut), nameof(TagCommand));
        for (int i = code.Count-1; i >= 0; i--)
            if (code[i].operand is MethodInfo method && method.IsGenericMethod && method.GetGenericMethodDefinition() == schedule)
                code.Insert(i, new CodeInstruction(OpCodes.Call, tag.MakeGenericMethod(method.GetGenericArguments())).MoveLabelsFrom(code[i]));
    }

    private static T TagCommand<T>(T cmd) where T : IInputCommand
    {
        if (s_shortcuts == null) return cmd;
        var stamp = s_stamp ??= new Stamp { Shift = s_shortcuts.IsOn(Shortcuts.PlaceMultiple) };
        s_stamps.Add(cmd, stamp);
        if (cmd is BatchCreateStaticEntitiesCmd batch && s_forecast is { } view && view.Input == s_input && view.Groups.Count > 0
            && DesignerToolkitSettings.QuickReplaceEnabled)
            s_replacements.Add(batch, new BuildingMoveOrders.Paste(view.Groups, view.Input.Blueprint, stamp.Shift));
        return cmd;
    }

    private static void EndPlacement(StaticEntityMassPlacer __instance)
    {
        if (__instance == s_owner) ClearPrediction();
    }

    private static void ClearPrediction()
    {
        s_owner = null;
        s_input = null;
        s_forecast = null;
        DrawOrphans(null);
    }

    private static void CapturePlacement(StaticEntityMassPlacer __instance, bool ___m_isInRemovalMode)
    {
        if (!__instance.IsActive || ___m_isInRemovalMode || __instance == s_activePlacer || !DesignerToolkitSettings.QuickReplaceEnabled)
        {
            EndPlacement(__instance);
            return;
        }
        var entries = GetPreviews(__instance);
        var previous = s_input;
        bool blueprint = s_origin.GetOrCreateValue(__instance).Blueprint;
        int n = 0;
        bool same = s_owner == __instance && previous != null && previous.Blueprint == blueprint;
        foreach (var entry in entries)
        {
            if (entry.Key is not LayoutEntityPreview p || p.IsDestroyed || !BuildingMoveOrders.SupportsReplacement(p.LayoutEntityProto)) continue;
            if (same && (previous!.Items.Count <= n || previous.Items[n].Preview != p ||
                previous.Items[n].Site.Item1 != p.LayoutEntityProto || previous.Items[n].Site.Item2 != p.Transform)) same = false;
            n++;
        }
        if (n == 0) { EndPlacement(__instance); return; }
        if (!same || previous!.Items.Count != n)
        {
            var next = new Snapshot { Blueprint = blueprint };
            foreach (var entry in entries)
                if (entry.Key is LayoutEntityPreview p && !p.IsDestroyed && BuildingMoveOrders.SupportsReplacement(p.LayoutEntityProto))
                    next.Items.Add((p,(p.LayoutEntityProto,p.Transform)));
            s_owner = __instance;
            s_input = next;
        }
        DrawOrphans(s_forecast?.Input == s_input ? s_forecast : null);
    }

    // Only the simulation thread reads occupancy and live ports. Coalesce cursor motion and
    // refresh stationary previews periodically to notice neighboring construction changes.
    private static void UpdatePrediction()
    {
        if (s_input is not { } input || s_orders == null) return;
        int now = Environment.TickCount;
        int elapsed = unchecked(now - s_refresh);
        var previous = s_forecast;
        if (previous != null && elapsed >= 0 && elapsed < (previous.Input == input ? 250 : 45)) return;
        s_refresh = now;
        var view = new Forecast(input, s_orders.PlanGroups(input.Items.Select(x=>x.Site),input.Blueprint));
        if (s_input != input) return;
        s_forecast = view;
        foreach (var item in input.Items)
            if (!item.Preview.IsDestroyed) Processed(item.Preview) = -1;
    }

    private static Replacement? PredictionFor(LayoutEntityPreview preview, LayoutEntityAddRequest request) =>
        s_forecast is { } view && view.Input == s_input && view.BySite.TryGetValue((request.Proto, request.Transform), out var group) ? group : null;

    private static EntityValidationResult GroupValidation(Replacement group) => group.Valid
        ? EntityValidationResult.Success : EntityValidationResult.CreateError(BdtLocalization.MoveDestinationBlocked.AsFormatted);

    private static void CheckIdentity(LayoutEntityPreview __instance, ref bool ___m_isResultIdentityOnSim,
        ref ReplacementStatus ___m_replacementStatusOnSim, ref EntityValidationResult? ___m_lastValidationResultOnSim)
    {
        if ((!___m_isResultIdentityOnSim && !___m_replacementStatusOnSim.HasValue)
            || !___m_lastValidationResultOnSim.HasValue || s_forecast is not { } view || view.Input != s_input
            || !view.BySite.TryGetValue((__instance.LayoutEntityProto, __instance.Transform), out var group)) return;
        // Keep the entire group in one batch, including identities that vanilla would route to a separate upgrade.
        ___m_replacementStatusOnSim = ReplacementStatus.None;
        ___m_isResultIdentityOnSim &= group.Valid;
        ___m_lastValidationResultOnSim = GroupValidation(group);
    }
    private static IoPortsRenderer? s_renderer;
    private static Forecast? s_drawn;
    private static readonly List<(uint Id, PortHighlightData Data)> s_marks = new();
    private static readonly Dictionary<PortPreview, (Prediction Kind, PortHighlightData Mark)> s_colored = new();
    private static class PortIcons
    {
        private static readonly ColorRgba PendingBlue = new ColorRgba(48, 120, 255);
        internal static PortHighlightSpec Plug(Prediction kind)
        {
            if (kind == Prediction.Blocked)
                return new PortHighlightSpec(IoPortsRenderer.HIGHLIGHT_ERR, null, IoPortsRenderer.ICON_PORT_CAN_NOT_CONNECT);
            var icon = IoPortsRenderer.ICON_PORT_CAN_CONNECT;
            return kind == Prediction.Pending
                ? new PortHighlightSpec(PendingBlue, null, icon)
                : new PortHighlightSpec(IoPortsRenderer.HIGHLIGHT_OK, null, icon);
        }

        // MultiIconSpec equality ignores color. Always populate the game's cache with
        // vanilla green. IconProvider assigns the cached material on each pool checkout.
        private static UnityEngine.Material? s_pending;

        internal static void TintPending(UnityEngine.GameObject icon)
        {
            var renderer = icon.GetComponent<UnityEngine.MeshRenderer>();
            if (s_pending == null)
                s_pending = new UnityEngine.Material(renderer.sharedMaterial) { color = PendingBlue.ToColor() };
            renderer.sharedMaterial = s_pending;
        }

        internal static void Dispose()
        {
            if (s_pending != null) UnityEngine.Object.Destroy(s_pending);
            s_pending = null;
        }
    }

    private static void ForgetIcon(PortPreview __instance) => s_colored.Remove(__instance);

    private static void ColorPort(PortPreview __instance, IoPortsRenderer ___m_portsRenderer, uint ___m_shownPortId,
        IoPortType ___m_type, MultiIconSpec? ___m_defaultIconSpec,
        Tile3i ___m_position, Direction903d ___m_direction, ref PortHighlightData? ___m_shownHighlightData, ref int ___m_simProcessedVersion)
    {
        if (s_forecast == null && s_colored.Count == 0) return;
        var edge = (___m_position, ___m_position + ___m_direction.ToTileDirection());
        if (s_forecast is not { } view || view.Input != s_input || !view.Icons.TryGetValue(edge,out var kind))
        {
            if (s_colored.Remove(__instance)) ___m_simProcessedVersion = -1;
            return;
        }
        if (s_colored.TryGetValue(__instance,out var old) && old.Kind == kind
            && ___m_shownHighlightData is { } current && old.Mark.Equals(current)) return;
        if (___m_shownHighlightData is { } previous) ___m_portsRenderer.RemovePortVisualHighlight(previous);
        var mark = ___m_portsRenderer.HighlightPortVisual(___m_shownPortId, kind == Prediction.None
            ? new PortHighlightSpec(null, new ArrowSpec(___m_type), ___m_defaultIconSpec) : PortIcons.Plug(kind));
        if (kind == Prediction.Pending && mark.IconGo.HasValue)
            PortIcons.TintPending(mark.IconGo.Value);
        ___m_shownHighlightData = mark;
        s_colored[__instance] = (kind,mark);
    }

    private static void DrawOrphans(Forecast? view)
    {
        if (view == s_drawn || s_renderer == null) return;
        foreach (var mark in s_marks)
        {
            s_renderer.RemovePortVisualHighlight(mark.Data);
            s_renderer.HidePortImmediate(mark.Id);
        }
        s_marks.Clear();
        s_drawn = view;
        if (view == null) return;
        foreach (var group in view.Groups)
        {
            foreach (var port in group.Orphans) Mark(port.Position, port.Direction, port.ShapePrototype);
            foreach (var end in group.MissingEnds) Mark(end.At, end.Direction, end.Shape);
        }
        void Mark(Tile3i at, Direction903d direction, IoPortShapeProto shape)
        {
            var id = s_renderer!.ShowPortImmediate(new IoPortVisual(at, direction, shape, true, IoPortsRenderer.HIGHLIGHT_ERR));
            s_marks.Add((id,s_renderer.HighlightPortVisual(id, PortIcons.Plug(Prediction.Blocked))));
        }
    }
}
