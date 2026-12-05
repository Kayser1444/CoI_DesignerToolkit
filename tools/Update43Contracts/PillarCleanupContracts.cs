using System.Reflection;
using System.Runtime.CompilerServices;
using Mafi;
using Mafi.Collections.ImmutableCollections;
using Mafi.Core;
using Mafi.Core.Entities;
using Mafi.Core.Factory.Transports;
using Mafi.Core.Factory.Zippers;
using Mafi.Core.Prototypes;

public static partial class Program
{
    private static void PillarCleanupContracts(string mod)
    {
        Type cleanup = Assembly.LoadFrom(mod).GetType("CoIDesignerToolkit.PillarCleanup", true)!;
        MethodInfo prune = cleanup.GetMethod("PruneBlueprintHints", BindingFlags.Static | BindingFlags.NonPublic)!;
        var protos = new ProtosDb();
        var context = new ConfigSerializationContext(null, protos, null, null);
        var proto = (TransportProto)RuntimeHelpers.GetUninitializedObject(typeof(TransportProto));
        Set(proto, "<Id>k__BackingField", new Proto.ID("Contracts.ElevatedRoute"));
        Set(proto, "MaxPillarSupportRadius", new RelTile1i(2));
        protos.Add(proto);
        var start = new Tile3i(10, 10, 5);
        Tile2i high = start.AddX(1).Xy;
        Tile2i low = start.AddX(2).Xy;
        Tile2i outside = start.AddX(9).Xy;
        var path = Route(start, start.AddX(3), high, low, outside);

        var pruned = Trim(_ => false, path);
        Check(Hints(pruned[0]).SequenceEqual(new[] { low }),
            "capture removes the higher-clearance pillar first and retains the other when both cannot go");
        Check(Hints(path).SequenceEqual(new[] { high, low, outside }),
            "capture leaves its input untouched and drops hints outside the captured route");

        var shared = Route(start.AddX(1).AddZ(2), start.AddX(1).AddZ(2).AddY(2), high);
        var sharedPruned = Trim(_ => false, path, shared);
        Check(Hints(sharedPruned[0]).SequenceEqual(new[] { high }) && Hints(sharedPruned[1]).SequenceEqual(new[] { high }),
            "removing one shared pillar would leave a second route unsupported");

        var layoutProto = (ZipperProto)RuntimeHelpers.GetUninitializedObject(typeof(ZipperProto));
        Set(layoutProto, "<Id>k__BackingField", new Proto.ID("Contracts.SupportLayout"));
        protos.Add(layoutProto);
        var layout = new EntityConfigData(layoutProto, context)
        {
            Transform = new TileTransform(start.AddX(1)),
            Pillars = ImmutableArray.Create(high),
        };
        var layoutPruned = Trim(_ => false, path, layout);
        Check(Hints(layoutPruned[0]).SequenceEqual(new[] { high }),
            "layout support positions still protect matching transport hints");
        Check(layoutPruned[1].Pillars == null && layoutPruned[1].Transform == layout.Transform &&
            layoutPruned[1].Prototype.Value == layoutProto && Hints(layout).SequenceEqual(new[] { high }),
            "capture omits world-space layout hints while retaining the layout placement and the input config");
        Check(Trim(_ => false, layout)[0].Pillars == null,
            "layout-only blueprint capture also omits its world-space pillar hints");

        Check(Hints(Trim(_ => true, path)[0]).Length == 0,
            "ground-supported routes do not retain redundant pillar hints");
        Console.WriteLine("PASS: blueprint capture preserves required transport supports and discards world-space layout hints.");

        ImmutableArray<EntityConfigData> Trim(Func<Tile3i, bool> onGround, params EntityConfigData[] configs) =>
            (ImmutableArray<EntityConfigData>)prune.Invoke(null, new object[]
            {
                ImmutableArray.Create(configs), (Func<Tile2i, int>)(tile => tile == high ? 5 : 0), onGround,
            })!;

        EntityConfigData Route(Tile3i from, Tile3i to, params Tile2i[] hints)
        {
            Check(TransportTrajectory.TryCreateFromPivots(proto, ImmutableArray.Create(from, to), null, null,
                out var trajectory, out var error), "construct a native transport trajectory fixture " + error);
            return new EntityConfigData(proto, context) { Trajectory = trajectory, Pillars = ImmutableArray.Create(hints) };
        }

        static Tile2i[] Hints(EntityConfigData config) => config.Pillars?.AsEnumerable().ToArray() ?? Array.Empty<Tile2i>();
    }
}
