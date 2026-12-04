using Microsoft.Xna.Framework;

namespace Ironfield;

/// Each people's yard (Campaign/ArenaDefs.cs): what stands round the fighting ground. Brevon keeps the tourney lists
/// (World.Arena.cs); the others are built here. Drawing only.
partial class World
{
    /// A box standing on the ground at (x, z): `w` along x, `d` along z, `h` high, raised by `up`.
    void Block(Mesh m, float x, float z, float w, float d, float h, Color c, float yaw = 0, float up = 0) =>
        m.Box(new Vector3(x, t.Height(new Vector2(x, z)) + up, z), w, d, h, yaw, c);

    /// Spots every `step` round a square of half-side `half`, each with the yaw that lies along its side.
    static IEnumerable<(float X, float Z, float Yaw)> Square(float half, float step)
    {
        for (float a = -half; a < half - 0.01f; a += step)
        {
            yield return (a, -half, 0); yield return (-a, half, 0);
            yield return (half, a, MathHelper.PiOver2); yield return (-half, -a, MathHelper.PiOver2);
        }
    }

    static IEnumerable<(float X, float Z, float Yaw)> Round(float r, int n)
    {
        for (int i = 0; i < n; i++)
        {
            float a = i * MathF.Tau / n;
            yield return (MathF.Cos(a) * r, MathF.Sin(a) * r, a + MathHelper.PiOver2);
        }
    }

    void Banner(Mesh m, float x, float z, Color cloth, Color trim, float high = 5)
    {
        Block(m, x, z, 0.16f, 0.16f, high, new Color(92, 66, 42));
        Block(m, x + 0.55f, z, 1, 0.07f, 1.7f, cloth, up: high - 1.8f);
        Block(m, x + 0.55f, z, 1, 0.09f, 0.25f, trim, up: high - 1.1f);
    }

    /// Vespra: a walled stone court, columns with rose banners, a ring of inlay where the duellists meet.
    void BuildRoseCourt(Mesh m, Random rng)
    {
        Color stone = new(168, 156, 142), dark = new(104, 94, 88), rose = new(158, 34, 52), gold = new(206, 168, 84);
        Block(m, 0, 0, 31, 31, 0.03f, new Color(150, 128, 116)); // paving
        foreach (var (x, z, yaw) in Square(16, 4))
            Block(m, x + (yaw == 0 ? 2 : 0), z + (yaw == 0 ? 0 : 2), 4, 0.8f, 1.2f, Jitter(stone, rng, 0.05f), yaw);
        foreach (var (x, z, _) in Square(16, 8))
        {
            Block(m, x, z, 1.1f, 1.1f, 4.6f, stone);
            Block(m, x, z, 1.5f, 1.5f, 0.4f, dark, up: 4.6f);
            Banner(m, x * 0.93f, z * 0.93f, rose, gold, 4.2f);
        }
        foreach (var (x, z, yaw) in Round(8.5f, 36)) Block(m, x, z, 1.4f, 0.35f, 0.07f, rose, yaw);
        foreach (var (x, z, yaw) in Round(9.2f, 36)) Block(m, x, z, 1.5f, 0.3f, 0.06f, dark, yaw);
    }

    /// The Skarlands: hides pegged out and hazel stakes marking the ring, old stones beyond it.
    void BuildHolmgang(Mesh m, Random rng)
    {
        Color hide = new(150, 112, 78), wood = new(98, 72, 46), stone = new(112, 116, 118), rope = new(190, 170, 128);
        foreach (var (x, z, yaw) in Round(7.4f, 20)) Block(m, x, z, 2.1f, 0.9f, 0.06f, Jitter(hide, rng, 0.16f), yaw);
        foreach (var (x, z, yaw) in Round(7.6f, 16))
        {
            Block(m, x, z, 0.2f, 0.2f, 1.15f, wood);
            Block(m, x, z, 2.9f, 0.06f, 0.06f, rope, yaw, 0.85f);
        }
        foreach (var (x, z, yaw) in Round(15, 11))
            Block(m, x, z, 1.2f, 0.8f, 2.2f + rng.NextSingle() * 2, Jitter(stone, rng, 0.1f), yaw);
        foreach (var (x, z, _) in Round(11, 4)) Banner(m, x, z, new Color(42, 88, 74), new Color(214, 206, 180), 4.4f);
    }

    /// Qadir: a sandstone court with stepped crenels and striped awnings along the sides.
    void BuildSandCourt(Mesh m, Random rng)
    {
        Color sand = new(214, 178, 122), shade = new(172, 132, 88), blue = new(36, 118, 140), cream = new(236, 222, 188);
        Block(m, 0, 0, 35, 35, 0.03f, new Color(184, 152, 106)); // raked sand
        foreach (var (x, z, yaw) in Square(18, 4))
        {
            float cx = x + (yaw == 0 ? 2 : 0), cz = z + (yaw == 0 ? 0 : 2);
            Block(m, cx, cz, 4, 1, 2.4f, Jitter(sand, rng, 0.04f), yaw);
            Block(m, cx, cz, 1.4f, 1.1f, 0.7f, shade, yaw, 2.4f);
            Block(m, cx, cz, 4.05f, 1.05f, 0.25f, blue, yaw, 1.7f);
        }
        foreach (int side in new[] { -1, 1 })
            for (float z = -10; z <= 10; z += 10)
            {
                foreach (float dz in new[] { -2.5f, 2.5f }) Block(m, side * 14, z + dz, 0.18f, 0.18f, 3.2f, shade);
                for (int s = 0; s < 5; s++) Block(m, side * 15.2f, z - 2.4f + s * 1.2f, 3, 1.2f, 0.18f, s % 2 == 0 ? blue : cream, up: 3.2f);
            }
    }

    /// Naryn: open grass, horse-tail standards, felt tents and straw butts.
    void BuildRidingGround(Mesh m, Random rng)
    {
        Color felt = new(222, 212, 190), red = new(176, 62, 40), wood = new(110, 80, 50), straw = new(204, 176, 96), hair = new(48, 40, 36);
        foreach (var (x, z, _) in Round(34, 12))
        {
            Block(m, x, z, 0.16f, 0.16f, 4.4f, wood);
            Block(m, x, z, 0.55f, 0.55f, 1.1f, Jitter(hair, rng, 0.2f), up: 3.4f);
            Block(m, x, z, 0.3f, 0.3f, 0.3f, red, up: 4.4f);
        }
        foreach (var (x, z, _) in Round(43, 6))
        {
            var p = new Vector3(x, t.Height(new Vector2(x, z)), z);
            m.Frustum(p, p + Vector3.Up * 2.2f, 3.4f, 3.2f, 10, felt, rng);
            m.Frustum(p + Vector3.Up * 2.2f, p + Vector3.Up * 3.9f, 3.5f, 0.4f, 10, Jitter(felt, rng, 0.06f), rng);
            m.Frustum(p + Vector3.Up * 1.5f, p + Vector3.Up * 1.85f, 3.45f, 3.4f, 10, red, rng);
        }
        foreach (int side in new[] { -1, 1 })
            for (float z = -18; z <= 18; z += 12)
            {
                Block(m, side * 24, z, 0.6f, 1.8f, 1.8f, straw);
                Block(m, side * 23.65f, z, 0.1f, 0.9f, 0.9f, red, up: 0.45f);
                Block(m, side * 23.58f, z, 0.1f, 0.35f, 0.35f, felt, up: 0.72f);
            }
    }

    /// Brinemere: a plank raft moored in open water; what is off the planks is out of the bout.
    void BuildRaftYard(Mesh m, Random rng)
    {
        Color water = new(46, 92, 112), deep = new(36, 74, 96), plank = new(152, 116, 76), post = new(84, 62, 44), cloth = new(122, 56, 128);
        const float Half = 8, Far = 30;
        for (float x = -Far; x < Far; x += 2)
            for (float z = -Far; z < Far; z += 2)
                if (MathF.Abs(x + 1) > Half || MathF.Abs(z + 1) > Half)
                    Block(m, x + 1, z + 1, 2, 2, 0.09f, rng.Next(5) == 0 ? deep : water);
        for (float x = -Half; x < Half; x += 1)
            Block(m, x + 0.5f, 0, 0.94f, Half * 2, 0.12f, Jitter(plank, rng, 0.12f));
        foreach (var (x, z, _) in Square(Half + 0.3f, 5.5f)) Block(m, x, z, 0.5f, 0.5f, 1.1f, post);
        foreach (var (x, z, _) in Round(22, 6))
        {
            Block(m, x, z, 1.8f, 4.6f, 0.7f, post, rng.NextSingle());
            Banner(m, x, z, cloth, new Color(222, 212, 186), 4);
        }
    }

    /// Tarn: a cloister garth, an arcade of grey pillars under a lintel, braziers at the corners.
    void BuildCloister(Mesh m, Random rng)
    {
        Color stone = new(150, 152, 158), dark = new(96, 98, 108), slate = new(72, 80, 96), ember = new(236, 140, 52), iron = new(48, 50, 54);
        foreach (var (x, z, _) in Square(15, 3)) Block(m, x, z, 0.65f, 0.65f, 3, Jitter(stone, rng, 0.04f));
        foreach (var (x, z, yaw) in Square(15, 3))
        {
            float cx = x + (yaw == 0 ? 1.5f : 0), cz = z + (yaw == 0 ? 0 : 1.5f);
            if (MathF.Abs(cx) > 15.1f || MathF.Abs(cz) > 15.1f) continue;
            Block(m, cx, cz, 3.1f, 0.8f, 0.5f, dark, yaw, 3);
            Block(m, cx, cz, 3.2f, 1.5f, 0.25f, slate, yaw, 3.5f);
        }
        foreach (var (x, z) in new[] { (-10f, -10f), (10f, -10f), (-10f, 10f), (10f, 10f) })
        {
            Block(m, x, z, 0.5f, 0.5f, 1.1f, iron);
            Block(m, x, z, 0.8f, 0.8f, 0.3f, iron, up: 1.1f);
            var p = new Vector3(x, t.Height(new Vector2(x, z)) + 1.4f, z);
            m.Frustum(p, p + Vector3.Up * 0.8f, 0.35f, 0.04f, 5, ember, rng);
        }
        foreach (var (x, z, yaw) in Round(8, 8)) Block(m, x, z, 1.6f, 0.5f, 0.06f, dark, yaw);
    }
}
