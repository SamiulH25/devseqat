using Microsoft.Xna.Framework;

namespace Ironfield;

/// A standard as it stands in the field (docs/pre-demo/BANNERS.md BN1, BN3), for the 3D puppet and the painted one: the pole, the design's
/// cloth (cut to its shape by its picture), finial, crossbar, cords, tails, bells and trophies. In battle the cloth flies with the wind (`fly`); elsewhere it turns to the camera.
struct BannerPose
{
    public Vector3 Foot, Up, Side, Face;
    public float Wave, Stream, Scale;
    public bool Fallen;

    public static Vector3 FlySide(Vector2? fly, Vector3 camRight) => fly is Vector2 f ? new Vector3(f.X, 0, f.Y) : camRight;

    public static BannerPose At(Vector2 pos, float ground, Vector3 camRight, float wave, float stream, float lean, Vector2 fallDir, float scale)
    {
        var up = Vector3.Up;
        if (lean != 0)
        {
            var d = fallDir.LengthSquared() > 1e-4f ? Vector2.Normalize(fallDir) : Vector2.UnitX;
            up = Vector3.Normalize(Vector3.Up * MathF.Cos(lean) + new Vector3(d.X, 0, d.Y) * MathF.Sin(lean));
        }
        var side = camRight - up * Vector3.Dot(camRight, up);
        side = side.LengthSquared() > 1e-4f ? Vector3.Normalize(side) : Vector3.UnitX;
        return new BannerPose { Foot = new Vector3(pos.X, ground, pos.Y), Up = up, Side = side, Face = Vector3.Normalize(Vector3.Cross(side, up)), Wave = wave, Stream = stream, Scale = scale, Fallen = lean != 0 };
    }

    public readonly float PoleTop => 4.75f * Scale;

    /// A point of the cloth: u along and v across as the picture has them.
    public readonly Vector3 Cloth(BannerCloth c, float u, float v, out Vector3 normal)
    {
        float wind = MathF.Max(0.5f, Stream), w = c.Wide * Scale, h = c.High * Scale, top = PoleTop - 0.1f * Scale;
        if (c.Bar)
        {
            float hang = v * v, ph = Wave * (1.2f + 0.8f * wind) - v * 3.2f + u * 1.3f;
            float z = MathF.Sin(ph) * (0.05f + 0.12f * wind) * hang * Scale + MathF.Sin(u * 9 + Wave * 0.7f) * 0.035f * v * Scale;
            float x = MathF.Sin(Wave * 0.9f - v * 1.4f) * 0.07f * wind * hang * Scale;
            normal = Vector3.Normalize(Face + Side * MathF.Cos(u * 9 + Wave * 0.7f) * 0.22f * v + Up * MathF.Cos(ph) * 0.2f * v);
            return Foot + Up * (top - 0.08f * Scale - h * v) + Side * ((u - 0.5f) * w + x) + Face * (0.07f * Scale + z);
        }
        float len = MathF.Max(1, w / (1.4f * Scale)), p2 = Wave * (1.9f + wind * 1.1f) - u * 4.2f * len;
        float lift = (MathF.Sin(p2) + 0.35f * MathF.Sin(p2 * 2.1f + 0.7f)) * (0.1f + 0.1f * wind) * u * Scale;
        float sag = Fallen ? 0 : -(0.06f + 0.16f * (1 - wind)) * u * u * w;
        if (c.Tube)
        {
            float a = v * MathF.PI, r = h / 2 * (1 - 0.45f * u) * (1 + 0.06f * MathF.Sin(p2 * 1.3f));
            normal = Vector3.Normalize(Up * MathF.Cos(a) + Face * MathF.Sin(a));
            return Foot + Up * (top - h / 2 + lift + sag) + Side * (0.04f * Scale + w * u) + normal * r;
        }
        normal = Vector3.Normalize(Face - Side * MathF.Cos(p2) * (0.18f + 0.22f * wind) * MathF.Min(1, u * 2));
        return Foot + Up * (top + lift + sag - h * v) + Side * (0.02f * Scale + w * u) + Face * (MathF.Cos(p2) * (0.1f + 0.09f * wind) * u * Scale);
    }
}

/// One flat piece of a standard's fittings: corners in order round it.
readonly record struct BannerBit(Vector3 A, Vector3 B, Vector3 C, Vector3 D, Vector3 N, Color Col);

static class BannerBits
{
    static readonly Color Gold = new(236, 190, 78);

    /// Every piece but the cloth and the finial.
    public static void Lay(in BannerPose p, BannerDesign d, Heraldry h, int streamers, bool fringe, List<BannerBit> o)
    {
        var P = p; float s = p.Scale;
        var cloth = BannerParts.Cloth(d.Cloth);
        Vector3 At(float x, float y, float z = 0) => P.Foot + P.Side * (x * s) + P.Up * (y * s) + P.Face * (z * s);
        void Bit(Vector3 a, Vector3 b, Vector3 c, Vector3 e, Color col) => o.Add(new BannerBit(a, b, c, e, P.Face, col));
        void Box(float x, float y0, float y1, float r, Color col)
        {
            Bit(At(x - r, y1, r), At(x + r, y1, r), At(x + r, y0, r), At(x - r, y0, r), col);
            o.Add(new BannerBit(At(x + r, y1, r), At(x + r, y1, -r), At(x + r, y0, -r), At(x + r, y0, r), P.Side, Dark(col, 0.82f)));
            o.Add(new BannerBit(At(x - r, y1, -r), At(x - r, y1, r), At(x - r, y0, r), At(x - r, y0, -r), -P.Side, Dark(col, 0.9f)));
            o.Add(new BannerBit(At(x + r, y1, -r), At(x - r, y1, -r), At(x - r, y0, -r), At(x + r, y0, -r), -P.Face, Dark(col, 0.8f)));
        }
        Color metal = BannerDesign.ColorOf(d.Metal, h), cord = BannerDesign.ColorOf(d.CordColor, h), tail = BannerDesign.ColorOf(d.TailColor, h);
        const float Top = 4.75f;

        // The pole.
        const float R = 0.047f;
        var wood = d.Pole switch
        {
            "dark" => new Color(44, 34, 30), "bound" => new Color(98, 66, 38), "bone" => new Color(214, 202, 170), "birch" => new Color(206, 200, 186), "painted" => cord,
            "gilt" => Gold, "black_iron" => new Color(34, 32, 38), "wyrm" => new Color(190, 180, 150), "chained" => new Color(84, 60, 40), _ => new Color(108, 74, 42),
        };
        if (d.Pole is "striped" or "painted")
            for (int i = 0; i < 12; i++) Box(0, i * Top / 12, (i + 1) * Top / 12, R, i % 2 == 0 ? cord : d.Pole == "striped" ? new Color(228, 220, 200) : Dark(cord, 0.62f));
        else Box(0, 0, Top, R, wood);
        switch (d.Pole)
        {
            case "bound": case "chained": case "gilt": case "black_iron":
                for (float y = 0.7f; y < 2.6f; y += 0.45f) Box(0, y, y + 0.08f, R * 1.5f, d.Pole == "gilt" ? new Color(150, 104, 36) : new Color(112, 116, 124));
                break;
            case "bone": for (float y = 0.5f; y < 4.6f; y += 0.8f) Box(0, y, y + 0.14f, R * 1.7f, new Color(196, 180, 144)); break;
            case "birch": for (int i = 0; i < 9; i++) Box(0.01f * (i % 3 - 1), 0.4f + i * 0.47f, 0.47f + i * 0.47f, R * 1.06f, new Color(70, 62, 56)); break;
            case "wyrm":
                for (float y = 0.4f; y < 4.6f; y += 0.36f)
                {
                    Box(0, y, y + 0.17f, R * 1.6f, new Color(206, 196, 164));
                    Bit(At(0.06f, y + 0.16f), At(0.2f, y + 0.3f), At(0.2f, y + 0.28f), At(0.06f, y + 0.02f), new Color(170, 158, 124));
                }
                break;
        }
        // The crossbar, its ends in the standard's metal.
        float half = cloth.Bar ? cloth.Wide / 2 + 0.12f : 0;
        if (cloth.Bar)
        {
            float y = Top - 0.14f;
            Bit(At(-half, y + 0.09f, 0.06f), At(half, y + 0.09f, 0.06f), At(half, y, 0.06f), At(-half, y, 0.06f), wood);
            o.Add(new BannerBit(At(-half, y + 0.09f, -0.05f), At(half, y + 0.09f, -0.05f), At(half, y + 0.09f, 0.06f), At(-half, y + 0.09f, 0.06f), p.Up, Dark(wood, 1.1f)));
            foreach (float x in new[] { -half, half }) Box(x, y - 0.03f, y + 0.12f, 0.06f, metal);
        }
        else if (cloth.Tube)
        {
            for (int i = 0; i < 8; i++)
            {
                float a = i * MathF.Tau / 8, b = (i + 1) * MathF.Tau / 8, r = cloth.High / 2;
                Vector3 c = At(0.04f, Top - 0.1f - r);
                Vector3 Ring(float t, float k) => c + (P.Up * MathF.Cos(t) + P.Face * MathF.Sin(t)) * (r * k * s);
                Bit(Ring(a, 1.04f), Ring(b, 1.04f), Ring(b, 0.9f), Ring(a, 0.9f), metal);
            }
        }
        // A strip of cloth or cord that hangs from `a` and blows a little: `n` links, its width narrowing from w0 to w1.
        void Strip(Vector3 a, float len, float w0, float w1, Color col, float seed, float blow = 1, int n = 4, Color? alt = null)
        {
            Vector3 Pt(int k)
            {
                float f = k / (float)n, ph = P.Wave * (1.5f + P.Stream) - f * 3.2f - seed;
                return a - P.Up * (len * s * f * (1 - 0.45f * P.Stream * blow)) + P.Side * ((0.06f * MathF.Sin(ph) + 0.42f * P.Stream * blow) * f * s) + P.Face * (0.05f * MathF.Cos(ph) * f * s);
            }
            var q = Pt(0);
            for (int k = 1; k <= n; k++)
            {
                var r = Pt(k);
                float wa = MathHelper.Lerp(w0, w1, (k - 1) / (float)n) * s / 2, wb = MathHelper.Lerp(w0, w1, k / (float)n) * s / 2;
                Bit(q - P.Side * wa, q + P.Side * wa, r + P.Side * wb, r - P.Side * wb, alt is Color ac && k % 2 == 0 ? ac : Dark(col, 1 - 0.05f * k));
                q = r;
            }
        }
        void Pair(Action<float, float> at) { if (cloth.Bar) { at(-half, Top - 0.12f); at(half, Top - 0.12f); } else { at(-0.07f, Top - 0.05f); at(-0.13f, Top - 0.12f); } }
        switch (d.Cords)
        {
            case "cord": case "tassels": case "gold_cords":
            {
                var c = d.Cords == "gold_cords" ? Gold : cord;
                Pair((x, y) =>
                {
                    Strip(At(x, y, 0.08f), 0.75f, 0.035f, 0.035f, c, x * 3, 0.6f);
                    if (d.Cords == "cord") return;
                    Strip(At(x, y - 0.72f, 0.08f), 0.28f, 0.1f, 0.2f, c, x * 3 + 1.4f, 0.4f, 2, Dark(c, 0.7f));
                });
                if (d.Cords == "gold_cords" && cloth.Bar) { Strip(At(-half / 2, Top - 0.1f, 0.12f), 0.5f, 0.04f, 0.04f, c, 2, 0.5f); Strip(At(half / 2, Top - 0.1f, 0.12f), 0.5f, 0.04f, 0.04f, c, 4, 0.5f); }
                break;
            }
            case "ribbons": Pair((x, y) => Strip(At(x, y, 0.08f), 1.05f, 0.11f, 0.07f, cord, x * 4)); break;
            case "long_ribbons": Pair((x, y) => { Strip(At(x, y, 0.08f), 2.1f, 0.12f, 0.04f, cord, x * 4, 1.2f, 7); Strip(At(x + 0.05f, y, 0.1f), 1.6f, 0.09f, 0.04f, Dark(cord, 0.66f), x * 4 + 1, 1.2f, 6); }); break;
            case "chains": Pair((x, y) => Strip(At(x, y, 0.08f), 1.3f, 0.07f, 0.07f, new Color(130, 134, 142), x * 2, 0.25f, 12, new Color(58, 60, 66))); break;
            case "beads": Pair((x, y) => Strip(At(x, y, 0.08f), 0.95f, 0.07f, 0.09f, cord, x * 2, 0.4f, 9, Gold)); break;
            case "verses": Pair((x, y) => Strip(At(x, y, 0.08f), 1.5f, 0.2f, 0.2f, new Color(232, 220, 184), x * 2, 0.7f, 10, new Color(170, 150, 112))); break;
        }
        float hang = cloth.Bar ? Top + 0.02f : Top - 0.02f;
        switch (d.Tails)
        {
            case "horse_tail": Strip(At(-0.05f, hang, 0.1f), 1.15f, 0.1f, 0.3f, tail, 1, 0.8f, 5); Strip(At(-0.05f, hang + 0.04f, 0.12f), 0.12f, 0.16f, 0.16f, metal, 0, 0, 1); break;
            case "two_tails": case "three_tails":
                for (int i = 0; i < (d.Tails == "two_tails" ? 2 : 3); i++)
                {
                    float x = -0.16f - i * 0.02f + (i == 1 ? 0.22f : 0), y = hang - i * 0.5f;
                    Strip(At(x, y, 0.1f), 1.0f, 0.1f, 0.28f, d.Tails == "three_tails" && i == 1 ? new Color(232, 226, 210) : tail, i * 2 + 1, 0.8f, 5);
                    Strip(At(x, y + 0.05f, 0.12f), 0.12f, 0.17f, 0.17f, metal, 0, 0, 1);
                }
                break;
            case "feathers":
                for (int i = 0; i < 5; i++) Strip(At(-0.2f + i * 0.09f, Top - 0.02f, 0.09f), 0.42f - 0.05f * Math.Abs(i - 2), 0.06f, 0.1f, i % 2 == 0 ? tail : Dark(tail, 0.7f), i, 0.5f, 3, i % 2 == 0 ? new Color(230, 222, 204) : null);
                break;
            case "foxes": for (int i = 0; i < 3; i++) Strip(At(-0.18f + i * 0.13f, Top - 0.04f, 0.1f), 0.7f, 0.08f, 0.16f, i == 1 ? Dark(tail, 0.8f) : tail, i * 1.7f, 0.7f, 4, null); break;
            case "leaves":
                for (int i = 0; i < 9; i++) Strip(At(-0.24f + i * 0.06f, Top + 0.02f - (i * 7 % 5) * 0.05f, 0.1f + i % 3 * 0.02f), 0.3f, 0.12f, 0.03f, i % 3 == 0 ? Dark(tail, 0.65f) : tail, i, 0.2f, 2);
                break;
            case "fur": for (int i = 0; i < 7; i++) Strip(At(-0.18f + i * 0.06f, Top - 0.02f, 0.11f), 0.24f + (i * 5 % 3) * 0.04f, 0.1f, 0.05f, i % 2 == 0 ? tail : Dark(tail, 0.72f), i, 0.15f, 2); break;
            case "wolf_pelt":
                Strip(At(-0.1f, Top - 0.02f, 0.12f), 1.2f, 0.34f, 0.24f, new Color(104, 100, 98), 1, 0.4f, 5); Strip(At(-0.1f, Top + 0.16f, 0.14f), 0.3f, 0.2f, 0.28f, new Color(126, 122, 118), 1, 0.1f, 2);
                Strip(At(-0.2f, Top - 0.2f, 0.13f), 0.6f, 0.08f, 0.06f, new Color(84, 80, 80), 3, 0.5f, 3); Strip(At(0.02f, Top - 0.2f, 0.13f), 0.6f, 0.08f, 0.06f, new Color(84, 80, 80), 4, 0.5f, 3);
                break;
            case "scalps": for (int i = 0; i < 4; i++) { Strip(At(-0.24f + i * 0.14f, Top - 0.1f, 0.1f), 0.2f, 0.12f, 0.15f, new Color(108, 124, 62), i, 0.2f, 1); Strip(At(-0.24f + i * 0.14f, Top - 0.28f, 0.1f), 0.4f, 0.08f, 0.03f, new Color(36, 30, 28), i, 0.5f, 3); } break;
        }
        if (d.Bells != "none")
            for (int i = 0; i < 4; i++)
            {
                float x = cloth.Bar ? -half * 0.75f + i * half * 0.5f : -0.06f, y = cloth.Bar ? Top - 0.14f : Top - 0.35f - i * 0.22f, z = cloth.Bar ? 0.16f : 0.1f;
                var (col, w, len) = d.Bells switch
                {
                    "coins" => (Gold, 0.09f, 0.09f), "rings" => (new Color(168, 174, 184), 0.1f, 0.1f), "bones" => (new Color(220, 208, 178), 0.05f, 0.26f),
                    "fangs" => (new Color(228, 218, 186), 0.1f, 0.24f), "keys" => (new Color(196, 168, 92), 0.06f, 0.24f), _ => (new Color(206, 160, 70), 0.12f, 0.13f),
                };
                Strip(At(x, y, z), 0.12f, 0.02f, 0.02f, new Color(60, 48, 40), i, 0.2f, 1);
                Strip(At(x, y - 0.1f, z), len, d.Bells == "bells" ? w * 0.5f : w, d.Bells == "fangs" ? 0.01f : w, col, i, 0.2f, 1);
            }
        for (int i = 0; i < d.Hung.Count; i++)
        {
            float x = cloth.Bar ? -half * 0.5f + i * half * 0.5f : -0.1f, y = cloth.Bar ? Top - 0.2f : Top - 0.5f - i * 0.55f, z = 0.18f;
            switch (d.Hung[i])
            {
                case "strip": Strip(At(x, y, z), 0.9f, 0.16f, 0.12f, new Color(168, 44, 40), i, 0.7f, 5, new Color(222, 178, 72)); break;
                case "scale": for (int k = 0; k < 3; k++) Strip(At(x + k * 0.07f - 0.07f, y - k % 2 * 0.08f, z), 0.2f, 0.12f, 0.02f, new Color(62, 130, 104), k, 0.1f, 1); break;
                case "hide": Strip(At(x, y, z), 0.65f, 0.3f, 0.2f, new Color(112, 122, 92), i, 0.4f, 4, new Color(92, 100, 76)); break;
                case "hand_bone": Strip(At(x, y, z), 0.26f, 0.05f, 0.1f, new Color(222, 212, 184), i, 0.2f, 2); for (int k = 0; k < 4; k++) Strip(At(x - 0.07f + k * 0.045f, y - 0.25f, z), 0.16f, 0.025f, 0.02f, new Color(222, 212, 184), i, 0.2f, 1); break;
                case "seal": Strip(At(x, y, z), 0.5f, 0.2f, 0.2f, new Color(230, 218, 184), i, 0.4f, 3); Strip(At(x, y - 0.46f, z + 0.02f), 0.14f, 0.14f, 0.14f, new Color(160, 30, 30), i, 0.3f, 1); break;
                case "star_order": Strip(At(x, y, z), 0.25f, 0.06f, 0.06f, new Color(160, 30, 30), i, 0.3f, 2); Strip(At(x, y - 0.2f, z), 0.14f, 0.02f, 0.2f, Gold, i, 0.2f, 1); Strip(At(x, y - 0.33f, z), 0.14f, 0.2f, 0.02f, Gold, i, 0.2f, 1); break;
                case "wreath": for (int k = 0; k < 10; k++) { float a = k * MathF.Tau / 10; Strip(At(x + MathF.Cos(a) * 0.2f, y - 0.18f + MathF.Sin(a) * 0.2f, z), 0.12f, 0.1f, 0.04f, k % 3 == 0 ? Gold : new Color(84, 120, 56), k, 0.05f, 1); } break;
                case "shackle": Strip(At(x, y, z), 0.4f, 0.05f, 0.05f, new Color(90, 94, 102), i, 0.2f, 6, new Color(44, 46, 52)); Strip(At(x, y - 0.38f, z), 0.12f, 0.16f, 0.16f, new Color(90, 94, 102), i, 0.2f, 1); break;
            }
        }
        // Battle honours: streamers from under the finial on the far side, each battle its own colour edged in gold (BN5).
        for (int j = 0; j < Math.Min(5, streamers); j++)
        {
            float len = 1.0f - j * 0.12f;
            Vector3 Pt(int k)
            {
                float f = k / 5f, ph = P.Wave * (1.6f + P.Stream) - f * 3.4f - j * 0.9f;
                return At(-(0.07f + j * 0.12f + (0.03f + 0.5f * P.Stream) * f), Top - 0.06f - len * f * (1 - 0.6f * P.Stream), MathF.Sin(ph) * 0.06f * f);
            }
            var q = Pt(0);
            for (int k = 1; k <= 5; k++)
            {
                var r = Pt(k);
                Bit(q, q - P.Side * (0.1f * s), r - P.Side * (0.1f * s), r, k == 4 ? Gold : HonourCloth[j % HonourCloth.Length]);
                Bit(q + P.Face * 0.006f, q - P.Side * (0.028f * s) + P.Face * 0.006f, r - P.Side * (0.028f * s) + P.Face * 0.006f, r + P.Face * 0.006f, Gold);
                q = r;
            }
        }
        if (fringe) // ten battles: a gold fringe along the free edge (docs/archive/COMPANY.md C6)
            for (int i = 0; i < 12; i++)
            {
                float u0 = (i + 0.1f) / 12, u1 = (i + 0.8f) / 12, len = i % 2 == 0 ? 0.13f : 0.09f;
                if (cloth.Tube || !cloth.In(cloth.Bar ? (u0 + u1) / 2 : u1, 0.985f)) continue;
                var a = P.Cloth(cloth, u0, 1, out _); var b = P.Cloth(cloth, u1, 1, out _);
                Bit(a, b, b - P.Up * (len * s), a - P.Up * (len * s), Gold);
            }
    }

    static readonly Color[] HonourCloth = { new(176, 44, 40), new(56, 96, 170), new(52, 116, 72), new(116, 62, 150), new(222, 214, 196) };
    static Color Dark(Color c, float k) => new((int)MathF.Min(255, c.R * k), (int)MathF.Min(255, c.G * k), (int)MathF.Min(255, c.B * k));

    /// How finely the cloth is laid: columns and rows of patches.
    public static (int X, int Y) Patches(BannerCloth c) => c.Tube ? (9, 8) : c.Bar ? (5, 8) : (c.Wide > 2 ? 10 : 7, 1);
}

sealed partial class Puppet3D
{
    readonly List<BannerBit> bits = new();

    /// A company's standard on the pixel grid. Main thread only (its picture may have to be painted first).
    public void Banner(Vector2 pos, float ground, Heraldry h, float wave, float stream = 0, float lean = 0, Vector2 fallDir = default, int streamers = 0, bool fringe = false, float scale = 1f, Vector2? fly = null)
    {
        if (BannerAtlas.Now?.Get(h) is not { } cell) return;
        var d = cell.Design;
        var p = BannerPose.At(pos, ground, BannerPose.FlySide(fly, camRight), wave, stream, lean, fallDir, scale * d.Size);
        bits.Clear();
        BannerBits.Lay(p, d, h, streamers, fringe, bits);
        var (nx, ny) = BannerBits.Patches(cell.Cloth);
        verts.Reserve(bits.Count * 6 + nx * ny * 12 + 12);
        var dst = verts.A;
        int n = verts.N;
        foreach (var b in bits)
        {
            VertexPNCT V(Vector3 at) => new(at, b.N, new Color(b.Col.R, b.Col.G, b.Col.B, (byte)0), Vector2.Zero);
            var a = V(b.A); var c = V(b.C);
            dst[n++] = a; dst[n++] = V(b.B); dst[n++] = c; dst[n++] = a; dst[n++] = c; dst[n++] = V(b.D);
        }
        var white = new Color(255, 255, 255, 0);
        verts.N = n;
        LayCloth(p, cell);
        verts.Reserve(6);
        dst = verts.A;
        n = verts.N;
        if (d.Finial != "none")
        {
            float r = 0.29f * p.Scale;
            Vector3 c = p.Foot + p.Up * (p.PoleTop + r * 0.86f) + p.Face * 0.05f;
            Vector3 tl = c - p.Side * r + p.Up * r, tr = c + p.Side * r + p.Up * r, bl = c - p.Side * r - p.Up * r, br = c + p.Side * r - p.Up * r;
            VertexPNCT F(Vector3 at, float u, float v) => new(at, p.Face, white, cell.FinialUV(u, v));
            dst[n++] = F(tl, 0, 0); dst[n++] = F(tr, 1, 0); dst[n++] = F(br, 1, 1); dst[n++] = F(tl, 0, 0); dst[n++] = F(br, 1, 1); dst[n++] = F(bl, 0, 1);
        }
        verts.N = n;
        palDirty = true;
    }

    /// A banner's cloth as the pose holds it, cut to its shape by its picture.
    void LayCloth(BannerPose p, BannerAtlas.Cell cell)
    {
        var (nx, ny) = BannerBits.Patches(cell.Cloth);
        verts.Reserve(nx * ny * 12);
        var dst = verts.A;
        int n = verts.N;
        var white = new Color(255, 255, 255, 0);
        for (int j = 0; j < ny; j++)
            for (int i = 0; i < nx; i++)
            {
                float u0 = i / (float)nx, u1 = (i + 1f) / nx, v0 = j / (float)ny, v1 = (j + 1f) / ny;
                Vector3 a = p.Cloth(cell.Cloth, u0, v0, out var na), b = p.Cloth(cell.Cloth, u1, v0, out var nb), c = p.Cloth(cell.Cloth, u1, v1, out var nc), e = p.Cloth(cell.Cloth, u0, v1, out var ne);
                var va = new VertexPNCT(a, na, white, cell.ClothUV(u0, v0)); var vb = new VertexPNCT(b, nb, white, cell.ClothUV(u1, v0));
                var vc = new VertexPNCT(c, nc, white, cell.ClothUV(u1, v1)); var ve = new VertexPNCT(e, ne, white, cell.ClothUV(u0, v1));
                dst[n++] = va; dst[n++] = vb; dst[n++] = vc; dst[n++] = va; dst[n++] = vc; dst[n++] = ve;
                if (!cell.Cloth.Tube) continue; // the tube's far half
                Vector3 Far(Vector3 x, Vector3 m) => x - p.Face * (2 * Vector3.Dot(m, p.Face) * cell.Cloth.High / 2 * p.Scale * 0.8f);
                var fa = new VertexPNCT(Far(a, na), -na, white, va.UV); var fb = new VertexPNCT(Far(b, nb), -nb, white, vb.UV); var fc = new VertexPNCT(Far(c, nc), -nc, white, vc.UV); var fe = new VertexPNCT(Far(e, ne), -ne, white, ve.UV);
                dst[n++] = fa; dst[n++] = fb; dst[n++] = fc; dst[n++] = fa; dst[n++] = fc; dst[n++] = fe;
            }
        verts.N = n;
    }

    /// The shield faces by kind: the outline in the emblem plane (x, y), so the design is cut to the shield by the geometry.
    static readonly Vector2[] HeaterFace = { new(-0.2f, 0.27f), new(0.2f, 0.27f), new(0.2f, 0.02f), new(0.12f, -0.17f), new(0, -0.29f), new(-0.12f, -0.17f), new(-0.2f, 0.02f) };
    static readonly Vector2[] KiteFace = { new(-0.1f, 0.33f), new(0.1f, 0.33f), new(0.19f, 0.2f), new(0.17f, -0.02f), new(0, -0.42f), new(-0.17f, -0.02f), new(-0.19f, 0.2f) };
    static readonly Vector2[] RoundFace = Enumerable.Range(0, 10).Select(i => new Vector2(MathF.Sin(i * MathF.Tau / 10), MathF.Cos(i * MathF.Tau / 10)) * 0.23f).ToArray();
    static readonly Vector2[] TowerFace = { new(-0.22f, 0.34f), new(0.22f, 0.34f), new(0.22f, -0.34f), new(-0.22f, -0.34f) };
    /// Where arms lie on a surcoat, in its mesh's own metres: half width, bottom, top.
    static readonly Vector3 SurcoatArms = new(0.15f, 0.92f, 1.30f);
    const int WornX = 6, WornY = 4;
    static readonly System.Collections.Concurrent.ConcurrentDictionary<MeshKit3D.Vert[], float[]> wornDepth = new(), wornBack = new();

    /// The arms a company's men bear on shield and tabard (set before its men are drawn; null: their side's mark in relief).
    public BannerAtlas.Cell? Arms;
    /// The banner his clothes are dyed from (set with `Arms`; null: his side's).
    public Heraldry? Colours;

    /// The front of a garment under a grid laid on it: the foremost cloth at each corner.
    static float[] Depths(MeshKit3D.Vert[] part, float face)
    {
        var spot = SurcoatArms;
        var z = new float[(WornX + 1) * (WornY + 1)];
        for (int j = 0; j <= WornY; j++)
            for (int i = 0; i <= WornX; i++)
            {
                var p = new Vector2(MathHelper.Lerp(-spot.X, spot.X, i / (float)WornX), MathHelper.Lerp(spot.Y, spot.Z, j / (float)WornY));
                float best = float.MinValue;
                for (int k = 0; k + 2 < part.Length; k += 3)
                {
                    Vector3 a = part[k].Pos, b = part[k + 1].Pos, c = part[k + 2].Pos;
                    float d = (b.Y - c.Y) * (a.X - c.X) + (c.X - b.X) * (a.Y - c.Y);
                    if (MathF.Abs(d) < 1e-9f) continue;
                    float u = ((b.Y - c.Y) * (p.X - c.X) + (c.X - b.X) * (p.Y - c.Y)) / d, v = ((c.Y - a.Y) * (p.X - c.X) + (a.X - c.X) * (p.Y - c.Y)) / d;
                    if (u >= -1e-4f && v >= -1e-4f && u + v <= 1.0001f) best = MathF.Max(best, face * (u * a.Z + v * b.Z + (1 - u - v) * c.Z));
                }
                z[j * (WornX + 1) + i] = best == float.MinValue ? 0 : best;
            }
        return z;
    }

    /// Arms worn on a garment: the design laid over its cloth, front and back, following its shape.
    void EmitWorn(BannerAtlas.Cell cell, MeshKit3D.Vert[] part, Vector3 at, Vector3 rx, Vector3 uy, Vector3 fz, float sx, float sy, float sz)
    {
        Tabard(cell, wornDepth.GetOrAdd(part, p => Depths(p, 1)), 1, at, rx, uy, fz, sx, sy, sz);
        Tabard(cell, wornBack.GetOrAdd(part, p => Depths(p, -1)), -1, at, rx, uy, fz, sx, sy, sz);
    }

    void Tabard(BannerAtlas.Cell cell, float[] z, float face, Vector3 at, Vector3 rx, Vector3 uy, Vector3 fz, float sx, float sy, float sz)
    {
        var spot = SurcoatArms;
        Vector3 o = W(at), x = WDir(rx) * (scale * sx), y = WDir(uy) * (scale * sy), f = WDir(fz) * (scale * sz);
        Vector3 right = WDir(rx) * face, front = WDir(fz) * face;
        var white = new Color(255, 255, 255, 0);
        verts.Reserve(WornX * WornY * 6);
        float Z(int i, int j) => z[j * (WornX + 1) + i];
        VertexPNCT V(int i, int j)
        {
            float u = i / (float)WornX, v = j / (float)WornY;
            float slope = (Z(Math.Min(i + 1, WornX), j) - Z(Math.Max(i - 1, 0), j)) / (2 * spot.X / WornX * (i > 0 && i < WornX ? 2 : 1));
            var p = o + x * MathHelper.Lerp(-spot.X, spot.X, u) + y * MathHelper.Lerp(spot.Y, spot.Z, v) + f * (face * (Z(i, j) + 0.008f));
            return new(p, Vector3.Normalize(front - right * (slope * face)), white, cell.FaceUV(face > 0 ? u : 1 - u, 1 - v));
        }
        for (int j = 0; j < WornY; j++)
            for (int i = 0; i < WornX; i++)
            {
                VertexPNCT a = V(i, j), b = V(i + 1, j), c = V(i, j + 1), d = V(i + 1, j + 1);
                if (face > 0) { verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(c); verts.Add(b); verts.Add(d); }
                else { verts.Add(a); verts.Add(c); verts.Add(b); verts.Add(c); verts.Add(d); verts.Add(b); }
            }
    }

    void EmitFace(BannerAtlas.Cell cell, Vector2[] face, Vector3 at, Vector3 rx, Vector3 uy, Vector3 fz, float sx = 1, float sy = 1)
    {
        Vector3 o = W(at), x = WDir(rx) * (scale * sx), y = WDir(uy) * (scale * sy), nrm = WDir(fz);
        float w = 0, hi = float.MinValue, lo = float.MaxValue;
        foreach (var f in face) { w = MathF.Max(w, MathF.Abs(f.X)); hi = MathF.Max(hi, f.Y); lo = MathF.Min(lo, f.Y); }
        verts.Reserve((face.Length - 2) * 3);
        var dst = verts.A;
        int n = verts.N;
        var white = new Color(255, 255, 255, 0);
        VertexPNCT V(Vector2 f) => new(o + x * f.X + y * f.Y, nrm, white, cell.FaceUV(f.X / (2 * w) + 0.5f, (hi - f.Y) / (hi - lo)));
        for (int i = 1; i + 1 < face.Length; i++) { dst[n++] = V(face[0]); dst[n++] = V(face[i]); dst[n++] = V(face[i + 1]); }
        verts.N = n;
    }
}

sealed partial class Puppet
{
    readonly List<BannerBit> bannerBits = new();

    /// A company's standard among the painted men: the design laid as small patches of plain colour.
    public void Banner(Vector2 pos, float ground, Heraldry h, float wave, float stream = 0, float lean = 0, Vector2 fallDir = default, int streamers = 0, bool fringe = false, float scale = 1, Vector2? fly = null)
    {
        var d = BannerDesign.From(h);
        var cloth = BannerParts.Cloth(d.Cloth);
        var p = BannerPose.At(pos, ground, BannerPose.FlySide(fly, Vector3.Normalize(new Vector3(camRight.X, 0, camRight.Z))), wave, stream, lean, fallDir, scale * d.Size * 0.72f);
        bannerBits.Clear();
        BannerBits.Lay(p, d, h, streamers, fringe, bannerBits);
        var keep = tint;
        var white = (palCache.TryGetValue("/0", out var ps) ? ps : (palCache["/0"] = new PalSprites(art, "/0"))).White;
        foreach (var b in bannerBits) { tint = b.Col; Quad(b.D, b.C, b.A, b.B, white, false); }
        var px = Swatch(h, out int nx, out int ny);
        for (int j = 0; j < ny; j++)
            for (int i = 0; i < nx; i++)
            {
                if (px[j * nx + i].A == 0) continue;
                tint = px[j * nx + i];
                float u0 = i / (float)nx, u1 = (i + 1f) / nx, v0 = j / (float)ny, v1 = (j + 1f) / ny;
                Quad(p.Cloth(cloth, u0, v1, out _), p.Cloth(cloth, u1, v1, out _), p.Cloth(cloth, u0, v0, out _), p.Cloth(cloth, u1, v0, out _), white, false);
            }
        tint = keep;
    }

    static readonly Dictionary<(int, Color, Color, Color), (Color[] Px, int W, int H)> swatches = new();
    /// The cloth's picture at an eighth of its size or so (the low-detail flag, the map's flags).
    public static Color[] Swatch(Heraldry h, out int w, out int hh)
    {
        var k = (BannerDesign.From(h).Number, h.Cloth, h.ClothDark, h.Trim);
        lock (swatches)
        {
            if (!swatches.TryGetValue(k, out var s))
            {
                var full = BannerPainter.Flag(h, out int fw, out int fh, plain: true);
                int sw = Math.Max(6, fw / 4), sh = Math.Max(6, fh / 4);
                var o = new Color[sw * sh];
                for (int y = 0; y < sh; y++) for (int x = 0; x < sw; x++) o[y * sw + x] = full[(int)((y + 0.5f) * fh / sh) * fw + (int)((x + 0.5f) * fw / sw)];
                swatches[k] = s = (o, sw, sh);
            }
            (w, hh) = (s.W, s.H);
            return s.Px;
        }
    }
}
