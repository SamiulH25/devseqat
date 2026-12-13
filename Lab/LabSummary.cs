using System.Globalization;
using System.Text.Json;

namespace Ironfield;

internal static partial class Lab
{
    static void Summary(Plan plan, List<Fight> fights, List<World> worlds, List<Career> careers, List<Change> changes, bool compared, Dictionary<string, Metric> currentMetrics)
    {
        using var text = new StreamWriter(Folder + "/summary.txt");
        using var csv = new StreamWriter(Folder + "/metrics.csv");
        text.WriteLine($"IRONFIELD LAB / {plan.Mode} / seed {plan.Seed} / {plan.Matrix} / {plan.Basis}");
        text.WriteLine("Diagnostic suggestions only. No game values were changed.");
        csv.WriteLine("metric,value,seeds,review_threshold,baseline,delta,status");
        var diffs = changes.ToDictionary(d => d.Name);
        foreach (var (name, metric) in currentMetrics)
        {
            diffs.TryGetValue(name, out var change);
            string status = change?.Status ?? (compared ? "UNCHANGED" : "");
            string Number(double? value) => value?.ToString("G10", CultureInfo.InvariantCulture) ?? "";
            csv.WriteLine(string.Join(',', name, Number(metric.Value), metric.Seeds.ToString(), Number(metric.Tolerance),
                Number(change == null && compared ? metric.Value : change?.Before), Number(change?.Delta), status));
        }
        if (compared)
        {
            text.WriteLine($"\nBASELINE: {changes.Count} changed; {changes.Count(c => c.Status == "WARN")} over threshold");
            foreach (var d in changes.Where(c => c.Status is "WARN" or "LOW_SAMPLE").Take(20))
                text.WriteLine($"{d.Status} {d.Name}: {d.Before:F2} -> {d.After:F2}");
        }
        if (fights.Count > 0)
        {
            int failed = fights.Sum(f => f.Timeouts);
            text.WriteLine($"\nBATTLES: {fights.Count} matchups, {fights.Sum(f => (long)f.Live.Count)} resolved live, {fights.Sum(f => (long)f.Auto.Count)} auto, {failed} timeouts");
            if (failed > 0) text.WriteLine("Inspect replay.json; --lab replay N reruns entry N in failures.json. Excluding incomplete cases below.");
            var complete = fights.Where(f => f.Timeouts == 0).ToList();
            text.WriteLine("Live win intervals are per matchup at 95% across planned looks; they do not cover auto rolls or multiple matchups.");
            if (plan.Precision > 0) text.WriteLine($"Precision target {plan.Precision}pp met by {complete.Count(f => 100 * f.Radius95 <= plan.Precision)}/{fights.Count}.");
            static double Gap(Fight f) => Math.Max(Math.Abs(f.WinBiasPoints ?? 0),
                Math.Max(Math.Abs(f.FallenBiasPointsA ?? 0), Math.Abs(f.FallenBiasPointsB ?? 0)));
            foreach (var f in complete.OrderByDescending(Gap).Take(12))
            {
                text.WriteLine($"{f.Name}: {f.MenA + f.SupportA} vs {f.MenB}, A wins {f.Live.WinA:P1} [{f.WinLow95:P1}, {f.WinHigh95:P1}], {f.Seeds} seeds, {f.Live.MeanSeconds:F1}s");
                if (f.Auto.Count == 0) continue;
                string advice = f.Seeds < 5 || f.Radius95 > 0.2 ? "Collect more live seeds before tuning." :
                    Math.Abs(f.WinBiasPoints!.Value) >= 5 ? "Review relative strength and scenario multipliers." :
                    Gap(f) >= 5 ? "Review loss rates separately from win odds." : "No large observed gap.";
                text.WriteLine($"  Auto minus live (pp): win {f.WinBiasPoints:F1}, fallen A {f.FallenBiasPointsA:F1}, B {f.FallenBiasPointsB:F1}. {advice}");
            }
            if (plan.Mode == "tune")
            {
                using var tuning = JsonDocument.Parse(File.ReadAllText(Folder + "/tuning.json"));
                text.WriteLine($"Model review: {tuning.RootElement.GetProperty("status").GetString()} (see tuning.json for holdout and ranked candidates).");
            }
        }
        if (worlds.Count > 0)
        {
            text.WriteLine($"\nCAMPAIGN: {worlds.Count} worlds over {plan.Days} days; daily observations");
            text.WriteLine($"Mean surviving realms {worlds.Average(w => w.Realms):F1}, largest peak {worlds.Max(w => w.Health.PeakShare):P1}, seat changes {worlds.Sum(w => w.Health.SeatChanges)}");
            foreach (var group in worlds.SelectMany(w => w.Health.Warnings.Select(a => (w.Seed, Alert: a))).GroupBy(x => x.Alert.Issue))
            {
                var first = group.MinBy(x => x.Alert.Day);
                text.WriteLine($"Review {group.Key}: {group.Select(x => x.Seed).Distinct().Count()}/{worlds.Count} worlds; first seed {first.Seed}, day {first.Alert.Day} {first.Alert.Realm}");
            }
        }
        foreach (var group in careers.GroupBy(c => c.Profile))
        {
            text.WriteLine($"\nCAREERS / {group.Key}: {group.Count()} runs, {group.Count(c => c.GameOver)} ended, mean gold {group.Average(c => c.Gold):F0}, mean renown {group.Average(c => c.Renown):F1}");
            foreach (var (stage, from, to) in BalanceReport.Targets)
            {
                var days = group.Where(c => c.Stages.ContainsKey(stage)).Select(c => c.Stages[stage]).Order().ToArray();
                var median = Median(days);
                string note = plan.Days < to ? "extend horizon" : group.Count() < 5 ? "collect more careers" :
                    median == null || median > to ? "review progression bottleneck" : median < from ? "review early advancement" : "within target";
                text.WriteLine($"{stage}: {days.Length}/{group.Count()}, median {median?.ToString() ?? "-"}, target {from}-{to}; {note}");
            }
        }
        Console.WriteLine($"{Folder}/summary.txt, {Folder}/metrics.csv");
    }
}
