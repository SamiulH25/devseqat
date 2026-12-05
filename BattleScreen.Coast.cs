using Microsoft.Xna.Framework;

namespace Ironfield;

/// The shores of a sea fight (docs/post-demo/NAVAL.md NV1), built once from the same depths the ships ground on
/// (`Battle.Depth`): beaches and headland, skerries, river banks, and a harbour's quay, mole, beacon and sheds.
sealed partial class BattleScreen
{
    VertexPNCT[] coast = Array.Empty<VertexPNCT>();
    object? coastFor;

    void DrawCoast()
    {
        if (coastFor != battle) { coastFor = battle; coast = BuildCoast(); }
        if (coast.Length == 0) return;
        units3D.Reserve(coast.Length);
        Array.Copy(coast, 0, units3D.A, units3D.N, coast.Length);
        units3D.N += coast.Length;
    }

    VertexPNCT[] BuildCoast()
    {
        var o = new List<VertexPNCT>();
        if (battle.Field == SeaField.Open) return o.ToArray();
        bool harbour = battle.Field == SeaField.Harbour;
        static float Noise(float x, float z) => (uint)Rng.Mix((int)MathF.Floor(x * 8), (int)MathF.Floor(z * 8)) % 1000 / 1000f;
        void Tri(Vector3 a, Vector3 b, Vector3 c, Color col, bool textured = false)
        {
            var n = Vector3.Cross(c - a, b - a);
            if (n.LengthSquared() < 1e-8f) return;
            n.Normalize();
            if (n.Y < 0) n = -n;
            col.A = 0;
            Vector2 U(Vector3 p) => textured ? new(SparU + p.X / 4 % 0.5f, p.Z / 4) : Vector2.Zero;
            o.Add(new(a, n, col, U(a))); o.Add(new(b, n, col, U(b))); o.Add(new(c, n, col, U(c)));
        }
        void Box(float x0, float y0, float z0, float x1, float y1, float z1, Color col, bool textured = false)
        {
            Vector3 P(int i) => new((i & 1) == 0 ? x0 : x1, (i & 2) == 0 ? y0 : y1, (i & 4) == 0 ? z0 : z1);
            void Face(int a, int b, int c, int d, Color tint) { Tri(P(a), P(b), P(c), tint, textured); Tri(P(a), P(c), P(d), tint, textured); }
            Face(2, 3, 7, 6, col);
            Face(0, 1, 3, 2, Color.Lerp(col, Color.Black, 0.18f));
            Face(4, 5, 7, 6, Color.Lerp(col, Color.Black, 0.3f));
            Face(0, 4, 6, 2, Color.Lerp(col, Color.Black, 0.24f));
            Face(1, 5, 7, 3, Color.Lerp(col, Color.Black, 0.24f));
        }
        // the land and the shoaling bottom that breaks the surface, as a rough ground of facets
        float Ground(float x, float z)
        {
            float d = battle.Depth(new(x, z));
            if (d > 1.4f) return -4;
            float rough = Noise(x, z) * 0.9f + Noise(x / 4, z / 4) * 1.6f;
            return d > 0 ? (0.8f - d) * 1.6f + (d < 0.9f ? rough * 0.5f : 0) : 1.2f + MathF.Min(14, -d * 2.2f) + rough * MathF.Min(1, -d);
        }
        if (!harbour)
        {
            const float step = 3;
            for (float x = -210; x < 210; x += step)
                for (float z = -160; z < 240; z += step)
                {
                    Vector3 V(float px, float pz) => new(px, Ground(px, pz), pz);
                    Vector3 a = V(x, z), b = V(x + step, z), c = V(x + step, z + step), d = V(x, z + step);
                    float top = MathF.Max(MathF.Max(a.Y, b.Y), MathF.Max(c.Y, d.Y));
                    if (top < -0.6f) continue;
                    var col = top < 0.9f ? new Color(158, 138, 100) : top < 2.6f ? new Color(186, 164, 112) : top < 9 ? new Color(88, 112, 56) : new Color(116, 108, 96);
                    if (Vector2.Distance(new(x, z), new(-60, 40)) < 24 || Vector2.Distance(new(x, z), new(70, 10)) < 24) col = top < 0.4f ? new Color(84, 82, 70) : new Color(118, 112, 104); // bare skerries
                    col = Color.Lerp(col, Color.Black, Noise(x + 7, z) * 0.18f);
                    Tri(a, b, c, col);
                    Tri(a, c, d, Color.Lerp(col, Color.White, 0.05f));
                    if (top is > 2.8f and < 9 && Noise(x, z + 3) > 0.86f) // a tree
                    {
                        float h = 3 + Noise(x + 1, z) * 3, y = a.Y;
                        Box(x - 0.25f, y, z - 0.25f, x + 0.25f, y + h * 0.4f, z + 0.25f, new(84, 60, 38));
                        var leaf = Color.Lerp(new Color(52, 86, 40), new Color(98, 122, 48), Noise(x, z + 11));
                        Vector3 peak = new(x, y + h, z);
                        for (int k = 0; k < 6; k++)
                        {
                            Vector3 R(int i) => new(x + MathF.Cos(i * MathHelper.TwoPi / 6) * 1.7f, y + h * 0.3f, z + MathF.Sin(i * MathHelper.TwoPi / 6) * 1.7f);
                            Tri(R(k), R(k + 1), peak, k % 2 == 0 ? leaf : Color.Lerp(leaf, Color.Black, 0.2f));
                        }
                    }
                }
            return o.ToArray();
        }

        // the harbour: a stone quay with its piles and bollards, sheds behind it, and the mole with its beacon
        Color stone = new(132, 124, 110), cap = new(164, 154, 136), timber = new(96, 68, 44);
        for (float x = -210; x < 210; x += 5)
        {
            var c = Color.Lerp(stone, Color.Black, Noise(x, 100) * 0.2f);
            Box(x, -3, 100, x + 4.9f, 2.2f, 106, c);
            Box(x, 2.2f, 99.6f, x + 4.9f, 2.6f, 106, cap);
            Box(x + 1, -3, 99.2f, x + 1.5f, 3.1f, 99.7f, timber, true); // a pile
            Box(x + 3.4f, 2.6f, 100.4f, x + 3.9f, 3.2f, 100.9f, new(48, 44, 42)); // a bollard
        }
        for (float x = -210; x < 210; x += 8)
            for (float z = 106; z < 150; z += 8)
                Box(x, -1, z, x + 8, 2.3f + Noise(x, z) * 0.08f, z + 8, Color.Lerp(new Color(120, 106, 88), Color.Black, Noise(x + 3, z) * 0.22f));
        for (float x = -190; x < 190; x += 17)
        {
            float w = 9 + Noise(x, 120) * 5, h = 4.5f + Noise(x, 121) * 3, z = 116 + Noise(x, 122) * 12;
            var wall = Noise(x, 123) > 0.5f ? new Color(188, 170, 134) : new Color(150, 104, 76);
            Box(x, 2.3f, z, x + w, 2.3f + h, z + 8, wall);
            for (float bx = x; bx <= x + w; bx += w / 3) Box(bx - 0.15f, 2.3f, z - 0.12f, bx + 0.15f, 2.3f + h, z, timber, true);
            Box(x + w / 2 - 0.9f, 2.3f, z - 0.15f, x + w / 2 + 0.9f, 4.6f, z, new(54, 38, 26));
            var roof = Noise(x, 124) > 0.5f ? new Color(122, 62, 48) : new Color(76, 80, 92);
            float eave = 2.3f + h, ridge = eave + 2.8f;
            Vector3 a = new(x - 0.5f, eave, z - 0.6f), b = new(x + w + 0.5f, eave, z - 0.6f), c = new(x + w + 0.5f, ridge, z + 4), d = new(x - 0.5f, ridge, z + 4),
                e = new(x - 0.5f, eave, z + 8.6f), f = new(x + w + 0.5f, eave, z + 8.6f);
            Tri(a, b, c, roof); Tri(a, c, d, roof);
            Tri(d, c, f, Color.Lerp(roof, Color.Black, 0.25f)); Tri(d, f, e, Color.Lerp(roof, Color.Black, 0.25f));
            Tri(a, d, e, wall); Tri(b, f, c, wall);
        }
        for (float x = -80; x < 10; x += 3)
        {
            var c = Color.Lerp(stone, Color.Black, Noise(x, 60) * 0.25f);
            Box(x, -3, 57, x + 2.95f, 1.6f + Noise(x, 61) * 0.35f, 63, c);
            if ((int)(x + 80) % 6 == 0) Box(x, 1.6f, 62, x + 1.8f, 2.9f, 63, cap); // the parapet's teeth
            Box(x + Noise(x, 62), -2, 55.6f, x + 2 + Noise(x, 63), 0.3f + Noise(x, 64) * 0.6f, 57, Color.Lerp(c, Color.Black, 0.25f)); // rubble at its foot
        }
        Box(5, -3, 56.5f, 12, 3.4f, 63.5f, cap);
        Box(6.8f, 3.4f, 58.3f, 10.2f, 9.5f, 61.7f, stone);
        Box(6.3f, 9.5f, 57.8f, 10.7f, 10.1f, 62.2f, cap);
        Box(7.6f, 10.1f, 59.1f, 9.4f, 11.4f, 60.9f, new(255, 190, 90));
        Box(7, 11.4f, 58.5f, 10, 11.9f, 61.5f, new(122, 62, 48));
        return o.ToArray();
    }
}
