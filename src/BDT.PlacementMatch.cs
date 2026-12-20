// CoI Designer Toolkit
// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
using System;
using System.Collections.Generic;
using Mafi;
using Mafi.Collections;
using Mafi.Core;
using Mafi.Core.Entities;
using Mafi.Core.Entities.Static;
using Mafi.Core.Entities.Static.Layout;
using Mafi.Core.Factory.Transports;
using Mafi.Core.Ports;
using Mafi.Core.Ports.Io;
using Mafi.Core.Prototypes;
using Mafi.Unity.InputControl.Factory;

namespace CoIDesignerToolkit;

internal sealed partial class PlacementSession
{
    // One snapshot covers a few cursor steps beyond the search window. Votes are keyed by absolute
    // anchor so moving the mouse inside that margin needs no new world queries or preview transforms.
    private const int Padding = 6;
    private const int Radius = PlacementRules.Horizontal + Padding;
    private const int Block = 8;
    private readonly Dictionary<Tile3i, PlacementRules.Votes> votes = new();
    private readonly HashSet<(Tile3i Anchor, int Preview)> counted = new();
    private readonly HashSet<Tile2i> blocks = new();
    private readonly HashSet<EntityId> seen = new();
    private readonly Lyst<IStaticEntity> gathered = new();
    private readonly Dictionary<Tile2i, List<int>> sites = new();
    private readonly Dictionary<Tile2i, List<int>> sockets = new();
    private readonly Stack<List<int>> pool = new();
    private readonly List<(RelTile3i At, IProto Family)> probes = new();
    private readonly Dictionary<Tile3i, IProto> occupied = new();
    private TileTransform snapshot;
    private int revision = -1;
    private Tile3i? lastRaw;
    private Tile3i cachedPosition;

    private void InvalidateLayout()
    {
        revision = -1;
        lastRaw = heldMatch = null;
    }

    private static IProto Family(IProto proto)
    {
        for (int i = 0; i < 20 && proto is IProtoWithTiers tier &&
            tier.TierData.PreviousTierIndirect.ValueOrNull is { } previous; i++) proto = previous;
        return proto;
    }

    private bool SameLayout => revision != -1 && snapshot.Rotation == p.m_helper.Transform.Rotation
        && snapshot.IsReflected == p.m_helper.Transform.IsReflected;

    private bool WithinPadding(Tile3i raw)
    {
        var difference = raw - snapshot.Position;
        return Math.Abs(difference.X) <= Padding && Math.Abs(difference.Y) <= Padding;
    }

    private void ReadSurroundings()
    {
        if (!Searching || p.m_ongoingCmds.IsNotEmpty) return;
        var pose = p.m_helper.Transform;
        if (SameLayout && revision == s_revision && WithinPadding(lastRaw ?? pose.Position)) return;
        snapshot = pose;
        revision = s_revision;
        lastRaw = null;
        votes.Clear();
        counted.Clear();
        probes.Clear();
        occupied.Clear();
        blocks.Clear();
        seen.Clear();
        Recycle(sites);
        Recycle(sockets);
        ReadEndpoints();

        for (int i = 0; i < p.m_entityPreviews.Count; i++)
        {
            var item = p.m_entityPreviews[i].Key;
            if (item is LayoutEntityPreview layout)
            {
                var point = layout.LayoutEntityProto.Layout.GetFirstOccupiedTile(layout.Transform);
                Index(sites, point, i);
                probes.Add((point - snapshot.Position, Family(layout.EntityProto)));
            }
            else if (item is StaticTransportPreview belt)
            {
                var point = belt.m_currentTrajectory.Pivots.First;
                Index(sites, point, i);
                probes.Add((point - snapshot.Position, Family(belt.EntityProto)));
            }
        }
        for (int i = 0; i < exposed.Count; i++) Index(sockets, exposed[i].Opposite.Position, i);

        var manager = p.m_layoutEntityPreviewManager;
        var terrain = manager.TerrainManager;
        var occupancy = manager.TerrainOccupancyManager;
        foreach (var block in blocks)
        {
            gathered.Clear();
            for (int x = 0; x < Block; x++)
            for (int y = 0; y < Block; y++)
            {
                var xy = new Tile2i(block.X * Block + x, block.Y * Block + y);
                if (terrain.IsValidCoord(xy)) occupancy.GetAllOccupiedEntitiesAt(terrain.GetTileIndex(xy), gathered);
            }
            foreach (var other in gathered)
            {
                if (!seen.Add(other.Id) || other.ConstructionState is ConstructionState.Deconstructed
                    or ConstructionState.PendingDeconstruction or ConstructionState.InDeconstruction) continue;
                var family = Family(other.Prototype);
                foreach (var tile in other.OccupiedTiles)
                    occupied[other.CenterTile + tile.RelCoordBottom3i] = family;
                if (other is ILayoutEntity building) VoteBuilding(building, family);
                else if (other is Transport transport) VoteTransport(transport, family);
                if (other is IEntityWithPorts ports)
                    foreach (var port in ports.Ports)
                        if (port.IsNotConnected) VoteConnection(port);
            }
        }
        gathered.Clear();
    }

    private void Recycle(Dictionary<Tile2i, List<int>> index)
    {
        foreach (var list in index.Values) { list.Clear(); pool.Push(list); }
        index.Clear();
    }

    private static Tile2i Cell(Tile3i at) => new(at.X >> 3, at.Y >> 3);

    // Register the search square around each feature, skipping empty stretches of large blueprints.
    private void Index(Dictionary<Tile2i, List<int>> index, Tile3i at, int i)
    {
        for (int x = (at.X - Radius) >> 3; x <= (at.X + Radius) >> 3; x++)
        for (int y = (at.Y - Radius) >> 3; y <= (at.Y + Radius) >> 3; y++)
        {
            var key = new Tile2i(x, y);
            blocks.Add(key);
            if (!index.TryGetValue(key, out var list))
                index[key] = list = pool.Count == 0 ? new List<int>() : pool.Pop();
            list.Add(i);
        }
    }

    private static bool Nearby(RelTile3i d) => Math.Abs(d.X) <= Radius && Math.Abs(d.Y) <= Radius;

    private void VoteBuilding(ILayoutEntity world, IProto family)
    {
        var point = world.Prototype.Layout.GetFirstOccupiedTile(world.Transform);
        if (!sites.TryGetValue(Cell(point), out var indices)) return;
        foreach (int i in indices)
        {
            if (p.m_entityPreviews[i].Key is not LayoutEntityPreview held ||
                !ReferenceEquals(Family(held.EntityProto), family)) continue;
            var delta = world.Transform.Position - held.Transform.Position;
            if (!Nearby(delta)) continue;
            bool same = ReferenceEquals(world.Prototype, held.EntityProto);
            if (world.Transform.Rotation != held.Transform.Rotation || world.Transform.IsReflected != held.Transform.IsReflected)
            {
                if (!same || !BuildingMoveOrders.Equivalent(held.LayoutEntityProto,
                    world.Transform, held.Transform.OffsetBy(delta))) continue;
            }
            Vote(delta, same ? 5 : 4, false, i);
        }
    }

    private void VoteTransport(Transport world, IProto family)
    {
        var pivots = world.Trajectory.Pivots;
        if (!sites.TryGetValue(Cell(pivots.First), out var indices)) return;
        foreach (int i in indices)
        {
            if (p.m_entityPreviews[i].Key is not StaticTransportPreview held ||
                !ReferenceEquals(Family(held.EntityProto), family)) continue;
            var path = held.m_currentTrajectory;
            var delta = pivots.First - path.Pivots.First;
            if (!Nearby(delta) || path.Pivots.Length != pivots.Length || path.StartDirection != world.Trajectory.StartDirection
                || path.EndDirection != world.Trajectory.EndDirection) continue;
            int k = 1;
            while (k < pivots.Length && path.Pivots[k] + delta == pivots[k]) k++;
            if (k == pivots.Length) Vote(delta, 3, false, i);
        }
    }

    private void VoteConnection(IoPort world)
    {
        if (!sockets.TryGetValue(Cell(world.Position), out var indices)) return;
        foreach (int i in indices)
        {
            var end = exposed[i];
            var delta = world.Position - end.Opposite.Position;
            if (Nearby(delta) && world.CanConnectTo(end.At + delta, end.Facing, end.Shape, end.Role,
                end.Transport, end.TransportOnly)) Vote(delta, 2, true, end.Index);
        }
    }

    private void Vote(RelTile3i delta, int weight, bool connection, int preview)
    {
        var anchor = snapshot.Position + delta;
        votes.TryGetValue(anchor, out var value);
        value.Weight += weight;
        if (connection) value.Connections++;
        // Several ports can strengthen one candidate, but fill the magnet only once per item.
        if (counted.Add((anchor, preview))) value.Matched++;
        votes[anchor] = value;
    }

    private int Obstructions(Tile3i position)
    {
        int count = 0;
        foreach (var probe in probes)
            if (occupied.TryGetValue(position + probe.At, out var actual) && !ReferenceEquals(probe.Family, actual)) count++;
        return count;
    }

    private void Align(ref Tile3i raw)
    {
        if (!Searching || !SameLayout)
        {
            verticalOffset = 0;
            heldMatch = lastRaw = null;
            return;
        }
        if (lastRaw == raw)
        {
            raw = cachedPosition;
            return;
        }
        // Use the last synchronized snapshot until Sync rebuilds it. Beyond its margin
        // we can still evaluate the held anchor, but cannot fairly rank new candidates.
        bool complete = WithinPadding(raw);
        lastRaw = raw;
        var original = raw;
        var best = default(Tile3i?);
        double bestScore = 0;
        int height = p.m_terrainCursor.RelativeHeight.Value;
        int levels = manualHeight ? 0 : PlacementRules.Vertical;
        for (int dz = -levels; dz <= levels; dz++)
        {
            if (dz != 0 && (height + dz < p.m_allowedHeightRange.From.Value || height + dz > p.m_allowedHeightRange.To.Value))
                continue;
            for (int dx = -PlacementRules.Horizontal; dx <= PlacementRules.Horizontal; dx++)
            for (int dy = -PlacementRules.Horizontal; dy <= PlacementRules.Horizontal; dy++)
            {
                var candidate = original + new RelTile3i(dx, dy, dz);
                if (!complete && candidate != heldMatch) continue;
                if (!votes.TryGetValue(candidate, out var evidence)) continue;
                if (!p.m_terrainCursor.TerrainManager.IsValidCoord(candidate.Xy)) continue;
                double score = PlacementRules.Score(evidence, dx, dy, dz, heldMatch == candidate);
                if (score <= bestScore) continue;
                if (!evidence.Checked)
                {
                    evidence.Blocked = Obstructions(candidate);
                    evidence.Checked = true;
                    votes[candidate] = evidence;
                    score = PlacementRules.Score(evidence, dx, dy, dz, heldMatch == candidate);
                }
                if (score > bestScore) { best = candidate; bestScore = score; }
            }
        }
        heldMatch = best;
        raw = cachedPosition = best ?? original;
        verticalOffset = raw.Z - original.Z;
    }
}
