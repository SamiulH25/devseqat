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
                    if (Vector2.Distance(new(px, pz), church) > 13) Put(FoliageKind.House, px, pz, size + MathF.Pow(rng.NextSingle(), 2) * 0.9f); // mostly small, here and there a great one
                }
            }
            Row(116, 6.2f, 3, 0.95f, 7);
            Row(128, 8.5f, 6, 0.9f, 5);
            Row(143, 10, 8, 0.8f, 4);
            Row(157, 14, 9, 0.75f, 3);
            Put(FoliageKind.Landmark, church.X, church.Y, 1.35f);
            for (int i = 0; i < 500; i++) Put(rng.Next(3) == 0 ? FoliageKind.Pine : FoliageKind.Broadleaf, Jitter(520), 166 + rng.NextSingle() * 95, 0.8f + rng.NextSingle() * 0.6f);
        }
        else
        {
            for (float z = -200; z < 260; z += 4.5f)
                for (float x = -250; x < 250; x += 4.5f)
                {
                    float px = x + Jitter(4), pz = z + Jitter(4), s = Inland(px, pz);
                    float copse = Noise(px, pz, 26, 12), roll = rng.NextSingle();
                    if (s < -3 || s > 150) continue;
                    if (s < 2) { if (roll < 0.3f) Put(roll < 0.2f ? FoliageKind.Rock : FoliageKind.Driftwood, px, pz, 0.5f + rng.NextSingle() * 0.9f); } // the tide line
                    else if (s < 5) { if (roll < (estuary ? 0.4f : 0.05f)) Put(estuary ? FoliageKind.Reed : FoliageKind.Marram, px, pz, 0.8f + rng.NextSingle() * 0.7f); }
                    else if (s < 13) { if (roll < 0.14f) Put(roll < 0.02f ? FoliageKind.Rock : roll < 0.08f ? FoliageKind.Bush : FoliageKind.Marram, px, pz, 0.7f + rng.NextSingle() * 0.6f); }
                    else if (copse > 0.05f && roll < 0.55f) Put(roll < 0.2f ? FoliageKind.Pine : FoliageKind.Broadleaf, px, pz, 0.75f + rng.NextSingle() * 0.6f);
                    else if (roll < 0.04f) Put(FoliageKind.Bush, px, pz, 0.7f + rng.NextSingle() * 0.7f);
                }
            if (field == SeaField.Coastal)
                foreach (var rock in Skerries)
                {
                    for (int i = 0; i < 110; i++) // two or three great stones, then broken stuff down to the water
                        Put(FoliageKind.Rock, rock.X + Jitter(17), rock.Y + Jitter(17), i < 3 ? 2.4f + rng.NextSingle() : 0.25f + MathF.Pow(rng.NextSingle(), 3) * 1.4f);
                    for (int i = 0; i < 18; i++) Put(FoliageKind.Marram, rock.X + Jitter(9), rock.Y + Jitter(9), 0.8f + rng.NextSingle());
                }
        }
        // where the water meets the land, for the surf (DrawCoast)
        surf.Clear();
        if (!harbour)
        {
            if (estuary)
                foreach (float bank in new[] { -1f, 1f })
                    Trace(z => new(bank * Edge(x => Height(bank * x, z), 70, 110), z), -190, 190);
            else
            {
                Trace(x => new(x, Edge(z => Height(x, z), 95, 135)), -190, 190);
                foreach (var rock in Skerries)
                {
                    var ring = new List<Vector2>();
                    for (int i = 0; i <= 40; i++)
                    {
                        var way = new Vector2(MathF.Cos(i * MathF.Tau / 40), MathF.Sin(i * MathF.Tau / 40));
                        ring.Add(rock + way * Edge(r => Height(rock.X + way.X * r, rock.Y + way.Y * r), 14, 2));
                    }
                    surf.Add(ring.ToArray());
                }
            }
        }
        /// The distance between sea (`wet`) and land (`dry`) where the ground breaks the surface.
        static float Edge(Func<float, float> height, float wet, float dry)
        {
            for (int i = 0; i < 14; i++) { float mid = (wet + dry) / 2; if (height(mid) < 0) wet = mid; else dry = mid; }
            return wet;
        }
        void Trace(Func<float, Vector2> at, float from, float to)
        {
            var line = new List<Vector2>();
            for (float s = from; s <= to; s += 2) line.Add(at(s));
            surf.Add(line.ToArray());
        }
        return new Terrain(7, 270, 2.5f, Height, _ => float.MaxValue, plants, Tint, grass: true, style: harbour ? "league_lagoon" : null);
    }

    readonly List<Vector2[]> surf = new();

    /// Broken water along each shore and round each rock, running in and drawing back.
    void Surf()
    {
        if (battle.Sea is not { } sea) return;
        float now = battle.Time;
        foreach (var line in surf)
            for (int ribbon = 0; ribbon < 2; ribbon++) // the wave on the sand and the one behind it
            {
                (Vector3 In, Vector3 Out) At(int i)
                {
                    Vector2 here = line[i], along = line[Math.Min(i + 1, line.Length - 1)] - line[Math.Max(i - 1, 0)];
                    var off = Vector2.Normalize(new Vector2(-along.Y, along.X));
                    if (sea.Height(here, now) > 100) off = -off;
                    float run = MathF.Sin(now * 0.9f + here.X * 0.09f + here.Y * 0.07f + ribbon * 2.4f);
                    float ragged = MathF.Sin(here.X * 1.7f + here.Y * 2.3f + now) * MathF.Sin(here.X * 0.53f - here.Y * 0.71f);
                    var mid = here + off * (run * 0.9f + ragged * 0.35f + (ribbon - 0.5f) * 1.7f);
                    float half = MathF.Max(0, 0.16f + ragged * 0.2f + run * 0.12f - ribbon * 0.06f);
                    Vector3 P(Vector2 p) => new(p.X, MathF.Max(0.1f, sea.Height(p, now)) + 0.2f, p.Y);
                    return (P(mid - off * half), P(mid + off * half));
                }
                if (Vector2.DistanceSquared(line[line.Length / 2], focusAt) > 400 * 400) continue;
                for (int i = 0; i + 1 < line.Length; i++)
                {
                    if (Vector2.DistanceSquared(line[i], focusAt) > 190 * 190) continue;
                    var (a, b) = (At(i), At(i + 1));
                    Quad3D(a.In, b.In, b.Out, a.Out, Vector3.UnitY, Color.Lerp(FoamCol, SeaCrestCol, 0.3f + 0.25f * ribbon));
                }
            }
    }

    Vector2 focusAt => new(focusPoint.X, focusPoint.Z);

    void DrawCoast()
    {
        Surf();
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
            if ((int)x % 3 == 0) { Post(x + 2.2f, 100.7f, 2.25f, 2.75f, 0.2f, timber); Post(x + 2.2f, 100.7f, 2.75f, 2.9f, 0.28f, new(60, 54, 50)); } // a bollard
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
        // the mole's foot: tumbled blocks down into the water, seaward and lee
        for (float x = -81; x < 13; x += 0.8f)
            foreach (float edge in new[] { 57.5f, 62.5f })
                for (int i = 0; i < 2; i++)
                {
                    float out2 = (edge < 60 ? -1 : 1) * (0.2f + i * 0.9f + rng.NextSingle() * 0.5f), s = 0.35f + rng.NextSingle() * 0.45f;
                    Rock(x + rng.NextSingle(), 0.35f - i * 0.5f, edge + out2, s, Worn());
                }
        // jetties on their piles, boats alongside, folk at work on them
        foreach (float x in Jetties)
        {
            for (float z = 92; z < 100; z += 0.62f) Box(x - 1.6f, 1.15f, z, x + 1.6f, 1.35f, z + 0.52f, Color.Lerp(new Color(128, 96, 62), Color.Black, rng.NextSingle() * 0.3f), true);
            for (float z = 92.3f; z < 100; z += 2.5f)
                foreach (float side in new[] { -1.6f, 1.6f }) Post(x + side, z, -3, 1.9f, 0.2f, timber);
            for (int step = 0; step < 4; step++) Box(x - 1.2f, 1.2f, 98.2f + step * 0.5f, x + 1.2f, 1.35f + (step + 1) * 0.2f, 98.7f + step * 0.5f, cap); // up to the quay
            Folk(x + rng.NextSingle() - 0.5f, 1.35f, 93.5f + rng.NextSingle() * 3);
        }
        foreach (float x in Jetties)
            for (float side = -1; side <= 1; side += 2)
                if (rng.Next(4) > 0) Boat(x + side * (3 + rng.NextSingle()), 93.5f + rng.NextSingle() * 3, 2 + rng.NextSingle() * 1.2f);
        for (float x = -170; x < 180; x += 21 + rng.NextSingle() * 16) Boat(x, 98 + rng.NextSingle(), 1.6f + rng.NextSingle(), across: true);
        foreach (float x in new[] { -96f, -12f, 88f }) // cranes, jib out over the water with a bale in the sling
        {
            Box(x - 1.1f, 2.2f, 101.4f, x + 1.1f, 2.7f, 103.6f, timber, true);
            Post(x, 102.5f, 2.7f, 8.4f, 0.32f, timber);
            for (int i = 0; i <= 14; i++) // the jib, stepped out and up
            {
                float t = i / 14f, y = 6.4f + t * 3, z = 102.5f - t * 5.5f;
                Box(x - 0.18f, y, z - 0.25f, x + 0.18f, y + 0.34f, z + 0.25f, timber, true);
            }
            Box(x - 0.05f, 4.2f, 96.95f, x + 0.05f, 9.4f, 97.05f, new(185, 164, 119));
            Box(x - 0.6f, 3.2f, 96.4f, x + 0.6f, 4.3f, 97.6f, new(176, 150, 106), true);
            Folk(x + 1.8f, 2.2f, 101.6f);
        }
        for (float x = -180; x < 185; x += 6 + rng.NextSingle() * 13)
            for (int i = rng.Next(1, 4); i > 0; i--) Folk(x + rng.NextSingle() * 2, 2.25f, 101.2f + rng.NextSingle() * 3.8f);
        return o.ToArray();

        void Post(float x, float z, float y0, float y1, float r, Color col) // eight-sided
        {
            for (int i = 0; i < 8; i++)
            {
                Vector3 At(int k, float y) => new(x + MathF.Cos(k * MathF.Tau / 8) * r, y, z + MathF.Sin(k * MathF.Tau / 8) * r);
                var n = new Vector3(MathF.Cos((i + 0.5f) * MathF.Tau / 8), 0, MathF.Sin((i + 0.5f) * MathF.Tau / 8));
                Tri(At(i, y0), At(i + 1, y0), At(i + 1, y1), n, col);
                Tri(At(i, y0), At(i + 1, y1), At(i, y1), n, col);
                Tri(At(i, y1), At(i + 1, y1), new(x, y1, z), Vector3.Up, col);
            }
        }
        void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 n, Color col)
        {
            col.A = 0;
            o.Add(new(a, n, col, Vector2.Zero)); o.Add(new(b, n, col, Vector2.Zero)); o.Add(new(c, n, col, Vector2.Zero));
        }
        void Rock(float x, float y, float z, float s, Color col) // a lopsided eight-faced lump
        {
            float J() => (rng.NextSingle() - 0.5f) * s;
            Vector3 c = new(x, y, z), top = c + new Vector3(J(), s, J()), foot = c - Vector3.Up * s;
            var ring = new[] { c + new Vector3(s * 1.2f, J(), J()), c + new Vector3(J(), J(), s), c + new Vector3(-s * 1.2f, J(), J()), c + new Vector3(J(), J(), -s) };
            for (int i = 0; i < 4; i++)
                foreach (var tip in new[] { top, foot })
                {
                    var n = Vector3.Normalize((ring[i] + ring[(i + 1) % 4] + tip) / 3 - c);
                    Tri(ring[i], ring[(i + 1) % 4], tip, n, col);
                }
        }
        void Boat(float x, float z, float half, bool across = false) // a skiff riding at her rope
        {
            Vector3 P(float along, float wide, float y) => across ? new(x + along, y, z + wide) : new(x + wide, y, z + along);
            var plank = Color.Lerp(new Color(122, 84, 48), rng.Next(3) == 0 ? new Color(140, 60, 48) : Color.Black, rng.NextSingle() * 0.5f);
            float beam = half * 0.38f;
            var rim = new (float A, float W)[] { (half, 0), (half * 0.5f, beam), (-half * 0.6f, beam), (-half, beam * 0.5f), (-half, -beam * 0.5f), (-half * 0.6f, -beam), (half * 0.5f, -beam), (half, 0) };
            for (int i = 0; i + 1 < rim.Length; i++)
            {
                var (a, b) = (rim[i], rim[i + 1]);
                var n = Vector3.Normalize(P((a.A + b.A) / 2, (a.W + b.W) / 2, 0) - P(0, 0, 0));
                Vector3 hiA = P(a.A, a.W, 0.55f), hiB = P(b.A, b.W, 0.55f), loA = P(a.A * 0.75f, a.W * 0.6f, -0.1f), loB = P(b.A * 0.75f, b.W * 0.6f, -0.1f);
                Tri(loA, loB, hiB, n, plank); Tri(loA, hiB, hiA, n, plank);
                Tri(P(0, 0, 0.18f), P(a.A * 0.9f, a.W * 0.8f, 0.2f), P(b.A * 0.9f, b.W * 0.8f, 0.2f), Vector3.Up, Color.Lerp(plank, Color.Black, 0.35f)); // bottom boards
                Tri(hiA, hiB, P(b.A * 0.9f, b.W * 0.8f, 0.55f), Vector3.Up, cap); Tri(hiA, P(b.A * 0.9f, b.W * 0.8f, 0.55f), P(a.A * 0.9f, a.W * 0.8f, 0.55f), Vector3.Up, cap);
            }
            foreach (float seat in new[] { -0.3f, 0.2f })
            {
                Vector3 a = P(half * seat, -beam * 0.9f, 0.4f), b = P(half * seat, beam * 0.9f, 0.4f), c = P(half * seat + 0.25f, beam * 0.9f, 0.4f), d = P(half * seat + 0.25f, -beam * 0.9f, 0.4f);
                Tri(a, b, c, Vector3.Up, timber); Tri(a, c, d, Vector3.Up, timber);
            }
        }
        void Folk(float x, float y, float z) // someone about their work: legs, coat, head, hat
        {
            var coats = new Color[] { new(150, 70, 56), new(74, 96, 128), new(122, 112, 74), new(96, 74, 52), new(168, 156, 130) };
            var coat = coats[rng.Next(coats.Length)];
            Box(x - 0.2f, y, z - 0.12f, x - 0.04f, y + 0.6f, z + 0.12f, new(60, 48, 40));
            Box(x + 0.04f, y, z - 0.12f, x + 0.2f, y + 0.6f, z + 0.12f, new(60, 48, 40));
            Box(x - 0.28f, y + 0.6f, z - 0.17f, x + 0.28f, y + 1.3f, z + 0.17f, coat);
            Box(x - 0.15f, y + 1.3f, z - 0.15f, x + 0.15f, y + 1.62f, z + 0.15f, new(204, 160, 124));
            Box(x - 0.2f, y + 1.62f, z - 0.2f, x + 0.2f, y + 1.74f, z + 0.2f, Color.Lerp(coat, Color.Black, 0.45f));
        }
    }

    static readonly float[] Jetties = { -142, -68, -34, 34, 66, 128 };
}
