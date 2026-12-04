using Microsoft.Xna.Framework;

namespace Ironfield;

/// 3D battlefield props for Living World arenas: Tournament Lists (palisade ring, heraldic pavilions, tilt rail),
/// Night Vigil standing stones & shrine braziers, and Ruin Delve broken arches (docs/pre-demo/LIVING_WORLD.md LW3, LW8, LW9).
partial class World
{
    /// Set by BattleScreen right before building a battle world; cleared immediately after (never touches campaign map checksum).
    public static BattleOptions? ArenaOptions;

    void BuildArenaProps(Mesh m)
    {
        var ao = ArenaOptions;
        if (ao == null || string.IsNullOrEmpty(ao.ArenaMode)) return;
        var rng = new Random(0x41234 + Rng.Of(ao.ArenaMode));

        switch (ao.ArenaMode)
        {
            case "lists":
            case "joust":
            case "archery":
                switch (ao.ArenaPeople)
                {
                    case "crimson": BuildRoseCourt(m, rng); break;
                    case "northern": BuildHolmgang(m, rng); break;
                    case "southern": BuildSandCourt(m, rng); break;
                    case "steppe": BuildRidingGround(m, rng); break;
                    case "league": BuildRaftYard(m, rng); break;
                    case "order": BuildCloister(m, rng); break;
                    default: BuildListsArena(m, ao, rng); break;
                }
                break;
            case "vigil":
                BuildVigilShrine(m, rng);
                break;
            case "delve":
                BuildRuinCourtyard(m, rng);
                break;
        }
    }

    void BuildListsArena(Mesh m, BattleOptions ao, Random rng)
    {
        bool wide = ao.ArenaMode is "joust" or "archery";
        float rx = wide ? 36f : 28f, rz = wide ? 44f : 32f;
        int segs = 20;
        var wood = new Color(122, 90, 56);
        var pale = new Color(224, 212, 186);

        // 1. Timber lists enclosure ring (leaving open gates at north & south ends).
        for (int i = 0; i < segs; i++)
        {
            float a0 = i * MathF.Tau / segs;
            float a1 = (i + 1) * MathF.Tau / segs;
            float midA = (a0 + a1) * 0.5f;
            // Open entryways at Z = +rz and Z = -rz
            if (MathF.Abs(MathF.Cos(midA)) < 0.18f) continue;

            var p0 = new Vector2(MathF.Cos(a0) * rx, MathF.Sin(a0) * rz);
            var p1 = new Vector2(MathF.Cos(a1) * rx, MathF.Sin(a1) * rz);
            var mid = (p0 + p1) * 0.5f;
            float len = Vector2.Distance(p0, p1);
            float yaw = MathF.Atan2(p1.Y - p0.Y, p1.X - p0.X);
            float y0 = t.Height(p0), ym = t.Height(mid);

            // Fence posts & double timber rails
            m.Box(new Vector3(p0.X, y0 - 0.1f, p0.Y), 0.24f, 0.24f, 1.45f, yaw, Jitter(wood, rng, 0.06f));
            m.Box(new Vector3(mid.X, ym + 0.52f, mid.Y), len, 0.10f, 0.14f, yaw, Jitter(wood, rng, 0.05f));
            m.Box(new Vector3(mid.X, ym + 1.05f, mid.Y), len, 0.10f, 0.14f, yaw, Jitter(wood, rng, 0.05f));
        }

        // 2. Colourful heraldic pavilions along the east & west sidelines flying attending lords' colours!
        var colours = new List<Color>();
        if (ao.SpectatorArms is { Count: > 0 })
            foreach (var h in ao.SpectatorArms) colours.Add(h.Cloth);
        if (colours.Count == 0)
        {
            colours.Add(Style.Sides[ao.Palette[0]].Cloth);
            colours.Add(Style.Sides[ao.Palette[1]].Cloth);
            colours.Add(new Color(172, 48, 48));
            colours.Add(new Color(44, 86, 152));
            colours.Add(new Color(188, 146, 54));
            colours.Add(new Color(46, 118, 72));
        }

        float[] zs = { -16f, 0f, 16f };
        int ci = 0;
        foreach (int side in new[] { -1, 1 })
        {
            foreach (float z in zs)
            {
                var col = colours[ci++ % colours.Count];
                var pos = new Vector2(side * (rx + 5.5f), z);
                float y = t.Height(pos);
                float yaw = side < 0 ? 0f : MathF.PI;

                // Pavilion canvas body + striped peaked roof
                m.Box(new Vector3(pos.X, y, pos.Y), 4.4f, 4.4f, 2.5f, yaw, pale);
                m.Box(new Vector3(pos.X, y + 2.5f, pos.Y), 4.8f, 4.8f, 0.35f, yaw, col);
                m.Frustum(new Vector3(pos.X, y + 2.85f, pos.Y), new Vector3(pos.X, y + 5.05f, pos.Y), 3.2f, 0.12f, 4, col, rng);

                // Tall heraldic pennant pole beside each pavilion
                var polePos = new Vector2(pos.X - side * 2.8f, z + 1.8f);
                float py = t.Height(polePos);
                m.Box(new Vector3(polePos.X, py, polePos.Y), 0.14f, 0.14f, 5.6f, 0f, wood);
                m.Box(new Vector3(polePos.X + 0.9f, py + 4.4f, polePos.Y), 1.8f, 0.06f, 0.85f, 0f, col);
                m.Box(new Vector3(polePos.X + 1.6f, py + 4.55f, polePos.Y), 0.6f, 0.06f, 0.45f, 0f, pale);
            }
        }

        // 3. Central wooden tilt barrier for mounted jousts (running north-south along X=0).
        if (ao.ArenaMode == "joust")
        {
            float y = t.Height(Vector2.Zero);
            Color c0 = Style.Sides[ao.Palette[0]].Cloth, c1 = Style.Sides[ao.Palette[1]].Cloth;
            m.Box(new Vector3(0f, y, 0f), 0.28f, 24f, 1.15f, 0f, wood);
            for (int k = -4; k <= 4; k++)
            {
                float kz = k * 2.5f;
                float ky = t.Height(new Vector2(0, kz));
                m.Box(new Vector3(0f, ky, kz), 0.36f, 0.36f, 1.38f, 0f, Jitter(wood, rng, 0.06f));
                m.Box(new Vector3(0f, ky + 0.35f, kz + 1.25f), 0.32f, 2.0f, 0.65f, 0f, (k & 1) == 0 ? c0 : c1);
            }
        }
    }

    void BuildVigilShrine(Mesh m, Random rng)
    {
        var stone = new Color(118, 120, 124);
        var moss = new Color(74, 88, 66);
        var ember = new Color(242, 134, 46);
        var iron = new Color(46, 48, 52);

        // Central saint's cairn & stone cross pillar
        float cy = t.Height(Vector2.Zero);
        m.Box(new Vector3(0, cy, 0), 2.8f, 2.8f, 0.7f, 0f, stone);
        m.Box(new Vector3(0, cy + 0.7f, 0), 1.6f, 1.6f, 0.6f, 0.2f, Jitter(stone, rng, 0.05f));
        m.Box(new Vector3(0, cy + 1.3f, 0), 0.55f, 0.55f, 2.6f, 0f, stone);
        m.Box(new Vector3(0, cy + 2.9f, 0), 1.7f, 0.42f, 0.42f, 0f, stone);

        // 4 lit iron braziers around the shrine
        for (int i = 0; i < 4; i++)
        {
            float a = i * MathF.PI * 0.5f + MathF.PI * 0.25f;
            var bp = new Vector2(MathF.Cos(a) * 5.5f, MathF.Sin(a) * 5.5f);
            float by = t.Height(bp);
            m.Box(new Vector3(bp.X, by, bp.Y), 0.45f, 0.45f, 1.2f, a, iron);
            m.Box(new Vector3(bp.X, by + 1.2f, bp.Y), 0.75f, 0.75f, 0.35f, a, iron);
            m.Frustum(new Vector3(bp.X, by + 1.5f, bp.Y), new Vector3(bp.X, by + 2.35f, bp.Y), 0.42f, 0.05f, 5, ember, rng);
        }

        // Outer ring of 8 weathered standing stones
        for (int i = 0; i < 8; i++)
        {
            float a = i * MathF.Tau / 8f;
            var sp = new Vector2(MathF.Cos(a) * 21f, MathF.Sin(a) * 21f);
            float sy = t.Height(sp);
            float h = 3.2f + (float)rng.NextDouble() * 1.8f;
            m.Box(new Vector3(sp.X, sy - 0.2f, sp.Y), 1.1f, 0.7f, h, a + 0.1f, Jitter(stone, rng, 0.08f));
            if (i % 2 == 0) m.Box(new Vector3(sp.X, sy + h * 0.35f, sp.Y), 1.16f, 0.76f, 0.4f, a + 0.1f, moss);
        }
    }

    void BuildRuinCourtyard(Mesh m, Random rng)
    {
        var stone = new Color(112, 108, 102);
        var dark = new Color(78, 76, 72);

        // Broken Older-World stone walls & fallen pillars around the courtyard
        for (int i = 0; i < 10; i++)
        {
            float a = i * MathF.Tau / 10f;
            if (MathF.Abs(MathF.Cos(a)) < 0.22f) continue; // open north/south approach
            var pos = new Vector2(MathF.Cos(a) * 23f, MathF.Sin(a) * 23f);
            float y = t.Height(pos);
            float yaw = a + MathF.PI * 0.5f;
            float h = 2.0f + (float)rng.NextDouble() * 2.4f;
            m.Box(new Vector3(pos.X, y - 0.1f, pos.Y), 5.2f, 0.95f, h, yaw, Jitter(stone, rng, 0.08f));
            // Broken crenel/pillar cap
            m.Box(new Vector3(pos.X, y + h - 0.1f, pos.Y), 1.5f, 1.05f, 0.9f, yaw, dark);
        }
        // Two weathered ruined pillars flanking the inner court
        foreach (float side in new[] { -11f, 11f })
        {
            var p = new Vector2(side, 0f);
            float y = t.Height(p);
            m.Box(new Vector3(p.X, y, p.Y), 1.3f, 1.3f, 4.2f, 0.15f, Jitter(stone, rng, 0.06f));
        }
    }
}
