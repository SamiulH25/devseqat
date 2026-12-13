using Microsoft.Xna.Framework;

namespace Ironfield;

/// Self-tests of melee from the ranks and company tactics (docs/archive/MELEE.md): lines that hold, rear ranks that wait,
/// men stepping into gaps, companies fighting their own foe.
public static partial class SelfTest
{
    /// Two companies of `troop` 30 m apart, charging each other: (yours, theirs).
    static (Battle b, Squad a, Squad e) Clash(int seed, string troopA, string troopE, int n = 24, int cols = 8, float gap = 24)
    {
        var b = Battle.Empty(seed);
        var a = b.AddSquad(0, Troops.Get(troopA), n, new(0, -gap / 2), cols, Vector2.UnitY);
        var e = b.AddSquad(1, Troops.Get(troopE), n, new(0, gap / 2), cols, -Vector2.UnitY);
        a.Order = e.Order = Order.Charge;
        a.Target = e;
        e.Target = a;
        return (b, a, e);
    }

    /// Armour by kind (Armour.cs): plate turns a cut and most of a thrust but not a mace; mail stops a cut better than a
    /// point; a thrust of a blade is a point; creatures keep flat armour.
    static void ArmourByKind()
    {
        float Soak(CoatKind c, BlowKind k) => Battle.CoatSoak(c, k, 34, 16, 0);
        Check(Soak(CoatKind.Plate, BlowKind.Cut) < Soak(CoatKind.Plate, BlowKind.Pierce) && Soak(CoatKind.Plate, BlowKind.Pierce) < Soak(CoatKind.Plate, BlowKind.Blunt), "plate stops a cut best, then a point, a blow least");
        Check(Soak(CoatKind.Mail, BlowKind.Cut) < Soak(CoatKind.Mail, BlowKind.Pierce), "mail stops a cut better than a point");
        Check(Soak(CoatKind.Padded, BlowKind.Blunt) < Soak(CoatKind.Mail, BlowKind.Blunt), "a padded coat softens a blow better than mail");
        Check(Soak(CoatKind.Plate, BlowKind.Cut) < Soak(CoatKind.Cloth, BlowKind.Cut) * 0.5f, "an edge does less than half on plate than on cloth");
        var b = Battle.Empty(46);
        var sword = b.AddSquad(0, Troops.Get("patrician_guard"), 1, new(0, 0), 1, Vector2.UnitY).Units[0];
        var mace = Troops.All.First(t => !t.Wild && t.Hits == BlowKind.Blunt && t.Ammo == 0);
        Check(sword.Type.Coat == CoatKind.Plate && sword.Type.Hits == BlowKind.Cut, "patrician guard wear plate and cut");
        sword.Swing = AttackDir.Thrust;
        Check(Battle.BlowOf(sword, false, false) == BlowKind.Pierce, "a sword's thrust is a point");
        sword.Swing = AttackDir.Left;
        Check(Battle.BlowOf(sword, false, false) == BlowKind.Cut && Battle.BlowOf(sword, false, true) == BlowKind.Pierce, "a sword's swing cuts, a couched lance pierces");
        Console.WriteLine($"  armour: 34 dmg on 16 armour: plate cut {Soak(CoatKind.Plate, BlowKind.Cut):0.0} pierce {Soak(CoatKind.Plate, BlowKind.Pierce):0.0} blunt {Soak(CoatKind.Plate, BlowKind.Blunt):0.0}; mail cut {Soak(CoatKind.Mail, BlowKind.Cut):0.0}; cloth cut {Soak(CoatKind.Cloth, BlowKind.Cut):0.0} ({mace.Id} hits blunt)");
    }

    /// What a blow meets decides what it sounds like and whether it bleeds (docs/pre-demo/CONTACT_COMBAT.md CC1).
    static void BlowsSoundTrue()
    {
        Check(!Armour.Bleeds(CoatKind.Plate, BlowKind.Cut, 0.9f) && !Armour.Bleeds(CoatKind.Mail, BlowKind.Blunt, 0.9f), "an edge never opens plate, a blow never opens mail");
        Check(Armour.Bleeds(CoatKind.Cloth, BlowKind.Cut, 0.2f) && Armour.Bleeds(CoatKind.Plate, BlowKind.Pierce, 0.7f), "cloth always bleeds, a point that beats plate does too");
        var b = Battle.Empty(47);
        var knight = b.AddSquad(1, Troops.Get("patrician_guard"), 1, new(0, 1.5f), 1, -Vector2.UnitY).Units[0];
        var peasant = b.AddSquad(1, Troops.All.First(t => !t.Wild && t.Coat == CoatKind.Cloth && t.Ammo == 0 && t.Mount == null), 1, new(1.5f, 0), 1, -Vector2.UnitX).Units[0];
        var sword = b.AddSquad(0, Troops.Get("manor_foot"), 1, new(0, 0), 1, Vector2.UnitY).Units[0];
        sword.Swing = AttackDir.Right;
        foreach (var (t, bleeds) in new[] { (knight, false), (peasant, true) })
        {
            t.Facing = MathF.Atan2(t.Pos.X, t.Pos.Y) + MathF.PI; // back turned: no guard catches it
            b.Sounds.Clear();
            b.Hit(sword, t, 30, false);
            var heard = b.Sounds.Select(s => s.Cue).ToList();
            Check(t.Bled == bleeds && heard.Any(Synth.DrawsBlood) == bleeds, $"{t.Type.Id}: blood {bleeds}, heard {string.Join(" ", heard)}");
        }
    }

    /// Each part of a man wears its own piece, and the average over the parts stays near his old armour (CC2).
    static void ArmourByRegion()
    {
        foreach (var t in Troops.All.Where(t => !t.Wild))
        {
            Check(t.Regional, $"{t.Id}: dressed by region");
            float mean = Enum.GetValues<HitRegion>().Where(r => r <= HitRegion.Leg).Sum(r => t.CoverOf(r).Armor * Armour.Share(r));
            Check(mean >= t.Armor * 0.7f && mean <= t.Armor * 1.15f, $"{t.Id}: mean region armour {mean:0.0} against {t.Armor:0.0}");
        }
        // A man's average wound over all his parts stays near what the body-only rule dealt him.
        var ratios = new List<float>();
        foreach (var t in Troops.All.Where(t => !t.Wild))
            foreach (var k in Enum.GetValues<BlowKind>())
            {
                float parts = Enum.GetValues<HitRegion>().Where(r => r <= HitRegion.Leg).Sum(r => Armour.Share(r) * Battle.CoatSoak(t.CoverOf(r).Coat, k, 34 * Armour.Wound(r), t.CoverOf(r).Armor, 0));
                ratios.Add(parts / Battle.CoatSoak(t.Coat, k, 34, t.Armor, 0));
            }
        Console.WriteLine($"  regions: wounds by part against the old rule: mean {ratios.Average():0.00}, {ratios.Min():0.00} to {ratios.Max():0.00}");
        Check(ratios.Average() is > 0.9f and < 1.2f, $"average wound moved {ratios.Average():0.00}");
        var bare = Troops.All.First(t => !t.Wild && t.Head.Coat == CoatKind.None && t.Mount == null);
        Check(bare.Head.Coat == CoatKind.None && bare.Head.Armor < bare.Torso.Armor, $"{bare.Id}: a bare head is the weak place");
        var b = Battle.Empty(48);
        var sword = b.AddSquad(0, Troops.Get("manor_foot"), 1, new(0, 0), 1, Vector2.UnitY).Units[0];
        float Wound(HitRegion r)
        {
            var man = b.AddSquad(1, bare, 1, new(0, 1.5f), 1, -Vector2.UnitY).Units[0];
            man.Facing = MathHelper.PiOver2; // back turned
            float hp = man.Hp;
            b.Hit(sword, man, 40, false, region: r);
            man.Dead = true;
            return hp - man.Hp;
        }
        float head = Wound(HitRegion.Head), body = Wound(HitRegion.Torso);
        Console.WriteLine($"  regions: {bare.Id} takes {head:0.0} to the bare head, {body:0.0} to the body");
        Check(head > body * 1.2f, "a bare head takes far more than a covered body");
    }

    /// Two companies at blows near the captain keep their fighting distance: nobody is shoved into his foe (BattleSpacing.cs).
    static void KeepsDistance()
    {
        foreach (string troop in new[] { "manor_foot", "men_at_arms", "sworn_masters" })
        {
            var b = Battle.Empty(7);
            b.Player.Pos = new(0, -17); // within 18 m of the lines: full swings and attack steps
            b.Player.Horse = null;
            b.Player.Type = b.Player.Type.Clone();
            b.Player.Type.MaxHp = 1e6f;
            b.Player.Hp = 1e6f;
            var (a, e) = (b.AddSquad(0, Troops.Get(troop), 60, new(0, -15), 15, Vector2.UnitY), b.AddSquad(1, Troops.Get(troop), 60, new(0, 15), 15, -Vector2.UnitY));
            e.Order = Order.Charge;
            e.Target = a; // they come to you
            var dist = new List<float>();
            for (int i = 0; i < 60 * 40; i++)
            {
                b.Update(1 / 60f);
                if (i < 600 || i % 15 != 0) continue;
                foreach (var u in a.Units)
                    if (u.Active && !u.Routing && e.Units.Where(o => o.Active && !o.Routing).Select(o => Vector2.Distance(o.Pos, u.Pos)).DefaultIfEmpty(99).Min() is < 3.2f and var d) dist.Add(d);
            }
            dist.Sort();
            float mid = dist[dist.Count / 2], touching = dist.Count(d => d < 0.85f) / (float)dist.Count;
            Console.WriteLine($"melee: {troop} stand {mid:0.00} m apart (reach {a.Units[0].Type.Reach:0.00}), {touching:P1} touching");
            Check(mid >= a.Units[0].Type.Reach * 0.8f, $"men keep their fighting distance ({troop}: {mid:0.00} m)");
            Check(touching < 0.03f, $"and are not shoved into each other ({troop}: {touching:P1})");
        }
    }

    /// Forty men round a lone captain take turns (BattleRing.cs): the swings at once keep to the limit by difficulty, and the
    /// rest wait out of reach, whether he stands, turns or still has men elsewhere.
    static void RingRoundCaptain()
    {
        foreach (float hard in new[] { 0.8f, 1f, 1.2f })
            foreach (string how in new[] { "stands", "turns", "has men left" })
            {
                var b = Battle.Empty(9, new BattleOptions { EnemyDamage = hard });
                var p = b.Player;
                p.Horse = null;
                p.Type = p.Type.Clone();
                p.Type.MaxHp = 1e6f;
                p.Hp = 1e6f;
                var e = b.AddSquad(1, Troops.Get("men_at_arms"), 40, new(0, 20), 10, -Vector2.UnitY);
                e.Order = Order.Charge;
                if (how == "has men left") b.AddSquad(0, Troops.Get("men_at_arms"), 3, new(0, -150), 3, Vector2.UnitY);
                float near = 0, touching = 0;
                int most = 0, n = 0, blows = 0;
                for (int i = 0; i < 60 * 30; i++)
                {
                    if (how == "turns") b.Input = new PlayerInput { Facing = b.Time * 2 };
                    p.Pos = Vector2.Zero;
                    foreach (var m in e.Units) m.Morale = 100;
                    b.Update(1 / 60f);
                    if (i < 60 * 12) continue;
                    n++;
                    int swinging = 0;
                    foreach (var u in e.Units)
                    {
                        float d = Vector2.Distance(u.Pos, p.Pos);
                        if (d < 2.2f) near++;
                        if (d < 0.85f) touching++;
                        if (u.Action is UnitAction.Windup or UnitAction.Active) swinging++;
                        if (u.Action == UnitAction.Active) blows++;
                    }
                    most = Math.Max(most, swinging);
                }
                Console.WriteLine($"ring: damage x{hard:0.0}, he {how}: at most {most} swinging (limit {b.RingSwings(p)}), {near / n:0.0} within 2.2 m, {touching / n:0.00} touching");
                Check(most <= b.RingSwings(p), $"no more strike at once than may ({most})");
                Check(near / n <= 6.5f && touching / n < 0.5f, $"the rest wait out of reach ({near / n:0.0} near, {touching / n:0.0} touching)");
                Check(blows > 20, "and they do fight him");
            }
    }

    /// Swings are paced by a man's Arms (BattleCombat.SwingPause): a levy waits longer between blows than a tier VI man.
    static void SwingPace()
    {
        var b = Battle.Empty(47);
        Unit One(string id) => b.AddSquad(0, Troops.Get(id), 1, new(0, 0), 1, Vector2.UnitY).Units[0];
        var low = One("manor_foot"); var high = One("sworn_masters");
        float Mean(Unit u) => Enumerable.Range(0, 400).Average(_ => b.SwingPause(u));
        float l = Mean(low), h = Mean(high);
        Console.WriteLine($"  pace: pause between blows, {low.Type.Id} (Arms {low.Type.Skills.Arms:0}) {l:0.00} s, {high.Type.Id} (Arms {high.Type.Skills.Arms:0}) {h:0.00} s");
        Check(l > h + 0.3f && h >= Battle.PauseMin, "a man with more Arms swings sooner, but never without a breath");
    }

    /// Equal companies of men-at-arms fight for minutes, not seconds (paced swings, guards up, mail by kind).
    static void MeleeLasts()
    {
        var b = Battle.Empty(101);
        var a = b.AddSquad(0, Troops.Get("men_at_arms"), 60, new(0, -15), 15, Vector2.UnitY);
        var e = b.AddSquad(1, Troops.Get("men_at_arms"), 60, new(0, 15), 15, -Vector2.UnitY);
        a.Order = e.Order = Order.Charge; a.Target = e; e.Target = a;
        float contact = -1, half = -1;
        while (b.Time < 400 && a.Alive > 0 && e.Alive > 0)
        {
            b.Update(1 / 60f);
            if (contact < 0 && (a.InContact || e.InContact)) contact = b.Time;
            if (half < 0 && (a.Units.Count(u => !u.Active) >= 30 || e.Units.Count(u => !u.Active) >= 30)) half = b.Time - contact;
        }
        Console.WriteLine($"  melee: 60 men-at-arms a side fight {b.Time - contact:0} s, 30 down at {half:0} s");
        Check(half > 30 && b.Time - contact > 60, "an equal melee lasts more than a minute");
    }

    /// A company ordered 60 m away and turned a quarter keeps its ranks on the way (BattleMarch.cs): the men stay near
    /// their marching places, the block is about as wide as it stood, and it arrives facing the new front.
    static void MarchesInFormation()
    {
        var b = Battle.Empty(45);
        var s = b.AddSquad(0, Troops.Get("patrician_guard"), 40, new(0, -40), 10, Vector2.UnitY);
        for (int i = 0; i < 60; i++) b.Update(1 / 60f);
        var to = new Vector2(60, -40);
        s.Order = Order.Hold;
        s.Anchor = to;
        s.Front = Vector2.UnitX;
        float worst = 0, widest = 0;
        bool between = false;
        for (int i = 0; i < 60 * 40; i++)
        {
            b.Update(1 / 60f);
            if (i > 120) worst = MathF.Max(worst, Battle.RankError(s));
            var c = s.Centroid();
            if (c.X is > 20 and < 40)
            {
                between = true;
                float lo = float.MaxValue, hi = float.MinValue;
                var rt = new Vector2(-s.FrameFront.Y, s.FrameFront.X);
                foreach (var u in s.Units) if (u.Active) { float x = Vector2.Dot(u.Pos - c, rt); lo = MathF.Min(lo, x); hi = MathF.Max(hi, x); }
                widest = MathF.Max(widest, hi - lo);
            }
        }
        Console.WriteLine($"  march: worst rank error {worst:0.00} m, widest {widest:0.0} m mid-way, arrived {Vector2.Distance(s.Centroid(), to):0.0} m off");
        Check(between, "the company should have marched through the middle of the way");
        Check(worst < 2.5f, $"the ranks should hold on the march (worst mean error {worst:0.00} m)");
        Check(widest < 9 * s.Spacing + 4, $"the block should keep its width on the way ({widest:0.0} m)");
        Check(!s.Marching && Vector2.Dot(s.FrameFront, Vector2.UnitX) > 0.99f, "it should arrive facing its new front");
    }

    /// M1: two companies meet as two lines and fight front to front, not as one blob.
    static void HoldsRanks()
    {
        var (b, a, e) = Clash(41, "patrician_guard", "patrician_guard");
        float err = 0, mix = 0;
        int samples = 0;
        for (int i = 0; i < 60 * 25; i++)
        {
            b.Update(1 / 60f);
            if (i >= 60 * 8 && i % 30 == 0) { err += Battle.RankError(a) + Battle.RankError(e); mix += Battle.Intermix(a, e) + Battle.Intermix(e, a); samples += 2; }
        }
        err /= samples; mix /= samples;
        Console.WriteLine($"melee: ironguard clash, rank error {err:0.00} m, intermix {mix:P0}, {a.Alive} vs {e.Alive} standing");
        Check(err < 2f, $"drilled companies keep their ranks in contact ({err:0.00} m off their places)");
        Check(mix < 0.15f, $"the lines do not soak into each other ({mix:P0} mixed)");
        Check(a.Alive < a.StartCount && e.Alive < e.StartCount, "and they fight");
    }

    /// A reckless charge (Shift): every man runs at the foe on his own, no line kept, so it lands sooner and ragged;
    /// a plain charge closes as a body. The flag ends with the charge.
    static void RecklessCharge()
    {
        (float contact, float err) Run(bool reckless)
        {
            var (b, a, e) = Clash(43, "men_at_arms", "men_at_arms", gap: 40);
            e.Order = Order.Hold;
            a.Reckless = reckless;
            float at = -1, err = 0;
            for (int i = 0; i < 60 * 20 && at < 0; i++)
            {
                b.Update(1 / 60f);
                if (i == 60 * 3) err = Battle.RankError(a);
                if (a.Units.Any(u => u.Active && e.Units.Any(o => o.Active && Vector2.Distance(u.Pos, o.Pos) < 2))) at = b.Time;
            }
            a.Order = Order.Hold;
            b.Update(1 / 60f);
            Check(!a.Reckless, "a reckless charge ends with the charge");
            return (at, err);
        }
        var (plainAt, plainErr) = Run(false);
        var (wildAt, wildErr) = Run(true);
        Console.WriteLine($"melee: charge contact {plainAt:0.0} s (rank error {plainErr:0.00} m), reckless {wildAt:0.0} s ({wildErr:0.00} m)");
        Check(wildAt > 0 && (plainAt < 0 || wildAt < plainAt), $"the reckless charge lands first ({wildAt:0.0} s vs {plainAt:0.0} s)");
        Check(wildErr > plainErr, $"and keeps no line ({wildErr:0.00} m off places vs {plainErr:0.00} m)");
    }

    /// M1: in the first seconds of contact the back ranks of a company hold their places: only the front fights.
    static void RearRanksWait()
    {
        var (b, a, e) = Clash(42, "canal_guards", "canal_guards");
        a.Drill = e.Drill = 0.95f; // well drilled on both sides: no stragglers come round to the back ranks
        bool contact = false;
        float since = 0;
        int rearBlows = 0, frontBlows = 0;
        for (int i = 0; i < 60 * 30 && since < 5; i++)
        {
            b.Update(1 / 60f);
            foreach (var u in a.Units)
                if (u.Active && u.Action == UnitAction.Windup && u.ActionTimer >= u.Type.Windup - 1 / 60f - 1e-4f) { if (u.Rank == 0) frontBlows++; else if (u.Rank >= 2) rearBlows++; }
            if (!contact && frontBlows > 0) contact = true;
            if (contact) since += 1 / 60f;
        }
        Console.WriteLine($"melee: first 5 s of contact, front-rank swings {frontBlows}, back-rank swings {rearBlows}");
        Check(contact && frontBlows > 0, "the front rank fights");
        Check(rearBlows == 0, $"the back ranks wait their turn ({rearBlows} swings from the third rank back)");
    }

    /// M1: a front-rank man falls; the man behind him in his file steps into his place and the rest stay put.
    static void StepsUp()
    {
        var b = Battle.Empty(43);
        var s = b.AddSquad(0, Troops.Get("men_at_arms"), 24, Vector2.Zero, 8, Vector2.UnitY);
        Run(b, 3);
        var fallen = s.Units.First(u => u.Rank == 0 && u.Place == 3);
        var behind = s.Units.First(u => u.Place == 3 + 8);
        var before = s.Units.ToDictionary(u => u, u => u.Slot);
        fallen.Dead = true;
        Run(b, 3);
        Check(behind.Place == 3 && Vector2.Distance(behind.Slot, before[fallen]) < 0.01f, "the man behind takes the fallen man's place");
        int moved = s.Units.Count(u => u.Active && u != behind && Vector2.Distance(u.Slot, before[u]) > 0.5f);
        Check(moved <= 2, $"the rest keep their places ({moved} others moved)");
    }

    /// M1: two companies side by side charge the two opposite them: nearly every blow lands on the company each was sent at.
    /// The duel lock (BattleDuelLock.cs): front-rank men lock onto a foe and keep him, no more than `LockCap` on one man, the
    /// ranks behind stay unlocked, and pulling the company out lets them go.
    static void FrontRankDuels()
    {
        var b = Battle.Empty(45);
        var a = b.AddSquad(0, Troops.Get("men_at_arms"), 24, new(0, -8), 8, Vector2.UnitY);
        var e = b.AddSquad(1, Troops.Get("men_at_arms"), 24, new(0, 8), 8, -Vector2.UnitY);
        a.Order = e.Order = Order.Charge;
        (a.Target, e.Target) = (e, a);
        var last = new Dictionary<Unit, Unit?>();
        int locked = 0, switches = 0, over = 0, deep = 0, peak = 0;
        for (int i = 0; i < 60 * 20; i++)
        {
            b.Update(1 / 60f);
            int now = 0;
            foreach (var u in a.Units.Concat(e.Units))
            {
                if (!u.Active) continue;
                if (u.Duel != null) { now++; if (u.Rank > 1 && !u.Squad!.Broken) deep++; }
                if (last.TryGetValue(u, out var was) && was != null && u.Duel != null && was != u.Duel) switches++;
                last[u] = u.Duel;
            }
            foreach (var f in a.Units.Concat(e.Units)) if (f.Active && a.Units.Concat(e.Units).Count(o => o.Active && o.Duel == f) > Battle.LockCap) over++;
            locked += now;
            peak = Math.Max(peak, now);
        }
        Console.WriteLine($"duel lock: up to {peak} men locked, {switches} turns to another foe in 20 s, {over} ticks over the cap, {deep} deep-rank ticks");
        Check(peak >= 8, $"the front ranks lock into duels ({peak})");
        Check(over == 0, "no man has more than LockCap locked on him");
        Check(deep == 0, "the ranks behind do not lock");
        Check(switches < peak * 3, $"locks hold rather than flick between foes ({switches} turns)");
        a.BreakOffUntil = b.Time + 5;
        for (int i = 0; i < 60; i++) b.Update(1 / 60f); // a man mid-blow finishes it first
        Check(a.Units.All(u => !u.Active || u.Duel == null), "a company pulled out lets its duels go");
    }

    static void FightsItsTarget()
    {
        var b = Battle.Empty(44);
        var a1 = b.AddSquad(0, Troops.Get("men_at_arms"), 16, new(-7, -12), 8, Vector2.UnitY);
        var a2 = b.AddSquad(0, Troops.Get("men_at_arms"), 16, new(7, -12), 8, Vector2.UnitY);
        var e1 = b.AddSquad(1, Troops.Get("men_at_arms"), 16, new(-7, 12), 8, -Vector2.UnitY);
        var e2 = b.AddSquad(1, Troops.Get("men_at_arms"), 16, new(7, 12), 8, -Vector2.UnitY);
        foreach (var s in new[] { a1, a2, e1, e2 }) s.Order = Order.Charge;
        (a1.Target, a2.Target, e1.Target, e2.Target) = (e1, e2, a1, a2);
        int own = 0, other = 0;
        for (int i = 0; i < 60 * 20; i++)
        {
            b.Update(1 / 60f);
            foreach (var s in new[] { a1, a2 })
                foreach (var u in s.Units)
                    if (u.Active && u.Action == UnitAction.Windup && u.ActionTimer >= u.Type.Windup - 1 / 60f - 1e-4f && u.Target?.Squad is Squad t)
                        { if (t == s.Target) own++; else other++; }
        }
        float share = own / (float)Math.Max(1, own + other);
        Console.WriteLine($"melee: {own} swings at their own targets, {other} at others ({share:P0})");
        Check(own > 0 && share > 0.9f, $"companies fight the company they were sent at ({share:P0})");
    }

    /// Rank error and intermix of a clash of `troop`, averaged from 8 s to 25 s.
    static (float err, float mix) ClashOrder(int seed, string troop)
    {
        var (b, a, e) = Clash(seed, troop, troop);
        float err = 0, mix = 0;
        int n = 0;
        for (int i = 0; i < 60 * 60; i++) // a melee runs for minutes (paced swings, BattleCombat.SwingPause)
        {
            b.Update(1 / 60f);
            if (i >= 60 * 8 && i % 30 == 0) { err += Battle.RankError(a) + Battle.RankError(e); mix += Battle.Intermix(a, e) + Battle.Intermix(e, a); n += 2; }
        }
        return (err / n, mix / n);
    }

    /// M2: levies start in a line but cannot keep it at blows; drilled men can.
    static void LeviesLoseRanks()
    {
        var levies = ClashOrder(45, "brevon_fyrd");
        var drilled = ClashOrder(45, "ashen_brothers");
        Console.WriteLine($"melee: levies rank error {levies.err:0.00} m, intermix {levies.mix:P0}; drilled {drilled.err:0.00} m, {drilled.mix:P0}");
        Check(Battle.GradeOf(Battle.DrillOf(Troops.Get("brevon_fyrd"))) == Grade.Rabble && Battle.GradeOf(Battle.DrillOf(Troops.Get("sworn_masters"))) == Grade.Elite, "levies are rabble, tier 6 elite");
        Check(levies.err > drilled.err * 1.5f && levies.mix > drilled.mix, "levies end up a crowd, drilled men a line");
        var (b, a, _) = Clash(46, "brevon_fyrd", "brevon_fyrd");
        for (int i = 0; i < 60 * 20 && !a.Broken; i++) b.Update(1 / 60f);
        Check(a.Broken, "a rabble's ranks break in a long melee");
    }

    /// M2: drill wins fights. The same men, one side drilled like elites, the other like rabble: at even numbers the
    /// drilled side wins, and clearly (a fifth of its men or more still standing). Outnumbered: ElitePincer (M4).
    static void TierWins()
    {
        foreach (int foes in new[] { 24 })
        {
            int won = 0;
            for (int seed = 0; seed < 3; seed++)
            {
                var b = Battle.Empty(50 + seed);
                var a = b.AddSquad(0, Troops.Get("men_at_arms"), 24, new(0, -12), 8, Vector2.UnitY);
                var e = b.AddSquad(1, Troops.Get("men_at_arms"), foes, new(0, 12), 8, -Vector2.UnitY);
                a.Drill = 0.92f;
                e.Drill = 0.22f;
                a.Order = e.Order = Order.Charge;
                a.Target = e; e.Target = a;
                for (int i = 0; i < 60 * 120 && a.Alive > 0 && e.Alive > 0; i++) b.Update(1 / 60f);
                Console.WriteLine($"melee: drilled 24 vs rabble {foes} (seed {seed}): {a.Alive} vs {e.Alive} standing after {b.Time:0} s");
                if (a.Alive > e.Alive && a.Alive >= 5) won++;
            }
            Check(won >= 2, $"drilled men clearly beat as many rabble of the same troop ({won} of 3)");
        }
    }

    /// M3: the AI line goes in company by company, each when it nears the company opposite, not all at once.
    static void PartsByCompany()
    {
        var rng = new Random(5);
        var mine = Armies.Random(rng, 3, 0);
        var theirs = Armies.Random(rng, 3, 1);
        theirs = theirs with { Companies = theirs.Companies.Concat(new[] { new Company("men_at_arms", 16, "infantry"), new Company("men_at_arms", 16, "infantry") }).ToList() };
        var b = new Battle(21, mine, theirs, new BattleOptions { AutoPlayer = true, PlayerWounded = true });
        var first = new Dictionary<Squad, float>();
        for (int step = 0; b.Winner < 0 && step < 60 * 240; step++)
        {
            b.Update(1 / 60f);
            foreach (var s in b.SquadsOf(1))
                if (s.Company != null && Armies.RoleOf(s.Company) is "infantry" or "spears" && s.Order == Order.Charge && !first.ContainsKey(s)) first[s] = b.Time;
        }
        var times = first.Values.OrderBy(t => t).ToList();
        Console.WriteLine($"melee: enemy line companies charge at {string.Join(", ", times.Select(t => t.ToString("0.0")))} s");
        Check(times.Count >= 3 && times[^1] - times[0] > 1.5f, "the line's companies charge at different times");
    }

    /// Urge (BattleUrge.cs): levies near the enemy lunge out one by one before the company tips into a charge; a sergeant holds them;
    /// drilled men never lunge; a hothead company goes sooner than plain levies. Men lunge before the company charges.
    static void UrgeLunges()
    {
        (int lunging, bool charged, float tipAt, float firstAt) Run1(string troop, bool sergeant)
        {
            var b = Battle.Empty(47);
            var sq = b.AddSquad(0, Troops.Get(troop), 20, new(0, -6), 10, Vector2.UnitY);
            b.AddSquad(1, Troops.Get("men_at_arms"), 20, new(0, 6), 10, -Vector2.UnitY);
            if (sergeant) b.AddDivision(0, "Sergeant Test", new[] { sq }, Temper.Cautious, 3, new Goal(Post.Front, Stance.Hold));
            int peak = 0; float tip = -1, first = -1;
            for (int i = 0; i < 60 * 25 && sq.Order == Order.Hold; i++)
            {
                b.Update(1 / 60f);
                int l = sq.Units.Count(u => u.Lunging);
                peak = Math.Max(peak, l);
                if (l > 0 && first < 0) first = b.Time;
            }
            if (sq.Order == Order.Charge) tip = b.Time;
            return (peak, sq.Order == Order.Charge && sq.BrokeRanks, tip, first);
        }
        var alone = Run1("brevon_fyrd", false);
        var led = Run1("brevon_fyrd", true);
        var drilled = Run1("men_at_arms", false);
        Console.WriteLine($"urge: levies lunge first at {alone.firstAt:0.0} s, tip at {alone.tipAt:0.0} s (peak {alone.lunging} lunging); with a sergeant peak {led.lunging}, charged {led.charged}; drilled peak {drilled.lunging}");
        Check(alone.charged, "levies near the enemy tip into a charge on their own");
        Check(alone.firstAt >= 0 && alone.firstAt < alone.tipAt, "men lunge one by one before the company charges");
        Check(!led.charged, "a sergeant beside them holds them");
        Check(!drilled.charged && drilled.lunging == 0, "drilled men hold until told");
    }

    /// M4: a trained company holding its ground wheels to face an enemy coming at its flank; rabble do not wheel.
    static void RefusesFlank()
    {
        (float dot, Plan plan) Face(string troop)
        {
            var b = Battle.Empty(51);
            var s = b.AddSquad(0, Troops.Get(troop), 24, Vector2.Zero, 8, Vector2.UnitY);
            s.HoldInPlace();
            var e = b.AddSquad(1, Troops.Get("men_at_arms"), 16, new(24, 0), 8, -Vector2.UnitX);
            e.Order = Order.Charge;
            e.Target = s;
            var plan = Plan.None;
            for (int i = 0; i < 60 * 20 && !s.InContact; i++) { b.Update(1 / 60f); if (s.Plan == Plan.Refuse) plan = Plan.Refuse; }
            return (Vector2.Dot(s.Front, Vector2.Normalize(e.Center - s.Center)), plan);
        }
        var trained = Face("men_at_arms");
        var rabble = Face("brevon_fyrd");
        Console.WriteLine($"melee: struck from the flank, men-at-arms face it {trained.dot:0.00} ({trained.plan}), levies {rabble.dot:0.00}");
        Check(trained.dot > 0.8f && trained.plan == Plan.Refuse, "a trained company turns to face a flank attack");
        Check(rabble.plan != Plan.Refuse, "rabble do not see it coming (they may break ranks and charge it, but they do not wheel)");
    }

    /// One wide company against a narrow one of the same men: (blows in the flank or rear, own alive, foe alive), drill set.
    static (int flank, int mine, int theirs, float bend) WideClash(float drill, int seed)
    {
        var b = Battle.Empty(seed);
        var a = b.AddSquad(0, Troops.Get("men_at_arms"), 32, new(0, -12), 16, Vector2.UnitY);
        var e = b.AddSquad(1, Troops.Get("men_at_arms"), 24, new(0, 12), 6, -Vector2.UnitY);
        a.Drill = drill;
        e.Drill = 0.6f;
        e.HoldInPlace();
        a.Order = Order.Charge;
        a.Target = e;
        float bend = 0;
        for (int i = 0; i < 60 * 60; i++) { b.Update(1 / 60f); bend = MathF.Max(bend, a.Bend); } // a melee runs for minutes now
        return (a.FlankHits, a.Alive, e.Alive, bend);
    }

    /// M4: a veteran company wider than its foe bends its outer files round his ends, strikes his flanks and trades better
    /// than a trained one (whose men spill round the ends as a crowd).
    static void VeteransWrap()
    {
        var vet = WideClash(0.75f, 52);
        var trained = WideClash(0.45f, 52);
        Console.WriteLine($"melee: wide company on a narrow one, veterans bend {vet.bend:0.00}, {vet.flank} flank blows ({vet.mine} vs {vet.theirs}); trained {trained.flank} ({trained.mine} vs {trained.theirs})");
        Check(vet.bend > 0.3f && trained.bend == 0, "veterans wrap round the ends, trained men do not");
        float Trade((int flank, int mine, int theirs, float bend) r) => (24f - r.theirs) / MathF.Max(1, 32 - r.mine);
        Check(vet.flank >= 10, $"and land blows in the foe's flanks ({vet.flank})");
        // The trade over six fields: one clash swings on who loses his sergeant first (OF5), so one seed is a coin toss.
        float vetTrade = 0, trainedTrade = 0;
        for (int seed = 50; seed < 56; seed++) { vetTrade += Trade(WideClash(0.75f, seed)) / 6; trainedTrade += Trade(WideClash(0.45f, seed)) / 6; }
        Check(vetTrade > trainedTrade, $"and trade better ({vetTrade:0.0} kills a loss against {trainedTrade:0.0}, six fields)");
    }

    /// M4: two elite companies against one: the one behind goes round to his flank while the other pins him. And elites
    /// beat more men than themselves: 24 against 31 of the same troop at a rabble's drill.
    static void ElitePincer()
    {
        var b = Battle.Empty(53);
        var a1 = b.AddSquad(0, Troops.Get("men_at_arms"), 12, new(0, -10), 6, Vector2.UnitY);
        var a2 = b.AddSquad(0, Troops.Get("men_at_arms"), 12, new(-4, -22), 6, Vector2.UnitY);
        var e = b.AddSquad(1, Troops.Get("men_at_arms"), 24, new(0, 10), 8, -Vector2.UnitY);
        a1.Drill = a2.Drill = 0.92f;
        e.Drill = 0.22f; // a rabble foe that holds its ground (tier III is Trained since TI1 and would refuse the flank)
        e.HoldInPlace();
        a1.Order = a2.Order = Order.Charge;
        bool flanked = false;
        for (int i = 0; i < 60 * 30; i++) { b.Update(1 / 60f); flanked |= a2.Plan == Plan.Flank; }
        Console.WriteLine($"melee: elite pincer, second company flanks {flanked}, {a2.FlankHits} flank blows, {a1.FlankHits} from the first");
        Check(flanked && a2.FlankHits > 5, "the second elite company takes the pinned foe in the flank");
        int won = 0;
        for (int seed = 0; seed < 3; seed++)
        {
            var c = Battle.Empty(60 + seed);
            var x = c.AddSquad(0, Troops.Get("men_at_arms"), 24, new(0, -12), 8, Vector2.UnitY);
            var y = c.AddSquad(1, Troops.Get("men_at_arms"), 31, new(0, 12), 8, -Vector2.UnitY);
            x.Drill = 0.92f;
            y.Drill = 0.22f;
            x.Order = y.Order = Order.Charge;
            x.Target = y; y.Target = x;
            for (int i = 0; i < 60 * 150 && x.Alive > 0 && y.Alive > 0; i++) c.Update(1 / 60f);
            Console.WriteLine($"melee: 24 elites vs 31 rabble (seed {seed}): {x.Alive} vs {y.Alive} after {c.Time:0} s");
            if (x.Alive > y.Alive) won++;
        }
        Check(won >= 2, $"elites beat a third more men of their own troop ({won} of 3)");
    }

    /// M4: a veteran company whose ranks broke on the way in steps back, re-forms, and goes in again at the same foe.
    static void Reforms()
    {
        // A broken veteran company that the AI leads steps back to re-form; one you sent in keeps going (PT1).
        (bool fellBack, bool again, float formed) Charge(bool yours)
        {
            var b = Battle.Empty(54);
            var a = b.AddSquad(0, Troops.Get("men_at_arms"), 24, new(0, -20), 8, Vector2.UnitY);
            var e = b.AddSquad(1, Troops.Get("men_at_arms"), 24, new(0, 20), 8, -Vector2.UnitY);
            a.Drill = 0.75f;
            a.AiControlled = !yours;
            e.HoldInPlace();
            a.Order = Order.Charge;
            a.Target = e;
            Run(b, 1);
            a.Formed = 0.3f;
            a.Broken = true;
            bool fell = false;
            for (int i = 0; i < 60 * 20 && !(fell && a.Order == Order.Charge); i++) { b.Update(1 / 60f); fell |= a.Plan == Plan.Reform && a.Order == Order.Hold; }
            return (fell, a.Order == Order.Charge && a.Target == e, a.Formed);
        }
        var ai = Charge(false);
        var you = Charge(true);
        Console.WriteLine($"melee: AI veterans fall back {ai.fellBack}, formed {ai.formed:0.00}; your charge falls back {you.fellBack}");
        Check(ai.fellBack, "broken veterans the AI leads stop to re-form");
        Check(ai.again, "then go in again at the same foe");
        Check(!you.fellBack && you.again, "a company you sent in never stops to re-form on the way");
    }

    /// M5: veteran horse rally as a body behind their own side after a charge, and go again together; trained horse
    /// come back man by man.
    static void HorseRegroup()
    {
        (int rallied, float spread) Charges(float drill)
        {
            var b = Battle.Empty(55);
            var foot = b.AddSquad(0, Troops.Get("brevon_fyrd"), 24, new(0, -10), 8, Vector2.UnitY);
            foot.HoldInPlace();
            var horse = b.AddSquad(1, Troops.Get("brevon_lancers"), 12, new(0, 50), 6, -Vector2.UnitY);
            horse.Drill = drill;
            horse.Order = Order.Charge;
            horse.Target = foot;
            float spread = -1;
            int was = 0;
            for (int i = 0; i < 60 * 60 && spread < 0; i++)
            {
                b.Update(1 / 60f);
                if (horse.Rallied > was || drill < 0.56f && i > 60 * 10 && horse.Units.Count(u => u.Active && u.Cav == CavState.Charge && !u.Contact) == horse.Alive)
                {
                    // The moment it goes again: how far apart are its riders?
                    var live = horse.Units.Where(u => u.Active && !u.Routing).ToList();
                    var c = live.Aggregate(Vector2.Zero, (a, u) => a + u.Pos) / live.Count;
                    spread = live.Average(u => Vector2.Distance(u.Pos, c));
                }
                was = horse.Rallied;
            }
            return (horse.Rallied, spread);
        }
        var vet = Charges(0.75f);
        Console.WriteLine($"melee: veteran lancers rally {vet.rallied} times, {vet.spread:0.0} m apart when they go again");
        Check(vet.rallied >= 1, "veteran horse rally behind their side after a charge");
        Check(vet.spread is > 0 and < 10, $"and go again together ({vet.spread:0.0} m from their centre)");
        var b2 = Battle.Empty(55);
        var f2 = b2.AddSquad(0, Troops.Get("brevon_fyrd"), 24, new(0, -10), 8, Vector2.UnitY);
        f2.HoldInPlace();
        var h2 = b2.AddSquad(1, Troops.Get("brevon_lancers"), 12, new(0, 50), 6, -Vector2.UnitY);
        h2.Drill = 0.45f;
        h2.Order = Order.Charge;
        h2.Target = f2;
        Run(b2, 40);
        Check(h2.Rallied == 0 && !h2.Rallying, "trained horse do not stop to rally");
    }

    /// M5: veteran bows standing out on their own fall back behind their foot when enemy foot come at them, and hold their
    /// shot at men already fighting their own side; trained bows do neither.
    static void BowsFallBack()
    {
        (float behind, bool shotIntoMelee) Bows(float drill)
        {
            var b = Battle.Empty(56);
            var foot = b.AddSquad(0, Troops.Get("men_at_arms"), 20, new(0, 0), 10, Vector2.UnitY);
            foot.HoldInPlace();
            var bows = b.AddSquad(0, Troops.Get("commons_bowmen"), 12, new(22, -2), 6, Vector2.UnitY);
            bows.HoldInPlace();
            bows.Drill = drill;
            var e = b.AddSquad(1, Troops.Get("men_at_arms"), 16, new(22, 40), 8, -Vector2.UnitY);
            e.Order = Order.Charge;
            e.Target = bows;
            for (int i = 0; i < 60 * 12 && !bows.InContact; i++) b.Update(1 / 60f);
            float behind = Vector2.Dot(foot.Center - bows.Center, Vector2.UnitY); // how far behind the foot (towards our side)
            // Then a melee in front of the bows, their own foot in it: do they shoot into it?
            var c = Battle.Empty(57);
            var f2 = c.AddSquad(0, Troops.Get("men_at_arms"), 16, new(0, 14), 8, Vector2.UnitY);
            var e2 = c.AddSquad(1, Troops.Get("men_at_arms"), 16, new(0, 18), 8, -Vector2.UnitY);
            f2.Order = e2.Order = Order.Charge;
            f2.Target = e2; e2.Target = f2;
            var b2 = c.AddSquad(0, Troops.Get("commons_bowmen"), 12, new(0, -14), 6, Vector2.UnitY);
            b2.HoldInPlace();
            b2.Drill = drill;
            b2.Target = e2;
            Run(c, 3);
            float since = c.Time;
            Run(c, 5);
            return (behind, b2.LooseAt > since);
        }
        var vet = Bows(0.75f);
        var trained = Bows(0.45f);
        var rabble = Bows(0.2f);
        Console.WriteLine($"melee: bows charged by foot end {vet.behind:0.0} m behind their foot (veterans), {trained.behind:0.0} m (trained); shoot into a melee: veterans {vet.shotIntoMelee}, trained {trained.shotIntoMelee}, rabble {rabble.shotIntoMelee}");
        Check(vet.behind > 3 && trained.behind < 3, "veteran bows fall back behind their foot; trained ones stand");
        Check(!vet.shotIntoMelee && !trained.shotIntoMelee && rabble.shotIntoMelee, "trained bows and better hold fire into a melee their men are in; rabble loose into it");
    }

    /// M6: the grade the muster roll shows for a company is the one it fights at.
    static void MusterGrade()
    {
        var rec = new CompanyRecord { Cohesion = 24, Traits = new() { "Veteran" }, Stacks = new() { new TroopStack { Troop = "men_at_arms", Men = 12 }, new TroopStack { Troop = "patrician_guard", Men = 6 } } };
        var b = Battle.Empty(58);
        var co = new Company("men_at_arms", 18, "infantry", Traits: rec.Traits.ToArray(), Cohesion: rec.Cohesion);
        var types = rec.Stacks.SelectMany(k => Enumerable.Repeat(k.Type, k.Men)).ToList();
        var s = b.AddSquad(0, types[0], 18, Vector2.Zero, 6, Vector2.UnitY, co);
        for (int i = 0; i < s.Units.Count; i++) s.Units[i].Type = types[i];
        s.Drill = Battle.DrillOf(s, co);
        Console.WriteLine($"melee: muster grade {Battle.GradeName(Battle.GradeOf(Battle.DrillOf(rec)))} ({Battle.DrillOf(rec):0.00}), in battle {s.Drill:0.00}");
        Check(MathF.Abs(Battle.DrillOf(rec) - s.Drill) < 0.001f, "the muster roll's grade is the battle's");
    }

    /// M7: auto-resolve weighs drill as fought battles do (--agree): of two companies of equal Strength, the drilled one has
    /// the greater Might.
    static void MightWeighsDrill()
    {
        var lev = Troops.Get("brevon_fyrd");
        var elite = Troops.Get(Armies.LineTroop("infantry", 7));
        int n = (int)MathF.Round(60 * Rules.Strength(lev, 1) / Rules.Strength(elite, 1));
        float ratio = Rules.Might(elite, n) / Rules.Might(lev, 60), even = Rules.Strength(elite, n) / Rules.Strength(lev, 60);
        Console.WriteLine($"melee: {n} tier 7 against 60 levies: strength {even:0.00}, might {ratio:0.00}");
        Check(ratio > even * 2, "auto-resolve counts drill: the elites' might is far above their raw strength");
    }

    /// A subculture's own men are at home on their ground (BattleHome.cs).
    static void HomeGround()
    {
        foreach (var (trait, _, _) in Battle.HomeTraits)
            Check(Troops.All.Count(t => t.Has(trait)) >= 3, $"some people are {trait}");
        var fen = Troops.All.First(t => t.Has("fenborn"));
        var plain = Troops.Get("manor_foot");
        var warden = Troops.All.First(t => t.Has("holdfast") && t.Tier < 4);
        Check(Battle.TroopMods(warden).Shock < 0 && Battle.TroopMods(plain).Shock == 0, "wardens are hard to shake");
        Check(fen.Culture == "league_fen", "fenborn men come from the fens");
    }


    /// Every kind of outlaw band is a mix: three or more sorts of men once it is big enough (Bandits.cs).
    static void BandsMixed()
    {
        var c = Campaign.New(11, layout: WorldMap.GeneratedLayout);
        for (int realm = 0; realm < 7; realm++)
            foreach (var breed in new[] { "highwaymen", "poachers", "reivers", "corsairs", "robbers" })
            {
                var kinds = c.OutlawMix(breed, 3, 60, realm);
                Check(kinds.Count >= 3 && kinds.Distinct().Count() == kinds.Count, $"{c.FactionNames[realm]} {breed}: {string.Join(", ", kinds)}");
            }
        var missing = Troops.All.Where(t => t.Culture == "bandit" && t.Tier > 1).Select(t => t.Id).Except(Campaign.OutlawRoster).ToList();
        Check(missing.Count == 0, $"every outlaw troop is fielded somewhere: {string.Join(", ", missing)}");
        Check(c.OutlawMix("highwaymen", 3, 4, 0).Count == 1, "a handful of men is one company");
    }

}
