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
using System.IO;
using System.Text.RegularExpressions;
using Mafi;
using Mafi.Collections;
using Mafi.Core.Entities.Blueprints;
using Mafi.Core.Game;
using Mafi.Core.Mods;
using Mafi.Core.Syncers;
using Mafi.Localization;
using Mafi.Serialization;
using Mafi.Unity.UiToolkit.Component;
using Mafi.Unity.UiToolkit.Library;
using CoI.AutoHelpers.Logging;
using CoI.AutoHelpers.Persistence;
using CoI.AutoHelpers.Settings;
using CoI.AutoHelpers.Preferences;
using UnityEngine;
using Mafi.Unity.Ui.Library;
using Mafi.Unity.UiToolkit;
using Mafi.Unity.InputControl;

namespace CoIDesignerToolkit;

internal enum MarkdownTableLanguage
{
    English = 0,
    Local = 1,
    Both = 2,
    Hybrid = 3,
}

internal enum MarkdownNumberFormat
{
    Auto = 0,
    English = 1,
    Local = 2,
}

internal enum DirectionMarkerMode
{
    None = 0,
    Ghosts = 1,
    All = 2,
}

internal enum ThroughputHeatmapMode
{
    None = 0,
    Relative = 1,
    Capacity = 2,
}

internal enum HeightFilterTransportVisibility
{
    Low = 0,
    Medium = 1,
    High = 2,
}

internal enum HeightFilterPillarVisibility
{
    Detached = 0,
    Attached = 1,
    Top = 2,
    Off = 3,
}

internal static partial class DesignerToolkitSettings
{
    internal const string SettingsStateConfigKey = "dtkSettingsStateJson";

    private static Mafi.Core.Game.GameDifficultyConfig? s_difficultyConfig;

    public static void SetDifficultyConfig(Mafi.Core.Game.GameDifficultyConfig config)
    {
        s_difficultyConfig = config;
    }

    public static bool IsSandbox => s_difficultyConfig != null && s_difficultyConfig.IsSandbox;

    private const int DEFAULT_THROUGHPUT_DAYS_TO_AVERAGE = 30;

    private const int SETTINGS_SCHEMA_VERSION = 1;
    private const string SETTINGS_TAB_ICON_ASSET =
        "Assets/Unity/UserInterface/Toolbar/Blueprints.svg";
    private static readonly Px SETTINGS_RESET_MARGIN = 28.px();
    private static readonly Px SETTINGS_SECTION_INDENT = 4.pt();
    private static readonly Px SETTINGS_OPTIONS_GAP = 2.pt();
    private static readonly Px SETTINGS_CONTROL_WIDTH = 140.px();

    private static readonly ModLogger s_log = new ModLogger("BDT.Settings");

    private const string GLOBAL_SETTINGS_FILE = "BDTsettings.json";

    public static MarkdownTableLanguage MarkdownTableLanguage { get; private set; } =
        MarkdownTableLanguage.English;
    public static MarkdownNumberFormat MarkdownNumberFormat { get; private set; } =
        MarkdownNumberFormat.Auto;
    internal static bool SnapToPresent { get; set; }
    public static bool InstantBuildModeEnabled { get; private set; }
    public static bool NormalizeSymmetricEnabled { get; private set; } = true;
    public static bool QuickReplaceEnabled { get; private set; }
    public static bool MoveBuildingsEnabled { get; private set; }
    public static bool InfiniteZoomEnabled { get; private set; } = true;
    public static bool MatchTransportTierEnabled { get; private set; } = true;
    public static bool LegacyBeltConfigurationsEnabled { get; private set; } = true;
    public static int HeightFilterMaxVisibleLevel { get; private set; } = 6;
    public static HeightFilterTransportVisibility HeightFilterTransportVisibility { get; private set; } = HeightFilterTransportVisibility.Medium;
    public static HeightFilterPillarVisibility HeightFilterPillarVisibility { get; private set; } = HeightFilterPillarVisibility.Detached;
    public static bool ThroughputOverlayEnabled { get; private set; } = true;
    public static int ThroughputDaysToAverage { get; private set; } = DEFAULT_THROUGHPUT_DAYS_TO_AVERAGE;
    public static bool ThroughputGlowEnabled { get; private set; } = true;
    public static ThroughputHeatmapMode ThroughputHeatmapMode { get; private set; } = ThroughputHeatmapMode.Capacity;
    public static bool ThroughputColorblindMode { get; private set; } = false;
    public static bool ThroughputShowAsPercent { get; private set; } = false;
    public static bool PollutionOverlayEnabled { get; private set; } = false;
    public static bool PollutionGlowEnabled { get; private set; } = false;
    public static ColorRgba PollutionGlowColor { get; private set; } = ColorRgba.White;
    public static int PollutionDaysToAverage { get; private set; } = 360;
    public static bool PollutionShowAir { get; private set; } = true;
    public static bool PollutionShowGround { get; private set; } = true;
    public static bool PollutionShowSolidWaste { get; private set; } = true;
    public static bool PollutionShowVehicle { get; private set; } = true;
    public static bool PollutionShowShip { get; private set; } = true;
    public static bool RadiationOverlayEnabled { get; private set; } = false;
    public static bool RadiationGlowEnabled { get; private set; } = false;
    public static int RadiationDaysToAverage { get; private set; } = 30;
    public static bool LayoutBoxModeEnabled { get; private set; } = false;
    public static bool UseRecycleBin { get; private set; } = true;
    public static string RecycleBinFolderName { get; private set; } = "Recycle Bin";
    public static int BlueprintSpacing { get; private set; } = 6;
    public static DirectionMarkerMode ExtraDirectionMarkers { get; private set; } = DirectionMarkerMode.Ghosts;
    public static bool PreColorPipesEnabled { get; private set; } = true;
    public static bool IsFirstUnpausePending { get; set; } = true;

    private static Func<BlueprintsLibrary>? s_blueprintsLibraryProvider;

    public static void SetBlueprintsLibraryProvider(Func<BlueprintsLibrary> provider)
    {
        s_blueprintsLibraryProvider = provider;
    }

    public static string GetFormattedRecycleBinName()
    {
        string name = RecycleBinFolderName;
        if (UseRecycleBin)
        {
            return $"<color=grey>{name}</color>";
        }
        return name;
    }

    private static void SetBlueprintSpacing(int spacing)
    {
        BlueprintSpacing = Math.Max(0, Math.Min(12, spacing));
    }

    private static void SetUseRecycleBin(bool enabled)
    {
        if (UseRecycleBin == enabled)
            return;

        UseRecycleBin = enabled;

        if (s_blueprintsLibraryProvider != null)
        {
            try
            {
                var library = s_blueprintsLibraryProvider();
                if (library != null)
                {
                    UpdateRecycleBinFolderFormatting(library);
                }
            }
            catch (Exception ex)
            {
                s_log.Exception(ex, "Failed to update recycle bin folder formatting on toggle");
            }
        }
    }

    private static string StripRichText(string input)
    {
        if (string.IsNullOrEmpty(input)) return string.Empty;
        return Regex.Replace(input, "<.*?>", string.Empty);
    }

    private static void UpdateRecycleBinFolderFormatting(BlueprintsLibrary library)
    {
        IBlueprintsFolder root = library.Root;
        if (root == null) return;

        string configName = RecycleBinFolderName;
        string coloredName = $"<color=grey>{configName}</color>";
        string targetName = UseRecycleBin ? coloredName : configName;

        IBlueprintsFolder? targetFolder = null;
        for (int i = 0; i < root.Folders.Count; i++)
        {
            var folder = root.Folders[i];
            string strippedName = StripRichText(folder.Name);
            if (string.Equals(strippedName, configName, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(strippedName, "Recycle Bin", StringComparison.OrdinalIgnoreCase))
            {
                targetFolder = folder;
                break;
            }
        }

        if (targetFolder != null && targetFolder.Name != targetName)
        {
            library.RenameItem(targetFolder, targetName);
            s_log.Info($"Updated recycle bin folder formatting to '{targetName}'");
        }
    }

    private static void SetRecycleBinFolderName(string newName)
    {
        if (RecycleBinFolderName == newName)
            return;

        string oldName = RecycleBinFolderName;
        RecycleBinFolderName = newName;

        if (s_blueprintsLibraryProvider != null)
        {
            try
            {
                var library = s_blueprintsLibraryProvider();
                if (library != null)
                {
                    RenameRecycleBinFolder(library, oldName, newName);
                }
            }
            catch (Exception ex)
            {
                s_log.Exception(ex, "Failed to rename recycle bin folder on settings change");
            }
        }
    }

    private static void RenameRecycleBinFolder(BlueprintsLibrary library, string oldName, string newName)
    {
        IBlueprintsFolder root = library.Root;
        if (root == null) return;

        string targetNewName = UseRecycleBin ? $"<color=grey>{newName}</color>" : newName;

        IBlueprintsFolder? oldFolder = null;
        IBlueprintsFolder? newFolder = null;

        for (int i = 0; i < root.Folders.Count; i++)
        {
            var folder = root.Folders[i];
            string strippedName = StripRichText(folder.Name);
            if (string.Equals(strippedName, oldName, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(strippedName, "Recycle Bin", StringComparison.OrdinalIgnoreCase))
            {
                oldFolder = folder;
            }
            else if (string.Equals(strippedName, newName, StringComparison.OrdinalIgnoreCase))
            {
                newFolder = folder;
            }
        }

        if (oldFolder != null && newFolder == null)
        {
            library.RenameItem(oldFolder, targetNewName);
            s_log.Info($"Renamed recycle bin folder from '{oldFolder.Name}' to '{targetNewName}'");
        }
    }

    public static event Action<bool>? InstantBuildModeChanged;
    public static event Action<int>? HeightFilterMaxVisibleLevelChanged;
    public static event Action<HeightFilterTransportVisibility>? HeightFilterTransportVisibilityChanged;
    public static event Action<HeightFilterPillarVisibility>? HeightFilterPillarVisibilityChanged;
    public static event Action<bool>? ThroughputOverlayEnabledChanged;
    public static event Action<bool>? PollutionOverlayEnabledChanged;
    public static event Action<int>? PollutionDaysToAverageChanged;
    public static event Action<bool>? PreColorPipesEnabledChanged;

    private static void SetThroughputHeatmapMode(ThroughputHeatmapMode mode)
    {
        ThroughputHeatmapMode = mode;
    }

    private static void SetThroughputColorblindMode(bool enabled)
    {
        ThroughputColorblindMode = enabled;
    }

    private static void SetThroughputShowAsPercent(bool enabled)
    {
        ThroughputShowAsPercent = enabled;
    }

    public static void SetPollutionOverlayEnabled(bool enabled)
    {
        if (PollutionOverlayEnabled == enabled)
            return;
        PollutionOverlayEnabled = enabled;
        try { PollutionOverlayEnabledChanged?.Invoke(enabled); }
        catch (Exception ex) { s_log.Warning($"Error raising PollutionOverlayEnabledChanged: {ex.Message}"); }
    }

    public static void SetPollutionGlowEnabled(bool enabled)
    {
        PollutionGlowEnabled = enabled;
    }

    public static bool TrySetPollutionGlowColor(string? value, out string error)
    {
        if (!TryParsePollutionGlowColor(value, out ColorRgba parsed))
        {
            error = $"Invalid pollution glow color '{value}'. Use white, brown, purple, or #RRGGBB.";
            return false;
        }

        PollutionGlowColor = parsed;
        SavePlayerValue("pollution_glow_color", FormatPollutionGlowColor());
        error = string.Empty;
        return true;
    }

    public static string FormatPollutionGlowColor()
    {
        return "#" + PollutionGlowColor.ToHexRgb();
    }

    private static ColorRgba ReadPollutionGlowColor(string value)
    {
        if (TryParsePollutionGlowColor(value, out ColorRgba parsed))
            return parsed;

        s_log.Warning(
            $"Invalid pollution glow color '{value}'. "
            + "Use white, brown, purple, or #RRGGBB. Using white.");
        return ColorRgba.White;
    }

    private static bool TryParsePollutionGlowColor(string? value, out ColorRgba color)
    {
        string normalized = (value ?? string.Empty).Trim();
        switch (normalized.ToLowerInvariant())
        {
            case "white":
                color = ColorRgba.White;
                return true;
            case "brown":
                color = ColorRgba.Brown;
                return true;
            case "purple":
                color = ColorRgba.Purple;
                return true;
            default:
                return ColorRgba.TryParseHex(normalized, out color);
        }
    }

    public static void SetPollutionDaysToAverage(int days)
    {
        days = Math.Max(0, Math.Min(360, days));
        if (PollutionDaysToAverage == days)
            return;
        PollutionDaysToAverage = days;
        try { PollutionDaysToAverageChanged?.Invoke(days); }
        catch (Exception ex) { s_log.Warning($"Error raising PollutionDaysToAverageChanged: {ex.Message}"); }
    }

    public static void SetPollutionShowAir(bool enabled) { PollutionShowAir = enabled; }
    public static void SetPollutionShowGround(bool enabled) { PollutionShowGround = enabled; }
    public static void SetPollutionShowSolidWaste(bool enabled) { PollutionShowSolidWaste = enabled; }
    public static void SetPollutionShowVehicle(bool enabled) { PollutionShowVehicle = enabled; }
    public static void SetPollutionShowShip(bool enabled) { PollutionShowShip = enabled; }

    public static void SetRadiationOverlayEnabled(bool enabled) { RadiationOverlayEnabled = enabled; }
    public static void SetRadiationGlowEnabled(bool enabled) { RadiationGlowEnabled = enabled; }
    public static void SetRadiationDaysToAverage(int days) { RadiationDaysToAverage = Math.Max(0, Math.Min(360, days)); }

    public static void SetLayoutBoxModeEnabled(bool enabled)
    {
        LayoutBoxModeEnabled = enabled;
    }

    private static void SetMarkdownTableLanguage(MarkdownTableLanguage language)
    {
        MarkdownTableLanguage = language;
    }

    private static void SetMarkdownNumberFormat(MarkdownNumberFormat numberFormat)
    {
        MarkdownNumberFormat = numberFormat;
    }

    private static void SetMoveBuildings(bool enabled)
    {
        MoveBuildingsEnabled = enabled;
        CompletedBuildingCut.RefreshAvailability();
    }

    private static void SetInstantBuildMode(bool enabled)
    {
        if (InstantBuildModeEnabled == enabled)
            return;

        InstantBuildModeEnabled = enabled;
        try { InstantBuildModeChanged?.Invoke(enabled); }
        catch (Exception ex) { s_log.Warning($"Instant build mode change handler failed: {ex.Message}"); }
    }

    private static void SetLegacyBeltConfigurations(bool enabled)
    {
        LegacyBeltConfigurationsEnabled = enabled;
    }

    private static void SetPreColorPipesEnabled(bool enabled)
    {
        if (PreColorPipesEnabled == enabled)
            return;

        PreColorPipesEnabled = enabled;
        try { PreColorPipesEnabledChanged?.Invoke(enabled); }
        catch (Exception ex) { s_log.Warning($"Pre-color pipes change handler failed: {ex.Message}"); }
    }

    public static void SetThroughputOverlayEnabled(bool enabled)
    {
        if (ThroughputOverlayEnabled == enabled)
            return;

        ThroughputOverlayEnabled = enabled;
        try { ThroughputOverlayEnabledChanged?.Invoke(enabled); }
        catch (Exception ex) { s_log.Warning($"Throughput overlay visibility change handler failed: {ex.Message}"); }
    }

    private static void SetThroughputDaysToAverage(int days)
    {
        ThroughputDaysToAverage = Math.Max(1, Math.Min(360, days));
        ThroughputManager.Instance?.RecalculateDefaultAverages();
    }

    public static void SetThroughputGlowEnabled(bool enabled)
    {
        ThroughputGlowEnabled = enabled;
    }

    public static void SetHeightFilterMaxVisibleLevel(int level)
    {
        if (HeightFilterMaxVisibleLevel == level)
            return;

        HeightFilterMaxVisibleLevel = level;
        try { HeightFilterMaxVisibleLevelChanged?.Invoke(level); }
        catch (Exception ex) { s_log.Warning($"Height filter max visible level change handler failed: {ex.Message}"); }
    }

    public static void SetHeightFilterTransportVisibility(HeightFilterTransportVisibility mode)
    {
        if (HeightFilterTransportVisibility == mode)
            return;

        HeightFilterTransportVisibility = mode;
        SavePlayerValue("height_filter_transport_visibility", (int)mode);
        try { HeightFilterTransportVisibilityChanged?.Invoke(mode); }
        catch (Exception ex) { s_log.Warning($"Height filter transport visibility change handler failed: {ex.Message}"); }
    }

    public static void SetHeightFilterPillarVisibility(HeightFilterPillarVisibility mode)
    {
        if (HeightFilterPillarVisibility == mode)
            return;

        HeightFilterPillarVisibility = mode;
        SavePlayerValue("height_filter_pillar_visibility", (int)mode);
        try { HeightFilterPillarVisibilityChanged?.Invoke(mode); }
        catch (Exception ex) { s_log.Warning($"Height filter pillar visibility change handler failed: {ex.Message}"); }
    }
}
