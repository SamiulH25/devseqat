using System.Globalization;
using Microsoft.Xna.Framework;

namespace Ironfield;

/// The shapes a banner's layers are cut from (docs/pre-demo/BANNERS.md): Data/banners.txt, the wavy, toothed and stepped
/// ordinaries made here, the letters of the game's font, and the plain heraldry's charges and divisions (`em.`, `div.`).
/// Headless. A shape answers, for a point of its 1 x 1 box, 0 (nothing), 1 (first colour) or 2 (second).
public static class BannerShapes
{
    public sealed class Shape
    {
        public string Id = "", Family = "";
        internal List<Op> Ops = new();
        internal Func<float, float, int>? At;
        public bool Field => Family == "field";
        public string Name => Id.Replace('_', ' ').ToUpperInvariant();
        public int Sample(float u, float v)
        {
            if (u < 0 || v < 0 || u >= 1 || v >= 1) return 0;
            if (At != null) return At(u, v);
            int c = 0;
            float x = u * 100, y = v * 100;
            foreach (var o in Ops)
                if (o.Hit(x, y) || o.Mirror && o.Hit(100 - x, y)) c = o.Colour;
            return c;
        }
    }

    internal sealed class Op
    {
        public char Kind;
        public int Colour = 1;
        public bool Mirror;
        public float[] N = Array.Empty<float>();
        float x0, y0, x1, y1;

        public void Bound()
        {
            if (Kind is 'p' or 'l')
            {
                float w = Kind == 'l' ? N[^1] / 2 : 0;
                x0 = y0 = float.MaxValue; x1 = y1 = float.MinValue;
                for (int i = 0; i + 1 < N.Length; i += 2) { x0 = MathF.Min(x0, N[i] - w); x1 = MathF.Max(x1, N[i] + w); y0 = MathF.Min(y0, N[i + 1] - w); y1 = MathF.Max(y1, N[i + 1] + w); }
            }
            else { x0 = y0 = -1000; x1 = y1 = 1000; }
        }

        public bool Hit(float x, float y)
        {
            if (x < x0 || x > x1 || y < y0 || y > y1) return false;
            var n = N;
            switch (Kind)
            {
                case 'r': return x >= n[0] && y >= n[1] && x < n[0] + n[2] && y < n[1] + n[3];
                case 'c': return (x - n[0]) * (x - n[0]) + (y - n[1]) * (y - n[1]) <= n[2] * n[2];
                case 'e':
                {
                    float a = -MathHelper.ToRadians(n[4]), dx = x - n[0], dy = y - n[1];
                    float ex = (dx * MathF.Cos(a) - dy * MathF.Sin(a)) / n[2], ey = (dx * MathF.Sin(a) + dy * MathF.Cos(a)) / n[3];
                    return ex * ex + ey * ey <= 1;
                }
                case 'a':
                {
                    float dx = x - n[0], dy = y - n[1], r = MathF.Sqrt(dx * dx + dy * dy);
                    if (MathF.Abs(r - n[2]) > n[3] / 2) return false;
                    if (n[5] - n[4] >= 360) return true;
                    float a = MathHelper.ToDegrees(MathF.Atan2(dy, dx));
                    while (a < n[4]) a += 360;
                    return a <= n[5];
                }
                case 's':
                {
                    float dx = x - n[0], dy = y - n[1], r = MathF.Sqrt(dx * dx + dy * dy);
                    float step = MathF.Tau / n[4], a = MathF.Atan2(dx, -dy) - MathHelper.ToRadians(n[5]);
                    a -= MathF.Floor(a / step) * step;
                    if (a > step / 2) a = step - a;
                    // The edge from the point (angle 0, radius outer) to the notch (half a step, radius inner).
                    float h = step / 2, px = n[2], qx = n[3] * MathF.Cos(h), qy = n[3] * MathF.Sin(h), tx = r * MathF.Cos(a), ty = r * MathF.Sin(a);
                    return (qx - px) * ty - qy * (tx - px) >= 0;
                }
                case 'l':
                {
                    float w2 = n[^1] * n[^1] / 4;
                    for (int i = 0; i + 4 < n.Length; i += 2)
                    {
                        float ax = n[i], ay = n[i + 1], bx = n[i + 2] - ax, by = n[i + 3] - ay, len = bx * bx + by * by;
                        float t = len < 1e-4f ? 0 : Math.Clamp(((x - ax) * bx + (y - ay) * by) / len, 0, 1);
                        float dx = x - ax - bx * t, dy = y - ay - by * t;
                        if (dx * dx + dy * dy <= w2) return true;
                    }
                    return false;
                }
                case 'p':
                {
                    bool inside = false;
                    for (int i = 0, j = n.Length - 2; i < n.Length; j = i, i += 2)
                        if (n[i + 1] > y != n[j + 1] > y && x < (n[j] - n[i]) * (y - n[i + 1]) / (n[j + 1] - n[i + 1]) + n[i]) inside = !inside;
                    return inside;
                }
            }
            return false;
        }
    }

    static readonly Dictionary<string, Shape> all = new();
    static readonly List<Shape> list = new();
    static bool loaded;

    /// Every shape to pick from, in the file's order (the old charges and divisions are not among them).
    public static IReadOnlyList<Shape> All { get { Load(); return list; } }
    public static bool Has(string? id) { Load(); return id != null && all.ContainsKey(id); }
    public static Shape? Get(string id) { Load(); return all.GetValueOrDefault(id); }
    public static readonly (string Id, string Name)[] Families =
    {
        ("field", "FIELDS"), ("beast", "BEASTS"), ("arms", "ARMS"), ("hall", "CROWNS AND HALLS"), ("sky", "SKY"), ("plant", "GROWING THINGS"),
        ("bone", "BONE AND BLOOD"), ("sign", "SIGNS"), ("piece", "PIECES"), ("letter", "LETTERS"),
    };

    static void Load()
    {
        if (loaded) return;
        lock (all)
        {
            if (loaded) return;
            foreach (var dir in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
            {
                var path = Path.Combine(dir, "Data", "banners.txt");
                if (!File.Exists(path)) continue;
                foreach (var raw in File.ReadLines(path))
                {
                    var line = raw.Trim();
                    if (line.Length == 0 || line[0] == '#') continue;
                    int sp = line.IndexOf(' '), co = line.IndexOf(':');
                    Add(Parse(line[(sp + 1)..co], line[..sp], line[(co + 1)..]));
                }
                break;
            }
            Ordinaries();
            foreach (char c in "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789")
            {
                char ch = c;
                Add(new Shape { Id = "letter_" + char.ToLowerInvariant(ch), Family = "letter", At = (u, v) => { int col = (int)MathF.Floor(u * 7 - 1), row = (int)(v * 7); return col is >= 0 and < 5 && PixelFont.Lit(ch, col, row) ? 1 : 0; } });
            }
            foreach (var e in Enum.GetValues<Emblem>()) { var em = e; all["em." + e] = new Shape { Id = "em." + e, Family = "field", At = (u, v) => Style.OnCharge(em, u, v) ? 1 : 0 }; }
            foreach (var e in Enum.GetValues<BannerDivision>()) { var dv = e; all["div." + e] = new Shape { Id = "div." + e, Family = "field", At = (u, v) => Style.OnDivision(dv, u, v) ? 1 : 0 }; }
            loaded = true;
        }
    }

    static void Add(Shape s) { if (all.TryAdd(s.Id, s)) list.Add(s); else throw new InvalidDataException("banner shape twice: " + s.Id); }

    /// The bars across, down and aslant with every kind of edge, and the all-over patterns.
    static void Ordinaries()
    {
        (string Id, Func<float, float> Edge)[] edges =
        {
            ("", _ => 0),
            ("_wavy", t => 0.045f * MathF.Sin(t * MathF.Tau * 4)),
            ("_toothed", t => 0.1f * MathF.Abs(t * 7 - MathF.Floor(t * 7) - 0.5f) - 0.025f),
            ("_stepped", t => t * 5 - MathF.Floor(t * 5) < 0.5f ? 0.05f : -0.03f),
            ("_clouded", t => 0.09f * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow((t * 5 - MathF.Floor(t * 5)) * 2 - 1, 2))) - 0.04f),
        };
        foreach (var (id, edge) in edges)
        {
            void F(string name, Func<float, float, bool> on) => Add(new Shape { Id = name + id, Family = "field", At = (u, v) => on(u, v) ? 1 : 0 });
            F("fess", (u, v) => v > 0.36f + edge(u) && v < 0.64f + edge(u + 0.1f));
            F("pale", (u, v) => u > 0.36f + edge(v) && u < 0.64f + edge(v + 0.1f));
            F("chief", (u, v) => v < 0.32f + edge(u));
            F("base", (u, v) => v > 0.70f - edge(u));
            F("half_down", (u, v) => u > 0.5f + edge(v));
            if (id == "") continue;
            F("bend", (u, v) => MathF.Abs(u - v + edge((u + v) / 2)) < 0.15f);
            F("bordure", (u, v) => MathF.Min(MathF.Min(u, 1 - u), MathF.Min(v, 1 - v)) < 0.1f + edge(MathF.Abs(u - 0.5f) > MathF.Abs(v - 0.5f) ? v : u));
        }
        void P(string name, Func<float, float, int> at) => Add(new Shape { Id = name, Family = "field", At = at });
        static float Fr(float x) => x - MathF.Floor(x);
        P("paly", (u, v) => (int)(u * 6) % 2);
        P("barry", (u, v) => (int)(v * 6) % 2);
        P("pinstripe", (u, v) => Fr(u * 9) < 0.22f ? 1 : 0);
        P("bendy", (u, v) => Fr((u + v) * 3) < 0.5f ? 1 : 0);
        P("barry_wavy", (u, v) => Fr(v * 4 + 0.16f * MathF.Sin(u * MathF.Tau * 3)) < 0.5f ? 1 : 0);
        P("zigzag", (u, v) => Fr(v * 4 + MathF.Abs(Fr(u * 4) - 0.5f)) < 0.5f ? 1 : 0);
        P("checky", (u, v) => ((int)(u * 6) + (int)(v * 6)) % 2);
        P("lozengy", (u, v) => ((int)MathF.Floor((u + v) * 5) + (int)MathF.Floor((u - v) * 5)) % 2 == 0 ? 1 : 0);
        P("fusily", (u, v) => ((int)MathF.Floor(u * 4 + v * 2) + (int)MathF.Floor(u * 4 - v * 2)) % 2 == 0 ? 1 : 0);
        P("triangles", (u, v) => Fr(u * 5 + (int)(v * 5) % 2 * 0.5f) is var x && MathF.Abs(x - 0.5f) * 2 < Fr(v * 5) ? 1 : 0);
        P("scale_mail", (u, v) => { float x = Fr(u * 5 + (int)(v * 7) % 2 * 0.5f) - 0.5f, y = Fr(v * 7); return MathF.Abs(MathF.Sqrt(x * x * 2.4f + y * y) - 0.82f) < 0.17f ? 1 : 0; });
        P("fur", (u, v) => { float x = Fr(u * 5 + (int)(v * 5) % 2 * 0.5f) - 0.5f, y = Fr(v * 5); return y > 0.28f && y < 0.95f && MathF.Abs(x) < (y - 0.22f) * 0.28f || y is > 0.06f and < 0.24f && MathF.Abs(x) < 0.07f ? 1 : 0; });
        P("bells", (u, v) => { float y = Fr(v * 5), x = MathF.Abs(Fr(u * 5) - 0.5f); return x < 0.16f + (y > 0.55f ? 0.26f : y > 0.4f ? (y - 0.4f) * 1.5f : 0) ? 1 : 0; });
        P("drops", (u, v) => { float x = Fr(u * 5 + (int)(v * 5) % 2 * 0.5f) - 0.5f, y = Fr(v * 5) - 0.6f; return x * x + y * y < 0.045f || y is < 0 and > -0.45f && MathF.Abs(x) < 0.2f * (y + 0.45f) / 0.45f ? 1 : 0; });
        P("dots", (u, v) => { float x = Fr(u * 5 + (int)(v * 5) % 2 * 0.5f) - 0.5f, y = Fr(v * 5) - 0.5f; return x * x + y * y < 0.07f ? 1 : 0; });
        P("lattice", (u, v) => Fr((u + v) * 4) < 0.2f || Fr((u - v) * 4 + 8) < 0.2f ? 1 : 0);
        P("grid", (u, v) => Fr(u * 5) < 0.2f || Fr(v * 5) < 0.2f ? 1 : 0);
        P("bricks", (u, v) => Fr(v * 6) < 0.22f || Fr(u * 4 + (int)(v * 6) % 2 * 0.5f) < 0.13f ? 1 : 0);
        P("plaid", (u, v) => { bool a = Fr(u * 3) < 0.4f, b = Fr(v * 3) < 0.4f; return a && b ? 1 : a || b ? ((int)(u * 64) + (int)(v * 64)) % 2 : Fr(u * 3 - 0.65f) < 0.08f || Fr(v * 3 - 0.65f) < 0.08f ? 2 : 0; });
        P("key_band", (u, v) => { float x = Fr(u * 4) * 8, y = v * 24 - 8; if (y < 0 || y >= 8) return 0; return y < 1 || y >= 7 || x < 1 && y < 6 || x is >= 4 and < 5 && y >= 2 || x is >= 2 and < 5 && y is >= 2 and < 3 ? 1 : 0; });
        P("fade_down", (u, v) => Bayer(u, v) < v ? 1 : 0);
        P("fade_up", (u, v) => Bayer(u, v) < 1 - v ? 1 : 0);
        P("fade_across", (u, v) => Bayer(u, v) < u ? 1 : 0);
        P("fade_round", (u, v) => Bayer(u, v) < 2 * MathF.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f)) ? 1 : 0);
        P("spiral_field", (u, v) => Fr(MathF.Atan2(v - 0.5f, u - 0.5f) / MathF.Tau * 4 + MathF.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f)) * 3) < 0.5f ? 1 : 0);
        P("rings_field", (u, v) => Fr(MathF.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f)) * 6) < 0.5f ? 1 : 0);
        P("gyronny12", (u, v) => Fr(MathF.Atan2(v - 0.5f, u - 0.5f) / MathF.Tau * 6) < 0.5f ? 1 : 0);
    }

    static readonly int[] B4 = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    static float Bayer(float u, float v) => (B4[(int)(v * 64) % 4 * 4 + (int)(u * 64) % 4] + 0.5f) / 16;
    public static float Bayer(int x, int y) => (B4[(y & 3) * 4 + (x & 3)] + 0.5f) / 16;

    static Shape Parse(string id, string family, string text)
    {
        var s = new Shape { Id = id, Family = family };
        foreach (var part in text.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var op = new Op();
            int i = 0;
            for (; i < part.Length && part[i] != ' '; i++)
                switch (part[i])
                {
                    case '2': op.Colour = 2; break;
                    case '-': op.Colour = 0; break;
                    case 'm': op.Mirror = true; break;
                    default: op.Kind = part[i]; break;
                }
            op.N = part[i..].Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray();
            int need = op.Kind switch { 'r' => 4, 'c' => 3, 'e' => 5, 'a' => 6, 's' => 6, 'p' or 'q' => 6, 'l' => 5, _ => int.MaxValue };
            bool exact = op.Kind is 'r' or 'c' or 'e' or 'a' or 's';
            if (exact ? op.N.Length != need : op.N.Length < need || op.N.Length % 2 != (op.Kind == 'l' ? 1 : 0))
                throw new InvalidDataException($"banner shape {id}: \"{part}\" has {op.N.Length} numbers");
            if (op.Kind == 'q') { op.Kind = 'p'; op.N = Smooth(op.N); }
            op.Bound();
            s.Ops.Add(op);
        }
        return s;
    }

    /// A closed curve through the points (Catmull-Rom), as a polygon.
    static float[] Smooth(float[] p)
    {
        int n = p.Length / 2;
        var o = new List<float>(n * 12);
        for (int i = 0; i < n; i++)
            for (int k = 0; k < 6; k++)
            {
                float t = k / 6f, t2 = t * t, t3 = t2 * t;
                float C(int c)
                {
                    float a = p[(i + n - 1) % n * 2 + c], b = p[i * 2 + c], d = p[(i + 1) % n * 2 + c], e = p[(i + 2) % n * 2 + c];
                    return 0.5f * (2 * b + (d - a) * t + (2 * a - 5 * b + 4 * d - e) * t2 + (3 * b - a - 3 * d + e) * t3);
                }
                o.Add(C(0)); o.Add(C(1));
            }
        return o.ToArray();
    }
}
