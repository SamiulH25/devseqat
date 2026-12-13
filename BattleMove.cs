using Microsoft.Xna.Framework;

namespace Ironfield;

/// Battle: unit movement (steering, separation, ground, slope) and collisions.
public partial class Battle
{
    /// Stride cycles a second at `speed` (m/s), what `Unit.Anim` runs at. A man's stride is about 1.1 m; a horse's
    /// lengthens as it goes faster (about 2.2 m at a walk, 3 m at a trot, 4.8 m at a gallop), so its legs speed up far
    /// less than its pace does: a galloping horse takes about two strides a second, not four.
    public static float StrideRate(float speed, bool mounted) => mounted ? speed / (1.6f + 0.35f * speed) : speed * 0.9f;

    void Move(float dt)
    {
        var before = Wall != null ? Units.Select(u => u.Pos).ToArray() : Array.Empty<Vector2>();
        foreach (var u in Units)
        {
            if (!u.Active) continue;
            var wish = Time < u.ShoveUntil && u.Action != UnitAction.Stagger ? u.Shove * u.Type.Speed : u.Wish;
            // Only apply local obstacle avoidance when not already following a squad flow-field route, and never mutate u.Wish
            // (u.Wish persists across staggered ThinkNow ticks; mutating it here caused 60 Hz left/right oscillation in villages).
            if (!u.IsPlayer && !Airborne(u) && u.Squad?.Path == null && wish.LengthSquared() > 0.1f)
            {
                float wlen = wish.Length();
                float ar = u.Mounted ? 0.9f : BodyRadius(u);
                var detour = Terrain.AvoidObstacle(u.Pos, wish / wlen, ar, u.Mounted ? 6.5f : 3.5f, (u.Index & 1) == 0 ? 1 : -1);
                if (detour != Vector2.Zero) wish = detour * wlen;
            }
            if (!u.IsPlayer && !u.Mounted && !u.Routing) wish = Queue(u, wish); // BattleSpacing.cs
            if (u.Mounted)
            {
                if (!u.IsPlayer) { var saved = u.Wish; u.Wish = wish; Steer(u, dt); u.Wish = saved; }
                u.Vel = u.HeadingDir * u.Speed;
            }
            else
            {
                u.Vel = wish * (u.Squad is { } fs && !u.Routing && fs.Order != Order.Charge && !fs.Chasing && fs.Works == null ? fs.Pace : 1) * (u.Mounted ? 1 : Fatigue(u));
                // CR2: sidestep dodge burst and forward attack lunge impulse (real spatial evasion & momentum, collision-checked below).
                if (u.DodgeTimer > 0)
                {
                    u.DodgeTimer = MathF.Max(0, u.DodgeTimer - dt);
                    u.Vel = u.DodgeDir * 9.5f;
                }
                else if (u.LungeTimer > 0)
                {
                    u.LungeTimer = MathF.Max(0, u.LungeTimer - dt);
                    u.Vel += u.LungeVel * (u.LungeTimer / 0.14f);
                }
            }
            if (u.DodgeCd > 0) u.DodgeCd = MathF.Max(0, u.DodgeCd - dt);
            bool climbing = !u.Mounted && Wall != null && Wall.OnClimb(u.Pos);
            // A siege tower's bridge is broad and railed: men cross it far faster than they climb a ladder.
            bool bridge = climbing && Wall!.Ramps.Any(r => Fortress.SegDist(r.Foot, r.Top, u.Pos) < r.HalfWidth);
            u.Slope = climbing ? 0 : Slope(Terrain, u.Pos, u.Vel);
            float pace = u.Type.Flying ? 1 : climbing ? bridge ? 0.95f : 0.72f : (u.Type.Has("hillborn") ? MathF.Max(1, SlopeFactor(u.Slope, u.Mounted)) : SlopeFactor(u.Slope, u.Mounted)) * GroundSpeed(u); // steady climb up ladders/ramps without vertical slope stall
            if (pace < 1) pace += (1 - pace) * u.Mods.Footing;              // sure-footed men shrug off part of it
            u.GroundPace = pace * (1 + u.Mods.Speed) * (Webbed(u) ? WebSlow : u.Poison > 0 ? 0.85f : 1) * Lame(u); // a web holds him; poison slows
            if (u.Mounted) Stumble(u, dt);
            u.Vel *= u.GroundPace;
            u.Pos += u.Vel * dt;
            u.Anim += dt * StrideRate(u.Vel.Length(), u.Mounted); // stride-locked walk / gallop cycle
        }
        Separate(dt); // near pairs only, through the spatial grid (BattleGrid.cs)
        HoldHorseOff(); // formed foot does not give way to horse
        KeepRing(); // the men give two clashing champions room (MA7)
        // Trees and boulders are solid; a horse that rides into one pulls up hard.
        foreach (var u in Units)
        {
            if (!u.Active || Airborne(u)) continue; // over the trees
            float r = u.Mounted ? 0.9f : BodyRadius(u) - 0.025f;
            var was = u.Pos;
            if (Terrain.PushOut(ref u.Pos, r, u.Mounted))
            {
                if (u.Mounted && u.Speed > 3) u.Speed *= 0.6f;
                // A man or horse hitting a building or trunk edges round it instead of sticking against the wall.
                if (u.Vel.LengthSquared() > 0.1f && (u.Pos - was).LengthSquared() > 1e-8f)
                {
                    var n = Vector2.Normalize(u.Pos - was);
                    var side = new Vector2(-n.Y, n.X);
                    float lean = Vector2.Dot(side, u.Vel);
                    if (MathF.Abs(lean) < 0.05f) lean = (u.Place & 1) == 0 ? 1 : -1;
                    u.Pos += side * MathF.Sign(lean) * u.Vel.Length() * (u.Mounted ? 0.55f : 0.8f) * dt;
                    Terrain.PushOut(ref u.Pos, r, u.Mounted);
                }
            }
            // Pressed against a fence or hedge: edge along it toward the nearer end.
            if (Terrain.Features.Count > 0 && u.Vel.LengthSquared() > 0.1f && Terrain.GoRound(u.Pos, r, Vector2.Normalize(u.Vel), u.Mounted) is var round && round != Vector2.Zero)
            {
                u.Pos += round * u.Vel.Length() * 0.8f * dt;
                Terrain.PushOut(ref u.Pos, r, u.Mounted);
            }
        }
        EnforceWall(before);
        if (Terrain.StakesBroke) { Terrain.StakesBroke = false; ForgetHorseRoutes(); } // a horse rode stakes down from behind
    }

    /// The ground slows men and horses (Data/ground.json): water a lot, a ford or a wood less; a road is quick.
    /// (Pathfinder halves what woods and marsh cost your side.)
    /// Deep water also disorders a formation (no bracing).
    float GroundSpeed(Unit u)
    {
        var g = Terrain.GroundDefAt(u.Pos);
        float pace = u.Mounted ? g.HorseSpeed : g.FootSpeed;
        if (pace < 1 && AtHome(u)) pace = 1;
        // Pathfinder: your men lose half the pace woods, scrub and marsh cost them.
        if (pace < 1 && u.Team == 0 && Perk("Pathfinder") && Terrain.GroundAt(u.Pos) is GroundKind.Wood or GroundKind.DenseWood or GroundKind.Scrub or GroundKind.Mud) pace = 1 - (1 - pace) / 2;
        return pace;
    }

    /// A horse galloping over stones, scrub or mud may stumble: it checks hard and the lance comes up (no harm done).
    void Stumble(Unit u, float dt)
    {
        float chance = AtHome(u) ? 0 : Terrain.GroundDefAt(u.Pos).Stumble;
        if (chance <= 0 || u.Speed < u.Horse!.Gallop * 0.7f || rng.NextSingle() >= chance * dt) return;
        u.Speed *= 0.4f;
        u.Couched = false;
        if (u.IsPlayer) PlayerHit = ("STUMBLE", Time);
    }

    /// Rise per metre along the way he is going (negative downhill).
    static float Slope(Terrain t, Vector2 pos, Vector2 vel) => vel.LengthSquared() > 0.01f ? Vector2.Dot(t.Gradient(pos), Vector2.Normalize(vel)) : 0;

    /// Uphill is slow, downhill a little quicker: a multiplier on ground speed. A horse feels the slope more than a man.
    internal static float SlopeFactor(Terrain t, Vector2 pos, Vector2 vel, bool mounted = false) => SlopeFactor(Slope(t, pos, vel), mounted);
    static float SlopeFactor(float slope, bool mounted) => mounted ? Math.Clamp(1 - slope * 2f, 0.5f, 1.2f) : Math.Clamp(1 - slope * 1.5f, 0.55f, 1.15f);

    /// A horse at speed running into an enemy footman: knockdown and damage, unless the man is braced.
    void Impact(Unit r, Unit f, Vector2 n, float dt)
    {
        // Weight against weight: the horse's (its mass times the speed it comes on at, a wedge driving it harder) against what
        // the man can brace (BraceMass: a formed file facing it leans in behind him). The heavier side wins: a galloping horse
        // rides over a lone man, a flank, or green levies; a deep, drilled line met head-on catches it in the press.
        float closing = Vector2.Dot(r.Vel - f.Vel, n);
        if (RidesPast(r, f, n)) { Swoop(r, f, n); return; } // the Eyries' nobles (BattleEyries.cs)
        float charge = BodyMass(r) * MathF.Max(closing, 0) * (r.Squad?.Formation == Formation.Wedge ? 1.3f : 1);
        float hold = BraceMass(f, n) * BraceSpeed;
        bool stopped = hold >= charge;
        r.Speed *= 1 - (stopped ? 4f : 1.2f) * dt; // pushing through bodies bogs a charge down
        if (stopped && hold > BodyMass(f) * BraceSpeed) r.BoggedUntil = MathF.Max(r.BoggedUntil, Time + 0.6f); // caught in a company's press
        if (f.ImpactCd > 0 || closing < 4)
        {
            if (stopped && hold > BodyMass(f) * BraceSpeed) r.Speed = MathF.Min(r.Speed, 1.2f); // pressed against the ranks it can only shove at a walk
            return;
        }
        f.ImpactCd = 0.8f;
        Sound(Cue.Impact, f.Pos);
        r.Contact = true;
        if (f.Type.Huge || Braced(f) && Vector2.Dot(-n, f.Dir) > 0.4f) // a troll stands a horse off like a spear wall
        {
            r.Speed *= 0.35f; // the horse balks at the wall
            HitHorse(r, closing * 2.6f, f);
            return;
        }
        // Stopped, the charge is spent on the front rank; carried through, it loses the more way the more the man could brace.
        r.Speed *= stopped ? 0.35f : 0.75f - 0.35f * hold / MathF.Max(charge, 1e-3f);
        if (stopped) r.BoggedUntil = Time + 1.5f;
        // A spearman shoved by a horse still gets his point into it.
        if (f.Type.Class == UnitClass.Skirmisher && f.Type.VsMounted > 1) HitHorse(r, closing * 1.6f * f.Type.VsMounted, f);
        float real = Damage(r, f, closing * 2.6f * Gore(r) * (r.Squad?.Formation == Formation.Wedge ? 1.3f : 1) * Terrain.GroundDefAt(f.Pos).Charge, 5); // no charge over bad ground
        if (f.Active)
        {
            if (Oathbound(f)) Stagger(f, 0.4f); // rocked, not moved
            else
            {
            Stagger(f, 1.1f); // knocked flat
            f.Pos += n * Math.Clamp(closing * 0.08f, 0.45f, 0.9f);
            }
        }
        if (r.IsPlayer) PlayerHit = ($"TRAMPLE {real:0}", Time);
        foreach (var u in Near(f.Pos, 5, nearBrace))
            if (u.Active && u.Team == f.Team && Vector2.DistanceSquared(u.Pos, f.Pos) < 25) u.Morale -= 2; // the shock spreads
    }
}
