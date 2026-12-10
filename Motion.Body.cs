using Microsoft.Xna.Framework;

namespace Ironfield;

/// A damped spring about zero that overshoots and settles (zeta under 1): the weight in a body.
struct Spring3
{
    public Vector3 At, Rate;

    public void Kick(Vector3 rate) => Rate += rate;

    /// Stepped toward rest at `omega` rad/s, in small slices so a slow frame cannot blow it up.
    public void Step(float dt, float omega, float zeta)
    {
        for (; dt > 1e-6f; dt -= 1 / 120f)
        {
            float h = MathF.Min(dt, 1 / 120f);
            Rate += (At * -(omega * omega) - Rate * (2 * zeta * omega)) * h;
            At += Rate * h;
        }
    }
}

/// What lies on top of a pose (docs/pre-demo/THIRD_PERSON.md): contact jolts, momentum, breath, the shift of weight at rest and
/// the blood on a man. Read from the unit's state alone, so every near man gets it and the sim never knows. Body space:
/// x to his right, y up, z ahead; angles in degrees (pitch forward, roll to his right).
sealed partial class Motion
{
    Spring3 lean, head, hand, offArm, hips, turn;
    float lastFlash, lastStop, lastHp, lastDodge, lastClash, lastHop, phaseBreath;
    bool lastBounced, lastBroken, seenBody;
    Vector2 lastVel, lastRide;
    UnitAction lastAction;

    /// Spine pitch (X) and roll (Z) knocked off the pose, in degrees.
    public Vector3 Lean => lean.At;
    /// Shoulders turned, in degrees.
    public float Twist => turn.At.X;
    /// Head pitch (X) and yaw (Y), in degrees.
    public Vector3 Head => head.At;
    /// How far the weapon hand and the off hand are knocked or carried from their places, and the hips below theirs.
    public Vector3 Hand => hand.At;
    public Vector3 Off => offArm.At;
    public float Dip => hips.At.X;

    /// 0 fresh .. 1 blown.
    public float Tired;
    /// His breath, about -1..1 fresh, deeper and faster the more tired he is.
    public float Breath;
    /// How far he has settled into standing still (0..1), which leg bears him (-1 left .. 1 right), where he glances (degrees).
    public float Still, Weight, Glance;
    /// An idle gesture now and then, eased in and out: the point let drop, the weapon hefted, the shoulders rolled.
    public Vector3 Fidget;
    /// How far the shoulders are rolling in it, degrees.
    public float Shrug;
    /// Blood on him and on his blade (0..1), washed off by time and rain.
    public float Gore, BladeGore;
    /// The rain on the field being drawn (0..1), set by whoever draws it.
    public static float Rain;

    void StepBody(Unit u, float now, float dt, bool cut)
    {
        int seed = u.Index * 131 + 17;
        if (cut || !seenBody)
        {
            lean = head = hand = offArm = hips = turn = default;
            seenBody = true;
            Remember(u);
            phaseBreath = Ease.Hash(seed) * MathF.Tau;
            Still = u.Vel.LengthSquared() < 0.1f ? 1 : 0;
            Rest(u, now, 0, seed);
            return;
        }
        Vector2 f = new(MathF.Cos(u.ViewFacing), MathF.Sin(u.ViewFacing)), r = new(-f.Y, f.X);
        Contact(u, f, r);
        Momentum(u, f, r);
        Rest(u, now, dt, seed);
        lean.Step(dt, 13, 0.42f);
        head.Step(dt, 15, 0.38f);
        hand.Step(dt, 17, 0.5f);
        offArm.Step(dt, 17, 0.55f);
        hips.Step(dt, 12, 0.45f);
        turn.Step(dt, 11, 0.45f);
        float wash = dt * (0.004f + 0.05f * Rain);
        Gore = MathF.Max(0, Gore - wash);
        BladeGore = MathF.Max(0, BladeGore - wash * 1.5f);
        Remember(u);
    }

    void Remember(Unit u)
    {
        lastFlash = u.HitFlash; lastStop = u.HitStop; lastHp = u.Hp; lastDodge = u.DodgeTimer; lastClash = u.ClashedAt;
        lastBounced = u.Bounced; lastBroken = u.GuardBroken; lastVel = u.Vel; lastRide = Vel; lastAction = u.Action; lastHop = Hop;
    }

    static float SideOfSwing(AttackDir d) => d switch { AttackDir.Right => 1, AttackDir.Left => -1, _ => 0 };

    /// Blows given and taken, felt through the body (TP1).
    void Contact(Unit u, Vector2 f, Vector2 r)
    {
        if (u.HitFlash > lastFlash + 0.02f)
        {
            // Struck: thrown the way the blow travels, harder the more it took out of him.
            var go = u.Pos - u.HitFrom;
            if (u.HitFrom == Vector2.Zero || go.LengthSquared() < 1e-4f) go = -f;
            go.Normalize();
            float x = Vector2.Dot(go, r), z = Vector2.Dot(go, f);
            float lost = MathF.Max(0, lastHp - u.Hp) / MathF.Max(1, u.Type.MaxHp);
            float hard = Math.Clamp(0.45f + lost * 3.5f, 0.45f, 1.5f) / MathF.Max(1, u.Type.Size);
            lean.Kick(new Vector3(z * 190, 0, x * 190) * hard);
            head.Kick(new Vector3(z * 330, x * 200, 0) * hard);
            turn.Kick(new Vector3(-x * 170 * hard, 0, 0));
            hand.Kick(new Vector3(x * 1.8f, -0.6f, z * 1.8f) * hard);
            offArm.Kick(new Vector3(x * 1.2f, -0.4f, z * 1.2f) * hard);
            hips.Kick(new Vector3(0.55f * hard, 0, 0));
            if (lost > 0.005f && u.Bled) Gore = MathF.Min(1, Gore + 0.1f + lost);
        }
        if (u.Action == UnitAction.Block && u.HitStop > lastStop + 0.01f)
        {
            // Taken on the guard: the arms are driven in and he rocks on his back foot.
            lean.Kick(new Vector3(-100, 0, 0));
            head.Kick(new Vector3(110, 0, 0));
            hand.Kick(new Vector3(0, -0.5f, -1.5f));
            offArm.Kick(new Vector3(0, -0.4f, -1.9f));
            hips.Kick(new Vector3(0.4f, 0, 0));
        }
        float side = SideOfSwing(u.Swing);
        if (u.Bounced && !lastBounced || u.ClashedAt > lastClash)
        {
            // His own weapon stopped dead and flung back the way it came.
            hand.Kick(new Vector3(side * 2.4f, u.Swing == AttackDir.Overhead ? 2.2f : 0.8f, -2.1f));
            turn.Kick(new Vector3(side * 200, 0, 0));
            lean.Kick(new Vector3(-90, 0, side * 50));
            head.Kick(new Vector3(90, 0, 0));
        }
        if (u.GuardBroken && !lastBroken)
        {
            hand.Kick(new Vector3(2.6f, 1.4f, -1.4f));
            offArm.Kick(new Vector3(-2.6f, 1.0f, -1.2f));
            lean.Kick(new Vector3(-220, 0, 60));
            head.Kick(new Vector3(260, 0, 0));
            hips.Kick(new Vector3(0.8f, 0, 0));
        }
        if (u.Action != lastAction)
        {
            // The weight drops into a blow as it goes, and a bow or crossbow kicks as it looses.
            if (u.Action == UnitAction.Active) { hips.Kick(new Vector3(0.45f, 0, 0)); head.Kick(new Vector3(60, 0, 0)); }
            if (u.Action == UnitAction.Recover && lastAction != UnitAction.Active && u.Type.Ammo > 0)
            {
                offArm.Kick(new Vector3(-0.3f, -0.5f, 0.9f));
                hand.Kick(new Vector3(0.6f, 0.2f, -1.0f));
                lean.Kick(new Vector3(-45, 0, 0));
            }
        }
    }

    /// A flesh cut: the weapon drags against the way it was going and comes out red. Told by whoever knows the blow landed.
    public void Bite(AttackDir swing, bool fatal)
    {
        float k = fatal ? 1.3f : 1, side = SideOfSwing(swing);
        hand.Kick(new Vector3(side * 1.7f, swing == AttackDir.Overhead ? 1.5f : 0, swing == AttackDir.Thrust ? -2.0f : -0.5f) * k);
        turn.Kick(new Vector3(side * 120 * k, 0, 0));
        hips.Kick(new Vector3(0.25f * k, 0, 0));
        BladeGore = MathF.Min(1, BladeGore + (fatal ? 0.4f : 0.18f));
        if (fatal) Gore = MathF.Min(1, Gore + 0.08f);
    }

    /// Starts, stops, dodges and landings (TP2): the body lags what the feet do, overshoots and settles.
    void Momentum(Unit u, Vector2 f, Vector2 r)
    {
        if (u.Mounted)
        {
            // The horse goes from under him: felt along the horse, not where he looks (a rider shooting to the side must not
            // roll with every stride), and from the smoothed pace, not each tick's nudges.
            var ride = Vel - lastRide;
            Vector2 hf = new(MathF.Cos(u.ViewHeading), MathF.Sin(u.ViewHeading)), hr = new(-hf.Y, hf.X);
            if (ride.Length() < 12) lean.Kick(new Vector3(-Vector2.Dot(ride, hf) * 20, 0, -Vector2.Dot(ride, hr) * 14));
        }
        var dv = u.Vel - lastVel;
        if (!u.Mounted && dv.Length() < 12)
        {
            float x = Vector2.Dot(dv, r), z = Vector2.Dot(dv, f);
            lean.Kick(new Vector3(z * 24, 0, x * 24)); // driving off he leans into it; checking, he rocks back over his heels
            head.Kick(new Vector3(-z * 16, 0, 0));
            hand.Kick(new Vector3(-x, 0, -z) * 0.16f);
            hips.Kick(new Vector3(MathF.Min(0.5f, dv.Length() * 0.09f), 0, 0));
        }
        if (lastDodge > 0 && u.DodgeTimer <= 0) { hips.Kick(new Vector3(1.0f, 0, 0)); lean.Kick(new Vector3(80, 0, 0)); }
        if (lastHop > 0.03f && Hop <= 0) { hips.Kick(new Vector3(1.4f, 0, 0)); lean.Kick(new Vector3(120, 0, 0)); }
    }

    /// Breath, and at rest the shift from leg to leg and the look about.
    void Rest(Unit u, float now, float dt, int seed)
    {
        float spent = Math.Clamp((75 - u.Stamina) / 65, 0, 1);
        Tired = dt == 0 ? spent : Tired + (spent - Tired) * (1 - MathF.Exp(-dt * 1.5f));
        phaseBreath += dt * MathHelper.Lerp(1.7f, 4.6f, Tired);
        Breath = MathF.Sin(phaseBreath) * (1 + Tired * 1.4f);
        bool still = u.Vel.Length() < 0.35f && u.Action == UnitAction.None && !u.Mounted;
        Still += ((still ? 1 : 0) - Still) * (1 - MathF.Exp(-dt * (still ? 2.5f : 12)));
        // A new leg every few seconds, each man in his own time; the change itself takes under a second.
        float period = 3.6f + 2.2f * Ease.Hash(seed + 5), t = now / period + Ease.Hash(seed + 9) * 20;
        int slot = (int)MathF.Floor(t);
        float Leg(int s) => ((s & 1) == 0 ? 1 : -1) * (0.55f + 0.45f * Ease.Hash(seed + s * 71));
        Weight = MathHelper.Lerp(Leg(slot - 1), Leg(slot), Ease.InOut(Math.Clamp((t - slot) * period / 0.9f, 0, 1)));
        float g = now / 2.9f + Ease.Hash(seed + 13) * 30;
        int look = (int)MathF.Floor(g);
        float Look(int s) => Ease.Hash(seed + s * 53) < 0.5f ? 0 : (Ease.Hash(seed + s * 97) - 0.5f) * 70;
        Glance = MathHelper.Lerp(Look(look - 1), Look(look), Ease.InOut(Math.Clamp((g - look) * 2.9f / 0.5f, 0, 1))) * (u.EnemyDist > 8 ? 1 : 0.2f);
        Gesture(u, now, seed);
    }

    void Gesture(Unit u, float now, int seed)
    {
        const float Every = 5.5f, Lasts = 2.4f;
        float t = now / Every + Ease.Hash(seed + 21) * 10;
        int slot = (int)MathF.Floor(t);
        float s = (t - slot) * Every;
        float w = u.EnemyDist > 10 && s < Lasts ? Ease.InOut(Math.Clamp(MathF.Min(s, Lasts - s) / 0.7f, 0, 1)) * Still : 0;
        int kind = (int)(Ease.Hash(seed + slot * 41) * 3);
        Fidget = w * kind switch
        {
            0 => new Vector3(0.05f, -0.13f, -0.05f),                                  // the point let drop
            1 => new Vector3(-0.06f, 0.10f + 0.04f * MathF.Sin(s * 7), 0.04f),        // hefted, finding the grip again
            _ => Vector3.Zero,
        };
        Shrug = kind == 2 ? w * 7 * MathF.Sin(s * 4.2f) : 0;
    }
}
