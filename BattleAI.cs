using Microsoft.Xna.Framework;

namespace Ironfield;

/// Battle: unit AI (Think, ThinkCav for cavalry, steering helpers) and the AI general that gives squads orders.
public partial class Battle
{
    /// Where a man closes on his foe: straight at him, or for a pack beast in front of its foe, wide round to his flank
    /// first so it bites where he is not looking (the flank and rear bonus in Hit does the rest). It gives up circling
    /// after a few seconds (CavTimer, unused on foot, keeps count), so a man who keeps turning is still bitten.
    Vector2 PackApproach(Unit u, Unit enemy, float d, float dt, out bool circling)
    {
        circling = false;
        if (!u.Type.Has("pack") || enemy.Routing || d > 16) { u.CavTimer = 0; return enemy.Pos; }
        var dir = (u.Pos - enemy.Pos) / MathF.Max(0.01f, d);
        if (Vector2.Dot(dir, enemy.Dir) < 0.35f || u.CavTimer > 5) return enemy.Pos;
        circling = true;
        u.CavTimer += dt;
        var side = new Vector2(-enemy.Dir.Y, enemy.Dir.X);
        float s = Vector2.Dot(dir, side) >= 0 ? 1 : -1;
        return enemy.Pos + side * s * 4.5f - enemy.Dir * 2.5f; // wide, out of reach, round the end of a line
    }

    /// Height carries arrows further: up to a quarter more range, reached 6 m above the mark.
    internal static float HeightRange(float above) => 1 + Math.Clamp(above / 24, 0, 0.25f);

    void Think(Unit u, float dt)
    {
        if (u.Routing)
        {
            var away = u.Pos - centroid[1 - u.Team];
            if (away.LengthSquared() < 1e-3f) away = Vector2.UnitX;
            away.Normalize();
            away = RoutWay(u, away); // out by the ways in, not into the stones (BattleAssault.cs)
            u.Couched = false;
            if (u.Duel != null) Unlock(u);
            u.Wish = away * (u.Mounted ? u.Horse!.Gallop : u.Type.Speed * 1.15f);
            if (!u.Mounted) u.Face(away);
            u.EnemyDist = float.MaxValue;
            if (u.Pos.Length() > MapRadius) u.Fled = true;
            return;
        }
        if (u.Duel != null && u.Squad!.BreakOffUntil > Time) Unlock(u); // pulled out: the duel is over, even mid-blow
        if (u.Type.Flying) { ThinkFlyer(u, dt); return; } // a wyvern dives and climbs (BattleMonsters.cs)
        if (u.Action is UnitAction.Active or UnitAction.Recover or UnitAction.Stagger)
        {
            if (!u.Mounted && u.Squad is not { Chasing: true }) u.Wish = Vector2.Zero; // committed to a swing; a rider, or a man running one down, keeps going
            return;
        }
        if (u.Action == UnitAction.Windup)
        {
            if (!u.Mounted && u.Squad is not { Chasing: true }) u.Wish = Vector2.Zero;
            if (!u.Mounted && u.Target is { Active: true } wt && (u.Duel == wt || UseDuelAI(u, wt, Vector2.Distance(u.Pos, wt.Pos))))
                TryFeint(u, wt, dt);
            return;
        }

        var s = u.Squad!;
        var (enemy, d) = Nearest(u);
        var (elbowFoe, elbowD) = (enemy, d); // whoever is nearest, whatever the company was told to shoot
        if (s.Chasing && Pursuit(u, enemy, d)) return; // run them down (BattlePursuit.cs)
        if (s.Pursue && s.Order == Order.Charge && NearestRouter(u, d) is (Unit r, float rd)) (enemy, d) = (r, rd); // run down the broken
        else (enemy, d) = Notice(u, enemy, d); // the captain draws the eye (BattleNotice.cs)
        u.EnemyDist = d;
        u.NearBeast = enemy != null && (enemy.Type.Huge || enemy.Type.Flying || enemy.Type.Look.Beast);
        // Locked in a duel: the duelling brain alone until the lock breaks (BattleDuelLock.cs).
        if (u.Duel == null && MayLock(u, s, enemy, d)) Lock(u, enemy!);
        if (u.Duel != null && KeepLock(u, s, enemy, d) is { } held)
        {
            float hd = Vector2.Distance(u.Pos, held.Pos);
            u.EnemyDist = MathF.Min(d, hd);
            DuelThink(u, held, hd, dt);
            return;
        }
        if (!u.Mounted && GivesGround(u)) return; // rabble who just saw him kill give ground
        if (HuntThink(u, s, ref enemy, ref d)) return; // sent for you, guarding their captain (BattleHunt.cs)
        u.EnemyDist = d;
        if (u.Ammo > 0 && !u.Mounted && LoosesAtCaptain(u, s)) return; // a volley marked on you
        if (u.Mounted) { ThinkCav(u, s, enemy, d, dt); return; }
        if (UseDuelAI(u, enemy, d)) { DuelThink(u, enemy!, d, dt); return; } // CR5: smart dueling & 1vX AI
        if (enemy != null && d < 4.5f) UpdateGuardDir(u, enemy, dt); // CR3: explicit directional guard tracking
        u.Wish = Vector2.Zero;

        float toSlot = Vector2.Distance(u.Pos, u.Slot);
        if (s.BreakOffUntil > Time) // relieved (BattleRelief.cs): back through the fresh ranks, not a blow more
        {
            if (toSlot > 0.4f) { var back = Via(u, u.Slot) - u.Pos; u.Wish = back / MathF.Max(0.01f, back.Length()) * u.Type.Speed; u.Face(back); }
            return;
        }
        bool free = Unordered(u, s);
        bool charge = s.Order == Order.Charge || free;
        if (charge && s.Target != null && d > 3 && !free) (enemy, d) = Nearest(u, s.Target); // go for the ordered target

        // A shooter with a foe at his elbow puts the bow away and fights with his sidearm (SidearmDamage), whatever he was
        // told to shoot: a company's far target no longer keeps him loosing into a man who is hitting him.
        bool pressed = u.Ammo > 0 && elbowFoe != null && elbowD <= PressedRange;
        if (pressed) (enemy, d) = (elbowFoe, elbowD);
        // Archers shoot once settled in formation (or anywhere when charging).
        if (s.Target != null && !charge && u.Ammo > 0 && !pressed)
        {
            var (tu, td) = Nearest(u, s.Target);
            if (tu != null && td < RangeOf(u)) (enemy, d) = (tu, td);
        }
        if (u.Ammo > 0 && !pressed && s.FireAtWill && (charge || toSlot < 2.5f) && Mark(u, s) is { } mark) // BattleShooting.cs
        {
            u.Face(mark.Pos - u.Pos);
            if (u.Cooldown <= 0 && DrawAndShoot(u, mark)) u.ShotAt = null; // a new mark for the next shaft
            return;
        }

        float reach = enemy == null ? 0 : ReachOf(u) + (enemy.Mounted ? 0.9f : 0);
        // Brace for the charge: hold the slot and present the point instead of stepping out to meet it (a charging company
        // only stops for a horse actually coming at it, not a standing one).
        if (enemy is { Mounted: true } && CanBrace(u) && d < 16 && toSlot < 6 && (s.Order != Order.Charge || enemy.Speed > 3))
        {
            u.Face(enemy.Pos - u.Pos);
            if (d <= reach && u.Cooldown <= 0 && enemy.Speed < 4) StartSwing(u, enemy);
            return;
        }

        // Engine crews stay tucked tightly at their siege engine (only swinging if an enemy reaches them directly).
        if (s.Works is { Wrecked: false })
        {
            if (enemy != null && d <= reach + 0.6f)
            {
                u.Face(enemy.Pos - u.Pos);
                if (d <= reach && u.Cooldown <= 0) StartSwing(u, enemy);
            }
            else if (toSlot > 0.35f)
            {
                var to = Via(u, u.Slot) - u.Pos;
                u.Wish = to / MathF.Max(0.01f, to.Length()) * u.Type.Speed;
                u.Face(to);
            }
            else u.Face(s.Front);
            return;
        }
        // A company in the field fights from its ranks (BattleRanks.cs); leaders, heroes, pursuers, mobs, broken ranks, a
        // charge with no company left to hit (it goes for the captain) and one swarming a beast or a handful fight free.
        if (FightsInRanks(u, s)) { FightFromRanks(u, s, enemy, d, dt); return; }

        bool leashed = !charge && toSlot > 14;
        if (enemy != null && !leashed && (charge || d < 6))
        {
            var to = Via(u, PackApproach(u, enemy, d, dt, out bool circling)) - u.Pos;
            u.Face(to);
            if (d <= reach && !circling) { if (u.Cooldown <= 0) StartSwing(u, enemy); else KeepDistance(u, enemy, d, false); }
            else u.Wish = to / MathF.Max(0.01f, to.Length()) * u.Type.Speed;
            return;
        }

        if (toSlot > 0.4f)
        {
            var to = Via(u, u.Slot) - u.Pos;
            float pace = s.GroupPace > 0 ? MathF.Min(s.MarchSpeed, s.GroupPace) : s.MarchSpeed;
            u.Wish = to / MathF.Max(0.01f, to.Length()) * MathF.Min(u.Type.Speed, pace) * MathF.Min(1, toSlot);
            u.Face(to);
        }
        else u.Face(s.FaceAt(u.Slot));
    }

    /// How far a charging rider may be from his company's middle before he rejoins it (CS5: tight cohesive squadrons).
    const float HorseLeash = 28;
    /// A shooter with a foe this close (m) fights with his sidearm instead of loosing.
    const float PressedRange = 4;
    /// Horse archers out of arrows follow a pull-out only while it is fresh (the withdrawer's timer, of 7 s, above this):
    /// joining an old one put every man whose timer ran out straight back, and the company stood in withdrawal for good.
    const float JoinWithdraw = 5;
    /// A mounted company with no man this near its middle (m) is chased man by man, not ridden through.
    const float Together = 12;
    static bool AnyNear(Squad s, Vector2 at, float within)
    {
        foreach (var x in s.Units) if (x.Active && Vector2.DistanceSquared(x.Pos, at) < within * within) return true;
        return false;
    }
    static float RangeOf(Unit u) => u.Type.Range * (1 + u.Mods.Range);

    /// Cavalry AI. Wish is the desired velocity; Steer() turns it into heading and speed with momentum.
    void ThinkCav(Unit u, Squad s, Unit? enemy, float d, float dt)
    {
        var h = u.Horse!;
        var hd = u.HeadingDir;

        // Riders strike at whatever comes into reach as they pass (not with a couched lance), down either side of the horse:
        // only a foe behind its quarters is out of his arc.
        bool lance = IsLance(u);
        float cavReach = lance ? u.Type.Reach + 0.35f : MathF.Min(u.Type.Reach, MountedMeleeReach) + (enemy?.Mounted == true ? 1.0f : 0.7f);
        float minDot = lance ? 0.50f : -0.7f;
        if (enemy != null && !u.Couched && u.Cooldown <= 0
            && d <= cavReach + MathF.Abs(u.Speed) * 0.08f
            && Vector2.Dot((enemy.Pos - u.Pos) / MathF.Max(d, 0.01f), hd) > minDot)
            StartSwing(u, enemy);

        // Horse archers loose from the saddle at anything in range, whatever their order.
        if (u.Crew == null && u.Ammo > 0 && s.FireAtWill && u.Cooldown <= 0 && u.Action == UnitAction.None && Mark(u, s) is { } mark)
        {
            if (DrawAndShoot(u, mark)) { u.Cooldown *= 1.3f; u.ShotAt = null; } // slower from horseback
        }
        if (Feigning(u, s)) return; // false flight (BattleDoctrine.cs)
        if (u.Ammo > 0 && u.Type.Ammo > 0 && s.Order == Order.Charge && enemy != null) // with the blade out he charges home
        {
            // Skirmish: ride in to bow range, wheel away when they come close, circle the enemy's flank.
            var away = u.Pos - enemy.Pos;
            var side = new Vector2(-away.Y, away.X) / MathF.Max(0.01f, d);
            var dir = d < RangeOf(u) * 0.45f ? away / MathF.Max(0.01f, d) + side * 0.4f : d > RangeOf(u) * 0.8f ? -away / MathF.Max(0.01f, d) : side;
            if (u.Pos.Length() > MapRadius - 20) dir -= Vector2.Normalize(u.Pos);
            u.Wish = Vector2.Normalize(Via(u, u.Pos + dir * 10) - u.Pos + new Vector2(1e-4f, 0)) * (h.Trot + h.Gallop) / 2;
            u.Couched = false;
            return;
        }
        if (s.Order != Order.Charge)
        {
            u.Cav = CavState.Charge;
            u.Contact = u.Couched = false;
            float toSlot = Vector2.Distance(u.Pos, u.Slot);
            if (enemy != null && d < 15 && toSlot < 25 && !StaysIn(u, enemy))
            {
                // In reach: rein in, turn to him and hack, as a bogged charge does. Riding on into him only carried the horse
                // through and round with its back to the foe, so holding horse lost a standing fight to the poorest foot.
                if (d <= MountedMeleeReach + 0.7f)
                {
                    u.Wish = Vector2.Zero;
                    u.Facing = MathF.Atan2(enemy.Pos.Y - u.Pos.Y, enemy.Pos.X - u.Pos.X);
                    return;
                }
                // Counter-charge whatever comes close: horses standing still are easy meat for a charge.
                var aim = Via(u, enemy.Pos);
                var toE = aim - u.Pos;
                u.Wish = toE.LengthSquared() > 1e-4f ? Vector2.Normalize(toE) * (d > 5 ? h.Gallop : h.Trot) : Vector2.Zero;
                if (CanCouch(u) && u.Speed > 5.0f && d is > 3 and < 26 && u.Cooldown <= 0) u.Couched = true;
                else if (u.Couched && (!CanCouch(u) || u.Speed < 3.8f || d >= 28)) u.Couched = false;
                return;
            }
            Ride(u, Via(u, u.Slot), toSlot > 12 ? h.Gallop * 0.8f : h.Trot, u.Slot);
            return;
        }

        var (t, td) = s.Target != null ? Nearest(u, s.Target) : (enemy, d);
        if (t == null) { (t, td) = (enemy, d); }
        if (t == null) { Ride(u, u.Slot, h.Trot); return; }

        var targetCenter = t.Squad != null ? t.Squad.Center : t.Pos;
        // A company of horse stays a company: a rider carried far from the rest makes back for them before he hunts again
        // (not when his company is all his side has: then there is no line to come back to).
        if (u.Cav != CavState.Withdraw && s.Alive > 3 && td > 10 && Vector2.DistanceSquared(u.Pos, s.Center) > HorseLeash * HorseLeash
            && Squads.Any(o => o != s && o.Team == s.Team && o.Alive > 1))
        { u.Couched = false; Ride(u, Via(u, s.Center), h.Gallop, s.Center); return; }
        // CS5: Pull out together as a body once half the squadron is withdrawing (not stuck singly in melee).
        // Horse that has caught mounted bows stays on them: pulling out to form again is only a second ride under their arrows.
        bool onShooters = u.Ammo == 0 && t.Mounted && t.Type.Ammo > 0;
        bool clings = u.Type.Has("clings"); // the Eyries' blade riders stay in (BattleEyries.cs)
        bool spent = u.Ammo == 0 && (u.Type.Ammo > 0 || u.Type.Bowed != null); // his arrows gone, sidearm out or not
        if (onShooters && u.Cav != CavState.Charge && td < 30) { u.Cav = CavState.Charge; u.Contact = false; u.Bogged = 0; }
        if (!onShooters && !clings && u.Cav != CavState.Withdraw && s.Alive >= 3 && (td > 4.5f || u.Bogged > 0.35f)
            && s.Units.Count(x => x.Active && !x.Routing && x.Cav == CavState.Withdraw && (!spent || x.CavTimer > JoinWithdraw)) * 2 >= s.Alive)
        { u.Cav = CavState.Withdraw; u.CavTimer = 7f; u.Contact = false; u.Bogged = 0; u.Couched = false; }
        switch (u.Cav)
        {
            case CavState.Withdraw:
            {
                if (Rallies(s)) { RideToRally(u, s); return; } // veterans re-form as a body before they go again (faster, better spot)
                // CS5: Non-veteran horse still gather on their own side together instead of scattering singly.
                u.CavTimer -= dt;
                u.Couched = false;
                var ownSide = centroid[s.Team] - targetCenter;
                var away = ownSide.LengthSquared() > 9f ? Vector2.Normalize(ownSide)
                    : (u.Pos - targetCenter).LengthSquared() > 9f ? Vector2.Normalize(u.Pos - targetCenter) : hd;
                var regroup = targetCenter + away * (t.Squad != null ? t.Squad.Radius + 22f : 24f);
                if (regroup.Length() > MapRadius - 25) regroup = Vector2.Normalize(regroup) * (MapRadius - 25);
                var toReg = regroup - u.Pos;
                float distReg = toReg.Length();
                if (distReg > 5f)
                {
                    var dir = ClearHorseDir(u.Pos, toReg / distReg);
                    var outAt = Via(u, u.Pos + dir * MathF.Min(14f, distReg));
                    u.Wish = (outAt - u.Pos).LengthSquared() > 1e-4f ? Vector2.Normalize(outAt - u.Pos) * h.Gallop : dir * h.Gallop;
                }
                else
                {
                    u.Wish = Vector2.Zero;
                    u.Face(targetCenter - u.Pos);
                }
                float clearDist = enemy != null ? MathF.Min(d, td) : td;
                bool cohesive = Vector2.DistanceSquared(u.Pos, s.Center) < 16f * 16f;
                if ((clearDist >= 18f && cohesive) || u.CavTimer <= 0) { u.Cav = CavState.Charge; u.Contact = false; u.Bogged = 0; }
                return;
            }
            case CavState.Melee:
            {
                // Brief disengage fallback: never stay bogged in a standing fight on Charge.
                u.CavTimer -= dt;
                u.Couched = false;
                if (u.CavTimer <= 0 && !onShooters && !clings) { u.Cav = CavState.Withdraw; u.CavTimer = 7f; u.Contact = false; u.Bogged = 0; }
                else
                {
                    var aimM = Via(u, t.Pos) - u.Pos;
                    u.Wish = td > MountedMeleeReach && aimM.LengthSquared() > 1e-4f ? Vector2.Normalize(aimM) * h.Trot * 0.6f : Vector2.Zero;
                }
                return;
            }
            default:
            {
                // Charge: aim past the target, punch straight through once in contact, and pull out immediately if stalled.
                if (!u.Contact && ChargeLane(u, s, t) is Vector2 lane)
                {
                    // Round to its open side first: a charge lands on a flank, not on its points.
                    u.Couched = false;
                    Ride(u, Via(u, lane), h.Gallop, lane);
                    return;
                }
                Vector2 goal;
                bool vsHorse = t.Squad is { Cavalry: true } ts && AnyNear(ts, targetCenter, Together); // a scattered company has nobody at its middle
                if (u.Contact && td < 6f)
                {
                    // Commit to punching straight through along current heading instead of swerving at adjacent men.
                    var through = u.Pos + hd * 12;
                    if (through.Length() > MapRadius - 15) through = Vector2.Normalize(through) * (MapRadius - 15);
                    goal = Terrain.House(through, 1.0f) ? t.Pos : through;
                }
                else if (vsHorse)
                {
                    // CS5: Horse vs horse pass cleanly through along the charge vector, then gather on their own side and turn.
                    var toSq = targetCenter - s.Center;
                    var passDir = toSq.LengthSquared() > 1f ? Vector2.Normalize(toSq) : hd;
                    var past = targetCenter + passDir * 10f;
                    goal = Terrain.House(past, 1.0f) ? targetCenter : past;
                }
                else
                {
                    var to = (t.Pos - u.Pos) / MathF.Max(td, 0.01f);
                    var past = t.Pos + to * 6;
                    goal = Terrain.House(past, 1.0f) ? t.Pos : past;
                }
                // CS5: Gather into a cohesive front before galloping; leading riders ease to a trot if out ahead of their squadron.
                float chargeSpeed = h.Gallop;
                if (!u.Contact && td > 22f && s.Alive >= 4)
                {
                    var toT = targetCenter - s.Center;
                    if (toT.LengthSquared() > 1f)
                    {
                        float ahead = Vector2.Dot(u.Pos - s.Center, Vector2.Normalize(toT));
                        if (ahead > MathF.Max(6f, s.Radius * 0.7f)) chargeSpeed = h.Trot * 0.65f;
                    }
                }
                var aimAt = Via(u, goal);
                var rawDir = aimAt - u.Pos;
                if (rawDir.LengthSquared() > 1e-4f)
                {
                    var steered = !u.Contact ? ClearHorseDir(u.Pos, Vector2.Normalize(rawDir)) : Vector2.Normalize(rawDir);
                    u.Wish = steered * chargeSpeed;
                }
                else u.Wish = Vector2.Zero;
                if (CanCouch(u) && u.Speed > 5.0f && td < 26 && u.Cooldown <= 0) u.Couched = true;
                else if (u.Couched && (!CanCouch(u) || u.Speed < 3.8f || td > 30)) u.Couched = false;
                if (td < 4) u.Contact = true;
                float targetR = t.Squad != null ? t.Squad.Radius : 2f;
                bool cleared = u.Contact && (
                    (td > 4.5f && Vector2.Dot(t.Pos - u.Pos, hd) < 0) ||
                    (Vector2.Distance(u.Pos, targetCenter) > targetR + 4f && Vector2.Dot(targetCenter - u.Pos, hd) < 0));
                if (cleared)
                {
                    u.Cav = CavState.Withdraw; // broke through: ride out to recharge distance
                    u.CavTimer = 7f;
                    u.Contact = false;
                    u.Bogged = 0;
                    return;
                }
                u.Bogged = u.Speed < 2.5f && (td < 4.5f || d < 3.5f) ? u.Bogged + dt : 0;
                if (u.Bogged > 1.0f)
                {
                    u.Cav = clings ? CavState.Melee : CavState.Withdraw; // stalled in the press: pull out at once (a clinger fights on)
                    u.CavTimer = 7f;
                    u.Bogged = 0;
                    u.Contact = false;
                    u.Couched = false;
                }
                return;
            }
        }
    }

    /// Ride toward `to` (a waypoint on the way, or the end itself), easing down only as he nears `end` (default: `to`): a
    /// flow field's waypoint is a few metres ahead, and slowing for it held a horse at a walk the whole way.
    static void Ride(Unit u, Vector2 to, float speed, Vector2? end = null)
    {
        var d = to - u.Pos;
        float l = d.Length(), left = end is Vector2 e ? Vector2.Distance(u.Pos, e) : l;
        if (left < 1.2f || l < 0.01f) { u.Wish = Vector2.Zero; u.Face(u.Squad!.Front); return; }
        u.Wish = d / l * MathF.Min(speed, left * 0.9f + 0.5f); // slow down into the slot
    }

    static float Approach(float v, float target, float step) => v < target ? MathF.Min(target, v + step) : MathF.Max(target, v - step);
    float Mud => Weather.MudFactor;
    static float TurnRate(Unit u) => u.Horse!.TurnRate * (1.25f - 0.6f * MathF.Min(1, MathF.Abs(u.Speed) / u.Horse.Gallop));

    /// AI horses: turn toward Wish at a limited rate, slow down for sharp turns, accelerate and brake with inertia.
    void Steer(Unit u, float dt)
    {
        var h = u.Horse!;
        float ws = u.Action == UnitAction.Stagger ? 0 : u.Wish.Length(), rate = TurnRate(u);
        if (ws > 0.05f)
        {
            float diff = MathHelper.WrapAngle(MathF.Atan2(u.Wish.Y, u.Wish.X) - u.Heading);
            u.Heading += Math.Clamp(diff, -rate * dt, rate * dt);
            float turnMin = u.Speed > h.Trot && MathF.Abs(diff) > 1.1f ? h.Trot * 0.6f / ws : 0.2f;
            ws *= MathF.Max(turnMin, MathF.Cos(MathF.Min(MathF.Abs(diff), MathHelper.PiOver2)));
            // No slope here: Move slows him for the slope and the ground (GroundPace). Taking it here too charged a horse
            // twice for every rise, and a charge up a stony slope crawled at a walk under the arrows.
        }
        else if (MathF.Abs(u.Speed) < 1.5f)
            u.Heading += Math.Clamp(MathHelper.WrapAngle(u.Facing - u.Heading), -rate * 0.6f * dt, rate * 0.6f * dt); // turn on the spot
        if (Time < u.BoggedUntil) ws = MathF.Min(ws, u.Cav == CavState.Withdraw ? h.Trot * 0.85f : h.Trot * 0.4f); // caught in a company's press; withdrawing riders can still pull free
        u.Speed = Approach(u.Speed, ws * Mud, (ws > u.Speed ? h.Accel : h.Accel * 1.8f) * dt);
        if (u.Action == UnitAction.None && (ws > 0.05f || u.Speed > 1.5f)) u.Facing = u.Heading;
    }

    /// An AI commander for one side (always the enemy; your side too when Options.AutoPlayer): advance as a block,
    /// charge when close, archers stop at bow range, horse waits wide on the far flank and then hunts the softest companies.
    /// The companies a side's AI general leads: all of the enemy's; of yours, only allies' (or all, in headless runs).
    List<Squad> Led(int team, string role) => Role(team, role).Where(s => s.Division == null && (team == 1 || Options.AutoPlayer || s.AiControlled)).ToList();
    /// Your companies that take your orders at once: not an ally's, not in a division.
    public IEnumerable<Squad> Commanded => SquadsOf(0).Where(s => !s.AiControlled && s.Division == null && s.FoldedInto == null).OrderBy(s => s.RosterOrder);

    /// Fix each company's place for the number keys as the fight begins (once): a loss, a fold or a later split never moves
    /// another company's key. In deployment the places follow the roster, so a fold or a reorder closes the gap.
    public void SettleKeyPlaces()
    {
        var mine = Commanded.ToList();
        if (mine.Any(s => s.KeyPlace >= 0)) return;
        for (int i = 0; i < mine.Count; i++) mine[i].KeyPlace = i;
    }

    /// What a company is called on the cards, the roster, the rings and in every word you are told: the last word of its
    /// troop ("Archers") and, when you lead several that share it, a numeral by the order they were raised ("Archers II").
    /// It is fixed for the battle: a loss, a fold or a new roster order never changes it.
    public string CompanyLabel(Squad s)
    {
        string word = LastWord(s.Name);
        if (s.AiControlled || s.Division != null) return word;
        int same = 0, nth = 0;
        foreach (var q in Squads)
        {
            if (q.Team != s.Team || q.AiControlled || q.Division != null || !LastWord(q.Name).Equals(word, StringComparison.OrdinalIgnoreCase)) continue;
            same++;
            if (q == s) nth = same;
        }
        return same > 1 && nth > 0 ? $"{word} {CompanyNumeral(nth)}" : word;
    }

    static string LastWord(string name) => name.Contains(' ') ? name[(name.LastIndexOf(' ') + 1)..] : name;

    static string CompanyNumeral(int n)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var (v, r) in new[] { (10, "X"), (9, "IX"), (5, "V"), (4, "IV"), (1, "I") })
            while (n >= v) { sb.Append(r); n -= v; }
        return sb.ToString();
    }

    void General(int team)
    {
        if (Options.Duel) { foreach (var s in SquadsOf(team)) s.Order = Order.Charge; return; } // duel: every fighter engages
        if ((team == 1 || Options.AutoPlayer) && SoundRetreat(team)) return;
        if (Wall != null) { if (team == 1) SiegeDefend(); else SiegeAttack(); return; }
        int foe = 1 - team;
        if (team == 1 && hosts[team] == null) Log(HostLine(HostOf(team)));
        var ploy = team == 1 ? Ploy : EnemyPlan.None;
        if (ploy != EnemyPlan.None && !ployTold) { ployTold = true; Log(PlanLine); }
        var host = HostOf(team);
        bool rushes = HostRushes(team), waits = HostWaits(team);
        var inf = Led(team, "infantry").Where(s => s.Alive > 0).ToList();
        // Keep the smallest of three or more infantry companies back as a reserve, until the line needs it.
        if (!rushes && inf.Count >= 3 && reserveSquad[team] == null && !charged[team]) reserveSquad[team] = inf.OrderBy(s => GeneralLed(team) && Shielded(s)).ThenBy(s => s.Alive).First();
        var reserve = reserveSquad[team];
        if (reserve != null)
        {
            bool needed = reserve.Alive == 0 || reserve.BrokeRanks || (charged[team] && (Time - chargedAt[team] > 18 * NatureOf(team).ReserveWait || inf.Any(s => s != reserve && s.Alive < s.StartCount * 0.5f)));
            if (needed)
            {
                reserveSquad[team] = null;
                if (reserve.Alive > 0) { reserve.Order = Order.Charge; Log(team == 1 ? "The enemy commits his reserve!" : "Your reserve goes in!"); }
            }
            else inf.Remove(reserve);
        }
        // The line's centre: its infantry, else the captain's guard while he lives, else the whole side.
        var front = inf.Count > 0 ? inf.Aggregate(Vector2.Zero, (a, s) => a + s.Centroid()) / inf.Count : team == 1 && eGuard.Alive > 0 ? eGuard.Centroid() : centroid[team];
        var posted = Squads.Where(s => s.Team == team && s.Alive > 0 && s.Division is { Post: Post.Front }).ToList();
        bool frontIn = posted.Any(s => s.Division!.Stance == Stance.Charge);
        var spears = Led(team, "spears");
        // On better ground than the enemy, the line stays on it and lets him come (BattleGround.cs).
        var hold = rushes ? null : HoldsGround(team, front, foe);
        if (team == 1 && AnvilStands && !charged[team]) hold = anvilAt ??= AnvilSpot(front);
        // CS2: One shared LinePlan per side — advances at the pace of the slowest, turns only > 35° off foe, non-overlapping slots.
        var plan = EnsureLinePlan(team, hold, advance: hold == null && !waits && !charged[team] && !frontIn);
        if (ploy == EnemyPlan.Hammer && !charged[team]) Overlap(plan);
        var dir = plan.Fwd;
        var side = plan.Right;
        if (reserveSquad[team] is Squad { BrokeRanks: false } r && r.Alive > 0) { r.Order = Order.Hold; r.Front = dir; r.Anchor = PlanAnchor(plan, r); }
        // The line advances company by company: each goes in when it is close to the enemy company opposite it
        // (docs/archive/MELEE.md D4); 20 s after the first charge the rest follow.
        foreach (var s in inf) if (s.Order != Order.Charge) { s.Front = dir; s.Anchor = PlanAnchor(plan, s) - dir * (team == 1 ? RefusedBy(s, side, inf) : 0); }
        if (ploy == EnemyPlan.Anvil && AnvilStands) foreach (var s in inf) if (s.Order != Order.Charge && s.CannotForm(Formation.ShieldWall) == null) s.Formation = Formation.ShieldWall;
        foreach (var s in spears) if (s.Order != Order.Charge) { s.Front = dir; s.Anchor = PlanAnchor(plan, s); }
        bool late = charged[team] && (rushes || Time - chargedAt[team] > 20 * NatureOf(team).ReserveWait);
        int band = 0;
        foreach (var s in inf.Concat(spears))
        {
            band++;
            if (s.Order == Order.Charge || s.Alive == 0) continue;
            if (!late && !rushes && inf.Contains(s) && WaitsBehindShields(s, foe)) continue;
            bool lead = team == 1 && inf.Contains(s) && Spearhead(s, side, inf);
            if (team == 1 && !late && !lead && inf.Contains(s) && RefusedBy(s, side, inf) > 0) continue; // held back by the plan
            var opp = Opposite(s, foe, dir, side);
            float trigger = host switch { Host.Mob or Host.Pack => 60, Host.Warband => 42, Host.Wall when waits => 8, _ => spears.Contains(s) ? 10 : 16 }
                + (s.Company?.Has("Hothead") == true ? 6 : 0) + NatureOf(team).Closes;
            if (lead) trigger = MathF.Max(trigger, 40);
            else if (team == 1 && AnvilStands) trigger = 7; // he lets you come
            float gap = opp == null ? float.MaxValue : Vector2.Distance(s.Center, opp.Center) - s.Radius - opp.Radius;
            if (!late && !frontIn && gap >= trigger && GapTo(s, foe) >= trigger) continue;
            s.Order = Order.Charge;
            s.Target = gap < trigger * 1.5f ? opp : null; // its opposite number, or whatever came close
            // A pack goes round for the bows, and so does every other band of a mob; a war band goes in as wedges.
            if (host == Host.Pack || host == Host.Mob && band % 2 == 0) s.Target = Role(foe, "archers").Where(t => t.Alive > 0).MinBy(t => Vector2.DistanceSquared(t.Center, s.Center)) ?? s.Target;
            if (host == Host.Warband && s.CannotForm(Formation.Wedge) == null) s.Formation = Formation.Wedge;
            if (charged[team]) continue;
            charged[team] = true;
            chargedAt[team] = Time;
            Log(team == 1 ? "The enemy line charges!" : "Your line charges!");
            Sound(Cue.Shout, front);
        }
        if (!rushes) ShieldUp(team, inf.Concat(spears).ToList());
        foreach (var s in Led(team, "casters").Where(s => s.Alive > 0)) { s.Front = dir; s.Anchor = PlanAnchor(plan, s); s.Order = Order.Hold; } // a necromancer works from behind his dead
        // With no one left to hold a line, archers shoot what they carry and then go in: no trips back to the wagon.
        bool bowsAlone = !Units.Any(u => u.Team == team && u.Active && !u.Routing && u.Type.Ammo == 0);
        bool seesFoe = Squads.Any(o => o.Team != team && o.Alive > 0 && Visible(o, team));
        foreach (var s in Led(team, "archers"))
        {
            if (s.Order == Order.Charge || s.Alive == 0) continue;
            if (!bowsAlone && ArcherSupply(s, team)) continue; // out of arrows: to the wagon
            s.Front = dir;
            float gap = GapTo(s, foe), range = RangeOf(s.Units[0]);
            // Bows that have loosed nothing for 20 s while nothing is at blows (back rank out of reach, or the foe behind a crest) close on him.
            if (Time - s.LoosedAt > 20 && (bowsAlone || !SquadsOf(team).Any(o => o.Alive > 0 && o.InContact))) gap = MathF.Max(gap, range);
            // Not far ahead of the foot that cover them: bows that walked out alone shot each other to pieces between the lines.
            var cover = Squads.Where(o => OnLine(o, team)).ToList();
            bool ahead = !bowsAlone && cover.Count > 0 && Vector2.Dot(s.Center, dir) > cover.Max(o => Vector2.Dot(o.Center, dir)) + BowsAhead - depth.GetValueOrDefault(s);
            if (ahead && gap > range - 4) s.Anchor = DryAnchor(s.Center);
            else if (gap > range - 4 || !seesFoe) s.Anchor = DryAnchor(s.Centroid() + dir * 4); // close to bow range, or until they can see someone to shoot
            else if (!charged[team] && Role(foe, "horse").Any(h => h.Alive > 0) && CannotStake(s) == null) PlantStakes(s, record: false); // in range, horse about: stakes
            s.Target = SoftTarget(s, foe); // shoot the least armoured company in reach
            if (gap < 7 || (s.Units.Count(u => u.Active && u.Ammo > 0) * 4 <= s.Alive && (WagonStock[team] <= 0 || bowsAlone))) { s.Order = Order.Charge; s.Target = null; } // or three in four out of arrows
        }
        var horse = Led(team, "horse");
        if (!horseCharged[team])
        {
            var (sign, outward) = HorseFlank(team, plan.Mid, dir, side); // the other flank, or round the outside of a wood
            if (ploy == EnemyPlan.Hammer) sign = planWing; // all his weight on one side
            float edge = sign >= 0 ? plan.RightEnd + 7f + outward : plan.LeftEnd - 7f - outward;
            float hx = edge;
            foreach (var s in horse)
            {
                float w = SquadWidth(s);
                s.Front = dir;
                s.Anchor = sign >= 0
                    ? DryAnchor(plan.Mid + side * (hx + w * 0.5f) - dir * 2.5f)
                    : DryAnchor(plan.Mid + side * (hx - w * 0.5f) - dir * 2.5f);
                hx += (sign >= 0 ? 1 : -1) * (w + LineGap);
            }
            // Knights go at once. The steppe's bows go at once too, but its lancers wait for you to waver.
            if (host == Host.Riders) foreach (var s in horse) if (s.Units.Any(u => u.Ammo > 0)) { s.Order = Order.Charge; s.Target ??= SoftTarget(s, foe); }
            bool go = ploy switch
            {
                EnemyPlan.Hammer => charged[team] || inf.Any(s => GapTo(s, foe) < 30), // hammer and foot arrive together
                EnemyPlan.Anvil when AnvilStands => horse.Any(s => s.Alive > 0 && GapTo(s, foe) < 22), // he keeps his horse for whoever goes round
                _ => host switch
            {
                Host.Knights => Time > 4,
                Host.Riders => Time > 75 || SquadsOf(foe).Any(o => o.Alive > 0 && o.StartCount >= 8 && o.Alive < o.StartCount * 0.65f),
                _ => charged[team] || (Time > 35 * NatureOf(team).ReserveWait && hold == null && !waits),
            }};
            if (go || horse.Any(s => s.Alive > 0 && GapTo(s, foe) < 20 && !s.Units.Any(u => u.Ammo > 0)))
            {
                horseCharged[team] = true;
                foreach (var s in horse) s.Order = Order.Charge;
                if (horse.Count > 0) Log(team == 1 ? "Enemy horse on the flank!" : "Your horse sweeps the flank!");
            }
        }
        else foreach (var s in horse) s.Order = Order.Charge;
        if (horseCharged[team])
            foreach (var s in horse.Where(s => s.Target == null))
                s.Target = EnginePrey(s, foe) ?? (host == Host.Knights ? new[] { "infantry", "archers", "spears", "horse" } : new[] { "archers", "spears", "infantry", "horse" }).SelectMany(r => Role(foe, r)).Where(t => t.Alive > 0).OrderBy(t => Visible(t, team) ? 0 : 1).ThenBy(t => HorseGoing(s, t)).FirstOrDefault(); // ones it can see, on good going; soft targets first
        if (team == 1)
        {
            eGuard.Front = dir;
            if (inf.Count > 0) eGuard.Anchor = DryAnchor(front - dir * 4); // captain leads from just behind the line (with no line, front is his own guard: he stays put)
            if (charged[1] && Time - chargedAt[1] > (HostRushes(1) ? 2 : Nature.CaptainJoins) && EnemyCaptain.Active && eGuard.Order != Order.Charge) { eGuard.Order = Order.Charge; Log(EnemyCaptain.Type.Wild ? $"The {EnemyCaptain.Type.Name.ToLowerInvariant()} joins the fight!" : "The enemy captain joins the fight!"); }
            HuntGeneral(); // he hunts you (BattleHunt.cs)
        }
    }
    bool ployTold;
    Vector2? anvilAt;
    bool GeneralLed(int team) => team == 1 || Options.AutoPlayer;
    static bool Shielded(Squad s) => s.Units.Count > 0 && s.Units[0].Type.HasShield;

    /// Foot without shields stays behind the shield companies until they are at blows, unless the foe is on it first.
    bool WaitsBehindShields(Squad s, int foe) => GeneralLed(s.Team) && !Shielded(s) && GapTo(s, foe) >= 8
        && Squads.Where(o => OnLine(o, s.Team) && Shielded(o)).ToList() is { Count: > 0 } screen && !screen.Any(o => o.InContact);

    /// How far ahead of their own foot the general lets his bows walk.
    const float BowsAhead = 20;

    /// The enemy company opposite a line company: nearest along the line (sideways counts more than depth), foot first.
    Squad? Opposite(Squad s, int foe, Vector2 dir, Vector2 side)
    {
        Squad? best = null;
        float bs = float.MaxValue;
        foreach (var e in Squads)
        {
            if (e.Team != foe || e.Alive == 0) continue;
            var d = e.Center - s.Center;
            float score = MathF.Abs(Vector2.Dot(d, side)) + 0.3f * MathF.Abs(Vector2.Dot(d, dir)) + (e.Cavalry ? 30 : 0);
            if (score < bs) { bs = score; best = e; }
        }
        return best;
    }

    readonly Squad?[] reserveSquad = new Squad?[2];
    readonly float[] chargedAt = new float[2];
}
