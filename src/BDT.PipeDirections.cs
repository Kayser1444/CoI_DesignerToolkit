// CoI Designer Toolkit
// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
//
// Unofficial mod for Captain of Industry. Captain of Industry, MaFi Games, and
// related trademarks, code, and assets belong to MaFi Games. This repository is
// intended to contain only original mod code/configuration; if MaFi Games material
// is included by mistake, I intend to correct it promptly upon discovery or notice.
using System;
using System.Collections.Generic;
using CoI.AutoHelpers.Logging;
using HarmonyLib;
using Mafi.Unity;
using Mafi.Unity.InputControl.Factory;
using Mafi.Unity.InstancedRendering;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CoIDesignerToolkit;

/// <summary>
/// CoI clones separate materials for finished sections, blueprint sections
/// and placement previews. Change only those copies, never the shared assets.
/// </summary>
internal static partial class PipeDirections
{
    private static readonly ModLogger s_log = new("BDT.PipeDirections");
    private static readonly MarkerMaterial s_small = new(Atlas.Pipes);
    private static readonly MarkerMaterial s_large = new(Atlas.LargePipes);
    private static readonly MarkerMaterial s_loose = new(Atlas.LooseBelt);
    private enum Atlas { Pipes, LargePipes, LooseBelt }
    private static Material? s_finished, s_blueprint, s_preview;
    internal static LayoutEntityPreviewManager? Previews { private get; set; }

    internal static void ApplyPatches(Harmony harmony)
    {
        try
        {
            harmony.Patch(AccessTools.Method(typeof(AssetsDb), nameof(AssetsDb.GetSharedMaterial), new[] { typeof(string) }),
                postfix: new HarmonyMethod(typeof(PipeDirections), nameof(TrackAssets)));
            harmony.Patch(AccessTools.Method(typeof(InstancingUtils), nameof(InstancingUtils.InstantiateMaterialAndCopyTextures)),
                postfix: new HarmonyMethod(typeof(PipeDirections), nameof(OnMaterialCreated)));
        }
        catch (Exception ex)
        {
            s_log.Exception(ex, "PipeDirections.ApplyPatches");
        }
    }

    private static void TrackAssets(string __0, Material __result)
    {
        switch (__0)
        {
            case "Assets/Base/Transports/ConveyorLoose/ConveyorLoose.mat": s_loose.Source = __result; break;
            case "Assets/Base/Transports/Pipes/Pipes.mat": s_small.Source = __result; break;
            case "Assets/Base/Transports/Pipes/Pipes2.mat": s_large.Source = __result; break;
            case "Assets/Base/Transports/TransportInstanced.mat": s_finished = __result; break;
            case "Assets/Base/Transports/TransportInstancedBlueprint.mat": s_blueprint = __result; break;
            case "Assets/Core/Materials/TransportBlueprint.mat": s_preview = __result; break;
        }
    }

    private static void OnMaterialCreated(Material __0, Material __1, Material __result)
    {
        var marker = ReferenceEquals(__1, s_small.Source) ? s_small :
            ReferenceEquals(__1, s_large.Source) ? s_large :
            ReferenceEquals(__1, s_loose.Source) ? s_loose : null;
        if (marker == null) return;
        bool ghost = ReferenceEquals(__0, s_blueprint) || ReferenceEquals(__0, s_preview);
        if (ghost || ReferenceEquals(__0, s_finished))
            marker.Track(__result, ghost);
    }

    private static bool Enabled(bool ghost) => DesignerToolkitSettings.ExtraDirectionMarkers switch
    {
        DirectionMarkerMode.All => true,
        DirectionMarkerMode.Ghosts => ghost,
        _ => false
    };

    internal static void Refresh()
    {
        s_small.Refresh();
        s_large.Refresh();
        s_loose.Refresh();
    }

    internal static void Dispose()
    {
        Previews = null;
        s_finished = s_blueprint = s_preview = null;
        s_small.Dispose();
        s_large.Dispose();
        s_loose.Dispose();
    }

    private sealed class MarkerMaterial : IDisposable
    {
        private readonly Atlas m_atlas;
        // One entry per renderer material, shared by every transport in its chunk.
        private readonly Dictionary<Material, bool> m_targets = new();
        internal Material? Source;
        private Texture2D? m_mask;
        private Texture2D? m_surface;
        private Texture2D? m_normals;
        private bool m_attempted;

        internal MarkerMaterial(Atlas atlas) => m_atlas = atlas;

        internal void Track(Material material, bool ghost)
        {
            m_targets[material] = ghost;
            if (Enabled(ghost)) Apply(material, true);
        }

        internal void Refresh()
        {
            foreach (var target in m_targets)
                Apply(target.Key, Enabled(target.Value));

            // Tinted previews are cloned directly from a cached preview.
            // New tints inherit its current textures. Refresh existing ones too.
            if (Previews == null) return;
            foreach (var tint in Previews.m_tintedPreviewMaterialsCache)
                if (m_targets.ContainsKey(tint.Key.Item1))
                    Apply(tint.Value, Enabled(true));
        }

        private void Apply(Material target, bool enabled)
        {
            if (target == null || Source == null) return;
            if (enabled && !m_attempted) Prepare(Source);
            if (m_surface == null) return;
            Copy("_MainTex", m_surface);
            Copy("_MetallicGlossMap", m_mask);
            Copy("_BumpMap", m_normals);

            void Copy(string property, Texture2D? marked)
            {
                if (target.HasProperty(property))
                    target.SetTexture(property, enabled ? marked : Source.GetTexture(property));
            }
        }

        private void Prepare(Material source)
        {
            m_attempted = true;
            try
            {
                // The blue channel of the packed map controls the dark paint.
                // Keep relief and surface details aligned with it so the old
                // hatching and rivets never cut through a side chevron.
                m_mask = Remap(source, "_MetallicGlossMap", m_atlas);
                m_normals = Remap(source, "_BumpMap", m_atlas);
                m_surface = Remap(source, "_MainTex", m_atlas);
                s_log.Info($"Prepared direction markings for {source.name}.");
            }
            catch (Exception ex)
            {
                ReleaseTextures();
                s_log.Warning($"Using original direction markings for {source.name}. {ex.Message}");
            }
        }

        public void Dispose()
        {
            m_targets.Clear();
            Source = null;
            m_attempted = false;
            ReleaseTextures();
        }

        private void ReleaseTextures()
        {
            if (m_mask != null) Object.Destroy(m_mask);
            if (m_surface != null) Object.Destroy(m_surface);
            if (m_normals != null) Object.Destroy(m_normals);
            m_surface = m_mask = m_normals = null;
        }
    }

    // One mipmapped copy per map and atlas, independent of the number of pipes.
    // 1024 gives about 170 texels per tile. The game textures are GPU-only.
    private const int Size = 1024;

    private static Texture2D Remap(Material material, string property, Atlas atlas)
    {
        if (!material.HasProperty(property) || material.GetTexture(property) is not Texture2D source ||
            source.width != source.height)
            throw new InvalidOperationException($"Unexpected transport texture for {property}.");

        bool linear = property != "_MainTex";
        var result = new Texture2D(Size, Size, TextureFormat.RGBA32, mipChain: true, linear: linear)
        {
            name = "BDT " + source.name,
            wrapMode = source.wrapMode,
            filterMode = source.filterMode,
            anisoLevel = source.anisoLevel
        };
        try
        {
            var previous = RenderTexture.active;
            var target = RenderTexture.GetTemporary(Size, Size, 0, RenderTextureFormat.ARGB32,
                linear ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB);
            try
            {
                Graphics.Blit(source, target);
                RenderTexture.active = target;
                result.ReadPixels(new Rect(0, 0, Size, Size), 0, 0, recalculateMipMaps: false);
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
            }

            var pixels = result.GetPixels32();
            if (atlas == Atlas.LooseBelt)
                MarkLooseBelts(pixels, property == "_MainTex");
            else
                RemapBands(pixels, atlas == Atlas.LargePipes, property == "_MetallicGlossMap");
            result.SetPixels32(pixels);
            result.Apply(updateMipmaps: true, makeNoLongerReadable: true);
            return result;
        }
        catch
        {
            Object.Destroy(result);
            throw;
        }
    }

    // The six panels repeat along +U (flow). Both outer walls share V.
    // Coordinates are in the 1024-square working copy, measured from below.
    private static void MarkLooseBelts(Color32[] pixels, bool albedo)
    {
        var row = new Color32[170];
        // Sample inside each paint colour, away from blended stripe edges.
        var orangePaint = pixels[657 * Size + 43];
        var blackPaint = pixels[657 * Size + 59];
        for (int panel = 0; panel < 6; panel++)
        {
            int start = (panel * Size + 3) / 6;
            if (albedo)
            {
                var blue = pixels[422 * Size + start + 85];
                int orange = 0;
                for (int x = 25; x < 145; x++)
                {
                    var color = pixels[657 * Size + start + x];
                    if (color.r > color.b + 100) orange++;
                }
                if (blue.b < blue.r + 80 || orange < 40 || orange > 80)
                    throw new InvalidOperationException("Unexpected loose conveyor panel layout.");
            }

            // I. Cover the two recessed dots with nearby clean steel, then
            // paint two black arrows, leaving the panel joints alone.
            // Work downwards so the donor rows still contain unpainted steel.
            for (int y = 205; y >= 169; y--)
            {
                int offset = y * Size + start;
                int bend = 18 - Math.Abs(y - 187);
                for (int x = 10; x < 161; x++)
                {
                    if (y >= 188 && (x < 37 || x > 134))
                        pixels[offset + x] = pixels[offset + x - 20 * Size];
                    int dx = x - bend;
                    if (albedo && ((dx >= 25 && dx < 55) || (dx >= 97 && dx < 127)))
                        pixels[offset + x] = new Color32(32, 32, 32, 255);
                }
            }

            // II. Bend both ends of the long inset. Move the bevel and
            // gloss with the paint, keeping the corner fasteners outside.
            for (int y = 405; y <= 439; y++)
            {
                int offset = y * Size + start;
                Array.Copy(pixels, offset, row, 0, row.Length);
                int shift = 10 - (3 * Math.Abs(y - 422) + 1) / 2;
                for (int x = 12; x < 159; x++)
                    pixels[offset + x] = row[Math.Max(15, Math.Min(156, x - shift))];
            }

            // III. The old diagonal paint extends into the bevel. Clear its
            // filtered fringe on all four sides before generating mipmaps.
            for (int y = 640; y <= 674; y++)
            {
                int inset = 16 - Math.Abs(y - 657);
                int offset = y * Size + start;
                for (int x = 18; x <= 151; x++)
                {
                    bool inside = inset >= 0 && x >= 21 && x <= 148;
                    bool painted = inside && (x - 21 + 32 - inset) % 32 < 16;
                    pixels[offset + x] = painted ? orangePaint : blackPaint;
                }
            }
        }
    }

    // The CoI pipe atlases store the small three tiers together and IV
    // separately. V wraps from the underside back to the underside. Leave
    // every unrelated part of the atlas intact.
    private static void RemapBands(Color32[] pixels, bool tierFour, bool checkMask)
    {
        if (tierFour)
            RepeatCrown(4, .010, .34223, .070);
        else
        {
            RepeatCrown(1, .010, .16365, .038);
            RepeatCrown(2, .17365, .37807, .051);
            RepeatCrown(3, .38807, .64354, .060);
        }

        void RepeatCrown(int tier, double bottom, double end, double cleanWidth)
        {
            // One clean group occupies the first quarter of U. Reuse its
            // artwork so each tier keeps its own count, spacing and direction.
            const int pitch = Size / 4; // Four groups per six tiles, up from two.
            double quarter = (end - bottom) / 4;
            double crown = (bottom + end) / 2;
            if (checkMask)
            {
                // A different texture pack or game update may use a different
                // layout. In that case keep the entire original material.
                int start = (int)(crown * Size) * Size;
                int count = 0;
                for (int i = start + 1; i < start + pitch; i++)
                    if (pixels[i].b >= 128 && pixels[i - 1].b < 128) count++;
                if (count != tier)
                    throw new InvalidOperationException($"Unexpected tier {tier} pipe mask ({count} chevrons).");
            }

            // Copy just the strip we need before overwriting its rows. The
            // clean band excludes the stripe borders beside the wider crowns.
            int first = (int)((crown - cleanWidth / 2) * Size);
            int rows = (int)((crown + cleanWidth / 2) * Size) - first + 1;
            var group = new Color32[rows * pitch];
            for (int i = 0; i < rows; i++)
                Array.Copy(pixels, (first + i) * Size, group, i * pitch, pitch);

            // Include both halves at the underside seam and bleed a few
            // texels into the atlas gutter for filtering at a distance.
            for (int y = (int)(bottom * Size) - 3; y < (int)(end * Size) + 3; y++)
            {
                double face = ((y + .5) / Size - bottom) / quarter;
                int nearest = (int)Math.Round(face);
                double offset = (face - nearest) * Math.Min(quarter, cleanWidth);
                int row = ((int)((crown + offset) * Size) - first) * pitch;
                int shift = (nearest & 1) * (pitch / 2);
                for (int x = 0; x < Size; x += pitch)
                {
                    // Wrap the half-pitch side offset across U=0.
                    Array.Copy(group, row + shift, pixels, y * Size + x, pitch - shift);
                    if (shift != 0)
                        Array.Copy(group, row, pixels, y * Size + x + shift, shift);
                }
            }
        }
    }
}
