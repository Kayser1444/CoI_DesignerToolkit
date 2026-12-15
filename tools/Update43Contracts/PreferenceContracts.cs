using System.Reflection;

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
