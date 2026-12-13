using Microsoft.Xna.Framework;

namespace Ironfield;

/// What makes a painted design read as a made thing (docs/pre-demo/BANNERS.md): charges sewn on in relief (an ink line,
/// their shadow, a lit and a shaded edge), and the cloth itself draped in folds, woven and turned at its edges. The same
/// pixels every time; headless.
public static partial class BannerPainter
{
    static readonly Color Ink = new(22, 12, 24), Sun = new(255, 244, 208);

    /// Toward warm light (k > 0) or cool dark (k < 0), solid.
    static Color Lit(Color c, float k)
    {
        var o = Color.Lerp(c, k > 0 ? Sun : Ink, MathF.Min(1, MathF.Abs(k)));
        o.A = 255;
        return o;
    }

    /// One charge (`on`: its pixels) raised from the cloth, `size` pixels across.
    static void Relief(Color[] px, bool[] on, int w, int hh, float size)
    {
        if (size < 12) return;
        int bevel = Math.Max(1, (int)(size / 34)), drop = Math.Max(1, (int)(size / 22));
        bool At(int x, int y) => x >= 0 && y >= 0 && x < w && y < hh && on[y * w + x];
        int top = hh, bottom = 0;
        for (int i = 0; i < on.Length; i++)
            if (on[i]) { top = Math.Min(top, i / w); bottom = Math.Max(bottom, i / w); }
        float tall = Math.Max(1, bottom - top);
        for (int y = 0; y < hh; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                if (!on[i])
                {
                    if (At(x - 1, y) || At(x + 1, y) || At(x, y - 1) || At(x, y + 1)) px[i] = Lit(px[i], -0.72f);
                    else if (At(x - drop, y - drop) || At(x - drop, y - drop - 1)) px[i] = Lit(px[i], -0.34f);
                    continue;
                }
                // Lighter at the head, darker at the foot, in two dithered steps.
                float t = (y - top) / tall, d = BannerShapes.Bayer(x, y) - 0.5f;
                float k = t + d * 0.22f < 0.34f ? 0.14f : t + d * 0.22f > 0.7f ? -0.14f : 0;
                if (!At(x - bevel, y - bevel)) k = 0.46f;
                else if (!At(x + bevel, y + bevel)) k = -0.32f;
                px[i] = Lit(px[i], k);
            }
    }

    /// The cloth's own light: folds, weave, the sleeve a hung cloth takes its pole through, and a turned edge all round.
    static void Drape(Color[] px, int w, int hh, bool hung)
    {
        var src = (Color[])px.Clone();
        bool At(int x, int y) => x >= 0 && y >= 0 && x < w && y < hh && src[y * w + x].A > 0;
        int sleeve = Math.Max(2, hh / 16);
        for (int y = 0; y < hh; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                if (src[i].A == 0) continue;
                float u = (x + 0.5f) / w, v = (y + 0.5f) / hh;
                // Folds run down a hung cloth and across a flown one, deeper the further from what holds it.
                float a = hung ? u : u + 0.16f * v, loose = hung ? 0.35f + 0.65f * v : 0.25f + 0.75f * u;
                float fold = MathF.Sin(a * MathF.Tau * (hung ? 2.25f : 1.7f) + (hung ? v * 1.6f : 0.6f)) * loose;
                float step = MathF.Round((fold + (BannerShapes.Bayer(x, y) - 0.5f) * 0.34f) * 3) / 3;
                float k = step * 0.2f + ((x + y) % 2 == 0 ? 0.025f : -0.025f) + (Noise(x / 3f, y / 9f) - 0.5f) * 0.09f;
                k -= MathF.Max(0, v - 0.55f) * (hung ? 0.3f : 0.12f); // the foot hangs in shadow
                if (hung && y < sleeve) k += y < sleeve / 2 ? 0.16f : -0.06f;
                else if (hung && y < sleeve + 2) k -= 0.35f;
                var c = Lit(src[i], k);
                if (hung && y == sleeve - 1 && x % 4 < 2) c = Lit(c, 0.4f);
                if (!At(x - 1, y) || !At(x + 1, y) || !At(x, y - 1) || !At(x, y + 1)) c = Lit(src[i], -0.68f);
                else if (!At(x - 2, y) || !At(x, y - 2)) c = Lit(c, 0.22f);
                else if (!At(x + 2, y) || !At(x, y + 2)) c = Lit(c, -0.2f);
                px[i] = c;
            }
    }
}
