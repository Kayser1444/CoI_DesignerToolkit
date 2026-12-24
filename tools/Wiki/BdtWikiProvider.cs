// Copyright (c) 2026 Kayser1444. Licensed under the MIT License.
// Only the isolated wiki build targets the 0.8.9 wiki API.
using System.Collections.Generic;
using Mafi;
using Mafi.Core.Wiki;
using Mafi.Localization;

namespace CoIDesignerToolkit;

[GlobalDependency(RegistrationMode.AsAllInterfaces)]
internal sealed partial class BdtWikiProvider : WikiProvider
{
    private const string Prefix = "DesignerToolkit.";
    private const string SettingKind = Prefix + "setting";

    public override void Register(WikiRegistrar wiki)
    {
        var settings = wiki.Items(SettingKind, "Setting", "Settings", Settings, s => s.Item)
            .Treatment(WikiTreatment.Rows);
        settings.Field("settingDescription", "Description", s => s.Item.Description);
        settings.Field("factoryDefault", "Factory default", s => s.Default);
        settings.Field("scope", "Applies to", s => s.Scope);

        var features = wiki.Items(Prefix + "feature", "Feature", "Features", Features, f => f.Item)
            .Treatment(WikiTreatment.Page);
        features.Raw("settings", "Related settings", WikiType.REFERENCES,
            (f, _) => References(f.Settings)).TargetKind(SettingKind);
        features.Raw("shortcuts", "Key bindings", WikiType.REFERENCES,
            (f, _) => References(f.Shortcuts)).TargetKind("keyBinding");
    }

    private static WikiJsonArray? References(string[] ids)
    {
        if (ids.Length == 0) return null;
        var refs = new WikiJsonArray();
        foreach (var id in ids) refs.Add(id);
        return refs;
    }

    private sealed class Setting
    {
        internal readonly WikiItem Item;
        internal readonly LocStr Default, Scope;
        internal Setting(string id, LocStr name, LocStr description, LocStr value, LocStr scope)
        {
            Item = new WikiItem(id, name, description);
            Default = value;
            Scope = scope;
        }
    }

    private sealed class Feature
    {
        internal readonly WikiItem Item;
        internal readonly string[] Settings, Shortcuts;
        internal Feature(string id, LocStr name, LocStr description, string[] settings, string[] shortcuts)
        {
            Item = new WikiItem(id, name, description);
            Settings = settings;
            Shortcuts = shortcuts;
        }
    }
}
