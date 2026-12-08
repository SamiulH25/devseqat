using Microsoft.Xna.Framework;

namespace Ironfield;

public enum SkyMood { Dawn, Day, Dusk, Night }

/// What one painted sky is of. `Horizon` is the haze the 3D ground fades into; `SunAt` is the sun's or moon's place across the picture.
public readonly record struct SkyBrief(int W, int H, SkyMood Mood, bool Winter, bool Hot, bool Aurora, int Seed, Color Horizon, float SunAt);

/// The pixel-art sky over the town and the camp (headless): a dithered backdrop with sun or moon and stars, and three layers of
/// cloud that wrap sideways so they can drift. Cumulus are heaps of balls lit as solids, cut into a few tones. Colours are
/// premultiplied, ready for a texture.
public static class SkyPainter
{
    static readonly float[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    static float Dither(int x, int y) => (Bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16f;

    /// Value noise that repeats every `period` cells across.
    public static float Noise(float x, float y, int period, int seed)
    {
        int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y);
        float fx = x - xi, fy = y - yi;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        float At(int i, int j) => Ease.Hash(((i % period + period) % period) * 73 + j * 5381 + seed * 191);
        return MathHelper.Lerp(MathHelper.Lerp(At(xi, yi), At(xi + 1, yi), fx), MathHelper.Lerp(At(xi, yi + 1), At(xi + 1, yi + 1), fx), fy);
    }

    static float Fbm(int x, int y, int w, float cellX, float cellY, int seed)
    {
        float sum = 0, amp = 0.55f;
        int period = Math.Max(1, (int)MathF.Round(w / cellX));
        for (int o = 0; o < 3; o++, amp *= 0.5f, period *= 2)
            sum += amp * Noise(x * period / (float)w, y / cellY * (1 << o), period, seed + o * 17);
        return sum / 0.96f;
    }

    static Color[] Stops(in SkyBrief b) => b.Mood switch
    {
        SkyMood.Night => new[] { new Color(6, 8, 28), new Color(14, 22, 56), new Color(28, 46, 90), b.Horizon },
        SkyMood.Dusk => new[] { new Color(36, 34, 88), new Color(92, 58, 128), new Color(190, 82, 116), new Color(250, 142, 82), b.Horizon },
        SkyMood.Dawn => new[] { new Color(60, 82, 148), new Color(130, 132, 190), new Color(232, 164, 168), new Color(255, 212, 164), b.Horizon },
        _ when b.Winter => new[] { new Color(92, 122, 168), new Color(138, 168, 204), new Color(204, 214, 228), b.Horizon },
        _ when b.Hot => new[] { new Color(52, 104, 176), new Color(104, 160, 204), new Color(214, 204, 176), b.Horizon },
        _ => new[] { new Color(44, 88, 176), new Color(80, 138, 212), new Color(142, 192, 234), b.Horizon },
    };

    /// Light to deep shadow.
    static Color[] CloudTones(in SkyBrief b) => b.Mood switch
    {
        SkyMood.Night => new[] { new Color(112, 132, 180), new Color(64, 82, 130), new Color(40, 54, 98), new Color(28, 38, 76) },
        SkyMood.Dusk => new[] { new Color(255, 212, 140), new Color(244, 132, 100), new Color(164, 78, 120), new Color(94, 56, 108) },
        SkyMood.Dawn => new[] { new Color(255, 234, 204), new Color(246, 180, 168), new Color(180, 142, 182), new Color(122, 112, 166) },
        _ when b.Winter => new[] { new Color(250, 250, 252), new Color(218, 226, 238), new Color(180, 192, 214), new Color(148, 162, 192) },
        _ => new[] { new Color(255, 251, 236), new Color(230, 236, 248), new Color(182, 202, 236), new Color(136, 166, 216) },
    };

    public static Vector2 Orb(in SkyBrief b) => new(b.W * b.SunAt, b.H * (b.Mood switch { SkyMood.Night => 0.28f, SkyMood.Day => 0.16f, _ => 0.52f }));

    static Color Ramp(Color[] s, float k)
    {
        float f = Math.Clamp(k, 0, 0.999f) * (s.Length - 1);
        int i = (int)f;
        return Color.Lerp(s[i], s[i + 1], f - i);
    }

    public static Color[] Backdrop(in SkyBrief b)
    {
        var px = new Color[b.W * b.H];
        var stops = Stops(b);
        var orb = Orb(b);
        bool night = b.Mood == SkyMood.Night, low = b.Mood is SkyMood.Dusk or SkyMood.Dawn;
        var glow = night ? new Color(150, 176, 236) : low ? new Color(255, 206, 124) : new Color(255, 244, 206);
        float reach = b.H * (low ? 1.5f : night ? 0.5f : 0.75f), power = low ? 0.8f : night ? 0.3f : 0.45f;
        for (int y = 0; y < b.H; y++)
            for (int x = 0; x < b.W; x++)
            {
                float d = Dither(x, y);
                // A clean gradient, the last row exactly the haze; only a hair of dither against 8-bit banding.
                var c = Ramp(stops, y / (float)(b.H - 1) + (d - 0.5f) / 160);
                var to = new Vector2(x, y) - orb;
                to.Y *= low ? 1.9f : 1; // a low sun spreads along the horizon
                float g = Math.Max(0, 1 - to.Length() / reach);
                g = g * g + (d - 0.5f) / 96;
                px[y * b.W + x] = Color.Lerp(c, glow, g * power * (1 - 0.7f * MathF.Pow(y / (float)b.H, 8)));
            }
        if (night) Stars(px, b);
        if (night) Moon(px, b, orb); else Sun(px, b, orb);
        return px;
    }

    static void Blend(Color[] px, in SkyBrief b, int x, int y, Color c, float a)
    {
        if (x < 0 || y < 0 || x >= b.W || y >= b.H) return;
        px[y * b.W + x] = Color.Lerp(px[y * b.W + x], c, Math.Clamp(a, 0, 1));
    }

    static void Stars(Color[] px, in SkyBrief b)
    {
        var rng = new Random(b.Seed * 11 + 3);
        // The river of stars: a slanting band of faint dust with dark lanes in it.
        for (int y = 0; y < b.H; y++)
            for (int x = 0; x < b.W; x++)
            {
                float line = b.H * 0.75f - x * b.H * 0.8f / b.W, off = (y - line) / (b.H * 0.24f);
                float m = MathF.Exp(-off * off) * (Fbm(x, y, b.W, 40, 16, b.Seed + 5) * 1.7f - 0.45f) * (1 - y / (float)b.H);
                if (m <= 0) continue;
                Blend(px, b, x, y, new Color(130, 128, 190), MathF.Floor(m * 8 + Dither(x, y)) / 8 * 0.55f);
                if (rng.NextSingle() < m * 0.07f) Blend(px, b, x, y, new Color(220, 224, 255), 0.35f + rng.NextSingle() * 0.4f);
            }
        for (int i = 0; i < b.W * b.H / 220; i++)
        {
            int x = rng.Next(b.W), y = (int)(MathF.Pow(rng.NextSingle(), 1.5f) * b.H * 0.85f);
            var c = rng.Next(5) switch { 0 => new Color(255, 214, 170), 1 => new Color(170, 200, 255), _ => new Color(236, 240, 255) };
            float a = 0.2f + MathF.Pow(rng.NextSingle(), 3) * 0.8f;
            Blend(px, b, x, y, c, a);
            if (i % 90 == 0) // a few great ones, with points
            {
                Blend(px, b, x, y, c, 1);
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) Blend(px, b, x + dx, y + dy, c, 0.55f);
                foreach (var (dx, dy) in new[] { (2, 0), (-2, 0), (0, 2), (0, -2) }) Blend(px, b, x + dx, y + dy, c, 0.2f);
            }
        }
    }

    static void Sun(Color[] px, in SkyBrief b, Vector2 at)
    {
        bool low = b.Mood != SkyMood.Day;
        float r = b.H * (low ? 0.095f : 0.055f);
        var rim = low ? new Color(255, 176, 92) : new Color(255, 236, 170);
        var core = low ? new Color(255, 232, 170) : new Color(255, 253, 238);
        for (int y = (int)(at.Y - r * 2.2f); y <= at.Y + r * 2.2f; y++)
            for (int x = (int)(at.X - r * 2.2f); x <= at.X + r * 2.2f; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), at) / r;
                if (d <= 1) Blend(px, b, x, y, d < 0.72f + Dither(x, y) * 0.16f ? core : rim, 1);
                else if (d < 2.2f) Blend(px, b, x, y, rim, d < 1.3f ? 0.45f : d < 1.7f ? 0.22f : 0.1f);
            }
    }

    static void Moon(Color[] px, in SkyBrief b, Vector2 at)
    {
        float r = b.H * 0.085f;
        var light = Vector3.Normalize(new Vector3(-0.55f, -0.45f, 0.7f));
        for (int y = (int)(at.Y - r * 2.4f); y <= at.Y + r * 2.4f; y++)
            for (int x = (int)(at.X - r * 2.4f); x <= at.X + r * 2.4f; x++)
            {
                var p = (new Vector2(x + 0.5f, y + 0.5f) - at) / r;
                float d = p.Length();
                if (d > 1) { if (d < 2.4f) Blend(px, b, x, y, new Color(150, 170, 232), d < 1.25f ? 0.3f : d < 1.7f ? 0.14f : 0.06f); continue; }
                var n = new Vector3(p.X, p.Y, MathF.Sqrt(Math.Max(0, 1 - d * d)));
                float lit = Vector3.Dot(n, light) + (Dither(x, y) - 0.5f) * 0.16f;
                float sea = Noise(p.X * 2.3f + 9, p.Y * 2.3f + 9, 64, 4) * 0.7f + Noise(p.X * 5 + 30, p.Y * 5 + 30, 64, 8) * 0.3f;
                var c = lit > 0.62f ? new Color(250, 244, 220) : lit > 0.25f ? new Color(222, 218, 208) : lit > -0.05f ? new Color(164, 168, 188) : new Color(104, 114, 150);
                if (sea > 0.56f) c = Color.Lerp(c, new Color(130, 138, 164), 0.45f);
                Blend(px, b, x, y, c, 1);
            }
    }

    /// One layer of cloud, `W` x `H`, wrapping sideways: 0 thin streaks high up, 1 a far bank low over the land, 2 the near heaps.
    public static Color[] Clouds(in SkyBrief b, int layer)
    {
        var px = new Color[b.W * b.H];
        var rng = new Random(b.Seed * 31 + layer * 7 + 1);
        var tones = CloudTones(b);
        bool night = b.Mood == SkyMood.Night;
        if (layer == 0) { Streaks(px, b, tones); return px; }
        var stops = Stops(b);
        if (layer == 1)
        {
            // Far off: small and crowded, half lost in the sky's own colour.
            var far = tones.Select(t => Color.Lerp(t, Ramp(stops, 0.8f), night ? 0.45f : 0.4f)).ToArray();
            for (int i = 0; i < 11; i++)
                Heap(px, b, rng, far, (i + rng.NextSingle() * 1.8f) * b.W / 11f, b.H * (0.62f + rng.NextSingle() * 0.26f),
                    b.H * (0.12f + rng.NextSingle() * rng.NextSingle() * 0.9f), b.H * (0.04f + rng.NextSingle() * 0.14f));
            return px;
        }
        // Near: a few great heaps with room between them, and scraps. Hot skies and clear nights keep fewer.
        int great = b.Hot || night ? 2 : b.Winter ? 4 : 3;
        for (int i = 0; i < great; i++)
        {
            float x = (i + 0.2f + rng.NextSingle() * 0.5f) * b.W / great, y = b.H * (0.36f + rng.NextSingle() * 0.18f);
            float wide = b.H * (0.7f + rng.NextSingle() * 0.6f), tall = b.H * (night ? 0.12f : 0.2f + rng.NextSingle() * 0.12f);
            // The great ones stand clear of the sun and moon.
            float gap = x - Orb(b).X, room = wide * 0.55f + b.H * 0.15f;
            if (Math.Abs(gap) < room) x = Orb(b).X + (gap < 0 ? -room : room);
            Heap(px, b, rng, tones, x, y, wide, tall);
            Heap(px, b, rng, tones, x + wide * 0.8f, y - b.H * 0.05f, wide * 0.22f, tall * 0.25f);
        }
        return px;
    }

    static void Streaks(Color[] px, in SkyBrief b, Color[] tones)
    {
        for (int y = 0; y < b.H * 3 / 4; y++)
            for (int x = 0; x < b.W; x++)
            {
                int sx = x + y * 2; // combed on a slant by the high wind
                float body = Fbm(sx, y, b.W, 150, 11, b.Seed + 40), comb = Fbm(sx, y, b.W, 46, 2.6f, b.Seed + 60);
                float a = (body - 0.52f) * 3.2f + (comb - 0.5f) * 1.3f;
                a = Math.Clamp(a, 0, 1) * (b.Mood == SkyMood.Night ? 0.3f : 0.6f);
                if (a <= 0) continue;
                var c = b.Mood is SkyMood.Dusk or SkyMood.Dawn ? Color.Lerp(tones[2], tones[0], y / (b.H * 0.6f)) : tones[1];
                px[y * b.W + x] = c * a;
            }
    }

    static float Soft(float k) => MathF.Floor(Math.Clamp(k, 0, 1) * 4 + 0.5f) / 4;

    /// A cumulus: balls heaped over a flat base, each smaller ball budding off the larger, shaded from the sun's side.
    static void Heap(Color[] px, in SkyBrief b, Random rng, Color[] tones, float cx, float baseY, float wide, float tall)
    {
        var balls = new List<(float X, float Y, float R, float Z)>();
        int n = 5 + rng.Next(3);
        for (int i = 0; i < n; i++)
        {
            float k = (i + 0.5f) / n * 2 - 1, r = tall * (0.35f + 0.65f * (1 - k * k)) * (0.7f + rng.NextSingle() * 0.45f);
            balls.Add((cx + k * wide * 0.4f, baseY - r * 0.45f - (1 - k * k) * tall * 0.2f, r, rng.NextSingle() * tall * 0.4f));
            for (int j = 0; j < 4; j++)
            {
                float a = -MathF.PI * (0.1f + rng.NextSingle() * 0.8f), q = r * (0.28f + rng.NextSingle() * 0.3f);
                var m = balls[^(j + 1)];
                if (j == 0) m = balls[^1];
                balls.Add((m.X + MathF.Cos(a) * m.R * 0.85f, m.Y + MathF.Sin(a) * m.R * 0.85f, q, m.Z + rng.NextSingle() * q));
            }
        }
        var orb = Orb(b);
        float side = Math.Clamp((orb.X - cx) / (b.W * 0.35f), -1, 1);
        // By day the light is high; at dawn and dusk it comes in under the clouds and lights their bellies.
        var light = Vector3.Normalize(b.Mood is SkyMood.Dusk or SkyMood.Dawn ? new Vector3(side, 0.55f, 0.35f) : new Vector3(side * 0.7f, -0.75f, 0.55f));
        // The box is the balls' own, so no side is sliced; a heap too tall for its place is let down until its crown shows.
        float crown = balls.Min(m => m.Y - m.R) - 4, drop = Math.Max(0, 2 - crown);
        for (int i = 0; i < balls.Count; i++) balls[i] = balls[i] with { Y = balls[i].Y + drop };
        baseY += drop;
        int x0 = (int)balls.Min(m => m.X - m.R) - 4, x1 = (int)balls.Max(m => m.X + m.R) + 4, y0 = Math.Max(0, (int)(crown + drop)), y1 = Math.Min(b.H - 1, (int)(baseY + 3));
        int seed = rng.Next(1000);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                // The edge is roughed by noise so no ball shows as a circle.
                float wx = x + (Noise(x / 5f, y / 5f, 4096, seed) - 0.5f) * 5, wy = y + (Noise(x / 5f, y / 5f, 4096, seed + 1) - 0.5f) * 5;
                float floor = baseY + (Noise(x / 14f, 0, 4096, seed + 2) - 0.5f) * 4;
                if (wy > floor) continue;
                float top = float.MinValue;
                Vector3 normal = default;
                foreach (var m in balls)
                {
                    float dx = wx - m.X, dy = wy - m.Y, d2 = dx * dx + dy * dy;
                    if (d2 >= m.R * m.R) continue;
                    float h = MathF.Sqrt(m.R * m.R - d2);
                    if (h + m.Z <= top) continue;
                    top = h + m.Z;
                    normal = new Vector3(dx, dy, h) / m.R;
                }
                if (top == float.MinValue) continue;
                float lit = Vector3.Dot(normal, light) * 0.65f + 0.35f;
                float sink = Math.Clamp((wy - (floor - tall * 0.8f)) / (tall * 0.8f), 0, 1); // the belly lies in its own shade
                lit += b.Mood is SkyMood.Dusk or SkyMood.Dawn ? sink * 0.4f - 0.15f : -sink * 0.55f + 0.12f;
                lit += (Noise(x / 11f, y / 9f, 4096, seed + 3) - 0.5f) * 0.18f;
                // The four tones run into one another over short, clean steps.
                var c = lit > 0.4f ? Color.Lerp(tones[1], tones[0], Soft((lit - 0.58f) / 0.16f))
                    : lit > 0.14f ? Color.Lerp(tones[2], tones[1], Soft((lit - 0.32f) / 0.16f)) : Color.Lerp(tones[3], tones[2], Soft((lit - 0.06f) / 0.16f));
                px[y * b.W + (x % b.W + b.W) % b.W] = c;
            }
    }

    /// The northern lights, `w` x `h`, at time `t`: curtains of rays hung from a wandering hem.
    public static void Aurora(Color[] px, int w, int h, float t, int seed, Vector2 moon)
    {
        Array.Clear(px);
        for (int curtain = 0; curtain < 2; curtain++)
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)w;
                float hem = h * (0.52f - curtain * 0.17f + 0.13f * MathF.Sin(u * 7 + t * 0.11f + curtain * 2) + 0.06f * MathF.Sin(u * 19 - t * 0.17f));
                float strength = Noise(u * 7 + t * 0.06f, curtain * 3, 4096, seed) * 1.5f - 0.35f;
                float ray = 0.45f + 0.55f * Noise(x / 3.5f - t * 0.6f, curtain, 4096, seed + 9);
                float tall = h * (0.2f + 0.35f * Noise(x / 11f + t * 0.2f, curtain, 4096, seed + 4));
                if (strength <= 0) continue;
                for (int y = Math.Max(0, (int)(hem - tall)); y < Math.Min(h, hem + 3); y++)
                {
                    float up = (hem - y) / tall;
                    float a = up < 0 ? 0.35f : (1 - up) * (1 - up);
                    float clear = Math.Clamp(Vector2.Distance(new Vector2(x, y), moon) / (h * 0.22f) - 0.5f, 0, 1); // the moon shows through
                    a = MathF.Floor(a * strength * ray * clear * 7 + Dither(x, y)) / 7;
                    if (a <= 0) continue;
                    var c = up < 0.35f ? Color.Lerp(new Color(110, 255, 170), new Color(50, 200, 190), up / 0.35f) : Color.Lerp(new Color(50, 200, 190), new Color(150, 80, 200), (up - 0.35f) * 2);
                    var old = px[y * w + x];
                    var add = c * Math.Min(0.75f, a * (curtain == 0 ? 0.8f : 0.5f));
                    px[y * w + x] = new Color(Math.Min(255, old.R + add.R), Math.Min(255, old.G + add.G), Math.Min(255, old.B + add.B), Math.Min(255, old.A + add.A / 2));
                }
            }
    }

    /// A ragged puff of smoke, `n` square, white: lit above, grey below, its edge eaten by noise.
    public static Color[] Puff(int n, int seed)
    {
        var px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                var p = new Vector2((x + 0.5f) / n * 2 - 1, (y + 0.5f) / n * 2 - 1);
                float d = p.Length() + (Noise(x * 5f / n, y * 5f / n, 64, seed) - 0.5f) * 0.85f;
                if (d > 0.85f) continue;
                float shade = p.Y + p.X * 0.4f + (Dither(x, y) - 0.5f) * 0.4f;
                var c = shade < -0.25f ? Color.White : shade < 0.35f ? new Color(222, 222, 228) : new Color(184, 184, 198);
                px[y * n + x] = c * (d > 0.62f ? 0.6f : 1);
            }
        return px;
    }
}
