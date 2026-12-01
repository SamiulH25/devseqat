using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ironfield;

/// The pictures of the banners in use, in one texture for the field (docs/pre-demo/BANNERS.md BN1): a 128 x 128 cell a banner with its cloth,
/// its shield's face and its finial. `unit3d.glsl` reads it where a vertex's UV x is below -50. Main thread only, but a
/// `Cell` once got may be read by the workers that draw men.
public sealed class BannerAtlas
{
    public const int CellSize = 128, Across = 16, Down = 8;
    /// The shield's face and the finial, in art pixels.
    public const int FaceW = 40, FaceH = 48, FinW = 32, FinH = 32;

    public sealed class Cell
    {
        public int Index, W, H, FaceX, FaceY, FinX, FinY;
        public BannerDesign Design = null!;
        public BannerCloth Cloth = null!;
        internal long Used;
        public Vector2 ClothUV(float u, float v) => UV(u * W, v * H);
        public Vector2 FaceUV(float u, float v) => UV(FaceX + u * FaceW, FaceY + v * FaceH);
        public Vector2 FinialUV(float u, float v) => UV(FinX + u * FinW, FinY + v * FinH);
        Vector2 UV(float x, float y) => new(-(100 * (Index + 1) + Math.Clamp(x / CellSize, 0.0005f, 0.9995f)), Math.Clamp(y / CellSize, 0.0005f, 0.9995f));
    }

    /// The one the field draws with (null: no 3D).
    public static BannerAtlas? Now;

    public readonly Texture2D Tex;
    readonly Dictionary<(int, Color, Color, Color), Cell> cells = new();
    long clock;

    public BannerAtlas(GraphicsDevice gd)
    {
        Tex = new Texture2D(gd, CellSize * Across, CellSize * Down);
        Tex.SetData(new Color[Tex.Width * Tex.Height]);
        Now = this;
    }

    public Cell Get(Heraldry h)
    {
        var d = BannerDesign.From(h);
        var k = (d.Number, h.Cloth, h.ClothDark, h.Trim);
        if (cells.TryGetValue(k, out var c)) { c.Used = ++clock; return c; }
        int index = cells.Count;
        if (index >= Across * Down) // full: the one unseen the longest goes
        {
            var oldest = cells.MinBy(p => p.Value.Used);
            cells.Remove(oldest.Key);
            index = oldest.Value.Index;
        }
        c = new Cell { Index = index, Design = d, Cloth = BannerParts.Cloth(d.Cloth), Used = ++clock };
        var buf = new Color[CellSize * CellSize];
        void Put(Color[] src, int w, int hh, int x0, int y0)
        {
            for (int y = 0; y < hh; y++) Array.Copy(src, y * w, buf, (y0 + y) * CellSize + x0, w);
        }
        var flag = BannerPainter.Flag(h, out c.W, out c.H);
        Put(flag, c.W, c.H, 0, 0);
        if (c.W <= 80) { c.FaceX = c.W + 2; c.FaceY = 0; c.FinX = c.W + 2; c.FinY = FaceH + 2; }
        else { c.FaceX = 0; c.FaceY = c.H + 2; c.FinX = FaceW + 2; c.FinY = c.H + 2; }
        Put(BannerPainter.Field(d, h, FaceW, FaceH), FaceW, FaceH, c.FaceX, c.FaceY);
        if (d.Finial != "none")
        {
            var metal = BannerDesign.ColorOf(d.Metal, h);
            Put(BannerPainter.Cutout(d.Finial, FinW, FinH, metal, Color.Lerp(metal, new Color(40, 24, 16), 0.45f), edge: true), FinW, FinH, c.FinX, c.FinY);
        }
        Tex.SetData(0, new Rectangle(index % Across * CellSize, index / Across * CellSize, CellSize, CellSize), buf, 0, buf.Length);
        return cells[k] = c;
    }
}

/// Banner pictures for the screens: each painted once at the size it is shown and kept.
static class BannerPix
{
    static readonly Dictionary<(int, Color, Color, Color, int, int, int), Texture2D> all = new();

    static Texture2D Keep((int, Color, Color, Color, int, int, int) k, GraphicsDevice gd, Func<Color[]> paint)
    {
        if (all.TryGetValue(k, out var t) && !t.IsDisposed) return t;
        if (all.Count > 900) { all.Clear(); } // a long session in the workshop; the collector takes the old ones
        t = new Texture2D(gd, k.Item6, k.Item7);
        t.SetData(paint());
        return all[k] = t;
    }

    public static Texture2D Hung(Ui ui, Heraldry h, int w, int hh) =>
        Keep((BannerDesign.From(h).Number, h.Cloth, h.ClothDark, h.Trim, 0, w, hh), ui.Sb.GraphicsDevice, () => BannerPainter.Hung(h, w, hh));
    public static Texture2D Flag(Ui ui, Heraldry h)
    {
        var c = BannerParts.Cloth(BannerDesign.From(h).Cloth);
        return Keep((BannerDesign.From(h).Number, h.Cloth, h.ClothDark, h.Trim, 1, c.W, c.H), ui.Sb.GraphicsDevice, () => BannerPainter.Flag(h, out _, out _));
    }
    public static Texture2D Shape(Ui ui, string shape, int w, int hh, Color c1, Color c2, bool edge = false) =>
        Keep((Rng.Of(shape), c1, c2, Color.Black, edge ? 3 : 2, w, hh), ui.Sb.GraphicsDevice, () => BannerPainter.Cutout(shape, w, hh, c1, c2, edge));

    /// The design on a heater shield: its rim dark, lit from the upper left.
    public static Texture2D Shield(Ui ui, Heraldry h, int w, int hh) =>
        Keep((BannerDesign.From(h).Number, h.Cloth, h.ClothDark, h.Trim, 4, w, hh), ui.Sb.GraphicsDevice, () =>
        {
            var px = BannerPainter.Field(BannerDesign.From(h), h, w, hh);
            bool In(int i, int j)
            {
                if (i < 0 || i >= w || j < 0 || j >= hh) return false;
                float v = (j + 0.5f) / hh, hw = v < 0.47f ? 0.5f : 0.5f * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow((v - 0.45f) / 0.55f, 2)));
                return MathF.Abs((i + 0.5f) / w - 0.5f) < hw;
            }
            var o = new Color[px.Length];
            for (int j = 0; j < hh; j++)
                for (int i = 0; i < w; i++)
                {
                    if (!In(i, j)) continue;
                    bool rim = !In(i - 1, j) || !In(i + 1, j) || !In(i, j - 1) || !In(i, j + 1);
                    var c = px[j * w + i];
                    float u = (i + 0.5f) / w, v = (j + 0.5f) / hh;
                    if (rim) c = Kit.Mul(h.ClothDark, 0.55f);
                    else
                    {
                        c = Color.Lerp(c, Color.White, MathF.Max(0, 0.2f - (u + v) * 0.2f));
                        if (u + v > 1.36f) c = Kit.Mul(c, 0.82f);
                    }
                    c.A = 255;
                    o[j * w + i] = c;
                }
            return o;
        });
}
