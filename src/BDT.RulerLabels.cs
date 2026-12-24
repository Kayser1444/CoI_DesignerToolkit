// CoI Designer Toolkit
// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
//
// Unofficial mod for Captain of Industry. Captain of Industry, MaFi Games, and
// related trademarks, code, and assets belong to MaFi Games. This repository is
// intended to contain only original mod code/configuration; if MaFi Games material
// is included by mistake, I intend to correct it promptly upon discovery or notice.
using System.Collections.Generic;
using Mafi;
using Mafi.Core.Terrain;
using Mafi.Localization;
using Mafi.Unity;
using UnityEngine;
using Mafi.Unity.UiToolkit;
using Mafi.Unity.UiToolkit.Component;
using UI = UnityEngine.UIElements;
using Mode = CoIDesignerToolkit.DesignerToolkitSettings.RulerNumberMode;

namespace CoIDesignerToolkit;

internal sealed class RulerLabels : MonoBehaviour
{
    internal RulerTool? Tool;
    internal Camera WorldCamera = null!;
    private readonly List<Rect> m_used = new();
    internal UiRoot Root = null!;
    private readonly List<(UiComponent Host, UI.Label Text)> m_labels = new();
    private int m_visible;
    private float m_scale;

    internal void ClearLabels()
    {
        foreach (var label in m_labels) label.Host.RemoveFromHierarchy();
        m_labels.Clear();
        m_visible = 0;
    }

    private void LateUpdate()
    {
        m_used.Clear();
        if (DesignerToolkitSettings.RulerNumbers != Mode.Off && Tool != null && WorldCamera != null)
        {
            m_scale = Root.CurrentScale;
            Tool.DrawLengths(this, WorldCamera);
        }
        for (int i = m_used.Count; i < m_visible; i++) m_labels[i].Host.Hide();
        m_visible = m_used.Count;
    }

    internal void Draw(RulerGuide guide, Camera camera, TerrainManager terrain)
    {
        var span = guide.VisibleSpan;
        bool inclusive = DesignerToolkitSettings.RulerNumbers == Mode.Inclusive;
        if (guide.Inclusive != inclusive)
        {
            guide.Inclusive = inclusive;
            guide.LengthText = guide.XText = guide.YText = null;
        }
        int extra = inclusive ? 1 : 0;
        bool triangle = span.X != 0 && span.Y != 0;
        var culture = LocalizationManager.CurrentCultureInfo;
        var middle = Project(span.Midpoint);
        var corner = triangle ? Project(span.Corner.CenterTile2f.Vector2f) : middle;
        Place(middle, middle - corner, guide.LengthText ??= (inclusive ? span.InclusiveLength : span.Length).ToString("0.##", culture), guide.VisibleColor);
        if (!triangle) return;
        var x = Project(RulerSpan.Mid(span.Start, span.Corner));
        var y = Project(RulerSpan.Mid(span.Corner, span.End));
        Place(x, x - middle, guide.XText ??= (span.X + extra).ToString(culture), RulerGuide.Axis);
        Place(y, y - middle, guide.YText ??= (span.Y + extra).ToString(culture), RulerGuide.Axis);

        Vector3 Project(Vector2f point)
        {
            var tile = new Tile2f(point);
            var height = terrain.IsOcean(tile.Tile2i) ? TerrainManager.HEIGHT_JUST_ABOVE_OCEAN : terrain.GetHeight(tile);
            var screen = camera.WorldToScreenPoint(tile.ExtendHeight(height).ToVector3());
            screen.y = Screen.height - screen.y;
            return screen / m_scale;
        }
    }

    private void Place(Vector3 point, Vector2 outward, string text, Color color)
    {
        if (point.z <= 0 || point.x < 0 || point.x > Screen.width / m_scale || point.y < 0 || point.y > Screen.height / m_scale) return;
        var size = new Vector2(10 + 9 * text.Length, 21);
        var direction = outward.sqrMagnitude < .01f ? Vector2.down : outward.normalized;
        // Prefer the outside of the triangle. Keep labels near their midpoint at low zoom.
        for (int attempt = 0; attempt < 3; attempt++)
        {
            var offset = direction * (16 + attempt * size.y);
            var rect = new Rect((Vector2)point + offset - size * .5f, size);
            if (rect.xMin < 0 || rect.yMin < 0 || rect.xMax > Screen.width / m_scale || rect.yMax > Screen.height / m_scale) continue;
            bool overlaps = false;
            foreach (var used in m_used)
                if (rect.Overlaps(used)) { overlaps = true; break; }
            if (overlaps) continue;
            int index = m_used.Count;
            m_used.Add(rect);
            if (index == m_labels.Count)
            {
                var host = new UiComponent();
                host.Element.style.position = UI.Position.Absolute;
                var label = new UI.Label { pickingMode = UI.PickingMode.Ignore };
                label.style.unityTextAlign = TextAnchor.MiddleCenter;
                label.style.unityFontStyleAndWeight = UnityEngine.FontStyle.Bold;
                label.style.fontSize = 14;
                label.style.backgroundColor = new Color(.03f, .05f, .08f, .85f);
                label.style.height = size.y;
                host.Element.Add(label);
                host.IgnoreInputPicking(isIgnored: true, recursive: true);
                Root.AddComponent(host, UiLayer.WORLD_OVERLAY);
                m_labels.Add((host, label));
            }
            var (container, number) = m_labels[index];
            if (index >= m_visible) container.Show();
            container.Element.style.left = rect.x;
            container.Element.style.top = rect.y;
            number.style.width = rect.width;
            color.a = 1;
            number.style.color = color;
            number.text = text;
            return;
        }
    }
}
