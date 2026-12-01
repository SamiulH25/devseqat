using Microsoft.Xna.Framework;

namespace Ironfield;

/// Blockbench keyframe animation playback for Puppet3D (Data/anims/units.ianm).
/// Opt-in per clip: if a matching clip exists in the bank, drives all modular armor/weapon/shield parts
/// from the baked bone hierarchy; otherwise falls back cleanly to procedural PuppetPoses.
sealed partial class Puppet3D
{
    static readonly AnimBank? Anims = AnimBank.TryLoad();

    static void BasisOf(Quaternion q, out Vector3 rx, out Vector3 uy, out Vector3 fz)
    {
        rx = Vector3.Transform(Vector3.UnitX, q);
        uy = Vector3.Transform(Vector3.UnitY, q);
        fz = Vector3.Transform(Vector3.UnitZ, q);
    }

    /// Resolve a Blockbench clip & normalized time [0..1] for the unit current action state.
    static bool ResolveHumanoidClip(Unit u, Look look, out AnimClip clip, out float normT)
    {
        clip = null!;
        normT = 0f;
        if (Anims == null || u.Mounted) return false;

        var grip = Look.GripOf(look.Weapon);
        if (grip == Grip.One && u.Swing == AttackDir.Overhead &&
            u.Action is UnitAction.Windup or UnitAction.Active or UnitAction.Recover &&
            Anims.TryGet("humanoid", "swing_overhead", out clip!))
        {
            if (u.Action == UnitAction.Windup)
            {
                float dur = MathF.Max(0.05f, u.Type.Windup);
                float p = 1f - Math.Clamp(u.ActionTimer / dur, 0f, 1f);
                normT = p * 0.38f;
            }
            else if (u.Action == UnitAction.Active)
            {
                const float dur = 0.12f;
                float p = 1f - Math.Clamp(u.ActionTimer / dur, 0f, 1f);
                normT = 0.38f + p * 0.18f;
            }
            else
            {
                float dur = MathF.Max(0.05f, u.Type.Recover);
                float p = 1f - Math.Clamp(u.ActionTimer / dur, 0f, 1f);
                normT = 0.56f + p * 0.44f;
            }
            return true;
        }
        return false;
    }

    /// Emit a full modular humanoid driven by a baked Blockbench AnimClip.
    bool TryDrawAnimatedHumanoid(Unit u, float ground, float size, int palIdx, Look look, MeshKit3D.LookMeshes lm)
    {
        if (Detail > 0 || !ResolveHumanoidClip(u, look, out var clip, out float uT))
            return false;

        int bPelvis = clip.BoneOf("pelvis"), bTorso = clip.BoneOf("torso"), bHead = clip.BoneOf("head");
        int bArmRU = clip.BoneOf("arm_r_up"), bArmRL = clip.BoneOf("arm_r_low"), bHandR = clip.BoneOf("hand_r");
        int bArmLU = clip.BoneOf("arm_l_up"), bArmLL = clip.BoneOf("arm_l_low"), bHandL = clip.BoneOf("hand_l");
        int bLegRU = clip.BoneOf("leg_r_up"), bLegRL = clip.BoneOf("leg_r_low"), bFootR = clip.BoneOf("foot_r");
        int bLegLU = clip.BoneOf("leg_l_up"), bLegLL = clip.BoneOf("leg_l_low"), bFootL = clip.BoneOf("foot_l");
        if (bPelvis < 0 || bTorso < 0 || bHead < 0 || bHandR < 0 || bHandL < 0) return false;

        Frame(u.Pos, u.ViewFacing, ground, size);

        clip.SampleNormalized(bPelvis, uT, out var pelPos, out var pelQ);
        clip.SampleNormalized(bTorso, uT, out var torsoPos, out var torsoQ);
        clip.SampleNormalized(bHead, uT, out var headPos, out var headQ);
        clip.SampleNormalized(bArmRU, uT, out var shR, out _);
        clip.SampleNormalized(bArmRL, uT, out var elR, out _);
        clip.SampleNormalized(bHandR, uT, out var handR, out var handRQ);
        clip.SampleNormalized(bArmLU, uT, out var shL, out _);
        clip.SampleNormalized(bArmLL, uT, out var elL, out _);
        clip.SampleNormalized(bHandL, uT, out var handL, out var handLQ);
        clip.SampleNormalized(bLegRU, uT, out var hipR, out var legRQ);
        clip.SampleNormalized(bLegRL, uT, out var kneeR, out _);
        clip.SampleNormalized(bFootR, uT, out var footR, out _);
        clip.SampleNormalized(bLegLU, uT, out var hipL, out var legLQ);
        clip.SampleNormalized(bLegLL, uT, out var kneeL, out _);
        clip.SampleNormalized(bFootL, uT, out var footL, out _);

        BasisOf(pelQ, out var pelR, out var pelU, out var pelF);
        BasisOf(torsoQ, out var tR, out var tU, out var tF);
        BasisOf(headQ, out var hR, out var hU, out var hF);
        BasisOf(legRQ, out _, out _, out var legRFwd);
        BasisOf(legLQ, out _, out _, out var legLFwd);

        // 1. Legs
        EmitBone(lm.Thigh, hipR, kneeR, legRFwd, LegRadial, lm.LegPat);
        EmitBone(lm.Shin, kneeR, footR, legRFwd, LegRadial, lm.LegPat);
        EmitBone(lm.Thigh, hipL, kneeL, legLFwd, LegRadial, lm.LegPat);
        EmitBone(lm.Shin, kneeL, footL, legLFwd, LegRadial, lm.LegPat);

        // 2. Torso, Skirt, Pauldrons, Belt, Tabard, Cape
        float waistInMesh = (WaistY - TorsoLiftY) / TorsoScaleY;
        Vector3 torsoOrigin = torsoPos - tU * (waistInMesh * TorsoScaleY);
        Vector3 pelvisOrigin = pelPos + pelU * (WaistY - HipY) - pelU * (waistInMesh * TorsoScaleY);

        EmitLocal(lm.Chest, torsoOrigin, tR, tU, tF, TorsoScaleX, TorsoScaleY, TorsoScaleZ, lm.ChestPat);
        if (lm.Skirt.Length > 0)
            EmitLocal(lm.Skirt, pelvisOrigin, pelR, pelU, pelF, TorsoScaleX * 1.02f, TorsoScaleY, TorsoScaleZ, lm.SkirtPat);
        if (lm.Shoulders.Length > 0)
            EmitLocal(lm.Shoulders, torsoOrigin, tR, tU, tF, TorsoScaleX, TorsoScaleY, TorsoScaleZ, lm.ShldPat);
        if (lm.TabardPanel.Length > 0)
            EmitLocal(lm.TabardPanel, pelvisOrigin, pelR, pelU, pelF, TorsoScaleX, TorsoScaleY, TorsoScaleZ, MeshKit3D.PatQuilt);
        if (lm.Belt.Length > 0)
            EmitLocal(lm.Belt, pelvisOrigin, pelR, pelU, pelF, TorsoScaleX, TorsoScaleY, TorsoScaleZ);
        if (lm.HasTabard)
        {
            var emb = Arms != null ? System.Array.Empty<MeshKit3D.Vert>() : EmblemOf(palIdx);
            if (Arms != null && !ShadowOnly) EmitFace(Arms, TabardFace, torsoPos + tU * (1.03f * TorsoScaleY + TorsoLiftY - WaistY) + tF * (0.2f * TorsoScaleZ), tR, tU, tF);
            if (emb.Length > 0)
            {
                Vector3 embPos = torsoPos + tU * (1.03f * TorsoScaleY + TorsoLiftY - WaistY) + tF * (0.186f * TorsoScaleZ);
                EmitLocal(emb, embPos, tR, tU, tF, 0.48f, 0.48f, 0.65f);
            }
        }
        if (lm.HasCape)
        {
            Vector3 pin = torsoPos + tU * (1.29f * TorsoScaleY + TorsoLiftY - WaistY) + tF * (-0.145f * TorsoScaleZ);
            Vector3 capeOrigin = pin - (tU * (1.29f * TorsoScaleY) + tF * (-0.145f * TorsoScaleZ));
            EmitLocal(kit.Cape, capeOrigin, tR, tU, tF, TorsoScaleX * 0.96f, TorsoScaleY, TorsoScaleZ, MeshKit3D.PatQuilt);
        }

        // 3. Head + Helm + Plume
        if (!lm.FullEnclosedHelm)
        {
            if (lm.IsHumanFace && kit.HeadJaw.Length == 3 && kit.HeadJaw[1].Length > 0)
                EmitHumanHead(look, lm, Variety.Seed(u), headPos, hR, hU, hF, HeadScale);
            else
                EmitLocal(lm.Head, headPos, hR, hU, hF, HeadScale, HeadScale, HeadScale);
        }
        if (lm.Helm.Length > 0)
            EmitLocal(lm.Helm, headPos, hR, hU, hF, HeadScale, HeadScale, HeadScale);
        if (lm.HasPlume)
        {
            Vector3 plumePos = headPos + hU * (0.19f * HeadScale) - hF * 0.01f;
            EmitLocal(kit.Plume, plumePos, hR, hU, hF, 0.80f, 0.80f, 0.80f);
        }

        // 4. Arms, Weapon, Shield
        EmitBone(lm.UArm, shR, elR, Vector3.UnitZ, ArmRadial, lm.LimbPat);
        EmitBone(lm.FArm, elR, handR, Vector3.UnitZ, ArmRadial, lm.LimbPat);
        EmitBone(lm.UArm, shL, elL, Vector3.UnitZ, ArmRadial, lm.LimbPat);
        EmitBone(lm.FArm, elL, handL, Vector3.UnitZ, ArmRadial, lm.LimbPat);

        if (lm.Weapon.Length > 0)
        {
            BasisOf(handRQ, out _, out var wDir, out var wFwd);
            EmitWeapon(lm.Weapon, handR, wDir, wFwd, lm.WeaponEdgeZ);
        }
        if (u.Type.HasShield && lm.HasShield)
        {
            BasisOf(handLQ, out _, out _, out var sFwd);
            float sYaw = MathHelper.ToDegrees(MathF.Atan2(sFwd.X, sFwd.Z)) - 42f;
            EmitShield(lm, palIdx, handL + new Vector3(-0.05f, 0.02f, 0.05f), sYaw, u.StuckArrows, false);
        }
        return true;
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

            if (u.Action == UnitAction.Windup)
            {
                float dur = MathF.Max(0.05f, u.Type.Windup);
                float p = 1f - Math.Clamp(u.ActionTimer / dur, 0f, 1f);
                normT = p * 0.40f;
            }
            else if (u.Action == UnitAction.Active)
            {
                const float dur = 0.14f;
                float p = 1f - Math.Clamp(u.ActionTimer / dur, 0f, 1f);
                normT = 0.40f + p * 0.16f;
            }
            else
            {
                float dur = MathF.Max(0.05f, u.Type.Recover);
                float p = 1f - Math.Clamp(u.ActionTimer / dur, 0f, 1f);
                normT = 0.56f + p * 0.44f;
            }
            return true;
        }

        float speed = u.Vel.Length();
        if (speed > 0.35f && Anims.TryGet("troll", "gallop", out clip!))
        {
            normT = u.Anim * 1.35f;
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

        int bTorso = clip.BoneOf("torso"), bHead = clip.BoneOf("head");
        int bArmRU = clip.BoneOf("arm_r_up"), bArmRL = clip.BoneOf("arm_r_low"), bHandR = clip.BoneOf("hand_r");
        int bArmLU = clip.BoneOf("arm_l_up"), bArmLL = clip.BoneOf("arm_l_low"), bHandL = clip.BoneOf("hand_l");
        int bLegRU = clip.BoneOf("leg_r_up"), bLegRL = clip.BoneOf("leg_r_low"), bFootR = clip.BoneOf("foot_r");
        int bLegLU = clip.BoneOf("leg_l_up"), bLegLL = clip.BoneOf("leg_l_low"), bFootL = clip.BoneOf("foot_l");
        if (bTorso < 0 || bHead < 0 || bHandR < 0 || bHandL < 0 || bFootR < 0 || bFootL < 0) return false;

        clip.SampleNormalized(bTorso, uT, out var torsoPos, out var torsoQ);
        clip.SampleNormalized(bHead, uT, out var headPos, out var headQ);
        clip.SampleNormalized(bArmRU, uT, out var shR, out _);
        clip.SampleNormalized(bArmRL, uT, out var elR, out _);
        clip.SampleNormalized(bHandR, uT, out var handR, out _);
        clip.SampleNormalized(bArmLU, uT, out var shL, out _);
        clip.SampleNormalized(bArmLL, uT, out var elL, out _);
        clip.SampleNormalized(bHandL, uT, out var handL, out _);
        clip.SampleNormalized(bLegRU, uT, out var hipR, out var legRQ);
        clip.SampleNormalized(bLegRL, uT, out var kneeR, out _);
        clip.SampleNormalized(bFootR, uT, out var footR, out _);
        clip.SampleNormalized(bLegLU, uT, out var hipL, out var legLQ);
        clip.SampleNormalized(bLegLL, uT, out var kneeL, out _);
        clip.SampleNormalized(bFootL, uT, out var footL, out _);

        BasisOf(torsoQ, out var tR, out var tU, out var tF);
        BasisOf(headQ, out var hR, out var hU, out var hF);
        BasisOf(legRQ, out _, out _, out var legRFwd);
        BasisOf(legLQ, out _, out _, out var legLFwd);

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
