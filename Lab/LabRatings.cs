using System.Globalization;
using System.Text;

namespace Ironfield;

/// `--lab ratings`: how much one man of each troop moves a battle. Twelve of him join a standard army that fights the same
/// army with twelve ordinary tier 3 footmen; a calibration curve (the same fight with 0..96 ordinary men in his place) turns
/// the margin into "ordinary men per man of his". Measured under every AI style, on three armies, from both sides; the two
/// worst styles are dropped and the rest averaged.
internal static partial class Lab
{
    const int Probe = 12, Dropped = 2;
    /// Past this many ordinary men the margin is near its ceiling and reads badly.
    const int Saturated = 48;
    static readonly int[] Curve = { 0, 3, 6, 12, 18, 24, 36, 48, 72, 96 };
    static readonly (string Name, (string Role, int Men)[] Line)[] Armoury =
    {
        ("foot", [("infantry", 30), ("archers", 10)]),
        ("bows", [("infantry", 16), ("archers", 24)]),
        ("horse", [("infantry", 16), ("horse", 14), ("archers", 10)]),
    };

    internal static float TrimmedMean(IEnumerable<float> values, int drop) => values.OrderBy(v => v).Skip(drop).Average();

    /// The calibration curve read backwards: how many ordinary men give this margin. Noise is flattened so more never does worse.
    internal static float MenFor(IReadOnlyList<int> men, IReadOnlyList<float> margins, float margin)
    {
        var rising = margins.ToArray();
        for (int i = 1; i < rising.Length; i++) rising[i] = MathF.Max(rising[i], rising[i - 1]);
        if (margin <= rising[0]) return men[0];
        for (int i = 1; i < rising.Length; i++)
            if (margin <= rising[i])
                return rising[i] - rising[i - 1] < 1e-4f ? men[i] : men[i - 1] + (men[i] - men[i - 1]) * (margin - rising[i - 1]) / (rising[i] - rising[i - 1]);
        return men[^1];
    }

    /// How many of a troop stand in the probe: a beast or a mage is not fielded by the dozen.
    static int ProbeOf(UnitType t) => t.Huge || t.Class == UnitClass.Caster ? 2 : Probe;

    /// One fight, the added squad on side `side`: the share of that army still standing, less the other's.
    static float Margin(int army, string troop, int men, AiStyle style, int seed, int side)
    {
        ArmySpec Army(string extra, int n)
        {
            var list = Armoury[army].Line.Select((l, i) => new Company(Armies.LineTroop(l.Role, 3), l.Men, l.Role, i + 1)).ToList();
            if (n > 0) list.Add(new Company(extra, n, Armies.RoleOf(new Company(extra, n)), 9));
            return new ArmySpec("", 3, list);
        }
        var mine = Army(troop, men);
        var theirs = Army(Armies.LineTroop("infantry", 3), Probe);
        var options = new BattleOptions { AutoPlayer = true, PlayerWounded = true, Leaderless = true, Ground = TerrainParams.Meadow with { Layouts = null } };
        options.Styles[side] = style;
        var b = side == 0 ? new Battle(seed, mine, theirs, options) : new Battle(seed, theirs, mine, options);
        for (int step = 0; b.Winner < 0 && step < 60 * 420; step++) b.Update(1 / 60f);
        float Standing(int team)
        {
            var units = b.Units.Where(u => u.Team == team && !u.IsLeader).ToList();
            return units.Count == 0 ? 0 : units.Count(u => u.Active && !u.Routing) / (float)units.Count;
        }
        return Standing(side) - Standing(1 - side);
    }

    static int Ratings(string[] args)
    {
        int Arg(string name, int or) => Array.IndexOf(args, name) is var i and >= 0 && i + 1 < args.Length && int.TryParse(args[i + 1], out int n) && n > 0 ? n : or;
        int seeds = Arg("--seeds", 2), workers = Arg("--workers", Environment.ProcessorCount), limit = Arg("--limit", int.MaxValue);
        int only = Array.IndexOf(args, "--troop");
        var roster = Troops.All.Where(t => t.Class != UnitClass.Captain && (only < 0 || t.Id == args.ElementAtOrDefault(only + 1)))
            .OrderBy(t => t.Id, StringComparer.Ordinal).Take(limit).ToArray();
        if (roster.Length == 0) throw new ArgumentException("No such troop.");
        WarmData(Parse(["combat"]));
        var styles = Enum.GetValues<AiStyle>();
        var clock = System.Diagnostics.Stopwatch.StartNew();
        float Mean(int army, string troop, int men, AiStyle style) =>
            (float)Enumerable.Range(0, seeds).SelectMany(s => new[] { 0, 1 }.Select(side => Margin(army, troop, men, style, 1 + s, side))).Average();

        var curves = new float[Armoury.Length, styles.Length, Curve.Length];
        string footman = Armies.LineTroop("infantry", 3);
        RunIndexed(Armoury.Length * styles.Length * Curve.Length, workers, i =>
        {
            int a = i / (styles.Length * Curve.Length), s = i / Curve.Length % styles.Length, k = i % Curve.Length;
            curves[a, s, k] = Mean(a, footman, Curve[k], styles[s]);
        });
        Console.WriteLine($"Calibrated in {clock.Elapsed.TotalSeconds:F0}s. Rating {roster.Length} troops...");

        var ratings = new float[roster.Length, styles.Length];
        int done = 0;
        RunIndexed(roster.Length * styles.Length, workers, i =>
        {
            int t = i / styles.Length, s = i % styles.Length;
            var type = roster[t];
            ratings[t, s] = Enumerable.Range(0, Armoury.Length).Average(a =>
            {
                var curve = Enumerable.Range(0, Curve.Length).Select(k => curves[a, s, k]).ToArray();
                // Men who beat the whole army leave nothing to read: field a third as many and measure again.
                int n = ProbeOf(type);
                while (true)
                {
                    float worth = MenFor(Curve, curve, Mean(a, type.Id, n, styles[s]));
                    if (worth < Saturated || n == 1) return worth / n;
                    n = Math.Max(1, n / 3);
                }
            });
            int d = Interlocked.Increment(ref done);
            if (d % (styles.Length * 20) == 0) Console.WriteLine($"  {d / styles.Length}/{roster.Length} troops, {clock.Elapsed.TotalMinutes:F1} min");
        });

        var inv = CultureInfo.InvariantCulture;
        var rows = roster.Select((t, i) => (Type: t, By: styles.Select((_, s) => ratings[i, s]).ToArray()))
            .Select(x => (x.Type, x.By, Rating: TrimmedMean(x.By, Dropped))).ToList();
        var csv = new StringBuilder("id,tier,class,wild,cost,rating,per_100_gold," + string.Join(",", styles.Select(s => s.ToString().ToLowerInvariant())) + "\n");
        foreach (var r in rows)
            csv.AppendLine(string.Join(",", r.Type.Id, r.Type.Tier, r.Type.Class, r.Type.Wild ? 1 : 0, r.Type.Cost, r.Rating.ToString("0.00", inv),
                (r.Type.Cost > 0 ? 100 * r.Rating / r.Type.Cost : 0).ToString("0.00", inv), string.Join(",", r.By.Select(v => v.ToString("0.00", inv)))));
        Directory.CreateDirectory(Folder);
        File.WriteAllText(Path.Combine(Folder, "ratings.csv"), csv.ToString());
        foreach (var tier in rows.Where(r => !r.Type.Wild).GroupBy(r => r.Type.Tier).OrderBy(g => g.Key))
        {
            var sorted = tier.OrderBy(r => r.Rating).ToList();
            float median = sorted[sorted.Count / 2].Rating;
            Console.WriteLine($"tier {tier.Key}: median {median:0.00}, {sorted.Count} troops; weakest {sorted[0].Type.Id} {sorted[0].Rating:0.00}, strongest {sorted[^1].Type.Id} {sorted[^1].Rating:0.00}");
        }
        Console.WriteLine($"Wrote {Folder}/ratings.csv in {clock.Elapsed.TotalMinutes:F1} min");
        return 0;
    }
}
