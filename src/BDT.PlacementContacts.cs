// CoI Designer Toolkit
// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
using System.Collections.Generic;
using Mafi;
using Mafi.Core;
using Mafi.Core.Entities;
using Mafi.Core.Entities.Static;
using Mafi.Core.Factory.Lifts;
using Mafi.Core.Ports;
using Mafi.Core.Ports.Io;
using Mafi.Unity.InputControl.Factory;

namespace CoIDesignerToolkit;

internal sealed partial class PlacementSession
{
    private static IIoPortsManager? s_ports;
    private static EntitiesManager? s_entities;
    private static int s_revision;
    private int contactRevision = -1;
    private TileTransform contactPose;
    private readonly Dictionary<int, (Tile3i At, string Name)> connected = new();
    private readonly HashSet<int> equivalents = new();
    private readonly List<Endpoint> exposed = new();
    private readonly HashSet<IoPortKey> internalPorts = new();

    internal static void Initialize(EntitiesManager entities, IIoPortsManager ports)
    {
        s_entities = entities;
        s_ports = ports;
        entities.StaticEntityAdded.AddNonSaveable(entities, Changed);
        entities.StaticEntityRemoved.AddNonSaveable(entities, Changed);
        if (ports is IoPortsManager manager)
            manager.PortConnectionChanged.AddNonSaveable(entities, PortChanged);
    }

    private static void Disconnect()
    {
        if (s_entities is { } entities)
        {
            entities.StaticEntityAdded.RemoveNonSaveable(entities, Changed);
            entities.StaticEntityRemoved.RemoveNonSaveable(entities, Changed);
            if (s_ports is IoPortsManager manager)
                manager.PortConnectionChanged.RemoveNonSaveable(entities, PortChanged);
        }
        s_entities = null;
        s_ports = null;
    }

    private static void Changed(IStaticEntity _) => System.Threading.Interlocked.Increment(ref s_revision);
    private static void PortChanged(IoPort a, IoPort b) => System.Threading.Interlocked.Increment(ref s_revision);

    // Touch live occupancy and port managers only during the game's synchronized phase.
    internal static void Sync(GameTime time)
    {
        if (s_active is not { } s || !s.Eligible || s.p.m_dragPlacementHelper.IsDragging) return;
        if (s.locked)
        {
            if (s.contactRevision != s_revision || s.contactPose != s.fixedPose)
                s.ReadContacts();
        }
        else s.ReadSurroundings();
    }

    private readonly struct Endpoint
    {
        public readonly int Index;
        public readonly Tile3i At;
        public readonly Direction903d Facing;
        public readonly IoPortShapeProto Shape;
        public readonly IoPortType Role;
        public readonly bool Transport, TransportOnly;

        public Endpoint(int index, Tile3i at, Direction903d facing, IoPortShapeProto shape,
            IoPortType role, bool transport, bool transportOnly)
        {
            Index = index;
            At = at;
            Facing = facing;
            Shape = shape;
            Role = role;
            Transport = transport;
            TransportOnly = transportOnly;
        }

        public IoPortKey Opposite => new(At + Facing.ToTileDirection(), -Facing);
    }

    private void ReadEndpoints()
    {
        exposed.Clear();
        internalPorts.Clear();
        for (int i = 0; i < p.m_entityPreviews.Count; i++)
        {
            var preview = p.m_entityPreviews[i].Key;
            if (preview is LayoutEntityPreview building)
            {
                var proto = building.LayoutEntityProto;
                foreach (var port in proto.Ports)
                    Add(new Endpoint(i, port.GetPosition(proto.Layout, building.Transform), port.GetDirection(building.Transform),
                        port.Shape, port.Type, proto is LiftProto, port.Spec.CanOnlyConnectToTransports));
            }
            else if (preview is StaticTransportPreview belt)
            {
                var path = belt.m_currentTrajectory;
                Add(new Endpoint(i, path.Pivots.First, path.StartDirection.ToDirection903d(),
                    path.TransportProto.PortsShape, IoPortType.Input, true, false));
                Add(new Endpoint(i, path.Pivots.Last, path.EndDirection.ToDirection903d(),
                    path.TransportProto.PortsShape, IoPortType.Output, true, false));
            }
        }
        exposed.RemoveAll(IsInternal);

        void Add(Endpoint end)
        {
            internalPorts.Add(new IoPortKey(end.At, end.Facing));
            exposed.Add(end);
        }
    }

    private bool IsInternal(Endpoint end) => internalPorts.Contains(end.Opposite);

    private void ReadContacts()
    {
        connected.Clear();
        equivalents.Clear();
        contactPose = fixedPose;
        contactRevision = s_revision;
        ReadEndpoints();
        foreach (var end in exposed)
        {
            var other = end.Opposite;
            if (!connected.ContainsKey(end.Index) && s_ports != null
                && s_ports.TryGetPortAt(other.Position, other.Direction, out var port)
                && port.CanConnectTo(end.At, end.Facing, end.Shape, end.Role, end.Transport, end.TransportOnly))
                connected.Add(end.Index, (end.At, port.OwnerEntity.GetTitle()));
        }

        var manager = p.m_layoutEntityPreviewManager;
        for (int i = 0; i < p.m_entityPreviews.Count; i++)
        {
            if (p.m_entityPreviews[i].Key is not LayoutEntityPreview item) continue;
            var proto = item.LayoutEntityProto;
            var first = proto.Layout.GetFirstOccupiedTile(item.Transform);
            if (manager.TerrainManager.IsValidCoord(first.Xy)
                && manager.TerrainOccupancyManager.TryGetOccupyingEntityAt<ILayoutEntity>(first, out var old)
                && ReferenceEquals(old.Prototype, proto) && BuildingMoveOrders.Equivalent(proto, old.Transform, item.Transform))
                equivalents.Add(i);
        }
    }
}
