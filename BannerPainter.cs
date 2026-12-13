using Microsoft.Xna.Framework;

namespace Ironfield;

/// Paints a design into pixels (docs/pre-demo/BANNERS.md): no antialiasing, the same pixels every time. Headless.
public static partial class BannerPainter
{
    /// The whole cloth as it flies in the field, in its own size; see-through where there is no cloth.
    /// `plain`: the flat colours alone, for reading a banner's colours.
    public static Color[] Flag(Heraldry h, out int w, out int hh, bool plain = false)
    {
        var d = BannerDesign.From(h);
        var c = BannerParts.Cloth(d.Cloth);
        w = c.W; hh = c.H;
        var px = Field(d, h, w, hh, plain);
        Cut(d, h, px, w, hh, c, false);
        if (!plain) Drape(px, w, hh, c.Bar);
        return px;
    }

    /// The same design hung straight down in a `w` x `hh` box, for screens: a cloth that flies from a pole hangs by its hoist.
    public static Color[] Hung(Heraldry h, int w, int hh)
    {
        var d = BannerDesign.From(h);
        var c = BannerParts.Cloth(d.Cloth);
        var px = Field(c.Bar ? d : Upright(d), h, w, hh);
        Cut(d, h, px, w, hh, c, !c.Bar);
        Drape(px, w, hh, true);
        return px;
    }

    /// A flown design's charges sit toward the pole; hung by its hoist they are moved to the middle together, and up, clear of
    /// the tails.
    static BannerDesign Upright(BannerDesign d)
    {
        bool Charge(BannerLayer l) => !l.Hidden && BannerShapes.Get(l.Shape) is { Field: false };
        var charges = d.Layers.Where(Charge).ToList();
        if (charges.Count == 0) return d;
        float shift = Math.Max(0, 0.5f - (charges.Min(l => l.X) + charges.Max(l => l.X)) / 2);
        if (shift == 0) return d;
        var o = d.Copy();
        foreach (var l in o.Layers.Where(Charge)) { l.X += shift; l.Y -= 0.06f; }
        return o;
    }

    /// The design's picture alone, filling `w` x `hh` (a shield's face, a tabard).
    public static Color[] Field(BannerDesign d, Heraldry h, int w, int hh, bool plain = false)
    {
        var px = new Color[w * hh];
        var ground = BannerDesign.ColorOf(d.Base, h);
        Array.Fill(px, ground);
        var below = new bool[w * hh];
        Array.Fill(below, true);
        var now = new bool[w * hh];
        foreach (var l in d.Layers)
        {
            if (l.Hidden || BannerShapes.Get(l.Shape) is not { } s) continue;
            Array.Clear(now);
            Layer(px, below, now, w, hh, l, s, BannerDesign.ColorOf(l.C1, h), BannerDesign.ColorOf(l.C2, h));
            if (!plain && !s.Field && !l.Clip && l.Solid == 4)
            {
                var (fw, fh) = Extent(l, false, w, hh);
                Relief(px, now, w, hh, MathF.Min(fw * w, fh * hh));
            }
            if (!l.Clip) (below, now) = (now, below);
        }
        if (d.Pixels() is { } paint)
            for (int y = 0; y < hh; y++)
                for (int x = 0; x < w; x++)
                    if (paint[y * BannerDesign.PaintH / hh * BannerDesign.PaintW + x * BannerDesign.PaintW / w] is var p and > 0)
                        px[y * w + x] = BannerDesign.Tinctures[p - 1].C;
        return px;
    }

    /// Where each copy of a layer lies (fractions of the cloth) and how it is turned.
    public static IEnumerable<(float X, float Y, float Turn)> Places(BannerLayer l, float fw, float fh)
    {
        int n = l.Count;
        switch (l.Repeat)
        {
            case BannerRepeat.Row: for (int i = 0; i < n; i++) yield return (l.X + (i - (n - 1) / 2f) * fw * 1.08f, l.Y, l.Turn); break;
            case BannerRepeat.Column: for (int i = 0; i < n; i++) yield return (l.X, l.Y + (i - (n - 1) / 2f) * fh * 1.08f, l.Turn); break;
            case BannerRepeat.Grid:
            case BannerRepeat.Scatter:
                for (int j = 0; j < n; j++)
                    for (int i = 0; i < n; i++)
                    {
                        if (l.Repeat == BannerRepeat.Scatter && (i + j) % 2 != 0) continue;
                        yield return (l.X + (i - (n - 1) / 2f) / n, l.Y + (j - (n - 1) / 2f) / n, l.Turn);
                    }
                break;
            case BannerRepeat.Ring:
                for (int i = 0; i < n; i++)
                {
                    float a = i * MathF.Tau / n;
                    yield return (l.X + MathF.Sin(a) * fw * 1.5f, l.Y - MathF.Cos(a) * fh * 1.5f, l.Turn + i * 360f / n);
                }
                break;
            default: yield return (l.X, l.Y, l.Turn); break;
        }
    }

    /// A layer's size as fractions of a cloth `w` x `hh`.
    public static (float W, float H) Extent(BannerLayer l, bool field, int w, int hh)
    {
        if (field) return (l.W, l.H);
        float m = Math.Min(w, hh);
        return (l.W * m / w, l.H * m / hh);
    }

    static void Layer(Color[] px, bool[] below, bool[] now, int w, int hh, BannerLayer l, BannerShapes.Shape s, Color c1, Color c2)
    {
        var (fw, fh) = Extent(l, s.Field, w, hh);
        float pw = fw * w, ph = fh * hh;
        if (pw < 1 || ph < 1) return;
        foreach (var (fx, fy, turn) in Places(l, fw, fh))
        {
            float cx = fx * w, cy = fy * hh, a = MathHelper.ToRadians(turn), co = MathF.Cos(a), si = MathF.Sin(a);
            float rx = MathF.Abs(co) * pw / 2 + MathF.Abs(si) * ph / 2, ry = MathF.Abs(si) * pw / 2 + MathF.Abs(co) * ph / 2;
            int x0 = Math.Max(0, (int)(cx - rx)), x1 = Math.Min(w - 1, (int)(cx + rx) + 1), y0 = Math.Max(0, (int)(cy - ry)), y1 = Math.Min(hh - 1, (int)(cy + ry) + 1);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    float u = (dx * co + dy * si) / pw + 0.5f, v = (-dx * si + dy * co) / ph + 0.5f;
                    if (l.FlipX) u = 0.99999f - u;
                    if (l.FlipY) v = 0.99999f - v;
                    int k = s.Sample(u, v);
                    if (k == 0) continue;
                    now[y * w + x] = true;
                    if (l.Clip && !below[y * w + x]) continue;
                    if (l.Solid < 4 && BannerShapes.Bayer(x, y) > l.Solid / 4f) continue;
                    px[y * w + x] = k == 2 ? c2 : c1;
                }
        }
    }

    /// Take away what is not cloth, hem the edge and wear it. `down`: a flown cloth drawn hanging by its hoist.
    static void Cut(BannerDesign d, Heraldry h, Color[] px, int w, int hh, BannerCloth c, bool down)
    {
        var hem = BannerDesign.ColorOf(d.HemColor, h);
        var dark = Color.Lerp(hem, Color.Black, 0.55f); dark.A = 255;
        bool In(int x, int y)
        {
            if (x < 0 || y < 0 || x >= w || y >= hh) return false;
            float u = (x + 0.5f) / w, v = (y + 0.5f) / hh;
            if (down) (u, v) = (v, 1 - u);
            return c.In(u, v) && !Worn(d.Wear, u, v, c.Bar);
        }
        var cloth = new bool[w * hh];
        for (int y = 0; y < hh; y++) for (int x = 0; x < w; x++) cloth[y * w + x] = In(x, y);
        bool At(int x, int y) => x >= 0 && y >= 0 && x < w && y < hh && cloth[y * w + x];
        var depth = new byte[w * hh];
        for (int i = 0; i < depth.Length; i++) depth[i] = cloth[i] ? (byte)9 : (byte)0;
        for (int k = 1; k <= 5; k++)
            for (int y = 0; y < hh; y++)
                for (int x = 0; x < w; x++)
                {
                    if (depth[y * w + x] != 9) continue;
                    bool edge = k == 1
                        ? !At(x - 1, y) || !At(x + 1, y) || !At(x, y - 1) || !At(x, y + 1)
                        : depth[y * w + x - 1] == k - 1 || depth[y * w + x + 1] == k - 1 || depth[(y - 1) * w + x] == k - 1 || depth[(y + 1) * w + x] == k - 1;
                    if (edge) depth[y * w + x] = (byte)k;
                }
        bool big = Math.Min(w, hh) >= 24; // small pictures keep only the thin hems
        for (int y = 0; y < hh; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x, k = depth[i], s = x + y;
                if (k == 0) { px[i] = Color.Transparent; continue; }
                if (k == 9) continue;
                Color? col = d.Hem switch
                {
                    "plain" => k <= 2 ? hem : null,
                    "wide" => k <= (big ? 4 : 2) ? hem : null,
                    "double" => k is 1 or 4 ? hem : null,
                    "checked" => k <= 4 ? ((x / 3 + y / 3) % 2 == 0 ? hem : dark) : null,
                    "barred" => k <= 3 ? (s / 4 % 2 == 0 ? hem : dark) : null,
                    "stitched" => k == 2 && s % 4 < 2 ? hem : null,
                    "beaded" => k <= 4 ? (k is 2 or 3 && x % 5 is 1 or 2 && y % 5 is 1 or 2 ? hem : dark) : null,
                    "toothed" => k <= 1 + (s % 6 < 3 ? s % 6 : 5 - s % 6) ? hem : null,
                    "shadow" => k <= 3 && BannerShapes.Bayer(x, y) < (4 - k) / 4f ? dark : null,
                    "gilt" => k is 1 or 4 ? dark : k <= 3 ? hem : null,
                    "honour" => k <= 4 ? (k is 1 or 4 ? new Color(120, 84, 24) : s % 5 == 0 ? new Color(255, 240, 180) : new Color(226, 178, 60)) : null,
                    "flame_hem" => k <= 1 + (s * 7 / 3 % 5) ? (k <= 1 ? new Color(240, 200, 90) : new Color(206, 70, 40)) : null,
                    "black_hem" => k <= 1 + (s * 5 / 2 % 5) ? (k == 5 ? new Color(120, 40, 110) : new Color(20, 16, 24)) : null,
                    _ => null,
                };
                if (col is Color q) px[i] = q;
            }
        if (d.Wear > 0) // dulled and stained toward the free edge
            for (int y = 0; y < hh; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    if (px[i].A == 0) continue;
                    float n = Noise(x / 7f, y / 7f);
                    if (n > 1 - d.Wear * 0.14f) { px[i] = Color.Lerp(px[i], new Color(74, 58, 44), 0.35f); px[i].A = 255; }
                }
    }

    static bool Worn(int wear, float u, float v, bool bar)
    {
        if (wear == 0) return false;
        float fly = bar ? v : u, across = bar ? u : v;
        float edge = Noise(across * 11, 3.7f) * (wear == 1 ? 0.05f : wear == 2 ? 0.16f : 0.3f);
        if (fly > 1 - edge) return true;
        if (wear < 2) return false;
        float hole = Noise(u * 6 + 17, v * 6 + 5);
        return hole > (wear == 2 ? 0.93f : 0.86f) && fly > 0.2f;
    }

    static float Hash(int x, int y) => (uint)Rng.Mix(x, y, 91) / (float)uint.MaxValue;
    static float Noise(float x, float y)
    {
        int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y);
        float fx = x - xi, fy = y - yi;
        return MathHelper.Lerp(MathHelper.Lerp(Hash(xi, yi), Hash(xi + 1, yi), fx), MathHelper.Lerp(Hash(xi, yi + 1), Hash(xi + 1, yi + 1), fx), fy);
    }

    /// A shape alone in two colours (a drawer's picture, a finial cut in metal): see-through round it.
    public static Color[] Cutout(string shape, int w, int hh, Color c1, Color c2, bool edge = false)
    {
        var px = new Color[w * hh];
        if (BannerShapes.Get(shape) is not { } s) return px;
        int m = edge ? 1 : 0;
        for (int y = m; y < hh - m; y++)
            for (int x = m; x < w - m; x++)
                px[y * w + x] = s.Sample((x - m + 0.5f) / (w - 2 * m), (y - m + 0.5f) / (hh - 2 * m)) switch { 1 => c1, 2 => c2, _ => Color.Transparent };
        if (!edge) return px;
        var o = (Color[])px.Clone();
        var ink = Color.Lerp(c1, Color.Black, 0.72f); ink.A = 255;
        for (int y = 0; y < hh; y++)
            for (int x = 0; x < w; x++)
            {
                if (px[y * w + x].A != 0)
                {
                    if (y > 0 && px[(y - 1) * w + x].A == 0) { o[y * w + x] = Color.Lerp(px[y * w + x], Color.White, 0.35f); o[y * w + x].A = 255; }
                    continue;
                }
                bool by = x > 0 && px[y * w + x - 1].A > 0 || x < w - 1 && px[y * w + x + 1].A > 0 || y > 0 && px[(y - 1) * w + x].A > 0 || y < hh - 1 && px[(y + 1) * w + x].A > 0;
                if (by) o[y * w + x] = ink;
            }
        return o;
    }
}
