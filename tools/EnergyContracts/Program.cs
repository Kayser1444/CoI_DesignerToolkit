using System;
using System.Linq;
using CoIDesignerToolkit;

static void Check(EnergyMix mix, params (Origin Key, double Amount)[] expected)
{
    var shares = mix.Shares().ToDictionary(x => x.Key, x => x.Value);
    if (shares.Count != expected.Length || Math.Abs(mix.Amount - expected.Sum(x => x.Amount)) > 1e-8)
        throw new Exception("Unexpected total or stale origin");
    foreach (var item in expected)
        if (Math.Abs(shares[item.Key] - item.Amount) > 1e-8)
            throw new Exception("Incorrect allocation to " + item.Key.Source);
}

var nuclear = new Origin("Nuclear", "Reactor");
var coal = new Origin("Combustion", "Coal");
var pipe = new EnergyMix();
pipe.Add(nuclear, 80);
pipe.Add(coal, 20);
var branch = new EnergyMix();
pipe.MoveTo(branch, 60);
Check(branch, (nuclear, 48), (coal, 12));
Check(pipe, (nuclear, 32), (coal, 8));
pipe.Add(coal, 60);
Check(pipe, (nuclear, 32), (coal, 68));
var shaft = new EnergyMix();
shaft.Resize(10);
branch.CopyTo(shaft, 60, "HP");
var exhaust = new EnergyMix();
branch.MoveTo(exhaust, 60);
Check(branch);
exhaust.CopyTo(shaft, 30, "LP");
shaft.Resize(50);
var generator = new EnergyMix();
shaft.CopyTo(generator, 20);
Check(generator, (Origin.Unknown, 2), (new("Nuclear", "Reactor", "HP"), 9.6),
    (new("Combustion", "Coal", "HP"), 2.4), (new("Nuclear", "Reactor", "LP"), 4.8),
    (new("Combustion", "Coal", "LP"), 1.2));
shaft.Resize(0);
Check(shaft);
pipe.MoveTo(branch, 120);
Check(branch, (nuclear, 32), (coal, 68), (Origin.Unknown, 20));
Console.WriteLine("PASS: mixing, splitting, refill, cascade, inertia, turbine ancestry, empty and missing stock");
var history = new EnergyHistory();
void Tick(int kw)
{
    if (!history.Current.TryGetValue("large", out var value)) history.Current.Add("large", value = new());
    value.Add(nuclear, kw);
    history.Complete();
}
void Average(int window, double expected)
{
    double actual = history.Average(window).Values.Sum();
    if (Math.Abs(expected - actual) > 1e-8) throw new Exception($"Window {window}: {actual} vs {expected}");
}
Tick(400);
Tick(0);
Average(600, 200);
Average(1, 0);
for (int i = 0; i < 599; i++) Tick(100);
Average(140, 100);
Average(600, 59900d / 600);
Tick(300);
Average(1, 300);
Average(140, 14200d / 140);
Average(600, 60200d / 600);
Console.WriteLine("PASS: current, incomplete windows, idle ticks and 7/30 day rollover");

// A saturated outlet takes only half the common pool. New recovery steam
// changes the next withdrawal without rewriting the previous one.
var recovery = new Origin("Energy recovery", "ExhaustScrubber");
var producers = new[] { nuclear, coal, recovery };
int[] quantities = { 3, 2, 1 };
foreach (int first in new[] { 0, 1, 2 })
foreach (int direction in new[] { 1, -1 })
{
    var common = new EnergyMix();
    for (int position = 0; position < 3; position++)
    {
        int i = (first + position * direction + 3) % 3;
        common.Add(producers[i], quantities[i]);
    }
    var oldOutput = new EnergyMix();
    common.MoveTo(oldOutput, 3);
    Check(common, (nuclear, 1.5), (coal, 1), (recovery, 0.5));
    common.MoveTo(oldOutput, 0);
    common.Add(recovery, 3);
    var nextOutput = new EnergyMix();
    common.MoveTo(nextOutput, 2);
    Check(oldOutput, (nuclear, 1.5), (coal, 1), (recovery, 0.5));
    Check(nextOutput, (nuclear, 0.5), (coal, 1d / 3), (recovery, 7d / 6));
    Check(common, (nuclear, 1), (coal, 2d / 3), (recovery, 7d / 3));
    var work = new EnergyMix();
    nextOutput.CopyTo(work, 3000, "LP");
    Check(work, (new("Nuclear", "Reactor", "LP"), 750),
        (new("Combustion", "Coal", "LP"), 500),
        (new("Energy recovery", "ExhaustScrubber", "LP"), 1750));
}
Console.WriteLine("PASS: three origins, all six arrival orders, blocked outlet, source change and LP conversion");

// Two deliveries of thirds of a 3:3:1 mixture must not invent an Unknown
// contributor when the turbine consumes exactly four whole units.
var odd = new EnergyMix();
odd.Add(nuclear, 3);
odd.Add(coal, 3);
odd.Add(recovery, 1);
var line = new EnergyMix();
var turbine = new EnergyMix();
odd.MoveTo(line, 3);
line.MoveTo(turbine, 3);
odd.MoveTo(line, 3);
line.MoveTo(turbine, 1);
var consumed = new EnergyMix();
turbine.MoveTo(consumed, 4);
Check(turbine);
Check(consumed, (nuclear, 12d / 7), (coal, 12d / 7), (recovery, 4d / 7));
Console.WriteLine("PASS: fractional shares with exact physical quantities");

var resting = new EnergyHistory();
resting.Complete();
if (resting.Average(1).Count != 0) throw new Exception("Output while spinning up");
resting.Current.Add("generator", new EnergyMix());
resting.Current["generator"].Add(coal, 1000);
resting.Complete();
if (resting.Average(140)[("generator", coal)] != 500) throw new Exception("Excluded initial idle tick");
Console.WriteLine("PASS: generator startup without first tick output");

// Start at 3:3:1, draw under load and change the supply twice. These
// closed-form expectations use only the delivered and withdrawn amounts.
var wheel = new EnergyMix();
var n = new Origin("Nuclear", "Reactor", "LP");
var c = new Origin("Combustion", "Coal", "LP");
var r = new Origin("Energy recovery", "ExhaustScrubber", "LP");
wheel.Add(n, 300);
wheel.Add(c, 300);
wheel.Add(r, 100);
wheel.Resize(600);
wheel.Add(r, 300);
Check(wheel, (n, 1800d / 7), (c, 1800d / 7), (r, 2700d / 7));
wheel.Resize(600);
wheel.Add(c, 600);
var electricity = new EnergyMix();
for (int tick = 0; tick < 12; tick++)
{
    wheel.CopyTo(electricity, 70);
    wheel.Resize(wheel.Amount - 100);
    Check(electricity, (n, 10), (c, 45), (r, 15));
    electricity.Resize(0);
}
Check(wheel);
Console.WriteLine("PASS: partially charged flywheel, two source changes and discharge");

var projection = new EnergyBreakdown();
var input = new System.Collections.Generic.Dictionary<(string, Origin), double>
{
    [("Generator", n)] = 30, [("Generator", c)] = 20,
    [("Generator", new Origin("Nuclear", "Reactor", "HP"))] = 10,
    [("Panel", new Origin("Solar", "Panel"))] = 40
};
var island = projection.Project(input);
if (island.Total != 100 || island.Rows.Count != 3 || island.Slices.Sum(x => x.Kw) != 100)
    throw new Exception("Island breakdown");
projection.Generator = "Generator";
var scoped = projection.Project(input);
if (scoped.Total != 60 || scoped.Island != 100 || scoped.Rows[0].Kw != 40)
    throw new Exception("Generator normalization");
projection.ByTurbine = true;
projection.Drill("LP", Array.Empty<string>());
if (projection.Project(input).Total != 50) throw new Exception("LP scope");
projection.Drill("Combustion", Array.Empty<string>());
if (projection.Project(input).Total != 20 || !projection.Back() || !projection.Back() || projection.Back())
    throw new Exception("Turbine/source drill-down");
projection = new EnergyBreakdown();
input.Clear();
input[("Generator", Origin.Unknown)] = 1;
for (int i = 1; i <= 14; i++) input[("Generator", new Origin("Category" + i, "Source"))] = i * 2;
var many = projection.Project(input);
if (many.Rows.Count != 15 || many.Hidden.Count != 5 || many.Slices.Sum(x => x.Kw) != many.Total ||
    !many.Slices.Any(x => x.Key == "Unknown") || projection.CanOpen("Unknown"))
    throw new Exception("Chart consolidation");
projection.Drill(EnergyBreakdown.Remaining, many.Hidden);
if (projection.Project(input).Total != 30) throw new Exception("Remaining sources");
projection.Drill("Category5", Array.Empty<string>());
if (projection.Project(input).Total != 10 || !projection.Back() || projection.Project(input).Total != 30 ||
    !projection.Back() || projection.Project(input).Total != many.Total)
    throw new Exception("Remaining sources back navigation");
Console.WriteLine("PASS: island, generator, turbine, source and remaining shares");

var beforeSave = new EnergyHistory();
for (int i = 0; i < EnergyHistory.Month; i++)
{
    (beforeSave.Current["G"] = new EnergyMix()).Add(i < 460 ? n : c, 60);
    beforeSave.Complete();
}
var loaded = new EnergyHistory();
loaded.Restore(beforeSave.Snapshot());
void Expect(EnergyHistory h, int window, Origin origin, double kw)
{
    var avg = h.Average(window);
    avg.TryGetValue(("G", origin), out double actual);
    if (Math.Abs(actual - kw) > 1e-7) throw new Exception($"Window {window}: expected {kw}, got {actual}");
}
Expect(loaded, 1, c, 60);
Expect(loaded, EnergyHistory.Week, c, 60);
Expect(loaded, EnergyHistory.Month, n, 46);
for (int i = 1; i <= 600; i++)
{
    (loaded.Current["G"] = new EnergyMix()).Add(r, 120);
    loaded.Complete();
    if (i == 1) Expect(loaded, 1, r, 120);
    if (i == 70)
    {
        Expect(loaded, 140, c, 30);
        Expect(loaded, 140, r, 60);
        var again = new EnergyHistory();
        again.Restore(loaded.Snapshot());
        Expect(again, 140, c, 30);
        Expect(again, 140, r, 60);
    }
    if (i == 140) Expect(loaded, 140, r, 120);
    if (i == 300) Expect(loaded, 600, n, 23);
}
Expect(loaded, 600, r, 120);
Expect(loaded, 600, n, 0);
Console.WriteLine("PASS: snapshot, live replacement, re-save and independent week/month expiry");

foreach (double small in new[] { 0d, 0.001, 0.34, 18990d })
{
    input.Clear();
    input[("PowerGeneratorT2", Origin.Unknown)] = 18990;
    input[("PowerGeneratorT2", coal)] = small;
    var chart = new EnergyBreakdown().Project(input);
    float cursor = -90;
    foreach (var sector in chart.Sectors())
    {
        if (sector.Start != cursor || sector.End <= cursor || sector.End - cursor > 180)
            throw new Exception("Gap, overlap or unsafe arc");
        cursor = sector.End;
    }
    if (cursor != 270) throw new Exception("Incomplete ring");
    foreach (var slice in chart.Slices)
    {
        var angle = chart.Sectors().Where(x => x.Key == slice.Key).Sum(x => x.End - x.Start);
        if (Math.Abs(angle - 360 * slice.Kw / chart.Total) > 0.00005)
            throw new Exception("Wrong sector share");
    }
}
Console.WriteLine("PASS: 18.99 MW Unknown, near-full rings, tiny slices and exact halves");
