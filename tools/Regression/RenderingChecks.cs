// CoI Designer Toolkit
// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
using System.Collections.Generic;
using Mafi.Core.Factory.Transports;
using Mafi.Unity.InstancedRendering;
using Mafi.Unity;
using Mafi.Unity.Camera;
using Mafi;
using UnityEngine;
using static CoIDesignerToolkit.RegressionFixture;

namespace CoIDesignerToolkit;

internal static partial class DesignerToolkitSettings
{
    internal static IEnumerator<int> RegressionZoom()
    {
        bool prior = InfiniteZoomEnabled;
        try
        {
            foreach (bool on in new[] { false, true })
            {
                InfiniteZoomEnabled = on;
                InfiniteZoom.Regression(on);
            }
        }
        finally { InfiniteZoomEnabled = prior; }
        yield return 1;
    }

    // Do not write to the real player's preferences.
    internal static void RegressionRulerLengths(RulerNumberMode mode) => RulerNumbers = mode;

    internal static void RegressionPillarVisibility(HeightFilterPillarVisibility mode)
    {
        HeightFilterPillarVisibility = mode;
        HeightFilterPillarVisibilityChanged?.Invoke(mode);
    }

    internal static void RegressionMarkers(DirectionMarkerMode mode)
    {
        ExtraDirectionMarkers = mode;
        PipeDirections.Refresh();
    }
}

internal static partial class InfiniteZoom
{
    internal static void Regression(bool on)
    {
        // Only OrbitRadius is read. Keep these probes independent of the player's saved camera pose.
        var camera = (OrbitalCameraModel)System.Runtime.Serialization.FormatterServices
            .GetUninitializedObject(typeof(OrbitalCameraModel));
        camera.m_orbitRadiusMeters = 1f;
        float near = 1f, far = 100f;
        UpdateClipPlanes(camera, 10f.Meters(), ref near, ref far);
        Require(Mathf.Approximately(near, on ? .05f : 1f), "Close zoom clipping");
        camera.m_orbitRadiusMeters = 1000f;
        far = 100f;
        UpdateClipPlanes(camera, 10f.Meters(), ref near, ref far);
        Require(on ? far > 1000f : far == 100f, "Distant zoom clipping");
    }
}

internal static partial class PipeDirections
{
    internal static IEnumerator<int> Regression()
    {
        var before = DesignerToolkitSettings.ExtraDirectionMarkers;
        var targets = new List<(Material source, Material instance, bool ghost)>();
        try
        {
            foreach (var source in new[] { s_small.Source, s_large.Source, s_loose.Source })
            foreach (var template in new[] { s_preview, s_blueprint, s_finished })
            {
                Require(source != null && template != null, $"Missing material {source} / {template}");
                var instance = InstancingUtils.InstantiateMaterialAndCopyTextures(template!, source!, true);
                targets.Add((source!, instance, template != s_finished));
            }

            foreach (var mode in new[] { DirectionMarkerMode.None, DirectionMarkerMode.All, DirectionMarkerMode.Ghosts })
            {
                DesignerToolkitSettings.RegressionMarkers(mode);
                foreach (var (source, instance, ghost) in targets)
                {
                    bool changed = mode == DirectionMarkerMode.All || (mode == DirectionMarkerMode.Ghosts && ghost);
                    Require(instance.HasProperty("_MainTex"), $"Missing transport surface: {instance.name}");
                    foreach (var key in new[] { "_MainTex", "_BumpMap", "_MetallicGlossMap" })
                    {
                        if (!instance.HasProperty(key)) continue;
                        var texture = instance.GetTexture(key);
                        Require(texture != null && (texture != source.GetTexture(key)) == changed,
                            $"{source.name} {instance.name} {mode} {key}");
                    }
                }
                yield return 1;
            }
        }
        finally
        {
            DesignerToolkitSettings.RegressionMarkers(before);
            foreach (var target in targets) Object.Destroy(target.instance);
        }
    }
}

internal sealed partial class HeightFilter
{
    internal static IEnumerator<int> Regression(Transport low, Transport high)
    {
        int prior = DesignerToolkitSettings.HeightFilterMaxVisibleLevel;
        var mode = DesignerToolkitSettings.HeightFilterPillarVisibility;
        try
        {
            DesignerToolkitSettings.RegressionPillarVisibility(HeightFilterPillarVisibility.Off);
            DesignerToolkitSettings.SetHeightFilterMaxVisibleLevel(1);
            yield return 3;
            var filter = s_instance!;
            Require(!filter.ShouldBeHidden(low) && filter.ShouldBeHidden(high), "Elevation classification");
            Require(filter.m_hiddenTransportIds.Contains(high.Id.Value) && !filter.m_hiddenTransportIds.Contains(low.Id.Value),
                "One-level filter did not hide only elevated transport");
            Require(filter.m_hiddenPillarIds.Count > 0, "Pillars were not hidden");
            // The UI counts ground as level one. Pipe IV sits two tiles above ground.
            DesignerToolkitSettings.SetHeightFilterMaxVisibleLevel(2);
            yield return 2;
            Require(filter.m_hiddenTransportIds.Contains(high.Id.Value), "Pipe appeared a level too early");
            DesignerToolkitSettings.SetHeightFilterMaxVisibleLevel(3);
            yield return 2;
            Require(!filter.m_hiddenTransportIds.Contains(high.Id.Value) && filter.m_hiddenPillarIds.Count > 0,
                "The Off preference should keep supports hidden when their pipe becomes visible");
            DesignerToolkitSettings.RegressionPillarVisibility(HeightFilterPillarVisibility.Attached);
            yield return 2;
            Require(filter.m_hiddenPillarIds.Count == 0, "Visible pipe did not recover its attached supports");
            DesignerToolkitSettings.SetHeightFilterMaxVisibleLevel(6);
            yield return 3;
            Require(!filter.m_hiddenTransportIds.Contains(high.Id.Value) && filter.m_hiddenPillarIds.Count == 0,
                "Transport or supports remained hidden");
        }
        finally
        {
            DesignerToolkitSettings.RegressionPillarVisibility(mode);
            DesignerToolkitSettings.SetHeightFilterMaxVisibleLevel(prior);
        }
    }
}
