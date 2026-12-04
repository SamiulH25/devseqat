using System.Globalization;
using System.Text;

namespace Ironfield;

/// `--trace out [seed] 0 0 Sea`: a fleet fight from above (the seeds of `--naval`): hulls, planks and men every 20 s,
/// and one line a ship in `out.txt`.
public static partial class BattleTrace
{
    public static void Sea(string path, int seed)
    {
        var b = BalanceNaval.Fight(seed);
        var log = new StringBuilder($"{b.Field}, wind {b.Wind.Length():0.00}\n");
        for (int t = 0; b.Winner < 0; t++)
        {
            if (t % 20 == 0)
            {
                File.WriteAllText($"{path}-{t:000}.svg", SeaSvg(b));
                log.AppendLine($"== {t}s, ways {b.FleetWay(0)} v {b.FleetWay(1)}");
                foreach (var v in b.Vessels.Where(v => v.Afloat))
                {
                    var men = v.Squad?.Units.Where(u => u.Active).ToList() ?? new();
                    log.AppendLine($"  #{v.Id,-2} {v.Team} {v.Def.Id,-14} hp {v.Hp / v.Def.Hp,4:0%} crew {v.Crew,3:0} at {v.Pos.X,5:0},{v.Pos.Y,5:0} v {v.Speed,4:0.0} {v.Order,-6} {(v.Target is { } m ? "#" + m.Id : "-"),-4}"
                        + $" men {men.Count,2} routing {men.Count(u => u.Routing),2} {v.Squad?.Order} {(b.Linked(v) ? "linked " : "")}{(v.Struck ? "struck " : "")}{(v.Aground ? "aground " : "")}{(v.Fire > 0 ? $"fire {v.Fire:0.0}" : "")}");
                }
            }
            for (int i = 0; i < 60; i++) b.Update(1 / 60f);
        }
        log.AppendLine($"ended {b.Time:0}s winner {b.Winner}");
        foreach (var (text, at) in b.History) log.AppendLine($"  {at,5:0} {text}");
        File.WriteAllText(path + ".txt", log.ToString());
        Console.WriteLine($"trace: {path}.txt and frames, {b.Time:0}s, winner {b.Winner}");
    }

    static string SeaSvg(Battle b)
    {
        string N(float f) => f.ToString("0.0", CultureInfo.InvariantCulture);
        var s = new StringBuilder("<svg xmlns='http://www.w3.org/2000/svg' width='900' height='900' viewBox='-240 -240 480 480'><rect x='-240' y='-240' width='480' height='480' fill='#35607a'/>");
        foreach (var v in b.Vessels.Where(v => v.Afloat))
        {
            var corners = new[] { (1f, 0f), (0.6f, 1f), (-0.6f, 1f), (-1f, 0f), (-0.6f, -1f), (0.6f, -1f) }.Select(c => v.World(new(c.Item1 * v.HalfLength, c.Item2 * v.HalfBeam)));
            s.Append($"<polygon points='{string.Join(' ', corners.Select(p => $"{N(p.X)},{N(-p.Y)}"))}' fill='{(v.Struck ? "#999" : "#8a6a44")}' stroke='{(v.Team == 0 ? "#8af" : "#fa8")}'/><text x='{N(v.Pos.X)}' y='{N(-v.Pos.Y)}' font-size='7'>{v.Id} {v.Order}</text>");
        }
        foreach (var p in b.Planks.Where(p => !p.Broken))
            s.Append($"<line x1='{N(p.EndA.X)}' y1='{N(-p.EndA.Y)}' x2='{N(p.EndB.X)}' y2='{N(-p.EndB.Y)}' stroke='#fe8' stroke-width='2'/>");
        foreach (var u in b.Units)
            if (u.Active) s.Append($"<circle cx='{N(u.Pos.X)}' cy='{N(-u.Pos.Y)}' r='.7' fill='{(u.Routing ? "#fff" : u.Team == 0 ? "#1640c8" : "#c01818")}'/>");
        return s.Append($"<text x='-232' y='-225' font-size='10'>{b.Time:0}s</text></svg>").ToString();
    }
}
