using System.Reflection;
using Mafi.Unity.InputControl;

public static partial class Program
{
    private static void PreferenceContracts(string mod)
    {
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
        var type = Assembly.LoadFrom(mod).GetType("CoIDesignerToolkit.DesignerToolkitSettings", true)!;
        var settings = (object[])type.GetMethod("DefineSettings", flags)!.Invoke(null, null)!;
        int tested = 0;
        foreach (var item in settings)
        {
            object Field(string name) => item.GetType().GetField(name)!.GetValue(item)!;
            bool Valid(int value) => (bool)item.GetType().GetMethod("Valid")!.Invoke(item, new object[] { value })!;
            if (Field("Factory") is not int factory) continue;
            string key = (string)Field("Key");
            int min = (int)Field("Min"), max = (int)Field("Max");
            Check(Valid(factory), $"{key}: reset to {factory} rejected by range {min}..{max}");
            Check(min < max, $"{key}: control cannot change value");
            if (!key.EndsWith("_days_to_average", StringComparison.Ordinal)) continue;
            int first = key == "throughput_days_to_average" ? 1 : 0;
            Check(min == first && max == 360 && !Valid(first - 1) && !Valid(361), key + " bounds");
            for (int days = first; days <= 360; days++) Check(Valid(days), $"{key}: rejected {days}");
            tested++;
        }
        Check(tested == 3, "missing averaging controls");
        Console.WriteLine("PASS: numeric setting resets and all three averaging ranges.");

        // Run the same setters and reset comparisons as the UI without touching Unity PlayerPrefs.
        var store = type.GetField("s_preferences", flags)!;
        var data = new Dictionary<string, string>();
        var constructor = store.FieldType.GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic).Single();
        store.SetValue(null, constructor.Invoke(new object[]
        {
            "Test", new Func<string, string?>(data.GetValueOrDefault),
            new Action<string, string?>((k, v) => { if (v == null) data.Remove(k); else data[k] = v; }),
            new Action(() => { }), "contracts"
        }));
        type.GetField("s_settings", flags)!.SetValue(null, settings);
        foreach (var item in settings)
        {
            var load = (Action<object>)item.GetType().GetField("Load")!.GetValue(item)!;
            load(item.GetType().GetField("Factory")!.GetValue(item)!);
        }
        object Page(string name) => Enum.Parse(type.GetNestedType("Page", BindingFlags.NonPublic)!, name);
        object player = Page("Player"), world = Page("World"), defaults = Page("Defaults");
        object Item(string key) => settings.Single(i => Equals(i.GetType().GetField("Key")!.GetValue(i), key));
        object Call(string method, params object[] args) => type.GetMethod(method, flags)!.Invoke(null, args)!;
        bool Changed(object page) => (bool)Call("HasChanges", page);
        void Reset(object page, object item) => Call("Apply", page, item, Call("Target", page, item));
        Check(!Changed(player) && !Changed(world) && !Changed(defaults), "clean tabs must disable restore");
        var markers = Item("extra_direction_markers");
        var mode = type.GetProperty("ExtraDirectionMarkers", BindingFlags.Static | BindingFlags.Public)!;
        var enabled = type.Assembly.GetType("CoIDesignerToolkit.PipeDirections", true)!.GetMethod("Enabled", flags)!;
        void CheckMarkers(string expected, bool ghosts, bool built)
        {
            Check(mode.GetValue(null)!.ToString() == expected, $"expected marker setting {expected}");
            Check((bool)enabled.Invoke(null, new object[] { true })! == ghosts, $"{expected} ghost markers");
            Check((bool)enabled.Invoke(null, new object[] { false })! == built, $"{expected} finished markers");
        }
        CheckMarkers("Ghosts", true, false);
        Call("Apply", player, markers, 0);
        CheckMarkers("None", false, false);
        Check(Changed(player) && !Changed(world) && !Changed(defaults), "direction markers belong to player preferences");
        Call("Apply", player, markers, 2);
        CheckMarkers("All", true, true);
        const string markerKey = "Test.Player.extra_direction_markers";
        Check(data.GetValueOrDefault(markerKey) == "2", "persist the selected marker mode for this player");
        Call("Apply", player, markers, 3);
        Call("Apply", player, markers, -1);
        CheckMarkers("All", true, true);
        Reset(player, markers);
        CheckMarkers("Ghosts", true, false);
        Check(!Changed(player) && !data.ContainsKey(markerKey), "reset to ghost markers");
        Console.WriteLine("PASS: direction marker scope, visibility, invalid choices and reset.");

        var step = type.Assembly.GetType("CoIDesignerToolkit.PlacementRules", true)!.GetMethod("NudgeStep", flags)!;
        int Step(KbModifiers modifiers) => (int)step.Invoke(null, new object[] { modifiers })!;
        var shift = Item("nudge_shift_step");
        var ctrl = Item("nudge_ctrl_step");
        Check(Step(KbModifiers.None) == 1 && Step(KbModifiers.Alt) == 1, "ordinary nudge");
        Check(Step(KbModifiers.LeftShift) == 4 && Step(KbModifiers.RightShift) == 4, "either Shift key");
        Check(Step(KbModifiers.LeftCtrl) == 16 && Step(KbModifiers.RightCtrl) == 16, "either Ctrl key");
        Call("Apply", player, shift, 5);
        Call("Apply", player, ctrl, 10);
        Check(Changed(player) && !Changed(world) && !Changed(defaults), "nudge steps are player preferences");
        Call("Apply", player, shift, 0);
        Call("Apply", player, ctrl, 65);
        Check(Step(KbModifiers.LeftShift) == 5 && Step(KbModifiers.RightCtrl | KbModifiers.LeftShift) == 10
            && Step(KbModifiers.None) == 1, "custom steps, bounds and Ctrl priority");
        Reset(player, shift);
        Check(Step(KbModifiers.RightShift) == 4 && Step(KbModifiers.LeftCtrl) == 10, "independent nudge reset");
        Reset(player, ctrl);
        Check(!Changed(player) && Step(KbModifiers.LeftCtrl) == 16, "restore default nudge distances");
        Console.WriteLine("PASS: nudge modifiers, custom distances and player preference resets.");
        var lengths = Item("ruler_numbers");
        int Mode() => (int)Call("ValueOnPage", player, lengths);
        Check(Mode() == 0, "ruler numbers default off");
        foreach (int choice in new[] { 1, 2 })
        {
            Call("Apply", player, lengths, choice);
            Check(Mode() == choice && Changed(player) && !Changed(world) && !Changed(defaults), "player ruler numbers");
        }
        Reset(player, lengths);
        Check(Mode() == 0 && !Changed(player), "reset ruler numbers");
        var indicator = Item("material_indicator");
        Call("Apply", player, indicator, false);
        Check(Changed(player) && !Changed(world) && !Changed(defaults), "checkbox affects only its own tab");
        Reset(player, indicator);
        Check(!Changed(player), "resetting the only checkbox disables restore");
        foreach (var key in new[] { "pollution_days_to_average", "radiation_days_to_average" })
        {
            var item = Item(key);
            int factory = (int)Call("Target", defaults, item);
            Call("Apply", defaults, item, 0);
            Call("Apply", defaults, item, 45);
            Check(Changed(defaults) && Changed(world) && (int)Call("ValueOnPage", world, item) == factory,
                key + " editing the reset target must leave the world intact");
            Call("Apply", world, item, 0);
            Check((int)Call("ValueOnPage", world, item) == 0, key + " disable collection");
            Call("Apply", world, item, 1);
            Check((int)Call("ValueOnPage", world, item) == 1, key + " step up from zero");
            Reset(world, item);
            Check(!Changed(world) && (int)Call("ValueOnPage", world, item) == 45, key + " world reset");
            Reset(defaults, item);
            Check(!Changed(defaults) && Changed(world), key + " default reset");
            Reset(world, item);
            Check(!Changed(world) && (int)Call("ValueOnPage", world, item) == factory, key + " factory reset");
        }
        Console.WriteLine("PASS: tab reset availability, checkbox changes and averaging edits on both tabs.");
    }
}
