using Microsoft.Xna.Framework;

namespace Ironfield;

/// The Blender-modelled plants (FloraKit3D) laid in the map's trees. Drawing only.
sealed partial class World
{
    /// A tree of `kind` from the flora pack at `b`, `s` times its modelled size, a variant by the plant's own dice, turned and stretched a
    /// little. False when the pack has none (the code-built tree stands in).
    static bool FloraTree(Mesh m, string kind, Vector3 b, float s, Random r, Color leaf, float sway, float leafy = 1, Color? light = null, Color? stone = null, float still = 0.7f)
    {
        int n = FloraKit3D.Count(kind);
        if (n == 0) return false;
        int pick = r.Next(n);
        float yaw = r.NextSingle() * MathF.Tau, wide = 1 + (r.NextSingle() - 0.5f) * 0.24f;
        FloraKit3D.Emit(m, kind, pick, b, yaw, new Vector3(wide, 0.9f + r.NextSingle() * 0.24f, wide) * s, leaf, sway, leafy, light, stone, still: still);
        return true;
    }
}
