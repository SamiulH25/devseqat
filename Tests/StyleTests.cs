using Microsoft.Xna.Framework;

namespace Ironfield;

/// Self-tests of the attack styles of tier V-VII troops (docs/archive/COMPANIONS_MAGIC.md D2, BattleStyles.cs).
public static partial class SelfTest
{
    /// One man of `troop` at the origin facing +Y, and enemy levies at `foes`, their backs to him (no block), after one
    /// tick so the spatial grid knows them: (battle, attacker, foes).
    static (Battle b, Unit a, List<Unit> foes) StyleScene(string troop, params Vector2[] foes) => StyleScene(Troops.Get(troop), foes);

    static (Battle b, Unit a, List<Unit> foes) StyleScene(UnitType troop, params Vector2[] foes)
    {
        var b = Battle.Empty(61);
        var a = b.AddSquad(0, troop, 1, Vector2.Zero, 1, Vector2.UnitY).Units[0];
        var list = foes.Select(p => b.AddSquad(1, Troops.Get("brevon_fyrd"), 1, p, 1, Vector2.UnitY).Units[0]).ToList();
        b.Update(1 / 60f);
        a.Pos = Vector2.Zero;
        a.Face(Vector2.UnitY);
        foreach (var (u, p) in list.Zip(foes)) { u.Pos = p; u.Face(Vector2.UnitY); u.Vel = Vector2.Zero; }
        b.Update(0); // rebuild the grid at the set places
        foreach (var u in list) u.Face(Vector2.UnitY); // a locked man turns at once to his foe (BattleDuelLock.cs): the scene wants their backs
        return (b, a, list);
    }

    /// A troop with its stats but no style: the same man without the drill.
    static UnitType Plain(string troop) { var t = Troops.Get(troop).Clone(); t.Style = AttackStyle.None; t.StyleRank = 0; t.Pool = Array.Empty<UnitType>(); return t; }

    /// Brevon's noble horse grows into Valour (TROOP_DESIGN.md): Gilded Squires I, Sunsteel Knights II, Oriflamme Knights
    /// III, each rank taking more of a blow until it is spent. Only the Oriflamme's aura reaches other companies, and the
    /// common sergeants have none of it.
    static void AuraKnights()
    {
        // The same blows with the same dice, once on a lit knight and once on a spent one: what share gets through.
        float Through(string troop)
        {
            float Taken(float valour)
            {
                var (c, knight, enemy) = StyleScene(troop, new Vector2(0, 2));
                float sum = 0;
                for (int i = 0; i < 60; i++)
                {
                    (knight.Valour, knight.Hp) = (valour, knight.Type.MaxHp);
                    c.Hit(enemy[0], knight, 40, true);
                    sum += knight.Type.MaxHp - knight.Hp;
                }
                return sum;
            }
            return Taken(Battle.AuraMax) / Taken(0);
        }
        string[] line = { "tourney_squires", "banner_knights", "paladin_knights" };
        for (int rank = 1; rank <= 3; rank++)
        {
            var (_, man, _) = StyleScene(line[rank - 1], new Vector2(0, 2));
            Check(man.ValourRank == rank && Battle.KnightLit(man), $"{man.Type.Name} have Valour {rank}");
            Check(man.Type.HasAura == (rank == 3), $"only the Oriflamme's aura reaches other companies ({man.Type.Name})");
        }
        var shares = line.Select(Through).ToList();
        Console.WriteLine($"valour: share of a shaft that gets through, ranks I-III: {string.Join(", ", shares.Select(x => x.ToString("P0")))}");
        Check(shares[0] < 1 && shares[1] < shares[0] && shares[2] < shares[1], "each rank of Valour takes more of a blow");
        var (_, sergeant, _) = StyleScene("demi_lancers", new Vector2(0, 2));
        Check(sergeant.ValourRank == 0 && !Battle.KnightLit(sergeant), "a Warspur Lancer has no Valour");

        var (b, a, foes) = StyleScene("paladin_knights", new Vector2(0, 2));
        for (int i = 0; i < 10 && a.Valour >= Battle.AuraMax; i++) b.Hit(foes[0], a, 40, true);
        Check(a.Valour < Battle.AuraMax, "it is paid from his pool");
        a.Valour = 0;
        a.Hp = a.Type.MaxHp;
        foes[0].Hp = 0;
        for (int i = 0; i < 60 * 20; i++) b.Update(1 / 60f);
        Check(Battle.KnightLit(a), $"and out of the blows it comes back ({a.Valour:0})");
    }

    /// D2: every tier V-VII troop has a style, from its weapon or named in the data; tiers I-IV have none; rank follows tier.
    static void StylesByTier()
    {
        foreach (var t in Troops.All.Where(t => !t.Wild && !t.Leader && t.Class != UnitClass.Caster)) // a mage's tier shows in his spells (MagesByTier)
        {
            if (t.Tier < 4) Check(t.Style == AttackStyle.None && t.StyleRank == 0, $"{t.Name} (tier {t.Tier}) has no attack style");
            else Check(t.StyleRank == t.Tier - 3, $"{t.Name}'s style rank follows its tier");
            foreach (var n in t.UpgradesTo.Select(Troops.Get).Where(n => t.Style != AttackStyle.None && n.Look.Weapon == t.Look.Weapon && n.HasShield == t.HasShield))
                Check(n.Style == t.Style && n.StyleRank > t.StyleRank, $"{n.Name} keeps {t.Name}'s style and raises it");
        }
        int styled = Troops.All.Count(t => t.Style != AttackStyle.None);
        Check(Troops.All.Where(t => !t.Wild && !t.Leader && t.Tier >= 4 && t.Class != UnitClass.Caster).All(t => t.Style != AttackStyle.None), "every tier IV-VI troop has an attack style: " + string.Join(",", Troops.All.Where(t => !t.Wild && !t.Leader && t.Tier >= 4 && t.Class != UnitClass.Caster && t.Style == AttackStyle.None).Select(t => t.Id + "/" + t.Look.Weapon)));
        Check(Enum.GetValues<AttackStyle>().Skip(1).All(s => Battle.StyleText(s).name != ""), "every style has a name for the tooltip");
        Console.WriteLine($"styles: {styled} troops with an attack style");
    }

    /// D2: a greatsword's blow carries into the man beside the target; the same man without the style hits one.
    static void SweepHitsBeside()
    {
        foreach (var (troop, sweeps) in new[] { (Troops.Get("rose_blades"), true), (Plain("rose_blades"), false) })
        {
            var (b, a, foes) = StyleScene(troop, new(0, 1.3f), new(0.9f, 1.2f));
            float hp = foes[1].Hp;
            b.Hit(a, foes[0], 20, false);
            Check((foes[1].Hp < hp) == sweeps, sweeps ? "a sweep carries into the man beside" : "a plain blow hits only its man");
        }
    }

    /// D2: a shield bash shoves and staggers a man; a lance and a close bolt throw him back.
    static void KnockThrowsBack()
    {
        var (b, a, foes) = StyleScene("sun_brothers", new Vector2(0, 1.3f));
        a.Blows = 3; // his third blow: a bash
        b.Hit(a, foes[0], 10, false);
        Check(foes[0].Pos.Y > 1.4f && foes[0].Action == UnitAction.Stagger, $"a shield bash shoves a man ({foes[0].Pos.Y - 1.3f:0.00} m) and staggers him");
        (b, a, foes) = StyleScene("sun_brothers", new Vector2(0, 1.3f));
        a.Blows = 2;
        b.Hit(a, foes[0], 10, false);
        Check(foes[0].Pos.Y < 1.35f, "the blows between bashes do not");

        (b, a, foes) = StyleScene("paladin_knights", new Vector2(0, 2.5f), new Vector2(0, 4.0f));
        float behind = foes[1].Hp;
        b.Hit(a, foes[0], 40, false, lance: true);
        Check(foes[0].Pos.Y > 3.5f || foes[0].Dead, "a lance rides a man down");
        Check(foes[1].Hp < behind, "and the horse tramples the man behind");

        (b, a, foes) = StyleScene("pavisiers", new Vector2(0, 12));
        b.Hit(a, foes[0], 5, true);
        Check(foes[0].Pos.Y > 12.4f, "a close bolt punches a man back");
    }

    /// D2: a pike thrust that lands carries on to the man behind; the plain pike stops at the first.
    static void ThrustThrough()
    {
        foreach (var (troop, through) in new[] { (Troops.Get("chapter_pikes"), true), (Plain("chapter_pikes"), false) })
        {
            var (b, a, foes) = StyleScene(troop, new(0, 2), new(0, 3.2f), new(1.5f, 3.2f));
            float hp1 = foes[1].Hp, hp2 = foes[2].Hp;
            b.Hit(a, foes[0], 20, false);
            Check((foes[1].Hp < hp1) == through, through ? "a pike thrust goes on into the man behind" : "a plain thrust stops at the first man");
            Check(foes[2].Hp == hp2, "but not into a man off its line");
        }
    }

    /// D2: Dane axes crush their way through a shield line faster than the same men swinging plainly.
    static void CrushBeatsShields()
    {
        int Kills(UnitType axes)
        {
            int dead = 0;
            for (int seed = 1; seed <= 3; seed++)
            {
                var b = Battle.Empty(940 + seed);
                var sa = b.AddSquad(0, axes, 16, new(0, -12), 8, Vector2.UnitY);
                var sb = b.AddSquad(1, Troops.Get("sworn_masters"), 16, new(0, 12), 8, -Vector2.UnitY);
                sa.Order = sb.Order = Order.Charge;
                sa.Target = sb; sb.Target = sa;
                for (int i = 0; i < 25 * 60; i++) b.Update(1 / 60f);
                dead += sb.Units.Count(u => u.Dead);
            }
            return dead;
        }
        // Skar's great axes stop below tier VI now: the crush at its full rank is a Wolfsworn axe raised to it.
        var axes = Troops.Get("wolfsworn").Clone();
        axes.StyleRank = 3;
        int crush = Kills(axes), plain = Kills(Plain("wolfsworn"));
        Console.WriteLine($"styles: Wolfsworn kill {crush} shield men in three fights, {plain} without the crush");
        Check(crush > plain, "a crush gets through shields faster than a plain axe");
    }

    /// D0 for styles: each melee style makes its men fight at least as well as the same men without it, 20 against 30
    /// tier IV-VI foes, three seeds (score: own men standing plus foes out of the fight, dead or running; one man's slack for the dice).
    static void StylesOnlyAdd()
    {
        foreach (var (troop, foe) in new[] { ("ulfhednar", "sworn_masters"), ("lily_wardens", "sworn_masters"),
                     ("chapter_pikes", "chapter_pikes"), ("paladin_knights", "paladin_knights"), ("naffatun", "valkyrie_lancers") })
        {
            float Score(UnitType t)
            {
                float score = 0;
                for (int seed = 1; seed <= 3; seed++)
                {
                    var b = Battle.Empty(950 + seed);
                    var sa = b.AddSquad(0, t, 20, new(0, -12), 10, Vector2.UnitY);
                    var sb = b.AddSquad(1, Troops.Get(foe), 30, new(0, 12), 10, -Vector2.UnitY);
                    sa.Order = sb.Order = Order.Charge;
                    sa.Target = sb; sb.Target = sa;
                    for (int i = 0; i < 40 * 60; i++) b.Update(1 / 60f);
                    score += Standing(sa) + sb.StartCount - Standing(sb); // foes dead or running both count
                }
                return score;
            }
            var styled = Troops.Get(troop);
            float with = Score(styled), without = Score(Plain(troop));
            Console.WriteLine($"styles: {styled.Name} ({Battle.StyleText(styled.Style).name}) against 30 {Troops.Get(foe).Name}: {with:0} with the style, {without:0} without");
            Check(with >= without - 1, $"{Battle.StyleText(styled.Style).name} does not make {styled.Name} fight worse");
        }
    }

    /// D2: at long range a longbow's arrows drop past a shield held to the front; a plain bow's do not.
    static void PlungingShot()
    {
        float Through(UnitType bow, bool plunge)
        {
            var (b, a, foes) = StyleScene(bow, new Vector2(0, 30));
            var t = foes[0];
            t.Face(-Vector2.UnitY); // facing the archer, shield up
            int got = 0;
            for (int i = 0; i < 400; i++)
            {
                t.Hp = t.Type.MaxHp; t.Action = UnitAction.None; t.Dead = false;
                b.Hit(a, t, 1, true, plunge: plunge);
                if (t.Hp < t.Type.MaxHp) got++;
            }
            return got / 400f;
        }
        var shields = Troops.Get("brevon_fyrd");
        Check(shields.HasShield, "levies carry a shield for this test");
        var bow = Troops.Get("forest_stalkers").Clone();
        bow.Pool = Array.Empty<UnitType>(); // the longbow itself, not the band's other arms
        bow.StyleRank = 3; bow.Style = AttackStyle.Plunge; // the style at full rank: no longbow reaches the tier that gives it any more
        float far = Through(bow, true), near = Through(bow, false), plain = Through(Plain("forest_stalkers"), true);
        Console.WriteLine($"styles: arrows past a front shield: longbow long shot {far:P0}, short shot {near:P0}, plain bow long shot {plain:P0}");
        Check(far > near + 0.05f, "a long longbow shot gets past a front shield more often than a short one");
        Check(MathF.Abs(plain - near) < 0.06f, "a plain bow's long shot is no better than its short one");
    }
}
