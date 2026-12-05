using System.Reflection;
using System.Runtime.CompilerServices;
using Mafi.Collections;
using Mafi.Unity.InputControl;
using UnityEngine;

public static partial class Program
{
    private static void FreeLookShortcutContracts(string mod)
    {
        MethodInfo allows = Assembly.LoadFrom(mod).GetType("CoIDesignerToolkit.FreeLookShortcuts", true)!
            .GetMethod("AllowsSharedShortcut", BindingFlags.Static | BindingFlags.NonPublic)!;
        var shortcuts = new ShortcutsManager();
        var freeLook = Bind(KbModifiers.LeftAlt, KeyCode.None, KbChord.Keys(KeyCode.Mouse2));
        var cleanup = Bind(KbModifiers.Alt, KeyCode.Delete);
        var overlay = Bind(KbModifiers.Alt | KbModifiers.Shift, KeyCode.P);
        var handles = new Lyst<KbHandle> { Handle(cleanup), Handle(overlay), Handle(Bind(KbModifiers.None, KeyCode.K)) };

        Frame(KeyCode.Delete, KeyCode.None, KbModifiers.LeftAlt, KeyCode.LeftAlt, KeyCode.Delete);
        Check(shortcuts.IsDown(handles[0]) && Allows(freeLook),
            "Alt+Delete reaches input dispatch while Left Alt is held for Free look");
        Check(Allows(freeLook, cleanup) && !Allows(freeLook, overlay),
            "BDT only passes the shortcut that matched the current input");

        Frame(KeyCode.P, KeyCode.None, KbModifiers.LeftAlt | KbModifiers.RightShift, KeyCode.LeftAlt, KeyCode.RightShift, KeyCode.P);
        Check(Allows(freeLook) && Allows(freeLook, overlay), "Alt+Shift+P also reaches input dispatch");
        Frame(KeyCode.None, KeyCode.Delete, KbModifiers.LeftAlt, KeyCode.LeftAlt);
        Check(Allows(freeLook), "keyboard shortcut releases also reach the native dispatcher");
        Frame(KeyCode.None, KeyCode.None, KbModifiers.LeftAlt, KeyCode.LeftAlt, KeyCode.Delete);
        Check(Allows(freeLook) && !Allows(freeLook, cleanup), "held shortcuts reach native dispatch without retriggering BDT presses");
        Frame(KeyCode.K, KeyCode.None, KbModifiers.LeftAlt, KeyCode.LeftAlt, KeyCode.Delete, KeyCode.K);
        Check(shortcuts.IsDown(handles[2]) && !Allows(freeLook), "a held shared shortcut cannot pass an unrelated unmodified key press");

        Frame(KeyCode.Delete, KeyCode.None, KbModifiers.LeftAlt, KeyCode.LeftAlt, KeyCode.Mouse2, KeyCode.Delete);
        Check(!Allows(freeLook), "the mouse Free look binding keeps exclusive control");
        Frame(KeyCode.Delete, KeyCode.Mouse0, KbModifiers.LeftAlt, KeyCode.LeftAlt, KeyCode.Delete);
        Check(!Allows(freeLook), "mouse releases stay in Free look even on a matching keyboard frame");
        Frame(KeyCode.Delete, KeyCode.None, KbModifiers.None, KeyCode.Delete);
        Check(!Allows(freeLook), "unmodified keys stay blocked in Free look");
        Frame(KeyCode.Delete, KeyCode.None, KbModifiers.RightAlt, KeyCode.RightAlt, KeyCode.Delete);
        Check(!Allows(freeLook), "a left-only Free look binding preserves its side restriction");

        foreach (var (modifier, modifierKey) in new[] { (KbModifiers.LeftCtrl, KeyCode.LeftControl), (KbModifiers.RightShift, KeyCode.RightShift) })
        {
            var combination = Bind(modifier, KeyCode.K);
            handles.Add(Handle(combination));
            Frame(KeyCode.K, KeyCode.None, modifier, modifierKey, KeyCode.K);
            Check(Allows(Bind(modifier, KeyCode.None), combination), "Ctrl and Shift can also be shared with Free look");
        }
        Console.WriteLine("PASS: modifier-only Free look shares keyboard shortcuts, including press and release, while preserving mouse control.");

        bool Allows(KeyBindings camera, KeyBindings? only = null) =>
            (bool)allows.Invoke(null, new object?[] { shortcuts, camera, handles, only })!;

        void Frame(KeyCode down, KeyCode up, KbModifiers modifiers, params KeyCode[] keys)
        {
            var on = new LystStruct<KeyCode>();
            foreach (KeyCode key in keys)
                on.Add(key);
            Set(shortcuts, "m_keyDown", down);
            Set(shortcuts, "m_keyUp", up);
            Set(shortcuts, "m_modifiersOn", modifiers);
            Set(shortcuts, "m_keysOn", on);
        }

        static KeyBindings Bind(KbModifiers modifiers, KeyCode key, KbChord secondary = default) =>
            new(KbChord.Keys(modifiers, key), secondary);

        static KbHandle Handle(KeyBindings keys)
        {
            var handle = (KbHandle)RuntimeHelpers.GetUninitializedObject(typeof(KbHandle));
            Set(handle, "<Current>k__BackingField", keys);
            Set(handle, "<IsRegistered>k__BackingField", true);
            Set(handle, "Mode", ShortcutMode.Game);
            return handle;
        }
    }
}
