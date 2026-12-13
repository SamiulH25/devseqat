using Microsoft.Xna.Framework;

namespace Ironfield;

/// The plants of the map and the battlefield, modelled in Blender (tools/blender/flora_models.py -> Data/meshes/flora.bin): oaks, spruces,
/// pines, birches and the rest, a few variants of each named `<kind>_<n>`. A vertex's slot says how the game colours it: `Leaf` and `Leaf2`
/// (the lighter new growth) take the plant's leaf colour times the grey the model carries (baked occlusion and a gradient; 200 = a tone of
/// 1), `Stone` and `Straw` likewise; `Bark` and `Fix` carry their own colour. Drawing only.
static class FloraKit3D
{
    public const byte Fix = 0, Bark = 1, Leaf = 2, Leaf2 = 3, Stone = 4, Straw = 5;

    sealed record Part(MeshKit3D.Vert[] Verts, float Height);

    static readonly Lazy<Dictionary<string, Part[]>> Kinds = new(Load);

    static Dictionary<string, Part[]> Load()
    {
        var kinds = new Dictionary<string, Part[]>();
        foreach (var dir in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
        {
            var path = Path.Combine(dir, "Data", "meshes", "flora.bin");
            if (!File.Exists(path)) continue;
            foreach (var g in MeshKit3D.LoadPack(path).Parts.GroupBy(p => p.Key[..p.Key.LastIndexOf('_')]))
                kinds[g.Key] = g.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => new Part(p.Value, MathF.Max(0.1f, p.Value.Max(v => v.Pos.Y)))).ToArray();
            break;
        }
        return kinds;
    }

    /// How many variants of `kind` the pack holds (0: none, the code-built plant stands in).
    public static int Count(string kind) => Kinds.Value.TryGetValue(kind, out var p) ? p.Length : 0;

    /// Lay variant `pick` of `kind` with its foot at `at`, turned by `yaw`, scaled by `scale`. `leaf` colours its leaves (`light`, else a
    /// yellower green, the new growth); `stone` and `straw` their slots. Wind moves it by `sway` (more toward the top), `leafy` is how leafy
    /// the shader takes its leaves, `barkLeafy` its bark (a trunk that thins with the crown in the command view); `still` is the share of the sway
    /// felt at the foot (0 for a tussock rooted in the ground).
    public static void Emit(World.Mesh m, string kind, int pick, Vector3 at, float yaw, Vector3 scale, Color leaf, float sway, float leafy = 1,
        Color? light = null, Color? stone = null, Color? straw = null, float barkLeafy = 0.06f, float fixLeafy = 0, float still = 0.7f)
    {
        if (!Kinds.Value.TryGetValue(kind, out var parts)) return;
        var part = parts[pick % parts.Length];
        Vector3 leafC = leaf.ToVector3(), leaf2C = (light ?? Color.Lerp(leaf, new Color(172, 182, 86), 0.2f)).ToVector3();
        Vector3 stoneC = (stone ?? new Color(128, 126, 122)).ToVector3(), strawC = (straw ?? new Color(204, 182, 112)).ToVector3();
        float cos = MathF.Cos(yaw), sin = MathF.Sin(yaw), inv = 1 / part.Height;
        var invScale = new Vector3(1 / scale.X, 1 / scale.Y, 1 / scale.Z);
        foreach (ref readonly var v in part.Verts.AsSpan())
        {
            var l = v.Pos * scale;
            var n = Vector3.Normalize(v.Norm * invScale);
            float g = v.R / 200f;
            var c = v.MatId switch
            {
                Leaf => leafC * g, Leaf2 => leaf2C * g, Stone => stoneC * g, Straw => strawC * g,
                _ => new Vector3(v.R, v.G, v.B) / 200f,
            };
            float h = Math.Clamp(v.Pos.Y * inv, 0, 1);
            var tag = new Vector2(sway * (still + (1.3f - still) * h), v.MatId is Leaf or Leaf2 or Straw ? leafy : v.MatId == Bark ? barkLeafy : fixLeafy);
            m.Raw(at + new Vector3(l.X * cos - l.Z * sin, l.Y, l.X * sin + l.Z * cos),
                  new Vector3(n.X * cos - n.Z * sin, n.Y, n.X * sin + n.Z * cos), new Color(Vector3.Clamp(c, Vector3.Zero, Vector3.One)), tag);
        }
    }
}
