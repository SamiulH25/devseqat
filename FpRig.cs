using Microsoft.Xna.Framework;

namespace Ironfield;

/// The captain's hands and head in first person (headless, drawing only: the sim never reads it). Everything is in camera space:
/// X right, Y up, Z ahead, metres. A pose is worked out each frame from what the sim says he does; a change of pose is carried
/// over by a spring, and weight (sway, stride, recoil) is laid on top. Puppet3D.FirstPerson draws it, BattleScreen.FirstPerson
/// moves the camera by `Bob`, `Turn` and `Roll`.
sealed class FpRig
{
    /// What the hands hold: the weapon hand, the weapon's line and edge, the other hand, the shield's turn (yaw, pitch, roll, degrees).
    public Vector3 Hand, Dir = Vector3.UnitY, Edge = Vector3.UnitZ, Off, Shield;
    /// How far a bow is drawn (0..1), and whether an arrow, bolt or javelin is in hand.
    public float Draw;
    /// A bow's lean off the upright (radians, the top toward the right): canted low at rest, near upright at full draw.
    public float Cant;
    public bool Loaded = true;
    /// The camera's own motion: metres off the eye, and degrees of yaw, pitch (down) and roll.
    public Vector3 Bob;
    public Vector2 Turn;
    public float Roll;
    /// Blood on the blade (0..1): each man felled or cut adds to it, time and rain take it off.
    public float Blood;
    /// 0 = the hands are out of sight below, 1 = up and ready.
    public float Raised;
    /// Subtle screen-space shift (-1..1 scale) for the helmet visor silhouette so it rides on the head's momentum.
    public Vector2 VisorShift;

    const int Channels = 15;
    readonly float[] shown = new float[Channels], off = new float[Channels], rate = new float[Channels];
    readonly float[] want = new float[Channels];
    bool known;
    int key = int.MinValue;
    float omega = 20, clock, lastYaw, lastPitch, strafe, run;
    string weapon = "";
    Vector2 sway, swayVel;
    Vector3 kick, kickVel, turnKick, turnVel;

    /// The battle's word on him that is not on the unit itself.
    public readonly record struct Scene(float Time, float Dt, float Yaw, float Pitch, float HeadBob, float Rain, bool OffHandForward, float OffHand, bool Shield, float Steer = 0f, float LandDip = 0f, SaluteKind Salute = SaluteKind.None, float SaluteT = 0f, AttackDir Aim = AttackDir.Right);

    public void Reset() { known = false; key = int.MinValue; Raised = 0; kick = kickVel = turnKick = turnVel = Bob = Vector3.Zero; sway = swayVel = Turn = VisorShift = Vector2.Zero; Roll = strafe = run = 0; weapon = ""; }

    /// A shove on the hands (metres a second) and the head (degrees a second: yaw, pitch, roll).
    public void Jolt(Vector3 hands, Vector3 head) { kickVel += hands; turnVel += head; }

    public static Vector3 Angle(float yawDeg, float upDeg)
    {
        float y = MathHelper.ToRadians(yawDeg), u = MathHelper.ToRadians(upDeg);
        return new(MathF.Sin(y) * MathF.Cos(u), MathF.Sin(u), MathF.Cos(y) * MathF.Cos(u));
    }

    /// Skeleton constants matching Puppet3D.cs (UpperArm 0.305, Forearm 0.295, ShoulderY 1.355 vs eye 1.66).
    public const float UpperArmLen = 0.305f, ForearmLen = 0.295f, MaxArmReach = (UpperArmLen + ForearmLen) * 0.965f;
    public const float EyeToShoulderY = 1.355f - 1.66f, ShoulderBackZ = -0.045f, MaxClavicleProtract = 0.045f;

    /// Natural torso/ribcage yaw (degrees, + rotates left shoulder forward and right shoulder back) for a weapon stance.
    public static float TorsoYawDeg(Grip grip, bool two, bool swinging, float handX)
    {
        float baseYaw = grip switch
        {
            Grip.Bow => 52f,
            Grip.Crossbow => 28f,
            Grip.Pole when two => 22f,
            Grip.Two when two => 12f,
            _ => 14f,
        };
        if (swinging && grip is not Grip.Bow and not Grip.Crossbow)
            // Positive torsoYaw pulls the right shoulder back; reaching left (handX < 0) rotates torso negative so right shoulder drives forward!
            return Math.Clamp(handX * 115f, -36f, 36f);
        return baseYaw;
    }

    /// True anatomical shoulder socket in camera space from Physique shoulder half-width, torso yaw, and bounded clavicle glide.
    public static Vector3 ShoulderSocket(int side, float shoulderX, float torsoYawDeg, Vector3 hand)
    {
        float r = MathHelper.ToRadians(torsoYawDeg);
        float c = MathF.Cos(r), s = MathF.Sin(r);
        var baseSh = new Vector3(side * shoulderX * c, EyeToShoulderY, ShoulderBackZ - side * shoulderX * s);
        var to = hand - baseSh;
        float d = to.Length();
        if (d > 0.44f)
        {
            float glide = Math.Clamp((d - 0.44f) * 0.30f, 0f, MaxClavicleProtract);
            baseSh += (to / d) * glide;
        }
        return baseSh;
    }

    /// Clamp a single hand target strictly inside real human arm reach from its true shoulder socket (never detach the shoulder).
    public static Vector3 ClampReach(Vector3 sh, Vector3 hand)
    {
        var d = hand - sh;
        float len = d.Length();
        return len > MaxArmReach ? sh + d * (MaxArmReach / len) : hand;
    }

    /// Solve a rigid two-handed weapon hold (hand + off = hand + dir * signedOffset) so BOTH hands stay welded to the hilt/shaft
    /// and strictly inside both shoulders' real arm reach.
    public static void SolveTwoHand(Vector3 shR, Vector3 shL, ref Vector3 hand, ref Vector3 dir, float signedOffset, out Vector3 off)
    {
        hand = ClampReach(shR, hand);
        off = hand + dir * signedOffset;
        var toL = off - shL;
        float dL = toL.Length();
        if (dL > MaxArmReach)
        {
            var pull = toL * ((dL - MaxArmReach) / dL);
            hand = ClampReach(shR, hand - pull * 0.85f);
            off = hand + dir * signedOffset;
            toL = off - shL;
            dL = toL.Length();
            if (dL > MaxArmReach)
            {
                // Keep exact grip spacing along the shaft while gently pivoting toward the left shoulder's reach sphere.
                off = shL + toL * (MaxArmReach / dL);
                var span = off - hand;
                float sl = span.Length();
                if (sl > 0.06f)
                {
                    dir = signedOffset >= 0f ? span / sl : -(span / sl);
                    off = hand + dir * signedOffset;
                    if (Vector3.Distance(shL, off) > MaxArmReach)
                        off = ClampReach(shL, off);
                }
            }
        }
    }

    /// A blow's path: t 0 is the coil, 1 struck out, past it the follow through. Full sweeping KCD-style arcs across the viewport.
    public static (Vector3 Hand, Vector3 Dir) Path(AttackDir swing, float t, bool two)
    {
        switch (swing)
        {
            case AttackDir.Thrust:
            {
                var a = two ? new Vector3(0.16f, -0.19f, 0.14f) : new Vector3(0.22f, -0.16f, 0.16f);
                var b = two ? new Vector3(0.05f, -0.10f, 0.48f) : new Vector3(0.04f, -0.09f, 0.50f);
                return (Vector3.Lerp(a, b, t), Vector3.Normalize(Vector3.Lerp(Angle(-10, 6), Angle(-4, 2), t)));
            }
            case AttackDir.Overhead:
            {
                float up = MathHelper.Lerp(122, -42, t);
                float a = MathHelper.ToRadians(MathHelper.Lerp(64, -48, t));
                return (new Vector3(MathHelper.Lerp(0.14f, 0.02f, t), -0.11f + MathF.Sin(a) * 0.27f, 0.15f + MathF.Cos(a) * 0.31f), Angle(MathHelper.Lerp(8, -12, t), up));
            }
            default:
            {
                // True mirror-matched Left and Right horizontal cuts: centered around X=0, passing cleanly through yaw=0 at t=0.5,
                // and staying strictly inside real human arm length from windup (t=0) through follow-through (t=1) with zero clamp distortion.
                float s = swing == AttackDir.Left ? -1 : 1;
                float yaw = MathHelper.Lerp(82, -82, t) * s;
                float up = MathHelper.Lerp(40, 12, Math.Clamp(t * 1.15f, 0, 1)) - MathF.Max(0, t - 0.70f) * 14;
                float reach = MathHelper.ToRadians(MathHelper.Lerp(48, -48, t) * s);
                var pivot = new Vector3(0.00f, MathHelper.Lerp(-0.09f, -0.14f, t), 0.13f);
                return (pivot + new Vector3(MathF.Sin(reach) * 0.31f, MathF.Sin(t * MathF.PI) * 0.035f, MathF.Cos(reach) * 0.30f), Angle(yaw, up));
            }
        }
    }

    /// The edge leads the way the blade travels.
    static Vector3 EdgeOn(AttackDir swing, float t, bool two)
    {
        if (swing == AttackDir.Thrust) return Vector3.UnitY;
        var d = Path(swing, t + 0.04f, two).Dir - Path(swing, t - 0.04f, two).Dir;
        return d.LengthSquared() < 1e-6f ? Vector3.UnitY : Vector3.Normalize(d);
    }

    public void Step(Unit u, Scene s)
    {
        float dt = Math.Clamp(s.Dt, 0.0001f, 0.05f);
        clock += dt;
        var grip = Look.GripOf(u.Type.Look.Weapon);
        bool ranged = grip is Grip.Bow or Grip.Crossbow or Grip.Thrown;
        bool two = grip is Grip.Two or Grip.Pole or Grip.Lance && !s.Shield;
        if (weapon != u.Type.Look.Weapon) { weapon = u.Type.Look.Weapon; Raised = 0; Blood = 0; }
        Raised = MathF.Min(1, Raised + dt / 0.34f);
        Blood = MathF.Max(0, Blood - dt * (0.006f + 0.05f * s.Rain));

        // ---- what he does now ----
        var (hand, dir) = Ready(grip, two, s.Aim, s.Shield);
        var edge = s.Aim == AttackDir.Left && grip is Grip.One or Grip.Two ? new Vector3(0.45f, 0.1f, 0.88f)
            : s.Aim == AttackDir.Overhead && grip is Grip.One or Grip.Two ? new Vector3(-0.2f, -0.6f, 0.78f)
            : new Vector3(-0.35f, 0.1f, 0.9f);
        var offHand = u.Mounted ? new Vector3(-0.14f, -0.24f, 0.38f) : new Vector3(-0.28f, -0.44f, 0.24f);
        var shield = new Vector3(62, 16, -16);
        if (s.Shield) offHand = new Vector3(-0.33f, -0.30f, 0.38f);
        float arrive = 0.20f, draw = 0;
        int phase = grip is Grip.One or Grip.Two ? 80 + (int)s.Aim : 0;
        Loaded = !ranged || u.Ammo > 0 && u.Cooldown < (grip == Grip.Bow ? 0.45f : 0.12f) && u.Action != UnitAction.Recover; // a bow's arrow is in sight from when the hand brings it up from the quiver
        bool blow = !ranged && (u.Charging || u.Action is UnitAction.Windup or UnitAction.Active or UnitAction.Recover);
        float bash = s.Time - u.BashedAt;

        if (!blow && u.Action == UnitAction.None && s.Salute != SaluteKind.None && s.SaluteT > 0f)
        {
            // Commanding physical salute within real arm reach: forward point (natural wrist angle), skyward hoist, or raised halt.
            float sk = s.SaluteT < 0.25f ? Ease.Out(s.SaluteT / 0.25f) : s.SaluteT > 0.72f ? 1f - Ease.InOut((s.SaluteT - 0.72f) / 0.28f) : 1f;
            if (s.Salute == SaluteKind.PointForward && !ranged)
            {
                hand = Vector3.Lerp(hand, new Vector3(0.19f, -0.11f, 0.43f), sk);
                dir = Vector3.Normalize(Vector3.Lerp(dir, Angle(-10, 32), sk));
                edge = Vector3.UnitY;
                arrive = 0.08f; phase = 71;
            }
            else if (s.Salute == SaluteKind.HoistSword && !ranged)
            {
                hand = Vector3.Lerp(hand, new Vector3(0.20f, -0.02f, 0.38f), sk);
                dir = Vector3.Normalize(Vector3.Lerp(dir, Angle(6, 76), sk));
                edge = Vector3.UnitX;
                arrive = 0.09f; phase = 72;
            }
            else
            {
                offHand = Vector3.Lerp(offHand, s.Shield ? new Vector3(-0.18f, -0.11f, 0.44f) : new Vector3(-0.16f, -0.09f, 0.41f), sk);
                if (s.Shield) shield = Vector3.Lerp(shield, new Vector3(12, -8, 6), sk);
                arrive = 0.09f; phase = 73;
            }
        }
        else if (u.Action == UnitAction.Stagger) { hand += new Vector3(0.05f, -0.09f, -0.05f); dir = Vector3.Normalize(dir + new Vector3(0.5f, -0.1f, -0.1f)); offHand += new Vector3(-0.07f, -0.05f, 0); shield += new Vector3(14, 10, -16); arrive = 0.10f; phase = 1; }
        else if (bash is >= 0 and < 0.26f)
        {
            float k = Ease.Out(bash / 0.07f) * (1 - Ease.InOut((bash - 0.12f) / 0.14f));
            if (s.Shield) { offHand = Vector3.Lerp(offHand, new Vector3(-0.06f, -0.13f, 0.48f), k); shield = Vector3.Lerp(shield, new Vector3(6, 0, 4), k); }
            else { hand = Vector3.Lerp(hand, new Vector3(0.10f, -0.14f, 0.46f), k); dir = Vector3.Normalize(Vector3.Lerp(dir, Angle(-68, 24), k)); }
            arrive = 0.04f; phase = 2;
        }
        else if (u.CouchBlend > 0.02f && grip is Grip.Lance or Grip.Pole && u.Mounted)
        {
            float k = MathHelper.SmoothStep(0, 1, u.CouchBlend);
            float aimOff = MathHelper.WrapAngle(s.Yaw - u.Heading);
            float lanceYaw = Math.Clamp(aimOff, -Battle.MountCouchReach, Battle.MountCouchReach);
            float diffDeg = MathHelper.ToDegrees(lanceYaw - aimOff);
            hand = Vector3.Lerp(hand, new Vector3(0.23f, -0.18f, 0.28f), k);
            dir = Vector3.Normalize(Vector3.Lerp(dir, Angle(-4 + diffDeg, -1), k));
            // Subtle tactile lance tremor at full gallop as the shaft vibrates under the arm
            float gallop = Math.Clamp((MathF.Abs(u.Speed) - 6f) / 6f, 0f, 1f) * k;
            if (gallop > 0.05f)
                hand += new Vector3(MathF.Sin(clock * 31f) * 0.0045f, MathF.Cos(clock * 23f) * 0.0055f, 0f) * gallop;
            edge = Vector3.UnitY;
            phase = 3;
        }
        else if (ranged) (phase, arrive, draw) = Shot(u, grip, ref hand, ref dir, ref offHand);
        else if (u.Action == UnitAction.Block)
        {
            phase = 10 + (int)u.GuardDir;
            arrive = 0.10f;
            if (s.Shield)
            {
                (offHand, shield) = u.GuardDir switch
                {
                    AttackDir.Overhead => (new Vector3(-0.14f, 0.02f, 0.41f), new Vector3(6, -28, 6)),
                    AttackDir.Thrust => (new Vector3(-0.07f, -0.22f, 0.41f), new Vector3(4, 12, 0)),
                    AttackDir.Left => (new Vector3(-0.22f, -0.14f, 0.38f), new Vector3(-18, -4, 10)),
                    _ => (new Vector3(0.03f, -0.14f, 0.40f), new Vector3(24, -4, -10)),
                };
                hand = new Vector3(0.28f, -0.20f, 0.31f); dir = Angle(12, 60); // cocked back, ready to answer
            }
            else (hand, dir) = u.GuardDir switch
            {
                // KCD-style visceral cross-face blade parries: steel & gauntlets visibly intercept blows before your eyes.
                AttackDir.Overhead => (new Vector3(0.20f, 0.03f, 0.35f), Angle(-84, 10)),
                AttackDir.Thrust => (new Vector3(0.18f, -0.16f, 0.36f), Angle(-76, -10)),
                AttackDir.Left => (new Vector3(-0.13f, -0.15f, 0.36f), Angle(-22, 62)),
                _ => (new Vector3(0.20f, -0.15f, 0.36f), Angle(18, 62)),
            };
            edge = Vector3.UnitZ;
        }
        else if (blow)
        {
            phase = 20 + (int)u.Swing;
            if (u.Action == UnitAction.Active)
            {
                float t = MathHelper.Lerp(u.SwingProgress, Motion.Strike(u), 0.4f);
                (hand, dir) = Path(u.Swing, t, two); edge = EdgeOn(u.Swing, t, two);
                arrive = 0.045f; phase += 10;
            }
            else if (u.Action == UnitAction.Recover)
            {
                float r = Motion.Recovered(u);
                if (u.Bounced) { (hand, dir) = Path(u.Swing, 0.22f, two); edge = EdgeOn(u.Swing, 0.22f, two); arrive = 0.12f; phase += 30; }
                else if (r < 0.34f) { float t = 1 + 0.10f * Ease.Out(r / 0.34f); (hand, dir) = Path(u.Swing, t, two); edge = EdgeOn(u.Swing, t, two); arrive = 0.05f; phase += 20; }
                else { arrive = 0.30f; phase = 60; }
            }
            else
            {
                (hand, dir) = Path(u.Swing, 0, two); edge = EdgeOn(u.Swing, 0.02f, two);
                float strain = u.Charging ? u.Charge : 0;
                hand += new Vector3(MathF.Sin(clock * 47), MathF.Sin(clock * 39 + 1), 0) * (0.004f * MathF.Max(0, strain - 0.6f)) + new Vector3(0, 0.01f, -0.04f) * strain;
                arrive = u.Action == UnitAction.Windup ? Math.Clamp(u.WindupDuration * 0.75f, 0.06f, 0.2f) : 0.19f;
            }
            if (s.Shield) { offHand += new Vector3(-0.03f, -0.02f, -0.04f); shield.X += 8; }
        }
        Draw = draw;

        // ---- stride ----
        float speed = u.Mounted ? MathF.Abs(u.Speed) : u.Vel.Length();
        float cycle = u.DrawCycle * MathF.Tau, ease = 1 - MathF.Exp(-9 * dt);
        bool free = u.Action == UnitAction.None && !u.Charging && !(ranged && draw > 0) && u.CouchBlend < 0.1f;
        float stride = Math.Clamp(speed / (u.Mounted ? 9f : 4f), 0, 1);
        run += ((free ? Math.Clamp((speed - (u.Mounted ? 8 : 4.6f)) / (u.Mounted ? 5 : 1.8f), 0, 1) : 0) - run) * ease;
        if (!ranged && run > 0.01f)
        {
            // Running: the point drops and the arms pump.
            float pump = MathF.Sin(cycle) * run;
            hand += new Vector3(-0.03f, -0.03f + 0.018f * pump, 0.02f + 0.05f * pump) * (u.Mounted ? run * 0.4f : run);
            if (grip == Grip.One || grip == Grip.Two) dir = Vector3.Normalize(Vector3.Lerp(dir, Angle(-38, 34), run * (u.Mounted ? 0.2f : 0.6f)));
            if (!u.Mounted) offHand += new Vector3(0, -0.018f * pump, -0.05f * pump) * run;
        }

        // ---- carried over a change ----
        int now = HashCode.Combine(phase, u.Mounted, grip, s.Shield);
        Put(0, hand); Put(3, dir); Put(6, edge); Put(9, offHand); Put(12, shield);
        bool changed = known && now != key;
        if (changed || !known) { key = now; omega = 4.7f / MathF.Max(0.02f, arrive); }
        for (int i = 0; i < Channels; i++)
        {
            if (!known) { off[i] = rate[i] = 0; }
            else
            {
                if (changed) { off[i] = shown[i] - want[i]; rate[i] = 0; }
                float e = MathF.Exp(-omega * dt), b = rate[i] + omega * off[i];
                off[i] = (off[i] + b * dt) * e;
                rate[i] = (rate[i] - omega * b * dt) * e;
            }
            shown[i] = want[i] + off[i];
        }
        known = true;
        Hand = Get(0); Dir = Safe(Get(3), dir); Edge = Safe(Get(6), edge); Off = Get(9); Shield = Get(12);

        Weight(u, s, dt, cycle, stride, ease);
        if (two && !ranged)
        {
            float along = MathF.Max(0.16f, s.OffHand);
            Off = Hand + Dir * (s.OffHandForward ? along : -along);
        }
    }

    /// Living medieval directional guard stances (KCD-style): sword & 2H grips shift smoothly between Right, Left,
    /// Overhead (Vom Tag) and Thrust (Pflug) guards as you aim, all within real bent-elbow arm reach.
    static (Vector3, Vector3) Ready(Grip grip, bool two, AttackDir aim = AttackDir.Right, bool shield = false)
    {
        if (grip == Grip.Two && two)
            return aim switch
            {
                AttackDir.Left => (new Vector3(-0.12f, -0.17f, 0.42f), Angle(32, 46)),
                AttackDir.Overhead => (new Vector3(0.18f, -0.02f, 0.38f), Angle(-38, 36)),
                AttackDir.Thrust => (new Vector3(0.13f, -0.20f, 0.41f), Angle(-12, 16)),
                _ => (new Vector3(0.21f, -0.17f, 0.45f), Angle(10, 48)),
            };
        if (grip == Grip.One)
            return aim switch
            {
                AttackDir.Left => (new Vector3(shield ? 0.08f : -0.10f, -0.19f, 0.40f), Angle(shield ? 22 : 34, 48)),
                AttackDir.Overhead => (new Vector3(0.22f, -0.04f, 0.37f), Angle(-28, 42)),
                AttackDir.Thrust => (new Vector3(0.18f, -0.20f, 0.40f), Angle(-10, 16)),
                _ => (new Vector3(0.26f, -0.20f, 0.42f), Angle(-4, 52)),
            };
        return grip switch
        {
            Grip.Lance => (new Vector3(0.27f, -0.20f, 0.34f), Angle(8, 68)),
            Grip.Pole => (new Vector3(0.24f, -0.21f, 0.16f), Angle(-14, 13)),
            Grip.Bow => (new Vector3(-0.08f, -0.29f, 0.28f), Angle(-16, 10)),
            Grip.Crossbow => (new Vector3(0.18f, -0.20f, 0.26f), Angle(-10, 4)),
            Grip.Thrown => (new Vector3(0.24f, -0.15f, 0.40f), Angle(-8, 16)),
            _ => (new Vector3(0.26f, -0.20f, 0.42f), Angle(-4, 52)),
        };
    }

    /// Bow, crossbow and javelin: KCD2-style sight-down-the-arrow-shaft archery (bow low/horizontal at rest, rising dead
    /// vertical at full draw with the right string hand tucked back under the right eye/jaw), plus grounded crossbow & javelin.
    (int Phase, float Arrive, float Draw) Shot(Unit u, Grip grip, ref Vector3 hand, ref Vector3 dir, ref Vector3 offHand)
    {
        float pull = u.Charging && u.Ammo > 0 ? u.Charge : 0;
        float wait = u.Cooldown;
        if (grip == Grip.Bow)
        {
            // At rest: bow drops low and tilted horizontal so the view is wide open.
            // On draw: left armored arm drives straight out from bottom-left to hold the bow vertical just right of center,
            // while the right draw hand pulls back beneath the right cheekbone so you sight straight down the arrow shaft.
            Vector3 rest = new(-0.12f, -0.30f, 0.42f), aim = new(0.016f, -0.064f, 0.56f), anchor = new(0.052f, -0.080f, 0.08f);
            Vector3 onString = new(0.030f, 0.006f, -0.14f);
            if (pull > 0)
            {
                float raise = Ease.InOut(Math.Clamp(pull / 0.34f, 0f, 1f)), back = Ease.Out(Math.Clamp((pull - 0.08f) / 0.92f, 0f, 1f));
                offHand = Vector3.Lerp(rest, aim, raise) + new Vector3(0, 0.014f * MathF.Sin(raise * MathF.PI), 0);
                Cant = MathHelper.Lerp(1.12f, 0.035f, raise);
                float shake = MathF.Max(0, pull - 0.94f) * 0.042f; // tremble held past the sweet spot
                offHand += new Vector3(MathF.Sin(clock * 29), MathF.Sin(clock * 35), 0) * shake;
                hand = Vector3.Lerp(offHand + onString, anchor, back);
                return (50, 0.065f, pull);
            }
            if (u.Action == UnitAction.Recover && wait > 0.10f)
            {
                // Crisp release kick: bow arm rebounds slightly up-left before dipping to nock, string hand opens back.
                offHand = aim + new Vector3(-0.025f, 0.018f, -0.02f);
                hand = new Vector3(0.16f, -0.09f, 0.06f);
                Cant = 0.24f;
                return (51, 0.05f, 0);
            }
            if (wait > 0.05f || u.Ammo <= 0)
            {
                offHand = rest + new Vector3(-0.02f, -0.02f, -0.02f);
                Cant = 1.08f;
                float fetch = u.Ammo > 0 ? Ease.InOut(Math.Clamp((0.75f - wait) / 0.6f, 0f, 1f)) : 0;
                var quiver = new Vector3(0.26f, -0.40f, 0.10f);
                hand = fetch < 0.5f ? Vector3.Lerp(new Vector3(0.18f, -0.22f, 0.18f), quiver, fetch * 2) : Vector3.Lerp(quiver, offHand + onString, (fetch - 0.5f) * 2);
                return (52 + (fetch < 0.5f ? 0 : 1), 0.10f, 0);
            }
            offHand = rest + new Vector3(0, 0.005f * MathF.Sin(clock * 1.7f), 0); // subtle breathing at low ready
            hand = offHand + onString;
            Cant = 1.12f;
            return (54, 0.14f, 0);
        }
        if (grip == Grip.Crossbow)
        {
            if (wait > 0.25f)
            {
                // Spanning: the prod dips down in front while the left hand hauls the cord back in two pulls.
                float pulls = MathF.Abs(MathF.Sin(clock * 4.2f));
                hand = new Vector3(0.16f, -0.22f - 0.03f * pulls, 0.28f); dir = Angle(-16, -10);
                offHand = hand + dir * (0.30f - 0.18f * pulls) + new Vector3(0, 0.05f, 0);
                return (43, 0.16f, 0);
            }
            hand = Vector3.Lerp(hand, new Vector3(0.10f, -0.125f, 0.24f), Ease.InOut(pull));
            dir = Vector3.Normalize(Vector3.Lerp(dir, Angle(-2, 1), Ease.InOut(pull)));
            offHand = hand + dir * 0.24f + new Vector3(0, -0.022f, 0);
            return (44, 0.12f, pull);
        }
        if (wait > 0.16f || u.Ammo <= 0)
        {
            bool just = wait > 0 && u.Action == UnitAction.Recover;
            hand = just ? new Vector3(0.08f, -0.14f, 0.44f) : new Vector3(0.28f, -0.38f, 0.16f);
            dir = Angle(-4, just ? -18 : 66);
            return (just ? 45 : 46, just ? 0.05f : 0.18f, 0);
        }
        hand = Vector3.Lerp(hand, new Vector3(0.26f, -0.05f, 0.28f), Ease.Out(pull));
        dir = Vector3.Normalize(Vector3.Lerp(dir, Angle(-8, 8), Ease.Out(pull)));
        return (47, 0.14f, pull);
    }

    /// The weight of it all: the hands trail the eye, rise and fall with the stride, and recoil; the head goes with them.
    void Weight(Unit u, Scene s, float dt, float cycle, float stride, float ease)
    {
        float mass = ImmersionState.WeaponWeight(u.Type.Look.Weapon);
        float dy = MathHelper.WrapAngle(s.Yaw - lastYaw), dp = s.Pitch - lastPitch;
        lastYaw = s.Yaw; lastPitch = s.Pitch;
        if (MathF.Abs(dy) > 0.6f) dy = dp = 0; // set there, not turned
        var lag = new Vector2(Math.Clamp(-dy / dt * (1.45f * mass), -8.5f, 8.5f), Math.Clamp(-dp / dt * (1.45f * mass), -7.2f, 7.2f));
        float swayW = MathHelper.Lerp(17.5f, 11.8f, Math.Clamp((mass - 0.7f) / 0.8f, 0f, 1f));
        Spring(ref sway, ref swayVel, lag, swayW, 0.72f, dt);
        Spring(ref kick, ref kickVel, Vector3.Zero, 19, 0.5f, dt);
        Spring(ref turnKick, ref turnVel, Vector3.Zero, 17, 0.6f, dt);
        kick = Limit(kick, 0.18f); turnKick = Limit(turnKick, 10.5f);

        var right = new Vector2(-MathF.Sin(s.Yaw), MathF.Cos(s.Yaw));
        float side = u.Mounted ? Math.Clamp(s.Steer * stride, -1f, 1f) : Math.Clamp(Vector2.Dot(u.Vel, right) / 4, -1, 1);
        strafe += (side - strafe) * ease;

        float spent = 1f - Math.Clamp(u.Stamina / 100f, 0f, 1f);
        float bowSteady = Look.GripOf(u.Type.Look.Weapon) == Grip.Bow && u.Charging && u.Charge is > 0.25f and < 0.94f ? 0.28f : 1f;
        float breathRate = MathHelper.Lerp(1.7f, 3.6f, spent * spent);
        float breath = MathF.Sin(clock * breathRate) * 0.0055f * (1f + 1.8f * spent) * bowSteady;
        // Tremor on a battered shield raised in block (< 35% durability)
        if (s.Shield && u.Action == UnitAction.Block && u.ShieldMaxHp > 0f && u.ShieldHp < u.ShieldMaxHp * 0.35f)
            Off += new Vector3(MathF.Sin(clock * 43f), MathF.Cos(clock * 37f), 0f) * 0.0045f;
        var move = new Vector3(MathF.Sin(cycle) * 0.011f, -MathF.Abs(MathF.Sin(cycle)) * 0.014f, 0) * stride;
        if (u.Mounted) move = new Vector3(MathF.Sin(cycle) * 0.006f, MathF.Sin(cycle - 0.9f) * 0.022f, 0) * stride;
        move += new Vector3(0, breath + s.LandDip * 0.35f, 0) + kick + new Vector3(-strafe * 0.014f, 0, 0);
        float drop = (1 - Ease.Out(Raised));
        move.Y -= 0.46f * drop;
        Vector3 Turned(Vector3 v) => RotZ(RotY(RotX(v, sway.Y + drop * 24), sway.X), -strafe * (u.Mounted ? 3.2f : 2.2f));
        Hand = Turned(Hand) + move; Off = Turned(Off) + move;
        if (u.Mounted && !s.Shield) Off += new Vector3(strafe * 0.026f, -MathF.Abs(strafe) * 0.012f, 0f); // rein hand pulls gently with horse steering
        Dir = Vector3.Normalize(RotZ(Turned(Dir), sway.X * 0.6f)); Edge = Turned(Edge);

        float k = s.HeadBob;
        Bob = u.Mounted
            ? new Vector3(MathF.Sin(cycle) * 0.009f, MathF.Sin(cycle - 0.35f) * 0.054f, 0) * (stride * stride * k)
            : new Vector3(MathF.Sin(cycle) * 0.017f, -MathF.Cos(cycle * 2) * 0.018f, 0) * (stride * (0.6f + 0.65f * run) * k);
        Bob.Y += breath * (0.65f + 0.6f * spent) * k + s.LandDip * (0.55f + 0.45f * k) - (u.DodgeTimer > 0 ? MathF.Sin(u.DodgeTimer / 0.22f * MathF.PI) * 0.11f * k : 0);
        float rock = u.Mounted ? MathF.Sin(cycle - 0.55f) * 1.05f * stride * stride * k : 0;
        float lean = u.Action == UnitAction.Active ? MathF.Sin(u.SwingProgress * MathF.PI) : 0;
        float wScale = MathHelper.Lerp(0.90f, 1.42f, Math.Clamp((mass - 0.7f) / 0.8f, 0f, 1f));
        // Physical KCD-style body commitment into each cut: yaw & roll drive with the shoulders through the strike.
        var into = u.Swing switch { AttackDir.Left => new Vector2(2.3f, 0.45f), AttackDir.Right => new Vector2(-2.3f, 0.45f), AttackDir.Overhead => new Vector2(0, 2.5f), _ => new Vector2(0, 0.65f) } * wScale;
        Turn = new Vector2(turnKick.X, turnKick.Y + rock) + into * (lean * k);
        float dodge = u.DodgeTimer > 0 ? Vector2.Dot(u.DodgeDir, right) * MathF.Sin(u.DodgeTimer / 0.22f * MathF.PI) * 4.4f : 0;
        float mountBank = u.Mounted ? strafe * 2.4f : strafe * 1.15f;
        Roll = turnKick.Z + (mountBank + dodge + into.X * lean * 1.15f + MathF.Sin(cycle) * 0.34f * stride) * k;
        VisorShift = new Vector2(
            Math.Clamp(-sway.X * 0.0024f - turnKick.X * 0.0018f + Bob.X * 0.18f, -0.024f, 0.024f),
            Math.Clamp(sway.Y * 0.0024f + turnKick.Y * 0.0018f - Bob.Y * 0.22f, -0.024f, 0.024f));
    }

    void Put(int i, Vector3 v) { want[i] = v.X; want[i + 1] = v.Y; want[i + 2] = v.Z; }
    Vector3 Get(int i) => new(shown[i], shown[i + 1], shown[i + 2]);
    static Vector3 Safe(Vector3 v, Vector3 or) => v.LengthSquared() < 0.02f ? Vector3.Normalize(or) : Vector3.Normalize(v);
    static Vector3 Limit(Vector3 v, float most) => v.Length() is var l && l > most ? v * (most / l) : v;

    static void Spring(ref Vector3 x, ref Vector3 v, Vector3 to, float w, float damp, float dt)
    {
        for (int n = dt > 0.02f ? 3 : 1, i = 0; i < n; i++) { v += ((to - x) * (w * w) - v * (2 * damp * w)) * (dt / n); x += v * (dt / n); }
    }

    static void Spring(ref Vector2 x, ref Vector2 v, Vector2 to, float w, float damp, float dt)
    {
        for (int n = dt > 0.02f ? 3 : 1, i = 0; i < n; i++) { v += ((to - x) * (w * w) - v * (2 * damp * w)) * (dt / n); x += v * (dt / n); }
    }

    static Vector3 RotX(Vector3 v, float deg) { float r = MathHelper.ToRadians(deg), c = MathF.Cos(r), s = MathF.Sin(r); return new(v.X, v.Y * c - v.Z * s, v.Y * s + v.Z * c); }
    static Vector3 RotY(Vector3 v, float deg) { float r = MathHelper.ToRadians(deg), c = MathF.Cos(r), s = MathF.Sin(r); return new(v.X * c + v.Z * s, v.Y, -v.X * s + v.Z * c); }
    static Vector3 RotZ(Vector3 v, float deg) { float r = MathHelper.ToRadians(deg), c = MathF.Cos(r), s = MathF.Sin(r); return new(v.X * c - v.Y * s, v.X * s + v.Y * c, v.Z); }
}
