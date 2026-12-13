using Microsoft.Xna.Framework;

namespace Ironfield;

/// How a drawn body moves between one frame and the next (headless, drawing only: the sim never reads it). Poses are worked out
/// afresh from the sim each frame; this remembers the last one, so a change of action carries on from where the limbs are
/// instead of snapping, the gait follows the ground really covered, and a body thrown by a blow is seen to fly there.
/// Made and stepped by whoever draws the unit first at a new battle time (`Of`); later passes at that time reuse it.
sealed partial class Motion
{
    /// The joints as last drawn alive, in world space (RagdollPool's order), a bit per limb joint found, and when.
    public Vector3[]? Seen;
    public int SeenMask;
    public float SeenAt;
    public const int SeenAll = 0xFFF0; // both shoulders, elbows, hands, hips, knees, feet

    /// How far a person's eyes are shut this moment: 0 open, 1 half, 2 shut. Each blinks every three to six seconds in his own
    /// time, one blink in five a double one; the dead close theirs as they fall (`dead` seconds ago, below 0 = alive).
    public static int Blink(int seed, float now, float dead = -1)
    {
        if (dead >= 0) return dead > 0.35f ? 2 : dead > 0.2f ? 1 : 0;
        if (now <= 0) return 0;
        const float Down = 0.04f, Shut = 0.13f, Up = 0.19f, Again = 0.30f;
        seed &= 0xFFFFF;
        float period = 3.4f + 1.8f * Ease.Hash(seed * 31 + 7), t = now + period * Ease.Hash(seed * 31 + 11);
        int n = (int)(t / period);
        // A little early or late each time, so no man keeps a beat.
        float s = t - n * period - 0.8f * Ease.Hash(seed * 31 + n * 977);
        if (s >= Again && Ease.Hash(seed * 31 + n * 977 + 13) < 0.2f) s -= Again;
        return s < 0 || s >= Up ? 0 : s >= Down && s < Shut ? 2 : 1;
    }

    /// Channels of the drawn pose that are carried over a change (Puppet3D, SkinnedMesh3D).
    public const int Channels = 80;
    /// A jump of the body past this in one step, beyond its own pace, is drawn as a throw; past MaxThrow it was set there.
    const float ThrowFrom = 0.12f, MaxThrow = 4f;

    readonly float[] shown = new float[Channels], off = new float[Channels], rate = new float[Channels];
    readonly bool[] known = new bool[Channels];
    readonly float[] before = new float[Channels];
    float at = float.NaN, dt, omega = 30, thrownTime, thrownLen;
    int key = int.MinValue;
    /// Joints are being shown, and some are still on their way to their pose.
    bool changed, used, moving;
    Vector2 lastPos, throwOff;
    UnitAction action;

    /// The smoothed ground velocity, strides taken (cycles), and how long the present action lasts in all.
    public Vector2 Vel;
    public float Cycle, ActionTime;
    /// The action before this one was the blow itself: Recover follows on from it.
    public bool Followed;

    /// The unit's motion, stepped to `now`.
    public static Motion Of(Unit u, float now)
    {
        var m = u.Motion ??= new Motion();
        if (m.at != now) m.Step(u, now);
        return m;
    }

    void Step(Unit u, float now)
    {
        float gap = now - at;
        at = now;
        bool cut = !(gap > 0 && gap < 0.25f); // first seen, out of sight a while, or the clock went back
        var moved = u.Pos - lastPos;
        lastPos = u.Pos;
        if (cut || moved.Length() > MaxThrow)
        {
            Array.Clear(known); Array.Clear(off); Array.Clear(rate);
            Vel = u.Vel;
            if (float.IsNaN(gap)) Cycle = u.Mounted || u.Type.Look.Beast ? u.Anim : u.Anim * 0.5f;
            throwOff = Vector2.Zero; thrownTime = 0;
            action = u.Action; ActionTime = FullTime(u); Followed = u.Action == UnitAction.Recover;
            key = int.MinValue; dt = 0;
            StepBody(u, now, 0, true);
            return;
        }
        dt = gap;
        var pushed = moved - u.Vel * dt;
        if (pushed.Length() > ThrowFrom + u.Vel.Length() * dt)
        {
            throwOff = Throw - pushed; // where he is seen, as against where he now is
            thrownTime = thrownLen = 0.16f + 0.1f * MathF.Min(1.5f, throwOff.Length());
            moved = u.Vel * dt;
        }
        else thrownTime = MathF.Max(0, thrownTime - dt);
        Vel += (moved / dt - Vel) * (1 - MathF.Exp(-dt * 16));
        Cycle += MathF.Min(Vel.Length(), 16) * dt / Gait.Of(u, Vel.Length()).Length;
        if (u.Action != action)
        {
            Followed = action == UnitAction.Active;
            action = u.Action;
            ActionTime = u.ActionTimer + (u.Action is UnitAction.Recover or UnitAction.Stagger ? dt : 0);
        }
        else if (u.ActionTimer > ActionTime) ActionTime = u.ActionTimer;
        changed = false;
        StepBody(u, now, gap, false);
        if (!used) return;
        Array.Copy(shown, before, Channels);
        if (!moving) return;
        moving = false;
        for (int i = 0; i < Channels; i++)
        {
            float x = off[i], v = rate[i];
            if (x == 0 && v == 0) continue;
            // A critically damped spring back to the pose.
            float e = MathF.Exp(-omega * dt), b = v + omega * x;
            off[i] = (x + b * dt) * e;
            rate[i] = (v - omega * b * dt) * e;
            if (MathF.Abs(off[i]) < 1e-4f && MathF.Abs(rate[i]) < 1e-3f) off[i] = rate[i] = 0;
            else moving = true;
        }
    }

    static float FullTime(Unit u) => MathF.Max(u.ActionTimer, u.Action == UnitAction.Recover ? u.Type.Recover : 0);

    /// Too far off for his joints to be seen: they are forgotten, so that close to he starts from his pose.
    public void Forget()
    {
        if (!used) return;
        used = moving = false;
        Array.Clear(known); Array.Clear(off); Array.Clear(rate);
    }

    /// Tell the kind of pose drawn now; when it changes the body goes over to it in about `time` seconds.
    public void Pose(int pose, float time)
    {
        if (pose == key) return;
        changed = key != int.MinValue;
        key = pose;
        omega = 4.7f / MathF.Max(0.01f, time); // 95% of the way in `time`
    }

    /// A channel's drawn value, given what the pose asks of it.
    public float Show(int i, float want)
    {
        if (!known[i]) { known[i] = true; off[i] = rate[i] = 0; }
        else if (changed) { off[i] = (before[i] - want) * (1 + omega * dt) * MathF.Exp(-omega * dt); rate[i] = -omega * omega * dt * (before[i] - want) * MathF.Exp(-omega * dt); moving = true; } // a step of the spring: he never stands frozen for a frame
        used = true;
        return shown[i] = want + off[i];
    }

    public Vector3 Show(int i, Vector3 v) => new(Show(i, v.X), Show(i + 1, v.Y), Show(i + 2, v.Z));

    /// A channel as last drawn, and as its pose alone would have it (for tests).
    internal float Shown(int i) => shown[i];
    internal float Wanted(int i) => shown[i] - off[i];

    /// Where a thrown body is still seen from its place, and how high it has been lifted.
    public Vector2 Throw => thrownTime <= 0 ? Vector2.Zero : throwOff * Ease.In(thrownTime / thrownLen);
    public float Hop => thrownTime <= 0 ? 0 : MathF.Sin(thrownTime / thrownLen * MathF.PI) * MathF.Max(0, throwOff.Length() - 0.5f) * 0.4f;

    /// A pose's arrival: how long the body takes to go over to an action. A blow and a guard must be there when the sim's are.
    public static float Arrive(Unit u) => u.Dead ? 0.16f : u.Action switch
    {
        UnitAction.Active => 0.03f,
        UnitAction.Recover => 0.06f,
        UnitAction.Block => 0.09f,
        UnitAction.Stagger => 0.11f,
        UnitAction.Windup => Math.Clamp(MathF.Min(u.WindupDuration * 0.4f, u.ActionTimer), 0.05f, 0.14f),
        _ => 0.24f,
    };

    // ---- the blow, as the sim times it ----

    public static float Through(Unit u, float total) => Math.Clamp(1 - u.ActionTimer / MathF.Max(0.05f, total), 0, 1);

    /// How far through his recovery (0..1), by how long this one really lasts.
    public static float Recovered(Unit u) => Through(u, u.Motion is { } m && m.action == UnitAction.Recover ? m.ActionTime : u.Type.Recover);

    public static float WoundUp(Unit u) => Through(u, u.WindupDuration > 0 ? u.WindupDuration : u.Type.Windup);

    /// How far along its path the weapon is: it reaches a man straight ahead when the sim's swing does (Battle.SweepActive: a cut
    /// sweeps past centre a little before half way, a chop lands from a fifth, a thrust reaches out to three quarters).
    public static float Strike(Unit u)
    {
        float p = Math.Clamp(u.SwingProgress, 0, 1);
        return Ease.Out(p / (u.Swing switch { AttackDir.Overhead => 0.5f, AttackDir.Thrust => 0.7f, _ => 0.9f }));
    }

    /// Recover that did not come from a blow (a set spear's thrust): the blow is drawn at its start.
    public static bool Replays(Unit u) => u.Action == UnitAction.Recover && !u.IsPlayer && u.Motion is not { Followed: true };

    internal static float WingRate(Unit u) => u.Type.Breed switch { "harpy" => 2.4f, "griffon" => 1.8f, _ => 1.7f };

    /// Whole strides close to a second, or one beat in flight.
    internal static float LoopSpan(Unit u)
    {
        if (u.Altitude > 0) return 1 / WingRate(u);
        float stride = Gait.Of(u, u.Speed).Length / u.Speed;
        return stride * Math.Max(1, MathF.Round(0.9f / stride));
    }

    /// A beast's blow: how coiled it is, and how far struck out, both unbroken from one action to the next. The strike is full
    /// when the sim lands it, 45% through Active.
    public static (float Wind, float Hit) Blow(Unit u)
    {
        switch (u.Action)
        {
            case UnitAction.Windup: return (Ease.InOut(WoundUp(u) / 0.85f), 0);
            case UnitAction.Active: { float h = Ease.Out(u.SwingProgress / 0.45f); return (1 - h, h); }
            case UnitAction.Recover: return (0, 1 - Ease.InOut((Recovered(u) - 0.15f) / 0.85f));
            default: return (0, 0);
        }
    }
}

/// A body's stride at a speed: half the foot's travel on the ground and the share of the stride it is down (body units), how far
/// it is toward a run (0..1), and the ground one whole stride covers. Length = travel / share, so a planted foot never slides.
readonly record struct Gait(float Half, float Duty, float Run, float Length)
{
    public static Gait Of(Unit u, float speed)
    {
        float size = u.Type.Size;
        if (u.Mounted) return u.Horse!.Beast ? Make(0.2f, 0.34f, 0.6f, 0.32f, 1.5f, 7, speed, 1.5f) : Horse(speed);
        return u.Type.Breed switch
        {
            "wolf" or "hound" or "werewolf" => Make(0.2f, 0.34f, 0.6f, 0.32f, 1.5f, 7, speed, size),
            "boar" => Make(0.16f, 0.28f, 0.58f, 0.34f, 1.5f, 7, speed, size),
            "bear" => Make(0.22f, 0.36f, 0.64f, 0.42f, 1.2f, 6, speed, size),
            "troll" or "ogre" or "giant" or "minotaur" => Make(0.26f, 0.4f, 0.64f, 0.42f, 1, 5, speed, size),
            "whinner" => Make(0.2f, 0.34f, 0.6f, 0.32f, 1.5f, 6, speed, size), // as tools/blender/skinned.py keys them
            "grubber" => Make(0.16f, 0.26f, 0.64f, 0.54f, 1, 3.6f, speed, size),
            "spider" => Make(0.16f, 0.30f, 0.56f, 0.42f, 1, 6, speed, size),
            "basilisk" => Make(0.16f, 0.26f, 0.64f, 0.54f, 1, 5, speed, size),
            "wyvern" or "harpy" => Make(0.18f, 0.28f, 0.62f, 0.5f, 1, 6, speed, size),
            "griffon" => Make(0.22f, 0.36f, 0.6f, 0.34f, 1.5f, 7, speed, size),
            _ => Make(0.32f, 0.42f, 0.62f, 0.31f, 1.6f, 4.6f, speed, size),
        };
    }

    public static Gait Horse(float speed, float scale = 1.25f)
    {
        var g = speed < 4 ? Make(0.34f, 0.36f, 0.56f, 0.34f, 1.6f, 4, speed, scale) : Make(0.36f, 0.42f, 0.34f, 0.24f, 4, 9, speed, scale);
        return g with { Run = Math.Clamp(speed / 9, 0, 1) };
    }

    static Gait Make(float h0, float h1, float d0, float d1, float walk, float run, float speed, float size)
    {
        float k = Ease.InOut((speed - walk) / (run - walk));
        float half = MathHelper.Lerp(h0, h1, k) * Math.Clamp(0.25f + speed * 0.75f, 0.25f, 1), duty = MathHelper.Lerp(d0, d1, k);
        return new(half, duty, k, 2 * half * size / duty);
    }

    /// A foot at a point of the stride: how far ahead of its place and how high off the ground (0..1). Planted, it goes straight
    /// back at the body's pace; then it lifts, folds through and reaches, setting down already moving back.
    public (float Along, float Lift) Foot(float cycle)
    {
        cycle -= MathF.Floor(cycle);
        if (cycle < Duty) return (Half * (1 - 2 * cycle / Duty), 0);
        float k = (cycle - Duty) / (1 - Duty), s = MathF.Sin(k * MathF.PI);
        return (Half * (2 * Ease.InOut(k) - 1 - 0.18f * MathF.Sin(k * MathF.Tau) * (1 - Duty)), s * (0.6f + 0.4f * (1 - k)) / 0.83f);
    }
}
