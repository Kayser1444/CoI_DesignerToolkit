// CoI Designer Toolkit
// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using CoI.AutoHelpers.Logging;
using HarmonyLib;
using Mafi;
using Mafi.Core.Entities.Blueprints;
using Mafi.Core.Prototypes;
using Mafi.Core.Research;
using Mafi.Core.Syncers;
using Mafi.Unity.InputControl;
using Mafi.Unity.Ui.Blueprints;
using Mafi.Unity.Ui.Research;
using Mafi.Unity.UiToolkit;
using Mafi.Unity.UiToolkit.Component;
using Mafi.Unity.UiToolkit.Library;
using L = CoIDesignerToolkit.BdtLocalization;
using UI = UnityEngine.UIElements;

namespace CoIDesignerToolkit;

internal sealed partial class ResearchSimulation
{
    private static readonly ModLogger s_log = new("BDT.Research");

    internal static void ApplyPatches(Harmony harmony)
    {
        static HarmonyMethod Patch(string name) => new(typeof(ResearchSimulation), name);
        static System.Reflection.ConstructorInfo Constructor(Type type) =>
            AccessTools.GetDeclaredConstructors(type).Single(c => !c.IsStatic);
        try
        {
            PatchPlacer(harmony);
            harmony.Patch(AccessTools.DeclaredMethod(typeof(BlueprintContentSummary), "Value"),
                transpiler: Patch(nameof(SimulateLocks)));
            harmony.Patch(AccessTools.DeclaredMethod(typeof(BlueprintsLibraryTab.BlueprintTile), "SetData"),
                transpiler: Patch(nameof(SimulateLocks)));
            harmony.Patch(AccessTools.DeclaredMethod(typeof(BlueprintsLibraryTab.BlueprintFolderTile), "SetData"),
                transpiler: Patch(nameof(SimulateLocks)));
            harmony.Patch(Constructor(typeof(BlueprintsWindow)), postfix: Patch(nameof(AttachBlueprintStatus)));
            harmony.Patch(Constructor(typeof(ResearchWindow)), postfix: Patch(nameof(AttachResearchControls)));
            harmony.Patch(Constructor(typeof(ResearchDetailUi)), postfix: Patch(nameof(AttachSuppressionButton)));
            s_log.Info("Installed Sandbox research controls and blueprint placement simulation.");
        }
        catch (Exception ex)
        {
            s_log.Exception(ex, "Unable to install blueprint research simulation.");
        }
    }

    // The game's context click isn't emitted for every right-button gesture.
    // Observe the tree before PanAndZoom resets its drag state on pointer up.
    // Leave propagation and vanilla stop/dequeue handling alone.
    private sealed class ResearchClick
    {
        private ResearchNode? m_pressed;
        private int m_pointer;

        internal void Attach(ResearchWindow window)
        {
            var tree = window.m_treeView;
            var nodes = new Dictionary<UI.VisualElement, ResearchNode>();
            foreach (var pair in window.m_nodesViewMap)
                nodes.Add(pair.Value.Element, pair.Key);

            ResearchNode? NodeAt(UI.IEventHandler target)
            {
                for (var element = target as UI.VisualElement; element != null; element = element.parent)
                    if (nodes.TryGetValue(element, out var node)) return node;
                return null;
            }

            tree.Element.RegisterCallback<UI.PointerDownEvent>(e =>
                Down(NodeAt(e.target), e.button, e.pointerId), UI.TrickleDown.TrickleDown);
            tree.Element.RegisterCallback<UI.PointerUpEvent>(e =>
                Up(NodeAt(e.target), e.button, e.pointerId, tree.m_dragManipulator.IsDragging), UI.TrickleDown.TrickleDown);
            tree.Element.RegisterCallback<UI.PointerCancelEvent>(_ => m_pressed = null, UI.TrickleDown.TrickleDown);
        }

        internal void Down(ResearchNode? node, int button, int pointer)
        {
            m_pressed = button == (int)UI.MouseButton.RightMouse ? node : null;
            m_pointer = pointer;
        }

        internal void Up(ResearchNode? node, int button, int pointer, bool dragging)
        {
            var pressed = m_pressed;
            m_pressed = null;
            if (pressed != null && pressed == node && button == (int)UI.MouseButton.RightMouse &&
                pointer == m_pointer && !dragging)
                s_current?.Toggle(pressed);
        }
    }

    private static void AttachSuppressionButton(ResearchDetailUi __instance)
    {
        // The panel is reused as the selection changes. Read the current node on
        // click and observe from the panel so a hidden button can become visible.
        var button = new ButtonText(L.ResearchSuppress).AlignSelfCenter().NoShrink().MarginTop(2.pt())
            .OnClick(() => s_current?.Toggle(__instance.Node)).Hide();
        __instance.Body.Add(button);
        __instance.Observe(() => s_current?.ActionFor(__instance.Node) ?? SuppressionAction.Hidden).Do(action =>
        {
            button.Visible(action != SuppressionAction.Hidden);
            if (action == SuppressionAction.Hidden) return;
            var (title, help) = action switch
            {
                SuppressionAction.Restore => (L.ResearchRestore, L.ResearchRestoreHelp),
                SuppressionAction.Prerequisite => (L.ResearchSimulationDependent, L.ResearchPrerequisiteHelp),
                _ => (L.ResearchSuppress, L.ResearchSuppressHelp)
            };
            button.Value(title).Tooltip(help).Enabled(action != SuppressionAction.Prerequisite);
        });
    }

    // Replace checks at the blueprint UI call sites only. Other windows, commands
    // and the simulation thread must always see the real research state.
    private static IEnumerable<CodeInstruction> SimulateLocks(IEnumerable<CodeInstruction> instructions) =>
        instructions.MethodReplacer(
            AccessTools.PropertyGetter(typeof(Proto), nameof(Proto.IsLockedOrUnavailable)),
            AccessTools.DeclaredMethod(typeof(ResearchSimulation), nameof(IsLocked)))
        .MethodReplacer(
            AccessTools.DeclaredMethod(typeof(UnlockedProtosDbForUi), nameof(UnlockedProtosDbForUi.GetNearestUnlockedDowngradeFor)),
            AccessTools.DeclaredMethod(typeof(ResearchSimulation), nameof(Downgrade)));

    private static void AttachResearchControls(ResearchWindow __instance)
    {
        new ResearchClick().Attach(__instance);
        var status = new Label().FontBold().Tooltip(L.ResearchSimulationHelp);
        var reset = new ButtonText(L.ResearchSimulationReset).OnClick(() => s_current?.Reset());
        var controls = new Row(2.pt()).AlignItemsCenter().Padding(2.pt())
            .Background(new ColorRgba(0x18232c, 240)).AbsolutePosition(top: 3.pt(), left: 3.pt()).Hide();
        controls.Add(status, reset);
        __instance.Body.Add(controls);
        var badges = new Dictionary<ResearchNode, Label>();
        __instance.Observe(() => DesignerToolkitSettings.IsSandbox ? s_current?.m_revision ?? -1 : -1).Do(revision =>
        {
            controls.Visible(revision >= 0);
            foreach (var badge in badges.Values) badge.Hide();
            if (revision < 0 || s_current is not { } sim) return;
            int count = sim.m_disabled.Count;
            reset.Visible(count > 0);
            status.Value(count > 0 ? L.ResearchSimulationActive.Format(count.ToString()) : L.ResearchSimulationHint.AsFormatted);
            foreach (var node in sim.m_disabled)
            {
                if (!__instance.m_nodesViewMap.TryGetValue(node, out var view)) continue;
                if (!badges.TryGetValue(node, out var badge))
                {
                    badge = new Label().TextCenterMiddle().FontBold().FontSize(18).Color(ColorRgba.White)
                        .AbsolutePosition(left: 6.px(), right: 6.px(), bottom: 6.px()).Height(30.px()).IgnoreInputPicking();
                    view.Add(badge);
                    badges.Add(node, badge);
                }
                bool direct = sim.m_selected.Contains(node);
                badge.Background(new ColorRgba(direct ? 0x932f28 : 0x78531b, 245))
                    .Value(direct ? L.ResearchSimulationDisabled : L.ResearchSimulationDependent).Show();
            }
        });
    }

    private static void AttachBlueprintStatus(BlueprintsWindow __instance)
    {
        var status = new Label().FontBold().Color(Theme.WarningColor).Tooltip(L.ResearchSimulationHelp).Hide();
        __instance.LeftHeaderButtons.Add(status);
        int lastRevision = 0;
        __instance.Observe(() => s_current?.m_revision ?? 0).Do(revision =>
        {
            if (revision == lastRevision) return;
            lastRevision = revision;
            int count = Active?.m_disabled.Count ?? 0;
            status.Visible(count > 0);
            if (count > 0) status.Value(L.ResearchSimulationActive.Format(count.ToString()));

            // Both windows can stay open. Vanilla only repopulates these tiles
            // when the library or search changes, not when our selection changes.
            RefreshLibrary(__instance.m_libraryTab);
            var hub = __instance.HubTab;
            if (hub.m_isDetailOpen && hub.m_detailView.m_parsedPreview.ValueOrNull is IBlueprint preview)
                hub.m_detailView.m_content.Value(preview);
        });
    }

    internal static void RefreshLibrary(BlueprintsLibraryTab library)
    {
        foreach (var item in library.m_allItems)
        {
            if (item is BlueprintsLibraryTab.BlueprintTile tile)
                tile.SetData(tile.Blueprint);
            else if (item is BlueprintsLibraryTab.BlueprintFolderTile folder)
                folder.SetData(folder.Folder, folder.Folder == library.CurrentFolder.ParentFolder.ValueOrNull);
        }
        if (library.m_selectedItem.ValueOrNull is BlueprintsLibraryTab.BlueprintTile selected)
            library.setDetailFor(selected.Blueprint);
    }
}
