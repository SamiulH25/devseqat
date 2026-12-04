using Microsoft.Xna.Framework;

namespace Ironfield;

/// `--naval [battles]`: random AI fleets fight it out; prints how the fights are decided against docs/post-demo/NAVAL.md NV2's targets.
public static class BalanceNaval
{
    /// Two random fleets of one people each on a random water and wind, drawn up to face each other.
    public static NavalSpec Armada(Random rng)
    {
        var spec = new NavalSpec { Field = (SeaField)rng.Next(4), State = rng.NextSingle() * 0.8f };
        var peoples = Hulls.All.Select(h => h.People).Distinct().ToArray();
        int count = rng.Next(3, 6);
        for (int team = 0; team < 2; team++)
        {
            var hulls = Hulls.All.Where(h => h.People == peoples[rng.Next(peoples.Length)]).ToArray();
            if (hulls.Length == 0) hulls = Hulls.All.ToArray();
            int ships = Math.Clamp(count + rng.Next(-1, 2), 2, 6);
            float bows = 0.15f + rng.NextSingle() * 0.35f, gap = spec.Field == SeaField.Estuary ? 22 : 45;
            for (int i = 0; i < ships; i++)
            {
                var hull = hulls[rng.Next(hulls.Length)];
                int men = Math.Min(hull.Hold, 50), archers = (int)(men * bows), spears = (men - archers) * 2 / 5;
                float x = (i - (ships - 1) / 2f) * gap, y = team == 0 ? -150 : 80;
                spec.Ships.Add(new ShipSpec
                {
                    Hull = hull.Id, Team = team, X = x, Y = y, Yaw = team == 0 ? MathHelper.PiOver2 : -MathHelper.PiOver2,
                    Men = { new() { Troop = UnitType.Shieldman.Id, Count = men - archers - spears }, new() { Troop = UnitType.Spearrunner.Id, Count = spears }, new() { Troop = UnitType.Bowman.Id, Count = archers } },
                });
            }
        }
        return spec;
    }

    public static Battle Fight(int seed, NavalSpec? spec = null)
    {
        var rng = new Random(seed);
        spec ??= Armada(rng);
        var none = new ArmySpec("fleet", 0, new List<Company>());
        return new Battle(seed, none, none, new BattleOptions
        {
            Naval = spec, AutoPlayer = true, Cap = 2000,
            Weather = new Weather(12, rng.NextSingle() < 0.2f ? 0.6f : 0, 0, false, 0.3f + rng.NextSingle() * 0.7f, rng.NextSingle() * MathF.Tau),
        });
    }

    public static void Run(int battles)
    {
        Fight(0); // load the data tables before the threads share them
        var done = new BattleResult[battles];
        var ways = new (SeaWay? A, SeaWay? B)[battles];
        Parallel.For(0, battles, i =>
        {
            var b = Fight(1000 + i);
            while (b.Winner < 0) b.Update(1 / 60f);
            done[i] = b.Result();
            ways[i] = (b.FleetWay(0), b.FleetWay(1));
        });
        // a battle is decided by what took most of the beaten side's ships
        var decided = done.Select(res => res.Vessels.Where(v => v.Team != res.Winner && v.LostBy != null).GroupBy(v => v.LostBy!.Value)
            .OrderByDescending(g => g.Count()).ThenBy(g => g.Key).Select(g => g.Key.ToString()).FirstOrDefault() ?? "Men").ToList();
        var times = done.Select(res => res.Duration).OrderBy(t => t).ToList();
        Console.WriteLine($"naval: {battles} fleet fights; side 0 won {done.Count(d => d.Winner == 0)}, side 1 {done.Count(d => d.Winner == 1)}");
        Console.WriteLine("  decided by: " + string.Join(", ", decided.GroupBy(w => w).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count() * 100 / battles}%")));
        Console.WriteLine($"  length: median {times[battles / 2] / 60:0.0} min, shortest {times[0] / 60:0.0}, longest {times[^1] / 60:0.0}; timed out {times.Count(t => t >= Battle.SeaTimeLimit)}");
        Console.WriteLine($"  a ship struck or got away: {done.Count(d => d.Vessels.Any(v => v.Struck || v.Escaped)) * 100 / battles}% of fights");
        var all = done.SelectMany(d => d.Vessels).ToList();
        Console.WriteLine($"  ships: {all.Count}; struck {all.Count(v => v.Struck)}, sunk {all.Count(v => v.Sunk)}, escaped {all.Count(v => v.Escaped)}");
        Console.WriteLine("  ships lost to: " + string.Join(", ", all.Where(v => v.LostBy != null).GroupBy(v => v.LostBy!.Value).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count()}")));
        for (int i = 0; i < battles; i++)
            if (done[i].Duration >= Battle.SeaTimeLimit) Console.WriteLine($"  timed out: seed {1000 + i}, {ways[i].A} v {ways[i].B}: " + string.Join("; ", done[i].Vessels.Select(v => $"{v.EndTeam} {v.Hull} {(v.Struck ? "struck" : v.Sunk ? "sunk" : v.Escaped ? "gone" : "afloat")} {v.Companies.Sum(c => c.Standing)}")));
        Console.WriteLine("  fleet ways chosen: " + string.Join(", ", ways.SelectMany(w => new[] { w.A, w.B }).GroupBy(w => w).Select(g => $"{g.Key} {g.Count()}")));
    }
}
