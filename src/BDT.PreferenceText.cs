// CoI Designer Toolkit
// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
//
// Unofficial mod for Captain of Industry. Captain of Industry, MaFi Games, and
// related trademarks, code, and assets belong to MaFi Games. This repository is
// intended to contain only original mod code/configuration; if MaFi Games material
// is included by mistake, I intend to correct it promptly upon discovery or notice.
using Mafi.Localization;

namespace CoIDesignerToolkit;

internal static partial class BdtLocalization
{
    public static readonly LocStr Player =
        Loc.Str("DesignerToolkit.PreferencePlayer", "Player preferences", "Designer Toolkit settings panel.");
    public static readonly LocStr World =
        Loc.Str("DesignerToolkit.PreferenceWorld", "World settings", "Designer Toolkit settings panel.");
    public static readonly LocStr Defaults =
        Loc.Str("DesignerToolkit.PreferenceDefaults", "New world defaults", "Designer Toolkit settings panel.");
    public static readonly LocStr SaveDefaults =
        Loc.Str("DesignerToolkit.PreferenceSaveDefaults", "Save as new world defaults", "Designer Toolkit settings panel.");
    public static readonly LocStr SavedDefaults =
        Loc.Str("DesignerToolkit.PreferenceSavedDefaults", "New world defaults saved.", "Designer Toolkit settings panel.");
    public static readonly LocStr ConfirmReset =
        Loc.Str("DesignerToolkit.PreferenceConfirmReset", "Confirm reset", "Designer Toolkit settings panel.");
    public static readonly LocStr Cancel =
        Loc.Str("DesignerToolkit.PreferenceCancel", "Cancel", "Designer Toolkit settings panel.");
    public static readonly LocStr ResetValue =
        Loc.Str("DesignerToolkit.PreferenceResetValue", "Reset to default", "Designer Toolkit settings panel.");
    public static readonly LocStr On =
        Loc.Str("DesignerToolkit.PreferenceOn", "On", "Designer Toolkit settings panel.");
    public static readonly LocStr Off =
        Loc.Str("DesignerToolkit.PreferenceOff", "Off", "Designer Toolkit settings panel.");
    public static readonly LocStr Blank =
        Loc.Str("DesignerToolkit.PreferenceBlank", "Disabled", "Designer Toolkit settings panel.");
    public static readonly LocStr SettingsStartupHeading =
        Loc.Str("DesignerToolkit.PreferenceSettingsStartupHeading", "World creation", "Designer Toolkit settings panel.");
    public static readonly LocStr SettingsStartPaused =
        Loc.Str("DesignerToolkit.PreferenceSettingsStartPaused", "Start paused", "Designer Toolkit settings panel.");
    public static readonly LocStr SettingsStartPausedDescription =
        Loc.Str("DesignerToolkit.PreferenceSettingsStartPausedDescription", "Pause at the start of a new game.", "Designer Toolkit settings panel.");
    public static readonly LocStr SettingsInitialSaveName =
        Loc.Str("DesignerToolkit.PreferenceSettingsInitialSaveName", "Initial save name", "Designer Toolkit settings panel.");
    public static readonly LocStr SettingsInitialSaveNameDescription =
        Loc.Str("DesignerToolkit.PreferenceSettingsInitialSaveNameDescription", "Save on the first unpause. Leave blank to disable.", "Designer Toolkit settings panel.");
    public static readonly LocStr SettingsThroughputHeatmapDescription =
        Loc.Str("DesignerToolkit.PreferenceSettingsThroughputHeatmapDescription", "Choose how to color throughput values.", "Designer Toolkit settings panel.");
    public static readonly LocStr SettingsPollutionGlowColor =
        Loc.Str("DesignerToolkit.PreferenceSettingsPollutionGlowColor", "Pollution glow color", "Designer Toolkit settings panel.");
    public static readonly LocStr SettingsPollutionGlowColorDescription =
        Loc.Str("DesignerToolkit.PreferenceSettingsPollutionGlowColorDescription", "Enter white, brown, purple or #RRGGBB.", "Designer Toolkit settings panel.");
    public static readonly LocStr Invalid =
        Loc.Str("DesignerToolkit.PreferenceInvalid", "Enter a valid value.", "Designer Toolkit settings panel.");
}
