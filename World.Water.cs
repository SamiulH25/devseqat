using Microsoft.Xna.Framework;

namespace Ironfield;

/// World: roads and water (docs/archive/WORLD_LIFE.md WL1-WL2). Roads are ribbons of packed earth laid over the ground with ruts
/// and a paler crown; rivers carry their flow in their UVs (x = across, -1..1; y = -10 - metres along) so the world shader
/// can run ripples downstream, pale the shallows and foam the edges; still water (lakes, ponds) carries x = 5. Muddy banks,
/// reeds, stepping stones at the fords, and bridges (stone between towns, planks out to a village) finish them.
sealed partial class World
{
    static readonly Color WaterDeep = new(52, 88, 112), WaterShallow = new(86, 124, 132), LakeDeep = new(44, 78, 100);
    static readonly Vector3 Verge = new(0.34f, 0.31f, 0.21f), RoadEarth = new(0.6f, 0.51f, 0.37f), Rut = new(0.4f, 0.33f, 0.24f), Crown = new(0.68f, 0.6f, 0.45f);
    static readonly Vector3 Mud = new(0.22f, 0.19f, 0.14f), Shore = new(0.5f, 0.46f, 0.36f);
    static readonly Color BridgeStone = new(140, 136, 126), ReedLow = new(92, 104, 52), ReedTip = new(170, 162, 96), Cattail = new(96, 64, 40);

    /// The UV tag of trodden ground (roads): the shader lets less snow lie on it and darkens it to slush in winter.
    static readonly Vector2 Trodden = new(0, -0.25f);

    /// The ground's normal at p (for ribbons lit like the land under them).
    Vector3 NormalAt(Vector2 p)
    {
        var g = t.Gradient(p);
        return Vector3.Normalize(new Vector3(-g.X, 1, -g.Y));
    }

    /// Points along a line every `step` metres, each with the line's unit direction there.
    static List<(Vector2 P, Vector2 D)> Resample(Vector2[] line, float step)
    {
        var o = new List<(Vector2, Vector2)>();
        for (int i = 0; i + 1 < line.Length; i++)
        {
            var a = line[i]; var ab = line[i + 1] - a;
            float len = ab.Length();
            if (len < 1e-3f) continue;
            var d = ab / len;
            for (float s = 0; s < len; s += step) o.Add((a + d * s, d));
        }
        if (line.Length > 1) o.Add((line[^1], Vector2.Normalize(line[^1] - line[^2])));
        // Smooth the directions so the ribbon's edges do not pinch at the corners.
        var sm = new List<(Vector2 P, Vector2 D)>(o.Count);
        for (int i = 0; i < o.Count; i++)
        {
            var d = o[Math.Max(0, i - 1)].Item2 + o[i].Item2 * 2 + o[Math.Min(o.Count - 1, i + 1)].Item2;
            sm.Add((o[i].Item1, d.LengthSquared() > 1e-6f ? Vector2.Normalize(d) : o[i].Item2));
        }
        return sm;
    }

    // ---------- roads ----------

    /// Each map road as a ribbon of earth across seven columns: verge, earth, rut, crown, rut, earth, verge. Built in
    /// stretches of about 40 m, each its own tile, so a frame draws only the roads in view.
    void Roads(Mesh m)
    {
        if (t.RoadLines.Count == 0) return;
        float[] cols = { -1, -0.62f, -0.3f, 0, 0.3f, 0.62f, 1 };
        // Trim road ribbons cleanly at settlement outer gates/aprons and wayside sites (inns, tolls) so they do not slice
        // through courtyards, houses or roofs.
        var clearings = new List<(Vector2 Pos, float ClearR, float FadeW)>(t.Places.Count + 16);
        foreach (var pl in t.Places)
        {
            float scale = pl.Kind == SettlementKind.Village ? 1.35f : 1.55f;
            float r = pl.Radius * t.ThingScale * scale;
            clearings.Add((pl.Pos, r * (pl.Kind == SettlementKind.Village ? 1.18f : 1.15f), 2.4f));
        }
        foreach (var fl in t.Foliage)
        {
            if (t.Places.Count == 0 && fl.Kind is FoliageKind.Town or FoliageKind.Castle or FoliageKind.Village)
                clearings.Add((fl.Pos, (fl.Kind == FoliageKind.Village ? 4.5f : 6.5f) * t.ThingScale, 1.6f));
            else if (fl.Kind is FoliageKind.Inn or FoliageKind.Toll or FoliageKind.Ruin or FoliageKind.Shrine or FoliageKind.Watch or FoliageKind.Mill or FoliageKind.Hut)
                clearings.Add((fl.Pos, 2.2f * fl.Scale * t.ThingScale, 1.2f));
        }
        const float ClearCell = 48f;
        int cgSide = Math.Max(1, (int)MathF.Ceiling(2 * t.Half / ClearCell) + 1);
        int CgIdx(float v) => Math.Clamp((int)MathF.Floor((v + t.Half) / ClearCell), 0, cgSide - 1);
        var clearGrid = new List<int>?[cgSide * cgSide];
        for (int i = 0; i < clearings.Count; i++)
        {
            var (c, cr, fw) = clearings[i];
            float lim = cr + fw;
            for (int gz = CgIdx(c.Y - lim); gz <= CgIdx(c.Y + lim); gz++)
                for (int gx = CgIdx(c.X - lim); gx <= CgIdx(c.X + lim); gx++)
                    (clearGrid[gz * cgSide + gx] ??= new List<int>()).Add(i);
        }
        var placeGrid = new List<PlacePlan>?[cgSide * cgSide];
        for (int i = 0; i < t.Places.Count; i++)
        {
            var pl = t.Places[i];
            if (pl.Kind == SettlementKind.Castle) continue;
            float reach = pl.Radius * 1.4f + 4f;
            for (int gz = CgIdx(pl.Pos.Y - reach); gz <= CgIdx(pl.Pos.Y + reach); gz++)
                for (int gx = CgIdx(pl.Pos.X - reach); gx <= CgIdx(pl.Pos.X + reach); gx++)
                    (placeGrid[gz * cgSide + gx] ??= new List<PlacePlan>()).Add(pl);
        }
        float RoadFade(Vector2 p)
        {
            var list = clearGrid[CgIdx(p.Y) * cgSide + CgIdx(p.X)];
            if (list == null) return 1f;
            float f = 1f;
            for (int li = 0; li < list.Count; li++)
            {
                var (c, cr, fw) = clearings[list[li]];
                float lim = cr + fw;
                if (MathF.Abs(p.X - c.X) >= lim || MathF.Abs(p.Y - c.Y) >= lim) continue;
                float d = Vector2.Distance(p, c);
                if (d <= cr) return 0f;
                if (d < lim) f = MathF.Min(f, MathHelper.SmoothStep(0f, 1f, (d - cr) / fw));
            }
            return f;
        }
        // Each point of a ribbon (sample x column) is worked out once, the roads in parallel; then the quads take their
        // corners from those points, road by road in order.
        var ribbons = new (int Samples, VertexPNCT[] At, float[] Fade)[t.RoadLines.Count];
        Parallel.For(0, t.RoadLines.Count, k =>
        {
            var road = t.RoadLines[k];
            var s = Resample(road.Points, 2f);
            var at = new VertexPNCT[s.Count * cols.Length];
            var fade = new float[s.Count];
            for (int i = 0; i < s.Count; i++)
            {
                var (p, d) = s[i];
                float f = RoadFade(p);
                fade[i] = f;
                Vector2 nrm = new(-d.Y, d.X);
                var nearPlaces = placeGrid[CgIdx(p.Y) * cgSide + CgIdx(p.X)];
                float streetScale = nearPlaces != null ? PlacePlan.StreetScale(nearPlaces, p) : 1f;
                float half = road.Half * streetScale * t.ThingScale * 0.68f; // a town's streets narrow (docs/archive/SETTLEMENTS.md SM2); the draft's roads too (WS5b)
                for (int c = 0; c < cols.Length; c++) at[i * cols.Length + c] = Vertex(p + nrm * cols[c] * half, c, f);
            }
            ribbons[k] = (s.Count, at, fade);

            VertexPNCT Vertex(Vector2 p, int col, float f)
            {
                var earth = col is 0 or 6 ? Verge : col is 2 or 4 ? Rut : col == 3 ? Crown : RoadEarth;
                if (road.Village) earth = Vector3.Lerp(earth, Verge, 0.25f); // a lane: less worn
                var g = GroundColor(p);
                var roadCol = Vector3.Lerp(earth, g, 0.1f); // the ground's season shows through (snow, dry summer)
                var c = Vector3.Lerp(g, roadCol, f);
                return new VertexPNCT(new Vector3(p.X, t.Height(p) + 0.06f, p.Y), NormalAt(p), new Color(c), Trodden);
            }
        });
        int roadVerts = 0;
        for (int ri = 0; ri < ribbons.Length; ri++) roadVerts += Math.Max(0, ribbons[ri].Samples - 1) * (cols.Length - 1) * 6;
        m.V.EnsureCapacity(m.V.Count + roadVerts);
        foreach (var (count, at, fade) in ribbons)
        {
            for (int from = 0; from + 1 < count; from += 20)
            {
                int start = m.V.Count, to = Math.Min(count - 1, from + 20);
                for (int i = from; i < to; i++)
                {
                    if (fade[i] <= 0.001f && fade[i + 1] <= 0.001f) continue;
                    for (int c = 0; c + 1 < cols.Length; c++)
                    {
                        int a0 = i * cols.Length + c, b0 = a0 + 1, a1 = a0 + cols.Length, b1 = a1 + 1;
                        m.V.Add(at[a0]); m.V.Add(at[b0]); m.V.Add(at[b1]);
                        m.V.Add(at[a0]); m.V.Add(at[b1]); m.V.Add(at[a1]);
                    }
                }
                AddTile(m, start);
            }
        }
    }

    /// The vertices from `start` on as one more culled tile.
    void AddTile(Mesh m, int start)
    {
        if (m.V.Count == start) return;
        var min = new Vector3(float.MaxValue); var max = new Vector3(float.MinValue);
        for (int i = start; i < m.V.Count; i++) { min = Vector3.Min(min, m.V[i].Position); max = Vector3.Max(max, m.V[i].Position); }
        tiles.Add((start, (m.V.Count - start) / 3, new BoundingBox(min - Vector3.One, max + Vector3.One)));
    }

    // ---------- water ----------

    /// The sea of a designed map (docs/archive/WORLDMAP.md WM2): a still sheet at sea level over every cell whose ground dips under
    /// it, deep blue far out and paler over the shelf (the still-water shading of a lake: x = 5 + how near the shore).
    /// Laid in culled blocks, as most of it is out of view.
    void Sea(Mesh m, float level)
    {
        const float C = 8;
        const int Block = 16;
        int n = (int)MathF.Ceiling(2 * t.Half / C);
        float o = -t.Half;
        var depth = new float[(n + 1) * (n + 1)];
        Parallel.For(0, n + 1, z => { for (int x = 0; x <= n; x++) depth[z * (n + 1) + x] = level - t.Height(o + x * C, o + z * C); });
        Vector2 Still(float d) => new(5 + 1.12f * (1 - Math.Clamp(d / 4.5f, -0.5f, 1)), -10);
        Color Tone(float d) => Color.Lerp(SeaDeep, WaterShallow, 1 - Math.Clamp(d / 5, 0, 1));
        int bxCount = (n + Block - 1) / Block, bzCount = (n + Block - 1) / Block;
        var seaBlocks = new List<VertexPNCT>?[bxCount * bzCount];
        Parallel.For(0, bzCount, bzi =>
        {
            int bz = bzi * Block, zEnd = Math.Min(n, bz + Block);
            for (int bxi = 0; bxi < bxCount; bxi++)
            {
                int bx = bxi * Block, xEnd = Math.Min(n, bx + Block);
                List<VertexPNCT>? list = null;
                for (int z = bz; z < zEnd; z++)
                    for (int x = bx; x < xEnd; x++)
                    {
                        float d00 = depth[z * (n + 1) + x], d10 = depth[z * (n + 1) + x + 1], d01 = depth[(z + 1) * (n + 1) + x], d11 = depth[(z + 1) * (n + 1) + x + 1];
                        if (MathF.Max(MathF.Max(d00, d10), MathF.Max(d01, d11)) <= -0.2f) continue; // dry land all round
                        list ??= new List<VertexPNCT>(Block * Block * 6);
                        // Resolve the shelf at the terrain grid spacing. Only shallow cells need the extra triangles.
                        float shallowest = MathF.Min(MathF.Min(d00, d10), MathF.Min(d01, d11));
                        int steps = shallowest < 5 ? 2 : 1;
                        float span = C / steps;
                        VertexPNCT At(int i, int j)
                        {
                            float px = o + x * C + i * span, pz = o + z * C + j * span;
                            float d = steps == 1 ? depth[(z + j) * (n + 1) + x + i] : level - t.Height(px, pz);
                            return new VertexPNCT(new Vector3(px, level, pz), Vector3.Up, Tone(d), Still(d));
                        }
                        for (int j = 0; j < steps; j++)
                            for (int i = 0; i < steps; i++)
                            {
                                var v00 = At(i, j); var v10 = At(i + 1, j);
                                var v01 = At(i, j + 1); var v11 = At(i + 1, j + 1);
                                // Match Terrain.BaseHeight's diagonal so the surf follows the actual cut of the coast.
                                list.Add(v00); list.Add(v01); list.Add(v10);
                                list.Add(v10); list.Add(v01); list.Add(v11);
                            }
                    }
                seaBlocks[bzi * bxCount + bxi] = list;
            }
        });
        int seaVerts = 0;
        for (int i = 0; i < seaBlocks.Length; i++) if (seaBlocks[i] is { } sb) seaVerts += sb.Count;
        m.V.EnsureCapacity(m.V.Count + seaVerts);
        for (int i = 0; i < seaBlocks.Length; i++)
        {
            if (seaBlocks[i] is not { } sb) continue;
            int start = m.V.Count;
            m.V.AddRange(sb);
            AddTile(m, start);
        }
        // Past the map's edge the sea runs on to the horizon over the skirt's sea floor.
        const float Far = 1700, Big = 100;
        var open = new Vector2(5, -10); // still water, far from any shore
        for (float z = -t.Half - Far; z < t.Half + Far; z += Big * 8)
        {
            int start = m.V.Count;
            for (float zz = z; zz < MathF.Min(z + Big * 8, t.Half + Far); zz += Big)
                for (float x = -t.Half - Far; x < t.Half + Far; x += Big)
                {
                    if (x >= -t.Half - 0.01f && x + Big <= t.Half + 0.01f && zz >= -t.Half - 0.01f && zz + Big <= t.Half + 0.01f) continue;
                    // Only off a sea edge: a shore battlefield has its high rim on the other three sides.
                    float ex = Math.Clamp(x + Big / 2, -t.Half + 1, t.Half - 1), ez = Math.Clamp(zz + Big / 2, -t.Half + 1, t.Half - 1);
                    if (t.Height(ex, ez) > level) continue;
                    float x0 = x, z0 = zz, x1 = x + Big, z1 = zz + Big;
                    // Cells straddling the map's edge keep to the outside of it.
                    if (z0 < t.Half && z1 > -t.Half && x0 < t.Half && x1 > -t.Half)
                    {
                        if (x0 < -t.Half) x1 = -t.Half; else if (x1 > t.Half) x0 = t.Half;
                        else if (z0 < -t.Half) z1 = -t.Half; else z0 = t.Half;
                    }
                    Vector3 P(float px, float pz) => new(px, level, pz);
                    m.Raw(P(x0, z0), Vector3.Up, SeaDeep, open); m.Raw(P(x1, z1), Vector3.Up, SeaDeep, open); m.Raw(P(x1, z0), Vector3.Up, SeaDeep, open);
                    m.Raw(P(x0, z0), Vector3.Up, SeaDeep, open); m.Raw(P(x0, z1), Vector3.Up, SeaDeep, open); m.Raw(P(x1, z1), Vector3.Up, SeaDeep, open);
                }
            AddTile(m, start);
        }
    }

    static readonly Color SeaDeep = new(36, 76, 100);

    /// Rivers, lakes and the works on them.
    void Water(Mesh m)
    {
        m.Tag = Vector2.Zero;
        var rng = new Random(t.Seed + 91);
        foreach (var r in t.Rivers) RiverWater(m, r, rng);
        foreach (var l in t.Lakes) Lake(m, l, rng);
        foreach (var b in t.MapBridges) Bridge(m, b, rng);
        foreach (var (at, yaw) in t.Moored) Ship(m, new Vector3(at.X, t.SeaLevel ?? 0, at.Y), yaw, 1.2f, Sailcloth, true);
    }

    static readonly Color Sailcloth = new(214, 204, 178);

    /// A cog (docs/archive/WORLDMAP.md WM7): a round hull with a raised bow and a sterncastle, one mast and a square sail, `at` on
    /// the water. Furled it lies at a port's pier; under sail it is the ship your company crosses in (MapLife).
    internal static void Ship(Mesh m, Vector3 at, float yaw, float k, Color sail, bool furled)
    {
        var f = new Vector3(MathF.Cos(yaw), 0, MathF.Sin(yaw));
        Vector3 P(float fwd, float up) => at + f * fwd * k + Vector3.Up * up * k;
        Color hull = new(98, 72, 50), deck = new(142, 112, 78), spar = new(84, 62, 44);
        m.Box(P(0, -0.45f), 5.0f * k, 1.9f * k, 1.1f * k, yaw, hull);
        m.Box(P(2.9f, -0.2f), 1.0f * k, 1.3f * k, 1.15f * k, yaw, hull);          // the bow, rising
        m.Box(P(-2.2f, 0.65f), 1.5f * k, 2.0f * k, 0.6f * k, yaw, deck);          // the sterncastle
        m.Box(P(0.2f, 0.65f), 3.2f * k, 1.6f * k, 0.06f * k, yaw, deck);          // the deck
        m.Box(P(0.3f, 0.65f), 0.18f * k, 0.18f * k, 4.2f * k, yaw, spar);         // the mast
        m.Box(P(0.3f, 4.3f), 0.14f * k, 3.4f * k, 0.14f * k, yaw, spar);          // the yard
        if (furled) m.Box(P(0.3f, 4.02f), 0.3f * k, 3.0f * k, 0.28f * k, yaw, Sailcloth);
        else m.Box(P(0.5f, 1.7f), 0.1f * k, 3.2f * k, 2.6f * k, yaw, sail);
        m.Box(P(-0.15f, 4.95f), 0.9f * k, 0.05f * k, 0.3f * k, yaw, sail);        // the pennant
    }

    /// Keep the visible channel above the bed even where one bank drops sharply to the sea.
    /// Leave a small overlap below sea level so the two surfaces never fight at the mouth.
    internal static float ChannelLevel(float eased, float bed, float sea)
        => MathF.Max(MathF.Max(eased, bed + 0.16f), sea - 0.08f);

    /// A river: its surface (flow in the UVs), muddy banks rising to the land, reeds in the quiet stretches, and stepping
    /// stones across the fords that have no bridge.
    void RiverWater(Mesh m, River r, Random rng)
    {
        float half = r.Width / 2 + 1.2f, bankOut = r.Width / 2 + 4.2f + 2 * r.Widen, bank = r.Width / 2 + 3.5f + 2 * r.Widen;
        var path = r.Path;
        // The course every 2 m, its direction averaged over some metres either way: a river turned hard round a town
        // otherwise folds its ribbons over themselves at the kink, leaving flaps of bank standing out over the land.
        var smp = Resample(path, 2f);
        int count = smp.Count;
        if (count < 2) return;
        var nrm = new Vector2[count];
        var surf = new float[count];
        for (int i = 0; i < count; i++)
        {
            var d = Vector2.Zero;
            for (int j = Math.Max(0, i - 4); j <= Math.Min(count - 1, i + 4); j++) d += smp[j].D;
            d = d.LengthSquared() > 1e-6f ? Vector2.Normalize(d) : smp[i].D;
            nrm[i] = new Vector2(-d.Y, d.X);
            surf[i] = r.Levels != null ? r.LevelAt(smp[i].P) // a battlefield river: the level its bed was cut under
                : MathF.Min(t.Height(smp[i].P + nrm[i] * bank), t.Height(smp[i].P - nrm[i] * bank)) - 0.3f;
        }
        // The surface eased along the course (never above the lower bank it had), so it does not step at every sample.
        var eased = new float[count];
        for (int i = 0; i < count; i++)
        {
            float sum = 0; int k = 0;
            for (int j = Math.Max(0, i - 3); j <= Math.Min(count - 1, i + 3); j++) { sum += surf[j]; k++; }
            eased[i] = MathF.Min(surf[i], sum / k);
            if (r.Levels == null && t.SeaLevel is float sea && !r.AtBridge(smp[i].P))
            {
                var p = smp[i].P;
                var offset = nrm[i] * (half * 0.55f);
                float bed = MathF.Max(t.Height(p), MathF.Max(t.Height(p - offset), t.Height(p + offset)));
                eased[i] = ChannelLevel(eased[i], bed, sea);
            }
        }
        surf = eased;
        Vector3 V(Vector2 p, float y) => new(p.X, y, p.Y);
        // Across a bank, from the water's edge out to the grass: each bank vertex is computed once in parallel (4x fewer GroundColor/Height/NormalAt calls).
        float[] cols = { 0, 0.25f, 0.5f, 0.75f, 1 };
        int stride = cols.Length;
        var bankVerts = new VertexPNCT[count * 2 * stride];
        Parallel.For(0, count, i =>
        {
            Vector2 p = smp[i].P, n = nrm[i];
            float lvl = surf[i];
            for (int si = 0; si < 2; si++)
            {
                int side = si == 0 ? -1 : 1;
                int baseIdx = (i * 2 + si) * stride;
                for (int c = 0; c < stride; c++)
                {
                    float k = cols[c];
                    var q = p + n * side * MathHelper.Lerp(half - 0.3f, bankOut, k);
                    float ground = t.Height(q);
                    float y = c == 0 ? lvl + 0.03f : MathF.Max(ground + 0.06f, lvl + 0.09f);
                    var col = new Color(Vector3.Lerp(Mud, Vector3.Lerp(Shore, GroundColor(q), 0.5f + 0.5f * k * k), MathHelper.SmoothStep(0, 1, k)));
                    // Fade the outer verge back under the terrain rather than ending in a sharp ribbon.
                    if (r.Levels == null)
                    {
                        if (c == stride - 1) y = ground - 0.08f;
                        if (t.SeaLevel is float sea)
                        {
                            float shore = MathHelper.SmoothStep(0, 1, Math.Clamp((ground - sea + 0.6f) / 1.2f, 0, 1));
                            y = MathHelper.Lerp(ground - 0.12f, y, shore);
                            if (lvl < sea && ground < sea) y = MathF.Min(y, sea - 0.03f);
                        }
                    }
                    bankVerts[baseIdx + c] = new VertexPNCT(V(q, y), NormalAt(q), col, new Vector2(0, -0.48f));
                }
            }
        });
        float along = 0;
        for (int i = 0; i + 1 < count; i++)
        {
            Vector2 a = smp[i].P, b = smp[i + 1].P, na = nrm[i], nb = nrm[i + 1];
            float len = Vector2.Distance(a, b), la = surf[i], lb = surf[i + 1];
            Color ca = r.AtFord(a) ? WaterShallow : WaterDeep, cb = r.AtFord(b) ? WaterShallow : WaterDeep;
            float ya = -10 - along, yb = -10 - along - len;
            m.Raw(V(a - na * half, la), Vector3.Up, ca, new(-1, ya)); m.Raw(V(a + na * half, la), Vector3.Up, ca, new(1, ya)); m.Raw(V(b + nb * half, lb), Vector3.Up, cb, new(1, yb));
            m.Raw(V(a - na * half, la), Vector3.Up, ca, new(-1, ya)); m.Raw(V(b + nb * half, lb), Vector3.Up, cb, new(1, yb)); m.Raw(V(b - nb * half, lb), Vector3.Up, cb, new(-1, yb));
            // The banks: wet mud at the water's edge drying toward the grass, draped over the cut.
            for (int si = 0; si < 2; si++)
            {
                int side = si == 0 ? -1 : 1;
                int aBase = (i * 2 + si) * stride, bBase = ((i + 1) * 2 + si) * stride;
                for (int c = 0; c + 1 < stride; c++)
                {
                    var va0 = bankVerts[aBase + c]; var va1 = bankVerts[aBase + c + 1];
                    var vb0 = bankVerts[bBase + c]; var vb1 = bankVerts[bBase + c + 1];
                    m.V.Add(va0); m.V.Add(va1); m.V.Add(vb1);
                    m.V.Add(va0); m.V.Add(vb1); m.V.Add(vb0);
                }
                // Reeds in the quiet water by the bank (not at fords or bridges, and not everywhere), about one stretch in two.
                if (i % 2 == 0 && !r.AtFord(a) && !r.AtBridge(a) && Terrain.Noise(a.X * 0.05f, a.Y * 0.05f, t.Seed + 31 + side) > 0.55f)
                    Reeds(m, a + na * side * (half - 0.2f + rng.NextSingle() * 1.2f) + smp[i].D * rng.NextSingle() * len * 2, la, rng);
            }
            along += len;
        }
        // Stepping stones across each ford a road does not bridge.
        foreach (var f in r.Fords)
        {
            if (r.AtBridge(f) || t.MapBridges.Any(b => Vector2.DistanceSquared(b.At, f) < 64)) continue;
            int k = Nearest(f);
            var d = Vector2.Normalize(path[Math.Min(k + 1, path.Length - 1)] - path[Math.Max(k - 1, 0)]);
            var across = new Vector2(-d.Y, d.X);
            float level = r.Levels != null ? r.LevelAt(f) : MathF.Min(t.Height(f + across * (r.Width / 2 + 3.5f + 2 * r.Widen)), t.Height(f - across * (r.Width / 2 + 3.5f + 2 * r.Widen))) - 0.3f;
            for (float s = -half + 0.6f; s < half - 0.4f; s += 1.1f + rng.NextSingle() * 0.4f)
            {
                var p = f + across * s + d * (rng.NextSingle() - 0.5f) * 1.2f;
                var stone = Jitter(new Color(122, 118, 108), rng, 0.12f);
                m.Blob(new Vector3(p.X, level - 0.05f, p.Y), new Vector3(0.45f, 0.22f, 0.4f), stone, rng, 0.25f);
            }
        }

        int Nearest(Vector2 p)
        {
            int best = 0;
            for (int i = 1; i < path.Length; i++) if (Vector2.DistanceSquared(path[i], p) < Vector2.DistanceSquared(path[best], p)) best = i;
            return best;
        }
    }

    /// A clump of reeds standing in shallow water at `p` (water surface `level`); now and then a brown cattail head.
    void Reeds(Mesh m, Vector2 p, float level, Random rng)
    {
        int blades = 5 + rng.Next(5);
        var b0 = new Vector3(p.X, level - 0.1f, p.Y);
        for (int k = 0; k < blades; k++)
        {
            float ang = rng.NextSingle() * MathF.Tau, w = 0.05f + rng.NextSingle() * 0.04f, h = 0.7f + rng.NextSingle() * 0.6f;
            var o = new Vector3(rng.NextSingle() - 0.5f, 0, rng.NextSingle() - 0.5f) * 0.7f;
            var side = new Vector3(MathF.Cos(ang), 0, MathF.Sin(ang)) * w;
            var lean = new Vector3(rng.NextSingle() - 0.5f, 0, rng.NextSingle() - 0.5f) * 0.3f;
            var low = Jitter(ReedLow, rng, 0.1f);
            m.TriUp(b0 + o - side, b0 + o + side, b0 + o + Vector3.Up * h + lean, low, low, Jitter(ReedTip, rng, 0.1f), 0.6f);
            if (rng.Next(5) == 0)
            {
                var top = b0 + o + Vector3.Up * h * 0.85f + lean * 0.85f;
                m.TriUp(top - side * 1.4f, top + side * 1.4f, top + Vector3.Up * 0.22f, Cattail, Cattail, Cattail, 0.6f);
            }
        }
    }

    /// A lake or pond: a disc of still water a little below the lowest point of its shore, a sandy-muddy shore ring,
    /// and reeds here and there round the edge.
    void Lake(Mesh m, Lake l, Random rng)
    {
        const int Around = 36;
        float level = float.MaxValue;
        for (int i = 0; i < Around; i++)
        {
            float a = i * MathF.Tau / Around;
            level = MathF.Min(level, t.Height(l.Center + new Vector2(MathF.Cos(a), MathF.Sin(a)) * l.Edge(a)));
        }
        level -= 0.12f;
        Vector2 Ring(int i, float k) { float a = i * MathF.Tau / Around; return l.Center + new Vector2(MathF.Cos(a), MathF.Sin(a)) * l.Edge(a) * k; }
        Vector3 W(Vector2 p) => new(p.X, level, p.Y);
        Vector2 Still(float k) => new(5 + k, -10); // still water; x - 5 = the share of the way out to the shore
        Color edge = Color.Lerp(LakeDeep, WaterShallow, 0.8f);
        for (int i = 0; i < Around; i++)
        {
            int j = (i + 1) % Around;
            Vector2 i0 = Ring(i, 0.55f), j0 = Ring(j, 0.55f), i1 = Ring(i, 1.12f), j1 = Ring(j, 1.12f);
            m.Raw(W(l.Center), Vector3.Up, LakeDeep, Still(0)); m.Raw(W(j0), Vector3.Up, LakeDeep, Still(0.55f)); m.Raw(W(i0), Vector3.Up, LakeDeep, Still(0.55f));
            m.Raw(W(i0), Vector3.Up, LakeDeep, Still(0.55f)); m.Raw(W(j0), Vector3.Up, LakeDeep, Still(0.55f)); m.Raw(W(j1), Vector3.Up, edge, Still(1.12f));
            m.Raw(W(i0), Vector3.Up, LakeDeep, Still(0.55f)); m.Raw(W(j1), Vector3.Up, edge, Still(1.12f)); m.Raw(W(i1), Vector3.Up, edge, Still(1.12f));
            // The shore: from just under the water out onto the grass.
            Vector2 si = Ring(i, 0.95f), sj = Ring(j, 0.95f), oi = Ring(i, 1.3f), oj = Ring(j, 1.3f);
            Vector3 Si = new(si.X, MathF.Max(level + 0.02f, t.Height(si) + 0.04f), si.Y), Sj = new(sj.X, MathF.Max(level + 0.02f, t.Height(sj) + 0.04f), sj.Y);
            Vector3 Oi = new(oi.X, t.Height(oi) + 0.05f, oi.Y), Oj = new(oj.X, t.Height(oj) + 0.05f, oj.Y);
            Color wet = new(Vector3.Lerp(Mud, Shore, 0.4f)), dry = new(Vector3.Lerp(Shore, GroundColor(oi), 0.6f));
            m.Raw(Si, NormalAt(si), wet, Vector2.Zero); m.Raw(Oi, NormalAt(oi), dry, Vector2.Zero); m.Raw(Oj, NormalAt(oj), dry, Vector2.Zero);
            m.Raw(Si, NormalAt(si), wet, Vector2.Zero); m.Raw(Oj, NormalAt(oj), dry, Vector2.Zero); m.Raw(Sj, NormalAt(sj), wet, Vector2.Zero);
            if (Terrain.Noise(si.X * 0.3f, si.Y * 0.3f, l.Seed) > 0.55f) Reeds(m, Ring(i, 0.9f + rng.NextSingle() * 0.12f), level, rng);
        }
    }

    /// A bridge over a river on the map: a stone bridge (piers, a deck, low parapets) between towns, a plank bridge with
    /// rails out to a village. The deck runs level across from bank to bank.
    void Bridge(Mesh m, MapBridge b, Random rng)
    {
        float yaw = MathF.Atan2(b.Along.Y, b.Along.X), reach = b.Reach + 1.2f;
        var side = new Vector2(-b.Along.Y, b.Along.X);
        float deck = MathF.Max(t.Height(b.At - b.Along * reach), t.Height(b.At + b.Along * reach)) + 0.25f;
        float water = MathF.Min(t.Height(b.At + side * 4), t.Height(b.At - side * 4)) - 0.6f;
        if (MapProps3D.Has(b.Stone ? "map_bridge_stone" : "map_bridge_wood"))
        {
            MapProps3D.EmitBridge(m, b.Stone, new Vector3(b.At.X, deck, b.At.Y), yaw, reach, MathF.Max(1f, (deck - water) / 1.1f));
            return;
        }
        Vector3 At(float s, Vector2 off, float y) { var p = b.At + b.Along * s + off; return new Vector3(p.X, y, p.Y); }
        if (b.Stone)
        {
            var stone = Jitter(BridgeStone, rng, 0.05f);
            m.Box(At(0, Vector2.Zero, deck - 0.35f), reach * 2, 3.0f, 0.35f, yaw, stone);                         // the deck
            foreach (float s in new[] { -reach * 0.45f, reach * 0.45f }) m.Box(At(s, Vector2.Zero, water), 1.0f, 2.6f, deck - water - 0.3f, yaw, new Color(stone.ToVector3() * 0.80f)); // piers
            foreach (float s in new[] { -reach * 0.92f, reach * 0.92f }) m.Box(At(s, Vector2.Zero, water), 0.9f, 3.25f, deck - water + 0.08f, yaw, new Color(stone.ToVector3() * 0.76f)); // abutments
            foreach (int k in new[] { -1, 1 }) m.Box(At(0, side * k * 1.38f, deck), reach * 2, 0.28f, 0.56f, yaw, Jitter(BridgeStone, rng, 0.06f)); // parapets
        }
        else
        {
            for (float s = -reach; s < reach; s += 0.6f)
                m.Box(At(s + 0.3f, Vector2.Zero, deck - 0.18f), 0.56f, 2.2f, 0.18f, yaw, Jitter(DeckWood, rng, 0.08f)); // planks
            foreach (int k in new[] { -1, 1 })
            {
                for (float s = -reach; s <= reach + 0.01f; s += reach / 2) m.Box(At(s, side * k * 1.05f, water), 0.16f, 0.16f, deck - water + 0.55f, yaw, Jitter(FenceWood, rng, 0.08f));
                m.Box(At(0, side * k * 1.05f, deck + 0.45f), reach * 2, 0.08f, 0.08f, yaw, Jitter(FenceWood, rng, 0.06f));
            }
        }
    }
}
