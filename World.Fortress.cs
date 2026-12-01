using Microsoft.Xna.Framework;

namespace Ironfield;

/// Draws a siege fortress (`Terrain.Wall` = `Fortress`, docs/pre-demo/SIEGES.md SE1) on the battlefield:
/// closed wall ring(s) of rotated segments, breaches as rubble/logs, corner and gatehouse towers flying their owner's banner,
/// gatehouses, raised ladders, interior buildings (houses, keep, landmark) in the people's style, siege camp tents/fires, and torches.
sealed partial class World
{
    void BuildFortress(Mesh m)
    {
        if (t.Wall is not Fortress fort) return;
        var st = FieldStyle ?? Architecture.Of("azure_heart"); // a fort with no people builds as the Crownlanders do
        var rng = new Random(t.Seed ^ 0x51e9);
        // Each piece its own dice, so one falling does not repaint the rest.
        foreach (var seg in fort.Segments)
        {
            if (seg.IsGate) continue;
            var r = new Random(t.Seed * 31 + seg.Id);
            if (seg.Breached) FortressBreach(m, fort, seg, st, r);
            else FortressWallSeg(m, fort, seg, st, r);
        }
        foreach (var q in fort.Stairs) if (!fort.Segments[q.SegmentId].Breached) FortressStair(m, q, st, new Random(t.Seed * 37 + q.SegmentId));
        foreach (var tw in fort.Towers) FortressTower(m, fort, tw, st, new Random(t.Seed * 41 + tw.Id));
        foreach (var g in fort.Gates) FortressGateMesh(m, fort, g, st, new Random(t.Seed * 43 + g.Id));
        FortressStreets(m, fort, st, new Random(t.Seed ^ 0x3a17));
        foreach (var b in fort.Buildings)
            if (b.Barricade) FortressBarricade(m, b, new Random(b.Seed));
            else FortressBuildingMesh(m, b, st, fort.Kind);
        FortressHeart(m, fort, st, rng);
        foreach (var c in fort.CampLots) FortressCampLot(m, c, rng);
        FortressTorches(m, fort);
    }

    /// A fortress's masonry: the people's, lightened, since most of what you see of it is its shaded face.
    static Color FortStone(PlaceStyle st, Random r) => st.Defence == Defence.Brick ? Jitter(new Color(206, 140, 108), r, 0.03f) : Kit.Mul(WallColour(st, r), 1.18f);
    static bool Logs(WallSegment seg, PlaceStyle st) => seg.IsPalisade || st.Defence == Defence.Palisade;

    /// A quadrilateral column standing on four ground points, its top at `y1`.
    static void Prism(Mesh m, Vector2 a, Vector2 b, Vector2 c, Vector2 d, float y0, float y1, Color side, Color top)
    {
        Span<Vector2> p = stackalloc Vector2[4] { a, b, c, d };
        var mid = (a + b + c + d) / 4;
        for (int i = 0; i < 4; i++)
        {
            Vector2 u = p[i], v = p[(i + 1) % 4], e = v - u;
            var n = new Vector2(e.Y, -e.X);
            if (n.LengthSquared() < 1e-4f) continue;
            if (Vector2.Dot(n, u - mid) < 0) n = -n;
            n.Normalize();
            m.Quad(V3(u, y0), V3(v, y0), V3(v, y1), V3(u, y1), side, new Vector3(n.X, 0, n.Y));
        }
        var tag = m.Tag;
        m.Tag = Vector2.Zero; // trodden flags, not courses
        m.Quad(V3(a, y1), V3(b, y1), V3(c, y1), V3(d, y1), top, Vector3.Up);
        m.Tag = tag;
    }

    void FortressWallSeg(Mesh m, Fortress fort, WallSegment seg, PlaceStyle st, Random r)
    {
        float baseY = t.BaseHeight(seg.Mid + seg.Out * 1.0f), topY = baseY + seg.Height, yaw = seg.Yaw;
        if (Logs(seg, st))
        {
            var wood = Weathered(FieldWood(st), r);
            m.Tag = Vector2.Zero;
            var bank = Jitter(new Color(104, 88, 62), r, 0.04f);
            Prism(m, seg.A - seg.Out * 0.4f, seg.B - seg.Out * 0.4f, seg.InnerB, seg.InnerA, baseY - 2, topY, bank, Jitter(new Color(128, 104, 74), r, 0.04f)); // earth behind, planked over
            // Logs driven side by side along the face, their heads sharpened, a rail pegged across them.
            for (float s = 0.2f; s < seg.Length; s += 0.44f)
            {
                if (seg.Wear > 0 && r.NextSingle() < 0.16f * seg.Wear) continue;
                var sp = seg.A + seg.Along * s - seg.Out * 0.2f;
                float head = topY + 1.0f + 0.25f * r.NextSingle();
                var c = Jitter(wood, r, 0.07f);
                m.Frustum(V3(sp, baseY - 1), V3(sp, head), 0.25f, 0.23f, 5, c, r);
                m.Frustum(V3(sp, head), V3(sp, head + 0.5f), 0.23f, 0.02f, 5, Kit.Mul(c, 1.12f), r);
            }
            m.Box(V3(seg.Mid + seg.Out * 0.08f, topY - 0.5f), seg.Length, 0.16f, 0.26f, yaw, Kit.Mul(wood, 0.7f));
            m.Box(V3(seg.Mid + seg.Out * 0.08f, baseY + seg.Height * 0.42f), seg.Length, 0.16f, 0.26f, yaw, Kit.Mul(wood, 0.7f));
            return;
        }
        var col = FortStone(st, r);
        var foot = st.Defence == Defence.Brick ? Jitter(st.Stone, r, 0.04f) : Kit.Mul(col, 0.8f);
        var deck = Jitter(Kit.Mul(st.Stone, 0.82f), r, 0.02f);
        m.Tag = Coursed(st) ? MasonryTag : Vector2.Zero;
        Prism(m, seg.A, seg.B, seg.InnerB, seg.InnerA, baseY - 2, topY, col, deck);
        // A battered foot, so the face stands on something.
        Vector3 a0 = V3(seg.A + seg.Out * 0.7f, baseY - 1.6f), b0 = V3(seg.B + seg.Out * 0.7f, baseY - 1.6f), a1 = V3(seg.A + seg.Out * 0.03f, baseY + 2f), b1 = V3(seg.B + seg.Out * 0.03f, baseY + 2f);
        m.Quad(a0, b0, b1, a1, foot, Vector3.Normalize(new Vector3(seg.Out.X, 0.3f, seg.Out.Y)));
        // A string course under the parapet, the parapet itself, and its teeth.
        m.Tag = Vector2.Zero;
        m.Box(V3(seg.Mid + seg.Out * 0.06f, topY - 0.34f), seg.Length + 0.02f, 0.34f, 0.26f, yaw, Kit.Mul(col, 1.1f));
        m.Tag = Coursed(st) ? MasonryTag : Vector2.Zero;
        float gone = seg.Wear * 0.33f;
        bool swallow = st.Cap == Cap.Swallow;
        for (float s = 0.7f; s < seg.Length - 0.2f; s += 1.5f)
        {
            if (r.NextSingle() < gone) continue;
            m.Box(V3(seg.A + seg.Along * s - seg.Out * 0.3f, topY), 1.5f, 0.5f, 0.5f, yaw, Jitter(col, r, 0.02f));
            Merlon(m, V3(seg.A + seg.Along * s - seg.Out * 0.3f, topY + 0.5f), 0.86f, 0.5f, 0.85f, yaw, Jitter(col, r, 0.03f), swallow);
        }
        m.Tag = Vector2.Zero;
        // A low kerb along the back, broken at the steps.
        for (float s = 0.6f; s < seg.Length; s += 1.2f)
        {
            var kp = Vector2.Lerp(seg.InnerA, seg.InnerB, s / seg.Length);
            if (fort.Stairs.Any(q => Vector2.Distance(q.Top, kp) < WallStair.Half + 0.6f)) continue;
            m.Box(V3(kp + seg.Out * 0.15f, topY), 1.2f, 0.26f, 0.22f, yaw, Kit.Mul(col, 0.92f));
        }
        // Arrow loops, and what the stones have done to it.
        var out3 = new Vector3(seg.Out.X, 0, seg.Out.Y); var along3 = new Vector3(seg.Along.X, 0, seg.Along.Y);
        for (float s = 3; s < seg.Length - 1; s += 6)
            m.Panel(V3(seg.A + seg.Along * s, baseY + seg.Height * 0.62f), along3, out3, 0.22f, 1.1f, Gap, 0.04f);
        for (int k = 0; k < seg.Wear * 3; k++)
        {
            // A crack running down the face in a few jogs, from a torn bite at its head.
            var p = V3(seg.A + seg.Along * (1 + r.NextSingle() * (seg.Length - 2)), topY - 0.2f - r.NextSingle() * 1.5f);
            float wide = 0.3f + 0.22f * seg.Wear;
            m.Panel(p, along3, out3, wide * 3.2f, wide * 1.8f, Kit.Mul(col, 0.42f), 0.05f);
            for (int q = 0; q < 2 + seg.Wear * 2; q++)
            {
                var next = p + along3 * ((r.NextSingle() - 0.5f) * 1.3f) - Vector3.Up * (0.6f + r.NextSingle() * 0.5f);
                m.Quad(p - along3 * wide * 0.4f + out3 * 0.06f, p + along3 * wide * 0.4f + out3 * 0.06f, next + along3 * wide * 0.3f + out3 * 0.06f, next - along3 * wide * 0.3f + out3 * 0.06f, Kit.Mul(col, 0.35f), out3);
                p = next; wide *= 0.82f;
            }
            var fell = seg.A + seg.Along * (r.NextSingle() * seg.Length) + seg.Out * (0.8f + r.NextSingle() * 1.8f);
            float sz = 0.3f + r.NextSingle() * 0.4f;
            m.Lump(V3(fell, t.BaseHeight(fell) + sz * 0.2f), new Vector3(sz, sz * 0.8f, sz), Jitter(col, r, 0.06f), r, 0.25f);
        }
    }

    /// Where a wall has gone: what stands of it stepping down from either side, and the heap between, shaped just as men walk it.
    void FortressBreach(Mesh m, Fortress fort, WallSegment seg, PlaceStyle st, Random r)
    {
        bool logs = Logs(seg, st);
        var col = logs ? Weathered(FieldWood(st), r) : FortStone(st, r);
        var heap = logs ? new Color(104, 88, 62) : Kit.Mul(col, 0.72f);
        m.Tag = Vector2.Zero;
        const float Cell = 1f;
        Vector3 P(float s, float back) { var p = seg.A + seg.Along * s - seg.Out * back; return V3(p, t.BaseHeight(p) + fort.Lift(p) - 0.03f); }
        int n = Math.Max(1, (int)MathF.Ceiling(seg.Length / Cell));
        float step = seg.Length / n;
        for (int i = 0; i < n; i++)
            for (float back = -3.5f; back < Fortress.WalkwayDepth + 3.5f; back += Cell)
            {
                float s0 = MathF.Max(0.02f, i * step), s1 = MathF.Min(seg.Length - 0.02f, (i + 1) * step);
                Vector3 a = P(s0, back), b = P(s1, back), c = P(s1, back + Cell), d = P(s0, back + Cell);
                var nrm = Vector3.Cross(c - a, b - d);
                if (nrm.Y < 0) nrm = -nrm;
                m.Quad(a, b, c, d, Jitter(heap, r, 0.09f), Vector3.Normalize(nrm));
            }
        for (int side = 0; side < 2; side++)
        {
            int nb = side == 0 ? seg.Prev : seg.Next;
            if (nb < 0 || fort.Segments[nb].Breached) continue;
            float baseY = t.BaseHeight(seg.Mid);
            for (int k = 0; k < 3; k++) // the torn end of the face
            {
                float at = side == 0 ? 0.5f + k * 1.0f : seg.Length - 0.5f - k * 1.0f, h = seg.Height * (0.92f - 0.27f * k) + r.NextSingle() * 0.5f;
                m.Tag = !logs && Coursed(st) ? MasonryTag : Vector2.Zero;
                m.Box(V3(seg.A + seg.Along * at - seg.Out * 0.5f, baseY - 1), 1.02f, 0.9f, h + 1, seg.Yaw, Jitter(col, r, 0.03f));
            }
        }
        m.Tag = Vector2.Zero;
        for (int i = 0; i < (logs ? 9 : 26); i++)
        {
            float back = -4.5f + r.NextSingle() * (Fortress.WalkwayDepth + 8);
            var p = P(r.NextSingle() * seg.Length, Math.Clamp(back, -3.4f, Fortress.WalkwayDepth + 3.4f));
            if (logs)
            {
                var dir = new Vector3(r.NextSingle() - 0.5f, 0.1f, r.NextSingle() - 0.5f) * 5;
                m.Frustum(p + Vector3.Up * 0.2f, p + dir + Vector3.Up * 0.2f, 0.24f, 0.2f, 5, Jitter(col, r, 0.06f), r, capBottom: true);
                continue;
            }
            float sz = 0.3f + r.NextSingle() * (i < 8 ? 1.0f : 0.45f);
            if (i % 2 == 0) m.Box(p - Vector3.Up * 0.12f, sz * 1.3f, sz, sz * 0.75f, r.NextSingle() * 3, Jitter(col, r, 0.08f));
            else m.Lump(p + Vector3.Up * sz * 0.1f, new Vector3(sz, sz * 0.65f, sz), Jitter(Kit.Mul(col, 0.9f), r, 0.06f), r, 0.3f);
        }
    }

    /// Steps down from a walkway: a solid flight of stone, or of earth with log risers.
    void FortressStair(Mesh m, WallStair q, PlaceStyle st, Random r)
    {
        bool logs = Logs(t.Wall!.Segments[q.SegmentId], st);
        var col = logs ? new Color(110, 92, 64) : FortStone(st, r);
        float baseY = t.BaseHeight(q.Top), yaw = MathF.Atan2(q.Dir.X, -q.Dir.Y);
        m.Tag = !logs && Coursed(st) ? MasonryTag : Vector2.Zero;
        int n = (int)(q.Run / 0.62f);
        var side = new Vector2(-q.Dir.Y, q.Dir.X);
        for (int i = 0; i < n; i++)
        {
            float f0 = q.Run * i / n, f1 = q.Run * (i + 1) / n, y = baseY + q.Height * (1 - (i + 0.5f) / n);
            Vector2 a = q.Top + q.Dir * f0, b = q.Top + q.Dir * f1, w = side * WallStair.Half;
            var tread = Kit.Mul(logs ? col : st.Stone, i % 2 == 0 ? 0.95f : 0.72f);
            Prism(m, a - w, a + w, b + w, b - w, baseY - 1, y, col, tread);
        }
        foreach (float sg in new[] { -1f, 1f }) // a low wall up each side
        {
            Vector2 o = side * (sg * (WallStair.Half + 0.15f)), w = side * 0.18f;
            Vector2 a = q.Top + o, b = q.Top + o + q.Dir * q.Run;
            Vector3 a0 = V3(a, baseY - 0.5f), b0 = V3(b, baseY - 0.5f), a1 = V3(a, baseY + q.Height + 0.55f), b1 = V3(b, baseY + 0.55f), ww = new(w.X, 0, w.Y);
            var n3 = new Vector3(side.X * sg, 0, side.Y * sg);
            m.Quad(a0 + ww * sg, b0 + ww * sg, b1 + ww * sg, a1 + ww * sg, col, n3);
            m.Quad(a0 - ww * sg, b0 - ww * sg, b1 - ww * sg, a1 - ww * sg, col, -n3);
            m.Quad(a1 - ww, a1 + ww, b1 + ww, b1 - ww, Kit.Mul(col, 1.1f), Vector3.Up);
        }
        m.Tag = Vector2.Zero;
    }

    Heraldry FortArms(int owner) => owner == 0 ? Style.Sides[0] : BattleArms ?? Style.Sides[Math.Clamp(t.Params.Banner, 0, Style.Sides.Length - 1)];

    void FortressTower(Mesh m, Fortress fort, WallTower tw, PlaceStyle st, Random r)
    {
        float baseY = t.BaseHeight(tw.Pos), yaw = MathF.Atan2(-tw.Out.X, tw.Out.Y), h = Battle.TowerTop(fort) + (tw.IsGateTower ? 0.6f : 0);
        var arms = FortArms(tw.Owner);
        bool logs = st.Defence == Defence.Palisade;
        if (tw.Silenced)
        {
            // Broken off halfway, its stones about its foot.
            var c = logs ? Weathered(FieldWood(st), r) : FortStone(st, r);
            m.Tag = !logs && Coursed(st) ? MasonryTag : Vector2.Zero;
            for (int k = 0; k < 4; k++)
            {
                float a = yaw + k * MathHelper.PiOver2, hh = h * (0.4f + 0.3f * r.NextSingle());
                var d = new Vector2(MathF.Cos(a), MathF.Sin(a)) * 1.3f + new Vector2(MathF.Cos(a + 1.57f), MathF.Sin(a + 1.57f)) * 1.3f;
                m.Box(V3(tw.Pos + d, baseY - 1), 2.7f, 2.7f, hh + 1, yaw, Jitter(c, r, 0.03f));
            }
            m.Tag = Vector2.Zero;
            for (int i = 0; i < 16; i++)
            {
                var p = tw.Pos + tw.Out * (2.5f + r.NextSingle() * 3) + new Vector2(-tw.Out.Y, tw.Out.X) * ((r.NextSingle() - 0.5f) * 7);
                float sz = 0.35f + r.NextSingle() * 0.8f;
                m.Lump(V3(p, t.BaseHeight(p) + sz * 0.25f), new Vector3(sz, sz * 0.7f, sz), Jitter(c, r, 0.07f), r, 0.3f);
            }
            return;
        }
        Vector3 top;
        const float R = 2.9f;
        if (logs)
            top = TimberTower(m, FieldWood(st), tw.Pos, 2.4f, h, yaw, FieldU, r) + Vector3.Up * (2.4f * 1.8f * st.Tall - 0.3f);
        else
        {
            var col = FortStone(st, r);
            top = Tower(m, st, tw.Pos, R, h, yaw, st.Round, st.Cap, col, Coursed(st), FieldU);
            if (Coursed(st)) m.Tag = MasonryTag;
            m.Drum(V3(tw.Pos, baseY - 1), R * (st.Round ? 1.22f : 1.6f), R * (st.Round ? 1.06f : 1.44f), 3.6f, st.Round ? 8 : 4, yaw + (st.Round ? MathF.PI / 8 : MathF.PI / 4), Kit.Mul(col, 0.8f)); // its foot
            m.Tag = Vector2.Zero;
            top += Vector3.Up * CapRise(st, R * (1 - st.Taper));
        }
        m.Tag = Vector2.Zero;
        Flag(m, top, 2.4f, 1.9f, yaw, arms, FieldU);
        // Its holder's cloth hung down the outer face: who has the tower is told from across the field.
        Hanging(m, tw.Pos + tw.Out * (logs ? 2.55f : R * 1.03f), tw.Out, baseY + h - 1.2f, 1.5f, 3.6f, arms);
    }

    /// A long cloth hung on a wall, its tail cut in a swallow's fork.
    static void Hanging(Mesh m, Vector2 at, Vector2 facing, float top, float w, float h, Heraldry arms)
    {
        m.Tag = Vector2.Zero;
        var x = new Vector3(-facing.Y, 0, facing.X) * (w / 2);
        var n = new Vector3(facing.X, 0, facing.Y);
        var c = V3(at, top) + n * 0.12f;
        Vector3 d = Vector3.Down * h, half = Vector3.Down * (h * 0.82f);
        m.Quad(c - x, c + x, c + x + half, c - x + half, Kit.Mul(arms.Cloth, 1.35f), n);
        m.Face(c - x + half, c + half, c - x + d, Kit.Mul(arms.Cloth, 1.35f), n);
        m.Face(c + x + half, c + half, c + x + d, Kit.Mul(arms.Cloth, 1.35f), n);
        var l = n * 0.03f;
        m.Quad(c - x * 0.22f + l, c + x * 0.22f + l, c + x * 0.22f + half + l, c - x * 0.22f + half + l, Kit.Mul(arms.Trim, 1.3f), n);
        m.Box(c + Vector3.Up * 0.02f, w * 1.15f, 0.12f, 0.12f, MathF.Atan2(x.Z, x.X), new Color(70, 52, 38));
    }

    void FortressGateMesh(Mesh m, Fortress fort, FortressGate g, PlaceStyle st, Random r)
    {
        float baseY = t.BaseHeight(g.Pos), yaw = MathF.Atan2(g.Along.Y, g.Along.X), w = g.HalfWidth;
        var seg = fort.Segments.First(s => s.GateIndex == g.Id);
        float h = seg.Height, door = MathF.Min(4.6f, h - 0.4f);
        bool logs = Logs(seg, st);
        var out3 = new Vector3(g.Out.X, 0, g.Out.Y); var along3 = new Vector3(g.Along.X, 0, g.Along.Y);
        var col = logs ? Weathered(FieldWood(st), r) : FortStone(st, r);
        var wood = new Color(96, 66, 42);
        // The passage: the house over it, its vault in shadow, an arch of paler stones round its mouth.
        m.Tag = !logs && Coursed(st) ? MasonryTag : Vector2.Zero;
        var mid = g.Pos - g.Out * (Fortress.WalkwayDepth / 2);
        m.Box(V3(mid, baseY + door), w * 2 + 0.1f, Fortress.WalkwayDepth + 0.4f, h - door + (logs ? 0.6f : 1.6f), yaw, col);
        if (!logs)
        {
            for (float s = -w + 0.6f; s <= w - 0.4f; s += 1.45f) Merlon(m, V3(g.Pos + g.Along * s - g.Out * 0.1f, baseY + h + 1.6f), 0.86f, 0.5f, 0.85f, yaw, Jitter(col, r, 0.03f), st.Cap == Cap.Swallow);
            m.Tag = Vector2.Zero;
            for (int k = -4; k <= 4; k++) // voussoirs
            {
                float a = k / 4.5f * 1.35f;
                var p = V3(g.Pos + g.Along * (MathF.Sin(a) * w * 0.98f) + g.Out * 0.16f, baseY + door - 1.0f + MathF.Cos(a) * 1.15f);
                m.Box(p, 0.62f, 0.3f, 0.7f, yaw, Jitter(Kit.Mul(col, k % 2 == 0 ? 1.22f : 1.08f), r, 0.02f));
            }
            foreach (float sg in new[] { -1f, 1f })
                m.Box(V3(g.Pos + g.Along * (sg * (w - 0.1f)) + g.Out * 0.1f, baseY - 0.5f), 0.55f, 0.4f, door - 0.1f, yaw, Kit.Mul(col, 1.1f));
            // A timber gallery over the mouth: where the oil comes from.
            m.Box(V3(g.Pos + g.Out * 0.75f, baseY + h - 0.1f), w * 2 - 0.4f, 1.5f, 1.7f, yaw, Jitter(wood, r, 0.04f));
            for (float s = -w + 0.7f; s < w - 0.3f; s += 1.1f)
                m.Panel(V3(g.Pos + g.Along * s + g.Out * 1.5f, baseY + h + 0.85f), along3, out3, 0.16f, 0.8f, Gap, 0.03f);
            m.Gable(V3(g.Pos + g.Out * 0.75f, baseY + h + 1.6f), w * 2, 2.1f, 0.9f, yaw, Kit.Mul(st.CapColour, 0.9f));
            foreach (float s in new[] { -0.8f, 0.8f }) m.Frustum(V3(g.Pos + g.Along * (w * s), baseY + h - 1.4f), V3(g.Pos + g.Along * (w * s) + g.Out * 1.4f, baseY + h), 0.1f, 0.1f, 4, Kit.Mul(wood, 0.7f), r);
        }
        else
            for (float s = -w; s <= w; s += 0.5f) m.Frustum(V3(g.Pos + g.Along * s, baseY + h), V3(g.Pos + g.Along * s, baseY + h + 1.5f), 0.22f, 0.04f, 5, Jitter(col, r, 0.06f), r);
        m.Tag = Vector2.Zero;
        var leaf = g.Pos - g.Out * 0.6f;
        if (!g.Open)
        {
            for (float s = -w + 0.25f; s < w; s += 0.5f) m.Box(V3(leaf + g.Along * s, baseY - 0.2f), 0.47f, 0.3f, door + 0.2f, yaw, Jitter(wood, r, 0.06f));
            foreach (float y in new[] { 0.7f, 2.2f, 3.6f }) m.Box(V3(leaf + g.Out * 0.2f, baseY + y), w * 2 - 0.1f, 0.1f, 0.26f, yaw, new Color(64, 66, 74));
            for (float s = -w + 0.5f; s < w; s += 0.9f)
                foreach (float y in new[] { 0.76f, 2.26f, 3.66f }) m.Box(V3(leaf + g.Along * s + g.Out * 0.28f, baseY + y), 0.14f, 0.1f, 0.14f, yaw, new Color(120, 122, 130));
        }
        else if (g.Broken)
        {
            for (int i = 0; i < 12; i++)
            {
                var sp = g.Pos + g.Along * ((r.NextSingle() - 0.5f) * w * 1.8f) - g.Out * (r.NextSingle() * 5f - 0.5f);
                m.Box(V3(sp, t.BaseHeight(sp) + 0.02f), 1.1f + r.NextSingle(), 0.35f, 0.12f, r.NextSingle() * MathF.Tau, Jitter(wood, r, 0.12f));
            }
            foreach (float sg in new[] { -1f, 1f }) // what hangs on the hinges
                m.Box(V3(leaf + g.Along * (sg * (w - 0.4f)) - g.Out * 0.6f, baseY), 0.5f, 1.2f, door * 0.6f, yaw + sg * 0.4f, Jitter(wood, r, 0.08f));
        }
        else
            foreach (float sg in new[] { -1f, 1f }) // thrown back against the passage
                m.Box(V3(leaf + g.Along * (sg * (w - 0.2f)) - g.Out * 1.6f, baseY - 0.1f), 0.3f, w, door, yaw, Jitter(wood, r, 0.05f));
        if (!logs) Hanging(m, g.Pos + g.Out * 1.52f, g.Out, baseY + h + 0.4f, 1.3f, 2.2f, FortArms(g.Owner));
    }

    void FortressCampLot(Mesh m, FortressLotSpec c, Random r)
    {
        float y = t.Height(c.Pos);
        if (c.Use == LotUse.Fire)
        {
            m.Tag = Vector2.Zero;
            for (int i = 0; i < 4; i++)
                m.Box(new Vector3(c.Pos.X + (r.NextSingle() - 0.5f) * 0.6f, y, c.Pos.Y + (r.NextSingle() - 0.5f) * 0.6f), 0.6f, 0.16f, 0.14f, i * 0.8f, Timber);
            m.Tag = FlameTag;
            m.Frustum(new Vector3(c.Pos.X, y + 0.08f, c.Pos.Y), new Vector3(c.Pos.X, y + 0.95f, c.Pos.Y), 0.24f, 0, 5, new Color(255, 165, 55), r);
            m.Tag = Vector2.Zero;
            return;
        }
        // Siege camp tent.
        m.Tag = Vector2.Zero;
        var cloth = new Color(188, 178, 156);
        var roof = new Color(148, 136, 114);
        m.Box(new Vector3(c.Pos.X, y, c.Pos.Y), c.W * 0.75f, c.D * 0.75f, 1.6f, c.Yaw, Jitter(cloth, r, 0.06f));
        m.Frustum(new Vector3(c.Pos.X, y + 1.6f, c.Pos.Y), new Vector3(c.Pos.X, y + 2.9f, c.Pos.Y), MathF.Max(c.W, c.D) * 0.42f, 0.08f, 4, Jitter(roof, r, 0.05f), r);
    }

    void FortressTorches(Mesh m, Fortress fort)
    {
        var rng = new Random(5);
        foreach (var seg in fort.Segments)
        {
            if (seg.Ring != 0 || seg.IsGate || seg.Breached) continue;
            var p = seg.Mid + seg.Out * 0.08f;
            float top = t.BaseHeight(seg.Mid) + seg.Height;
            var a = new Vector3(p.X, top - 1.2f, p.Y);
            var head = new Vector3(p.X + seg.Out.X * 0.45f, top + 0.35f, p.Y + seg.Out.Y * 0.45f);
            m.Tag = Vector2.Zero;
            m.Frustum(a, head, 0.05f, 0.06f, 4, Timber, rng);
            m.Box(head - Vector3.Up * 0.12f, 0.2f, 0.2f, 0.16f, 0, new Color(50, 46, 44));
            m.Tag = FlameTag;
            m.Frustum(head + Vector3.Up * 0.02f, head + Vector3.Up * 0.62f, 0.15f, 0, 5, new Color(255, 170, 60), rng);
            m.Frustum(head + Vector3.Up * 0.02f, head + Vector3.Up * 0.38f, 0.09f, 0, 4, new Color(255, 236, 150), rng);
        }
        m.Tag = Vector2.Zero;
    }
}
