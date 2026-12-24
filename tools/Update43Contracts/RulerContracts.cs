// CoI Designer Toolkit
// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
using System.Reflection;
using Mafi;

public static partial class Program
{
    private static void RulerContracts(string mod)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var type = Assembly.LoadFrom(mod).GetType("CoIDesignerToolkit.RulerSpan", true)!;
        var create = type.GetConstructors(flags).Single();
        object Span(Tile2i a, Tile2i b) => create.Invoke(new object[] { a, b });
        T Read<T>(object span, string name) => (T)type.GetProperty(name, flags)!.GetValue(span)!;
        object Grip(object span, Tile2i at, bool shift = false) =>
            type.GetMethod("Pick", flags)!.Invoke(span, new object[] { at, shift })!;
        object Drag(object span, Tile2i down, Tile2i to) =>
            type.GetMethod("Drag", flags)!.Invoke(span, new object[]
                { Grip(span, down), down, to, new Tile2i(1, 1), new Tile2i(40, 40) })!;
        Tile2i End(object span, string name) => (Tile2i)type.GetField(name, flags)!.GetValue(span)!;

        var a = new Tile2i(8, 8);
        var b = new Tile2i(11, 12);
        var ruler = Span(a, b);
        Check(Read<double>(Span(a, a), "Length") == 0, "single-tile ruler");
        Check(Read<int>(ruler, "X") == 3 && Read<int>(ruler, "Y") == 4 && Read<double>(ruler, "Length") == 5,
            "centre-to-centre distance");
        Check(Read<Vector2f>(ruler, "Midpoint") == new Vector2f(10, Fix32.FromFraction(21, 2)), "exact half-tile midpoint");
        Check(Read<Vector2f>(Span(b, a), "Midpoint") == Read<Vector2f>(ruler, "Midpoint"), "reversing the ruler");
        Check(Grip(ruler, a).ToString() == "Start" && Grip(ruler, b).ToString() == "End", "both endpoints");
        Check(Grip(ruler, a, true).ToString() == "Move" && Grip(Span(a, a), a).ToString() == "End", "short guides");
        Check(Grip(ruler, new Tile2i(9, 10)).ToString() == "Move" &&
              Grip(ruler, new Tile2i(10, 10)).ToString() == "Move", "either tile beside a midpoint on a boundary");
        Check(Grip(ruler, new Tile2i(8, 12)).ToString() == "Draw", "empty space starts a new ruler");

        double Rank(object span) => (double)type.GetMethod("PickDistance", flags)!.Invoke(span, new object[] { a })!;
        var through = Span(new Tile2i(6, 8), new Tile2i(10, 8));
        var nearby = Span(new Tile2i(6, 8), new Tile2i(11, 9));
        Check(Rank(ruler) < Rank(through) && Rank(through) < Rank(nearby) && double.IsFinite(Rank(nearby)),
            "handles beat crossing lines and closer lines beat other lines in the same tile");
        Check(Rank(Span(a, a)) == Rank(ruler) && double.IsPositiveInfinity(Rank(Span(b, b))),
            "single-tile rulers select only their handle");

        Check(Read<double>(ruler, "InclusiveLength") == Math.Sqrt(41)
            && Read<double>(Span(a, a), "InclusiveLength") == 1
            && Read<double>(Span(a, new Tile2i(8, 12)), "InclusiveLength") == 5
            && Read<double>(Span(new Tile2i(11, 8), a), "InclusiveLength") == 4, "inclusive ruler dimensions");

        var resized = Drag(ruler, a, new Tile2i(14, 16));
        Check(End(resized, "End") == b && Read<double>(resized, "Length") == 5, "resize past the other end");
        var straight = Drag(ruler, b, new Tile2i(8, 30));
        Check(End(straight, "Start") == a && Read<double>(straight, "Length") == 22, "straight span");
        var moved = Drag(ruler, new Tile2i(9, 10), new Tile2i(1, 40));
        Check(End(moved, "Start") == new Tile2i(1, 36) && End(moved, "End") == new Tile2i(4, 40),
            "translation clamps both ends together at the map limits");
        Console.WriteLine("PASS: tile ruler geometry, midpoint, drawing, endpoint resize and bounded movement.");
    }
}
