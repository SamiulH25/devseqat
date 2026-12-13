using Microsoft.Xna.Framework;

namespace Ironfield;

/// Self-tests of Vespra's own ways (docs/pre-demo/TROOP_DESIGN.md; BattleHollow.cs).
public static partial class SelfTest
{
    /// A copy of a troop that stands where it is put.
    static UnitType Rooted(string troop) { var t = Troops.Get(troop).Clone(); t.Speed = 0; return t; }

    /// The Black Flame: Cadets, Squires and Knights are ranks I-III. A Cadet's blow scorches the foe and the man beside him,
    /// a Squire devours a share of it and burns foes at his feet, a Knight bursts when he falls and calls the foot near him
    /// to hold and hit harder. The price is a tithe: a company unfed for a while bleeds, slowly and never to the death,
    /// and a wound or a blow brings the fire back.
    static void HollowFlame()
    {
        var line = new[] { ("signorial_cadets", 1), ("hollow_squires", 2), ("hollow_knights", 3), ("greatswords", 0), ("rose_blades", 0) };
        foreach (var (id, rank) in line) Check(Battle.HollowRankOf(Troops.Get(id)) == rank, $"{id}: Black Flame {rank}");
        Check(Battle.ShownTraits.Count(t => t.Trait.StartsWith("hollow")) == 3 && Effects.Has("hollow_hold"), "the three ranks have their card lines, and the Knights' call its effect");

        // I: a blow scorches the foe and the man beside him; a plain greatsword's does neither.
        foreach (var (troop, burns) in new[] { ("signorial_cadets", true), ("greatswords", false) })
        {
            var (b, a, foes) = StyleScene(troop, new(0, 1.3f), new(0.9f, 1.2f));
            float beside = foes[1].Hp;
            b.Hit(a, foes[0], 20, false);
            Check((foes[0].ScorchDps > 0 && foes[1].ScorchDps > 0) == burns, burns ? "his blow scorches the foe and the man beside him" : "a plain blow scorches no one");
            Check((foes[1].Hp < beside) == burns, burns ? "and the man beside takes a share of it" : "and the man beside is not touched");
            if (!burns) continue;
            // the burn goes on with the man gone, then ends
            float lit = foes[0].Hp;
            a.Pos = new Vector2(400, 400);
            for (int i = 0; i < 60 * 2; i++) b.Update(1 / 60f);
            Check(lit - foes[0].Hp >= 1, $"the fire keeps burning after the blow ({lit - foes[0].Hp:0.0} hit points in two seconds)");
            for (int i = 0; i < 60 * 3; i++) b.Update(1 / 60f);
            Check(foes[0].ScorchDps == 0, "and goes out");
        }

        // II: a share of a blow comes back as health, and foes within reach burn at his feet; not from a Cadet, not from afar.
        foreach (var (troop, devours) in new[] { ("hollow_squires", true), ("signorial_cadets", false) })
        {
            var (b, a, foes) = StyleScene(Rooted(troop), new Vector2(0, 1.3f));
            a.Hp = a.Type.MaxHp * 0.5f;
            b.Hit(a, foes[0], 30, false);
            Check((a.Hp > a.Type.MaxHp * 0.5f) == devours, devours ? "a Squire's blow comes back to him as health" : "a Cadet heals nothing");
        }
        foreach (var (troop, burns) in new[] { ("hollow_squires", true), ("greatswords", false) })
        {
            var (b, _, foes) = StyleScene(Rooted(troop), new(0, 1.2f), new(0, 9));
            for (int i = 0; i < 40; i++) b.Update(1 / 60f);
            Check((foes[0].ScorchDps > 0) == burns, burns ? "foes at a Squire's feet burn" : "foes at a plain man's feet do not");
            Check(foes[1].ScorchDps == 0, "foes out of reach do not");
        }

        // III: he bursts when he falls, which a Cadet does not; the foot near a lit Knight hold and hit harder, the horse does not.
        foreach (var (troop, bursts) in new[] { ("hollow_knights", true), ("signorial_cadets", false) })
        {
            var (b, a, foes) = StyleScene(Rooted(troop), new(0, 1.5f), new(1.5f, 2.5f), new(0, 8));
            var hp = foes.Select(f => f.Hp).ToArray();
            a.Hp = 0;
            b.Kill(a, foes[0]);
            Check((foes[0].Hp < hp[0] && foes[1].Hp < hp[1]) == bursts, bursts ? "a Knight's fall bursts over the foes at his body" : "a Cadet's fall does not");
            Check(foes[2].Hp == hp[2], "and the foe beyond its reach is untouched");
        }
        {
            var b = Battle.Empty(62);
            var knights = b.AddSquad(0, Rooted("hollow_knights"), 2, Vector2.Zero, 2, Vector2.UnitY);
            var foot = b.AddSquad(0, Troops.Get("brevon_fyrd"), 4, new(6, 0), 2, Vector2.UnitY);
            var horse = b.AddSquad(0, Troops.Get("demi_lancers"), 2, new(6, 4), 2, Vector2.UnitY);
            var far = b.AddSquad(0, Troops.Get("brevon_fyrd"), 4, new(60, 0), 2, Vector2.UnitY);
            b.AddSquad(1, Troops.Get("brevon_fyrd"), 2, new(0, 300), 2, -Vector2.UnitY);
            for (int i = 0; i < 90; i++) b.Update(1 / 60f);
            Check(foot.Mods.Damage > 0.04f && foot.Mods.Shock < -0.2f, $"foot near a lit Knight hold and hit harder ({foot.Mods.Damage:+0%;-0%} damage)");
            Check(horse.Mods.Damage < 0.01f && far.Mods.Damage < 0.01f, "horse beside him and foot far off do not");
            for (int i = 0; i < 60 * 12; i++) b.Update(1 / 60f);
            Check(b.HollowStarved(knights.Units[0]) && foot.Mods.Damage < 0.01f, "unfed, his flame sinks and calls no one");
        }

        // The tithe: unfed past its grace, a Hollow company bleeds slowly, never below a quarter, and a wound brings the fire back.
        {
            var (b, a, foe) = Tithe(Rooted("signorial_cadets"));
            var (pb, plain, _) = Tithe(Rooted("greatswords"));
            for (int i = 0; i < 60 * 4; i++) { b.Update(1 / 60f); pb.Update(1 / 60f); }
            Check(a.Hp == a.Type.MaxHp && !b.HollowStarved(a), "within its grace nothing is taken");
            for (int i = 0; i < 60 * 26; i++) { b.Update(1 / 60f); pb.Update(1 / 60f); }
            float lost = 1 - a.Hp / a.Type.MaxHp;
            Check(Vector2.Distance(a.Pos, foe.Pos) > 50, "(the foe stayed away)");
            Check(b.HollowStarved(a) && lost > 0.02f && lost < 0.08f, $"unfed, he bleeds about 0.2% a second ({lost:P1} in 30 s)");
            Check(plain.Hp == plain.Type.MaxHp, "a man of no flame does not");
            b.Hit(foe, a, 1, true); // a shaft from afar: he is wounded, so the company is fed
            float held = a.Hp;
            for (int i = 0; i < 60 * 2; i++) b.Update(1 / 60f);
            Check(!b.HollowStarved(a) && a.Hp >= held - 0.01f, "a wound brings the fire back, and the bleeding stops");
            a.Hp = a.Type.MaxHp * 0.3f;
            for (int i = 0; i < 60 * 200; i++) b.Update(1 / 60f);
            Check(a.Active && a.Hp >= a.Type.MaxHp * Battle.HollowFloor - 0.01f && a.Hp < a.Type.MaxHp * 0.3f, $"it takes him to a quarter and never kills him ({a.Hp / a.Type.MaxHp:P0} left)");
        }

        // None of it draws from the dice: the same fight twice comes out the same, to the last hit point.
        double Fight()
        {
            var b = Battle.Empty(64);
            var k = b.AddSquad(0, Troops.Get("hollow_knights"), 8, new(-5, -3), 4, Vector2.UnitY);
            var q = b.AddSquad(0, Troops.Get("hollow_squires"), 8, new(5, -3), 4, Vector2.UnitY);
            var f1 = b.AddSquad(1, Troops.Get("brevon_fyrd"), 20, new(-5, 5), 5, -Vector2.UnitY);
            var f2 = b.AddSquad(1, Troops.Get("brevon_fyrd"), 20, new(5, 5), 5, -Vector2.UnitY);
            k.Order = q.Order = f1.Order = f2.Order = Order.Charge;
            (k.Target, q.Target, f1.Target, f2.Target) = (f1, f2, k, q);
            for (int i = 0; i < 60 * 20; i++) b.Update(1 / 60f);
            Check(b.Units.Count(u => u.Dead && u.Team == 1) > 4, "the Hollow cut down the levies");
            return b.Units.Sum(u => (double)u.Hp + u.Pos.X * 1.7 + u.Pos.Y * 0.3);
        }
        Check(Fight() == Fight(), "the same fight comes out the same");
    }


    /// One man and a foe who stays far away, after a tick: (battle, man, foe).
    static (Battle b, Unit a, Unit foe) Tithe(UnitType man)
    {
        var b = Battle.Empty(63);
        var a = b.AddSquad(0, man, 1, Vector2.Zero, 1, Vector2.UnitY).Units[0];
        var foe = b.AddSquad(1, Rooted("brevon_fyrd"), 1, new(0, 300), 1, -Vector2.UnitY).Units[0];
        b.Update(1 / 60f);
        return (b, a, foe);
    }
}
