using Microsoft.Xna.Framework;

namespace Ironfield;

/// What the sky is doing over an event picture.
public enum EventSky { Golden, Morning, Grey, Night, Dusk, Blood }

/// The picture at the head of an event page, painted as pixel art on a small canvas: a dithered sky, ranges fading into the
/// air, the ground, the scene's subject and its people, firelight, and a dark frame of near things. What moves (flames,
/// smoke, birds, snow, rain, glints) is laid over it each frame by <see cref="Animate"/>. Drawing only; no graphics device.
public sealed partial class EventArt
{
    public const int W = 266, H = 100;
    public readonly Color[] Px = new Color[W * H];
    readonly Random r;
    readonly EventSky sky;
    readonly bool winter;
    readonly string id;
    readonly Heraldry arms;
    bool Dark => sky is EventSky.Night or EventSky.Blood;

    // The air of the hour: the sky from the top down, the sun or moon, the colour far things fade into, ground and shade.
    Color skyTop, skyMid, skyLow, orb, haze, land, ink, rim;
    Vector2 sun;

    record struct Light(int X, int Y, float R, Color C);
    readonly List<Light> lights = new();
    readonly List<(int X, int Y, float Size)> flames = new();
    readonly List<(int X, int Y, float Size, Color C)> smokes = new();
    readonly List<(int X, int Y, int W)> glints = new();
    readonly List<(int X, int Y)> eyes = new();
    int birds, crows;
    bool rain, fireflies, motes;

    static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    static float Dith(int x, int y) => (Bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16f;
    static Color Mix(Color a, Color b, float k) => Color.Lerp(a, b, Math.Clamp(k, 0, 1));
    static Color C(int rr, int g, int b) => new(rr, g, b);

    void Set(int x, int y, Color c) { if ((uint)x < W && (uint)y < H) Px[y * W + x] = c; }
    Color Get(int x, int y) => Px[Math.Clamp(y, 0, H - 1) * W + Math.Clamp(x, 0, W - 1)];
    void Blend(int x, int y, Color c, float k) { if ((uint)x < W && (uint)y < H) Px[y * W + x] = Mix(Px[y * W + x], c, k); }
    void Fill(int x, int y, int w, int h, Color c) { for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) Set(i, j, c); }

    void Disc(float cx, float cy, float rad, Color c)
    {
        for (int y = (int)(cy - rad); y <= cy + rad; y++)
            for (int x = (int)(cx - rad); x <= cx + rad; x++)
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= rad * rad) Set(x, y, c);
    }

    void Line(float x0, float y0, float x1, float y1, Color c, int thick = 1)
    {
        int n = (int)Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0)) + 1;
        for (int i = 0; i <= n; i++)
        {
            int x = (int)MathF.Round(x0 + (x1 - x0) * i / n), y = (int)MathF.Round(y0 + (y1 - y0) * i / n);
            Fill(x, y, thick, thick, c);
        }
    }

    /// A filled polygon, by scanlines.
    void Poly(Color c, params (float X, float Y)[] p)
    {
        float lo = p.Min(v => v.Y), hi = p.Max(v => v.Y);
        var cuts = new List<float>();
        for (int y = (int)lo; y <= hi; y++)
        {
            cuts.Clear();
            float yy = y + 0.5f;
            for (int i = 0; i < p.Length; i++)
            {
                var (a, b) = (p[i], p[(i + 1) % p.Length]);
                if (a.Y <= yy != b.Y <= yy) cuts.Add(a.X + (yy - a.Y) / (b.Y - a.Y) * (b.X - a.X));
            }
            cuts.Sort();
            for (int i = 0; i + 1 < cuts.Count; i += 2)
                for (int x = (int)MathF.Round(cuts[i]); x < (int)MathF.Round(cuts[i + 1]); x++) Set(x, y, c);
        }
    }

    float Noise(float x, int seed)
    {
        int i = (int)MathF.Floor(x);
        float f = x - i;
        static float V(int n) { n = (n << 13) ^ n; return ((n * (n * n * 15731 + 789221) + 1376312589) & 0x7fffffff) / 2147483647f; }
        return MathHelper.Lerp(V(i + seed * 57), V(i + 1 + seed * 57), f * f * (3 - 2 * f));
    }

    public EventArt(string id, string scene, EventSky sky, bool winter, Heraldry arms)
    {
        this.id = id; this.sky = sky; this.winter = winter; this.arms = arms;
        r = new Random(Rng.Of(id));
        Air();
        PaintSky();
        Compose(scene == "" ? "camp" : scene);
        Illuminate();
        Vignette();
    }

    /// The sky an event is seen under: its scene's own hour, night when it is night.
    public static EventSky SkyFor(string id, string scene, bool night) => scene switch
    {
        "burning" or "flame" => EventSky.Blood,
        "camp" or "" => night || (Rng.Of(id) & 3) != 0 ? EventSky.Night : EventSky.Dusk,
        "site_stones" => EventSky.Night,
        _ when night => EventSky.Night,
        _ when id is "rain_march" or "spring_floods" or "famine" or "omen_crows" or "snow_pass" or "bury_dead" or "unkept_village" => EventSky.Grey,
        "court" or "village" or "town" => (Rng.Of(id) & 1) == 0 ? EventSky.Golden : EventSky.Morning,
        "field" or "site_cairn" => EventSky.Dusk,
        _ => (Rng.Of(id) % 3) switch { 0 => EventSky.Golden, 1 or -1 => EventSky.Morning, _ => EventSky.Dusk },
    };

    void Air()
    {
        (skyTop, skyMid, skyLow, orb, haze, land, ink, rim) = sky switch
        {
            EventSky.Golden => (C(62, 96, 142), C(150, 150, 160), C(252, 196, 128), C(255, 240, 200), C(214, 168, 140), C(122, 116, 66), C(34, 28, 36), C(255, 206, 130)),
            EventSky.Morning => (C(70, 128, 178), C(134, 182, 204), C(232, 226, 196), C(255, 250, 224), C(168, 192, 200), C(100, 126, 70), C(28, 38, 46), C(244, 236, 190)),
            EventSky.Grey => (C(72, 82, 98), C(112, 120, 132), C(164, 166, 164), C(204, 204, 196), C(132, 140, 148), C(86, 94, 74), C(28, 30, 38), C(176, 182, 186)),
            EventSky.Dusk => (C(38, 36, 82), C(130, 70, 112), C(240, 136, 86), C(255, 212, 150), C(140, 86, 112), C(78, 62, 58), C(24, 16, 32), C(250, 146, 90)),
            EventSky.Blood => (C(22, 12, 28), C(78, 22, 36), C(190, 70, 40), C(240, 190, 150), C(104, 38, 46), C(52, 30, 30), C(14, 8, 14), C(255, 128, 54)),
            _ => (C(10, 12, 34), C(24, 32, 66), C(58, 68, 108), C(236, 232, 210), C(44, 52, 88), C(32, 40, 54), C(8, 9, 20), C(112, 134, 184)),
        };
        if (winter) { land = Mix(land, C(206, 214, 226), Dark ? 0.3f : 0.72f); haze = Mix(haze, C(190, 200, 216), 0.25f); }
        sun = new Vector2(Dark ? 186 : sky == EventSky.Morning ? 72 : 178, sky is EventSky.Dusk or EventSky.Golden ? 44 : 22);
    }

    void PaintSky()
    {
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float k = y / 66f;
                // Bands of tone, their edges dithered.
                float q = MathF.Floor(k * 11 + Dith(x, y)) / 11f;
                Set(x, y, q < 0.55f ? Mix(skyTop, skyMid, q / 0.55f) : Mix(skyMid, skyLow, (q - 0.55f) / 0.45f));
            }
        if (Dark && sky != EventSky.Blood)
            for (int i = 0; i < 90; i++)
            {
                int x = r.Next(W), y = r.Next(46);
                Blend(x, y, C(224, 230, 255), 0.25f + r.NextSingle() * 0.7f * (1 - y / 60f));
                if (i % 23 == 0) { Blend(x - 1, y, orb, 0.35f); Blend(x + 1, y, orb, 0.35f); Blend(x, y - 1, orb, 0.35f); Blend(x, y + 1, orb, 0.35f); }
            }
        if (sky != EventSky.Grey)
        {
            // The light of the sun or moon in the air, then its disc; the moon is a crescent.
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float d = Vector2.Distance(new(x, y), sun) / 52f;
                    if (d < 1) Blend(x, y, orb, MathF.Floor((1 - d) * (1 - d) * 7 + Dith(x, y)) / 16f);
                }
            float rad = sky is EventSky.Dusk or EventSky.Golden ? 10 : 7;
            for (int y = -11; y <= 11; y++)
                for (int x = -11; x <= 11; x++)
                {
                    if (x * x + y * y > rad * rad) continue;
                    if (Dark && (x + 3.5f) * (x + 3.5f) + (y + 2) * (y + 2) < rad * rad * 0.9f) continue;
                    Set((int)sun.X + x, (int)sun.Y + y, Mix(orb, C(255, 255, 244), x + y < -3 ? 0.6f : 0));
                }
        }
        Clouds();
    }

    /// Long flat banks drawn out by the wind, lit from below where the sun is low.
    void Clouds()
    {
        var body = Mix(skyMid, sky == EventSky.Grey ? C(70, 76, 90) : skyTop, 0.45f);
        var belly = Mix(skyLow, orb, sky is EventSky.Dusk or EventSky.Golden ? 0.35f : 0.15f);
        int banks = sky == EventSky.Grey ? 12 : 4;
        for (int i = 0; i < banks; i++)
        {
            float cx = r.Next(W), cy = 10 + r.Next(sky == EventSky.Grey ? 30 : 34), len = 40 + r.Next(60), th = 5 + r.NextSingle() * 6;
            for (int x = (int)(cx - len / 2); x < cx + len / 2; x++)
            {
                float e = 1 - MathF.Pow(MathF.Abs(x - cx) / (len / 2), 2);
                int up = (int)(th * e * (0.15f + Noise(x * 0.09f, i + 3) * 1.2f + Noise(x * 0.3f, i + 5) * 0.4f)), down = (int)(e * (1 + Noise(x * 0.2f, i + 9)));
                for (int y = (int)cy - up; y <= cy + down; y++)
                {
                    bool under = y >= cy + down - 1 && down > 0;
                    bool crown = y <= cy - up + 1 && up > 4 && (sun.X - x) * (x - cx) > 0;
                    if (e > 0.25f || Dith(x, y) < e * 4) Blend(x, y, under ? belly : crown ? Mix(body, orb, 0.14f) : body, under ? 0.65f : Dark ? 0.4f : 0.55f);
                }
            }
        }
    }

    /// A range across the picture: its crest from noise, faded into the air by distance, the faces toward the sun lit.
    void Range(int baseY, float amp, float wave, float fade, int seed, bool snowCaps = false)
    {
        var body = Mix(Mix(land, ink, 0.35f), haze, fade);
        var lit = Mix(body, rim, 0.32f * (1 - fade * 0.5f));
        float Crest(int x) => baseY - amp * (Noise(x / wave, seed) * 0.7f + Noise(x / wave * 3.1f, seed + 1) * 0.22f + Noise(x / wave * 9, seed + 2) * 0.08f);
        for (int x = 0; x < W; x++)
        {
            int top = (int)Crest(x);
            bool facing = (Crest(x + 2) - Crest(x - 2)) * Math.Sign(sun.X - x) < -0.4f;
            for (int y = top; y < H; y++)
            {
                int d = y - top;
                var c = body;
                if (facing && d < 7 && Dith(x, y) > d / 7f) c = lit;
                if (d == 0) c = Mix(c, rim, 0.45f * (1 - fade * 0.4f));
                if ((snowCaps || winter) && top < baseY - amp * (winter ? 0.35f : 0.55f) && d < (baseY - amp * 0.45f - top) * 0.35f + Noise(x * 0.22f, seed + 4) * 7 - 1 + (Noise(x * 0.9f, seed + 6) - 0.5f) * 4 && Dith(x, y) > d / 14f) c = Mix(C(224, 230, 244), haze, fade * 0.6f + (Dark ? 0.45f : 0));
                // Mist lies at the foot of each range.
                float mist = Math.Clamp((y - (baseY - 8)) / 12f, 0, 1);
                if (mist > 0) c = Mix(c, haze, MathF.Floor(mist * 4 + Dith(x, y)) / 6f);
                Set(x, y, c);
            }
        }
    }

    /// The ground the scene stands on, from y down: darker toward the eye, flecked and tufted.
    void Ground(int y0, Color? col = null, float roll = 3, bool tufts = true)
    {
        var c0 = col ?? land;
        for (int x = 0; x < W; x++)
        {
            int top = y0 - (int)(roll * (Noise(x / 46f, 31) - 0.5f) * 2);
            for (int y = top; y < H; y++)
            {
                float k = (y - top) / (float)(H - top);
                float q = MathF.Floor((k + (Noise(x * 0.11f + y * 0.7f, 5) - 0.5f) * 0.35f) * 5 + Dith(x, y)) / 5f;
                var c = Mix(Mix(c0, haze, 0.25f), Mix(c0, ink, 0.7f), q);
                if (y == top) c = Mix(c, rim, 0.3f);
                Set(x, y, c);
            }
        }
        if (!tufts) return;
        for (int i = 0; i < 170; i++)
        {
            int x = r.Next(W), y = y0 + 3 + r.Next(Math.Max(1, H - y0 - 3));
            float near = (y - y0) / (float)(H - y0);
            var c = Mix(Get(x, y), i % 3 == 0 ? rim : ink, i % 3 == 0 ? 0.22f : 0.35f);
            Set(x, y, c); if (near > 0.3f) Set(x + 1, y - 1, c); if (near > 0.65f) { Set(x - 1, y - 1, c); Set(x + 1, y - 2, c); }
        }
    }

    /// Warm light from each fire, banded and dithered so it keeps the pixels crisp.
    void Illuminate()
    {
        foreach (var l in lights)
            for (int y = Math.Max(0, (int)(l.Y - l.R)); y < Math.Min(H, l.Y + l.R); y++)
                for (int x = Math.Max(0, (int)(l.X - l.R * 1.5f)); x < Math.Min(W, l.X + l.R * 1.5f); x++)
                {
                    float dx = (x - l.X) / 1.5f, dy = (y - l.Y) * (y > l.Y ? 1.7f : 1), d = MathF.Sqrt(dx * dx + dy * dy) / l.R;
                    if (d >= 1) continue;
                    float k = MathF.Floor((1 - d) * (1 - d) * 5 + Dith(x, y) * 0.9f) / 5f;
                    if (k <= 0) continue;
                    var p = Px[y * W + x];
                    float lum = (p.R + p.G + p.B) / 765f;
                    var add = new Color((int)Math.Min(255, p.R + l.C.R * k * (0.25f + lum)), (int)Math.Min(255, p.G + l.C.G * k * (0.25f + lum)), (int)Math.Min(255, p.B + l.C.B * k * (0.25f + lum)));
                    Px[y * W + x] = add;
                }
    }

    void Vignette()
    {
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float dx = (x - W / 2f) / (W / 2f), dy = (y - H / 2f) / (H / 2f);
                float v = Math.Max(0, dx * dx * dx * dx * 0.8f + dy * dy * dy * dy * 0.5f - 0.15f);
                float k = MathF.Floor(v * 6 + Dith(x, y)) / 12f;
                if (k > 0) Blend(x, y, ink, k);
            }
    }

    /// Everything that moves, as rectangles in canvas pixels, laid over the painting at time t.
    public void Animate(float t, Action<int, int, int, int, Color> put)
    {
        void Dot(float x, float y, Color c, int w = 1, int h = 1) { if (x >= 0 && y >= 0 && x + w <= W && y + h <= H) put((int)x, (int)y, w, h, c); }
        foreach (var (sx, sy, size, col) in smokes)
            for (int s = 0; s < 9; s++)
            {
                float k = (t * 0.11f + s / 9f + sx * 0.013f) % 1, rad = (1 + k * 6) * size;
                float cx = sx + k * k * 30 * size + MathF.Sin(k * 7 + s) * 2, cy = sy - k * 46 * size;
                for (float j = -rad; j <= rad; j++) { float hw = MathF.Sqrt(Math.Max(0, rad * rad - j * j)); Dot(cx - hw, cy + j, col * (0.34f * (1 - k)), Math.Max(1, (int)(hw * 2))); }
            }
        foreach (var (fx, fy, size) in flames)
        {
            int half = Math.Max(1, (int)(5 * size));
            for (int i = -half; i <= half; i++)
            {
                float e = 1 - MathF.Abs(i) / (half + 1f);
                int h = (int)(size * 13 * e * (0.65f + 0.35f * MathF.Sin(t * 9 + i * 1.7f + fx) * MathF.Sin(t * 5.3f - i * 0.9f))) + 1;
                for (int j = 0; j < h; j++)
                {
                    float k = j / (float)h;
                    Dot(fx + i, fy - j, k < 0.3f && e > 0.5f ? C(255, 240, 170) : k < 0.6f ? C(255, 170, 56) : C(214, 76, 34));
                }
            }
            for (int s = 0; s < (int)(7 * size) + 2; s++)
            {
                float k = (t * 0.45f + s * 0.173f + fx * 0.01f) % 1;
                Dot(fx + MathF.Sin(k * 8 + s * 2.1f) * 7 * size, fy - 6 * size - k * 40 * size, C(255, 180, 80) * (1 - k));
            }
        }
        foreach (var (gx, gy, gw) in glints)
        {
            float k = MathF.Sin(t * 1.7f + gx * 0.37f + gy);
            if (k > 0.2f) Dot(gx + MathF.Sin(t * 0.6f + gy) * 3, gy, rim * (k * 0.8f), gw);
        }
        foreach (var (ex, ey) in eyes)
            if ((t * 0.23f + ex * 0.071f) % 1 > 0.06f) { Dot(ex, ey, C(240, 200, 80)); Dot(ex + 3, ey, C(240, 200, 80)); }
        for (int i = 0; i < birds + crows; i++)
        {
            bool crow = i >= birds;
            float k = (t * (crow ? 0.05f : 0.018f) + i * 0.137f) % 1;
            float x = crow ? W / 2f + MathF.Sin(t * 0.5f + i * 1.9f) * (30 + i % 4 * 16) : -8 + k * (W + 16);
            float y = (crow ? 22 + MathF.Cos(t * 0.7f + i * 2.3f) * 11 + i % 3 * 5 : 14 + i % 3 * 6 + MathF.Sin(t * 0.8f + i) * 2);
            int up = MathF.Sin(t * (crow ? 7 : 5) + i * 2) > 0 ? 1 : 0, span = crow ? 3 : 2;
            var c = crow ? C(14, 10, 16) : ink * 0.8f;
            Dot(x, y, c, 2);
            for (int s = 1; s <= span; s++) { int dy = up == 1 ? -(s + 1) / 2 : s / 2; Dot(x - s, y + dy, c); Dot(x + 1 + s, y + dy, c); }
        }
        if (winter)
            for (int i = 0; i < 90; i++)
            {
                float k = (i * 0.618f + t * 0.02f * (1 + i % 3)) % 1, f = (i * 0.37f + t * 0.07f * (1 + i % 2)) % 1;
                Dot(k * W + MathF.Sin(t + i) * 2, f * H, Color.White * (0.4f + i % 3 * 0.2f));
            }
        if (rain)
            for (int i = 0; i < 110; i++)
            {
                float f = (i * 0.37f + t * (1.1f + i % 3 * 0.2f)) % 1, x = (i * 0.618f * W + (1 - f) * 18) % W;
                for (int s = 0; s < 4; s++) Dot(x - s * 0.4f, f * H + s, C(190, 204, 228) * 0.35f);
            }
        if (fireflies)
            for (int i = 0; i < 12; i++)
            {
                float x = 20 + i * 21 + MathF.Sin(t * 0.4f + i * 3) * 9, y = 68 + i % 4 * 6 + MathF.Cos(t * 0.5f + i) * 5;
                Dot(x, y, C(220, 240, 130) * Math.Max(0, MathF.Sin(t * 1.3f + i * 1.7f)));
            }
        if (motes)
            for (int i = 0; i < 26; i++)
            {
                float k = (t * 0.06f + i * 0.29f) % 1;
                Dot((i * 47 % W) + MathF.Sin(k * 6 + i) * 5, H - 14 - k * 62, rim * (MathF.Sin(k * MathF.PI) * 0.8f));
            }
    }
}
