using Microsoft.Xna.Framework;

namespace Ironfield;

/// The binding stones of the Underlain: a great carved stone in a ring of small ones. It leans as the land is drained,
/// the ground round it dies, and when the thing wakes it lies broken over a hole. Drawing only, from `CampaignState.Bindings`.
sealed partial class MapLife
{
    readonly List<(int Kind, Vector2 Pos, int Stage)> bindings = new();

    public void SetBindings(IEnumerable<(int Kind, Vector2 Pos, int Stage)> list)
    {
        bindings.Clear();
        bindings.AddRange(list);
    }

    static readonly Color OldStone = new(150, 148, 136), OldDark = new(94, 94, 88), Moss = new(86, 112, 58), DeadEarth = new(86, 70, 56),
        Ash = new(52, 44, 40), DeadWood = new(112, 98, 84), Bone = new(214, 204, 176), Pit = new(14, 10, 10);
    /// The road's tag (world.glsl `trodden`): snow does not lie on it, so the dead ground shows in winter too.
    static readonly Vector2 BadGround = new(0, -0.25f);
    /// Each one's own light in the carving: Sallow's, Harrock's, Gorm's.
    static readonly Color[] Marks = { new(170, 230, 90), new(240, 200, 90), new(255, 120, 40) };

    void BuildBindings()
    {
        foreach (var (kind, pos, stage) in bindings)
        {
            var r = new Random(kind * 977 + 31);
            var b = new Vector3(pos.X, this.t.Height(pos), pos.Y);
            const float k = 1.6f; // big enough to read at the map's zoom
            Vector3 On(float a, float d) { var p = pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * d * k; return new Vector3(p.X, this.t.Height(p), p.Y); }
            mesh.Tag = BadGround;
            DeadLand(On, stage, new Random(kind * 389 + 7));
            mesh.Tag = Vector2.Zero;
            for (int i = 0; i < 9; i++) // the ring: weathered fingers, none the same, falling as the thing stirs
            {
                float a = i * MathF.Tau / 9 + r.NextSingle() * 0.2f, h = (0.9f + r.NextSingle() * 0.9f) * k;
                var foot = On(a, 3.5f);
                var tip = foot + new Vector3((r.NextSingle() - 0.5f) * 0.4f, h, (r.NextSingle() - 0.5f) * 0.4f);
                if (stage >= 3 || stage == 2 && i % 3 == 0) tip = foot + new Vector3(MathF.Cos(a) * h, 0.25f * k, MathF.Sin(a) * h);
                mesh.Frustum(foot, tip, 0.36f * k, 0.17f * k, 5, i % 2 == 0 ? OldStone : OldDark, r);
                if (stage == 0) mesh.Lump(foot + Vector3.Up * 0.1f, new Vector3(0.5f, 0.28f, 0.5f) * k, Moss, r, 0.35f);
            }
            if (stage >= 3) // broken over the hole it left
            {
                mesh.Tag = BadGround;
                mesh.Lump(b + Vector3.Up * 0.1f, new Vector3(2.3f, 0.2f, 2.1f) * k, Pit, r, 0.15f);
                for (int i = 0; i < 14; i++) // the earth it threw out
                    mesh.Lump(On(i * MathF.Tau / 14, 2.1f + r.NextSingle() * 0.3f) + Vector3.Up * 0.15f, new Vector3(0.6f, 0.5f, 0.6f) * k, Ash, r, 0.4f);
                mesh.Tag = Vector2.Zero;
                for (int i = 0; i < 3; i++) // the great stone in three pieces
                {
                    float a = i * 2.2f + 0.4f;
                    var from = On(a, 2.2f) + Vector3.Up * 0.5f * k;
                    mesh.Frustum(from, On(a + 0.5f, 3.0f) + Vector3.Up * 0.2f * k, 0.8f * k, 0.5f * k, 6, i == 1 ? OldDark : OldStone, r, true);
                }
                mesh.Lump(b + Vector3.Up * 0.3f, new Vector3(0.8f, 0.2f, 0.7f) * k, Marks[kind], r, 0.3f); // something still shines down there
                continue;
            }
            // The great stone: one tapering monolith, leaning further as the land fails.
            float lean = stage == 0 ? 0.02f : stage == 1 ? 0.14f : 0.34f;
            Vector3 At(float up) => b + new Vector3(up * lean, up, 0) * k;
            mesh.Frustum(At(-0.2f), At(2.6f), 1.15f * k, 0.8f * k, 6, OldStone, r);
            mesh.Frustum(At(2.6f), At(4.1f), 0.8f * k, 0.5f * k, 6, OldDark, r);
            mesh.Frustum(At(4.1f), At(4.8f), 0.5f * k, 0, 6, OldStone, r);
            if (stage == 0) mesh.Lump(At(0.2f), new Vector3(1.5f, 0.5f, 1.5f) * k, Moss, r, 0.35f);
            var light = Color.Lerp(OldDark, Marks[kind], stage == 0 ? 0.45f : 1);
            foreach (var (up, wide) in new[] { (1.3f, 0.5f), (1.9f, 1.0f), (2.5f, 0.35f), (3.1f, 0.7f) }) // the carving, on both faces
                for (int face = -1; face <= 1; face += 2)
                    mesh.Box(At(up) + new Vector3(0, 0, face * (1.14f - up * 0.14f) * k), wide * k, 0.2f * k, 0.2f * k, 0, light);
            if (stage >= 2) // split to the root
                mesh.Frustum(At(0.1f) + new Vector3(0, 0, 1.12f * k), At(3.4f) + new Vector3(0.2f, 0, 0.68f * k), 0.14f * k, 0.03f * k, 4, light, r);
        }
    }

    /// The country round a stone going bad: bare cracked earth, then dead trees, bones and a dry spring.
    void DeadLand(Func<float, float, Vector3> on, int stage, Random r)
    {
        if (stage == 0) return;
        const float k = 1.6f;
        int patches = stage == 1 ? 6 : 26;
        for (int i = 0; i < patches; i++)
        {
            float a = r.NextSingle() * MathF.Tau, d = i < patches / 3 ? r.NextSingle() * 3 : 3 + r.NextSingle() * (stage == 1 ? 3 : 13);
            mesh.Lump(on(a, d) + Vector3.Up * 0.04f, new Vector3(1.2f + r.NextSingle() * 1.8f, 0.1f, 1.0f + r.NextSingle() * 1.5f) * k, i % 3 == 0 ? Ash : DeadEarth, r, 0.45f);
        }
        var tag = mesh.Tag;
        mesh.Tag = Vector2.Zero;
        if (stage == 1) return;
        for (int i = 0; i < 16; i++) // dead trees
        {
            var foot = on(r.NextSingle() * MathF.Tau, 5 + r.NextSingle() * 11);
            var top = foot + new Vector3((r.NextSingle() - 0.5f) * 0.5f, 1.8f + r.NextSingle(), (r.NextSingle() - 0.5f) * 0.5f) * k;
            mesh.Frustum(foot, top, 0.22f * k, 0.05f * k, 4, DeadWood, r);
            for (int limb = 0; limb < 3; limb++)
            {
                var from = Vector3.Lerp(foot, top, 0.45f + limb * 0.2f);
                float a = r.NextSingle() * MathF.Tau;
                mesh.Frustum(from, from + new Vector3(MathF.Cos(a) * 0.8f, 0.5f, MathF.Sin(a) * 0.8f) * k, 0.09f * k, 0.01f, 3, DeadWood, r);
            }
        }
        for (int i = 0; i < 7; i++) // what did not get away
        {
            var at = on(r.NextSingle() * MathF.Tau, 4 + r.NextSingle() * 9);
            mesh.Lump(at + Vector3.Up * 0.15f, new Vector3(0.3f, 0.22f, 0.28f) * k, Bone, r, 0.2f);
            for (int rib = 0; rib < 3; rib++)
            {
                var from = at + new Vector3(0.45f + rib * 0.28f, 0, 0) * k;
                mesh.Frustum(from, from + new Vector3(0.05f, 0.4f, 0.28f) * k, 0.07f * k, 0.02f, 3, Bone, r);
            }
        }
        var spring = on(2.4f, 7.5f); // a dry spring: the ring of stones, cracked mud where water was
        mesh.Tag = tag;
        mesh.Lump(spring + Vector3.Up * 0.06f, new Vector3(1.5f, 0.1f, 1.3f) * k, Ash, r, 0.2f);
        for (int i = 0; i < 9; i++)
            mesh.Lump(spring + new Vector3(MathF.Cos(i * 0.7f) * 1.5f, 0.15f, MathF.Sin(i * 0.7f) * 1.3f) * k, new Vector3(0.35f, 0.28f, 0.35f) * k, OldDark, r, 0.35f);
    }
}
