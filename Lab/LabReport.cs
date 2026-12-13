using System.Text.Json;

namespace Ironfield;

internal static partial class Lab
{
    const string Latest = Folder + "/latest.json", Baseline = Folder + "/baseline.json";
    const int Schema = 4;
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    internal sealed record Metric(double? Value, double Tolerance, int Seeds);
    sealed record Snapshot(int Version, Plan Plan, int Timeouts, Dictionary<string, Metric> Metrics);
    sealed record Change(string Name, double? Before, double? After, double? Delta, string Status);

    static void Save(string path, object value)
    {
        string temp = path + ".tmp";
        using (var stream = File.Create(temp)) JsonSerializer.Serialize(stream, value, Json);
        File.Move(temp, path, true);
    }

    static Snapshot Validate(Snapshot? snapshot)
    {
        if (snapshot is not { Version: Schema, Plan: not null, Metrics.Count: > 0 } ||
            snapshot.Metrics.Values.Any(m => m == null))
            throw new InvalidDataException("Incompatible lab report. Run the lab again and approve a fresh baseline.");
        if (snapshot.Timeouts != 0) throw new InvalidDataException("Cannot use a timed-out run as a baseline.");
        return snapshot;
    }

    static int Accept()
    {
        using var report = JsonDocument.Parse(File.ReadAllText(Latest));
        if (!report.RootElement.TryGetProperty("snapshot", out var data))
            throw new InvalidDataException("No metrics in latest.json. Run the lab first.");
        var snapshot = Validate(data.Deserialize<Snapshot>());
        Save(Baseline, snapshot);
        Console.WriteLine($"Accepted {snapshot.Plan} -> {Baseline}");
        return 0;
    }

    static Snapshot ReadBaseline(Plan plan)
    {
        var baseline = Validate(JsonSerializer.Deserialize<Snapshot>(File.ReadAllText(Baseline)));
        if (baseline.Plan != plan) throw new InvalidDataException($"Workload mismatch. Baseline requires {baseline.Plan}");
        return baseline;
    }

    // Review thresholds, not significance tests. Repeated rolls and side swaps are not independent seeds.
    internal static string Classify(Metric before, Metric after)
    {
        if (before.Value == after.Value) return "UNCHANGED";
        if (before.Value == null || after.Value == null || Math.Min(before.Seeds, after.Seeds) < 5) return "LOW_SAMPLE";
        return Math.Abs(after.Value.Value - before.Value.Value) >= after.Tolerance ? "WARN" : "PASS";
    }

    static int Report(Plan plan, List<Fight> fights, List<World> worlds, List<Career> careers, Snapshot? baseline)
    {
        var metrics = new Dictionary<string, Metric>();
        foreach (var f in fights)
        {
            void Add(string name, double? value, double tolerance = 5) =>
                metrics.Add(f.Name + "." + name, new(value, tolerance, f.Timeouts == 0 ? f.Seeds : 0));
            Add("live.winA.pct", f.Live.WinA * 100);
            Add("live.fallenA.pct", f.Live.FallenA * 100);
            Add("live.fallenB.pct", f.Live.FallenB * 100);
            Add("live.seconds", f.Live.MeanSeconds, 10);
            if (plan.Mode == "combat") continue;
            Add("bias.winA.pp", f.WinBiasPoints);
            Add("bias.fallenA.pp", f.FallenBiasPointsA);
            Add("bias.fallenB.pp", f.FallenBiasPointsB);
        }
        if (worlds.Count > 0)
        {
            void Track(string name, Func<WorldHealth, double> read, double tolerance) =>
                metrics["world." + name] = new(worlds.Average(w => read(w.Health)), tolerance, worlds.Count);
            void Observed(string name, Func<WorldHealth, double?> read, double tolerance)
            {
                var values = worlds.Select(w => read(w.Health)).Where(v => v.HasValue).ToList();
                metrics["world." + name] = new(values.Average(), tolerance, values.Count);
            }
            Observed("marketBasket", h => h.History[^1].MarketBasket, 25);
            Observed("siegeCapture.pct", h => 100 * h.SiegeCaptureRate, 10);
            Observed("endedWarDays", h => h.MeanEndedWarDays, 7);
            Observed("endedSiegeDays", h => h.MeanEndedSiegeDays, 2);
            Track("peakShare.pct", h => h.PeakShare * 100, 5);
            Track("seatChanges", h => h.SeatChanges, 2);
            Track("warsStarted", h => h.WarsStarted, 2);
            Track("warsEnded", h => h.WarsEnded, 2);
            Track("siegesStarted", h => h.SiegesStarted, 3);
            Track("siegeCaptures", h => h.SiegeCaptures, 2);
            Track("villagesBurned", h => h.VillagesBurned, 3);
            Track("prosperity", h => h.History[^1].Prosperity, 5);
            Track("unrest", h => h.History[^1].Unrest, 5);
            Track("caravans", h => h.History[^1].Caravans, 3);
            Track("bandits", h => h.History[^1].Bandits, 5);
            Track("monsters", h => h.History[^1].Monsters, 5);
            Track("meanTreasury", h => h.History[^1].Realms.Average(r => r.Treasury), 250);
            Track("fieldMen", h => h.History[^1].Realms.Sum(r => r.FieldMen), 100);
            Track("downLords", h => h.History[^1].Realms.Sum(r => r.DownLords), 5);
            metrics["world.realms"] = new(worlds.Average(w => w.Realms), 0.5, worlds.Count);
            metrics["world.largest.pct"] = new(worlds.Average(w => w.LargestShare) * 100, 5, worlds.Count);
            metrics["world.activeWars"] = new(worlds.Average(w => w.Wars), 1, worlds.Count);
            metrics["world.lords"] = new(worlds.Average(w => w.Lords), 5, worlds.Count);
        }
        foreach (var group in careers.GroupBy(c => c.Profile))
        {
            var runs = group.ToList();
            string prefix = group.Key + ".";
            metrics[prefix + "career.gold"] = new(runs.Average(c => c.Gold), 100, runs.Count);
            metrics[prefix + "career.battles"] = new(runs.Average(c => c.Battles), 3, runs.Count);
            metrics[prefix + "career.men"] = new(runs.Average(c => c.Men), 5, runs.Count);
            metrics[prefix + "career.gameOver.pct"] = new(100.0 * runs.Count(c => c.GameOver) / runs.Count, 5, runs.Count);
            metrics[prefix + "career.renown"] = new(runs.Average(c => c.Renown), 10, runs.Count);
            metrics[prefix + "career.promotions"] = new(runs.Average(c => c.Promotions), 5, runs.Count);
            foreach (var (stage, from, to) in BalanceReport.Targets)
            {
                var days = runs.Where(c => c.Stages.ContainsKey(stage)).Select(c => c.Stages[stage]).Order().ToArray();
                double? median = Median(days);
                metrics[prefix + stage + ".reached.pct"] = new(100.0 * days.Length / runs.Count, 5, runs.Count);
                metrics[prefix + stage + ".medianDay"] = new(median, 7, days.Length);
                Console.WriteLine($"{group.Key} {stage}: {days.Length}/{runs.Count} reached, median day {median?.ToString() ?? "-"} (target {from}-{to})");
            }
        }
        var snapshot = new Snapshot(Schema, plan, fights.Sum(f => f.Timeouts), metrics);
        var changes = new List<Change>();
        if (baseline != null)
        {
            if (!metrics.Keys.ToHashSet().SetEquals(baseline.Metrics.Keys)) throw new InvalidDataException("Baseline metric set changed.");
            foreach (var (name, current) in metrics)
            {
                var old = baseline.Metrics[name];
                string status = Classify(old, current);
                if (status == "UNCHANGED") continue;
                changes.Add(new(name, old.Value, current.Value, current.Value - old.Value, status));
                Console.WriteLine($"{status} {name}: {old.Value:F2} -> {current.Value:F2}");
            }
            Console.WriteLine($"Baseline: {changes.Count} changed, {changes.Count(c => c.Status == "WARN")} warnings");
        }
        Save(Latest, new { plan, fights, worlds, careers, snapshot, changes });
        Summary(plan, fights, worlds, careers, changes, baseline != null, metrics);
        Console.WriteLine(Latest);
        return snapshot.Timeouts > 0 ? 1 : 0;
    }
}
