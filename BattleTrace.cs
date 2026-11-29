using System.Globalization;
using System.Text;
using Microsoft.Xna.Framework;

namespace Ironfield;

/// `--trace out [seed] [men] [seconds] [field]`: a headless AI battle from above. Every 10 s `out-NNN.svg` (each man a dot, each company's
/// place, order and target) and one line a company in `out.txt`: how a fight falls apart is seen here, not guessed.
public static class BattleTrace
{
    public static void Run(string path, int seed, int men, int seconds, FieldLayout field)
    {
        var rng = new Random(seed);
        var b = new Battle(seed, Armies.Divide(Armies.Large(rng, 3, 0, men)), Armies.Divide(Armies.Large(rng, 3, 1, men * 4 / 3)),
            new BattleOptions { AutoPlayer = true, Weather = new Weather(8.2f, 0, 0.1f), Cap = men * 3, Ground = TerrainParams.Meadow with { Layouts = new[] { field } } });
        var log = new StringBuilder();
        for (int t = 0; t <= seconds && b.Winner < 0; t++)
        {
            if (t % 10 == 0) { File.WriteAllText($"{path}-{t:000}.svg", Svg(b)); Note(b, t, log); }
            for (int i = 0; i < 60; i++) b.Update(1 / 60f);
        }
        log.AppendLine($"ended {b.Time:0}s winner {b.Winner}, dead {b.Units.Count(u => u.Dead && u.Team == 0)}/{b.Units.Count(u => u.Dead && u.Team == 1)}");
        foreach (var (text, at) in b.History) log.AppendLine($"  {at,5:0} {text}");
        File.WriteAllText(path + ".txt", log.ToString());
        Console.WriteLine($"trace: {path}.txt and frames, {b.Time:0}s, winner {b.Winner}");
    }

    static void Note(Battle b, int t, StringBuilder log)
    {
        foreach (int team in new[] { 0, 1 })
        {
            var men = b.Units.Where(u => u.Team == team && u.Active).ToList();
            int blows = men.Count(u => u.EnemyDist < 3), alone = men.Count(u => !u.Mounted && u.Squad != null && Vector2.Distance(u.Pos, u.Squad.Center) > u.Squad.Radius + 12);
            log.AppendLine($"== {t}s team {team}: {men.Count} up, {blows} at blows, {men.Count(u => u.Routing)} running, {alone} strayed from their company, spread {(men.Count == 0 ? 0 : men.Max(u => u.Pos.X) - men.Min(u => u.Pos.X)):0} m");
            foreach (var s in b.Squads.Where(s => s.Team == team && s.Alive > 0))
                log.AppendLine($"  #{b.Squads.IndexOf(s),-2} {s.Name,-16} {s.Alive,3}/{s.StartCount,-3} {(s.Division is { } d ? $"{d.Post}:{d.Stance}" : "general"),-18} {s.Order,-7} at {s.Center.X,5:0},{s.Center.Y,5:0} anchor {Vector2.Distance(s.Center, s.Anchor),4:0} m off"
                    + $" target {(s.Target is { } x ? $"#{b.Squads.IndexOf(x)} at {Vector2.Distance(s.Center, x.Center):0} m" : "-"),-14} cols {s.Columns,2} {(s.InContact ? "contact " : "")}{(s.BrokeRanks ? "broke-ranks " : "")}");
        }
    }

    static string Svg(Battle b)
    {
        string N(float f) => f.ToString("0.0", CultureInfo.InvariantCulture);
        var s = new StringBuilder("<svg xmlns='http://www.w3.org/2000/svg' width='1000' height='800' viewBox='-160 -128 320 256'><rect x='-160' y='-128' width='320' height='256' fill='#7c8a5c'/>");
        foreach (var f in b.Terrain.Features) s.Append($"<line x1='{N(f.A.X)}' y1='{N(-f.A.Y)}' x2='{N(f.B.X)}' y2='{N(-f.B.Y)}' stroke='#432' stroke-width='.6'/>");
        foreach (var u in b.Units)
            if (u.Active) s.Append($"<circle cx='{N(u.Pos.X)}' cy='{N(-u.Pos.Y)}' r='{(u.Mounted ? ".9" : ".55")}' fill='{(u.Routing ? "#fff" : u.Team == 0 ? "#1640c8" : "#c01818")}'/>");
        foreach (var q in b.Squads)
        {
            if (q.Alive == 0) continue;
            if (q.Target is { } t) s.Append($"<line x1='{N(q.Center.X)}' y1='{N(-q.Center.Y)}' x2='{N(t.Center.X)}' y2='{N(-t.Center.Y)}' stroke='{(q.Team == 0 ? "#8af" : "#fa8")}' stroke-width='.4'/>");
            s.Append($"<text x='{N(q.Center.X)}' y='{N(-q.Center.Y - 3)}' font-size='5' text-anchor='middle'>{b.Squads.IndexOf(q)}{(q.Cavalry ? "h" : q.Units[0].Type.Ammo > 0 ? "b" : "")} {q.Order.ToString()[..1]}</text>");
        }
        return s.Append($"<text x='-155' y='-118' font-size='8'>{b.Time:0}s  blue {b.Units.Count(u => u.Team == 0 && u.Active)}  red {b.Units.Count(u => u.Team == 1 && u.Active)}</text></svg>").ToString();
    }
}
