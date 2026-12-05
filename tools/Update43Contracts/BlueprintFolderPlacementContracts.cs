using System.Reflection;
using System.Runtime.CompilerServices;
using Mafi;
using Mafi.Collections.ImmutableCollections;
using Mafi.Core;
using Mafi.Core.Entities;
using Mafi.Core.Entities.Blueprints;
using Mafi.Core.Factory.Zippers;
using Mafi.Core.Prototypes;

public static partial class Program
{
    private static void BlueprintFolderPlacementContracts(string mod)
    {
        MethodInfo boundsMethod = Assembly.LoadFrom(mod).GetType("CoIDesignerToolkit.BlueprintExport", true)!
            .GetMethod("GetBatchPlacementBounds", BindingFlags.NonPublic | BindingFlags.Static)!;
        var context = new ConfigSerializationContext(null, new ProtosDb(), null, null);
        var proto = (ZipperProto)RuntimeHelpers.GetUninitializedObject(typeof(ZipperProto));
        Set(proto, "<Id>k__BackingField", new Proto.ID("Contracts.ElevatedBalancer"));
        var distantHint = new Tile2i(1670, 1056);
        var layout = new EntityConfigData(proto, context)
        {
            Transform = new TileTransform(new Tile3i(7, 26, 1)),
            Pillars = ImmutableArray.Create(distantHint),
        };
        Type blueprintType = typeof(IBlueprint).Assembly.GetType("Mafi.Core.Entities.Blueprints.Blueprint", true)!;
        var blueprint = (IBlueprint)RuntimeHelpers.GetUninitializedObject(blueprintType);
        Set(blueprint, "<Items>k__BackingField", ImmutableArray.Create(layout));
        Set(blueprint, "<Surfaces>k__BackingField", ImmutableArray<TileSurfaceCopyPasteData>.Empty);
        Set(blueprint, "<Decals>k__BackingField", ImmutableArray<TileSurfaceCopyPasteData>.Empty);

        var (min, max) = ((Tile2i, Tile2i))boundsMethod.Invoke(null, new object[] { blueprint })!;
        Check(min == new Tile2i(7, 26) && max == min,
            "legacy world-space pillar hints do not push a folder blueprint past the batch grid limit");
        Check(layout.Pillars!.Value[0] == distantHint, "batch bounds leave saved pillar data intact");
        Console.WriteLine("PASS: blueprint folder placement uses geometry even with distant saved pillar hints.");
    }
}
