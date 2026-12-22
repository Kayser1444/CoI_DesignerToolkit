// CoI Designer Toolkit
// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Mafi;
using Mafi.Core;
using Mafi.Core.Entities.Static.Layout;
using Mafi.Core.Factory.Lifts;
using Mafi.Unity;
using Mafi.Unity.Camera;
using Mafi.Unity.InputControl;
using Mafi.Unity.InputControl.Factory;
using Mafi.Unity.Ui.Hud;
using Mafi.Unity.UiToolkit;
using Mafi.Unity.UiToolkit.Component;
using UnityEngine;
using UnityEngine.EventSystems;
using Keys = CoIDesignerToolkit.HotkeysRegistry;
using Settings = CoIDesignerToolkit.DesignerToolkitSettings;
using LiftPlacementHelper = Mafi.Unity.Ui.Controllers.LayoutEntityPlacing.LiftPlacementHelper;
using Placer = Mafi.Unity.Ui.Controllers.LayoutEntityPlacing.StaticEntityMassPlacer;

namespace CoIDesignerToolkit;

/// <summary>One UI state per reusable vanilla placer. No preview or input state is serialized.</summary>
internal sealed partial class PlacementSession
{
    private static readonly ConditionalWeakTable<Placer, PlacementSession> Sessions = new();
    private static PlacementSession? s_active;
    private readonly Placer p;
    private readonly ToolboxItem nudge;
    private bool copy, enabled, locked, confirmDown, swallowRelease;
    private bool changingTier;
    private TileTransform fixedPose;
    private int direction = -1, cardinal = -1;
    private float nextStep;
    private int shownShiftStep, shownCtrlStep;
    private bool? repeat;

    internal static void ApplyPatches(Harmony h)
    {
        HarmonyMethod Patch(string name) => new(typeof(PlacementSession), name);
        void Hook(string method, string? before = null, string? after = null) =>
            h.Patch(AccessTools.DeclaredMethod(typeof(Placer), method),
                prefix: before == null ? null : Patch(before),
                postfix: after == null ? null : Patch(after));
        Hook(nameof(Placer.Activate), after: nameof(Start));
        Hook(nameof(Placer.Deactivate), nameof(End));
        Hook(nameof(Placer.SetEntitiesToClone), nameof(BeforeClone), nameof(AfterClone));
        Hook(nameof(Placer.SetLayoutEntityToPlace), after: nameof(AfterBuilding));
        Hook("reactivateForPlacingNextEntity", after: nameof(NextCopy));
        Hook("getHeightAnchorPosition", after: nameof(Position));
        Hook("raiseEntity", nameof(BeforeHeight), nameof(AfterHeight));
        Hook("lowerEntity", nameof(BeforeHeight), nameof(AfterHeight));
        h.Patch(AccessTools.DeclaredMethod(typeof(Placer), nameof(Placer.InputUpdate)),
            prefix: Patch(nameof(InputPrefix)), postfix: Patch(nameof(InputPostfix)),
            transpiler: Patch(nameof(KeepConfirmationModifier)));
        h.Patch(AccessTools.DeclaredMethod(typeof(LiftPlacementHelper), nameof(LiftPlacementHelper.InputUpdate)),
            prefix: Patch(nameof(AllowLiftInput)));
        h.Patch(AccessTools.DeclaredMethod(typeof(Placer.DragPlacementHelper), "canDrag"),
            postfix: Patch(nameof(AllowDrag)));
        h.Patch(AccessTools.DeclaredMethod(typeof(OrbitalCameraModel), "processKeyboardAndEdgePan"),
            transpiler: Patch(nameof(CameraKeys)));
        h.Patch(AccessTools.DeclaredMethod(typeof(Toolbox), "updateDividers"),
            prefix: Patch(nameof(UpdatePlacementDividers)));
        InstallSnap(h);
    }

    // Vanilla checks consecutive slots. Hidden lift controls and summary counts can sit
    // between two visible buttons, so keep the divider after each visible button except the last.
    private static bool UpdatePlacementDividers(Toolbox __instance)
    {
        if (s_active is not { } session || session.p.m_toolbox != __instance || !session.nudge.IsVisible())
            return true;

        bool hasButtonToRight = false;
        for (int i = __instance.m_toolboxItems.Count - 1; i >= 0; i--)
        {
            bool visible = __instance.m_toolboxItems[i].IsVisible();
            var divider = __instance.m_verticalDividers[i];
            bool show = visible && hasButtonToRight;
            if (divider.IsVisible() != show) divider.Visible(show);
            hasButtonToRight |= visible;
        }
        return false;
    }

    private PlacementSession(Placer placer)
    {
        p = placer;
        // Construct the item directly to keep live key rebinding on both 0.8.8 and 0.8.9.
        nudge = new ToolboxItem(() => Keys.NudgeMode, "Assets/Unity/UserInterface/Toolbar/Move128.png", ToggleNudge);
        p.m_toolbox.addEntry(nudge, null);
        p.m_toolbox.SetEntryVisible(nudge, false);
        CreateSummary();
        CreateSnapButton();
    }

    private static void Start(Placer __instance)
    {
        var session = Sessions.GetValue(__instance, x => new PlacementSession(x));
        session.Reset();
        s_active = session;
    }

    internal static void Shutdown()
    {
        s_active = null;
        Disconnect();
    }

    private static void End(Placer __instance)
    {
        if (Sessions.TryGetValue(__instance, out var s))
        {
            s.Reset();
            if (s == s_active) s_active = null;
        }
    }

    private void Reset()
    {
        enabled = copy = changingTier = false;
        Release();
        swallowRelease = false;
        nudge.Selected(false);
        p.m_toolbox.SetEntryVisible(nudge, false);
        HideSnap();
    }

    private void Release()
    {
        locked = confirmDown = false;
        repeat = null;
        direction = cardinal = -1;
        ClearSummary();
        contactRevision = -1;
        connected.Clear();
        equivalents.Clear();
        NewInstance();
    }

    private static void NextCopy(Placer __instance)
    {
        if (Sessions.TryGetValue(__instance, out var s)) s.Release();
    }

    private static void BeforeClone(Placer __instance)
    {
        if (!Sessions.TryGetValue(__instance, out var s)) return;
        s.changingTier = false;
        s.copy = false;
        s.Release();
    }

    // Single-item clipboards also go through SetLayoutEntityToPlace. Restore source after that nested call.
    private static void AfterClone(Placer __instance)
    {
        if (Sessions.TryGetValue(__instance, out var s))
        {
            s.copy = true;
            s.RefreshControls();
        }
    }

    private static void AfterBuilding(Placer __instance)
    {
        if (!Sessions.TryGetValue(__instance, out var s)) return;
        if (!s.changingTier)
        {
            s.copy = false;
            s.Release();
        }
        else if (s.locked)
        {
            var helper = __instance.m_helper;
            var old = helper.Transform;
            helper.SetTransform(new TileTransform(s.fixedPose.Position, s.fixedPose.Rotation,
                __instance.m_isFlipAllowed && s.fixedPose.IsReflected));
            __instance.ApplyTransform(old);
            s.fixedPose = helper.Transform;
            s.contactRevision = -1;
            s.ClearSummary();
        }
        s.InvalidateLayout();
        s.RefreshControls();
    }

    private bool SingleLift => p.m_entityPreviews.Count == 1 && p.m_entityPreviews.First.Key.EntityProto is LiftProto;
    private bool SelectingLiftHeight => !locked && SingleLift && Input.GetKey(KeyCode.LeftControl);

    // Vanilla polls Left Ctrl even between nudges. A fixed lift must keep its copied height
    // and anchor until the player releases the preview.
    private static bool AllowLiftInput(LiftPlacementHelper __instance) =>
        s_active is not { locked: true } s || s.p.m_liftPlacementHelper != __instance;

    private bool Eligible => p.IsActive && !p.m_isInRemovalMode && p.m_entityPreviews.IsNotEmpty
        && p.m_placementPhase == EntityPlacementPhase.FirstAndFinal && !(SingleLift && p.m_isNonCopiedPlacement);

    private void RefreshControls()
    {
        bool visible = Eligible;
        if (visible != nudge.IsVisible()) p.m_toolbox.SetEntryVisible(nudge, visible);
        if (visible && (shownShiftStep != Settings.NudgeShiftStep || shownCtrlStep != Settings.NudgeCtrlStep))
        {
            shownShiftStep = Settings.NudgeShiftStep;
            shownCtrlStep = Settings.NudgeCtrlStep;
            nudge.Tooltip(BdtLocalization.NudgeModeTip.Format(shownShiftStep.ToString(), shownCtrlStep.ToString()));
        }
        nudge.Selected(enabled && visible);
        RefreshSnap();
    }

    private void ToggleNudge()
    {
        if (!Eligible || p.m_dragPlacementHelper.IsDragging || p.m_ongoingCmds.IsNotEmpty) return;
        enabled = !enabled;
        if (!enabled)
        {
            locked = confirmDown = false;
            direction = cardinal = -1;
            ClearSummary();
        }
        RefreshControls();
    }

    private static void AllowDrag(Placer.DragPlacementHelper __instance, ref bool __result)
    {
        if (s_active is { enabled: true } s && s.p == __instance.m_parent && s.Eligible) __result = false;
    }

    private static void Position(Placer __instance, ref Tile3i __result)
    {
        if (s_active is not { } s || s.p != __instance || !s.Eligible) return;
        if (s.locked) __result = s.fixedPose.Position;
        else s.Align(ref __result);
    }

    private static bool InputPrefix(Placer __instance, ref bool __result)
    {
        if (s_active is not { } s || s.p != __instance || !s.Eligible || __instance.m_ongoingCmds.IsNotEmpty) return true;
        if (s.SelectingLiftHeight)
        {
            if (s.enabled) s.ToggleNudge();
            s.heldMatch = s.lastRaw = null;
            return true;
        }
        if (s.InputConsumed())
        {
            __result = true;
            return false;
        }
        // Vanilla's two tier shortcuts rebuild the single preview during this call.
        s.changingTier = true;
        return true;
    }

    private static void InputPostfix(Placer __instance)
    {
        if (s_active is not { } s || s.p != __instance) return;
        s.changingTier = false;
        if (!s.Eligible && s.enabled) s.Reset();
        s.RefreshControls();
        if (s.locked)
        {
            s.fixedPose = __instance.m_helper.Transform;
            s.UpdateSummary();
        }
    }

    private void Pin()
    {
        fixedPose = p.m_helper.Transform;
        locked = true;
        direction = cardinal = -1;
        contactRevision = -1;
        RefreshControls();
    }

    private bool InputConsumed()
    {
        var keys = p.m_shortcutsManager;
        bool ui = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        if (keys.IsPrimaryActionDown)
        {
            swallowRelease = ui;
            confirmDown = false;
        }
        if (keys.IsPrimaryActionUp && swallowRelease)
        {
            swallowRelease = false;
            return true;
        }
        if (enabled && (keys.IsSecondaryActionUp || Input.GetKeyDown(KeyCode.Escape)))
        {
            ToggleNudge();
            return true;
        }
        if (keys.m_keyDown != KeyCode.None && !UnityInputManager.IsInputFieldFocused())
        {
            if (Keys.IsPressed(Keys.NudgeMode))
            {
                ToggleNudge();
                return true;
            }
            if (SnapKey()) return true;
        }
        if (!enabled) return false;

        if (keys.IsPrimaryActionDown && !ui)
        {
            if (!locked)
            {
                Pin();
                swallowRelease = true;
                return true;
            }
            confirmDown = true;
        }
        if (keys.IsPrimaryActionUp)
        {
            bool confirm = confirmDown && locked && !ui;
            confirmDown = false;
            if (!confirm || !CanConfirm()) return true;
            repeat = keys.IsOn(Shortcuts.PlaceMultiple);
            return false;
        }
        return locked && Step();
    }

    private static void BeforeHeight(Placer __instance, out int __state)
    {
        if (s_active is { } s && s.p == __instance && s.Eligible) s.PrepareHeight();
        __state = __instance.m_terrainCursor.RelativeHeight.Value;
    }

    private static void AfterHeight(Placer __instance, int __state, bool? __result)
    {
        if (__result != true || s_active is not { } s || s.p != __instance || !s.Eligible) return;
        s.ManualHeight();
        if (s.locked) s.Move(0, 0, __instance.m_terrainCursor.RelativeHeight.Value - __state);
    }

    private void Move(int x, int y, int z)
    {
        var helper = p.m_helper;
        var old = helper.Transform;
        var target = old.Position + new RelTile3i(x, y, z);
        if (!p.m_terrainCursor.TerrainManager.IsValidCoord(target.Xy)) return;
        if (helper.SetPosition(target))
        {
            p.ApplyTransform(old);
            fixedPose = helper.Transform;
        }
    }

    private static KeyBindings Binding(int index) => index switch
    {
        0 => Keys.NudgeUp, 1 => Keys.NudgeRight, 2 => Keys.NudgeDown, _ => Keys.NudgeLeft
    };

    private bool Step()
    {
        if (UnityInputManager.IsInputFieldFocused()) { direction = -1; return false; }
        float now = Time.unscaledTime;
        int tap = -1;
        if (p.m_shortcutsManager.m_keyDown != KeyCode.None)
            for (int i = 0; i < 4; i++)
                if (Keys.IsPressed(Binding(i))) { tap = i; break; }
        if (tap >= 0)
        {
            direction = tap;
            nextStep = now + .4f;
        }
        else
        {
            if (direction < 0 || !Keys.IsHeld(Binding(direction))) { direction = -1; return false; }
            if (now < nextStep) return false;
            nextStep = now + .125f;
        }
        cardinal = PlacementRules.Cardinal(p.m_cameraController.EyeDirectionEulerAngles.y, cardinal);
        int axis = (direction + cardinal) & 3;
        int step = PlacementRules.NudgeStep(p.m_shortcutsManager.m_modifiersOn);
        Move(axis == 1 ? step : axis == 3 ? -step : 0, axis == 0 ? step : axis == 2 ? -step : 0, 0);
        return true;
    }

    // Filter only keyboard panning. A different binding for the same camera action remains usable.
    private static IEnumerable<CodeInstruction> CameraKeys(IEnumerable<CodeInstruction> code)
    {
        var read = AccessTools.Method(typeof(ShortcutsManager), nameof(ShortcutsManager.IsOn));
        var filter = AccessTools.Method(typeof(PlacementSession), nameof(PanHeld));
        foreach (var instruction in code)
        {
            if (instruction.Calls(read)) { instruction.opcode = OpCodes.Call; instruction.operand = filter; }
            yield return instruction;
        }
    }

    private static bool PanHeld(ShortcutsManager manager, KbHandle action)
    {
        if (!manager.IsOn(action)) return false;
        if (s_active is not { locked: true } || (action != Shortcuts.MoveUp && action != Shortcuts.MoveDown
            && action != Shortcuts.MoveLeft && action != Shortcuts.MoveRight)) return true;
        return Available(action.Current.Primary) || Available(action.Current.Secondary);

        static bool Available(KbChord chord)
        {
            if (chord.IsEmpty || !chord.IsHeldNow()) return false;
            for (int i = 0; i < 4; i++)
                if (Binding(i).IsCode(chord.Key) && Keys.IsHeld(Binding(i))) return false;
            return true;
        }
    }

    // The game reads Shift again after command acknowledgement. Reuse the confirmed choice even
    // when the player releases Shift during the round trip. Leave all override checks in vanilla.
    private static IEnumerable<CodeInstruction> KeepConfirmationModifier(IEnumerable<CodeInstruction> code)
    {
        var resume = AccessTools.Method(typeof(Placer), "reactivateForPlacingNextEntity");
        var read = AccessTools.Method(typeof(ShortcutsManager), nameof(ShortcutsManager.IsOn));
        var list = new List<CodeInstruction>(code);
        int call = list.FindIndex(x => x.Calls(resume));
        int test = call < 0 ? -1 : list.FindLastIndex(call, x => x.Calls(read));
        if (test < 0) throw new InvalidOperationException("Placement repeat check not found.");
        list.InsertRange(test + 1, new[] { new CodeInstruction(OpCodes.Ldarg_0),
            new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(PlacementSession), nameof(RepeatAfterConfirmation))) });
        return list;
    }

    private static bool RepeatAfterConfirmation(bool vanilla, Placer placer) =>
        s_active is { locked: true } s && s.p == placer ? s.repeat ?? vanilla : vanilla;

}
