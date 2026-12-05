using Microsoft.Xna.Framework;

namespace Ironfield;

/// The country beyond a battlefield (docs/pre-demo/BATTLEFIELDS.md): the land goes on past the field's edge and ends in
/// each country's own skyline (fells, mesas, dunes, wooded ridges). Drawing only.
sealed partial class World
{
    /// How a country's far land stands: height of its range, how flat its tops are cut, woods on it, its two colours.
    (float Height, bool Mesa, float Woods, Color Low, Color High) FarCountry() => t.Params.Name switch
    {
        "Hills" => (62, false, 0.25f, new Color(96, 118, 62), new Color(122, 116, 96)),
        "Highlands" => (80, false, 0.1f, new Color(104, 104, 70), new Color(128, 112, 124)),
        "Forest" => (48, false, 1f, new Color(60, 92, 48), new Color(52, 78, 50)),
        "Taiga" => (70, false, 0.9f, new Color(58, 80, 54), new Color(200, 208, 214)),
        "Tundra" => (90, false, 0, new Color(188, 194, 188), new Color(236, 240, 246)),
        "Steppe" => (14, false, 0, new Color(170, 150, 84), new Color(150, 136, 100)),
        "Desert" => (30, false, 0, new Color(206, 172, 118), new Color(222, 194, 140)),
        "Badlands" => (58, true, 0, new Color(178, 124, 84), new Color(150, 90, 62)),
        "Oasis" => (40, true, 0, new Color(204, 174, 120), new Color(168, 120, 84)),
        "Marsh" => (10, false, 0.45f, new Color(94, 112, 66), new Color(84, 100, 72)),
        "Farmland" => (28, false, 0.3f, new Color(134, 144, 70), new Color(110, 122, 70)),
        _ => (40, false, 0.35f, new Color(100, 124, 60), new Color(104, 110, 82)),
    };

    void BattleHorizon(Mesh m)
    {
        const int Rings = 11;
        int Around = (int)MathF.Round(2 * t.Half / t.Step); // a vertex for each of the field edge's, so no slit shows the sky
        var (height, mesa, woods, low, high) = FarCountry();
        float half = t.Half - 0.5f;
        int n = Around * 4;
        var pts = new Vector3[Rings + 1, n];
        var haze = Horizon.ToVector3();
        for (int i = 0; i < n; i++)
        {
            float u = (i % Around) / (float)Around * 2 - 1;
            var edge = (i / Around) switch { 0 => new Vector2(u, -1), 1 => new Vector2(1, u), 2 => new Vector2(-u, 1), _ => new Vector2(-1, -u) } * half;
            var outward = Vector2.Normalize(edge);
            float h0 = t.Height(edge);
            for (int k = 0; k <= Rings; k++)
            {
                float d = k * k * 4 + k * 14;
                var p = edge + outward * d;
                float s = MathHelper.SmoothStep(0, 1, Math.Clamp((d - 40) / 360, 0, 1));
                float peak = Math.Clamp(0.4f + Terrain.Noise(p.X * 0.007f, p.Y * 0.007f, t.Seed + 22) * 1.5f + Terrain.Noise(p.X * 0.025f, p.Y * 0.025f, t.Seed + 23) * 0.45f, 0, 1.4f);
                if (mesa) peak = MathHelper.SmoothStep(0, 1, Math.Clamp((peak - 0.5f) * 5, 0, 1)) * 0.9f + peak * 0.12f; // flat tops, sheer sides
                float y = k == 0 ? h0 : MathHelper.Lerp(h0, h0 * 0.5f, Math.Min(1, d / 150)) + peak * s * height;
                if (k == 0) y -= 0.25f; // tucked just under the field's edge
                pts[k, i] = t.SeaLevel is float sea && k > 0 && t.Height(edge) < sea ? new Vector3(p.X, sea - 6, p.Y) : new Vector3(p.X, y, p.Y);
            }
        }
        Vector3 Normal(int k, int i)
        {
            var nn = Vector3.Normalize(Vector3.Cross(pts[Math.Min(k + 1, Rings), i] - pts[Math.Max(k - 1, 0), i], pts[k, (i + 1) % n] - pts[k, (i + n - 1) % n]));
            return nn.Y < 0 ? -nn : nn;
        }
        Color Col(int k, int i, Vector3 nn)
        {
            var q = pts[k, i];
            if (k == 0) return new Color(GroundColor(new Vector2(q.X, q.Z)));
            var c = Color.Lerp(low, high, Math.Clamp((q.Y - pts[0, i].Y) / height + (1 - nn.Y) * 1.4f - 0.35f, 0, 1));
            c = Color.Lerp(c, low, 0.5f + 0.5f * Terrain.Noise(q.X * 0.02f, q.Z * 0.02f, t.Seed + 26));
            if (k == 1) c = Color.Lerp(new Color(GroundColor(new Vector2(pts[0, i].X, pts[0, i].Z))), c, 0.5f);
            // two faces to every height, snow on the cold tops
            float face = Math.Clamp(nn.X * 0.8f + nn.Z * 0.5f, -0.5f, 0.5f);
            if (t.Params.Name is "Highlands" or "Taiga" or "Tundra" && q.Y - pts[0, i].Y > height * (0.7f + 0.2f * Terrain.Noise(q.X * 0.03f, q.Z * 0.03f, t.Seed + 29))) c = new Color(236, 240, 246);
            c = new Color(c.ToVector3() * (1 + face * 0.7f));
            return Color.Lerp(c, new Color(haze), 0.35f * k / Rings);
        }
        m.Tag = Vector2.Zero;
        var r = new Random(t.Seed + 27);
        for (int k = 0; k < Rings; k++)
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                void V(int kk, int ii) { var nn = Normal(kk, ii); m.Raw(pts[kk, ii], nn, Col(kk, ii, nn), Vector2.Zero); }
                V(k, i); V(k, j); V(k + 1, j);
                V(k, i); V(k + 1, j); V(k + 1, i);
                if (woods <= 0 || k < 2 || k > 7) continue;
                for (int w = 0; w < (i % 4 == 0 ? 5 : 0); w++) // far woods: plain cones in stands
                {
                    float a = r.NextSingle(), b = r.NextSingle();
                    var q = Vector3.Lerp(Vector3.Lerp(pts[k, i], pts[k, j], a), Vector3.Lerp(pts[k + 1, i], pts[k + 1, j], a), b);
                    if (Terrain.Noise(q.X * 0.015f, q.Z * 0.015f, t.Seed + 28) > woods * 0.7f - 0.35f || t.SeaLevel is float s2 && q.Y < s2) continue;
                    var leaf = Color.Lerp(Jitter(new Color(46, 76, 44), r, 0.14f), new Color(haze), 0.5f * k / Rings);
                    float h = 4 + r.NextSingle() * 4;
                    m.Frustum(q - Vector3.Up, q + Vector3.Up * h, h * 0.32f, 0.05f, 4, leaf, r, false);
                }
            }
    }
}
