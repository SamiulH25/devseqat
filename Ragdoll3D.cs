using Microsoft.Xna.Framework;

namespace Ironfield;

/// Visual-only 16-joint Verlet ragdoll pool for nearby / player kills (zero sim or replay impact).
/// Supports terrain-conforming collapse, detached weapon rod, and constraint-skipping amputations (head & arms).
sealed class RagdollPool
{
    public const int MaxRagdolls = 256; // sleeping bodies cost nothing to step; only the 257th nearby death takes the oldest

    public const int Pelvis = 0, Chest = 1, Neck = 2, Head = 3,
        ShL = 4, ShR = 5, ElL = 6, ElR = 7, HaL = 8, HaR = 9,
        HipL = 10, HipR = 11, KnL = 12, KnR = 13, FtL = 14, FtR = 15,
        RootL = 16, RootR = 17, JointCount = 18; // the top of a severed arm, unused while it is on

    /// Half thickness of the body drawn round each joint: how high its centre rests above the ground.
    static readonly float[] Radius = { 0.15f, 0.16f, 0.11f, 0.16f, 0.13f, 0.13f, 0.09f, 0.09f, 0.07f, 0.07f, 0.13f, 0.13f, 0.09f, 0.09f, 0.07f, 0.07f, 0.09f, 0.09f };

    // 23 structural + torso cross-brace constraints (mirrors Oathbound's BONES topology).
    static readonly (int A, int B)[] Bones =
    {
        (Pelvis, Chest), (Chest, Neck), (Neck, Head),
        (Neck, ShL), (Neck, ShR), (ShL, ShR), (Chest, ShL), (Chest, ShR),
        (ShL, ElL), (ElL, HaL), (ShR, ElR), (ElR, HaR),
        (Pelvis, HipL), (Pelvis, HipR), (HipL, HipR), (Chest, HipL), (Chest, HipR),
        (HipL, KnL), (KnL, FtL), (HipR, KnR), (KnR, FtR),
        (Pelvis, Neck), (Head, Chest),
    };

    public sealed class Ragdoll
    {
        public bool Active;
        public int UnitIndex = -1;
        public float Age, Acc, Size, WeaponLen;
        public bool HasWeapon, HasShield, Landed;
        public Sever Severed;
        public readonly Vector3[] J = new Vector3[JointCount];
        public readonly Vector3[] JPrev = new Vector3[JointCount];
        public readonly float[] BoneLen = new float[Bones.Length];
        public float ArmLenL, ArmLenR;
        public Vector3 DropA, DropAPrev, DropB, DropBPrev;
        public Vector3 HeadAxis = Vector3.UnitX;
        public float HeadAngle, HeadSpin;
    }

    readonly Ragdoll[] slots = new Ragdoll[MaxRagdolls];
    readonly Dictionary<int, Ragdoll> byUnit = new(); // written only between draws
    int nextSlot;

    public RagdollPool()
    {
        for (int i = 0; i < MaxRagdolls; i++) slots[i] = new Ragdoll();
    }

    public void Clear()
    {
        for (int i = 0; i < MaxRagdolls; i++) { slots[i].Active = false; slots[i].UnitIndex = -1; }
        byUnit.Clear();
        nextSlot = 0;
    }

    /// He got up again (Mend): no body to draw.
    public void Remove(int unitIndex)
    {
        if (!byUnit.Remove(unitIndex, out var r)) return;
        r.Active = false;
        r.UnitIndex = -1;
    }

    /// Thread-safe read-only lookup during Parallel.For Puppet3D drawing.
    public bool TryGet(int unitIndex, out Ragdoll rag) => byUnit.TryGetValue(unitIndex, out rag!);

    /// Seed a ragdoll from the unit's death frame, applying directional impulse, knee buckle, and severing launch.
    public Ragdoll Spawn(Unit u, Terrain terrain, Vector2 from, float size, float weaponLen, bool hasWeapon, bool hasShield, bool heavy)
    {
        if (byUnit.TryGetValue(u.Index, out var had)) return had;
        var r = slots[nextSlot]; // a ring: the next slot is always the oldest
        nextSlot = (nextSlot + 1) % MaxRagdolls;
        byUnit.Remove(r.UnitIndex);
        byUnit[u.Index] = r;

        r.Active = true;
        r.UnitIndex = u.Index;
        r.Age = 0f;
        r.Acc = 0f;
        r.Size = size;
        r.WeaponLen = MathF.Max(0.45f, weaponLen);
        r.HasWeapon = hasWeapon;
        r.HasShield = hasShield;
        r.Landed = false;
        r.Severed = u.DiedSever;

        float ground = terrain.Height(u.Pos);
        float lift = u.DiedFall == Fall.Saddle ? 0.62f * size : 0f;
        float yaw = u.ViewFacing;
        var fwd = new Vector3(MathF.Cos(yaw), 0, MathF.Sin(yaw));
        var right = new Vector3(-fwd.Z, 0, fwd.X);
        var orig = new Vector3(u.Pos.X, ground + lift, u.Pos.Y);

        Vector3 W(float x, float y, float z) => orig + (right * x + Vector3.UnitY * y + fwd * z) * size;

        // Seed standing/combat joint positions matching Puppet3D proportions.
        float shX = u.Type.Look.Woman ? 0.184f : 0.208f;
        r.J[Pelvis] = W(0, 0.86f, -0.02f);
        r.J[Chest] = W(0, 1.12f, 0.01f);
        r.J[Neck] = W(0, 1.42f, 0.01f);
        r.J[Head] = W(0, 1.60f, 0.02f);
        r.J[ShL] = W(-shX, 1.355f, 0f);
        r.J[ShR] = W(shX, 1.355f, 0f);
        r.J[ElL] = W(-shX - 0.10f, 1.09f, 0.06f);
        r.J[ElR] = W(shX + 0.10f, 1.09f, 0.08f);
        r.J[HaL] = W(-shX - 0.04f, 0.92f, 0.24f);
        r.J[HaR] = W(shX + 0.06f, 0.94f, 0.28f);
        r.J[HipL] = W(-0.115f, 0.82f, 0f);
        r.J[HipR] = W(0.115f, 0.82f, 0f);
        r.J[KnL] = W(-0.13f, 0.43f, 0.06f);
        r.J[KnR] = W(0.13f, 0.43f, -0.04f);
        r.J[FtL] = W(-0.14f, 0.06f, 0.10f);
        r.J[FtR] = W(0.14f, 0.06f, -0.10f);

        // Start from how he was last drawn, so the fall carries on from the swing, the guard or the saddle.
        if (u.Motion is { Seen: { } seen } m && m.SeenMask == Motion.SeenAll && u.DiedAt - m.SeenAt is >= -0.1f and < 0.25f)
        {
            Array.Copy(seen, r.J, seen.Length);
            var hips = (seen[HipL] + seen[HipR]) * 0.5f;
            var shoulders = (seen[ShL] + seen[ShR]) * 0.5f;
            var up = Vector3.Normalize(shoulders - hips);
            r.J[Pelvis] = hips + up * (0.04f * size);
            r.J[Neck] = shoulders + up * (0.065f * size);
            r.J[Chest] = Vector3.Lerp(r.J[Pelvis], r.J[Neck], 0.46f);
            r.J[Head] = r.J[Neck] + up * (0.18f * size);
        }
        r.J[RootL] = r.J[ShL];
        r.J[RootR] = r.J[ShR];
        for (int i = 0; i < JointCount; i++)
            r.J[i].Y = MathF.Max(r.J[i].Y, terrain.Height(new Vector2(r.J[i].X, r.J[i].Z)) + Radius[i] * size);
        r.ArmLenL = Vector3.Distance(r.J[ShL], r.J[ElL]);
        r.ArmLenR = Vector3.Distance(r.J[ShR], r.J[ElR]);

        for (int i = 0; i < Bones.Length; i++)
            r.BoneLen[i] = Vector3.Distance(r.J[Bones[i].A], r.J[Bones[i].B]);

        // Directional kill impulse.
        var away2 = u.Pos - from;
        if (away2.LengthSquared() < 1e-4f) away2 = new Vector2(-fwd.X, -fwd.Z);
        else away2 = Vector2.Normalize(away2);
        Vector3 dir = new(away2.X, 0f, away2.Y);

        float mag = u.DiedFall switch
        {
            Fall.Flung => 6.8f,
            Fall.Saddle => 4.2f,
            Fall.Cut => heavy ? 4.8f : 3.4f,
            Fall.Thrust => 2.2f,
            _ => heavy ? 4.0f : 2.9f,
        };
        Vector3 impulse = dir * mag + Vector3.UnitY * (u.DiedFall == Fall.Flung ? 3.2f : heavy ? 1.1f : 0.45f);
        // Side-cut adds lateral spin impulse across the shoulders.
        if (u.DiedFall == Fall.Cut)
            impulse += right * (Vector3.Dot(dir, right) >= 0 ? 1.4f : -1.4f);

        int hitJoint = (r.Severed & Sever.Head) != 0 ? Neck
            : (r.Severed & Sever.RightArm) != 0 ? ShR
            : (r.Severed & Sever.LeftArm) != 0 ? ShL
            : Chest;

        float dt = 1f / 60f;
        var unitVel = new Vector3(u.Vel.X, 0f, u.Vel.Y);
        for (int i = 0; i < JointCount; i++)
        {
            float w = i == hitJoint ? 1.0f : (i < HipL ? 0.58f : 0.16f);
            if (u.DiedFall == Fall.Thrust && i < HipL) w *= 0.45f; // thrust crumples inward
            var v = (impulse * w + unitVel * 0.4f) * dt;
            r.JPrev[i] = r.J[i] - v;
        }
        // Knee buckle so the legs fold instead of tipping over like a plank.
        r.JPrev[KnL] = r.J[KnL] - fwd * (0.022f * size);
        r.JPrev[KnR] = r.J[KnR] - fwd * (0.018f * size);

        // Extra launch velocity for severed parts!
        uint h = (uint)Rng.Mix(u.Index, 913, (int)(u.DiedAt * 60f));
        float rx = ((h & 255) / 255f - 0.5f);
        float rz = (((h >> 8) & 255) / 255f - 0.5f);
        if ((r.Severed & Sever.Head) != 0)
        {
            var headLaunch = (impulse * 1.15f + new Vector3(rx * 2.2f, 4.4f, rz * 2.2f)) * dt;
            r.JPrev[Head] = r.J[Head] - headLaunch;
            r.HeadAxis = Vector3.Normalize(new Vector3(rx + 0.15f, 0.4f, rz - 0.2f));
            r.HeadAngle = 0f;
            r.HeadSpin = 9.5f * ((h & 1) == 0 ? 1f : -1f);
        }
        if ((r.Severed & Sever.RightArm) != 0)
        {
            var armLaunch = (impulse * 0.9f + right * 2.6f + new Vector3(rx * 1.4f, 2.8f, rz * 1.4f)) * dt;
            r.JPrev[ElR] = r.J[ElR] - armLaunch;
            r.JPrev[RootR] = r.J[RootR] - armLaunch;
            r.JPrev[HaR] = r.J[HaR] - (armLaunch + new Vector3(0f, 0.015f, 0f));
        }
        if ((r.Severed & Sever.LeftArm) != 0)
        {
            var armLaunch = (impulse * 0.9f - right * 2.6f + new Vector3(rx * 1.4f, 2.8f, rz * 1.4f)) * dt;
            r.JPrev[ElL] = r.J[ElL] - armLaunch;
            r.JPrev[RootL] = r.J[RootL] - armLaunch;
            r.JPrev[HaL] = r.J[HaL] - (armLaunch + new Vector3(0f, 0.015f, 0f));
        }

        // Detached 2-point Verlet weapon rod starting from right hand.
        var wDir = Vector3.Normalize(fwd * 0.65f + Vector3.UnitY * 0.65f + right * 0.35f);
        r.DropA = r.J[HaR];
        r.DropB = r.DropA + wDir * (r.WeaponLen * size);
        r.DropAPrev = r.DropA - new Vector3(rx * 0.03f, 0.025f, rz * 0.03f);
        r.DropBPrev = r.DropB - impulse * (0.014f);

        return r;
    }

    static void Verlet(ref Vector3 p, ref Vector3 prev, float dt, float ground)
    {
        var v = (p - prev) * 0.988f;
        prev = p;
        p += v;
        p.Y -= 13.5f * dt * dt;
        if (p.Y < ground)
        {
            p.Y = ground;
            prev.X += (p.X - prev.X) * 0.38f;
            prev.Z += (p.Z - prev.Z) * 0.38f;
        }
    }

    static void Keep(ref Vector3 a, ref Vector3 b, float len)
    {
        var d = b - a;
        float l = d.Length();
        if (l < 1e-5f) return;
        var c = d * (0.5f * (l - len) / l);
        a += c;
        b -= c;
    }

    /// Fixed 60 Hz Verlet update for all active ragdolls; invokes callbacks for landing splats and arterial blood jets.
    public void Update(float dt, Terrain terrain, Action<Vector3, Vector3>? onArterySpray = null, Action<Vector2, float>? onBodyLand = null)
    {
        const float step = 1f / 60f;
        for (int s = 0; s < MaxRagdolls; s++)
        {
            var r = slots[s];
            if (!r.Active || r.Age > 6.5f) continue;

            for (r.Acc += dt; r.Acc >= step; r.Acc -= step)
            {
                r.Age += step;
                if (r.Age > 6.5f) break;

                for (int i = 0; i < JointCount; i++)
                {
                    float g = terrain.Height(new Vector2(r.J[i].X, r.J[i].Z)) + Radius[i] * r.Size;
                    Verlet(ref r.J[i], ref r.JPrev[i], step, g);
                }

                bool headOff = (r.Severed & Sever.Head) != 0;
                bool rArmOff = (r.Severed & Sever.RightArm) != 0;
                bool lArmOff = (r.Severed & Sever.LeftArm) != 0;

                for (int it = 0; it < 6; it++)
                {
                    for (int b = 0; b < Bones.Length; b++)
                    {
                        int a = Bones[b].A, c = Bones[b].B;
                        if (headOff && (a == Head || c == Head)) continue;
                        if (rArmOff && a == ShR && c == ElR) continue;
                        if (lArmOff && a == ShL && c == ElL) continue;
                        Keep(ref r.J[a], ref r.J[c], r.BoneLen[b]);
                    }
                    if (rArmOff) Keep(ref r.J[RootR], ref r.J[ElR], r.ArmLenR);
                    if (lArmOff) Keep(ref r.J[RootL], ref r.J[ElL], r.ArmLenL);
                    for (int i = 0; i < JointCount; i++)
                    {
                        float minG = terrain.Height(new Vector2(r.J[i].X, r.J[i].Z)) + Radius[i] * r.Size;
                        if (r.J[i].Y < minG) r.J[i].Y = minG;
                    }
                }

                if (r.HasWeapon)
                {
                    float gA = terrain.Height(new Vector2(r.DropA.X, r.DropA.Z)) + 0.04f;
                    float gB = terrain.Height(new Vector2(r.DropB.X, r.DropB.Z)) + 0.03f;
                    Verlet(ref r.DropA, ref r.DropAPrev, step, gA);
                    Verlet(ref r.DropB, ref r.DropBPrev, step, gB);
                    float wLen = r.WeaponLen * r.Size;
                    for (int it = 0; it < 4; it++) Keep(ref r.DropA, ref r.DropB, wLen);
                }

                if (headOff)
                {
                    r.HeadAngle += r.HeadSpin * step;
                    float hg = terrain.Height(new Vector2(r.J[Head].X, r.J[Head].Z)) + 0.14f * r.Size;
                    if (r.J[Head].Y <= hg + 0.02f) r.HeadSpin *= 0.92f;
                }

                // Arterial blood jets from severed stumps for 2.1 seconds (throttled every ~3rd 60Hz tick).
                if (onArterySpray != null && r.Age < 2.1f && ((int)(r.Age * 60f) % 3 == 0))
                {
                    if (headOff)
                    {
                        var dir = r.J[Neck] - r.J[Chest];
                        if (dir.LengthSquared() > 1e-4f) dir.Normalize(); else dir = Vector3.UnitY;
                        onArterySpray(r.J[Neck], dir);
                    }
                    if (rArmOff)
                    {
                        var dir = r.J[ShR] - r.J[Chest];
                        if (dir.LengthSquared() > 1e-4f) dir.Normalize(); else dir = Vector3.UnitX;
                        onArterySpray(r.J[ShR], dir);
                    }
                    if (lArmOff)
                    {
                        var dir = r.J[ShL] - r.J[Chest];
                        if (dir.LengthSquared() > 1e-4f) dir.Normalize(); else dir = -Vector3.UnitX;
                        onArterySpray(r.J[ShL], dir);
                    }
                }

                if (!r.Landed && r.Age >= 0.78f)
                {
                    r.Landed = true;
                    onBodyLand?.Invoke(new Vector2(r.J[Chest].X, r.J[Chest].Z), 1.05f * r.Size);
                }
            }
        }
    }
}
