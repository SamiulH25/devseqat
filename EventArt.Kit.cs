using Microsoft.Xna.Framework;

namespace Ironfield;

/// The things event pictures are made of: little people and beasts drawn by hand as pixel maps, trees, tents, houses,
/// towers, water, roads and banners.
public sealed partial class EventArt
{
    // '#' cloth, 'k' skin, 's' steel, 'd' dark (boots, wood), 't' team colour. Each faces right.
    static readonly Dictionary<string, string[]> Figures = new()
    {
        ["stand"] = new[] { "..kk...", "..kk...", ".####..", "######.", "#.##.#.", "k.tt.k.", "..##...", "..##...", "..#.#..", "..#.#..", "..d.d..", ".dd.dd." },
        ["spear"] = new[] { "......s", "..ss..s", ".sss..d", "..kk..d", ".####.d", "######d", "#.##.kd", "k.tt..d", "..##..d", "..##..d", "..#.#.d", "..#.#.d", "..d.d.d", ".dd.ddd" },
        ["walk"] = new[] { "...kk...", "...kk...", "dd###...", "dd####..", "dd##.#k.", ".k.tt...", "...##...", "..####..", "..#..#..", ".#....#.", ".d....d.", "dd....dd" },
        ["sit"] = new[] { "..kk....", "..kk....", ".####...", "#####...", "####kk..", ".##.....", ".#####..", "...###..", ".dddddd.", ".d....d." },
        ["kneel"] = new[] { "...kk...", "...kk...", "..####..", ".#####..", ".###kk..", "..tt....", "..####..", "..##.#..", "dd##.dd." },
        ["bow"] = new[] { "......", "...kk.", "..#kk.", ".####.", "#####.", "#.##k.", "..tt..", "..##..", "..#.#.", "..#.#.", ".dd.dd" },
        ["cheer"] = new[] { "k.....k", "#.kk..#", "#.kk..#", "######.", ".####..", "..##...", "..tt...", "..##...", "..#.#..", ".#...#.", ".d...d.", "dd...dd" },
        ["lie"] = new[] { ".............", "kk...........", "kk####tt##...", "..########ddd", ".k.##########" },
        ["lute"] = new[] { "..kk....", "..kk....", ".####...", "#####.dd", "###kkdd.", ".#ddd...", ".#ddd#..", "...###..", ".dddddd.", ".d....d." },
        ["old"] = new[] { "..ss...", "..kk...", ".#kk...", "####...", "#.##kd.", "..###d.", "..###d.", ".####d.", ".####d.", ".####d.", "..d.dd.", ".dd.dd." },
        ["woman"] = new[] { "..dd..", ".dkk..", ".dkk..", "..##..", ".####.", "k.##.k", "..tt..", ".####.", ".####.", "######", "######", ".d..d." },
        ["horse"] = new[] { "..................dd....", ".................d####..", "................d###d###", "..dd..........dd###..###", ".d.############d##......", "d..##############.......", "d..##############.......", "...#############........", "...##.##....##.#........", "...#..#.....#..#........", "...#...#...#...#........", "...d...d...d...d........" },
        ["rider"] = new[] { ".........ss.............", ".........kk.............", "........####..d...dd....", "........####kkd..d####..", ".........tt###dd###d###.", "..dd.....ttdd.dd###..###", ".d.######tt####d##......", "d..######d#######.......", "d..##############.......", "...#############........", "...##.##....##.#........", "...#..#.....#..#........", "...#...#...#...#........", "...d...d...d...d........" },
        ["sheep"] = new[] { "..###.dd.", ".#####ddd", "######dd.", "######...", ".####....", ".d..d....", ".d..d...." },
        ["wolf"] = new[] { "............d.d.", "...........####.", "..........##s###", "d.....#########.", "dd..##########..", ".d###########...", "...##....##.....", "...#.#...#.#....", "...d.d...d.d...." },
        ["crow"] = new[] { "..##.", ".###d", "####.", "##...", ".d.d." },
        ["dog"] = new[] { "......##.", "d....###d", ".#######.", ".######..", ".#.#.#.#." },
        ["mule"] = new[] { "..........d.d..", "..ttttt...####.", ".ttttttt..###d#", "d##ttt######...", "d###########...", "..##########...", "..#.#....#.#...", "..#.#....#.#...", "..d.d....d.d..." },
    };

    /// A figure with its feet at (x, y): shaded from its cloth colour, with a rim of light on the side the light is.
    void Man(string kind, float x, float y, Color cloth, bool left = false, int scale = 1, Color? team = null, float lightX = float.NaN)
    {
        var map = Figures[kind];
        int w = map.Max(s => s.Length), h = map.Length;
        int x0 = (int)x - w * scale / 2, y0 = (int)y - h * scale + 1;
        float lx = float.IsNaN(lightX) ? (lights.Count > 0 ? lights.MinBy(l => Math.Abs(l.X - x)).X : sun.X) : lightX;
        int side = lx >= x ? 1 : -1;
        char At(int i, int j) { int s = left ? w - 1 - i : i; return j >= 0 && j < h && s >= 0 && s < map[j].Length ? map[j][s] : '.'; }
        // Drawn half as big again, the corners rounded the Scale3x way, so a small map keeps a clean outline.
        char Three(int i, int j)
        {
            int ci = i / 3, cj = j / 3, u = i % 3, v = j % 3;
            char e = At(ci, cj), b = At(ci, cj - 1), d = At(ci - 1, cj), f = At(ci + 1, cj), hh = At(ci, cj + 1);
            if (b == hh || d == f) return e;
            if (u == 0 && v == 0) return d == b ? d : e;
            if (u == 2 && v == 0) return b == f ? f : e;
            if (u == 0 && v == 2) return d == hh ? d : e;
            if (u == 2 && v == 2) return hh == f ? f : e;
            return e;
        }
        int bw = scale > 1 ? w * scale : w * 7 / 4, bh = scale > 1 ? h * scale : h * 7 / 4;
        var big = new char[bw, bh];
        for (int i = 0; i < bw; i++) for (int j = 0; j < bh; j++) big[i, j] = scale > 1 ? At(i / scale, j / scale) : Three((i * 12 + 6) / 7, (j * 12 + 6) / 7);
        x0 = (int)x - bw / 2; y0 = (int)y - bh + 1;
        bool On(int i, int j) => i >= 0 && j >= 0 && i < bw && j < bh && big[i, j] != '.';
        var shade = Dark ? 0.4f : 0.2f;
        // Its shadow on the ground.
        for (int i = 1; i < bw - 1; i++) Blend(x0 + i, (int)y + 1, ink, 0.5f);
        for (int j = 0; j < bh; j++)
            for (int i = 0; i < bw; i++)
            {
                if (!On(i, j)) continue;
                char ch = big[i, j];
                var c = ch switch { 'k' => C(214, 160, 126), 's' => C(176, 184, 196), 'd' => C(52, 38, 34), 't' => team ?? arms.Cloth, _ => cloth };
                c = Mix(c, ink, shade);
                if (!On(i + side, j)) c = Mix(c, rim, ch == '#' || ch == 't' ? 0.5f : 0.35f);
                else if (!On(i - side, j) || !On(i, j + 1)) c = Mix(c, ink, 0.35f);
                Set(x0 + i, y0 + j, c);
            }
    }

    static readonly Color[] Cloths = { new(122, 92, 66), new(96, 104, 80), new(130, 62, 52), new(80, 88, 112), new(146, 124, 88), new(100, 80, 96) };
    Color AnyCloth() => Cloths[r.Next(Cloths.Length)];

    void Fire(int x, int y, float size = 1, bool logs = true)
    {
        if (logs)
        {
            for (int i = -6; i <= 6; i += 4) Disc(x + i * size, y + 1, 1.6f, Mix(C(92, 88, 90), ink, 0.4f));
            Line(x - 5 * size, y, x + 4 * size, y - 2, C(60, 36, 24), 2);
            Line(x + 4 * size, y, x - 4 * size, y - 2, C(78, 46, 28), 2);
        }
        size *= 1.2f;
        flames.Add((x, y - 1, size));
        lights.Add(new(x, y - 3, 62 * size, C(170, 86, 26)));
    }

    void Pine(float x, float y, float h, Color c)
    {
        Fill((int)x, (int)(y - h * 0.18f), 2, (int)(h * 0.2f) + 1, Mix(c, ink, 0.5f));
        for (int tier = 0; tier < 4; tier++)
        {
            float top = y - h + tier * h * 0.2f, bot = top + h * 0.34f, hw = h * (0.1f + tier * 0.055f);
            Poly(c, (x + 1, top), (x + 1 + hw, bot), (x + 1 - hw, bot));
            Poly(Mix(c, sun.X >= x ? rim : ink, 0.2f), (x + 1, top), (x + 1 + hw, bot), (x + 1, bot - 1));
            if (winter) Line(x + 1, top, x + 1 - hw * 0.6f, top + h * 0.2f, C(220, 228, 240));
        }
    }

    void Oak(float x, float y, float h, Color c)
    {
        var bark = Mix(C(70, 50, 40), ink, 0.45f);
        Line(x, y, x, y - h * 0.5f, bark, Math.Max(1, (int)(h / 12)));
        Line(x, y - h * 0.35f, x - h * 0.2f, y - h * 0.6f, bark);
        Line(x, y - h * 0.4f, x + h * 0.22f, y - h * 0.62f, bark);
        (float dx, float dy, float rr)[] clumps = { (-0.22f, -0.62f, 0.2f), (0.22f, -0.64f, 0.2f), (0, -0.76f, 0.24f), (-0.08f, -0.56f, 0.17f), (0.12f, -0.55f, 0.15f) };
        int side = sun.X >= x ? 1 : -1;
        foreach (var (dx, dy, rr) in clumps) Disc(x + dx * h, y + dy * h, rr * h, c);
        foreach (var (dx, dy, rr) in clumps)
            for (int i = 0; i < rr * h * 3; i++)
            {
                float a = r.NextSingle() * 2.2f - 1.1f, d = rr * h * (0.45f + r.NextSingle() * 0.55f);
                int px = (int)(x + dx * h + MathF.Sin(a + side * 0.7f) * d), py = (int)(y + dy * h - MathF.Cos(a + side * 0.7f) * d);
                Set(px, py, Mix(c, rim, 0.3f)); Set(px + 1, py, Mix(c, rim, 0.18f));
            }
    }

    Color Leaf(float far = 0) => Mix(Mix(winter ? C(110, 108, 112) : C(62, 90, 54), ink, Dark ? 0.62f : 0.35f), haze, far);

    /// A ridge tent, its door flap open and lit from inside at night.
    void Tent(int x, int y, int w, int h, Color canvas, bool lit = false)
    {
        var c = Mix(canvas, ink, Dark ? 0.55f : 0.18f);
        for (int i = 0; i < w; i++) Blend(x - w / 2 + i, y + 1, ink, 0.4f);
        Poly(Mix(c, ink, 0.35f), (x, y - h), (x + w * 0.62f, y - h * 0.15f), (x + w / 2, y), (x, y));
        Poly(c, (x, y - h), (x + 1, y), (x - w / 2, y));
        Line(x, y - h, x - w / 2, y, Mix(c, rim, 0.5f));
        Poly(lit ? C(240, 150, 60) : Mix(c, ink, 0.7f), (x - 1, y - h * 0.6f), (x + 1, y), (x - w * 0.16f, y));
        Line(x, y - h - 3, x, y - h, ink);
        Fill(x + 1, y - h - 3, 3, 2, arms.Cloth);
        if (lit) lights.Add(new(x - 2, y - 3, 12, C(80, 40, 10)));
    }

    /// A house with a pitched roof; a window lit when it is dark.
    void House(int x, int y, int w, int h, Color wall, Color roof, bool beams = true, float far = 0, bool ruin = false)
    {
        var wc = Mix(Mix(wall, ink, Dark ? 0.6f : 0.15f), haze, far);
        var rc = Mix(Mix(winter ? C(214, 222, 236) : roof, ink, Dark ? 0.55f : 0.15f), haze, far);
        int rh = Math.Max(3, w / 3);
        Fill(x, y - h, w, h, wc);
        Fill(x + (sun.X >= x ? 0 : w - w / 4), y - h, w / 4, h, Mix(wc, ink, 0.3f));
        if (ruin)
        {
            for (int i = 0; i < w; i += 3) Fill(x + i, y - h, 2, r.Next(h / 2), Mix(skyLow, ink, 0.55f));
            Line(x, y - h, x + w * 0.55f, y - h - rh, Mix(C(40, 26, 20), ink, 0.4f));
            Line(x + w * 0.55f, y - h - rh, x + w * 0.7f, y - h, Mix(C(40, 26, 20), ink, 0.4f));
            Fill(x + w / 2 - 1, y - h / 2, 3, h / 2, ink);
            return;
        }
        Poly(rc, (x - 2, y - h + 1), (x + w * 0.5f, y - h - rh), (x + w + 2, y - h + 1));
        Line(x - 2, y - h, x + w * 0.5f, y - h - rh, Mix(rc, rim, 0.45f));
        Line(x + w * 0.5f, y - h - rh, x + w + 2, y - h, Mix(rc, ink, 0.3f));
        Line(x - 1, y - h + 1, x + w, y - h + 1, Mix(rc, ink, 0.4f));
        if (beams && far < 0.3f)
        {
            var b = Mix(C(70, 46, 32), ink, Dark ? 0.6f : 0.2f);
            Line(x + 1, y - h + 2, x + 1, y - 1, b); Line(x + w - 2, y - h + 2, x + w - 2, y - 1, b);
            Line(x + 1, y - h / 2, x + w - 2, y - h / 2, b);
        }
        Fill(x + w / 2 - 1, y - h / 3 - 1, 3, h / 3 + 1, Mix(C(54, 36, 26), ink, 0.45f));
        var glass = Dark || sky == EventSky.Dusk ? C(255, 186, 86) : Mix(C(44, 40, 52), ink, 0.3f);
        Fill(x + 2, y - h + 3, 2, 3, Mix(glass, haze, far)); if (w > 14) Fill(x + w - 5, y - h + 3, 2, 3, Mix(glass, haze, far));
        if (Dark && far < 0.5f) lights.Add(new(x + 3, y - h + 4, 8, C(70, 36, 8)));
    }

    /// A round stone tower with merlons, or a spire.
    void Tower(int x, int y, int w, int h, Color stone, bool spire = false, float far = 0)
    {
        var c = Mix(Mix(stone, ink, Dark ? 0.6f : 0.22f), haze, far);
        for (int i = 0; i < w; i++)
        {
            float k = i / (float)(w - 1), shade = sun.X >= x ? 1 - k : k;
            var col = shade < 0.2f ? Mix(c, rim, 0.3f * (1 - far)) : shade > 0.65f ? Mix(c, ink, 0.3f * (1 - far)) : c;
            Fill(x + i, y - h, 1, h, col);
        }
        for (int j = y - h + 4; j < y - 2; j += 5)
            for (int i = 1 + j / 5 % 2 * 3; i < w - 2; i += 6) Fill(x + i, j, 3, 1, Mix(c, ink, 0.25f * (1 - far)));
        if (spire)
        {
            var roof = Mix(Mix(winter ? C(214, 222, 236) : C(70, 62, 96), ink, Dark ? 0.5f : 0.1f), haze, far);
            Poly(roof, (x - 2, y - h + 1), (x + w / 2f, y - h - w), (x + w + 2, y - h + 1));
            Line(x - 2, y - h, x + w / 2f, y - h - w, Mix(roof, rim, 0.4f));
        }
        else
        {
            Fill(x - 1, y - h - 1, w + 2, 3, c);
            for (int i = -1; i < w; i += 4) Fill(x + i, y - h - 4, 2, 3, c);
        }
        if (w >= 8) Fill(x + w / 2 - 1, y - h * 2 / 3, 2, 4, Dark ? Mix(C(255, 180, 80), haze, far) : Mix(ink, haze, far));
    }

    void Wall(int x0, int x1, int y, int h, Color stone, float far = 0)
    {
        var c = Mix(Mix(stone, ink, Dark ? 0.6f : 0.25f), haze, far);
        Fill(x0, y - h, x1 - x0, h, c);
        for (int x = x0; x < x1 - 2; x += 5) Fill(x, y - h - 3, 3, 3, c);
        Line(x0, y - h, x1 - 1, y - h, Mix(c, rim, 0.3f));
        for (int j = y - h + 3; j < y; j += 4)
            for (int x = x0 + j % 8; x < x1 - 4; x += 9) Fill(x, j, 4, 1, Mix(c, ink, 0.22f));
    }

    /// Your own banner, or a side's, flying from a pole.
    void Banner(int x, int y, int pole, int w, int h, Heraldry hd)
    {
        Line(x, y, x, y - pole, Mix(C(96, 70, 48), ink, 0.35f));
        Disc(x, y - pole - 1, 1.4f, C(222, 180, 80));
        var pix = BannerPainter.Hung(hd, w, h);
        for (int i = 0; i < w; i++)
        {
            int dy = (int)MathF.Round(MathF.Sin(i * 0.55f) * 1.3f);
            for (int j = 0; j < h; j++)
            {
                var p = pix[j * w + i];
                if (p.A < 128) continue;
                Set(x + 1 + i, y - pole + 1 + j + dy, Mix(p, ink, (Dark ? 0.4f : 0.08f) + (MathF.Sin(i * 0.55f) < -0.2f ? 0.22f : 0)));
            }
        }
    }

    /// Still water: the sky given back, broken by dark lines, with glints that move.
    void Water(int y0, int y1)
    {
        for (int y = y0; y < y1; y++)
        {
            float k = (y - y0) / (float)Math.Max(1, y1 - y0);
            for (int x = 0; x < W; x++)
            {
                int from = Math.Clamp(y0 - 2 - (int)((y - y0) * 1.4f), 0, H - 1);
                var c = Mix(Get(x + (int)(MathF.Sin(y * 1.9f) * 1.6f), from), Mix(skyTop, ink, 0.4f), 0.35f + k * 0.4f);
                if (Noise(x * 0.09f + y * 13, 71) > 0.68f) c = Mix(c, ink, 0.22f);
                Set(x, y, c);
            }
        }
        for (int i = 0; i < 46; i++)
        {
            int y = y0 + 1 + r.Next(Math.Max(1, y1 - y0 - 1)), x = r.Next(W);
            if (i % 2 == 0) x = (int)sun.X + r.Next(-14, 15); // the road of light under the sun
            glints.Add((x, y, 2 + r.Next(5)));
        }
    }

    /// A road running from the eye to a point on the horizon.
    void Road(int farX, int farY, int nearX, int nearW)
    {
        var dirt = Mix(winter ? C(150, 144, 148) : C(156, 122, 86), ink, Dark ? 0.55f : 0.12f);
        for (int y = farY; y < H; y++)
        {
            float k = (y - farY) / (float)(H - farY), q = k * k;
            float cx = MathHelper.Lerp(farX, nearX, k) + MathF.Sin(k * 5.2f) * 13 * (1 - k), hw = 1 + q * nearW / 2f;
            for (int x = (int)(cx - hw); x <= cx + hw; x++)
            {
                float u = (x - cx) / hw;
                var c = Mix(dirt, haze, (1 - k) * 0.5f);
                if (Math.Abs(Math.Abs(u) - 0.5f) < 0.1f) c = Mix(c, ink, 0.3f); // ruts
                if (Math.Abs(u) > 0.86f) c = Mix(c, ink, 0.18f);
                if (Dith(x, y) < Noise(x * 0.3f + y * 5, 9) - 0.55f) c = Mix(c, rim, 0.25f);
                Set(x, y, c);
            }
        }
    }

    /// The near things that frame the picture: black grass and a bough or two at the edges.
    void Frame(bool trees, bool pines = false)
    {
        var c = Mix(ink, land, 0.08f);
        for (int x = 0; x < W; x++)
        {
            float edge = MathF.Pow(Math.Abs(x - W / 2f) / (W / 2f), 3);
            int h = (int)(2 + edge * 9 + Noise(x * 0.35f, 41) * 5);
            Fill(x, H - h / 2 - 1, 1, h, c);
            if (x % 3 == 0) Line(x, H - h / 2, x + r.Next(-2, 3), H - h - r.Next(0, 4), c);
        }
        if (!trees) return;
        if (pines)
        {
            Pine(6, H + 4, 92, c); Pine(24, H + 6, 56, c); Pine(W - 10, H + 4, 100, c); Pine(W - 30, H + 8, 62, c);
            return;
        }
        Line(2, H, 8, 30, c, 5); Line(8, 36, 26, 16, c, 2); Line(7, 48, 22, 38, c, 2);
        for (int i = 0; i < 320; i++)
        {
            float x = Math.Abs((float)(r.NextDouble() + r.NextDouble() - 1)) * 62, y = (float)(r.NextDouble() * r.NextDouble()) * 30;
            Disc(x, y + (x < 20 ? r.Next(10) : 0), r.Next(1, 3), c);
        }
        Line(W - 4, H, W - 7, 40, c, 4);
        for (int i = 0; i < 140; i++) Disc(W - (float)(r.NextDouble() * r.NextDouble()) * 34, (float)(r.NextDouble() * r.NextDouble()) * 44, r.Next(1, 3), c);
    }
}
