// CoI Designer Toolkit
// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
using System;
using System.Linq;
using CoI.AutoHelpers.BlueprintUI;
using CoI.AutoHelpers.Logging;
using HarmonyLib;
using Mafi;
using Mafi.Collections;
using Mafi.Core;
using Mafi.Core.Entities.Blueprints;
using Mafi.Localization;
using Mafi.Unity.Ui.Blueprints;
using Mafi.Unity.UiToolkit;
using Mafi.Unity.UiToolkit.Component;
using Mafi.Unity.UiToolkit.Library;
using L = CoIDesignerToolkit.BdtLocalization;

namespace CoIDesignerToolkit;

/// <summary>Allow native Library items to move without a drag, including nested search results.</summary>
internal static class BlueprintLibraryMoves
{
    private static readonly ModLogger s_log = new("BDT.Library");

    internal static void ApplyPatches(Harmony harmony)
    {
        try
        {
            harmony.Patch(AccessTools.DeclaredMethod(typeof(BlueprintsLibraryTab), "setDetailFor"),
                postfix: new HarmonyMethod(typeof(BlueprintLibraryMoves), nameof(ShowLibraryMoves)));
        }
        catch (Exception ex)
        {
            s_log.Exception(ex, "BlueprintLibraryMoves.ApplyPatches");
        }
    }

    private static (LocStrFormatted Move, LocStrFormatted Earlier, LocStrFormatted Later) BookMoveTips =>
        (L.BlueprintMoveTooltip.AsFormatted, L.BlueprintEarlier.AsFormatted, L.BlueprintLater.AsFormatted);

    private static (LocStrFormatted Title, LocStrFormatted MoveHere, LocStrFormatted Cancel) BookPickerLabels =>
        (L.BlueprintMove.AsFormatted, L.BlueprintMoveHere.AsFormatted, Tr.Cancel);

    private static void ShowLibraryMoves(BlueprintsLibraryTab __instance, IBlueprintItem __0)
    {
        try
        {
            RefreshMoves(__instance, __0);
        }
        catch (Exception ex)
        {
            s_log.Exception(ex, nameof(ShowLibraryMoves));
        }
    }

    private static void RefreshMoves(BlueprintsLibraryTab tab, IBlueprintItem item)
    {
        BlueprintDetailBase detail = item is IBlueprint ? tab.m_blueprintDetail : tab.m_folderDetail;
        detail.AllChildren.OfType<BlueprintMoveControls>().FirstOrDefault()?.RemoveFromHierarchy();

        // The current folder and the Up tile also show details, but are navigation targets.
        var current = GameApiCompat.GetCurrentFolder(tab);
        if (GameApiCompat.GetSelectedBlueprintTile(tab) == null || item == current ||
            item == current.ParentFolder.ValueOrNull) return;
        IBlueprintsFolder parent;
        if (item is IBlueprintsFolder folder && folder.ParentFolder.HasValue)
            parent = folder.ParentFolder.Value;
        else if (item is IBlueprint blueprint && BlueprintsLibraryTab.tryFindParentFolder(current, blueprint, out var owner))
            parent = owner;
        else return;

        var controls = LibraryMoves(tab, parent, item);
        if (controls == null) return;
        int afterDescription = detail.AllChildren.TakeWhile(c => c != detail.DescField).Count() + 1;
        detail.InsertAt(afterDescription, controls.MarginTop(1.pt()));
    }

    private static BlueprintMoveControls? LibraryMoves(BlueprintsLibraryTab tab, IBlueprintsFolder parent, IBlueprintItem item)
    {
        var library = GameApiCompat.GetBlueprintsLibrary(tab);
        var folder = item as IBlueprintsFolder;
        int index = folder != null ? parent.Folders.IndexOf(folder) : parent.Blueprints.IndexOf((IBlueprint)item);
        int count = folder != null ? parent.Folders.Count : parent.Blueprints.Count;
        if (index < 0) return null;
        return new BlueprintMoveControls(index, count, BookMoveTips, ChooseFolder, Reorder);

        void ChooseFolder() => new MovePicker<IBlueprintsFolder>(parent, folder, f => f.ParentFolder.ValueOrNull,
            f => f.Folders.AsEnumerable(), f => f.Name, ReferenceEquals, BookPickerLabels, destination =>
                Finish(folder != null ? library.TryMoveFolder(folder, destination)
                    : library.TryMoveBlueprint((IBlueprint)item, parent, destination))).OpenIn(tab.Window);

        void Reorder(int target)
        {
            // Vanilla numbers insertion gaps before removal, with all folders preceding blueprints.
            int slot = (folder != null ? 0 : parent.Folders.Count) + target + (target > index ? 1 : 0);
            Finish(library.TryReorderItem(item, parent, slot));
        }

        void Finish(bool moved)
        {
            if (moved) tab.NavigateToItem(item);
            else tab.Window.RunWhenAttached(r => r.ToastNotifProvider.ShowFailure(L.BlueprintMoveFailed.AsFormatted));
        }
    }
}
