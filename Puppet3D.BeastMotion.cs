using Microsoft.Xna.Framework;

namespace Ironfield;

/// What every beast's rig moves by: its blow, its gait, the flinch and stagger of a hit, how it dies. Drawing only.
sealed partial class Puppet3D
{
    /// How coiled and how far struck out it is (0..1), how far down dead, and toward the side it strikes from (+1 its right).
    float bWind, bHit, bDead, bSide, bClock, bStride, bCycle, bTurn;
    /// The ground under a felled brute, and whether its limbs should be laid on it (a flyer dropped from the air is not).
    float bGround;
    bool bPlant;
    Gait bGait;

    /// Stand the beast in its frame, leaning as its gait, its wounds and its death have it.
    void BeastFrame(Unit u, float ground, float leanX = 0, float leanZ = 0, bool biped = false)
    {
        float size = u.Type.Size * Scale, speed = u.Dead ? 0 : u.DrawVel.Length();
        if (motion != null)
            motion.Pose((int)u.Action | (int)u.Swing << 3 | (u.HitFlash > 0 ? 32 : 0) | (u.Dead ? 64 : 0) | (u.Climbing ? 128 : 0), Motion.Arrive(u));
        bGait = Gait.Of(u, speed);
        bCycle = u.DrawCycle;
        bStride = Math.Clamp(speed / 0.8f, 0, 1);
        bSide = u.Swing == AttackDir.Left ? -1 : 1;
        bClock = u.Dead ? u.DiedAt : Now;
        bTurn = MathHelper.WrapAngle(u.Facing - u.ViewFacing);
        var (wind, hit) = u.Dead ? (0, 0) : Motion.Blow(u);
        bWind = Moved(0, wind); bHit = Moved(1, hit);

        // A wound throws it the way the blow went; a stagger holds it there.
        float hurt = u.Dead ? 0 : u.HitFlash > 0 ? u.HitFlash / 0.15f : 0, reel = u.Action == UnitAction.Stagger ? 1 : 0;
        Vector2 f = new(MathF.Cos(u.ViewFacing), MathF.Sin(u.ViewFacing)), r = new(-f.Y, f.X);
        var from = u.Pos - (u.Dead ? u.DiedFrom : u.HitFrom);
        from = from.LengthSquared() > 1e-4f && (u.Dead ? u.DiedFrom : u.HitFrom) != Vector2.Zero ? Vector2.Normalize(from) : -f;
        float jolt = (hurt * 8 + reel * 9) / MathF.Max(1, u.Type.Size * 0.7f);
        float lx = Moved(2, leanX + Vector2.Dot(from, r) * jolt + reel * MathF.Sin(Now * 9 + u.Index) * 3);
        float lz = Moved(3, leanZ + Vector2.Dot(from, f) * jolt);

        bDead = 0;
        bPlant = false;
        float y = ground;
        if (u.Dead)
        {
            // It buckles, goes over and gives once as it strikes the ground; a spider ends on its back, a brute falls like a tree.
            float time = 0.4f + 0.18f * u.Type.Size, t = Now > 0 ? MathF.Max(0, Now - u.DiedAt) : 9;
            bDead = Ease.In(t / time);
            float give = t - time is > 0 and < 0.35f ? MathF.Sin((t - time) / 0.35f * MathF.PI) * 5 : 0;
            bool spider = u.Type.Breed == "spider";
            float over = (spider ? 178 : u.Type.Flying ? 30 : biped ? 90 : 82) * bDead - give;
            float side = Vector2.Dot(from, r) >= 0 ? 1 : -1;
            if (biped) { lx += Vector2.Dot(from, r) * over; lz += Vector2.Dot(from, f) * over; }
            else lx += side * over;
            float rest = u.Type.Breed switch
            {
                "troll" => 0.18f,
                "werewolf" => 0.20f,
                _ => 0.24f,
            };
            y += (spider ? 0.62f : u.Type.Flying ? -0.58f : rest) * size * bDead; // a flyer lies where it dropped, wings out
            // The brutes the camera sees close up settle their limbs onto the ground rather than folding them under the body.
            bGround = ground;
            bPlant = u.Altitude <= 0 && !u.Type.Flying && (u.Type.Breed is "werewolf" or "gargoyle" or "troll" or "golem" or "giant" or "ogre" or "minotaur");
            if (u.Altitude > 0) y -= u.Altitude * Scale * MathF.Min(1, bDead); // shot out of the air, it comes down
        }
        Frame(At(u), u.ViewFacing, y + (motion?.Hop ?? 0), size);
        Lean(lx, lz);
    }

    /// A foot's place in the stride, `phase` strides ahead of the body's: forward of where it stands, and off the ground.
    (float Along, float Up) Step(float phase, float lift)
    {
        var (along, up) = bGait.Foot(bCycle + phase);
        return (along * bStride, up * lift * bStride);
    }

    /// The phase of a four-footed beast's leg (front left, front right, hind left, hind right): a four-beat walk that gathers
    /// into a bounding run, hinds then fores.
    float QuadPhase(int leg)
    {
        ReadOnlySpan<float> walk = stackalloc float[] { 0.25f, 0.75f, 0f, 0.5f }, run = stackalloc float[] { 0.44f, 0.56f, 0f, 0.12f };
        return MathHelper.Lerp(walk[leg], run[leg], bGait.Run);
    }

    /// A two-bone leg from its hip to a foot on the ground; dead, it goes slack and folds. `reach`: lifted off the gait toward a
    /// place of its own (a paw raised to strike) by `k`.
    void BeastLeg(MeshKit3D.Vert[] thigh, MeshKit3D.Vert[] shin, Vector3 hip, Vector3 stand, float phase, float lift, float len, bool kneeFwd,
        byte pat = 0, Vector3 reach = default, float k = 0, float thick = 1)
    {
        var (along, up) = Step(phase, lift);
        var foot = stand + new Vector3(0, up, along);
        foot.Y += Footing(foot);
        if (k > 0) foot = Vector3.Lerp(foot, reach, k);
        if (bDead > 0) foot = Vector3.Lerp(foot, hip + new Vector3(MathF.Sign(hip.X) * 0.04f, -len * (0.76f + 0.12f * MathF.Sign(hip.X)), kneeFwd ? -0.1f : 0.14f), bDead);
        var d = foot - hip;
        if (d.Length() > len * 1.06f) foot = hip + Vector3.Normalize(d) * len * 1.06f;
        if (bDead > 0) foot = Plant(foot); // laid on the ground, not left dangling under the body
        var mid = Joint(hip, foot, len * 0.52f, len * 0.5f, kneeFwd) + new Vector3(MathF.Sign(hip.X) * 0.015f, 0, 0);
        EmitBone(thigh, hip, mid, Vector3.UnitZ, thick, pat);
        EmitBone(shin, mid, foot, Vector3.UnitZ, thick, pat);
    }

    /// A heavy beast's leg in three bones, so it reads as jointed: haunch, shank, foot. A hind leg's knee points forward
    /// and its hock back; a foreleg's elbow points back. `len` is the two upper bones together, longer than they reach.
    void BeastLeg3(MeshKit3D.Vert[] thigh, MeshKit3D.Vert[] shin, MeshKit3D.Vert[] foot, Vector3 hip, Vector3 stand, float phase, float lift, float len, bool hind,
        byte pat = 0, Vector3 reach = default, float k = 0, float ankleSize = 1)
    {
        var (along, up) = Step(phase, lift);
        var paw = stand + new Vector3(0, up, along);
        paw.Y += Footing(paw);
        if (k > 0) paw = Vector3.Lerp(paw, reach, k);
        if (bDead > 0) paw = Vector3.Lerp(paw, hip + new Vector3(MathF.Sign(hip.X) * 0.04f, -len * (0.82f + 0.12f * MathF.Sign(hip.X)), hind ? -0.1f : 0.14f), bDead);
        // The ankle rides above and behind the paw, further back when the foot is off the ground (it curls under).
        var ankle = paw + new Vector3(0, (hind ? 0.22f : 0.17f) * ankleSize, (hind ? -0.14f : -0.04f) * ankleSize - up * 0.7f);
        var d = ankle - hip;
        if (d.Length() > len * 0.99f) { ankle = hip + Vector3.Normalize(d) * len * 0.99f; paw = ankle + new Vector3(0, hind ? -0.22f : -0.17f, hind ? 0.14f : 0.04f) * ankleSize; }
        if (bDead > 0) paw = Plant(paw); // laid on the ground, not left dangling under the body
        var knee = Joint(hip, ankle, len * 0.52f, len * 0.5f, hind) + new Vector3(MathF.Sign(hip.X) * 0.02f, 0, 0);
        EmitBone(thigh, hip, knee, Vector3.UnitZ, 1f, pat);
        EmitBone(shin, knee, ankle, Vector3.UnitZ, 1f, pat);
        EmitBone(foot, ankle, paw, Vector3.UnitZ, 1f, pat);
    }

    /// How much higher (in the frame's own units) the ground is under a foot than under the body, so each is planted on it.
    float Footing(Vector3 local)
    {
        if (Land == null) return 0;
        var at = W(local);
        return Math.Clamp((Land.Height(new Vector2(at.X, at.Z)) - Land.Height(new Vector2(origin.X, origin.Z))) / scale, -0.3f, 0.3f);
    }

    /// Lay a dead brute's limb end on the ground it fell on. The frame is leaned about the feet, so the direction that is world
    /// down in its own space is the tilt direction: push the foot that far along it and the limb rests instead of hanging.
    Vector3 Plant(Vector3 p)
    {
        if (!bPlant || bDead <= 0 || tilt == 0) return p;
        float drop = ((W(p).Y - bGround) / scale - Footing(p) - 0.06f) * bDead;
        return p + new Vector3(tiltSin * tiltX, -tiltCos, tiltSin * tiltZ) * drop;
    }

    /// The bob and the rock of a running body, both 0 at rest: up as it gathers, nose up as the hinds drive.
    (float Bob, float Rock) Bound()
    {
        float a = bCycle * MathF.Tau * (bGait.Run > 0.5f ? 1 : 2);
        float k = bStride * MathF.Abs(bGait.Run - 0.5f) * 2;
        return (MathF.Sin(a - 0.4f) * k, MathF.Sin(a + 0.5f) * k * (0.3f + 0.7f * bGait.Run));
    }

    /// A wing's beat, -1 (down) to 1 (up): the downstroke quicker than the lift, the tip a moment behind the root.
    static float Beat(float phase) => MathF.Sin(phase + 0.45f * MathF.Sin(phase));

    /// A troll goes on its knuckles, and rears up to bring both fists down on a man or to sweep one through a rank.
    void DrawTrollRig(Unit u)
    {
        bool slam = u.Swing is AttackDir.Overhead or AttackDir.Thrust;
        float wind = bWind, hit = bHit, struck = Math.Clamp(hit, 0, 1), breath = MathF.Sin(bClock * 1.6f + u.Index) * 0.012f * (1 - bStride);
        var (bob, rock) = Bound();
        float sway = MathF.Sin(bCycle * MathF.Tau) * bStride;
        float hipY = 0.62f + bob * 0.035f + wind * 0.16f - hit * 0.12f + breath, hipZ = -0.34f - wind * 0.06f + hit * 0.16f;
        for (int sd = -1; sd <= 1; sd += 2)
            BeastLeg(kit.BruteArm, kit.BruteLeg, new Vector3(sd * 0.28f, hipY, hipZ), new Vector3(sd * 0.34f, 0.03f, -0.4f - hit * 0.04f), sd > 0 ? 0 : 0.5f, 0.14f, 0.82f, true, MeshKit3D.PatSmooth);

        float pitch = 48f - wind * (slam ? 44f : 26f) + hit * (slam ? 24f : 16f) - rock * 5f;
        float yaw = (slam ? 0 : bSide * (wind * 28f - hit * 36f)) + sway * 5f;
        Vector3 Turn(Vector3 v) => RotY(RotX(RotZ(v, sway * 5f), pitch), yaw);
        Vector3 tR = Turn(Vector3.UnitX), tU = Turn(Vector3.UnitY), tF = Turn(Vector3.UnitZ);
        var hips = new Vector3(0, hipY - 0.04f, hipZ + 0.04f);
        EmitLocal(kit.TrollBody, hips, tR, tU, tF, 1.06f, 1.02f, 1.04f, MeshKit3D.PatSmooth);
        float nod = -12f - wind * 8f + hit * 22f + rock * 3f + bDead * 20f, look = yaw * 0.4f + Math.Clamp(MathHelper.ToDegrees(bTurn) * 0.35f, -20, 20);
        EmitLocal(kit.TrollHead, hips + tU * 0.96f + tF * 0.50f, RotY(Vector3.UnitX, look), RotY(RotX(Vector3.UnitY, nod), look), RotY(RotX(Vector3.UnitZ, nod), look), 1.02f, 1.02f, 1.02f, MeshKit3D.PatSmooth);

        for (int sd = -1; sd <= 1; sd += 2)
        {
            var sh = hips + tR * (sd * 0.50f) + tU * 0.74f + tF * 0.12f;
            var (along, up) = Step(sd > 0 ? 0.42f : 0.92f, 0.18f);
            var hand = new Vector3(sd * 0.56f, 0.08f + up, 0.54f + along);
            if (slam)
            {
                // Both fists up behind the head, over the top, and into the ground at the foe's feet.
                hand = Vector3.Lerp(hand, sh + new Vector3(sd * 0.08f, 0.78f, -0.28f), wind);
                hand = Vector3.Lerp(hand, new Vector3(sd * 0.24f, 0.12f, 1.12f), struck);
                hand += new Vector3(0, 0.5f, 0.5f) * (4 * wind * struck);
            }
            else if (sd == bSide)
            {
                // One arm drawn wide and back, then swept across in front at a man's height.
                hand = Vector3.Lerp(hand, sh + new Vector3(sd * 0.62f, 0.3f, -0.42f), wind);
                hand = Vector3.Lerp(hand, sh + new Vector3(-sd * 0.78f, -0.4f, 0.62f), struck);
                hand += new Vector3(sd * 0.1f, 0, 0.55f) * (4 * wind * struck);
            }
            if (bDead > 0) hand = Vector3.Lerp(hand, sh + new Vector3(sd * 0.18f, -0.55f, 0.3f), bDead);
            var d = hand - sh;
            if (d.Length() > 1.15f) hand = sh + Vector3.Normalize(d) * 1.15f;
            if (bDead <= 0) hand.Y = MathF.Max(hand.Y, 0.07f);
            if (bDead > 0) hand = Plant(hand);
            var elbow = Vector3.Lerp(sh, hand, 0.48f) + new Vector3(sd * 0.20f, 0.06f, -0.18f);
            EmitBone(kit.BruteArm, sh, elbow, Vector3.UnitZ, 1.16f, MeshKit3D.PatSmooth);
            EmitBone(kit.TrollForearm, elbow, hand, Vector3.UnitZ, 1.24f, MeshKit3D.PatSmooth);
        }
    }
}
