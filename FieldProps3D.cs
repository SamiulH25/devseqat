using Microsoft.Xna.Framework;

namespace Ironfield;

/// The battlefield props modelled in Blockbench (tools/gltf/blockbench/gen_field_props.js -> Data/meshes/field_props.bin):
/// outcrops, crags, cairns, burial mounds, ruins, bones, snow drifts, pools and clumps of leaf. Each is coloured here by slot,
/// so one model serves every country. Drawing only.
static class FieldProps3D
{
    static readonly Lazy<MeshKit3D?> Kit = new(() =>
    {
        foreach (var dir in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
        {
            var path = Path.Combine(dir, "Data", "meshes", "field_props.bin");
            if (File.Exists(path)) return MeshKit3D.LoadPack(path);
        }
        return null;
    });

    /// Lay `fp_<name>` at `at`, turned by `yaw`. `main` colours slot 1; the lighter top and darker shade follow from it unless given.
    public static void Emit(World.Mesh m, string name, Vector3 at, float yaw, Vector3 scale, Color main, Color? top = null, Color? shade = null)
    {
        if (Kit.Value is not { } kit || !kit.Parts.TryGetValue("fp_" + name, out var verts)) return;
        var base1 = main.ToVector3();
        Vector3 up = top?.ToVector3() ?? base1 * 1.18f, down = shade?.ToVector3() ?? base1 * 0.76f;
        float cos = MathF.Cos(yaw), sin = MathF.Sin(yaw);
        foreach (ref readonly var v in verts.AsSpan())
        {
            var l = v.Pos * scale;
            var n = Vector3.Normalize(v.Norm / scale);
            var c = v.MatId switch { 2 => up, 3 => down, 4 => new Vector3(0.85f, 0.81f, 0.7f), 5 => new Vector3(0.45f, 0.62f, 0.72f), _ => base1 };
            m.Raw(at + new Vector3(l.X * cos - l.Z * sin, l.Y, l.X * sin + l.Z * cos),
                  new Vector3(n.X * cos - n.Z * sin, n.Y, n.X * sin + n.Z * cos), new Color(c * (v.R / 255f)), m.Tag);
        }
    }
}
