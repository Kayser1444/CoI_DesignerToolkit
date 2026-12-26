// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
using System;
using System.Collections.Generic;
using System.Linq;

namespace CoIDesignerToolkit;

// A drill-down filters the same period snapshot; the island denominator
// always includes direct generators and unclassified output.
internal sealed class EnergyBreakdown
{
    internal const string Remaining = "\0remaining";
    internal string? Generator, Turbine, Category;
    internal bool ByTurbine;
    internal HashSet<string>? Overflow;
    private readonly Stack<(string? Turbine, string? Category, HashSet<string>? Overflow)> previous = new();

    internal readonly List<string> Path = new();

    internal void ReturnTo(int depth)
    {
        while (Path.Count > depth && Back()) { }
    }

    internal void GroupBy(bool turbine)
    {
        ByTurbine = turbine;
        Category = Turbine = null;
        Overflow = null;
        previous.Clear();
        Path.Clear();
    }

    internal bool AtTurbines => ByTurbine && Turbine == null;
    internal bool CanOpen(string key) => key == Remaining ||
        (Category == null && (AtTurbines || key != "Unknown"));

    internal void Drill(string key, IEnumerable<string> hidden)
    {
        if (!CanOpen(key)) return;
        Path.Add(key);
        previous.Push((Turbine, Category, Overflow));
        if (key == Remaining)
        {
            Overflow = new HashSet<string>(hidden);
            return;
        }
        Overflow = null;
        if (AtTurbines) Turbine = key;
        else Category = key;
    }

    internal bool Back()
    {
        if (previous.Count == 0) return false;
        Path.RemoveAt(Path.Count - 1);
        (Turbine, Category, Overflow) = previous.Pop();
        return true;
    }

    internal sealed class Result
    {
        internal double Island, Total;
        internal readonly List<(string Key, double Kw)> Rows = new(), Slices = new();
        internal readonly List<string> Hidden = new();

        // A 360° annular path folds back onto its starting edge in Unity's
        // tessellator. Draw large slices as separate, simple sectors instead.
        internal IEnumerable<(string Key, float Start, float End)> Sectors()
        {
            if (Total <= 0) yield break;
            float start = -90;
            double sum = 0;
            for (int i = 0; i < Slices.Count; i++)
            {
                var slice = Slices[i];
                sum += slice.Kw;
                float end = i == Slices.Count - 1 ? 270 : (float)(360 * sum / Total - 90);
                if (end <= start) continue;
                if (end - start > 180)
                {
                    float mid = (start + end) / 2;
                    yield return (slice.Key, start, mid);
                    start = mid;
                }
                yield return (slice.Key, start, end);
                start = end;
            }
        }
    }

    internal Result Project(Dictionary<(string Generator, Origin Origin), double> readings)
    {
        var result = new Result();
        var groups = new Dictionary<string, double>();
        foreach (var entry in readings)
        {
            if (entry.Value <= 0) continue;
            result.Island += entry.Value;
            if (Generator != null && Generator != entry.Key.Generator) continue;
            var origin = entry.Key.Origin;
            string turbine = origin.Turbine.Length == 0 ? "Unknown" : origin.Turbine;
            if (Turbine != null && Turbine != turbine) continue;
            if (Category != null && Category != origin.Category) continue;
            string key = AtTurbines ? turbine : Category == null ? origin.Category : origin.Source;
            if (Overflow != null && !Overflow.Contains(key)) continue;
            groups.TryGetValue(key, out double previous);
            groups[key] = previous + entry.Value;
            result.Total += entry.Value;
        }
        foreach (var item in groups.OrderByDescending(x => x.Value).ThenBy(x => x.Key, StringComparer.Ordinal))
            result.Rows.Add((item.Key, item.Value));
        int ordinary = groups.ContainsKey("Unknown") ? 9 : 10;
        double rest = 0;
        foreach (var row in result.Rows)
        {
            if (row.Key == "Unknown" || ordinary-- > 0) result.Slices.Add(row);
            else
            {
                result.Hidden.Add(row.Key);
                rest += row.Kw;
            }
        }
        if (rest > 0) result.Slices.Add((Remaining, rest));
        return result;
    }
}
