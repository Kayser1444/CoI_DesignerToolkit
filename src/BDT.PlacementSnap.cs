// CoI Designer Toolkit
// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
using HarmonyLib;
using Mafi;
using Mafi.Core;
using Mafi.Localization;
using Mafi.Unity.InputControl;
using Mafi.Unity.Ui.Hud;
using Mafi.Unity.UiToolkit;
using Mafi.Unity.UiToolkit.Library;
using Mafi.Unity.UiToolkit.Component;
using UnityEngine;
using UI = UnityEngine.UIElements;
using Placer = Mafi.Unity.Ui.Controllers.LayoutEntityPlacing.StaticEntityMassPlacer;
using Settings = CoIDesignerToolkit.DesignerToolkitSettings;
using L = CoIDesignerToolkit.BdtLocalization;

namespace CoIDesignerToolkit;

internal sealed partial class PlacementSession
{
    private ToolboxItem snap = null!;
    private UI.VisualElement magnet = null!;
    private int snapAppearance = -1;
    private int shownMatches, shownTotal;
    private int magnetFill;
    private bool suspended;
    private Tile3i? heldMatch;
    private bool manualHeight;
    private int verticalOffset;
    private RelTile3i dragOffset;

    private static void InstallSnap(Harmony harmony)
    {
        harmony.Patch(AccessTools.DeclaredMethod(typeof(Placer.DragPlacementHelper), "startDrag"),
            postfix: new HarmonyMethod(typeof(PlacementSession), nameof(BeginDrag)));
        harmony.Patch(AccessTools.DeclaredMethod(typeof(Placer), "getCursorPosition"),
            postfix: new HarmonyMethod(typeof(PlacementSession), nameof(DragCursor)));
    }

    private void CreateSnapButton()
    {
        snap = new ToolboxItem(() => HotkeysRegistry.SnapToPresent, "Assets/Unity/UserInterface/Toolbox/GridSnap.svg", ToggleSnap);
        p.m_toolbox.addEntry(snap, L.SnapToPresentTip.AsFormatted);
        var icon = ((ButtonIcon)snap.m_btn).Icon.Element;
        magnet = new UI.VisualElement { pickingMode = UI.PickingMode.Ignore };
        magnet.style.width = 32;
        magnet.style.height = 32;
        magnet.generateVisualContent += DrawMagnet;
        icon.parent.Add(magnet);
        icon.style.display = UI.DisplayStyle.None;
        HideSnap();
    }

    // Keep the silhouette and pole caps still. Bridge the gap on a match and fill from below.
    private void DrawMagnet(UI.MeshGenerationContext context)
    {
        var pen = context.painter2D;
        pen.strokeColor = new Color(.92f, .95f, .97f);
        pen.lineWidth = 5;
        pen.BeginPath();
        pen.MoveTo(new Vector2(7, 7));
        pen.LineTo(new Vector2(7, 17));
        pen.BezierCurveTo(new Vector2(7, 30), new Vector2(25, 30), new Vector2(25, 17));
        pen.LineTo(new Vector2(25, 7));
        pen.Stroke();
        pen.strokeColor = new Color(.36f, .88f, .84f);
        pen.lineWidth = 4;
        pen.BeginPath();
        pen.MoveTo(new Vector2(4, 5));
        pen.LineTo(new Vector2(10, 5));
        pen.MoveTo(new Vector2(22, 5));
        pen.LineTo(new Vector2(28, 5));
        pen.Stroke();
        if (magnetFill == 0) return;

        pen.lineWidth = 2;
        pen.BeginPath();
        pen.MoveTo(new Vector2(10, 5));
        pen.LineTo(new Vector2(22, 5));
        pen.Stroke();
        pen.lineWidth = 9;
        pen.BeginPath();
        pen.MoveTo(new Vector2(16, 22));
        pen.LineTo(new Vector2(16, 22 - magnetFill));
        pen.Stroke();
    }

    private bool CanSnap => copy && Eligible && !SelectingLiftHeight;
    private bool SnapEnabled => CanSnap && Settings.SnapToPresent && !locked;
    private bool Searching => SnapEnabled && !p.m_dragPlacementHelper.IsDragging;

    private void HideSnap()
    {
        p.m_toolbox.SetEntryVisible(snap, false);
        snapAppearance = -1;
    }

    private void RefreshSnap()
    {
        if (!CanSnap)
        {
            if (snapAppearance >= 0) HideSnap();
            return;
        }
        if (snapAppearance < 0) p.m_toolbox.SetEntryVisible(snap, true);
        int state = !Settings.SnapToPresent ? 0 : locked ? 3 : p.m_dragPlacementHelper.IsDragging ? 4 : 1;
        int matched = 0, total = 0;
        if (state == 1 && SameLayout)
        {
            total = probes.Count;
            if (heldMatch is { } anchor && anchor == p.m_helper.Transform.Position &&
                votes.TryGetValue(anchor, out var evidence))
            {
                matched = evidence.Matched;
                state = 2;
            }
        }
        if (snapAppearance == state && suspended == locked && shownMatches == matched && shownTotal == total) return;
        if (snapAppearance < 0 || (snapAppearance > 0) != (state > 0)) snap.Selected(state != 0);
        suspended = locked;
        snapAppearance = state;
        shownMatches = matched;
        shownTotal = total;
        snap.Tooltip(total > 0 ?
            new LocStrFormatted($"{L.SnapToPresent.TranslatedString}   {matched} / {total}\n{L.SnapToPresentTip.TranslatedString}") :
            (locked ? L.SnapSuspended : state == 4 ? L.SnapDragging : L.SnapToPresentTip).AsFormatted);

        int fill = PlacementRules.MagnetFill(matched, total);
        if (magnetFill == fill) return;
        magnetFill = fill;
        magnet.MarkDirtyRepaint();
    }

    private bool SnapKey()
    {
        if (!CanSnap || !HotkeysRegistry.IsPressed(HotkeysRegistry.SnapToPresent)) return false;
        ToggleSnap();
        return true;
    }

    private void ToggleSnap()
    {
        if (!CanSnap) return;
        Settings.SnapToPresent = !Settings.SnapToPresent;
        NewInstance();
        RefreshSnap();
    }

    private void NewInstance()
    {
        manualHeight = false;
        verticalOffset = 0;
        InvalidateLayout();
    }

    private void PrepareHeight()
    {
        // Transfer an automatic vertical correction to vanilla before it applies Q/E or Shift-Q/E.
        if (verticalOffset == 0) return;
        p.m_terrainCursor.RelativeHeight += new ThicknessTilesI(verticalOffset);
        verticalOffset = 0;
    }

    private void ManualHeight()
    {
        manualHeight = true;
        lastRaw = null;
        heldMatch = null;
    }

    private static void BeginDrag(Placer.DragPlacementHelper __instance)
    {
        if (s_active is not { } s || s.p != __instance.m_parent) return;
        s.dragOffset = default;
        if (!s.SnapEnabled) return;
        // Only after startDrag populates the group and transforms can the
        // game round the cursor consistently for odd-sized footprints.
        var raw = s.p.getCursorPosition(__instance.getCursorHints());
        s.dragOffset = __instance.m_dragStartTile - raw;
        s.heldMatch = s.lastRaw = null;
    }

    private static void DragCursor(Placer __instance, ref Tile3i __result)
    {
        if (s_active is { } s && s.p == __instance && __instance.m_dragPlacementHelper.IsDragging)
            __result += s.dragOffset;
    }
}
