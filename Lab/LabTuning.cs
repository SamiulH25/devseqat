namespace Ironfield;

internal static partial class Lab
{
    // The harness reads only winner and fallen fractions. Precompute exact per-stack loss
    // shares once; leave the production dice, rounding and per-stack caps in Rules.
    sealed class Losses
    {
        readonly (int Men, float Share)[] stacks;
        readonly int men;
        readonly float weight;

        public Losses(Party[] parties)
        {
            stacks = parties.SelectMany(p => p.Companies).SelectMany(c => c.Stacks).Where(s => s.Men > 0)
                .Select(s => (s.Men, Rules.LossWeight(s))).ToArray();
            men = stacks.Sum(s => s.Men);
            weight = stacks.Sum(s => s.Share);
            if (men == 0) throw new InvalidDataException("Empty lab army");
        }

        public double Fraction(float loss)
        {
            int total = Rules.TotalFallen(men, loss), fallen = 0;
            foreach (var stack in stacks) fallen += Rules.StackFallen(stack.Men, stack.Share, total, weight);
            return (double)fallen / men;
        }
    }

    internal sealed class Trials
    {
        readonly Party[] a, b;
        readonly Losses lossesA, lossesB;
        readonly string scenario;
        readonly float wall;
        readonly CampaignState stream = new();
        readonly (float Edge, float Left, float Right)?[] weights = new (float, float, float)?[2];

        internal Trials(Company first, Company second, string scenario)
        {
            a = Side(first, scenario); b = Side(second, scenario);
            lossesA = new(a); lossesB = new(b);
            this.scenario = scenario;
            wall = scenario.StartsWith("siege-", StringComparison.Ordinal)
                ? Campaign.WallFactor(FortressTown(scenario), scenario != "siege-gate", [], false) : 1;
        }

        internal (float Left, float Right) Weights(int seed, int side)
        {
            var (left, right) = side == 0 ? (a, b) : (b, a);
            float edge = scenario.StartsWith("terrain-", StringComparison.Ordinal)
                ? Campaign.GroundEdge(Ground(scenario, side), left, right, seed) : 1;
            if (weights[side] is { } cached && cached.Edge == edge) return (cached.Left, cached.Right);
            var (x, y) = Rules.AutoWeights(left, right, edge, wall);
            weights[side] = (edge, x, y);
            return (x, y);
        }

        internal Sample Next(float left, float right, int side, Rng rng, Rules.ResolveModel model)
        {
            var (winner, loss0, loss1) = Rules.ResolveRoll(left, right, rng, model);
            return new(winner == side, lossesA.Fraction(side == 0 ? loss0 : loss1),
                lossesB.Fraction(side == 0 ? loss1 : loss0), 0);
        }

        public void Roll(Totals totals, int seed, int side, int rolls, Rules.ResolveModel model)
        {
            stream.Seed = unchecked(seed * 2 + side);
            stream.Rng = 0;
            var rng = new Rng(stream);
            var (left, right) = Weights(seed, side);
            for (int i = 0; i < rolls; i++) totals.Add(Next(left, right, side, rng, model));
        }
    }

    internal static IEnumerable<Rules.ResolveModel> Models()
    {
        yield return Rules.ResolveModel.Current;
        foreach (float spread in new[] { 0.15f, 0.25f })
            foreach (float winner in new[] { 0.45f, 0.3f, 0.55f })
                foreach (var (min, max) in new[] { (0.45f, 0.75f), (0.3f, 0.6f), (0.6f, 0.9f) })
                {
                    var model = new Rules.ResolveModel(spread, winner, min, max);
                    if (model != Rules.ResolveModel.Current) yield return model;
                }
    }

    sealed record Score(double WinErrorPP, double FallenErrorPP)
    {
        public double Combined => (WinErrorPP + FallenErrorPP) / 2;
    }

    // Split by whole matchup, keeping both orientations and every seed in the same partition.
    static Score[] Scores(Plan plan, Rules.ResolveModel[] models, List<Fight> cases, int workers)
    {
        var caseWins = new double[cases.Count][];
        var caseFallen = new double[cases.Count][];
        RunIndexed(cases.Count, workers, c =>
        {
            var f = cases[c];
            var w = caseWins[c] = new double[models.Length];
            var fl = caseFallen[c] = new double[models.Length];
            bool nonSiege = !f.Scenario.StartsWith("siege-", StringComparison.Ordinal);
            Trials? batch = null;
            for (int i = 0; i < models.Length; i++)
            {
                var predicted = f.Auto;
                if (models[i] != Rules.ResolveModel.Current)
                {
                    batch ??= new Trials(new(f.A, f.MenA, f.RoleA, 1), new(f.B, f.MenB, f.RoleB, 2), f.Scenario);
                    predicted = new Totals();
                    for (int seed = plan.Seed; seed < plan.Seed + f.Seeds; seed++)
                    {
                        batch.Roll(predicted, seed, 0, plan.Rolls, models[i]);
                        if (nonSiege) batch.Roll(predicted, seed, 1, plan.Rolls, models[i]);
                    }
                }
                w[i] = Math.Abs((predicted.WinA - f.Live.WinA)!.Value);
                fl[i] = Math.Abs((predicted.FallenA - f.Live.FallenA)!.Value) + Math.Abs((predicted.FallenB - f.Live.FallenB)!.Value);
            }
        });
        var wins = new double[models.Length];
        var fallen = new double[models.Length];
        for (int c = 0; c < cases.Count; c++)
            for (int i = 0; i < models.Length; i++)
            {
                wins[i] += caseWins[c][i];
                fallen[i] += caseFallen[c][i];
            }
        return wins.Select((win, i) => new Score(100 * win / cases.Count, 50 * fallen[i] / cases.Count)).ToArray();
    }

    static void Evaluate(Plan plan, List<Fight> fights, int workers = 1)
    {
        string path = Folder + "/tuning.json";
        if (fights.Any(f => f.Timeouts != 0))
        {
            Save(path, new { plan, status = "TIMEOUT" });
            return;
        }
        var unique = fights.DistinctBy(f => string.CompareOrdinal(f.A, f.B) <= 0
            ? (f.A, f.MenA, f.B, f.MenB, f.Scenario) : (f.B, f.MenB, f.A, f.MenA, f.Scenario)).ToList();
        var train = unique.Where((_, i) => i % 3 != 2).ToList();
        var holdout = unique.Where((_, i) => i % 3 == 2).ToList();
        if (holdout.Count == 0) throw new ArgumentException("Tuning needs at least three distinct matchups.");
        var models = Models().ToArray();
        var scores = Scores(plan, models, train, workers);
        var ranked = models.Select((model, i) => new { model, score = scores[i] })
            .OrderBy(row => row.score.Combined).ToList();
        var best = ranked[0];
        var current = ranked.Single(row => row.model == Rules.ResolveModel.Current);
        var validation = Scores(plan, [current.model, best.model], holdout, workers);
        var before = validation[0];
        var after = validation[1];
        string status = fights.Any(f => f.Seeds < 5) || holdout.Count < 3 ? "LOW_SAMPLE" :
            best.score.Combined < current.score.Combined && after.Combined < before.Combined ? "REVIEW_CANDIDATE" : "KEEP_CURRENT";
        Save(path, new { plan, status, training = train.Select(f => f.Name), validation = holdout.Select(f => f.Name),
            current, ranked, before, after });
        Console.WriteLine($"{status}: training {current.score.Combined:F2} -> {best.score.Combined:F2}pp, holdout {before.Combined:F2} -> {after.Combined:F2}pp; {path}");
    }
}
