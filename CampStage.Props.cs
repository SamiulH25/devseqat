using Microsoft.Xna.Framework;

namespace Ironfield;

/// 3D camp prop record passed from MapScreen.Camp.cs into CampStage so tents, wagon, barrels, cauldron, sacks,
/// spear rack, felled log + saddle, and surgeon pallets render in true 3D through Unit3D + PixelPostTo.
sealed record CampProp3D(string Kind, Vector3 Pos, float Yaw, Color Tint, bool Flag = false);

partial class CampStage
{
    static byte PackMat(int pattern, int metal015) => (byte)(((pattern & 7) << 4) | (metal015 & 15));

    static Color MatCol(Color c, int pattern = 0, int metal = 0) => new(c.R, c.G, c.B, PackMat(pattern, metal));

    void Tri3(Vector3 a, Vector3 b, Vector3 c, Vector3 n, Color col)
    {
        units3D.Add(new(a, n, col, new(a.X + a.Z, a.Y)));
        units3D.Add(new(b, n, col, new(b.X + b.Z, b.Y)));
        units3D.Add(new(c, n, col, new(c.X + c.Z, c.Y)));
    }

    void Quad3(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Color col)
    {
        Tri3(a, b, c, n, col);
        Tri3(a, c, d, n, col);
    }

    void Box3(Vector3 c, Vector3 h, float yaw, Color col)
    {
        var r = Matrix.CreateRotationY(yaw);
        Vector3 P(float x, float y, float z) => c + Vector3.Transform(new Vector3(x * h.X, y * h.Y, z * h.Z), r);
        Vector3 N(float x, float y, float z) => Vector3.Transform(new Vector3(x, y, z), r);
        Quad3(P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), N(0, 0, 1), col);
        Quad3(P(1, -1, -1), P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), N(0, 0, -1), col);
        Quad3(P(1, -1, 1), P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), N(1, 0, 0), col);
        Quad3(P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), N(-1, 0, 0), col);
        Quad3(P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), P(-1, 1, -1), N(0, 1, 0), col);
        Quad3(P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1), N(0, -1, 0), col);
    }

    void Rod3(Vector3 a, Vector3 b, float rad, Color col, int sides = 6)
    {
        var dir = b - a;
        float len = dir.Length();
        if (len < 1e-4f) return;
        dir /= len;
        var up = MathF.Abs(dir.Y) < 0.9f ? Vector3.Up : Vector3.UnitX;
        var u = Vector3.Normalize(Vector3.Cross(up, dir)) * rad;
        var v = Vector3.Normalize(Vector3.Cross(dir, u)) * rad;
        for (int i = 0; i < sides; i++)
        {
            float a0 = i * MathHelper.TwoPi / sides, a1 = (i + 1) * MathHelper.TwoPi / sides;
            var o0 = u * MathF.Cos(a0) + v * MathF.Sin(a0);
            var o1 = u * MathF.Cos(a1) + v * MathF.Sin(a1);
            var n = Vector3.Normalize(o0 + o1);
            Quad3(a + o0, a + o1, b + o1, b + o0, n, col);
        }
    }

    void Lathe3(Vector3 basePos, float h, Func<float, float> rad, int segs, int rings, Color col, Color? capTop = null)
    {
        for (int r = 0; r < rings; r++)
        {
            float k0 = r / (float)rings, k1 = (r + 1) / (float)rings;
            float r0 = rad(k0), r1 = rad(k1);
            float y0 = basePos.Y + k0 * h, y1 = basePos.Y + k1 * h;
            for (int i = 0; i < segs; i++)
            {
                float a0 = i * MathHelper.TwoPi / segs, a1 = (i + 1) * MathHelper.TwoPi / segs;
                float c0 = MathF.Cos(a0), s0 = MathF.Sin(a0), c1 = MathF.Cos(a1), s1 = MathF.Sin(a1);
                var p00 = new Vector3(basePos.X + c0 * r0, y0, basePos.Z + s0 * r0);
                var p10 = new Vector3(basePos.X + c1 * r0, y0, basePos.Z + s1 * r0);
                var p11 = new Vector3(basePos.X + c1 * r1, y1, basePos.Z + s1 * r1);
                var p01 = new Vector3(basePos.X + c0 * r1, y1, basePos.Z + s0 * r1);
                var n = Vector3.Normalize(new Vector3(c0 + c1, (r0 - r1) / MathF.Max(0.01f, h), s0 + s1));
                Quad3(p00, p10, p11, p01, n, col);
            }
        }
        if (capTop is Color tc)
        {
            float rt = rad(1f);
            var topC = new Vector3(basePos.X, basePos.Y + h, basePos.Z);
            for (int i = 0; i < segs; i++)
            {
                float a0 = i * MathHelper.TwoPi / segs, a1 = (i + 1) * MathHelper.TwoPi / segs;
                Tri3(topC,
                    new Vector3(basePos.X + MathF.Cos(a0) * rt, topC.Y, basePos.Z + MathF.Sin(a0) * rt),
                    new Vector3(basePos.X + MathF.Cos(a1) * rt, topC.Y, basePos.Z + MathF.Sin(a1) * rt),
                    Vector3.Up, tc);
            }
        }
    }

    /// One four-sided pole, handed out a corner at a time.
    public void Pole(Action<VertexPNCT> to, Vector3 a, Vector3 b, float rad, Color col)
    {
        units3D.N = 0;
        Rod3(a, b, rad, MatCol(col, 4), 4);
        for (int i = 0; i < units3D.N; i++) to(units3D.A[i]);
    }

    /// The props' triangles where they stand (a film's dressing on a battlefield, BattleScreen.FilmScenes.cs).
    public Verts<VertexPNCT> PropMesh(IReadOnlyList<CampProp3D> props)
    {
        units3D.N = 0;
        foreach (var p in props) DrawProp3D(p);
        return units3D;
    }

    void DrawProp3D(CampProp3D p)
    {
        var wood = MatCol(new Color(122, 84, 52), pattern: 4, metal: 0);
        var woodDark = MatCol(new Color(84, 56, 36), pattern: 4, metal: 0);
        var woodLight = MatCol(new Color(168, 124, 82), pattern: 4, metal: 0);
        var iron = MatCol(new Color(82, 86, 96), pattern: 4, metal: 12);
        var steel = MatCol(new Color(190, 198, 210), pattern: 4, metal: 14);
        var leather = MatCol(new Color(124, 68, 40), pattern: 0, metal: 1);
        var sackCol = MatCol(new Color(182, 160, 118), pattern: 3, metal: 0);

        switch (p.Kind)
        {
            case "tent":
            {
                float hw = 1.15f, hh = 1.65f, hd = 1.35f;
                var cloth = MatCol(p.Tint, pattern: 3, metal: 0);
                var shade = MatCol(Kit.Mul(p.Tint, 0.72f), pattern: 3, metal: 0);
                var inner = MatCol(new Color(28, 22, 24), pattern: 0, metal: 0);
                var rot = Matrix.CreateRotationY(p.Yaw);
                Vector3 P(float x, float y, float z) => p.Pos + Vector3.Transform(new Vector3(x, y, z), rot);
                Vector3 N(float x, float y, float z) => Vector3.Normalize(Vector3.Transform(new Vector3(x, y, z), rot));

                Quad3(P(-hw, 0, hd), P(-hw, 0, -hd), P(0, hh, -hd), P(0, hh, hd), N(-hh, hw, 0), cloth);
                Quad3(P(hw, 0, -hd), P(hw, 0, hd), P(0, hh, hd), P(0, hh, -hd), N(hh, hw, 0), shade);
                Tri3(P(-hw, 0, -hd), P(hw, 0, -hd), P(0, hh, -hd), N(0, 0, -1), shade);
                Tri3(P(-hw * 0.42f, 0, hd - 0.02f), P(hw * 0.42f, 0, hd - 0.02f), P(0, hh * 0.65f, hd - 0.02f), N(0, 0, 1), inner);
                Tri3(P(-hw, 0, hd), P(-hw * 0.42f, 0, hd), P(0, hh, hd), N(0, 0, 1), cloth);
                Tri3(P(hw * 0.42f, 0, hd), P(hw, 0, hd), P(0, hh, hd), N(0, 0, 1), shade);
                Tri3(P(-hw * 0.42f, 0, hd), P(0, hh * 0.65f, hd), P(0, hh, hd), N(0, 0, 1), cloth);
                Tri3(P(0, hh * 0.65f, hd), P(hw * 0.42f, 0, hd), P(0, hh, hd), N(0, 0, 1), shade);
                Rod3(P(0, hh + 0.02f, hd + 0.12f), P(0, hh + 0.02f, -hd - 0.12f), 0.045f, woodDark);
                Rod3(P(0, 0, hd + 0.02f), P(0, hh + 0.18f, hd + 0.02f), 0.04f, woodDark);
                Rod3(P(0, 0, -hd - 0.02f), P(0, hh + 0.18f, -hd - 0.02f), 0.04f, woodDark);
                if (p.Flag)
                {
                    var cross = MatCol(new Color(176, 42, 36), pattern: 0, metal: 0);
                    Box3(P(0, hh * 0.78f, hd + 0.03f), new Vector3(0.07f, 0.20f, 0.02f), p.Yaw, cross);
                    Box3(P(0, hh * 0.78f, hd + 0.03f), new Vector3(0.20f, 0.07f, 0.02f), p.Yaw, cross);
                }
                break;
            }
            case "pallet":
            {
                var blanket = MatCol(p.Tint, pattern: 3, metal: 0);
                var pillow = MatCol(new Color(220, 212, 194), pattern: 3, metal: 0);
                Box3(p.Pos + new Vector3(0, 0.08f, 0), new Vector3(0.38f, 0.08f, 0.62f), p.Yaw, woodDark);
                Box3(p.Pos + new Vector3(0, 0.18f, 0.05f), new Vector3(0.35f, 0.06f, 0.50f), p.Yaw, blanket);
                Box3(p.Pos + new Vector3(0, 0.24f, -0.38f), new Vector3(0.28f, 0.07f, 0.16f), p.Yaw, pillow);
                break;
            }
            case "wagon":
            {
                var canvas = MatCol(p.Tint, pattern: 3, metal: 0);
                var rot = Matrix.CreateRotationY(p.Yaw);
                Vector3 P(float x, float y, float z) => p.Pos + Vector3.Transform(new Vector3(x, y, z), rot);
                Box3(P(0, 0.52f, 0), new Vector3(0.95f, 0.18f, 0.62f), p.Yaw, wood);
                Box3(P(0, 0.78f, 0.58f), new Vector3(0.95f, 0.12f, 0.04f), p.Yaw, woodDark);
                Box3(P(0, 0.78f, -0.58f), new Vector3(0.95f, 0.12f, 0.04f), p.Yaw, woodDark);
                int segs = 6;
                for (int i = 0; i < segs; i++)
                {
                    float a0 = i * MathF.PI / segs, a1 = (i + 1) * MathF.PI / segs;
                    float y0 = 0.84f + MathF.Sin(a0) * 0.72f, z0 = MathF.Cos(a0) * 0.58f;
                    float y1 = 0.84f + MathF.Sin(a1) * 0.72f, z1 = MathF.Cos(a1) * 0.58f;
                    var n = Vector3.Normalize(Vector3.Transform(new Vector3(0, MathF.Sin((a0 + a1) * 0.5f), MathF.Cos((a0 + a1) * 0.5f)), rot));
                    Quad3(P(-0.88f, y0, z0), P(0.88f, y0, z0), P(0.88f, y1, z1), P(-0.88f, y1, z1), n, canvas);
                }
                Rod3(P(0.9f, 0.45f, 0.35f), P(1.75f, 0.08f, 0.38f), 0.04f, woodDark);
                Rod3(P(0.9f, 0.45f, -0.35f), P(1.75f, 0.08f, -0.38f), 0.04f, woodDark);
                foreach (float wx in new[] { -0.58f, 0.58f })
                    foreach (float wz in new[] { -0.66f, 0.66f })
                    {
                        var wc = P(wx, 0.36f, wz);
                        int wsp = 8;
                        for (int i = 0; i < wsp; i++)
                        {
                            float a0 = i * MathHelper.TwoPi / wsp, a1 = (i + 1) * MathHelper.TwoPi / wsp;
                            var r0 = Vector3.Transform(new Vector3(MathF.Cos(a0) * 0.36f, MathF.Sin(a0) * 0.36f, 0), rot);
                            var r1 = Vector3.Transform(new Vector3(MathF.Cos(a1) * 0.36f, MathF.Sin(a1) * 0.36f, 0), rot);
                            Rod3(wc + r0, wc + r1, 0.035f, iron, 4);
                            if (i % 2 == 0) Rod3(wc, wc + r0, 0.025f, woodDark, 4);
                        }
                        Box3(wc, new Vector3(0.06f, 0.06f, 0.06f), p.Yaw, iron);
                    }
                break;
            }
            case "barrels":
            {
                for (int i = 0; i < 2; i++)
                {
                    var bp = p.Pos + new Vector3((i - 0.5f) * 0.72f, 0, i * 0.14f);
                    Lathe3(bp, 0.88f, k => 0.25f + 0.07f * MathF.Sin(k * MathF.PI), 10, 5, wood, woodDark);
                    Lathe3(bp + new Vector3(0, 0.16f, 0), 0.08f, _ => 0.305f, 10, 1, iron);
                    Lathe3(bp + new Vector3(0, 0.64f, 0), 0.08f, _ => 0.305f, 10, 1, iron);
                }
                break;
            }
            case "cauldron":
            {
                var apex = p.Pos + new Vector3(0, 1.38f, 0);
                for (int i = 0; i < 3; i++)
                {
                    float a = p.Yaw + i * MathHelper.TwoPi / 3f;
                    var foot = p.Pos + new Vector3(MathF.Cos(a) * 0.58f, 0, MathF.Sin(a) * 0.58f);
                    Rod3(foot, apex, 0.04f, woodDark);
                }
                Rod3(apex, p.Pos + new Vector3(0, 0.78f, 0), 0.025f, iron);
                Lathe3(p.Pos + new Vector3(0, 0.28f, 0), 0.52f, k => k > 0.85f ? 0.30f : 0.22f + 0.11f * MathF.Sin(k * MathF.PI * 0.88f), 10, 4, iron, woodDark);
                var stone = MatCol(new Color(108, 104, 100), pattern: 0, metal: 0);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * MathHelper.TwoPi / 8f;
                    Box3(p.Pos + new Vector3(MathF.Cos(a) * 0.34f, 0.05f, MathF.Sin(a) * 0.34f), new Vector3(0.08f, 0.05f, 0.07f), a, stone);
                }
                break;
            }
            case "sacks":
            {
                foreach (var (dx, dz, h, r) in new[] { (-0.42f, 0.08f, 0.56f, 0.24f), (0.42f, 0.12f, 0.48f, 0.22f), (0f, -0.14f, 0.70f, 0.26f) })
                {
                    var sp = p.Pos + new Vector3(dx, 0, dz);
                    Lathe3(sp, h, k => k > 0.82f ? r * 0.45f : k > 0.72f ? r * 0.28f : r * (0.7f + 0.35f * MathF.Sin(k * MathF.PI * 0.85f)), 8, 5, sackCol, sackCol);
                    Lathe3(sp + new Vector3(0, h * 0.72f, 0), 0.04f, _ => r * 0.34f, 8, 1, woodDark);
                }
                break;
            }
            case "spears":
            {
                var rot = Matrix.CreateRotationY(p.Yaw);
                Vector3 P(float x, float y, float z) => p.Pos + Vector3.Transform(new Vector3(x, y, z), rot);
                Rod3(P(-0.62f, 0, 0), P(-0.62f, 1.05f, -0.15f), 0.045f, woodDark);
                Rod3(P(0.62f, 0, 0), P(0.62f, 1.05f, -0.15f), 0.045f, woodDark);
                Rod3(P(-0.68f, 0.98f, -0.12f), P(0.68f, 0.98f, -0.12f), 0.04f, wood);
                for (int i = 0; i < 5; i++)
                {
                    float sx = -0.44f + i * 0.22f;
                    var bot = P(sx, 0, 0.22f);
                    var top = P(sx, 2.05f + (i % 2) * 0.14f, -0.22f);
                    Rod3(bot, top, 0.025f, woodLight, 5);
                    Box3(top, new Vector3(0.045f, 0.12f, 0.02f), p.Yaw, steel);
                }
                var shieldCol = MatCol(p.Tint, pattern: 4, metal: 1);
                Box3(P(0.45f, 0.42f, 0.28f), new Vector3(0.32f, 0.36f, 0.04f), p.Yaw - 0.25f, shieldCol);
                Box3(P(0.45f, 0.42f, 0.33f), new Vector3(0.08f, 0.08f, 0.04f), p.Yaw - 0.25f, steel);
                break;
            }
            case "hearth":
            {
                var stone = MatCol(new Color(96, 92, 88), pattern: 0, metal: 0);
                for (int i = 0; i < 10; i++)
                {
                    float a = i * MathHelper.TwoPi / 10;
                    Box3(p.Pos + new Vector3(MathF.Cos(a) * 0.72f, 0.09f, MathF.Sin(a) * 0.72f), new Vector3(0.15f, 0.12f, 0.12f), a, stone);
                }
                for (int i = 0; i < 5; i++)
                {
                    float a = i * MathHelper.TwoPi / 5;
                    Rod3(p.Pos + new Vector3(MathF.Cos(a) * 0.6f, 0.08f, MathF.Sin(a) * 0.6f), p.Pos + new Vector3(MathF.Cos(a) * 0.06f, 0.5f, MathF.Sin(a) * 0.06f), 0.075f, woodDark);
                }
                break;
            }
            case "grave":
            {
                // A long mound, higher in the middle, and a board or (gilt) a helm on a stake at its head.
                var earth = MatCol(new Color(126, 98, 70), pattern: 0, metal: 0);
                var along = new Vector3(MathF.Sin(p.Yaw), 0, MathF.Cos(p.Yaw));
                Rod3(p.Pos + new Vector3(0, -0.16f, 0) - along * 0.9f, p.Pos + new Vector3(0, -0.16f, 0) + along * 0.9f, 0.46f, earth, 12);
                for (int e = -1; e <= 1; e += 2)
                    Lathe3(p.Pos + along * (0.9f * e) + new Vector3(0, -0.16f, 0), 0.46f, k => 0.46f * MathF.Sqrt(MathF.Max(0, 1 - k * k)), 12, 4, earth);
                var head = p.Pos + new Vector3(0, 0, 1.05f);
                Rod3(head, head + new Vector3(0, 0.95f, 0), 0.05f, wood);
                if (p.Tint == Color.White) Box3(head + new Vector3(0, 0.68f, 0), new Vector3(0.26f, 0.05f, 0.04f), p.Yaw, wood);
                else Lathe3(head + new Vector3(0, 0.82f, 0), 0.34f, k => 0.17f * MathF.Sqrt(MathF.Max(0.02f, 1 - k * k)), 8, 4, steel);
                break;
            }
            case "log":
            {
                var rot = Matrix.CreateRotationY(p.Yaw);
                Vector3 P(float x, float y, float z) => p.Pos + Vector3.Transform(new Vector3(x, y, z), rot);
                int segs = 10;
                float rad = 0.24f, hw = 0.95f;
                for (int i = 0; i < segs; i++)
                {
                    float a0 = i * MathHelper.TwoPi / segs, a1 = (i + 1) * MathHelper.TwoPi / segs;
                    float y0 = rad + MathF.Sin(a0) * rad, z0 = MathF.Cos(a0) * rad;
                    float y1 = rad + MathF.Sin(a1) * rad, z1 = MathF.Cos(a1) * rad;
                    var n = Vector3.Normalize(Vector3.Transform(new Vector3(0, MathF.Sin((a0 + a1) * 0.5f), MathF.Cos((a0 + a1) * 0.5f)), rot));
                    Quad3(P(-hw, y0, z0), P(hw, y0, z0), P(hw, y1, z1), P(-hw, y1, z1), n, wood);
                    Tri3(P(-hw, rad, 0), P(-hw, y1, z1), P(-hw, y0, z0), Vector3.Transform(-Vector3.UnitX, rot), woodLight);
                    Tri3(P(hw, rad, 0), P(hw, y0, z0), P(hw, y1, z1), Vector3.Transform(Vector3.UnitX, rot), woodLight);
                }
                var sc = P(0.35f, rad * 2f + 0.02f, 0);
                Box3(sc, new Vector3(0.28f, 0.06f, 0.26f), p.Yaw, leather);
                Box3(P(0.14f, rad * 2f + 0.11f, 0), new Vector3(0.06f, 0.08f, 0.22f), p.Yaw, leather);
                Box3(P(0.56f, rad * 2f + 0.10f, 0), new Vector3(0.06f, 0.07f, 0.22f), p.Yaw, leather);
                Box3(P(0.35f, rad + 0.08f, 0.25f), new Vector3(0.05f, 0.14f, 0.02f), p.Yaw, leather);
                Box3(P(0.35f, rad - 0.10f, 0.25f), new Vector3(0.06f, 0.05f, 0.03f), p.Yaw, iron);
                break;
            }
        }
    }
}
