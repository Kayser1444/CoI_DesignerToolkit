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
using UnityEngine;
using Mafi.Unity.Ui.Library;
using Mafi.Unity.UiToolkit;
using Mafi.Unity.InputControl;

using CoI.AutoHelpers.Preferences;
using L = CoIDesignerToolkit.BdtLocalization;

namespace CoIDesignerToolkit;

internal static partial class DesignerToolkitSettings
{


    private enum Scope { Player, World, Startup }

    private sealed class Setting
    {
        public readonly Scope Scope;
        public readonly string Key, StateKey;
        public readonly object Factory;
        public readonly LocStr Heading, Label, Description;
        public readonly Func<object> Current;
        public readonly Action<object> Load, Change;
        public readonly int Min, Max;
        public object Preferred;

        public Setting(Scope scope, string key, string stateKey, object factory, LocStr heading, LocStr label,
            LocStr description, Func<object> current, Action<object> load, Action<object>? change = null,
            int min = 0, int max = 0)
        {
            Scope = scope;
            Key = key;
            StateKey = stateKey;
            Preferred = Factory = factory;
            Heading = heading;
            Label = label;
            Description = description;
            Current = current;
            Load = load;
            Change = change ?? load;
            Min = min;
            Max = max;
        }

        public bool Valid(object value)
        {
            if (value is int n) return n >= Min && n <= Max;
            if (Key == "recycle_bin_folder_name") return value is string name && name.Length <= 60 && !string.IsNullOrWhiteSpace(name);
            if (Key == "pollution_glow_color") return TryParsePollutionGlowColor((string)value, out _);
            return Key != "saveGameOnFirstDayAs" || ((string)value).Length <= 100 && ((string)value).IndexOfAny(Path.GetInvalidFileNameChars()) < 0;
        }
    }

    private const int DefaultShiftStep = 4, DefaultCtrlStep = 16;
    internal static int NudgeShiftStep { get; private set; } = DefaultShiftStep;
    internal static int NudgeCtrlStep { get; private set; } = DefaultCtrlStep;
    internal enum RulerNumberMode { Off, Center, Inclusive }
    internal static RulerNumberMode RulerNumbers { get; private set; }
    internal static bool MaterialIndicator { get; private set; } = true;
    private static bool StartPaused = true;
    private static string InitialSaveName = "Initial";
    private static PreferenceStore s_preferences = null!;
    private static Setting[] s_settings = Array.Empty<Setting>();
    internal static string LastFolder { get; private set; } = "";

    // Load assigns fields without running gameplay callbacks. Change is used by live controls and resets.
    private static Setting[] DefineSettings() => new Setting[]
    {
        new(Scope.Player, "markdown_table_language", "markdownTableLanguage", 0,
            L.SettingsMarkdownCopyHeading, L.SettingsMarkdownTableLanguage, L.SettingsMarkdownTableLanguageDescription,
            () => (int)MarkdownTableLanguage, v => MarkdownTableLanguage = (MarkdownTableLanguage)(int)v, v => SetMarkdownTableLanguage((MarkdownTableLanguage)(int)v), min: 0, max: 3),
        new(Scope.Player, "markdown_number_format", "markdownNumberFormat", 0,
            L.SettingsMarkdownCopyHeading, L.SettingsMarkdownNumberFormat, L.SettingsMarkdownNumberFormatDescription,
            () => (int)MarkdownNumberFormat, v => MarkdownNumberFormat = (MarkdownNumberFormat)(int)v, v => SetMarkdownNumberFormat((MarkdownNumberFormat)(int)v), min: 0, max: 2),
        new(Scope.World, "snap_to_present", "snapToPresent", false,
            L.SettingsBuildBehaviorsHeading, L.SnapToPresent, L.SnapToPresentTip,
            () => SnapToPresent, v => SnapToPresent = (bool)v, v => SnapToPresent = (bool)v),
        new(Scope.World, "instant_build_mode", "instantBuildMode", false,
            L.SettingsBuildBehaviorsHeading, L.SettingsInstantBuildMode, L.SettingsInstantBuildModeDescription,
            () => InstantBuildModeEnabled, v => InstantBuildModeEnabled = (bool)v, v => SetInstantBuildMode((bool)v)),
        new(Scope.Player, "nudge_shift_step", "nudgeShiftStep", DefaultShiftStep,
            L.SettingsBuildBehaviorsHeading, L.NudgeShiftStep, L.NudgeStepTip,
            () => NudgeShiftStep, v => NudgeShiftStep = (int)v, min: 1, max: 64),
        new(Scope.Player, "nudge_ctrl_step", "nudgeCtrlStep", DefaultCtrlStep,
            L.SettingsBuildBehaviorsHeading, L.NudgeCtrlStep, L.NudgeStepTip,
            () => NudgeCtrlStep, v => NudgeCtrlStep = (int)v, min: 1, max: 64),
        new(Scope.Player, "normalize_symmetric", "normalizeSymmetric", true,
            L.SettingsBuildBehaviorsHeading, L.NormalizeSymmetric, L.NormalizeSymmetricDescription,
            () => NormalizeSymmetricEnabled, v => NormalizeSymmetricEnabled = (bool)v),
        new(Scope.Player, "ruler_numbers", "rulerNumbers", 0,
            L.SettingsBuildBehaviorsHeading, L.RulerNumbers, L.RulerNumbersDescription,
            () => (int)RulerNumbers, v => RulerNumbers = (RulerNumberMode)(int)v, min: 0, max: 2),
        new(Scope.Player, "material_indicator", "materialIndicator", true,
            L.SettingsBuildBehaviorsHeading, L.MaterialIndicator, L.MaterialIndicatorDescription,
            () => MaterialIndicator, v => MaterialIndicator = (bool)v),
        new(Scope.Player, "quick_replace", "quickReplace", true,
            L.SettingsBuildBehaviorsHeading, L.QuickReplace, L.QuickReplaceDescription,
            () => QuickReplaceEnabled, v => QuickReplaceEnabled = (bool)v),
        new(Scope.Player, "move_buildings", "moveBuildings", false,
            L.SettingsBuildBehaviorsHeading, L.SettingsMoveBuildings, L.SettingsMoveBuildingsDescription,
            () => MoveBuildingsEnabled, v => MoveBuildingsEnabled = (bool)v, v => SetMoveBuildings((bool)v)),
        new(Scope.Player, "infinite_zoom", "infiniteZoom", true,
            L.SettingsBuildBehaviorsHeading, L.SettingsInfiniteZoom, L.SettingsInfiniteZoomDescription,
            () => InfiniteZoomEnabled, v => InfiniteZoomEnabled = (bool)v),
        new(Scope.Player, "match_transport_tier", "matchTransportTier", true,
            L.SettingsBuildBehaviorsHeading, L.SettingsMatchTransportTier, L.SettingsMatchTransportTierDescription,
            () => MatchTransportTierEnabled, v => MatchTransportTierEnabled = (bool)v),
        new(Scope.Player, "extra_direction_markers", "extraDirectionMarkers", (int)DirectionMarkerMode.Ghosts,
            L.SettingsBuildBehaviorsHeading, L.SettingsExtraDirectionMarkers, L.SettingsExtraDirectionMarkersDescription,
            () => (int)ExtraDirectionMarkers, v => ExtraDirectionMarkers = (DirectionMarkerMode)(int)v,
            v => { ExtraDirectionMarkers = (DirectionMarkerMode)(int)v; PipeDirections.Refresh(); },
            min: (int)DirectionMarkerMode.None, max: (int)DirectionMarkerMode.All),
        new(Scope.Player, "pre_color_pipes", "preColorPipesEnabled", true,
            L.SettingsBuildBehaviorsHeading, L.SettingsPreColorPipes, L.SettingsPreColorPipesDescription,
            () => PreColorPipesEnabled, v => PreColorPipesEnabled = (bool)v, v => SetPreColorPipesEnabled((bool)v)),
        new(Scope.World, "legacy_belt_configurations", "legacyBeltConfigurations", true,
            L.SettingsBuildBehaviorsHeading, L.SettingsLegacyBeltConfigurations, L.SettingsLegacyBeltConfigurationsDescription,
            () => LegacyBeltConfigurationsEnabled, v => LegacyBeltConfigurationsEnabled = (bool)v, v => SetLegacyBeltConfigurations((bool)v)),
        new(Scope.World, "height_filter_max_visible_level", "heightFilterMaxVisibleLevel", 6,
            L.SettingsHeightFilterHeading, L.SettingsHeightFilterMaxVisible, L.SettingsHeightFilterMaxVisibleDescription,
            () => HeightFilterMaxVisibleLevel, v => HeightFilterMaxVisibleLevel = (int)v, v => SetHeightFilterMaxVisibleLevel((int)v), min: 0, max: 6),
        new(Scope.Player, "height_filter_transport_visibility", "heightFilterTransportVisibility", 1,
            L.SettingsHeightFilterHeading, L.SettingsHeightFilterTransportVisibility, L.SettingsHeightFilterTransportVisibilityDescription,
            () => (int)HeightFilterTransportVisibility, v => HeightFilterTransportVisibility = (HeightFilterTransportVisibility)(int)v, v => SetHeightFilterTransportVisibility((HeightFilterTransportVisibility)(int)v), min: 0, max: 2),
        new(Scope.Player, "height_filter_pillar_visibility", "heightFilterPillarVisibility", 0,
            L.SettingsHeightFilterHeading, L.SettingsHeightFilterPillarVisibility, L.SettingsHeightFilterPillarVisibilityDescription,
            () => (int)HeightFilterPillarVisibility, v => HeightFilterPillarVisibility = (HeightFilterPillarVisibility)(int)v, v => SetHeightFilterPillarVisibility((HeightFilterPillarVisibility)(int)v), min: 0, max: 3),
        new(Scope.World, "throughput_overlay_enabled", "throughputOverlayEnabled", false,
            L.SettingsThroughputHeading, L.SettingsThroughputToggle, L.SettingsThroughputToggleDescription,
            () => ThroughputOverlayEnabled, v => ThroughputOverlayEnabled = (bool)v, v => SetThroughputOverlayEnabled((bool)v)),
        new(Scope.World, "throughput_glow_enabled", "throughputGlowEnabled", false,
            L.SettingsThroughputHeading, L.SettingsThroughputGlow, L.SettingsThroughputGlowDescription,
            () => ThroughputGlowEnabled, v => ThroughputGlowEnabled = (bool)v, v => SetThroughputGlowEnabled((bool)v)),
        new(Scope.World, "throughput_days_to_average", "throughputDaysToAverage", 30,
            L.SettingsThroughputHeading, L.SettingsThroughputDaysToAverage, L.SettingsThroughputDaysToAverageDescription,
            () => ThroughputDaysToAverage, v => ThroughputDaysToAverage = (int)v, v => SetThroughputDaysToAverage((int)v), min: 1, max: 360),
        new(Scope.Player, "throughput_heatmap_mode", "throughputHeatmapMode", 2,
            L.SettingsThroughputHeading, L.SettingsThroughputHeatmap, L.SettingsThroughputHeatmapDescription,
            () => (int)ThroughputHeatmapMode, v => ThroughputHeatmapMode = (ThroughputHeatmapMode)(int)v, v => SetThroughputHeatmapMode((ThroughputHeatmapMode)(int)v), min: 0, max: 2),
        new(Scope.Player, "throughput_colorblind_mode", "throughputColorblindMode", false,
            L.SettingsThroughputHeading, L.SettingsThroughputColorblind, L.SettingsThroughputColorblindDescription,
            () => ThroughputColorblindMode, v => ThroughputColorblindMode = (bool)v, v => SetThroughputColorblindMode((bool)v)),
        new(Scope.Player, "throughput_show_as_percent", "throughputShowAsPercent", false,
            L.SettingsThroughputHeading, L.SettingsThroughputShowAsPercent, L.SettingsThroughputShowAsPercentDescription,
            () => ThroughputShowAsPercent, v => ThroughputShowAsPercent = (bool)v, v => SetThroughputShowAsPercent((bool)v)),
        new(Scope.World, "pollution_overlay_enabled", "pollutionOverlayEnabled", false,
            L.SettingsPollutionHeading, L.SettingsPollutionToggle, L.SettingsPollutionToggleDescription,
            () => PollutionOverlayEnabled, v => PollutionOverlayEnabled = (bool)v, v => SetPollutionOverlayEnabled((bool)v)),
        new(Scope.World, "pollution_glow_enabled", "pollutionGlowEnabled", false,
            L.SettingsPollutionHeading, L.SettingsPollutionGlow, L.SettingsPollutionGlowDescription,
            () => PollutionGlowEnabled, v => PollutionGlowEnabled = (bool)v, v => SetPollutionGlowEnabled((bool)v)),
        new(Scope.Player, "pollution_glow_color", "pollutionGlowColor", "#FFFFFF",
            L.SettingsPollutionHeading, L.SettingsPollutionGlowColor, L.SettingsPollutionGlowColorDescription,
            () => FormatPollutionGlowColor(), v => PollutionGlowColor = ReadPollutionGlowColor((string)v)),
        new(Scope.World, "pollution_days_to_average", "pollutionDaysToAverage", 360,
            L.SettingsPollutionHeading, L.SettingsPollutionDaysToAverage, L.SettingsPollutionDaysToAverageDescription,
            () => PollutionDaysToAverage, v => PollutionDaysToAverage = (int)v, v => SetPollutionDaysToAverage((int)v), min: 0, max: 360),
        new(Scope.World, "pollution_show_air", "pollutionShowAir", true,
            L.SettingsPollutionHeading, L.SettingsPollutionShowAir, L.SettingsPollutionShowAirDescription,
            () => PollutionShowAir, v => PollutionShowAir = (bool)v, v => SetPollutionShowAir((bool)v)),
        new(Scope.World, "pollution_show_ground", "pollutionShowGround", true,
            L.SettingsPollutionHeading, L.SettingsPollutionShowGround, L.SettingsPollutionShowGroundDescription,
            () => PollutionShowGround, v => PollutionShowGround = (bool)v, v => SetPollutionShowGround((bool)v)),
        new(Scope.World, "pollution_show_solid_waste", "pollutionShowSolidWaste", true,
            L.SettingsPollutionHeading, L.SettingsPollutionShowSolidWaste, L.SettingsPollutionShowSolidWasteDescription,
            () => PollutionShowSolidWaste, v => PollutionShowSolidWaste = (bool)v, v => SetPollutionShowSolidWaste((bool)v)),
        new(Scope.World, "pollution_show_vehicle", "pollutionShowVehicle", true,
            L.SettingsPollutionHeading, L.SettingsPollutionShowVehicle, L.SettingsPollutionShowVehicleDescription,
            () => PollutionShowVehicle, v => PollutionShowVehicle = (bool)v, v => SetPollutionShowVehicle((bool)v)),
        new(Scope.World, "pollution_show_ship", "pollutionShowShip", true,
            L.SettingsPollutionHeading, L.SettingsPollutionShowShip, L.SettingsPollutionShowShipDescription,
            () => PollutionShowShip, v => PollutionShowShip = (bool)v, v => SetPollutionShowShip((bool)v)),
        new(Scope.World, "radiation_overlay_enabled", "radiationOverlayEnabled", false,
            L.SettingsRadiationHeading, L.SettingsRadiationToggle, L.SettingsRadiationToggleDescription,
            () => RadiationOverlayEnabled, v => RadiationOverlayEnabled = (bool)v, v => SetRadiationOverlayEnabled((bool)v)),
        new(Scope.World, "radiation_glow_enabled", "radiationGlowEnabled", false,
            L.SettingsRadiationHeading, L.SettingsRadiationGlow, L.SettingsRadiationGlowDescription,
            () => RadiationGlowEnabled, v => RadiationGlowEnabled = (bool)v, v => SetRadiationGlowEnabled((bool)v)),
        new(Scope.World, "radiation_days_to_average", "radiationDaysToAverage", 30,
            L.SettingsRadiationHeading, L.SettingsRadiationDaysToAverage, L.SettingsRadiationDaysToAverageDescription,
            () => RadiationDaysToAverage, v => RadiationDaysToAverage = (int)v, v => SetRadiationDaysToAverage((int)v), min: 0, max: 360),
        new(Scope.World, "layout_box_mode_enabled", "layoutBoxModeEnabled", false,
            L.SettingsLayoutBoxModeHeading, L.SettingsLayoutBoxModeToggle, L.SettingsLayoutBoxModeDescription,
            () => LayoutBoxModeEnabled, v => LayoutBoxModeEnabled = (bool)v, v => SetLayoutBoxModeEnabled((bool)v)),
        new(Scope.Player, "use_recycle_bin", "useRecycleBin", true,
            L.SettingsRecycleBinHeading, L.SettingsUseRecycleBin, L.SettingsUseRecycleBinDescription,
            () => UseRecycleBin, v => UseRecycleBin = (bool)v, v => SetUseRecycleBin((bool)v)),
        new(Scope.Player, "recycle_bin_folder_name", "recycleBinFolderName", "Recycle Bin",
            L.SettingsRecycleBinHeading, L.SettingsRecycleBinFolderName, L.SettingsRecycleBinFolderNameDescription,
            () => RecycleBinFolderName, v => RecycleBinFolderName = (string)v, v => SetRecycleBinFolderName((string)v)),
        new(Scope.Player, "blueprint_spacing", "blueprintSpacing", 6,
            L.SettingsPlaceFolderHeading, L.SettingsBlueprintSpacingLabel, L.SettingsBlueprintSpacingDescription,
            () => BlueprintSpacing, v => BlueprintSpacing = (int)v, v => SetBlueprintSpacing((int)v), min: 0, max: 12),
        new(Scope.Startup, "startNewGamePaused", "startNewGamePaused", true,
            L.SettingsStartupHeading, L.SettingsStartPaused, L.SettingsStartPausedDescription,
            () => StartPaused, v => StartPaused = (bool)v),
        new(Scope.Startup, "saveGameOnFirstDayAs", "saveGameOnFirstDayAs", "Initial",
            L.SettingsStartupHeading, L.SettingsInitialSaveName, L.SettingsInitialSaveNameDescription,
            () => InitialSaveName, v => InitialSaveName = (string)v),
    };

    public static void Initialize(ModJsonConfig config, IModStateJsonStore store, string gameDataRoot,
        bool loaded, Dict<string, object>? oldConfig)
    {
        s_preferences = PreferenceUi.ForPlayer(config.ModId);
        SteamPreferences.Attach(s_preferences);
        s_settings = DefineSettings();
        var state = ParseSettings(store.LoadJson());
        if (!state.TryGetValue("schemaVersion", out var version) ||
            !Equals(PreferenceStore.Normalize(version, 1), SETTINGS_SCHEMA_VERSION))
            state = new Dict<string, object>();

        IsFirstUnpausePending = !loaded;
        if (state.TryGetValue("isFirstUnpausePending", out var pending) && pending is bool flag)
            IsFirstUnpausePending = flag;

        var legacy = new Dict<string, object>();
        string path = ModSettingsFile.GetPath(gameDataRoot, config.ModId, GLOBAL_SETTINGS_FILE);
        try
        {
            if (s_preferences.NeedsLegacyImport && File.Exists(path))
            {
                string json = File.ReadAllText(path);
                legacy = ParseSettings(json);
                s_preferences.BeginLegacyImport(json);
            }
        }
        catch (Exception ex) { s_log.Warning($"Cannot read legacy settings: {ex.Message}"); }

        bool hasPreviousSettings = loaded && !config.LoadedVersion.IsEmpty;
        foreach (var setting in s_settings)
        {
            legacy.TryGetValue(setting.Key, out object previous);
            if (!state.TryGetValue(setting.StateKey, out object saved) && oldConfig != null)
                oldConfig.TryGetValue(setting.Key, out saved);

            bool world = setting.Scope != Scope.Player;
            setting.Preferred = s_preferences.Import(setting.Key, world, setting.Factory, setting.Valid,
                previous, saved, hasPreviousSettings);
            object value = setting.Preferred;
            if (world)
            {
                object configured = config.Parameters.TryGetValue(setting.Key, out var param)
                    ? param.CurrentValue : setting.Factory;
                value = PreferenceStore.SeedWorld(configured, setting.Factory, value, loaded);
                if (!loaded && !Equals(value, configured) && !config.TrySetValue(setting.Key, value, out string error))
                    s_log.Warning($"Cannot initialize {setting.Key}: {error}");
                if (setting.Scope == Scope.World && PreferenceStore.Normalize(saved, setting.Factory) is object restored
                    && setting.Valid(restored))
                    value = restored;
            }
            setting.Load(setting.Valid(value) ? value : setting.Factory);
        }
        object? folder = null;
        oldConfig?.TryGetValue("last_blueprint_folder", out folder);
        LastFolder = (string)s_preferences.Import("last_blueprint_folder", false, "", _ => true,
            null, folder, hasPreviousSettings);
        s_preferences.FinishLegacyImport(path, message => s_log.Warning(message));
        s_preferences.Flush();
    }

    private static Dict<string, object> ParseSettings(string json)
    {
        if (!string.IsNullOrWhiteSpace(json))
        {
            try
            {
                if (new JsonParser().Parse(new StringReader(json)) is Dict<string, object> data)
                    return data;
            }
            catch (Exception ex) { s_log.Warning($"Cannot parse BDT settings: {ex.Message}"); }
        }
        return new Dict<string, object>();
    }

    internal static void RememberFolder(string path)
    {
        if (s_preferences == null || LastFolder == path) return;
        LastFolder = path;
        s_preferences.Set("last_blueprint_folder", false, path, "");
        s_preferences.Flush();
    }

    // Keyboard shortcuts and console commands can change preferences outside the settings window.
    private static void SavePlayerValue(string key, object value)
    {
        foreach (var item in s_settings)
        {
            if (item.Key != key || item.Scope != Scope.Player) continue;
            s_preferences.Set(key, false, value, item.Factory);
            s_preferences.Flush();
            break;
        }
    }

    public static void SaveToJsonStore(IModStateJsonStore store)
    {
        var writer = new JsonWriter(512);
        writer.BeginObject();
        writer.Field("schemaVersion", SETTINGS_SCHEMA_VERSION);
        foreach (var item in s_settings)
        {
            if (item.Scope != Scope.World) continue;
            object value = item.Current();
            if (value is bool toggle) writer.Field(item.StateKey, toggle);
            else writer.Field(item.StateKey, (int)value);
        }
        writer.Field("isFirstUnpausePending", IsFirstUnpausePending);
        writer.EndObject();
        var result = store.SaveJson(writer.GetJsonAndClear());
        if (!result.Succeeded) s_log.Warning($"Could not save world settings: {result.ErrorMessage}");
    }
}
