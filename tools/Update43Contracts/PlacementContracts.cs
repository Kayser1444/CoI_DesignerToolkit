// CoI Designer Toolkit
// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
using System.Reflection;

public static partial class Program
{
    private static void PlacementContracts(string mod)
    {
        var rules = Assembly.LoadFrom(mod).GetType("CoIDesignerToolkit.PlacementRules", true)!;
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
        var category = rules.GetMethod("Category", flags)!;
        var score = rules.GetMethod("Score", flags)!;
        var fill = rules.GetMethod("MagnetFill", flags)!;
        int Fill(int matched, int total) => (int)fill.Invoke(null, new object[] { matched, total })!;
        var votes = rules.GetNestedType("Votes", BindingFlags.NonPublic)!;
        var direction = rules.GetMethod("Cardinal", flags)!;
        int Category(bool error, bool suppressed, bool confirm, bool match) =>
            (int)category.Invoke(null, new object[] { error, suppressed, confirm, match })!;
        int Cardinal(float yaw, int previous = -1) =>
            (int)direction.Invoke(null, new object[] { yaw, previous })!;
        double Score(int weight, int x = 0, int y = 0, int z = 0, bool held = false, int blocked = 0, int links = 0)
        {
            object evidence = Activator.CreateInstance(votes)!;
            foreach (var pair in new[] { ("Weight", weight), ("Blocked", blocked), ("Connections", links) })
                votes.GetField(pair.Item1, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(evidence, pair.Item2);
            return (double)score.Invoke(null, new object[] { evidence, x, y, z, held })!;
        }

        Check(Category(true, false, true, true) == 0, "Skip outranks replacement and connection");
        Check(Category(true, true, false, true) == 1, "Overridable validation outranks connection");
        Check(Category(false, false, true, true) == 1, "Valid replacement requiring consent");
        Check(Category(false, false, false, true) == 2, "Unobstructed match");
        Check(Category(false, false, false, false) == -1, "Empty construction is unclassified");
        Check(Fill(0, 0) == 0 && Fill(0, 34) == 0, "Empty magnet without a match");
        Check(Fill(1, 1000) >= 2 && Fill(1, 1000) < Fill(17, 34), "One connection stays visible");
        Check(Fill(17, 34) == Fill(1, 2) && Fill(1, 2) < Fill(33, 34), "Fill follows the matched fraction");
        Check(Fill(999, 1000) < Fill(1, 1) && Fill(34, 34) == 13, "Only complete matches fill the magnet");
        Check(Score(0) == 0 && Score(5) > 0, "Exact match requires positive evidence");
        Check(Score(5, -4, 4, -2) > 0 && Score(5, 5) == 0 && Score(5, z: 3) == 0, "Search window");
        Check(Score(2, 1, 1, links: 1) > 0 && Score(2, 2, links: 1) == 0, "One connection is local");
        Check(Score(4, 3, 0, links: 2) > 0, "Several connections can align an extension");
        Check(Score(5, z: 1) < Score(5) && Score(10, z: 1) > Score(5), "Vertical preference");
        Check(Score(5, 3, held: true) > Score(5, -3) && Score(5, 4, held: true) < Score(5, -2),
            "Hold at midpoint and release towards the closer line");
        Check(Score(176, 4, 4, blocked: 1) > Score(12) && Score(40, blocked: 2) < Score(40, blocked: 1),
            "Strong alignment with one conflict, proportional penalty");
        Check(Cardinal(0) == 0 && Cardinal(90) == 1 && Cardinal(180) == 2 && Cardinal(-90) == 3,
            "Camera-relative cardinal axes");
        Check(Cardinal(46, 0) == 0 && Cardinal(44, 1) == 1 && Cardinal(49, 0) == 1 && Cardinal(359, 0) == 0,
            "Camera diagonal tolerance and wraparound");
        Console.WriteLine("Placement contracts passed.");
    }
}
