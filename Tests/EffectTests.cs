using Microsoft.Xna.Framework;

namespace Ironfield;

/// Self-tests of effects and passive traits (docs/archive/COMPANIONS_MAGIC.md Part A, D3; Effects.cs, BattleEffects.cs).
public static partial class SelfTest
{
    /// A troop with its stats and style but no passive traits.
    static UnitType NoPassives(string troop)
    {
        var t = Troops.Get(troop).Clone();
        t.Passives = Array.Empty<string>();
        t.Mods = new Mods();
        t.HasAura = false;
        return t;
    }

    /// A troop given these passives: the pilots' elites have doctrines instead, so the old traits are tried on them by hand.
    static UnitType With(string troop, params string[] passives)
    {
        var t = NoPassives(troop);
        t.Passives = passives;
        t.Mods = Battle.TroopMods(t);
        return t;
    }

    /// Every effect in the data is sound, its icon can be drawn, and every troop's passives exist.
    static void EffectsValidate()
    {
        Check(!Effects.Validate().Any(), "effects.json validates: " + string.Join("; ", Effects.Validate()));
        Check(Effects.All.All(e => Kit.IconNames.Contains(e.Icon)), "every effect's icon is one the kit can draw");
        Check(Troops.All.All(t => t.Passives.All(Effects.Has)), "every troop's passives are effects in the data");
    }

    /// D3: tier V-VII troops carry passives (two, and a signature at VII where the culture has one); lower tiers none;
    /// an upgrade that keeps its weapon keeps its passives, and the weights never fall with the tier.
    static void PassivesByTier()
    {
        foreach (var t in Troops.All.Where(t => !t.Wild && !t.Leader))
        {
            if (t.Tier < 4) Check(t.Passives.Length == 0, $"{t.Name} (tier {t.Tier}) has no passives");
            else if (t.Doctrine != Doctrine.None) Check(t.Passives.Length == 0, $"{t.Name} has a doctrine in place of passives");
            else Check(t.Passives.Length >= 2, $"{t.Name} (tier {t.Tier}) has its passives");
            foreach (var n in t.UpgradesTo.Select(Troops.Get).Where(n => t.Passives.Length > 0 && n.Doctrine == Doctrine.None && n.Order == "" && n.Look.Weapon == t.Look.Weapon && n.HasShield == t.HasShield && n.Mount == null == (t.Mount == null)))
                Check(t.Passives.Take(2).SequenceEqual(n.Passives.Take(2)), $"{n.Name} keeps {t.Name}'s passives");
        }
        for (int tier = 4; tier < Troops.MaxTier; tier++)
            for (int i = 0; i < 3; i++)
                Check(Battle.PassiveWeight(tier + 1, i) >= Battle.PassiveWeight(tier, i), $"passive {i} is no weaker at tier {tier + 1} than at {tier}");
        Check(Troops.All.Where(t => t.Culture == "order" && t.Tier == 6).All(t => t.Passives.Contains("zeal")), "the Order's tier VI troops carry Zeal");
        foreach (var (troop, sig) in new[] { ("mamluk_foot", "whirlwind"),
                     ("lantern_knights", "paid_in_full") })
            Check((Troops.Get(troop).Blade ?? Troops.Get(troop)).Passives.Contains(sig), $"{Troops.Get(troop).Name} carry their culture's signature, {Effects.Get(sig).Name}");
        Check(!Troops.Get("paladin_knights").Passives.Contains("testudo") && !Troops.Get("frost_hunters").Passives.Contains("battle_fury"), "a signature only goes where it fits (no testudo on horseback, no fury for archers)");
        Console.WriteLine($"effects: {Troops.All.Count(t => t.Passives.Length > 0)} troops with passive traits");
    }

    /// The knight orders' powers: each one changes what a blow, a shaft or an aura does.
    static void OrderPowers()
    {
        // A burning blade leaves the foe alight; a howl shakes a company once.
        var (b, a, foes) = StyleScene(With("sworn_masters", "burning_blades", "winter_howl"), new(0, 1.3f), new(4, 1.3f));
        var t = foes[0];
        float nerve = t.Morale;
        b.Hit(a, t, 5, false);
        Check(t.ScorchDps > 0, "a wound from a burning blade keeps burning");
        Check(t.Morale < nerve - 15, $"the howl shakes the company it first strikes ({nerve - t.Morale:0})");

        // Marking arrows open a company to every archer.
        var (m, bow, marked) = StyleScene(With("sworn_masters", "marking_arrows"), new[] { new Vector2(0, 20) });
        m.Hit(bow, marked[0], 1, true);
        Check(marked[0].Squad!.MarkedUntil > m.Time, "a company hit by marking arrows is marked");

        // The pyre's dread falls on the other side only, and counts once; the Pearl wall steadies its own.
        var bearer = With("lily_wardens", "pyre_light", "pearl_wall");
        bearer.HasAura = true;
        var (p, warden, near) = StyleScene(bearer, new[] { new Vector2(0, 5) });
        for (int i = 0; i < 40; i++) p.Update(1 / 60f);
        Check(near[0].Mods.MoralePerSec < 0 && near[0].Mods.Steady <= 0, "the pyre takes the heart of the foe");
        Check(warden.Mods.MoralePerSec >= 0 && warden.Mods.Steady > 0 && warden.Mods.ArrowArmour >= 6, "the pearl wall holds its own");
    }

    /// D3: iron skin turns arrows (a man with it loses less to the same arrow); a fearsome man's blow shakes more.
    static void PassivesBite()
    {
        float Lost(UnitType target, bool ranged)
        {
            var (b, a, _) = StyleScene("brevon_fyrd");
            var t = b.AddSquad(1, target, 1, new(0, 1.3f), 1, Vector2.UnitY).Units[0];
            b.Update(0);
            t.Pos = new(0, 1.3f); t.Face(Vector2.UnitY); // his back to the blow: no block
            float hp = t.Hp;
            b.Hit(a, t, 40, ranged);
            return hp - t.Hp;
        }
        float with = Lost(With("sworn_masters", "fearsome", "iron_skin"), true), without = Lost(NoPassives("sworn_masters"), true); // tier VI: iron skin is his second trait
        Check(with < without, $"iron skin turns part of an arrow ({with:0.0} against {without:0.0})");
        Check(MathF.Abs(Lost(With("sworn_masters", "fearsome", "iron_skin"), false) - Lost(NoPassives("sworn_masters"), false)) < 0.01f, "but not a blade");

        float Shaken(UnitType striker)
        {
            var (b, a, foes) = StyleScene(striker, new Vector2(0, 1.3f));
            float m = foes[0].Morale;
            b.Hit(a, foes[0], 1, false);
            return m - foes[0].Morale;
        }
        Check(Shaken(With("winter_wolves", "fearsome")) > Shaken(NoPassives("winter_wolves")), "a fearsome man's blow shakes the man he strikes more");
    }

    /// D4: each culture signature does what it says.
    static void SignaturesBite()
    {
        // Testudo: a halted shield man stops most arrows even from behind.
        int Landed(UnitType target)
        {
            var (b, a, _) = StyleScene("commons_bowmen");
            var t = b.AddSquad(1, target, 1, new(0, 20), 1, Vector2.UnitY).Units[0]; // his back to the archer
            b.Update(0);
            int got = 0;
            for (int i = 0; i < 200; i++)
            {
                t.Pos = new(0, 20); t.Vel = Vector2.Zero; t.Hp = t.Type.MaxHp; t.Action = UnitAction.None;
                b.Hit(a, t, 1, true);
                if (t.Hp < t.Type.MaxHp) got++;
            }
            return got;
        }
        int testudo = Landed(With("sworn_masters", "locked_shields", "unshakeable", "testudo")), open = Landed(NoPassives("sworn_masters"));
        Check(testudo < open * 0.7f, $"a testudo stops arrows from behind ({testudo} of 200 land, {open} without)");

        // Headsmen: a blow on a sergeant falls harder than on a common man. (No Vespran troop reaches V to carry it now.)
        var headsman = With("sworn_masters", "headsmen");
        float Blow(UnitType troop, bool sergeant)
        {
            var (b, a, foes) = StyleScene("rose_blades", new Vector2(0, 1.3f));
            a.Type = troop; a.Mods = troop.Mods;
            foes[0].Sergeant = sergeant;
            float hp = foes[0].Hp = 999;
            b.Hit(a, foes[0], 30, false);
            return hp - foes[0].Hp;
        }
        Check(Blow(headsman, true) > Blow(headsman, false) * 1.5f, "headsmen strike an officer far harder");
        Check(MathF.Abs(Blow(NoPassives("rose_blades"), true) - Blow(NoPassives("rose_blades"), false)) < 0.01f, "other men do not");

        // Battle fury: the same blow is harder once half the company has fallen.
        float Fury(int alive)
        {
            var (b, a, foes) = StyleScene(With("winter_wolves", "fearsome", "iron_skin", "battle_fury"), new Vector2(0, 1.3f));
            a.Squad!.StartCount = 20;
            a.Squad.Alive = alive;
            float hp = foes[0].Hp = 999;
            b.Hit(a, foes[0], 30, false);
            return hp - foes[0].Hp;
        }
        Check(Fury(10) > Fury(20) * 1.2f, "battle fury: the fewer they are, the harder they strike");

        // Whirlwind: a Proofmaster's mace blow carries into the man beside.
        var (wb, wa, wfoes) = StyleScene(Troops.Get("mamluk_foot").Blade!, new(0, 1.3f), new(0.9f, 1.2f));
        float beside = wfoes[1].Hp;
        wb.Hit(wa, wfoes[0], 20, false);
        Check(wfoes[1].Hp < beside, "a whirlwind's blow carries into the man beside");

        // Paid in full stand while the day is not lost.
        var pb = Battle.Empty(81);
        var paid = pb.AddSquad(0, Troops.Get("lantern_knights"), 6, new(0, 0), 3, Vector2.UnitY);
        pb.AddSquad(1, Troops.Get("brevon_fyrd"), 6, new(0, 60), 3, -Vector2.UnitY);
        foreach (var u in paid.Units) u.Morale = 2;
        Run(pb, 0.2f);
        Check(paid.Units.All(u => !u.Routing && u.Morale >= 16), "paid in full: they do not run while their side holds");
    }

    /// Part A: an aura reaches the companies of its side within its radius and no others, and stops when its bearer falls.
    static void AuraReachesCompanies()
    {
        var b = Battle.Empty(71);
        var saints = b.AddSquad(0, Troops.Get("sun_templars"), 6, new(0, 0), 3, Vector2.UnitY);
        var near = b.AddSquad(0, Troops.Get("brevon_fyrd"), 6, new(12, 0), 3, Vector2.UnitY);
        var far = b.AddSquad(0, Troops.Get("brevon_fyrd"), 6, new(70, 0), 3, Vector2.UnitY);
        var foe = b.AddSquad(1, Troops.Get("brevon_fyrd"), 6, new(0, 14), 3, -Vector2.UnitY);
        foreach (var s in b.Squads) s.Order = Order.Hold;
        Run(b, 1);
        Check(near.Units.All(u => u.Mods.MoralePerSec > 0), "Zeal reaches a company of its side 12 m away");
        Check(far.Units.All(u => u.Mods.MoralePerSec == 0), "but not one 70 m away");
        Check(foe.Units.All(u => u.Mods.MoralePerSec == 0), "nor the enemy");
        foreach (var u in saints.Units) b.Kill(u, foe.Units[0]);
        Run(b, 1);
        Check(near.Units.All(u => u.Mods.MoralePerSec == 0), "it ends when its bearers fall");
    }

    /// D0 for passives: each archetype's traits make its men fight at least as well as the same men without them
    /// (20 against 30 close foes, three seeds; score as StylesOnlyAdd).
    static void PassivesOnlyAdd()
    {
        foreach (var (troop, foe) in new[] { ("rose_blades", "lily_wardens"), ("sun_brothers", "sun_brothers"),
                     ("paladin_knights", "paladin_knights"), ("valkyrie_lancers", "lily_wardens") })
        {
            float Score(UnitType t)
            {
                float score = 0;
                for (int seed = 1; seed <= 3; seed++)
                {
                    var b = Battle.Empty(960 + seed);
                    var sa = b.AddSquad(0, t, 20, new(0, -12), 10, Vector2.UnitY);
                    var sb = b.AddSquad(1, Troops.Get(foe), 30, new(0, 12), 10, -Vector2.UnitY);
                    sa.Order = sb.Order = Order.Charge;
                    sa.Target = sb; sb.Target = sa;
                    for (int i = 0; i < 40 * 60; i++) b.Update(1 / 60f);
                    score += Standing(sa) + sb.StartCount - Standing(sb);
                }
                return score;
            }
            var real = Troops.Get(troop);
            float with = Score(real), without = Score(NoPassives(troop));
            Console.WriteLine($"effects: {real.Name} ({string.Join(", ", real.Passives)}) against 30 {Troops.Get(foe).Name}: {with:0} with passives, {without:0} without");
            Check(with >= without - 1, $"passives do not make {real.Name} fight worse");
        }
    }
}
