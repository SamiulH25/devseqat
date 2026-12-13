using Microsoft.Xna.Framework;

namespace Ironfield;

/// Self-tests of shooting: whom a shooter marks and what his shafts are worth (BattleShooting.cs).
public static partial class SelfTest
{
    static Squad ArcheryCompany(Battle b, int team, string id, int n, float x, float z, int cols)
    {
        var s = b.AddSquad(team, Troops.Get(id), n, new Vector2(x, z), cols, team == 0 ? Vector2.UnitY : -Vector2.UnitY);
        s.Override = true;
        return s;
    }

    static void ShootersMatter()
    {
        // They pass over a shield front for men with none, though the shields stand nearer.
        var b = Battle.Empty(3);
        ArcheryCompany(b, 0, "longbowmen", 30, 0, -15, 10);
        var shields = ArcheryCompany(b, 1, "manor_foot", 40, -12, 15, 8);
        var open = ArcheryCompany(b, 1, "league_pikes", 40, 12, 22, 8);
        shields.Order = open.Order = Order.Hold;
        Run(b, 25);
        Check(open.HitsTaken > shields.HitsTaken * 2, $"bows pick the company without shields: {open.HitsTaken} hits on pikes, {shields.HitsTaken} on shields");

        // Volleys into an advance are felt before it arrives.
        int down = 0;
        for (int seed = 1; seed <= 3; seed++)
        {
            b = Battle.Empty(seed);
            var bows = ArcheryCompany(b, 0, "longbowmen", 40, 0, -40, 10);
            var foe = ArcheryCompany(b, 1, "league_pikes", 60, 0, 50, 12);
            foe.Order = Order.Charge; foe.Target = bows;
            for (int i = 0; i < 40 * 60 && !foe.Units.Any(u => u.Active && bows.Units.Any(m => Vector2.DistanceSquared(u.Pos, m.Pos) < 16)); i++) b.Update(1 / 60f);
            down += b.Units.Count(u => u.Team == 1 && u.Hp <= 0 && !u.IsLeader);
        }
        Check(down >= 15, $"40 longbows drop men of an advancing company before contact ({down} over three fields of 60)");

        // Barding turns part of a shaft, and a javelin tears at a shield far more than an arrow does.
        b = Battle.Empty(7);
        var archer = ArcheryCompany(b, 0, "longbowmen", 1, 0, 0, 1).Units[0];
        var barded = Troops.All.First(t => t.Mount is { } m && Armour.BardingStop(m.Barding) >= 0.5f);
        var bare = Troops.All.First(t => t.Mount is { } m && !m.Beast && Armour.BardingStop(m.Barding) == 0);
        float Shaft(UnitType rider)
        {
            var r = ArcheryCompany(b, 1, rider.Id, 1, 0, 20, 1).Units[0];
            float had = r.HorseHp;
            b.Hit(archer, r, archer.Type.Damage, true, region: HitRegion.Horse);
            return had - r.HorseHp;
        }
        float onBarding = Shaft(barded), onHide = Shaft(bare);
        Check(onBarding < onHide * 0.7f, $"barding turns part of an arrow ({onBarding:0} on {barded.Id}, {onHide:0} on {bare.Id})");

        float Dent(string thrower)
        {
            var from = ArcheryCompany(b, 0, thrower, 1, 4, 0, 1).Units[0];
            var man = ArcheryCompany(b, 1, "manor_foot", 1, 4, 20, 1).Units[0];
            float had = man.ShieldHp;
            b.Hit(from, man, 30, true, region: HitRegion.Shield);
            return had - man.ShieldHp;
        }
        Check(Dent("dune_skirmishers") > Dent("longbowmen") * 1.8f, "a javelin wrecks a shield faster than an arrow");

        // With the lines locked, trained bows go on shooting the men behind those fighting.
        b = Battle.Empty(5);
        var line = ArcheryCompany(b, 0, "manor_foot", 40, 0, -2, 10);
        var back = ArcheryCompany(b, 0, "longbowmen", 20, 0, -18, 10);
        var mass = ArcheryCompany(b, 1, "manor_foot", 80, 0, 6, 10);
        line.Order = Order.Hold; mass.Order = Order.Charge; mass.Target = line;
        Run(b, 15);
        int before = back.Units.Sum(u => u.Ammo);
        Run(b, 15);
        Check(before - back.Units.Sum(u => u.Ammo) >= 20, $"bows behind a locked line still find marks ({before - back.Units.Sum(u => u.Ammo)} shafts in 15 s)");
    }
}
