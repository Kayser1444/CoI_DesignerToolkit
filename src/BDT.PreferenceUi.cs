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

    private enum Page { Player, World, Defaults }

    public static void RegisterTabs()
    {
        Add(Page.Player, L.Player, 100);
        Add(Page.World, L.World, 101);
        Add(Page.Defaults, L.Defaults, 102);

        void Add(Page page, LocStr title, int order) =>
            ModSettings.RegisterTab(new ModSettingsTab("designer-toolkit", L.ModName.AsFormatted,
                title.AsFormatted, order, () => BuildPage(page), SETTINGS_TAB_ICON_ASSET, tabId: page.ToString(),
                destination: page == Page.World ? SettingsDestination.World : SettingsDestination.Preferences));
    }

    private static bool Includes(Page page, Setting item) => page switch
    {
        Page.Player => item.Scope == Scope.Player,
        Page.World => item.Scope == Scope.World,
        _ => item.Scope != Scope.Player
    };

    private static object Target(Page page, Setting item) =>
        page == Page.World ? item.Preferred : item.Factory;

    private static object ValueOnPage(Page page, Setting item) =>
        page == Page.Defaults ? item.Preferred : item.Current();

    private static bool Restricted(Page page, Setting item) =>
        page == Page.World && item.Key == "instant_build_mode" && !IsSandbox;

    private static bool CanReset(Page page, Setting item) =>
        !Restricted(page, item) && !Equals(ValueOnPage(page, item), Target(page, item));

    private static bool HasChanges(Page page)
    {
        foreach (var item in s_settings)
            if (Includes(page, item) && CanReset(page, item)) return true;
        return false;
    }

    private static void Apply(Page page, Setting item, object value)
    {
        if (!item.Valid(value)) return;
        if (page == Page.Defaults)
            item.Preferred = value;
        else if (!Equals(item.Current(), value))
            item.Change(value);

        if (page != Page.World)
            s_preferences.Set(item.Key, page == Page.Defaults, value, item.Factory);
    }

    private static UiComponent BuildPage(Page page)
    {
        var root = new Column(SETTINGS_OPTIONS_GAP).AlignItemsStretch()
            .PaddingLeft(SETTINGS_SECTION_INDENT).Width(100.Percent());
        if (page == Page.Player)
            root.Add(new Toggle(standalone: true).Label(L.CloudSync.AsFormatted)
                .Value(s_preferences.CloudEnabled).OnValueChanged(s_preferences.SetCloudEnabled)
                .Tooltip(L.CloudSyncTip.AsFormatted));
        LocStr? lastHeading = null;
        foreach (var item in s_settings)
        {
            if (!Includes(page, item)) continue;
            if (!Equals(lastHeading, item.Heading))
            {
                lastHeading = item.Heading;
                root.Add(new Title(item.Heading.AsFormatted).MarginTop(4.pt()).MarginLeft(-SETTINGS_SECTION_INDENT));
            }
            root.Add(BuildSettingRow(page, item));
        }

        var restore = PreferenceUi.ConfirmReset(L.SettingsRestoreDefaults.AsFormatted, L.ConfirmReset.AsFormatted,
            L.Cancel.AsFormatted, () =>
            {
                foreach (var item in s_settings)
                    if (Includes(page, item) && CanReset(page, item)) Apply(page, item, Target(page, item));
                if (page == Page.Player) RememberFolder("");
                s_preferences.Flush();
            });
        var actions = new Row(2.pt()).AlignItemsCenter().JustifyItemsSpaceBetween();
        root.Add(actions);
        actions.Add(restore.NoShrink().Enabled(HasChanges(page)));
        root.Observe(() => HasChanges(page)).Do(changed => restore.Enabled(changed));
        if (page == Page.World)
        {
            var status = new Label(LocStrFormatted.Empty);
            actions.Add(new ButtonText(Button.Primary, L.SaveDefaults.AsFormatted, () =>
            {
                // Startup-only fields have their own editor. Never copy transient orders or entity state.
                foreach (var item in s_settings)
                    if (item.Scope == Scope.World) Apply(Page.Defaults, item, item.Current());
                s_preferences.Flush();
                status.Value(L.SavedDefaults.AsFormatted);
            }).Compact().FlexShrink(1f).TextOverflow(TextOverflow.Wrap));
            root.Add(status.AlignSelfEnd());
        }
        return root;
    }

    private static Row BuildSettingRow(Page page, Setting item)
    {
        object Get() => ValueOnPage(page, item);
        void Set(object value)
        {
            Apply(page, item, value);
            s_preferences.Flush();
        }

        var row = new Row(2.pt()).AlignItemsCenter().PaddingRight(SETTINGS_RESET_MARGIN);
        bool restricted = Restricted(page, item);
        row.Tooltip(restricted ? L.SettingsInstantBuildModeSandboxOnly.AsFormatted : item.Description.AsFormatted);
        if (item.Factory is bool)
        {
            row.MinHeight(26.px());
            var toggle = new Toggle(standalone: true).Label(item.Label.AsFormatted)
                .Value((bool)Get()).OnValueChanged(b => Set(b));
            row.Observe(() => (bool)Get()).Do(b => toggle.Value(b));
            if (item.Key == "throughput_colorblind_mode")
                row.Observe(() => ThroughputHeatmapMode != ThroughputHeatmapMode.None).Do(on => toggle.Enabled(on));
            row.Add(toggle);
        }
        else row.Add(new Label(item.Label.AsFormatted));

        if (page != Page.Defaults)
        {
            switch (item.Key)
            {
                case "throughput_overlay_enabled": AddHotkeyBadges(row, HotkeysRegistry.ThroughputOverlayToggle); break;
                case "pollution_overlay_enabled": AddHotkeyBadges(row, HotkeysRegistry.PollutionOverlayToggle); break;
                case "radiation_overlay_enabled": AddHotkeyBadges(row, HotkeysRegistry.RadiationOverlayToggle); break;
                case "snap_to_present": AddHotkeyBadges(row, HotkeysRegistry.SnapToPresent); break;
                case "layout_box_mode_enabled": AddHotkeyBadges(row, HotkeysRegistry.LayoutBoxModeToggle); break;
                case "height_filter_max_visible_level":
                    AddDualHotkeyBadges(row, HotkeysRegistry.HeightFilterHideLayer, HotkeysRegistry.HeightFilterShowLayer);
                    break;
                case "height_filter_transport_visibility":
                    AddDualHotkeyBadges(row, HotkeysRegistry.HeightFilterTransportVisibilityLow, HotkeysRegistry.HeightFilterTransportVisibilityHigh);
                    break;
            }
        }
        row.Add(new UiComponent().FlexGrow(1f));
        if (item.Factory is string)
        {
            var input = new TextField().CharLimit(item.Key == "recycle_bin_folder_name" ? 60 : 100)
                .Text((string)Get()).Width(SETTINGS_CONTROL_WIDTH);
            input.OnEditEnd(text =>
            {
                if (item.Valid(text)) Set(text);
                input.MarkAsError(!item.Valid(text), L.Invalid.AsFormatted);
            });
            row.Observe(() => (string)Get()).Do(text => { input.Text(text); input.MarkAsError(false); });
            row.Add(input);
        }
        else if (item.Factory is int)
        {
            if (item.Key is not ("blueprint_spacing" or "nudge_shift_step" or "nudge_ctrl_step")
                && !item.Key.EndsWith("_days_to_average", StringComparison.Ordinal))
            {
                var options = new List<int>();
                for (int i = item.Min; i <= item.Max; i++) options.Add(i);
                var dropdown = new Dropdown<int>((value, index, open) => item.Key switch
                {
                    "height_filter_transport_visibility" => TransportVisibilityDropdownOption((HeightFilterTransportVisibility)value, index, open),
                    "height_filter_pillar_visibility" => PillarVisibilityDropdownOption((HeightFilterPillarVisibility)value, index, open),
                    _ => new Label(Display(item, value))
                }).SetOptions(options).SetValue((int)Get()).OnValueChanged((n, _) => Set(n));
                row.Observe(() => (int)Get()).Do(n => dropdown.SetValue(n));
                row.Add(dropdown.Width(item.Key == "ruler_numbers" ? 205.px() : SETTINGS_CONTROL_WIDTH));
            }
            else row.Add(NumberControl(item, () => (int)Get(), n => Set(n)));
        }

        // Keep the arrow out of the flex layout, including the row's height calculation.
        var margin = new Row().AbsolutePosition(top: 0.px(), right: 0.px(), bottom: 0.px())
            .Width(SETTINGS_RESET_MARGIN).AlignItemsCenter().JustifyItemsCenter();
        row.Add(margin);
        PreferenceUi.AddReset(margin, () => CanReset(page, item),
            () => new LocStrFormatted(L.ResetValue.TranslatedString + "\n" + Display(item, Target(page, item)).Value),
            () => Set(Target(page, item)));
        if (restricted) row.Enabled(false);
        return row;
    }

    private static LocStrFormatted Display(Setting item, object value) => item.Key switch
    {
        "markdown_table_language" => LanguageLabel((MarkdownTableLanguage)(int)value),
        "markdown_number_format" => NumberFormatLabel((MarkdownNumberFormat)(int)value),
        "throughput_heatmap_mode" => HeatmapLabel((ThroughputHeatmapMode)(int)value),
        "ruler_numbers" => ((RulerNumberMode)(int)value) switch
        {
            RulerNumberMode.Center => L.RulerCenter.AsFormatted,
            RulerNumberMode.Inclusive => L.RulerInclusive.AsFormatted,
            _ => L.Off.AsFormatted
        },
        "extra_direction_markers" => ((DirectionMarkerMode)(int)value) switch
        {
            DirectionMarkerMode.None => L.SettingsMarkersNone.AsFormatted,
            DirectionMarkerMode.All => L.SettingsMarkersAll.AsFormatted,
            _ => L.SettingsMarkersGhosts.AsFormatted
        },
        "height_filter_transport_visibility" => GetTransportVisibilityOption((HeightFilterTransportVisibility)(int)value).Label,
        "height_filter_pillar_visibility" => PillarVisibilityLabel((HeightFilterPillarVisibility)(int)value),
        "height_filter_max_visible_level" when (int)value == 6 => L.SettingsHeightFilterAll.AsFormatted,
        _ when value is bool flag => (flag ? L.On : L.Off).AsFormatted,
        _ when value is string text && text.Length == 0 => L.Blank.AsFormatted,
        _ => new LocStrFormatted(value.ToString())
    };

    private static Row NumberControl(Setting item, Func<int> getNumber, Action<int> setNumber)
    {
        var minusButton = new ButtonIcon(Button.General, "Assets/Unity/UserInterface/General/Minus128.png")
            .Compact().IconSize(14.px());
        var plusButton = new ButtonIcon(Button.General, "Assets/Unity/UserInterface/General/Plus128.png")
            .Compact().IconSize(14.px());
        var input = new TextField()
            .Class(Cls.displayFont, Cls.displayBg)
            .Width(45.px())
            .Text(getNumber().ToString());
        UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.TextElement>(input.Element).style.unityTextAlign = TextAnchor.MiddleRight;

        void UpdateNumber(int days)
        {
            setNumber(Math.Max(item.Min, Math.Min(item.Max, days)));
            input.Text(getNumber().ToString());
        }

        void AdjustNumber(int direction)
        {
            if (!int.TryParse(input.GetText(), out int current))
                return;

            int step = 1;
            if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) step = 10;
            else if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) step = 5;

            UpdateNumber((int)Math.Max(item.Min, Math.Min(item.Max, (long)current + direction * step)));
        }

        input.OnValueChanged(text =>
        {
            if (int.TryParse(text, out int days))
                UpdateNumber(days);
            else
                input.Text(getNumber().ToString());
        }, true);
        minusButton.OnClick(() => AdjustNumber(-1), allowKeyPresses: true);
        plusButton.OnClick(() => AdjustNumber(1), allowKeyPresses: true);

        var controls = new Row(2.pt()).AlignItemsCenter();
        controls.Add(minusButton);
        controls.Add(input);
        controls.Add(plusButton);
        controls.Observe(getNumber).Do(value => input.Text(value.ToString()));
        return controls;
    }

    private static void AddDualHotkeyBadges(Row row, KeyBindings first, KeyBindings second)
    {
        AddHotkeyBadges(row, first);
        row.Add(new Label("/".AsLoc())
            .Color(Mafi.Unity.UiToolkit.Theme.InactiveColor)
            .MarginLeft(3.pt()));
        AddHotkeyBadges(row, second, marginLeft: 3.pt());
    }

    private static void AddHotkeyBadges(Row row, KeyBindings bindings, Px? marginLeft = null)
    {
        Px primaryMargin = marginLeft ?? 6.pt();
        if (!bindings.Primary.IsEmpty)
        {
            row.Add(new KeyBindUi().SetKeys(
                bindings.Primary.GetDisplayKeys()).MarginLeft(primaryMargin));
        }
        if (!bindings.Primary.IsEmpty && !bindings.Secondary.IsEmpty)
        {
            row.Add(new Label(BdtLocalization.SettingsHotkeyOr.AsFormatted)
                .Color(Mafi.Unity.UiToolkit.Theme.InactiveColor)
                .MarginLeft(4.pt()));
        }
        if (!bindings.Secondary.IsEmpty)
        {
            row.Add(new KeyBindUi().SetKeys(
                bindings.Secondary.GetDisplayKeys()).MarginLeft(4.pt()));
        }
    }

    private static LocStrFormatted HeatmapLabel(ThroughputHeatmapMode mode)
    {
        switch (mode)
        {
            case ThroughputHeatmapMode.Relative:
                return BdtLocalization.SettingsThroughputHeatmapRelative.AsFormatted;
            case ThroughputHeatmapMode.Capacity:
                return BdtLocalization.SettingsThroughputHeatmapCapacity.AsFormatted;
            default:
                return BdtLocalization.SettingsThroughputHeatmapNone.AsFormatted;
        }
    }

    private static LocStrFormatted LanguageLabel(MarkdownTableLanguage language)
    {
        switch (language)
        {
            case MarkdownTableLanguage.Local:
                return BdtLocalization.SettingsLanguageLocal.AsFormatted;
            case MarkdownTableLanguage.Both:
                return BdtLocalization.SettingsLanguageBoth.AsFormatted;
            case MarkdownTableLanguage.Hybrid:
                return BdtLocalization.SettingsLanguageHybrid.AsFormatted;
            default:
                return BdtLocalization.SettingsLanguageEnglish.AsFormatted;
        }
    }

    private static LocStrFormatted NumberFormatLabel(MarkdownNumberFormat numberFormat)
    {
        switch (numberFormat)
        {
            case MarkdownNumberFormat.English:
                return BdtLocalization.SettingsNumberFormatEnglish.AsFormatted;
            case MarkdownNumberFormat.Local:
                return BdtLocalization.SettingsNumberFormatLocal.AsFormatted;
            default:
                return BdtLocalization.SettingsNumberFormatAuto.AsFormatted;
        }
    }

    private sealed class TransportVisibilityOption
    {
        public readonly HeightFilterTransportVisibility Mode;
        public readonly LocStrFormatted Label;
        public readonly LocStrFormatted Tooltip;

        public TransportVisibilityOption(
            HeightFilterTransportVisibility mode,
            LocStrFormatted label,
            LocStrFormatted tooltip)
        {
            Mode = mode;
            Label = label;
            Tooltip = tooltip;
        }
    }

    private static readonly TransportVisibilityOption[] s_transportVisibilityOptions =
    {
        new TransportVisibilityOption(
            HeightFilterTransportVisibility.Low,
            BdtLocalization.SettingsHeightFilterTransportVisibilityLow.AsFormatted,
            BdtLocalization.SettingsHeightFilterTransportVisibilityLowTooltip.AsFormatted),
        new TransportVisibilityOption(
            HeightFilterTransportVisibility.Medium,
            BdtLocalization.SettingsHeightFilterTransportVisibilityMedium.AsFormatted,
            BdtLocalization.SettingsHeightFilterTransportVisibilityMediumTooltip.AsFormatted),
        new TransportVisibilityOption(
            HeightFilterTransportVisibility.High,
            BdtLocalization.SettingsHeightFilterTransportVisibilityHigh.AsFormatted,
            BdtLocalization.SettingsHeightFilterTransportVisibilityHighTooltip.AsFormatted),
    };

    private static TransportVisibilityOption GetTransportVisibilityOption(
        HeightFilterTransportVisibility mode)
    {
        int index = (int)mode;
        if (index < 0 || index >= s_transportVisibilityOptions.Length)
            index = (int)HeightFilterTransportVisibility.Medium;

        return s_transportVisibilityOptions[index];
    }

    private static UiComponent TransportVisibilityDropdownOption(
        HeightFilterTransportVisibility mode,
        int index,
        bool isInDropdown)
    {
        TransportVisibilityOption option = GetTransportVisibilityOption(mode);
        var label = new Label(option.Label);
        label.Tooltip(option.Tooltip);
        return label;
    }

    private static UiComponent PillarVisibilityDropdownOption(
        HeightFilterPillarVisibility mode,
        int index,
        bool isInDropdown)
    {
        var label = new Label(PillarVisibilityLabel(mode));
        label.Tooltip(PillarVisibilityTooltip(mode));
        return label;
    }

    private static LocStrFormatted PillarVisibilityLabel(HeightFilterPillarVisibility mode)
    {
        switch (mode)
        {
            case HeightFilterPillarVisibility.Attached:
                return BdtLocalization.SettingsHeightFilterPillarVisibilityAttached.AsFormatted;
            case HeightFilterPillarVisibility.Top:
                return BdtLocalization.SettingsHeightFilterPillarVisibilityTop.AsFormatted;
            case HeightFilterPillarVisibility.Off:
                return BdtLocalization.SettingsHeightFilterPillarVisibilityOff.AsFormatted;
            default:
                return BdtLocalization.SettingsHeightFilterPillarVisibilityDetached.AsFormatted;
        }
    }

    private static LocStrFormatted PillarVisibilityTooltip(HeightFilterPillarVisibility mode)
    {
        switch (mode)
        {
            case HeightFilterPillarVisibility.Attached:
                return BdtLocalization.SettingsHeightFilterPillarVisibilityAttachedTooltip.AsFormatted;
            case HeightFilterPillarVisibility.Top:
                return BdtLocalization.SettingsHeightFilterPillarVisibilityTopTooltip.AsFormatted;
            case HeightFilterPillarVisibility.Off:
                return BdtLocalization.SettingsHeightFilterPillarVisibilityOffTooltip.AsFormatted;
            default:
                return BdtLocalization.SettingsHeightFilterPillarVisibilityDetachedTooltip.AsFormatted;
        }
    }
}
