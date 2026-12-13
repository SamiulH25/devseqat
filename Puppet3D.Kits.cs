using Microsoft.Xna.Framework;

namespace Ironfield;

/// What the game adds to a kit's parts (Mesh3D.Kits.cs) that the models leave blank: its accent colour and the arms.
sealed partial class Puppet3D
{
    /// Set the accent slot for the man about to be drawn (after his horse, which has the slot to itself).
    void Accent(Look look)
    {
        if (ShadowOnly || MeshKit3D.AccentOf(look.Kit) is not { } colour) return;
        palCols[13] = colour.ToVector3() * palCols[0];
        palDirty = true;
    }

    /// The coat and mane of an Eyrie horse: dun for the common riders, grey for peregrines and nobles (a noble's mane is
    /// pale). The legs and tail are the game's own, so they take the colour from here.
    void EyrieCoat(string barding)
    {
        if (ShadowOnly) return;
        if (barding.StartsWith("order_", StringComparison.Ordinal))
        {
            bool frost = barding == "order_wolf3"; // the orders' horses are pale
            palCols[11] = (frost ? new Color(172, 176, 184) : new Color(222, 220, 214)).ToVector3() * palCols[0];
            palCols[12] = (frost ? new Color(236, 238, 240) : new Color(244, 242, 232)).ToVector3() * palCols[0];
            palDirty = true;
            return;
        }
        bool noble = barding is "eyrie_light" or "eyrie_full", grey = noble || barding == "eyrie_grey";
        palCols[11] = (grey ? new Color(195, 196, 200) : new Color(184, 145, 95)).ToVector3() * palCols[0];
        palCols[12] = (noble ? new Color(232, 225, 207) : new Color(42, 29, 22)).ToVector3() * palCols[0];
        palDirty = true;
    }

    /// Which mix of his kit a man wears: his own, from his seed.
    static int KitMixOf(int seed)
    {
        // Seeds run in order down a company: scramble them well, or neighbours differ only in their helms.
        uint h = (uint)seed;
        h = (h ^ (h >> 16)) * 0x7feb352du;
        h = (h ^ (h >> 15)) * 0x846ca68bu;
        return (int)((h ^ (h >> 16)) % MeshKit3D.KitMixes);
    }

    /// Where a back standard's pole stands (metres, in the torso's frame) and how far up it the banner's top reaches.
    const float BackStandardFoot = 1.0f, BackStandardZ = -0.3f, BackStandardTop = 1.66f;

    /// The company's own banner on a kit's war lance, hoisted under the point. At a halt it flies with the wind, at the
    /// gallop it streams back and stands out stiff; on a couched lance it stands up off the shaft.
    void LanceBanner(BannerAtlas.Cell cell, Vector3 butt, Vector3 dir, float stream, float level, float phase, float carry, float top)
    {
        var up = Vector3.Normalize(WDir(dir));
        var wind = Vector3.Normalize(new Vector3(Shading.Wind.X, 0, Shading.Wind.Y));
        var along = Vector3.Lerp(Vector3.Lerp(wind, -WDir(Vector3.UnitZ), stream), Vector3.Up, level);
        var side = along - up * Vector3.Dot(along, up);
        side = side.LengthSquared() > 1e-4f ? Vector3.Normalize(side) : Vector3.Normalize(Vector3.Cross(up, wind));
        var cloth = cell.Cloth;
        // The standard's cloth, shrunk to what a rider can carry on a lance.
        float size = (cloth.Bar ? MathF.Min(0.7f / cloth.Wide, 1f / cloth.High) : MathF.Min(0.95f / cloth.Wide, 0.75f / cloth.High)) * scale * carry;
        float blow = MathF.Max(0.5f, stream), beat = cloth.Bar ? 1.2f + 0.8f * blow : 1.9f + 1.1f * blow;
        var pose = new BannerPose
        {
            Up = up, Side = side, Face = Vector3.Normalize(Vector3.Cross(side, up)), Stream = stream, Scale = size,
            Wave = (Now * 6f + phase * MathF.Tau) / beat, // the same beat at any pace, so it never jumps as the horse speeds up
        };
        pose.Foot = W(butt + dir * top) - up * ((pose.PoleTop - 0.1f * size));
        if (cloth.Bar) // what hangs needs a crossbar
        {
            Vector3 mid = pose.Foot + up * (pose.PoleTop - 0.17f * size), arm = side * ((cloth.Wide / 2 + 0.1f) * size), thick = up * (0.09f * size);
            var gold = new Color(236, 190, 78, 0);
            VertexPNCT At(Vector3 p) => new(p, pose.Face, gold, Vector2.Zero);
            verts.Reserve(6);
            verts.Add(At(mid - arm)); verts.Add(At(mid + arm)); verts.Add(At(mid + arm + thick));
            verts.Add(At(mid - arm)); verts.Add(At(mid + arm + thick)); verts.Add(At(mid - arm + thick));
        }
        LayCloth(pose, cell);
    }

    /// The company's arms on a kit's bare patch (a shield's face): the patch's box in x and y takes the
    /// whole of the arms, mirrored on what faces backwards so they read the right way from both sides.
    void EmitArms(BannerAtlas.Cell cell, MeshKit3D.Vert[] patch, Vector3 at, Vector3 rx, Vector3 uy, Vector3 fz, float sx = 1f, float sy = 1f)
    {
        Vector2 min = new(float.MaxValue), max = new(float.MinValue);
        foreach (var v in patch)
        {
            var p = new Vector2(v.Pos.X, v.Pos.Y);
            min = Vector2.Min(min, p);
            max = Vector2.Max(max, p);
        }
        var white = new Color(255, 255, 255, 0);
        verts.Reserve(patch.Length);
        foreach (var v in patch)
        {
            float u = (v.Pos.X - min.X) / (max.X - min.X);
            var normal = WDir(Vector3.Normalize(rx * v.Norm.X + uy * v.Norm.Y + fz * v.Norm.Z));
            var pos = W(at + rx * (v.Pos.X * sx) + uy * (v.Pos.Y * sy) + fz * v.Pos.Z);
            verts.Add(new(pos, normal, white, cell.FaceUV(v.Norm.Z < 0 ? 1 - u : u, (max.Y - v.Pos.Y) / (max.Y - min.Y))));
        }
    }
}
