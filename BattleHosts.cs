using Microsoft.Xna.Framework;

namespace Ironfield;

/// How an army fights, judged from who is in it: its general (BattleAI.General) and officers (BattlePosts.AiStance) play it so.
public enum Host
{
    /// A line that advances company by company, a reserve behind and horse on a flank.
    Line,
    /// Goblins, brigands, ogres: no line, everyone in at once, the outer bands after your bows.
    Mob,
    /// Wolves, spiders, bears: all of them after the soft rear.
    Pack,
    /// The raised dead: one slow mass that nothing turns.
    Dead,
    /// Skarlanders: no waiting; once one goes, every shield and axe goes with it as a wedge.
    Warband,
    /// Plate and lances: the horse hits first, at the heart of your foot.
    Knights,
    /// Crossbows and longbows behind shields: they hold and shoot, and make you come to them.
    Wall,
    /// The steppe: horse bows wear you down while foot hangs back; lancers come when you waver.
    Riders,
}

public sealed partial class Battle
{
    /// How long a shooting host stands before it gives up waiting for you and comes on.
    public const float WallPatience = 100;

    readonly Host?[] hosts = new Host?[2];
    readonly HashSet<Squad> turtled = new();
    bool warnedHorseBows;

    public Host HostOf(int team) => hosts[team] ??= JudgeHost(team);

    Host JudgeHost(int team)
    {
        var men = Units.Where(u => u.Team == team && !u.IsLeader).ToList();
        if (men.Count < 12 || Options.Duel) return Host.Line;
        float Share(Func<Unit, bool> f) => men.Count(f) / (float)men.Count;
        if (Share(u => u.Type.Wild) > 0.5f)
            return Share(u => u.Type.Has("bones") || u.Type.Has("raised")) > 0.4f ? Host.Dead
                : Share(u => u.Type.Look.Beast && !u.Mounted) > 0.5f ? Host.Pack : Host.Mob;
        if (Share(u => u.Mounted && u.Type.Ammo > 0) >= 0.25f) return Host.Riders;
        var people = men.GroupBy(u => u.Type.Culture.Split('_')[0]).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).First().Key;
        bool bows = Share(u => !u.Mounted && u.Type.Ammo > 0) >= 0.2f;
        return people switch
        {
            "northern" => Host.Warband,
            "bandit" => Host.Mob,
            "steppe" => Host.Riders,
            "azure" or "order" when Share(u => u.Mounted) >= 0.12f => Host.Knights,
            "azure" or "order" or "league" or "crimson" when bows => Host.Wall,
            _ => Host.Line,
        };
    }

    /// What your scouts say as the armies draw up.
    static string HostLine(Host h) => h switch
    {
        Host.Mob => "They come on as a mob: no line, and after your bows.",
        Host.Pack => "A pack: it will go round for the weakest.",
        Host.Dead => "The dead come on together, and will not run.",
        Host.Warband => "A war band: when one goes, they all go.",
        Host.Knights => "Their horse will strike first: get spears or shields in its way.",
        Host.Wall => "They mean to stand and shoot, and let you come.",
        Host.Riders => "Horse bows: foot will never catch them. Shield walls, bows or horse.",
        _ => "They draw up in line.",
    };

    bool HostRushes(int team) => Options.Styles[team] == AiStyle.Rush || Options.Styles[team] != AiStyle.Hold && HostOf(team) is Host.Mob or Host.Pack or Host.Warband or Host.Dead;

    /// A shooting host still standing to its bows, waiting for you.
    bool HostWaits(int team) => Time < WallPatience && (Options.Styles[team] == AiStyle.Hold
        || Options.Styles[team] != AiStyle.Rush && HostOf(team) == Host.Wall && Units.Any(u => u.Team == team && u.Active && !u.Mounted && u.Ammo > 0));

    /// Trained foot being shot by horse it cannot catch stops running after it: shields up toward the arrows, and wait.
    void ShieldUp(int team, List<Squad> foot)
    {
        bool horseBows = Squads.Any(o => o.Team != team && o.Alive > 0 && o.Cavalry && o.Units.Any(u => u.Active && u.Ammo > 0));
        foreach (var s in foot)
        {
            bool should = horseBows && s.Alive > 0 && s.FireUntil > Time && Shielded(s) && s.Units[0].Type.Tier >= 2
                && Squads.All(o => o.Team == team || o.Alive == 0 || o.Cavalry || Vector2.Distance(o.Center, s.Center) - o.Radius > 20);
            if (should)
            {
                if (turtled.Add(s)) s.Anchor = DryAnchor(s.Centroid());
                s.Order = Order.Hold;
                s.Target = null;
                if (s.CannotForm(Formation.ShieldWall) == null) s.Formation = Formation.ShieldWall;
                var from = s.FireFrom - s.Center;
                if (from.LengthSquared() > 1) s.Front = Vector2.Normalize(from);
            }
            else if (turtled.Remove(s) && s.Formation == Formation.ShieldWall) s.Formation = Formation.Line;
        }
    }
}
