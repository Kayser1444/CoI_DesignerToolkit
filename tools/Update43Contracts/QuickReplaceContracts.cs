using System.Reflection;
using System.Runtime.CompilerServices;
using Mafi;
using Mafi.Core;
using Mafi.Core.Entities;
using Mafi.Core.Prototypes;
using Mafi.Collections.ImmutableCollections;
using Mafi.Core.Entities.Static.Layout;
using Mafi.Core.Factory.Transports;
using Mafi.Core.Factory.Zippers;
using Mafi.Core.Ports.Io;
using Mafi.Unity.Ports.Io;
using Mafi.Unity.Utils;

public static partial class Program
{
    private static void QuickReplaceContracts(string mod)
    {
        const BindingFlags hidden = BindingFlags.Static | BindingFlags.NonPublic;
        var orders = Assembly.LoadFrom(mod).GetType("CoIDesignerToolkit.BuildingMoveOrders", true)!;
        var section = orders.GetMethod("TrySection", hidden)!;
        var fits = orders.GetMethod("FitsPorts", hidden)!;
        static T Empty<T>() => (T)RuntimeHelpers.GetUninitializedObject(typeof(T));
        var proto = Empty<TransportProto>();
        var shape = Empty<IoPortShapeProto>();
        Set(shape, "<Id>k__BackingField", new Mafi.Core.Prototypes.Proto.ID("Contracts.Flat"));
        Set(proto, "PortsShape", shape);
        var belt = Empty<Transport>();
        Set(belt, "m_proto", proto);
        Set(belt, "m_startInputPort", Empty<IoPort>());
        Set(belt, "m_endOutputPort", Empty<IoPort>());
        var layout = Empty<EntityLayout>();
        var zipper = Empty<ZipperProto>();
        Set(zipper, "<Layout>k__BackingField", layout);
        var start = new Tile3i(10, 10, 2);
        Check(TransportTrajectory.TryCreateFromPivots(proto, ImmutableArray.Create(start, start.AddX(8)), null, null,
            out var path, out var error), "create belt: " + error);
        bool Cut(out CanCutOutTransportTrajResult result, params int[] offsets)
        {
            var tiles = offsets.Select(x => start.AddX(x)).ToList();
            object[] args = { path, tiles, tiles.Select(t => t.Xy).ToHashSet(), default(CanCutOutTransportTrajResult) };
            bool ok = (bool)section.Invoke(null, args)!;
            result = (CanCutOutTransportTrajResult)args[3];
            return ok;
        }
        IoPortTemplate Port(int x, IoPortType type, Direction90 direction) =>
            new(new PortSpec('A', type, shape, false), new RelTile3i(x, 0, 0), direction);
        bool Accept(CanCutOutTransportTrajResult cut, params IoPortTemplate[] ports)
        {
            Set(layout, "Ports", ImmutableArray.Create(ports));
            return (bool)fits.Invoke(null, new object[] { zipper, new TileTransform(cut.CutOutSubTransport.Value.Pivots.First), belt, cut })!;
        }
        var input = Port(0, IoPortType.Input, Direction90.MinusX);
        var output = Port(2, IoPortType.Output, Direction90.PlusX);
        Check(Cut(out var middle, 5, 3, 4) && Accept(middle, input, output), "two aligned ports accept a middle cut");
        Check(!Accept(middle, input) && !Accept(middle, output), "neither surviving side may be stranded");
        Check(!Accept(middle, input, Port(2, IoPortType.Input, Direction90.PlusX)), "wrong flow rejected");
        Check(!Accept(middle, input, Port(2, IoPortType.Output, Direction90.MinusX)), "wrong facing rejected");
        Check(!Cut(out _, 3, 5), "do not remove a section crossing a gap in the footprint");
        Check(Cut(out var entire, Enumerable.Range(0, 9).ToArray()) && Accept(entire),
            "a wholly covered disconnected belt has no external ends to preserve");
        Check(Cut(out var tail, 8) && Accept(tail, input), "single last tile only needs an input");
        Check(Cut(out var head, 0) && Accept(head, Port(0, IoPortType.Output, Direction90.PlusX)), "single first tile only needs an output");
        var loose = Empty<IoPortShapeProto>();
        Set(loose, "<Id>k__BackingField", new Mafi.Core.Prototypes.Proto.ID("Contracts.Loose"));
        Set(proto, "PortsShape", loose);
        Check(!Accept(middle, input, output), "wrong belt shape rejected");
        var db = new ProtosDb();
        Set(zipper, "<Id>k__BackingField", new Proto.ID("Contracts.Balancer"));
        db.Add(zipper);
        Set(layout, "CoreMax", new RelTile2i(1, 1));
        var ports = new List<IoPortTemplate>();
        for (int i = 0; i < 2; i++)
        {
            void Add(int x, int y, Direction90 facing) => ports.Add(new IoPortTemplate(
                new PortSpec((char)('A' + ports.Count), IoPortType.Any, shape, true), new RelTile3i(x, y, 0), facing));
            Add(0, i, Direction90.MinusX);
            Add(1, i, Direction90.PlusX);
            Add(i, 0, Direction90.MinusY);
            Add(i, 1, Direction90.PlusY);
        }
        Set(layout, "Ports", ports.ToImmutableArray());
        var source = new EntityConfigData(zipper, new ConfigSerializationContext(null, db, null, null))
            { Transform = new TileTransform(start) };
        source.SetForceEvenOutputs(true);
        source.SetPrioritizedPorts(ImmutableArray.Create(true, false, false, false, false, false, false, false));
        var remap = orders.GetMethod("Remap", hidden)!;
        foreach (bool flip in new[] { false, true })
        for (int angle = 0; angle < 4; angle++)
        {
            var destination = new TileTransform(start, new Rotation90(angle), flip);
            var copy = (EntityConfigData)remap.Invoke(null, new object[] { source, destination })!;
            var flags = copy.GetPrioritizedPorts()!.Value;
            Check(copy.Transform == destination && copy.GetForceEvenOutputs() == true && flags.Count(x => x) == 1,
                "reconfiguration retains one priority and the even-output setting");
            var mapped = ports[Enumerable.Range(0, 8).Single(j => flags[j])];
            Check(mapped.GetPosition(layout, destination) == ports[0].GetPosition(layout, source.Transform.Value)
                && mapped.GetDirection(destination) == ports[0].GetDirection(source.Transform.Value),
                "the prioritized port stays on the same physical edge");
        }
        Check(source.Transform == new TileTransform(start) && source.GetPrioritizedPorts()!.Value[0],
            "reconfiguration leaves the clipboard intact");
        Console.WriteLine("PASS: geometric balancer priorities and settings across eight orientations.");
        Console.WriteLine("PASS: quick replace checks both surviving ends, single-tile ends, footprint, facing and flow.");
        var preview = orders.Assembly.GetType("CoIDesignerToolkit.CompletedBuildingCut+PortIcons", true)!;
        var plug = preview.GetMethod("Plug", hidden)!;
        var pending = (PortHighlightSpec)plug.Invoke(null, new[] { Enum.Parse(plug.GetParameters()[0].ParameterType, "Pending") })!;
        var normal = IoPortsRenderer.ICON_PORT_CAN_CONNECT;
        var replacement = pending.IconSpec!.Value;
        foreach (bool pendingFirst in new[] { true, false })
        {
            // IconProvider caches the material on first use, keyed by MultiIconSpec.
            var cache = new Mafi.Collections.Dict<MultiIconSpec, ColorRgba>();
            ColorRgba Lookup(MultiIconSpec spec)
            {
                if (cache.TryGetValue(spec, out var color)) return color;
                cache.Add(spec, spec.Color);
                return spec.Color;
            }
            if (pendingFirst) Lookup(replacement);
            Check(Lookup(normal).Equals(normal.Color), "ordinary belt plug inherited amber from Quick replace");
            Check(Lookup(replacement).Equals(normal.Color), "pending icon must request the unmodified vanilla material");
            Check(!pending.HighlightColor!.Value.Equals(IoPortsRenderer.HIGHLIGHT_OK), "pending highlight must remain distinct");
        }
        Console.WriteLine("PASS: ordinary belt plugs stay green in both icon cache orders.");
    }
}
