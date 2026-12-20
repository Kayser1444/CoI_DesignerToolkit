// CoI Designer Toolkit
// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using Mafi;
using Mafi.Collections;
using Mafi.Collections.ImmutableCollections;
using Mafi.Core;
using Mafi.Core.Entities;
using Mafi.Core.Entities.Static;
using Mafi.Core.Entities.Static.Commands;
using Mafi.Core.Entities.Static.Layout;
using Mafi.Core.Factory.Lifts;
using Mafi.Core.Factory.Sorters;
using Mafi.Core.Factory.Transports;
using Mafi.Core.Factory.Zippers;
using Mafi.Core.Ports;
using Mafi.Core.Ports.Io;
using Mafi.Core.Prototypes;
using Mafi.Core.Terrain;
using Site = System.ValueTuple<Mafi.Core.Entities.Static.Layout.ILayoutEntityProto, Mafi.Core.TileTransform>;
using Edge = System.ValueTuple<Mafi.Tile3i, Mafi.Tile3i>;

namespace CoIDesignerToolkit;

internal sealed partial class BuildingMoveOrders
{
    internal enum Prediction { None, Available, Pending, Blocked }

    internal sealed class Replacement
    {
        public readonly List<Site> Sites = new();
        public readonly HashSet<EntityId> Sources = new();
        public readonly List<(EntityId Belt, Tile3i From, Tile3i To)> Cuts = new();
        public readonly Dictionary<Site, EntityId> Keep = new();
        public readonly Dictionary<Edge, Prediction> Icons = new();
        public readonly List<IoPort> Orphans = new();
        public readonly List<(Tile3i At, Direction903d Direction, IoPortShapeProto Shape)> MissingEnds = new();
        public bool Valid = true;
        public bool HasWork => Sources.Count + Cuts.Count + Keep.Count > 0;
    }

    private readonly IIoPortsManager m_ports;

    public static bool SupportsReplacement(ILayoutEntityProto proto) =>
        proto is ZipperProto or MiniZipperProto or SorterProto or LiftProto;

    private static Edge PortEdge(Site site, IoPortTemplate port) =>
        (port.GetPosition(site.Item1.Layout, site.Item2), port.GetExpectedConnectedPortPosition(site.Item1.Layout, site.Item2));

    private sealed class Candidate
    {
        public readonly Site Site;
        public readonly Dictionary<EntityId, ILayoutEntity> Layouts = new();
        public readonly Dictionary<Transport, HashSet<Tile3i>> Belts = new();
        public readonly HashSet<Tile2i> Footprint = new();
        public bool Invalid;
        public Candidate Parent;
        public Candidate(Site site) { Site = site; Parent = this; }
        public Candidate Root
        {
            get
            {
                var node = this;
                while (node.Parent != node)
                {
                    node.Parent = node.Parent.Parent;
                    node = node.Parent;
                }
                return node;
            }
        }
        public void Join(Candidate other) => other.Root.Parent = Root;
    }

    // Work on occupied cells only. Empty space in a selection never authorizes removal.
    public List<Replacement> PlanGroups(IEnumerable<Site> sites, bool blueprint)
    {
        var nodes = new List<Candidate>();
        var owners = new Dictionary<EntityId, Candidate>();
        var edges = new Dictionary<Edge, Candidate>();
        var cells = new Dictionary<Tile3i, Candidate>();
        var ids = new Lyst<EntityId>();
        foreach (var site in sites)
        {
            var (proto, transform) = site;
            var node = new Candidate(site);
            nodes.Add(node);
            foreach (var tile in proto.Layout.GetOccupiedTilesRelative(transform))
            {
                Tile3i bottom = transform.Position + tile.RelCoordBottom3i;
                if (!m_terrain.IsValidCoord(bottom.Xy)) { node.Invalid = true; continue; }
                node.Footprint.Add(bottom.Xy);
                ids.Clear();
                m_occupancy.GetAllOccupyingEntitiesInRange(m_terrain.GetTileIndex(bottom.Xy), bottom.Height, tile.VerticalSize, ids);
                foreach (var id in ids)
                {
                    if (!TryGetStatic(id, out var entity) || entity is TransportPillar) continue;
                    if (entity is Transport belt)
                    {
                        if (!node.Belts.TryGetValue(belt, out var hits))
                            node.Belts.Add(belt, hits = new HashSet<Tile3i>());
                        for (int z = 0; z < tile.VerticalSizeRaw; z++)
                        {
                            var at = bottom.AddZ(z);
                            if (belt.Trajectory.TryGetLowPivotIndexFor(at, out _, out _))
                            {
                                hits.Add(at);
                                break;
                            }
                        }
                    }
                    else if (entity is ILayoutEntity existing && SupportsReplacement(existing.Prototype))
                    {
                        node.Layouts[id] = existing;
                        if (owners.TryGetValue(id, out var owner)) node.Join(owner);
                        owners[id] = node;
                    }
                    else node.Invalid = true;
                }
                for (int z = 0; z < tile.VerticalSizeRaw; z++)
                {
                    var pos = bottom.AddZ(z);
                    if (cells.TryGetValue(pos, out var other) && other != node)
                    {
                        node.Join(other);
                        node.Invalid = true;
                    }
                    cells[pos] = node;
                }
            }
            foreach (var port in proto.Ports)
            {
                var edge = PortEdge(site, port);
                edges[edge] = node;
            }
        }
        // Group abutting footprints and both ends of a connection being removed.
        foreach (var pair in cells)
        {
            var p = pair.Key;
            if (cells.TryGetValue(p.AddX(1), out var right)) pair.Value.Join(right);
            if (cells.TryGetValue(p.AddY(1), out var up)) pair.Value.Join(up);
        }
        foreach (var pair in edges)
            if (edges.TryGetValue((pair.Key.Item2, pair.Key.Item1), out var other)) pair.Value.Join(other);
        foreach (var node in nodes)
            foreach (var old in node.Layouts.Values)
                if (old is IEntityWithPorts ports)
                    foreach (var port in ports.Ports)
                        if (port.ConnectedPort.ValueOrNull is { } neighbor)
                        {
                            if (owners.TryGetValue(neighbor.OwnerEntity.Id, out var owner)) node.Join(owner);
                            if (cells.TryGetValue(neighbor.Position, out var cell)) node.Join(cell);
                        }

        var groups = new List<Replacement>();
        foreach (var group in nodes.GroupBy(n => n.Root))
        {
            var plan = PlanGroup(group, blueprint);
            if (plan.HasWork) groups.Add(plan);
        }
        return groups;
    }

    private Replacement PlanGroup(IEnumerable<Candidate> members, bool blueprint)
    {
        var result = new Replacement();
        var footprint = new HashSet<Tile2i>();
        var belts = new Dictionary<Transport, HashSet<Tile3i>>();
        var layouts = new Dictionary<EntityId, ILayoutEntity>();
        var ports = new Dictionary<Edge, (Site Site, IoPortTemplate Port)>();
        foreach (var node in members)
        {
            var (proto, transform) = node.Site;
            result.Sites.Add(node.Site);
            result.Valid &= !node.Invalid && proto.TryCheckUnlocked(out _);
            footprint.UnionWith(node.Footprint);
            foreach (var hit in node.Belts)
            {
                if (!belts.TryGetValue(hit.Key, out var tiles)) belts[hit.Key] = tiles = new HashSet<Tile3i>();
                tiles.UnionWith(hit.Value);
            }
            foreach (var existing in node.Layouts.Values)
            {
                layouts[existing.Id] = existing;
                if (ReferenceEquals(existing.Prototype, proto) && (existing.Transform == transform ||
                    (blueprint && !InstantReplacement && Equivalent(proto, existing.Transform, transform))))
                    result.Keep[node.Site] = existing.Id;
            }
            foreach (var port in proto.Ports)
                ports[PortEdge(node.Site, port)] = (node.Site, port);
        }
        var keep = new HashSet<EntityId>(result.Keep.Values);
        // A lone vanilla connector can already split a belt without queuing a BDT order.
        if (result.Sites.Count == 1 && layouts.Count == 0 && result.Sites[0].Item1 is MiniZipperProto mini
            && m_transports.CanBuildMiniZipperAt(mini, result.Sites[0].Item2.Position, out _, out _)) return result;
        foreach (var pair in layouts)
            if (!keep.Contains(pair.Key)) result.Sources.Add(pair.Key);
        if (!result.HasWork && belts.Count == 0) return result;

        var ignore = new HashSet<EntityId>(result.Sources);
        var removedEnds = new HashSet<IoPort>();
        foreach (var existing in layouts.Values)
        {
            if (keep.Contains(existing.Id)) continue;
            if (existing is IEntityWithPorts e)
                foreach (var port in e.Ports) removedEnds.Add(port);
            result.Valid &= CanReplace(existing);
        }
        foreach (var pair in belts)
        {
            var belt = pair.Key;
            ignore.Add(belt.Id);
            if (!TrySection(belt.Trajectory, pair.Value.ToList(), footprint, out var section))
            {
                result.Valid = false;
                result.Cuts.Add((belt.Id, default, default));
                continue;
            }
            result.Valid &= CanReplace(belt);
            var cut = section.CutOutSubTransport.Value;
            result.Cuts.Add((belt.Id, cut.Pivots.First, cut.Pivots.Last));
            if (section.StartSubTransport.HasValue)
                RequireEnd(cut.Pivots.First, cut.StartDirection, IoPortType.Input, belt);
            else removedEnds.Add(belt.StartInputPort);
            if (section.EndSubTransport.HasValue)
                RequireEnd(cut.Pivots.Last, cut.EndDirection, IoPortType.Output, belt);
            else removedEnds.Add(belt.EndOutputPort);
        }
        foreach (var old in removedEnds)
        {
            if (old.ConnectedPort.ValueOrNull is not { } neighbor || removedEnds.Contains(neighbor)) continue;
            Edge edge = (old.Position, neighbor.Position);
            bool ok = ports.TryGetValue(edge, out var target) && neighbor.IsCompatibleWith(old.Position,
                target.Port.GetDirection(target.Site.Item2), target.Port.Shape, target.Port.Type,
                target.Site.Item1 is LiftProto, target.Port.Spec.CanOnlyConnectToTransports);
            result.Icons[edge] = ok ? Prediction.Pending : Prediction.Blocked;
            if (!ok) { result.Valid = false; result.Orphans.Add(neighbor); }
        }
        foreach (var pair in ports)
        {
            var (site, port) = pair.Value;
            var edge = pair.Key;
            if (result.Icons.ContainsKey(edge)) continue;
            var direction = port.GetDirection(site.Item2);
            if (ports.TryGetValue((edge.Item2, edge.Item1), out var next))
            {
                bool compatible = port.Shape == next.Port.Shape && port.Type.IsCompatibleWith(next.Port.Type)
                    && (!port.Spec.CanOnlyConnectToTransports || next.Site.Item1 is LiftProto)
                    && (!next.Port.Spec.CanOnlyConnectToTransports || site.Item1 is LiftProto);
                result.Icons[edge] = compatible ? Prediction.Pending : Prediction.Blocked;
            }
            else if (m_ports.TryGetPortAt(edge.Item2, -direction, out var neighbor) && !removedEnds.Contains(neighbor))
            {
                bool available = neighbor.CanConnectTo(edge.Item1, direction, port.Shape, port.Type,
                    site.Item1 is LiftProto, port.Spec.CanOnlyConnectToTransports)
                    || (neighbor.ConnectedPort.ValueOrNull is { } other && result.Keep.TryGetValue(site, out var kept) && other.OwnerEntity.Id == kept);
                result.Icons[edge] = available ? Prediction.Available : Prediction.Blocked;
            }
            else
                result.Icons[edge] = m_terrain.IsValidCoord(edge.Item2.Xy)
                    && m_occupancy.TryGetOccupyingEntityAt<IStaticEntity>(edge.Item2, out var occupied, m_transports.IgnorePillarsPredicate)
                    && !ignore.Contains(occupied.Id) ? Prediction.Blocked : Prediction.None;
        }
        foreach (var site in result.Sites)
        {
            if (result.Keep.ContainsKey(site)) continue;
            var request = m_requestFactory.CreateRequestFor(site.Item1, new EntityAddRequestData(site.Item2, ignoreForCollisions: ignore.Contains));
            try
            {
                s_previewIgnored = ignore;
                result.Valid &= m_entities.CanAdd(request).IsSuccess;
            }
            finally { s_previewIgnored = null; request.ReturnToPool(); }
        }
        return result;

        void RequireEnd(Tile3i at, RelTile3i direction, IoPortType type, Transport belt)
        {
            Edge edge = (at, at + direction);
            bool ok = ports.TryGetValue(edge, out var target) && target.Port.Shape == belt.Prototype.PortsShape
                && (target.Port.Type == type || target.Port.Type == IoPortType.Any);
            result.Icons[edge] = ok ? Prediction.Pending : Prediction.Blocked;
            if (!ok)
            {
                result.Valid = false;
                result.MissingEnds.Add((at + direction, (-direction).ToDirection903d(), belt.Prototype.PortsShape));
            }
        }
    }

    [ThreadStatic] internal static HashSet<EntityId>? s_previewIgnored;

    public bool CoveredConnectorTile(Tile3i tile, HashSet<EntityId> ignore) =>
        m_terrain.IsValidCoord(tile.Xy) && m_occupancy.TryGetOccupyingEntityAt<IStaticEntity>(tile, out var existing,
            m_transports.IgnorePillarsPredicate) && ignore.Contains(existing.Id);

    private bool CanReplace(IStaticEntity entity) =>
        entity.ConstructionState is ConstructionState.Constructed or ConstructionState.InConstruction
        && m_entities.CanRemoveEntity(entity, EntityRemoveReason.Remove).IsSuccess;

    internal static bool Equivalent(ILayoutEntityProto proto, TileTransform a, TileTransform b)
    {
        if (a.Position != b.Position) return false;
        foreach (var port in proto.Ports)
            if (!proto.Ports.Any(p => p.Type == port.Type && p.Shape == port.Shape && PortEdge((proto,a), port).Equals(PortEdge((proto,b),p))
                && (proto is not SorterProto || p.Name == port.Name))) return false;
        return true;
    }
}
