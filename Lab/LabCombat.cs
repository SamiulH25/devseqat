using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ironfield;

internal static partial class Lab
{
    internal sealed record Match(string Name, Company A, Company B, string? RealmA = null, string? RealmB = null, string Scenario = "field")
    {
        public int Sides => Scenario.StartsWith("siege-", StringComparison.Ordinal) ? 1 : 2;
    }
    static IEnumerable<Match> Matches()
    {
        Company Line(string role, int tier, int count, int id) => new(Armies.LineTroop(role, tier), count, role, id);
        yield return new("mirror", Line("infantry", 3, 16, 1), Line("infantry", 3, 16, 2));
        yield return new("tier", Line("infantry", 4, 12, 1), Line("infantry", 2, 24, 2));
        yield return new("mounted", Line("horse", 3, 12, 1), Line("archers", 3, 16, 2));
    }

    internal readonly record struct Sample(bool WonA, double FallenA, double FallenB, double Seconds);
    internal static Sample Measure(BattleResult result, int sideA)
    {
        double Fallen(int team)
        {
            int men = 0, fallen = 0;
            foreach (var c in result.Companies)
                if (c.Team == team) { men += c.Start; fallen += c.Fallen; }
            if (men <= 0 || fallen < 0 || fallen > men) throw new InvalidDataException("Invalid company totals");
            return (double)fallen / men;
        }
        return new(result.Winner == sideA, Fallen(sideA), Fallen(1 - sideA), result.Duration);
    }

    internal sealed class Totals
    {
        [JsonInclude] public int Count { get; private set; }
        [JsonInclude] int wins;
        [JsonInclude] double a, b, duration;
        public double? WinA => Count == 0 ? null : (double)wins / Count;
        public double? FallenA => Count == 0 ? null : a / Count;
        public double? FallenB => Count == 0 ? null : b / Count;
        public double? MeanSeconds => duration == 0 ? null : duration / Count;
        public void Add(Sample s)
        {
            Count++; if (s.WonA) wins++;
            a += s.FallenA; b += s.FallenB; duration += s.Seconds;
        }
    }

    sealed record Timeout(int Seed, int SideA);
    sealed record Fight(string Name, string A, int MenA, string B, int MenB, string RoleA, string RoleB, string? RealmA, string? RealmB, Totals Live, Totals Auto, List<Timeout> Unresolved, string Scenario, int Seeds, double? Radius95)
    {
        public double? WinLow95 => Radius95.HasValue ? Math.Max(0, Live.WinA!.Value - Radius95.Value) : null;
        public double? WinHigh95 => Radius95.HasValue ? Math.Min(1, Live.WinA!.Value + Radius95.Value) : null;
        public int SupportA => Scenario == "magic" ? 16 : 0;
        public int Timeouts => Unresolved.Count;
        public int TierA => Troops.Get(A).Tier;
        public int TierB => Troops.Get(B).Tier;
        public double? WinBiasPoints => 100 * (Auto.WinA - Live.WinA);
        public double? FallenBiasPointsA => 100 * (Auto.FallenA - Live.FallenA);
        public double? FallenBiasPointsB => 100 * (Auto.FallenB - Live.FallenB);
    }

    static string? cachedRefFolder;
    static readonly object refFolderLock = new();

    static string ReferenceFolder()
    {
        if (cachedRefFolder != null) return cachedRefFolder;
        lock (refFolderLock)
        {
            if (cachedRefFolder != null) return cachedRefFolder;
            // Conservative invalidation: rebuilds and data edits both invalidate live samples.
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            hash.AppendData(typeof(Lab).Module.ModuleVersionId.ToByteArray());
            string data = Path.Combine(AppContext.BaseDirectory, "Data");
            foreach (string file in Directory.EnumerateFiles(data, "*.json", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
            {
                hash.AppendData(System.Text.Encoding.UTF8.GetBytes(Path.GetRelativePath(data, file)));
                using var stream = File.OpenRead(file);
                hash.AppendData(SHA256.HashData(stream));
            }
            string folder = Path.Combine(Folder, "references", Convert.ToHexString(hash.GetHashAndReset()));
            Directory.CreateDirectory(folder);
            return cachedRefFolder = folder;
        }
    }

    // Share immutable battle terrain templates per (seed, ground) across matchups and side swaps in a lab batch.
    static readonly ConcurrentDictionary<(int Seed, string Key), Lazy<Terrain>> terrainTemplates = new();

    static Terrain? TemplateFor(int seed, string scenario, int sideA)
    {
        if (scenario.StartsWith("siege-", StringComparison.Ordinal)) return null;
        string key = scenario.StartsWith("terrain-", StringComparison.Ordinal) ? $"{scenario}:{sideA}" : "";
        return terrainTemplates.GetOrAdd((seed, key), _ => new Lazy<Terrain>(
            () => new Terrain(seed, Ground(scenario, sideA) with { Scale = 1 }), LazyThreadSafetyMode.ExecutionAndPublication)).Value;
    }

    static Sample? Simulate(int seed, Company left, Company right, int sideA, string scenario, List<Frame>? trace = null)
    {
        ArmySpec Army(Company c) => new(c.Troop, Troops.Get(c.Troop).Tier, Companies(c, scenario));
        var cached = trace == null ? TemplateFor(seed, scenario, sideA) : null;
        var battle = new Battle(seed, Army(left), Army(right), Options(scenario, sideA, cached));
        for (int step = 0; battle.Winner < 0 && step < 60 * 600; step++)
        {
            if (trace != null && step % 600 == 0) trace.Add(Frame.From(battle));
            battle.Update(1 / 60f);
        }
        trace?.Add(Frame.From(battle));
        return battle.Winner < 0 ? null : Measure(battle.Result(), sideA);
    }

    internal static Party[] Side(Company main, string scenario)
    {
        var party = new Party { Kind = Troops.Get(main.Troop).Wild ? PartyKind.Monster : PartyKind.Lord };
        foreach (var company in Companies(main, scenario))
        {
            var record = new CompanyRecord { Id = company.Id, Role = company.Role };
            record.Stack(company.Troop).Men = company.Count;
            party.Companies.Add(record);
        }
        return [party];
    }

    static Sample? TryReadSample(string file)
    {
        if (!File.Exists(file)) return null;
        try { return JsonSerializer.Deserialize<Sample?>(File.ReadAllText(file)); }
        catch (JsonException) { return null; } // Interrupted write: rebuild this sample.
    }

    static List<Fight> Battles(Plan plan, int workers)
    {
        if (plan.Matrix == "troops" && plan.Troop == "" && plan.Limit == int.MaxValue)
            throw new ArgumentException("Use --list to preview the full roster and --offset N --limit N to run it in batches.");
        string folder = ReferenceFolder();
        var matches = SelectMatches(plan).ToArray();
        bool useCache = plan.Mode is "resolve" or "tune";
        bool runAuto = plan.Mode != "combat";
        int hits = 0;

        if (plan.Precision == 0)
        {
            // Flatten all (match, seed, side) live runs so work-stealing saturates every worker even for small matrices.
            var slots = new Sample?[matches.Length][];
            var jobs = new List<(int Match, int SeedIdx, int Side, string File)>(matches.Length * plan.Pairs * 2);
            for (int m = 0; m < matches.Length; m++)
            {
                var match = matches[m];
                var arr = slots[m] = new Sample?[plan.Pairs * match.Sides];
                for (int s = 0; s < plan.Pairs; s++)
                {
                    int seed = plan.Seed + s;
                    for (int side = 0; side < match.Sides; side++)
                    {
                        string file = Path.Combine(folder, $"{match.Name}-{seed}-{side}.json");
                        if (useCache && TryReadSample(file) is { } cached)
                        {
                            arr[s * match.Sides + side] = cached;
                            hits++;
                        }
                        else jobs.Add((m, s, side, file));
                    }
                }
            }

            if (jobs.Count > 0)
            {
                void RunJob(int idx)
                {
                    var (m, s, side, file) = jobs[idx];
                    var match = matches[m];
                    int seed = plan.Seed + s;
                    var (left, right) = side == 0 ? (match.A, match.B) : (match.B, match.A);
                    var sample = Simulate(seed, left, right, side, match.Scenario);
                    slots[m][s * match.Sides + side] = sample;
                    if (sample != null) File.WriteAllText(file, JsonSerializer.Serialize(sample));
                }
                RunIndexed(jobs.Count, workers, RunJob);
            }

            var results = new Fight[matches.Length];
            void AggregateMatch(int m)
            {
                var match = matches[m];
                var arr = slots[m];
                var live = new Totals(); var auto = new Totals();
                var unresolved = new List<Timeout>();
                var batch = runAuto ? new Trials(match.A, match.B, match.Scenario) : null;
                double sum = 0, squares = 0;
                for (int s = 0; s < plan.Pairs; s++)
                {
                    int seed = plan.Seed + s;
                    double wins = 0;
                    for (int side = 0; side < match.Sides; side++)
                    {
                        var sample = arr[s * match.Sides + side];
                        if (sample == null)
                        {
                            Console.Error.WriteLine($"TIMEOUT {match.Name} seed={seed} sideA={side}");
                            unresolved.Add(new(seed, side));
                            continue;
                        }
                        live.Add(sample.Value);
                        if (sample.Value.WonA) wins++;
                        batch?.Roll(auto, seed, side, plan.Rolls, Rules.ResolveModel.Current);
                    }
                    double rate = wins / match.Sides;
                    sum += rate; squares += rate * rate;
                }
                double radius = Radius(plan.Pairs, sum, squares, 1);
                results[m] = new Fight(match.Name, match.A.Troop, match.A.Count, match.B.Troop, match.B.Count,
                    match.A.Role, match.B.Role, match.RealmA, match.RealmB, live, auto, unresolved, match.Scenario,
                    plan.Pairs, unresolved.Count == 0 ? radius : null);
            }
            RunIndexed(matches.Length, runAuto ? workers : 1, AggregateMatch);

            var list = new List<Fight>(results.Length);
            foreach (var fight in results)
            {
                list.Add(fight);
                Console.WriteLine($"{fight.Name}: A wins {fight.Live.WinA?.ToString("P1") ?? "n/a"} ({fight.Live.Count} live), {fight.Timeouts} timeouts" +
                    (fight.Auto.Count == 0 ? "" : $", {fight.Auto.WinA:P1} ({fight.Auto.Count} auto), bias {fight.WinBiasPoints:F1}pp"));
            }
            if (useCache) Console.WriteLine($"Cached live samples: {hits}");
            return list;
        }

        // Adaptive precision mode: steal whole matchups dynamically; seeds run sequentially per matchup up to stopping bound.
        var adaptive = new Fight[matches.Length];
        int adaptiveHits = 0;
        RunIndexed(matches.Length, workers, m =>
        {
            var match = matches[m];
            var live = new Totals(); var auto = new Totals();
            var unresolved = new List<Timeout>();
            var batch = runAuto ? new Trials(match.A, match.B, match.Scenario) : null;
            double sum = 0, squares = 0, radius = 1;
            int n = 0, checkpoint = 8, localHits = 0;
            int looks = 1 + (int)Math.Ceiling(Math.Log2(Math.Max(1, plan.Pairs / 8.0)));
            for (int seed = plan.Seed; seed < plan.Seed + plan.Pairs; seed++)
            {
                double wins = 0;
                for (int side = 0; side < match.Sides; side++)
                {
                    var (left, right) = side == 0 ? (match.A, match.B) : (match.B, match.A);
                    string file = Path.Combine(folder, $"{match.Name}-{seed}-{side}.json");
                    Sample? sample = useCache ? TryReadSample(file) : null;
                    if (sample != null) localHits++;
                    else
                    {
                        sample = Simulate(seed, left, right, side, match.Scenario);
                        if (sample == null)
                        {
                            Console.Error.WriteLine($"TIMEOUT {match.Name} seed={seed} sideA={side}");
                            unresolved.Add(new(seed, side));
                            continue;
                        }
                        File.WriteAllText(file, JsonSerializer.Serialize(sample));
                    }
                    live.Add(sample.Value);
                    if (sample.Value.WonA) wins++;
                    batch?.Roll(auto, seed, side, plan.Rolls, Rules.ResolveModel.Current);
                }
                n++;
                double rate = wins / match.Sides;
                sum += rate; squares += rate * rate;
                if (n == plan.Pairs || n == checkpoint)
                {
                    radius = Radius(n, sum, squares, looks);
                    if (unresolved.Count == 0 && 100 * radius <= plan.Precision) break;
                    checkpoint *= 2;
                }
            }
            if (localHits > 0) Interlocked.Add(ref adaptiveHits, localHits);
            adaptive[m] = new Fight(match.Name, match.A.Troop, match.A.Count, match.B.Troop, match.B.Count,
                match.A.Role, match.B.Role, match.RealmA, match.RealmB, live, auto, unresolved, match.Scenario,
                n, unresolved.Count == 0 ? radius : null);
        });

        var output = new List<Fight>(adaptive.Length);
        foreach (var fight in adaptive)
        {
            output.Add(fight);
            Console.WriteLine($"{fight.Name}: A wins {fight.Live.WinA?.ToString("P1") ?? "n/a"} ({fight.Live.Count} live), {fight.Timeouts} timeouts" +
                (fight.Auto.Count == 0 ? "" : $", {fight.Auto.WinA:P1} ({fight.Auto.Count} auto), bias {fight.WinBiasPoints:F1}pp"));
        }
        if (useCache) Console.WriteLine($"Cached live samples: {adaptiveHits}");
        return output;
    }
}
