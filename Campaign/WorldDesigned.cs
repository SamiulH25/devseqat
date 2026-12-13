using Microsoft.Xna.Framework;

namespace Ironfield;

/// WorldMap layout 5 (docs/archive/WORLDMAP.md WM1): the map built from the designed world (`Data/world.json`, `WorldDesign`)
/// instead of from a seed. Every campaign on it has the same land; the campaign's seed still deals lords, weather and
/// battles. Provinces are the design's land provinces (the sea is a look-up, not a province); borders follow the design's
/// warped nearest-centre rule, sampled once on a grid.
public sealed partial class WorldMap
{
    /// How much larger the game's map is than the drawn one: every drawn place, lake and ridge is spread out by this,
    /// so towns stand further apart (the owner, 2026-11-17: the drawn spacing felt crowded). Rivers keep their widths.
    public const float DesignScale = 1.33f;
    static Vector2 Drawn(float x, float y) => new Vector2(x, y) * DesignScale;
    static Vector2 Drawn(float[] p) => WorldDesign.At(p) * DesignScale;

    /// The layout built from Data/world.json.
    public const int DesignLayout = 5;
    /// The layout built from the 4x draft, Data/world6.json, with its uplands and cliffs (docs/pre-demo/WORLD_SCALE.md WS2).
    /// Not yet what new campaigns get: the map's terrain and drawing at this size wait for WS4.
    public const int DraftLayout = 6;
    /// Layout 7: the draft with its oddities mended (lakes off places and roads, sites ashore, ragged uplands, fields off slopes). Layout 6 stays for old saves.
    public const int MendedLayout = 7;
    /// The seed every designed map's own noise uses (ground, hills, ponds, invented names): the same land for every campaign.
    public const int DesignSeed = 1105;
    /// The size of a cell of the province grid on a designed map (world units): 2 on layout 5; the draft's grid is as fine
    /// against its warp as layout 5's (2 x the square root of the warp: 4 at 4x), or it would hold 11 million cells.
    float DesignCell = 2;

    /// Built from the design (layout 5 and on).
    public bool Designed => Layout >= DesignLayout;
    /// The share of the ground in play that is land (1 on a generated map, which is all land).
    public float LandShare { get; private set; } = 1;

    // The designed map's grid: each cell's land province (for a sea cell, the nearest land province), whether it is sea,
    // and a softened land fraction for the shore's heights.
    short[]? cellProvince;
    bool[]? cellSea;
    /// For each sea cell, the nearest land cell over the grid (itself for a land cell): where InLand puts a point at sea.
    int[]? cellShore;
    float[]? cellLand;
    int gridN;
    float gridOrigin;

    int Cell(Vector2 p, out int cx, out int cz)
    {
        cx = Math.Clamp((int)((p.X - gridOrigin) / DesignCell), 0, gridN - 1);
        cz = Math.Clamp((int)((p.Y - gridOrigin) / DesignCell), 0, gridN - 1);
        return cz * gridN + cx;
    }

    /// In the sea (always false on a generated map).
    public bool InSea(Vector2 p) => cellSea != null && cellSea[Cell(p, out _, out _)];

    /// How much of the ground near p is land, 0-1, smooth across the shore (1 on a generated map).
    public float Landness(Vector2 p)
    {
        if (cellLand == null) return 1;
        float fx = (p.X - gridOrigin) / DesignCell - 0.5f, fz = (p.Y - gridOrigin) / DesignCell - 0.5f;
        int x0 = Math.Clamp((int)MathF.Floor(fx), 0, gridN - 2), z0 = Math.Clamp((int)MathF.Floor(fz), 0, gridN - 2);
        float tx = Math.Clamp(fx - x0, 0, 1), tz = Math.Clamp(fz - z0, 0, 1);
        float a = cellLand[z0 * gridN + x0], b = cellLand[z0 * gridN + x0 + 1], c = cellLand[(z0 + 1) * gridN + x0], d = cellLand[(z0 + 1) * gridN + x0 + 1];
        return MathHelper.Lerp(MathHelper.Lerp(a, b, tx), MathHelper.Lerp(c, d, tx), tz);
    }

    Province DesignProvinceAt(Vector2 p) => Provinces[cellProvince![Cell(p, out _, out _)]];

    /// The map of layout 5: everything from the design, then the same finishing as layout 4 (roads routed over the land).
    /// An inn or a toll bridge (WS1) beside the road nearest to where it was drawn: 5 units off it, on dry land.
    Vector2 Roadside(Vector2 p)
    {
        Vector2 best = p, dir = Vector2.UnitX;
        float bd = float.MaxValue;
        for (int i = 0; i < Roads.Count; i++)
        {
            var (a, b) = Roads[i];
            float minX = MathF.Min(a.X, b.X), maxX = MathF.Max(a.X, b.X);
            float dx = p.X < minX ? minX - p.X : p.X > maxX ? p.X - maxX : 0;
            if (dx * dx >= bd) continue;
            float minY = MathF.Min(a.Y, b.Y), maxY = MathF.Max(a.Y, b.Y);
            float dy = p.Y < minY ? minY - p.Y : p.Y > maxY ? p.Y - maxY : 0;
            if (dx * dx + dy * dy >= bd) continue;
            var ab = b - a;
            float len2 = ab.LengthSquared();
            float t = len2 > 0 ? Math.Clamp(Vector2.Dot(p - a, ab) / len2, 0, 1) : 0;
            var q = a + ab * t;
            float d = Vector2.DistanceSquared(p, q);
            if (d < bd && len2 > 0) { bd = d; best = q; dir = Vector2.Normalize(ab); }
        }
        if (bd == float.MaxValue) return p;
        var side = new Vector2(-dir.Y, dir.X);
        if (Vector2.Dot(p - best, side) < 0) side = -side; // the side it was drawn on first
        foreach (var at in new[] { best + side * 5, best - side * 5 })
            if (!InSea(at) && RiverDist(at) > 4 && !OnCliff(at, 3)) return at;
        return best + side * 5;
    }

    /// Sub-stage timings from `FromDesign` (`--world-bench`).
    public readonly List<(string Stage, double Ms)> DesignTimes = new();

    static readonly System.Collections.Concurrent.ConcurrentDictionary<(WorldDesign Design, int Realms, int Layout), Lazy<WorldMap>> designCache = new();

    static WorldMap FromDesign(WorldDesign d, int realms, int layout = DesignLayout)
    {
        int realmCount = realms > 0 ? Math.Min(realms, Factions.All.Count) : Factions.All.Count;
        var template = designCache.GetOrAdd((d, realmCount, layout),
            _ => new Lazy<WorldMap>(() => BuildDesigned(d, realmCount, layout), LazyThreadSafetyMode.ExecutionAndPublication)).Value;
        return new WorldMap(template);
    }

    static WorldMap BuildDesigned(WorldDesign d, int realmCount, int layout)
    {
        long dMark = System.Diagnostics.Stopwatch.GetTimestamp();
        var m = new WorldMap(DesignSeed) { ExtentUsed = d.Extent * DesignScale, Layout = layout, DesignCell = 2 * MathF.Sqrt(MathF.Max(1, d.Warp)), SeaCell = 6 * MathF.Sqrt(MathF.Max(1, d.Warp)), drawnWarp = MathF.Max(1, d.Warp) };
        var rng = new Random(DesignSeed);
        var namer = new PlaceNamer(Names.Get(), DesignSeed);
        foreach (var s in d.Settlements) namer.Used.Add(s.Name); // invented province names never repeat a settlement's
        float span = m.ExtentUsed / LegacyExtent;
        // The design's realms are the data's realms, matched by culture (their ids need not agree).
        var faction = d.Realms.ToDictionary(r => r.Id, r => Math.Min(realmCount - 1, Math.Max(0, Factions.All.ToList().FindIndex(f => f.Culture == r.Culture))));

        // Provinces: the land ones, in the design's order.
        var landOf = new short[d.Provinces.Length];
        foreach (var p in d.Provinces)
        {
            if (p.Kind == "Sea") { landOf[p.Id] = -1; continue; }
            int f = faction[p.Realm];
            landOf[p.Id] = (short)m.Provinces.Count;
            m.Provinces.Add(new Province { Id = m.Provinces.Count, Name = namer.Next(Factions.CultureOf(f)), Kind = p.Kind, Center = Drawn(p.X, p.Y), Faction = f });
        }
        void DMark(string s) { long now = System.Diagnostics.Stopwatch.GetTimestamp(); m.DesignTimes.Add((s, System.Diagnostics.Stopwatch.GetElapsedTime(dMark, now).TotalMilliseconds)); dMark = now; }
        DMark("init + provinces");
        m.BuildGrid(d, landOf);
        DMark("BuildGrid");
        m.LinkNeighbours();
        DMark("LinkNeighbours");

        // Settlements as drawn, each in the province its place falls in.
        foreach (var s in d.Settlements)
        {
            var pos = Drawn(s.X, s.Y);
            int f = faction[s.Realm];
            m.Settlements.Add(new Settlement
            {
                // Its own people (WM5): the drawn subculture, whose villages raise the same root and whose men climb its own lines.
                Id = m.Settlements.Count, Province = m.DesignProvinceAt(pos).Id, Faction = f, Name = s.Name, Pos = pos,
                Culture = s.Subculture is { } sub && Factions.Culture(sub) is { Waiting: false } ? sub : Factions.CultureOf(f),
                Kind = s.Kind switch { "town" => SettlementKind.Town, "castle" => SettlementKind.Castle, _ => SettlementKind.Village },
                Rank = s.Kind == "castle" ? Math.Clamp(s.Rank == 0 ? 2 : s.Rank, 1, 3) : 0, // HD5: tower house, castle, great castle
            });
        }
        m.DesignRelief(d); // before the roads: the links the drawing left out must not run up a cliff (OverLand, WS3)
        DMark("DesignRelief");
        m.DesignRoads(d);
        DMark("DesignRoads");
        m.DesignSeaLanes(d);
        DMark("DesignSeaLanes");
        // A river's bends and its berth round places are in plain units, as on layout 5 (span / warp = layout 5's span): on the
        // 4x draft, span-sized berths (150 units) pushed rivers off their drawn lines and through the gorges' walls.
        foreach (var r in d.Rivers) m.Rivers.Add(m.DesignRiver(r, rng, span / MathF.Max(1, d.Warp)));
        foreach (var p in m.Provinces.Where(p => p.Kind is "Hills" or "Highlands"))
            for (int i = 0, n = p.Kind == "Highlands" ? 5 : 3; i < n; i++)
            {
                float a = rng.NextSingle() * MathF.Tau, dd = (10 + rng.NextSingle() * 30) * span;
                var c = p.Center + new Vector2(MathF.Cos(a), MathF.Sin(a)) * dd;
                if (m.InSea(c)) continue;
                m.hills.Add((c, (16 + rng.NextSingle() * 14) * span, (p.Kind == "Highlands" ? 7 : 5) + rng.NextSingle() * 5));
            }
        foreach (var r in d.Ridges)
        {
            var pts = Meander(r.Points.Select(Drawn).ToList(), 0, rng);
            var passes = new List<Vector2>();
            for (int i = 0; i + 1 < pts.Count; i++)
                foreach (var (ra, rb) in m.Roads)
                    if (Cross(pts[i], pts[i + 1], ra, rb) is Vector2 x) passes.Add(x);
            // On the draft (layout 6) a ridge is wider than River.Dist's 40-unit reach: measure it out to its own width.
            m.Ridges.Add(new River(pts.ToArray(), r.Width * DesignScale, passes.ToArray(), 18 + rng.NextSingle() * 6) { Skip = d.Warp > 1 ? r.Width * DesignScale + 8 : 40 });
        }
        m.ridgeIndex = null;
        foreach (var l in d.Lakes)
        {
            Vector2 at = Drawn(l.X, l.Y);
            float radius = l.Radius * DesignScale;
            if (layout >= MendedLayout) at = m.OffPlaces(at, radius);
            m.Lakes.Add(new Lake(at, radius, DesignSeed * 31 + l.Id));
        }
        DMark("rivers+hills+ridges+lakes");
        m.PlaceLakes(new Random(DesignSeed * 31 + 7), span, ponds: true);
        DMark("PlaceLakes(ponds)");
        m.LayRoads(true);
        DMark("LayRoads");
        if (layout >= MendedLayout) // the roads are routed after the ponds are dug: a pond one still crosses is filled in
        {
            m.Lakes.RemoveAll(l => l.Radius < 4 && m.RoadDist(l.Center) < l.Radius + 1);
            m.index = null;
        }
        foreach (var s in d.Sites)
        {
            var pos = Drawn(s.X, s.Y);
            if (layout >= MendedLayout && m.InSea(pos)) pos = m.OntoLand(pos);
            if (Campaign.RoadSiteKinds.Contains(s.Kind)) pos = m.Roadside(pos); // the roads were routed since they were drawn
            m.Sites.Add(new Site { Id = m.Sites.Count, Province = m.DesignProvinceAt(pos).Id, Kind = s.Kind, Pos = pos, Name = s.Name });
        }
        DMark("Sites+Roadside");
        _ = m.Index; // build the look-up grid now, behind the loading screen: the generated maps' site placing builds it, this map's
                     // drawn sites do not, and the first campaign tick stalled 0.8 s building it (docs/archive/WORLDMAP.md WM4)
        _ = m.RidgeIndex;
        m.PrepareSharedGrids();
        DMark("MapIndex");
        return m;
    }

    /// Pre-initialize immutable shared lookup tables once on the cached designed map template so every campaign clone shares them lock-free.
    void PrepareSharedGrids()
    {
        if (cliffs.Count > 0) _ = BuildFaces();
        speedOrigin = -(GroundHalf + 64);
        speedN = (int)MathF.Ceiling(2 * (GroundHalf + 64) / SpeedCell) + 1;
        speedGrid = new float[speedN * speedN];
        if (cliffs.Count + uplands.Count > 0)
        {
            climbOrigin = -(GroundHalf + 64);
            climbN = (int)MathF.Ceiling(2 * (GroundHalf + 64) / ClimbCell) + 1;
            climbGrid = new float[climbN * climbN];
        }
        travelOrigin = -ExtentUsed;
        travelN = (int)MathF.Ceiling(2 * ExtentUsed / TravelCell) + 1;
        travelCost = new float[travelN * travelN];
        Array.Fill(travelCost, float.NaN);
        InitPlanGrid(ref seaOpen, false);
    }

    void InitPlanGrid(ref bool[]? grid, bool water)
    {
        if (seaN == 0)
        {
            seaOrigin = -ExtentUsed;
            seaN = (int)MathF.Ceiling(2 * ExtentUsed / SeaCell) + 1;
        }
        if (!water && cliffs.Count > 0 && cliffNear == null)
        {
            cliffNear = new bool[seaN * seaN];
            for (int z = 0; z < seaN; z++)
                for (int x = 0; x < seaN; x++)
                    cliffNear[z * seaN + x] = OnCliff(new Vector2(seaOrigin + x * SeaCell, seaOrigin + z * SeaCell), SeaCell * 1.5f);
            cliffBlocked = new byte[seaN * seaN];
            for (int z = 0; z < seaN; z++)
                for (int x = 0; x < seaN; x++)
                {
                    int c = z * seaN + x;
                    var pc = new Vector2(seaOrigin + x * SeaCell, seaOrigin + z * SeaCell);
                    byte mask = 0;
                    int bit = 0;
                    for (int dz = -1; dz <= 1; dz++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            if ((dx | dz) == 0) continue;
                            int nx = x + dx, nz = z + dz;
                            if (nx >= 0 && nz >= 0 && nx < seaN && nz < seaN)
                            {
                                int id = nz * seaN + nx;
                                if ((cliffNear[c] || cliffNear[id]) && CrossesCliff(pc, new Vector2(seaOrigin + nx * SeaCell, seaOrigin + nz * SeaCell)))
                                    mask |= (byte)(1 << bit);
                            }
                            bit++;
                        }
                    cliffBlocked[c] = mask;
                }
        }
        if (grid == null)
        {
            grid = new bool[seaN * seaN];
            for (int z = 0; z < seaN; z++)
                for (int x = 0; x < seaN; x++)
                {
                    var p = new Vector2(seaOrigin + x * SeaCell, seaOrigin + z * SeaCell);
                    grid[z * seaN + x] = water ? Landness(p) < Afloat : !InSea(p) && !OnCliff(p, SeaCell * 0.75f);
                }
        }
        int n = seaN;
        ref var comp = ref (water ? ref waterComp : ref seaComp);
        if (comp == null)
        {
            var openGrid = grid;
            comp = new int[n * n];
            var q = new Queue<int>(1024);
            int cid = 0;
            for (int i = 0; i < n * n; i++)
            {
                if (!openGrid[i] || comp[i] != 0) continue;
                comp[i] = ++cid;
                q.Enqueue(i);
                while (q.TryDequeue(out int c))
                {
                    int cx = c % n, cz = c / n;
                    for (int dz = -1; dz <= 1; dz++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int x = cx + dx, z = cz + dz, id = z * n + x;
                            if ((dx | dz) == 0 || x < 0 || z < 0 || x >= n || z >= n || !openGrid[id] || comp[id] != 0) continue;
                            if (dx != 0 && dz != 0 && !openGrid[cz * n + x] && !openGrid[z * n + cx]) continue;
                            if (!water && cliffBlocked != null && (cliffBlocked[c] & (1 << ((dz + 1) * 3 + (dx + 1) - ((dz > 0 || (dz == 0 && dx > 0)) ? 1 : 0)))) != 0) continue;
                            comp[id] = cid;
                            q.Enqueue(id);
                        }
                }
            }
        }
    }

    /// The province grid: every cell's design province by the page's rule, the sea's cells given their nearest land
    /// province (so ProvinceAt always answers), and a land fraction softened over a few cells for the shore.
    void BuildGrid(WorldDesign d, short[] landOf)
    {
        gridOrigin = -GroundHalf;
        gridN = (int)MathF.Ceiling(2 * GroundHalf / DesignCell);
        int n = gridN;
        // The grid is the same for every campaign on this design: made once a process (the arrays are never written after).
        lock (gridCacheLock)
            if (gridCache is { } c && c.Design == d)
            {
                (cellProvince, cellSea, cellLand, cellShore, LandShare) = (c.Province, c.Sea, c.Land, c.Shore, c.Share);
                index = null;
                return;
            }
        var prov = new short[n * n];
        var sea = new bool[n * n];
        Parallel.For(0, n, z =>
        {
            for (int x = 0; x < n; x++)
            {
                var p = new Vector2(gridOrigin + (x + 0.5f) * DesignCell, gridOrigin + (z + 0.5f) * DesignCell);
                // Beyond the design's extent is open sea.
                short l = MathF.Max(MathF.Abs(p.X), MathF.Abs(p.Y)) > d.Extent * DesignScale ? (short)-1 : landOf[d.ProvinceAt(p / DesignScale)];
                prov[z * n + x] = l;
                sea[z * n + x] = l < 0;
            }
        });
        // The sea's cells take the land province nearest them over the grid (a breadth-first fill from the shore).
        var queue = new int[n * n];
        int qHead = 0, qTail = 0;
        var shore = new int[n * n];
        for (int i = 0; i < prov.Length; i++) if (prov[i] >= 0) { queue[qTail++] = i; shore[i] = i; }
        while (qHead < qTail)
        {
            int i = queue[qHead++], x = i % n, z = i / n;
            short pId = prov[i];
            int sh = shore[i];
            if (x > 0 && prov[i - 1] < 0) { prov[i - 1] = pId; shore[i - 1] = sh; queue[qTail++] = i - 1; }
            if (x < n - 1 && prov[i + 1] < 0) { prov[i + 1] = pId; shore[i + 1] = sh; queue[qTail++] = i + 1; }
            if (z > 0 && prov[i - n] < 0) { prov[i - n] = pId; shore[i - n] = sh; queue[qTail++] = i - n; }
            if (z < n - 1 && prov[i + n] < 0) { prov[i + n] = pId; shore[i + n] = sh; queue[qTail++] = i + n; }
        }
        // Land fraction, box-blurred twice over three cells each way: a shore some 12 units wide.
        var land = new float[n * n];
        for (int i = 0; i < land.Length; i++) land[i] = sea[i] ? 0 : 1;
        for (int pass = 0; pass < 2; pass++) land = Blur(land, n, 3);
        cellProvince = prov;
        cellSea = sea;
        cellLand = land;
        cellShore = shore;
        int landIn = 0, totalIn = 0;
        for (int z = 0; z < n; z++)
        {
            float wz = gridOrigin + (z + 0.5f) * DesignCell;
            if (MathF.Abs(wz) > ExtentUsed) continue;
            int row = z * n;
            for (int x = 0; x < n; x++)
            {
                float wx = gridOrigin + (x + 0.5f) * DesignCell;
                if (MathF.Abs(wx) > ExtentUsed) continue;
                totalIn++;
                if (!sea[row + x]) landIn++;
            }
        }
        LandShare = MathF.Max(0.05f, (float)(landIn / (double)totalIn));
        lock (gridCacheLock) gridCache = (d, prov, sea, land, shore, LandShare);
        index = null;
    }

    static readonly object gridCacheLock = new();
    static (WorldDesign Design, short[] Province, bool[] Sea, float[] Land, int[] Shore, float Share)? gridCache;

    /// The nearest point on land to p (p itself on land): the middle of the nearest land cell, a step further in so a
    /// party stopped there stands clear of the water's edge.
    /// A drawn lake slid off any place it would drown (and off the road at its gate).
    Vector2 OffPlaces(Vector2 at, float radius)
    {
        for (int i = 0; i < 4; i++)
            foreach (var s in Settlements)
            {
                var away = at - s.Pos;
                float need = radius * 1.3f + 16, d = away.Length();
                if (d < need) at = s.Pos + (d > 0.1f ? away / d : Vector2.UnitX) * need;
            }
        return at;
    }

    Vector2 OntoLand(Vector2 p)
    {
        int i = Cell(p, out _, out _);
        if (!cellSea![i]) return p;
        int j = cellShore![i];
        var land = new Vector2(gridOrigin + (j % gridN + 0.5f) * DesignCell, gridOrigin + (j / gridN + 0.5f) * DesignCell);
        var inward = land - p;
        return inward.LengthSquared() > 1e-4f ? land + Vector2.Normalize(inward) * DesignCell : land;
    }

    bool InExtent(int i)
    {
        float x = gridOrigin + (i % gridN + 0.5f) * DesignCell, z = gridOrigin + (i / gridN + 0.5f) * DesignCell;
        return MathF.Abs(x) <= ExtentUsed && MathF.Abs(z) <= ExtentUsed;
    }

    static float[] Blur(float[] src, int n, int r)
    {
        var tmp = new float[n * n];
        var dst = new float[n * n];
        int span = 2 * r + 1;
        Parallel.For(0, n, z =>
        {
            int row = z * n;
            float sum = 0;
            for (int x = -r; x <= r; x++) sum += src[row + Math.Clamp(x, 0, n - 1)];
            for (int x = 0; x < n; x++)
            {
                tmp[row + x] = sum / span;
                sum += src[row + Math.Min(n - 1, x + r + 1)] - src[row + Math.Max(0, x - r)];
            }
        });
        Parallel.For(0, n, x =>
        {
            float sum = 0;
            for (int z = -r; z <= r; z++) sum += tmp[Math.Clamp(z, 0, n - 1) * n + x];
            for (int z = 0; z < n; z++)
            {
                dst[z * n + x] = sum / span;
                sum += tmp[Math.Min(n - 1, z + r + 1) * n + x] - tmp[Math.Max(0, z - r) * n + x];
            }
        });
        return dst;
    }

    /// Provinces are neighbours where their land meets on the grid (a few cells of shared border, not a corner).
    void LinkNeighbours()
    {
        var shared = new Dictionary<(int, int), int>();
        int n = gridN;
        for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                int i = z * n + x;
                if (cellSea![i]) continue;
                foreach (int j in new[] { x < n - 1 ? i + 1 : -1, z < n - 1 ? i + n : -1 })
                {
                    if (j < 0 || cellSea[j] || cellProvince![j] == cellProvince[i]) continue;
                    var key = (Math.Min(cellProvince[i], cellProvince[j]), Math.Max(cellProvince[i], cellProvince[j]));
                    shared[key] = shared.GetValueOrDefault(key) + 1;
                }
            }
        foreach (var ((a, b), cells) in shared.OrderBy(k => k.Key))
            if (cells >= 3) { Provinces[a].Neighbors.Add(b); Provinces[b].Neighbors.Add(a); }
    }

    /// Does the straight line from a to b keep to the land? (Always on a generated map.)
    /// The AI's land and sea grid (6 units on layout 5; on the 4x draft 6 x the square root of the warp, 12, or a way round
    /// searched 1.2 million cells: WS7).
    float SeaCell = 6;
    int seaN;
    float seaOrigin;
    bool[]? seaOpen;
    float[] seaCostOf = Array.Empty<float>();
    int[] seaPrev = Array.Empty<int>(), seaSeen = Array.Empty<int>();
    int seaStamp;
    readonly object seaLock = new();

    /// A way round the sea for the AI's parties (docs/archive/WORLDMAP.md WM4): A* on a coarse land grid (6 units, land or not, every
    /// step the same), then pulled into straight legs wherever the line stays on land. The player's full planner prices roads,
    /// rivers and woods on a 4-unit grid and cleared two 170 000-cell arrays a plan; with every chasing lord re-planning it
    /// was most of the drawn map's campaign tick. The last point is `to`; a goal no land way reaches gives just `to`.
    public List<Vector2> PlanAroundSea(Vector2 from, Vector2 to) => PlanOver(ref seaOpen, false, from, to);

    /// The same search over the other half of the grid: a ship's way through open water, no longer than `reach` (WorldSea.cs).
    List<Vector2> PlanBySea(Vector2 from, Vector2 to, float reach) => PlanOver(ref waterOpen, true, from, to, reach / SeaCell);
    bool[]? waterOpen;
    bool[]? cliffNear;
    byte[]? cliffBlocked; // bitmask of the 8 neighbor directions blocked by a cliff face
    int[]? seaComp, waterComp;
    readonly PriorityQueue<int, float> seaQueue = new(1024);

    List<Vector2> PlanOver(ref bool[]? grid, bool water, Vector2 from, Vector2 to, float limit = float.MaxValue)
    {
        lock (seaLock)
        {
            InitPlanGrid(ref grid, water);
            if (seaCostOf.Length == 0)
            {
                seaCostOf = new float[seaN * seaN]; seaPrev = new int[seaN * seaN]; seaSeen = new int[seaN * seaN];
            }
            var seaOpen = grid!;
            int n = seaN;
            int Of(Vector2 p) => Math.Clamp((int)MathF.Round((p.Y - seaOrigin) / SeaCell), 0, n - 1) * n + Math.Clamp((int)MathF.Round((p.X - seaOrigin) / SeaCell), 0, n - 1);
            Vector2 At(int c) => new(seaOrigin + c % n * SeaCell, seaOrigin + c / n * SeaCell);
            var comp = water ? waterComp! : seaComp!;
            int start = Of(from), end = Of(to);
            if (!seaOpen[end] && !water && cliffs.Count > 0) end = OpenNear(end, to);
            if (seaOpen[start] && seaOpen[end] && comp[start] != comp[end]) return new List<Vector2> { to };
            if (++seaStamp == int.MaxValue) { Array.Clear(seaSeen); seaStamp = 1; }
            var open = seaQueue;
            open.Clear();
            seaSeen[start] = seaStamp; seaCostOf[start] = 0; seaPrev[start] = -1;
            open.Enqueue(start, 0);
            var goal = At(end);
            bool found = false;
            while (open.TryDequeue(out int c, out float est0))
            {
                if (c == end) { found = true; break; }
                float cc = seaCostOf[c];
                if (est0 > cc + Vector2.Distance(At(c), goal) / SeaCell + 1e-3f) continue;
                int cx = c % n, cz = c / n;
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int x = cx + dx, z = cz + dz, id = z * n + x;
                        if ((dx | dz) == 0 || x < 0 || z < 0 || x >= n || z >= n || !seaOpen[id] && id != end) continue;
                        if (dx != 0 && dz != 0 && !seaOpen[cz * n + x] && !seaOpen[z * n + cx]) continue; // no slipping between two sea cells
                        if (!water && cliffBlocked != null && (cliffBlocked[c] & (1 << ((dz + 1) * 3 + (dx + 1) - ((dz > 0 || (dz == 0 && dx > 0)) ? 1 : 0)))) != 0) continue; // nor past a cliff's end (WS3)
                        float nc = cc + (dx != 0 && dz != 0 ? 1.4142f : 1);
                        if (seaSeen[id] == seaStamp && nc >= seaCostOf[id]) continue;
                        float est = nc + Vector2.Distance(At(id), goal) / SeaCell;
                        if (est > limit) continue;
                        seaSeen[id] = seaStamp; seaCostOf[id] = nc; seaPrev[id] = c;
                        open.Enqueue(id, est);
                    }
            }
            if (!found) return new List<Vector2> { to };

            // A goal on a cliff's face (a brigand's wander point, WS3): its cell is shut and no step may cross into it, so the
            // search ran through the whole land. Aim instead at the nearest open cell that reaches the goal without crossing.
            int OpenNear(int c, Vector2 goal)
            {
                int gx = c % n, gz = c / n, near = c;
                for (int r = 1; r <= 4; r++)
                {
                    float bd = float.MaxValue;
                    for (int z = gz - r; z <= gz + r; z++)
                        for (int x = gx - r; x <= gx + r; x++)
                        {
                            if (x < 0 || z < 0 || x >= n || z >= n || Math.Max(Math.Abs(x - gx), Math.Abs(z - gz)) != r) continue;
                            int id = z * n + x;
                            if (!seaOpen[id] || CrossesCliff(At(id), goal)) continue;
                            float d = Vector2.DistanceSquared(At(id), goal);
                            if (d < bd) { bd = d; near = id; }
                        }
                    if (near != c) return near;
                }
                return c;
            }
            var cells = new List<Vector2>();
            for (int i = end; i >= 0 && i != start; i = seaPrev[i]) cells.Add(At(i));
            cells.Add(from);
            cells.Reverse();
            cells[^1] = to;
            // Straight legs: from each corner on to the furthest later point the line reaches over land.
            var way = new List<Vector2>();
            int at = 0;
            while (at < cells.Count - 1)
            {
                int next = at + 1;
                for (int j = at + 2, misses = 0; j < cells.Count && misses < 16; j++)
                    if (water ? OverWater(cells[at], cells[j]) : OverLand(cells[at], cells[j])) { next = j; misses = 0; } else misses++;
                way.Add(cells[next]);
                at = next;
            }
            return way;
        }
    }

    public bool OverLand(Vector2 a, Vector2 b)
    {
        var sea = cellSea;
        if (sea == null) return true;
        int steps = (int)MathF.Ceiling(Vector2.Distance(a, b) / DesignCell);
        if (steps > 1)
        {
            float cell = DesignCell, orig = gridOrigin;
            int n = gridN, max = n - 1;
            for (int i = 1; i < steps; i++)
            {
                var p = Vector2.Lerp(a, b, i / (float)steps);
                int cx = (int)((p.X - orig) / cell);
                if (cx < 0) cx = 0; else if (cx > max) cx = max;
                int cz = (int)((p.Y - orig) / cell);
                if (cz < 0) cz = 0; else if (cz > max) cz = max;
                if (sea[cz * n + cx]) return false;
            }
        }
        return !CrossesCliff(a, b); // a straight way up a cliff is no way (WS3)
    }

    /// The drawn roads, then the links the drawing left out: every village to a town or castle near it, and every town and
    /// castle into one network wherever the land joins (the shortest land links first). Straight here; LayRoads routes them.
    void DesignRoads(WorldDesign d)
    {
        foreach (var r in d.Roads)
            for (int i = 0; i + 1 < r.Points.Length; i++) Roads.Add((Drawn(r.Points[i]), Drawn(r.Points[i + 1])));
        // Which settlement a road end is (the drawing puts ends on settlements); union-find over the settlements.
        var parent = Enumerable.Range(0, Settlements.Count).ToArray();
        int Find(int i) => parent[i] == i ? i : parent[i] = Find(parent[i]);
        void Join(int a, int b) => parent[Find(a)] = Find(b);
        int At(Vector2 p) => Settlements.FindIndex(s => Vector2.DistanceSquared(s.Pos, p) < 1);
        foreach (var (a, b) in Roads)
            if (At(a) is int i and >= 0 && At(b) is int j and >= 0) Join(i, j);
        var seats = Settlements.Where(s => s.Kind != SettlementKind.Village).ToList();
        bool Ends(Settlement s) => Roads.Any(r => Vector2.DistanceSquared(r.A, s.Pos) < 1 || Vector2.DistanceSquared(r.B, s.Pos) < 1);
        foreach (var v in Settlements.Where(s => s.Kind == SettlementKind.Village && !Ends(s)))
        {
            var seat = seats.OrderBy(t => (t.Province == v.Province ? 0 : 40) + Vector2.Distance(t.Pos, v.Pos)).FirstOrDefault(t => OverLand(v.Pos, t.Pos));
            if (seat == null) continue;
            Roads.Add((seat.Pos, v.Pos));
            Join(v.Id, seat.Id);
        }
        var pairs = new List<(float D, Settlement A, Settlement B)>();
        for (int i = 0; i < seats.Count; i++)
            for (int j = i + 1; j < seats.Count; j++)
            {
                float dd = Vector2.Distance(seats[i].Pos, seats[j].Pos);
                if (dd < 160 * DesignScale * d.Warp) pairs.Add((dd, seats[i], seats[j]));
            }
        foreach (var (_, a, b) in pairs.OrderBy(p => p.D))
            if (Find(a.Id) != Find(b.Id) && OverLand(a.Pos, b.Pos)) { Roads.Add((a.Pos, b.Pos)); Join(a.Id, b.Id); }
        // A seat whose every straight line crosses a bay: join it through the villages, hop by hop along the land.
        if (seats.Select(s => Find(s.Id)).Distinct().Count() > 1)
        {
            var hops = new List<(float D, Settlement A, Settlement B)>();
            for (int i = 0; i < Settlements.Count; i++)
                for (int j = i + 1; j < Settlements.Count; j++)
                {
                    float dd = Vector2.Distance(Settlements[i].Pos, Settlements[j].Pos);
                    if (dd < 90 * DesignScale * d.Warp) hops.Add((dd, Settlements[i], Settlements[j]));
                }
            foreach (var (_, a, b) in hops.OrderBy(p => p.D))
                if (Find(a.Id) != Find(b.Id) && OverLand(a.Pos, b.Pos)) { Roads.Add((a.Pos, b.Pos)); Join(a.Id, b.Id); }
        }
    }

    /// A drawn river as the map carries it: its few drawn points wander between, kept clear of settlements.
    River DesignRiver(WorldDesign.Line r, Random rng, float span)
    {
        // Near a cliff (a gorge's walls, WS2) the river keeps to its drawn line, or its bends would cut through the walls.
        var pts = Meander(r.Points.Select(Drawn).ToList(), 6 * MathF.Sqrt(span), rng, cliffs.Count == 0 ? null : CliffCalm);
        for (int i = 0; i < pts.Count; i++)
            foreach (var st in Settlements)
            {
                var away = pts[i] - st.Pos;
                float dist = away.Length();
                if (dist < 9 * span) pts[i] = st.Pos + (dist > 0.01f ? away / dist : Vector2.UnitX) * 9 * span;
            }
        var path = pts.ToArray();
        var bridges = new List<Vector2>();
        for (int i = 0; i + 1 < path.Length; i++)
            foreach (var (a, b) in Roads)
                if (Cross(path[i], path[i + 1], a, b) is Vector2 x) bridges.Add(x);
        return new River(path, r.Width, bridges.ToArray(), 1.5f) { Widen = 2 };
    }

    /// How freely a river may swing at p: 0 within 30 units of a cliff, all of it past 80.
    float CliffCalm(Vector2 p)
    {
        float near = float.MaxValue;
        foreach (var c in cliffs)
        {
            if (p.X < c.Min.X || p.Y < c.Min.Y || p.X > c.Max.X || p.Y > c.Max.Y) continue;
            for (int i = 1; i < c.Points.Length; i++)
            {
                Vector2 a = c.Points[i - 1], ab = c.Points[i] - a;
                float l2 = ab.LengthSquared(), t = l2 > 0 ? Math.Clamp(Vector2.Dot(p - a, ab) / l2, 0, 1) : 0;
                near = MathF.Min(near, Vector2.Distance(p, a + ab * t));
            }
        }
        return MathHelper.SmoothStep(0, 1, Math.Clamp((near - 30) / 50, 0, 1));
    }

    /// A drawn line's points every 4 units, swinging up to `swing` to either side between its drawn points (not at them).
    static List<Vector2> Meander(List<Vector2> drawn, float swing, Random rng, Func<Vector2, float>? calm = null)
    {
        var pts = new List<Vector2>();
        float ph = rng.NextSingle() * MathF.Tau;
        for (int k = 0; k + 1 < drawn.Count; k++)
        {
            Vector2 a = drawn[k], b = drawn[k + 1];
            float len = Vector2.Distance(a, b);
            var side = len > 0 ? new Vector2(-(b - a).Y, (b - a).X) / len : Vector2.Zero;
            int steps = Math.Max(1, (int)(len / 4));
            for (int i = k == 0 ? 0 : 1; i <= steps; i++)
            {
                float t = i / (float)steps, s = t * len;
                float w = MathF.Sin(MathF.PI * t) * (MathF.Sin(s * 0.05f + ph) + 0.4f * MathF.Sin(s * 0.13f + ph * 2)) * swing;
                var on = Vector2.Lerp(a, b, t);
                pts.Add(on + side * (calm == null ? w : w * calm(on)));
            }
        }
        return pts;
    }
}
