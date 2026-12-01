using Microsoft.Xna.Framework;

namespace Ironfield;

/// Blockbench keyframe animation playback for Puppet3D (Data/anims/units.ianm).
/// For judging clips: set IRONFIELD_ANIM_PACK to a pack and trolls are drawn from it.
sealed partial class Puppet3D
{
    // Only while a clip pack is being previewed: the rigs themselves move to the sim's own phases (Puppet3D.BeastMotion.cs).
    static readonly AnimBank? Anims = Environment.GetEnvironmentVariable("IRONFIELD_ANIM_PACK") is { Length: > 0 } ? AnimBank.TryLoad() : null;

    static void BasisOf(Quaternion q, out Vector3 rx, out Vector3 uy, out Vector3 fz)
    {
        rx = Vector3.Transform(Vector3.UnitX, q);
        uy = Vector3.Transform(Vector3.UnitY, q);
        fz = Vector3.Transform(Vector3.UnitZ, q);
    }

    /// Resolve a Blockbench troll clip & normalized time [0..1].
    static bool ResolveTrollClip(Unit u, float now, out AnimClip clip, out float normT)
    {
        clip = null!;
        normT = 0f;
        if (Anims == null) return false;

        if (u.Dead && Anims.TryGet("troll", "death", out clip!))
        {
            normT = Math.Clamp((now - u.DiedAt) / MathF.Max(0.1f, clip.Length), 0f, 1f);
            return true;
        }

        if (u.Action is UnitAction.Windup or UnitAction.Active or UnitAction.Recover)
        {
            string atkName = u.Swing == AttackDir.Overhead ? "attack_slam" : "attack_swipe";
            if (!Anims.TryGet("troll", atkName, out clip!))
                if (!Anims.TryGet("troll", "attack_slam", out clip!)) return false;

            // The clip coils to 0.40, has landed by 0.56 and recovers: each part takes as long as the sim's does, the fists down when it strikes.
            normT = u.Action == UnitAction.Windup ? 0.40f * Motion.WoundUp(u)
                : u.Action == UnitAction.Active ? 0.40f + 0.16f * Math.Clamp(u.SwingProgress / 0.45f, 0f, 1f)
                : 0.56f + 0.44f * Motion.Recovered(u);
            return true;
        }

        float speed = u.DrawVel.Length();
        if (speed > 0.35f && Anims.TryGet("troll", "gallop", out clip!))
        {
            normT = u.DrawCycle;
            return true;
        }

        if (Anims.TryGet("troll", "idle", out clip!))
        {
            float phase = Ease.Hash(u.Index);
            normT = (now / MathF.Max(0.2f, clip.Length)) + phase;
            return true;
        }
        return false;
    }

    /// Emit a quadruped bog troll driven by baked Blockbench clips (rig_troll.bbmodel).
    bool TryDrawAnimatedTroll(Unit u)
    {
        if (!ResolveTrollClip(u, Now, out var clip, out float uT))
            return false;

        bool mirror = !u.Dead && u.Action is UnitAction.Windup or UnitAction.Active or UnitAction.Recover && u.Swing == AttackDir.Right;
        int bTorso = clip.BoneOf("torso"), bHead = clip.BoneOf("head");
        int bArmRU = clip.BoneOf("arm_r_up"), bArmRL = clip.BoneOf("arm_r_low"), bHandR = clip.BoneOf("hand_r");
        int bArmLU = clip.BoneOf("arm_l_up"), bArmLL = clip.BoneOf("arm_l_low"), bHandL = clip.BoneOf("hand_l");
        int bLegRU = clip.BoneOf("leg_r_up"), bLegRL = clip.BoneOf("leg_r_low"), bFootR = clip.BoneOf("foot_r");
        int bLegLU = clip.BoneOf("leg_l_up"), bLegLL = clip.BoneOf("leg_l_low"), bFootL = clip.BoneOf("foot_l");
        if (bTorso < 0 || bHead < 0 || bHandR < 0 || bHandL < 0 || bFootR < 0 || bFootL < 0) return false;

        // From clip to clip the joints are carried over (Motion.cs); the swipe comes from its left; from its right it is mirrored.
        motion?.Pose(StringComparer.Ordinal.GetHashCode(clip.Name) ^ (u.HitFlash > 0 ? 1 : 0) ^ (mirror ? 2 : 0), Motion.Arrive(u));
        int ch = 6;
        Vector3 Flip(Vector3 v) => mirror ? new Vector3(-v.X, v.Y, v.Z) : v;
        Vector3 Joint3(int right, int left)
        {
            clip.SampleNormalized(mirror ? left : right, uT, out var p, out _);
            p = Moved(ch, Flip(p)); ch += 3;
            return p;
        }
        void Turned(int bone, out Vector3 uy, out Vector3 fz)
        {
            clip.SampleNormalized(bone, uT, out _, out var q);
            BasisOf(q, out _, out uy, out fz);
            uy = MovedDir(ch, Flip(uy)); fz = MovedDir(ch + 3, Flip(fz)); ch += 6;
        }
        Vector3 torsoPos = Joint3(bTorso, bTorso), headPos = Joint3(bHead, bHead);
        Vector3 shR = Joint3(bArmRU, bArmLU), elR = Joint3(bArmRL, bArmLL), handR = Joint3(bHandR, bHandL);
        Vector3 shL = Joint3(bArmLU, bArmRU), elL = Joint3(bArmLL, bArmRL), handL = Joint3(bHandL, bHandR);
        Vector3 hipR = Joint3(bLegRU, bLegLU), kneeR = Joint3(bLegRL, bLegLL), footR = Joint3(bFootR, bFootL);
        Vector3 hipL = Joint3(bLegLU, bLegRU), kneeL = Joint3(bLegLL, bLegRL), footL = Joint3(bFootL, bFootR);
        Turned(bTorso, out var tU, out var tF);
        Turned(bHead, out var hU, out var hF);
        Vector3 tR = Vector3.Normalize(Vector3.Cross(tU, tF)), hR = Vector3.Normalize(Vector3.Cross(hU, hF));
        Turned(bLegRU, out _, out var legRFwd);
        Turned(bLegLU, out _, out var legLFwd);

        // Hind legs
        EmitBone(kit.BruteArm, hipR, kneeR, legRFwd, 1f, MeshKit3D.PatScale);
        EmitBone(kit.BruteLeg, kneeR, footR, legRFwd, 1f, MeshKit3D.PatScale);
        EmitBone(kit.BruteArm, hipL, kneeL, legLFwd, 1f, MeshKit3D.PatScale);
        EmitBone(kit.BruteLeg, kneeL, footL, legLFwd, 1f, MeshKit3D.PatScale);

        // Hunched slate-backed torso and tusked head
        EmitLocal(kit.TrollBody, torsoPos, tR, tU, tF, 1.06f, 1.02f, 1.04f, MeshKit3D.PatScale);
        EmitLocal(kit.TrollHead, headPos, hR, hU, hF, 1.02f, 1.02f, 1.02f, MeshKit3D.PatScale);

        // Massive knuckle-walking / slamming gorilla forelimbs
        EmitBone(kit.BruteArm, shR, elR, Vector3.UnitZ, 1.16f, MeshKit3D.PatScale);
        EmitBone(kit.TrollForearm, elR, handR, Vector3.UnitZ, 1.24f, MeshKit3D.PatScale);
        EmitBone(kit.BruteArm, shL, elL, Vector3.UnitZ, 1.16f, MeshKit3D.PatScale);
        EmitBone(kit.TrollForearm, elL, handL, Vector3.UnitZ, 1.24f, MeshKit3D.PatScale);
        return true;
    }
}
