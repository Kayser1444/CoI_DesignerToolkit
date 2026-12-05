using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using Mafi;
using Mafi.Collections;
using Mafi.Collections.ImmutableCollections;
using Mafi.Core;
using Mafi.Core.Buildings.Storages;
using Mafi.Core.Entities;
using Mafi.Core.Entities.Static;
using Mafi.Core.Entities.Static.Commands;
using Mafi.Core.Entities.Static.Layout;
using Mafi.Core.Factory.Lifts;
using Mafi.Core.Factory.Sorters;
using Mafi.Core.Factory.Transports;
using Mafi.Core.Factory.Zippers;
using Mafi.Core.Mods;
using Mafi.Core.Ports;
using Mafi.Core.Ports.Io;
using Mafi.Core.Prototypes;
using Mafi.Core.Terrain;

public static partial class Program
{
    private static void TransportCleanupContracts(string mod)
    {
        Type toolType = Assembly.LoadFrom(mod).GetType("CoIDesignerToolkit.TransportCleanupTool", true)!;
        object tool = RuntimeHelpers.GetUninitializedObject(toolType);
        var entities = new LystMutableDuringIter<IEntity>();
        var manager = (EntitiesManager)RuntimeHelpers.GetUninitializedObject(typeof(EntitiesManager));
        Set(manager, "m_entitiesLinear", entities);
        Set(tool, "m_entitiesManager", manager);

        var inside = new Tile3i(15, 15, 0);
        var outside = new Tile3i(25, 25, 0);
        RectangleTerrainArea2i area = RectangleTerrainArea2i.FromTwoPositions(new Tile2i(10, 10), new Tile2i(20, 20));
        MethodInfo find = toolType.GetMethod("FindMatches", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var cases = new List<(IEntity Entity, string Case, bool Selected)>();
        foreach (Type type in new[] { typeof(Lift), typeof(Zipper), typeof(MiniZipper), typeof(Sorter) })
        {
            AddLayout(type, inside, 0, "zero connections", selected: true);
            AddLayout(type, inside, 1, "one connection", selected: true);
            AddLayout(type, inside, 2, "two connections", selected: false);
            if (type != typeof(Lift))
                AddLayout(type, inside, 3, "three connections", selected: false);
            AddLayout(type, outside, 0, "outside selection", selected: false);
            AddLayout(type, inside, 0, "destroyed", selected: false, destroyed: true);
        }
        AddTransport(inside, connected: false, selected: true);
        AddTransport(inside, connected: true, selected: false);
        AddTransport(outside, connected: false, selected: false);

        var matches = new HashSet<IEntity>(Find(), ReferenceEqualityComparer.Instance);
        string[] errors = cases.Where(test => matches.Contains(test.Entity) != test.Selected)
            .Select(test => $"{test.Entity.GetType().Name}, {test.Case}: expected {(test.Selected ? "selected" : "skipped")}")
            .ToArray();
        Check(errors.Length == 0, "Transport cleanup selection failed. " + string.Join("; ", errors));

        IEntityWithPorts lift = (IEntityWithPorts)cases.First(test => test.Entity is Lift && test.Case == "one connection").Entity;
        Connect(lift, 1, MakeLayout(typeof(Storage), outside), 0);
        Check(!Find().Contains(lift), "A lift that gains its second connection is skipped when cleanup checks it again.");
        Console.WriteLine("PASS: transport cleanup area selection respects type, position, and zero/one versus two-or-more port connections.");

        entities = new LystMutableDuringIter<IEntity>();
        Set(manager, "m_entitiesLinear", entities);
        var outsideAnchor = MakeLayout(typeof(Lift), outside);
        IEntityWithPorts[] chain = Enumerable.Range(0, 23)
            .Select(index => index switch
            {
                3 => MakeLayout(typeof(Lift), inside),
                7 => MakeLayout(typeof(Zipper), inside),
                11 => MakeLayout(typeof(MiniZipper), inside),
                15 => MakeLayout(typeof(Sorter), inside),
                _ => MakeTransport(inside),
            }).ToArray();
        Connect(outsideAnchor, 0, chain[0], 0);
        for (int i = 1; i < chain.Length; i++)
            Connect(chain[i - 1], 1, chain[i], 0);
        IEntityWithPorts[] removalOrder = Enumerable.Reverse(chain).ToArray();
        foreach (IEntityWithPorts entity in removalOrder)
            Track(entity, "long chain", selected: false);
        Track(outsideAnchor, "outside anchor", selected: false);

        var storage = MakeLayout(typeof(Storage), inside);
        var anchoredTransport = MakeTransport(inside);
        Connect(storage, 0, anchoredTransport, 0);
        Connect(anchoredTransport, 1, outsideAnchor, 1);
        Track(storage, "ordinary building with one connected port", selected: false);
        Track(anchoredTransport, "connected to an ordinary building and an outside lift", selected: false);

        var loopTransport = MakeTransport(inside);
        var loopLift = MakeLayout(typeof(Lift), inside);
        var loopSorter = MakeLayout(typeof(Sorter), inside);
        Connect(loopTransport, 1, loopLift, 0);
        Connect(loopLift, 1, loopSorter, 0);
        Connect(loopSorter, 1, loopTransport, 0);
        Track(loopTransport, "closed loop", selected: false);
        Track(loopLift, "closed loop", selected: false);
        Track(loopSorter, "closed loop", selected: false);

        Check(Find().SequenceEqual(removalOrder.Take(20)),
            "Transport cleanup follows a mixed chain in removal order for 20 passes, preserving both anchored paths and loops.");
        Console.WriteLine("PASS: transport cleanup plans 20 passes across mixed transport chains, preserving external connections and closed loops.");

        TestCleanupUndo();

        IReadOnlyList<IEntityWithPorts> Find() =>
            (IReadOnlyList<IEntityWithPorts>)find.Invoke(tool, new object[] { area })!;

        void Track(IEntity entity, string scenario, bool selected)
        {
            Set(entity, "m_id", new EntityId(cases.Count + 1));
            entities.Add(entity);
            cases.Add((entity, scenario, selected));
        }

        void AddLayout(Type type, Tile3i position, int connections, string scenario, bool selected, bool destroyed = false)
        {
            var entity = MakeLayout(type, position);
            Set(entity, "<IsDestroyed>k__BackingField", destroyed);
            for (int i = 0; i < connections; i++)
                Connect(entity, i, MakeLayout(typeof(Storage), outside), 0);
            Track(entity, scenario, selected);
        }

        void AddTransport(Tile3i position, bool connected, bool selected)
        {
            var transport = MakeTransport(position);
            if (connected)
            {
                Connect(transport, 0, MakeLayout(typeof(Storage), outside), 0);
                Connect(transport, 1, MakeLayout(typeof(Storage), outside), 0);
            }
            Track(transport, connected ? "fully connected" : $"disconnected at {position}", selected);
        }

        static IEntityWithPorts MakeLayout(Type type, Tile3i position)
        {
            var entity = (IEntityWithPorts)RuntimeHelpers.GetUninitializedObject(type);
            Set(entity, "<CenterTile>k__BackingField", position);
            Set(entity, "<Ports>k__BackingField", MakePorts(entity, type == typeof(Lift) ? 2 : 4));
            return entity;
        }

        static IEntityWithPorts MakeTransport(Tile3i position)
        {
            var transport = (Transport)RuntimeHelpers.GetUninitializedObject(typeof(Transport));
            var trajectory = (TransportTrajectory)RuntimeHelpers.GetUninitializedObject(typeof(TransportTrajectory));
            Set(trajectory, "Pivots", ImmutableArray.Create(position));
            Set(transport, "m_trajectory", trajectory);
            Set(transport, "m_ports", MakePorts(transport, 2));
            return transport;
        }

        static ImmutableArray<IoPort> MakePorts(IEntityWithPorts owner, int count)
        {
            var ports = new ImmutableArrayBuilder<IoPort>(count);
            for (int i = 0; i < count; i++)
            {
                var port = (IoPort)RuntimeHelpers.GetUninitializedObject(typeof(IoPort));
                Set(port, "OwnerEntity", owner);
                ports[i] = port;
            }
            return ports.GetImmutableArrayAndClear();
        }

        static void Connect(IEntityWithPorts first, int firstIndex, IEntityWithPorts second, int secondIndex)
        {
            IoPort firstPort = first.Ports[firstIndex];
            IoPort secondPort = second.Ports[secondIndex];
            Set(firstPort, "<ConnectedPort>k__BackingField", (Option<IoPort>)secondPort);
            Set(secondPort, "<ConnectedPort>k__BackingField", (Option<IoPort>)firstPort);
        }

        void TestCleanupUndo()
        {
            const BindingFlags hiddenInstance = BindingFlags.Instance | BindingFlags.NonPublic;
            Type undoType = toolType.Assembly.GetType("CoIDesignerToolkit.UndoManager", true)!;
            FieldInfo singleton = undoType.GetField("s_instance", BindingFlags.Static | BindingFlags.NonPublic)!;
            var undo = RuntimeHelpers.GetUninitializedObject(undoType);
            var stack = (IList)Activator.CreateInstance(undoType.GetField("m_undoStack", hiddenInstance)!.FieldType)!;
            Set(undo, "m_undoStack", stack);
            Set(undo, "m_lock", new object());
            var clone = RuntimeHelpers.GetUninitializedObject(typeof(EntitiesCloneConfigHelper));
            Set(clone, "ConfigContext", new ConfigSerializationContext(null, new ProtosDb(), null, null));
            Set(undo, "m_cloneConfigHelper", clone);
            var world = DispatchProxy.Create<IEntitiesManager, CleanupWorldProbe>();
            var probe = (CleanupWorldProbe)(object)world;
            Set(tool, "m_entitiesManager", world);
            Set(undo, "m_entitiesManager", world);

            var proto = (TransportProto)RuntimeHelpers.GetUninitializedObject(typeof(TransportProto));
            Set(proto, "<Id>k__BackingField", new Proto.ID("Contracts.CleanupTransport"));
            var mod = DispatchProxy.Create<IMod, CleanupModProbe>();
            Set(proto, "<Mod>k__BackingField", mod);
            var connectorProto = (MiniZipperProto)RuntimeHelpers.GetUninitializedObject(typeof(MiniZipperProto));
            Set(connectorProto, "<Id>k__BackingField", new Proto.ID("Contracts.CleanupConnector"));
            Set(connectorProto, "<Mod>k__BackingField", mod);
            var context = (EntityContext)RuntimeHelpers.GetUninitializedObject(typeof(EntityContext));
            var construction = DispatchProxy.Create<IConstructionManager, CleanupConstructionProbe>();
            Set(context, "ConstructionManager", construction);
            Set(undo, "m_constructionManager", construction);
            var transports = RuntimeHelpers.GetUninitializedObject(typeof(TransportsManager));

            var built = AddTransportFixture(102, inside, ConstructionState.Constructed);
            var ghost = AddTransportFixture(103, inside.AddX(3), ConstructionState.InConstruction);
            var outsideLink = AddTransportFixture(104, outside, ConstructionState.Constructed);
            var connector = AddConnector(105, new TileTransform(inside.AddX(2)), ConstructionState.Constructed);
            Connect(outsideLink, 1, built, 0);
            Connect(built, 1, connector, 0);
            Connect(connector, 1, ghost, 0);

            singleton.SetValue(null, undo);
            try
            {
                toolType.GetMethod("ApplyPending", hiddenInstance)!.Invoke(tool, new object[] { new List<EntityId> { ghost.Id, connector.Id, built.Id } });
                Check(probe.Entities.Keys.SequenceEqual(new[] { outsideLink.Id }), "transport cleanup removes every confirmed pass");
                Check(stack.Count == 1, "one transport cleanup, including its later passes, creates one Ctrl+Z entry");

                var replacements = new List<IStaticEntity>();
                Set(undo, "m_construct", new CleanupReplayProbe(cmd =>
                {
                    Check(cmd.ApplyConfiguration && cmd.ConfigData.Length == 3,
                        "one native restoration command contains every removed transport configuration");
                    Check(cmd.ConfigData[0].Transform == connector.Transform && cmd.ConfigData[0].Prototype.Value == connectorProto,
                        "cleanup undo rebuilds the original connector layout before its routes");
                    Check(cmd.ConfigData[1].Trajectory.Value.Pivots.AsEnumerable().SequenceEqual(ghost.Trajectory.Pivots.AsEnumerable()) &&
                        cmd.ConfigData[2].Trajectory.Value.Pivots.AsEnumerable().SequenceEqual(built.Trajectory.Pivots.AsEnumerable()),
                        "cleanup undo retains the original route data for each belt or pipe");
                    foreach (EntityConfigData config in cmd.ConfigData)
                    {
                        int id = 201 + replacements.Count;
                        IStaticEntity replacement = config.Transform is { } transform
                            ? AddConnector(id, transform, ConstructionState.InConstruction)
                            : AddTransportFixture(id, config.Trajectory.Value.Pivots[0], ConstructionState.InConstruction);
                        replacements.Add(replacement);
                        probe.StaticEntityAdded.Invoke(replacement);
                    }
                    cmd.SetResultSuccess();
                }));
                object record = stack[0]!;
                object removed = record.GetType().GetField("RemovedTransports")!.GetValue(record)!;
                object? error = undoType.GetMethod("RestoreTransportCleanup", hiddenInstance)!.Invoke(undo, new[] { removed });
                Check(error == null && replacements[0].IsConstructed &&
                    replacements[1].ConstructionState == ConstructionState.InConstruction && replacements[2].IsConstructed,
                    "cleanup undo completes the previously built entities and preserves the ghost");
                Console.WriteLine("PASS: transport cleanup restores a mixed chain of built and ghost entities as one undo.");
            }
            finally
            {
                singleton.SetValue(null, null);
            }

            Transport AddTransportFixture(int id, Tile3i position, ConstructionState state)
            {
                var transport = (Transport)MakeTransport(position);
                Set(transport, "m_id", new EntityId(id));
                Set(transport, "<Context>k__BackingField", context);
                Set(transport, "<Prototype>k__BackingField", proto);
                typeof(StaticEntity).GetField("m_proto", hiddenInstance)!.SetValue(transport, proto);
                Set(transport, "m_constructionState", state);
                Set(transport, "<TransportManager>k__BackingField", transports);
                Check(TransportTrajectory.TryCreateFromPivots(proto, ImmutableArray.Create(position, position.AddX(1)), null, null,
                    out var trajectory, out string error), "construct native transport trajectory fixture " + error);
                Set(transport, "m_trajectory", trajectory);
                Set(trajectory, "m_tilesSupportInfo", ImmutableArray<TransportSupportInfo>.Empty);
                probe.Entities.Add(transport.Id, transport);
                return transport;
            }

            MiniZipper AddConnector(int id, TileTransform transform, ConstructionState state)
            {
                var entity = (MiniZipper)MakeLayout(typeof(MiniZipper), transform.Position);
                Set(entity, "m_id", new EntityId(id));
                Set(entity, "<Context>k__BackingField", context);
                Set(entity, "<Prototype>k__BackingField", connectorProto);
                typeof(StaticEntity).GetField("m_proto", hiddenInstance)!.SetValue(entity, connectorProto);
                typeof(LayoutEntityBase).GetProperty(nameof(LayoutEntityBase.Transform))!.SetValue(entity, transform);
                Set(entity, "m_constructionState", state);
                probe.Entities.Add(entity.Id, entity);
                return entity;
            }
        }
    }

    public class CleanupWorldProbe : DispatchProxy
    {
        public readonly Dictionary<EntityId, IEntityWithPorts> Entities = new();
        public readonly Event<IStaticEntity> StaticEntityAdded = new();

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            switch (targetMethod!.Name)
            {
                case "get_StaticEntityAdded":
                    return StaticEntityAdded;
                case nameof(IEntitiesManager.TryGetEntity):
                    args![1] = Entities.GetValueOrDefault((EntityId)args[0]!);
                    return args[1] != null;
                case nameof(IEntitiesManager.RemoveAndDestroyEntityNoChecks):
                    var entity = (IEntityWithPorts)args![0]!;
                    Entities.Remove(entity.Id);
                    foreach (IoPort port in entity.Ports)
                    {
                        if (port.ConnectedPort.HasValue)
                            Set(port.ConnectedPort.Value, "<ConnectedPort>k__BackingField", Option<IoPort>.None);
                    }
                    return null;
                default:
                    throw new NotSupportedException(targetMethod.Name);
            }
        }
    }

    public class CleanupModProbe : DispatchProxy
    {
        protected override object Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod!.Name != "get_Manifest")
                throw new NotSupportedException(targetMethod.Name);
            var manifest = RuntimeHelpers.GetUninitializedObject(typeof(ModManifest));
            Set(manifest, "Id", "Contracts");
            return manifest;
        }
    }

    public class CleanupConstructionProbe : DispatchProxy
    {
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            switch (targetMethod!.Name)
            {
                case nameof(IConstructionManager.GetConstructionProgress):
                    return Option<IEntityConstructionProgress>.None;
                case nameof(IConstructionManager.MarkConstructed):
                    Set(args![0]!, "m_constructionState", ConstructionState.Constructed);
                    return null;
                default:
                    throw new NotSupportedException(targetMethod.Name);
            }
        }
    }

    private sealed class CleanupReplayProbe(Action<BatchCreateStaticEntitiesCmd> replay) : IAction<BatchCreateStaticEntitiesCmd>
    {
        public void Invoke(BatchCreateStaticEntitiesCmd command) => replay(command);
    }
}
