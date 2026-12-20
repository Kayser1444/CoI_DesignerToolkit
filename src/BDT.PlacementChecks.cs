// CoI Designer Toolkit
// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
using Mafi;
using Mafi.Unity;
using Mafi.Unity.InputControl.Factory;
using UnityEngine;

namespace CoIDesignerToolkit;

internal sealed partial class PlacementSession
{
    private bool CanConfirm()
    {
        if (!VisibleInCamera())
        {
            p.m_cameraController.PanTo(fixedPose.Position.Xy.CornerTile2f);
            return false;
        }
        foreach (var pair in p.m_entityPreviews)
        {
            if (Current(pair.Key)) continue;
            selectedItem = -1;
            checkingUntil = Time.unscaledTime + 1;
            p.m_cursorMessage.MessageInfo(BdtLocalization.CheckingPlacement.AsFormatted);
            return false;
        }
        return true;
    }

    // Vanilla retains the last rendered result while the simulation checks a newer pose.
    private static bool Current(IStaticEntityPreview preview) =>
        !preview.IsDestroyed && preview.ValidationResult.HasValue && preview switch
        {
            LayoutEntityPreview layout => layout.m_currentVersion == layout.m_pillarsVersion
                && layout.m_currentVersion == layout.m_simProcessedVersion,
            StaticTransportPreview transport => transport.m_requestProcessed && !transport.m_forceProcessRequest,
            _ => true
        };

    private bool VisibleInCamera()
    {
        var camera = p.m_cameraController.Camera;
        // Test the corners of each footprint, including long transport spans crossing the viewport.
        bool Visible(Vector3 a, Vector3 b)
        {
            Vector3 low = Vector3.Min(a, b) - Vector3.one;
            Vector3 high = Vector3.Max(a, b) + Vector3.one;
            int common = 31;
            for (int i = 0; i < 8; i++)
            {
                var point = camera.WorldToViewportPoint(new Vector3((i & 1) == 0 ? low.x : high.x,
                    (i & 2) == 0 ? low.y : high.y, (i & 4) == 0 ? low.z : high.z));
                common &= (point.x < 0 ? 1 : point.x > 1 ? 2 : 0)
                    | (point.y < 0 ? 4 : point.y > 1 ? 8 : 0) | (point.z <= 0 ? 16 : 0);
                if (common == 0) return true;
            }
            return false;
        }
        foreach (var entry in p.m_entityPreviews)
        {
            if (entry.Key is LayoutEntityPreview building)
            {
                var layout = building.LayoutEntityProto.Layout;
                var first = layout.Transform(RelTile2i.Zero, building.Transform);
                var last = layout.Transform(layout.LayoutSize.Xy - RelTile2i.One, building.Transform);
                int z = building.Transform.Position.Z;
                if (Visible(first.ExtendZ(z + layout.LayoutMinHeight.Value).ToCenterVector3(),
                    last.ExtendZ(z + layout.LayoutSize.Z - 1).ToCenterVector3())) return true;
            }
            else if (entry.Key is StaticTransportPreview belt)
            {
                var pivots = belt.m_currentTrajectory.Pivots;
                var prev = pivots.First.ToCenterVector3();
                foreach (var pivot in pivots)
                {
                    var point = pivot.ToCenterVector3();
                    if (Visible(prev, point)) return true;
                    prev = point;
                }
            }
        }
        foreach (var surfaces in new[] { p.m_surfacesToAdd, p.m_decalsToAdd })
            foreach (var surface in surfaces)
            {
                var first = surface.Position.ExtendZ(fixedPose.Position.Z);
                if (Visible(first.ToCenterVector3(), (first + new RelTile3i(surface.Width - 1,
                    surface.Height - 1, 0)).ToCenterVector3())) return true;
            }
        return false;
    }
}
