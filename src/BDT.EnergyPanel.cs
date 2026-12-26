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
using Mafi.Unity.Ui.Library.Charts;
using UnityEngine.UIElements;
using Column = Mafi.Unity.UiToolkit.Library.Column;
using Label = Mafi.Unity.UiToolkit.Library.Label;
using Button = Mafi.Unity.UiToolkit.Library.Button;

internal sealed class EnergyPanel : Column
{
    internal readonly Row Navigation = new(2.pt());
    private readonly EnergyBreakdown filter = new();
    private readonly Action close;
    private readonly Row trail = new(1.pt());
    private readonly Label heading = new(), coverage = new(), total = new(), caption = new();
    private readonly ScrollColumn legend = new();
    private readonly Column chart = new();
    private readonly List<LegendItem> items = new();
    private EnergyBreakdown.Result data = new();
    private Dictionary<(string Generator, Origin Origin), double> readings = new();
    private int period = 1, sampledPeriod, tick = -1;
    private string? hover;

    internal EnergyPanel(IEntityProto? generator, Action close)
    {
        this.close = close;
        filter.Generator = generator?.Id.Value;
        this.FlexGrow(1f).AlignSelfStretch().AlignItemsStretch();
        Navigation.Add(new ButtonText(("‹  " + L.EnergyBack.TranslatedString).AsLoc(), Back),
            new Label(L.EnergyTitle.AsFormatted).FontBold());
        var controls = new Row(2.pt()).AlignSelfStretch().AlignItemsCenter().NoShrink().MarginBottom(2.pt());
        if (generator != null && typeof(ElectricityGeneratorFromMechPower).IsAssignableFrom(generator.EntityType))
        {
            var modes = new ToggleButtonGroupRow();
            void Mode(bool turbine, LocStr text) => modes.Add(new ButtonText(Button.ToggleGroup, text.AsFormatted, () =>
            {
                filter.GroupBy(turbine);
                RebuildTrail();
                Render();
            }).ObserveSelected(() => filter.ByTurbine == turbine));
            Mode(false, L.EnergySource);
            Mode(true, L.EnergyType);
            controls.Add(modes);
        }
        var windows = new ToggleButtonGroupRow();
        void Window(int n, LocStr text) => windows.Add(new ButtonText(Button.ToggleGroup, text.AsFormatted,
            () => { period = n; Sample(); }).ObserveSelected(() => period == n));
        Window(1, L.EnergyCurrent);
        Window(EnergyHistory.Week, L.EnergyWeek);
        Window(EnergyHistory.Month, L.EnergyMonth);
        controls.Add(new UiComponent().FlexGrow(1f), coverage, windows);
        Add(controls, trail.AlignItemsCenter().NoShrink().MarginBottom(2.pt()));
        RebuildTrail();
        legend.FlexBasis(42.Percent()).AlignSelfStretch().FlexGrow(0f);
        chart.FlexGrow(1f).AlignSelfStretch().JustifyItemsCenter().AlignItemsCenter();
        chart.Add(caption.TextCenterMiddle(), total.TextCenterMiddle().FontBold());
        chart.RootElement.generateVisualContent += Paint;
        chart.OnMouseMove(e => Highlight(Hit(e.localMousePosition)));
        chart.OnMouseLeave(_ => Highlight(null));
        chart.OnClick(e => { if (e.button == 0 && Hit(e.localPosition) is string key) Drill(key); });
        var area = new PieChartArea();
        area.Add(chart);
        var body = new Row(3.pt()).FlexGrow(1f).AlignSelfStretch();
        body.Add(legend, area);
        Add(body);
        this.DoOnSyncPeriodically(Sample);
    }

    private void Sample()
    {
        var source = EnergyPilot.HistoryForSync;
        int now = source?.Ticks ?? 0;
        if (sampledPeriod == period && now == tick) return;
        tick = now;
        sampledPeriod = period;
        readings = source?.Average(period) ?? new();
        coverage.Value(period > 1 && tick < period
            ? (source?.UsesSnapshot(period) == true ? L.EnergyRestored : L.EnergyCoverage).Format((tick / 20d).ToString("0.##"), (period / 20).ToString())
            : LocStrFormatted.Empty);
        Render();
    }

    private void Back()
    {
        if (filter.Back()) { RebuildTrail(); Render(); }
        else close();
    }

    private void Drill(string key)
    {
        if (!filter.CanOpen(key)) return;
        filter.Drill(key, data.Hidden);
        RebuildTrail();
        Render();
    }

    private static IProto? Lookup(string key)
    {
        if (key == EnergyBreakdown.Remaining || key.Length == 0) return null;
        var db = EnergyStatistics.Database;
        return db != null && db.TryGetProto<IProto>(new Proto.ID(key), out var proto) ? proto : null;
    }

    private void RebuildTrail()
    {
        trail.Clear();
        void AddLevel(string title, int depth)
        {
            trail.Add(new ButtonText(Button.Area, title.AsLoc(), () =>
            {
                filter.ReturnTo(depth);
                RebuildTrail();
                Render();
            }).Compact(), new Label("›".AsLoc()));
        }
        AddLevel(filter.Generator == null ? L.EnergyTitle.TranslatedString : NameOf(filter.Generator), 0);
        for (int i = 0; i < filter.Path.Count; i++) AddLevel(NameOf(filter.Path[i]), i + 1);
        trail.Add(heading.FontBold());
    }

    private static string NameOf(string id)
    {
        switch (id)
        {
            case "Unknown": return L.EnergyUnknown.TranslatedString;
            case "Other": return L.EnergyOther.TranslatedString;
            case "Nuclear": return L.EnergyNuclear.TranslatedString;
            case "Combustion": return L.EnergyCombustion.TranslatedString;
            case "Energy recovery": return L.EnergyRecovery.TranslatedString;
            case "Solar": return L.EnergySolar.TranslatedString;
            case EnergyBreakdown.Remaining: return L.EnergyRemaining.TranslatedString;
        }
        return Lookup(id)?.Strings.Name.TranslatedString ?? id;
    }

    private static string Power(double kw) => kw >= 1000000 ? $"{kw / 1000000:N2} GW" :
        kw >= 1000 ? $"{kw / 1000:N2} MW" : kw > 0 && kw < 0.01 ? "<0.01 kW" : $"{kw:N2} kW";

    private string Tip(string key, double kw) =>
        $"{NameOf(key)}  ·  {Power(kw)}\n{kw / data.Total:P2} {L.EnergySelection.TranslatedString}\n" +
        $"{kw / data.Island:P2} {L.EnergyIsland.TranslatedString}" +
        (key == "Unknown" ? "\n" + L.EnergyExplanation.TranslatedString : "");

    private void Render()
    {
        data = filter.Project(readings);
        heading.Value(Power(data.Total).AsLoc());
        int count = 0;
        void Bind(string key, double kw)
        {
            if (count == items.Count)
            {
                var item = new LegendItem(this);
                items.Add(item);
                legend.Add(item.Row);
            }
            items[count++].Bind(key, kw);
        }
        foreach (var row in data.Rows) Bind(row.Key, row.Kw);

        for (int i = count; i < items.Count; i++) items[i].Row.Hide();
        if (!data.Slices.Any(x => x.Key == hover)) hover = null;
        Summary();
        chart.RootElement.MarkDirtyRepaint();
    }

    private sealed class LegendItem
    {
        internal readonly ButtonRow Row;
        private readonly Icon icon = new();
        private readonly UiComponent swatch = new();
        private readonly Label name = new(), share = new(), power = new();
        private readonly EnergyPanel owner;
        private string key = "";
        internal LegendItem(EnergyPanel panel)
        {
            owner = panel;
            Row = new ButtonRow(Button.Area, () => owner.Drill(key));
            Row.AlignSelfStretch().PaddingTopBottom(3.pt());
            Row.Add(swatch.Width(6.px()).AlignSelfStretch().MarginRight(2.pt()),
                icon.Size(26.px()).MarginRight(1.pt()), name.FlexGrow(1f), power, share.MarginLeft(2.pt()));
            Row.OnMouseEnterLeave(() => owner.Highlight(key), () => owner.Highlight(null));
        }
        internal void Bind(string id, double kw)
        {
            if (key != id)
            {
                key = id;
                if (Lookup(id) is IProtoWithIcon proto)
                    icon.Value(proto.SomeOption(), noTooltip: true).Show();
                else icon.Hide();
            }
            Row.Visible(true).Tooltip(owner.Tip(id, kw).AsLoc());
            swatch.RootElement.style.backgroundColor = Tint(owner.data.Hidden.Contains(id) ? EnergyBreakdown.Remaining : id);
            name.Value((NameOf(id) + (owner.filter.CanOpen(id) ? "  ›" : "")).AsLoc());
            power.Value(Power(kw).AsLoc());
            share.Value((kw / owner.data.Total).ToString("P2").AsLoc());
        }
    }

    private void Highlight(string? key)
    {
        if (key == hover) return;
        hover = key;
        Summary();
        chart.RootElement.MarkDirtyRepaint();
    }

    private void Summary()
    {
        var slice = data.Slices.FirstOrDefault(x => x.Key == hover);
        bool show = slice.Kw > 0;
        caption.Value(data.Total <= 0 ? (EnergyPilot.HistoryForSync == null ? L.EnergyUnavailable :
            tick == 0 ? L.EnergyWaiting : L.EnergyEmpty).AsFormatted :
            show ? NameOf(slice.Key).AsLoc() : L.EnergyTitle.AsFormatted);
        total.Value((data.Total <= 0 ? "" : show ? $"{Power(slice.Kw)}  ·  {slice.Kw / data.Total:P2}" :
            Power(data.Total)).AsLoc());
        chart.Tooltip(show ? Tip(slice.Key, slice.Kw).AsLoc() : LocStrFormatted.Empty);
    }

    private static Color Tint(string key)
    {
        switch (key)
        {
            case "Nuclear": return new Color32(86,187,154,255);
            case "Combustion": return new Color32(221,99,66,255);
            case "Solar": return new Color32(241,183,70,255);
            case "Energy recovery": return new Color32(74,159,205,255);
            case "Unknown": return new Color32(133,139,151,255);
            case "Other": return new Color32(175,133,218,255);
            case EnergyBreakdown.Remaining: return new Color32(100,111,125,255);
        }
        if (Lookup(key) is Mafi.Core.Products.ProductProto product)
        {
            // Loose fuels use material textures instead of a representative tint.
            if (product.Id == Mafi.Base.Ids.Products.Coal) return new Color32(92, 96, 105, 255);
            if (product.Id == Mafi.Base.Ids.Products.Woodchips) return new Color32(199, 149, 91, 255);
            var color = product.Graphics.Color;
            if (color != ColorRgba.Magenta) return new Color32(color.R, color.G, color.B, 255);
        }
        uint hash = 0;
        foreach (char c in key) hash = unchecked(hash * 31 + c);
        return Color.HSVToRGB(hash % 360 / 360f, 0.57f, 0.87f);
    }

    private float Radius => Mathf.Min(chart.ResolvedWidth, chart.ResolvedHeight) * 0.44f;
    private string? Hit(Vector2 point)
    {
        var delta = point - chart.RootElement.contentRect.center;
        if (delta.magnitude < Radius * 0.55f || delta.magnitude > Radius + 5) return null;
        double angle = (Math.Atan2(delta.y, delta.x) / (Math.PI * 2) + 1.25) % 1;
        double value = angle * data.Total;
        foreach (var slice in data.Slices)
            if ((value -= slice.Kw) <= 0) return slice.Key;
        return null;
    }

    private void Paint(MeshGenerationContext context)
    {
        float radius = Radius;
        if (!(radius > 1) || data.Total <= 0) return;
        var center = chart.RootElement.contentRect.center;
        var brush = context.painter2D;
        foreach (var (key, start, end) in data.Sectors())
        {
            float outer = radius + (hover == key ? 5 : 0);
            float inner = radius * 0.55f;
            Vector2 Point(float r, float degrees) => center + r * new Vector2(
                Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));
            brush.BeginPath();
            brush.MoveTo(Point(outer, start));
            brush.Arc(center, outer, start, end);
            brush.LineTo(Point(inner, end));
            brush.Arc(center, inner, end, start, ArcDirection.CounterClockwise);
            brush.ClosePath();
            brush.fillColor = Tint(key);
            brush.Fill(FillRule.OddEven);
        }
    }
}
