// CoI Designer Toolkit
// Copyright (c) 2026 Kayser
// Licensed under the MIT License.
using System;
using Mafi;
using Mafi.Core;
using Mafi.Core.Entities;
using Mafi.Core.Entities.Blueprints;
using Mafi.Core.Entities.Static.Layout;
using Mafi.Core.Factory.Transports;

namespace CoIDesignerToolkit;

/// <summary>Full saved footprint before overlap, filters or research substitutions.</summary>
internal struct BlueprintBounds
{
    private bool m_hasTiles, m_hasVolume;
    private Tile2i m_first, m_last;
    private int m_bottom, m_top;

    internal (int X, int Y, int Height) Size => m_hasTiles
        ? (m_last.X - m_first.X + 1, m_last.Y - m_first.Y + 1, m_top - m_bottom)
        : default;

    internal static (int X, int Y, int Height)? Measure(IBlueprint blueprint)
    {
        var bounds = new BlueprintBounds();
        foreach (var item in blueprint.Items)
        {
            if (item.Prototype.ValueOrNull is ILayoutEntityProto building && item.Transform is { } transform)
                bounds.AddLayout(building.Layout, transform);
            else if (item.Prototype.ValueOrNull is TransportProto && item.Trajectory.ValueOrNull is { } path && !path.Pivots.IsEmpty)
                foreach (var pivot in path.Pivots) bounds.AddPivot(pivot);
            else
                // A missing mod can leave just the serialized config. A partial extent would be misleading.
                return null;
        }
        foreach (var surface in blueprint.Surfaces) bounds.AddSurface(surface);
        foreach (var decal in blueprint.Decals) bounds.AddSurface(decal);
        return bounds.m_hasTiles ? bounds.Size : null;
    }

    internal void AddLayout(EntityLayout layout, TileTransform transform)
    {
        // Match the inclusive corner tiles used by vanilla drag placement. The layout
        // transform accounts for the entity's core offset, reflection and rotation.
        AddTile(layout.Transform(RelTile2i.Zero, transform));
        AddTile(layout.Transform(layout.LayoutSize.Xy - RelTile2i.One, transform));
        int z = transform.Position.Z;
        AddHeight(z + layout.LayoutMinHeight.Value, z + layout.LayoutSize.Z);
    }

    internal void AddPivot(Tile3i pivot)
    {
        AddTile(pivot.Xy);
        AddHeight(pivot.Z, pivot.Z + 1);
    }

    internal void AddSurface(TileSurfaceCopyPasteData surface)
    {
        // Surfaces and decals store XY only. They follow the destination terrain.
        AddTile(surface.Position);
        AddTile(surface.Position + new RelTile2i(surface.Width - 1, surface.Height - 1));
    }

    private void AddTile(Tile2i tile)
    {
        m_first = m_hasTiles ? m_first.Min(tile) : tile;
        m_last = m_hasTiles ? m_last.Max(tile) : tile;
        m_hasTiles = true;
    }

    private void AddHeight(int bottom, int topExclusive)
    {
        m_bottom = m_hasVolume ? Math.Min(m_bottom, bottom) : bottom;
        m_top = m_hasVolume ? Math.Max(m_top, topExclusive) : topExclusive;
        m_hasVolume = true;
    }
}
