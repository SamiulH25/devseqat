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
    public bool Loaded = true;
    /// The camera's own motion: metres off the eye, and degrees of yaw, pitch (down) and roll.
    public Vector3 Bob;
    public Vector2 Turn;
    public float Roll;
    /// Blood on the blade (0..1): each man felled or cut adds to it, time and rain take it off.
    public float Blood;
    /// 0 = the hands are out of sight below, 1 = up and ready.
    public float Raised;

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
    public readonly record struct Scene(float Time, float Dt, float Yaw, float Pitch, float HeadBob, float Rain, bool OffHandForward, float OffHand, bool Shield);

    public void Reset() { known = false; key = int.MinValue; Raised = 0; kick = kickVel = turnKick = turnVel = Bob = Vector3.Zero; sway = swayVel = Turn = Vector2.Zero; Roll = strafe = run = 0; weapon = ""; }

    /// A shove on the hands (metres a second) and the head (degrees a second: yaw, pitch, roll).
    public void Jolt(Vector3 hands, Vector3 head) { kickVel += hands; turnVel += head; }

    public static Vector3 Angle(float yawDeg, float upDeg)
    {
        float y = MathHelper.ToRadians(yawDeg), u = MathHelper.ToRadians(upDeg);
        return new(MathF.Sin(y) * MathF.Cos(u), MathF.Sin(u), MathF.Cos(y) * MathF.Cos(u));
    }

    /// A blow's path: t 0 is the coil, 1 struck out, past it the follow through. A cut crosses the middle at a half, as the sim's does.
    public static (Vector3 Hand, Vector3 Dir) Path(AttackDir swing, float t, bool two)
    {
        switch (swing)
        {
            case AttackDir.Thrust:
            {
                var a = two ? new Vector3(0.20f, -0.22f, 0.16f) : new Vector3(0.27f, -0.17f, 0.20f);
                var b = two ? new Vector3(0.08f, -0.14f, 0.50f) : new Vector3(0.07f, -0.11f, 0.58f);
                return (Vector3.Lerp(a, b, t), Vector3.Normalize(Vector3.Lerp(Angle(-9, 8), Angle(-5, 4), t)));
            }
            case AttackDir.Overhead:
            {
                float up = MathHelper.Lerp(118, -38, t);
                float a = MathHelper.ToRadians(MathHelper.Lerp(62, -46, t));
                return (new Vector3(MathHelper.Lerp(0.18f, 0.02f, t), -0.14f + MathF.Sin(a) * 0.30f, 0.16f + MathF.Cos(a) * 0.36f), Angle(MathHelper.Lerp(6, -9, t), up));
            }
            default:
            {
                float s = swing == AttackDir.Left ? -1 : 1;
                float yaw = MathHelper.Lerp(68, -104, t) * s;
                float up = MathHelper.Lerp(56, 6, Math.Clamp(t * 1.25f, 0, 1)) - MathF.Max(0, t - 0.6f) * 26;
                float reach = MathHelper.ToRadians(MathHelper.Lerp(46, -46, t) * s);
                var pivot = new Vector3(0.05f, MathHelper.Lerp(-0.09f, -0.24f, t), 0.16f);
                return (pivot + new Vector3(MathF.Sin(reach) * 0.36f, MathF.Sin(t * MathF.PI) * 0.03f, MathF.Cos(reach) * 0.42f), Angle(yaw, up));
            }
        }
    }

    static (Vector3 Off, Vector3 Turn) GuardShield(AttackDir guard) => guard switch
    {
        AttackDir.Overhead => (new Vector3(-0.15f, 0.07f, 0.48f), new Vector3(6, -30, 6)),
        AttackDir.Thrust => (new Vector3(-0.07f, -0.28f, 0.48f), new Vector3(4, 12, 0)),
        AttackDir.Left => (new Vector3(-0.25f, -0.17f, 0.44f), new Vector3(-18, -4, 10)),
        _ => (new Vector3(0.04f, -0.17f, 0.46f), new Vector3(24, -4, -10)),
    };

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
        var (hand, dir) = Ready(grip, two);
        var edge = new Vector3(-0.35f, 0.1f, 0.9f);
        var offHand = u.Mounted ? new Vector3(-0.13f, -0.30f, 0.42f) : new Vector3(-0.30f, -0.50f, 0.28f);
        var shield = new Vector3(46, 8, -10);
        if (s.Shield) offHand = new Vector3(-0.36f, -0.37f, 0.44f);
        float arrive = 0.26f, draw = 0;
        int phase = 0;
        Loaded = !ranged || u.Ammo > 0 && u.Cooldown < 0.12f && u.Action != UnitAction.Recover;
        bool blow = !ranged && (u.Charging || u.Action is UnitAction.Windup or UnitAction.Active or UnitAction.Recover);
        float bash = s.Time - u.BashedAt;

        bool byPath = u.SwingsPaths && !ranged && u.Action is UnitAction.Windup or UnitAction.Active or UnitAction.Recover or UnitAction.Block;

        if (byPath)
        {
            // The sim's own pose, seen from the eye: lifted a little so a blow at chest height shows, and held far enough out
            // that a drawn-back arm does not fill the view.
            var held = Battle.HeldPose(u).Pose;
            hand = held.Hand - new Vector3(0, 1.50f, 0.02f);
            hand.Y = MathF.Min(hand.Y, 0.02f);
            hand.Z = MathF.Max(hand.Z, 0.26f);
            dir = held.Dir;
            if (u.Action == UnitAction.Block) edge = Vector3.UnitZ;
            else
            {
                var path = Strikes.For(Look.GripOf(Battle.WeaponLook(u)), u.Mounted).Swings[(int)u.Swing];
                var travel = path.At(u.SwingProgress + 0.04f).Dir - path.At(u.SwingProgress - 0.04f).Dir;
                edge = travel.LengthSquared() > 1e-6f ? Vector3.Normalize(travel) : Vector3.UnitY;
                if (s.Shield && u.Action == UnitAction.Windup) offHand = new Vector3(-0.36f, -0.37f, 0.44f);
            }
            if (u.Action == UnitAction.Block && s.Shield) (offHand, shield) = GuardShield(u.GuardDir);
            arrive = u.Action == UnitAction.Active ? 0.02f : 0.07f;
            phase = 40 + (int)u.Action * 4 + (int)(u.Action == UnitAction.Block ? u.GuardDir : u.Swing);
        }
        else if (u.Action == UnitAction.Stagger) { hand += new Vector3(0.06f, -0.10f, -0.06f); dir = Vector3.Normalize(dir + new Vector3(0.5f, -0.1f, -0.1f)); offHand += new Vector3(-0.08f, -0.06f, 0); shield += new Vector3(14, 10, -16); arrive = 0.10f; phase = 1; }
        else if (bash is >= 0 and < 0.26f)
        {
            float k = Ease.Out(bash / 0.07f) * (1 - Ease.InOut((bash - 0.12f) / 0.14f));
            if (s.Shield) { offHand = Vector3.Lerp(offHand, new Vector3(-0.05f, -0.14f, 0.56f), k); shield = Vector3.Lerp(shield, new Vector3(4, 0, 4), k); }
            else { hand = Vector3.Lerp(hand, new Vector3(0.10f, -0.16f, 0.54f), k); dir = Vector3.Normalize(Vector3.Lerp(dir, Angle(-70, 24), k)); }
            arrive = 0.04f; phase = 2;
        }
        else if (u.CouchBlend > 0.02f && grip is Grip.Lance or Grip.Pole && u.Mounted)
        {
            float k = MathHelper.SmoothStep(0, 1, u.CouchBlend);
            hand = Vector3.Lerp(hand, new Vector3(0.22f, -0.22f, 0.28f), k);
            dir = Vector3.Normalize(Vector3.Lerp(dir, Angle(-4, -1), k));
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
                (offHand, shield) = GuardShield(u.GuardDir);
                hand = new Vector3(0.31f, -0.25f, 0.34f); dir = Angle(14, 62); // cocked back, ready to answer
            }
            else (hand, dir) = u.GuardDir switch
            {
                AttackDir.Overhead => (new Vector3(0.24f, 0.07f, 0.44f), Angle(-82, 14)),
                AttackDir.Thrust => (new Vector3(0.24f, -0.20f, 0.44f), Angle(-76, -8)),
                AttackDir.Left => (new Vector3(-0.17f, -0.20f, 0.44f), Angle(-30, 68)),
                _ => (new Vector3(0.24f, -0.20f, 0.44f), Angle(24, 68)),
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
            float along = MathF.Max(0.18f, s.OffHand);
            Off = Hand + Dir * (s.OffHandForward ? along : -along);
        }
    }

    /// Standing ready: low on the right, the point clear of the middle of the view.
    static (Vector3, Vector3) Ready(Grip grip, bool two) => grip switch
    {
        Grip.Lance => (new Vector3(0.34f, -0.34f, 0.36f), Angle(12, 68)),
        Grip.Pole => (new Vector3(0.23f, -0.29f, 0.32f), Angle(-7, 30)),
        Grip.Bow => (new Vector3(0.16f, -0.36f, 0.36f), Angle(-20, 10)),
        Grip.Crossbow => (new Vector3(0.15f, -0.24f, 0.34f), Angle(-8, 6)),
        Grip.Thrown => (new Vector3(0.30f, -0.24f, 0.40f), Angle(4, 46)),
        _ when two => (new Vector3(0.20f, -0.33f, 0.56f), Angle(4, 52)),
        _ => (new Vector3(0.30f, -0.27f, 0.54f), Angle(5, 50)),
    };

    /// Bow, crossbow and javelin: nock or span while he cannot shoot, draw or raise, loose.
    (int Phase, float Arrive, float Draw) Shot(Unit u, Grip grip, ref Vector3 hand, ref Vector3 dir, ref Vector3 offHand)
    {
        float pull = u.Charging && u.Ammo > 0 ? u.Charge : 0;
        float wait = u.Cooldown;
        if (grip == Grip.Bow)
        {
            float raise = Ease.InOut(Math.Clamp(pull * 2.0f, 0f, 1f));
            // KCD2-style bow framing: low & unobtrusive at idle; extends forward from bottom-left to sight straight down the arrow.
            Vector3 idleOff = new(-0.22f, -0.44f, 0.46f);
            Vector3 aimOff  = new(-0.045f, -0.115f, 0.68f);
            offHand = Vector3.Lerp(idleOff, aimOff, raise);
            if (pull > 0)
            {
                float shake = MathF.Max(0, pull - 0.94f) * 0.045f; // subtle overdraw tremor past the sweet spot
                offHand += new Vector3(MathF.Sin(clock * 29), MathF.Sin(clock * 35), 0) * shake;
                // Draw hand starts near the grip/nock and pulls cleanly back to the cheek below/right of the eye.
                Vector3 nockStart = offHand + new Vector3(0.08f, -0.02f, -0.14f);
                Vector3 cheekAnchor = new(0.095f, -0.155f, 0.12f);
                hand = Vector3.Lerp(nockStart, cheekAnchor, Ease.Out(pull));
                return (40, 0.09f, pull);
            }
            if (u.Action == UnitAction.Recover && wait > 0.10f)
            {
                // Crisp release kick: bow dips slightly right/down and settles.
                offHand = new Vector3(-0.01f, -0.16f, 0.66f);
                hand = new Vector3(0.24f, -0.22f, 0.04f);
                return (41, 0.06f, 0);
            }
            if (wait > 0.05f || u.Ammo <= 0)
            {
                // Low bow while nocking the next arrow from the quiver.
                offHand = new Vector3(-0.18f, -0.38f, 0.48f);
                hand = new Vector3(0.32f, -0.46f, 0.14f);
                return (41, 0.14f, 0);
            }
            hand = idleOff + new Vector3(0.10f, -0.04f, -0.12f);
            return (42, 0.16f, 0);
        }
        if (grip == Grip.Crossbow)
        {
            if (wait > 0.25f)
            {
                // Spanning: the prod dips, and the hand hauls back in two pulls.
                float pulls = MathF.Abs(MathF.Sin(clock * 4.2f));
                hand = new Vector3(0.15f, -0.22f - 0.04f * pulls, 0.36f); dir = Angle(-18, -8);
                offHand = hand + dir * (0.40f - 0.26f * pulls) + new Vector3(0, 0.06f, 0);
                return (43, 0.16f, 0);
            }
            hand = Vector3.Lerp(hand, new Vector3(0.07f, -0.145f, 0.30f), Ease.InOut(pull));
            dir = Vector3.Normalize(Vector3.Lerp(dir, Angle(-1, 1), Ease.InOut(pull)));
            offHand = hand + dir * 0.32f + new Vector3(0, -0.03f, 0);
            return (44, 0.12f, pull);
        }
        if (wait > 0.16f || u.Ammo <= 0)
        {
            bool just = wait > 0 && u.Action == UnitAction.Recover;
            hand = just ? new Vector3(0.06f, -0.12f, 0.58f) : new Vector3(0.36f, -0.48f, 0.16f);
            dir = Angle(-4, just ? -20 : 70);
            return (just ? 45 : 46, just ? 0.05f : 0.18f, 0);
        }
        hand = Vector3.Lerp(hand, new Vector3(0.27f, -0.06f, 0.30f), Ease.Out(pull));
        dir = Vector3.Normalize(Vector3.Lerp(dir, Angle(-5, 8), Ease.Out(pull)));
        return (47, 0.14f, pull);
    }

    /// The weight of it all: the hands trail the eye, rise and fall with the stride, and recoil; the head goes with them.
    void Weight(Unit u, Scene s, float dt, float cycle, float stride, float ease)
    {
        float dy = MathHelper.WrapAngle(s.Yaw - lastYaw), dp = s.Pitch - lastPitch;
        lastYaw = s.Yaw; lastPitch = s.Pitch;
        if (MathF.Abs(dy) > 0.6f) dy = dp = 0; // set there, not turned
        var lag = new Vector2(Math.Clamp(-dy / dt * 1.5f, -7, 7), Math.Clamp(-dp / dt * 1.5f, -6, 6));
        Spring(ref sway, ref swayVel, lag, 15, 0.75f, dt);
        Spring(ref kick, ref kickVel, Vector3.Zero, 19, 0.5f, dt);
        Spring(ref turnKick, ref turnVel, Vector3.Zero, 17, 0.6f, dt);
        kick = Limit(kick, 0.16f); turnKick = Limit(turnKick, 9);

        var right = new Vector2(-MathF.Sin(s.Yaw), MathF.Cos(s.Yaw));
        float side = u.Mounted ? 0 : Math.Clamp(Vector2.Dot(u.Vel, right) / 4, -1, 1);
        strafe += (side - strafe) * ease;

        float breath = MathF.Sin(clock * 1.7f) * 0.005f * (1 + 1.4f * (1 - Math.Clamp(u.Stamina / 100, 0, 1)));
        var move = new Vector3(MathF.Sin(cycle) * 0.011f, -MathF.Abs(MathF.Sin(cycle)) * 0.014f, 0) * stride;
        if (u.Mounted) move = new Vector3(MathF.Sin(cycle) * 0.006f, MathF.Sin(cycle - 0.9f) * 0.020f, 0) * stride;
        move += new Vector3(0, breath, 0) + kick + new Vector3(-strafe * 0.012f, 0, 0);
        float drop = (1 - Ease.Out(Raised));
        move.Y -= 0.46f * drop;
        Vector3 Turned(Vector3 v) => RotZ(RotY(RotX(v, sway.Y + drop * 24), sway.X), -strafe * 2.2f);
        Hand = Turned(Hand) + move; Off = Turned(Off) + move;
        Dir = Vector3.Normalize(RotZ(Turned(Dir), sway.X * 0.6f)); Edge = Turned(Edge);

        float k = s.HeadBob;
        Bob = u.Mounted
            ? new Vector3(MathF.Sin(cycle) * 0.008f, MathF.Sin(cycle - 0.35f) * 0.050f, 0) * (stride * stride * k)
            : new Vector3(MathF.Sin(cycle) * 0.016f, -MathF.Cos(cycle * 2) * 0.017f, 0) * (stride * (0.6f + 0.6f * run) * k);
        Bob.Y += breath * 0.5f * k - (u.DodgeTimer > 0 ? MathF.Sin(u.DodgeTimer / 0.22f * MathF.PI) * 0.10f * k : 0);
        float rock = u.Mounted ? MathF.Sin(cycle - 0.55f) * 0.9f * stride * stride * k : 0;
        float lean = u.Action == UnitAction.Active ? MathF.Sin(u.SwingProgress * MathF.PI) : 0;
        var into = u.Swing switch { AttackDir.Left => new Vector2(1.3f, 0.2f), AttackDir.Right => new Vector2(-1.3f, 0.2f), AttackDir.Overhead => new Vector2(0, 1.5f), _ => new Vector2(0, 0.3f) };
        Turn = new Vector2(turnKick.X, turnKick.Y + rock) + into * (lean * k);
        float dodge = u.DodgeTimer > 0 ? Vector2.Dot(u.DodgeDir, right) * MathF.Sin(u.DodgeTimer / 0.22f * MathF.PI) * 4 : 0;
        Roll = turnKick.Z + (strafe * 0.9f + dodge + into.X * lean * 0.9f + MathF.Sin(cycle) * 0.25f * stride) * k;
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
