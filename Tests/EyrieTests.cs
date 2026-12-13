using Microsoft.Xna.Framework;

namespace Ironfield;

/// Self-tests of the Eyries' own ways (docs/pre-demo/TROOP_DESIGN.md; BattleEyries.cs).
public static partial class SelfTest
{
    /// Every Eyrie troop rides and fills a company with few men; their bows put up the bow for a blade when the arrows
    /// are gone or on the order to charge; their nobles ride through a file of foot; an all-horse army storms on foot.
    static void EyrieWays()
    {
        var bows = new[] { "herd_riders", "steppe_bows", "kheshig_riders", "kheshig_youths", "noyan_squires", "kheshig" };
        foreach (var id in bows.Concat(new[] { "steppe_herdsmen", "grass_skirmishers", "steppe_lancers", "yurt_foot", "yurt_guards" }))
            Check(Troops.Get(id) is { Mount: not null, Muster: 2 }, $"{id}: rides, and counts double in a company");
        foreach (var id in bows)
        {
            var t = Troops.Get(id);
            Check(t.Ammo > 0 && t.Blade is { Ammo: 0 } blade && blade.Bowed == t && blade.Reach > 0, $"{id}: has a bow and a blade");
        }
        int Full(string id) => (int)(Rules.Cap("horse") / Rules.Weight("horse", Troops.Get(id)));
        Check(Full("steppe_herdsmen") == 30 && Full("kheshig") == 16, $"a full company is few riders ({Full("steppe_herdsmen")} recruits, {Full("kheshig")} Stormwings)");

        var field = Battle.Empty(73);
        var company = field.AddSquad(0, Troops.Get("herd_riders"), 6, Vector2.Zero, 6, Vector2.UnitY);
        field.AddSquad(1, Troops.Get("brevon_fyrd"), 6, new(0, 80), 6, -Vector2.UnitY);
        bool Blades() => company.Units.All(u => u.Type.Bowed != null);
        bool Bows() => company.Units.All(u => u.Type.Blade != null);
        field.Update(1 / 60f);
        Check(Bows(), "they start with the bow");
        company.FireAtWill = false;
        company.Order = Order.Charge;
        field.Update(1 / 60f);
        Check(Blades(), "told to hold their arrows and charge, they draw blades");
        company.FireAtWill = true;
        field.Update(1 / 60f);
        Check(Bows(), "and take up the bow again when they may shoot");
        foreach (var u in company.Units) u.Ammo = 0;
        field.Update(1 / 60f);
        Check(Blades(), "out of arrows, they draw blades");

        // One rider at the gallop into a file of five men who have their backs to him: how far along it he gets in a second.
        float Reached(UnitType rider)
        {
            var b = Battle.Empty(61);
            var a = b.AddSquad(0, rider, 1, new(0, -40), 1, Vector2.UnitY).Units[0]; // far off while the scene is set
            var file = Enumerable.Range(0, 5).Select(i => b.AddSquad(1, Troops.Get("axemen"), 1, new(0, 3 + i * 1.2f), 1, Vector2.UnitY).Units[0]).ToList();
            b.Update(1 / 60f);
            a.Pos = Vector2.Zero;
            a.Face(Vector2.UnitY);
            for (int i = 0; i < file.Count; i++) { file[i].Pos = new(0, 3 + i * 1.2f); file[i].Face(Vector2.UnitY); file[i].Vel = Vector2.Zero; }
            a.Speed = 11;
            a.Vel = a.HeadingDir * 11;
            a.Squad.Order = Order.Charge;
            for (int i = 0; i < 60; i++) b.Update(1 / 60f);
            return a.Pos.Y;
        }
        var noble = Troops.Get("noyan_squires").Blade!;
        var common = noble.Clone();
        common.Traits = Array.Empty<string>();
        float through = Reached(noble), stuck = Reached(common);
        Check(through > 7.8f && through > stuck + 1.5f, $"a noble rides through a file where another horse is held ({through:0.0} against {stuck:0.0})");

        ArmySpec Host(int team, string troop, int men) => new("Host", team, new List<Company> { new(troop, men) });
        var siege = new Battle(74, Host(0, "yurt_guards", 20), Host(1, "brevon_fyrd", 20), new BattleOptions { AutoPlayer = true, PlayerWounded = true, Siege = true, Ladders = 2, GateHp = 300 });
        Check(siege.Squads.Where(s => s.Team == 0 && s.Company != null).All(s => !s.Cavalry && s.Units.All(u => !u.Mounted)), "riders with no foot beside them storm a wall on foot");
        Console.WriteLine($"eyries: rode {through:0.0} m against {stuck:0.0} m");
    }
}
