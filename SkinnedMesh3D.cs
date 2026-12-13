using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ironfield;

/// GPU-skinned static vertex format (Position, Normal, Color, UV, BoneIndices4, BoneWeights4).
[StructLayout(LayoutKind.Sequential, Pack = 1)]
struct VertexPNCTBW : IVertexType
{
    public Vector3 Pos;
    public Vector3 Norm;
    public Color Col;
    public Vector2 UV;
    public Vector4 Bones;
    public Vector4 Weights;

    public static readonly VertexDeclaration Decl = new(
        new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
        new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0),
        new VertexElement(24, VertexElementFormat.Color, VertexElementUsage.Color, 0),
        new VertexElement(28, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0),
        new VertexElement(36, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 1),
        new VertexElement(52, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 2)
    );
    VertexDeclaration IVertexType.VertexDeclaration => Decl;
}

/// Static GPU-skinned mesh + PointClamp pixel-art texture (SKN1 format). Zero per-frame CPU vertex transforms.
sealed class SkinnedMesh3D : IDisposable
{
    public readonly VertexBuffer Vbo;
    public readonly IndexBuffer Ibo;
    public readonly Texture2D? Texture;
    public readonly int TriCount;
    readonly Matrix[] invBind;
    readonly Matrix[] poseBones = new Matrix[8];

    SkinnedMesh3D(VertexBuffer vbo, IndexBuffer ibo, Texture2D? tex, int triCount, Matrix[] invBind)
    {
        Vbo = vbo; Ibo = ibo; Texture = tex; TriCount = triCount; this.invBind = invBind;
        for (int i = 0; i < 8; i++) poseBones[i] = Matrix.Identity;
    }

    public static SkinnedMesh3D? TryLoad(GraphicsDevice gd, string skinName, string? texName = null)
    {
        foreach (var dir in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
        {
            var path = Path.Combine(dir, "Data", "meshes", skinName);
            if (!File.Exists(path)) continue;
            Texture2D? tex = null;
            if (texName != null)
            {
                var tp = Path.Combine(dir, "Data", "meshes", texName);
                if (File.Exists(tp))
                {
                    using var tfs = File.OpenRead(tp);
                    tex = Texture2D.FromStream(gd, tfs);
                }
            }
            return Load(gd, path, tex);
        }
        return null;
    }

    static SkinnedMesh3D Load(GraphicsDevice gd, string path, Texture2D? tex)
    {
        using var fs = File.OpenRead(path);
        using var br = new BinaryReader(fs, Encoding.UTF8);
        if (Encoding.ASCII.GetString(br.ReadBytes(4)) != "SKN1")
            throw new InvalidDataException($"bad skin magic: {path}");
        int boneCount = br.ReadInt32();
        var invBind = new Matrix[Math.Max(8, boneCount)];
        for (int i = 0; i < invBind.Length; i++) invBind[i] = Matrix.Identity;
        for (int i = 0; i < boneCount; i++)
        {
            float bx = br.ReadSingle(), by = br.ReadSingle(), bz = br.ReadSingle();
            invBind[i] = Matrix.CreateTranslation(-bx, -by, -bz);
        }
        int vcount = br.ReadInt32();
        int icount = br.ReadInt32();
        var verts = new VertexPNCTBW[vcount];
        byte alphaPat = (5 << 4) | 0; // PatFur = 5, non-metallic
        for (int i = 0; i < vcount; i++)
        {
            var pos = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
            var norm = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
            float u = br.ReadSingle(), v = br.ReadSingle();
            byte r = br.ReadByte(), g = br.ReadByte(), b = br.ReadByte();
            _ = br.ReadByte();
            var bones = new Vector4(br.ReadByte(), br.ReadByte(), br.ReadByte(), br.ReadByte());
            var weights = new Vector4(br.ReadSingle(), br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
            verts[i] = new VertexPNCTBW { Pos = pos, Norm = norm, Col = new Color(r, g, b, alphaPat), UV = new Vector2(u, v), Bones = bones, Weights = weights };
        }
        var idx = new ushort[icount];
        for (int i = 0; i < icount; i++) idx[i] = br.ReadUInt16();
        var vbo = new VertexBuffer(gd, VertexPNCTBW.Decl, vcount, BufferUsage.WriteOnly);
        vbo.SetData(verts);
        var ibo = new IndexBuffer(gd, IndexElementSize.SixteenBits, icount, BufferUsage.WriteOnly);
        ibo.SetData(idx);
        return new SkinnedMesh3D(vbo, ibo, tex, icount / 3, invBind);
    }

    static readonly string[] BoneNames = { "Bone0", "Bone1", "Bone2", "Bone3", "Bone4", "Bone5", "Bone6", "Bone7" };

    /// The battle clock the beasts are drawn at.
    public float Now;

    /// The beast's motion, gait and blow, stepped once a frame (Motion.cs; the same rules as Puppet3D.BeastFrame).
    (Motion? M, Gait G, float Stride, float Cycle, float Wind, float Hit, float Dead) Begin(Unit u)
    {
        var m = Now > 0 && (!u.Dead || Now - u.DiedAt < 1.5f) ? Motion.Of(u, Now) : null;
        m?.Pose((int)u.Action | (int)u.Swing << 3 | (u.HitFlash > 0 ? 32 : 0) | (u.Dead ? 64 : 0), Motion.Arrive(u));
        float speed = u.Dead ? 0 : Warg(u) ? u.Speed : u.DrawVel.Length();
        var (wind, hit) = u.Dead ? (0, 0) : Motion.Blow(u);
        float time = 0.4f + 0.18f * u.Type.Size;
        return (m, Gait.Of(u, speed), Math.Clamp(speed / 0.8f, 0, 1), u.DrawCycle, m?.Show(0, wind) ?? wind, m?.Show(1, hit) ?? hit,
            u.Dead ? Ease.In(Now > 0 ? (Now - u.DiedAt) / time : 1) : 0);
    }

    /// Where it stands: leaning into its turns, thrown by a wound, over on its side when dead.
    Matrix Stand(Unit u, float ground, float scale, Motion? m, float dead)
    {
        float f = Warg(u) ? u.ViewHeading : u.ViewFacing, size = (Warg(u) ? WargSize : u.Type.Size) * scale;
        var fwd = new Vector3(MathF.Cos(f), 0, MathF.Sin(f));
        var right = new Vector3(fwd.Z, 0, -fwd.X);
        var blow = u.Dead ? u.DiedFrom : u.HitFrom;
        var from = u.Pos - blow;
        from = blow != Vector2.Zero && from.LengthSquared() > 1e-4f ? Vector2.Normalize(from) : new Vector2(-fwd.X, -fwd.Z);
        float side = from.X * right.X + from.Y * right.Z, along = from.X * fwd.X + from.Y * fwd.Z;
        float jolt = (u.Dead ? 0 : u.HitFlash > 0 ? u.HitFlash / 0.15f * 8 : 0) + (u.Action == UnitAction.Stagger ? 9 : 0);
        float turn = MathHelper.WrapAngle(u.Facing - f);
        float lx = side * jolt - (u.Dead ? 0 : Math.Clamp(turn * 12, -12, 12)), lz = along * jolt;
        lx = m?.Show(2, lx) ?? lx; lz = m?.Show(3, lz) ?? lz;
        float give = 0;
        if (u.Dead && Now > 0)
        {
            float t = Now - u.DiedAt - (0.4f + 0.18f * u.Type.Size);
            if (t is > 0 and < 0.35f) give = MathF.Sin(t / 0.35f * MathF.PI) * 5;
        }
        lx += (side >= 0 ? 1 : -1) * (82 * dead - give);
        float y = ground + (m?.Hop ?? 0) + 0.24f * size * dead;
        float age = u.Dead ? Now - u.DiedAt : 0;
        var at = u.Pos + (m?.Throw ?? Vector2.Zero);
        // Local +X is `right` here, so a lean toward it turns the other way about Z.
        return Matrix.CreateScale(size) * Matrix.CreateRotationX(MathHelper.ToRadians(lz)) * Matrix.CreateRotationZ(MathHelper.ToRadians(-lx))
            * new Matrix(right.X, right.Y, right.Z, 0, 0, 1, 0, 0, fwd.X, fwd.Y, fwd.Z, 0, 0, 0, 0, 1) * Matrix.CreateTranslation(at.X, y, at.Y);
    }

    /// A ridden wolf is drawn by this mesh too, under its rider.
    public static bool Warg(Unit u) => u.Mounted && u.Horse!.Beast && u.Horse.Barding is not ("bear" or "boar" or "greatbeast");
    public const float WargSize = 1.35f;

    /// What each breed does to the painted coat of the shared mesh.
    static Vector3 Coat(Unit u) => Warg(u) ? new(0.74f, 0.62f, 0.52f) : u.Type.Id switch
    {
        "dire_wolf" => new(0.46f, 0.44f, 0.46f),   // near black
        "alpha_wolf" => new(1.5f, 1.55f, 1.68f),   // white
        "war_hounds" => new(1.12f, 0.76f, 0.48f),  // tan
        "bear_king" => new(0.55f, 0.50f, 0.50f),
        _ => Vector3.One,
    };

    /// Compute 8-bone bear animation (Root, Chest, Head, Jaw, FrontL, FrontR, HindL, HindR) on GPU.
    public void DrawBear(GraphicsDevice gd, Shading sh, Unit u, float ground, float scale, string tech)
    {
        var (m, g, stride, cyc, wind, hit, dead) = Begin(u);
        float bound = MathF.Sin(cyc * MathF.Tau * 2), waddle = MathF.Sin(cyc * MathF.Tau) * 0.05f * stride;
        float bob = bound * 0.025f * stride;
        bool overhead = u.Swing is AttackDir.Overhead or AttackDir.Thrust;
        float side = u.Swing == AttackDir.Left ? 1 : -1; // the mesh's +X is the beast's left
        float swingYaw = overhead ? 0 : side * (wind * 16f - hit * 26f);
        float rearRad = MathHelper.ToRadians((overhead ? 38f : 20f) * wind + 6f * hit), ahead = hit * 0.2f - wind * 0.06f;
        float yawSwipe = MathHelper.ToRadians(swingYaw + waddle * 60f);

        // Bind-space pivots: 0 Pelvis (0,0.72,-0.32), 1 Chest (0,0.80,0.26), 2 Head (0,0.87,0.52), 3 Jaw (0,0.78,0.62)
        // 4 FrontL (-0.26,0.66,0.36), 5 FrontR (0.26,0.66,0.36), 6 HindL (-0.26,0.66,-0.42), 7 HindR (0.26,0.66,-0.42)
        // It rears and hangs there, then falls on its foe with its weight behind the paw.
        var rootMat = Matrix.CreateTranslation(waddle * 0.4f, bob - hit * 0.03f, ahead * 0.5f);
        var chestMat = Matrix.CreateRotationY(yawSwipe) * Matrix.CreateRotationX(-rearRad) * Matrix.CreateTranslation(waddle * 0.6f, bob + wind * 0.14f - hit * 0.07f, ahead);
        var headMat = Matrix.CreateRotationY(MathHelper.ToRadians(-swingYaw * 0.5f)) * Matrix.CreateRotationX(MathHelper.ToRadians(18f * wind + 20f * hit)) * chestMat;
        var jawMat = Matrix.CreateRotationX(MathHelper.ToRadians(8f + 26f * MathF.Max(wind, hit))) * headMat;

        float Leg(float ph) => MathF.Asin(Math.Clamp(g.Foot(cyc + ph).Along * stride / 0.66f, -0.9f, 0.9f));
        float Up(float ph) => g.Foot(cyc + ph).Lift * stride * 0.1f;
        // Which legs go together: a walk of four beats gathering into a run, hinds then fores.
        float pFL = MathHelper.Lerp(0.25f, 0.44f, g.Run), pFR = MathHelper.Lerp(0.75f, 0.56f, g.Run), pHR = MathHelper.Lerp(0.5f, 0.12f, g.Run);
        // A forward swing is a negative turn about X in this mesh; a paw goes up and back, then out and down across.
        float strike = overhead ? -wind * 0.7f - hit * 0.75f : -wind * 0.45f - hit * 0.85f;
        float fL = -Leg(pFL), fR = -Leg(pFR), sL = 0, sR = 0;
        if (overhead)
        {
            fL += strike;
            fR += strike;
        }
        else
        {
            // He sweeps the striking paw out on the windup and across on the blow; the other stays planted.
            float sweep = side * (wind * 0.7f - hit * 1.0f);
            if (side < 0) { fL += strike; sL = sweep; }
            else { fR += strike; sR = sweep; }
        }
        float hL = -Leg(0) , hR = -Leg(pHR);

        poseBones[0] = invBind[0] * rootMat * Matrix.CreateTranslation(0, 0.72f, -0.32f);
        poseBones[1] = invBind[1] * chestMat * Matrix.CreateTranslation(0, 0.80f, 0.26f);
        poseBones[2] = invBind[2] * headMat * Matrix.CreateTranslation(0, 0.87f, 0.52f);
        poseBones[3] = invBind[3] * jawMat * Matrix.CreateTranslation(0, 0.78f, 0.62f);
        poseBones[4] = invBind[4] * Matrix.CreateRotationY(sL) * Matrix.CreateRotationX(fL) * chestMat * Matrix.CreateTranslation(-0.26f, 0.66f + Up(pFL), 0.36f);
        poseBones[5] = invBind[5] * Matrix.CreateRotationY(sR) * Matrix.CreateRotationX(fR) * chestMat * Matrix.CreateTranslation(0.26f, 0.66f + Up(pFR), 0.36f);
        poseBones[6] = invBind[6] * Matrix.CreateRotationX(hL) * rootMat * Matrix.CreateTranslation(-0.26f, 0.66f + Up(0), -0.42f);
        poseBones[7] = invBind[7] * Matrix.CreateRotationX(hR) * rootMat * Matrix.CreateTranslation(0.26f, 0.66f + Up(pHR), -0.42f);

        var world = Stand(u, ground, scale, m, dead);

        var p = sh.SkinnedUnit3D.Parameters;
        p["World"]?.SetValue(world);
        p["CoatShift"]?.SetValue(Coat(u) - Vector3.One);
        for (int i = 0; i < 8; i++) p[BoneNames[i]]?.SetValue(poseBones[i]);
        if (Texture != null)
        {
            p["UnitTex"]?.SetValue(Texture);
            p["HasUnitTex"]?.SetValue(1f);
        }
        sh.SkinnedUnit3D.CurrentTechnique = sh.SkinnedUnit3D.Techniques[tech];
        sh.SkinnedUnit3D.CurrentTechnique.Passes[0].Apply();
        gd.SetVertexBuffer(Vbo);
        gd.Indices = Ibo;
        gd.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, TriCount);
    }

    /// Compute 6-bone wolf animation (Pelvis, Chest, Head, FrontL, FrontR, HindL, HindR) on GPU.
    public void DrawWolf(GraphicsDevice gd, Shading sh, Unit u, float ground, float scale, string tech)
    {
        var (m, g, stride, cyc, wind, hit, dead) = Begin(u);
        float a = cyc * MathF.Tau * (g.Run > 0.5f ? 1 : 2), run = stride * MathF.Abs(g.Run - 0.5f) * 2;
        float bob = MathF.Sin(a - 0.4f) * 0.05f * run, rock = MathF.Sin(a + 0.5f) * run * g.Run;
        // It sinks to spring, leaps in with the forelegs out and the jaws driving down, and lands on its feet.
        float leap = MathF.Sin(MathF.Min(1, hit) * MathF.PI * 0.75f), pitch = -rock * 9f + wind * 6f - leap * 18f + hit * 6f;

        // Bind pivots: 0 Pelvis (0,0.62,-0.32), 1 Chest (0,0.64,0.24), 2 Head (0,0.76,0.44)
        // 3 FrontL (-0.15,0.58,0.34), 4 FrontR (0.15,0.58,0.34), 5 HindL (-0.15,0.58,-0.38), 6 HindR (0.15,0.58,-0.38)
        var rootMat = Matrix.CreateTranslation(0, bob + leap * 0.13f - wind * 0.1f, hit * 0.4f - wind * 0.18f);
        var chestMat = Matrix.CreateRotationX(MathHelper.ToRadians(pitch)) * rootMat;
        var headMat = Matrix.CreateRotationX(MathHelper.ToRadians(-wind * 16f + hit * 28f + rock * 6f)) * chestMat;

        float Leg(float ph) => MathF.Asin(Math.Clamp(g.Foot(cyc + ph).Along * stride / 0.58f, -0.9f, 0.9f));
        float Up(float ph) => g.Foot(cyc + ph).Lift * stride * 0.12f;
        float pFL = MathHelper.Lerp(0.25f, 0.44f, g.Run), pFR = MathHelper.Lerp(0.75f, 0.56f, g.Run), pHR = MathHelper.Lerp(0.5f, 0.12f, g.Run);
        float k = MathF.Min(1, hit);
        float fL = MathHelper.Lerp(-Leg(pFL), -0.95f, k) - wind * 0.3f, fR = MathHelper.Lerp(-Leg(pFR), -0.85f, k) - wind * 0.3f;
        float hL = MathHelper.Lerp(-Leg(0), 0.5f, k) - wind * 0.3f, hR = MathHelper.Lerp(-Leg(pHR), 0.6f, k) - wind * 0.3f;

        poseBones[0] = invBind[0] * rootMat * Matrix.CreateTranslation(0, 0.62f, -0.32f);
        poseBones[1] = invBind[1] * chestMat * Matrix.CreateTranslation(0, 0.64f, 0.24f);
        poseBones[2] = invBind[2] * headMat * Matrix.CreateTranslation(0, 0.76f, 0.44f);
        poseBones[3] = invBind[3] * Matrix.CreateRotationX(fL) * chestMat * Matrix.CreateTranslation(-0.15f, 0.58f + Up(pFL), 0.34f);
        poseBones[4] = invBind[4] * Matrix.CreateRotationX(fR) * chestMat * Matrix.CreateTranslation(0.15f, 0.58f + Up(pFR), 0.34f);
        poseBones[5] = invBind[5] * Matrix.CreateRotationX(hL) * rootMat * Matrix.CreateTranslation(-0.15f, 0.58f + Up(0), -0.38f);
        poseBones[6] = invBind[6] * Matrix.CreateRotationX(hR) * rootMat * Matrix.CreateTranslation(0.15f, 0.58f + Up(pHR), -0.38f);
        poseBones[7] = Matrix.Identity;

        var world = Stand(u, ground, scale, m, dead);

        var p = sh.SkinnedUnit3D.Parameters;
        p["World"]?.SetValue(world);
        p["CoatShift"]?.SetValue(Coat(u) - Vector3.One);
        for (int i = 0; i < 8; i++) p[BoneNames[i]]?.SetValue(poseBones[i]);
        if (Texture != null)
        {
            p["UnitTex"]?.SetValue(Texture);
            p["HasUnitTex"]?.SetValue(1f);
        }
        sh.SkinnedUnit3D.CurrentTechnique = sh.SkinnedUnit3D.Techniques[tech];
        sh.SkinnedUnit3D.CurrentTechnique.Passes[0].Apply();
        gd.SetVertexBuffer(Vbo);
        gd.Indices = Ibo;
        gd.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, TriCount);
    }

    public void Dispose()
    {
        Vbo.Dispose();
        Ibo.Dispose();
        Texture?.Dispose();
    }
}
