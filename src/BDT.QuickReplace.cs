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
using Mafi.Core.Factory.Sorters;
using Mafi.Core.Factory.Transports;
using Mafi.Core.Factory.Zippers;
using Mafi.Core.Prototypes;
using Mafi.Core.Terrain;

using Site = System.ValueTuple<Mafi.Core.Entities.Static.Layout.ILayoutEntityProto, Mafi.Core.TileTransform>;

namespace CoIDesignerToolkit;

internal sealed partial class BuildingMoveOrders
{
    private readonly TerrainOccupancyManager m_occupancy;
    private readonly TransportsManager m_transports;
    private readonly EntitiesCloneConfigHelper m_clone;

    public static bool RequiresDemolition(Transport belt) =>
        belt.ConstructionState == ConstructionState.Constructed ||
        (belt.ConstructionState == ConstructionState.InConstruction && belt.ConstructionProgress.HasValue
            && (belt.ConstructionProgress.Value.CurrentSteps > 0 || belt.ConstructionProgress.Value.GetAssetValueOfBuffers().IsNotEmpty));

    internal static bool TrySection(TransportTrajectory path, List<Tile3i> hits, HashSet<Tile2i> footprint,
        out CanCutOutTransportTrajResult section)
    {
        section = default;
        if (hits.Count == 0)
            return false;
        // A belt can turn inside the footprint. Order hits along its path, not by world X/Y.
        var ordered = new List<(int Pivot, long Distance, Tile3i Position)>();
        foreach (var tile in hits)
        {
            if (!path.TryGetLowPivotIndexFor(tile, out int index, out _))
                return false;
            ordered.Add((index, path.Pivots[index].DistanceSqrTo(tile), tile));
        }
        ordered.Sort((a, b) => a.Pivot != b.Pivot ? a.Pivot.CompareTo(b.Pivot) : a.Distance.CompareTo(b.Distance));
        if (!path.CanCutOut(ordered[0].Position, ordered[ordered.Count - 1].Position, false, true, out section, out _)
            || !section.CutOutSubTransport.HasValue)
            return false;
        // Never remove an excursion outside the building or widen a cut across a ramp.
        foreach (var tile in section.CutOutSubTransport.Value.OccupiedTiles)
            if (!footprint.Contains(tile.Position.AsFull))
                return false;
        return true;
    }

    internal static bool FitsPorts(ILayoutEntityProto proto, TileTransform transform, Transport belt,
        CanCutOutTransportTrajResult section)
    {
        var cut = section.CutOutSubTransport.Value;
        bool input = section.StartSubTransport.HasValue || belt.StartInputPort.IsConnected;
        bool output = section.EndSubTransport.HasValue || belt.EndOutputPort.IsConnected;
        bool Matches(Tile3i position, RelTile3i direction, IoPortType type)
        {
            foreach (var port in proto.Ports)
                if (port.Shape == belt.Prototype.PortsShape && (port.Type == type || port.Type == IoPortType.Any)
                    && port.GetPosition(proto.Layout, transform) == position
                    && port.GetExpectedConnectedPortPosition(proto.Layout, transform) == position + direction)
                    return true;
            return false;
        }
        return (!input || Matches(cut.Pivots.First, cut.StartDirection, IoPortType.Input))
            && (!output || Matches(cut.Pivots.Last, cut.EndDirection, IoPortType.Output));
    }

    internal sealed class Paste
    {
        public readonly List<Replacement> Groups;
        public readonly bool Blueprint;
        public readonly bool SkipInvalid;
        public Paste(List<Replacement> groups, bool blueprint, bool skipInvalid)
        {
            Groups = groups;
            Blueprint = blueprint;
            SkipInvalid = skipInvalid;
        }
    }

    private static Site SiteOf(EntityConfigData config) => ((ILayoutEntityProto)config.Prototype.Value, config.Transform!.Value);

    public bool Replace(Paste paste, BatchCreateStaticEntitiesCmd command)
    {
        if (!DesignerToolkitSettings.QuickReplaceEnabled) return false;
        var configs = new Dictionary<Site, EntityConfigData>();
        foreach (var config in command.ConfigData)
            if (config.Transform.HasValue && config.Prototype.ValueOrNull is ILayoutEntityProto proto && SupportsReplacement(proto))
                configs[SiteOf(config)] = config;

        var handled = new HashSet<Site>();
        var ready = new List<Replacement>();
        foreach (var preview in paste.Groups)
        {
            if (!preview.Sites.Any(configs.ContainsKey)) continue;
            handled.UnionWith(preview.Sites);
            var current = PlanGroups(preview.Sites, paste.Blueprint);
            if (!preview.Valid || !preview.Sites.All(configs.ContainsKey) || current.Count != 1 || !current[0].Valid
                || !current[0].Sources.SetEquals(preview.Sources) || !current[0].Cuts.SequenceEqual(preview.Cuts)
                || !current[0].Keep.OrderBy(x => x.Value.Value).SequenceEqual(preview.Keep.OrderBy(x => x.Value.Value)))
            {
                if (!paste.SkipInvalid) return false;
                continue;
            }
            ready.Add(current[0]);
        }

        bool success = true;
        var surviving = new Dictionary<EntityId, List<Transport>>();
        foreach (var group in ready)
            success &= StartReplacement(group, configs, command.ApplyConfiguration, surviving);

        var ordinary = command.ConfigData.Where(c => !c.Transform.HasValue || c.Prototype.ValueOrNull is not ILayoutEntityProto
            || !handled.Contains(SiteOf(c))).ToImmutableArray();
        if (ordinary.IsNotEmpty)
        {
            var rest = new BatchCreateStaticEntitiesCmd(ordinary, command.BuildMiniZippers, command.AllowValidationSuppression, command.ApplyConfiguration);
            UndoManager.BeginRecord();
            try { m_construct.Invoke(rest); }
            finally { UndoManager.EndRecord(); }
            success &= rest.Result;
        }
        return success;
    }

    private bool StartReplacement(Replacement group, Dictionary<Site, EntityConfigData> configs, bool apply,
        Dictionary<EntityId, List<Transport>> surviving)
    {
        var order = new Order(ImmutableArray<TileSurfaceCopyPasteData>.Empty, ImmutableArray<TileSurfaceCopyPasteData>.Empty)
        {
            Accepted = true, Confirmed = true, PreviewDropped = true, QuickReplace = true,
            PasteId = UndoManager.CurrentPaste,
        };
        var targets = new Lyst<EntityConfigData>();
        var originals = new Lyst<EntityConfigData>();
        var changes = new List<(ILayoutEntity Entity, EntityConfigData Old, EntityConfigData Next)>();
        foreach (var site in group.Sites)
        {
            if (group.Keep.TryGetValue(site, out var id))
            {
                if (apply && m_entities.TryGetEntity<ILayoutEntity>(id, out var existing))
                    changes.Add((existing, m_clone.CreateConfigFrom(existing), Remap(configs[site], existing.Transform)));
                continue;
            }
            var target = apply ? configs[site].CreateCopy() : new EntityConfigData(site.Item1, m_serializationContext) { Transform = site.Item2 };
            if (!apply)
                foreach (var old in group.Sources)
                    if (m_entities.TryGetEntity<ILayoutEntity>(old, out var original) && ReferenceEquals(original.Prototype, site.Item1)
                        && original.Transform.Position == site.Item2.Position)
                    {
                        target = Remap(m_clone.CreateConfigFrom(original), site.Item2);
                        break;
                    }
            targets.Add(target);
        }
        order.Target = targets.ToImmutableArray();
        foreach (var cut in group.Cuts)
        {
            // A previous group may have split the same belt. Only follow the native cut's returned pieces.
            if (!surviving.TryGetValue(cut.Belt, out var parts))
            {
                surviving.Add(cut.Belt, parts = new List<Transport>());
                if (m_entities.TryGetEntity<Transport>(cut.Belt, out var original)) parts.Add(original);
            }
            var belt = parts.FirstOrDefault(b => b.Trajectory.TryGetLowPivotIndexFor(cut.From, out _, out _)
                && b.Trajectory.TryGetLowPivotIndexFor(cut.To, out _, out _));
            if (belt == null || !RemoveSection(order, belt, cut.From, cut.To, originals, parts))
            {
                order.Source = originals.ToImmutableArray();
                Undo(order);
                return false;
            }
        }
        foreach (var id in group.Sources)
        {
            if (!TryGetStatic(id, out var source)) continue;
            var config = m_clone.CreateConfigFrom(source);
            StartDemolition(order, source);
            if (!order.DemolitionOrdered.Contains(id))
            {
                order.Source = originals.ToImmutableArray();
                Undo(order);
                return false;
            }
            order.CompletedSources.Add(id);
            originals.Add(config);
        }
        foreach (var change in changes)
        {
            m_clone.ApplyConfigTo(change.Next, change.Entity);
            UndoManager.RecordBuildingMove(change, () =>
            {
                if (TryGetStatic(change.Entity.Id, out var existing)) m_clone.ApplyConfigTo(change.Old, existing);
            });
        }
        if (order.Target.IsEmpty) return true;
        order.Source = originals.ToImmutableArray();
        m_orders.Add(order);
        UndoManager.RecordBuildingMove(order, () => Undo(order));
        if (order.CompletedSources.Count == 0 || InstantReplacement)
        {
            foreach (var id in order.CompletedSources)
                if (TryGetStatic(id, out var source) && source.ConstructionState == ConstructionState.InDeconstruction)
                    m_construction.MarkDeconstructed(source);
            if (TryPlace(order))
            {
                Complete(order);
                if (InstantReplacement)
                    foreach (var id in order.PlacedBuildings)
                        if (TryGetStatic(id, out var building) && building.ConstructionState == ConstructionState.InConstruction)
                            m_construction.MarkConstructed(building);
            }
        }
        return true;
    }

    internal static EntityConfigData Remap(EntityConfigData source, TileTransform destination)
    {
        var copy = source.CreateCopy();
        copy.Transform = destination;
        if (source.Prototype.ValueOrNull is not ZipperProto proto || source.Transform is not { } from
            || from == destination || source.GetPrioritizedPorts() is not { } priorities) return copy;
        var mapped = new bool[proto.Ports.Length];
        for (int i = 0; i < priorities.Length && i < proto.Ports.Length; i++)
            if (priorities[i])
                for (int j = 0; j < proto.Ports.Length; j++)
                    if (PortEdge((proto,from), proto.Ports[i]).Equals(PortEdge((proto,destination), proto.Ports[j])))
                        mapped[j] = true;
        copy.SetPrioritizedPorts(ImmutableArray.Create(mapped));
        return copy;
    }

    private bool Obstructed(Order order)
    {
        var ids = new Lyst<EntityId>();
        foreach (var target in order.Target)
        {
            if (target.Prototype.ValueOrNull is not ILayoutEntityProto proto || target.Transform is not { } transform) return true;
            foreach (var tile in proto.Layout.GetOccupiedTilesRelative(transform))
            {
                var bottom = transform.Position + tile.RelCoordBottom3i;
                if (!m_terrain.IsValidCoord(bottom.Xy)) return true;
                ids.Clear();
                m_occupancy.GetAllOccupyingEntitiesInRange(m_terrain.GetTileIndex(bottom.Xy), bottom.Height, tile.VerticalSize, ids);
                foreach (var id in ids)
                    if (!order.CompletedSources.Contains(id) && TryGetStatic(id, out var obstacle) && obstacle is not TransportPillar)
                        return true;
            }
        }
        return false;
    }

    private void CancelReplacement(Order order, string reason)
    {
        order.Confirmed = false;
        foreach (var id in order.DemolitionOrdered.ToArray())
            if (TryGetStatic(id, out var source))
            {
                order.DemolitionOrdered.Remove(id);
                if (source.ConstructionState is ConstructionState.InDeconstruction or ConstructionState.PendingDeconstruction)
                    source.AbortDeconstruction();
            }
        order.Target = ImmutableArray<EntityConfigData>.Empty;
        s_log.Info("Canceled Quick replace group. " + reason);
    }

    private bool InstantReplacement => m_construction.IsInstaBuildEnabled
        || (DesignerToolkitSettings.IsSandbox && DesignerToolkitSettings.InstantBuildModeEnabled);

    private bool RemoveSection(Order order, Transport belt, Tile3i from, Tile3i to, Lyst<EntityConfigData> originals, List<Transport> parts)
    {
        parts.Remove(belt);
        void Retain(Option<Transport> segment)
        {
            if (segment.HasValue) parts.Add(segment.Value);
        }
        if (!RequiresDemolition(belt))
        {
            var config = m_clone.CreateConfigFrom(belt);
            if (!m_transports.TryCutOutTransport(belt, from, to, false, true, out var left, out var path, out var right, out _) || !path.HasValue)
                return false;
            Retain(left);
            Retain(right);
            config.Trajectory = path;
            originals.Add(config);
            return true;
        }
        if (!m_transports.TryDeconstructSubTransport(belt, from, to, out var start, out var removed, out var end, out _) || !removed.HasValue)
            return false;
        Retain(start);
        Retain(end);
        var section = removed.Value;
        originals.Add(m_clone.CreateConfigFrom(section));
        order.CompletedSources.Add(section.Id);
        order.DemolitionOrdered.Add(section.Id);
        return true;
    }
}
