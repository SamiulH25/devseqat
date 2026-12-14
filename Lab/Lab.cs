using System.Diagnostics;
using System.Text.Json;

namespace Ironfield;

/// Headless only. One run holds summaries, never a history of world states or battle frames.
internal static partial class Lab
{
    const string Folder = "balance/lab";
    static int MaxWorkers => Math.Max(8, Environment.ProcessorCount);
    const string Usage = "--lab [smoke|quick|standard|deep|combat|resolve|tune|campaign|progression] [--seed N] [--seeds N] [--days N] [--rolls N] [--profile average|cautious|aggressive|mercenary|noble|trader|seeker|all] [--matrix core|tiers|factions|troops|terrain|siege|magic|creatures] [--workers 1..N] [--precision PP] [--basis numbers|cost|upkeep] [--realm NAME] [--troop ID] [--offset N] [--limit N] [--list] [--perf] [--compare] or --lab baseline --accept or --lab replay [N] or --lab ratings [--seeds N] [--workers N] [--troop ID] [--limit N]";
    internal sealed record Plan(string Mode, int Seed, int Pairs, int Worlds, int Careers, int Days, int Rolls, string Profile = "average",
        string Matrix = "core", string Basis = "numbers", string Realm = "", string Troop = "", int Offset = 0, int Limit = int.MaxValue, int Precision = 0);

    internal static IEnumerable<Pilot.Style> Profiles(string name) => Enum.GetValues<Pilot.Style>()
        .Where(style => name == "all" || style.ToString().ToLowerInvariant() == name);

    internal static Plan Parse(string[] args)
    {
        string mode = args.FirstOrDefault() ?? "quick";
        var plan = mode switch
        {
            "smoke" => new Plan(mode, 1, 1, 1, 1, 3, 100),
            "quick" or "combat" or "resolve" or "tune" or "campaign" or "progression" => new Plan(mode, 1, 2, 2, 1, 30, 100),
            "standard" => new Plan(mode, 1, 20, 8, 4, 240, 200),
            "deep" => new Plan(mode, 1, 340, 50, 30, 720, 250),
            _ => throw new ArgumentException(Usage)
        };
        for (int i = 1; i < args.Length; i += 2)
        {
            if (args[i] is "--matrix" or "--basis" or "--realm" or "--troop" or "--offset" or "--limit")
            {
                if (mode is "campaign" or "progression" || i + 1 >= args.Length) throw new ArgumentException(Usage);
                string value = args[i + 1];
                plan = args[i] switch
                {
                    "--matrix" when value is "core" or "tiers" or "factions" or "troops" or "terrain" or "siege" or "magic" or "creatures" => plan with { Matrix = value },
                    "--basis" when value is "numbers" or "cost" or "upkeep" => plan with { Basis = value },
                    "--realm" => plan with { Realm = value },
                    "--troop" => plan with { Troop = value },
                    "--offset" when int.TryParse(value, out int offset) && offset >= 0 => plan with { Offset = offset },
                    "--limit" when int.TryParse(value, out int limit) && limit > 0 => plan with { Limit = limit },
                    _ => throw new ArgumentException(Usage)
                };
                continue;
            }
            if (args[i] == "--profile" && i + 1 < args.Length)
            {
                if (mode is "combat" or "resolve" or "tune" or "campaign" || !Profiles(args[i + 1]).Any() ||
                    Array.IndexOf(args, "--profile") != i) throw new ArgumentException(Usage);
                plan = plan with { Profile = args[i + 1] };
                continue;
            }
            if (i + 1 == args.Length || !int.TryParse(args[i + 1], out int n) || n < 1)
                throw new ArgumentException(Usage);
            plan = args[i] switch
            {
                "--seed" when n <= int.MaxValue - 10000 => plan with { Seed = n },
                "--seeds" when n <= 10000 => plan with { Pairs = n, Worlds = n, Careers = n },
                "--days" when n <= 10000 => plan with { Days = n },
                "--precision" when n <= 50 && mode is not ("campaign" or "progression") => plan with { Precision = n },
                "--rolls" when n <= 100000 => plan with { Rolls = n },
                _ => throw new ArgumentException(Usage)
            };
        }
        if (plan.Realm != "" && plan.Matrix != "factions" || plan.Troop != "" && plan.Matrix != "troops" ||
            plan.Matrix is ("core" or "terrain" or "siege" or "magic" or "creatures") && plan.Basis != "numbers") throw new ArgumentException(Usage);
        return plan;
    }

    public static int Run(string[] args)
    {
        if (args is ["--help"]) { Console.WriteLine(Usage); return 0; }
        try
        {
            if (args.FirstOrDefault() == "replay") return Replay(args);
            if (args.FirstOrDefault() == "ratings") return Ratings(args);
            if (args is ["baseline", "--accept"]) return Accept();
            var options = args.Where(a => a is not ("--compare" or "--perf" or "--seeker" or "--list")).ToList();
            if (options.Count == 0) options.Add("quick");
            if (args.Contains("--seeker")) options.AddRange(["--profile", "seeker"]);
            int workers = 1, w = options.IndexOf("--workers");
            if (w >= 0)
            {
                if (!int.TryParse(options.ElementAtOrDefault(w + 1), out workers) || workers < 1 || workers > MaxWorkers)
                    throw new ArgumentException(Usage);
                options.RemoveRange(w, 2);
            }
            var plan = Parse(options.ToArray());
            if (args.Contains("--list")) return ListMatches(plan);
            return Execute(plan, args.Contains("--compare"), args.Contains("--perf"), workers);
        }
        catch (Exception e) when (e is ArgumentException or IOException or JsonException or InvalidDataException)
        {
            Console.Error.WriteLine(e.Message);
            return 2;
        }
    }

    static int Execute(Plan plan, bool compare, bool perf, int workers)
    {
        var baseline = compare ? ReadBaseline(plan) : null;
        long start = Stopwatch.GetTimestamp(), last = start;
        void Timing(string label)
        {
            if (!perf) return;
            long now = Stopwatch.GetTimestamp();
            Console.WriteLine($"{label}: {Stopwatch.GetElapsedTime(last, now).TotalSeconds:F3}s");
            last = now;
        }
        Directory.CreateDirectory(Folder);
        bool all = plan.Mode is "smoke" or "quick" or "standard" or "deep";
        if ((all || plan.Mode is "combat" or "resolve" or "tune") && plan.Matrix == "troops" && plan.Troop == "" && plan.Limit == int.MaxValue)
            throw new ArgumentException("Use --list to preview the full roster and --offset N --limit N to run it in batches.");
        if (workers > 1) WarmData(plan);
        var (fights, worlds, careers) = Collect(plan, workers, Timing);
        if (plan.Mode == "tune")
        {
            Evaluate(plan, fights, workers);
            Timing("Tuning");
        }
        Diagnose(plan, fights);
        int status = Report(plan, fights, worlds, careers, baseline);
        if (perf)
        {
            using var process = Process.GetCurrentProcess();
            Console.WriteLine($"Lab total: {Stopwatch.GetElapsedTime(start).TotalSeconds:F3}s, peak working set {process.PeakWorkingSet64 / 1048576.0:F1} MiB");
        }
        return status;
    }

    internal static double? Median(int[] sorted) => sorted.Length == 0 ? null :
        (sorted[(sorted.Length - 1) / 2] + sorted[sorted.Length / 2]) / 2.0;

    sealed record World(int Seed, int Day, int Realms, double LargestShare, int Lords, int Wars, WorldHealth Health);
    static World Observe(int seed, int days)
    {
        var c = Campaign.New(seed);
        c.Player.Cooldown = 1e6f;
        var health = new WorldHealth(c);
        // Same passive observer as BalanceReport.Realms; dismiss player-only prompts.
        for (int h = 0; h < days * 24 && !c.S.GameOver; h++)
        {
            c.Tick(1);
            c.Encounter = null; c.Arrived = null; c.S.Event = null; c.Beat = null; c.Report = null;
            if ((h + 1) % 24 == 0 || c.S.GameOver)
                health.Sample(c, (h + 1) % 168 == 0 || h + 1 == days * 24 || c.S.GameOver);
        }
        var factions = Enumerable.Range(0, c.S.Factions.Count);
        var world = new World(seed, c.Day, factions.Count(c.Alive),
            factions.Max(f => c.S.Provinces.Count(p => p.Faction == f)) / (double)c.S.Provinces.Count,
            c.S.Parties.Count(p => p.Kind == PartyKind.Lord), c.S.Wars.Count(w => w.Active), health);
        var end = health.History[^1];
        Console.WriteLine($"World {seed}: day {c.Day}, {world.Realms} realms, peak {health.PeakShare:P1}, {world.Wars} wars, " +
            $"{health.SeatChanges} seat changes, {end.Caravans} caravans, prosperity {end.Prosperity:F1}");
        foreach (var warning in health.Warnings) Console.WriteLine($"WARN day {warning.Day} {warning.Realm}: {warning.Issue}");
        return world;
    }

    sealed record Career(string Profile, int Seed, int Day, bool GameOver, int Battles, int Won, int Promotions,
        int Men, double Gold, double Renown, int Vigils, int Rites, int LotsBought, int WorkTaken, int Talks, int SeatsTaken, Dictionary<string, int> Stages);
    static Career Play(int seed, int days, Pilot.Style profile)
    {
        var c = Campaign.New(seed);
        var pilot = new Pilot(c) { Profile = profile, Seeker = profile == Pilot.Style.Seeker };
        pilot.Run(days * 24);
        Console.WriteLine($"Career {profile} {seed}: day {c.Day}, {c.Stage}, {pilot.Won}/{pilot.Battles} won, {pilot.Promotions} promotions");
        return new(profile.ToString().ToLowerInvariant(), seed, c.Day, c.S.GameOver, pilot.Battles, pilot.Won, pilot.Promotions,
            c.Player.Men, c.S.Gold, c.Captain.Renown, pilot.Vigils, pilot.Rites, pilot.LotsBought, pilot.WorkTaken, pilot.Talks, pilot.Taken, pilot.StageDay);
    }
}
