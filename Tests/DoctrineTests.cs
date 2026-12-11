using Microsoft.Xna.Framework;

namespace Ironfield;

/// Self-tests of doctrines (docs/pre-demo/DOCTRINES.md; BattleDoctrine.cs).
public static partial class SelfTest
{
    static void Doctrines()
    {
        Check(Troops.Get("men_at_arms").Doctrine == Doctrine.OathGround && Troops.Get("phalanx_pikemen").Doctrine == Doctrine.OathGround && Troops.Get("valhalla_reavers").Doctrine == Doctrine.BloodDebt
            && Troops.Get("kheshig").Doctrine == Doctrine.FalseFlight, "the three pilot elites have their doctrines");

        // Oath-ground: halted, it is on; marching off, it ends.
        var b = Battle.Empty(5);
        var oath = b.AddSquad(0, Troops.Get("men_at_arms"), 12, new(0, -20), 6, Vector2.UnitY);
        b.AddSquad(1, Troops.Get("brevon_fyrd"), 8, new(0, 60), 4, -Vector2.UnitY);
        for (int i = 0; i < 90; i++) b.Update(1 / 60f);
        Check(b.DoctrineOn(oath), "a halted company keeps its oath-ground");
        oath.Order = Order.Charge;
        for (int i = 0; i < 90; i++) b.Update(1 / 60f);
        Check(!b.DoctrineOn(oath), "a charging company has left it");

        // Blood-debt: comrades cut down close together send them at the killers.
        b = Battle.Empty(6);
        var skar = b.AddSquad(0, Troops.Get("valhalla_reavers"), 12, new(0, 0), 6, Vector2.UnitY);
        var foe = b.AddSquad(1, Troops.Get("brevon_fyrd"), 8, new(0, 3), 4, -Vector2.UnitY);
        b.Update(1 / 60f);
        foreach (var u in skar.Units.Take(5).ToList()) { foe.Units[0].Pos = u.Pos + new Vector2(0, 1); b.Kill(u, foe.Units[0]); }
        Check(b.DoctrineOn(skar) && skar.Order == Order.Charge && skar.Target == foe, "comrades fall and they surge at the killers");

        // False flight: riders open the distance from a company ordered away from.
        b = Battle.Empty(7);
        var bows = b.AddSquad(0, Troops.Get("kheshig"), 10, new(0, 0), 5, Vector2.UnitY);
        var chase = b.AddSquad(1, Troops.Get("brevon_fyrd"), 8, new(0, 20), 4, -Vector2.UnitY);
        b.Update(1 / 60f);
        float before = Vector2.Distance(bows.Center, chase.Center);
        Check(b.FeignFlight(bows) == null, "they take the order");
        for (int i = 0; i < 240; i++) b.Update(1 / 60f);
        Check(Vector2.Distance(bows.Center, chase.Center) > before + 10, $"they ride away ({before:0} m to {Vector2.Distance(bows.Center, chase.Center):0} m)");
        Check(b.FeignFlight(bows) != null, "and cannot do it again at once");
    }
}
