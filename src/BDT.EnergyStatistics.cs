// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Mafi;
using Mafi.Core.Entities;
using Mafi.Core.Factory.ElectricPower;
using Mafi.Core.Prototypes;
using Mafi.Core.Syncers;
using Mafi.Localization;
using Mafi.Unity.Ui.Statistics;
using Mafi.Unity.UiToolkit;
using Mafi.Unity.UiToolkit.Component;
using Mafi.Unity.UiToolkit.Library;
using Mafi.Base.Prototypes.Machines.PowerGenerators;
using CoI.AutoHelpers.Logging;
using UnityEngine;
using L = CoIDesignerToolkit.BdtLocalization;

namespace CoIDesignerToolkit;

// Only modify the electricity production breakdown. Vanilla pools its legend
// rows and reuses them in consumption, so bind the producer on every Values call.
internal static class EnergyStatistics
{
    internal static ProtosDb? Database;
    private static readonly ModLogger Log = new("BDT.EnergyUI");
    private static readonly ConditionalWeakTable<StatisticsEntityRow, ProducerAction> Actions = new();
    private static StatisticsView? host;
    private static ElectricityStatisticsTab? tab;
    private static ButtonText? entry;
    private static EnergyPanel? panel;

    internal static void Reset()
    {
        Database = null;
        panel = null;
        host = null;
        tab = null;
        entry = null;
    }

    internal static void Install(Harmony harmony)
    {
        try
        {
            var breakdown = AccessTools.Inner(typeof(ElectricityStatisticsTab), "BreakdownView");
            HarmonyMethod Hook(string name) => new(typeof(EnergyStatistics), name);
            harmony.Patch(AccessTools.Method(breakdown, "ShowConsumption"), postfix: Hook(nameof(Switch)));
            harmony.Patch(AccessTools.Method(breakdown, "OnRemoveView"), prefix: Hook(nameof(Removing)));
            harmony.Patch(AccessTools.Method(typeof(StatisticsEntityRow), "setEntityValues"), prefix: Hook(nameof(Recycle)));
            var values = typeof(StatisticsEntityRow).GetMethods().Single(m => m.Name == "Values" &&
                m.GetParameters()[0].ParameterType == typeof(ElectricityManager.ProductionPerProto));
            harmony.Patch(values, postfix: Hook(nameof(Bind)));
            Log.Info("Production navigation installed");
        }
        catch (Exception e) { Log.Warning($"Energy navigation unavailable: {e}"); }
    }

    private static void Switch(StatisticsView __instance, bool __0, Row ___m_viewSelector,
        ElectricityStatisticsTab ___m_electricityTab)
    {
        if (host != __instance)
        {
            host = __instance;
            tab = ___m_electricityTab;
            entry = new ButtonText(Button.ToggleGroup, L.EnergyTitle.AsFormatted, () => Open(null));
            ___m_viewSelector.Add(entry);
        }
        entry!.Visible(!__0);
        if (panel != null) Close();
    }

    private static void Removing(StatisticsView __instance)
    {
        if (host != __instance || panel == null) return;
        panel.RemoveFromHierarchy();
        panel = null;
    }

    private static void Open(IEntityProto? generator)
    {
        if (host == null || tab == null || panel != null) return;
        var next = new EnergyPanel(generator, Close);
        // Let vanilla deregister the chart updater and remove the All search box.
        host.OnRemoveView();
        panel = next;
        host.Add(next);
        tab.SetSecondaryNavigation(next.Navigation);
    }

    private static void Close()
    {
        if (host == null || panel == null) return;
        Removing(host);
        host.OnAddView();
    }

    private sealed class ProducerAction
    {
        internal readonly ButtonText Button;
        internal IEntityProto? Producer;
        internal ProducerAction(StatisticsEntityRow row)
        {
            Button = new ButtonText(L.EnergySources.AsFormatted, () => Open(Producer));
            row[0].Add(Button.Compact().MarginLeft(1.pt()).Tooltip(L.EnergyTitle.AsFormatted));
        }
    }

    private static void Recycle(StatisticsEntityRow __instance)
    {
        if (Actions.TryGetValue(__instance, out var item)) item.Button.Hide();
    }

    private static void Bind(StatisticsEntityRow __instance, ElectricityManager.ProductionPerProto __0,
        Action<IEntityProto>? __3)
    {
        if (host == null || __3?.Target != host) return;
        var item = Actions.GetValue(__instance, row => new ProducerAction(row));
        item.Producer = __0.ProducerProto;
        item.Button.Visible(true);
    }
}
