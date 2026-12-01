using Microsoft.Xna.Framework;

namespace Ironfield;

/// What stands inside a besieged place (docs/pre-demo/SIEGES.md "As rebuilt"): paved streets and the square, the houses, barrels by
/// their doors, carts across the ways in, and the standard at the heart, in its holder's colours.
sealed partial class World
{
    /// How much of a street p is, 0..1 (World.GroundColor tints it; FortressStreets paves it).
    static float StreetAt(Fortress f, Vector2 p)
    {
        if (!f.InsideOuter(p)) return 0;
        float s = Smooth(4.5f, 1.5f, Vector2.Distance(p, f.Heart) - f.HeartRadius);
        foreach (var g in f.Gates) s = MathF.Max(s, Smooth(5.2f, 3.2f, Fortress.SegDist(g.Pos + g.Out * 3, f.Heart, p)));
        return s;
    }

    /// Setts laid over the streets: worn flat stones, some missing toward the edges.
    void FortressStreets(Mesh m, Fortress f, PlaceStyle st, Random r)
    {
        if (f.Kind == FortressKind.WalledVillage || st.Defence == Defence.Palisade) return;
        m.Tag = Vector2.Zero;
        var stone = Kit.Mul(st.Defence == Defence.Brick ? new Color(150, 128, 108) : st.Stone, 0.78f);
        for (float x = f.Center.X - f.Radius; x < f.Center.X + f.Radius; x += 1.15f)
            for (float z = f.Center.Y - f.Radius; z < f.Center.Y + f.Radius; z += 1.0f)
            {
                var p = new Vector2(x + (r.NextSingle() - 0.5f) * 0.35f, z + (r.NextSingle() - 0.5f) * 0.3f);
                if (StreetAt(f, p) < 0.25f + r.NextSingle() * 0.5f || f.Lift(p) > 0 || f.InBuilding(p, 0)) continue;
                float yaw = r.NextSingle() * 0.5f - 0.25f, w = 0.42f + r.NextSingle() * 0.16f, d = 0.36f + r.NextSingle() * 0.14f;
                var ax = new Vector2(MathF.Cos(yaw), MathF.Sin(yaw)); var az = new Vector2(-ax.Y, ax.X);
                Vector3 C(float a, float b) { var q = p + ax * (a * w) + az * (b * d); return V3(q, t.BaseHeight(q) + 0.035f); }
                m.Quad(C(-1, -1), C(1, -1), C(1, 1), C(-1, 1), Jitter(stone, r, 0.07f), Vector3.Up);
            }
    }

    void FortressBuildingMesh(Mesh m, FortressBuilding b, PlaceStyle st, FortressKind kind)
    {
        var r = new Random(b.Seed);
        if (b.Use == LotUse.Landmark)
        {
            var f = new Foliage(FoliageKind.House, b.Pos, 1f, b.Radius, b.Seed);
            if (kind is FortressKind.Castle or FortressKind.GreatCastle or FortressKind.TowerHouse) FieldKeep(m, st, f, r);
            else FieldLandmark(m, st, f, r);
            return;
        }
        var look = st.Defence == Defence.Palisade ? FieldWood(st) : st;
        var hk = kind == FortressKind.WalledVillage ? WorldMap.VillageKind(st) : st.House;
        float h = hk is HouseKind.Yurt ? 2.6f : TownHeight(hk, st, r) * HouseU * (0.95f + 0.35f * r.NextSingle());
        Dwelling(m, hk, look, b.Pos, b.W, b.D, h, b.Yaw, r, chimney: hk is not (HouseKind.Yurt or HouseKind.Tent) && r.Next(2) == 0);
        if (r.Next(5) < 2) // barrels and sacks against the wall
            for (int i = 0; i < 2 + r.Next(2); i++)
            {
                var p = b.Pos + b.Along * (b.W * (0.2f + 0.14f * i)) - b.Across * (b.D * 0.5f + 0.35f);
                Barrel(m, p, 0.3f, 0.85f, r);
            }
    }

    void Barrel(Mesh m, Vector2 p, float rad, float h, Random r)
    {
        m.Tag = Vector2.Zero;
        var c = Jitter(new Color(122, 86, 52), r, 0.06f);
        float y = t.Height(p);
        m.Drum(V3(p, y), rad * 0.82f, rad, h * 0.5f, 7, 0, c, top: false);
        m.Drum(V3(p, y + h * 0.5f), rad, rad * 0.82f, h * 0.5f, 7, 0, c);
        m.Drum(V3(p, y + h * 0.22f), rad * 1.0f, rad * 1.02f, 0.08f, 7, 0, new Color(60, 60, 64), top: false);
        m.Drum(V3(p, y + h * 0.7f), rad * 1.0f, rad * 0.97f, 0.08f, 7, 0, new Color(60, 60, 64), top: false);
    }

    /// Half a street blocked: a cart on its side, barrels, planks and sharpened poles.
    void FortressBarricade(Mesh m, FortressBuilding b, Random r)
    {
        m.Tag = Vector2.Zero;
        var wood = new Color(112, 80, 50);
        float y = t.BaseHeight(b.Pos);
        m.Box(V3(b.Pos - b.Along * 0.6f, y), 2.6f, 0.16f, 1.35f, b.Yaw, Jitter(wood, r, 0.05f)); // the cart's bed, standing on edge
        m.Box(V3(b.Pos - b.Along * 0.6f + b.Across * 0.4f, y), 2.4f, 0.14f, 0.7f, b.Yaw, Jitter(wood, r, 0.08f));
        foreach (float s in new[] { -1.5f, 0.3f })
        {
            var p = b.Pos + b.Along * s - b.Across * 0.22f;
            for (int k = 0; k < 8; k++)
            {
                float a0 = k * MathF.Tau / 8, a1 = (k + 1) * MathF.Tau / 8;
                Vector3 W(float a, float q) => V3(p + b.Along * (MathF.Cos(a) * q), y + 0.62f + MathF.Sin(a) * q);
                m.Quad(W(a0, 0.6f), W(a1, 0.6f), W(a1, 0.46f), W(a0, 0.46f), new Color(70, 52, 38), new Vector3(-b.Across.X, 0, -b.Across.Y));
                if (k % 2 == 0) m.Frustum(W(0, 0), W(a0, 0.5f), 0.04f, 0.04f, 4, new Color(84, 62, 44), r);
            }
        }
        for (int i = 0; i < 3; i++) Barrel(m, b.Pos + b.Along * (1.3f + i * 0.55f) + b.Across * ((i % 2) * 0.4f - 0.2f), 0.34f, 0.95f, r);
        for (int i = 0; i < 6; i++)
        {
            var foot = b.Pos + b.Along * (-2.3f + i * 0.9f) + b.Across * 0.5f;
            var head = foot - b.Across * 1.5f;
            m.Frustum(V3(foot, y), V3(head, y + 1.25f + r.NextSingle() * 0.3f), 0.08f, 0.02f, 4, Jitter(new Color(140, 108, 70), r, 0.06f), r);
        }
    }

    /// The standard at the heart of the place, on a stepped stone cross-base: take it and hold it.
    void FortressHeart(Mesh m, Fortress f, PlaceStyle st, Random r)
    {
        var at = f.Heart;
        if (f.InBuilding(at, 1)) return;
        float y = t.BaseHeight(at);
        var col = Kit.Mul(st.Stone, 0.95f);
        m.Tag = Vector2.Zero;
        for (int k = 0; k < 3; k++) m.Drum(V3(at, y + k * 0.26f), 1.5f - k * 0.4f, 1.45f - k * 0.4f, 0.26f, 8, 0.3f, Kit.Mul(col, 0.9f + 0.08f * k));
        m.Frustum(V3(at, y + 0.7f), V3(at, y + 9f), 0.13f, 0.09f, 6, new Color(92, 68, 46), r);
        Flag(m, V3(at, y + 8.2f), 1.6f, 2.6f, 0, FortArms(f.HeartOwner), FieldU);
    }
}
