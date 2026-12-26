// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Mafi;
using Mafi.Base.Prototypes.Machines.PowerGenerators;
using Mafi.Core.Console;
using Mafi.Core.Entities;
using Mafi.Core.Factory.ElectricPower;
using Mafi.Unity.Ui.Statistics;
using Mafi.Unity.UiToolkit.Library;

namespace CoIDesignerToolkit;

internal sealed partial class RegressionFixture
{
    [ConsoleCommand(true, true, "Energy statistics on disposable paused Baseline.", "bdt_energy_ui")]
    private void EnergyUi() => Begin(ExerciseEnergyUi());

    [ConsoleCommand(true, true, "Verify restored energy history in disposable save.", "bdt_energy_restored")]
    private void EnergyRestored() => Begin(CheckRestored());

    [ConsoleCommand(true, true, "Save the disposable energy UI fixture under a unique name.", "bdt_energy_save")]
    private void SaveEnergy()
    {
        Require(DesignerToolkitSettings.IsSandbox && started && EnergyPilot.HistoryForSync!.Average(1).Values.Sum() == 8000, "Expected UI fixture");
        string name = "BDT-energy-" + Guid.NewGuid().ToString("N");
        resolver.Resolve<Mafi.Core.SaveGame.ISaveManager>().RequestGameSave(name);
        log.Info("Energy save " + name);
    }

    private IEnumerator<int> CheckRestored()
    {
        var history = EnergyPilot.HistoryForSync!;
        foreach (int window in new[] { 1, EnergyHistory.Week, EnergyHistory.Month })
            Require(history.UsesSnapshot(window) && history.Average(window).Values.Sum() == 8000, "Restored " + window);
        log.Info("PASS energy restored");
        yield break;
    }

    private IEnumerator<int> ExerciseEnergyUi()
    {
        static void Click(object button) => ((Option<Action>)AccessTools.Field(typeof(Button), "m_onClick").GetValue(button)).Value();
        static T Field<T>(object instance, string name) => (T)AccessTools.Field(instance.GetType(), name).GetValue(instance);
        static T State<T>(string name) => (T)AccessTools.Field(typeof(EnergyStatistics), name).GetValue(null);
        static EnergyPanel Panel() => State<EnergyPanel>("panel");
        static double Total() => Field<EnergyBreakdown.Result>(Panel(), "data").Total;
        static void Capture(string name) => UnityEngine.ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Captain of Industry", "Mods",
            "DesignerToolkit", "obj", name + ".png"), 1);

        stage = "energy production";
        var history = EnergyPilot.HistoryForSync!;
        var mix = history.Current["PowerGeneratorT1"] = new EnergyMix();
        mix.Add(new Origin("Nuclear", "NuclearReactor", "TurbineLowPress"), 3000);
        mix.Add(new Origin("Combustion", Mafi.Base.Ids.Products.Coal.Value, "TurbineHighPress"), 800);
        mix.Add(new Origin("Combustion", Mafi.Base.Ids.Products.HeavyOil.Value, "TurbineHighPress"), 1200);
        mix.Add(new Origin("Energy recovery", "ExhaustScrubber", "TurbineLowPress"), 1000);
        (history.Current["SolarPanel"] = new EnergyMix()).Add(new Origin("Solar", "SolarPanel"), 2000);
        history.Complete();
        var controller = resolver.Resolve<StatisticsWindow.Controller>();
        controller.OpenAndShowElectricityStats();
        yield return 10;
        var window = AccessTools.Property(controller.GetType(), "Window").GetValue(controller);
        var tab = Field<ElectricityStatisticsTab>(window, "m_electricityTab");
        var buttons = tab[0][0][2];
        Click(buttons[2]);
        yield return 8;
        stage = "island";
        Click(State<ButtonText>("entry"));
        yield return 12;
        Require(Total() == 8000, "Island total " + Total());
        Capture("island");
        yield return 15;
        Click(Panel().Navigation[0]);
        yield return 15;
        stage = "generator";
        var host = State<StatisticsView>("host");
        var callback = (Action<IEntityProto>)Delegate.CreateDelegate(typeof(Action<IEntityProto>), host, "FocusEntity");
        var proto = EnergyStatistics.Database!.All<ElectricityGeneratorFromMechPowerProto>().Single(x => x.Id.Value == "PowerGeneratorT1");
        var row = new StatisticsEntityRow();
        row.Values(new ElectricityManager.ProductionPerProto(proto, default!), historyCallback: callback);
        Click(row[0][3]);
        yield return 10;
        Require(Total() == 6000, "Generator total " + Total());
        Click(Panel()[0][0][1]);
        yield return 15;
        Require(Field<EnergyBreakdown.Result>(Panel(), "data").Rows.Count == 2, "Turbine groups");
        Click(Panel()[0][3][1]);
        yield return 10;
        Require(Field<int>(Panel(), "sampledPeriod") == EnergyHistory.Week, "Period change");
        Capture("generator");
        yield return 15;
        Click(Field<ScrollColumn>(Panel(), "legend")[0]);
        yield return 15;
        Require(Total() == 4000, "LP total");
        Click(Panel()[1][0]);
        yield return 6;
        Require(Total() == 6000, "Generator breadcrumb");
        Click(Field<ScrollColumn>(Panel(), "legend")[1]);
        yield return 5;
        Click(Field<ScrollColumn>(Panel(), "legend")[0]);
        yield return 8;
        Require(Total() == 2000, "Fuel breakdown");
        Capture("fuels");
        yield return 15;
        Click(Panel()[1][2]);
        yield return 6;
        Capture("single-source");
        yield return 12;
        Require(Field<EnergyBreakdown.Result>(Panel(), "data").Rows.Single().Key == "Combustion", "Turbine breadcrumb");
        Click(buttons[1]);
        yield return 15;
        Require(Panel() == null, "Consumption retained production panel");
        log.Info("PASS energy UI");
    }
}
