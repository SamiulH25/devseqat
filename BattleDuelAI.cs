using Microsoft.Xna.Framework;

namespace Ironfield;

/// CR5: Smart dueling & 1vX tactical AI for all fighters in Options.Duel and enemies engaging near the player (<= 14m).
/// Handles weapon-reach spacing, lateral strafing, taking turns round one foe (the ring, BattleRing.cs), and tier-scaled feints/kicks/ripostes.
public partial class Battle
{
    /// He fights from his company's ranks (BattleRanks.cs) rather than on his own: not a leader, hero, pursuer, lunging man, hunter
    /// or reckless charger, nor one of a mob, broken ranks, a charge with no company left to hit, or a company swarming a handful.
    bool FightsInRanks(Unit u, Squad s)
    {
        bool free = Unordered(u, s), charge = s.Order == Order.Charge || free;
        return Ranked(s) && !free && !s.Broken && !(charge && (s.Foe == null || Overwhelms(s))) && !u.IsLeader && !u.Hero && !(s.Pursue && charge);
    }

    /// Sent for the captain, lunging on his own, or in a reckless charge: a run, not a line.
    static bool Unordered(Unit u, Squad s) => s.HuntCaptain || u.Lunging || s.Reckless && s.Order == Order.Charge;

    bool UseDuelAI(Unit u, Unit? enemy, float d)
    {
        if (enemy == null || !enemy.Active || u.Mounted || u.Type.Look.Beast || u.Type.Huge || u.Ammo > 0) return false;
        if (Options.Duel) return true;
        if (d > 14f || enemy.Mounted && MathF.Abs(enemy.Speed) > 3 || u.Squad is { } q && (q.Works is { Wrecked: false } || q.BreakOffUntil > Time)) return false; // nobody rings a horse at speed
        if (!enemy.IsPlayer)
        {
            // Their captain or a hero, by men out of the ranks.
            if ((enemy.IsLeader || enemy.Hero) && !enemy.Type.Wild && u.Squad is { } sq && !FightsInRanks(u, sq)) return true;
            // FullFidelity (AI Arena / skirmishes): front-rank and loose fighters use full directional DuelThink against each other.
            if (Options.FullFidelity)
                return u.Squad == null || u.Squad.Broken || u.Squad.Alive <= 16 || u.Rank == 0 || !FightsInRanks(u, u.Squad);
            // Nearby AI-vs-AI skirmishes (broken ranks, heroes, or unranked fighters within 16m of player) also use tactical spacing, feints & kicks.
            if (!Player.Active || Vector2.DistanceSquared(u.Pos, Player.Pos) > 16f * 16f) return false;
            return u.Squad == null || u.Squad.Broken || u.IsLeader || u.Hero;
        }
        return u.Squad == null || !FightsInRanks(u, u.Squad);
    }

    /// Pick an attack direction that exploits the opponent's open guard side based on tier.
    AttackDir SmartSwingDir(Unit u, Unit target)
    {
        if (u.Type.ThrustOnly || IsLance(u)) return AttackDir.Thrust;
        int tier = FightTier(u);
        // Against plate or scale a trained swordsman goes for the point (Armour.cs: a thrust bites where an edge skids), unless
        // the foe guards against just that.
        if (tier >= 3 && u.Type.Hits == BlowKind.Cut && !IsCrushWeapon(u) && target.Type.Coat >= CoatKind.Scale
            && Dirs.Mirror(target.GuardDir) != AttackDir.Thrust && rng.NextSingle() < (tier >= 5 ? 0.7f : 0.4f)) return AttackDir.Thrust;
        // By contact a trained man also looks for the thin place: the way in that does most to what it would land on.
        if (u.SwingsPaths && tier >= 3 && rng.NextSingle() < (tier >= 5 ? 0.75f : 0.45f)) return ThinnestWay(u, target);
        // T3+ actively read the opponent's GuardDir and swing around it; T5+ almost always attack the open side.
        float readChance = tier >= 5 ? 0.85f : tier >= 3 ? 0.60f : 0.15f;
        if (rng.NextSingle() < readChance)
        {
            var blocked = Dirs.Mirror(target.GuardDir);
            // Pick one of the 3 unblocked directions deterministically via seeded rng.
            int pick = rng.Next(3);
            int cur = 0;
            for (int d = 0; d < 4; d++)
            {
                var ad = (AttackDir)d;
                if (ad == blocked) continue;
                if (cur++ == pick) return ad;
            }
        }
        return StyleSwing(u) ?? RandomSwing(u);
    }

    /// A swing not into his guard, the likelier the harder it would bite where it lands (an overhead at the head, a thrust
    /// at the body, a cut at the arm or body), and less likely into a shield held ready.
    AttackDir ThinnestWay(Unit u, Unit target)
    {
        var blocked = target.Action == UnitAction.Block ? Dirs.Mirror(target.GuardDir) : (AttackDir?)null;
        var held = u.Swing;
        Span<float> worth = stackalloc float[4];
        float all = 0;
        for (int i = 0; i < 4; i++)
        {
            var dir = (AttackDir)i;
            if (dir == blocked) continue;
            u.Swing = dir;
            var kind = BlowOf(u, false, false);
            float At(HitRegion r)
            {
                var c = target.Type.Regional ? target.Type.CoverOf(r) : new Cover(target.Type.Coat, target.Type.Armor);
                return (kind is { } k ? CoatSoak(c.Coat, k, u.Type.MeleeDamage, c.Armor, 0) : MathF.Max(u.Type.MeleeDamage * 0.25f, u.Type.MeleeDamage - c.Armor)) * Armour.Wound(r);
            }
            float value = dir switch
            {
                AttackDir.Overhead => (At(HitRegion.Head) + At(HitRegion.Torso)) / 2,
                AttackDir.Thrust => At(HitRegion.Torso) * (target.HasShield ? 0.5f : 1), // where a shield at rest is
                _ => (At(HitRegion.Arm) + At(HitRegion.Torso)) / 2,
            };
            all += worth[i] = value * value;
        }
        u.Swing = held;
        float pick = rng.NextSingle() * all;
        for (int i = 0; i < 4; i++) if ((pick -= worth[i]) <= 0 && worth[i] > 0) return (AttackDir)i;
        return AttackDir.Overhead;
    }

    /// Mid-windup feint for T3+ fighters when the defender mirrors their swing early (called from Think during Windup).
    void TryFeint(Unit u, Unit enemy, float dt)
    {
        if (u.Action != UnitAction.Windup || u.WindupDuration <= 0.05f || FightTier(u) < 3 || u.Stamina <= 25f || u.Morphed) return;
        float prog = 1f - u.ActionTimer / u.WindupDuration;
        if (prog is <= 0.22f or >= 0.58f) return;
        if (enemy.Action != UnitAction.Block || enemy.GuardDir != Dirs.Mirror(u.Swing)) return;
        float feintChance = FightTier(u) >= 5 ? 0.36f : 0.18f;
        if (rng.NextSingle() >= feintChance * dt * 10f) return;
        u.Morphed = true;
        u.Swing = FightTier(u) >= 5 ? AttackDir.Thrust : Dirs.Mirror(u.Swing);
        if (u.Swing == Dirs.Mirror(enemy.GuardDir)) u.Swing = AttackDir.Overhead;
        u.ActionTimer = u.Type.Windup * 0.55f;
        u.WindupDuration = u.ActionTimer;
        u.Stamina = MathF.Max(0, u.Stamina - 6f);
    }

    /// CR5: Dueling & 1vX footwork, slot pacing, feints, kicks, chambers, and ripostes.
    void DuelThink(Unit u, Unit enemy, float d, float dt)
    {
        u.Target = enemy;
        u.Wish = Vector2.Zero;
        JoinRing(u, enemy);
        var ring = u.Ring!;
        var toEnemy = enemy.Pos - u.Pos;
        if (toEnemy.LengthSquared() < 1e-4f) toEnemy = Vector2.UnitX;
        var dirTo = Vector2.Normalize(toEnemy);
        var side = new Vector2(-dirTo.Y, dirTo.X);
        u.Face(dirTo);

        // Veteran chamber attempt: T4+ fighters sometimes counter-swing into an incoming windup from the mirrored direction.
        float reach = ReachOf(u) + (enemy.Mounted ? 0.9f : 0f);
        if (u.Action == UnitAction.None && FightTier(u) >= 4 && u.Stamina > 28f && u.Cooldown <= 0
            && enemy.Action == UnitAction.Windup && enemy.Target == u && d <= reach + 0.25f && MaySwing(ring))
        {
            float chamberChance = FightTier(u) >= 6 ? 0.22f : FightTier(u) == 5 ? 0.16f : 0.10f;
            if (rng.NextSingle() < chamberChance)
            {
                u.RingBlows++;
                StartSwing(u, enemy, Dirs.Mirror(enemy.Swing));
                return;
            }
        }

        // Update explicit directional guard toward incoming swings.
        // A locked duel with a common foe (not a captain, hero or leader) keeps the melee's pace: he guards as his drill lets him
        // (BattleRanks.Guard) and holds his distance rather than stepping out to get his breath; else the press stalls.
        bool line = u.Duel != null && !enemy.IsLeader && !enemy.Hero && !Options.Duel && u.Squad != null;
        UpdateGuardDir(u, Threat(u) ?? enemy, dt, raise: !line); // the blow that lands first, whoever swings it
        if (line && Guard(u, u.Squad!)) return;

        if (u.Action == UnitAction.Block)
        {
            if (u.RingTier > 0) { WaitInRing(u, enemy, d, 0); return; }
            // Strafe gently while holding guard instead of freezing stiff.
            float strafeSign = ((int)((Time + u.Index * 0.7f) / 2.2f) & 1) == 0 ? 1f : -1f;
            u.Wish = side * (strafeSign * u.Type.Speed * 0.42f);
            return;
        }

        // Weapon-identity preferred distance: polearms hold tip range, shorter weapons press inside longer foes.
        float pref = MathF.Max(0.95f, FightDist(u));
        float foeReach = ReachOf(enemy);
        if (IsPoleWeapon(u)) pref = MathF.Max(pref, reach * 0.78f);
        else if (reach + 0.35f < foeReach) pref = MathF.Min(pref, reach * 0.78f);
        bool alone = ring.Men.Count == 1;
        if (u.RingTier > 0) { WaitInRing(u, enemy, d, reach); return; } // his turn has not come (BattleRing.cs)

        // An attacker out of reach goes round to his own side of the foe.
        float off = u.RingPlace < 0 || alone || line ? 0 : MathHelper.WrapAngle(RingAngle(u) - AngleFrom(enemy, u)); // a line man keeps to his front
        if (d > reach + 0.4f && MathF.Abs(off) > 0.3f)
        {
            var round = Via(u, RingStep(u, enemy, MathF.Max(pref, d - 1))) - u.Pos;
            if (round.LengthSquared() > 1e-4f) u.Wish = Vector2.Normalize(round) * u.Type.Speed;
            return;
        }

        // Spacing & footwork for primary attacker (or 1v1):
        float strafeDir = ((int)((Time + u.Index * 0.7f) / 2.2f) & 1) == 0 ? 1f : -1f;
        if (MathF.Abs(off) > 0.35f) strafeDir = MathF.Sign(off); // back toward his place in the ring
        var crowd = Crowd(u, enemy);
        if (crowd != Vector2.Zero) strafeDir = Vector2.Dot(crowd, side) >= 0 ? 1 : -1; // round, so the others stay in front of him
        bool lowStam = u.Stamina < 24f && u.Cooldown > -3; // spent, but three seconds without a blow is breath enough: he goes in again
        bool recovering = u.Cooldown > 0.35f;

        // Riposte immediately after parrying!
        if (u.RiposteReady && d <= reach + 0.25f && MaySwing(ring))
        {
            u.RingBlows++;
            StartSwing(u, enemy, SmartSwingDir(u, enemy));
            return;
        }

        // T3+ kick / bash against a turtling shielded foe.
        if (FightTier(u) >= 3 && d <= 1.95f && u.Cooldown <= 0 && enemy.Action == UnitAction.Block && enemy.Type.HasShield && u.Stamina > 32f && rng.NextSingle() < 0.22f)
        {
            u.Stamina -= 15f;
            u.Action = UnitAction.Recover;
            u.ActionTimer = 0.32f;
            u.BashedAt = Time;
            Stagger(enemy, 0.85f, guardBreak: true);
            enemy.Stamina = MathF.Max(0, enemy.Stamina - 26f);
            if (!line) enemy.Pos += dirTo * 1.05f; // in the press there is nowhere to throw him: the kick staggers only
            Sound(Cue.BashThud, enemy.Pos, priority: enemy.IsPlayer);
            if (enemy.IsPlayer) PlayerHit = ("GUARD BROKEN!", Time);
            return;
        }

        // Strike when at preferred reach and ready.
        if ((!lowStam || line) && d <= reach + 0.1f && u.Cooldown <= 0 && MaySwing(ring))
        {
            u.RingBlows++;
            StartSwing(u, enemy, SmartSwingDir(u, enemy));
            return;
        }

        // Footwork: punish bounced/staggered openings, bait enemy windups, maintain weapon-reach spacing & circle.
        bool opening = enemy.Action == UnitAction.Stagger || (enemy.Action == UnitAction.Recover && enemy.Bounced);
        if (opening && !lowStam && d > pref * 0.85f)
        {
            u.Wish = dirTo * u.Type.Speed;
            return;
        }
        if (line)
        {
            if (d > reach + 1.5f) { var to = Via(u, enemy.Pos) - u.Pos; u.Wish = to / MathF.Max(0.01f, to.Length()) * u.Type.Speed * 0.6f; }
            else KeepDistance(u, enemy, d, true); // in or back to his fighting distance, as the ranks do (BattleSpacing.cs)
        }
        else if (lowStam && d > reach + 0.8f) return; // clear of him: stand, guard up, and get his breath
        else if (lowStam || recovering && d <= reach + 0.8f)
        {
            var retreat = (-dirTo * 0.75f + side * (strafeDir * 0.65f));
            u.Wish = Vector2.Normalize(retreat) * (u.Type.Speed * 0.72f);
        }
        else if (enemy.Action == UnitAction.Windup && d > reach * 0.88f && d < foeReach + 0.45f && u.Action == UnitAction.None)
        {
            // Bait a whiff: drift just outside the incoming arc while circling.
            var bait = (-dirTo * 0.65f + side * (strafeDir * 0.75f));
            u.Wish = Vector2.Normalize(bait) * (u.Type.Speed * 0.78f);
        }
        else if (d < (IsPoleWeapon(u) ? reach * 0.56f : pref * 0.74f))
        {
            var back = (-dirTo * (IsPoleWeapon(u) ? 0.82f : 0.6f) + side * (strafeDir * 0.75f));
            u.Wish = Vector2.Normalize(back) * (u.Type.Speed * (IsPoleWeapon(u) ? 0.82f : 0.68f));
        }
        // Getting his breath, or the foe mid-windup: circle, do not step back in (else he steps in and out every tick at the edge).
        else if (!recovering && enemy.Action != UnitAction.Windup && d > MathF.Min(pref * 1.15f, reach))
        {
            var close = Via(u, enemy.Pos) - u.Pos;
            var cDir = close.LengthSquared() > 1e-4f ? Vector2.Normalize(close) : dirTo;
            var approach = Vector2.Normalize(cDir + side * (strafeDir * 0.28f));
            u.Wish = approach * u.Type.Speed;
        }
        else
        {
            u.Wish = side * (strafeDir * u.Type.Speed * 0.62f);
        }
        // More than one foe at his elbow: give ground away from the others while he fights the one.
        if (crowd != Vector2.Zero) u.Wish += Vector2.Normalize(crowd) * u.Type.Speed * 0.4f;
        // A man of a standing line circles little: he would wander along it into his neighbours.
        if (u.Duel != null && u.Squad is { } ls && Ranked(ls) && !ls.Broken) u.Wish -= side * Vector2.Dot(u.Wish, side) * 0.6f;
        if (u.Wish.LengthSquared() > u.Type.Speed * u.Type.Speed) u.Wish = Vector2.Normalize(u.Wish) * u.Type.Speed;
    }
}
