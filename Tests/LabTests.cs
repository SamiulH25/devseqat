namespace Ironfield;

public static partial class SelfTest
{
    static void LabMetrics()
    {
        var plan = Lab.Parse(["quick", "--seed", "42", "--seeds", "3", "--days", "60", "--rolls", "20"]);
        Check(plan is { Seed: 42, Pairs: 3, Worlds: 3, Careers: 3, Days: 60, Rolls: 20 }, "lab workload overrides");
        Check(Lab.Parse(["progression", "--profile", "all"]).Profile == "all" && Lab.Profiles("all").Count() == 7 &&
              Lab.Profiles("cautious").Single() == Pilot.Style.Cautious, "lab selects a single career policy or the paired panel");
        foreach (string[] args in new string[][] { ["unknown"], ["combat", "--seed"], ["resolve", "--rolls", "0"],
            ["progression", "--profile", "unknown"], ["campaign", "--profile", "all"], ["quick", "--profile", "trader", "--profile", "noble"] })
        {
            bool rejected = false;
            try { Lab.Parse(args); } catch (ArgumentException) { rejected = true; }
            Check(rejected, "lab rejects invalid workload");
        }
        Check(Lab.Median([]) == null && Lab.Median([4, 7]) == 5.5 && Lab.Median([3, 4, 9]) == 4,
            "unreached stages have no median day");
        Check(Lab.Parse(["smoke"]) is { Pairs: 1, Worlds: 1, Careers: 1, Days: 3 }, "smoke bounds the world workload");
        Check(Lab.Models().Distinct().Count() == 18 && Lab.Models().First() == Rules.ResolveModel.Current,
            "tuning grid starts with the production model and contains distinct candidates");
        var tiers = Lab.Parse(["tune", "--matrix", "tiers", "--basis", "cost"]);
        var rows = Lab.SelectMatches(tiers).ToList();
        Check(rows.Count == Troops.MaxTier * (Troops.MaxTier + 1) / 2 && rows.All(m => m.A.Count > 0 && m.B.Count > 0),
            "tier matrix includes every pairing at a shared budget");
        Check(Lab.SelectMatches(tiers with { Offset = 2, Limit = 1 }).Single().Name == rows[2].Name,
            "batch offsets preserve matchup identity");
        var factions = Lab.SelectMatches(tiers with { Matrix = "factions", Basis = "numbers" }).ToList();
        Check(factions.Select(m => (m.RealmA, m.RealmB)).Distinct().Count() == Factions.All.Count * (Factions.All.Count - 1) / 2,
            "each realm faces every other realm");
        var roster = Lab.SelectMatches(tiers with { Matrix = "troops", Basis = "numbers", Troop = rows[0].A.Troop });
        Check(roster.Count() == Troops.All.Count(t => t.Class != UnitClass.Captain), "one troop faces the roster including itself");
        Check(Lab.Radius(1, 1, 1, 1) == 1 && Lab.Radius(128, 64, 32, 1) < Lab.Radius(16, 8, 4, 1) &&
              Lab.Radius(128, 64, 32, 5) > Lab.Radius(128, 64, 32, 1), "lab bounds account for repeated looks");
        var scenario = Lab.Parse(["resolve", "--matrix", "siege", "--precision", "15"]);
        Check(scenario.Precision == 15 && Lab.SelectMatches(scenario).Count(m => m.Sides == 1) == 4,
            "siege samples keep the attacker on side zero");
        Check(Lab.SelectMatches(scenario with { Matrix = "terrain" }).Count() == Enum.GetValues<FieldLayout>().Length,
            "terrain has a matchup for every layout");
        Check(Lab.SelectMatches(scenario with { Matrix = "magic" }).All(m => Troops.Get(m.A.Troop).Class == UnitClass.Caster) &&
              Lab.SelectMatches(scenario with { Matrix = "creatures" }).All(m => Troops.Get(m.A.Troop).Wild),
            "scenario rosters use caster and creature data");
        foreach (string basis in new[] { "numbers", "cost", "upkeep" })
        {
            var page = tiers with { Matrix = "troops", Basis = basis, Troop = rows[1].B.Troop };
            var expected = Lab.SelectMatches(page).Skip(12).Take(3).Select(m => m.Name);
            Check(Lab.SelectMatches(page with { Offset = 12, Limit = 3 }).Select(m => m.Name).SequenceEqual(expected),
                "roster offsets skip only eligible matchups: " + basis);
        }
        // Confirm the fast aggregate path against real campaign reports, including mixed armies,
        // both orientations, candidate loss rates, weight reuse and repeatable seed resets.
        foreach (string matrix in new[] { "core", "magic", "creatures", "siege" })
        {
            var m = Lab.SelectMatches(scenario with { Matrix = matrix }).First();
            var batch = new Lab.Trials(m.A, m.B, m.Scenario);
            var a = Lab.Side(m.A, m.Scenario); var b = Lab.Side(m.B, m.Scenario);
            foreach (var model in Lab.Models())
                for (int side = 0; side < m.Sides; side++)
                {
                    var (left, right) = side == 0 ? (a, b) : (b, a);
                    var rng = new Rng(new CampaignState { Seed = 14 + side });
                    var expected = new Lab.Totals(); var actual = new Lab.Totals();
                    for (int i = 0; i < 12; i++)
                        expected.Add(Lab.Measure(Rules.AutoResolve(left, right, rng, 1, matrix == "siege" ? 1.4f : 1, model), side));
                    batch.Roll(actual, 7, side, 12, model);
                    Check(actual.Count == expected.Count && actual.WinA == expected.WinA && actual.FallenA == expected.FallenA &&
                          actual.FallenB == expected.FallenB, $"lab aggregate matches full report: {m.Name}, side {side}, {model}");
                }
        }
        var reference = new Lab.Metric(50, 5, 8);
        Check(Lab.Classify(reference, reference) == "UNCHANGED" &&
              Lab.Classify(reference, new(55, 5, 8)) == "WARN" &&
              Lab.Classify(reference, new(46, 5, 8)) == "PASS" &&
              Lab.Classify(reference, new(75, 5, 2)) == "LOW_SAMPLE" &&
              Lab.Classify(reference, new(null, 5, 0)) == "LOW_SAMPLE", "lab flags drift without overrating small samples");
        var result = new BattleResult(1, 30, [
            new CompanyResult(0, 1, 8, 3, 1, 4, 0, [], true),
            new CompanyResult(1, 2, 4, 3, 0, 1, 0, [], true)
        ], LeaderFate.Unhurt, LeaderFate.Unhurt, 0);
        Check(Lab.Measure(result, 0) == new Lab.Sample(false, 0.5, 0.25, 30) &&
              Lab.Measure(result, 1) == new Lab.Sample(true, 0.25, 0.5, 30),
            "lab follows army A across side swaps and excludes fled from fallen");
        Check(Lab.Run(["combat", "--matrix", "troops", "--workers", "2"]) == 2,
            "lab rejects unfiltered troop matrix before launching workers");
    }
}
