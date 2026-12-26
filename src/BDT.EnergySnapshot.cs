// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace CoIDesignerToolkit;

internal sealed partial class EnergyHistory
{
    internal const string ConfigKey = "bdtEnergySnapshot";
    private readonly Dictionary<int, Dictionary<(string, Origin), double>> restored = new();
    internal bool UsesSnapshot(int window) => Ticks < window && restored.ContainsKey(window);

    [DataContract]
    private sealed class Row
    {
        [DataMember] public int Window;
        [DataMember] public string Generator = "", Turbine = "", Category = "", Source = "";
        [DataMember] public double Kw;
    }

    // One average per path and period. Re-saving captures the displayed blend.
    internal string Snapshot()
    {
        if (Ticks == 0 && restored.Count == 0) return "";
        var rows = new List<Row>();
        foreach (int window in new[] { 1, Week, Month })
            foreach (var pair in Average(window))
            {
                var origin = pair.Key.Origin;
                rows.Add(new Row { Window = window, Generator = pair.Key.Generator,
                    Turbine = origin.Turbine, Category = origin.Category, Source = origin.Source, Kw = pair.Value });
            }
        using var stream = new MemoryStream();
        new DataContractJsonSerializer(typeof(List<Row>)).WriteObject(stream, rows);
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    internal void Restore(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return;
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        var rows = (List<Row>)new DataContractJsonSerializer(typeof(List<Row>)).ReadObject(stream)!;
        var next = new Dictionary<int, Dictionary<(string, Origin), double>>
        {
            [1] = new(), [Week] = new(), [Month] = new()
        };
        foreach (var row in rows)
        {
            if (!next.TryGetValue(row.Window, out var bucket) || !(row.Kw > 0) || double.IsInfinity(row.Kw)
                || string.IsNullOrWhiteSpace(row.Generator) || string.IsNullOrWhiteSpace(row.Category)
                || row.Source == null || row.Turbine == null) throw new InvalidDataException("Invalid energy snapshot");
            bucket.Add((row.Generator, new Origin(row.Category, row.Source, row.Turbine)), row.Kw);
        }
        foreach (var pair in next) restored[pair.Key] = pair.Value;
    }
}
