using Microsoft.Xna.Framework;

namespace Ironfield;

/// Generic item icons for the menus (`icon.<kind>/n`, painted into Data/sprites/neutral/): one picture a kind of piece
/// (sword, greatsword, mace, kettle helm, chestplate...), chosen by `Ui.IconKind`. The piece itself is seen in 3D on hover.
/// Painted large (38 px) from lit shapes: rods round across, blades with a ridge and bevelled edges, domes and plates,
/// so each reads by its silhouette first. Weapons lie hilt low left, point high right.
public sealed partial class SpriteSheet
{
    const int IconSize = 38;

    void IconSprites()
    {
        var steel = new Mat(Style.Steel, Pattern.Plate);
        var iron = new Mat(Color.Lerp(Style.Steel, Style.Iron, 0.55f), Pattern.Plate);
        var dark = new Mat(Style.Iron);
        var mail = new Mat(Color.Lerp(Style.Steel, Style.Iron, 0.3f), Pattern.Mail);
        var wood = new Mat(Style.Wood);
        var oak = new Mat(new Color(112, 74, 44));
        var leather = new Mat(Style.Leather);
        var strap = new Mat(Color.Lerp(Style.Leather, Color.Black, 0.35f));
        var brass = new Mat(Style.Brass);
        var linen = new Mat(Style.Linen, Pattern.Quilt);
        var red = new Mat(new Color(156, 44, 40));
        var blue = new Mat(new Color(54, 82, 142));
        var gold = new Mat(new Color(222, 180, 72));
        var bay = new Mat(new Color(140, 88, 52));
        var mane = new Mat(new Color(54, 38, 28));
        var boar = new Mat(new Color(96, 70, 56), Pattern.Hair);
        var bear = new Mat(new Color(110, 76, 50), Pattern.Hair);
        var snout = new Mat(new Color(176, 130, 112));
        var muzzle = new Mat(new Color(160, 124, 90));
        var bone = new Mat(new Color(236, 226, 200));
        var skin = new Mat(new Color(206, 156, 120));
        var ink = Mat.Flat(new Color(22, 16, 20));

        Canvas New() => new(IconSize, IconSize);

        // A straight piece from a to b, `r0` thick at a and `r1` at b: round across (a haft, a grip, a guard).
        void Rod(Canvas c, Vector2 a, Vector2 b, float r0, float r1, Mat m, float bias = 0) =>
            Along(c, a, b, t => MathHelper.Lerp(r0, r1, t), (s, _) => new Vector3(Across(a, b) * s * 0.9f, MathF.Sqrt(MathF.Max(0.05f, 1 - s * s * 0.81f))), m, bias);

        // A blade from a to b, `w` wide, tapering to a point over its last `tip` pixels: two flats meeting at a ridge, a bright
        // bevel along each edge.
        void Blade(Canvas c, Vector2 a, Vector2 b, float w, float tip, Mat m)
        {
            float len = Vector2.Distance(a, b);
            Along(c, a, b, t => w * MathF.Min(1, (1 - t) * len / tip),
                (s, _) => MathF.Abs(s) > 0.72f ? new Vector3(Across(a, b) * MathF.Sign(s) * 0.85f, 0.5f) : new Vector3(Across(a, b) * MathF.Sign(s) * 0.38f, 0.92f), m);
        }

        // Every pixel within half-width hw(t) of the segment a-b (t from 0 at a to 1 at b), lit by normal(s, t), s = -1..1 across.
        void Along(Canvas c, Vector2 a, Vector2 b, Func<float, float> hw, Func<float, float, Vector3> normal, Mat m, float bias = 0)
        {
            var d = b - a; float len = d.Length(); d /= len;
            var n = new Vector2(-d.Y, d.X);
            c.Fill((x, y) =>
            {
                var p = new Vector2(x, y) - a; float t = Vector2.Dot(p, d) / len, h = hw(Math.Clamp(t, 0, 1));
                return t >= 0 && t <= 1 && h > 0 && MathF.Abs(Vector2.Dot(p, n)) <= h;
            }, (x, y) =>
            {
                var p = new Vector2(x, y) - a; float t = Math.Clamp(Vector2.Dot(p, d) / len, 0, 1);
                return normal(Math.Clamp(Vector2.Dot(p, n) / MathF.Max(0.01f, hw(t)), -1, 1), t);
            }, m, bias);
        }

        static Vector2 Across(Vector2 a, Vector2 b) { var d = Vector2.Normalize(b - a); return new Vector2(-d.Y, d.X); }

        // A polygon in a frame at `o`: u along `d`, v across it; flat, tipped toward `tilt`, with a bright bevel `bevel` px wide.
        void Poly(Canvas c, Vector2 o, Vector2 d, Vector2[] pts, Mat m, Vector2 tilt = default, float bevel = 0, float bias = 0)
        {
            d = Vector2.Normalize(d); var n = new Vector2(-d.Y, d.X);
            var w = pts.Select(p => o + d * p.X + n * p.Y).ToArray();
            c.Fill((x, y) => Inside(w, new Vector2(x, y)), (x, y) =>
            {
                var p = new Vector2(x, y);
                if (bevel > 0 && EdgeDist(w, p, out var outward) < bevel) return new Vector3(outward * 0.75f, 0.65f);
                return new Vector3(tilt, 1);
            }, m, bias);
        }

        static bool Inside(Vector2[] w, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = w.Length - 1; i < w.Length; j = i++)
                if ((w[i].Y > p.Y) != (w[j].Y > p.Y) && p.X < (w[j].X - w[i].X) * (p.Y - w[i].Y) / (w[j].Y - w[i].Y) + w[i].X) inside = !inside;
            return inside;
        }

        static float EdgeDist(Vector2[] w, Vector2 p, out Vector2 outward)
        {
            float best = float.MaxValue; outward = Vector2.Zero;
            for (int i = 0, j = w.Length - 1; i < w.Length; j = i++)
            {
                var e = w[i] - w[j]; float t = Math.Clamp(Vector2.Dot(p - w[j], e) / e.LengthSquared(), 0, 1);
                var q = w[j] + e * t; float dd = Vector2.Distance(p, q);
                if (dd < best) { best = dd; outward = dd > 1e-3f ? Vector2.Normalize(q - p) : Vector2.Zero; }
            }
            return best;
        }

        // An ellipse turned by `ang`, lit as a dome.
        void Oval(Canvas c, Vector2 o, float rx, float ry, float ang, Mat m, float bias = 0)
        {
            var d = new Vector2(MathF.Cos(ang), MathF.Sin(ang)); var n = new Vector2(-d.Y, d.X);
            c.Fill((x, y) => { var p = new Vector2(x, y) - o; float u = Vector2.Dot(p, d) / rx, v = Vector2.Dot(p, n) / ry; return u * u + v * v <= 1; },
                (x, y) =>
                {
                    var p = new Vector2(x, y) - o; float u = Vector2.Dot(p, d) / rx * 0.85f, v = Vector2.Dot(p, n) / ry * 0.85f;
                    var s = d * u + n * v;
                    return new Vector3(s, MathF.Sqrt(MathF.Max(0.05f, 1 - u * u - v * v)));
                }, m, bias);
        }

        // A band of a circle: radius r, hw thick, between angles a0 and a1 (radians, 0 = right, y down), lit round across.
        void Arc(Canvas c, Vector2 o, float r, float hw, float a0, float a1, Mat m, float bias = 0) =>
            c.Fill((x, y) =>
            {
                var p = new Vector2(x, y) - o; float a = MathF.Atan2(p.Y, p.X);
                return MathF.Abs(p.Length() - r) <= hw && a >= a0 && a <= a1;
            }, (x, y) =>
            {
                var p = new Vector2(x, y) - o; float s = (p.Length() - r) / hw;
                return new Vector3(Vector2.Normalize(p) * s * 0.85f, MathF.Sqrt(MathF.Max(0.05f, 1 - s * s * 0.7f)));
            }, m, bias);

        Vector2 V(float x, float y) => new(x, y);

        // ---------------- weapons ----------------
        void Hilt(Canvas c, Vector2 at, Vector2 dir, float guard, float grip)
        {
            dir = Vector2.Normalize(dir); var n = new Vector2(-dir.Y, dir.X);
            Rod(c, at, at - dir * grip, 1.7f, 1.7f, leather);
            for (float k = 2; k < grip - 1; k += 2.5f) Rod(c, at - dir * k, at - dir * (k + 0.8f), 1.8f, 1.8f, strap);   // the wrap
            Oval(c, at - dir * (grip + 1.6f), 2.6f, 2.6f, 0, brass);                                                       // pommel
            Rod(c, at - n * guard, at + n * guard, 1.6f, 1.6f, brass);                                                      // crossguard
            Oval(c, at - n * guard, 1.8f, 1.8f, 0, brass); Oval(c, at + n * guard, 1.8f, 1.8f, 0, brass);
        }
        {
            var c = New(); Blade(c, V(12, 26), V(35, 3), 2.6f, 6, steel); Hilt(c, V(12, 26), V(1, -1), 5.5f, 6.5f);
            Add("icon.sword/n", c);
        }
        {
            var c = New(); Blade(c, V(11, 27), V(37, 1), 3.3f, 7, steel); Rod(c, V(13.5f, 24.5f), V(16, 22), 2.2f, 2.2f, leather);  // ricasso wrap
            Hilt(c, V(11, 27), V(1, -1), 7, 8.5f);
            Add("icon.greatsword/n", c);
        }
        {
            var c = New(); Blade(c, V(16, 22), V(32, 6), 2.8f, 7, steel); Hilt(c, V(16, 22), V(1, -1), 3.6f, 5);
            Add("icon.dagger/n", c);
        }
        // An axe's head on the haft at `top`: the haft runs along `d` (toward its top); the bit flares out to the right of it.
        void AxeHead(Canvas c, Vector2 top, Vector2 d, float reach, float flare, float neck)
        {
            Poly(c, top, d, new[] { V(-neck, -1), V(neck, -1), V(flare, reach * 0.55f), V(flare * 0.95f, reach), V(-flare * 0.95f, reach), V(-flare, reach * 0.55f) },
                steel, new Vector2(-0.25f, -0.3f), 1.6f);
            Poly(c, top, d, new[] { V(-neck - 0.5f, -2.5f), V(neck + 0.5f, -2.5f), V(neck + 0.5f, 2.5f), V(-neck - 0.5f, 2.5f) }, dark, new Vector2(-0.2f, -0.2f));  // the eye
        }
        {
            var c = New(); var d = Vector2.Normalize(V(0.62f, -0.78f));
            Rod(c, V(8, 36), V(24, 6), 1.8f, 1.6f, wood); AxeHead(c, V(23, 8), d, 11, 6.5f, 2.5f);
            Add("icon.axe/n", c);
        }
        {
            var c = New(); var d = Vector2.Normalize(V(0.62f, -0.78f));
            Rod(c, V(4, 37), V(24, 4), 2, 1.8f, oak); Rod(c, V(5, 35), V(8, 31), 2.3f, 2.3f, strap);
            AxeHead(c, V(22, 7), d, 14, 9.5f, 3);
            Add("icon.greataxe/n", c);
        }
        {
            var c = New(); Rod(c, V(7, 35), V(23, 13), 1.8f, 1.6f, wood); Rod(c, V(7, 35), V(10, 31), 2.2f, 2.2f, strap);
            var o = V(26, 10);
            for (int k = 0; k < 6; k++)
            {
                float a = k * MathF.PI / 3 + 0.3f; var e = o + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 7.5f;
                Blade(c, o, e, 2.6f, 4, iron);   // the flanges
            }
            Oval(c, o, 5, 5, 0, steel);
            Oval(c, o + V(-1.2f, -1.2f), 1.4f, 1.4f, 0, steel, 0.4f);
            Add("icon.mace/n", c);
        }
        {
            var c = New(); var d = Vector2.Normalize(V(0.6f, -0.8f)); var n = new Vector2(-d.Y, d.X);
            Rod(c, V(5, 37), V(25, 8), 1.9f, 1.7f, oak); Rod(c, V(5, 37), V(8, 33), 2.3f, 2.3f, strap);
            var o = V(25, 8);
            Poly(c, o, n, new[] { V(-11, -4.5f), V(11, -4.5f), V(11, 4.5f), V(-11, 4.5f) }, iron, new Vector2(-0.35f, -0.35f), 1.6f);   // the great head
            Poly(c, o, n, new[] { V(-12.5f, -5.5f), V(-10.5f, -5.5f), V(-10.5f, 5.5f), V(-12.5f, 5.5f) }, steel, new Vector2(-0.6f, -0.2f));
            Poly(c, o, n, new[] { V(10.5f, -5.5f), V(12.5f, -5.5f), V(12.5f, 5.5f), V(10.5f, 5.5f) }, steel, new Vector2(0.3f, 0.3f));
            Add("icon.maul/n", c);
        }
        {
            var c = New(); Rod(c, V(2, 37), V(26, 13), 1.5f, 1.5f, wood);
            Rod(c, V(24, 15), V(28, 11), 2.1f, 1.8f, dark);     // socket
            Along(c, V(27, 12), V(37, 1), t => 4 * MathF.Sin(MathF.PI * MathF.Pow(t, 0.7f)), (s, _) => new Vector3(Across(V(27, 12), V(37, 1)) * MathF.Sign(s) * 0.45f, 0.9f), steel);   // leaf head
            Add("icon.spear/n", c);
        }
        {
            var c = New(); var d = Vector2.Normalize(V(1, -1));
            Rod(c, V(2, 37), V(28, 11), 1.6f, 1.6f, wood);
            Blade(c, V(27, 12), V(37, 2), 2, 4, steel);                                                    // spike
            Poly(c, V(25, 14), d, new[] { V(-4, 1), V(5, 1), V(7, 10), V(-6, 10) }, steel, new Vector2(-0.3f, -0.3f), 1.5f);   // the axe blade
            Poly(c, V(25, 14), d, new[] { V(-2, -1), V(2, -1), V(-3, -7) }, iron, new Vector2(-0.3f, -0.3f));               // the back hook
            Add("icon.polearm/n", c);
        }
        {
            var c = New(); Rod(c, V(2, 37), V(37, 2), 3.4f, 0.6f, wood);
            for (float t = 0.45f; t < 0.85f; t += 0.13f) Rod(c, Vector2.Lerp(V(2, 37), V(37, 2), t), Vector2.Lerp(V(2, 37), V(37, 2), t + 0.05f), 3.6f * (1 - t) + 0.7f, 3.6f * (1 - t) + 0.6f, red);
            Oval(c, V(11, 28), 1.8f, 6, -MathF.PI / 4, steel);                                       // vamplate, a disc round the lance
            Rod(c, V(3, 36), V(7, 32), 2.4f, 2.4f, strap);
            Add("icon.lance/n", c);
        }
        {
            var c = New();
            Arc(c, V(2, 19), 24, 1.9f, -0.95f, 0.95f, wood);
            var top = V(2, 19) + 24 * new Vector2(MathF.Cos(-0.95f), MathF.Sin(-0.95f)); var bot = new Vector2(top.X, 38 - top.Y);
            Rod(c, top, bot, 0.5f, 0.5f, Mat.Flat(new Color(222, 210, 180)));                       // string
            Rod(c, V(25, 16.5f), V(25, 21.5f), 2.6f, 2.6f, leather);                                // grip
            Oval(c, top, 1.6f, 1.6f, 0, bone); Oval(c, bot, 1.6f, 1.6f, 0, bone);                   // horn nocks
            Add("icon.bow/n", c);
        }
        {
            var c = New();
            Rod(c, V(4, 35), V(26, 13), 2.8f, 2.2f, oak);                                            // stock
            Arc(c, V(13, 24), 17, 1.7f, -2.2f, -0.65f, steel);                                       // the steel prod, bowed forward
            var e0 = V(13, 24) + 17 * new Vector2(MathF.Cos(-2.2f), MathF.Sin(-2.2f));
            var e1 = V(13, 24) + 17 * new Vector2(MathF.Cos(-0.65f), MathF.Sin(-0.65f));
            var nut = V(17, 22);
            Rod(c, e0, nut, 0.5f, 0.5f, Mat.Flat(new Color(222, 210, 180))); Rod(c, e1, nut, 0.5f, 0.5f, Mat.Flat(new Color(222, 210, 180)));
            Oval(c, nut, 1.8f, 1.8f, 0, brass);
            Rod(c, V(9, 30), V(11, 35), 0.9f, 0.9f, dark);                                           // trigger
            Arc(c, V(29, 10), 3, 1, -2.5f, 0.9f, dark);                                              // stirrup
            Add("icon.crossbow/n", c);
        }
        {
            var c = New();
            foreach (var off in new[] { V(0, 0), V(6, 4) })
            {
                Rod(c, V(2, 31) + off, V(24, 9) + off, 1.3f, 1.3f, wood);
                Blade(c, V(23, 10) + off, V(32, 1) + off, 2.4f, 5, steel);
                Rod(c, V(3, 30) + off, V(6, 27) + off, 1.8f, 1.8f, red);                              // fletching tuft
            }
            Add("icon.javelin/n", c);
        }
        {
            var c = New(); Rod(c, V(5, 37), V(28, 9), 1.8f, 2.2f, oak);
            Rod(c, V(20, 19), V(22, 17), 2.5f, 2.5f, brass); Rod(c, V(11, 30), V(13, 28), 2.2f, 2.2f, brass);
            Oval(c, V(30, 7), 4.5f, 4.5f, 0, wood); Oval(c, V(30, 7), 2, 2, 0, gold, 0.2f);
            Add("icon.staff/n", c);
        }

        // ---------------- shields: all seen from the front, curved across ----------------
        void Field(Canvas c, Vector2[] outline, Mat face, Mat rim, float rimW)
        {
            float cx = outline.Average(p => p.X), half = outline.Max(p => p.X) - cx;
            c.Fill((x, y) => Inside(outline, V(x, y)), (x, y) =>
            {
                var p = V(x, y);
                if (EdgeDist(outline, p, out var o) < rimW) return new Vector3(o * 0.7f, 0.7f);
                float u = (x - cx) / half; return new Vector3(u * 0.55f, -0.15f, 1);
            }, face);
            for (int y = 0; y < IconSize; y++)
                for (int x = 0; x < IconSize; x++)
                    if (Inside(outline, V(x + 0.5f, y + 0.5f)) && EdgeDist(outline, V(x + 0.5f, y + 0.5f), out var o) < rimW)
                        c.Set(x, y, rim, 0.45f + Vector3.Dot(Vector3.Normalize(new Vector3(o * 0.7f, 0.7f)), Style.SpriteLight) * 0.5f);
        }
        Vector2[] Ring(Vector2 o, float rx, float ry, int n = 40) => Enumerable.Range(0, n).Select(i => o + new Vector2(MathF.Cos(i * MathF.Tau / n) * rx, MathF.Sin(i * MathF.Tau / n) * ry)).ToArray();
        {
            var c = New(); Field(c, Ring(V(19, 19), 17.5f, 17.5f), wood, iron, 2.2f);
            for (int k = -2; k <= 2; k++) c.Fill((x, y) => MathF.Abs(x - 19 - k * 6.5f) < 0.6f && (x - 19) * (x - 19) + (y - 19) * (y - 19) < 15 * 15, (_, _) => new Vector3(0.3f, 0, 1), strap);   // planks
            Oval(c, V(19, 19), 6.5f, 6.5f, 0, steel); Oval(c, V(17.5f, 17.5f), 2, 2, 0, steel, 0.4f);
            foreach (var a in new[] { 0.4f, 2.0f, 3.6f, 5.2f }) Oval(c, V(19, 19) + 12 * new Vector2(MathF.Cos(a), MathF.Sin(a)), 1.2f, 1.2f, 0, brass);
            Add("icon.shield_round/n", c);
        }
        {
            var c = New();
            var heater = new[] { V(3, 2), V(35, 2), V(35, 14), V(33, 22), V(28, 29), V(19, 36), V(10, 29), V(5, 22), V(3, 14) };
            Field(c, heater, blue, steel, 2);
            Poly(c, V(19, 19), V(1, 0), new[] { V(-14, -4), V(0, -11), V(14, -4), V(14, 0), V(0, -7), V(-14, 0) }, gold, new Vector2(0, -0.3f));   // a chevron
            Poly(c, V(19, 19), V(1, 0), new[] { V(-2.5f, 2), V(2.5f, 2), V(2.5f, 9), V(-2.5f, 9) }, gold, new Vector2(-0.2f, -0.2f));
            Add("icon.shield_heater/n", c);
        }
        {
            var c = New();
            var kite = Enumerable.Range(0, 13).Select(i => V(19 + MathF.Cos(MathF.PI + i * MathF.PI / 12) * 12, 12 + MathF.Sin(MathF.PI + i * MathF.PI / 12) * 10)).Concat(new[] { V(31, 14), V(19, 37), V(7, 14) }).ToArray();
            Field(c, kite, red, iron, 2);
            Poly(c, V(19, 4), V(0, 1), new[] { V(0, -1.3f), V(31, -1.3f), V(31, 1.3f), V(0, 1.3f) }, brass, new Vector2(-0.3f, 0));
            Poly(c, V(9, 13), V(1, 0), new[] { V(0, -1.3f), V(20, -1.3f), V(20, 1.3f), V(0, 1.3f) }, brass, new Vector2(0, -0.3f));
            Oval(c, V(19, 13), 3, 3, 0, steel);
            Add("icon.shield_kite/n", c);
        }
        {
            var c = New();
            Field(c, new[] { V(6, 4), V(19, 1), V(32, 4), V(32, 37), V(6, 37) }, wood, iron, 1.8f);
            Poly(c, V(19, 2), V(0, 1), new[] { V(0, -4), V(35, -4), V(35, 4), V(0, 4) }, blue, new Vector2(-0.4f, 0), 1.2f);   // the raised ridge
            Oval(c, V(19, 16), 3, 3, 0, gold);
            Add("icon.shield_pavise/n", c);
        }

        // ---------------- body armour: a coat from the front ----------------
        Vector2[] Torso(bool sleeves) => sleeves
            ? new[] { V(13, 3), V(25, 3), V(33, 6), V(37, 17), V(31, 19), V(29, 13), V(29, 36), V(9, 36), V(9, 13), V(7, 19), V(1, 17), V(5, 6) }
            : new[] { V(13, 3), V(25, 3), V(31, 7), V(30, 20), V(27, 33), V(11, 33), V(8, 20), V(7, 7) };
        void Coat(Canvas c, Vector2[] shape, Mat m, bool neck = true)
        {
            float cx = 19;
            c.Fill((x, y) => Inside(shape, V(x, y)), (x, y) =>
            {
                var p = V(x, y);
                if (EdgeDist(shape, p, out var o) < 1.2f) return new Vector3(o * 0.6f, 0.75f);
                float u = Math.Clamp((x - cx) / 10, -1, 1); return new Vector3(u * 0.55f, -0.1f, 1);
            }, m);
            if (neck) Oval(c, V(19, 3), 5, 3, 0, ink);
        }
        {
            var c = New(); Coat(c, Torso(true), linen);
            Poly(c, V(19, 4), V(0, 1), new[] { V(0, -6), V(4, 0), V(0, 6) }, linen, new Vector2(0, -0.4f), 1);    // collar
            Rod(c, V(19, 7), V(19, 35), 0.6f, 0.6f, Mat.Flat(Color.Lerp(Style.Linen, Color.Black, 0.35f)));
            foreach (var y in new[] { 11, 17, 23, 29 }) Oval(c, V(20.5f, y), 1, 1, 0, brass);
            Add("icon.body_cloth/n", c);
        }
        {
            var c = New(); Coat(c, Torso(true), leather);
            Rod(c, V(9, 26), V(29, 26), 1.8f, 1.8f, strap); Poly(c, V(19, 26), V(1, 0), new[] { V(-2.5f, -2.5f), V(2.5f, -2.5f), V(2.5f, 2.5f), V(-2.5f, 2.5f) }, brass, new Vector2(-0.3f, -0.3f));
            for (int y = 9; y < 24; y += 4) for (int x = 12; x <= 26; x += 4) Oval(c, V(x, y), 0.9f, 0.9f, 0, brass, 0.15f);
            Add("icon.body_leather/n", c);
        }
        {
            var c = New(); Coat(c, Torso(true), mail);
            Rod(c, V(9, 27), V(29, 27), 1.6f, 1.6f, leather); Oval(c, V(19, 27), 2, 2, 0, brass);
            Add("icon.body_mail/n", c);
        }
        {
            var c = New();
            Coat(c, new[] { V(12, 4), V(26, 4), V(30, 8), V(30, 22), V(27, 27), V(11, 27), V(8, 22), V(8, 8) }, steel);
            Rod(c, V(19, 7), V(19, 25), 0.7f, 0.7f, steel, 0.35f);                                       // the ridge
            Arc(c, V(19, 40), 18, 0.8f, -2.1f, -1.05f, dark);                                            // the plackart's line
            for (int k = 0; k < 3; k++)
                Poly(c, V(19, 28 + k * 3.2f), V(1, 0), new[] { V(-11 + k, -1.6f), V(11 - k, -1.6f), V(10.5f - k, 1.6f), V(-10.5f + k, 1.6f) }, iron, new Vector2(0, -0.35f), 0.8f);   // faulds
            Oval(c, V(6, 10), 5.5f, 4.5f, -0.4f, steel); Oval(c, V(32, 10), 5.5f, 4.5f, 0.4f, steel);    // pauldrons
            Arc(c, V(6, 10), 3.5f, 0.6f, -3.1f, 0, dark); Arc(c, V(32, 10), 3.5f, 0.6f, -3.1f, 0, dark);
            Oval(c, V(19, 4), 4.5f, 2.2f, 0, ink);
            Add("icon.body_plate/n", c);
        }

        // ---------------- helms, from the front ----------------
        {
            var c = New();
            var hood = new[] { V(19, 2), V(27, 4), V(31, 12), V(32, 22), V(35, 33), V(28, 37), V(10, 37), V(3, 33), V(6, 22), V(7, 12), V(11, 4) };
            Coat(c, hood, mail, false);
            Oval(c, V(19, 18), 7, 8.5f, 0, skin);
            Oval(c, V(16, 17), 1, 1, 0, ink); Oval(c, V(22, 17), 1, 1, 0, ink);
            Rod(c, V(15, 6.5f), V(23, 6.5f), 0.4f, 0.4f, Mat.Flat(new Color(0, 0, 0)), 0);
            Add("icon.helm_cap/n", c);
        }
        {
            var c = New();
            c.Fill((x, y) => y < 22 && (x - 19) * (x - 19) / (13.5f * 13.5f) + (y - 22) * (y - 22) / (19f * 19f) <= 1,
                (x, y) => new Vector3((x - 19) / 15f, (y - 22) / 21f, MathF.Sqrt(MathF.Max(0.05f, 1 - (x - 19) * (x - 19) / 225f - (y - 22) * (y - 22) / 441f))), steel);   // the bowl
            Rod(c, V(19, 4), V(19, 21), 1.1f, 1.1f, steel, 0.35f);                                       // comb
            Rod(c, V(5, 22), V(33, 22), 2, 2, iron);                                                     // brow band
            for (int x = 8; x <= 30; x += 5) Oval(c, V(x, 22), 0.9f, 0.9f, 0, brass);
            Poly(c, V(19, 22), V(0, 1), new[] { V(0, -2), V(12, -1.4f), V(12, 1.4f), V(0, 2) }, steel, new Vector2(-0.3f, 0), 0.8f);   // nasal
            Add("icon.helm_open/n", c);
        }
        {
            var c = New();
            c.Fill((x, y) => x > 7 && x < 31 && y > 3 + MathF.Abs(x - 19) * 0.12f && y < 36,
                (x, y) => { float u = (x - 19) / 12f; return new Vector3(u * 0.85f, y < 6 ? -0.7f : 0, MathF.Sqrt(MathF.Max(0.05f, 1 - u * u * 0.72f))); }, steel);
            Poly(c, V(19, 13), V(1, 0), new[] { V(-11, -1.6f), V(11, -1.6f), V(11, 1.6f), V(-11, 1.6f) }, ink, default);        // sight
            Rod(c, V(19, 4), V(19, 35), 1.3f, 1.3f, brass);                                                                // cross
            Rod(c, V(8, 19), V(30, 19), 1.3f, 1.3f, brass);
            foreach (var (x, y) in new[] { (12, 24), (12, 28), (15, 26), (23, 26), (26, 24), (26, 28) }) Oval(c, V(x, y), 0.9f, 1.1f, 0, ink, 0);   // breaths
            Rod(c, V(8, 35), V(30, 35), 1.2f, 1.2f, iron);
            Add("icon.helm_great/n", c);
        }

        // ---------------- mounts: heads in profile, facing right ----------------
        {
            var c = New();
            var head = new[] { V(5, 37), V(8, 15), V(12, 6), V(17, 4), V(24, 9), V(35, 23), V(35, 28), V(31, 31), V(26, 30), V(20, 23), V(17, 26), V(21, 37) };
            Poly(c, V(0, 0), V(1, 0), head, bay, new Vector2(-0.2f, -0.25f), 1.8f);
            Oval(c, V(20, 16), 6, 5, 0.6f, bay, 0.05f);                                                  // the cheek
            Poly(c, V(0, 0), V(1, 0), new[] { V(13, 6), V(14, 0), V(18, 5) }, bay, new Vector2(-0.4f, -0.2f), 1);   // ear
            Rod(c, V(13, 5), V(7, 36), 2.6f, 2.2f, mane);                                               // mane down the neck
            Rod(c, V(15, 3), V(19, 8), 1.6f, 1.2f, mane);                                               // forelock
            Oval(c, V(19, 12), 1.4f, 1.2f, 0, ink, 0);
            Oval(c, V(33, 25), 1, 1.4f, 0.6f, ink, 0);                                                  // nostril
            Rod(c, V(16, 9), V(26, 26), 0.8f, 0.8f, strap); Rod(c, V(21, 15), V(32, 22), 0.8f, 0.8f, strap);
            Oval(c, V(27, 26), 1.6f, 1.6f, 0, brass);
            Add("icon.horse/n", c);
        }
        {
            var c = New();
            var head = new[] { V(1, 14), V(10, 8), V(18, 9), V(28, 15), V(35, 19), V(36, 27), V(29, 29), V(22, 33), V(10, 36), V(2, 33) };
            Poly(c, V(0, 0), V(1, 0), head, boar, new Vector2(-0.2f, -0.25f), 2);
            Oval(c, V(14, 24), 8, 7, 0, boar, 0.05f);                                                   // the jowl
            for (int k = 0; k < 6; k++) Blade(c, V(2 + k * 3.6f, 14 - k * 0.6f + (k > 3 ? (k - 3) * 1.5f : 0)), V(k * 3.6f - 1, 6 - k * 0.3f), 1.6f, 3, mane);   // bristles along the back
            Poly(c, V(0, 0), V(1, 0), new[] { V(14, 10), V(17, 2), V(20, 11) }, boar, new Vector2(-0.4f, -0.2f), 1);   // ear
            Oval(c, V(35, 23), 2, 4, 0, snout); Oval(c, V(35.4f, 22), 0.6f, 0.9f, 0, ink, 0); Oval(c, V(35.4f, 25), 0.6f, 0.9f, 0, ink, 0);
            Oval(c, V(23, 17), 1.4f, 1.2f, 0, ink, 0);
            Arc(c, V(27, 24), 5.5f, 1.3f, -0.3f, 1.4f, bone);                                           // tusk curling up from the jaw
            Add("icon.boar/n", c);
        }
        {
            var c = New();
            Oval(c, V(16, 20), 14, 13, 0, bear);
            Oval(c, V(9, 8), 4.5f, 4.5f, 0, bear); Oval(c, V(9, 8), 2.2f, 2.2f, 0, muzzle, -0.1f);     // ear
            Oval(c, V(28, 24), 8, 6, 0.15f, muzzle);                                                    // muzzle
            Oval(c, V(34.5f, 22.5f), 2.4f, 2, 0, ink, 0.15f);                                          // nose
            Rod(c, V(28, 29), V(33, 28), 0.5f, 0.5f, ink, 0);                                          // mouth
            Oval(c, V(21, 16), 1.5f, 1.3f, 0, ink, 0);
            Add("icon.bear/n", c);
        }

        // ---------------- troop kit ----------------
        {
            var c = New();
            foreach (var x in new[] { 13.5f, 24.5f }) Rod(c, V(x, 8), V(x, 36), 4.8f, 4, red);
            Rod(c, V(9, 6), V(29, 6), 3.4f, 3.4f, strap); Oval(c, V(19, 6), 2, 2, 0, brass);
            Add("icon.legs/n", c);
        }
        {
            var c = New();
            Coat(c, new[] { V(10, 3), V(24, 3), V(24, 24), V(35, 28), V(35, 36), V(9, 36) }, leather, false);
            Rod(c, V(9, 8), V(25, 8), 2, 2, strap); Rod(c, V(9, 35), V(35, 35), 1.4f, 1.4f, strap);
            Oval(c, V(22, 13), 1.3f, 1.3f, 0, brass);
            Add("icon.boot/n", c);
        }
        {
            var c = New();
            Coat(c, new[] { V(10, 21), V(26, 21), V(28, 36), V(8, 36) }, steel, false);                 // cuff
            Oval(c, V(18, 16), 9, 7, 0, steel);                                                         // back of the hand
            for (int f = 0; f < 4; f++) Rod(c, V(11.5f + f * 4.5f, 12), V(11 + f * 4.6f, 3), 1.9f, 1.7f, iron);   // fingers
            Rod(c, V(26, 16), V(33, 10), 2, 1.8f, iron);                                                // thumb
            Rod(c, V(9, 22), V(27, 22), 1, 1, brass);
            Add("icon.gauntlet/n", c);
        }
    }
}
