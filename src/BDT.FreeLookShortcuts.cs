using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using CoI.AutoHelpers.Logging;
using HarmonyLib;
using Mafi.Collections.ReadonlyCollections;
using Mafi.Core;
using Mafi.Unity.Camera;
using Mafi.Unity.InputControl;
using UnityEngine;

namespace CoIDesignerToolkit;

internal static class FreeLookShortcuts
{
    private static readonly ModLogger s_log = new("BDT.FreeLookShortcuts");
    private const KbModifiers SharedModifiers = KbModifiers.Alt | KbModifiers.Shift | KbModifiers.Ctrl;

    public static void ApplyPatches(Harmony harmony)
    {
        try
        {
            var inputUpdate = AccessTools.DeclaredMethod(typeof(UnityInputManager), "inputUpdate", new[] { typeof(GameTime) });
            harmony.Patch(inputUpdate, transpiler: new HarmonyMethod(typeof(FreeLookShortcuts), nameof(AllowKeyboardDispatch)));
        }
        catch (Exception ex)
        {
            s_log.Exception(ex, "Could not enable keyboard shortcuts during modifier-only Free look.");
        }
    }

    private static IEnumerable<CodeInstruction> AllowKeyboardDispatch(IEnumerable<CodeInstruction> instructions)
    {
        var body = new List<CodeInstruction>(instructions);
        var cameraFlag = AccessTools.PropertyGetter(typeof(CameraController), nameof(CameraController.IsInFreeLookMode));
        var shortcuts = AccessTools.Field(typeof(UnityInputManager), "m_shortcutsManager");
        int guard = body.FindIndex(instruction => instruction.Calls(cameraFlag));
        if (guard < 0 || guard != body.FindLastIndex(instruction => instruction.Calls(cameraFlag)) || shortcuts == null)
        {
            s_log.Warning("Free look input guard was not recognized; keeping native input dispatch.");
            return body;
        }

        body.InsertRange(guard + 1, new[]
        {
            new CodeInstruction(OpCodes.Ldarg_0),
            new CodeInstruction(OpCodes.Ldfld, shortcuts),
            new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(FreeLookShortcuts), nameof(BlocksGameInput))),
        });
        return body;
    }

    private static bool BlocksGameInput(bool inFreeLook, ShortcutsManager shortcuts) =>
        inFreeLook && !AllowsSharedShortcut(shortcuts, Shortcuts.FreeLookMode.Current, ShortcutsRegistry.All);

    public static bool AllowsBdtShortcut(ShortcutsManager shortcuts, KeyBindings bindings) =>
        AllowsSharedShortcut(shortcuts, Shortcuts.FreeLookMode.Current, ShortcutsRegistry.All, bindings);

    internal static bool AllowsSharedShortcut(ShortcutsManager shortcuts, KeyBindings freeLook,
        IIndexable<KbHandle> handles, KeyBindings? onlyBindings = null)
    {
        KeyCode down = shortcuts.m_keyDown;
        KeyCode up = shortcuts.m_keyUp;
        bool checkHeld = onlyBindings == null && down == KeyCode.None && up == KeyCode.None;
        if ((!checkHeld && !IsKeyboardTrigger(down) && !IsKeyboardTrigger(up)) || IsMouseKey(down) || IsMouseKey(up))
            return false;

        KbModifiers held = shortcuts.m_modifiersOn;
        KbModifiers shared = (HeldCameraModifiers(freeLook.Primary) | HeldCameraModifiers(freeLook.Secondary)) & SharedModifiers;
        if (shared == KbModifiers.None)
            return false;

        // A mouse gesture or an explicit Free look trigger keeps the native camera-only input path.
        bool hasHeldKey = false;
        foreach (KeyCode key in shortcuts.m_keysOn)
        {
            if (IsMouseKey(key) || IsCameraTrigger(freeLook.Primary, key) || IsCameraTrigger(freeLook.Secondary, key))
                return false;
            hasHeldKey |= IsKeyboardTrigger(key);
        }
        if (checkHeld && !hasHeldKey)
            return false;

        foreach (KbHandle handle in handles)
        {
            KeyBindings bindings = handle.Current;
            if (onlyBindings is { } requested && requested != bindings)
                continue;

            if ((UsesSharedKey(bindings.Primary, down) || UsesSharedKey(bindings.Secondary, down)) && shortcuts.IsDown(handle))
                return true;
            if (onlyBindings == null && (UsesSharedKey(bindings.Primary, up) || UsesSharedKey(bindings.Secondary, up)) && shortcuts.IsUp(handle))
                return true;
            if (checkHeld && (IsHeldSharedKey(bindings.Primary) || IsHeldSharedKey(bindings.Secondary)) && shortcuts.IsOn(handle))
                return true;
        }
        return false;

        KbModifiers HeldCameraModifiers(KbChord chord) => chord.IsModifiersOnly && chord.AreModifiersHeld(held)
            ? chord.Modifiers & held : KbModifiers.None;

        bool IsCameraTrigger(KbChord chord, KeyCode key) => chord.Key == key && chord.AreModifiersHeld(held);

        bool UsesSharedKey(KbChord chord, KeyCode key) => IsKeyboardTrigger(key) && chord.Key == key &&
            (chord.Modifiers & shared) != 0 && chord.AreModifiersHeld(held);

        bool IsHeldSharedKey(KbChord chord) => UsesSharedKey(chord, chord.Key) && shortcuts.m_keysOn.Contains(chord.Key);
    }

    private static bool IsMouseKey(KeyCode key) => key >= KeyCode.Mouse0 && key <= KeyCode.Mouse6;

    private static bool IsKeyboardTrigger(KeyCode key) => key > KeyCode.None && key < KeyCode.Mouse0 &&
        KbChord.ModifierOf(key) == KbModifiers.None;
}
