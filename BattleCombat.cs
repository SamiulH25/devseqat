using Microsoft.Xna.Framework;

namespace Ironfield;

/// Battle: the damage path (TickAction -> Strike -> Hit -> Kill), horses, arrows, braced spears and couched lances.
public partial class Battle
{
    /// CR2: Active swing duration by weapon weight (0.12s - 0.20s).
    float ActiveTimeOf(Unit u)
    {
        if (u.SwingsPaths) return ContactTimeOf(u); // long enough to be seen and answered (BattleContact.cs)
        var w = Weapons.Of(u.Type.Look.Weapon);
        float t = w.Active > 0 ? w.Active : w.Grip switch { Grip.Two => 0.18f, Grip.Pole => 0.16f, _ => 0.15f };
        return u.Swing == AttackDir.Thrust ? MathF.Max(0.12f, t - 0.02f) : t;
    }

    /// Two fidelity tiers (COMBAT_REWORK.md): full per-tick angular sweep in duels, FullFidelity arenas, for the player, and within 18m of the player.
    bool HighFidelity(Unit u) => Options.Duel || Options.FullFidelity || u.IsPlayer || (Player.Active && Vector2.DistanceSquared(u.Pos, Player.Pos) <= 18f * 18f);

    /// CR4: Weapon class helpers shared by both player and AI troops.
    internal static bool IsCrushWeapon(Unit a) => a.Type.Style == AttackStyle.Crush
        || Weapons.Of(a.Type.Look.Weapon).Has("crushes");

    internal static bool IsPoleWeapon(Unit a) => Look.GripOf(a.Type.Look.Weapon) == Grip.Pole;

    internal static bool IsTwoHandSword(Unit a) => !a.Type.HasShield
        && Weapons.Of(a.Type.Look.Weapon).Has("longblade");

    internal static bool IsSwordAndShield(Unit a) => a.Type.HasShield
        && Weapons.Of(a.Type.Look.Weapon).Has("shieldsword");

    /// The tier a man fights at: his troop's, or for a leader (the captain troop, tier 0: you, an enemy captain, a lord) one read
    /// from his Arms, so a lord with Arms 50 guards, parries and feints as a tier IV man (Arms 5 -> I, 35 -> III, 80 -> VI).
    internal static int FightTier(Unit u) => u.Type.Tier > 0 ? u.Type.Tier : Math.Clamp(1 + (int)(u.Type.Skills.Arms / 15), 1, Troops.MaxTier);

    /// CR3: Skill factor (0..1) from troop tier and squad drill governing guard-switch speed, parry window and stamina recovery.
    internal static float GuardSkill(Unit u) => Math.Clamp((FightTier(u) - 1) / 5f * 0.65f + (u.Squad?.Drill ?? 0.45f) * 0.35f, 0f, 1f);

    /// CR3: Update an AI fighter's explicit GuardDir toward an incoming threat at tier/drill-scaled reaction speed.
    internal void UpdateGuardDir(Unit u, Unit? threat, float dt, bool raise = true)
    {
        if (u.GuardSwitchCd > 0) u.GuardSwitchCd = MathF.Max(0, u.GuardSwitchCd - dt);
        if (threat == null || !threat.Active || u.Type.Look.Beast || u.Type.Huge || u.Type.BlockChance <= 0) return;
        bool incoming = threat.Action is UnitAction.Windup or UnitAction.Active || (threat.IsPlayer && threat.Charging);
        if (!incoming) return;
        if (threat.Target != u && !threat.IsPlayer) return;
        if (Vector2.DistanceSquared(u.Pos, threat.Pos) > 4.2f * 4.2f) return;

        float skill = GuardSkill(u);
        var want = Dirs.Mirror(threat.Swing);
        if (u.GuardDir != want && u.GuardSwitchCd <= 0)
        {
            u.GuardDir = want;
            u.BlockStart = Time;
            u.GuardSwitchCd = MathHelper.Lerp(0.82f, 0.16f, skill);
        }
        // Trained troops raise active guard against an incoming windup when not swinging.
        if (raise && u.Action == UnitAction.None && u.Stamina > 18f && threat.Action == UnitAction.Windup
            && (FightTier(u) >= 3 || (u.Type.HasShield && FightTier(u) >= 2))
            && u.GuardDir == want && u.GuardSwitchCd <= MathHelper.Lerp(0.55f, 0.16f, skill))
        {
            u.Action = UnitAction.Block;
            u.ActionTimer = threat.ActionTimer + GuardHold(threat, 0.18f);
            u.BlockStart = Time;
            u.Guard = true;
            u.Face(threat.Pos - u.Pos);
        }
    }
    static bool HeavyCleaver(Unit u) => Weapons.Of(u.Type.Look.Weapon).Has("cleaves");

    static int CleaveCap(Unit u) => u.Swing switch
    {
        AttackDir.Thrust => u.Type.Style == AttackStyle.Thrust ? 2 : 1,
        AttackDir.Overhead => HeavyCleaver(u) ? 2 : 1,
        _ => HeavyCleaver(u) ? 3 : (u.IsPlayer ? 2 : 1),
    };

    void TickAction(Unit u, float dt)
    {
        if (u.IsPlayer && u.Action == UnitAction.Windup) PickStoop(u);
        if (u.HitStop > 0) { u.HitStop = MathF.Max(0, u.HitStop - dt); return; }
        if (u.Action == UnitAction.None || (u.IsPlayer && u.Action == UnitAction.Block)) return;
        if (u.Action == UnitAction.Active)
        {
            float prev = u.SwingProgress;
            u.ActionTimer -= dt;
            u.SwingProgress = Math.Clamp(1f - MathF.Max(0, u.ActionTimer) / MathF.Max(0.01f, u.ActiveDuration), 0f, 1f);
            TickActive(u, prev, u.SwingProgress);
            if (u.Action != UnitAction.Active) return; // clash, stagger, or cleave-stop ended Active early
            if (u.ActionTimer > 0) return;
            if (u.IsPlayer) riposteSwing = false;
            u.LastSwing = u.Swing;
            u.Action = UnitAction.Recover;
            float whiffMult = u.HitCount == 0 && IsCrushWeapon(u) ? 1.15f : 1f; // CR4: axes/maces have heavier whiff recovery
            u.ActionTimer = (u.IsPlayer ? 0.42f * u.Type.Recover / 0.5f : u.Mounted ? MathF.Min(u.Type.Recover, SaddleRecover) : u.Type.Recover) * whiffMult;
            return;
        }
        if ((u.ActionTimer -= dt) > 0) return;
        switch (u.Action)
        {
            case UnitAction.Windup:
                u.Action = UnitAction.Active;
                u.ActiveDuration = ActiveTimeOf(u);
                u.ActionTimer = u.ActiveDuration;
                u.SwingProgress = 0;
                u.ClearHits();
                if (!u.IsPlayer && !u.Mounted && !u.Type.Flying && HighFidelity(u) && u.DodgeTimer <= 0)
                {
                    u.LungeVel = u.Dir * AttackStep(u); // BattleSpacing.cs
                    u.LungeTimer = 0.11f;
                }
                break;
            case UnitAction.Recover:
                u.Action = UnitAction.None;
                u.Bounced = false;
                if (u.IsPlayer) lastRecovered = Time;
                if (!u.IsPlayer) u.Cooldown = MathF.Max(u.Cooldown, SwingPause(u)); // his breath between blows, by his Arms
                break;
            default:
                u.Action = UnitAction.None;
                u.Guard = false;
                u.GuardBroken = false;
                u.Bounced = false;
                break;
        }
    }

    /// The pause a man takes between blows, set by his Arms: a levy (Arms 14) about 1.9 s, a tier IV man (55) about 1.5 s, a
    /// tier VI veteran (85) about 1.2 s; each man a little quicker or slower than his fellows (his grit), a named veteran quicker.
    /// The random part keeps a line from swinging as one. Creatures, riders, heroes and men fighting a creature keep the old short beat.
    public const float DuelPause = 0.5f, PauseBase = 1.8f, PausePerArms = 0.01f, PauseMin = 0.8f, PauseSpread = 0.4f;
    internal float SwingPause(Unit u)
    {
        if (u.Type.Wild || u.Mounted || u.Hero || u.Target is { Type.Wild: true }) return rng.NextSingle() * 0.45f; // no man holds back against a beast
        float arms = u.Type.Skills.Arms * (0.85f + 0.3f * GritOf(u.Index)) * (1 + u.VeteranBonus * 2);
        float pause = Math.Clamp(PauseBase - arms * PausePerArms, PauseMin, PauseBase) + rng.NextSingle() * PauseSpread;
        // Man to man (a duel, or alone at one foe): the breath meant to pace a line would leave him idle most of the fight.
        return Options.Duel || u.Ring is { Men.Count: 1 } r && r.Foe == u.Target && (r.Foe.IsLeader || r.Foe.Hero) ? pause * DuelPause : pause;
    }

    void TickActive(Unit a, float prevProg, float curProg)
    {
        if (a.SwingsPaths)
        {
            SweepContact(a, prevProg, curProg, (curProg - prevProg) * a.ActiveDuration);
            return;
        }
        if (a.Type.Flying)
        {
            if (!a.MassSwung && curProg >= 0.45f) { a.MassSwung = true; Strike(a); }
            return;
        }
        if (!HighFidelity(a))
        {
            if (!a.MassSwung && curProg >= 0.45f) { a.MassSwung = true; Strike(a); }
            return;
        }
        SweepActive(a, prevProg, curProg);
    }

    /// CR2: Full per-tick angular sweep with accels/drags, sequential cleave, cleave-stop, and blade clashes/chambers.
    void SweepActive(Unit a, float prevProg, float curProg)
    {
        bool mountedLance = a.Mounted && IsLance(a);
        float baseReach = a.Mounted && !a.IsPlayer && !mountedLance ? MathF.Min(a.Type.Reach, MountedMeleeReach) : ReachOf(a);
        float reach = a.Swing switch
        {
            AttackDir.Thrust => baseReach + (a.IsPlayer ? 0.7f : 0.45f),
            AttackDir.Overhead => baseReach + 0.35f,
            _ => baseReach + 0.35f,
        };
        if (a.Mounted) reach += 0.45f;

        float minAng, maxAng, effReach = reach;
        if (a.Swing == AttackDir.Thrust)
        {
            if (curProg < 0.12f || prevProg > 0.90f) return;
            minAng = mountedLance ? -0.28f : -0.34f; maxAng = mountedLance ? 0.28f : 0.34f;
            effReach = reach * MathHelper.Lerp(mountedLance ? 0.65f : 0.6f, 1.0f, Math.Clamp(curProg / 0.75f, 0f, 1f));
        }
        else if (a.Swing == AttackDir.Overhead)
        {
            if (curProg < 0.20f || prevProg > 0.92f) return;
            minAng = -0.48f; maxAng = 0.48f;
        }
        else
        {
            float halfArc = IsTwoHandSword(a) ? 1.28f : a.Mounted ? 1.25f : 1.12f; // CR4: greatswords & mounted cuts sweep wider
            float sign = a.Swing == AttackDir.Left ? 1f : -1f; // Left sweeps -halfArc -> +halfArc; Right sweeps +halfArc -> -halfArc
            float a0 = MathHelper.Lerp(-halfArc, halfArc, prevProg) * sign;
            float a1 = MathHelper.Lerp(-halfArc, halfArc, curProg) * sign;
            minAng = MathF.Min(a0, a1) - 0.32f;
            maxAng = MathF.Max(a0, a1) + 0.32f;
        }

        float dmg = StyleBlow(a, (a.IsPlayer ? a.Type.Damage : a.Type.MeleeDamage) * a.Power);
        if (a.Mounted && a.IsPlayer) dmg *= 1 + 0.1f * RidingEdge;
        int cap = CleaveCap(a);
        bool heavy = HeavyCleaver(a);

        // Deterministic candidate list sorted by distance then index.
        var near = Near(a.Pos, effReach + 1.2f, nearBrace);
        List<Unit>? hits = null;
        for (int i = 0; i < near.Count; i++)
        {
            var t = near[i];
            if ((t.Team == a.Team && !(a.IsPlayer && Mad)) || t == a || !t.Active || a.AlreadyHit(t.Index)) continue;
            var d = t.Pos - a.Pos;
            float len = d.Length();
            float targetReach = effReach + (t.Mounted ? 0.55f : 0f) + (a.Mounted ? 0.25f : 0f);
            if (len > targetReach) continue;
            if (len > 0.01f)
            {
                float rel = MathHelper.WrapAngle(MathF.Atan2(d.Y, d.X) - a.Facing);
                // Mounted cuts still obey swing direction (left cuts hit left, right cuts hit right) with a slight stirrup-side margin.
                float pad = a.Mounted ? 0.22f : 0f;
                if (rel < minAng - pad || rel > maxAng + pad) continue;
            }
            (hits ??= new List<Unit>(4)).Add(t);
        }
        if (hits == null) return;
        if (hits.Count > 1) hits.Sort((x, y) =>
        {
            int c = Vector2.DistanceSquared(x.Pos, a.Pos).CompareTo(Vector2.DistanceSquared(y.Pos, a.Pos));
            return c != 0 ? c : x.Index.CompareTo(y.Index);
        });

        for (int i = 0; i < hits.Count; i++)
        {
            var t = hits[i];
            if (!t.Active) continue;

            // Blade Clash / Chambering (CR2): intersecting swings from mirrored directions clash steel!
            if (Clashes(a, t))
            {
                TriggerClash(a, t);
                return;
            }

            float taper = a.HitCount switch { 0 => 1f, 1 => 0.72f, _ => 0.50f };
            a.RecordHit(t.Index);
            if (!a.IsPlayer)
            {
                if (a.Type.Look.Face == "troll") Sound(Cue.TrollSweep, a.Pos);
                else if (a.Type.Look.Face == "wolf") Sound(Cue.WolfSnarl, a.Pos);
                else if (a.Type.Look.Face == "bear") Sound(Cue.BearRoar, a.Pos);
                else if (a.Type.Look.Face == "spider") Sound(Cue.SpiderChitter, a.Pos);
            }
            bool stopped = Hit(a, t, dmg * taper, false);
            if (!a.IsPlayer && a.Type.Has("sweep") && a.HitCount == 1) Sweep(a, t, dmg, effReach + 0.3f);

            // Cleave-stop: 1H/axes stop on blocks or heavy armor unless charged; cap ends swing.
            bool armorStop = !heavy && (stopped || (t.Type.Armor >= 14f && a.Power < 1.35f));
            if (a.Action != UnitAction.Active || a.HitCount >= cap || armorStop)
            {
                if (a.Action == UnitAction.Active) EndSwing(a);
                return;
            }
        }
    }

    /// The weapon stops where it is: the swing is over early.
    void EndSwing(Unit a)
    {
        if (a.IsPlayer) riposteSwing = false;
        a.LastSwing = a.Swing;
        a.Action = UnitAction.Recover;
        a.ActionTimer = a.IsPlayer ? 0.42f * a.Type.Recover / 0.5f : a.Mounted ? MathF.Min(a.Type.Recover, SaddleRecover) : a.Type.Recover;
    }

    /// Whether this blade, arriving, meets the other's swing from the mirrored side and rings off it.
    static bool Clashes(Unit a, Unit t) => !a.Type.Huge && !t.Type.Huge && !a.Type.Look.Beast && !t.Type.Look.Beast
        && t.Action is UnitAction.Active or UnitAction.Windup
        && t.Swing == Dirs.Mirror(a.Swing)
        && SideOf(a, t) == Side.Front && SideOf(t, a) == Side.Front;

    /// CR2: Two mirrored swings collide -> steel ring, spark flash, recoil pushback, and fast counter-windup on chamber.
    /// Shift a unit by melee recoil/knockback without ever pushing them through a fortress wall bar.
    void NudgePos(Unit u, Vector2 delta)
    {
        var to = u.Pos + delta;
        // Beside a wall no one is shoved: a shove and a step together could carry him round the end of a stretch of it.
        if (Wall != null && (Wall.NearWall(u.Pos) || Wall.NearWall(to))) return;
        u.Pos = to;
    }

    void TriggerClash(Unit a, Unit t)
    {
        var mid = (a.Pos + t.Pos) * 0.5f;
        var sep = t.Pos - a.Pos;
        var n = sep.LengthSquared() > 1e-4f ? Vector2.Normalize(sep) : a.Dir;
        if (!a.Mounted) NudgePos(a, -n * 0.35f);
        if (!t.Mounted) NudgePos(t, n * 0.35f);
        a.ClashedAt = t.ClashedAt = Time;
        a.HitStop = t.HitStop = 0.055f;
        bool chamber = t.Action == UnitAction.Windup; // t swung into a's active blade = chamber!
        Sound(Cue.ParrySteel, mid, priority: a.IsPlayer || t.IsPlayer);
        Flash("clash", mid, 1.4f, a.Team, chamber ? "chamber" : "clash", n);
        if (chamber)
        {
            if (a.IsPlayer) { a.Bounced = true; a.Action = UnitAction.Recover; a.ActionTimer = 0.55f; }
            else Stagger(a, 0.55f);
            t.ActionTimer = MathF.Min(t.ActionTimer, 0.06f); // fast counter-windup!
            if (t.IsPlayer) { RiposteUntil = Time + RiposteTime; Parries++; AwardBattleSkill("Arms", 0.10f); PlayerHit = ("CHAMBER! COUNTER", Time); }
            else { t.RiposteReady = true; if (a.IsPlayer) PlayerHit = ("CHAMBERED!", Time); }
        }
        else
        {
            // Mutual blade clash: both recoil briefly and reset to neutral.
            a.Bounced = t.Bounced = true;
            a.Action = UnitAction.Recover; a.ActionTimer = 0.22f;
            t.Action = UnitAction.Recover; t.ActionTimer = 0.22f;
            if (a.IsPlayer || t.IsPlayer) PlayerHit = ("BLADE CLASH!", Time);
        }
    }

    /// Warband/Bannerlord weapon bounce on a clean block: attacker recoils into extended recovery, defender gains initiative.
    void RecoilBlock(Unit a, Unit t)
    {
        if (a.IsPlayer || a.Type.Huge || a.Type.Look.Beast) return;
        a.Bounced = true;
        a.HitStop = 0.045f;
        t.HitStop = MathF.Max(t.HitStop, 0.035f);
        a.Action = UnitAction.Recover;
        a.ActionTimer = MathF.Max(0.28f, a.Type.Recover * 1.15f);
        var sep = t.Pos - a.Pos;
        if (!a.Mounted && sep.LengthSquared() > 1e-4f) NudgePos(a, -Vector2.Normalize(sep) * 0.16f);
        t.Cooldown = MathF.Min(t.Cooldown, 0.14f); // initiative passes to the defender
        if (HighFidelity(a)) Flash("clash", (a.Pos + t.Pos) * 0.5f, 0.85f, t.Team, "block");
    }

    /// A rider's sword arm reaches about as far as a man's on foot: a troop's Reach is its lance or pike, not its blade.
    internal const float MountedMeleeReach = 1.9f;

    void Strike(Unit a)
    {
        float dmg = StyleBlow(a, (a.IsPlayer ? a.Type.Damage : a.Type.MeleeDamage) * a.Power); // a shooter hand to hand has only his sidearm
        if (!a.IsPlayer)
        {
            if (a.Type.Flying) { Sound(Cue.WyvernScreech, a.Pos); Climb(a); } // struck or missed, a wyvern climbs away to come again
            if (a.Target is not { Active: true } t) return;
            float extra = (t.Mounted ? 0.5f : 0) + (a.Mounted ? 0.5f : 0); // a horse's bulk stands foes off: both ways
            // A rider's sword lands beside the horse; a lance reaches further straight ahead with closing momentum.
            bool lanceThrust = a.Mounted && IsLance(a);
            float aiReach = a.Mounted && !lanceThrust ? MathF.Min(a.Type.Reach, MountedMeleeReach) : ReachOf(a);
            bool lands = lanceThrust
                ? InArc(a, t, aiReach + 0.45f + extra, 0.55f)
                : a.Mounted
                    ? Vector2.Distance(a.Pos, t.Pos) <= aiReach + 0.35f + extra
                    : InArc(a, t, aiReach + 0.4f + extra, 0.5f);
            if (lanceThrust && lands)
            {
                float closing = MathF.Max(0, Vector2.Dot(a.Vel - t.Vel, a.Dir));
                float dist = Vector2.Distance(a.Pos, t.Pos);
                dmg *= dist < 1.15f && a.Speed < 2.2f ? 0.68f : 1f + Math.Clamp(closing * 0.055f, 0f, 0.45f);
            }
            if (lands)
            {
                if (a.Type.Look.Face == "troll") Sound(Cue.TrollSweep, a.Pos);
                else if (a.Type.Look.Face == "wolf") Sound(Cue.WolfSnarl, a.Pos);
                else if (a.Type.Look.Face == "bear") Sound(Cue.BearRoar, a.Pos);
                else if (a.Type.Look.Face == "spider") Sound(Cue.SpiderChitter, a.Pos);
                Hit(a, t, dmg, false);
            }
            if (lands && a.Type.Has("sweep")) Sweep(a, t, dmg, aiReach + 0.4f);
            return;
        }
        // Player: thrusts reach far but hit one man; side cuts sweep a wide arc and cleave up to 3.
        var (reach, minDot, cleave) = a.Swing switch
        {
            AttackDir.Thrust => (ReachOf(a) + 0.7f, 0.8f, 1),
            AttackDir.Overhead => (ReachOf(a) + 0.3f, 0.6f, 1),
            _ => (ReachOf(a) + 0.3f, 0.2f, 3),
        };
        if (a.Mounted) { reach += 0.4f; dmg *= 1 + 0.1f * RidingEdge; } // the player rides high in the saddle and can swing further
        int hits = 0;
        bool cleaved = false;
        foreach (var t in Near(a.Pos, reach + 1, nearBrace).Where(t => (t.Team != a.Team || Mad) && t != a && t.Active).OrderBy(t => Vector2.DistanceSquared(t.Pos, a.Pos)).ThenBy(t => t.Index).ToList())
        {
            if (!InArc(a, t, reach + (t.Mounted ? 0.6f : 0), minDot)) continue;
            if (hits < cleave)
            {
                hits++;
                Hit(a, t, dmg, false);
                // Heavy 2H overhead kill cleaves through into one adjacent foe!
                if (t.Dead && a.Swing == AttackDir.Overhead && a.Type.Look.Shield == "" && !cleaved) { cleaved = true; cleave = 2; }
            }
            else break;
        }
    }

    /// What your own hands did (P3): arrow and lance hits, ripostes, and kills from the saddle or the bow.
    void CountDeed(Unit t, bool ranged, bool lance)
    {
        if (ranged) { ArrowHits++; AwardBattleSkill("Bowcraft", 0.10f); }
        if (lance) { LanceHits++; AwardBattleSkill("Riding", 0.20f); }
        if (riposteSwing && !ranged && !lance) { Ripostes++; AwardBattleSkill("Arms", 0.10f); }
        if (t.Dead)
        {
            if (ranged) { ArrowKills++; AwardBattleSkill("Bowcraft", 0.25f); }
            else
            {
                AwardBattleSkill("Arms", 0.28f);
                if (Player.Mounted) { SaddleKills++; AwardBattleSkill("Riding", 0.28f); }
            }
        }
    }

    static bool InArc(Unit a, Unit t, float reach, float minDot)
    {
        var d = t.Pos - a.Pos;
        float l = d.Length();
        return l <= reach && (l < 0.01f || Vector2.Dot(d / l, a.Dir) >= minDot);
    }

    /// Mount & Blade speed bonus: blows land harder the faster the two bodies close on each other.
    /// High ground in melee: a smooth curve on how far above his foe a man stands, up to +-15%, and up to +10% more
    /// for running downhill into the blow (a charge down a slope).
    internal static float HighGround(float above, float slope, float speed) =>
        0.15f * MathF.Tanh(above / 3) + (speed > 3 ? Math.Clamp(-slope, 0, 0.1f) : 0);

    static float SpeedBonus(Unit a, Unit t)
    {
        var n = t.Pos - a.Pos;
        float l = n.Length();
        if (l < 0.01f) return 0;
        var rel = a.Vel - t.Vel;
        float eff = 0.4f * rel.Length() + 0.6f * Vector2.Dot(rel, n / l);
        return MathF.Max(0, eff - 2) * 0.05f;
    }

    /// A rider in a standing fight with men on foot (not a lance charge): he strikes down from above, so his blow is
    /// harder to guard and lands heavier, and he fights with his sidearm at its pace, not the lance's.
    internal const float SaddleGuard = 0.75f, SaddleBlow = 1.15f, SaddleRecover = 0.6f;
    /// How far off an archer's lead may be, as a share of how far his mark moves while the arrow flies.
    internal const float LeadError = 0.32f;
    /// An arrow or bolt in a horse does this share of its damage: a big beast takes many before it falls (at full damage six
    /// longbow arrows killed a warhorse, and its rider was shot on foot).
    internal const float HorseArrow = 0.5f;

    /// What of a shaft reaches the horse: less through barding, which a piercing point half ignores.
    static float HorseShaft(Unit rider, Unit shooter) => HorseArrow * (1 - Armour.BardingStop(rider.Horse!.Barding) * (1 - shooter.Type.Pierce * 0.5f));

    enum Side { Front, Flank, Rear }

    /// Outlaws do not fight fair: a knife from the side or behind goes deeper, and a man reeling gets kicked.
    static float Dirty(Unit a, Unit t, Side side) => a.Type.Culture != "bandit" ? 1
        : (side != Side.Front ? 1.2f : 1) * (t.Action == UnitAction.Stagger ? 1.25f : 1);
    /// A blow from a man of a broken company (a crowd, not a line) does this much.
    const float BrokenBlow = 0.8f;

    static Side SideOf(Unit a, Unit t)
    {
        var from = a.Pos - t.Pos;
        if (from.LengthSquared() < 1e-4f) return Side.Front;
        float dot = Vector2.Dot(Vector2.Normalize(from), t.Dir);
        // A man squared up to another foe has only the corner of his eye for a second one off to his side (a beast is no such man: its sweep is no aimed blow, and it towers over all round it).
        float front = !a.Type.Huge && !t.Type.Huge && t.Target != null && t.Target != a && t.Target.Active ? 0.75f : 0.4f;
        return dot > front ? Side.Front : dot < -0.4f ? Side.Rear : Side.Flank;
    }

    /// One blow (melee, arrow or lance) from a at t: horse hits, blocks and parries, then damage multipliers.
    /// Returns true if the blow was blocked, parried, or stopped cleanly.
    /// Deal combat-only durability damage to an intact shield. Axes, crushing weapons, lances, and monsters split shields fastest.
    /// Returns true if the shield shattered on this blow.
    /// A man's blow met his foe's shield or blade: parried, held at the cost of stamina and shield, or broken through
    /// (false, with what gets past in `dmg`).
    bool Caught(Unit a, Unit t, ref float dmg, bool lance, HitRegion met)
    {
        bool matched = t.GuardDir == Dirs.Mirror(a.Swing);
        bool auraCut = (a.IsPlayer && AuraBlade) || FoeBlade(a, false);
        float crushMult = (IsCrushWeapon(a) ? 1.6f : 1f) * (lance ? 1.6f : 1f) * (auraCut ? 1.5f : 1f);
        if (matched && t.Action == UnitAction.Block && !lance && !auraCut && TryParry(a, t, GuardSkill(t))) return true;
        bool wallLock = t.Squad?.Formation == Formation.ShieldWall && t.HasShield && InOrder(t);
        if (met == HitRegion.Shield) return ShieldTakes(a, t, ref dmg, lance, matched, crushMult, wallLock);
        return !auraCut && WeaponTakes(a, t, ref dmg, crushMult);
    }

    /// A guard raised the right way just as the blow comes (a man of tier III up): free, and it throws the attacker off.
    bool TryParry(Unit a, Unit t, float skill)
    {
        if (a.Type.Huge || Time - t.BlockStart > 0.16f + 0.18f * skill || FightTier(t) < 3) return false;
        t.Stamina = MathF.Max(0, t.Stamina - 2f);
        t.RiposteReady = true;
        t.Cooldown = 0;
        if (a.IsPlayer) { a.Bounced = true; a.Action = UnitAction.Recover; a.ActionTimer = 0.55f; }
        else Stagger(a, 0.55f);
        Sound(Cue.ParrySteel, t.Pos, priority: a.IsPlayer);
        Flash("parry", (a.Pos + t.Pos) * 0.5f, 1.1f, t.Team, "parry");
        if (a.IsPlayer) PlayerHit = ("PARRIED!", Time);
        return true;
    }

    bool ShieldTakes(Unit a, Unit t, ref float dmg, bool lance, bool matched, float crushMult, bool wallLock)
    {
        if (DamageShield(t, dmg, a, ranged: false, lance))
        {
            dmg *= 0.35f; // splintering shield lets a partial blow through
            return false;
        }
        t.Stamina -= dmg * 0.78f * crushMult * (matched ? 0.65f : 1f) * (wallLock ? 0.65f : 1f) / MathF.Max(0.75f, RankGuard(t));
        if (t.Stamina <= 0)
        {
            t.Stamina = 0;
            Stagger(t, 0.9f, guardBreak: true);
            Sound(Cue.ShieldSplinter, t.Pos, priority: a.IsPlayer);
            if (a.IsPlayer) PlayerHit = ("GUARD BREAK!", Time);
            dmg *= 0.45f; // shattered guard lets partial blow through
            return false;
        }
        Held(a, t);
        Sound(ShieldCue(t), t.Pos, priority: a.IsPlayer);
        return true;
    }

    bool WeaponTakes(Unit a, Unit t, ref float dmg, float crushMult)
    {
        t.Stamina -= dmg * 0.85f * crushMult * (a.Mounted && !t.Mounted ? 1.25f : 1f);
        if (t.Stamina <= 0)
        {
            t.Stamina = 0;
            Stagger(t, 0.9f, guardBreak: true);
            Sound(Cue.ShieldSplinter, t.Pos, priority: a.IsPlayer);
            if (a.IsPlayer) PlayerHit = ("GUARD BREAK!", Time);
            dmg *= 0.5f;
            return false;
        }
        Held(a, t);
        Sound(Cue.ParrySteel, t.Pos, priority: a.IsPlayer);
        return true;
    }

    /// The blow held: he stays on his guard and the attacker's weapon comes off it.
    void Held(Unit a, Unit t)
    {
        if (t.Guard) t.Cooldown = 0;
        StyleBlocked(t);
        t.Action = UnitAction.Block;
        t.ActionTimer = 0.25f;
        RecoilBlock(a, t);
        if (a.IsPlayer) PlayerHit = ("BLOCKED", Time);
    }

    bool DamageShield(Unit t, float rawDmg, Unit a, bool ranged, bool lance)
    {
        if (!t.HasShield || t.ShieldMaxHp <= 0f) return false;
        float mult = 1f;
        if (ranged)
            mult = Look.GripOf(a.Type.Look.Weapon) switch
            {
                Grip.Crossbow => 1.15f,
                Grip.Thrown when !Throws(a, "burns") && !Throws(a, "snares") => 1.3f, // a javelin drags a shield down
                _ => 0.55f,
            };
        else
        {
            if (IsCrushWeapon(a)) mult *= 1.85f;
            else if (Look.GripOf(a.Type.Look.Weapon) == Grip.Two) mult *= 1.35f;
            if (lance) mult *= 2.2f;
            if (a.Type.Huge) mult *= 2.4f;
        }
        t.ShieldHp = MathF.Max(0f, t.ShieldHp - MathF.Max(2f, rawDmg * mult));
        if (t.ShieldHp > 0f) return false;

        t.ShieldBroken = true;
        t.StuckArrows = 0;
        Stagger(t, 0.75f, guardBreak: true);
        t.Morale = MathF.Max(0f, t.Morale - 6f);
        Sound(Cue.ShieldSplinter, t.Pos, priority: t.IsPlayer || a.IsPlayer);
        Flash("shield_break", t.Pos, 1.4f, t.Team, "shield_break");
        if (t.IsPlayer) { PlayerHit = ("SHIELD SHATTERED!", Time); Log("Your shield shatters!"); }
        else if (a.IsPlayer) PlayerHit = ("SHIELD SHATTERED!", Time);
        return true;
    }

    /// Where a blow lands when no weapon path says (arrows and riders until CC8): by the swing, a high cut mostly high.
    HitRegion RollRegion(AttackDir swing, bool ranged)
    {
        var (head, torso, arm) = ranged ? (0.12f, 0.55f, 0.18f) : swing switch
        {
            AttackDir.Overhead => (0.55f, 0.25f, 0.2f),
            AttackDir.Thrust => (0.1f, 0.65f, 0.1f),
            _ => (0.15f, 0.45f, 0.25f),
        };
        float r = rng.NextSingle();
        return r < head ? HitRegion.Head : r < head + torso ? HitRegion.Torso : r < head + torso + arm ? HitRegion.Arm : HitRegion.Leg;
    }

    internal bool Hit(Unit a, Unit t, float dmg, bool ranged, bool lance = false, bool plunge = false, bool directRider = false, HitRegion? region = null, BlowImpact? impact = null)
    {
        if (!ranged && Apart(a, t)) return false; // one on the wall, the other under it
        if (a.Team == 1) dmg *= Options.EnemyDamage;
        if (OutOfReach(a, t, ranged)) { if (a.IsPlayer) PlayerHit = ("OUT OF REACH", Time); return true; } // a wyvern aloft (BattleMonsters.cs)
        if (ranged && Wall != null && Wall.Inside(t.Pos) && !Wall.Inside(a.Pos) && Terrain.Height(t.Pos) > Terrain.Height(a.Pos) + 2) dmg *= 0.6f; // merlons
        if (ranged && Engines.Count > 0 && Sheltered(t)) dmg *= 0.25f; // under a ram's roof, behind a tower (BattleEngines.cs)
        // Melee/unaimed strikes may hit the horse; aimed projectiles already resolved horse vs rider by impact height.
        // By contact the blow or the arrow has met the mount or the man; else it is a matter of odds.
        if (t.Mounted && (region == HitRegion.Horse || region == null && !directRider && (!ranged && t.Horse!.Deck > 0 // nobody on foot reaches a driver that high: the beast takes the blow
            || rng.NextSingle() < (ranged ? 0.55f : a.Type.Class == UnitClass.Skirmisher ? 0.55f : 0.18f))))
        {
            HitHorse(t, dmg * a.Type.VsMounted * (a.Squad?.Company?.VsMounted ?? 1) * (ranged ? HorseShaft(t, a) : 1), a); // a horse carries many arrows before it falls
            return false;
        }

        bool ball = ranged && Weapons.Of(a.Type.Look.Weapon).Has("powder"); // a gonne's ball: no shield or testudo stops it
        // Testudo (D4): a halted company of shield men under arrows raises its shields all round.
        if (ranged && !ball && t.Mods.Testudo > 0 && t.HasShield && !t.IsPlayer && t.Vel.LengthSquared() < 1 && rng.NextSingle() < t.Mods.Testudo)
        {
            if (!DamageShield(t, dmg, a, ranged: true, lance: false))
            {
                if (t.StuckArrows < 4) t.StuckArrows++;
                Sound(Cue.ArrowShield, t.Pos);
            }
            return true;
        }
        if (ranged && t.Mods.Veil > 0 && rng.NextSingle() < t.Mods.Veil) return true; // lost in mist or smoke, turned by a ward
        var side = t.Squad?.Formation == Formation.Square && !t.Routing ? Side.Front : SideOf(a, t); // a square has no flank
        bool facing = side == Side.Front;
        if (ranged && t.Squad?.Formation == Formation.Loose && rng.NextSingle() < 0.3f) return true; // open ranks: the arrow finds a gap
        // An arrow by contact: a shield it met takes it, anything else it met is hit.
        if (ranged && region is { } struck)
        {
            if (struck == HitRegion.Shield && ball)
            {
                DamageShield(t, dmg, a, ranged: true, lance: false); // holed, and the man behind it hit
                region = HitRegion.Arm;
            }
            else if (struck == HitRegion.Shield)
            {
                if (!DamageShield(t, dmg, a, ranged: true, lance: false))
                {
                    if (t.StuckArrows < 4) t.StuckArrows++;
                    Sound(Cue.ArrowShield, t.Pos);
                    return true;
                }
                region = HitRegion.Arm;
            }
            goto Struck;
        }
        // A weapon swung along its path is stopped only by what is in the way (CC5): no roll for the man behind it.
        if (!ranged && a.SwingsPaths && region is { } met)
        {
            if (met is not (HitRegion.Shield or HitRegion.Weapon)) goto Struck;
            if (lance && t.Action != UnitAction.Block) { region = HitRegion.Torso; goto Struck; } // only a raised guard turns a couched lance
            if (a.IsPlayer && !lance && riposteSwing && (t.Type.Tier <= 3 || Perk("Champion"))) { region = HitRegion.Torso; goto Struck; } // a riposte beats the guard
            if (!(t.IsPlayer && facing && t.Action == UnitAction.Block)) // your own raised guard keeps its parry, below
            {
                if (Caught(a, t, ref dmg, lance, met)) return true;
                region = RollRegion(a.Swing, false); // broke through: what is behind the guard takes it, by the swing
                goto Struck;
            }
        }
        if (t.IsPlayer)
        {
            if (facing && t.Action == UnitAction.Block)
            {
                // Matching the incoming direction just as the blow comes is a parry: free, and it throws the attacker off balance.
                if (!ranged && !lance && !SelfGuard && BlockDir == Dirs.Mirror(a.Swing) && Time - t.BlockStart < ParryTime)
                {
                    Stagger(a, 0.9f);
                    t.Stamina = MathF.Max(0, t.Stamina - 2);
                    RiposteUntil = Time + RiposteTime * (Perk("Champion") ? 1.5f : 1); // the opening: a swing started now is quick and hard to stop (P2)
                    Parries++;
                    AwardBattleSkill("Arms", 0.10f);
                    PlayerHit = ("PARRY! RIPOSTE", Time);
                    Sound(Cue.ParrySteel, t.Pos, priority: true);
                    Flash("parry", (a.Pos + t.Pos) * 0.5f, 1.2f, t.Team, "parry");
                    return true;
                }
                if (!t.HasShield && !ranged && BlockDir != Dirs.Mirror(a.Swing))
                {
                    dmg *= 0.55f; // a two-handed guard only half-stops a blow from the wrong side
                    goto Struck;
                }
                if (t.HasShield && DamageShield(t, dmg, a, ranged, lance))
                {
                    if (!ranged) { dmg *= 0.35f; goto Struck; } // shattering blow bleeds partially through
                    return true;
                }
                float pCrush = !ranged && IsCrushWeapon(a) ? 1.6f : 1f; // CR3/CR4: axes & maces crush guard posture
                float pLance = lance ? 1.6f : 1f; // CR4: couched lance shatters shields
                t.Stamina -= (ranged ? 4 : dmg * 0.78f * pCrush * pLance) * (t.HasShield ? 1f : 1.35f) * (Perk("IronGrip") ? 0.7f : 1f);
                if (t.Stamina <= 0) { t.Stamina = 0; Stagger(t, 0.9f, guardBreak: true); Sound(Cue.ShieldSplinter, t.Pos, priority: true); PlayerHit = ("GUARD BROKEN!", Time); Log("Guard broken!"); }
                else
                {
                    Blocks++;
                    Sound(ranged ? Cue.ArrowShield : ShieldCue(t), t.Pos, priority: true);
                    if (!ranged && !lance) Stagger(a, 0.35f);
                }
                return true;
            }
        }
        // A shield also turns arrows coming at its bearer's side, half as often.
        else if (!ball && (facing || ranged && side == Side.Flank && t.HasShield) && (t.Action is UnitAction.None or UnitAction.Block || t.Action == UnitAction.Recover && !ranged))
        {
            if (ranged)
            {
                // Ranged arrows/bolts: shields and formations still cover the front cone.
                float rChance = t.HasShield ? MathF.Max(0.5f, t.Type.BlockChance) * (facing ? 1f : 0.5f) : t.Type.BlockChance * 0.28f; // a board stops arrows whatever his skill
                if (Webbed(t)) rChance *= 0.4f;
                if (t.Squad?.Formation == Formation.ShieldWall && t.HasShield && InOrder(t)) rChance = MathF.Min(0.9f, rChance * 1.8f);
                rChance *= StyleGuard(a, t, true, plunge);
                rChance = MathF.Min(0.95f, rChance * (1 + t.Mods.Block + (t.Vel.LengthSquared() < 1 ? t.Mods.BlockStill : 0)));
                if (rng.NextSingle() < rChance)
                {
                    t.Action = UnitAction.Block;
                    t.ActionTimer = 0.3f;
                    if (t.HasShield)
                    {
                        if (!DamageShield(t, dmg, a, ranged: true, lance: false))
                        {
                            if (t.StuckArrows < 4) t.StuckArrows++;
                            Sound(Cue.ArrowShield, t.Pos, priority: a.IsPlayer);
                        }
                    }
                    else Sound(Cue.ArrowShield, t.Pos, priority: a.IsPlayer);
                    return true;
                }
            }
            else if (!t.Type.Look.Beast && !t.Type.Huge && !Webbed(t) && (t.Action == UnitAction.Block || t.Type.BlockChance > 0))
            {
                // CR3: Unified explicit GuardDir + universal stamina & guard-break (replaces pure RNG melee blocking).
                bool riposteBypass = a.IsPlayer && !lance && riposteSwing && (t.Type.Tier <= 3 || Perk("Champion"));
                if (!riposteBypass)
                {
                    bool matched = t.GuardDir == Dirs.Mirror(a.Swing);
                    float skill = GuardSkill(t);
                    bool auraCut = (a.IsPlayer && AuraBlade) || FoeBlade(a, false);
                    float crushMult = (IsCrushWeapon(a) ? 1.6f : 1f) * (lance ? 1.6f : 1f) * (auraCut ? 1.5f : 1f) * (a.Type.Huge ? 2.0f : 1f);
                    bool wallLock = t.Squad?.Formation == Formation.ShieldWall && t.HasShield && InOrder(t);

                    // Timed Parry: matching GuardDir freshly raised triggers a free parry + riposte opening!
                    if (matched && !lance && !auraCut && TryParry(a, t, skill)) return true;

                    // Active Block always engages stamina/guard-break; idle (UnitAction.None) defenders only catch blows on
                    // a skill/shield reflex roll (so low-tier shields & unguarded flanks don't turtle-stalemate).
                    float styleBypass = StyleGuard(a, t, false, false);
                    // A man between blows has his guard up; one recovering from his own swing brings it back in time half as often.
                    // Friends at his shoulders cover him (RankGuard, docs/archive/MELEE.md D3.7).
                    bool passiveCatch = t.Action is UnitAction.None or UnitAction.Recover && t.Stamina > 12f && !lance && !a.Type.Huge
                        && rng.NextSingle() < MathF.Min(PassiveCap, t.Type.BlockChance * styleBypass * (wallLock ? 1.45f : 1f) * (matched ? 1.25f : 0.95f) * (1f + t.Mods.Block)
                            * RankGuard(t) * (t.Action == UnitAction.Recover ? RecoverGuard : 1));

                    // Shielded defender: active guard covers front cone at stamina & shield durability cost; idle defenders rely on reflex roll.
                    if (t.HasShield && (t.Action == UnitAction.Block || passiveCatch))
                    {
                        if (ShieldTakes(a, t, ref dmg, lance, matched, crushMult, wallLock)) return true;
                        goto Struck;
                    }

                    // Unshielded / broken-shield / 2H defender: MUST match GuardDir to block cleanly; wrong-side guard takes heavy bleed-through.
                    if (!t.HasShield)
                    {
                        if (matched && !auraCut && (t.Action == UnitAction.Block || (passiveCatch && t.Stamina > 15f)))
                        {
                            if (WeaponTakes(a, t, ref dmg, crushMult)) return true;
                            goto Struck;
                        }
                        if (t.Action == UnitAction.Block && !matched)
                        {
                            dmg *= 0.7f; // wrong-side unshielded guard: heavy bleed-through
                            goto Struck;
                        }
                    }
                }
            }
        }

        Struck:
        // Chambering: striking into the enemy's blow from the mirrored side as it lands turns it aside.
        if (t.IsPlayer && !ranged && !lance && t.Action is UnitAction.Windup or UnitAction.Active && t.Swing == Dirs.Mirror(a.Swing))
        {
            Stagger(a, 1.0f);
            RiposteUntil = Time + RiposteTime;
            Parries++;
            AwardBattleSkill("Arms", 0.10f);
            PlayerHit = ("CHAMBER!", Time);
            Sound(Cue.ParrySteel, t.Pos, priority: true);
            Flash("clash", (a.Pos + t.Pos) * 0.5f, 1.3f, t.Team, "chamber");
            return true;
        }
        bool swept = impact != null; // by contact the weight of the blow has already spoken for speed and the sweet spot
        float speed = ranged || lance || swept ? 0 : SpeedBonus(a, t);
        float rush = !ranged && !lance && a.Type.Has("onrush") ? Onrush(a, t) : 1;
        float high = ranged ? 0 : HighGround(Terrain.Height(a.Pos) - Terrain.Height(t.Pos), a.Slope, a.Vel.Length());
        float tired = Fatigue(a);
        float officer = tired * (a.Squad?.Company is Company oc ? (oc.Has("Hothead") ? 1.1f : 1) * (oc.Has("Veteran") ? 1.05f : 1) : 1);
        if (ranged && t.Squad?.Formation == Formation.Square) officer *= 1.25f;                    // a packed square is an easy mark
        if (!ranged && a.Squad is { Formation: Formation.Wedge, Order: Order.Charge }) officer *= 1.15f; // a wedge drives in
        if (!ranged && a.Squad is { Broken: true, Swarm: false } && Ranked(a.Squad) && !Overwhelms(a.Squad)) officer *= BrokenBlow; // a crowd has no room to swing (round a beast it needs none)
        float fury = a.Mods.Fury > 0 && a.Squad is { StartCount: > 0 } fs ? a.Mods.Fury * (1 - fs.Alive / (float)fs.StartCount) : 0; // battle fury: the fewer, the fiercer
        float headsman = !ranged && (t.IsLeader || t.Hero || t.Sergeant) ? a.Mods.Headsman : 0;                                    // headsmen seek the officers
        // Division command (PF3): companies led by an active division officer fight more cohesively (more under a Companion or banner sergeant).
        if (a.Squad?.Division is { Leader.Active: true } div) officer *= div.Distinguished || div.Leader.Hero ? 1.08f : 1.05f;
        // Captain's Road identity (PF2): distinct personal fighting edge in battles and duels.
        if (a.IsPlayer)
        {
            officer *= Options.CaptainRoad switch
            {
                "sword" when !ranged && a.Type.Look.Shield is not ("" or "none") => 1.10f,
                "lance" when !ranged && (lance || a.Mounted) => 1.15f,
                "bow" when ranged => 1.15f,
                "great" when !ranged && a.Type.Look.Shield is "" or "none" => 1.12f,
                "pole" when !ranged => t.Mounted ? 1.20f : 1.08f,
                _ => 1f,
            };
        }
        float saddle = !ranged && !lance && a.Mounted && !a.IsPlayer && !t.Mounted ? SaddleBlow : 1; // struck down from horseback
        float tacFlank = a.Team == 0 && side != Side.Front ? 1f + Options.Tactics * 0.002f + (Perk("MasterOfWar") ? 0.12f : 0f) : 1f;
        float mult = saddle * rush * officer * tacFlank * (a.Avenging ? 1.1f : 1) * (t.Avenging ? 1.1f : 1) * (1 + a.VeteranBonus + (a.Armed ? 0.15f : 0)) * (1 + a.Mods.Damage + fury + headsman) * (1 + speed) * (1 + high) * (side == Side.Rear ? 1.5f : side == Side.Flank ? 1.2f : 1) * Dirty(a, t, side) * (t.Mounted ? a.Type.VsMounted * (a.Squad?.Company?.VsMounted ?? 1) : 1)
            * (t.Type.Wild ? a.Type.VsMonster : 1)  // monster hunters
            * (ranged && t.Type.Has("bones") ? 0.3f : 1) // arrows pass between a skeleton's ribs
            * (a.IsPlayer && AuraBlade && !ranged || FoeBlade(a, ranged) ? BladeBite(a) : !ranged ? KnightBite(a) : 1) // the aura blade (K1; a champion's, K6; a knight's)
            * ClashMult(a, t) // a clash of champions (MA7)
            * (a.Type.Wild ? BeastBlow(a) : 1); // a wounded bear's rage (BattleMonsters.cs)
        mult *= (t.Type.Wild ? 1 + a.Mods.Slayer : 1) * (Hates("undead", t.Type) ? 1 + a.Mods.VsDead : 1); // the orders' own quarry
        if (ranged && a.Mods.Mark > 0 && t.Squad != null) t.Squad.MarkedUntil = Time + MarkSeconds;
        if (!ranged && a.Mods.Howl > 0) Howl(a, t);
        if (t.Squad != null) t.Squad.HitsTaken++;
        if (side != Side.Front && a.Squad != null && !ranged) a.Squad.FlankHits++;
        if (side != Side.Front && t.Squad != null) { t.Squad.Pressure += side == Side.Rear ? 1 : 0.5f; Flanked(t.Squad, side == Side.Rear); }
        if (!ranged && t.Squad is { } hitSquad && a.Squad is { } byHim)
        {
            NoteSide(hitSquad, byHim, side == Side.Front);
            if (side == Side.Front && Set(hitSquad)) mult *= 0.7f; // it has stood and set itself (BattlePlans.cs)
        }
        // CR4: Weapon class damage & spacing mechanics (polearm tip sweet-spot, crush armor pen, polearm sweep pushback).
        float poleMult = 1f;
        bool poleSweet = false;
        if (!ranged && !lance && !swept && IsPoleWeapon(a))
        {
            float dist = Vector2.Distance(a.Pos, t.Pos);
            float r = ReachOf(a);
            if (a.Swing == AttackDir.Thrust && dist >= r * 0.62f) { poleMult = 1.22f; poleSweet = true; }
            else if (dist < r * 0.42f) poleMult = 0.75f; // crowded face-to-face: haft hits weaker
            else if (a.Swing != AttackDir.Thrust && !t.Mounted && !t.Type.Huge)
            {
                var push = t.Pos - a.Pos;
                if (push.LengthSquared() > 1e-4f) NudgePos(t, Vector2.Normalize(push) * Math.Clamp(FightDist(a) - dist, 0, 0.7f)); // reset spacing, never out of his own reach
            }
        }
        else if (!ranged && !lance && !swept && IsTwoHandSword(a))
        {
            float dist = Vector2.Distance(a.Pos, t.Pos);
            float r = ReachOf(a);
            if (dist >= r * 0.68f) poleMult = 1.12f; // tip sweet-spot
            else if (dist < r * 0.36f) poleMult = 0.78f; // cramped hilt glance
        }
        float crushPierce = !ranged && IsCrushWeapon(a) ? 0.15f : 0f;
        bool foeBlade = FoeBlade(a, ranged);
        float pierce = MathF.Min(0.9f, a.Type.Pierce + crushPierce + (a.IsPlayer && AuraBlade && !ranged || foeBlade ? BladePierce : !ranged ? KnightPierce(a) : 0));
        float real = Damage(a, t, dmg * mult * poleMult, side == Side.Rear ? 4 : side == Side.Flank ? 1.5f : 0, pierce, ranged, BlowOf(a, ranged, lance), region ?? RollRegion(a.Swing, ranged), impact); // maces, axes, bolts and the aura blade bite through armour
        if (a.IsPlayer && !ranged && AuraBlade) BladeMarks(t); // breaks a working, leaves craft marks (MA5)
        if (a.IsPlayer && !ranged) BladeLanded(t);
        if (foeBlade) FoeAura = MathF.Max(0, FoeAura - BladeHitCost);
        if (!ranged && a.Type.Has("knockback")) Knock(a, t);
        if (!ranged && a.Type.Has("trample")) Knock(a, t, 1.8f, 1.3f, 2f); // WI5: charging boars bowl shield lines over
        if (!ranged && a.Type.Wild && a.Type.Has("poison")) Envenom(a, t, dmg * mult); // a bite or sting keeps working
        StyleLanded(a, t, dmg, ranged, lance);
        if (a.Mods.Scorch > 0 && !ranged && t.Active) Scorch(t, a, a.Mods.Scorch, HollowScorch); // the Pyre's blades
        if (a.HollowRank > 0 && !ranged) HollowLanded(a, t, real); // the Black Flame (BattleHollow.cs)
        if (a.IsPlayer) CountDeed(t, ranged, lance);
        Sound(HitCue(a, t, dmg * mult, ranged, lance), t.Pos, priority: a.IsPlayer || t.IsPlayer);
        if (a.IsPlayer)
        {
            var text = $"{real:0} DMG";
            if (lance) text = "COUCHED LANCE " + text;
            if (speed >= 0.1f) text += $"  +{speed * 100:0}% SPEED";
            if (side != Side.Front) text += side == Side.Rear ? "  REAR" : "  FLANK";
            if (t.StruckAt is { } at) text += "  " + at.ToString().ToUpperInvariant();
            if (high >= 0.05f) text += "  HIGH GROUND";
            if (poleSweet) text += "  SWEET SPOT";
            if (t.Dead) text += (t.DiedSever & Sever.Head) != 0 ? "  BEHEADED!" : (t.DiedSever & (Sever.RightArm | Sever.LeftArm)) != 0 ? "  SEVERED!" : "  KILL!";
            PlayerHit = (text, Time);
            if (Blows.Count > 0 && Blows[^1].Target == t && !Blows[^1].OnPlayer) // the number over him says why it bit
                Blows[^1] = Blows[^1] with { Tag = lance ? "LANCE" : poleSweet ? "SWEET SPOT" : side == Side.Rear ? "REAR" : side == Side.Flank ? "FLANK" : speed >= 0.1f ? "SPEED" : high >= 0.05f ? "HIGH GROUND" : Blows[^1].Tag };
        }
        return false;
    }

    /// Of a weapon's blow on a man in kit, the share his coat stops by kind (Armour.cs: plate turns an edge, not a mace),
    /// then a part of his flat armour; armour-piercing weapons (`Pierce`) halve the first and cut the second as before.
    public const float FlatArmour = 0.5f, BlowFloor = 0.15f;
    internal static float CoatSoak(CoatKind coat, BlowKind blow, float dmg, float armour, float pierce)
    {
        float stop = Armour.Stop(coat, blow) * (1 - pierce * 0.5f);
        return MathF.Max(dmg * BlowFloor, dmg * (1 - stop) - armour * FlatArmour * (1 - pierce));
    }

    /// What a man's blow does: his missile's kind for a shot, a point for a couched lance or any thrust of a blade or spear,
    /// a knife's cut or thrust for a shooter's sidearm, else his weapon's kind. Null for creatures (flat armour as before).
    internal static BlowKind? BlowOf(Unit a, bool ranged, bool lance)
    {
        if (a.Type.Wild) return null;
        if (ranged) return a.Type.Hits;
        if (lance) return BlowKind.Pierce;
        if (a.Type.SidearmDamage > 0) return a.Swing == AttackDir.Thrust ? BlowKind.Pierce : BlowKind.Cut;
        return a.Type.Hits == BlowKind.Cut && a.Swing == AttackDir.Thrust && !IsCrushWeapon(a) ? BlowKind.Pierce : a.Type.Hits;
    }

    /// The most often an idle man's guard catches a blow, and how much of it he has while recovering from his own swing.
    public const float PassiveCap = 0.88f, RecoverGuard = 0.5f;

    /// Keeps a blow by or on the player for the numbers drawn over the man hit (drawing only).
    void NoteBlow(Unit t, float real, bool onPlayer)
    {
        Blows.RemoveAll(b => b.At < Time - 2.5f);
        string tag = t.Grazed ? "GLANCED" : t.StruckAt is null ? "" : !t.Bled ? "STOPPED BY " + t.Met.ToString().ToUpperInvariant() : t.StruckAt == HitRegion.Head ? "HEAD" : "";
        Blows.Add(new Blow(t, real, t.Dead, onPlayer, Time, tag));
    }

    const float MarkSeconds = 8, MarkPierce = 5;
    readonly HashSet<(Squad, Squad)> howled = new();

    /// The first blow a howling company lands on a company shakes every man in it (the Winter Wolves).
    void Howl(Unit a, Unit t)
    {
        if (a.Squad is not { } by || t.Squad is not { } s || !howled.Add((by, s))) return;
        foreach (var u in s.Units)
            if (u.Active) u.Morale -= a.Mods.Howl * MathF.Max(0, 1 + u.Mods.Shock);
        Sound(Cue.Shout, s.Center);
    }

    /// Morale lost per point of damage from a shaft: more than a blow's (0.16), for nothing can be done about it.
    const float ArrowShock = 0.22f;

    /// Armour, then hp, morale shock and interrupts. Returns the damage dealt.
    float Damage(Unit a, Unit t, float dmg, float extraShock, float pierce = 0, bool ranged = false, BlowKind? blow = null, HitRegion? region = null, BlowImpact? impact = null)
    {
        if (!t.Type.Regional) region = null;
        var cover = region is { } part ? t.Type.CoverOf(part) : new Cover(t.Type.Coat, t.Type.Armor);
        if (region is { } where) dmg *= Armour.Wound(where);
        float armour = cover.Armor + t.Mods.Armour + (t.Armed ? 4 : 0) + (ranged ? t.Mods.ArrowArmour : 0); // iron skin, armed veteran, a pavise (BattleEffects.cs)
        if (ranged && t.Squad is { } marked && Time < marked.MarkedUntil) armour -= MarkPierce;
        float real = blow is { } kind && (cover.Coat != CoatKind.None || region != null)
            ? CoatSoak(cover.Coat, kind, dmg, armour, pierce)
            : MathF.Max(dmg * 0.25f, dmg - armour * (1 - pierce)); // bolts punch through part of the armour
        (t.Met, t.StruckAt) = (cover.Coat, region);
        real *= WildCombatMult(a, t, ranged); // WI5-WI6: spectral, silver_weak, damp, seize, burrow, trample
        if (a.IsPlayer || t.IsPlayer) real = AuraSoak(a, t, real, ranged); // aura armour (K1)
        if (FoeTier > 0 && (a == EnemyCaptain || t == EnemyCaptain)) real = FoeSoak(a, t, real, ranged); // a champion's (K6)
        real = KnightSoak(t, real, ranged);
        if (ranged && t.Type.Has("thickhide")) real *= HideSoak; // Skar (BattleSkar.cs)
        t.Bled = blow is not { } met || Armour.Bleeds(cover.Coat, met, real / MathF.Max(0.01f, dmg));
        t.Hp -= real;
        t.HitFlash = 0.15f;
        t.HitFrom = a.Pos;
        t.HurtAt = Time;
        t.Morale -= (real * (ranged ? ArrowShock : 0.16f) + extraShock * 0.7f) * (1 + a.Mods.ShockDealt) * Grit; // a fearsome man's blows shake more
        // Hits interrupt swings, but not a rhythm he has read: past your second chained blow he swings through it (P2).
        // A rider's swing is not broken by a footman's blow: he strikes down from the saddle, and three men round his horse
        // otherwise kept every swing from landing.
        // CR4: 2H greatsword overhead has brief poise/hyper-armor in late windup & active so light blows don't interrupt it.
        bool poise = IsTwoHandSword(t) && t.Swing == AttackDir.Overhead && (t.Action == UnitAction.Active || (t.Action == UnitAction.Windup && t.ActionTimer < t.WindupDuration * 0.45f));
        if (!poise && (t.Action == UnitAction.Windup || t.Charging) && !(t.Mounted && !a.Mounted && t.Action == UnitAction.Windup))
        {
            float sc = impact is { } i ? Jolts(i, t.Type, real) ? 1 : 0 : HitStaggerChance(a, t, real, ranged);
            if (sc >= 1 || sc > 0f && rng.NextSingle() < sc) Stagger(t, HitStagger);
        }
        if (impact is { } struck && !t.Mounted && t.Hp > 0 && ShoveOf(struck, t.Type) is > 0 and var shove)
        {
            var away = t.Pos - a.Pos;
            if (away.LengthSquared() > 1e-4f) NudgePos(t, Vector2.Normalize(away) * shove);
        }
        t.Grazed = impact is { Glance: true };
        if (t.Hp <= 0) Kill(t, a);
        if (a.IsPlayer || t.IsPlayer) NoteBlow(t, real, !a.IsPlayer);
        return real;
    }

    internal void HitHorse(Unit r, float dmg, Unit by)
    {
        r.HorseHp -= dmg;
        r.HitFlash = 0.15f;
        if (by.IsPlayer) PlayerHit = ($"HORSE HIT {dmg:0}", Time);
        if (r.HorseHp > 0) return;
        // The horse goes down and throws its rider.
        Sound(r.Horse!.Barding == "wolf" ? Cue.WolfSnarl : Cue.Neigh, r.Pos);
        DeadHorses.Add(new DeadHorse(r.Pos, r.Heading, r.Team, r.Coat, r.Horse!.Barding, Time));
        r.Horse = null;
        r.ThrownAt = Time;
        r.Speed = 0;
        r.Vel = Vector2.Zero;
        r.Couched = false;
        r.Morale -= 10;
        if (r.IsPlayer) Log("Your horse is slain! Find a loose one to mount.");
        Stagger(r, 1.2f);
        Damage(by, r, 12, 0);
    }

    /// Probability that a landed blow interrupts a defender's Windup or Charging action.
    /// Light chip hits never stagger; heavier hits scale with HP share, attenuated by boss size, tier, ranged, and late windup.
    /// How long a man whose blow was cut off is staggered (Hold off, BattleStyles.cs, knows a fresh one by it).
    const float HitStagger = 0.25f;

    internal static float HitStaggerChance(Unit a, Unit t, float real, bool ranged)
    {
        if (t.Type.Huge) return 0f;
        float share = real / MathF.Max(1f, t.Type.MaxHp);
        float minShare = ranged ? 0.16f : 0.10f;
        if (share < minShare && !a.Type.Huge) return 0f;
        float chance = Math.Clamp((share - minShare) / 0.30f + 0.15f, 0.15f, 0.85f);
        if (ranged) chance *= 0.55f;
        if (a.Type.Huge) chance = MathF.Max(chance, 0.85f);
        else if (!ranged && IsCrushWeapon(a)) chance *= 1.2f;
        if (t.Type.Has("boss") || t.Type.Size >= 1.2f) chance *= 0.35f;
        if (t.Action == UnitAction.Windup && t.ActionTimer < t.WindupDuration * 0.4f) chance *= 0.5f;
        chance *= 1f - Math.Clamp((t.Type.Tier - 1) * 0.06f, 0f, 0.30f);
        return Math.Clamp(chance, 0f, 0.85f);
    }

    static void Stagger(Unit u, float time, bool guardBreak = false)
    {
        if (u.Type.Huge) return; // a troll's swing is not stopped by a man's blow or shield
        u.Action = UnitAction.Stagger;
        u.ActionTimer = time;
        u.GuardBroken = guardBreak;
        u.Charging = false;
        u.Charge = 0;
        u.Couched = false;
    }

    /// A goblin boss is down: every craven of his side loses heart at once and stops rallying; his foes take courage.
    void BossFalls(Unit boss)
    {
        BossDown[boss.Team] = true;
        foreach (var u in Units)
            if (u.Active && u.Team == boss.Team && u.Type.Bound) u.Morale -= 30;
            else if (u.Active && u.Team != boss.Team) u.Morale = MathF.Min(100, u.Morale + 8);
        Log(boss.Type.Look.Beast ? $"The {boss.Type.Name.ToLowerInvariant()} is down! The pack scatters." : $"The {boss.Type.Name.ToLowerInvariant()} is slain! {(boss.Team == 0 ? "Your" : "The")} goblins scatter.");
    }

    /// Deterministic severing / helm-knockoff on lethal melee blows (uses Rng.Mix so battle rng is untouched).
    internal static Sever SeverOf(Unit t, Unit killer, float time)
    {
        if (t.IsPlayer || t.Type.Look.Beast || t.Type.Wild || t.Type.Huge || t.Type.Look.Body == "bones") return Sever.None;
        if (killer == t || killer.Type.Look.Beast || killer.Type.Wild || Vector2.DistanceSquared(killer.Pos, t.Pos) > 16f) return Sever.None;
        var w = Weapons.Of(killer.Type.Look.Weapon);
        bool blunt = w.Has("blunt");
        bool edged = !blunt && killer.Swing != AttackDir.Thrust
            && (killer.Type.Hits == BlowKind.Cut || w.Has("severs"));
        float r = (Rng.Mix(t.Index, killer.Index, (int)(time * 60f) + 17) & 0xFFFF) / 65536f;
        if (edged)
        {
            bool heavy = killer.Swing == AttackDir.Overhead || HeavyCleaver(killer) || killer.Power >= 1.15f;
            float headChance = killer.IsPlayer ? (heavy ? 0.55f : 0.30f) : (heavy ? 0.18f : 0.11f);
            if (r < headChance) return Sever.Head;
            if (killer.Swing is AttackDir.Left or AttackDir.Right)
            {
                float armChance = headChance + (killer.IsPlayer ? (heavy ? 0.28f : 0.22f) : 0.08f);
                if (r < armChance) return killer.Swing == AttackDir.Left ? Sever.RightArm : Sever.LeftArm;
            }
        }
        if ((killer.IsPlayer || t.DiedFall == Fall.Flung) && (blunt || killer.Swing == AttackDir.Overhead || killer.Power >= 1.15f || t.DiedFall == Fall.Flung) && r < 0.45f)
            return Sever.HelmLost;
        return Sever.None;
    }

    internal void Kill(Unit t, Unit killer)
    {
        if (t.IsPlayer && Perk("FieldSurgeon") && !secondWind)
        {
            // Field Surgeon (P3): once a battle you get back up.
            secondWind = true;
            t.Hp = t.Type.MaxHp * 0.5f;
            Stagger(t, 1.5f);
            Log("You go down... and get back up!");
            PlayerHit = ("BACK ON YOUR FEET", Time);
            return;
        }
        if (t.Yields) { t.Hp = 1; t.Fled = true; return; }
        if (LastBreath(t)) return;
        if (LastStand(t, killer)) return; // P6
        Reaped(killer);
        bool wasMounted = t.Mounted;
        t.Dead = true;
        FellFromRanks(t);
        BloodSpilt(t, killer); // before his squad forgets him
        t.DiedAt = Time;
        t.DiedFrom = killer.Pos;
        t.DiedFall = t.Mounted ? Fall.Saddle : killer.Type.Huge || killer.Type.Size > 1.5f ? Fall.Flung
            : Vector2.DistanceSquared(killer.Pos, t.Pos) > 16 ? Fall.Plain
            : killer.Swing == AttackDir.Thrust ? Fall.Thrust : killer.Swing is AttackDir.Left or AttackDir.Right ? Fall.Cut : Fall.Plain;
        t.DiedSever = SeverOf(t, killer, Time);
        t.Hp = 0;
        t.Action = UnitAction.None;
        t.Vel = t.Wish = Vector2.Zero;
        Sound(DeathCue(t), t.Pos);
        if (t.Mounted)
        {
            if (!t.Horse!.Beast) // a warg whose rider falls runs off into the wild; nobody else can ride it
                LooseHorses.Add(new LooseHorse { Mount = t.Horse!, Hp = t.HorseHp, Pos = t.Pos, Heading = t.Heading, Team = t.Team, Coat = t.Coat });
            if (killer.Squad != null && killer.Team != t.Team && t.Horse.Barding != "wolf") killer.Squad.HorseKills++;
            t.Horse = null;
            NudgePos(t, -new Vector2(-t.HeadingDir.Y, t.HeadingDir.X) * 1.0f); // the rider falls off to the side
        }
        if (killer.IsPlayer && t != killer)
        {
            PlayerKills++;
            // Kill momentum: brief stamina surge and snappier recovery into your next swing.
            killer.Stamina = MathF.Min(100, killer.Stamina + 12f);
            if (killer.Action == UnitAction.Recover) killer.ActionTimer *= 0.65f;
            CaptainKilled(t); // the enemy sees it (BattleNotice.cs)
        }
        if (t.IsPlayer) CaptainBroughtDown(killer);
        if (killer.IsPlayer && t == EnemyCaptain) ChampionFelled(); // a breakthrough in the field (MA7)
        if (killer.Squad != null && killer.Team != t.Team) killer.Squad.KillsByTier[Math.Clamp(t.Type.Tier, 0, 7)]++;
        if (killer.Squad != null && killer.Team != t.Team) killer.Squad.Kills++;
        if (killer.Team != t.Team) { killer.Kills++; if (t.IsLeader || t.Hero) killer.FelledLeader = true; }
        // Your named men are heard (L8): a veteran down, a veteran's fifth man.
        if (t.SoldierId != 0 && t.Team == 0) { Log($"{NameOf(t)} is down!"); Downed.Add(t); }
        if (killer.SoldierId != 0 && killer.Team == 0 && killer.Kills == 5) Log($"{NameOf(killer)} has felled five!");
        NamedKill(t, killer, wasMounted); // their words (C6)
        foreach (var u in t.IsLeader ? Units.ToArray() : Near(t.Pos, 10, nearKill).ToArray()) // a leader's fall is felt across the field
        {
            if (!u.Active) continue;
            float d = Vector2.Distance(u.Pos, t.Pos);
            if (u.Team == t.Team) { if (t.IsLeader) u.Morale -= 16; else if (d < 8 && u.Mods.Fury <= 0) u.Morale -= 3 * Grit; } // battle fury: a friend's fall only angers
            else if (d < 10) u.Morale += killer.IsPlayer ? 6 : 2; // heroics inspire more
        }
        if (t.Type.Has("boss") && !BossDown[t.Team]) BossFalls(t);
        if (t.Type.Has("raise") && !Units.Any(u => u.Active && u.Team == t.Team && u.Type.Has("raise"))) MasterFalls(t);
        if (t.HollowRank >= 3) HollowFalls(t); // a Hollow Knight's fire bursts out of him
        if (killer.Active && killer.Type.Has("feed")) killer.Hp = MathF.Min(killer.Type.MaxHp, killer.Hp + killer.Type.MaxHp * 0.3f); // a ghoul feeds
        if (t.IsPlayer) Log("You have fallen! Your troops waver.");
        else if (t.IsLeader) Log(t.Type.Wild ? $"The {t.Type.Name.ToLowerInvariant()} is slain!" : "The enemy captain is slain!");
    }

    /// Seconds to pull a bow to the cheek; a heavier bow takes longer. Everything else looses as soon as it is ready.
    internal static float DrawTime(Unit u) => Look.GripOf(u.Type.Look.Weapon) != Grip.Bow ? 0
        : (Weapons.Of(u.Type.Look.Weapon).Tags.Contains("longbow") ? 1.5f : 1.2f) * u.Type.Reload * StyleReload(u);
    /// Extra seconds between a bow or crossbow's shots, to nock or span.
    const float NockTime = 0.9f;

    /// A man ready to shoot: he pulls the string while he keeps his mark, and looses at full draw. True once loosed.
    bool DrawAndShoot(Unit u, Unit t)
    {
        float need = DrawTime(u);
        u.AimYaw = MathF.Atan2(t.Pos.Y - u.Pos.Y, t.Pos.X - u.Pos.X);
        if (need > 0)
        {
            if (Time - u.PullHeld > 0.2f) u.PullSince = Time; // he had let it down
            u.PullHeld = Time;
            u.Pull = MathF.Min(1, (Time - u.PullSince) / need);
            if (u.Pull < 1) return false;
            u.Pull = 0;
        u.SidearmUntil = 0; // he looses: the bow is back in his hand
            u.PullHeld = -1;
        }
        float loft = Loft(u, t); // he moved, or his mark did, while the string came back
        if (loft == 0) { u.ShotAt = null; return false; }
        Shoot(u, t, loft);
        return true;
    }

    void Shoot(Unit u, Unit t, float loft)
    {
        if (u.Squad != null) u.Squad.LoosedAt = Time;
        if (!warnedHorseBows && u.Mounted && u.Team == 1 && t.Squad is { Cavalry: false }) { warnedHorseBows = true; Log("Horse bows! Foot will never catch them: form a shield wall, or send your horse."); }
        u.Cooldown = (u.Type.Windup + u.Type.Recover + 0.8f + (Look.GripOf(u.Type.Look.Weapon) is Grip.Bow or Grip.Crossbow ? NockTime : 0) + rng.NextSingle() * 0.8f) * u.Type.Reload * StyleReload(u) * (1 + u.Mods.Reload); // a crossbow takes long to span
        if (t.Squad is { } under && Vector2.DistanceSquared(u.Pos, t.Pos) > 36)
        {
            if (Time > under.FireUntil) under.FireSince = Time;
            under.FireUntil = Time + 5;
            under.FireFrom = u.Pos;
        }
        float spread = (u.Squad?.Company?.Has("Sharpshooter") == true ? 0.65f : 1) * MathF.Max(0.2f, 1 + u.Mods.Spread); // steady aim
        Loose(u, t.Pos, t, u.Type.Damage, spread, loft);
    }

    /// Manual 3D aimed shot (player): launches directly along camera yaw and elevation angle with real ballistic drop.
    void LooseAimed(Unit u, float yaw, float elev, float speed, float damage, float angSpread)
    {
        u.Ammo--;
        var kind = Look.GripOf(u.Type.Look.Weapon);
        Sound(LooseCue(u.Type.Look.Weapon, kind), u.Pos, priority: u.IsPlayer);
        u.Action = UnitAction.Recover;
        u.ActionTimer = 0.25f;
        float sy = yaw + Gauss() * angSpread;
        float se = elev + Gauss() * angSpread * 0.85f;
        float ce = MathF.Cos(se);
        var vel = new Vector3(MathF.Cos(sy) * ce * speed, MathF.Sin(se) * speed, MathF.Sin(sy) * ce * speed);
        float from = Terrain.Height(u.Pos) + (u.Mounted ? 2.25f : 1.55f) + u.Deck;
        Arrows.Add(new Projectile
        {
            Pos = new(u.Pos.X, from, u.Pos.Y),
            Vel = vel,
            Shooter = u,
            Damage = damage,
            Kind = kind is Grip.Thrown or Grip.Sling or Grip.Crossbow ? kind : Grip.Bow,
        });
    }

    /// An arrow from u at a point (leading the target t if there is one), scattered by distance, tier skill and `spread`.
    void Loose(Unit u, Vector2 at, Unit? t, float damage, float spread, float loft = 1)
    {
        u.Ammo--;
        bool powder = Weapons.Of(u.Type.Look.Weapon).Has("powder");
        if (!powder && u.Squad != null && Time - u.Squad.LooseAt > 2.5f) Sound(Cue.Volley, Vector2.Lerp(u.Pos, at, 0.5f)); // a volley whistles overhead
        if (u.Squad != null) u.Squad.LooseAt = Time;
        var kind = Look.GripOf(u.Type.Look.Weapon);
        Sound(LooseCue(u.Type.Look.Weapon, kind), u.Pos, priority: u.IsPlayer);
        u.Action = UnitAction.Recover; // shows the release pose
        u.ActionTimer = 0.25f;
        float spd = ProjectileSpeed(kind, u.Type.Look.Weapon) / loft; // over the ground, a lofted shaft is slower
        float tierSpread = u.Type.Tier switch { <= 1 => 1.65f, 2 => 1.35f, 3 => 1.10f, 4 => 0.90f, _ => 0.72f };
        float d = Vector2.Distance(u.Pos, at);
        var aim = at + (t?.Vel ?? Vector2.Zero) * (d / spd); // lead the target
        if (t != null) aim += new Vector2(Gauss(), Gauss()) * t.Vel.Length() * (d / spd) * LeadError * tierSpread; // fast marks are harder to lead
        // From the saddle: fair at a walk, wild at a gallop. A horseman who stays out of reach does so at the price of his aim.
        float mountedPen = u.Mounted && !(u.IsPlayer && Perk("HorseArcher")) && u.Mods.Gallop <= 0 ? 1.3f + 1.4f * Math.Clamp(MathF.Abs(u.Speed) / MathF.Max(1, u.Horse!.Gallop), 0, 1) : 1f;
        aim += new Vector2(Gauss(), Gauss()) * d * 0.052f * tierSpread * spread * mountedPen * Weather.Spread;
        float time = MathF.Max(0.1f, Vector2.Distance(u.Pos, aim) / spd * (1f + Gauss() * 0.035f * tierSpread));
        var h = (aim - u.Pos) / time;
        float from = Terrain.Height(u.Pos) + (u.Mounted ? 2.2f : 1.5f) + u.Deck, land = Terrain.Height(aim) + (t?.Mounted == true ? 1.5f : 1.0f) + (t?.Altitude ?? 0); // up at a flyer
        Arrows.Add(new Projectile
        {
            Pos = new(u.Pos.X, from, u.Pos.Y),
            Powder = powder,
            Vel = new(h.X, 0.5f * Gravity * time + (land - from) / time, h.Y),
            Shooter = u,
            Damage = damage,
            Kind = kind is Grip.Thrown or Grip.Sling or Grip.Crossbow ? kind : Grip.Bow,
        });
        if (powder) Flash("gunshot", u.Pos, from - Terrain.Height(u.Pos), u.Team, "", h.LengthSquared() > 0 ? Vector2.Normalize(h) : u.Dir); // radius: the muzzle's height
    }

    float Gauss() => MathF.Sqrt(-2 * MathF.Log(1 - rng.NextSingle())) * MathF.Cos(MathF.Tau * rng.NextSingle());

    /// Past this share of a bow's range an arrow comes down from above (a longbow's plunging shot, BattleStyles.cs).
    const float Plunging = 0.6f;

    void UpdateArrows(float dt)
    {
        for (int i = Arrows.Count - 1; i >= 0; i--)
        {
            var p = Arrows[i];
            if (p.Stuck >= 0)
            {
                if ((p.Stuck += dt) > 10) Arrows.RemoveAt(i);
                continue;
            }
            p.Vel.Y -= Gravity * dt;
            if (gusts.Count > 0) Blown(p, dt);
            var was = p.Pos;
            var from = new Vector2(p.Pos.X, p.Pos.Z);
            p.Pos += p.Vel * dt;
            var flat = new Vector2(p.Pos.X, p.Pos.Z);
            float ground = Terrain.Height(flat);
            if (p.Pos.Y <= ground) { p.Pos.Y = ground; p.Stuck = 0; Burst(p); continue; }
            if (flyers && FlyerHit(flat, p.Pos.Y - ground, p.Shooter.Team) is Unit flier) { Hit(p.Shooter, flier, p.Damage, true); Arrows.RemoveAt(i); continue; } // a wyvern taken in the air
            if (MathF.Min(was.Y, p.Pos.Y) > ground + (anyCrew ? 4.6f : 2.9f)) continue;
            if (Covered(from, flat, p.Pos.Y - ground)) { p.Pos.Y = MathF.Max(ground, p.Pos.Y - 0.5f); p.Stuck = 0; continue; } // into a tree or a hedge
            var segMid = (from + flat) * 0.5f;
            float segSearch = Vector2.Distance(from, flat) * 0.5f + 1.2f;
            foreach (var t in Near(segMid, segSearch, nearArrow))
            {
                if (t.Team == p.Shooter.Team || !t.Active) continue;
                if (t.Crew != null && CrewHit(p, t, from, flat, was.Y)) { Burst(p); Arrows.RemoveAt(i); break; }
                if (!Touches(t, was, p.Pos, ArrowSlack, out var part, out _)) continue;
                if (CutsArrow(t, p.Vel)) { p.Pos.Y = ground; p.Stuck = 0; break; } // a Transcendent's blade cuts it from the air (MA7)
                ArrowMeets(p, t, part, flat);
                Burst(p);
                Snare(p, t);
                Arrows.RemoveAt(i);
                break;
            }
        }
    }

    /// How near a part of him a shaft must pass to catch him, and what it does beside its bow's damage: a man's shapes are
    /// thinner than the old ring round him, and set so a few volleys into an advancing company are felt (a shaft is about a third of a footman's life).
    const float ArrowSlack = 0.09f, ArrowForce = 1.7f;

    /// An arrow in the part of him it touched.
    void ArrowMeets(Projectile p, Unit t, HitRegion part, Vector2 at)
    {
        float dmg = p.Damage * (Creature(t.Type) ? 1 : ArrowForce);
        if (part == HitRegion.Horse)
        {
            HitHorse(t, dmg * p.Shooter.Type.VsMounted * (p.Shooter.Squad?.Company?.VsMounted ?? 1f) * HorseShaft(t, p.Shooter), p.Shooter);
            return;
        }
        bool plunge = Vector2.DistanceSquared(p.Shooter.Pos, at) > Plunging * Plunging * p.Shooter.Type.Range * p.Shooter.Type.Range;
        if (part == HitRegion.Head && p.Shooter.IsPlayer) PlayerHit = ("HEADSHOT!", Time);
        // The head's own wound weight (Armour.Wound) does most of what a headshot did.
        Hit(p.Shooter, t, part == HitRegion.Head ? dmg * 1.2f : dmg, true, plunge: plunge, directRider: t.Mounted, region: part);
    }

    /// Does a low arrow flying from `a` to `b` this tick strike cover? Woods, crops and houses catch it in proportion to
    /// how much of them it flies through low (Data/ground.json `cover`); a hedge stops a flat shot outright, mostly.
    /// An arrow dropping steeply onto men in the open is low for only the last stride, so cover in front does not save them.
    bool Covered(Vector2 a, Vector2 b, float above)
    {
        float cover = Terrain.CoverAt(b);
        if (cover > 0 && rng.NextSingle() < cover * Vector2.Distance(a, b) * 0.12f) return true;
        return above < 1.8f && Terrain.Features.Count > 0 && Terrain.CrossesFeatureNear(a, b, mounted: false) && rng.NextSingle() < 0.7f; // stakes are no cover
    }

    /// Braced spears catch a horse that rides onto their points (their reach beats a couched lance).
    void Braces()
    {
        var units = Units;
        if (!anyMounted0 && !anyMounted1)
        {
            for (int ui = 0; ui < units.Count; ui++) units[ui].Braced = false;
            return;
        }
        // Precompute enemy mounted threat presence (O(squads) + player) for visual braced posture (P4.3).
        for (int ui = 0; ui < units.Count; ui++)
        {
            var b = units[ui];
            b.Braced = false;
            if (!b.Active) continue;
            if (b.Team == 0 ? !anyMounted1 : !anyMounted0) continue;
            if (!Braced(b)) continue;
            if (Look.GripOf(b.Type.Look.Weapon) is Grip.Pole or Grip.Lance)
            {
                // Visually brace when an enemy mounted unit/squad is within 32 m (or holding ShieldWall/Square).
                bool threat = b.Squad is { Formation: Formation.ShieldWall or Formation.Square };
                if (!threat && b.Team == 1 && Player.Active && Player.Mounted && Vector2.DistanceSquared(Player.Pos, b.Pos) < 32f * 32f)
                    threat = true;
                if (!threat)
                {
                    foreach (var sq in Squads)
                    {
                        if (sq.Team == b.Team || sq.Alive == 0 || !sq.Cavalry) continue;
                        if (Vector2.DistanceSquared(sq.Center, b.Pos) < (sq.Radius + 30f) * (sq.Radius + 30f)) { threat = true; break; }
                    }
                }
                b.Braced = threat;
                if (threat && b.Squad != null && Time > 2f && Time - lastBraceBarkAt >= 6.5f)
                {
                    int bracedInSq = 0;
                    foreach (var q in b.Squad.Units) if (q.Active && q.Braced && ++bracedInSq >= 2) break;
                    if (bracedInSq >= 2) SpeakBrace(b.Squad);
                }
            }
            if (b.BraceCd > 0) continue;
            float reach = ReachOf(b) + BraceExtra * (1 + b.Mods.Brace); // set spears reach further
            float sr = reach + 0.5f;
            var bp = b.Pos;
            int x0 = CellOf(bp.X - sr), x1 = CellOf(bp.X + sr), z0 = CellOf(bp.Y - sr), z1 = CellOf(bp.Y + sr);
            bool hit = false;
            for (int z = z0; z <= z1 && !hit; z++)
            {
                int row = z * GridN;
                for (int x = x0; x <= x1 && !hit; x++)
                {
                    var cell = cells[row + x];
                    int cnt = cell.Count;
                    for (int i = 0; i < cnt; i++)
                    {
                        var u = cell[i];
                        if (!u.Active || !u.Mounted || u.Team == b.Team) continue;
                        if (u.IsPlayer && b.Type.Tier < 4 && Perk("KnightOfTheCharge")) continue; // their points do not stop your charge
                        if (RideDepth(u) > 0 && u.Speed >= SwoopPace && b.Type.VsMounted <= 1.05f) continue; // only spears stop a ride-through (BattleEyries.cs)
                        var to = u.Pos - bp;
                        float d = to.Length();
                        if (d > reach + 1.2f || d < 0.01f || Vector2.Dot(to / d, b.Dir) < 0.5f) continue;
                        {
                            // The set point, rising from the hip, has to reach the horse or the man on it.
                            var point = b.Pos + to / d * reach;
                            if (!Touches(u, new(b.Pos.X, Terrain.Height(b.Pos) + 1.0f, b.Pos.Y), new(point.X, Terrain.Height(point) + 1.35f, point.Y), 0.08f, out _, out _)) continue;
                        }
                        float closing = Vector2.Dot(u.Vel - b.Vel, -to / d);
                        if (closing < 5) continue;
                        b.BraceCd = 1.5f;
                        b.Action = UnitAction.Recover; // shows the thrust
                        b.Swing = AttackDir.Thrust;
                        b.ActionTimer = b.Type.Recover;
                        HitHorse(u, closing * (b.Type.Class == UnitClass.Skirmisher ? 8 : 4.5f) * (1 + b.Mods.Brace), b);
                        Sound(Cue.LanceImpact, u.Pos, priority: u.IsPlayer);
                        if (b.Squad != null) SpeakBrace(b.Squad, impact: true);
                        if (u.Mounted) { u.Speed *= 0.25f; Stagger(u, 0.6f); }
                        hit = true;
                        break;
                    }
                }
            }
        }
    }

    /// A couched lance is wedged and guided: it takes a man its point passes this close to.
    const float LanceSlack = 0.42f;

    /// Couched lances: the point is a segment ahead of the horse; damage comes from the closing speed alone.
    void Lances()
    {
        if (!anyMounted0 && !anyMounted1) return;
        var units = Units;
        for (int ui = 0; ui < units.Count; ui++)
        {
            var u = units[ui];
            if (!u.Active || !u.Couched || !u.Mounted) continue;
            float aimOff = u.IsPlayer ? Math.Clamp(MathHelper.WrapAngle(u.Facing - u.Heading), -MountCouchReach, MountCouchReach) : 0f;
            float lanceYaw = u.Heading + aimOff;
            var hd = new Vector2(MathF.Cos(lanceYaw), MathF.Sin(lanceYaw));
            Vector2 a = u.Pos + hd * LanceFrom, b = u.Pos + hd * LanceTip;
            var mid = (a + b) * 0.5f;
            int x0 = CellOf(mid.X - 2.5f), x1 = CellOf(mid.X + 2.5f), z0 = CellOf(mid.Y - 2.5f), z1 = CellOf(mid.Y + 2.5f);
            bool hit = false;
            for (int z = z0; z <= z1 && !hit; z++)
            {
                int row = z * GridN;
                for (int x = x0; x <= x1 && !hit; x++)
                {
                    var cell = cells[row + x];
                    int cnt = cell.Count;
                    for (int i = 0; i < cnt; i++)
                    {
                        var t = cell[i];
                        if (!t.Active || t.Team == u.Team) continue;
                        // The lance from his hand down to its point, against the shapes: a crouched man is passed over.
                        float g = Terrain.Height(u.Pos);
                        if (!Touches(t, new(a.X, g + 1.9f, a.Y), new(b.X, g + 1.25f, b.Y), t.Mounted ? LanceSlack * 0.7f : LanceSlack, out var part, out _)) continue;
                        float closing = Vector2.Dot(u.Vel - t.Vel, hd);
                        if (closing < 3.5f) continue;
                        u.Swing = AttackDir.Thrust;
                        Hit(u, t, (12 + closing * 4.4f * Terrain.GroundDefAt(t.Pos).Charge) * (u.IsPlayer ? (1 + 0.2f * RidingEdge) * (Perk("Lancer") ? 1.25f : 1) : 1) * (1 + u.Mods.Charge) * Gore(u) * (t.Mounted ? 1 : 1.25f), false, lance: true, region: part);
                        if (!t.Mounted && t.Active) t.Vel += hd * Math.Clamp(closing * 0.45f, 2f, 6f);
                        if (u.IsPlayer) PlayerHit = ("COUCHED LANCE!", Time);
                        u.Couched = false;
                        u.Cooldown = 1.35f;
                        u.Contact = true;
                        hit = true;
                        break;
                    }
                }
            }
        }
    }

    static float DistToSegment(Vector2 p, Vector2 a, Vector2 b) => DistToSegmentK(p, a, b, out _);

    static float DistToSegmentK(Vector2 p, Vector2 a, Vector2 b, out float k)
    {
        var ab = b - a;
        float len2 = ab.LengthSquared();
        k = len2 < 1e-8f ? 0f : Math.Clamp(Vector2.Dot(p - a, ab) / len2, 0f, 1f);
        return Vector2.Distance(p, a + ab * k);
    }

    static Cue ShieldCue(Unit t) =>
        !t.Type.HasShield ? Cue.ParrySteel
        : t.Type.Look.Shield is "buckler" or "targe" ? Cue.BlockMetal
        : Cue.BlockWood;

    /// The sound of a blow landing, by what it met: a coat that held rings or thuds, flesh cuts. Call after `Damage`.
    static Cue HitCue(Unit a, Unit t, float rawDmg, bool ranged, bool lance)
    {
        if (t.Type.Has("bones")) return Cue.BoneHit;
        var w = Weapons.Of(a.Type.Look.Weapon);
        if (!t.Bled)
            return t.Met switch
            {
                CoatKind.Padded => Cue.PadHit,
                CoatKind.Mail => Cue.MailHit,
                _ => ranged ? Cue.ArrowPlate : w.Has("thuds") ? Cue.BluntPlate : Cue.Clash,
            };
        if (ranged) return Cue.ArrowFlesh;
        if (lance) return rawDmg >= 42 ? Cue.LanceShatter : Cue.LanceImpact;
        if (w.Has("thuds")) return Cue.BluntFlesh;
        var grip = w.Grip;
        if (grip is Grip.Pole or Grip.Lance && a.Swing == AttackDir.Thrust) return Cue.PierceHit;
        return grip == Grip.Two || w.Has("heavyslash") ? Cue.SlashHeavy : Cue.SlashLight;
    }

    static Cue DeathCue(Unit t)
    {
        if (t.Type.Has("bones")) return Cue.BoneCollapse;
        return t.Type.Look.Face switch
        {
            "goblin" => Cue.GoblinShriek,
            "troll" => Cue.TrollRoar,
            "wolf" => Cue.WolfHowl,
            "bear" => Cue.BearRoar,
            "spider" => Cue.SpiderChitter,
            "wyvern" => Cue.WyvernScreech,
            _ => Cue.Death,
        };
    }

    static Cue LooseCue(string weapon, Grip kind) => kind switch
    {
        Grip.Crossbow => Weapons.Of(weapon).Has("powder") ? Cue.Gonne : Cue.CrossbowSnap,
        Grip.Sling => Cue.SlingCrack,
        Grip.Thrown => Cue.JavelinCast,
        _ => Weapons.Of(weapon).Has("longbow") ? Cue.LongbowLoose : Cue.Bow,
    };
}
