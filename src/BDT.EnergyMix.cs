// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
using System;
using System.Collections.Generic;

namespace CoIDesignerToolkit;

internal readonly struct Origin(string category, string source, string turbine = "") : System.IEquatable<Origin>
{
    internal readonly string Category = category, Source = source, Turbine = turbine;
    public bool Equals(Origin other) => Category == other.Category && Source == other.Source && Turbine == other.Turbine;
    public override bool Equals(object? obj) => obj is Origin other && Equals(other);
    public override int GetHashCode() => (Category, Source, Turbine).GetHashCode();
    internal static readonly Origin Unknown = new("Unknown", "");
}

// Keep quantities in the receiving buffer's units. Partial withdrawals change only
// the total. Rescale the weights on the next deposit, never on a read.
internal sealed class EnergyMix
{
    private readonly Dictionary<Origin, double> weights = new();
    private double weight;
    internal double Amount { get; private set; }

    internal void Resize(double amount)
    {
        if (amount <= 0)
        {
            weights.Clear();
            weight = Amount = 0;
        }
        else if (Amount == 0) Add(Origin.Unknown, amount);
        else Amount = amount;
    }

    internal void Add(Origin origin, double amount)
    {
        if (amount <= 0) return;
        if (weight > 0 && weight != Amount)
        {
            // Updating dictionary entries during enumeration is invalid on Mono.
            keys.Clear();
            keys.AddRange(weights.Keys);
            foreach (var key in keys) weights[key] *= Amount / weight;
            weight = Amount;
        }
        weights.TryGetValue(origin, out var old);
        weights[origin] = old + amount;
        weight += amount;
        Amount += amount;
    }
    private readonly List<Origin> keys = new();

    internal void CopyTo(EnergyMix target, double amount, string? turbine = null)
    {
        if (amount <= 0) return;
        if (weight == 0)
        {
            target.Add(new Origin("Unknown", "", turbine ?? ""), amount);
            return;
        }
        // Count a physical delivery once. Summing its fractional shares can
        // otherwise invent missing stock on the next whole-unit withdrawal.
        double deliveredTotal = target.Amount + amount;
        foreach (var pair in weights)
            target.Add(turbine == null ? pair.Key : new Origin(pair.Key.Category, pair.Key.Source, turbine),
                amount * pair.Value / weight);
        target.Amount = deliveredTotal;
    }

    internal void MoveTo(EnergyMix target, double amount)
    {
        if (Amount < amount) Add(Origin.Unknown, amount - Amount);
        CopyTo(target, amount);
        Resize(Amount - amount);
    }

    internal IEnumerable<KeyValuePair<Origin, double>> Shares()
    {
        foreach (var pair in weights)
            yield return new(pair.Key, Amount * pair.Value / weight);
    }
}

// One staging slot in addition to thirty complete days. Empty ticks count
// towards elapsed time even when all generators are idle.
internal sealed partial class EnergyHistory
{
    internal const int Week = 140, Month = 600;
    internal int Ticks { get; private set; }
    private readonly Dictionary<string, EnergyMix>[] history = new Dictionary<string, EnergyMix>[Month + 1];
    // The first completed tick may have no generator callbacks during spin-up.
    internal EnergyHistory() => history[0] = new();

    internal Dictionary<string, EnergyMix> Current => history[Ticks % history.Length] ??= new();

    internal void Complete()
    {
        Ticks++;
        foreach (var mix in Current.Values) mix.Resize(0);
    }

    internal Dictionary<(string Generator, Origin Origin), double> Average(int window)
    {
        var totals = new Dictionary<(string, Origin), double>();
        int count = Math.Min(Ticks, Math.Min(window, Month));
        for (int i = 1; i <= count; i++)
            foreach (var generator in history[(Ticks - i) % history.Length])
                foreach (var share in generator.Value.Shares())
                {
                    var key = (generator.Key, share.Key);
                    totals.TryGetValue(key, out double previous);
                    totals[key] = previous + share.Value / count;
                }
        if (count < window && restored.TryGetValue(window, out var saved))
        {
            double live = (double)count / window;
            foreach (var key in new List<(string, Origin)>(totals.Keys)) totals[key] *= live;
            foreach (var item in saved)
            {
                totals.TryGetValue(item.Key, out double current);
                totals[item.Key] = current + item.Value * (1 - live);
            }
        }
        return totals;
    }
}
