using System.Text;
using Microsoft.Xna.Framework;

namespace Ironfield;

/// A big monster as one skin on a skeleton with keyed clips (tools/blender/skinned.py, Data/meshes/*.rig). Skinned on the
/// processor into one scratch mesh that goes through the same unit pass as everything else: there are only a handful of them.
/// Drawing only.
sealed partial class SkinnedRig
{
    readonly struct V { public readonly Vector3 Pos, Norm; public readonly byte Slot, Grey, A, B; public readonly float W; public V(Vector3 p, Vector3 n, byte slot, byte grey, byte a, byte b, float w) { Pos = p; Norm = n; Slot = slot; Grey = grey; A = a; B = b; W = w; } }
    /// Rows of a bone's matrix: p' = (X.p, Y.p, Z.p) with p.w = 1.
    struct Bone { public Vector4 X, Y, Z; }
    record Clip(int Frames, bool Loop, Bone[] Keys);

    readonly V[] verts;
    /// Laid on in the bind pose, so the surface pattern stays on the hide.
    readonly (float, float)[] uvs;
    readonly int bones;
    readonly Dictionary<string, Clip> clips = new();
    readonly Bone[] pose;
    /// The last pose skinned. Good until the next call.
    public readonly MeshKit3D.Vert[] Mesh;

    /// One copy a thread: bodies are drawn on several at once, and the pose and mesh are scratch.
    [ThreadStatic] static Dictionary<string, SkinnedRig?>? loaded;

    public static SkinnedRig? Get(string name)
    {
        if (!(loaded ??= new()).TryGetValue(name, out var rig))
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Data", "meshes", name + ".rig");
            loaded[name] = rig = File.Exists(path) ? new SkinnedRig(path) : null;
        }
        return rig;
    }

    SkinnedRig(string path)
    {
        using var r = new BinaryReader(File.OpenRead(path), Encoding.UTF8);
        if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "RIG2") throw new InvalidDataException($"bad rig: {path}");
        bones = r.ReadInt32();
        verts = new V[r.ReadInt32()];
        Vector3 Read3() => new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        Vector4 Read4() => new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        parent = new int[bones];
        bind = new Vector3[bones];
        for (int i = 0; i < bones; i++) { parent[i] = r.ReadInt32(); bind[i] = Read3(); }
        for (int i = 0; i < verts.Length; i++)
            verts[i] = new V(Read3(), Read3(), r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadSingle());
        for (int c = r.ReadInt32(); c > 0; c--)
        {
            var name = Encoding.UTF8.GetString(r.ReadBytes(r.ReadUInt16()));
            int frames = r.ReadInt32();
            bool loop = r.ReadByte() != 0;
            var keys = new Bone[frames * bones];
            for (int i = 0; i < keys.Length; i++) keys[i] = new Bone { X = Read4(), Y = Read4(), Z = Read4() };
            clips[name] = new Clip(frames, loop, keys);
        }
        uvs = new (float, float)[verts.Length];
        for (int i = 0; i + 2 < verts.Length; i += 3)
        {
            var n = Vector3.Cross(verts[i + 1].Pos - verts[i].Pos, verts[i + 2].Pos - verts[i].Pos);
            float ax = MathF.Abs(n.X), ay = MathF.Abs(n.Y), az = MathF.Abs(n.Z);
            for (int k = i; k < i + 3; k++)
            {
                var q = verts[k].Pos;
                uvs[k] = ay >= ax && ay >= az ? (q.X, q.Z) : ax >= az ? (q.Z, q.Y) : (q.X, q.Y);
            }
        }
        pose = new Bone[bones];
        Skeleton();
        Mesh = new MeshKit3D.Vert[verts.Length];
    }

    internal string Attack(AttackDir dir) => dir switch
    {
        AttackDir.Left when clips.ContainsKey("attack_left") => "attack_left",
        AttackDir.Right when clips.ContainsKey("attack_right") => "attack_right",
        _ => "attack"
    };

    /// Lays a clip at `t` (0..1; a loop wraps) over the pose with weight `k`. The first call of a frame takes k = 1.
    public void Blend(string name, float t, float k)
    {
        if (k <= 0) return;
        var c = clips[name];
        float f = c.Loop ? (t - MathF.Floor(t)) * c.Frames : Math.Clamp(t, 0, 1) * (c.Frames - 1);
        int i = (int)f % c.Frames, j = c.Loop ? (i + 1) % c.Frames : Math.Min(i + 1, c.Frames - 1);
        float u = f - MathF.Floor(f);
        for (int b = 0; b < bones; b++)
        {
            ref var p = ref pose[b];
            var a = c.Keys[i * bones + b];
            var z = c.Keys[j * bones + b];
            Vector4 x = Vector4.Lerp(a.X, z.X, u), y = Vector4.Lerp(a.Y, z.Y, u), w = Vector4.Lerp(a.Z, z.Z, u);
            p.X = Vector4.Lerp(p.X, x, k); p.Y = Vector4.Lerp(p.Y, y, k); p.Z = Vector4.Lerp(p.Z, w, k);
        }
    }

    public void Skin()
    {
        for (int i = 0; i < verts.Length; i++)
        {
            var v = verts[i];
            var a = pose[v.A];
            if (v.W < 1)
            {
                var b = pose[v.B];
                a.X = Vector4.Lerp(b.X, a.X, v.W); a.Y = Vector4.Lerp(b.Y, a.Y, v.W); a.Z = Vector4.Lerp(b.Z, a.Z, v.W);
            }
            var p = new Vector4(v.Pos, 1);
            var n = new Vector4(v.Norm, 0);
            var normal = new Vector3(Vector4.Dot(a.X, n), Vector4.Dot(a.Y, n), Vector4.Dot(a.Z, n));
            normal.Normalize();
            var (tu, tv) = uvs[i];
            Mesh[i] = new MeshKit3D.Vert(new Vector3(Vector4.Dot(a.X, p), Vector4.Dot(a.Y, p), Vector4.Dot(a.Z, p)), normal, tu, tv, v.Grey, v.Grey, v.Grey, v.Slot);
        }
    }
}
