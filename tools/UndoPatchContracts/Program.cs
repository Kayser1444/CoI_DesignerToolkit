using System;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;

internal static class Program
{
    private static int Main(string[] args)
    {
        string root = Path.GetFullPath(args[0]), managed = Path.GetFullPath(args[1]);
        AppDomain.CurrentDomain.AssemblyResolve += (_, request) =>
        {
            foreach (string directory in new[] { root, managed })
            {
                string path = Path.Combine(directory, new AssemblyName(request.Name).Name + ".dll");
                if (File.Exists(path)) return Assembly.LoadFrom(path);
            }
            return null;
        };
        try
        {
            Assembly mod = Assembly.LoadFrom(Path.Combine(root, "DesignerToolkit.dll"));
            var shipped = AssemblyName.GetAssemblyName(Path.Combine(root, "0Harmony.dll"));
            if (shipped.Version != typeof(Harmony).Assembly.GetName().Version)
                throw new InvalidOperationException("Match the fixture's Harmony version to " + shipped.Version);
            var harmony = new Harmony("BDT.UndoPatchContracts");
            try
            {
                Type[] patches = mod.GetType("CoIDesignerToolkit.UndoPatches", true)
                    .GetNestedTypes(BindingFlags.NonPublic);
                if (patches.Length != 4) throw new InvalidOperationException("Expected all four undo hook groups.");
                foreach (Type patch in patches.OrderBy(p => p.Name))
                {
                    var methods = harmony.CreateClassProcessor(patch).Patch();
                    if (methods == null || !methods.Any())
                        throw new InvalidOperationException("No hook installed for " + patch.Name);
                    Console.WriteLine("PASS: " + patch.Name + " installs against the actual game assembly.");
                }
            }
            finally
            {
                // Release the fixture's detours while the runtime still owns the patched methods.
                harmony.UnpatchAll(harmony.Id);
            }
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }
}
