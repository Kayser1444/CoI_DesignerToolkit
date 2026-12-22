// CoI Designer Toolkit
// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
//
// Unofficial mod for Captain of Industry. Captain of Industry, MaFi Games, and
// related trademarks, code, and assets belong to MaFi Games. This repository is
// intended to contain only original mod code/configuration; if MaFi Games material
// is included by mistake, I intend to correct it promptly upon discovery or notice.
using System;
using Mafi;
using Mafi.Collections;
using Mafi.Core;
using Mafi.Core.Terrain;
using Mafi.Unity;
using Mafi.Unity.Terrain;
using UnityEngine;

namespace CoIDesignerToolkit;

/// <summary>CoI terrain outlines follow terrain changes and the ocean surface, even while the ruler is parked.</summary>
internal sealed class RulerGuide : IDisposable
{
    private static readonly Color Line = new(1f, .79f, .18f);
    private static readonly Color Axis = new(.28f, .82f, .98f, .83f);
    private static readonly Color Handle = new(.95f, .98f, 1f);
    private readonly Lyst<Vector2f> m_points = new(4);
    private readonly TerrainAreaOutlineRenderer m_line, m_xAxis, m_yAxis, m_start, m_end, m_middle, m_xTick, m_yTick, m_hover;

    internal RulerGuide(DependencyResolver resolver)
    {
        TerrainAreaOutlineRenderer Outline(float width)
        {
            var outline = resolver.Resolve<NewInstanceOf<TerrainAreaOutlineRenderer>>().Instance;
            outline.SnapToOceanLevel();
            outline.SetWidth(width);
            return outline;
        }
        m_line = Outline(.25f);
        m_xAxis = Outline(.12f);
        m_yAxis = Outline(.12f);
        m_start = Outline(.2f);
        m_end = Outline(.2f);
        m_middle = Outline(.2f);
        m_xTick = Outline(.16f);
        m_yTick = Outline(.16f);
        m_hover = Outline(.15f);
    }

    internal void Hover(Tile2i? tile)
    {
        if (tile.HasValue) Box(m_hover, tile.Value, Axis);
        else m_hover.Hide();
    }

    internal void Draw(RulerSpan span)
    {
        Box(m_start, span.Start, Handle);
        if (span.Start == span.End)
        {
            m_end.Hide();
            m_line.Hide();
            m_middle.Hide();
        }
        else
        {
            Box(m_end, span.End, Handle);
            Segment(m_line, span.Start, span.End, Line);
            Diamond(m_middle, span.Midpoint, Line);
        }

        if (span.X > 0 && span.Y > 0)
        {
            Segment(m_xAxis, span.Start, span.Corner, Axis);
            Segment(m_yAxis, span.Corner, span.End, Axis);
            Diamond(m_xTick, RulerSpan.Mid(span.Start, span.Corner), Axis);
            Diamond(m_yTick, RulerSpan.Mid(span.Corner, span.End), Axis);
        }
        else
        {
            m_xAxis.Hide();
            m_yAxis.Hide();
            m_xTick.Hide();
            m_yTick.Hide();
        }
    }

    private void Segment(TerrainAreaOutlineRenderer outline, Tile2i start, Tile2i end, Color color)
    {
        m_points.ClearAndReturn().Add(start.CenterTile2f.Vector2f, end.CenterTile2f.Vector2f);
        outline.SetArea(m_points.BackingArrayAsSlice, color);
    }

    private void Box(TerrainAreaOutlineRenderer outline, Tile2i tile, Color color) =>
        outline.SetArea(new RectangleTerrainArea2i(tile, RelTile2i.One), color);

    private void Diamond(TerrainAreaOutlineRenderer outline, Vector2f centre, Color color)
    {
        var radius = Fix32.FromFraction(3, 8);
        var right = new Vector2f(radius, Fix32.Zero);
        var up = new Vector2f(Fix32.Zero, radius);
        m_points.ClearAndReturn().Add(centre - right, centre + up, centre + right, centre - up);
        outline.SetArea(m_points.BackingArrayAsSlice, color);
    }

    internal void Clear()
    {
        m_line.ClearArea();
        m_xAxis.ClearArea();
        m_yAxis.ClearArea();
        m_start.ClearArea();
        m_end.ClearArea();
        m_middle.ClearArea();
        m_xTick.ClearArea();
        m_yTick.ClearArea();
        m_hover.ClearArea();
    }

    public void Dispose()
    {
        m_line.Dispose();
        m_xAxis.Dispose();
        m_yAxis.Dispose();
        m_start.Dispose();
        m_end.Dispose();
        m_middle.Dispose();
        m_xTick.Dispose();
        m_yTick.Dispose();
        m_hover.Dispose();
    }
}
