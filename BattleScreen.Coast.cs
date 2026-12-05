using Microsoft.Xna.Framework;

namespace Ironfield;

/// The shores of a sea fight (docs/post-demo/NAVAL.md NV1): a land world (the same ground, trees and houses a land battle
/// is drawn with) shaped from the depths the ships ground on (`Battle.Depth`), and the harbour's stone quay and mole.
sealed partial class BattleScreen
{
    VertexPNCT[] stonework = Array.Empty<VertexPNCT>();
    World? shore;
    object? shoreFor;

    /// The land to draw: the field's own, a sea fight's shore, or none on the open sea.
    World? Land
    {
        get
        {
            if (battle.Sea == null) return world;
            if (shoreFor != battle)
            {
                shoreFor = battle;
                shore = battle.Field == SeaField.Open ? null : new World(host.GraphicsDevice, ShoreGround());
                stonework = battle.Field == SeaField.Harbour ? Stonework() : Array.Empty<VertexPNCT>();
            }
            return shore;
        }
    }

    static readonly Vector2[] Skerries = { new(-60, 40), new(70, 10) };

    Terrain ShoreGround()
    {
        var field = battle.Field;
        bool harbour = field == SeaField.Harbour, estuary = field == SeaField.Estuary;
        static float Noise(float x, float z, float size, int seed) => Terrain.Noise(x / size, z / size, seed);
        static float Smooth(float a, float b, float v) => MathHelper.SmoothStep(0, 1, MathHelper.Clamp((v - a) / (b - a), 0, 1));
        // metres inland of the waterline (below 0: out to sea). The line only ever wanders landward of where ships ground.
        float Inland(float x, float z) => (estuary ? MathF.Abs(x) - 80 : z - 110) - 6 + Noise(x, z, 34, 5) * 5 + Noise(x, z, 11, 6) * 2;
        float Height(float x, float z)
        {
            if (harbour) return z < 104.5f ? -5 : 2.1f + Smooth(130, 165, z) * 3.5f + Smooth(165, 240, z) * (14 + 7 * Noise(x, z, 50, 3));
            float s = Inland(x, z);
            float h = s < 0 ? MathF.Max(-5, s * 0.22f)
                : Smooth(0, 9, s) * 1.1f + Smooth(10, 24, s) * 2.2f + Smooth(30, 130, s) * (9 + 8 * Noise(x, z, 55, 3))
                  + Smooth(8, 20, s) * (Noise(x, z, 17, 4) * 1.1f + Noise(x, z, 6, 7) * 0.35f)
                  + Smooth(190, 260, MathF.Max(MathF.Abs(x), z)) * 12 * Smooth(0, 20, s); // the far edge stands up, so no gap shows under the sky
            if (field == SeaField.Coastal)
                foreach (var rock in Skerries)
                    if (Vector2.Distance(new(x, z), rock) is var r && r < 11) h = MathF.Max(h, 2 - r * 0.28f + Noise(x, z, 2.5f, 8) * 0.9f);
            return h;
        }
        Vector3 Tint(Vector2 p, Vector3 grass)
        {
            float h = Height(p.X, p.Y), n = Noise(p.X, p.Y, 3, 9);
            if (harbour) return p.Y < 160 ? Vector3.Lerp(new(0.5f, 0.45f, 0.38f), new(0.42f, 0.37f, 0.3f), 0.5f + n) : grass;
            if (field == SeaField.Coastal && Skerries.Any(r => Vector2.Distance(p, r) < 13))
                return Vector3.Lerp(new(0.2f, 0.2f, 0.2f), new(0.46f, 0.43f, 0.45f), Smooth(0, 0.8f, h)) * (1 + n * 0.12f); // wet and bare rock
            var wet = estuary ? new Vector3(0.3f, 0.26f, 0.18f) : new Vector3(0.52f, 0.45f, 0.32f);
            var dry = estuary ? new Vector3(0.5f, 0.46f, 0.28f) : new Vector3(0.74f, 0.66f, 0.47f);
            var c = Vector3.Lerp(wet, dry, Smooth(0.1f, 0.7f, h));
            return Vector3.Lerp(c, grass, Smooth(0.8f, 1.8f, h + n * 0.7f)) * (1 + n * 0.05f);
        }

        var plants = new List<Foliage>();
        var rng = new Random(41);
        float Jitter(float by) => (rng.NextSingle() - 0.5f) * by;
        void Put(FoliageKind kind, float x, float z, float scale) => plants.Add(new(kind, new(x, z), scale, 0, rng.Next()));
        if (harbour)
        {
            // a close-built front on the quay street, broken by lanes; looser houses and gardens climbing behind; the church
            var church = new Vector2(26, 134);
            void Row(float z, float gap, float wander, float size, int skip)
            {
                for (float x = -190; x < 190; x += gap * (0.85f + rng.NextSingle() * 0.4f))
                {
                    float px = x + Jitter(1), pz = z + Jitter(wander) + Noise(x, z, 40, 13) * wander;
                    if (rng.Next(skip) == 0) { Put(rng.Next(2) == 0 ? FoliageKind.Broadleaf : FoliageKind.Bush, px, pz + 2, 0.8f); x += 2; continue; }
                    if (Vector2.Distance(new(px, pz), church) > 13) Put(FoliageKind.House, px, pz, size + rng.NextSingle() * 0.4f);
                }
            }
            Row(116, 6.2f, 1.5f, 1.15f, 9);
            Row(128, 8.5f, 6, 0.9f, 5);
            Row(143, 10, 8, 0.8f, 4);
            Row(157, 14, 9, 0.75f, 3);
            Put(FoliageKind.Landmark, church.X, church.Y, 1.35f);
            for (float x = -180; x < 180; x += 23) Put(FoliageKind.Wagon, x + Jitter(12), 109 + Jitter(2), 1);
            for (int i = 0; i < 500; i++) Put(rng.Next(3) == 0 ? FoliageKind.Pine : FoliageKind.Broadleaf, Jitter(520), 166 + rng.NextSingle() * 95, 0.8f + rng.NextSingle() * 0.6f);
        }
        else
        {
            for (float z = -200; z < 260; z += 4.5f)
                for (float x = -250; x < 250; x += 4.5f)
                {
                    float px = x + Jitter(4), pz = z + Jitter(4), s = Inland(px, pz);
                    float copse = Noise(px, pz, 26, 12), roll = rng.NextSingle();
                    if (s < -1 || s > 150) continue;
                    if (s < 5) { if (roll < (estuary ? 0.4f : 0.05f)) Put(estuary ? FoliageKind.Reed : FoliageKind.Marram, px, pz, 0.8f + rng.NextSingle() * 0.7f); }
                    else if (s < 13) { if (roll < 0.14f) Put(roll < 0.02f ? FoliageKind.Rock : roll < 0.08f ? FoliageKind.Bush : FoliageKind.Marram, px, pz, 0.7f + rng.NextSingle() * 0.6f); }
                    else if (copse > 0.05f && roll < 0.55f) Put(roll < 0.2f ? FoliageKind.Pine : FoliageKind.Broadleaf, px, pz, 0.75f + rng.NextSingle() * 0.6f);
                    else if (roll < 0.04f) Put(FoliageKind.Bush, px, pz, 0.7f + rng.NextSingle() * 0.7f);
                }
            if (field == SeaField.Coastal)
                foreach (var rock in Skerries)
                    for (int i = 0; i < 46; i++) Put(FoliageKind.Rock, rock.X + Jitter(13), rock.Y + Jitter(13), i < 6 ? 2 + rng.NextSingle() : 0.6f + rng.NextSingle() * 1.2f);
        }
        return new Terrain(7, 270, 2.5f, Height, _ => float.MaxValue, plants, Tint, grass: true, style: harbour ? "league_lagoon" : null);
    }

    void DrawCoast()
    {
        if (battle.Field != SeaField.Harbour || stonework.Length == 0) return;
        units3D.Reserve(stonework.Length);
        Array.Copy(stonework, 0, units3D.A, units3D.N, stonework.Length);
        units3D.N += stonework.Length;
    }

    /// The harbour's quay with its piles and bollards, and the mole with its beacon.
    VertexPNCT[] Stonework()
    {
        var o = new List<VertexPNCT>();
        var rng = new Random(23);
        void Box(float x0, float y0, float z0, float x1, float y1, float z1, Color col, bool textured = false)
        {
            Vector3 P(int i) => new((i & 1) == 0 ? x0 : x1, (i & 2) == 0 ? y0 : y1, (i & 4) == 0 ? z0 : z1);
            void Face(int a, int b, int c, int d, Vector3 n, float shade)
            {
                var tint = Color.Lerp(col, Color.Black, shade);
                tint.A = 0;
                foreach (int i in new[] { a, b, c, a, c, d })
                    o.Add(new(P(i), n, tint, textured ? new(SparU + P(i).X / 4 % 0.5f, P(i).Y / 4) : Vector2.Zero));
            }
            Face(2, 3, 7, 6, Vector3.Up, 0);
            Face(0, 1, 3, 2, -Vector3.UnitZ, 0.06f);
            Face(4, 5, 7, 6, Vector3.UnitZ, 0.2f);
            Face(0, 4, 6, 2, -Vector3.UnitX, 0.14f);
            Face(1, 5, 7, 3, Vector3.UnitX, 0.14f);
        }
        Color stone = new(132, 124, 110), cap = new(164, 154, 136), timber = new(96, 68, 44);
        Color Worn() => Color.Lerp(stone, rng.Next(3) == 0 ? new Color(96, 100, 82) : Color.Black, rng.NextSingle() * 0.3f);
        /// Courses of separate blocks, joints staggered, on the faces that show.
        void Masonry(float x0, float x1, float z0, float z1, float top)
        {
            Box(x0, -3, z0 + 0.15f, x1, top - 0.05f, z1 - 0.15f, new(70, 66, 60));
            for (float y = -1.1f, row = 0; y < top - 0.1f; y += 0.55f, row++)
                for (float x = x0 - row % 2 * 0.8f; x < x1;)
                {
                    float w = 1.2f + rng.NextSingle() * 1.1f, a = MathF.Max(x0, x), b = MathF.Min(x1, x + w - 0.08f), h = MathF.Min(top, y + 0.48f);
                    if (b > a) { Box(a, y, z0, b, h, z0 + 0.3f, Worn()); Box(a, y, z1 - 0.3f, b, h, z1, Worn()); }
                    x += w;
                }
            for (float x = x0; x < x1; x += 1.4f) Box(x, top - 0.08f, z0 - 0.15f, MathF.Min(x1, x + 1.32f), top + 0.2f, z1 + 0.15f, Color.Lerp(cap, Color.Black, rng.NextSingle() * 0.16f));
        }
        Masonry(-210, 210, 100, 105.5f, 2.1f);
        for (float x = -208; x < 208; x += 4.6f)
        {
            Box(x, -3, 99.2f, x + 0.35f, 2.9f, 99.6f, timber, true); // a pile
            if ((int)x % 3 == 0) Box(x + 2, 2.3f, 100.4f, x + 2.4f, 2.85f, 100.8f, new(48, 44, 42)); // a bollard
        }
        for (float x = -200; x < 200; x += 7 + rng.NextSingle() * 11) // cargo waiting on the quay
            for (int i = rng.Next(1, 5); i > 0; i--)
            {
                float s = 0.35f + rng.NextSingle() * 0.25f, cx = x + rng.NextSingle() * 2.4f, cz = 102.5f + rng.NextSingle() * 2;
                Box(cx - s, 2.2f, cz - s, cx + s, 2.2f + s * 1.8f, cz + s, Color.Lerp(new Color(132, 96, 58), Color.Black, rng.NextSingle() * 0.3f), true);
            }
        Masonry(-80, 5, 57.5f, 62.5f, 1.7f);
        for (float x = -80; x < 5; x += 3.2f) Box(x, 1.9f, 61.6f, x + 1.8f, 2.8f, 62.5f, Worn()); // the parapet's teeth
        Masonry(5, 12, 56.5f, 63.5f, 3.3f);
        for (int i = 0; i < 12; i++) // the beacon, drawing in as it rises
        {
            float y = 3.5f + i * 0.55f, r = 1.9f - i * 0.05f;
            Box(8.5f - r, y, 60 - r, 8.5f + r, y + 0.5f, 60 + r, Worn());
        }
        Box(6.8f, 10.1f, 58.3f, 10.2f, 10.5f, 61.7f, cap);
        Box(7.8f, 10.5f, 59.3f, 9.2f, 11.7f, 60.7f, new(255, 190, 90));
        Box(7.2f, 11.7f, 58.7f, 9.8f, 12.1f, 61.3f, new(122, 62, 48));
        return o.ToArray();
    }
}
