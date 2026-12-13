using Microsoft.Xna.Framework;

namespace Ironfield;

/// The poses: where a man's limbs and weapon are at each moment, from his action state and how he holds his weapon
/// (docs/archive/VISUALS.md V2, docs/archive/ANIMATION_ROSTER.md). Headless and drawing only: the sim never reads a pose.
sealed partial class Puppet
{
    /// A body pose: leg swing, weapon arm (alpha, weapon pitch, swing-plane yaw), shield arm, the lean (degrees, x right, z forward),
    /// the bob (metres), and for archers how far the string is drawn.
    internal record struct Pose(float Leg, float ArmA, float WeapB, float Yaw, float OffA, bool ShieldUp, bool Aim,
        float LeanX = 0, float LeanZ = 0, float Bob = 0, float Draw = 0, bool Armed = true)
    {
        /// How far he stands at ease (0 on guard, 1 no foe near): the free arm hangs and the feet come level.
        public float Ease { get; init; }
        /// The off hand holds the weapon too, below the weapon hand.
        public bool TwoHand { get; init; }
        /// A crossbowman spanning: how far up the stock his hands have hauled the string (0..1), else -1.
        public float Haul { get; init; } = -1;
        /// A slinger whirls the sling over his head.
        public bool Whirl { get; init; }
        /// The javelin or stone has left his hand.
        public bool Empty { get; init; }
        /// A caster gathering a spell (0..1 up to the release), then 1..2 through the release; 0 when not casting.
        public float Cast { get; init; }
        /// How far he bends his knees (0 standing, 1 deep): the body sinks so his feet stay on the ground.
        public float Crouch { get; init; }
        /// Down on one knee (a front-rank shooter).
        public bool Kneel { get; init; }
        /// The head turned from the body (degrees, + to his right): a man looking round.
        public float Look { get; init; }
        /// How far out the weapon hand is (1 the arm straight, less with the elbow bent); the off hand's the same.
        public float Reach { get; init; } = 0.88f;
        public float OffReach { get; init; } = 0.88f;
        /// The shoulders turned (degrees, + toward his right); NaN: follow the weapon arm (Puppet.TwistOf).
        public float Twist { get; init; } = float.NaN;
        /// How far he is set to fight (0..1): shield foot forward, body turned behind it.
        public float Guard { get; init; }
        /// How far the shield is raised against arrows coming in (0..1).
        public float Cover { get; init; }
        /// How much the knee folds as the foot comes through behind (more at a run).
        public float Knees { get; init; } = 0.7f;
    }
    /// A weapon-arm key: the arm's swing (alpha up from hanging, yaw the swing plane turned to his right), the weapon's pitch
    /// (0 level forward, 90 up, past 90 back over him), and how far out the hand is.
    internal record struct Key(float Alpha, float Pitch, float Yaw, float Reach = 0.88f);

    static Key Lerp(Key x, Key y, float t) =>
        new(MathHelper.Lerp(x.Alpha, y.Alpha, t), MathHelper.Lerp(x.Pitch, y.Pitch, t), MathHelper.Lerp(x.Yaw, y.Yaw, t), MathHelper.Lerp(x.Reach, y.Reach, t));

    /// The shoulders follow the weapon arm: swung out to his right the body turns that way, across to his left it turns back.
    internal static float TwistOf(Pose p) => float.IsNaN(p.Twist) ? Math.Clamp(p.Yaw * (p.TwoHand ? 0.5f : 0.38f), -32, 32) : p.Twist;

    /// Whether a man holds his weapon in both hands: two-handed weapons always, a polearm when he has no shield; never in the saddle.
    internal static bool TwoHanded(Grip grip, bool shield, bool mounted) =>
        !mounted && (grip is Grip.Two || grip is Grip.Pole && !shield);

    /// Key poses (idle, raised, struck) for how the weapon is held and the swing. A rider's sword cuts down from the saddle
    /// whatever the sim's swing (a thrust drawn as a cut, or a backhand when `backhand`).
    internal static (Key idle, Key raise, Key strike) Keys(Grip grip, AttackDir swing, bool mounted = false, bool shield = true, bool backhand = false)
    {
        if (grip is Grip.Lance || mounted && grip is Grip.Pole)
            return (new(20, 80, 0, 0.8f), new(10, 5, 15, 0.5f), new(70, -5, 0, 1)); // couched or overarm, it always thrusts
        if (mounted && grip is Grip.One or Grip.Two)
        {
            var rest = new Key(30, 70, 0, 0.8f);
            return swing switch
            {
                AttackDir.Overhead => (rest, new(160, 140, 10, 0.6f), new(55, -55, 0, 1)), // a straight chop down at a man on foot
                AttackDir.Thrust => (rest, new(42, 0, 22, 0.42f), new(88, -18, 0, 1)), // leaning forward to drive the point from the saddle
                AttackDir.Left => (rest, new(118, 122, -74, 0.56f), new(72, -38, 48, 1)), // backhand across the horse's neck
                AttackDir.Right => (rest, new(118, 125, 74, 0.58f), new(72, -42, -38, 1)), // forehand cut down the right stirrup
                _ => backhand
                    ? (rest, new(118, 122, -74, 0.56f), new(72, -38, 48, 1))
                    : (rest, new(118, 125, 74, 0.58f), new(72, -42, -38, 1)),
            };
        }
        if (grip is Grip.Pole)
        {
            var level = new Key(30, 18, 14, 0.62f); // underarm beside the shield, the point at the other man
            if (shield)
                return swing == AttackDir.Overhead
                    ? (level, new(150, -10, 15, 0.55f), new(110, -12, 0, 1)) // overarm over the shield rim, point down
                    : (level, new(15, 5, 20, 0.45f), new(70, -5, 0, 1)); // underarm, drawn back then driven
            var upright = new Key(30, 17, -14, 0.62f); // on guard: both hands on the shaft at the hip, the point at his man's chest
            return swing == AttackDir.Overhead
                ? (upright, new(150, 130, -10, 0.6f), new(75, -8, -10, 1)) // the chop: a halberd or glaive comes down on a helm
                : swing == AttackDir.Thrust
                    ? (upright, new(35, 3, 25, 0.45f), new(80, 0, -10, 1)) // drawn back level at the hip, then driven in
                    : (upright, new(35, 8, swing == AttackDir.Right ? 45 : -45, 0.45f), new(75, 0, swing == AttackDir.Right ? -25 : 20, 1)); // a thrust slanting in
        }
        if (grip is Grip.Staff)
        {
            var planted = new Key(25, 90, 0, 0.8f); // the staff's foot on the ground beside him
            return swing == AttackDir.Thrust
                ? (planted, new(35, 5, 20, 0.4f), new(92, 0, 0, 1))
                : (planted, new(160, 150, 0, 0.6f), new(75, -35, 0, 1)); // a staff knocks down
        }
        if (grip is Grip.Two)
        {
            var guard = new Key(42, 44, -18, 0.62f); // hands at the belly, the blade up and forward across the body
            return swing switch
            {
                AttackDir.Right => (guard, new(115, 118, 80, 0.55f), new(78, -12, -62, 1)), // cocked over the right shoulder, swept across
                AttackDir.Left => (guard, new(115, 118, -80, 0.55f), new(78, -12, 62, 1)),
                AttackDir.Thrust => (guard, new(40, 5, 15, 0.4f), new(90, -3, -5, 1)),
                _ => (guard, new(165, 160, -10, 0.55f), new(68, -28, -10, 1)), // raised over the head, brought straight down
            };
        }
        var idle = new Key(46, 46, 50, 0.76f); // on guard: the hand by the hip, the point up and forward, clear of the shield
        return swing switch
        {
            AttackDir.Right => (idle, new(115, 124, 78, 0.55f), new(75, -21, -52, 1)), // the blade cocked by the right ear, then swept across
            AttackDir.Left => (idle, new(115, 124, -76, 0.54f), new(75, -21, 52, 1)),  // drawn back over the left shoulder, matching backhand cut
            AttackDir.Thrust => (idle, new(35, 5, 20, 0.35f), new(92, 0, 0, 1)),      // the hand drawn back to the hip, then driven out
            _ => (idle, new(160, 140, 10, 0.6f), new(72, -38, 0, 1)),                 // raised over the head, brought down
        };
    }

    /// How a man on foot carries his weapon with no foe near, and whether both hands stay on it. The keys' idle is his guard.
    internal static (Key Key, bool TwoHand) CarryOf(Grip grip, bool shield) => grip switch
    {
        Grip.Pole when shield => (new(22, 87, 6, 0.80f), false),   // stood upright at his side, in one hand
        Grip.Pole => (new(34, 76, -8, 0.6f), true),    // upright before him, both hands on the shaft
        Grip.Two => (new(32, 42, -30, 0.56f), true),   // across the body, both hands on the grip
        _ => (new(14, 24, 8, 0.93f), false),             // arm down at his side, the weapon carried level by the hip
    };

    /// 0 at guard (a foe within 12 m), 1 carrying (none within 16 m).
    static float Carrying(Unit u) => u.Mounted || u.IsPlayer || u.Charging ? 0 : Ease.InOut(Math.Clamp((u.EnemyDist - 12) / 4, 0, 1));

    /// A shield man on foot whose company is being shot at from ahead raises his shield, each in his own moment, and keeps
    /// it up while the arrows keep coming. Not at blows, and not while he swings.
    static float CoverOf(Unit u, float now, float phase)
    {
        if (u.Type.Doctrine == Doctrine.OathGround && u.Squad is { } oath && now < oath.DoctrineUntil && u.HasShield && !u.Routing && u.EnemyDist is > 4 and < 20
            && u.Action is UnitAction.None or UnitAction.Block) return 1; // shields set before the blow comes
        if (u.Squad is not { } s || now >= s.FireUntil || !u.HasShield || u.Mounted || u.IsPlayer || u.Type.Ammo > 0 || u.EnemyDist < 4
            || u.Action is not (UnitAction.None or UnitAction.Block)) return 0;
        var to = s.FireFrom - u.Pos;
        if (Vector2.Dot(to, new Vector2(MathF.Cos(u.ViewFacing), MathF.Sin(u.ViewFacing))) <= 0) return 0;
        return Ease.InOut(Math.Clamp((now - s.FireSince - phase * 0.5f) / 0.35f, 0, 1)) * Ease.InOut(Math.Clamp((s.FireUntil - now) / 0.6f, 0, 1));
    }

    /// Where the weapon points in a pose, and where its cutting edge faces at rest: down and forward, in the plane of the arm.
    internal static Vector3 WeaponDirOf(float pitch, float yaw) => ArmPlane(MathF.Sin(MathHelper.ToRadians(pitch)), MathF.Cos(MathHelper.ToRadians(pitch)), yaw);
    internal static Vector3 RestEdge(float pitch, float yaw) => ArmPlane(-MathF.Cos(MathHelper.ToRadians(pitch)), MathF.Sin(MathHelper.ToRadians(pitch)), yaw);

    static Vector3 ArmPlane(float up, float ahead, float yaw)
    {
        float r = MathHelper.ToRadians(yaw);
        return new(ahead * MathF.Sin(r), up, ahead * MathF.Cos(r));
    }

    /// The way the striking part of the weapon travels as the arm goes from `raise` to `strike`, at the pose `at`, square to the
    /// weapon: where the edge must face to cut. Zero when it moves along itself (a thrust).
    internal static Vector3 SwingEdge(Key raise, Key strike, Key at, float reach)
    {
        const float step = 0.02f, arm = 0.6f;
        Vector3 Tip(Key k) => ArmPlane(-MathF.Cos(MathHelper.ToRadians(k.Alpha)), MathF.Sin(MathHelper.ToRadians(k.Alpha)), k.Yaw) * arm * k.Reach
            + WeaponDirOf(k.Pitch, k.Yaw) * reach * 0.8f;
        var next = new Key(at.Alpha + (strike.Alpha - raise.Alpha) * step, at.Pitch + (strike.Pitch - raise.Pitch) * step,
            at.Yaw + (strike.Yaw - raise.Yaw) * step, at.Reach + (strike.Reach - raise.Reach) * step);
        var dir = WeaponDirOf(at.Pitch, at.Yaw);
        var v = Tip(next) - Tip(at);
        var e = v - dir * Vector3.Dot(v, dir);
        return e.LengthSquared() < v.LengthSquared() * 0.12f ? Vector3.Zero : Vector3.Normalize(e);
    }

    /// Which way the cutting edge faces in this pose: the way the blow is travelling, eased from and back to rest.
    internal static Vector3 EdgeOf(Unit u, Pose p, float phase, float reach)
    {
        var rest = RestEdge(p.WeapB, p.Yaw);
        if (u.Action is not (UnitAction.Windup or UnitAction.Active or UnitAction.Recover) || u.Swing == AttackDir.Thrust) return rest;
        var grip = Look.GripOf(u.Type.Look.Weapon);
        if (grip is Grip.Thrown) grip = Weapons.Of(u.Type.Look.Weapon).Has("swung") ? Grip.One : Grip.Pole;
        bool backhand = u.Swing == AttackDir.Left || (u.Swing != AttackDir.Right && phase > 0.5f);
        var (_, raise, strike) = Keys(grip, u.Swing, u.Mounted, u.Type.HasShield, backhand);
        var edge = SwingEdge(raise, strike, new Key(p.ArmA, p.WeapB, p.Yaw, p.Reach), reach);
        if (edge == Vector3.Zero) return rest;
        float k = 1;
        if (u.Action == UnitAction.Windup && !u.IsPlayer)
            k = Math.Clamp((1 - u.ActionTimer / MathF.Max(0.05f, u.WindupDuration > 0 ? u.WindupDuration : u.Type.Windup)) / 0.5f, 0, 1);
        else if (u.Action == UnitAction.Recover)
            k = Math.Clamp((1 - Motion.Recovered(u)) / 0.5f, 0, 1);
        // Turned about the weapon, so the edge never jumps or passes through nothing on the way.
        var dir = WeaponDirOf(p.WeapB, p.Yaw);
        float a = MathF.Atan2(Vector3.Dot(Vector3.Cross(rest, edge), dir), Vector3.Dot(rest, edge)) * Ease.InOut(k);
        return rest * MathF.Cos(a) + Vector3.Cross(dir, rest) * MathF.Sin(a);
    }

    /// Continuous pose from the unit's action state (docs/archive/VISUALS.md V2). `now` is the battle clock and `phase` a per-man
    /// 0..1 number, so idles and strides never move in step; `winner` is the team that has won (it cheers), or -1.
    /// Windups ease in and hold at the top; the strike snaps through and overshoots (follow-through); the body leans into it.
    internal static Pose PoseOf(Unit u, float now, float phase, int winner = -1)
    {
        float speed = u.DrawVel.Length();
        bool moving = speed > 0.32f;
        float run = Math.Clamp((speed - 2.2f) / 2.5f, 0, 1); // 0 walking, 1 running
        float stride = MathF.Sin(u.DrawCycle * MathF.Tau);
        float leg = moving && !u.Mounted ? stride * (26 + 15 * run) : 0;
        float swing = moving && !u.Mounted ? -stride * (u.IsPlayer ? 15 + 22 * run : 11 + 16 * run) : 0; // arms swing against the legs
        float bob = moving && !u.Mounted ? MathF.Abs(stride) * (0.03f + 0.04f * run) : 0;
        float vFwdNorm = 1f, vSideNorm = 0f;
        if (moving && !u.Mounted)
        {
            Vector2 vf = new(MathF.Cos(u.ViewFacing), MathF.Sin(u.ViewFacing)), vr = new(-vf.Y, vf.X);
            vFwdNorm = Vector2.Dot(u.DrawVel, vf) / speed;
            vSideNorm = Vector2.Dot(u.DrawVel, vr) / speed;
        }
        float leanZ = moving ? (vFwdNorm >= -0.15f ? (4 + 12 * run) * Math.Clamp(vFwdNorm + 0.2f, 0f, 1f) : -4.5f * Math.Clamp(-vFwdNorm, 0f, 1f)) : 0;
        float leanX = moving && !u.Mounted ? stride * (1.8f + 1.2f * run) + vSideNorm * (3.5f + 2.5f * run) : 0; // hips sway over planted foot + bank into strafe
        float knees = 0.7f + 1.1f * run;
        if (u.Seated) return new Pose(0, 18, 0, 0, 22, false, false, MathF.Sin(now * 0.4f + phase * 17) * 1.5f, 6, 0) { Kneel = true };
        if (u.BareHanded && !moving) return new Pose(0, 8, 0, 0, 10, false, false, MathF.Sin(now * 0.31f + phase * 17) * 1.6f, 0, MathF.Sin(now * 1.7f + phase * 9) * 0.008f) { Armed = false };
        var t = u.Type;
        if (!moving && !u.Mounted)
        {
            bob = MathF.Sin(now * 1.7f + phase * 9) * 0.008f; // breathing
            leanX = MathF.Sin(now * 0.31f + phase * 17) * 1.6f; // shifting his weight
        }
        if (t.Size > 1.5f && moving) leanX += stride * 5; // a troll or an ogre lumbers from foot to foot
        float turning = MathF.Abs(MathHelper.WrapAngle(u.Facing - u.ViewFacing));
        if (!moving && !u.Mounted && turning > 0.12f) leg = MathF.Sin(now * 14 + phase * 6) * 16 * MathF.Min(1, turning * 3); // he steps round, not slides
        float hurt = u.HitFlash > 0 ? Ease.Kick(1 - u.HitFlash / 0.15f) : 0; // a flinch away from the blow, the way it came
        var from = u.Pos - u.HitFrom;
        if (hurt > 0 && u.HitFrom != Vector2.Zero && from.LengthSquared() > 1e-4f)
        {
            from.Normalize();
            Vector2 f = new(MathF.Cos(u.ViewFacing), MathF.Sin(u.ViewFacing)), r = new(-f.Y, f.X);
            leanX += Vector2.Dot(from, r) * hurt * 14;
            leanZ += Vector2.Dot(from, f) * hurt * 12;
        }
        else leanZ -= hurt * 12;
        float unhorsed = (now - u.ThrownAt) / 1.2f;
        if (!u.Mounted && now > 0 && unhorsed >= 0 && unhorsed < 1)
        {
            // His horse fell under him (A6): pitched forward onto his hands, then back on his feet.
            float up = Ease.InOut(unhorsed);
            return new Pose(0, 115 - 70 * up, 0, 0, 115 - 70 * up, false, false, 0, 70 * (1 - up), 0, 0, unhorsed > 0.6f) { Crouch = 0.8f * (1 - up) };
        }
        if (u.Routing)
            return new Pose(leg * 1.2f, 150 + swing * 2, 0, 0, 140 - swing * 2, false, false, leanX, 14, bob, 0, false); // arms up, running for his life
        if (winner >= 0 && u.Team == winner && !moving && u.Action == UnitAction.None && now > 0)
        {
            // The battle is won: the men raise their weapons and cheer, each in his own time.
            float c = MathF.Max(0, MathF.Sin(now * 4.5f + phase * 6.3f));
            return new Pose(0, 140 + c * 30, 60 + c * 40, 0, t.HasShield ? 40 + c * 50 : 20, false, false, 0, -4 * c, c * 0.06f);
        }
        var grip = Look.GripOf(t.Look.Weapon);
        bool horseBow = u.Mounted && grip is Grip.Bow && t.Ammo > 0; // horse bows are cavalry, not archers
        bool isShooter = t.Class == UnitClass.Archer || (u.IsPlayer && t.Ammo > 0) || horseBow;
        if (grip is Grip.Crossbow && isShooter && (!u.Mounted || u.IsPlayer)) return CrossbowPose(u, now, phase, moving, leg, swing, leanX, leanZ, bob);
        if (grip is Grip.Thrown or Grip.Sling && !u.Mounted && ThrowPose(u, now, phase, grip, moving, leg, leanX, leanZ, bob) is { } thrown) return thrown;
        if (t.Class == UnitClass.Caster && CastPose(u, now, leg, leanX, leanZ, bob) is { } cast) return cast;
        if (isShooter)
        {
            bool aim = u.IsPlayer
                ? (u.Charging || u.Action == UnitAction.Recover || (horseBow && Nocking(u)))
                : u.Action == UnitAction.Recover || (u.Ammo > 0 && (horseBow ? u.Pull > 0 || (Nocking(u) && u.EnemyDist < t.Range) : u.EnemyDist < t.Range && !moving));
            if (!aim) return Life(u, new Pose(leg, 15 + swing - leg * 0.3f, 0, 0, 10 - swing + leg * 0.3f, false, false, leanX, leanZ, bob) { Ease = moving ? 0 : Carrying(u) }, now, phase, moving);
            if (u.Mounted) leanZ -= 9 * MathF.Max(0, -MathF.Cos(MathHelper.WrapAngle(u.ViewFacing - u.ViewHeading))); // shooting back over the horse's tail, he sits back
            bool kneel = FrontOfShooters(u, moving);
            if (u.Action == UnitAction.Recover) return new Pose(leg, 100, 0, 0, 92, false, true, leanX, leanZ - 2, bob, 0) { Kneel = kneel }; // the release: the hand flies back
            float draw = u.IsPlayer ? Ease.Out(u.Charge) : Ease.InOut(u.Pull);
            return new Pose(leg, 62 + 28 * draw, 0, 0, 88, false, true, leanX, leanZ - 3 * draw, bob, draw) { Kneel = kneel };
        }
        // With no shield the free hand goes to the grip too: a sword or axe is fought and carried in both (not knives or pairs).
        var weapon = Weapons.Of(t.Look.Weapon);
        var hands = grip is Grip.One && !t.HasShield && !u.Mounted && !weapon.Has("knife") && !weapon.Has("paired") ? Grip.Two : grip;
        bool two = TwoHanded(hands, t.HasShield, u.Mounted);
        bool backhand = u.Swing == AttackDir.Left || (u.Swing != AttackDir.Right && phase > 0.5f);
        var (idle, raise, strike) = grip is Grip.Thrown
            ? Keys(Weapons.Of(t.Look.Weapon).Has("swung") ? Grip.One : Grip.Pole, u.Swing, u.Mounted, true, backhand)
            : Keys(hands, u.Swing, u.Mounted, t.HasShield, backhand);
        bool knife = Weapons.Of(t.Look.Weapon).Has("knife");
        if (knife && !u.Mounted) { idle = new Key(40, 16, 24, 0.62f); leanZ += 9; } // low and forward, the point at the other man
        idle = idle with { Alpha = idle.Alpha + (phase - 0.5f) * 14 + MathF.Sin(now * 0.4f + phase * 11) * 3 }; // each man rests his weapon his own way
        float slack = 0; // how far he has let the weapon down from guard into the carry
        if (u.Action == UnitAction.None && !knife && grip is Grip.One or Grip.Two or Grip.Pole) slack = Carrying(u);
        var (hold, holdTwo) = CarryOf(hands, t.HasShield);
        var arm = Lerp(idle, hold, slack);
        bool shield = false;
        float lean = two ? 1.6f : 1; // a two-handed blow throws the whole body into it
        float side = u.Swing switch { AttackDir.Right => 1, AttackDir.Left => -1, _ => 0 };
        // The blow `f` of the way along: the arm, and the body thrown from the coil into the cut behind it.
        void Swung(float f)
        {
            arm = Arc(Told(raise, u.Swing), strike, u.Swing, f, u.IsPlayer);
            leanZ += MathHelper.Lerp(WindLean(u.Swing) * 1.12f, 16f, f) * lean;
            leanX += MathHelper.Lerp(two ? 12.3f : 7.3f, two ? -10f : -5.5f, f) * side;
            if (u.Swing == AttackDir.Overhead) arm = arm with { Pitch = MathF.Max(arm.Pitch, strike.Pitch - 6) }; // not into the ground
        }
        switch (u.Action)
        {
            case UnitAction.Windup:
            {
                float k = Motion.WoundUp(u);
                // CR6: readable directional telegraphs; a held windup keeps sinking back into the coil until it is let go.
                float up = Ease.InOut(k / 0.85f), coil = up + 0.12f * k;
                arm = Lerp(u.IsPlayer ? raise : idle, Told(raise, u.Swing), up);
                leanZ += WindLean(u.Swing) * coil * lean;
                leanX += (two ? 11f : 6.5f) * side * coil;
                break;
            }
            case UnitAction.Active:
                // CR6: the sweep is the sim's own (Motion.Strike): the blade is at the man when the blow is.
                Swung(Motion.Strike(u));
                break;
            case UnitAction.Recover:
            {
                float k = Motion.Recovered(u);
                bool replay = Motion.Replays(u);
                float met = replay ? 0.38f : Motion.Strike(u);
                if (u.Bounced)
                {
                    // Warband/Bannerlord weapon recoil: blade/axe kicks back off the shield or parry, then resets to guard.
                    var midHit = Arc(Told(raise, u.Swing), strike, u.Swing, MathF.Min(met, 0.6f), u.IsPlayer);
                    var recoil = midHit with { Alpha = midHit.Alpha + 26f, Pitch = midHit.Pitch + 24f, Yaw = midHit.Yaw + side * 26f, Reach = midHit.Reach * 0.78f };
                    float rk = k < 0.22f ? Ease.Out(k / 0.22f) : 1f - Ease.InOut((k - 0.22f) / 0.78f);
                    arm = k < 0.22f ? Lerp(midHit, recoil, rk) : Lerp(idle, recoil, rk);
                    leanZ -= 14f * rk * lean;
                    leanX += (two ? 7f : 4f) * side * rk;
                }
                else
                {
                    // The weight carries the weapon on past its mark, hangs there a moment, then is drawn back to guard.
                    const float carry = 0.22f;
                    if (k < carry) Swung(MathHelper.Lerp(replay ? 0 : met, 1.14f, Ease.Out(k / carry)));
                    else
                    {
                        float t01 = (k - carry) / (1 - carry);
                        float back = 0.5f * t01 + 0.5f * Ease.InOut(t01); // under way at once: no frozen finish
                        float zx = leanX, zz = leanZ;
                        Swung(1.14f);
                        arm = Lerp(arm, idle, back);
                        leanX = MathHelper.Lerp(leanX, zx, back);
                        leanZ = MathHelper.Lerp(leanZ, zz, back);
                    }
                }
                break;
            }
            case UnitAction.Block:
            {
                // CR6: Readable directional GuardDir pose on 3D humanoids, with impact brace when absorbing a blow.
                // When carrying a shield, keep the weapon arm tucked at ready rather than parrying with both sword and shield.
                arm = t.HasShield
                    ? new(46, 32, 18, 0.84f)
                    : u.GuardDir switch
                    {
                        AttackDir.Overhead => two ? new(135, 10, -15, 0.72f) : new(130, 35, 0, 0.74f),
                        AttackDir.Thrust => two ? new(58, -15, 10, 0.78f) : new(62, -10, 12, 0.75f),
                        AttackDir.Left => two ? new(88, 30, -72, 0.70f) : new(88, 55, -52, 0.72f),
                        _ => two ? new(88, 30, 62, 0.70f) : new(88, 55, 48, 0.72f),
                    };
                shield = t.HasShield;
                float impact = u.HitStop > 0 ? 1f : 0f;
                if (impact > 0) arm = arm with { Reach = arm.Reach * 0.86f, Alpha = arm.Alpha + 6f };
                leanZ += (t.HasShield ? 4f : -3f) - 7f * impact;
                leanX += u.GuardDir == AttackDir.Left ? -4.5f : u.GuardDir == AttackDir.Right ? 4.5f : 0f;
                break;
            }
            case UnitAction.Stagger:
            {
                if (u.GuardBroken)
                {
                    // CR6: Guard-break pose — arms and weapon flung wide open, heavy stagger back.
                    arm = new(24, 125, 68, 0.90f);
                    leanZ -= 22f + MathF.Sin(now * 10f + phase) * 3f;
                    leanX += 11f;
                }
                else
                {
                    arm = new(14 + 28 * hurt, 95, 32, 0.78f);
                    leanZ -= 13 + MathF.Sin(now * 9 + phase) * 3.5f; // stumbling back, guard thrown open
                }
                break;
            }
            default:
                if (u.Charging) { arm = Lerp(idle, raise, Ease.Out(u.Charge)); leanZ -= 4 * u.Charge; }
                else if (u.Target is { Active: true } foe && Vector2.DistanceSquared(u.Pos, foe.Pos) < 16f && !u.Mounted)
                {
                    // Decoupled upper-body combat readiness over lower-body footwork/strafing: weapon & shield stay live while feet circle.
                    arm = Lerp(idle, raise, 0.30f + 0.09f * MathF.Sin(now * 1.5f + phase * 9));
                    leanZ += (moving ? 5f : 7f) * lean;
                    shield = t.HasShield && (moving || phase > 0.35f);
                }
                else if (moving) arm = arm with { Alpha = arm.Alpha + swing * (two ? 0.30f : 0.95f), Pitch = arm.Pitch - (two ? 4f : 10f) * run, Yaw = arm.Yaw - stride * (two ? 4f : 8f) * run };
                else if (Idle(u, moving) && IdleOf(u.Index, now) is (1, var w) && w > 0)
                {
                    // At ease (A5): a pole stood on its butt, a two-hander leant on point down, a sword rested on the shoulder.
                    var rest = grip is Grip.Pole && two ? new Key(25, 90, 0, 0.8f) : two ? new Key(35, -80, 0, 0.75f) : new Key(80, 140, -25, 0.45f);
                    arm = Lerp(arm, rest, w);
                    leanX += 3 * w;
                }
                break;
        }
        if (u.HitStop > 0)
        {
            float vib = MathF.Sin(now * 95f + phase * 31f) * 3.5f;
            arm = arm with { Yaw = arm.Yaw + vib, Pitch = arm.Pitch + vib * 0.6f };
        }
        if (t.Look.Body == "bones") arm = arm with { Alpha = arm.Alpha + MathF.Sin(now * 23 + phase * 40) * 3 }; // dry joints rattle
        // CR6: Clear overlays for Blade Clash recoil, Kick/Bash shove, and Sidestep Dodge dash.
        if (now > 0 && now - u.ClashedAt < 0.22f)
        {
            float ck = 1f - (now - u.ClashedAt) / 0.22f;
            leanZ -= 14f * ck;
            arm = arm with { Alpha = arm.Alpha + 26f * ck };
        }
        if (now > 0 && now - u.BashedAt < 0.26f)
        {
            float bk = MathF.Sin((now - u.BashedAt) / 0.26f * MathF.PI);
            leanZ += 16f * bk;
            leg = MathHelper.Lerp(leg, 46f, bk);
            shield = t.HasShield;
        }
        float crouch = u.Action == UnitAction.Stagger ? (u.GuardBroken ? 0.45f : 0.38f) : u.Action == UnitAction.Block && t.HasShield ? 0.14f : 0;
        if (u.DodgeTimer > 0 && !u.Mounted)
        {
            Vector2 f = new(MathF.Cos(u.ViewFacing), MathF.Sin(u.ViewFacing)), r = new(-f.Y, f.X);
            leanX += Vector2.Dot(u.DodgeDir, r) * 20f;
            leanZ += Vector2.Dot(u.DodgeDir, f) * 14f;
            crouch = MathF.Max(crouch, 0.28f);
        }
        if (!moving && !u.Mounted && u.Action is UnitAction.None or UnitAction.Block && u.Squad is { } sq && t.Size < 1.5f)
        {
            // Stances in a line (docs/archive/ANIMATION_ROSTER.md A4): a shield wall crouches behind its shields, the first two ranks
            // of a pike or halberd company set their points at a foe close by while the ranks behind hold theirs up.
            if (sq.Formation == Formation.ShieldWall && t.HasShield) { shield = true; crouch = 0.35f; }
            else if (two && grip is Grip.Pole && u.Rank <= 1 && u.EnemyDist < 12 && u.Action == UnitAction.None)
            {
                float set = Math.Clamp((12 - u.EnemyDist) / 4, 0, 1);
                arm = Lerp(arm, new Key(40, 8, -12, 0.6f), set);
                crouch = 0.45f * set * (u.Rank == 0 ? 1 : 0.5f);
            }
        }
        if (u.Action == UnitAction.Recover && two) crouch = MathF.Max(crouch, 0.25f); // the weight goes down into a big blow
        // Set to fight: down at the knees and forward over the front foot. Not on the march, not with a foe far off.
        float set01 = u.Mounted || t.Size >= 1.5f || u.Action == UnitAction.Stagger ? 0
            : Ease.InOut(Math.Clamp((16 - u.EnemyDist) / 4, 0, 1)) * Math.Clamp(1 - speed / 1.2f, 0, 1);
        float cover = CoverOf(u, now, phase);
        if (cover > 0) { crouch = MathF.Max(crouch, 0.2f * cover); leanZ += 7 * cover; }
        crouch = MathF.Max(crouch, 0.2f * set01);
        leanZ += 6 * set01;
        return Life(u, new Pose(leg, arm.Alpha, arm.Pitch, arm.Yaw, shield ? 85 : 15 + leg * 0.4f - swing * 0.6f, shield, false, leanX, leanZ, bob)
        { Ease = moving ? 0 : Carrying(u), TwoHand = two && u.Action != UnitAction.Stagger && (holdTwo || slack < 0.5f), Crouch = crouch, Reach = arm.Reach, Knees = knees, Guard = set01, Cover = cover }, now, phase, moving);
    }

    /// The way of a blow from the top of the windup to its mark: a curve, not a straight line between them. A cut swings out wide
    /// at arm's length, a chop goes up and over before it falls, a thrust drives straight. Same ends, same timing. The captain's only:
    /// in a crowd the longer way made hands jump (MotionFollowsFight).
    static Key Arc(Key from, Key to, AttackDir swing, float f, bool captain)
    {
        var k = Lerp(from, to, f);
        float bow = (captain ? 4 : 0) * Math.Clamp(f, 0, 1) * (1 - Math.Clamp(f, 0, 1)); // 0 at both ends, 1 half way
        return swing switch
        {
            AttackDir.Thrust => k with { Alpha = k.Alpha - 6 * bow },
            AttackDir.Overhead => k with { Alpha = k.Alpha + 18 * bow, Pitch = k.Pitch + 12 * bow, Reach = MathF.Min(1, k.Reach + 0.22f * bow) },
            _ => k with { Alpha = k.Alpha - 8 * bow, Pitch = k.Pitch - 14 * bow, Reach = MathF.Min(1, k.Reach + 0.24f * bow) },
        };
    }

    /// The top of a windup, drawn wider than the raise so the blow can be read.
    static Key Told(Key raise, AttackDir swing) => swing switch
    {
        AttackDir.Overhead => raise with { Pitch = raise.Pitch + 20f },
        AttackDir.Thrust => raise with { Reach = raise.Reach * 0.65f },
        AttackDir.Left => raise with { Yaw = raise.Yaw - 24f },
        _ => raise with { Yaw = raise.Yaw + 24f },
    };

    static float WindLean(AttackDir swing) => swing == AttackDir.Overhead ? -15 : -12;

    /// A man at ease: standing, on foot, doing nothing, with no foe within 25 m.
    static bool Idle(Unit u, bool moving) =>
        !moving && !u.Mounted && !u.IsPlayer && !u.Charging && u.Action == UnitAction.None && u.EnemyDist > 25 && !u.Routing && u.Type.Size < 1.5f;

    /// Idle life (docs/archive/ANIMATION_ROSTER.md A5): every 8 s each man may take up one of the idles, eased in and out:
    /// 1 his grip's rest, 2 a look round, 3 a roll of the shoulders (0: none). Returns the idle and how far into it (0..1).
    internal static (int Kind, float W) IdleOf(int index, float now)
    {
        const float Period = 8;
        float t = now / Period + Ease.Hash(index * 13 + 3) * 10;
        int slot = (int)MathF.Floor(t);
        float f = t - slot;
        int kind = (int)(Ease.Hash(index * 7919 + slot * 31) * 6);
        return (kind < 3 ? 0 : kind - 2, Ease.InOut(Math.Clamp(MathF.Min(f, 1 - f) * Period / 1.2f, 0, 1)));
    }

    /// The idles every kind of man shares: a look round and a roll of the shoulders.
    static Pose Life(Unit u, Pose p, float now, float phase, bool moving)
    {
        if (!Idle(u, moving)) return p;
        var (kind, w) = IdleOf(u.Index, now);
        if (kind == 2) return p with { Look = MathF.Sin(now * 0.8f + phase * 5) * 60 * w };
        if (kind == 3)
        {
            float roll = MathF.Sin(now * 3 + phase * 4) * w;
            return p with { ArmA = p.ArmA + roll * 8, OffA = p.OffA - roll * 8, LeanX = p.LeanX + roll * 2, Bob = p.Bob + MathF.Abs(roll) * 0.015f };
        }
        return p;
    }

    /// Seconds before his next shot that a horse archer reaches to the quiver for it.
    internal const float NockReach = 1.0f;
    /// A rider who has loosed and is fetching the next shaft.
    static bool Nocking(Unit u) => u.Action == UnitAction.None && u.Cooldown > 0 && u.Cooldown < NockReach && u.Ammo > 0 && u.Ammo < u.Type.Ammo;

    /// The front rank of a company of bows or crossbows with men behind it goes down on one knee to shoot.
    static bool FrontOfShooters(Unit u, bool moving) => !moving && !u.Mounted && u.Rank == 0 && u.Squad is { } sq && sq.Alive > sq.Columns && sq.Columns > 1;

    /// A crossbowman (docs/archive/ANIMATION_ROSTER.md A3): the bow levelled at the shoulder, a kick on the shot, then bent over it with
    /// a foot in the stirrup hauling the string up the stock, and over the last second raising it again. `Draw` is how level
    /// the bow is (0 nose down, 1 aimed); `Aim` holds it up.
    static Pose CrossbowPose(Unit u, float now, float phase, bool moving, float leg, float swing, float leanX, float leanZ, float bob)
    {
        var t = u.Type;
        bool shooting = u.IsPlayer
            ? (u.Action == UnitAction.Recover || u.Charging || u.Cooldown > 0.05f || u.Ammo > 0)
            : (u.Action == UnitAction.Recover || (u.Ammo > 0 && u.EnemyDist < t.Range && !moving));
        if (!shooting) return new Pose(leg, 15 + swing - leg * 0.3f, 0, 0, 10 - swing + leg * 0.3f, false, false, leanX, leanZ, bob);
        if (u.Action == UnitAction.Recover)
            return new Pose(leg, 0, 0, 0, 0, false, true, leanX, leanZ - 6 * Ease.Kick(1 - u.ActionTimer / 0.25f), bob, 1) { Kneel = FrontOfShooters(u, moving) }; // the kick
        if (u.Cooldown > (u.IsPlayer ? 0.35f : 1f))
        {
            // Spanning: two hands drag the string up from the stirrup, again and again, each man at his own pace.
            float haul = 0.5f - 0.5f * MathF.Cos(now * 3.2f + phase * 9);
            return new Pose(0, 0, 0, 0, 0, false, false, leanX * 0.3f, leanZ + 16 - 6 * haul, bob) { Haul = haul, Crouch = u.Mounted ? 0f : 0.3f + 0.15f * (1 - haul) };
        }
        float up = u.IsPlayer ? MathHelper.Lerp(0.45f, 1f, u.Charging ? u.Charge : (1f - Math.Clamp(u.Cooldown / 0.35f, 0f, 1f))) : Ease.InOut(1 - MathF.Max(0, u.Cooldown));
        return new Pose(leg, 0, 0, 0, 0, false, true, leanX, leanZ - 2 * up, bob, up) { Kneel = FrontOfShooters(u, moving) && up > 0.5f };
    }

    /// A javelin man or a slinger with something to throw at a foe in range: the javelin drawn back over the shoulder or the
    /// sling whirled overhead as the shot comes up, then the arm whips through (docs/archive/ANIMATION_ROSTER.md A3). Null when he is
    /// not throwing, so he walks or fights as usual.
    static Pose? ThrowPose(Unit u, float now, float phase, Grip grip, bool moving, float leg, float leanX, float leanZ, float bob)
    {
        var t = u.Type;
        bool released = u.Action == UnitAction.Recover && u.ActionTimer <= 0.25f && u.EnemyDist > 3;
        if (released)
        {
            float k = Ease.Out(1 - u.ActionTimer / 0.25f);
            return new Pose(leg, MathHelper.Lerp(200, 70, k), grip is Grip.Sling ? 20 : 10, 0, MathHelper.Lerp(110, 30, k), false, true, leanX, leanZ + 10 * k, bob)
            { Empty = grip is Grip.Thrown };
        }
        if (u.Ammo <= 0 || moving || u.Action != UnitAction.None || u.EnemyDist > t.Range || u.EnemyDist < 4) return null;
        float ready = Math.Clamp(1 - u.Cooldown / 0.8f, 0, 1);
        if (grip is Grip.Sling)
        {
            // The sling goes round faster as the shot comes; before that it hangs ready from the raised hand.
            return ready <= 0
                ? new Pose(0, 30, -90, 0, 20, false, false, leanX, leanZ, bob)
                : new Pose(0, 165, 0, 0, 40, false, true, leanX, leanZ - 3 * ready, bob, ready) { Whirl = true };
        }
        float back = Ease.InOut(ready); // the javelin drawn back level, the off arm pointing at the mark
        return new Pose(leg * 0.3f, MathHelper.Lerp(25, 205, back), MathHelper.Lerp(80, 8, back), 0, MathHelper.Lerp(20, 105, back), false, true,
            leanX, leanZ - 7 * back, bob);
    }

    /// A caster gathering a spell: the staff lifted high and the free hand reaching toward where it will land, leaning back
    /// from the weight of it; on the release the staff drives forward. Idle casters stand on their staffs. Null when he is not casting.
    static Pose? CastPose(Unit u, float now, float leg, float leanX, float leanZ, float bob)
    {
        if (u.CastFire < 0 || now < u.CastStart || now > u.CastFire + 0.4f || u.Action != UnitAction.None) return null;
        // Each people gathers its own way: staff arm, its elbow, the free arm, and the lean.
        var (high, bend, reach, lean) = u.Type.Culture switch
        {
            "northern" => (185f, 95f, 140f, -12f), // both arms to the sky, bent far back
            "steppe" => (150f, 60f, 150f, 0f), // a wide sweep out, as if calling the wind
            "southern" => (155f, 150f, 60f, -3f), // the staff held close, drawn up before the face
            "crimson" => (150f, 150f, 40f, 11f), // hunched, the free hand clawing low
            "league" => (148f, 25f, 92f, 3f), // levelled at the mark, like a tool
            "azure" or "order" => (176f, 170f, 158f, -4f), // upright, both arms raised in prayer
            _ => (160f, 105f, 100f, -7f),
        };
        if (now < u.CastFire)
        {
            float k = Ease.Out(Math.Clamp((now - u.CastStart) / MathF.Max(0.1f, u.CastFire - u.CastStart), 0, 1));
            float tremble = MathF.Sin(now * 31) * 2 * k;
            return new Pose(leg, MathHelper.Lerp(22, high, MathF.Min(1, k * 2.5f)) + tremble, MathHelper.Lerp(90, bend, k), 0, MathHelper.Lerp(15, reach, k), false, false,
                leanX, leanZ + lean * k, bob + 0.02f * k) { Cast = k };
        }
        float f = Ease.OutBack((now - u.CastFire) / 0.4f);
        return new Pose(leg, MathHelper.Lerp(high, 105, f), MathHelper.Lerp(bend, 15, f), 0, MathHelper.Lerp(reach, 40, f), false, false, leanX, leanZ + 9 * f, bob) { Cast = 1 + f };
    }
}
