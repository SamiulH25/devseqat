using Microsoft.Xna.Framework;

namespace Ironfield;

/// A lord's hall (docs/pre-demo/AUDIENCE.md), painted once into a picture at the art's resolution: a ray a pixel through the same
/// camera the people in it are drawn with, so they stand on its floor. The room is a list of boxes and posts in its people's
/// stuff (dressed stone, brick, timber, whitewash and tile, felt), lit by its fire, its candles and what comes in at the windows,
/// cut into a few tones and dithered. Drawing only; no graphics device.
public sealed class HallPainter
{
    public enum Stuff { Stone, Brick, Plaster, Log, Tile, Felt, Plank, Rug, Wood, DarkWood, Gold, Iron, Cloth, Cloth2, Ember, Glass, Table, Flag, Fur }
    readonly record struct Box(Vector3 Min, Vector3 Max, Stuff S);
    readonly record struct Post(float X, float Z, float R, float Y0, float Y1, Stuff S);
    readonly List<Box> boxes = new();
    readonly List<Post> posts = new();
    /// The flames, drawn moving over the picture by the screen: the place and the size.
    public readonly List<(Vector3 At, float Size)> Flames = new();
    public readonly string Build;
    readonly string people;
    readonly bool round;
    readonly Color cloth, cloth2, sunCol, skyCol, wallCol, woodCol;
    readonly Vector3 sun;
    readonly bool night;
    readonly Stuff wall, floor;
    public const float W = 5.2f, Back = -8.2f, H = 6.2f, Win0 = 2.1f, Win1 = 4.6f;
    static readonly float[] WinZ = { -5.6f, -1.6f, 2.4f };
    readonly int seed;

    public HallPainter(string build, string people, Color cloth, Color cloth2, Color wallCol, Color woodCol, bool night, bool dusk, int seed)
    {
        Build = build; this.people = people; this.cloth = cloth; this.cloth2 = cloth2; this.wallCol = wallCol; this.woodCol = woodCol; this.night = night; this.seed = seed;
        round = build == "tent";
        wall = build switch { "log" => Stuff.Log, "white" => Stuff.Plaster, "tent" => Stuff.Felt, _ => people == "league" ? Stuff.Brick : people == "crimson" ? Stuff.Plaster : Stuff.Stone };
        floor = build switch { "log" => Stuff.Plank, "white" => Stuff.Tile, "tent" => Stuff.Rug, _ => people is "crimson" or "league" ? Stuff.Tile : Stuff.Flag };
        sunCol = night ? new Color(110, 130, 200) : dusk ? new Color(255, 150, 80) : new Color(255, 232, 186);
        skyCol = night ? new Color(34, 42, 78) : dusk ? new Color(226, 140, 96) : new Color(190, 214, 236);
        sun = Vector3.Normalize(new Vector3(-1f, dusk ? 0.42f : 0.72f, -0.18f)); // it comes in at the left
        Furnish();
    }

    void B(float x0, float y0, float z0, float x1, float y1, float z1, Stuff s) => boxes.Add(new(new(x0, y0, z0), new(x1, y1, z1), s));

    void Furnish()
    {
        // The dais with its steps, and the high seat.
        var step = wall is Stuff.Log or Stuff.Felt ? Stuff.Wood : Stuff.Stone;
        B(-2.9f, 0, Back, 2.9f, 0.16f, -4.5f, step); B(-2.4f, 0.16f, Back, 2.4f, 0.34f, -5.1f, step);
        B(-1.1f, 0.34f, -7.2f, 1.1f, 0.36f, -4.9f, Stuff.Cloth);
        B(-0.55f, 0.34f, -7.4f, 0.55f, 0.9f, -6.6f, Stuff.DarkWood); B(-0.62f, 0.34f, -7.6f, 0.62f, 2.5f, -7.4f, Stuff.DarkWood);
        B(-0.45f, 0.9f, -7.41f, 0.45f, 2.25f, -7.38f, Stuff.Cloth); B(-0.5f, 0.9f, -7.3f, 0.5f, 0.98f, -6.65f, Stuff.Cloth2);
        B(-0.7f, 0.34f, -7.4f, -0.55f, 1.25f, -6.6f, Stuff.Wood); B(0.55f, 0.34f, -7.4f, 0.7f, 1.25f, -6.6f, Stuff.Wood);
        B(-0.72f, 2.5f, -7.6f, 0.72f, 2.62f, -7.36f, Stuff.Gold); B(-0.1f, 2.62f, -7.6f, 0.1f, 2.85f, -7.4f, Stuff.Gold);
        // The runner down the room.
        if (!round) B(-0.95f, 0, -4.5f, 0.95f, 0.012f, 12, Stuff.Cloth);
        // Posts and beams.
        var post = wall switch { Stuff.Log or Stuff.Felt => Stuff.DarkWood, Stuff.Brick => Stuff.Stone, Stuff.Plaster => people == "crimson" ? Stuff.Stone : Stuff.Plaster, _ => Stuff.Stone };
        float[] zs = round ? new[] { -3.6f, 1.4f } : new[] { -5.9f, -1.9f, 2.2f };
        foreach (float z in zs)
            foreach (int s in new[] { -1, 1 })
            {
                float x = s * (round ? 2.5f : 3.6f);
                posts.Add(new(x, z, round ? 0.1f : wall == Stuff.Log ? 0.24f : 0.3f, 0, H + 2, post));
                if (!round)
                {
                    B(x - 0.4f, 0, z - 0.4f, x + 0.4f, 0.28f, z + 0.4f, post);
                    B(x - 0.4f, 3.9f, z - 0.4f, x + 0.4f, 4.15f, z + 0.4f, wall == Stuff.Log ? Stuff.Gold : post);
                }
                // A torch on each post.
                if (!round) { B(x - s * 0.36f - 0.05f, 1.95f, z - 0.05f, x - s * 0.36f + 0.05f, 2.3f, z + 0.05f, Stuff.Iron); Flames.Add((new(x - s * 0.36f, 2.36f, z), 0.2f)); }
            }
        if (!round)
        {
            foreach (float z in zs) B(-W, 4.7f, z - 0.16f, W, 5.05f, z + 0.16f, wall == Stuff.Plaster && people != "crimson" ? Stuff.Wood : Stuff.DarkWood);
            if (wall is Stuff.Log or Stuff.Stone) foreach (float x in new[] { -3.6f, 0, 3.6f }) B(x - 0.1f, 5.05f, Back, x + 0.1f, 5.25f, 12, Stuff.DarkWood);
        }
        // The fire: a hearth in the right wall, or in the middle of a tent or a log hall, off to the side of the talk.
        if (round || wall == Stuff.Log)
        {
            float fx = round ? 1.5f : 1.75f, fz = round ? -1.3f : -1.6f;
            B(fx - 0.6f, 0, fz - 0.45f, fx + 0.6f, 0.2f, fz + 0.45f, Stuff.Stone); B(fx - 0.45f, 0.2f, fz - 0.3f, fx + 0.45f, 0.24f, fz + 0.3f, Stuff.Ember);
            Flames.Add((new(fx, 0.24f, fz), 0.6f));
        }
        else
        {
            B(W - 0.9f, 0, -4.5f, W, 2.5f, -3.9f, Stuff.Stone); B(W - 0.9f, 0, -2.1f, W, 2.5f, -1.5f, Stuff.Stone); B(W - 1.05f, 2.2f, -4.6f, W, 2.5f, -1.4f, Stuff.Stone);
            B(W - 0.8f, 2.5f, -4.2f, W, H + 2, -1.8f, Stuff.Stone); B(W - 0.7f, 0, -3.9f, W - 0.1f, 0.14f, -2.1f, Stuff.Ember);
            Flames.Add((new(W - 0.5f, 0.15f, -3), 0.7f));
        }
        // A table on each side, laid.
        foreach (int s in new[] { -1, 1 })
        {
            float x = s * (round ? 2.9f : 2.75f), z0 = round ? -0.6f : s < 0 ? -3.4f : 0.2f, z1 = z0 + (round ? 1.6f : 3.4f), top = round ? 0.5f : 0.86f;
            B(x - 0.42f, top - 0.07f, z0, x + 0.42f, top, z1, Stuff.Table);
            foreach (float z in new[] { z0 + 0.15f, z1 - 0.25f }) B(x - 0.34f, 0, z, x + 0.34f, top - 0.07f, z + 0.1f, Stuff.DarkWood);
            for (int i = 0; i < 4; i++)
            {
                float z = z0 + 0.35f + i * (z1 - z0 - 0.6f) / 3, dx = (Ease.Hash(seed + i * 7 + s) - 0.5f) * 0.4f;
                if (i % 2 == 0) { B(x + dx - 0.05f, top, z - 0.05f, x + dx + 0.05f, top + 0.16f, z + 0.05f, Stuff.Gold); B(x - dx - 0.14f, top, z + 0.1f, x - dx + 0.14f, top + 0.04f, z + 0.34f, Stuff.Wood); }
                else if (i == 1) { B(x - 0.03f, top, z - 0.03f, x + 0.03f, top + 0.24f, z + 0.03f, Stuff.Iron); Flames.Add((new(x, top + 0.26f, z), 0.1f)); }
            }
        }
        if (!round && wall == Stuff.Log) // shields along the walls
            for (int i = 0; i < 5; i++) foreach (int s in new[] { -1, 1 }) { float z = -6.6f + i * 2.1f; B(s * W - 0.1f, 1.5f, z - 0.34f, s * W + 0.1f, 2.2f, z + 0.34f, i % 2 == 0 ? Stuff.Cloth : Stuff.Cloth2); }
        if (round) B(-1.2f, 0, -3.4f, 1.2f, 0.015f, 3.4f, Stuff.Cloth); // the best rug
        if (round) { B(-4.6f, 0, -5.2f, -3.4f, 0.6f, -4.4f, Stuff.Wood); B(-4.4f, 0.6f, -5.1f, -3.6f, 0.95f, -4.5f, Stuff.Cloth); B(3.4f, 0, -5.2f, 4.6f, 0.7f, -4.4f, Stuff.Wood); B(3.5f, 0.7f, -5.1f, 4.4f, 0.9f, -4.5f, Stuff.Fur); }
    }

    bool HitBox(in Box b, Vector3 o, Vector3 d, float max, out float t, out Vector3 n)
    {
        float t0 = 1e-3f, t1 = max; n = Vector3.Up; t = 0;
        for (int a = 0; a < 3; a++)
        {
            float oo = a == 0 ? o.X : a == 1 ? o.Y : o.Z, dd = a == 0 ? d.X : a == 1 ? d.Y : d.Z, lo = a == 0 ? b.Min.X : a == 1 ? b.Min.Y : b.Min.Z, hi = a == 0 ? b.Max.X : a == 1 ? b.Max.Y : b.Max.Z;
            if (MathF.Abs(dd) < 1e-7f) { if (oo < lo || oo > hi) return false; continue; }
            float u = (lo - oo) / dd, v = (hi - oo) / dd; bool flip = u > v;
            if (flip) (u, v) = (v, u);
            if (u > t0) { t0 = u; float s = flip ? 1 : -1; n = a == 0 ? new(s, 0, 0) : a == 1 ? new(0, s, 0) : new(0, 0, s); }
            t1 = MathF.Min(t1, v);
            if (t0 > t1) return false;
        }
        t = t0; return t0 > 1.5e-3f;
    }

    static bool HitPost(in Post p, Vector3 o, Vector3 d, float max, out float t)
    {
        float ox = o.X - p.X, oz = o.Z - p.Z, a = d.X * d.X + d.Z * d.Z, b = ox * d.X + oz * d.Z, c = ox * ox + oz * oz - p.R * p.R, q = b * b - a * c;
        t = 0; if (q <= 0 || a < 1e-9f) return false;
        t = (-b - MathF.Sqrt(q)) / a; float y = o.Y + d.Y * t;
        return t > 2e-3f && t < max && y >= p.Y0 && y <= p.Y1;
    }

    /// Something stands between a point and a light.
    bool Dark(Vector3 o, Vector3 d, float max)
    {
        foreach (var b in boxes) if (b.S is not (Stuff.Ember or Stuff.Iron) && HitBox(b, o, d, max, out _, out _)) return true;
        foreach (var p in posts) if (HitPost(p, o, d, max, out _)) return true;
        return false;
    }

    static bool InWindow(float y, float z)
    {
        foreach (float w in WinZ) { float dz = MathF.Abs(z - w); if (dz < 0.62f && y > Win0 && y < Win1 - dz * dz * 1.2f) return true; }
        return false;
    }

    static float N(float x, float y, int s)
    {
        int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y); float fx = x - ix, fy = y - iy; fx *= fx * (3 - 2 * fx); fy *= fy * (3 - 2 * fy);
        float R(int a, int b) { uint h = (uint)a * 0x8DA6B343u ^ (uint)b * 0xD8163841u ^ (uint)s * 0xCB1AB31Fu; h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15; return (h & 0xFFFFFF) / (float)0x1000000; }
        return MathHelper.Lerp(MathHelper.Lerp(R(ix, iy), R(ix + 1, iy), fx), MathHelper.Lerp(R(ix, iy + 1), R(ix + 1, iy + 1), fx), fy);
    }

    /// Blocks or bricks: the tone of a course of them, dark in the joint.
    static float Course(float u, float v, float w, float h, int s)
    {
        int row = (int)MathF.Floor(v / h); float uu = u / w + (row & 1) * 0.5f, fu = uu - MathF.Floor(uu), fv = v / h - row;
        if (fu * w < 0.025f || fv * h < 0.025f) return 0.55f;
        return 0.86f + (N(MathF.Floor(uu) * 3.7f, row * 5.3f, s) - 0.5f) * 0.34f + (fv > 0.9f ? 0.08f : 0);
    }

    Color Surface(Stuff s, Vector3 p, Vector3 n)
    {
        float u = MathF.Abs(n.X) > 0.5f ? p.Z : p.X, v = MathF.Abs(n.Y) > 0.5f ? p.Z : p.Y, grain = N(p.X * 9, (p.Y + p.Z) * 9, seed);
        Color K(Color c, float k) => Kit.Mul(c, k);
        switch (s)
        {
            case Stuff.Stone: return K(Color.Lerp(wallCol, new Color(150, 144, 134), 0.55f), Course(u, v, 0.8f, 0.4f, seed) * (0.9f + grain * 0.2f));
            case Stuff.Brick: return K(new Color(156, 92, 70), Course(u, v, 0.34f, 0.15f, seed) * (0.9f + grain * 0.2f));
            case Stuff.Plaster:
                // A painted dado under the whitewash.
                if (v < 1.25f && MathF.Abs(n.Y) < 0.5f)
                {
                    if (v > 1.15f) return K(new Color(196, 160, 90), 0.9f);
                    int a = (int)MathF.Floor(u / 0.22f), b = (int)MathF.Floor(v / 0.22f); float fu = u / 0.22f - a - 0.5f, fv = v / 0.22f - b - 0.5f;
                    var c0 = people == "crimson" ? new Color(146, 84, 62) : new Color(64, 116, 132);
                    return MathF.Abs(fu) + MathF.Abs(fv) < 0.36f ? K(Color.Lerp(c0, Color.White, 0.6f), 0.9f) : K(c0, ((a + b) & 1) == 0 ? 1 : 0.85f);
                }
                return K(Color.Lerp(wallCol, new Color(228, 212, 184), 0.5f), 0.9f + N(u * 1.6f, v * 1.6f, seed) * 0.14f);
            case Stuff.Log: { float f = v / 0.36f - MathF.Floor(v / 0.36f); return K(Color.Lerp(woodCol, new Color(134, 96, 62), 0.6f), (0.62f + 0.5f * MathF.Sin(f * MathF.PI)) * (0.85f + N(u * 1.5f, v * 14, seed) * 0.3f)); }
            case Stuff.Felt:
            {
                if (p.Y < 2.3f) { float a = MathF.Atan2(p.X, p.Z + 1) * 7; float l1 = MathF.Abs((a + p.Y * 1.4f) * 2 % 1), l2 = MathF.Abs((a - p.Y * 1.4f) * 2 % 1 + 1) % 1; if (l1 < 0.16f || l2 < 0.16f) return new Color(130, 84, 54); }
                if (p.Y is > 2.3f and < 2.75f) return MathF.Sin(MathF.Atan2(p.X, p.Z + 1) * 46) + MathF.Sin((p.Y - 2.5f) * 14) > 0.2f ? cloth : new Color(196, 164, 96);
                return K(new Color(206, 190, 160), 0.86f + grain * 0.16f);
            }
            case Stuff.Plank: { int b = (int)MathF.Floor(p.X / 0.34f); float f = p.X / 0.34f - b; return K(new Color(126, 92, 62), f < 0.06f ? 0.5f : (0.8f + N(b * 7.1f, p.Z * 0.5f, seed) * 0.3f) * (0.9f + N(p.X * 20, p.Z * 2, seed) * 0.2f)); }
            case Stuff.Tile: { int a = (int)MathF.Floor(p.X / 0.6f), b = (int)MathF.Floor(p.Z / 0.6f); var c = ((a + b) & 1) == 0 ? new Color(190, 168, 134) : people == "crimson" ? new Color(140, 78, 58) : people == "league" ? new Color(96, 84, 78) : new Color(92, 118, 122); return K(c, 0.86f + N(a * 3.1f, b * 5.7f, seed) * 0.2f + grain * 0.06f); }
            case Stuff.Flag: return K(new Color(138, 128, 114), Course(p.X, p.Z, 0.9f, 0.6f, seed + 3) * (0.85f + grain * 0.22f));
            case Stuff.Rug: { int a = (int)MathF.Floor(p.X / 1.5f), b = (int)MathF.Floor(p.Z / 2.1f); float f = MathF.Sin(p.X * 12) * MathF.Sin(p.Z * 12); var c = ((a + b) & 1) == 0 ? new Color(124, 58, 46) : new Color(92, 76, 96); return K(f > 0.45f ? new Color(188, 150, 92) : c, 0.85f + grain * 0.2f); }
            case Stuff.Cloth:
            case Stuff.Cloth2:
            {
                var c = s == Stuff.Cloth ? cloth : cloth2;
                if (n.Y > 0.5f && p.Y < 0.1f) { float e = round ? 1.2f : 0.95f, d = e - MathF.Abs(p.X); if (d is > 0.1f and < 0.2f) return new Color(206, 168, 92); if (MathF.Abs(p.X) < 0.5f && MathF.Abs(MathF.Abs(p.X) + MathF.Abs((p.Z + 100) % 1.4f - 0.7f) - 0.36f) < 0.05f) return Color.Lerp(c, new Color(206, 168, 92), 0.6f); }
                return K(c, 0.84f + grain * 0.22f);
            }
            case Stuff.Wood: return K(Color.Lerp(woodCol, new Color(140, 98, 62), 0.6f), 0.85f + N(u * 18, v * 3, seed) * 0.28f);
            case Stuff.DarkWood: return K(Color.Lerp(woodCol, new Color(82, 56, 40), 0.7f), 0.85f + N(u * 16, v * 3, seed) * 0.3f);
            case Stuff.Table: return K(new Color(156, 116, 78), 0.85f + N(p.X * 24, p.Z * 3, seed) * 0.28f);
            case Stuff.Gold: return new Color(226, 180, 84);
            case Stuff.Iron: return new Color(66, 62, 66);
            case Stuff.Fur: return K(new Color(110, 84, 64), 0.7f + grain * 0.5f);
            case Stuff.Ember: return grain > 0.5f ? new Color(255, 160, 60) : new Color(190, 60, 26);
            default: return new Color(150, 144, 134);
        }
    }

    /// The picture: `ray` gives each pixel's ray.
    public Color[] Paint(int w, int h, Func<float, float, (Vector3 O, Vector3 D)> ray)
    {
        var pix = new Color[w * h];
        System.Threading.Tasks.Parallel.For(0, h, y => { for (int x = 0; x < w; x++) { var (o, d) = ray(x + 0.5f, y + 0.5f); pix[y * w + x] = Trace(o, d, x, y); } });
        return pix;
    }

    static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

    Color Trace(Vector3 o, Vector3 d, int px, int py)
    {
        float best = 60; var n = Vector3.Up; Stuff s = wall; bool roof = false, window = false;
        if (d.Y < 0) { best = -o.Y / d.Y; s = floor; }
        if (round)
        {
            const float R = 6.6f; float oz = o.Z + 1, a = d.X * d.X + d.Z * d.Z, b = o.X * d.X + oz * d.Z, c = o.X * o.X + oz * oz - R * R, disc = b * b - a * c;
            if (disc > 0) { float t = (-b + MathF.Sqrt(disc)) / a; if (t > 0 && t < best) { best = t; var p = o + d * t; n = Vector3.Normalize(new(-p.X, 0, -(p.Z + 1))); s = Stuff.Felt; roof = p.Y > 3.1f; } }
        }
        else
        {
            float t = (Back - o.Z) / d.Z; if (d.Z < 0 && t < best) { best = t; n = new(0, 0, 1); s = wall; }
            t = d.X < 0 ? (-W - o.X) / d.X : d.X > 0 ? (W - o.X) / d.X : 99; if (t < best) { best = t; n = new(d.X < 0 ? 1 : -1, 0, 0); s = wall; var p = o + d * t; window = d.X < 0 && InWindow(p.Y, p.Z); }
            // A pitched roof of boards (a flat one under beams in the south).
            foreach (int sd in new[] { -1, 1 })
            {
                float pitch = Build == "white" || people is "crimson" or "league" ? 0 : 0.62f; var rn = Vector3.Normalize(new(-sd * pitch, -1, 0)); float dn = Vector3.Dot(d, rn); if (dn >= 0) continue;
                float tr = Vector3.Dot(new Vector3(sd * W, H - 0.6f, 0) - o, rn) / dn; var p = o + d * tr; if (tr > 0 && tr < best && (p.X * sd >= 0)) { best = tr; n = rn; s = Stuff.DarkWood; roof = true; window = false; }
            }
        }
        foreach (var b in boxes) if (HitBox(b, o, d, best, out float t, out var bn)) { best = t; n = bn; s = b.S; roof = window = false; }
        foreach (var p in posts) if (HitPost(p, o, d, best, out float t)) { best = t; var at = o + d * t; n = Vector3.Normalize(new(at.X - p.X, 0, at.Z - p.Z)); s = p.S; roof = window = false; }
        var hit = o + d * best;
        float bay = (Bayer[(py & 3) * 4 + (px & 3)] + 0.5f) / 16f;
        if (window)
        {
            foreach (float wz in WinZ) { float dz = MathF.Abs(hit.Z - wz); if (dz < 0.62f && (MathF.Abs(dz) < 0.05f || MathF.Abs((hit.Y - Win0) % 0.7f) < 0.06f)) return new Color(40, 34, 36); }
            bool pane = N(hit.Z * 6, hit.Y * 6, seed) > 0.62f;
            var g = people is "azure" or "order" or "crimson" && !night && pane ? Color.Lerp(skyCol, cloth, 0.55f) : skyCol;
            return Kit.Mul(g, night ? 1.4f : 1.12f);
        }
        if (s == Stuff.Ember) return Surface(s, hit, n);
        var albedo = Surface(s, hit, n);
        if (roof && round) albedo = MathF.Abs((MathF.Atan2(hit.X, hit.Z + 1) * 10 % 1 + 1) % 1 - 0.5f) < 0.1f ? new Color(140, 74, 48) : albedo;
        // ---- light ----
        Vector3 L = night ? new(0.21f, 0.2f, 0.26f) : new(0.34f, 0.33f, 0.34f);
        L += (n.Y * 0.5f + 0.5f) * (night ? new Vector3(0.03f, 0.03f, 0.06f) : new Vector3(0.12f, 0.12f, 0.13f));
        var from = hit + n * 0.02f;
        if (!round)
        {
            // Sun (or the moon) through the windows of the left wall.
            float nd = Vector3.Dot(n, sun);
            if (nd > 0) { float t = (-W - from.X) / sun.X; var at = from + sun * t; if (t > 0 && InWindow(at.Y, at.Z) && !Dark(from, sun, t - 0.05f)) L += sunCol.ToVector3() * (night ? 0.5f : 1.35f) * nd; }
            // And the pale glow of the windows themselves.
            foreach (float wz in WinZ) { var to = new Vector3(-W + 0.1f, 3.3f, wz) - hit; float dd = to.LengthSquared(); L += skyCol.ToVector3() * MathF.Max(0, Vector3.Dot(n, to / MathF.Sqrt(dd))) * (night ? 0.5f : 1.5f) / (2 + dd); }
        }
        else { var to = new Vector3(0, 5.6f, -1) - hit; float dd = to.LengthSquared(); L += skyCol.ToVector3() * MathF.Max(0.1f, Vector3.Dot(n, to / MathF.Sqrt(dd))) * (night ? 1f : 5f) / (2 + dd); }
        foreach (var (at, size) in Flames)
        {
            var to = at + new Vector3(0, size * 0.5f, 0) - hit; float dd = to.LengthSquared(), len = MathF.Sqrt(dd); var l = to / len; float nd = Vector3.Dot(n, l);
            if (nd <= -0.2f) continue;
            float k = (nd * 0.8f + 0.2f) * size * (size > 0.4f ? 3.6f : 2.6f) * (night ? 1.35f : 0.8f) / (0.35f + dd);
            if (k < 0.012f) continue;
            if (size > 0.4f && Dark(from, l, len - 0.5f)) k *= 0.2f;
            L += new Vector3(1.25f, 0.74f, 0.34f) * MathF.Max(0, k);
        }
        // Corners are dark, and so is the roof.
        float ao = round ? 1 : MathF.Min(1, 0.5f + MathF.Min(W - MathF.Abs(hit.X), MathF.Min(hit.Z - Back, 2)) * 0.7f);
        ao *= MathF.Min(1, 0.62f + MathF.Min(hit.Y, 1) * 0.5f + (n.Y > 0.5f ? 0.5f : 0));
        if (roof) L *= 0.55f;
        L *= MathHelper.Lerp(1, ao, 0.55f);
        // Cut into tones: the light in steps, dithered between them; shadows cool, lights warm.
        float lum = MathF.Max(L.X, MathF.Max(L.Y, L.Z)), steps = 11, q = MathF.Sqrt(lum) * steps, f = MathF.Floor(q);
        if (q - f > bay) f++;
        float lit = f / steps; lit *= lit;
        var tint = lum > 1e-4f ? L / lum : Vector3.One;
        var c3 = albedo.ToVector3() * tint * lit; c3 = c3 * 1.12f / (Vector3.One + c3 * 0.32f);
        c3 += new Vector3(0.012f, 0.01f, 0.03f) * (1 - MathF.Min(1, lit));
        return new Color(Vector3.Clamp(c3, Vector3.Zero, Vector3.One));
    }
}
