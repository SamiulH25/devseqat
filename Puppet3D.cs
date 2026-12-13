using System.Diagnostics;
using Microsoft.Xna.Framework;

namespace Ironfield;

/// Full 3D articulated puppet renderer for Ironfield's Real-Time 3D Pixel Art pipeline (`spike/3d-pixel-art`).
/// Zero per-frame heap allocations, cached Look->Mesh tables, stack-allocated per-unit palettes, procedural surface
/// micro-detail, per-realm 3D heraldry, full combat/ranged/siege poses, 3D banners & missiles, and 3-tier LOD:
///   Detail == 0 (< 26m): full articulated low-poly 3D skeleton + heraldry + quivers + stuck arrows + swing glints
///   Detail == 1 (26-62m): streamlined articulated 3D (no capes/plumes/sub-knees/props)
///   Detail == 2 (> 62m / far shadows): single-mesh 3D silhouette (~50 tris/unit)
sealed partial class Puppet3D
{
    readonly MeshKit3D kit;
    readonly Verts<VertexPNCT> verts;
    readonly Vector3[] palCols = new Vector3[UnitMatTable.Slots];

    public float Now;
    public float Rear;
    public int Winner = -1;
    /// Continuous 0..1 detail slider (1.0 = full hero geometry & all accessories, 0.0 = minimal animated silhouette).
    public float Lod = 1f;
    /// Legacy tier bridge for callers that still set Detail = 0/1/2.
    public int Detail
    {
        get => Lod >= 0.65f ? 0 : Lod >= 0.14f ? 1 : 2;
        set => Lod = value <= 0 ? 1f : value == 1 ? 0.44f : 0.08f;
    }
    public float Scale = 1f;
    /// Bypass per-soldier Variety randomization (used by showcase sheets to inspect exact Look meshes).
    public bool ExactLook;
    public bool FirstPerson;
    /// Free-look head gaze offset (radians, yaw and pitch) and order salute state for the player's 3D body in third person.
    public float PlayerHeadYaw, PlayerHeadPitch;
    public SaluteKind PlayerSalute;
    public float PlayerSaluteT;
    /// Optional 2D Puppet reference for sharing soft-particle swing glints and active Awe sources.
    public Puppet? FxPuppet;
    /// Shadow-pass fast path: skips normal transforms, palette lookups, patterns, and slash glints.
    public bool ShadowOnly;
    /// Defer soft-particle weapon glints into PendingHaze so TryDraw is 100% thread-safe across Parallel.For workers.
    public bool DeferHaze;
    /// Optional GPU hardware instancing target: when set, EmitLocal emits 64-byte instances instead of transforming vertices on CPU.
    public MeshAtlas3D? Atlas;
    public InstanceBatch? InstBatch;
    /// Optional read-only pool of active Verlet ragdolls for nearby deaths (BattleScreen.Debris.cs).
    public RagdollPool? Ragdolls;
    public Terrain? Land;
    Motion? seeing; // the living man whose limbs are being noted for his ragdoll
    MeshKit3D.LookMeshes? seeingLook;
    bool palDirty = true;
    public readonly List<(Vector3 Pos, float Size, Color Col, float Alpha, float Seed)> PendingHaze = new();

    const float RearDeg = 38f, Saddle = 0.62f, Shank = 0.41f, UpperArm = 0.305f, Forearm = 0.295f;
    // Heroic athletic humanoid proportions (slimmer tapered torso, longer legs, tighter shoulders, proportional head).
    const float HipY = 0.82f, WaistY = 0.90f;
    const float TorsoScaleY = 0.96f, TorsoLiftY = 0.16f;
    const float HeadScale = 0.88f, HeadY = 1.595f, ShoulderY = 1.355f;
    /// Whether the body being drawn is a woman's: narrower shoulders, slighter limbs (her torso is its own mesh, Mesh3D.Women.cs).
    bool woman;
    /// The body being drawn (`Physique`): breadth widens the shoulders, chest and hips; heft thickens the trunk and limbs.
    Physique phys = Physique.Plain;
    float ShoulderX => (woman ? 0.184f : 0.208f) * phys.Breadth;
    float HipHalfX => 0.115f * MathF.Sqrt(phys.Breadth * phys.Heft);
    float TorsoScaleX => 0.84f * phys.Breadth * (0.6f + 0.4f * phys.Heft);
    float TorsoScaleZ => 0.88f * phys.Heft;
    float LegRadial => (woman ? 0.78f : 0.86f) * (1 + (phys.Heft - 1) * 0.8f);
    float ArmRadial => (woman ? 0.70f : 0.85f) * (1 + (phys.Heft - 1) * 0.8f);
    /// A bare head stands clear of the collar on its neck; a helm sits where its aventail and gorget expect it.
    static float HeadLift(MeshKit3D.LookMeshes lm) => lm.IsHumanFace && lm.Helm.Length == 0 ? lm.Woman ? 0.060f : 0.052f : 0f;
    static float HeadSize(MeshKit3D.LookMeshes lm) => HeadScale * (lm.IsHumanFace && lm.Helm.Length == 0 ? 1.07f : 1f);

    Vector3 origin, fwd, right;
    Vector3 camRight = Vector3.UnitX;
    float scale, tilt, tiltX, tiltZ, tiltCos = 1f, tiltSin, twist;
    float unitIdHash;
    /// The motion of the man being drawn (null: drawn as posed), and the channels its joints are carried over in.
    Motion? motion, joints;
    internal Action<Vector3, Vector3>? NoteArrow;
    internal const int MLean = 0, MSink = 2, MTwist = 3, MPitch = 4, MRoll = 5, MPelvis = 6, MWaist = 7, MHead = 10, MHand = 12, MOff = 15, MWeapon = 18, MEdge = 21, MShield = 24, MLegs = 30;
    float Moved(int i, float v) => joints?.Show(i, v) ?? v;
    Vector3 Moved(int i, Vector3 v) => joints?.Show(i, v) ?? v;
    Vector3 MovedDir(int i, Vector3 v)
    {
        if (joints == null) return v;
        var d = Moved(i, v);
        return d.LengthSquared() < 0.01f ? v : Vector3.Normalize(d);
    }
    Vector2 At(Unit u) => motion == null ? u.Pos : u.Pos + motion.Throw;

    readonly Vector3[] clean = new Vector3[UnitMatTable.Slots];
    bool bloody;

    /// What is emitted until Unbloodied is stained by `k` (0..1).
    void Bloodied(float k)
    {
        if (k < 0.03f || ShadowOnly) return;
        bloody = true;
        Array.Copy(palCols, clean, palCols.Length);
        var stain = Vector3.Lerp(Vector3.One, new Vector3(0.78f, 0.16f, 0.14f), MathF.Min(1, k));
        for (int i = 0; i < palCols.Length; i++) palCols[i] *= stain;
        palDirty = true;
    }

    void Unbloodied()
    {
        if (!bloody) return;
        bloody = false;
        Array.Copy(clean, palCols, palCols.Length);
        palDirty = true;
    }

    /// What sort of pose a man is in: when it changes, his body goes over to the new one instead of snapping to it.
    static int PoseKind(Unit u, Puppet.Pose p, bool moving, float now) =>
        HashCode.Combine(u.Action, u.Action is UnitAction.Windup or UnitAction.Active or UnitAction.Recover ? (int)u.Swing : (int)u.GuardDir,
            (u.Bounced ? 1 : 0) | (u.GuardBroken ? 2 : 0) | (u.Routing ? 4 : 0) | (u.Mounted ? 8 : 0) | (u.Braced ? 16 : 0) | (u.DodgeTimer > 0 ? 32 : 0) | (moving ? 64 : 0) | (u.HitFlash > 0 ? 128 : 0),
            (p.ShieldUp ? 1 : 0) | (p.Aim ? 2 : 0) | (p.TwoHand ? 4 : 0) | (p.Kneel ? 8 : 0) | (p.Armed ? 16 : 0) | (p.Haul >= 0 ? 32 : 0) | (p.Cast > 0 ? p.Cast < 1 ? 64 : 128 : 0) | (p.Crouch >= 0.35f ? 256 : 0) | (p.Empty ? 512 : 0),
            u.Charging, u.Dead, (now - u.ClashedAt < 0.22f ? 1 : 0) | (now - u.BashedAt < 0.26f ? 2 : 0), u.Target is { Active: true } t && Vector2.DistanceSquared(u.Pos, t.Pos) < 16);

    static readonly byte[] PatAlpha = BuildPatAlpha();
    static byte[] BuildPatAlpha()
    {
        var table = new byte[16 * UnitMatTable.Slots];
        var metalQ = UnitMatTable.MetalQ;
        for (int p = 0; p < 16; p++)
            for (int m = 0; m < UnitMatTable.Slots; m++)
            {
                byte pat = 0;
                if (p == MeshKit3D.PatMail && m == 5) pat = MeshKit3D.PatMail;
                else if (p == MeshKit3D.PatScale && (m == 4 || m == 5 || m == 6 || m == 7)) pat = MeshKit3D.PatScale;
                else if (p == MeshKit3D.PatQuilt && (m == 1 || m == 2)) pat = MeshKit3D.PatQuilt;
                else if (p == MeshKit3D.PatClothCheck && (m == 1 || m == 2)) pat = MeshKit3D.PatClothCheck;
                else if (p == MeshKit3D.PatFur && (m == 10 || m == 11 || m == 12 || m == 13)) pat = MeshKit3D.PatFur;
                else if (m == 4) pat = MeshKit3D.PatBrushed;
                else if (m == 7) pat = MeshKit3D.PatLeatherTooled;
                else if (m == 8) pat = MeshKit3D.PatWoodPlank;
                table[p * UnitMatTable.Slots + m] = (byte)((pat << 4) | metalQ[m]);
            }
        return table;
    }

    public Puppet3D(MeshKit3D kit, Verts<VertexPNCT> verts)
    {
        this.kit = kit;
        this.verts = verts;
    }

    public void BeginCamera(Matrix view)
    {
        var inv = Matrix.Invert(view);
        var r = new Vector3(inv.Right.X, 0, inv.Right.Z);
        camRight = r.LengthSquared() > 1e-4f ? Vector3.Normalize(r) : Vector3.UnitX;
    }

    static float Rad(float deg) => MathHelper.ToRadians(deg);

    void Frame(Vector2 pos, float yaw, float y, float s)
    {
        scale = s;
        origin = new Vector3(pos.X, y, pos.Y);
        fwd = new Vector3(MathF.Cos(yaw), 0, MathF.Sin(yaw));
        right = new Vector3(-fwd.Z, 0, fwd.X);
        tilt = 0; twist = 0;
    }

    void WorldFrame(Vector3 pos, float s = 1f)
    {
        scale = s;
        origin = pos;
        right = Vector3.UnitX;
        fwd = Vector3.UnitZ;
        tilt = 0; twist = 0;
    }

    void Lean(float x, float z)
    {
        float m2 = x * x + z * z;
        if (m2 < 1e-4f) { tilt = 0; tiltCos = 1f; tiltSin = 0f; return; }
        float m = MathF.Sqrt(m2);
        tilt = Rad(m); tiltX = x / m; tiltZ = z / m;
        (tiltSin, tiltCos) = MathF.SinCos(tilt);
    }

    Vector3 W(Vector3 local)
    {
        if (tilt != 0)
        {
            float h = local.X * tiltX + local.Z * tiltZ;
            float d = h * (tiltCos - 1f) + local.Y * tiltSin;
            local = new Vector3(local.X + d * tiltX, local.Y * tiltCos - h * tiltSin, local.Z + d * tiltZ);
        }
        return origin + (right * local.X + Vector3.Up * local.Y + fwd * local.Z) * scale;
    }

    Vector3 WDir(Vector3 dir)
    {
        if (tilt != 0)
        {
            float h = dir.X * tiltX + dir.Z * tiltZ;
            float d = h * (tiltCos - 1f) + dir.Y * tiltSin;
            dir = new Vector3(dir.X + d * tiltX, dir.Y * tiltCos - h * tiltSin, dir.Z + d * tiltZ);
        }
        return new Vector3(
            right.X * dir.X + fwd.X * dir.Z,
            dir.Y,
            right.Z * dir.X + fwd.Z * dir.Z);
    }

    /// Hot-path zero-allocation mesh emission into `verts.A` with packed (patternId, metallic) in Color.A and meter-scale UVs.
    void EmitLocal(MeshKit3D.Vert[] part, Vector3 pos, Vector3 rx, Vector3 uy, Vector3 fz, float sx = 1f, float sy = 1f, float sz = 1f, byte partPat = 0)
    {
        if (Lod < 0.95f) part = kit.ForLod(part, Lod);
        int len = part.Length;
        if (len == 0) return;

        Vector3 wPos = W(pos);
        Vector3 nR = WDir(rx), nU = WDir(uy), nF = WDir(fz);
        float sRx = scale * sx, sUy = scale * sy, sFz = scale * sz;
        float wRx = nR.X * sRx, wRy = nR.Y * sRx, wRz = nR.Z * sRx;
        float wUx = nU.X * sUy, wUy = nU.Y * sUy, wUz = nU.Z * sUy;
        float wFx = nF.X * sFz, wFy = nF.Y * sFz, wFz = nF.Z * sFz;
        float oX = wPos.X, oY = wPos.Y, oZ = wPos.Z;

        if (Atlas != null && InstBatch != null && Atlas.TryGetPart(part, out int pid))
        {
            if (!ShadowOnly && palDirty) { InstBatch.PushPalette(palCols); palDirty = false; }
            InstBatch.Add(pid, new Instance3D
            {
                Row0 = new Vector4(wRx, wUx, wFx, oX),
                Row1 = new Vector4(wRy, wUy, wFy, oY),
                Row2 = new Vector4(wRz, wUz, wFz, oZ),
                Meta = new Vector4(ShadowOnly ? 0 : InstBatch.CurrentPalRow, partPat / 255f, 0f, 0f),
            });
            return;
        }

        verts.Reserve(len);
        var dst = verts.A;
        int n = verts.N;
        if (ShadowOnly)
        {
            for (int i = 0; i < len; i++)
            {
                ref readonly var v = ref part[i];
                dst[n++] = new VertexPNCT(
                    new Vector3(
                        oX + wRx * v.Pos.X + wUx * v.Pos.Y + wFx * v.Pos.Z,
                        oY + wRy * v.Pos.X + wUy * v.Pos.Y + wFy * v.Pos.Z,
                        oZ + wRz * v.Pos.X + wUz * v.Pos.Y + wFz * v.Pos.Z),
                    Vector3.Up, Color.White, Vector2.Zero);
            }
            verts.N = n;
            return;
        }

        float nRx = nR.X, nRy = nR.Y, nRz = nR.Z;
        float nUx = nU.X, nUy = nU.Y, nUz = nU.Z;
        float nFx = nF.X, nFy = nF.Y, nFz = nF.Z;
        var cols = palCols;
        var patAlpha = PatAlpha;
        int patBase = partPat * UnitMatTable.Slots;

        for (int i = 0; i < len; i++)
        {
            ref readonly var v = ref part[i];
            float vx = v.Pos.X, vy = v.Pos.Y, vz = v.Pos.Z;
            float px = oX + wRx * vx + wUx * vy + wFx * vz;
            float py = oY + wRy * vx + wUy * vy + wFy * vz;
            float pz = oZ + wRz * vx + wUz * vy + wFz * vz;

            float vnx = v.Norm.X, vny = v.Norm.Y, vnz = v.Norm.Z;
            float nx = nRx * vnx + nUx * vny + nFx * vnz;
            float ny = nRy * vnx + nUy * vny + nFy * vnz;
            float nz = nRz * vnx + nUz * vny + nFz * vnz;

            int m = v.MatId;
            ref readonly var mc = ref cols[m];
            int cr = (int)(mc.X * v.R); if ((uint)cr > 255u) cr = cr < 0 ? 0 : 255;
            int cg = (int)(mc.Y * v.G); if ((uint)cg > 255u) cg = cg < 0 ? 0 : 255;
            int cb = (int)(mc.Z * v.B); if ((uint)cb > 255u) cb = cb < 0 ? 0 : 255;
            uint packed = (uint)(cr | (cg << 8) | (cb << 16) | (patAlpha[patBase + m] << 24));

            dst[n++] = new VertexPNCT(
                new Vector3(px, py, pz),
                new Vector3(nx, ny, nz),
                new Color { PackedValue = packed },
                new Vector2(v.U, v.V));
        }
        verts.N = n;
    }

    /// Emit a bone mesh oriented from local `a` to `b` (part's +Y axis aligns with b - a, +Z aligns toward `fwdHint`).
    void EmitBone(MeshKit3D.Vert[] part, Vector3 a, Vector3 b, Vector3 fwdHint, float radialScale = 1f, byte partPat = 0)
    {
        var d = b - a;
        float len = d.Length();
        if (len < 1e-4f) return;
        if (seeing != null) NoteLimb(part, a, b);
        var uy = d / len;
        var rx = Vector3.Cross(uy, fwdHint);
        if (rx.LengthSquared() < 1e-4f) rx = Vector3.Cross(uy, Vector3.UnitX);
        rx.Normalize();
        var fz = Vector3.Normalize(Vector3.Cross(rx, uy));
        // Keep +Z pointing toward fwdHint even on downward bones (e.g. legs, so boot toes always point forward!).
        if (Vector3.Dot(fz, fwdHint) < 0) { rx = -rx; fz = -fz; }
        EmitLocal(part, a, rx, uy, fz, radialScale, len, radialScale, partPat);
    }

    /// Keep where a limb bone went: the upper bone's side by where it starts, the lower bone's by the joint it hangs from.
    void NoteLimb(MeshKit3D.Vert[] part, Vector3 a, Vector3 b)
    {
        var s = seeing!.Seen!;
        var lm = seeingLook!;
        bool arm = part == lm.UArm || part == lm.FArm;
        if (!arm && part != lm.Thigh && part != lm.Shin) return;
        int top = arm ? RagdollPool.ShL : RagdollPool.HipL, mid = arm ? RagdollPool.ElL : RagdollPool.KnL, end = arm ? RagdollPool.HaL : RagdollPool.FtL;
        Vector3 wa = W(a), wb = W(b);
        if (part == lm.UArm || part == lm.Thigh)
        {
            int side = a.X > 0 ? 1 : 0;
            s[top + side] = wa; s[mid + side] = wb;
            seeing.SeenMask |= 1 << (top + side) | 1 << (mid + side);
        }
        else
        {
            int side = Vector3.DistanceSquared(wa, s[mid + 1]) < Vector3.DistanceSquared(wa, s[mid]) ? 1 : 0;
            s[end + side] = wb;
            seeing.SeenMask |= 1 << (end + side);
        }
    }

    /// Emit a directional prop/weapon mesh whose local +Y points along `dir` with right-handed basis.
    void EmitDir(MeshKit3D.Vert[] part, Vector3 pos, Vector3 dir, float sx = 1f, float sy = 1f, float sz = 1f, byte partPat = 0)
    {
        if (dir.LengthSquared() < 1e-5f) dir = Vector3.UnitY;
        else dir = Vector3.Normalize(dir);
        var rx = Vector3.Cross(dir, Vector3.UnitY);
        if (rx.LengthSquared() < 1e-4f) rx = Vector3.UnitX;
        else rx.Normalize();
        var fz = Vector3.Normalize(Vector3.Cross(rx, dir));
        EmitLocal(part, pos, rx, dir, fz, sx, sy, sz, partPat);
    }

    /// Emit a weapon mesh with its cutting edge (local +Z for axes/scimitars/polearms, local +X for straight swords) aligned to `edgeHint`.
    void EmitWeapon(MeshKit3D.Vert[] part, Vector3 pos, Vector3 dir, Vector3 edgeHint, bool edgeAlongZ, float sx = 1f, float sy = 1f, float sz = 1f)
    {
        if (dir.LengthSquared() < 1e-5f) dir = Vector3.UnitY;
        else dir = Vector3.Normalize(dir);
        var e = edgeHint - dir * Vector3.Dot(edgeHint, dir);
        if (e.LengthSquared() < 1e-4f)
        {
            e = Vector3.Cross(dir, Vector3.UnitY);
            if (e.LengthSquared() < 1e-4f) e = Vector3.UnitX;
        }
        e.Normalize();
        Vector3 rx, fz;
        if (edgeAlongZ)
        {
            fz = e;
            rx = Vector3.Normalize(Vector3.Cross(dir, fz));
        }
        else
        {
            rx = e;
            fz = Vector3.Normalize(Vector3.Cross(rx, dir));
        }
        EmitLocal(part, pos, rx, dir, fz, sx, sy, sz);
    }

    static Vector3 RotX(Vector3 v, float deg)
    {
        float r = Rad(deg), c = MathF.Cos(r), s = MathF.Sin(r);
        return new Vector3(v.X, v.Y * c - v.Z * s, v.Y * s + v.Z * c);
    }

    static Vector3 RotZ(Vector3 v, float deg)
    {
        float r = Rad(deg), c = MathF.Cos(r), s = MathF.Sin(r);
        return new Vector3(v.X * c - v.Y * s, v.X * s + v.Y * c, v.Z);
    }

    static Vector3 RotY(Vector3 v, float deg)
    {
        float r = Rad(deg), c = MathF.Cos(r), s = MathF.Sin(r);
        return new Vector3(v.X * c + v.Z * s, v.Y, -v.X * s + v.Z * c);
    }

    static Vector3 Elbow(Vector3 shoulder, ref Vector3 hand, Vector3 pole)
    {
        var d = hand - shoulder;
        float len = d.Length(), most = (UpperArm + Forearm) * 0.999f;
        if (len < 1e-4f) return shoulder + Vector3.Normalize(pole) * UpperArm;
        var axis = d / len;
        if (len > most) { len = most; hand = shoulder + axis * len; }
        len = MathF.Max(len, MathF.Abs(UpperArm - Forearm) + 0.01f);
        float along = (UpperArm * UpperArm - Forearm * Forearm + len * len) / (2 * len);
        float up = MathF.Sqrt(MathF.Max(0, UpperArm * UpperArm - along * along));
        var bend = pole - axis * Vector3.Dot(pole, axis);
        bend = bend.LengthSquared() < 1e-6f ? Vector3.Cross(axis, Vector3.UnitY) : Vector3.Normalize(bend);
        return shoulder + axis * along + bend * up;
    }

    static Vector3 LegIK(Vector3 hip, ref Vector3 foot, Vector3 pole)
    {
        var d = foot - hip;
        float len = d.Length(), most = (Shank + Shank) * 0.996f;
        if (len < 1e-4f) return hip + new Vector3(0, -Shank, 0.05f);
        var axis = d / len;
        if (len > most) { len = most; foot = hip + axis * len; }
        len = MathF.Max(len, 0.08f);
        float along = len * 0.5f;
        float outDist = MathF.Sqrt(MathF.Max(0f, Shank * Shank - along * along));
        var bend = pole - axis * Vector3.Dot(pole, axis);
        bend = bend.LengthSquared() < 1e-6f ? Vector3.UnitZ : Vector3.Normalize(bend);
        return hip + axis * along + bend * outDist;
    }

    static (float Thigh, float Bend) Knee(int side, Puppet.Pose p)
    {
        if (p.Kneel) return side > 0 ? (85, 85) : (-5, 92);
        float a = p.Leg * side + p.Crouch * 50;
        return (a, p.Crouch * 95 + MathF.Max(0, -p.Leg * side) * p.Knees);
    }

    static float Sink(Puppet.Pose p)
    {
        if (p.Kneel) return Shank;
        if (p.Crouch <= 0) return 0;
        var (a, bend) = Knee(1, p with { Leg = 0 });
        return 2 * Shank - Shank * (MathF.Cos(Rad(a)) + MathF.Cos(Rad(a - bend)));
    }

    /// Draw a unit (human, non-human, mounted, or beast) in full 3D. Returns false only for ascended dead spirit wisps.
    public bool TryDraw(Unit u, float ground, Look? preLook = null)
    {
        bool drawn = DrawMan(u, ground, preLook);
        if (u.Crew != null && !u.Dead && !u.Fled)
            // Their looks are found here, one thread at a time: `Variety.Of` keeps a cache and the men are drawn from several.
            foreach (var m in u.Crew)
            {
                Look worn;
                lock (CrewLooks) worn = ExactLook ? m.Type.Look : Variety.Of(m);
                DrawMan(m, ground + m.Deck * Scale, worn);
            }
        return drawn;
    }

    static readonly object CrewLooks = new();

    bool DrawMan(Unit u, float ground, Look? preLook)
    {
        if (u.Fled || u.Raised) return true;
        if (u.Type.SidearmDamage > 0 && u.SidearmUntil > Now && Now > 0 && !u.Dead && !u.IsPlayer)
        {
            // A shooter hand to hand: the bow is put away and the knife is out, as the sim fights him.
            var bowman = u.Type;
            var drawn = (preLook ?? (ExactLook ? bowman.Look : Variety.Of(u))) with { Weapon = bowman.Sidearmed.Look.Weapon };
            u.Type = bowman.Sidearmed;
            try { return DrawMan(u, ground, drawn); } finally { u.Type = bowman; }
        }
        if (BattleScreen.ModelProtoMode > 0 && !ShadowOnly && !u.IsPlayer) { DrawModelProto(u, ground, BattleScreen.ModelProtoMode); return true; } // MODEL_PROTO (throwaway)
        var look = preLook ?? (ExactLook ? u.Type.Look : Variety.Of(u));
        float phase = Ease.Hash(u.Index);
        seeing = null;
        if (u.Dead)
        {
            float age = Now > 0 ? Now - u.DiedAt : 1f;
            if (age > BattleScreen.CorpseKeepSec) return false;
            if (ShadowOnly && age > 1.2f) return false; // settled corpses skip shadow pass
        }

        int palIdx = u.Palette;
        Color tint = !u.Dead && u.HitFlash > 0 ? new Color(255, 110, 110) : u.Routing ? new Color(165, 165, 165) : Color.White;
        if (!u.Dead && u.Poison > 0 && u.HitFlash <= 0) tint = Color.Lerp(tint, new Color(150, 230, 110), 0.4f);
        unitIdHash = Ease.Hash(u.Index * 37 + 11);

        // The battle's corpses lie still after their fall; everything else moves on from how it was last drawn (Motion.cs).
        motion = Now > 0 && (!u.Dead || Now - u.DiedAt < 1.5f) ? Motion.Of(u, Now) : null;
        bool near = Lod >= 0.36f || u.IsPlayer;
        joints = near ? motion : null;
        if (!near && !ShadowOnly) motion?.Forget();
        if (look.Beast || u.Type.Breed is "troll" or "ogre" or "giant" or "golem" or "minotaur" or "gargoyle" or "sallow" or "harrock" or "gorm" or "sodling" or "whinner" or "grubber") return DrawBeast3D(u, ground, tint, look);

        bool camel = u.Mounted && u.Horse?.Barding == "camel";
        if (!ShadowOnly) { UnitMatTable.Fill(palIdx, look.Visage, u.Coat, camel, tint, palCols, look.Face, Colours); UnitMatTable.Dress(u, tint, palCols); palDirty = true; }

        woman = look.Woman;
        phys = Physique.Of(u, look);
        float size = Scale * Physique.DrawnSize(u, look);

        // Shadow-map silhouette proxy (ShadowOnly && Lod < 0.14): ~68 tris keeps sun shadow passes fast while visible units always show their real gear.
        if (ShadowOnly && Lod < 0.14f && !u.Dead)
        {
            float spd = u.Mounted ? u.Speed : u.DrawVel.Length();
            float stride = spd > 0.3f ? MathF.Sin(u.DrawCycle * MathF.Tau) : 0f;
            float bob = spd > 0.3f ? MathF.Abs(stride) * 0.055f : 0f;
            float liftFar = ground;
            if (u.Mounted && !u.Horse!.Beast)
            {
                float hScale = HorseScale(u.Horse!.Barding);
                Frame(At(u), u.ViewHeading, ground + bob * 1.4f * Scale, Scale * hScale);
                EmitLocal(kit.LodHorse, Vector3.Zero, Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ);
                liftFar = ground + (Saddle * hScale + bob * 1.2f) * Scale;
            }
            else if (u.Mounted && u.Horse!.Beast)
            {
                liftFar = ground + DrawBeastMount3D(u, ground, tint);
                if (!ShadowOnly) { UnitMatTable.Fill(palIdx, look.Visage, u.Coat, false, tint, palCols, look.Face, Colours); UnitMatTable.Dress(u, tint, palCols); palDirty = true; }
            }
            Frame(At(u), u.ViewFacing, liftFar + (u.Mounted ? 0f : bob * size), size);
            if (!u.Mounted && spd > 0.3f) Lean(stride * 3.5f, Math.Clamp(spd * 2.5f, 0f, 10f));
            EmitLocal(kit.LodFoot, Vector3.Zero, Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ);
            return true;
        }

        var lm = kit.Resolve(look);
        if (lm.Mixes != null && !ExactLook && !u.IsPlayer && !u.IsLeader && !u.Hero) lm = kit.Mix(lm, KitMixOf(Variety.Seed(u)));

        if (!u.Dead && !ShadowOnly && joints != null && Ragdolls != null)
        {
            seeing = joints;
            seeingLook = lm;
            seeing.Seen ??= new Vector3[RagdollPool.RootL]; // limbs only: the trunk is filled in at death
            seeing.SeenMask = 0;
            seeing.SeenAt = Now;
        }

        if (u.Dead)
        {
            if (Ragdolls != null && Ragdolls.TryGet(u.Index, out var rag))
            {
                Accent(look);
                DrawRagdoll3D(u, rag, look, lm);
                return true;
            }
            motion?.Pose(-1, Motion.Arrive(u));
            Accent(look);
            DrawFallen3D(u, ground, size, phase, palIdx, look, lm);
            return true;
        }

        float mountTurn = u.Mounted ? MathHelper.WrapAngle(u.Heading - u.ViewHeading) : 0f;
        float lift = ground;
        if (u.Mounted && u.Horse!.Beast)
        {
            lift = ground + DrawBeastMount3D(u, ground, tint, mountTurn);
            UnitMatTable.Fill(palIdx, look.Visage, u.Coat, false, tint, palCols, look.Face, Colours);
            UnitMatTable.Dress(u, tint, palCols);
        }
        else if (u.Mounted)
            lift = ground + DrawHorse3D(At(u), ground, u.ViewHeading, u.DrawCycle, u.Speed, u.Horse!.Barding, Ease.Hash(u.Index), mountTurn, QadirTack(u, look.Kit));

        Accent(look);
        bool fpPlayer = FirstPerson && u.IsPlayer && !ShadowOnly && !u.Dead;
        if (fpPlayer && u.Mounted) Reins(u);

        var p = Puppet.PoseOf(u, Now, phase, Winner);
        if (FxPuppet is { Awe.Count: > 0 }) p = Puppet.Awed(FxPuppet.Awe, u, p, phase);

        // Phase 3.5 locomotion, banking, breathing, gallop crouch & combat recoil (3D-only, preserves headless PoseOf!)
        motion?.Pose(PoseKind(u, p, !u.Mounted && u.DrawVel.LengthSquared() > 0.1f, Now), Motion.Arrive(u));
        float speed = u.Mounted ? u.Speed : u.DrawVel.Length();
        float walkFactor = !u.Mounted ? Math.Clamp(speed / 1.5f, 0f, 1f) : 0f;
        float runFactor = !u.Mounted ? Math.Clamp((speed - 1.8f) / 2.8f, 0f, 1f) : 0f;
        float gallop = u.Mounted ? Math.Clamp((u.Speed - 2.2f) / 6.2f, 0f, 1f) : 0f;
        float legNorm = !u.Mounted ? Math.Clamp(speed / 0.9f, 0f, 1f) * MathF.Sin(u.DrawCycle * MathF.Tau) : 0f;
        float turnDelta = MathHelper.WrapAngle(u.Facing - u.ViewFacing);
        float bankX = u.Mounted
            ? Math.Clamp(mountTurn * (10f + 16f * gallop), -15f, 15f)
            : Math.Clamp(turnDelta * (8f + 15f * runFactor), -13f, 13f);
        float hitRecoil = u.HitFlash > 0 ? Math.Clamp(u.HitFlash / 0.15f, 0f, 1f) : 0f;
        float stagger = u.Action == UnitAction.Stagger ? 1f : 0f;
        bool bracedSpear = u.Braced && !u.Mounted && p.Armed && u.Action == UnitAction.None && Look.GripOf(u.Type.Look.Weapon) is Grip.Pole or Grip.Lance;
        if (bracedSpear && u.HasShield) p = p with { ShieldUp = true };
        float extraCrouch = !u.Mounted ? MathF.Max(bracedSpear ? 0.34f : p.ShieldUp ? 0.11f : 0f, stagger * 0.26f) : 0f;
        if (extraCrouch > 0f && p.Crouch < extraCrouch) p = p with { Crouch = extraCrouch };

        float couchK = MathHelper.SmoothStep(0f, 1f, u.CouchBlend);
        float gallopCrouch = u.Mounted && Rear <= 0 && u.Action != UnitAction.Windup
            ? gallop * MathHelper.Lerp(11f, 17f, couchK) + MathF.Sin(u.DrawCycle * MathF.Tau - 0.6f) * 3.5f * gallop
            : 0f;
        float stirrupBounce = u.Mounted ? MathF.Sin(u.DrawCycle * MathF.Tau - 0.35f) * 0.036f * gallop : 0f;
        // A bow in the saddle (Puppet3D.SaddleBow.cs): he rides the stride out in his knees so the upper body holds still.
        bool saddleBow = u.Mounted && p.Aim && Look.GripOf(look.Weapon) == Grip.Bow;
        if (saddleBow) { gallopCrouch *= 0.3f; stirrupBounce *= 0.35f; }
        float rise = saddleBow ? 0.03f + 0.06f * gallop : 0f; // up in the stirrups
        bool idleBreathOn = !u.Mounted && speed < 0.35f && u.Action == UnitAction.None;
        float breath = idleBreathOn ? MathF.Sin(Now * 2.1f + phase * MathF.Tau) : 0f;

        var at = At(u);
        lift += motion?.Hop ?? 0;
        float leanBack = 0;
        if (u.Mounted && Rear > 0)
        {
            float a = Rad(RearDeg * Rear);
            at -= new Vector2(MathF.Cos(u.ViewHeading), MathF.Sin(u.ViewHeading)) * Saddle * MathF.Sin(a) * Scale * 0.6f;
            lift += (MathF.Sin(a) * 0.7f - Saddle * (1 - MathF.Cos(a))) * Scale;
            leanBack = RearDeg * Rear * 0.8f;
        }

        // Mounted melee cuts lean out over the stirrup toward the struck side; gallop barrel rock pitches rider smoothly.
        float saddleSwingLeanX = u.Mounted && u.Action is UnitAction.Windup or UnitAction.Active
            ? (u.Swing == AttackDir.Left ? -11f : u.Swing == AttackDir.Right ? 11f : 0f)
            : 0f;
        float saddleSwingLeanZ = u.Mounted && u.Action == UnitAction.Active ? 9f : 0f;
        float horseRockDeg = u.Mounted && Rear <= 0 ? MathF.Sin(u.DrawCycle * MathF.Tau - 0.55f) * 3.8f * gallop * (saddleBow ? 0.3f : 1f) : 0f;
        float extraLeanZ = gallopCrouch + saddleSwingLeanZ + horseRockDeg - hitRecoil * 4f - stagger * 4f + (bracedSpear ? 28f : p.ShieldUp ? 5f : 0f);
        float extraLeanX = bankX + saddleSwingLeanX + stagger * (phase > 0.5f ? 5f : -5f);
        // A rider sits on his horse: hips and legs go where the horse goes, and he turns from the waist toward where he
        // looks (clamped to his weapon's saddle arc; a couched lance tracks only within MountCouchReach of the horse's nose).
        float frameYaw = u.Mounted ? u.ViewHeading : u.ViewFacing;
        float maxSeatTwist = MathHelper.Lerp(110f, MathHelper.ToDegrees(Battle.MountCouchReach), couchK);
        float seatTwist = saddleBow ? SaddleAim(u) : u.Mounted ? Math.Clamp(MathHelper.ToDegrees(MathHelper.WrapAngle(u.ViewFacing - u.ViewHeading)), -maxSeatTwist, maxSeatTwist) : 0f;
        float totalLeanX = p.LeanX + extraLeanX;
        float totalLeanZ = p.LeanZ - leanBack + extraLeanZ;
        // Split lean between grounded lower body and articulated spine from the waist!
        // On foot, keep the feet planted flat (only tiny base lean while running/staggered) and bend through the waist.
        float baseLeanFrac = u.Mounted ? 0.55f : bracedSpear ? 0.35f : (u.Action == UnitAction.Stagger ? 0.30f : walkFactor * 0.22f);
        float spineRoll = Math.Clamp(totalLeanX * (1f - baseLeanFrac), -28f, 28f);
        float spinePitch = Math.Clamp(totalLeanZ * (1f - baseLeanFrac), -26f, 34f);
        if (u.Mounted && SkinnedMesh3D.Warg(u)) spinePitch += 22f; // crouched over the neck, not sat like a knight
        spineRoll = Moved(MRoll, spineRoll);
        spinePitch = Moved(MPitch, spinePitch);
        // Over the pose: jolts, momentum, breath and the weight at rest (Motion.Body.cs), for men near enough to see it.
        var body = joints;
        float still = body?.Still ?? 0, weight = body?.Weight ?? 0, tired = body?.Tired ?? 0;
        if (body != null)
        {
            // Only the captain's spine is sprung. A soldier's pose already flinches him, and a spring on top made hands jump
            // (MotionFollowsFight); his head, arms and hips still answer. Tiredness and breath show on him at rest.
            float knocked = u.IsPlayer ? 1f : 0f;
            if (!u.IsPlayer) tired *= still;
            breath = body.Breath * (u.IsPlayer ? 1f : still);
            spineRoll += body.Lean.Z * knocked - weight * 4.2f * still;
            spinePitch += body.Lean.X * knocked - breath * 1.5f * still + tired * 6f;
            if (!u.Mounted) spinePitch += MathF.Sin(u.DrawCycle * MathF.Tau * 2f) * 2.2f * runFactor;
        }
        if (fpPlayer) spinePitch = spineRoll = 0;
        float sunk = u.Mounted ? 0 : Moved(MSink, Sink(p));
        Frame(at, frameYaw, lift + (p.Bob + stirrupBounce - sunk) * size, size);
        if (fpPlayer && !u.Mounted) origin -= fwd * 0.08f + Vector3.UnitY * 0.06f; // the eye stands clear of its own collar
        float leanX = Moved(MLean, totalLeanX * baseLeanFrac), leanZ = Moved(MLean + 1, totalLeanZ * baseLeanFrac);
        if (!fpPlayer || u.Mounted) Lean(leanX, leanZ); // first person: you look down past an upright chest

        // Spider web snare wrapping a caught unit.
        if (Now > 0 && Now < u.WebbedUntil && kit.WebSnare.Length > 0)
            EmitLocal(kit.WebSnare, new Vector3(0, u.Mounted ? 0.35f : 0f, 0), Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ);

        // 1. Semi-procedural directional foot-planting leg IK: feet plant and sweep along the actual local travel vector
        // (forward, diagonal, strafe, backpedal, or turn-in-place) so legs never moonwalk or ice-skate.
        float travelX = 0f, travelZ = 1f, dirBlend = 0f, travelPelvis = 0f;
        if (!u.Mounted && speed > 0.15f)
        {
            Vector2 vf = new(MathF.Cos(u.ViewFacing), MathF.Sin(u.ViewFacing)), vr = new(-vf.Y, vf.X);
            float vFwd = Vector2.Dot(u.DrawVel, vf), vSide = Vector2.Dot(u.DrawVel, vr);
            float inv = 1f / MathF.Max(speed, 1e-4f);
            travelX = vSide * inv;
            travelZ = vFwd * inv;
            dirBlend = Math.Clamp((speed - 0.18f) / 0.55f, 0f, 1f);
            // Align pelvis naturally toward forward-diagonal / strafe travel while keeping upper torso on target.
            float relAng = MathHelper.ToDegrees(MathF.Atan2(travelX, MathF.Abs(travelZ) + 0.15f));
            travelPelvis = Math.Clamp(relAng * (travelZ < -0.15f ? -0.45f : 0.62f), -32f, 32f) * dirBlend;
        }
        bool ranged = Look.Ranged(look.Weapon);
        // Combat footwork & athletic contrapposto: coil hips on windup, lunge lead foot on active strike, brace on block.
        bool replay = Motion.Replays(u);
        float recK = u.Action == UnitAction.Recover ? Motion.Recovered(u) : 0f;
        float aiStrikeK = replay ? Math.Clamp(recK / 0.22f, 0f, 1f) : -1f;
        float settle = u.Action == UnitAction.Recover && !replay && !ranged ? 1f - Ease.InOut(recK) : 0f; // the weight still on the lead foot after a blow
        bool isStriking = u.Action == UnitAction.Active || (aiStrikeK >= 0f && aiStrikeK < 1f);
        float activeProg = u.Action == UnitAction.Active ? Motion.Strike(u) : Math.Clamp(aiStrikeK, 0f, 1f);
        float swingSign = u.Swing == AttackDir.Left ? -1f : u.Swing == AttackDir.Right ? 1f : 0f;
        float coil = u.IsPlayer ? 18f : 14f, follow = u.IsPlayer ? 20f : 16f; // the captain's hips go further into it
        float combatPelvis = !u.Mounted ? (isStriking
            ? MathHelper.Lerp(swingSign * coil, -swingSign * follow, Ease.Out(MathF.Min(1f, activeProg * 1.7f))) // the hips go first
            : u.Action switch
            {
                UnitAction.Windup => swingSign * coil * Ease.InOut(MathF.Min(1f, Motion.WoundUp(u) * 1.4f)),
                UnitAction.Recover => -swingSign * follow * settle,
                UnitAction.Block => -14f,
                _ => -6f * (1f - dirBlend) + weight * 8f * still, // subtle natural three-quarter contrapposto when standing
            }) : 0f;
        float pelvisYaw = !u.Mounted ? travelPelvis + combatPelvis - legNorm * (5.5f + 5.0f * runFactor) * (1f - 0.35f * MathF.Abs(travelX) * dirBlend) : 0f;
        float idleWeightShift = body != null ? weight * 0.062f * still : idleBreathOn ? MathF.Sin(Now * 0.55f + phase * MathF.Tau) * 0.014f + 0.012f : 0f;
        float hipShiftX = !u.Mounted ? legNorm * (0.016f + 0.014f * runFactor) + idleWeightShift : 0f;
        // A thrust is driven with the whole body: drawn back over the rear foot, then thrown forward over the front one.
        float lunge = u.Mounted || u.Swing != AttackDir.Thrust || ranged ? 0f
            : isStriking ? MathHelper.Lerp(-0.6f, 1f, activeProg)
            : u.Action == UnitAction.Windup ? -0.6f * Ease.InOut(Motion.WoundUp(u))
            : settle;
        float hipShiftZ = lunge * 0.15f;
        float stanceDrop = !u.Mounted && !p.Kneel ? (isStriking ? MathHelper.Lerp(0.034f, 0.075f, activeProg) : settle > 0 ? MathHelper.Lerp(0.024f, 0.075f, settle) : u.Action == UnitAction.Block ? 0.046f : u.Action == UnitAction.Windup ? MathHelper.Lerp(0.024f, 0.034f, Motion.WoundUp(u)) : 0.024f * (1f - dirBlend)) : 0f;
        if (!u.Mounted)
        {
            bool useProcedural = !p.Kneel && u.Action != UnitAction.Stagger && (dirBlend > 0.02f || MathF.Abs(turnDelta) > 0.12f);
            float sinkY = Sink(p);
            var gait = Gait.Of(u, speed);
            bool backpedal = travelZ < -0.15f;
            float liftPeak = (0.10f + 0.17f * runFactor) * (backpedal ? 0.72f : 1f) * dirBlend;
            // The hips ride low enough that both feet can reach the ground, highest as they pass over the planted one.
            float strideDrop = !p.Kneel && u.Action != UnitAction.Stagger ? dirBlend * (gait.Half * gait.Half * 0.42f + MathF.Cos(u.DrawCycle * MathF.Tau * 2f) * 0.014f * (1f + runFactor)) : 0f;
            stanceDrop += strideDrop + (body == null ? 0 : Math.Clamp(body.Dip, -0.03f, 0.11f) * (u.IsPlayer ? 1f : 0.4f) + tired * 0.02f);
            float turnStep = dirBlend < 0.25f && MathF.Abs(turnDelta) > 0.12f ? MathF.Min(1f, MathF.Abs(turnDelta) * 2.5f) * (1f - dirBlend * 4f) : 0f;
            float groundY = MathF.Max(0f, sinkY);

            for (int side = -1; side <= 1; side += 2)
            {
                float legSign = legNorm * side;
                var hip = RotY(new Vector3(side * HipHalfX, HipY - stanceDrop + legSign * 0.014f * walkFactor, 0), pelvisYaw) + new Vector3(hipShiftX, 0, hipShiftZ);
                Vector3 knee, foot, toeFwd;
                if (useProcedural)
                {
                    float cyc = u.DrawCycle + (side > 0 ? 0f : 0.5f);
                    var (along, raised) = gait.Foot(cyc);
                    along *= dirBlend;
                    float footLift = liftPeak * raised, swingClear = side * 0.026f * raised * (0.4f + 0.6f * MathF.Abs(travelX));
                    // Turn-in-place step lift when pivoting on the spot.
                    if (turnStep > 0.01f)
                    {
                        float ts = MathF.Max(0f, MathF.Sin(Now * 11f + (side > 0 ? 0f : MathF.PI)));
                        footLift = MathF.Max(footLift, ts * 0.08f * turnStep);
                        along += MathF.Cos(Now * 11f + (side > 0 ? 0f : MathF.PI)) * 0.045f * turnStep;
                    }
                    float baseX = side * (HipHalfX + 0.008f) + swingClear;
                    float baseZ = p.ShieldUp ? (side < 0 ? 0.09f : -0.08f) : 0f;
                    foot = new Vector3(baseX + travelX * along, groundY + footLift, baseZ + travelZ * along);
                    // Heel first, then rolled off the toe.
                    float at01 = cyc - MathF.Floor(cyc);
                    float heel = MathF.Max(0f, 1f - at01 / 0.14f), push = MathF.Max(0f, 1f - MathF.Abs(at01 - gait.Duty) / 0.17f);
                    foot.Y += push * 0.055f * dirBlend;
                    float toeUp = (footLift > 0.02f ? 0.16f : 0f) + (heel * 0.42f - push * 0.75f) * dirBlend * (backpedal ? 0.3f : 1f);
                    var kneePole = RotY(new Vector3(side * 0.22f, 0.08f, 1f), pelvisYaw * 0.7f);
                    knee = LegIK(hip, ref foot, kneePole);
                    toeFwd = RotY(new Vector3(side * 0.24f, toeUp, 1f), pelvisYaw * 0.6f);
                }
                else if (!p.Kneel && u.Action != UnitAction.Stagger && p.Crouch < 0.35f)
                {
                    // Grounded athletic stance (contrapposto idle, combat lunge, or shield brace) solved via LegIK so feet stay flat!
                    // The blow is a step: the front foot draws in as he winds up, drives out past his guard, and comes home.
                    float restZ = MathHelper.Lerp(side < 0 ? 0.075f : -0.065f, side < 0 ? 0.23f : -0.20f, p.Guard) * (1f - 0.7f * p.Ease);
                    float coilZ = side < 0 ? 0.11f : -0.20f, stepZ = side < 0 ? 0.43f : -0.22f;
                    float lungeZ = bracedSpear
                        ? (side < 0 ? 0.26f : -0.24f)
                        : isStriking
                            ? MathHelper.Lerp(coilZ, stepZ, activeProg)
                            : settle > 0
                                ? MathHelper.Lerp(restZ, stepZ, settle)
                                : u.Action == UnitAction.Windup
                                    ? MathHelper.Lerp(restZ, coilZ, Ease.InOut(Motion.WoundUp(u)))
                                    : u.Action == UnitAction.Block || p.ShieldUp
                                        ? (side < 0 ? 0.12f : -0.10f)
                                        : restZ;
                    float stanceX = side * (HipHalfX + (bracedSpear ? 0.055f : isStriking || u.Action == UnitAction.Block ? 0.034f : 0.016f + 0.045f * p.Guard));
                    float step = side < 0 && isStriking ? MathF.Sin(activeProg * MathF.PI) * 0.09f : 0f; // lifted as it goes
                    foot = new Vector3(stanceX, groundY + step, lungeZ);
                    var kneePole = RotY(new Vector3(side * 0.28f, 0.06f, 1f), pelvisYaw * 0.65f);
                    knee = LegIK(hip, ref foot, kneePole);
                    toeFwd = RotY(new Vector3(side * (side < 0 ? 0.16f : 0.34f), 0f, 1f), pelvisYaw * 0.45f);
                }
                else
                {
                    var (a, bend) = Knee(side, p);
                    knee = hip + RotY(new Vector3(side * 0.015f, -Shank * MathF.Cos(Rad(a)), Shank * MathF.Sin(Rad(a))), pelvisYaw * 0.6f);
                    foot = knee + RotY(new Vector3(side * 0.018f, -Shank * MathF.Cos(Rad(a - bend)), Shank * MathF.Sin(Rad(a - bend))), pelvisYaw * 0.4f);
                    toeFwd = RotY(new Vector3(side * 0.22f, 0f, 1f), pelvisYaw * 0.4f);
                }
                int leg = MLegs + (side > 0 ? 12 : 0);
                hip = Moved(leg, hip); knee = Moved(leg + 3, knee); foot = Moved(leg + 6, foot); toeFwd = MovedDir(leg + 9, toeFwd);
                if (Lod >= 0.36f)
                {
                    EmitBone(lm.Thigh, hip, knee, toeFwd, LegRadial, lm.LegPat);
                    EmitBone(lm.Shin, knee, foot, toeFwd, LegRadial, lm.LegPat);
                }
                else
                {
                    EmitBone(lm.Shin, hip, foot, Vector3.UnitZ, LegRadial, lm.LegPat);
                }
            }
        }
        else if (Lod >= 0.36f)
        {
            // Astride the barrel: the hips close together in the saddle, the thighs run out and forward over the horse's
            // sides, the knee grips just outside the barrel, and the shin hangs back along the flank to the stirrup.
            string mount = u.Horse!.Barding;
            float barrel = (u.Horse.Beast ? BeastHalf(mount) * BeastSize(mount) + 0.03f : 0.33f * HorseScale(mount)) * Scale / size; // the barrel's half width in the rider's units
            float legTuck = gallop * 0.06f;
            float legBob = -stirrupBounce * 0.65f;
            for (int side = -1; side <= 1; side += 2)
            {
                var hip = new Vector3(side * 0.11f, 0.68f + rise, -0.16f - legTuck * 0.4f);
                var knee = new Vector3(side * (barrel + 0.07f), 0.34f + rise * 0.4f + legBob + legTuck * 0.5f, 0.09f + legTuck);
                var foot = new Vector3(side * (barrel + 0.02f), 0.00f + legBob * 1.2f + legTuck * 0.7f, -0.09f - legTuck * 0.6f);
                if (SkinnedMesh3D.Warg(u)) // knees up and forward, heels tucked into the ribs
                {
                    knee = new Vector3(side * (barrel + 0.05f), 0.52f + legBob, 0.17f);
                    foot = new Vector3(side * (barrel + 0.01f), 0.24f + legBob, -0.12f);
                }
                EmitBone(lm.Thigh, hip, knee, Vector3.UnitZ, LegRadial, lm.LegPat);
                EmitBone(lm.Shin, knee, foot, Vector3.UnitZ, LegRadial, lm.LegPat);
            }
        }
        if (fpPlayer && u.Mounted) return true;

        // 2. Determine combat + stride counter-rotation twist BEFORE torso!
        var grip = Look.GripOf(look.Weapon);
        bool isCrossbow = p.Armed && (p.Haul >= 0 || (grip == Grip.Crossbow && !u.Mounted));
        float gaitTwist = !u.Mounted ? legNorm * (u.IsPlayer ? 12f + 10f * runFactor : 9f + 9f * runFactor) : 0f;
        float combatTwist = isCrossbow ? 0f : (ranged && p.Aim) ? (24f + 20f * p.Draw) : (ranged || !p.Armed) ? 0f : Puppet.TwistOf(p);
        if (saddleBow)
        {
            combatTwist = Math.Clamp(seatTwist + SideOn(p.Draw), -125f, 95f) - seatTwist;
            // Tipped a little toward the mark, whichever way that is from the horse.
            float toMark = Rad(-combatTwist);
            spinePitch = 5f * MathF.Cos(toMark);
            spineRoll = 5f * MathF.Sin(toMark);
        }
        if (p.TwoHand && u.Action != UnitAction.None) combatTwist = Math.Clamp(combatTwist * 1.28f, -44f, 44f);
        if (p.ShieldUp && u.Action == UnitAction.Block) combatTwist -= 14f;
        combatTwist += p.Guard * (p.TwoHand ? 16f : 22f); // the left side leads
        twist = combatTwist + ((u.Action == UnitAction.None && !(ranged && p.Aim)) ? gaitTwist : gaitTwist * 0.2f) + seatTwist;

        float mountOffsetY = u.Mounted ? -0.14f + rise : -stanceDrop;
        // Articulated upper-body basis (pitch/roll/yaw around the waist pivot so feet stay flat on the ground!).
        static void Basis(float yawDeg, float pitchDeg, float rollDeg, out Vector3 rx, out Vector3 uy, out Vector3 fz)
        {
            rx = RotY(RotX(RotZ(Vector3.UnitX, -rollDeg), pitchDeg), yawDeg);
            uy = RotY(RotX(RotZ(Vector3.UnitY, -rollDeg), pitchDeg), yawDeg);
            fz = RotY(RotX(RotZ(Vector3.UnitZ, -rollDeg), pitchDeg), yawDeg);
        }
        twist = Moved(MTwist, twist) + (body?.Twist ?? 0) * (u.IsPlayer ? 1f : 0.4f) + (body?.Shrug ?? 0) * (u.IsPlayer ? 1f : still);
        Basis(twist, spinePitch, spineRoll, out var tR, out var tU, out var tF);
        float hipBlendYaw = MathHelper.Lerp(Moved(MPelvis, pelvisYaw), twist, 0.40f);
        Basis(hipBlendYaw, spinePitch * 0.35f, spineRoll * 0.35f, out var pelR, out var pelU, out var pelF);

        Vector3 waistPivot = new(hipShiftX * 0.75f, WaistY + mountOffsetY + breath * 0.008f, u.Mounted ? -0.14f : hipShiftZ);
        waistPivot = Moved(MWaist, waistPivot);
        float waistInMesh = (WaistY - TorsoLiftY) / TorsoScaleY;
        Vector3 torsoOrigin = waistPivot - tU * (waistInMesh * TorsoScaleY);
        Vector3 pelvisOrigin = waistPivot - pelU * (waistInMesh * TorsoScaleY);
        Vector3 TorsoPoint(Vector3 local) => waistPivot + tR * local.X + tU * (local.Y - WaistY) + tF * local.Z;
        Vector3 torsoPos = new(hipShiftX * 0.75f, mountOffsetY + breath * 0.008f, u.Mounted ? -0.14f : hipShiftZ);
        float syB = TorsoScaleY * (1f + breath * 0.012f), szB = TorsoScaleZ * (1f + breath * 0.018f);
        var chestMesh = lm.Chest;
        var skirtMesh = lm.Skirt;
        var shldMesh = lm.Shoulders;
        var padL = lm.PauldronL;
        var padR = lm.PauldronR;
        var beltMesh = lm.Belt;
        // Subtle deterministic per-soldier modular mix-and-match within companies (zero GC, off for player & showcase!)
        if (!ExactLook && !u.IsPlayer && !u.IsLeader && !u.Hero)
        {
            int seed = Variety.Seed(u);
            if (lm.ShldVarGroup == 1 && !lm.HasTabard) // Heavy plate knights without surcoats vary Gothic, Fluted & Dark plate harnesses!
            {
                if ((seed % 3) == 1 && kit.ChestPoolPlate.Length > 0) chestMesh = kit.ChestPoolPlate[Math.Abs(seed * 5 + 1) % kit.ChestPoolPlate.Length];
                if ((seed % 3) == 2 && kit.SkirtPoolPlate.Length > 0) skirtMesh = kit.SkirtPoolPlate[Math.Abs(seed * 13 + 2) % kit.SkirtPoolPlate.Length];
            }
            if (Detail == 0)
            {
                if (lm.BeltVarGroup > 0 && (seed & 3) != 0)
                {
                    var pool = lm.BeltVarGroup == 1 ? kit.BeltPoolLight : lm.BeltVarGroup == 2 ? kit.BeltPoolHeavy : kit.BeltPoolNorth;
                    if (pool.Length > 0) beltMesh = pool[Math.Abs(seed * 7 + 3) % pool.Length];
                }
                if (lm.ShldVarGroup > 0 && (seed % 4) == 1)
                {
                    var pool = lm.ShldVarGroup == 1 ? kit.ShldPoolKnight : kit.ShldPoolFoot;
                    if (pool.Length > 0)
                    {
                        var rig = pool[Math.Abs(seed * 11 + 5) % pool.Length];
                        shldMesh = rig.Collar; padL = rig.PauldronL; padR = rig.PauldronR;
                    }
                }
            }
        }
        static byte VaryPat(byte pat, int seed, int salt)
        {
            int h = Math.Abs(seed * 17 + salt * 31);
            return pat switch
            {
                MeshKit3D.PatBrushed => (h % 5) switch { 0 => MeshKit3D.PatBrushed, 1 => MeshKit3D.PatPlateFluted, 2 => MeshKit3D.PatPlateRiveted, 3 => MeshKit3D.PatPlateWorn, _ => MeshKit3D.PatSmooth },
                MeshKit3D.PatMail => (h & 1) == 0 ? MeshKit3D.PatMail : MeshKit3D.PatMailHeavy,
                MeshKit3D.PatScale => (h & 1) == 0 ? MeshKit3D.PatScale : MeshKit3D.PatScaleOrnate,
                MeshKit3D.PatQuilt => (h & 3) switch { 0 => MeshKit3D.PatQuilt, 1 => MeshKit3D.PatClothHerring, 2 => MeshKit3D.PatClothPadded, _ => MeshKit3D.PatClothCheck },
                _ => pat,
            };
        }
        bool varyTex = !ExactLook && !u.IsPlayer && !u.IsLeader && !u.Hero;
        int texSeed = varyTex ? Variety.Seed(u) : 0;
        byte chestPat = varyTex ? VaryPat(lm.ChestPat, texSeed, 1) : lm.ChestPat;
        byte skirtPat = varyTex ? VaryPat(lm.SkirtPat, texSeed, 2) : lm.SkirtPat;
        byte shldPat = varyTex ? VaryPat(lm.ShldPat, texSeed, 3) : lm.ShldPat;
        byte tabardPat = varyTex ? VaryPat(MeshKit3D.PatQuilt, texSeed, 4) : MeshKit3D.PatQuilt;
        // Pelts and trophies are their own colours: not the wearer's hair (beard and fur would be one mass), and not the
        // horse's coat (slots 11 and 12 on a man's armour are wolf and bear fur). Put back before the head and after the helm.
        var own = (Hair: palCols[10], Pale: palCols[11], Dark: palCols[12]);
        var fur = lm.IsHumanFace && !ShadowOnly ? (Hair: FurOf(look) * palCols[0], Pale: Rgb(150, 142, 130) * palCols[0], Dark: Rgb(96, 78, 62) * palCols[0]) : own;
        (palCols[10], palCols[11], palCols[12]) = fur; palDirty = true;
        Bloodied((body?.Gore ?? 0) * 0.6f);
        EmitLocal(chestMesh, torsoOrigin, tR, tU, tF, TorsoScaleX, syB, szB, chestPat);
        Unbloodied();
        if (skirtMesh.Length > 0 && Lod >= 0.24f)
            EmitLocal(skirtMesh, pelvisOrigin, pelR, pelU, pelF, TorsoScaleX * 1.02f, TorsoScaleY, TorsoScaleZ, skirtPat);
        if (shldMesh.Length > 0 && Lod >= 0.48f && !fpPlayer)
        {
            EmitLocal(shldMesh, torsoOrigin, tR, tU, tF, TorsoScaleX, syB, szB, shldPat);
        }
        if (lm.TabardPanel.Length > 0 && Lod >= 0.36f) EmitLocal(lm.TabardPanel, pelvisOrigin, pelR, pelU, pelF, TorsoScaleX, TorsoScaleY, TorsoScaleZ, tabardPat);
        if (beltMesh.Length > 0 && Lod >= 0.60f) EmitLocal(beltMesh, pelvisOrigin, pelR, pelU, pelF, TorsoScaleX, TorsoScaleY, szB);
        // Arms only on a surcoat's breast (a real tabard), following its cloth: never on bare armour, leather or the belt's apron.
        if (lm.HasTabard && lm.Surcoat && Lod >= 0.72f)
        {
            var emb = Arms != null ? System.Array.Empty<MeshKit3D.Vert>() : EmblemOf(palIdx);
            if (Arms != null && !ShadowOnly) EmitWorn(Arms, chestMesh, torsoOrigin, tR, tU, tF, TorsoScaleX, syB, szB);
            if (emb.Length > 0)
                EmitLocal(emb, TorsoPoint(new Vector3(0, 1.03f * TorsoScaleY + TorsoLiftY, 0.186f * TorsoScaleZ)), tR, tU, tF, 0.48f, 0.48f, 0.65f);
        }
        (palCols[10], palCols[11], palCols[12]) = own; palDirty = true;
        if (fpPlayer) return true; // the head is the eye's own, and the arms (Puppet3D.FirstPerson.cs)
        if (lm.HasCape && Lod >= 0.60f)
        {
            // Secondary motion: speed-driven cape billow, flutter, and turn-delta whip lag around the shoulder pin!
            float capeSpeed = Math.Clamp(speed, 0f, 10f);
            float capePitch = Math.Clamp(capeSpeed * 2.2f + (u.Action == UnitAction.Recover ? 7f : 0f), 0f, 20f)
                + MathF.Sin(Now * (5.2f + capeSpeed * 1.25f) + phase * 11f) * (1.8f + capeSpeed * 0.55f);
            float capeYaw = twist + Math.Clamp(-MathHelper.ToDegrees(u.Mounted ? mountTurn : turnDelta) * 0.65f, -24f, 24f)
                + MathF.Sin(Now * 3.6f + phase * 7f) * (1.8f + capeSpeed * 0.55f);
            Vector3 cR = RotY(Vector3.UnitX, capeYaw);
            Vector3 cU = RotY(RotX(Vector3.UnitY, capePitch), capeYaw);
            Vector3 cF = RotY(RotX(Vector3.UnitZ, capePitch), capeYaw);
            Vector3 pin = TorsoPoint(new Vector3(0, 1.29f * TorsoScaleY + TorsoLiftY, -0.145f * TorsoScaleZ));
            Vector3 capeOrigin = pin - (cU * (1.29f * TorsoScaleY) + cF * (-0.145f * TorsoScaleZ));
            EmitLocal(kit.Cape, capeOrigin, cR, cU, cF, TorsoScaleX * 0.96f, TorsoScaleY, TorsoScaleZ, MeshKit3D.PatQuilt);
        }

        // 3. Head + Helm + Plume (with turn look-ahead, counter-stabilized pitch, hit recoil snap, free-look tracking, and plume whip lag)
        float headYaw = p.Look + Math.Clamp(MathHelper.ToDegrees(turnDelta) * 0.45f, -22f, 22f) + (ranged && p.Aim ? seatTwist : (twist - seatTwist) * 0.4f + seatTwist);
        float headPitch = -hitRecoil * 18f - stagger * 10f + (p.ShieldUp ? 6f : 0f) + 14f * p.Cover - gallopCrouch * 0.45f - spinePitch * 0.25f;
        if (u.IsPlayer && !FirstPerson)
        {
            // When Free-Look is held in third person, the captain's actual 3D head turns smoothly to look over his shoulder!
            headYaw += Math.Clamp(-MathHelper.ToDegrees(PlayerHeadYaw), -72f, 72f);
            headPitch += Math.Clamp(MathHelper.ToDegrees(PlayerHeadPitch) * 0.7f, -30f, 30f);
        }
        headYaw = Moved(MHead, headYaw); headPitch = Moved(MHead + 1, headPitch);
        if (body != null)
        {
            headYaw += body.Head.Y + body.Glance * still;
            headPitch += body.Head.X + breath * 0.7f * still - tired * 7f;
        }
        Vector3 hR = RotY(Vector3.UnitX, headYaw);
        Vector3 hU = RotY(RotX(Vector3.UnitY, headPitch), headYaw);
        Vector3 hF = RotY(RotX(Vector3.UnitZ, headPitch), headYaw);
        Vector3 headPos = TorsoPoint(new Vector3(0, HeadY + HeadLift(lm) + breath * 0.012f, 0.012f) + lm.HeadShift);
        if (!lm.FullEnclosedHelm)
        {
            if (lm.IsHumanFace && (Lod >= 0.60f || lm.Woman) && kit.HasFaces)
                EmitHumanHead(look, lm, Variety.Seed(u), headPos, hR, hU, hF, HeadSize(lm), Motion.Blink(Variety.Seed(u), Now, u.Dead ? Now - u.DiedAt : -1));
            else
                EmitLocal(lm.Head, headPos, hR, hU, hF, HeadScale * lm.HeadMul, HeadScale * lm.HeadMul, HeadScale * lm.HeadMul);
        }
        if (lm.Helm.Length > 0)
        {
            (palCols[10], palCols[11], palCols[12]) = fur; palDirty = true;
            EmitLocal(lm.Helm, headPos, hR, hU, hF, HeadScale * lm.HeadMul, HeadScale * lm.HeadMul, HeadScale * lm.HeadMul);
            (palCols[10], palCols[11], palCols[12]) = own; palDirty = true;
        }
        if (lm.HasPlume && Lod >= 0.72f)
        {
            float pSpeed = Math.Clamp(speed, 0f, 10f);
            float pPitch = Math.Clamp(pSpeed * 3.6f, 0f, 30f) + MathF.Sin(Now * (7.2f + pSpeed * 1.5f) + phase * 13f) * (2.4f + pSpeed * 0.75f) - hitRecoil * 16f;
            float pYaw = headYaw + Math.Clamp(-MathHelper.ToDegrees(u.Mounted ? mountTurn : turnDelta) * 0.75f, -26f, 26f)
                + MathF.Sin(Now * 4.8f + phase * 9f) * (2.0f + pSpeed * 0.55f);
            Vector3 pR = RotY(Vector3.UnitX, pYaw);
            Vector3 pU = RotY(RotX(Vector3.UnitY, headPitch - pPitch), pYaw);
            Vector3 pF = RotY(RotX(Vector3.UnitZ, headPitch - pPitch), pYaw);
            Vector3 plumePos = headPos + hU * (0.19f * HeadScale) - hF * 0.01f;
            EmitLocal(kit.Plume, plumePos, pR, pU, pF, 0.80f, 0.80f, 0.80f);
        }

        // 4. Arms, Weapon, Shield, Quivers & Special Combat Stances
        Vector3 Shoulder(int side) => TorsoPoint(new Vector3(side * ShoulderX, ShoulderY + breath * 0.022f, side * breath * 0.003f));
        Vector3 ArmEnd(int side, float alphaDeg, float yawDeg, float reach)
        {
            var sh = Shoulder(side);
            float a = Rad(alphaDeg);
            return sh + RotY(new Vector3(0, -MathF.Cos(a), MathF.Sin(a)), yawDeg + twist) * (UpperArm + Forearm) * reach;
        }
        (Vector3 El, Vector3 Hand) DrawArm(int side, Vector3 hand, Vector3? customPole = null, Vector3? wristHint = null)
        {
            var sh = Shoulder(side);
            if (Lod >= 0.48f)
            {
                var pole = customPole ?? RotY(new Vector3(side * 0.55f, -0.45f, -0.72f), twist);
                var el = Elbow(sh, ref hand, pole);
                // Orient UArm +Z into the elbow fold so the plate couter (-Z) always caps the outside point of the elbow.
                var uarmFwd = hand - el;
                if (uarmFwd.LengthSquared() < 1e-4f) uarmFwd = Vector3.UnitZ;
                EmitBone(lm.UArm, sh, el, uarmFwd, ArmRadial, lm.LimbPat);
                EmitBone(lm.FArm, el, hand, wristHint ?? Vector3.UnitZ, ArmRadial, lm.LimbPat);
                EmitPauldron(side < 0 ? padL : padR, sh, el, tR, tU, tF, shldPat);
                return (el, hand);
            }
            else
            {
                EmitBone(lm.FArm, sh, hand, wristHint ?? Vector3.UnitZ, ArmRadial, lm.LimbPat);
                return (Vector3.Lerp(sh, hand, 0.5f), hand);
            }
        }

        // Crossbow spanning & aiming
        if (isCrossbow)
        {
            bool powder = Weapons.Of(look.Weapon).Has("powder");
            if (!powder && Detail == 0 && kit.Quiver.Length > 0)
                EmitLocal(kit.Quiver, TorsoPoint(new Vector3(-0.09f, 1.24f, -0.17f)), tR, tU, tF);
            if ((u.HasShield || lm.BackShield) && lm.HasShield && Detail == 0 && look.Shield is not ("pavise" or "ship_pavise"))
                EmitShield(lm, palIdx, TorsoPoint(new Vector3(0.04f, 1.14f, -0.19f)), 180f + twist, 0, true);
            else if (u.HasShield && lm.HasShield && look.Shield is "pavise" or "ship_pavise" && Detail == 0)
                EmitShield(lm, palIdx, TorsoPoint(new Vector3(0.03f, 1.10f, -0.20f)), 180f + twist, u.StuckArrows, true);

            if (powder && p.Haul >= 0)
            {
                // Loading: the gonne stood on its butt, the right hand steadying it, the left ramming the charge home.
                var up = Vector3.Normalize(new Vector3(-0.04f, 1f, 0.06f));
                var butt = TorsoPoint(new Vector3(0.05f, 0.62f, 0.34f));
                up = MovedDir(MWeapon, up);
                butt = Moved(MEdge, butt);
                DrawArm(1, Moved(MHand, butt + up * 0.22f));
                DrawArm(-1, Moved(MOff, butt + up * (1.22f - 0.26f * p.Haul)));
                EmitDir(lm.Weapon, butt, up);
                return true;
            }

            if (p.Haul >= 0)
            {
                // Spanning: prod down at feet, both hands hauling the bowstring up to the nut.
                var down = Vector3.Normalize(new Vector3(0, -1f, 0.08f));
                var butt = TorsoPoint(new Vector3(0.02f, 1.05f, 0.36f));
                float y = MathHelper.Lerp(0.46f, 0.94f, p.Haul);
                DrawArm(1, Moved(MHand, new Vector3(0.07f, y, 0.38f)));
                DrawArm(-1, Moved(MOff, new Vector3(-0.06f, y, 0.38f)));
                down = MovedDir(MWeapon, down);
                butt = Moved(MEdge, butt);
                EmitDir(lm.Weapon, butt + down * 0.14f, down);
                return true;
            }

            var xDir = Vector3.Normalize(Vector3.Lerp(new Vector3(-0.22f, 0.12f, 0.96f), Vector3.UnitZ, p.Draw));
            var xAt = TorsoPoint(Vector3.Lerp(new Vector3(0.14f, 1.16f, 0.14f), new Vector3(0.11f, 1.44f, 0.08f), p.Draw));
            xDir = MovedDir(MWeapon, xDir); xAt = Moved(MEdge, xAt);
            var xHand = Moved(MHand, xAt + xDir * 0.12f);
            FpRig.SolveTwoHand(Shoulder(1), Shoulder(-1), ref xHand, ref xDir, 0.26f, out var xOff);
            (_, xHand) = DrawArm(1, xHand, null, Vector3.UnitY);
            DrawArm(-1, xOff, null, xDir);
            EmitDir(lm.Weapon, xHand - xDir * 0.06f, xDir);
            if (!powder && p.Draw > 0.95f && u.Action != UnitAction.Recover && Detail == 0 && kit.Arrow.Length > 0)
            {
                EmitDir(kit.Arrow, xHand + xDir * 0.12f + Vector3.Up * 0.04f, xDir, 1.15f, 0.62f, 1.15f);
                NoteArrow?.Invoke(W(xHand + xDir * 0.12f + Vector3.Up * 0.04f), WDir(xDir));
            }
            return true;
        }

        // Bow drawing & loose
        if (ranged && p.Aim)
        {
            if (Detail == 0 && kit.Quiver.Length > 0 && lm.Kit?.StartsWith("eyrie_") != true) // the Eyries wear their own
                EmitLocal(kit.Quiver, TorsoPoint(u.Mounted ? HipQuiver : new Vector3(-0.09f, 1.24f, -0.17f)), tR, tU, tF);
            if ((u.HasShield || lm.BackShield) && lm.HasShield && Detail == 0)
                EmitShield(lm, palIdx, TorsoPoint(new Vector3(0.04f, 1.14f, -0.19f)), 180f + twist, 0, true);

            bool loosed = u.Action == UnitAction.Recover;
            float draw = loosed ? 0f : Math.Clamp(p.Draw, 0f, 1f);
            BowHands? saddle = saddleBow ? SaddleBowHands(u, seatTwist, draw, Shoulder(-1), TorsoPoint(new Vector3(0f, 1.47f, 0f)), TorsoPoint(HipQuiver)) : null;
            var bowHand = saddle?.Bow ?? Shoulder(-1) + Vector3.Normalize(new Vector3(0.04f, 0.05f + 0.04f * draw, 1f)) * (UpperArm + Forearm) * 0.94f;
            bowHand = Moved(MOff, bowHand);
            if (body != null) bowHand += Vector3.Clamp(body.Off, new(-0.15f), new(0.15f)) + new Vector3(0, breath * 0.006f, 0);
            Vector3 bowUp = saddle?.Up ?? Vector3.Normalize(new Vector3(0.16f, 1f, 0f));
            Vector3 bowRt = saddle?.Right ?? Vector3.Normalize(new Vector3(1f, -0.16f, 0f));
            Vector3 bowFwd = saddle?.Fwd ?? Vector3.UnitZ;
            (_, bowHand) = DrawArm(-1, bowHand, saddle?.BowPole ?? new Vector3(-0.75f, -0.25f, -0.45f), -bowRt);

            // Slight natural bow cant (12 deg) + flexing limbs + live drawn bowstring to the draw hand.
            var bowMesh = lm.Weapon.Length > 0 ? lm.Weapon : kit.Bow;
            if (Detail == 0)
                EmitBentBow(Unstrung(bowMesh), bowHand, bowRt, bowUp, bowFwd, 1f, 1f, 1f, draw);
            else
                EmitLocal(bowMesh, bowHand, bowRt, bowUp, bowFwd);

            var cheek = TorsoPoint(new Vector3(0.07f, 1.44f, 0.03f));
            var nockStart = bowHand + new Vector3(0.02f, 0f, -0.18f);
            var drawHand = saddle?.Draw ?? (loosed ? cheek + new Vector3(0.11f, 0.03f, -0.14f) : Vector3.Lerp(nockStart, cheek, draw));
            drawHand = Moved(MHand, drawHand) + (body == null ? Vector3.Zero : Vector3.Clamp(body.Hand, new(-0.15f), new(0.15f)));
            if (!loosed && draw > 0.9f) drawHand += new Vector3(MathF.Sin(Now * 37f + phase * 9f), MathF.Sin(Now * 29f), 0) * (0.004f + 0.012f * tired); // the tremble at full draw
            (_, drawHand) = DrawArm(1, drawHand, saddle?.DrawPole ?? RotY(new Vector3(0.55f, -0.65f, -0.55f), twist * 0.5f), bowUp); // the elbow out and back behind the arrow, level with it

            if (Detail == 0)
            {
                float tipY = 0.64f * BowSpan(bowMesh) * (1f - 0.07f * draw);
                float tipBack = 0.17f + 0.12f * draw;
                bool onString = saddle?.OnString ?? (!loosed && draw > 0.02f);
                Vector3 strMid = onString ? drawHand : bowHand - bowFwd * 0.17f;
                foreach (float end in new[] { -tipY, tipY })
                    Cord(bowHand + bowUp * end - bowFwd * tipBack, strMid, 0.003f, new Vector3(0.86f, 0.82f, 0.70f));
                if ((saddle?.Arrow ?? !loosed) && kit.Arrow.Length > 0)
                {
                    var arrowVec = (bowHand + bowRt * 0.025f) - drawHand;
                    var arrowDir = arrowVec.LengthSquared() > 1e-4f ? Vector3.Normalize(arrowVec) : Vector3.UnitZ;
                    EmitDir(kit.Arrow, drawHand, arrowDir, 1f, 0.98f, 1f);
                    NoteArrow?.Invoke(W(drawHand), WDir(arrowDir));
                }
            }
            return true;
        }

        var wHand = ArmEnd(1, p.ArmA + (stagger > 0 ? 18f : 0f), p.Yaw - twist + (stagger > 0 ? 16f : 0f), p.Reach);
        var wDir = RotY(new Vector3(0, MathF.Sin(Rad(p.WeapB)), MathF.Cos(Rad(p.WeapB))), p.Yaw);
        if (wDir.LengthSquared() < 1e-4f) wDir = Vector3.UnitY;
        wDir.Normalize();
        if ((grip == Grip.Pole || u.Swing == AttackDir.Thrust && u.Action is UnitAction.Windup or UnitAction.Active or UnitAction.Recover) && u.HasShield && !u.Mounted) wHand += RotY(new Vector3(0.13f, 0f, 0f) * p.Guard, twist); // shaft or point runs outside the shield
        // Pillar 4 P4.3: braced anti-cavalry spear stance — right hand forward past shield rim, long spear angled ~30 deg straight forward at horse chest height.
        if (bracedSpear)
        {
            wHand = TorsoPoint(new Vector3(0.34f, 0.94f, 0.40f));
            wDir = Vector3.Normalize(new Vector3(0.14f, 0.48f, 0.865f));
        }

        bool poleForwardGrip = p.TwoHand && p.Armed && lm.OffHandForward && p.WeapB <= 85f;
        // A one-hand weapon in two: a sword's second hand takes the pommel, just under the first; an axe or mace has no haft
        // below the fist, so it goes up the shaft.
        bool upHaft = p.TwoHand && p.Armed && grip is Grip.One && !(look.Weapon.Contains("sword") || look.Weapon.Contains("sabre") || look.Weapon.Contains("blade") || look.Weapon.Contains("scimitar"));
        poleForwardGrip |= upHaft;
        float offGrip = upHaft ? 0.24f : grip is Grip.One ? 0.11f : lm.OffHandOffset;

        // Authentic lance rig: upright stirrup/thigh carry at rest, tucked firmly under the right arm when couched,
        // and straight-axis thrusting (never sword-slashing) when attacking.
        bool lanceRig = p.Armed && (grip == Grip.Lance || (u.Mounted && couchK > 0.01f));
        float lanceThrust = 0f;
        if (lanceRig && couchK <= 0.01f && u.Action is UnitAction.Windup or UnitAction.Active or UnitAction.Recover)
        {
            lanceThrust = u.Action switch
            {
                UnitAction.Windup => -Math.Clamp(1f - u.ActionTimer / MathF.Max(0.05f, u.WindupDuration), 0f, 1f),
                UnitAction.Active => MathHelper.Lerp(-0.7f, 1f, Math.Clamp(u.SwingProgress / 0.65f, 0f, 1f)),
                UnitAction.Recover => MathHelper.Lerp(0.85f, 0f, Math.Clamp(1f - u.ActionTimer / MathF.Max(0.05f, u.Type.Recover), 0f, 1f)),
                _ => 0f,
            };
        }
        bool lanceAttacking = lanceRig && couchK <= 0.01f && u.Action is UnitAction.Windup or UnitAction.Active or UnitAction.Recover;

        // Captain's commanding 3P salute when issuing Charge / Follow / Hold orders or rallying while idle.
        float saluteK = 0f;
        bool playerSalute = u.IsPlayer && !FirstPerson && PlayerSalute != SaluteKind.None && PlayerSaluteT > 0f
            && u.Action == UnitAction.None && !u.Charging && !ranged && !lanceRig && p.Armed;
        if (playerSalute)
        {
            saluteK = PlayerSaluteT < 0.25f ? Ease.Out(PlayerSaluteT / 0.25f) : PlayerSaluteT > 0.72f ? 1f - Ease.InOut((PlayerSaluteT - 0.72f) / 0.28f) : 1f;
            if (PlayerSalute == SaluteKind.PointForward)
            {
                wHand = Vector3.Lerp(wHand, TorsoPoint(new Vector3(0.24f, 1.38f, 0.44f)), saluteK);
                wDir = Vector3.Normalize(Vector3.Lerp(wDir, new Vector3(0.06f, 0.42f, 0.90f), saluteK));
            }
            else if (PlayerSalute == SaluteKind.HoistSword)
            {
                wHand = Vector3.Lerp(wHand, TorsoPoint(new Vector3(0.26f, 1.64f, 0.24f)), saluteK);
                wDir = Vector3.Normalize(Vector3.Lerp(wDir, new Vector3(0.10f, 0.96f, 0.24f), saluteK));
            }
        }

        wDir = MovedDir(MWeapon, wDir);
        if (!lanceRig) wHand = Moved(MHand, wHand);
        Vector3 carried = Vector3.Zero, offCarried = Vector3.Zero;
        if (body != null)
        {
            // Knocked or carried on, breathing, and lower as he tires.
            var rest = new Vector3(weight * 0.014f * still, breath * 0.02f - tired * 0.09f, MathF.Sin(Now * 0.9f + phase * 7f) * 0.012f * still);
            var knock = RotY(Vector3.Clamp(body.Hand, new(-0.22f), new(0.22f)), twist);
            carried = knock + rest + RotY(body.Fidget, twist);
            offCarried = RotY(Vector3.Clamp(body.Off, new(-0.2f), new(0.2f)), twist) + rest * 0.7f;
            if (!lanceRig) wHand += carried;
            wDir = Vector3.Normalize(wDir + knock * 1.4f);
        }

        // Precompute edge orientation so the right gauntlet aligns its knuckles to the weapon's grip & cutting plane.
        Vector3 edgeHint = MovedDir(MEdge, Puppet.EdgeOf(u, p, phase, lm.BladeReach));
        if (p.TwoHand && p.Armed && !lanceRig)
            FpRig.SolveTwoHand(Shoulder(1), Shoulder(-1), ref wHand, ref wDir, poleForwardGrip ? offGrip : -offGrip, out _);

        if (lanceRig)
        {
            var uprightHand = TorsoPoint(new Vector3(0.28f, u.Mounted ? 1.06f : 1.02f, 0.22f));
            var couchedHand = TorsoPoint(new Vector3(0.32f, 1.14f, 0.28f));
            var thrustHand = TorsoPoint(new Vector3(
                MathHelper.Lerp(0.34f, 0.26f, (lanceThrust + 1f) * 0.5f),
                1.14f,
                MathHelper.Lerp(-0.06f, 0.56f, (lanceThrust + 1f) * 0.5f)));
            var targetHand = lanceAttacking ? thrustHand : Vector3.Lerp(uprightHand, couchedHand, couchK);
            wHand = Moved(MHand, targetHand) + carried;
            var elbowPole = lanceAttacking
                ? new Vector3(0.58f, 0.06f, -0.82f)
                : Vector3.Lerp(new Vector3(0.46f, -0.34f, -0.20f), new Vector3(0.55f, 0.08f, -0.88f), couchK);
            (_, wHand) = DrawArm(1, wHand, elbowPole, Vector3.UnitY);
        }
        else (_, wHand) = DrawArm(1, wHand, null, edgeHint);

        bool shieldArm = p.Armed && u.HasShield && !ranged && !p.TwoHand && couchK < 0.5f;
        float shieldStrideBob = !u.Mounted ? legNorm * (0.032f + 0.025f * runFactor) : 0f;
        Vector3 offHand;
        if (p.TwoHand && p.Armed && !lanceRig)
        {
            // Keep the off-hand locked directly to the post-IK weapon hilt/shaft so it never slips off during swings.
            offHand = FpRig.ClampReach(Shoulder(-1), wHand + wDir * (poleForwardGrip ? offGrip : -offGrip));
        }
        else
        {
            offHand = shieldArm
                ? (p.ShieldUp
                    ? TorsoPoint(new Vector3(-0.06f, 1.26f + hitRecoil * 0.06f, 0.35f - hitRecoil * 0.07f))
                    : TorsoPoint(Vector3.Lerp(new Vector3(-0.24f - stagger * 0.10f, 1.07f + p.OffA * 0.002f + MathF.Abs(shieldStrideBob) * 0.35f, 0.19f - shieldStrideBob - hitRecoil * 0.08f),
                        new Vector3(-0.12f, 1.17f, 0.33f - hitRecoil * 0.08f), p.Guard)))
                : ArmEnd(-1, p.OffA + stagger * 22f, -twist - stagger * 18f, p.OffReach);
            if (!shieldArm && p.Ease > 0) // at ease the free arm simply hangs, a little clear of the hip
                offHand = Vector3.Lerp(offHand, Shoulder(-1) + RotY(new Vector3(-0.045f, -0.57f, 0.04f), twist), p.Ease);
            if (playerSalute && PlayerSalute == SaluteKind.HoldRaise)
                offHand = Vector3.Lerp(offHand, TorsoPoint(new Vector3(-0.22f, 1.44f, 0.32f)), saluteK);
            if (shieldArm && p.Cover > 0) offHand = Vector3.Lerp(offHand, TorsoPoint(new Vector3(-0.07f, 1.47f - hitRecoil * 0.05f, 0.34f)), p.Cover);
            offHand = Moved(MOff, offHand);
            // The shield makes way for his own blow, out to his left and back, and a spearman's stays wide of the shaft.
            if (shieldArm && !p.ShieldUp)
            {
                float aside = u.Action switch
                {
                    UnitAction.Windup => Ease.InOut(Motion.WoundUp(u)),
                    UnitAction.Active => 1f,
                    UnitAction.Recover => 1f - Ease.InOut(Motion.Recovered(u)),
                    _ => 0f,
                };
                offHand += RotY(new Vector3(-0.17f, 0.02f, -0.1f) * aside, twist);
                if (grip == Grip.Pole) offHand += RotY(new Vector3(-0.14f, -0.03f, 0f) * p.Guard, twist);
            }
            offHand += offCarried;
            if (p.Armed && !u.Mounted && Weapons.Of(u.Type.Look.Weapon).Has("paired")) offHand = TorsoPoint(new Vector3(-0.24f, 1.06f, 0.32f));
        }
        Vector3? offPole = p.TwoHand && p.Armed
            ? RotY(new Vector3(-0.68f, -0.42f, -0.45f), twist * 0.65f)
            : shieldArm && p.ShieldUp
                ? new Vector3(-0.75f, -0.55f, -0.35f)
                : !shieldArm && p.Ease > 0.5f
                    ? RotY(new Vector3(-0.15f, -0.2f, -1f), twist) // the elbow back, never out like a wrestler's
                    : null;
        Vector3 offWrist = p.TwoHand && p.Armed ? wDir : shieldArm ? RotY(new Vector3(-0.65f, 0f, 0.76f), twist) : Vector3.UnitZ;
        var (offEl, actualOffHand) = DrawArm(-1, offHand, offPole, offWrist);
        offHand = actualOffHand;

        if (!p.Armed) return true; // routed man has thrown away his weapon and shield

        // The Grand Slayer's standard: the pole is part of his back (the kit's mesh), the cloth is his company's banner.
        if (lm.BackStandard > 0 && Arms != null && !ShadowOnly)
            LanceBanner(Arms, TorsoPoint(new Vector3(0f, BackStandardFoot, BackStandardZ)), Vector3.Up, Math.Clamp(MathF.Abs(u.Speed) / 6f, 0f, 1f), 0f, phase, lm.BackStandard, BackStandardTop);

        // Upright, couched underarm, and straight-thrust lance geometry (butt always extends ~0.48 m behind hand at the vamplate/grip).
        if (lanceRig)
        {
            float aimRel = u.Mounted
                ? (u.IsPlayer ? Math.Clamp(MathHelper.WrapAngle(u.ViewFacing - u.ViewHeading), -0.38f, 0.38f) : 0f)
                : 0f;
            float rel = u.Mounted ? MathHelper.WrapAngle(u.ViewHeading + aimRel - frameYaw) : 0f;
            float sway = MathF.Sin(u.DrawCycle * MathF.Tau) * 0.03f * gallop * (1f - couchK);
            var uprightDir = Vector3.Normalize(new Vector3(0.08f, 0.96f, 0.24f + sway));
            var couchedDir = RotY(Vector3.Normalize(new Vector3(0.02f, -0.04f, 1f)), MathHelper.ToDegrees(rel));
            var thrustDir = RotY(Vector3.Normalize(new Vector3(0.02f, u.Mounted ? -0.10f : -0.02f, 1f)), MathHelper.ToDegrees(rel));
            var lanceDir = lanceAttacking ? thrustDir : Vector3.Normalize(Vector3.Lerp(uprightDir, couchedDir, couchK));
            float flutter = MathF.Sin(Now * 9f + phase * MathF.Tau) * 0.12f;
            float levelK = lanceAttacking ? 1f : couchK;
            var pennantHint = Vector3.Normalize(Vector3.Lerp(new Vector3(0.12f + flutter, 0.05f, -1f), new Vector3(0.32f + flutter, 0.94f, -0.10f), levelK));
            var lanceMesh = lm.Weapon.Length > 0 ? lm.Weapon : kit.Get("weapon_lance");
            EmitWeapon(lanceMesh, wHand - lanceDir * 0.48f, lanceDir, lm.WeaponEdgeZ ? pennantHint : -pennantHint, lm.WeaponEdgeZ);
            if (lm.LanceBanner > 0 && Arms != null && !ShadowOnly)
                LanceBanner(Arms, wHand - lanceDir * 0.48f, lanceDir, Math.Clamp(MathF.Abs(u.Speed) / 6f, 0f, 1f), levelK, phase, lm.LanceBanner, lm.LanceTop);
            if (u.HasShield && lm.HasShield)
                EmitShield(lm, palIdx, offHand + new Vector3(-0.07f, 0.02f, 0.06f), -58f, u.StuckArrows, false);
            return true;
        }

        // Ranged unit marching / idle (not aiming)
        if (ranged)
        {
            if (Detail == 0 && kit.Quiver.Length > 0)
                EmitLocal(kit.Quiver, TorsoPoint(u.Mounted && grip == Grip.Bow ? HipQuiver : new Vector3(-0.09f, 1.24f, -0.17f)), tR, tU, tF);
            if ((u.HasShield || lm.BackShield) && lm.HasShield && Detail == 0)
                EmitShield(lm, palIdx, TorsoPoint(new Vector3(0.04f, 1.14f, -0.19f)), 180f + twist, 0, true);
            EmitLocal(lm.Weapon.Length > 0 ? lm.Weapon : kit.Bow, offHand, Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ);
            return true;
        }

        // Spare javelins strapped diagonally across skirmisher's back (not for throwing axes)
        if (grip == Grip.Thrown && !Weapons.Of(u.Type.Look.Weapon).Has("swung") && u.Ammo > 1 && Detail == 0 && kit.Javelin.Length > 0)
        {
            for (int i = 0; i < 2; i++)
                EmitDir(kit.Javelin, RotY(new Vector3(-0.06f + i * 0.08f, 1.02f, -0.21f), twist),
                    RotY(Vector3.Normalize(new Vector3(0.30f - i * 0.15f, 1f, -0.10f)), twist));
        }

        // Slinger whirling sling overhead
        if (p.Whirl)
        {
            float w = Now * (9f + 9f * p.Draw) + phase * 6f;
            wDir = Vector3.Normalize(new Vector3(MathF.Cos(w), 0.22f, MathF.Sin(w)));
        }

        if (!p.Empty && lm.Weapon.Length > 0)
        {
            Bloodied(body?.BladeGore ?? 0);
            EmitWeapon(lm.Weapon, bracedSpear ? wHand - wDir * 0.22f : grip == Grip.Pole ? wHand + wDir * (lunge * 0.3f) : wHand, wDir, edgeHint, lm.WeaponEdgeZ, 1f, bracedSpear ? 1.15f : 1f, 1f);
            // Each people's mages carry their own sign on the staff.
            if (u.Type.Class == UnitClass.Caster && u.Type.Look.Weapon == "staff" && kit.Deep.TryGetValue("focus_" + u.Type.Culture, out var focus))
                EmitWeapon(focus, wHand, wDir, edgeHint, lm.WeaponEdgeZ);
            if (Weapons.Of(u.Type.Look.Weapon).Has("paired"))
            {
                // The second knife, point forward in the left hand. shortcut: it guards and never strikes, give it its own keys if that reads as idle.
                var leftDir = RotY(Vector3.Normalize(new Vector3(-0.08f, 0.22f, 1f)), twist);
                EmitWeapon(lm.Weapon, offHand, leftDir, -Vector3.UnitY, lm.WeaponEdgeZ);
            }
            Unbloodied();

            // Crisp 3D steel slash-arc ribbons (CR6: driven directly by UnitAction.Active SwingProgress 0..1).
            if (Detail == 0 && grip is Grip.One or Grip.Two or Grip.Pole)
            {
                float strikeK = u.Action == UnitAction.Active ? Math.Clamp(u.SwingProgress, 0f, 1f) : -1f;
                if (strikeK < 0f && replay)
                {
                    float rk = recK;
                    // Only emit the slash ribbon during the actual sweep (not before the blade leaves the windup!)
                    if (rk >= 0.08f && rk <= 0.27f) strikeK = Math.Clamp((rk - 0.06f) / 0.21f, 0.12f, 0.98f);
                }
                if (strikeK >= 0f && !ShadowOnly)
                {
                    EmitSlashArc(wHand, wDir, p.Yaw, p.WeapB, u.Swing, lm.BladeReach, strikeK, p.TwoHand || grip == Grip.Pole);
                    if (FxPuppet?.Soft != null)
                    {
                        float reachLen = lm.BladeReach;
                        var tip = W(wHand + wDir * (reachLen * 0.85f));
                        var mid = W(wHand + wDir * (reachLen * 0.52f));
                        float a = MathF.Sin(strikeK * MathF.PI) * (p.TwoHand ? 0.42f : 0.28f);
                        var col = new Color(235, 242, 255);
                        if (DeferHaze)
                        {
                            PendingHaze.Add((tip, (p.TwoHand ? 0.48f : 0.32f) * scale, col, a, strikeK * 6f + u.Index));
                            PendingHaze.Add((mid, (p.TwoHand ? 0.32f : 0.20f) * scale, col, a * 0.6f, strikeK * 4f + u.Index));
                        }
                        else
                        {
                            FxPuppet.Haze(tip, (p.TwoHand ? 0.48f : 0.32f) * scale, col, a, strikeK * 6f + u.Index);
                            FxPuppet.Haze(mid, (p.TwoHand ? 0.32f : 0.20f) * scale, col, a * 0.6f, strikeK * 4f + u.Index);
                        }
                    }
                }
            }
        }

        if (u.HasShield && lm.HasShield)
        {
            // Mount the shield cleanly along the post-IK left wrist/forearm so it stays strapped through swings and blocks.
            var armAnchor = Vector3.Lerp(offHand, offEl, 0.20f);
            float idleJitter = !ExactLook && u.Action == UnitAction.None ? (unitIdHash - 0.5f) : 0f;
            float shYaw = p.ShieldUp ? (14f - hitRecoil * 16f) : (MathHelper.Lerp(-68f + twist * 0.35f, -20f, p.Guard) - stagger * 22f + idleJitter * 16f);
            float shPitch = p.ShieldUp ? (-12f + hitRecoil * 22f) : (-6f + runFactor * 12f + stagger * 18f + idleJitter * 10f);
            float shRoll = p.ShieldUp ? (8f - hitRecoil * 14f) : (6f - legNorm * 6f * walkFactor - stagger * 16f + idleJitter * 8f);
            if (!p.ShieldUp && p.Cover <= 0.01f)
            {
                // Keep the shield face parallel to the swung-out left forearm so the arm never pokes sideways through the boards.
                var fa = offHand - offEl;
                if (fa.X * fa.X + fa.Z * fa.Z > 1e-4f)
                {
                    float armFaceYaw = MathHelper.ToDegrees(MathF.Atan2(-fa.Z, fa.X));
                    float swingAlign = u.Action is UnitAction.Windup or UnitAction.Active ? 0.55f : 0.22f;
                    float delta = MathHelper.ToDegrees(MathHelper.WrapAngle(MathHelper.ToRadians(armFaceYaw - shYaw)));
                    shYaw += delta * swingAlign;
                }
            }
            shYaw = MathHelper.Lerp(shYaw, 0f, p.Cover);
            shPitch = MathHelper.Lerp(shPitch, -34f, p.Cover); // tipped back, to take what comes down
            shRoll = MathHelper.Lerp(shRoll, 4f, p.Cover);
            var shOut = RotY(Vector3.UnitZ, shYaw);
            Vector3 shPos = armAnchor + shOut * (p.ShieldUp ? 0.085f : 0.068f) + new Vector3(0f, 0.015f, 0f);
            shPos = Moved(MShield, shPos); shYaw = Moved(MShield + 3, shYaw); shPitch = Moved(MShield + 4, shPitch); shRoll = Moved(MShield + 5, shRoll);
            EmitShield(lm, palIdx, shPos, shYaw, u.StuckArrows, false, shPitch, shRoll);
        }

        return true;
    }

    MeshKit3D.Vert[] EmblemOf(int palIdx, int chargeOverride = -1)
    {
        if (kit.Emblems.Length == 0) return Array.Empty<MeshKit3D.Vert>();
        Emblem e = chargeOverride >= 0 && chargeOverride < Style.EmblemCount
            ? (Emblem)chargeOverride
            : Style.Sides[Math.Clamp(palIdx, 0, Style.Sides.Length - 1)].Charge;
        if (e == Emblem.Star && kit.StarSun.Length > 0) return kit.StarSun;
        int idx = (int)e;
        if (idx >= kit.Emblems.Length) idx = e switch
        {
            Emblem.Chevrons or Emblem.Pile => (int)Emblem.Chevron,
            Emblem.BendSinister => (int)Emblem.Bend,
            Emblem.Quartered or Emblem.Checky or Emblem.Gyronny => (int)Emblem.Cross,
            Emblem.PerPale or Emblem.Paly or Emblem.Sword or Emblem.Tower or Emblem.Axe => (int)Emblem.Pale,
            Emblem.PerFess or Emblem.Chief or Emblem.Barry or Emblem.Bordure => (int)Emblem.Fess,
            Emblem.Star or Emblem.Rose or Emblem.Crown or Emblem.Crescent or Emblem.Chalice => (int)Emblem.Sun,
            _ => (int)Emblem.Lozenge,
        };
        return idx >= 0 && idx < kit.Emblems.Length ? kit.Emblems[idx] : Array.Empty<MeshKit3D.Vert>();
    }

    /// Emit a crisp 3D cel-shaded tapered steel slash-arc ribbon along the active swing plane (zero-alloc, 6-8 tris).
    void EmitSlashArc(Vector3 hand, Vector3 wDir, float yawDeg, float pitchDeg, AttackDir swing, float reach, float strikeK, bool heavy)
    {
        float intensity = MathF.Sin(strikeK * MathF.PI);
        if (intensity < 0.22f) return;

        // Sun-facing normal ensures steel slash streaks always gleam crisp silver-white instead of shading muddy grey.
        Vector3 nFlash = Vector3.Normalize(-World.SunDir + Vector3.UnitY * 0.35f);
        float rOuter = reach * 1.03f;
        float rInner = reach * (heavy ? 0.66f : 0.72f);
        byte alpha = (byte)((MeshKit3D.PatSmooth << 4) | 15);

        if (swing == AttackDir.Thrust)
        {
            // Sleek needle-sharp steel thrust glint along the point!
            Vector3 side = Vector3.Cross(wDir, Vector3.UnitY);
            if (side.LengthSquared() < 1e-4f) side = Vector3.UnitX; else side.Normalize();
            float halfW = (heavy ? 0.055f : 0.042f) * intensity;
            Vector3 tip = W(hand + wDir * (rOuter + 0.14f * intensity));
            Vector3 tail = W(hand + wDir * (reach * 0.35f));
            Vector3 midL = W(hand + wDir * (reach * 0.80f) - side * halfW);
            Vector3 midR = W(hand + wDir * (reach * 0.80f) + side * halfW);
            var cTip = new Color((byte)255, (byte)255, (byte)255, alpha);
            var cMid = new Color((byte)236, (byte)244, (byte)255, alpha);
            var cTail = new Color((byte)195, (byte)214, (byte)240, alpha);
            verts.Reserve(6);
            var dst = verts.A; int n = verts.N;
            dst[n++] = new VertexPNCT(tip, nFlash, cTip, Vector2.Zero);
            dst[n++] = new VertexPNCT(midL, nFlash, cMid, Vector2.Zero);
            dst[n++] = new VertexPNCT(midR, nFlash, cMid, Vector2.Zero);
            dst[n++] = new VertexPNCT(tail, nFlash, cTail, Vector2.Zero);
            dst[n++] = new VertexPNCT(midR, nFlash, cMid, Vector2.Zero);
            dst[n++] = new VertexPNCT(midL, nFlash, cMid, Vector2.Zero);
            verts.N = n;
            return;
        }

        const int segs = 4;
        float arcSpan = (heavy ? 64f : 52f) * (0.55f + 0.45f * intensity);
        verts.Reserve(segs * 6);
        var aDst = verts.A; int an = verts.N;
        Vector3 prevIn = default, prevOut = default;
        Color prevC = default;

        for (int i = 0; i <= segs; i++)
        {
            float t = i / (float)segs; // 0 = leading blade edge, 1 = razor-tapered trailing tail
            float dyaw = swing == AttackDir.Right ? t * arcSpan : swing == AttackDir.Left ? -t * arcSpan : 0f;
            float dpitch = swing == AttackDir.Overhead ? t * arcSpan : t * 18f;
            Vector3 d = RotY(new Vector3(0, MathF.Sin(Rad(pitchDeg + dpitch)), MathF.Cos(Rad(pitchDeg + dpitch))), yawDeg + dyaw);
            float radIn = MathHelper.Lerp(rInner, rOuter * 0.985f, MathF.Sqrt(t));
            float radOut = MathHelper.Lerp(rOuter, rOuter * 0.995f, t);
            Vector3 pIn = W(hand + d * radIn);
            Vector3 pOut = W(hand + d * radOut);
            int cr = (int)MathHelper.Lerp(255, 198, t);
            int cg = (int)MathHelper.Lerp(255, 218, t);
            int cb = (int)MathHelper.Lerp(255, 245, t);
            var col = new Color((byte)cr, (byte)cg, (byte)cb, alpha);

            if (i > 0)
            {
                aDst[an++] = new VertexPNCT(prevOut, nFlash, prevC, Vector2.Zero);
                aDst[an++] = new VertexPNCT(prevIn, nFlash, prevC, Vector2.Zero);
                aDst[an++] = new VertexPNCT(pOut, nFlash, col, Vector2.Zero);
                aDst[an++] = new VertexPNCT(pOut, nFlash, col, Vector2.Zero);
                aDst[an++] = new VertexPNCT(prevIn, nFlash, prevC, Vector2.Zero);
                aDst[an++] = new VertexPNCT(pIn, nFlash, col, Vector2.Zero);
            }
            prevIn = pIn; prevOut = pOut; prevC = col;
        }
        verts.N = an;
    }

    /// Emit a shield mesh with the side's exact 3D relief heraldic emblem and any arrows stuck into its face.
    void EmitShield(MeshKit3D.LookMeshes lm, int palIdx, Vector3 pos, float yawDeg, int stuckArrows, bool backSlung, float pitchDeg = 0f, float rollDeg = 0f)
    {
        Vector3 bR = RotZ(Vector3.UnitX, rollDeg);
        Vector3 bU = RotX(RotZ(Vector3.UnitY, rollDeg), pitchDeg);
        Vector3 bF = RotX(Vector3.UnitZ, pitchDeg);
        Vector3 sR = RotY(bR, yawDeg);
        Vector3 sU = RotY(bU, yawDeg);
        Vector3 sF = RotY(bF, yawDeg);
        byte shieldPat = ((int)MathF.Round(pos.X * 13f + pos.Z * 7f) & 3) switch
        {
            0 => MeshKit3D.PatQuilt,
            1 => MeshKit3D.PatWoodPlank,
            2 => MeshKit3D.PatPlateRiveted,
            _ => MeshKit3D.PatClothCheck,
        };
        EmitLocal(lm.Shield, pos, sR, sU, sF, 1.12f, 1.12f, 1.0f, shieldPat);

        bool ownPaint = lm.ShieldKind == "shield_kit" && lm.ShieldArms.Length == 0; // Brevon's slate pavise
        if (Detail <= 1 && !ownPaint && lm.ShieldKind is not ("shield_rotella" or "shield_kalkan" or "shield_lantern_pavise" or "shield_tarn_kite"))
        {
            var emb = EmblemOf(palIdx);
            if (Arms != null && !ShadowOnly && lm.ShieldArms.Length > 0)
                EmitArms(Arms, lm.ShieldArms, pos, sR, sU, sF, 1.12f, 1.12f);
            else if (Arms != null && !ShadowOnly)
            {
                var (face, fy, fz, fw, fh) = lm.ShieldKind switch
                {
                    "shield_pavise" => (TowerFace, -0.02f, 0.1f, 1f, 1.2f),
                    "shield_tower" => (TowerFace, 0.1f, 0.108f, 0.9f, 1f),
                    "shield_kite" => (KiteFace, 0.04f, 0.1f, 1f, 1f),
                    "shield_round" => (RoundFace, 0f, 0.094f, 1f, 1f),
                    "shield_sun_kalkan" => (RoundFace, 0f, 0.11f, 0.85f, 0.85f),
                    _ => (HeaterFace, 0.02f, 0.098f, 1f, 1f),
                };
                EmitFace(Arms, face, pos + sU * fy + sF * fz, sR, sU, sF, fw, fh);
            }
            else if (emb.Length > 0 && Arms == null)
            {
                (float ey, float ez, float sx, float sy) = lm.ShieldKind switch
                {
                    "shield_pavise" or "shield_lantern_pavise" => (-0.02f, 0.096f, 1.26f, 1.68f),
                    "shield_tower" => (0.14f, 0.104f, 1.08f, 1.22f),
                    "shield_kite" or "shield_tarn_kite" => (0.04f, 0.094f, 1.20f, 1.36f),
                    "shield_round" => (0.00f, 0.090f, 1.12f, 1.12f),
                    "shield_kalkan" or "shield_sun_kalkan" => (0.00f, 0.106f, 0.92f, 0.92f),
                    _ => (0.02f, 0.092f, 1.28f, 1.28f), // heater
                };
                Vector3 ePos = pos + sU * ey + sF * ez;
                EmitLocal(emb, ePos, sR, sU, sF, sx, sy, 1f);
            }
        }

        if (!backSlung && Detail == 0 && stuckArrows > 0 && kit.Arrow.Length > 0)
        {
            int count = Math.Min(stuckArrows, 4);
            for (int i = 0; i < count; i++)
            {
                float ox = (i % 2 - 0.5f) * 0.16f;
                float oy = (i / 2 - 0.5f) * 0.18f;
                Vector3 basePos = pos + sR * ox + sU * oy + sF * 0.06f;
                Vector3 dir = Vector3.Normalize(sF + sR * (0.20f * (i % 2 * 2 - 1)) + sU * 0.24f);
                // Arrow shaft points outward from shield face (head buried in shield, fletching sticking out!)
                EmitDir(kit.Arrow, basePos + dir * 0.42f, -dir, 0.9f, 0.65f, 0.9f);
            }
        }
    }

    /// Full directional 3D death animation matching `Puppet.Fallen` (Fall.Cut spin, Thrust crumple, Flung arc, Saddle slide).
    void DrawFallen3D(Unit u, float ground, float size, float phase, int palIdx, Look look, MeshKit3D.LookMeshes lm)
    {
        var away = u.Pos - u.DiedFrom;
        float yaw = u.ViewFacing;
        Vector2 fwd2 = new(MathF.Cos(yaw), MathF.Sin(yaw)), right2 = new(-fwd2.Y, fwd2.X);
        Vector2 dir = u.DiedFrom == Vector2.Zero || away.LengthSquared() < 1e-4f ? -fwd2 : Vector2.Normalize(away);
        var fall = u.DiedFall;
        Vector2 saddleSide = new(MathF.Sin(u.Heading), -MathF.Cos(u.Heading));
        if (fall == Fall.Thrust) dir = -dir;
        if (fall == Fall.Saddle) dir = saddleSide;
        float turn = (phase - 0.5f) * (fall == Fall.Saddle ? 0.5f : 1.2f);
        dir = new Vector2(dir.X * MathF.Cos(turn) - dir.Y * MathF.Sin(turn), dir.X * MathF.Sin(turn) + dir.Y * MathF.Cos(turn));
        float time = fall switch { Fall.Saddle => 0.75f, Fall.Flung => 0.6f, _ => 0.45f + phase * 0.3f };
        float k = Math.Clamp((Now - u.DiedAt) / time, 0f, 1f);

        bool crumple = fall == Fall.Thrust || (fall == Fall.Plain && phase < 0.3f);
        var at = At(u);
        float y = ground;
        if (fall == Fall.Cut)
        {
            at += dir * (0.45f * Ease.Out(k));
            yaw += MathF.Sign(Vector2.Dot(dir, right2) + 0.01f) * 1.55f * Ease.Out(k);
            fwd2 = new(MathF.Cos(yaw), MathF.Sin(yaw)); right2 = new(-fwd2.Y, fwd2.X);
        }
        else if (fall == Fall.Flung)
        {
            at += dir * (1.85f * Ease.Out(k));
            y += MathF.Sin(k * MathF.PI) * 0.65f * size;
        }
        else if (fall == Fall.Saddle)
        {
            at -= saddleSide * (1f - Ease.In(k));
            y += Saddle * (1f - Ease.In(k)) * size;
        }

        float lay = fall == Fall.Flung ? Ease.Out(k) : crumple ? Ease.In(MathF.Max(0f, k * 1.4f - 0.4f)) : Ease.In(k);
        // Lie along the slope, resting on the back's or chest's thickness; the knees' dip is gone once he is down.
        float slope = 0f;
        if (Land != null)
        {
            float feet = Land.Height(at);
            y += (feet - ground) * lay;
            slope = MathHelper.ToDegrees(MathF.Atan2(Land.Height(at + dir * (1.5f * size)) - feet, 1.5f * size));
        }
        y += (0.16f * lay - (crumple ? Ease.Out(MathF.Min(1f, k * 2f)) * 0.35f * (1f - lay) : 0f)) * size;
        Frame(at, yaw, y, size);
        float a = (90f - slope) * lay;
        // He hits the ground and gives: a small bounce, then still.
        float landed = Now - u.DiedAt - time;
        if (Now > 0 && landed is > 0 and < 0.3f) a -= MathF.Sin(landed / 0.3f * MathF.PI) * 5f;
        Lean(Moved(MLean, Vector2.Dot(dir, right2) * a), Moved(MLean + 1, Vector2.Dot(dir, fwd2) * a));
        origin.Y -= Moved(MSink, 0) * size;

        if (ShadowOnly && Detail >= 2)
        {
            EmitLocal(kit.LodFoot, Vector3.Zero, Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ);
            return;
        }

        float legSpread = 14f * Ease.Out(k);
        for (int side = -1; side <= 1; side += 2)
        {
            var hip = new Vector3(side * HipHalfX, HipY, 0);
            // The knees fold while he goes down; once he is laid out they straighten, and the thighs tip down onto the ground
            // the way the body has fallen, or he ends up kneeling in it.
            float kneeFold = (crumple ? 85f : 52f) * Ease.Out(k) * (1f - lay) + (side > 0 ? 5f : 2f) * lay;
            float thighA = Rad((crumple ? 35f * k : 14f * side * k) * (1f - lay) + 8f * MathF.Sign(tiltZ) * lay);
            var knee = hip + new Vector3(side * 0.04f * k, -Shank * MathF.Cos(thighA), Shank * MathF.Sin(thighA));
            float shinA = thighA - Rad(kneeFold);
            var foot = knee + new Vector3(side * 0.03f * k, -Shank * MathF.Cos(shinA), Shank * MathF.Sin(shinA));
            int leg = MLegs + (side > 0 ? 12 : 0);
            hip = Moved(leg, hip); knee = Moved(leg + 3, knee); foot = Moved(leg + 6, foot);
            if (Detail == 0)
            {
                EmitBone(lm.Thigh, hip, knee, Vector3.UnitZ, LegRadial, lm.LegPat);
                EmitBone(lm.Shin, knee, foot, Vector3.UnitZ, LegRadial, lm.LegPat);
            }
            else EmitBone(lm.Shin, hip, foot, Vector3.UnitZ, LegRadial, lm.LegPat);
        }

        float bend = Moved(MPitch, 0), roll = Moved(MRoll, 0), turned = Moved(MTwist, 0);
        Vector3 Bent(Vector3 v) => RotY(RotX(RotZ(v, -roll), bend), turned);
        Vector3 bR = Bent(Vector3.UnitX), bUp = Bent(Vector3.UnitY), bFwd = Bent(Vector3.UnitZ);
        var waist = Moved(MWaist, new Vector3(0, WaistY, 0));
        Vector3 OnBody(Vector3 v) => waist + bR * v.X + bUp * (v.Y - WaistY) + bFwd * v.Z;
        var fallTorsoPos = OnBody(new Vector3(0, TorsoLiftY, 0));
        Bloodied((u.DiedSever & (Sever.Head | Sever.RightArm | Sever.LeftArm)) != 0 ? 0.28f : 0.16f);
        EmitLocal(lm.Chest, fallTorsoPos, bR, bUp, bFwd, TorsoScaleX, TorsoScaleY, TorsoScaleZ, lm.ChestPat);
        Unbloodied();
        if (lm.Skirt.Length > 0) EmitLocal(lm.Skirt, fallTorsoPos, bR, bUp, bFwd, TorsoScaleX * 1.02f, TorsoScaleY, TorsoScaleZ, lm.SkirtPat);
        if (Detail == 0)
        {
            if (lm.Shoulders.Length > 0) EmitLocal(lm.Shoulders, fallTorsoPos, bR, bUp, bFwd, TorsoScaleX, TorsoScaleY, TorsoScaleZ, lm.ShldPat);
            if (lm.TabardPanel.Length > 0) EmitLocal(lm.TabardPanel, fallTorsoPos, bR, bUp, bFwd, TorsoScaleX, TorsoScaleY, TorsoScaleZ, MeshKit3D.PatQuilt);
            if (lm.Belt.Length > 0) EmitLocal(lm.Belt, fallTorsoPos, bR, bUp, bFwd, TorsoScaleX, TorsoScaleY, TorsoScaleZ);
        }
        bool headOff = (u.DiedSever & Sever.Head) != 0;
        bool helmLost = (u.DiedSever & Sever.HelmLost) != 0;
        bool rArmOff = (u.DiedSever & Sever.RightArm) != 0;
        bool lArmOff = (u.DiedSever & Sever.LeftArm) != 0;

        if (headOff)
        {
            if (kit.Stump.Length > 0)
                EmitLocal(kit.Stump, OnBody(new Vector3(0, HeadY - 0.14f, 0.01f)), bR, bUp, bFwd, 1.05f, 1.05f, 1.05f);
        }
        else
        {
            float hPitch = -22f * Ease.Out(k);
            hPitch = Moved(MHead + 1, hPitch);
            float hYaw = Moved(MHead, 0);
            Vector3 headAt = OnBody(new Vector3(0, HeadY + HeadLift(lm), 0.01f)), hR = RotY(Vector3.UnitX, hYaw), hU = RotY(RotX(Vector3.UnitY, hPitch), hYaw), hF = RotY(RotX(Vector3.UnitZ, hPitch), hYaw);
            if ((!lm.FullEnclosedHelm || helmLost) && (Detail == 0 || lm.Helm.Length == 0 || helmLost))
            {
                if (lm.IsHumanFace && kit.HasFaces)
                    EmitHumanHead(look, lm, Variety.Seed(u), headAt, hR, hU, hF, HeadSize(lm), Motion.Blink(Variety.Seed(u), Now, Now > 0 ? Now - u.DiedAt : 9));
                else
                    EmitLocal(lm.Head, headAt, hR, hU, hF, HeadScale * lm.HeadMul, HeadScale * lm.HeadMul, HeadScale * lm.HeadMul);
            }
            if (!helmLost && lm.Helm.Length > 0)
                EmitLocal(lm.Helm, headAt, hR, hU, hF, HeadScale * lm.HeadMul, HeadScale * lm.HeadMul, HeadScale * lm.HeadMul);
        }

        float limp = Ease.Out(k);
        var rSh = OnBody(new Vector3(ShoulderX, ShoulderY, 0));
        var lSh = OnBody(new Vector3(-ShoulderX, ShoulderY, 0));
        // Asymmetric relaxed arm collapse (one arm drops beside hip, the other folds across/beside ribs — never a stiff T-pose).
        var rHand = rSh + new Vector3(0.14f + 0.08f * limp, -0.38f - 0.08f * limp, 0.16f - 0.08f * limp);
        var lHand = lSh + new Vector3(-0.08f - 0.06f * limp, -0.34f - 0.04f * limp, 0.20f - 0.04f * limp);
        rHand = Moved(MHand, rHand); lHand = Moved(MOff, lHand);
        if (Detail == 0)
        {
            if (rArmOff)
            {
                if (kit.Stump.Length > 0) EmitLocal(kit.Stump, rSh, -bUp, bR, bFwd, 0.9f, 0.9f, 0.9f);
            }
            else
            {
                var rEl = Elbow(rSh, ref rHand, new Vector3(0.75f, -0.35f, -0.55f));
                EmitBone(lm.UArm, rSh, rEl, Vector3.UnitZ, ArmRadial, lm.LimbPat);
                EmitBone(lm.FArm, rEl, rHand, Vector3.UnitZ, ArmRadial, lm.LimbPat);
                EmitPauldron(lm.PauldronR, rSh, rEl, bR, bUp, bFwd, lm.ShldPat);
            }
            if (lArmOff)
            {
                if (kit.Stump.Length > 0) EmitLocal(kit.Stump, lSh, bUp, -bR, bFwd, 0.9f, 0.9f, 0.9f);
            }
            else
            {
                var lEl = Elbow(lSh, ref lHand, new Vector3(-0.75f, -0.35f, -0.55f));
                EmitBone(lm.UArm, lSh, lEl, Vector3.UnitZ, ArmRadial, lm.LimbPat);
                EmitBone(lm.FArm, lEl, lHand, Vector3.UnitZ, ArmRadial, lm.LimbPat);
                EmitPauldron(lm.PauldronL, lSh, lEl, bR, bUp, bFwd, lm.ShldPat);
            }
        }
        else
        {
            if (!rArmOff) EmitBone(lm.FArm, rSh, rHand, Vector3.UnitZ, ArmRadial, lm.LimbPat);
            if (!lArmOff) EmitBone(lm.FArm, lSh, lHand, Vector3.UnitZ, ArmRadial, lm.LimbPat);
        }

        if (!rArmOff && k < 0.4f && lm.Weapon.Length > 0)
            EmitDir(lm.Weapon, rHand, MovedDir(MWeapon, RotY(new Vector3(0, 0.5f, 0.87f), 20f)));
    }

    /// Render a nearby dead unit directly from its 16-joint Verlet ragdoll (including detached head/arms & weapon rod).
    void DrawRagdoll3D(Unit u, RagdollPool.Ragdoll rag, Look look, MeshKit3D.LookMeshes lm)
    {
        float s = rag.Size;
        woman = look.Woman;
        phys = Physique.Of(u, look);
        WorldFrame(Vector3.Zero, 1f);

        var j = rag.J;
        var shAxis = j[RagdollPool.ShR] - j[RagdollPool.ShL];
        var bUp = j[RagdollPool.Neck] - j[RagdollPool.Pelvis];
        if (bUp.LengthSquared() < 1e-4f) bUp = Vector3.UnitY; else bUp.Normalize();
        var bFwd = Vector3.Cross(bUp, shAxis);
        if (bFwd.LengthSquared() < 1e-4f) bFwd = Vector3.UnitZ; else bFwd.Normalize();
        var bR = Vector3.Normalize(Vector3.Cross(bFwd, bUp));

        var hipAxis = j[RagdollPool.HipR] - j[RagdollPool.HipL];
        var hipFwd = Vector3.Cross(bUp, hipAxis);
        if (hipFwd.LengthSquared() < 1e-4f) hipFwd = bFwd; else hipFwd.Normalize();

        // Legs
        if (Detail == 0)
        {
            EmitBone(lm.Thigh, j[RagdollPool.HipL], j[RagdollPool.KnL], hipFwd, LegRadial * s, lm.LegPat);
            EmitBone(lm.Shin, j[RagdollPool.KnL], j[RagdollPool.FtL], hipFwd, LegRadial * s, lm.LegPat);
            EmitBone(lm.Thigh, j[RagdollPool.HipR], j[RagdollPool.KnR], hipFwd, LegRadial * s, lm.LegPat);
            EmitBone(lm.Shin, j[RagdollPool.KnR], j[RagdollPool.FtR], hipFwd, LegRadial * s, lm.LegPat);
        }
        else
        {
            EmitBone(lm.Shin, j[RagdollPool.HipL], j[RagdollPool.FtL], hipFwd, LegRadial * s, lm.LegPat);
            EmitBone(lm.Shin, j[RagdollPool.HipR], j[RagdollPool.FtR], hipFwd, LegRadial * s, lm.LegPat);
        }

        // Torso (light bloodstain on the chest only; limbs, helm and gear keep their true colors)
        // The torso meshes are modelled from the ground up: their origin is far below the hips.
        var torsoPos = j[RagdollPool.Pelvis] - bUp * ((0.86f - TorsoLiftY) * s);
        float tsx = TorsoScaleX * s, tsy = TorsoScaleY * s, tsz = TorsoScaleZ * s;
        Bloodied((rag.Severed & (Sever.Head | Sever.RightArm | Sever.LeftArm)) != 0 ? 0.28f : 0.16f);
        EmitLocal(lm.Chest, torsoPos, bR, bUp, bFwd, tsx, tsy, tsz, lm.ChestPat);
        Unbloodied();
        if (lm.Skirt.Length > 0) EmitLocal(lm.Skirt, torsoPos, bR, bUp, bFwd, tsx * 1.02f, tsy, tsz, lm.SkirtPat);
        if (Detail == 0)
        {
            if (lm.Shoulders.Length > 0) EmitLocal(lm.Shoulders, torsoPos, bR, bUp, bFwd, tsx, tsy, tsz, lm.ShldPat);
            if (lm.TabardPanel.Length > 0) EmitLocal(lm.TabardPanel, torsoPos, bR, bUp, bFwd, tsx, tsy, tsz, MeshKit3D.PatQuilt);
            if (lm.Belt.Length > 0) EmitLocal(lm.Belt, torsoPos, bR, bUp, bFwd, tsx, tsy, tsz);
        }

        bool headOff = (rag.Severed & Sever.Head) != 0;
        bool helmLost = (rag.Severed & Sever.HelmLost) != 0;
        bool rArmOff = (rag.Severed & Sever.RightArm) != 0;
        bool lArmOff = (rag.Severed & Sever.LeftArm) != 0;

        // Head (attached or tumbling separately)
        if (headOff)
        {
            if (kit.Stump.Length > 0)
                EmitLocal(kit.Stump, j[RagdollPool.Neck], bR, bUp, bFwd, s * 1.05f, s * 1.05f, s * 1.05f);
            var q = Quaternion.CreateFromAxisAngle(rag.HeadAxis, rag.HeadAngle);
            var hR = Vector3.Transform(bR, q);
            var hU = Vector3.Transform(bUp, q);
            var hF = Vector3.Transform(bFwd, q);
            var headAt = j[RagdollPool.Head];
            if (!lm.FullEnclosedHelm && (Detail == 0 || lm.Helm.Length == 0))
            {
                if (lm.IsHumanFace && kit.HasFaces)
                    EmitHumanHead(look, lm, Variety.Seed(u), headAt, hR, hU, hF, HeadSize(lm) * s, 2);
                else
                    EmitLocal(lm.Head, headAt, hR, hU, hF, HeadScale * s * lm.HeadMul, HeadScale * s * lm.HeadMul, HeadScale * s * lm.HeadMul);
            }
            if (lm.Helm.Length > 0)
                EmitLocal(lm.Helm, headAt, hR, hU, hF, HeadScale * s * lm.HeadMul, HeadScale * s * lm.HeadMul, HeadScale * s * lm.HeadMul);
        }
        else
        {
            var headAt = j[RagdollPool.Head];
            if ((!lm.FullEnclosedHelm || helmLost) && (Detail == 0 || lm.Helm.Length == 0 || helmLost))
            {
                if (lm.IsHumanFace && kit.HasFaces)
                    EmitHumanHead(look, lm, Variety.Seed(u), headAt, bR, bUp, bFwd, HeadSize(lm) * s, 2);
                else
                    EmitLocal(lm.Head, headAt, bR, bUp, bFwd, HeadScale * s * lm.HeadMul, HeadScale * s * lm.HeadMul, HeadScale * s * lm.HeadMul);
            }
            if (!helmLost && lm.Helm.Length > 0)
                EmitLocal(lm.Helm, headAt, bR, bUp, bFwd, HeadScale * s * lm.HeadMul, HeadScale * s * lm.HeadMul, HeadScale * s * lm.HeadMul);
        }

        // Right arm (attached or severed tumbling forearm + shoulder stump)
        if (rArmOff)
        {
            if (kit.Stump.Length > 0) EmitLocal(kit.Stump, j[RagdollPool.ShR], -bUp, bR, bFwd, s * 0.9f, s * 0.9f, s * 0.9f);
            EmitBone(lm.UArm, j[RagdollPool.RootR], j[RagdollPool.ElR], bFwd, ArmRadial * s, lm.LimbPat);
            EmitBone(lm.FArm, j[RagdollPool.ElR], j[RagdollPool.HaR], bFwd, ArmRadial * s, lm.LimbPat);
            EmitPauldron(lm.PauldronR, j[RagdollPool.RootR], j[RagdollPool.ElR], bR, bUp, bFwd, lm.ShldPat);
        }
        else
        {
            if (Detail == 0)
            {
                EmitBone(lm.UArm, j[RagdollPool.ShR], j[RagdollPool.ElR], bFwd, ArmRadial * s, lm.LimbPat);
                EmitBone(lm.FArm, j[RagdollPool.ElR], j[RagdollPool.HaR], bFwd, ArmRadial * s, lm.LimbPat);
                EmitPauldron(lm.PauldronR, j[RagdollPool.ShR], j[RagdollPool.ElR], bR, bUp, bFwd, lm.ShldPat);
            }
            else EmitBone(lm.FArm, j[RagdollPool.ShR], j[RagdollPool.HaR], bFwd, ArmRadial * s, lm.LimbPat);
        }

        // Left arm (attached or severed tumbling forearm + shoulder stump)
        if (lArmOff)
        {
            if (kit.Stump.Length > 0) EmitLocal(kit.Stump, j[RagdollPool.ShL], bUp, -bR, bFwd, s * 0.9f, s * 0.9f, s * 0.9f);
            EmitBone(lm.UArm, j[RagdollPool.RootL], j[RagdollPool.ElL], bFwd, ArmRadial * s, lm.LimbPat);
            EmitBone(lm.FArm, j[RagdollPool.ElL], j[RagdollPool.HaL], bFwd, ArmRadial * s, lm.LimbPat);
            EmitPauldron(lm.PauldronL, j[RagdollPool.RootL], j[RagdollPool.ElL], bR, bUp, bFwd, lm.ShldPat);
        }
        else
        {
            if (Detail == 0)
            {
                EmitBone(lm.UArm, j[RagdollPool.ShL], j[RagdollPool.ElL], bFwd, ArmRadial * s, lm.LimbPat);
                EmitBone(lm.FArm, j[RagdollPool.ElL], j[RagdollPool.HaL], bFwd, ArmRadial * s, lm.LimbPat);
                EmitPauldron(lm.PauldronL, j[RagdollPool.ShL], j[RagdollPool.ElL], bR, bUp, bFwd, lm.ShldPat);
            }
            else EmitBone(lm.FArm, j[RagdollPool.ShL], j[RagdollPool.HaL], bFwd, ArmRadial * s, lm.LimbPat);
        }

        // Dropped weapon rod
        if (rag.HasWeapon && lm.Weapon.Length > 0)
        {
            var wDir = rag.DropB - rag.DropA;
            if (wDir.LengthSquared() > 1e-4f)
                EmitDir(lm.Weapon, rag.DropA, wDir, s, s, s);
        }

        // Dropped shield on left forearm
        if (rag.HasShield && lm.Shield.Length > 0)
        {
            var arm = j[RagdollPool.HaL] - j[RagdollPool.ElL];
            var sy = arm.LengthSquared() > 1e-4f ? Vector3.Normalize(arm) : bFwd;
            var n = Vector3.UnitY;
            if (Land != null)
            {
                var at = new Vector2(j[RagdollPool.HaL].X, j[RagdollPool.HaL].Z);
                float h = Land.Height(at);
                n = Vector3.Normalize(new Vector3(h - Land.Height(at + new Vector2(0.4f, 0)), 0.4f, h - Land.Height(at + new Vector2(0, 0.4f))));
            }
            var sx = Vector3.Cross(sy, n);
            if (sx.LengthSquared() < 1e-4f) sx = Vector3.UnitX; else sx.Normalize();
            var su = Vector3.Normalize(Vector3.Cross(n, sx));
            EmitLocal(lm.Shield, j[RagdollPool.HaL] + Vector3.UnitY * 0.02f, sx, su, n, s, s, s);
        }
    }

    /// Emit one shoulder pad / pauldron anchored at the shoulder joint `sh`, articulating smoothly with the upper arm `sh -> el`.
    void EmitPauldron(MeshKit3D.Vert[] pad, Vector3 sh, Vector3 el, Vector3 bR, Vector3 bU, Vector3 bF, byte pat)
    {
        if (pad.Length == 0) return;
        var d = el - sh;
        float lenSq = d.LengthSquared();
        Vector3 armDir = lenSq > 1e-5f ? d / MathF.Sqrt(lenSq) : -bU;
        Vector3 restDown = -bU;
        Vector3 targetDown = Vector3.Lerp(restDown, armDir, 0.72f);
        float tLenSq = targetDown.LengthSquared();
        targetDown = tLenSq > 1e-5f ? targetDown / MathF.Sqrt(tLenSq) : restDown;

        Vector3 pR = bR, pU = bU, pF = bF;
        float dot = Vector3.Dot(restDown, targetDown);
        if (dot < 0.9999f)
        {
            Quaternion q;
            if (dot < -0.9999f) q = Quaternion.CreateFromAxisAngle(bR, MathF.PI);
            else { var ax = Vector3.Cross(restDown, targetDown); q = Quaternion.Normalize(new Quaternion(ax.X, ax.Y, ax.Z, 1f + dot)); }
            pR = Vector3.Transform(bR, q);
            pU = Vector3.Transform(bU, q);
            pF = Vector3.Transform(bF, q);
        }
        EmitLocal(pad, sh, pR, pU, pF, 1f, 1f, 1f, pat);
    }

    /// Crisp 3D arrow, crossbow bolt, or javelin in flight or embedded in the terrain on the unified pixel grid.
    public void DrawMissile(Vector3 head, Vector3 tail, Grip kind, int palette, string weapon = "", float spin = 0)
    {
        var diff = head - tail;
        float len = diff.Length();
        if (len < 1e-4f) return;
        int palIdx = Math.Clamp(palette, 0, Style.Sides.Length - 1);
        UnitMatTable.Fill(palIdx, -1, 0, false, Color.White, palCols); palDirty = true;
        WorldFrame(tail);
        var dir = diff / len;
        if (weapon == "firepot" && kit.FirePot.Length > 0) // it tumbles end over end
            EmitDir(kit.FirePot, dir * (len * 0.5f), Vector3.Normalize(new Vector3(MathF.Cos(spin), MathF.Sin(spin), MathF.Sin(spin * 0.7f))), 1.5f, 1.5f, 1.5f);
        else if (weapon == "net" && kit.Net.Length > 0) // it opens as it flies
            EmitDir(kit.Net, dir * (len * 0.5f), Vector3.Normalize(new Vector3(MathF.Cos(spin) * 0.25f, 1, MathF.Sin(spin) * 0.25f)), 1.2f, 1.2f, 1.2f);
        else if (weapon == "harpoon" && kit.Harpoon.Length > 0)
            EmitDir(kit.Harpoon, dir * (len * 0.42f), dir, 1.1f, len / 1.35f, 1.1f);
        else if (kind == Grip.Thrown && kit.Javelin.Length > 0)
            EmitDir(kit.Javelin, dir * (len * 0.42f), dir, 1.05f, len / 1.30f, 1.05f);
        else
        {
            var mesh = kind == Grip.Crossbow && kit.Bolt.Length > 0 ? kit.Bolt : kit.Arrow;
            if (mesh.Length > 0) EmitDir(mesh, Vector3.Zero, dir, 1.15f, len / 0.76f, 1.15f);
        }
    }

    static float HorseScale(string barding) => barding switch
    {
        "bear" => 1.75f,
        "boar" => 1.35f,
        "greatbeast" => 2.4f,
        "steppetack" or "camel" => 1.08f,
        "eyrie_young" or "eyrie_hunt" or "eyrie_butcher" or "eyrie_grey" => 1.14f,
        "eyrie_light" or "eyrie_full" => 1.2f,
        "order_bell3" or "order_wolf3" => 1.34f,
        "order_wing1" or "order_wing2" or "order_wing3" => 1.2f,
        "saddle" or "halfbarding" or "furbarding" => 1.18f,
        "scalebarding" or "mailbarding" or "lamellarbarding" or "gildedcaparison" => 1.30f,
        _ => 1.25f,
    };

    /// Two-bone leg: where the middle joint of a leg from `hip` to `hoof` sits (segment lengths `upper`, `lower`). A
    /// foreleg's knee bends forward of the line (the cannon folds back under it); a hind leg's hock points back.
    static Vector3 Joint(Vector3 hip, Vector3 hoof, float upper, float lower, bool front)
    {
        var d = hoof - hip;
        float len = d.Length();
        if (len < 1e-4f) return hip + new Vector3(0, -upper, 0);
        len = MathF.Min(len, (upper + lower) * 0.999f);
        var dir = Vector3.Normalize(d);
        float cosA = Math.Clamp((upper * upper + len * len - lower * lower) / (2 * upper * len), -1, 1);
        float sinA = MathF.Sqrt(1 - cosA * cosA);
        var side = Vector3.Normalize(new Vector3(0, dir.Z, -dir.Y)); // in the leg's plane, square to the line; +Z when the leg hangs down
        if (!front) side = -side;
        return hip + dir * (upper * cosA) + side * (upper * sinA);
    }

    MeshKit3D.Vert[]? QadirTack(Unit u, string name)
    {
        // The Saltmen's ponies carry their crew's net and floats (export_folk_kits.js).
        if (name is "salt_wreck" or "salt_net" or "salt_tide") return kit.Get("kit_salttack_" + name[5..]) is { Length: > 0 } gear ? gear : null;
        string? part = name switch { "qadir_scout" => "scout", "qadir_rider" => "rider", "qadir_crew" => "tower", _ => null };
        if (part == null) return null;
        var all = kit.Makes($"kit_qadir_tack_{part}_");
        if (all.Length == 0) return null;
        int pick = ExactLook || u.IsPlayer || u.IsLeader || u.Hero ? 0 : KitMixOf(Variety.Seed(u)) % all.Length;
        var mesh = kit.Get($"kit_qadir_tack_{part}_{all[pick]}");
        return mesh.Length > 0 ? mesh : null;
    }

    float DrawHorse3D(Vector2 pos, float ground, float heading, float anim, float speed, string barding, float idle = -1, float turnDelta = 0f, MeshKit3D.Vert[]? tack = null)
    {
        float hScale = HorseScale(barding);
        Frame(pos, heading, ground, Scale * hScale);
        var own = kit.OwnHorse(barding);
        if (own != null) EyrieCoat(barding);
        float slim = own != null ? 0.86f : 1f; // the Eyries' horses are light in the leg

        float gait = Math.Clamp(speed / 9f, 0, 1);
        float trot = Math.Clamp(speed / 2.2f, 0, 1);
        float horseBank = Math.Clamp(turnDelta * (8f + 14f * gait), -14f, 14f);
        if (Rear > 0)
        {
            Lean(horseBank * 0.3f, -RearDeg * Rear);
            origin.Y += MathF.Sin(Rad(RearDeg * Rear)) * 0.7f * Scale * hScale;
        }
        else if (MathF.Abs(horseBank) > 0.2f)
        {
            Lean(horseBank, 0f);
        }

        bool camel = barding == "camel";
        bool scaleB = barding is "scalebarding" or "mailbarding" or "lamellarbarding";
        bool halfB = barding == "halfbarding";
        bool furB = barding == "furbarding";
        bool barded = barding is "barding" or "caparison" or "gildedcaparison" or "partibarding" or "crossbarding" or "chequybarding" or "tasselled";

        var bodyMesh = camel ? kit.CamelBody
            : scaleB ? kit.HorseBodyScale
            : halfB ? kit.HorseBodyHalf
            : furB ? kit.HorseBodyFur
            : barded ? kit.HorseBodyBarded
            : kit.HorseBody;
        var neckMesh = camel ? kit.CamelNeck
            : scaleB ? kit.HorseNeckScale
            : (barded || halfB) ? kit.HorseNeckBarded
            : kit.HorseNeck;
        var headMesh = camel ? kit.CamelHead
            : scaleB ? kit.HorseHeadScale
            : (barded || halfB) ? kit.HorseHeadBarded
            : kit.HorseHead;
        byte bodyPat = barding == "mailbarding" ? MeshKit3D.PatMail
            : scaleB ? MeshKit3D.PatScale
            : (barded || halfB) ? MeshKit3D.PatQuilt
            : MeshKit3D.PatSmooth;

        if (own is { } mine) { (bodyMesh, neckMesh, headMesh) = mine; bodyPat = MeshKit3D.PatSmooth; }

        // Fuller gallop suspension + rocking pitch across the barrel!
        float susp = MathF.Max(0f, MathF.Sin(anim * MathF.Tau - 0.25f)) * 0.055f * gait;
        float bob = (MathF.Sin(anim * MathF.Tau) * 0.048f + MathF.Sin(anim * MathF.Tau * 2) * 0.014f) * gait + susp;
        float rock = MathF.Sin(anim * MathF.Tau - 0.55f) * 0.072f * gait;
        float y = 0.85f + bob;
        bool still = speed < 0.3f && idle >= 0;
        float shift = still ? MathF.Sin(Now * 0.65f + idle * 6.28f) * 0.014f : 0;
        float nod = still ? MathF.Max(0, MathF.Sin(Now * 0.55f + idle * 11f) - 0.72f) * 0.30f * MathF.Sin(Now * 4.5f) : 0;
        float paw = still ? MathF.Max(0, MathF.Sin(Now * 0.45f + idle * 17f) - 0.86f) * 7f : 0;

        // The gait (front left, front right, hind left, hind right): a four-beat walk, a trot on diagonal pairs, a gallop
        // led by the hinds. Each hoof is placed, not swung: on the ground it stays put while the body passes over it (it
        // sweeps back under the horse), then it lifts, the joint folds and it reaches forward for the next step. The knee
        // and hock are solved from where the hoof is, so a leg bends as a leg does instead of swinging stiff from the hip.
        float walkK = 1 - Ease.InOut((speed - 1.8f) / 1.6f), gallopK = Ease.InOut((speed - 5.5f) / 2.5f), trotK = 1 - walkK - gallopK;
        ReadOnlySpan<float> walkP = stackalloc float[] { 0.25f, 0.75f, 0f, 0.5f };
        ReadOnlySpan<float> trotP = stackalloc float[] { 0f, 0.5f, 0.5f, 0f };
        ReadOnlySpan<float> gallopP = stackalloc float[] { 0.42f, 0.52f, 0f, 0.1f };
        var stride = Gait.Horse(speed); // as far as the ground it covers, so a planted hoof stays put (Motion.cs)
        float sweep = speed < 0.1f ? 0 : stride.Half * Math.Clamp(speed / 1.2f, 0, 1);
        const float FrontUpper = 0.36f, FrontLower = 0.35f, HindUpper = 0.41f, HindLower = 0.40f, Sole = 0.02f; // above the fetlock

        for (int i = 0; i < 4; i++)
        {
            bool front = i < 2;
            float sd = i % 2 == 0 ? -1f : 1f;
            float upper = front ? FrontUpper : HindUpper;
            float lower = front ? FrontLower : HindLower;
            // The top of the leg sits up inside the barrel (forearm in front, muscular haunch behind).
            var hip = new Vector3(sd * 0.19f + shift, y - (front ? 0.04f : 0.02f) + (front ? rock : -rock), front ? 0.56f : -0.56f);
            Vector3 hoof;
            bool planted = false;
            if ((front && Rear > 0) || (i == 0 && paw > 0))
            {
                // Rearing forelegs paw the air; a standing horse paws the ground.
                float a = front && Rear > 0 ? Rad(58 * Rear) : Rad(20 * paw), fold = front && Rear > 0 ? 0.9f * Rear : 0.4f * paw;
                var k0 = hip + new Vector3(0, -upper * MathF.Cos(a), upper * MathF.Sin(a));
                hoof = k0 + new Vector3(0, -lower * MathF.Cos(a - fold), lower * MathF.Sin(a - fold));
            }
            else
            {
                float ph = anim + walkP[i] * walkK + trotP[i] * trotK + gallopP[i] * gallopK;
                ph -= MathF.Floor(ph);
                float stand = front ? 0.02f : -0.08f; // standing forelegs straight under shoulder; hind hoof slightly back
                var (along, raised) = stride.Foot(ph);
                planted = raised <= 0 || sweep <= 0;
                float lift = sweep <= 0 ? 0 : raised * (front ? 0.11f + 0.18f * gallopK + 0.07f * trotK : 0.08f + 0.10f * gallopK + 0.05f * trotK);
                hoof = new Vector3(hip.X, Sole + lift, hip.Z + stand + along * sweep / stride.Half);
                hoof.Y += Footing(hoof);
            }
            // Three bones, solved from where the hoof is: the pastern rises from it to the fetlock (curling under when the
            // hoof is off the ground), and the knee or hock is found between the fetlock and the hip.
            var pastern = new Vector3(0, 0.15f, (front ? -0.035f : -0.075f) - MathF.Max(0, hoof.Y - Sole) * 0.8f);
            var fetlock = hoof + pastern;
            var span = fetlock - hip;
            if (span.Length() > (upper + lower) * 0.995f) { fetlock = hip + Vector3.Normalize(span) * (upper + lower) * 0.995f; hoof = fetlock - pastern; }
            // Standing/planted forelegs lock nearly straight under weight; swinging forelegs fold cleanly at the knee.
            var knee = Joint(hip, fetlock, upper, lower, front);
            if (front && planted && sweep < 0.05f)
                knee = Vector3.Lerp(hip, fetlock, upper / (upper + lower)) + new Vector3(0, 0, 0.015f);
            if (Detail == 0)
            {
                EmitBone(kit.HorseShank, knee, fetlock, Vector3.UnitZ, slim);
                EmitBone(kit.HorseFoot, fetlock, hoof, Vector3.UnitZ, slim);
                EmitBone(front ? kit.HorseLegUp : kit.HorseLegHindUp, hip, knee, Vector3.UnitZ, (front ? 1.05f : 1.0f) * slim);
            }
            else
            {
                EmitBone(kit.HorseLegLow, hip, hoof, Vector3.UnitZ, slim);
            }
        }

        // Pitch the horse barrel smoothly with its stride rock!
        float bodyPitchDeg = -rock * 70f;
        Vector3 bU = RotX(Vector3.UnitY, bodyPitchDeg);
        Vector3 bF = RotX(Vector3.UnitZ, bodyPitchDeg);
        EmitLocal(bodyMesh, new Vector3(shift, y, 0), Vector3.UnitX, bU, bF, 1f, 1f, 1f, bodyPat);
        if (camel && tack != null) EmitLocal(tack, new Vector3(shift, y, 0), Vector3.UnitX, bU, bF);

        float neckPump = MathF.Sin(anim * MathF.Tau - 0.85f) * 0.085f * gait;
        float neckOut = gait * 0.22f + neckPump;
        float neckDrop = gait * 0.09f + neckPump * 0.45f;
        float headTurnX = Math.Clamp(turnDelta * 0.22f, -0.22f, 0.22f); // horse looks into turns
        var neckBase = new Vector3(shift, y + rock + (camel ? 0.02f : 0.14f), 0.72f);
        var poll = new Vector3(headTurnX * 0.55f, y + rock + (camel ? 0.90f : 0.78f) + nod - neckDrop, (camel ? 1.24f : 1.12f) + neckOut);
        EmitBone(neckMesh, neckBase, poll, Vector3.UnitZ, 1f, bodyPat);

        var muzzle = new Vector3(headTurnX * 1.25f, y + rock + (camel ? 0.68f : 0.48f) + nod * 1.4f - neckDrop * 1.2f, (camel ? 1.64f : 1.56f) + neckOut * 1.38f);
        bit = W(Vector3.Lerp(poll, muzzle, 0.8f));
        Vector3 headFwd = Vector3.Normalize(muzzle - poll);
        Vector3 headRight = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, headFwd));
        Vector3 headUp = Vector3.Normalize(Vector3.Cross(headFwd, headRight));
        EmitLocal(headMesh, poll, headRight, headUp, headFwd);

        if (Detail == 0)
        {
            float swish = MathF.Sin(Now * 2.1f + pos.X * 0.7f) * 0.09f * (1 - gait)
                + MathF.Sin(anim * MathF.Tau) * 0.13f * gait
                - Math.Clamp(turnDelta * 0.28f, -0.28f, 0.28f);
            // Natural hanging tail at rest, streaming gracefully back & slightly lifted at trot/gallop.
            var dock = new Vector3(0, y - rock + 0.16f, -0.84f);
            float tailTipY = y - rock - 0.50f + gait * 0.44f + MathF.Sin(anim * MathF.Tau - 1.1f) * 0.07f * gait;
            float tailTipZ = -1.08f - gait * 0.62f;
            EmitBone(kit.HorseTail, dock, new Vector3(swish, tailTipY, tailTipZ), Vector3.UnitZ, 1.30f);
        }

        return (Saddle + bob) * hScale * Scale;
    }

    public void DrawLooseHorse(LooseHorse h, float ground)
    {
        if (h.Mount.Beast) return;
        UnitMatTable.Fill(h.Team, -1, h.Coat, h.Mount.Barding == "camel", Color.White, palCols); palDirty = true;
        unitIdHash = Ease.Hash((int)(h.Pos.X * 13 + h.Pos.Y * 29));
        if (ShadowOnly && Detail >= 2)
        {
            Frame(h.Pos, h.Heading, ground, Scale * HorseScale(h.Mount.Barding));
            EmitLocal(kit.LodHorse, Vector3.Zero, Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ);
            return;
        }
        DrawHorse3D(h.Pos, ground, h.Heading, h.Anim, h.Speed, h.Mount.Barding, Ease.Hash((int)(h.Pos.X * 7) + (int)(h.Pos.Y * 13) * 31));
    }

    public MeshKit3D.LookMeshes LookMeshesOf(Look look) => kit.Resolve(look);

    /// Emit a detached tumbling/settled 3D prop (shield, weapon, helm) with the unit's palette.
    public void DrawProp(MeshKit3D.Vert[] parts, Vector3 pos, Vector3 axis, float angle, float scale, int palIdx)
    {
        if (parts.Length == 0) return;
        UnitMatTable.Fill(palIdx, -1, 0, false, Color.White, palCols);
        palDirty = true;
        var q = Quaternion.CreateFromAxisAngle(axis.LengthSquared() > 1e-4f ? Vector3.Normalize(axis) : Vector3.UnitY, angle);
        var r = Vector3.Transform(Vector3.UnitX, q) * scale;
        var u = Vector3.Transform(Vector3.UnitY, q) * scale;
        var f = Vector3.Transform(Vector3.UnitZ, q) * scale;
        WorldFrame(pos);
        EmitLocal(parts, Vector3.Zero, r, u, f);
    }

    /// Emit one part alone at the world origin, turned by `turn` (a menu's picture of a piece, `Portrait3D.Item`).
    public void DrawItem(MeshKit3D.Vert[] part, Matrix turn, int palIdx)
    {
        if (part.Length == 0) return;
        UnitMatTable.Fill(palIdx, -1, 0, false, Color.White, palCols);
        palDirty = true;
        WorldFrame(Vector3.Zero);
        EmitLocal(part, Vector3.Zero, turn.Right, turn.Up, turn.Backward);
    }

    public void DrawDeadHorse(DeadHorse h, float ground)
    {
        if (h.Barding == "wolf") return;
        float k = Now > 0 ? (Now - h.At) / 0.7f : 1f;
        if (k >= 1f) return;
        UnitMatTable.Fill(h.Team, -1, h.Coat, h.Barding == "camel", Color.White, palCols); palDirty = true;
        unitIdHash = Ease.Hash((int)(h.Pos.X * 13 + h.Pos.Y * 29));
        float hScale = HorseScale(h.Barding);
        float drop = Ease.Out(MathF.Min(1f, k * 2f)) * 0.34f * Scale * hScale;
        float roll = 88f * Ease.In(MathF.Max(0f, k * 1.25f - 0.25f));
        Frame(h.Pos, h.Heading, ground - drop, Scale * hScale);
        Lean(roll, 0f);
        bool camel = h.Barding == "camel";
        bool scaleB = h.Barding is "scalebarding" or "mailbarding" or "lamellarbarding";
        bool halfB = h.Barding == "halfbarding";
        bool furB = h.Barding == "furbarding";
        bool barded = h.Barding is "barding" or "caparison" or "gildedcaparison" or "partibarding" or "crossbarding" or "chequybarding" or "tasselled";
        var bodyMesh = camel ? kit.CamelBody : scaleB ? kit.HorseBodyScale : halfB ? kit.HorseBodyHalf : furB ? kit.HorseBodyFur : barded ? kit.HorseBodyBarded : kit.HorseBody;
        var neckMesh = camel ? kit.CamelNeck : scaleB ? kit.HorseNeckScale : (barded || halfB) ? kit.HorseNeckBarded : kit.HorseNeck;
        var headMesh = camel ? kit.CamelHead : scaleB ? kit.HorseHeadScale : (barded || halfB) ? kit.HorseHeadBarded : kit.HorseHead;
        float y = 0.85f;
        for (int i = 0; i < 4; i++)
        {
            bool front = i < 2;
            float sd = i % 2 == 0 ? -1f : 1f;
            var hip = new Vector3(sd * 0.19f, y - 0.04f, front ? 0.56f : -0.56f);
            var hoof = new Vector3(sd * 0.22f, 0.08f + k * 0.18f, hip.Z + (front ? 0.14f : -0.14f));
            var knee = Joint(hip, hoof, 0.41f, 0.41f, front);
            EmitBone(kit.HorseLegLow, knee, hoof, Vector3.UnitZ);
            EmitBone(front ? kit.HorseLegUp : kit.HorseLegHindUp, hip, knee, Vector3.UnitZ);
        }
        EmitLocal(bodyMesh, new Vector3(0, y, 0), Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ);
        var neckBase = new Vector3(0, y + 0.14f, 0.72f);
        var poll = new Vector3(0, y + 0.72f - k * 0.18f, 1.16f);
        EmitBone(neckMesh, neckBase, poll, Vector3.UnitZ);
        var muzzle = new Vector3(0, y + 0.44f - k * 0.22f, 1.56f);
        Vector3 headFwd = Vector3.Normalize(muzzle - poll);
        Vector3 headRight = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, headFwd));
        Vector3 headUp = Vector3.Normalize(Vector3.Cross(headFwd, headRight));
        EmitLocal(headMesh, poll, headRight, headUp, headFwd);
        EmitBone(kit.HorseTail, new Vector3(0, y + 0.16f, -0.84f), new Vector3(0, y - 0.45f, -1.08f), Vector3.UnitZ);
    }

    /// Headless CPU vertex-build benchmark for 3D Pixel Art (`--bench-3d [menPerSide]`).
    public static void Bench(int menPerSide)
    {
        var kit = MeshKit3D.TryLoad() ?? throw new FileNotFoundException("Data/meshes/units3d.bin missing");
        var verts = new Verts<VertexPNCT>();
        var p3 = new Puppet3D(kit, verts);

        var rng = new Random(1);
        ArmySpec ScaleArmy(ArmySpec a, int target)
        {
            int cur = Math.Max(1, a.Companies.Sum(c => c.Count));
            float f = (float)target / cur;
            return a with { Companies = a.Companies.Select(c => c with { Count = Math.Max(1, (int)MathF.Round(c.Count * f)) }).ToList() };
        }
        var b = new Battle(1, ScaleArmy(Armies.Random(rng, 4, 0), menPerSide), ScaleArmy(Armies.Random(rng, 4, 1), menPerSide));
        for (int i = 0; i < 60; i++) b.Update(1 / 60f);

        int totalUnits = b.Units.Count(u => !u.Fled);
        Console.WriteLine($"bench-3d: {totalUnits} units ({b.Units.Count(u => u.Mounted)} mounted)");

        var gov = new LodGovernor();
        void RunSlider(string label, Func<Unit, float> lodOf)
        {
            for (int w = 0; w < 3; w++)
            {
                verts.N = 0; p3.Now = b.Time;
                foreach (var u in b.Units) { if (u.Fled) continue; p3.Lod = lodOf(u); p3.TryDraw(u, 0); }
            }
            const int frames = 40;
            long alloc0 = GC.GetAllocatedBytesForCurrentThread();
            var sw = Stopwatch.StartNew();
            float lodSum = 0; int cnt = 0;
            for (int f = 0; f < frames; f++)
            {
                verts.N = 0; p3.Now = b.Time + f * 0.016f;
                lodSum = 0; cnt = 0;
                foreach (var u in b.Units)
                {
                    if (u.Fled) continue;
                    float l = lodOf(u);
                    lodSum += l; cnt++;
                    p3.Lod = l;
                    p3.TryDraw(u, 0);
                }
            }
            sw.Stop();
            long allocPerFrame = (GC.GetAllocatedBytesForCurrentThread() - alloc0) / frames;
            double ms = sw.Elapsed.TotalMilliseconds / frames;
            Console.WriteLine($"  {label,-18}: {ms,6:F2} ms/frame | {verts.N / 3,8:N0} tris | avg LOD {(cnt > 0 ? lodSum / cnt : 0):0.00} | GC {allocPerFrame} B/frame");
        }

        RunSlider("Field View (dyn)", u => gov.LodFor(Vector2.Distance(u.Pos, b.Player.Pos), 1f, 1f));
        RunSlider("Command View", u => gov.LodFor(Vector2.Distance(u.Pos, b.Centroid(0)), 0.62f, 1f));
        RunSlider("Shadow Pass", _ => 0.08f);
        RunSlider("Slider 1.00", _ => 1.00f);
        RunSlider("Slider 0.75", _ => 0.75f);
        RunSlider("Slider 0.50", _ => 0.50f);
        RunSlider("Slider 0.25", _ => 0.25f);
        RunSlider("Slider 0.10", _ => 0.10f);
        p3.Arms = new BannerAtlas.Cell { Design = Style.Sides[0].Design!, Cloth = BannerParts.Cloth("square"), W = 64, H = 48 };
        RunSlider("Field, all arms", u => gov.LodFor(Vector2.Distance(u.Pos, b.Player.Pos), 1f, 1f)); // each man's shield and tabard with a banner's picture
        RunSlider("Command, all arms", u => gov.LodFor(Vector2.Distance(u.Pos, b.Centroid(0)), 0.62f, 1f));
    }

    // ---------- MODEL_PROTO (throwaway): 4 brand-new procedural 3D hero model designs ----------
    static readonly MeshKit3D.Vert[][] ProtoMeshes = new MeshKit3D.Vert[5][];
    void DrawModelProto(Unit u, float ground, int mode)
    {
        UnitMatTable.Fill(u.Team, 0, 0, false, Color.White, palCols); palDirty = true;
        unitIdHash = 0.5f;
        Frame(u.Pos, u.ViewFacing, ground, Scale);
        var mesh = ProtoMeshes[mode] ??= BuildModelProtoMesh(mode);
        EmitLocal(mesh, Vector3.Zero, Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ);
    }

    static MeshKit3D.Vert[] BuildModelProtoMesh(int mode)
    {
        var list = new List<MeshKit3D.Vert>();
        void Tri(Vector3 a, Vector3 b, Vector3 c, Color col, byte mat = 0)
        {
            var n = Vector3.Cross(b - a, c - a);
            if (n.LengthSquared() < 1e-8f) return;
            n.Normalize();
            list.Add(new MeshKit3D.Vert(a, n, a.X + a.Y, a.Z + a.Y, col.R, col.G, col.B, mat));
            list.Add(new MeshKit3D.Vert(b, n, b.X + b.Y, b.Z + b.Y, col.R, col.G, col.B, mat));
            list.Add(new MeshKit3D.Vert(c, n, c.X + c.Y, c.Z + c.Y, col.R, col.G, col.B, mat));
        }
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col, byte mat = 0) { Tri(a, b, c, col, mat); Tri(a, c, d, col, mat); }
        void Box(Vector3 c, Vector3 s, Color col, byte mat = 0)
        {
            float hx = s.X * 0.5f, hy = s.Y * 0.5f, hz = s.Z * 0.5f;
            Vector3 p000 = c + new Vector3(-hx, -hy, -hz), p100 = c + new Vector3(hx, -hy, -hz);
            Vector3 p010 = c + new Vector3(-hx,  hy, -hz), p110 = c + new Vector3(hx,  hy, -hz);
            Vector3 p001 = c + new Vector3(-hx, -hy,  hz), p101 = c + new Vector3(hx, -hy,  hz);
            Vector3 p011 = c + new Vector3(-hx,  hy,  hz), p111 = c + new Vector3(hx,  hy,  hz);
            Quad(p001, p101, p111, p011, col, mat);
            Quad(p100, p000, p010, p110, col, mat);
            Quad(p000, p001, p011, p010, col, mat);
            Quad(p101, p100, p110, p111, col, mat);
            Quad(p011, p111, p110, p010, col, mat);
            Quad(p000, p100, p101, p001, col, mat);
        }
        void Taper(Vector3 botC, float rx0, float rz0, Vector3 topC, float rx1, float rz1, int segs, Color col, byte mat = 0)
        {
            for (int i = 0; i < segs; i++)
            {
                float a0 = i * MathF.Tau / segs, a1 = (i + 1) * MathF.Tau / segs;
                Vector3 b0 = botC + new Vector3(MathF.Cos(a0) * rx0, 0, MathF.Sin(a0) * rz0);
                Vector3 b1 = botC + new Vector3(MathF.Cos(a1) * rx0, 0, MathF.Sin(a1) * rz0);
                Vector3 t0 = topC + new Vector3(MathF.Cos(a0) * rx1, 0, MathF.Sin(a0) * rz1);
                Vector3 t1 = topC + new Vector3(MathF.Cos(a1) * rx1, 0, MathF.Sin(a1) * rz1);
                Quad(b0, b1, t1, t0, col, mat);
                if (rx1 > 0.001f) Tri(topC, t1, t0, col, mat);
                Tri(botC, b0, b1, col, mat);
            }
        }

        Color steel = new(196, 204, 214), darkSteel = new(118, 126, 138), blue = new(44, 88, 178), gold = new(224, 182, 74);
        Color leather = new(112, 74, 46), wood = new(126, 86, 52), skin = new(218, 178, 146), visor = new(28, 28, 34);

        if (mode == 1) // 1: Voxel-Block Knight
        {
            Box(new(-0.18f, 0.12f, 0.04f), new(0.20f, 0.24f, 0.28f), leather);
            Box(new( 0.18f, 0.12f, 0.04f), new(0.20f, 0.24f, 0.28f), leather);
            Box(new(-0.18f, 0.42f, 0f), new(0.18f, 0.40f, 0.18f), darkSteel);
            Box(new( 0.18f, 0.42f, 0f), new(0.18f, 0.40f, 0.18f), darkSteel);
            Box(new(0f, 0.92f, 0f), new(0.62f, 0.62f, 0.36f), blue);
            Box(new(0f, 0.72f, 0.01f), new(0.65f, 0.10f, 0.39f), leather);
            Box(new(0f, 0.72f, 0.21f), new(0.14f, 0.12f, 0.04f), gold);
            Box(new(-0.42f, 1.12f, 0f), new(0.26f, 0.24f, 0.32f), steel);
            Box(new( 0.42f, 1.12f, 0f), new(0.26f, 0.24f, 0.32f), steel);
            Box(new(0f, 1.54f, 0f), new(0.48f, 0.50f, 0.48f), steel);
            Box(new(0f, 1.54f, 0.245f), new(0.32f, 0.08f, 0.02f), visor);
            Box(new(0f, 1.44f, 0.245f), new(0.08f, 0.20f, 0.02f), visor);
            Box(new(0f, 1.86f, -0.02f), new(0.12f, 0.18f, 0.44f), blue);
            Box(new(-0.48f, 0.96f, 0.26f), new(0.10f, 0.78f, 0.56f), blue);
            Box(new(-0.54f, 0.96f, 0.26f), new(0.03f, 0.62f, 0.12f), gold);
            Box(new(-0.54f, 1.04f, 0.26f), new(0.03f, 0.12f, 0.44f), gold);
            Box(new(0.46f, 0.90f, 0.18f), new(0.14f, 0.18f, 0.14f), leather);
            Box(new(0.46f, 1.02f, 0.26f), new(0.26f, 0.08f, 0.08f), gold);
            Box(new(0.46f, 1.46f, 0.38f), new(0.06f, 0.86f, 0.14f), steel);
        }
        else if (mode == 2) // 2: Sleek Low-Poly Faceted Knight
        {
            Taper(new(-0.15f, 0f, 0f), 0.10f, 0.12f, new(-0.14f, 0.78f, 0f), 0.13f, 0.13f, 6, darkSteel);
            Taper(new( 0.15f, 0f, 0f), 0.10f, 0.12f, new( 0.14f, 0.78f, 0f), 0.13f, 0.13f, 6, darkSteel);
            Taper(new(0f, 0.74f, 0f), 0.20f, 0.14f, new(0f, 1.38f, 0f), 0.34f, 0.20f, 6, steel);
            Taper(new(0f, 0.46f, 0f), 0.28f, 0.20f, new(0f, 0.80f, 0f), 0.21f, 0.15f, 6, blue);
            Taper(new(-0.36f, 1.24f, 0f), 0.14f, 0.14f, new(-0.42f, 1.42f, 0f), 0.04f, 0.04f, 5, steel);
            Taper(new( 0.36f, 1.24f, 0f), 0.14f, 0.14f, new( 0.42f, 1.42f, 0f), 0.04f, 0.04f, 5, steel);
            Taper(new(0f, 1.40f, 0f), 0.17f, 0.20f, new(0f, 1.82f, -0.04f), 0.05f, 0.06f, 6, steel);
            Quad(new(-0.10f, 1.54f, 0.18f), new(0.10f, 1.54f, 0.18f), new(0.06f, 1.62f, 0.16f), new(-0.06f, 1.62f, 0.16f), visor);
            Tri(new(-0.44f, 0.56f, 0.18f), new(-0.48f, 1.26f, 0.02f), new(-0.42f, 1.26f, 0.38f), blue);
            Tri(new(-0.44f, 0.56f, 0.18f), new(-0.42f, 1.26f, 0.38f), new(-0.38f, 1.22f, 0.20f), gold);
            Taper(new(0.42f, 0.96f, 0.18f), 0.03f, 0.03f, new(0.46f, 1.98f, 0.46f), 0.005f, 0.005f, 4, steel);
            Box(new(0.42f, 0.98f, 0.18f), new(0.24f, 0.05f, 0.05f), gold);
        }
        else if (mode == 3) // 3: Tabletop Sculpted Chess/Boardgame Miniature
        {
            Taper(new(0f, 0.00f, 0f), 0.52f, 0.52f, new(0f, 0.10f, 0f), 0.46f, 0.46f, 14, wood);
            Taper(new(0f, 0.10f, 0f), 0.44f, 0.44f, new(0f, 0.16f, 0f), 0.40f, 0.40f, 14, darkSteel);
            Taper(new(0f, 0.16f, 0f), 0.36f, 0.30f, new(0f, 0.88f, 0f), 0.24f, 0.18f, 10, blue);
            Taper(new(0f, 0.86f, 0f), 0.24f, 0.18f, new(0f, 1.34f, 0f), 0.32f, 0.22f, 10, steel);
            Taper(new(-0.34f, 1.18f, 0f), 0.14f, 0.14f, new(-0.34f, 1.36f, 0f), 0.10f, 0.10f, 8, gold);
            Taper(new( 0.34f, 1.18f, 0f), 0.14f, 0.14f, new( 0.34f, 1.36f, 0f), 0.10f, 0.10f, 8, gold);
            Taper(new(0f, 1.36f, 0f), 0.20f, 0.20f, new(0f, 1.72f, 0f), 0.16f, 0.16f, 10, steel);
            Taper(new(0f, 1.72f, -0.02f), 0.06f, 0.18f, new(0f, 1.98f, -0.10f), 0.02f, 0.24f, 8, blue);
            Box(new(-0.38f, 0.88f, 0.22f), new(0.08f, 0.72f, 0.46f), blue);
            Box(new(-0.43f, 0.92f, 0.22f), new(0.03f, 0.52f, 0.28f), gold);
            Box(new(0.42f, 1.24f, 0.22f), new(0.07f, 0.84f, 0.12f), steel);
        }
        else // 4: 2.5D Layered Diorama Standee
        {
            Box(new(0f, 0.04f, 0f), new(0.76f, 0.08f, 0.44f), wood);
            Box(new(0f, 0.84f, -0.10f), new(0.58f, 1.10f, 0.04f), darkSteel);
            Box(new(-0.14f, 0.44f, -0.03f), new(0.16f, 0.68f, 0.05f), leather);
            Box(new( 0.14f, 0.44f, -0.03f), new(0.16f, 0.68f, 0.05f), leather);
            Box(new(0f, 1.02f, 0.02f), new(0.50f, 0.60f, 0.07f), blue);
            Box(new(0f, 1.02f, 0.06f), new(0.24f, 0.28f, 0.03f), gold);
            Box(new(0f, 1.54f, 0.04f), new(0.30f, 0.34f, 0.07f), skin);
            Box(new(0f, 1.66f, 0.05f), new(0.38f, 0.20f, 0.09f), steel);
            Box(new(-0.34f, 0.96f, 0.14f), new(0.42f, 0.58f, 0.05f), blue);
            Box(new(-0.34f, 0.96f, 0.17f), new(0.28f, 0.42f, 0.03f), gold);
            Box(new(0.36f, 1.24f, 0.12f), new(0.10f, 0.88f, 0.04f), steel);
            Box(new(0.36f, 0.86f, 0.12f), new(0.24f, 0.06f, 0.05f), gold);
        }
        return list.ToArray();
    }
}
