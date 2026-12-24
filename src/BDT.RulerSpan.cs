// CoI Designer Toolkit
// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
//
// Unofficial mod for Captain of Industry. Captain of Industry, MaFi Games, and
// related trademarks, code, and assets belong to MaFi Games. This repository is
// intended to contain only original mod code/configuration; if MaFi Games material
// is included by mistake, I intend to correct it promptly upon discovery or notice.
using System;
using Mafi;

namespace CoIDesignerToolkit;

/// <summary>Horizontal measurements use tile centres. The footprint includes both endpoint tiles.</summary>
internal readonly struct RulerSpan
{
    internal readonly Tile2i Start, End;
    internal RulerSpan(Tile2i start, Tile2i end) { Start = start; End = end; }

    internal int X => Math.Abs(End.X - Start.X);
    internal int Y => Math.Abs(End.Y - Start.Y);
    internal double Length => Math.Sqrt((double)X * X + (double)Y * Y);
    // A straight ruler counts one row or column, without adding a perpendicular side.
    internal double InclusiveLength => X == 0 || Y == 0 ? X + Y + 1
        : Math.Sqrt((double)(X + 1) * (X + 1) + (double)(Y + 1) * (Y + 1));
    internal Tile2i Corner => new(End.X, Start.Y);
    internal Vector2f Midpoint => Mid(Start, End);

    // Keep the half tile when a midpoint falls exactly on a tile boundary.
    internal static Vector2f Mid(Tile2i a, Tile2i b) => new(
        Fix32.FromFraction(a.X + b.X + 1, 2), Fix32.FromFraction(a.Y + b.Y + 1, 2));

    internal enum Grip { Draw, Start, End, Move }

    internal Grip Pick(Tile2i tile, bool moveEndpoint)
    {
        if (tile == End) return moveEndpoint ? Grip.Move : Grip.End;
        if (tile == Start) return moveEndpoint ? Grip.Move : Grip.Start;

        // A tile is on the line if the segment crosses its square. Test the
        // projection on the perpendicular without rounding the slope.
        int x = tile.X - Start.X, y = tile.Y - Start.Y;
        int dx = End.X - Start.X, dy = End.Y - Start.Y;
        return tile.X >= Math.Min(Start.X, End.X) && tile.X <= Math.Max(Start.X, End.X) &&
               tile.Y >= Math.Min(Start.Y, End.Y) && tile.Y <= Math.Max(Start.Y, End.Y) &&
               2L * Math.Abs((long)x * dy - (long)y * dx) <= X + Y
            ? Grip.Move : Grip.Draw;
    }

    // Rank handles ahead of lines, then compare distances from the tile centre.
    internal double PickDistance(Tile2i tile)
    {
        switch (Pick(tile, false))
        {
            case Grip.Draw: return double.PositiveInfinity;
            case Grip.Start:
            case Grip.End: return -1;
            default:
                double cross = (double)(tile.X - Start.X) * (End.Y - Start.Y)
                             - (double)(tile.Y - Start.Y) * (End.X - Start.X);
                return Math.Abs(cross) / Length;
        }
    }

    internal RulerSpan Drag(Grip grip, Tile2i down, Tile2i now, Tile2i min, Tile2i max)
    {
        switch (grip)
        {
            case Grip.Start: return new RulerSpan(now, End);
            case Grip.End: return new RulerSpan(Start, now);
            case Grip.Move:
                // Clamp the translation as a whole so the ruler never shrinks at a map edge.
                int dx = Shift(now.X - down.X, Start.X, End.X, min.X, max.X);
                int dy = Shift(now.Y - down.Y, Start.Y, End.Y, min.Y, max.Y);
                var delta = new RelTile2i(dx, dy);
                return new RulerSpan(Start + delta, End + delta);
            default: return new RulerSpan(down, now);
        }
    }

    private static int Shift(int delta, int a, int b, int min, int max) =>
        Math.Max(min - Math.Min(a, b), Math.Min(max - Math.Max(a, b), delta));
}
