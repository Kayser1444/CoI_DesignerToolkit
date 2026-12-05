using System;
using System.Collections.Generic;
using System.Linq;
using CoI.AutoHelpers.Logging;
using HarmonyLib;
using Mafi;
using Mafi.Collections.ImmutableCollections;
using Mafi.Core;
using Mafi.Core.Entities;
using Mafi.Core.Entities.Static.Layout;
using Mafi.Core.Factory.Transports;
using Mafi.Core.Terrain;
using Mafi.Unity.Ui.Blueprints;

namespace CoIDesignerToolkit;

internal sealed class PillarCleanup
{
    private static readonly ModLogger s_log = new("BDT.PillarCleanup");
    internal static PillarCleanup? CaptureSession { get; set; }

    private readonly IEntitiesManager m_entities;
    private readonly TransportsManager m_transports;
    private readonly TerrainManager m_terrain;
    private readonly TerrainOccupancyManager m_occupancy;

    public PillarCleanup(IEntitiesManager entities, TransportsManager transports,
        TerrainManager terrain, TerrainOccupancyManager occupancy)
    {
        m_entities = entities;
        m_transports = transports;
        m_terrain = terrain;
        m_occupancy = occupancy;
    }

    public bool IsRedundant(TransportPillar pillar) => !pillar.IsDestroyed &&
        m_transports.IsPillarRedundant(pillar.CenterTile.Xy);

    public void Remove(IReadOnlyList<EntityId> ids, bool force)
    {
        if (force && !DesignerToolkitSettings.IsSandbox)
            return;

        var pillars = new Dictionary<Tile2i, TransportPillar>();
        foreach (EntityId id in ids)
        {
            if (m_entities.TryGetEntity(id, out TransportPillar pillar) && !pillar.IsDestroyed)
                pillars[pillar.CenterTile.Xy] = pillar;
        }

        foreach (Tile2i position in OrderByClearance(pillars.Keys, GetClearance))
        {
            TransportPillar pillar = pillars[position];
            if (pillar.IsDestroyed)
                continue;
            try
            {
                if (force)
                {
                    m_entities.RemoveAndDestroyEntityNoChecks(pillar, EntityRemoveReason.Remove);
                }
                else
                {
                    // The native command tests the current world after each earlier removal.
                    ((IAction<RemoveTransportPillarCmd>)m_transports).Invoke(new RemoveTransportPillarCmd(pillar.Id));
                }
            }
            catch (Exception ex)
            {
                s_log.Exception(ex, $"Failed to remove transport pillar at {position}.");
            }
        }
    }

    private int GetClearance(Tile2i position)
    {
        if (!m_transports.Pillars.TryGetValue(position, out var pillar))
            return 0;

        Predicate<EntityId> ignorePillar = id => id == pillar.Id;
        for (int height = 0; height < pillar.Height.Value; height++)
        {
            if (m_occupancy.TryGetAnyOccupyingEntityInRange(pillar.CenterTile.AddZ(height),
                ThicknessTilesI.One, out _, ignorePillar))
                return height;
        }
        return pillar.Height.Value;
    }

    private static IOrderedEnumerable<Tile2i> OrderByClearance(IEnumerable<Tile2i> positions, Func<Tile2i, int> clearance) =>
        positions.OrderByDescending(clearance).ThenBy(position => position.X).ThenBy(position => position.Y);

    internal static void ApplyPatches(Harmony harmony)
    {
        try
        {
            harmony.Patch(AccessTools.Method(typeof(BlueprintCreationController), nameof(BlueprintCreationController.ActivateForSelection),
                new[] { typeof(SelectionDone) }), prefix: new HarmonyMethod(typeof(PillarCleanup), nameof(WrapBlueprintCapture)));
        }
        catch (Exception ex)
        {
            s_log.Exception(ex, "Failed to hook blueprint capture for pillar cleanup.");
        }
    }

    private static void WrapBlueprintCapture(ref SelectionDone onSelectionDone)
    {
        if (CaptureSession is not { } cleanup || onSelectionDone == null)
            return;

        SelectionDone original = onSelectionDone;
        onSelectionDone = (configs, surfaces, decals) =>
        {
            try
            {
                if (ReferenceEquals(CaptureSession, cleanup))
                    configs = PruneBlueprintHints(configs, cleanup.GetClearance, pos =>
                        TransportHelper.IsAtGroundWithNoNeedForPillarBelow(cleanup.m_terrain[pos.Xy], pos.Height));
            }
            catch (Exception ex)
            {
                s_log.Exception(ex, "Failed to remove redundant pillar hints from the blueprint capture.");
            }
            original(configs, surfaces, decals);
        };
    }

    internal static ImmutableArray<EntityConfigData> PruneBlueprintHints(ImmutableArray<EntityConfigData> configs,
        Func<Tile2i, int> clearance, Func<Tile3i, bool> isGroundSupported)
    {
        var protectedTiles = new HashSet<Tile2i>();
        var layoutIndices = new List<int>();
        var routes = new List<(int Index, HashSet<Tile2i> Hints)>();
        var affected = new Dictionary<Tile2i, List<TransportSupport>>();

        for (int index = 0; index < configs.Length; index++)
        {
            EntityConfigData config = configs[index];
            if (config.Pillars is not { } original || original.IsEmpty)
                continue;

            if (config.Trajectory.ValueOrNull is not { } trajectory)
            {
                protectedTiles.UnionWith(original.AsEnumerable());
                if (config.Prototype.ValueOrNull is ILayoutEntityProto)
                    layoutIndices.Add(index);
                continue;
            }

            var support = new TransportSupport(trajectory, original, isGroundSupported);
            var hints = new HashSet<Tile2i>(support.Positions);
            routes.Add((index, hints));
            foreach (Tile2i position in hints)
            {
                if (!affected.TryGetValue(position, out var dependents))
                    affected.Add(position, dependents = new List<TransportSupport>());
                dependents.Add(support);
            }
        }

        var removed = new HashSet<Tile2i>();
        foreach (Tile2i candidate in OrderByClearance(affected.Keys.Where(tile => !protectedTiles.Contains(tile)), clearance))
        {
            var dependents = affected[candidate];
            foreach (TransportSupport route in dependents)
                route.ChangeCoverage(candidate, -1);

            if (dependents.All(route => route.IsSupported))
                removed.Add(candidate);
            else
                foreach (TransportSupport route in dependents)
                    route.ChangeCoverage(candidate, 1);
        }

        if (routes.Count == 0 && layoutIndices.Count == 0)
            return configs;

        // Clone only changed configs. If any capture check throws, the original selection stays intact.
        var result = new ImmutableArrayBuilder<EntityConfigData>(configs.Length);
        for (int index = 0; index < configs.Length; index++)
            result[index] = configs[index];
        // Layout placement builds supports from its footprint. Its captured hints are only
        // useful above for protecting shared supports, and vanilla stores them in world coordinates.
        foreach (int index in layoutIndices)
        {
            var copy = configs[index].CreateCopy();
            copy.Pillars = null;
            result[index] = copy;
        }
        foreach (var (index, hints) in routes)
        {
            EntityConfigData config = configs[index];
            var original = config.Pillars!.Value;
            var kept = original.AsEnumerable().Where(tile => hints.Contains(tile) && !removed.Contains(tile)).ToImmutableArray();
            if (kept.Length == original.Length)
                continue;
            var copy = config.CreateCopy();
            copy.Pillars = kept.IsEmpty ? null : kept;
            result[index] = copy;
        }
        return result.GetImmutableArrayAndClear();
    }

    /// <summary>Uses only the saved route's own hints and ground support, so it can be placed independently.</summary>
    private sealed class TransportSupport
    {
        private readonly Dictionary<Tile2i, List<int>> m_pillarIndices = new();
        private readonly int[] m_coverage;
        private readonly int m_radius;
        private int m_uncovered;

        public IEnumerable<Tile2i> Positions => m_pillarIndices.Keys;
        public bool IsSupported => m_uncovered == 0;

        public TransportSupport(TransportTrajectory trajectory, ImmutableArray<Tile2i> hints, Func<Tile3i, bool> isGroundSupported)
        {
            var proto = trajectory.TransportProto;
            m_radius = proto.MaxPillarSupportRadius.Value;
            if (!proto.NeedsPillars)
            {
                m_coverage = Array.Empty<int>();
                return;
            }

            var tiles = trajectory.TilesSupportInfo;
            m_coverage = new int[tiles.Length];
            m_uncovered = tiles.Length;
            var hinted = new HashSet<Tile2i>(hints.AsEnumerable());
            for (int index = 0; index < tiles.Length; index++)
            {
                TransportSupportInfo tile = tiles[index];
                if (!proto.NeedsPillarsAtGround && isGroundSupported(tile.Position))
                    ChangeCoverage(index, 1);
                else if (tile.PillarAttachmentType != TransportPillarAttachmentType.NoAttachment && hinted.Contains(tile.Position.Xy))
                {
                    if (!m_pillarIndices.TryGetValue(tile.Position.Xy, out var indices))
                        m_pillarIndices.Add(tile.Position.Xy, indices = new List<int>());
                    indices.Add(index);
                    ChangeCoverage(index, 1);
                }
            }
        }

        public void ChangeCoverage(Tile2i position, int delta)
        {
            foreach (int index in m_pillarIndices[position])
                ChangeCoverage(index, delta);
        }

        private void ChangeCoverage(int index, int delta)
        {
            int last = Math.Min(m_coverage.Length - 1, index + m_radius);
            for (int i = Math.Max(0, index - m_radius); i <= last; i++)
            {
                int before = m_coverage[i];
                m_coverage[i] += delta;
                if (before == 0)
                    m_uncovered--;
                else if (m_coverage[i] == 0)
                    m_uncovered++;
            }
        }
    }
}
