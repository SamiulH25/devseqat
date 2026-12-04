using System.Globalization;
using System.Text;
using Microsoft.Xna.Framework;

namespace Ironfield;

/// `--trace out [seed] [men] [seconds] [field]`: a headless AI battle from above. Every 10 s `out-NNN.svg` (each man a dot, each company's
/// place, order and target) and one line a company in `out.txt`: how a fight falls apart is seen here, not guessed.
public static partial class BattleTrace
{
    public static void Run(string path, int seed, int men, int seconds, FieldLayout field)
    {
        var rng = new Random(seed);
        var b = new Battle(seed, Armies.Divide(Armies.Large(rng, 3, 0, men)), Armies.Divide(Armies.Large(rng, 3, 1, men * 4 / 3)),
            new BattleOptions { AutoPlayer = true, Weather = new Weather(8.2f, 0, 0.1f), Cap = men * 3, Ground = TerrainParams.Meadow with { Layouts = new[] { field } } });
        var log = new StringBuilder();
        double overlapSum = 0, straySum = 0, contactSum = 0;
        int samples = 0, contactSamples = 0;
        float firstContact = -1, firstBreak = -1;
        for (int t = 0; t <= seconds && b.Winner < 0; t++)
        {
            if (t % 10 == 0) { File.WriteAllText($"{path}-{t:000}.svg", Svg(b)); Note(b, t, log); }
            // CS1: sample overlap, stray, contact, and first-contact -> first-break metrics every second.
            int footAll = 0, footOverlap = 0, footStray = 0, footBlows = 0;
            bool anyContact = false;
            foreach (var s in b.Squads)
            {
                if (s.Alive == 0 || s.Cavalry) continue;
                if (s.InContact) anyContact = true;
                int routing = 0;
                foreach (var u in s.Units)
                {
                    if (!u.Active) continue;
                    if (u.Routing) { routing++; continue; }
                    footAll++;
                    if (u.EnemyDist < 3f) footBlows++;
                    if (Vector2.Distance(u.Pos, s.Center) > s.Radius + 12f) footStray++;
                    foreach (var o in b.Squads)
                    {
                        if (o == s || o.Team != s.Team || o.Alive == 0 || o.Order != Order.Hold) continue;
                        if (Vector2.DistanceSquared(u.Pos, o.Center) < o.Radius * o.Radius * 0.72f) { footOverlap++; break; }
                    }
                }
                if (firstContact >= 0 && firstBreak < 0 && s.StartCount >= 6 && routing * 5 >= s.Alive * 2)
                    firstBreak = b.Time;
            }
            if (anyContact && firstContact < 0) firstContact = b.Time;
            if (footAll > 0)
            {
                overlapSum += footOverlap / (double)footAll;
                straySum += footStray / (double)footAll;
                samples++;
                if (anyContact) { contactSum += footBlows / (double)footAll; contactSamples++; }
            }
            for (int i = 0; i < 60; i++) b.Update(1 / 60f);
        }
        double ovPct = samples > 0 ? overlapSum / samples * 100 : 0;
        double stPct = samples > 0 ? straySum / samples * 100 : 0;
        double ctPct = contactSamples > 0 ? contactSum / contactSamples * 100 : 0;
        string breakStr = firstContact >= 0 && firstBreak >= 0 ? $"{firstBreak - firstContact:0.0}s" : "none";
        string summary = $"metrics: overlap {ovPct:0.0}%, stray {stPct:0.0}%, contact {ctPct:0.0}%, contact->break {breakStr}";
        log.AppendLine(summary);
        log.AppendLine($"ended {b.Time:0}s winner {b.Winner}, dead {b.Units.Count(u => u.Dead && u.Team == 0)}/{b.Units.Count(u => u.Dead && u.Team == 1)}");
        foreach (var (text, at) in b.History) log.AppendLine($"  {at,5:0} {text}");
        File.WriteAllText(path + ".txt", log.ToString());
        Console.WriteLine($"trace: {path}.txt and frames, {b.Time:0}s, winner {b.Winner} | {summary}");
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
