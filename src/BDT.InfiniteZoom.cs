// CoI Designer Toolkit
// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
using System;
using System.Collections.Generic;
using HarmonyLib;
using Mafi;
using Mafi.Unity;
using Mafi.Unity.Camera;
using Mafi.Unity.InputControl;
using UnityEngine;

namespace CoIDesignerToolkit;

internal static partial class InfiniteZoom
{
    private const float MinimumDistanceMeters = 1f;
    private const float TerrainHitToleranceMeters = 0.25f;
    private static readonly RelTile1f MinimumRadius = MinimumDistanceMeters.Meters();
    private static readonly RelTile1f SmallestRadius = new RelTile1f(Fix32.FromRaw(1));

    // Leave room for the next scroll multiplication and fixed-point position conversions.
    private static readonly RelTile1f MaximumRadius = RelTile1f.MaxValue / 4;

    public static void ApplyPatches(Harmony harmony)
    {
        harmony.Patch(
            AccessTools.DeclaredMethod(typeof(OrbitalCameraModel), "processZoom"),
            prefix: new HarmonyMethod(typeof(InfiniteZoom), nameof(ExtendWheelZoom)),
            transpiler: new HarmonyMethod(typeof(InfiniteZoom), nameof(PatchWheelZoom)),
            finalizer: new HarmonyMethod(typeof(InfiniteZoom), nameof(RestoreLimits)));
        harmony.Patch(
            AccessTools.DeclaredMethod(typeof(OrbitalCameraModel), "applyCursorCenteredZoomShift"),
            prefix: new HarmonyMethod(typeof(InfiniteZoom), nameof(ZoomTowardCursorSurface)));
        harmony.Patch(
            AccessTools.DeclaredMethod(typeof(OrbitalCameraModel), nameof(OrbitalCameraModel.GetMinGroundClearance)),
            postfix: new HarmonyMethod(typeof(InfiniteZoom), nameof(ReduceGroundClearance)));
        harmony.Patch(
            AccessTools.DeclaredMethod(typeof(OrbitalCameraModel), nameof(OrbitalCameraModel.GetEyeTransform)),
            postfix: new HarmonyMethod(typeof(InfiniteZoom), nameof(UpdateClipPlanes)));
    }

    private static bool IsWheelZoomEnabled =>
        DesignerToolkitSettings.InfiniteZoomEnabled && Mouse.GetScrollWheel() != 0f;

    private static IEnumerable<CodeInstruction> PatchWheelZoom(IEnumerable<CodeInstruction> instructions) =>
        instructions.MethodReplacer(
            AccessTools.DeclaredMethod(typeof(RelTile1f), "op_LessThan", new[] { typeof(RelTile1f), typeof(RelTile1f) }),
            AccessTools.DeclaredMethod(typeof(InfiniteZoom), nameof(ShouldSnapToZoomOutFloor)))
        .MethodReplacer(
            AccessTools.DeclaredMethod(typeof(OrbitalCameraModel), nameof(OrbitalCameraModel.SetOrbitRadius)),
            AccessTools.DeclaredMethod(typeof(InfiniteZoom), nameof(ApplyWheelRadius)));

    private static bool ShouldSnapToZoomOutFloor(RelTile1f radius, RelTile1f floor) =>
        !IsWheelZoomEnabled && radius < floor;

    private static void ApplyWheelRadius(OrbitalCameraModel model, RelTile1f radius) =>
        model.SetOrbitRadius(IsWheelZoomEnabled && radius < MinimumRadius ? MinimumRadius : radius);

    private static void ExtendWheelZoom(
        ref RelTile1f ___m_minPivotDistance,
        ref RelTile1f ___m_maxPivotDistance,
        out (RelTile1f Min, RelTile1f Max)? __state)
    {
        __state = null;
        if (!IsWheelZoomEnabled)
            return;

        __state = (___m_minPivotDistance, ___m_maxPivotDistance);
        // Keep the full scroll amount available to the cursor hit even at the one meter orbit radius.
        ___m_minPivotDistance = SmallestRadius;
        ___m_maxPivotDistance = MaximumRadius;
    }

    private static void RestoreLimits(
        ref RelTile1f ___m_minPivotDistance,
        ref RelTile1f ___m_maxPivotDistance,
        (RelTile1f Min, RelTile1f Max)? __state)
    {
        if (__state is not { } limits)
            return;

        ___m_minPivotDistance = limits.Min;
        ___m_maxPivotDistance = limits.Max;
    }

    private static bool ZoomTowardCursorSurface(
        OrbitalCameraModel __instance,
        ref RelTile1f newOrbitRadius,
        ref RelTile1f ___m_minPivotDistance,
        ref RelTile1f ___m_maxPivotDistance)
    {
        if (!IsWheelZoomEnabled)
            return true;

        var camera = __instance.m_cameraController.Camera;
        Ray ray = camera.ScreenPointToRay(Input.mousePosition);
        if (!TryGetSurfaceDistance(__instance, camera, ray, out float distance))
        {
            if (newOrbitRadius < MinimumRadius)
                newOrbitRadius = MinimumRadius;
            return true;
        }

        float currentRadius = __instance.State.CameraPose.OrbitRadius.ToUnityUnits();
        float scale = newOrbitRadius.ToUnityUnits() / Math.Max(currentRadius, SmallestRadius.ToUnityUnits());
        if (scale == 1f)
            return false;

        float nextDistance = Mathf.Clamp(distance * scale, MinimumDistanceMeters, MaximumRadius.ToUnityUnits());
        // If panning or rotating already put the eye inside the limit, zoom-in must not move it back out.
        float travel = scale < 1f ? Math.Max(0f, distance - nextDistance) : Math.Min(0f, distance - nextDistance);
        RelTile1f radius = nextDistance.Meters();
        Vector3 eye = camera.transform.position + ray.direction * travel;
        Vector3 forward = __instance.GetRotationQuaternion() * Vector3.forward;
        Tile3f pivot = (eye + forward * radius.ToUnityUnits()).ToTile3f();
        Tile2f pivotPosition = __instance.m_terrainManager.ClampToTerrainBounds(pivot.Xy);

        __instance.State.CameraPose.PivotPosition = pivotPosition;
        __instance.State.CameraPose.PivotHeight = pivot.Height - __instance.m_heightDelta;

        // Rebase the rendered orbit together so the surface stays under the cursor as the eye moves.
        // The native radius assignment follows this method and the outer finalizer restores both bounds.
        __instance.m_pivotPositionMeters = pivotPosition.ToVector2();
        __instance.m_pivotHeightMeters = pivot.Height.ToUnityUnits();
        __instance.m_orbitRadiusMeters = radius.ToUnityUnits();
        __instance.m_pivotPositionVelocityX = 0f;
        __instance.m_pivotPositionVelocityY = 0f;
        __instance.m_pivotHeightVelocity = 0f;
        __instance.m_orbitRadiusVelocity = 0f;
        ___m_minPivotDistance = radius;
        ___m_maxPivotDistance = radius;
        return false;
    }

    private static bool TryGetSurfaceDistance(OrbitalCameraModel model, UnityEngine.Camera camera, Ray ray, out float distance)
    {
        // ScreenPointToRay begins at the near plane. The limit is measured from the camera eye.
        float eyeToRayOrigin = Vector3.Dot(ray.origin - camera.transform.position, ray.direction);
        distance = float.PositiveInfinity;
        if (CursorPickingManager.TryPickGoUnderCursor(camera, out _, out RaycastHit hit))
            distance = hit.distance + eyeToRayOrigin;

        Tile3f? terrain = model.m_terrainRendererLazy.Value.Raycast(ray, intersectOcean: true);
        if (terrain.HasValue)
        {
            Vector3 fromRayOrigin = terrain.Value.ToVector3() - ray.origin;
            float alongRay = Vector3.Dot(fromRayOrigin, ray.direction);
            // The terrain raycast can return an off-ray fallback at the edge of the map.
            if (alongRay >= 0f && (fromRayOrigin - ray.direction * alongRay).sqrMagnitude <=
                TerrainHitToleranceMeters * TerrainHitToleranceMeters)
                distance = Math.Min(distance, alongRay + eyeToRayOrigin);
        }

        return !float.IsPositiveInfinity(distance);
    }

    private static void ReduceGroundClearance(OrbitalCameraModel __instance, RelTile1f ___m_minPivotDistance,
        ref HeightTilesF __result)
    {
        if (!DesignerToolkitSettings.InfiniteZoomEnabled || __instance.CameraMode != CameraMode.DefaultGameplay)
            return;

        float scale = Mathf.InverseLerp(MinimumDistanceMeters, ___m_minPivotDistance.ToUnityUnits(), __instance.OrbitRadius);
        __result = new HeightTilesF(__result.Value * scale.ToFix32());
    }

    private static void UpdateClipPlanes(
        OrbitalCameraModel __instance,
        RelTile1f ___m_minPivotDistance,
        ref float nearClip,
        ref float farClip)
    {
        if (!DesignerToolkitSettings.InfiniteZoomEnabled)
            return;

        float radius = __instance.OrbitRadius;
        if (radius < ___m_minPivotDistance.ToUnityUnits())
            nearClip = Math.Min(nearClip, Math.Max(0.02f, radius * 0.05f));

        farClip = Math.Max(farClip, radius + OrbitalCameraModel.FAR_PLANE_MAX_ZOOM);
    }
}
