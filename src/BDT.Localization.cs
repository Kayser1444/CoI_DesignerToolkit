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

internal static class BdtLocalization
{
    internal static readonly LocStr EnergyTitle =
        Loc.Str("DesignerToolkit.EnergyTitle", "Energy sources", "Electricity production statistics.");
    internal static readonly LocStr EnergySources =
        Loc.Str("DesignerToolkit.EnergySources", "Sources", "Electricity production statistics.");
    internal static readonly LocStr EnergySource =
        Loc.Str("DesignerToolkit.EnergySource", "Energy source", "Electricity production statistics.");
    internal static readonly LocStr EnergyType =
        Loc.Str("DesignerToolkit.EnergyType", "Turbine type", "Electricity production statistics.");
    internal static readonly LocStr EnergyCurrent =
        Loc.Str("DesignerToolkit.EnergyCurrent", "Current", "Electricity production statistics.");
    internal static readonly LocStr EnergyWeek =
        Loc.Str("DesignerToolkit.EnergyWeek", "7 days", "Electricity production statistics.");
    internal static readonly LocStr EnergyMonth =
        Loc.Str("DesignerToolkit.EnergyMonth", "30 days", "Electricity production statistics.");
    internal static readonly LocStr EnergyBack =
        Loc.Str("DesignerToolkit.EnergyBack", "Back", "Electricity production statistics.");
    internal static readonly LocStr EnergyUnknown =
        Loc.Str("DesignerToolkit.EnergyUnknown", "Unknown", "Electricity production statistics.");
    internal static readonly LocStr EnergyOther =
        Loc.Str("DesignerToolkit.EnergyOther", "Other", "Electricity production statistics.");
    internal static readonly LocStr EnergyNuclear =
        Loc.Str("DesignerToolkit.EnergyNuclear", "Nuclear", "Electricity production statistics.");
    internal static readonly LocStr EnergyCombustion =
        Loc.Str("DesignerToolkit.EnergyCombustion", "Combustion", "Electricity production statistics.");
    internal static readonly LocStr EnergyRecovery =
        Loc.Str("DesignerToolkit.EnergyRecovery", "Energy recovery", "Electricity production statistics.");
    internal static readonly LocStr EnergySolar =
        Loc.Str("DesignerToolkit.EnergySolar", "Solar", "Electricity production statistics.");
    internal static readonly LocStr EnergyRemaining =
        Loc.Str("DesignerToolkit.EnergyRemaining", "Remaining sources", "Electricity production statistics.");
    internal static readonly LocStr EnergyEmpty =
        Loc.Str("DesignerToolkit.EnergyEmpty", "No electricity generated in this period.", "Electricity production statistics.");
    internal static readonly LocStr EnergyWaiting =
        Loc.Str("DesignerToolkit.EnergyWaiting", "Waiting for the first simulation tick.", "Electricity production statistics.");
    internal static readonly LocStr EnergyUnavailable =
        Loc.Str("DesignerToolkit.EnergyUnavailable", "Energy tracking is unavailable.", "Electricity production statistics.");
    internal static readonly LocStr EnergyExplanation =
        Loc.Str("DesignerToolkit.EnergyExplanation", "Steam or shaft energy already stored at load has no recorded origin. This share can fall as new energy arrives.", "Electricity production statistics.");
    internal static readonly LocStr EnergySelection =
        Loc.Str("DesignerToolkit.EnergySelection", "of selection", "Electricity production statistics.");
    internal static readonly LocStr EnergyIsland =
        Loc.Str("DesignerToolkit.EnergyIsland", "of island production", "Electricity production statistics.");
    internal static readonly LocStr2 EnergyRestored =
        Loc.Str2("DesignerToolkit.EnergyRestored", "{0} of {1} days live · remainder from save", "Electricity statistics after loading a snapshot.");
    internal static readonly LocStr2 EnergyCoverage =
        Loc.Str2("DesignerToolkit.EnergyCoverage", "{0} of {1} days recorded", "Electricity production statistics. {0} elapsed days and {1} requested days.");

    public static readonly LocStr2 NudgeModeTip =
        Loc.Str2("DesignerToolkit.NudgeModeTip", "Nudge mode. Click to hold the preview. Use the nudge keys to move one tile, or hold Shift (×{0}) or Ctrl (×{1}). Click to place. Right-click or Esc to exit.", "Placement toolbar. {0} and {1} are the player's Shift and Ctrl step sizes in tiles.");

    public static readonly LocStr NudgeShiftStep =
        Loc.Str("DesignerToolkit.NudgeShiftStep", "Shift nudge distance (tiles)", "Player setting for Shift plus a nudge direction.");

    public static readonly LocStr NudgeCtrlStep =
        Loc.Str("DesignerToolkit.NudgeCtrlStep", "Ctrl nudge distance (tiles)", "Player setting for Ctrl plus a nudge direction.");

    public static readonly LocStr NudgeStepTip =
        Loc.Str("DesignerToolkit.NudgeStepTip", "How far the fixed preview moves with each press or repeat. Ctrl takes priority when both keys are held.", "Help for the two nudge distances.");

    public static readonly LocStr CheckingPlacement =
        Loc.Str("DesignerToolkit.CheckingPlacement", "Checking placement…", "Confirmation attempted before the preview was checked.");

    public static readonly LocStr PlacementSkipped =
        Loc.Str("DesignerToolkit.PlacementSkipped", "Skipped even with Shift. Click to inspect each item.", "Red placement count.");

    public static readonly LocStr PlacementConfirm =
        Loc.Str("DesignerToolkit.PlacementConfirm", "Requires Shift to confirm. Click to inspect each item.", "Yellow placement count.");

    public static readonly LocStr PlacementMatches =
        Loc.Str("DesignerToolkit.PlacementMatches", "Matches or connects to existing structures. Click to inspect each item.", "Green placement count.");

    public static readonly LocStr PlacementAligned =
        Loc.Str("DesignerToolkit.PlacementAligned", "Aligned with an existing structure", "Green placement detail.");

    public static readonly LocStr1 PlacementOverride =
        Loc.Str1("DesignerToolkit.PlacementOverride", "{0} Hold Shift to override.", "Overridable placement error. {0} is the game message.");

    public static readonly LocStr1 PlacementConnection =
        Loc.Str1("DesignerToolkit.PlacementConnection", "Connects to {0}", "Successful connection. {0} is the existing building or transport.");

    public static readonly LocStr SnapToPresent =
        Loc.Str("DesignerToolkit.SnapToPresent", "Snap-to-present", "Placement setting and toolbar action.");

    public static readonly LocStr SnapToPresentTip =
        Loc.Str("DesignerToolkit.SnapToPresentTip", "Align blueprints and clipboard previews with nearby buildings, ghosts and transport connections.", "Placement setting description and toolbar tooltip.");

    public static readonly LocStr SnapSuspended =
        Loc.Str("DesignerToolkit.SnapSuspended", "Snap-to-present is paused while the preview is fixed. Toggle it for the next free preview.", "Toolbar tooltip during provisional placement.");

    public static readonly LocStr SnapDragging =
        Loc.Str("DesignerToolkit.SnapDragging", "Snap-to-present is paused while dragging. Only the first copy snaps.", "Toolbar tooltip during drag placement.");

    public static readonly LocStr Kb_Bdt_NudgeMode__label =
        Loc.Str("DesignerToolkit.Kb_Bdt_NudgeMode__label", "Nudge mode", "Keybinding label for nudge mode.");

    public static readonly LocStr Kb_Bdt_NudgeMode__tooltip =
        Loc.Str("DesignerToolkit.Kb_Bdt_NudgeMode__tooltip", "Toggle provisional placement and tile adjustments", "Keybinding help for nudge mode.");

    public static readonly LocStr Kb_Bdt_NudgeUp__label =
        Loc.Str("DesignerToolkit.Kb_Bdt_NudgeUp__label", "Nudge up", "Keybinding label for nudge up.");

    public static readonly LocStr Kb_Bdt_NudgeUp__tooltip =
        Loc.Str("DesignerToolkit.Kb_Bdt_NudgeUp__tooltip", "Move a fixed preview one tile up relative to the camera", "Keybinding help for nudge up.");

    public static readonly LocStr Kb_Bdt_NudgeRight__label =
        Loc.Str("DesignerToolkit.Kb_Bdt_NudgeRight__label", "Nudge right", "Keybinding label for nudge right.");

    public static readonly LocStr Kb_Bdt_NudgeRight__tooltip =
        Loc.Str("DesignerToolkit.Kb_Bdt_NudgeRight__tooltip", "Move a fixed preview one tile right relative to the camera", "Keybinding help for nudge right.");

    public static readonly LocStr Kb_Bdt_NudgeDown__label =
        Loc.Str("DesignerToolkit.Kb_Bdt_NudgeDown__label", "Nudge down", "Keybinding label for nudge down.");

    public static readonly LocStr Kb_Bdt_NudgeDown__tooltip =
        Loc.Str("DesignerToolkit.Kb_Bdt_NudgeDown__tooltip", "Move a fixed preview one tile down relative to the camera", "Keybinding help for nudge down.");

    public static readonly LocStr Kb_Bdt_NudgeLeft__label =
        Loc.Str("DesignerToolkit.Kb_Bdt_NudgeLeft__label", "Nudge left", "Keybinding label for nudge left.");

    public static readonly LocStr Kb_Bdt_NudgeLeft__tooltip =
        Loc.Str("DesignerToolkit.Kb_Bdt_NudgeLeft__tooltip", "Move a fixed preview one tile left relative to the camera", "Keybinding help for nudge left.");

    public static readonly LocStr Kb_Bdt_SnapToPresent__label =
        Loc.Str("DesignerToolkit.Kb_Bdt_SnapToPresent__label", "Snap-to-present", "Keybinding label for snap-to-present.");

    public static readonly LocStr Kb_Bdt_SnapToPresent__tooltip =
        Loc.Str("DesignerToolkit.Kb_Bdt_SnapToPresent__tooltip", "Align a blueprint or clipboard preview with nearby structures", "Keybinding help for snap-to-present.");

    public static LocStr ModName =
        Loc.Str("DesignerToolkit.ModName", "Blueprint Designer's Toolkit", "Blueprint Designer's Toolkit mod name.");

    public static readonly LocStr ResearchSuppress =
        Loc.Str("DesignerToolkit.ResearchSuppress", "Suppress", "Sandbox button on a completed technology in the research details panel.");
    public static readonly LocStr ResearchSuppressHelp =
        Loc.Str("DesignerToolkit.ResearchSuppressHelp", "Test blueprint placement without this technology or research that requires it. Buildings and transports may downgrade or be skipped. Unavailable recipes and product assignments are omitted. Your research and saved blueprints stay unchanged.", "Tooltip for suppressing a technology in the blueprint simulation.");
    public static readonly LocStr ResearchRestore =
        Loc.Str("DesignerToolkit.ResearchRestore", "Restore", "Restore a technology for blueprint placement.");
    public static readonly LocStr ResearchRestoreHelp =
        Loc.Str("DesignerToolkit.ResearchRestoreHelp", "Use this technology again for future blueprint placements if its prerequisites are available. Anything already placed stays as it is.", "Tooltip for restoring a suppressed technology.");
    public static readonly LocStr ResearchPrerequisiteHelp =
        Loc.Str("DesignerToolkit.ResearchPrerequisiteHelp", "Restore the suppressed prerequisite in the research tree or use Restore all to make this technology available for blueprints again.", "Explanation for a technology suppressed by a prerequisite.");
    public static readonly LocStr ResearchSimulationHint =
        Loc.Str("DesignerToolkit.ResearchSimulationHint", "Select completed research and click Suppress to test blueprints without it.", "Sandbox research tree hint.");
    public static readonly LocStr1 ResearchSimulationActive =
        Loc.Str1("DesignerToolkit.ResearchSimulationActive", "Blueprint simulation · {0} disabled", "Number of technologies disabled for blueprint placement, including dependent research.");
    public static readonly LocStr ResearchSimulationHelp =
        Loc.Str("DesignerToolkit.ResearchSimulationHelp", "Select a completed technology to suppress or restore it for blueprint placement. You can also right-click it. Reloading the world clears the simulation.", "Scope and lifetime of the Sandbox research simulation.");
    public static readonly LocStr ResearchSimulationReset =
        Loc.Str("DesignerToolkit.ResearchSimulationReset", "Restore all", "Clear all simulated technology restrictions for blueprints.");
    public static readonly LocStr ResearchSimulationDisabled =
        Loc.Str("DesignerToolkit.ResearchSimulationDisabled", "Disabled for blueprints", "Research tree badge for a manually disabled technology.");
    public static readonly LocStr ResearchSimulationDependent =
        Loc.Str("DesignerToolkit.ResearchSimulationDependent", "Prerequisite disabled", "Research tree badge for a technology unavailable because a prerequisite was disabled.");

    public static LocStr LegacyStackerUnsupported =
        Loc.Str("DesignerToolkit.LegacyStackerUnsupported", "The stacker's legs are not sufficiently supported by terrain.", "Placement error when a legacy stacker's support vertices would make it collapse after construction.");
    public static LocStr LegacyStackerAlertFullTooltip =
        Loc.Str("DesignerToolkit.LegacyStackerAlertFullTooltip", "Alert when the stack is full.", "Tooltip for the legacy stacker's full-alert toggle.");

    public static LocStr SettingsTabMarkdown =
        Loc.Str("DesignerToolkit.SettingsTabMarkdown", "Settings", "Settings tab title for BDT settings.");
    public static LocStr SettingsMarkdownCopyHeading =
        Loc.Str("DesignerToolkit.SettingsMarkdownCopyHeading", "Markdown Copy", "Settings section heading for Markdown copy/export settings.");
    public static LocStr SettingsMarkdownTableLanguage =
        Loc.Str("DesignerToolkit.SettingsMarkdownTableLanguage", "Markdown table language", "Settings row label for Markdown table language.");
    public static LocStr SettingsMarkdownTableLanguageDescription =
        Loc.Str("DesignerToolkit.SettingsMarkdownTableLanguageDescription", "Controls which language Markdown table headers and product/entity names should use.", "Settings row description for Markdown table language.");
    public static LocStr SettingsMarkdownTableLanguagePending =
        Loc.Str("DesignerToolkit.SettingsMarkdownTableLanguagePending", "English, Local, Both, and Hybrid are wired into Markdown export.", "Settings note for Markdown table language implementation status.");
    public static LocStr SettingsMarkdownNumberFormat =
        Loc.Str("DesignerToolkit.SettingsMarkdownNumberFormat", "Markdown number format", "Settings row label for Markdown number formatting.");
    public static LocStr SettingsMarkdownNumberFormatDescription =
        Loc.Str("DesignerToolkit.SettingsMarkdownNumberFormatDescription", "Controls decimal and thousands separators in Markdown exports. Auto follows the rendered table language: English tables use en-US separators and local tables use the current game locale.", "Settings row description for Markdown number formatting.");
    public static LocStr SettingsLanguageEnglish =
        Loc.Str("DesignerToolkit.SettingsLanguageEnglish", "English", "Dropdown option for English Markdown table language.");
    public static LocStr SettingsLanguageLocal =
        Loc.Str("DesignerToolkit.SettingsLanguageLocal", "Local", "Dropdown option for local Markdown table language.");
    public static LocStr SettingsLanguageBoth =
        Loc.Str("DesignerToolkit.SettingsLanguageBoth", "Both", "Dropdown option for bilingual Markdown table language.");
    public static LocStr SettingsLanguageHybrid =
        Loc.Str("DesignerToolkit.SettingsLanguageHybrid", "Hybrid", "Dropdown option for hybrid Markdown table language.");
    public static LocStr SettingsNumberFormatAuto =
        Loc.Str("DesignerToolkit.SettingsNumberFormatAuto", "Auto", "Dropdown option for automatic Markdown number formatting.");
    public static LocStr SettingsNumberFormatEnglish =
        Loc.Str("DesignerToolkit.SettingsNumberFormatEnglish", "English separators", "Dropdown option for en-US Markdown number formatting.");
    public static LocStr SettingsNumberFormatLocal =
        Loc.Str("DesignerToolkit.SettingsNumberFormatLocal", "Local separators", "Dropdown option for local Markdown number formatting.");
    public static LocStr SettingsBuildBehaviorsHeading =
        Loc.Str("DesignerToolkit.SettingsBuildBehaviorsHeading", "BUILD BEHAVIORS", "Settings section heading for build behavior settings.");
    public static LocStr SettingsInstantBuildMode =
        Loc.Str("DesignerToolkit.SettingsInstantBuildMode", "Instant build mode", "Settings row label for instant build mode.");
    public static readonly LocStr SettingsInstantBuildModeDescription =
        Loc.Str("DesignerToolkit.SettingsInstantBuildModeDescription", "Instantly completes construction, deconstruction, upgrades, and downgrades without materials, workers, or Unity, even while paused. Turns off the game's Insta-build toggle.", "Settings row description for instant build mode.");
    public static readonly LocStr SettingsInfiniteZoom =
        Loc.Str("DesignerToolkit.SettingsInfiniteZoom", "Infinite zoom", "Settings row label for removing scroll-wheel camera zoom limits.");
    public static readonly LocStr SettingsInfiniteZoomDescription =
        Loc.Str("DesignerToolkit.SettingsInfiniteZoomDescription", "Scroll past the normal camera zoom limits in either direction.", "Settings row description for infinite zoom.");
    public static readonly LocStr SettingsMatchTransportTier =
        Loc.Str("DesignerToolkit.SettingsMatchTransportTier", "Match transport tier", "Settings row label for matching belt and pipe tiers while drawing a route.");
    public static readonly LocStr SettingsMatchTransportTierDescription =
        Loc.Str("DesignerToolkit.SettingsMatchTransportTierDescription", "Temporarily matches the tier of belts and pipes you connect to. Turn this off to place a different tier on purpose.", "Settings row description for transport tier matching.");
    public static readonly LocStr QuickReplace =
        Loc.Str("DesignerToolkit.QuickReplace", "Quick replace", "Toggle for inserting sorters and balancers into belts.");
    public static readonly LocStr QuickReplaceDescription =
        Loc.Str("DesignerToolkit.QuickReplaceDescription", "Replace transports with connectors, balancers, sorters or lifts. Green plugs connect now. Blue plugs connect after replacement. Red plugs cannot connect.", "Quick replace setting tooltip.");
    public static readonly LocStr NormalizeSymmetric =
        Loc.Str("DesignerToolkit.NormalizeSymmetric", "Normalize symmetric entities", "Blueprint capture setting");
    public static readonly LocStr NormalizeSymmetricDescription =
        Loc.Str("DesignerToolkit.NormalizeSymmetricDescription", "Use standard orientations when capturing blueprints. Turn off to preserve exact rotation and reflection, which can affect which output gets the first item.", "Blueprint capture tooltip");

    public static readonly LocStr SettingsMoveBuildings =
        Loc.Str("DesignerToolkit.SettingsMoveBuildings", "Cut buildings", "Settings row label for cutting completed buildings.");
    public static readonly LocStr SettingsMoveBuildingsDescription =
        Loc.Str("DesignerToolkit.SettingsMoveBuildingsDescription", "Cut completed buildings and player-laid pavement. Paste the selection to place it elsewhere, or press Esc to drop it. Cutting starts demolition for ordinary buildings. Unique buildings wait until you confirm a destination. Available after Cut research, or immediately in Sandbox. Ctrl+Z undoes a cut or move.", "Settings row description for cutting completed buildings.");
    public static readonly LocStr SettingsInstantBuildModeSandboxOnly =
        Loc.Str("DesignerToolkit.SettingsInstantBuildModeSandboxOnly", "Available in Sandbox.", "Tooltip for instant build mode when the game is not in sandbox mode.");
    public static LocStr SettingsLegacyBeltConfigurations =
        Loc.Str("DesignerToolkit.SettingsLegacyBeltConfigurations", "Allow curvy incline belts", "Settings row label for allowing legacy belt configurations (curvy incline belts).");
    public static LocStr SettingsLegacyBeltConfigurationsDescription =
        Loc.Str("DesignerToolkit.SettingsLegacyBeltConfigurationsDescription", "Enables Update 1 style transport construction, allowing transports to turn and incline/decline on the same tile (making curvy incline belts possible to construct directly).", "Settings row description for allowing legacy belt configurations (curvy incline belts).");
    public static LocStr SettingsExtraDirectionMarkers =
        Loc.Str("DesignerToolkit.SettingsExtraDirectionMarkers", "Extra direction markers", "Player preference for extra chevrons on pipes and loose belts.");
    public static LocStr SettingsExtraDirectionMarkersDescription =
        Loc.Str("DesignerToolkit.SettingsExtraDirectionMarkersDescription", "Choose Ghosts for previews, plans and construction. All also adds chevrons to finished pipes and loose belts. None keeps the original markings.", "Description of which transport construction states receive extra direction markers.");
    public static LocStr SettingsMarkersNone =
        Loc.Str("DesignerToolkit.SettingsMarkersNone", "None", "Use the original transport markings in every state.");
    public static LocStr SettingsMarkersGhosts =
        Loc.Str("DesignerToolkit.SettingsMarkersGhosts", "Ghosts", "Extra direction markers for previews and unfinished transports only.");
    public static LocStr SettingsMarkersAll =
        Loc.Str("DesignerToolkit.SettingsMarkersAll", "All", "Extra direction markers for pipes and loose belts, including finished ones.");
    public static LocStr SettingsPreColorPipes =
        Loc.Str("DesignerToolkit.SettingsPreColorPipes", "Pre-color pipes", "Settings row label for pre-coloring empty pipes.");
    public static LocStr SettingsPreColorPipesDescription =
        Loc.Str("DesignerToolkit.SettingsPreColorPipesDescription", "Colors empty pipes from their connected upstream sources. Multiple fluids are blended equally. Actual transport flow takes over the color while they contain products.", "Settings row description for pre-coloring empty pipes.");

    public static LocStr RateLimitTitle =
        Loc.Str("DesignerToolkit.RateLimitTitle", "Throughput Limiter", "Panel title for the throughput limiter inspector.");
    public static LocStr RateLimitEnable =
        Loc.Str("DesignerToolkit.RateLimitEnable", "Limit throughput", "Checkbox label to enable the throughput limiter.");
    public static LocStr RateLimitSandboxOnly =
        Loc.Str("DesignerToolkit.RateLimitSandboxOnly", "Throughput limiting is only available in sandbox mode.", "Tooltip explaining that the throughput limiter requires sandbox mode.");
    public static LocStr RateLimitItemsPerMin =
        Loc.Str("DesignerToolkit.RateLimitItemsPerMin", "items/min", "Unit label for items per minute in the throughput limiter.");


    public static LocStr HeightRoutingTooltip =
        Loc.Str("DesignerToolkit.HeightRoutingTooltip", "Hold or press the shortcut key to toggle lazy height matching. By default belts & pipes match target height as soon as possible. When this is enabled, belts & pipes will stay at their starting height for as long as possible before changing elevation.", "Tooltip for lazy height matching shortcut in transport placement tool.");

    public static LocStr SettingsHeightFilterHeading =
        Loc.Str("DesignerToolkit.SettingsHeightFilterHeading", "HEIGHT FILTER", "Settings section heading for height filter settings.");
    public static LocStr SettingsHeightFilterMaxVisible =
        Loc.Str("DesignerToolkit.SettingsHeightFilterMaxVisible", "Visible layers", "Settings row label for visible layers.");
    public static LocStr SettingsHeightFilterMaxVisibleDescription =
        Loc.Str("DesignerToolkit.SettingsHeightFilterMaxVisibleDescription", "Limits the height level of transports, structures, and pillars rendered in the world.", "Settings row description for max visible layer.");
    public static LocStr SettingsHeightFilterTransportVisibility =
        Loc.Str("DesignerToolkit.SettingsHeightFilterTransportVisibility", "Transport visibility", "Settings row label for height filter transport visibility mode.");
    public static LocStr SettingsHeightFilterTransportVisibilityDescription =
        Loc.Str("DesignerToolkit.SettingsHeightFilterTransportVisibilityDescription", "Controls how transport visibility is evaluated when filtering height layers.", "Settings row description for height filter transport visibility mode.");
    public static LocStr SettingsHeightFilterTransportVisibilityTooltip =
        Loc.Str("DesignerToolkit.SettingsHeightFilterTransportVisibilityTooltip", "Controls the threshold requirement for transport inflection points against the visible layer.", "Settings tooltip for height filter transport visibility options.");
    public static LocStr SettingsHeightFilterTransportVisibilityLow =
        Loc.Str("DesignerToolkit.SettingsHeightFilterTransportVisibilityLow", "Low", "Dropdown option for low height filter transport visibility.");
    public static LocStr SettingsHeightFilterTransportVisibilityLowTooltip =
        Loc.Str("DesignerToolkit.SettingsHeightFilterTransportVisibilityLowTooltip", "All inflection points of the transport must be at or below the threshold layer.", "Tooltip for Low transport visibility option.");
    public static LocStr SettingsHeightFilterTransportVisibilityMedium =
        Loc.Str("DesignerToolkit.SettingsHeightFilterTransportVisibilityMedium", "Medium", "Dropdown option for medium height filter transport visibility.");
    public static LocStr SettingsHeightFilterTransportVisibilityMediumTooltip =
        Loc.Str("DesignerToolkit.SettingsHeightFilterTransportVisibilityMediumTooltip", "A majority of the inflection points of the transport must be at or below the threshold layer.", "Tooltip for Medium transport visibility option.");
    public static LocStr SettingsHeightFilterTransportVisibilityHigh =
        Loc.Str("DesignerToolkit.SettingsHeightFilterTransportVisibilityHigh", "High", "Dropdown option for high height filter transport visibility.");
    public static LocStr SettingsHeightFilterTransportVisibilityHighTooltip =
        Loc.Str("DesignerToolkit.SettingsHeightFilterTransportVisibilityHighTooltip", "At least one inflection point of the transport must be at or below the threshold layer.", "Tooltip for High transport visibility option.");
    public static LocStr SettingsHeightFilterPillarVisibility =
        Loc.Str("DesignerToolkit.SettingsHeightFilterPillarVisibility", "Pillar visibility", "Settings row label for height filter pillar visibility mode.");
    public static LocStr SettingsHeightFilterPillarVisibilityDescription =
        Loc.Str("DesignerToolkit.SettingsHeightFilterPillarVisibilityDescription", "Controls how pillar visibility is evaluated when filtering height layers.", "Settings row description for height filter pillar visibility mode.");
    public static LocStr SettingsHeightFilterPillarVisibilityDetached =
        Loc.Str("DesignerToolkit.SettingsHeightFilterPillarVisibilityDetached", "Detached", "Dropdown option for detached height filter pillar visibility.");
    public static LocStr SettingsHeightFilterPillarVisibilityDetachedTooltip =
        Loc.Str("DesignerToolkit.SettingsHeightFilterPillarVisibilityDetachedTooltip", "Evaluates each pillar's height independently against the active layer.", "Tooltip for Detached pillar visibility option.");
    public static LocStr SettingsHeightFilterPillarVisibilityAttached =
        Loc.Str("DesignerToolkit.SettingsHeightFilterPillarVisibilityAttached", "Attached", "Dropdown option for attached height filter pillar visibility.");
    public static LocStr SettingsHeightFilterPillarVisibilityAttachedTooltip =
        Loc.Str("DesignerToolkit.SettingsHeightFilterPillarVisibilityAttachedTooltip", "Shows pillars whenever at least one visible transport or elevated structure is attached.", "Tooltip for Attached pillar visibility option.");
    public static LocStr SettingsHeightFilterPillarVisibilityTop =
        Loc.Str("DesignerToolkit.SettingsHeightFilterPillarVisibilityTop", "Top", "Dropdown option for top layer height filter pillar visibility.");
    public static LocStr SettingsHeightFilterPillarVisibilityTopTooltip =
        Loc.Str("DesignerToolkit.SettingsHeightFilterPillarVisibilityTopTooltip", "Controls pillar visibility based on whether its top layer is at or below the visible height limit.", "Tooltip for Top pillar visibility option.");
    public static LocStr SettingsHeightFilterPillarVisibilityOff =
        Loc.Str("DesignerToolkit.SettingsHeightFilterPillarVisibilityOff", "Off", "Dropdown option for off height filter pillar visibility.");
    public static LocStr SettingsHeightFilterPillarVisibilityOffTooltip =
        Loc.Str("DesignerToolkit.SettingsHeightFilterPillarVisibilityOffTooltip", "Hides all pillars whenever any height layer is filtered out.", "Tooltip for Off pillar visibility option.");
    public static LocStr SettingsGlobalHotkeyTooltip =
        Loc.Str("DesignerToolkit.SettingsGlobalHotkeyTooltip", "This keybind is registered with the game's controls system and can be configured in the vanilla Settings | Controls menu.", "Settings row description for global hotkeys.");

    // KbAttribute creates these IDs from the control ID. Keep them as static
    // LocStr fields so the translation exporter and late rebind pass discover
    // the same keys that the vanilla controls screen uses.
    public static readonly LocStr RulerNumbers =
        Loc.Str("DesignerToolkit.RulerNumbers", "Ruler numbers", "Ruler number display preference.");
    public static readonly LocStr RulerNumbersDescription =
        Loc.Str("DesignerToolkit.RulerNumbersDescription", "Measure between tile centers or include both endpoint tiles. The inclusive diagonal spans the full footprint.", "Ruler number display preference.");
    public static readonly LocStr RulerCenter =
        Loc.Str("DesignerToolkit.RulerCenter", "Center-to-center", "Ruler number display preference.");
    public static readonly LocStr RulerInclusive =
        Loc.Str("DesignerToolkit.RulerInclusive", "Include both end tiles", "Ruler number display preference.");
    public static LocStr RulerDraw =
        Loc.Str("DesignerToolkit.RulerDraw", "Drag between tiles to measure.", "Ruler prompt before a measurement.");
    public static LocStr RulerEdit =
        Loc.Str("DesignerToolkit.RulerEdit", "Drag elsewhere to add. Right-click a ruler to remove it. Shift + right-click clears all.", "The ruler remains visible when switching tools.");
    public static LocStr1 RulerDistance =
        Loc.Str1("DesignerToolkit.RulerDistance", "Length {0} tiles", "Horizontal distance between tile centres. {0} is the length.");
    public static LocStr2 RulerFootprint =
        Loc.Str2("DesignerToolkit.RulerFootprint", "Footprint {0} × {1} tiles", "Ruler width and depth, including both endpoint tiles.");
    public static LocStr HotkeyRulerLabel =
        Loc.Str("DesignerToolkit.Kb_Bdt_Ruler__label", "Ruler", "Tool for measuring tile distances.");
    public static LocStr HotkeyRulerTooltip =
        Loc.Str("DesignerToolkit.Kb_Bdt_Ruler__tooltip", "Measure between tiles and keep the guide visible while building", "Ruler shortcut in Controls.");

    public static LocStr HotkeyTransportCleanupLabel =
        Loc.Str("DesignerToolkit.Kb_Bdt_TransportCleanup__label", "Transport cleanup tool", "Label for the BDT transport cleanup control.");
    public static LocStr HotkeyTransportCleanupTooltip =
        Loc.Str("DesignerToolkit.Kb_Bdt_TransportCleanup__tooltip", "Activates the transport cleanup selection tool", "Tooltip for the BDT transport cleanup control.");
    public static readonly LocStr RemoveRedundantPillars =
        Loc.Str("DesignerToolkit.Kb_Bdt_RemoveRedundantPillars__label", "Remove redundant pillars", "Name of the area tool for safely removing unneeded transport pillars.");
    public static readonly LocStr HotkeyRemoveRedundantPillarsTooltip =
        Loc.Str("DesignerToolkit.Kb_Bdt_RemoveRedundantPillars__tooltip", "Drag to remove transport pillars whose routes will remain supported", "Tooltip for the area pillar removal tool.");
    public static readonly LocStr ForceRemovePillar =
        Loc.Str("DesignerToolkit.Kb_Bdt_ForceRemovePillar__label", "Force remove pillar (Sandbox)", "Name of the point tool for bypassing pillar redundancy checks in Sandbox.");
    public static readonly LocStr HotkeyForceRemovePillarTooltip =
        Loc.Str("DesignerToolkit.Kb_Bdt_ForceRemovePillar__tooltip", "Click a transport pillar to remove it even if it is required for support", "Tooltip for the Sandbox point tool.");
    public static readonly LocStr ForceRemovePillarRequiresSandbox =
        Loc.Str("DesignerToolkit.ForceRemovePillarRequiresSandbox", "Forced pillar removal is available in Sandbox mode.", "Shown when the player activates forced pillar removal outside Sandbox.");
    public static LocStr HotkeyHeightFilterShowLayerLabel =
        Loc.Str("DesignerToolkit.Kb_Bdt_HeightFilterShowLayer__label", "Height filter show layer", "Label for the BDT height filter show-layer control.");
    public static LocStr HotkeyHeightFilterShowLayerTooltip =
        Loc.Str("DesignerToolkit.Kb_Bdt_HeightFilterShowLayer__tooltip", "Increases the maximum visible height filter layer", "Tooltip for the BDT height filter show-layer control.");
    public static LocStr HotkeyHeightFilterHideLayerLabel =
        Loc.Str("DesignerToolkit.Kb_Bdt_HeightFilterHideLayer__label", "Height filter hide layer", "Label for the BDT height filter hide-layer control.");
    public static LocStr HotkeyHeightFilterHideLayerTooltip =
        Loc.Str("DesignerToolkit.Kb_Bdt_HeightFilterHideLayer__tooltip", "Decreases the maximum visible height filter layer", "Tooltip for the BDT height filter hide-layer control.");
    public static LocStr HotkeyHeightFilterTransportVisibilityHighLabel =
        Loc.Str("DesignerToolkit.Kb_Bdt_HeightFilterTransportVisibilityHigh__label", "Height filter transport visibility (high)", "Label for the BDT height filter transport-visibility step towards High control.");
    public static LocStr HotkeyHeightFilterTransportVisibilityHighTooltip =
        Loc.Str("DesignerToolkit.Kb_Bdt_HeightFilterTransportVisibilityHigh__tooltip", "Steps transport visibility towards High", "Tooltip for the BDT height filter transport-visibility step towards High control.");
    public static LocStr HotkeyHeightFilterTransportVisibilityLowLabel =
        Loc.Str("DesignerToolkit.Kb_Bdt_HeightFilterTransportVisibilityLow__label", "Height filter transport visibility (low)", "Label for the BDT height filter transport-visibility step towards Low control.");
    public static LocStr HotkeyHeightFilterTransportVisibilityLowTooltip =
        Loc.Str("DesignerToolkit.Kb_Bdt_HeightFilterTransportVisibilityLow__tooltip", "Steps transport visibility towards Low", "Tooltip for the BDT height filter transport-visibility step towards Low control.");
    public static LocStr HotkeyThroughputOverlayToggleLabel =
        Loc.Str("DesignerToolkit.Kb_Bdt_ThroughputOverlayToggle__label", "Toggle throughput overlay", "Label for the BDT throughput-overlay control.");
    public static LocStr HotkeyThroughputOverlayToggleTooltip =
        Loc.Str("DesignerToolkit.Kb_Bdt_ThroughputOverlayToggle__tooltip", "Toggles the throughput overlay", "Tooltip for the BDT throughput-overlay control.");
    public static LocStr HotkeyThroughputAoEToolLabel =
        Loc.Str("DesignerToolkit.Kb_Bdt_ThroughputAoETool__label", "Throughput tool", "Label for the BDT throughput area tool control.");
    public static LocStr HotkeyThroughputAoEToolTooltip =
        Loc.Str("DesignerToolkit.Kb_Bdt_ThroughputAoETool__tooltip", "Activates the throughput area selection tool", "Tooltip for the BDT throughput area tool control.");
    public static LocStr HotkeyTransportProductRemovalAoEToolLabel =
        Loc.Str("DesignerToolkit.Kb_Bdt_TransportProductRemovalAoETool__label", "Remove products in area", "Label for the BDT area product-removal control.");
    public static LocStr HotkeyTransportProductRemovalAoEToolTooltip =
        Loc.Str("DesignerToolkit.Kb_Bdt_TransportProductRemovalAoETool__tooltip", "Activates the area product-removal tool", "Tooltip for the BDT area product-removal control.");
    public static LocStr HotkeyPollutionOverlayToggleLabel =
        Loc.Str("DesignerToolkit.Kb_Bdt_PollutionOverlayToggle__label", "Toggle pollution overlay", "Label for the BDT pollution-overlay control.");
    public static LocStr HotkeyPollutionOverlayToggleTooltip =
        Loc.Str("DesignerToolkit.Kb_Bdt_PollutionOverlayToggle__tooltip", "Toggles the pollution overlay", "Tooltip for the BDT pollution-overlay control.");
    public static LocStr HotkeyRadiationOverlayToggleLabel =
        Loc.Str("DesignerToolkit.Kb_Bdt_RadiationOverlayToggle__label", "Toggle radiation overlay", "Label for the BDT radiation-overlay control.");
    public static LocStr HotkeyRadiationOverlayToggleTooltip =
        Loc.Str("DesignerToolkit.Kb_Bdt_RadiationOverlayToggle__tooltip", "Toggles the radiation overlay", "Tooltip for the BDT radiation-overlay control.");
    public static LocStr HotkeyLayoutBoxModeLabel =
        Loc.Str("DesignerToolkit.Kb_Bdt_LayoutBoxMode__label", "Toggle layout box overlay", "Label for the BDT layout-box overlay control.");
    public static LocStr HotkeyLayoutBoxModeTooltip =
        Loc.Str("DesignerToolkit.Kb_Bdt_LayoutBoxMode__tooltip", "Toggles layout box overlay", "Tooltip for the BDT layout-box overlay control.");
    public static LocStr HotkeyUndoPlacementLabel =
        Loc.Str("DesignerToolkit.Kb_Bdt_UndoPlacement__label", "Undo placement", "Label for the BDT undo-placement control.");
    public static LocStr HotkeyUndoPlacementTooltip =
        Loc.Str("DesignerToolkit.Kb_Bdt_UndoPlacement__tooltip", "Undoes the last BDT placement action", "Tooltip for the BDT undo-placement control.");
    public static LocStr HotkeyTransportLazyHeightLabel =
        Loc.Str("DesignerToolkit.Kb_Bdt_TransportLazyHeight__label", "Transport lazy height routing", "Label for the BDT transport lazy-height control.");
    public static LocStr HotkeyTransportLazyHeightTooltip =
        Loc.Str("DesignerToolkit.Kb_Bdt_TransportLazyHeight__tooltip", "Holds lazy height matching mode while placing transports (Alt)", "Tooltip for the BDT transport lazy-height control.");

    public static LocStr SettingsRestoreDefaults =
        Loc.Str("DesignerToolkit.SettingsRestoreDefaults", "Restore defaults", "Button label for restoring default settings.");
    public static LocStr SettingsRestoreDefaultsTooltip =
        Loc.Str("DesignerToolkit.SettingsRestoreDefaultsTooltip", "Restore the global mod defaults for all settings.", "Tooltip for restoring default settings.");
    public static LocStr SettingsRestoredDefaults =
        Loc.Str("DesignerToolkit.SettingsRestoredDefaults", "Restored built-in defaults in memory.", "Status message after settings are restored to defaults.");
    public static LocStr SettingsSaveFailed =
        Loc.Str("DesignerToolkit.SettingsSaveFailed", "Save failed: {0}", "Status message after settings save fails. {0} = error message.");
    public static LocStr SettingsStoreNotInitialized =
        Loc.Str("DesignerToolkit.SettingsStoreNotInitialized", "Save failed: settings store is not initialized.", "Status message when settings store is not initialized.");

    public static LocStr CopyAsMarkdownButton =
        Loc.Str("DesignerToolkit.CopyAsMarkdownButton", "Copy as Markdown", "Button label for copying blueprint information as Markdown.");
    public static LocStr CopyBlueprintMarkdownTooltip =
        Loc.Str("DesignerToolkit.CopyBlueprintMarkdownTooltip", "Copy blueprint stats as a Markdown table to the clipboard, ready to paste into the Hub.", "Tooltip for copying one blueprint as Markdown.");
    public static LocStr CopyFolderMarkdownTooltip =
        Loc.Str("DesignerToolkit.CopyFolderMarkdownTooltip", "Copy folder blueprint list as a Markdown table to the clipboard.", "Tooltip for copying a blueprint folder as Markdown.");
    public static LocStr BlueprintConstructionCost =
        Loc.Str("DesignerToolkit.BlueprintConstructionCost", "Construction cost:", "Label for construction cost in the blueprint statistics panel.");
    public static LocStr BlueprintOperationalCost =
        Loc.Str("DesignerToolkit.BlueprintOperationalCost", "Operational cost:", "Label for operational cost in the blueprint statistics panel.");
    public static readonly LocStr BlueprintDimensions =
        Loc.Str("DesignerToolkit.BlueprintDimensions", "Dimensions:", "Heading above the saved blueprint footprint and height.");
    public static readonly LocStr BlueprintFootprint =
        Loc.Str("DesignerToolkit.BlueprintFootprint", "Footprint in tiles (X × Y)", "Tooltip for the map bounds icon in Library.");
    public static readonly LocStr BlueprintHeight =
        Loc.Str("DesignerToolkit.BlueprintHeight", "Vertical span in height levels", "Tooltip for the height clearance icon in Library.");
    public static readonly LocStr BlueprintSizeUnavailable =
        Loc.Str("DesignerToolkit.BlueprintSizeUnavailable", "The full size is unavailable because some blueprint geometry could not be loaded.", "Tooltip for a blueprint with missing entity or placement data.");
    public static readonly LocStr BlueprintMove =
        Loc.Str("DesignerToolkit.BlueprintMove", "Move", "Title of the Library destination picker.");
    public static readonly LocStr BlueprintMoveTooltip =
        Loc.Str("DesignerToolkit.BlueprintMoveTooltip", "Move to another folder", "Tooltip for moving a blueprint or folder.");
    public static readonly LocStr BlueprintMoveHere =
        Loc.Str("DesignerToolkit.BlueprintMoveHere", "Move here", "Confirm moving to the selected destination folder.");
    public static readonly LocStr BlueprintEarlier =
        Loc.Str("DesignerToolkit.BlueprintEarlier", "Move earlier", "Move one position earlier among folders or blueprints.");
    public static readonly LocStr BlueprintLater =
        Loc.Str("DesignerToolkit.BlueprintLater", "Move later", "Move one position later among folders or blueprints.");
    public static readonly LocStr BlueprintMoveFailed =
        Loc.Str("DesignerToolkit.BlueprintMoveFailed", "Could not move the selected item.", "The game declined a blueprint or folder move.");

    public static LocStr MarkdownComponentsHeading =
        Loc.Str("DesignerToolkit.MarkdownComponentsHeading", "Components", "Markdown section heading for component counts.");
    public static LocStr MarkdownConstructionHeading =
        Loc.Str("DesignerToolkit.MarkdownConstructionHeading", "Construction", "Markdown section heading for construction costs.");
    public static LocStr MarkdownOperationalHeading =
        Loc.Str("DesignerToolkit.MarkdownOperationalHeading", "Operational", "Markdown section heading for operational stats.");
    public static LocStr MarkdownEntityHeader =
        Loc.Str("DesignerToolkit.MarkdownEntityHeader", "Entity", "Markdown table header for entity names.");
    public static LocStr MarkdownCountHeader =
        Loc.Str("DesignerToolkit.MarkdownCountHeader", "Count", "Markdown table header for counts.");
    public static LocStr MarkdownProductHeader =
        Loc.Str("DesignerToolkit.MarkdownProductHeader", "Product", "Markdown table header for product names.");
    public static LocStr MarkdownQuantityHeader =
        Loc.Str("DesignerToolkit.MarkdownQuantityHeader", "Quantity", "Markdown table header for quantities.");
    public static LocStr MarkdownPropertyHeader =
        Loc.Str("DesignerToolkit.MarkdownPropertyHeader", "Property", "Markdown table header for property names.");
    public static LocStr MarkdownValueHeader =
        Loc.Str("DesignerToolkit.MarkdownValueHeader", "Value", "Markdown table header for values.");
    public static LocStr MarkdownBlueprintHeader =
        Loc.Str("DesignerToolkit.MarkdownBlueprintHeader", "Blueprint", "Markdown table header for blueprint names.");
    public static LocStr MarkdownFolderHeader =
        Loc.Str("DesignerToolkit.MarkdownFolderHeader", "Folder", "Markdown table header for folder names.");
    public static LocStr MarkdownEntitiesStat =
        Loc.Str("DesignerToolkit.MarkdownEntitiesStat", "Entities", "Markdown operational stat label for entity count.");
    public static LocStr MarkdownPerMonthSuffix =
        Loc.Str("DesignerToolkit.MarkdownPerMonthSuffix", "/ mo", "Markdown suffix for monthly maintenance columns.");

    public static LocStr ThroughputTitle =
        Loc.Str("DesignerToolkit.ThroughputTitle", "Throughput", "Panel title for the throughput inspector.");
    public static LocStr ThroughputDisplay =
        Loc.Str("DesignerToolkit.ThroughputDisplay", "Display throughput", "Checkbox label to enable display of throughput in the world.");
    public static LocStr ThroughputDaysToAverage =
        Loc.Str("DesignerToolkit.ThroughputDaysToAverage", "days to average", "Label for the days to average setting.");

    public static LocStr SettingsThroughputHeading =
        Loc.Str("DesignerToolkit.SettingsThroughputHeading", "THROUGHPUT", "Settings section heading for throughput settings.");
    public static LocStr SettingsThroughputToggle =
        Loc.Str("DesignerToolkit.SettingsThroughputToggle", "Throughput overlay", "Settings row label for throughput overlay toggle.");
    public static LocStr SettingsThroughputToggleDescription =
        Loc.Str("DesignerToolkit.SettingsThroughputToggleDescription", "Enables/disables the in-world throughput overlays. Individual entities' toggle must still be switched on in inspector or by the throughput tool.", "Settings row description for throughput overlay visibility.");
    public static readonly LocStr SettingsThroughputDaysToAverage =
        Loc.Str("DesignerToolkit.SettingsThroughputDaysToAverage", "Default throughput averaging period (days)", "Settings row label for the default throughput averaging period.");
    public static readonly LocStr SettingsThroughputDaysToAverageDescription =
        Loc.Str("DesignerToolkit.SettingsThroughputDaysToAverageDescription", "Enter 1 to 360 in-game days for entities without their own averaging period.", "Settings tooltip for the default throughput averaging period.");
    public static LocStr SettingsThroughputGlow =
        Loc.Str("DesignerToolkit.SettingsThroughputGlow", "Enable heatmap glow effect", "Settings row label for heatmap glow toggle.");
    public static LocStr SettingsThroughputGlowDescription =
        Loc.Str("DesignerToolkit.SettingsThroughputGlowDescription", "Cast a glowing light onto the ground matching the heatmap color. Operates independently of the text overlay. Disable if causing lag.", "Settings row description for heatmap glow.");
    public static LocStr SettingsThroughputHeatmap =
        Loc.Str("DesignerToolkit.SettingsThroughputHeatmap", "Throughput coloring (heat map)", "Settings row label for throughput heat-map.");
    public static LocStr SettingsThroughputColorblind =
        Loc.Str("DesignerToolkit.SettingsThroughputColorblind", "Colorblind-friendly colors", "Settings row label for colorblind-friendly heatmap colors.");
    public static LocStr SettingsThroughputColorblindDescription =
        Loc.Str("DesignerToolkit.SettingsThroughputColorblindDescription", "Changes the heat-map gradients from Green-Orange-Red to Blue-Yellow-Red for better visibility.", "Settings row description / tooltip for colorblind heatmap colors.");
    public static LocStr SettingsThroughputShowAsPercent =
        Loc.Str("DesignerToolkit.SettingsThroughputShowAsPercent", "Show throughput as percent", "Settings row label for showing throughput as percentage of capacity.");
    public static LocStr SettingsThroughputShowAsPercentDescription =
        Loc.Str("DesignerToolkit.SettingsThroughputShowAsPercentDescription", "Switches the in-world throughput display format from absolute numbers (items/min) to a percentage of the entity's maximum capacity.", "Settings row description for showing throughput as percent.");
    
    public static LocStr ThroughputAoEToolName =
        Loc.Str("DesignerToolkit.ThroughputAoEToolName", "Throughput Area Tool", "Name of the throughput AoE tool.");
    public static LocStr ThroughputAoEToolTooltip =
        Loc.Str("DesignerToolkit.ThroughputAoEToolTooltip", "Click and drag to select an area, then configure throughput display settings for all selected entities by type.", "Tooltip for the throughput AoE tool button.");
    public static LocStr ThroughputAoEToolWindowTitle =
        Loc.Str("DesignerToolkit.ThroughputAoEToolWindowTitle", "Configure Throughput in Area", "Title of the throughput configuration tool window.");
    public static LocStr ThroughputAoEToolApply =
        Loc.Str("DesignerToolkit.ThroughputAoEToolApply", "Apply", "Button label to apply changes.");
    public static LocStr ThroughputAoEToolClose =
        Loc.Str("DesignerToolkit.ThroughputAoEToolClose", "Close", "Button label to close window.");
    public static LocStr ThroughputAoEToolNoChange =
        Loc.Str("DesignerToolkit.ThroughputAoEToolNoChange", "No change", "Dropdown option to keep existing throughput display settings.");
    public static LocStr ThroughputAoEToolEnable =
        Loc.Str("DesignerToolkit.ThroughputAoEToolEnable", "Enable", "Dropdown option to force enable throughput display.");
    public static LocStr ThroughputAoEToolDisable =
        Loc.Str("DesignerToolkit.ThroughputAoEToolDisable", "Disable", "Dropdown option to force disable throughput display.");
    public static LocStr ThroughputAoEToolOverrideDaysLabel =
        Loc.Str("DesignerToolkit.ThroughputAoEToolOverrideDaysLabel", "Set averaging period", "Label for setting the throughput averaging period in the AoE tool bulk panel.");
    public static LocStr ThroughputDays =
        Loc.Str("DesignerToolkit.ThroughputDays", "days", "Label for days unit.");
    public static LocStr ThroughputAoEToolGlobalActionHeader =
        Loc.Str("DesignerToolkit.ThroughputAoEToolGlobalActionHeader", "Batch settings", "Header for the bulk action settings section.");
    public static LocStr ThroughputAoEToolGlobalDisplay =
        Loc.Str("DesignerToolkit.ThroughputAoEToolGlobalDisplay", "Display state: ", "Label for global display state setting.");
    public static LocStr ThroughputAoEToolSelectAllLabel =
        Loc.Str("DesignerToolkit.ThroughputAoEToolSelectAllLabel", "Select / deselect all", "Label next to the master checkbox to toggle all items.");
    public static LocStr TransportProductRemovalAoEToolName =
        Loc.Str("DesignerToolkit.TransportProductRemovalAoEToolName", "Remove products in area", "Name of the transport product-removal AoE tool.");
    public static LocStr TransportProductRemovalAoEToolWindowTitle =
        Loc.Str("DesignerToolkit.TransportProductRemovalAoEToolWindowTitle", "Remove products in area", "Title of the transport product-removal AoE window.");
    public static LocStr TransportProductRemovalAoESelectAll =
        Loc.Str("DesignerToolkit.TransportProductRemovalAoESelectAll", "Select / deselect all entity types", "Label for the AoE product-removal entity-type master toggle.");
    public static LocStr TransportProductRemovalAoEConnector =
        Loc.Str("DesignerToolkit.TransportProductRemovalAoEConnector", "Connector", "Player-facing name for mini-zippers in the AoE product-removal entity-type list.");
    public static LocStr TransportProductRemovalAoEBalancer =
        Loc.Str("DesignerToolkit.TransportProductRemovalAoEBalancer", "Balancer", "Player-facing name for zippers in the AoE product-removal entity-type list.");
    public static LocStr1 TransportProductRemovalAoERemoveCount =
        Loc.Str1("DesignerToolkit.TransportProductRemovalAoERemoveCount", "Remove ({0})", "Regular AoE product-removal button. {0} = entity count eligible for a regular removal request.");
    public static LocStr1 TransportProductRemovalAoECancelCount =
        Loc.Str1("DesignerToolkit.TransportProductRemovalAoECancelCount", "Cancel ({0})", "Cancel regular AoE product-removal button. {0} = active order count.");
    public static LocStr TransportProductRemovalAoEQuickRemove =
        Loc.Str("DesignerToolkit.TransportProductRemovalAoEQuickRemove", "Quick remove", "Quick AoE product-removal button label.");
    public static LocStr TransportProductRemovalAoERemoveTooltip =
        Loc.Str("DesignerToolkit.TransportProductRemovalAoERemoveTooltip", "Sends remove orders for all products in the selected entities.", "Tooltip for the regular AoE product-removal button.");
    public static LocStr TransportProductRemovalAoEQuickRemoveTooltip =
        Loc.Str("DesignerToolkit.TransportProductRemovalAoEQuickRemoveTooltip", "Immediately removes all products from the selected entities for the shown Unity cost.", "Tooltip for the quick AoE product-removal button.");
    public static LocStr TransportProductRemovalAoECancelTooltip =
        Loc.Str("DesignerToolkit.TransportProductRemovalAoECancelTooltip", "Cancels the current remove orders.", "Tooltip for the enabled cancel AoE product-removal button.");
    public static LocStr TransportProductRemovalAoENothingToCancelTooltip =
        Loc.Str("DesignerToolkit.TransportProductRemovalAoENothingToCancelTooltip", "No current remove orders to cancel.", "Tooltip for the disabled cancel AoE product-removal button.");
    public static LocStr TransportProductRemovalAoENoEntitiesTooltip =
        Loc.Str("DesignerToolkit.TransportProductRemovalAoENoEntitiesTooltip", "No entities are targeted.", "Tooltip when an AoE product-removal action has no targeted entities.");
    public static LocStr TransportProductRemovalAoENoProductsTooltip =
        Loc.Str("DesignerToolkit.TransportProductRemovalAoENoProductsTooltip", "No products to remove.", "Tooltip when an AoE product-removal action has no products to remove.");
    public static LocStr TransportProductRemovalAoENotEnoughUnityTooltip =
        Loc.Str("DesignerToolkit.TransportProductRemovalAoENotEnoughUnityTooltip", "Not enough Unity to quick remove the selected products.", "Tooltip when the quick AoE product-removal action is unaffordable.");
    public static LocStr1 TransportProductRemovalAoEProductsToRemove =
        Loc.Str1("DesignerToolkit.TransportProductRemovalAoEProductsToRemove", "Products to remove ({0} total)", "AoE product preview title. {0} = total buffered product quantity.");

    public static LocStr SettingsLayoutBoxModeHeading =
        Loc.Str("DesignerToolkit.SettingsLayoutBoxModeHeading", "LAYOUT", "Settings section heading for layout box mode.");
    public static LocStr SettingsLayoutBoxModeToggle =
        Loc.Str("DesignerToolkit.SettingsLayoutBoxModeToggle", "Toggle layout box overlay", "Settings row label for layout box mode.");
    public static LocStr SettingsLayoutBoxModeDescription =
        Loc.Str("DesignerToolkit.SettingsLayoutBoxModeDescription", "Enables an X-Ray overlay rendering voxel bounding boxes around buildings to show their layout and clearance.", "Settings description for layout box mode.");
    public static LocStr SettingsRecycleBinHeading =
        Loc.Str("DesignerToolkit.SettingsRecycleBinHeading", "RECYCLE BIN", "Settings section heading for Recycle Bin settings.");
    public static LocStr SettingsUseRecycleBin =
        Loc.Str("DesignerToolkit.SettingsUseRecycleBin", "Use recycle bin", "Settings checkbox label for enabling recycle bin.");
    public static LocStr SettingsUseRecycleBinDescription =
        Loc.Str("DesignerToolkit.SettingsUseRecycleBinDescription", "When enabled, blueprints and folders are copied to the recycle bin before deletion or updates, and the delete confirmation popup is suppressed.", "Settings checkbox description for enabling recycle bin.");
    public static LocStr SettingsRecycleBinFolderName =
        Loc.Str("DesignerToolkit.SettingsRecycleBinFolderName", "Folder name", "Settings text field label for recycle bin folder name.");
    public static LocStr SettingsRecycleBinFolderNameDescription =
        Loc.Str("DesignerToolkit.SettingsRecycleBinFolderNameDescription", "The folder name under the blueprint book root to use as the Recycle Bin.", "Settings text field description for recycle bin folder name.");
    public static LocStr SettingsRecycleBinFolderNameInvalid =
        Loc.Str("DesignerToolkit.SettingsRecycleBinFolderNameInvalid", "Invalid folder name. Must not be empty and under 60 characters.", "Validation message for an invalid recycle bin folder name.");

    public static LocStr UndoSuccessMessage =
        Loc.Str("DesignerToolkit.UndoSuccessMessage", "Undo: Placement reverted successfully.", "Toast or message after undoing a placement.");
    public static readonly LocStr MoveDestinationBlocked =
        Loc.Str("DesignerToolkit.MoveDestinationBlocked", "The move destination is blocked.", "Paste rejection when the selected destination is obstructed");
    public static readonly LocStr MovePasteOnce =
        Loc.Str("DesignerToolkit.MovePasteOnce", "A unique building can only be placed once.", "Paste rejection for a duplicate unique building");
    public static readonly LocStr MoveAlreadyInProgress =
        Loc.Str("DesignerToolkit.MoveAlreadyInProgress", "This building belongs to an active cut or move. Undo or finish that move first.", "Cut rejection for a building reserved by another move");
    public static readonly LocStr MoveQueued =
        Loc.Str("DesignerToolkit.MoveQueued", "Move queued. Construction will start when the source is clear.", "Waiting for the original location to clear");
    public static readonly LocStr MoveContinueAfterCancel =
        Loc.Str("DesignerToolkit.MoveContinueAfterCancel", "The canceled building stays at its original location. The rest of the move will continue.", "Single unique demolition canceled while other parts continue moving");
    public static readonly LocStr MoveCanceled =
        Loc.Str("DesignerToolkit.MoveCanceled", "Move canceled because demolition of a unique building was canceled.", "Entire unique move canceled after the player cancels one demolition");
    public static readonly LocStr MoveConstructionOrdered =
        Loc.Str("DesignerToolkit.MoveConstructionOrdered", "Move construction ordered.", "Destination construction has been ordered");
    public static readonly LocStr1 MoveBlocked =
        Loc.Str1("DesignerToolkit.MoveBlocked", "Move blocked. {0}", "Explanation of a blocked move, with the placement error in {0}");
    public static readonly LocStr MoveMissingPrototype =
        Loc.Str("DesignerToolkit.MoveMissingPrototype", "A building prototype is missing.", "Move cannot place a building type absent from the game");
    public static readonly LocStr MoveConstructionFailed =
        Loc.Str("DesignerToolkit.MoveConstructionFailed", "The move could not be constructed.", "Fallback when destination construction fails");
    public static readonly LocStr1 MovePavementInvalid =
        Loc.Str1("DesignerToolkit.MovePavementInvalid", "Pavement cannot be placed at {0}.", "Move target coordinate in {0}");
    public static readonly LocStr1 MoveExistingDesignation =
        Loc.Str1("DesignerToolkit.MoveExistingDesignation", "A surface designation already occupies {0}.", "Move target coordinate in {0}");
    public static readonly LocStr1 MoveExistingPavement =
        Loc.Str1("DesignerToolkit.MoveExistingPavement", "Existing pavement occupies {0}.", "Move target coordinate in {0}");
    public static readonly LocStr MoveDecalOutsideMap =
        Loc.Str("DesignerToolkit.MoveDecalOutsideMap", "A decal is outside the map.", "Move target decal outside playable terrain");
    public static readonly LocStr1 MoveDecalNeedsPavement =
        Loc.Str1("DesignerToolkit.MoveDecalNeedsPavement", "A decal needs pavement at {0}.", "Move target coordinate in {0}");
    public static readonly LocStr1 MoveExistingDecal =
        Loc.Str1("DesignerToolkit.MoveExistingDecal", "An existing decal occupies {0}.", "Move target coordinate in {0}");
    public static readonly LocStr UndoCutSuccessMessage =
        Loc.Str("DesignerToolkit.UndoCutSuccessMessage", "Undo: Cut restored.", "Toast after restoring a cut selection to its original position.");
    public static readonly LocStr UndoCleanupSuccessMessage =
        Loc.Str("DesignerToolkit.UndoCleanupSuccessMessage", "Transport cleanup undone.", "Toast after undo restores a transport cleanup selection.");
    public static readonly LocStr1 UndoCleanupFailureMessage =
        Loc.Str1("DesignerToolkit.UndoCleanupFailureMessage", "Could not restore the entire cleanup selection. {0}", "Undo cleanup failure with the game's placement error in {0}.");

    public static LocStr UndoNoActionMessage =
        Loc.Str("DesignerToolkit.UndoNoActionMessage", "Undo: No placement actions to revert.", "Toast or message when undo queue is empty.");

    public static LocStr SettingsPollutionHeading =
        Loc.Str("DesignerToolkit.SettingsPollutionHeading", "POLLUTION OVERLAY", "Settings section heading for pollution overlay settings.");
    public static LocStr SettingsPollutionToggle =
        Loc.Str("DesignerToolkit.SettingsPollutionToggle", "Pollution overlay", "Settings row label for pollution overlay toggle.");
    public static LocStr SettingsPollutionToggleDescription =
        Loc.Str("DesignerToolkit.SettingsPollutionToggleDescription", "Enables/disables the in-world pollution rate overlay. Displays averages over the configured days. These values include the effects of game difficulty settings and researched pollution-reduction technologies.", "Settings row description for pollution overlay visibility.");
    public static LocStr SettingsPollutionGlow =
        Loc.Str("DesignerToolkit.SettingsPollutionGlow", "Enable heatmap glow effect", "Settings row label for pollution heatmap glow toggle.");
    public static LocStr SettingsPollutionGlowDescription =
        Loc.Str("DesignerToolkit.SettingsPollutionGlowDescription", "Cast a glowing light onto polluting entities matching their emission intensity. Disable if causing lag.", "Settings row description for pollution heatmap glow.");
    public static LocStr SettingsPollutionDaysToAverage =
        Loc.Str("DesignerToolkit.SettingsPollutionDaysToAverage", "Averaging period", "Settings row label for the days to average pollution.");
    public static LocStr SettingsPollutionDaysToAverageDescription =
        Loc.Str("DesignerToolkit.SettingsPollutionDaysToAverageDescription", "Configures the sliding window in game days [0-360] to average emissions. Setting this to 0 completely disables data collection and patches.", "Settings row description for pollution averaging period.");
    public static LocStr SettingsPollutionShowAir =
        Loc.Str("DesignerToolkit.SettingsPollutionShowAir", "Show air pollution", "Settings checkbox label for showing air pollution.");
    public static LocStr SettingsPollutionShowAirDescription =
        Loc.Str("DesignerToolkit.SettingsPollutionShowAirDescription", "Enables/disables the in-world pollution rate overlay for gaseous air emissions (smokestacks/flares).", "Settings checkbox description for showing air pollution.");
    public static LocStr SettingsPollutionShowGround =
        Loc.Str("DesignerToolkit.SettingsPollutionShowGround", "Show water pollution", "Settings checkbox label for showing water pollution.");
    public static LocStr SettingsPollutionShowGroundDescription =
        Loc.Str("DesignerToolkit.SettingsPollutionShowGroundDescription", "Enables/disables the in-world pollution rate overlay for liquid water discharges (wastewater outfalls).", "Settings checkbox description for showing water pollution.");
    public static LocStr SettingsPollutionShowSolidWaste =
        Loc.Str("DesignerToolkit.SettingsPollutionShowSolidWaste", "Show ground pollution (landfill)", "Settings checkbox label for showing ground pollution from landfill.");
    public static LocStr SettingsPollutionShowSolidWasteDescription =
        Loc.Str("DesignerToolkit.SettingsPollutionShowSolidWasteDescription", "Enables/disables the in-world pollution overlay for solid waste dumping on terrain (active landfill). Overlay labels are formatted as [Pollution(Tiles)].", "Settings checkbox description for showing ground landfill pollution.");
    public static LocStr SettingsPollutionShowVehicle =
        Loc.Str("DesignerToolkit.SettingsPollutionShowVehicle", "Show vehicle & train pollution", "Settings checkbox label for showing vehicle & train pollution.");
    public static LocStr SettingsPollutionShowVehicleDescription =
        Loc.Str("DesignerToolkit.SettingsPollutionShowVehicleDescription", "Enables/disables the in-world pollution rate overlay for vehicles and locomotives.", "Settings checkbox description for showing vehicle pollution.");
    public static LocStr SettingsPollutionShowShip =
        Loc.Str("DesignerToolkit.SettingsPollutionShowShip", "Show ship pollution", "Settings checkbox label for showing ship pollution.");
    public static LocStr SettingsPollutionShowShipDescription =
        Loc.Str("DesignerToolkit.SettingsPollutionShowShipDescription", "Enables/disables the in-world pollution rate overlay for ships. Displays the predicted pollution rate based on the current cargo route's round-trip time and fuel consumption. These values include the effects of game difficulty settings and researched pollution-reduction technologies.", "Settings checkbox description for showing ship pollution.");
    public static LocStr SettingsRadiationHeading =
        Loc.Str("DesignerToolkit.SettingsRadiationHeading", "RADIATION OVERLAY", "Settings section heading for radiation overlay settings.");
    public static LocStr SettingsRadiationToggle =
        Loc.Str("DesignerToolkit.SettingsRadiationToggle", "Radiation overlay", "Settings row label for radiation overlay toggle.");
    public static LocStr SettingsRadiationToggleDescription =
        Loc.Str("DesignerToolkit.SettingsRadiationToggleDescription", "Shows the average amount of unsafe radioactive product held by each entity at the daily sample points used by the overlay.", "Settings row description for radiation overlay visibility.");
    public static LocStr SettingsRadiationGlow =
        Loc.Str("DesignerToolkit.SettingsRadiationGlow", "Enable heatmap glow effect", "Settings row label for radiation heatmap glow toggle.");
    public static LocStr SettingsRadiationGlowDescription =
        Loc.Str("DesignerToolkit.SettingsRadiationGlowDescription", "Highlights and adds a glow to entities according to their sampled unsafe radioactive inventory. Disable if causing lag.", "Settings row description for radiation heatmap glow.");
    public static LocStr SettingsRadiationDaysToAverage =
        Loc.Str("DesignerToolkit.SettingsRadiationDaysToAverage", "Averaging period", "Settings row label for the days to average radiation.");
    public static LocStr SettingsRadiationDaysToAverageDescription =
        Loc.Str("DesignerToolkit.SettingsRadiationDaysToAverageDescription", "Configures the sliding window in game days [0-360] to average sampled unsafe radioactive inventory. Setting this to 0 disables data collection.", "Settings row description for radiation averaging period.");
    public static LocStr SettingsPlaceFolderHeading =
        Loc.Str("DesignerToolkit.SettingsPlaceFolderHeading", "PLACE FOLDER", "Settings section heading for place folder settings.");
    public static LocStr SettingsBlueprintSpacingLabel =
        Loc.Str("DesignerToolkit.SettingsBlueprintSpacingLabel", "Blueprint spacing", "Settings row label for blueprint spacing.");
    public static LocStr SettingsBlueprintSpacingDescription =
        Loc.Str("DesignerToolkit.SettingsBlueprintSpacingDescription", "Spacing (in tiles) between blueprints placed side-by-side during batch placing [0-12].", "Settings row description for blueprint spacing.");
    public static LocStr PlaceAllButton =
        Loc.Str("DesignerToolkit.PlaceAllButton", "Place all", "Button label for placing ghosts of all designs in the folder.");
    public static LocStr PlaceAllTooltip =
        Loc.Str("DesignerToolkit.PlaceAllTooltip", "Place all blueprints in this folder.", "Tooltip for placing all blueprints in a folder.");
    public static LocStr UpdateBlueprintTooltip =
        Loc.Str("DesignerToolkit.UpdateBlueprintTooltip", "Update the selected blueprint from a new area selection.", "Tooltip for updating the selected blueprint from a new area selection.");

    public static LocStr SettingsHeightFilterAll =
        Loc.Str("DesignerToolkit.SettingsHeightFilterAll", "All", "Dropdown option for all height filter layers.");
    
    public static LocStr SettingsHeightFilterControlsTooltip =
        Loc.Str("DesignerToolkit.SettingsHeightFilterControlsTooltip", "These keybinds are registered with the game's controls system and can be configured in the vanilla Settings | Controls menu.", "Tooltip noting that height filter keybinds are configured in vanilla Settings | Controls.");

    public static LocStr SettingsThroughputHeatmapNone =
        Loc.Str("DesignerToolkit.SettingsThroughputHeatmapNone", "None", "Dropdown option for no heatmap.");

    public static LocStr SettingsThroughputHeatmapRelative =
        Loc.Str("DesignerToolkit.SettingsThroughputHeatmapRelative", "Relative", "Dropdown option for relative heatmap.");

    public static LocStr SettingsThroughputHeatmapCapacity =
        Loc.Str("DesignerToolkit.SettingsThroughputHeatmapCapacity", "Capacity", "Dropdown option for capacity heatmap.");

    public static LocStr SettingsHotkeyOr =
        Loc.Str("DesignerToolkit.SettingsHotkeyOr", "or", "Word 'or' separating hotkeys.");

    public static LocStr1 GroundwaterInsightsTitle =
        Loc.Str1("DesignerToolkit.GroundwaterInsightsTitle", "Reservoir insights: {0}", "Title for reservoir rich tooltip floater where {0} is the localized product name.");
    public static LocStr GroundwaterLastYearAvgDrawLabel =
        Loc.Str("DesignerToolkit.GroundwaterLastYearAvgDrawLabel", "Last year's avg monthly draw", "Label for average monthly groundwater drawn over the past 12 months.");
    public static LocStr GroundwaterSustainableDrawLabel =
        Loc.Str("DesignerToolkit.GroundwaterSustainableDrawLabel", "Max sustainable draw", "Label for maximum sustainable monthly groundwater draw.");
    public static LocStr GroundwaterSustainableTooltip =
        Loc.Str("DesignerToolkit.GroundwaterSustainableTooltip", "Calculated steady-state monthly replenishment rate post year 10 based on the Weather difficulty setting (Rainwater yield setting affects only Rainwater Harvesters, not groundwater).", "Tooltip explaining sustainable monthly groundwater draw calculation.");
    public static LocStr GroundwaterExpectedYearlyChangeLabel =
        Loc.Str("DesignerToolkit.GroundwaterExpectedYearlyChangeLabel", "Expected yearly change", "Label for expected net reservoir level change over the next year.");
    public static LocStr GroundwaterExpectedYearsRemainingLabel =
        Loc.Str("DesignerToolkit.GroundwaterExpectedYearsRemainingLabel", "Expected years remaining", "Label for expected years until groundwater depletion.");
    public static LocStr GroundwaterYearsRemainingStable =
        Loc.Str("DesignerToolkit.GroundwaterYearsRemainingStable", "Stable", "Indicator that water level is stable or increasing.");
    public static LocStr GroundwaterYearsRemainingOver1000 =
        Loc.Str("DesignerToolkit.GroundwaterYearsRemainingOver1000", ">1000 years", "Indicator that depletion is more than 1000 years away.");
    public static LocStr GroundwaterMonthlyChartTitle =
        Loc.Str("DesignerToolkit.GroundwaterMonthlyChartTitle", "Monthly Reserve Level (1st of Month)", "Title for 12-month groundwater historical bar chart.");
    public static LocStr GroundwaterYearlyChartTitle =
        Loc.Str("DesignerToolkit.GroundwaterYearlyChartTitle", "10-Year Reserve Level (1st of Jan)", "Title for 10-year groundwater historical bar chart.");
    public static LocStr GroundwaterSafeLevelLabel =
        Loc.Str("DesignerToolkit.GroundwaterSafeLevelLabel", "Safe reserve", "Legend label for safe groundwater reserve level.");
    public static LocStr GroundwaterLowLevelLabel =
        Loc.Str("DesignerToolkit.GroundwaterLowLevelLabel", "Low reserve", "Legend label for low groundwater reserve warning level.");
    public static LocStr GroundwaterTrendFilling =
        Loc.Str("DesignerToolkit.GroundwaterTrendFilling", "Filling", "Indicator that reservoir is filling.");
    public static LocStr GroundwaterTrendEmptying =
        Loc.Str("DesignerToolkit.GroundwaterTrendEmptying", "Depleting", "Indicator that reservoir is depleting.");
    public static LocStr GroundwaterTrendBalanced =
        Loc.Str("DesignerToolkit.GroundwaterTrendBalanced", "Balanced", "Indicator that reservoir draw matches replenish.");
    public static LocStr GroundwaterTrendIdle =
        Loc.Str("DesignerToolkit.GroundwaterTrendIdle", "Idle / No draw recorded", "Indicator when no pump draw was recorded in last full month.");
    public static LocStr2 GroundwaterTrackingNotice =
        Loc.Str2("DesignerToolkit.GroundwaterTrackingNotice", "Tracking in progress ({0}/{1} months recorded)", "Notice when less than 12 months of data have been tracked since mod start.");

    public static readonly LocStr CloudSync =
        Loc.Str("DesignerToolkit.CloudSync", "Sync via Steam Cloud", "Local toggle under Player preferences.");
    public static readonly LocStr CloudSyncTip =
        Loc.Str("DesignerToolkit.CloudSyncTip", "Sync player preferences and new world defaults across PCs. BDT and AFD share one file. At the Cloud file limit, an older save may become local only. Turn off for this mod on this PC. Turning it back on takes effect at the next world load.", "Tooltip for the local Steam Cloud toggle.");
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

    public static readonly LocStr MaterialIndicator =
        Loc.Str("DesignerToolkit.MaterialsMaterialIndicator", "Show material deliveries and pickups", "Construction material indicator.");
    public static readonly LocStr MaterialIndicatorDescription =
        Loc.Str("DesignerToolkit.MaterialsMaterialIndicatorDescription", "Show assigned deliveries and pickups below the progress bar. Hover over the strip for quantities by material.", "Construction material indicator.");
    public static readonly LocStr Deliveries =
        Loc.Str("DesignerToolkit.MaterialsDeliveries", "Incoming materials", "Construction material indicator.");
    public static readonly LocStr Pickups =
        Loc.Str("DesignerToolkit.MaterialsPickups", "Material pickups", "Construction material indicator.");
    public static readonly LocStr AssignedTrucks =
        Loc.Str("DesignerToolkit.MaterialsAssignedTrucks", "Assigned trucks", "Construction material indicator.");
    public static readonly LocStr Material =
        Loc.Str("DesignerToolkit.MaterialsMaterial", "Material", "Construction material indicator.");
    public static readonly LocStr Delivered =
        Loc.Str("DesignerToolkit.MaterialsDelivered", "Delivered", "Construction material indicator.");
    public static readonly LocStr Collected =
        Loc.Str("DesignerToolkit.MaterialsCollected", "Collected", "Construction material indicator.");
    public static readonly LocStr Incoming =
        Loc.Str("DesignerToolkit.MaterialsIncoming", "Incoming", "Construction material indicator.");
    public static readonly LocStr Assigned =
        Loc.Str("DesignerToolkit.MaterialsAssigned", "Assigned", "Construction material indicator.");
    public static readonly LocStr Pending =
        Loc.Str("DesignerToolkit.MaterialsPending", "Pending", "Construction materials still waiting for a truck reservation.");
    public static readonly LocStr Awaiting =
        Loc.Str("DesignerToolkit.MaterialsAwaiting", "Unassigned", "Construction material indicator.");
}

