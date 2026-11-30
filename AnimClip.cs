using System.Text;
using Microsoft.Xna.Framework;

namespace Ironfield;

/// Compact binary animation bank compiled from Blockbench .bbmodel rigs (tools/gltf/bbanim_to_ianm.mjs -> Data/anims/units.ianm).
/// Headless-safe (math types only). Evaluates baked 30 FPS character-local bone poses in O(1) with zero GC allocations.
sealed class AnimBank
{
    readonly Dictionary<string, AnimClip> clips;

    AnimBank(Dictionary<string, AnimClip> clips) => this.clips = clips;

    public int Count => clips.Count;

    public bool TryGet(string rig, string clipName, out AnimClip clip) =>
        clips.TryGetValue($"{rig}:{clipName}", out clip!);

    public static AnimBank? TryLoad()
    {
        var env = Environment.GetEnvironmentVariable("IRONFIELD_ANIM_PACK");
        if (!string.IsNullOrWhiteSpace(env) && File.Exists(env))
            return Load(env);

        foreach (var dir in new[] { AppContext.BaseDirectory, Environment.CurrentDirectory })
        {
            var path = Path.Combine(dir, "Data", "anims", "units.ianm");
            if (File.Exists(path)) return Load(path);
        }
        return null;
    }

    public static AnimBank Load(string path)
    {
        using var fs = File.OpenRead(path);
        using var br = new BinaryReader(fs, Encoding.UTF8);
        var magic = Encoding.ASCII.GetString(br.ReadBytes(4));
        if (magic != "IANM") throw new InvalidDataException($"Bad IANM magic in {path}: {magic}");
        uint ver = br.ReadUInt32();
        if (ver != 1) throw new InvalidDataException($"Unsupported IANM version {ver} in {path}");
        uint count = br.ReadUInt32();
        var map = new Dictionary<string, AnimClip>((int)count, StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < count; i++)
        {
            string name = ReadStr(br);
            string rig = ReadStr(br);
            float length = br.ReadSingle();
            float fps = br.ReadSingle();
            byte flags = br.ReadByte();
            int boneCount = br.ReadUInt16();
            int frameCount = br.ReadUInt16();

            var boneIndex = new Dictionary<string, int>(boneCount, StringComparer.OrdinalIgnoreCase);
            for (int b = 0; b < boneCount; b++)
                boneIndex[ReadStr(br)] = b;

            int total = frameCount * boneCount;
            var pos = new Vector3[total];
            var rot = new Quaternion[total];
            for (int k = 0; k < total; k++)
            {
                pos[k] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                rot[k] = new Quaternion(br.ReadSingle(), br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
            }

            var clip = new AnimClip(name, rig, length, fps, (flags & 1) != 0, boneCount, frameCount, boneIndex, pos, rot);
            map[$"{rig}:{name}"] = clip;
        }
        return new AnimBank(map);
    }

    static string ReadStr(BinaryReader br)
    {
        int len = br.ReadUInt16();
        return Encoding.UTF8.GetString(br.ReadBytes(len));
    }
}

sealed class AnimClip
{
    public readonly string Name;
    public readonly string Rig;
    public readonly float Length;
    public readonly float Fps;
    public readonly bool Loop;
    public readonly int BoneCount;
    public readonly int FrameCount;
    readonly Dictionary<string, int> boneIndex;
    readonly Vector3[] pos;
    readonly Quaternion[] rot;

    public AnimClip(string name, string rig, float length, float fps, bool loop, int boneCount, int frameCount,
        Dictionary<string, int> boneIndex, Vector3[] pos, Quaternion[] rot)
    {
        Name = name; Rig = rig; Length = length; Fps = fps; Loop = loop;
        BoneCount = boneCount; FrameCount = frameCount;
        this.boneIndex = boneIndex; this.pos = pos; this.rot = rot;
    }

    public int BoneOf(string name) => boneIndex.TryGetValue(name, out int idx) ? idx : -1;

    /// Sample character-local bone position (metres) and rotation at normalized time u in [0, 1].
    public bool SampleNormalized(int boneIdx, float u, out Vector3 p, out Quaternion q)
    {
        if (boneIdx < 0 || boneIdx >= BoneCount || FrameCount == 0)
        {
            p = Vector3.Zero; q = Quaternion.Identity;
            return false;
        }
        float clamped = Loop ? (u - MathF.Floor(u)) : Math.Clamp(u, 0f, 1f);
        float fPos = clamped * (FrameCount - 1);
        int f0 = (int)MathF.Floor(fPos);
        int f1 = Math.Min(FrameCount - 1, f0 + 1);
        float a = fPos - f0;

        int i0 = f0 * BoneCount + boneIdx;
        int i1 = f1 * BoneCount + boneIdx;
        p = Vector3.Lerp(pos[i0], pos[i1], a);
        var q0 = rot[i0];
        var q1 = rot[i1];
        if (Quaternion.Dot(q0, q1) < 0f) q1 = new Quaternion(-q1.X, -q1.Y, -q1.Z, -q1.W);
        q = Quaternion.Slerp(q0, q1, a);
        return true;
    }
}
