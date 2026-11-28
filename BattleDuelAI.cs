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
            // Nearby AI-vs-AI skirmishes (broken ranks, heroes, or unranked fighters within 16m of player) also use tactical spacing, feints & kicks.
            if (!Player.Active || Vector2.DistanceSquared(u.Pos, Player.Pos) > 16f * 16f) return false;
            return u.Squad == null || u.Squad.Broken || u.IsLeader || u.Hero;
        }
        return u.Squad == null || !FightsInRanks(u, u.Squad);
    }

    /// Pick an attack direction that exploits the opponent's open guard side based on tier.
    AttackDir SmartSwingDir(Unit u, Unit target)
    {
        if (u.Type.ThrustOnly) return AttackDir.Thrust;
        int tier = u.Type.Tier;
        // Against plate or scale a trained swordsman goes for the point (Armour.cs: a thrust bites where an edge skids), unless
        // the foe guards against just that.
        if (tier >= 3 && u.Type.Hits == BlowKind.Cut && !IsCrushWeapon(u) && target.Type.Coat >= CoatKind.Scale
            && Dirs.Mirror(target.GuardDir) != AttackDir.Thrust && rng.NextSingle() < (tier >= 5 ? 0.7f : 0.4f)) return AttackDir.Thrust;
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

    /// CR5: Dueling & 1vX footwork, slot pacing, feints, kicks, and ripostes.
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

        // Update explicit directional guard toward incoming swings.
        UpdateGuardDir(u, enemy, dt);

        // Mid-windup feint for T3+ fighters when the target is already mirroring their swing.
        if (u.Action == UnitAction.Windup && u.WindupDuration > 0.05f && u.Type.Tier >= 3 && u.Stamina > 25f && !u.Morphed)
        {
            float prog = 1f - u.ActionTimer / u.WindupDuration;
            if (prog is > 0.25f and < 0.55f && enemy.Action == UnitAction.Block && enemy.GuardDir == Dirs.Mirror(u.Swing))
            {
                float feintChance = u.Type.Tier >= 5 ? 0.28f : 0.14f;
                if (rng.NextSingle() < feintChance * dt * 8f)
                {
                    // Feint into an unblocked thrust or opposite cut!
                    u.Morphed = true;
                    u.Swing = u.Type.Tier >= 5 ? AttackDir.Thrust : Dirs.Mirror(u.Swing);
                    if (u.Swing == Dirs.Mirror(enemy.GuardDir)) u.Swing = AttackDir.Overhead;
                    u.ActionTimer = u.Type.Windup * 0.55f;
                    u.WindupDuration = u.ActionTimer;
                    u.Stamina = MathF.Max(0, u.Stamina - 6f);
                    return;
                }
            }
        }

        if (u.Action == UnitAction.Block)
        {
            if (u.RingTier > 0) { WaitInRing(u, enemy, d, 0); return; }
            // Strafe gently while holding guard instead of freezing stiff.
            float strafeSign = ((int)((Time + u.Index * 0.7f) / 2.2f) & 1) == 0 ? 1f : -1f;
            u.Wish = side * (strafeSign * u.Type.Speed * 0.42f);
            return;
        }

        float reach = ReachOf(u) + (enemy.Mounted ? 0.9f : 0f);
        float pref = MathF.Max(0.95f, FightDist(u));
        bool alone = ring.Men.Count == 1;
        if (u.RingTier > 0) { WaitInRing(u, enemy, d, reach); return; } // his turn has not come (BattleRing.cs)

        // An attacker out of reach goes round to his own side of the foe.
        float off = u.RingPlace < 0 || alone ? 0 : MathHelper.WrapAngle(RingAngle(u) - AngleFrom(enemy, u));
        if (d > reach + 0.4f && MathF.Abs(off) > 0.3f)
        {
            var round = Via(u, RingStep(u, enemy, MathF.Max(pref, d - 1))) - u.Pos;
            if (round.LengthSquared() > 1e-4f) u.Wish = Vector2.Normalize(round) * u.Type.Speed;
            return;
        }

        // Spacing & footwork for primary attacker (or 1v1):
        float strafeDir = ((int)((Time + u.Index * 0.7f) / 2.2f) & 1) == 0 ? 1f : -1f;
        if (MathF.Abs(off) > 0.35f) strafeDir = MathF.Sign(off); // back toward his place in the ring
        bool lowStam = u.Stamina < 24f;
        bool recovering = u.Cooldown > 0.35f;

        // Riposte immediately after parrying!
        if (u.RiposteReady && d <= reach + 0.25f && MaySwing(ring))
        {
            u.RingBlows++;
            StartSwing(u, enemy, SmartSwingDir(u, enemy));
            return;
        }

        // T3+ kick / bash against a turtling shielded foe.
        if (u.Type.Tier >= 3 && d <= 1.95f && u.Cooldown <= 0 && enemy.Action == UnitAction.Block && enemy.Type.HasShield && u.Stamina > 32f && rng.NextSingle() < 0.22f)
        {
            u.Stamina -= 15f;
            u.Action = UnitAction.Recover;
            u.ActionTimer = 0.32f;
            u.BashedAt = Time;
            Stagger(enemy, 0.85f, guardBreak: true);
            enemy.Stamina = MathF.Max(0, enemy.Stamina - 26f);
            enemy.Pos += dirTo * 1.05f;
            Sound(Cue.BashThud, enemy.Pos, priority: enemy.IsPlayer);
            if (enemy.IsPlayer) PlayerHit = ("GUARD BROKEN!", Time);
            return;
        }

        // Strike when at preferred reach and ready.
        if (!lowStam && d <= reach + 0.1f && u.Cooldown <= 0 && MaySwing(ring))
        {
            u.RingBlows++;
            StartSwing(u, enemy, SmartSwingDir(u, enemy));
            return;
        }

        // Footwork: maintain preferred weapon distance, strafe laterally, step back when low on stamina or whiffing.
        if (lowStam && d > reach + 0.8f) return; // clear of him: stand, guard up, and get his breath
        if (lowStam || recovering && d <= reach + 0.8f)
        {
            var retreat = (-dirTo * 0.75f + side * (strafeDir * 0.65f));
            u.Wish = Vector2.Normalize(retreat) * (u.Type.Speed * 0.72f);
        }
        else if (d < pref * 0.74f)
        {
            var back = (-dirTo * 0.6f + side * (strafeDir * 0.8f));
            u.Wish = Vector2.Normalize(back) * (u.Type.Speed * 0.68f);
        }
        else if (d > MathF.Min(pref * 1.15f, reach))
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
    }
}
