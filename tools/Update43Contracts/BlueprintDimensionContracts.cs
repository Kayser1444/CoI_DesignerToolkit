using System.Reflection;
using Mafi;
using Mafi.Collections.ImmutableCollections;
using Mafi.Core;
using Mafi.Core.Entities;
using Mafi.Core.Entities.Static.Layout;
using Mafi.Core.Ports.Io;

public static partial class Program
{
    private static void BlueprintDimensionContracts(string mod)
    {
        var type = Assembly.LoadFrom(mod).GetType("CoIDesignerToolkit.BlueprintBounds", true)!;
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var addLayout = type.GetMethod("AddLayout", flags)!;
        var addSurface = type.GetMethod("AddSurface", flags)!;
        var addPivot = type.GetMethod("AddPivot", flags)!;
        var size = type.GetProperty("Size", flags)!;
        (int X, int Y, int Height) Size(object bounds) => ((int, int, int))size.GetValue(bounds)!;

        var layout = new EntityLayout("fixture", ImmutableArray.Create(
            new LayoutTile(RelTile2i.Zero, 0, new ThicknessIRange(-2, 1)),
            new LayoutTile(new RelTile2i(3, 1), 1, new ThicknessIRange(0, 3))),
            ImmutableArray<TerrainVertexRel>.Empty, ImmutableArray<IoPortTemplate>.Empty, EntityLayoutParams.DEFAULT, 0);
        foreach (var rotation in Rotation90.AllRotations)
        foreach (bool mirror in new[] { false, true })
        {
            var buildings = Activator.CreateInstance(type)!;
            addLayout.Invoke(buildings, new object[] { layout, new TileTransform(new Tile3i(26, 13, 8), rotation, mirror) });
            bool swapped = rotation == Rotation90.Deg90 || rotation == Rotation90.Deg270;
            Check(Size(buildings) == (swapped ? (2, 4, 5) : (4, 2, 5)), "Rotated building bounds or foundation lost.");
            addLayout.Invoke(buildings, new object[] { layout, new TileTransform(new Tile3i(26, 13, 15), rotation, mirror) });
            Check(Size(buildings).Height == 12, "Stacked geometry lost its saved relative elevation.");
        }
        var mixed = Activator.CreateInstance(type)!;
        addSurface.Invoke(mixed, new object[] { new TileSurfaceCopyPasteData(default, new Tile2i(11, 5), 10, 4) });
        Check(Size(mixed) == (10, 4, 0), "Surface-only footprint gained volume.");
        addSurface.Invoke(mixed, new object[] { new TileSurfaceCopyPasteData(default, new Tile2i(7, 11), 2, 1) });
        addPivot.Invoke(mixed, new object[] { new Tile3i(14, 14, 7) });
        Check(Size(mixed) == (14, 10, 1), "Decal, surface or single-tile transport excluded.");
        addPivot.Invoke(mixed, new object[] { new Tile3i(24, 14, 11) });
        Check(Size(mixed) == (18, 10, 5), "Transport endpoint or vertical thickness lost.");
        Console.WriteLine("PASS: saved blueprint dimensions include rotations, mirrors, foundations, stacks, surfaces and transports.");
    }
}
