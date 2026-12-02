using Microsoft.Xna.Framework;

namespace Ironfield;

/// How a settlement lies on the map (docs/archive/SETTLEMENTS.md): its people's style, its footprint, the roads that leave it, the water
/// by it, the way its gate faces and where a party stands outside that gate. Derived at each map build, never saved. Headless.
public sealed record PlacePlan(int Id, SettlementKind Kind, int Size, string Style, Vector2 Pos, int Seed, float Radius)
{
    /// Bearings (radians, atan2 of z over x) of the roads that leave it: the main road first.
    public float[] Roads { get; init; } = Array.Empty<float>();
    /// Bearings where water (sea, river, lake) lies within its footprint, or just past it.
    public float[] Water { get; init; } = Array.Empty<float>();
    /// The way its main gate faces (bearing).
    public float Front { get; init; }
    /// Where a party in it stands: before the gate, on dry ground.
    public Vector2 Doorstep { get; init; }
    /// A port's quay: the shore end of its pier.
    public Vector2? Quay { get; init; }
    /// A walled town's wall (SM2): its corners in order round it, the gates in it, and its market square. Empty when unwalled.
    public Vector2[] Ring { get; init; } = Array.Empty<Vector2>();
    public Gate[] Gates { get; init; } = Array.Empty<Gate>();
    public Vector2 Square { get; init; }
    /// The ground of each building the place's model raises (SM2: towns; villages and castles build from the plan in code).
    public Lot[] Lots { get; init; } = Array.Empty<Lot>();

    public PlaceStyle Look => Architecture.Of(Style);

    /// How wide a road runs at `at`, as a share of its width in the country: a town's streets narrow to 0.62 inside it
    /// (World.Roads draws them so; `WorldMap.LayTown` lays the houses to the narrowed width).
    public static float StreetScale(IReadOnlyList<PlacePlan> places, Vector2 at)
    {
        float k = 1;
        foreach (var p in places)
        {
            if (p.Kind == SettlementKind.Castle) continue;
            float d = Vector2.Distance(p.Pos, at) / p.Radius, narrow = p.Kind == SettlementKind.Town ? 0.62f : 0.7f;
            if (d < 1.15f) k = MathF.Min(k, MathHelper.Lerp(narrow, 1, MathHelper.SmoothStep(0, 1, (d - 0.8f) / 0.35f)));
        }
        return k;
    }
    public static Vector2 Dir(float bearing) => new(MathF.Cos(bearing), MathF.Sin(bearing));
}

/// What a place's model shows of its state (docs/archive/SETTLEMENTS.md): the colours its flags fly (a `Style.Sides` palette; -1 none),
/// how well it does (`Wealth`: 0 poor, 1 middling, 2 rich), the works it has built (a bit per `WorkIds`) and its walls' level;
/// (SM5) how battered its walls are (`Battered`: 0 whole, 1-2 knocked about, 3 breached), the colours of a camp besieging it
/// (`Besieger`, -1 none) and the engines it has ready (a bit per `EngineIds`), and whether it burns (a village just raided).
public readonly record struct PlaceState(int Palette, int Wealth = 1, int Works = 0, int Walls = 0, int Battered = 0, int Besieger = -1, int Engines = 0, bool Burning = false, int Arms = 0)
{
    /// The siege engines a camp shows: mangonel and trebuchet on their spots, the ram at the gate, the tower by the wall.
    public static readonly string[] EngineIds = { "mangonel", "trebuchet", "ram", "tower" };
    /// The band of a settlement's `Battered` (0-1; 1 is a breach).
    public static int BatteredOf(float battered) => battered >= 1 ? 3 : battered >= 0.6f ? 2 : battered >= 0.2f ? 1 : 0;
    public static readonly PlaceState None = new(-1);
    /// The buildings a model shows, in the order of their sites (`LotUse.Works` lots, one each); walls show in the circuit.
    public static readonly string[] WorkIds = { "barracks", "granary", "yard", "stables", "chapel", "kennel", "watchtower", "market" };
    /// The wealth band of a prosperity (0-100): a place shows a change only when it crosses a band.
    public static int WealthOf(float prosperity) => prosperity < 30 ? 0 : prosperity >= 80 ? 2 : 1;
    public bool Has(int work) => (Works >> work & 1) != 0;
}

public sealed partial class WorldMap
{
    /// Each settlement's plan by id (`PlanPlaces`, made with the terrain in `BuildTerrain`).
    public IReadOnlyDictionary<int, PlacePlan> Plans { get; private set; } = new Dictionary<int, PlacePlan>();

    /// The footprint of a place: what its model covers, before the nearest neighbour trims it.
    public static float FootprintOf(SettlementKind kind, int size) => kind switch
    {
        SettlementKind.Town => 13,
        SettlementKind.Village => 5.5f,
        _ => size switch { 1 => 4.2f, 3 => 9, _ => 6.2f },
    };

    /// Lay out every settlement's plan from the map as built: roads, water, footprint and front.
    public List<PlacePlan> PlanPlaces()
    {
        RoadDist(Vector2.Zero); // ensure MapIndex is built before parallel workers read it
        var roadBoxes = new (Vector2 Min, Vector2 Max)[RoadLines.Count];
        for (int ri = 0; ri < RoadLines.Count; ri++)
        {
            var min = new Vector2(float.MaxValue); var max = new Vector2(float.MinValue);
            foreach (var pt in RoadLines[ri].Points) { min = Vector2.Min(min, pt); max = Vector2.Max(max, pt); }
            roadBoxes[ri] = (min, max);
        }
        roadLineBoxes = roadBoxes;
        var planArr = new PlacePlan[Settlements.Count];
        Parallel.For(0, Settlements.Count, idx =>
        {
            var s = Settlements[idx];
            float nearest = 99;
            bool any = false;
            for (int j = 0; j < Settlements.Count; j++)
            {
                if (j == idx) continue;
                var o = Settlements[j];
                float d = Vector2.Distance(o.Pos, s.Pos) - FootprintOf(o.Kind, o.Size) * 0.6f;
                if (!any || d < nearest) { nearest = d; any = true; }
            }
            float radius = MathF.Max(FootprintOf(s.Kind, s.Size) * 0.55f, MathF.Min(FootprintOf(s.Kind, s.Size), nearest * 0.85f));
            var roads = RoadBearings(s.Pos, radius + 1.5f, roadBoxes);
            var water = WaterBearings(s.Pos, radius * 1.15f);
            Vector2? quay = Quays.TryGetValue(s.Id, out var q) ? q.Shore : null;
            float front = roads.Length > 0 ? roads[0] : water.Length > 0 ? water[0] + MathF.PI : MathF.PI * 1.5f; // no road: turn its back on the water, else face the map's near side
            planArr[idx] = new PlacePlan(s.Id, s.Kind, s.Size, s.Culture, s.Pos, s.Id * 31 + Seed, radius)
            {
                Roads = roads, Water = water, Front = front, Doorstep = DoorstepOf(s.Pos, front, radius), Quay = quay,
            };
        });
        var plans = planArr.ToList();
        // Towns and villages are laid out after every plan is known (a street narrows by any town it runs through), in parallel.
        streetPlans.Clear();
        streetPlans.AddRange(plans.Where(p => p.Kind != SettlementKind.Castle));
        BuildStreetGrid();
        basePlans.Clear();
        basePlans.AddRange(plans);
        RoadDist(Vector2.Zero); // the look-up grid, built before the workers read it
        var laid = plans.ToArray();
        Parallel.For(0, laid.Length, k => laid[k] = laid[k].Kind switch
        {
            SettlementKind.Town => LayTown(laid[k]),
            SettlementKind.Village => LayVillage(laid[k]),
            _ => LayCastle(laid[k]),
        });
        plans = laid.ToList();
        Plans = plans.ToDictionary(p => p.Id);
        return plans;
    }

    /// Water at p, for laying out a place: the sea, a river's channel or a lake (grown by `pad`).
    public bool Wet(Vector2 p, float pad = 0) =>
        Landness(p) < 0.55f || Rivers.Any(r => r.Within(p, r.Width / 2 + 1 + pad)) || InLake(p, pad);

    /// The roads that cross a circle round p, as bearings, the busiest first (a town road before a village track, then by
    /// how straight it runs out). Rays every 7.5 degrees; neighbouring hits are one road.
    float[] RoadBearings(Vector2 p, float r, (Vector2 Min, Vector2 Max)[] roadBoxes)
    {
        const int N = 48;
        var hit = new bool[N];
        for (int i = 0; i < N; i++) hit[i] = RoadDist(p + PlacePlan.Dir(i * MathF.Tau / N) * r) < 1.6f;
        bool all = hit.All(h => h);
        var found = new List<(float Bearing, float Weight)>();
        for (int i = 0; i < N; i++)
        {
            if (!hit[i] || (all ? i != 0 : hit[(i + N - 1) % N])) continue; // the start of a run (a ring all road is one run)
            int len = 0;
            while (len < N && hit[(i + len) % N]) len++;
            float b = (i + (len - 1) / 2f) * MathF.Tau / N;
            var at = p + PlacePlan.Dir(b) * r;
            bool village = false;
            if (RoadLines.Count > 0)
            {
                float bestD = float.MaxValue;
                for (int ri = 0; ri < RoadLines.Count; ri++)
                {
                    var (min, max) = roadBoxes[ri];
                    float dx = at.X < min.X ? min.X - at.X : at.X > max.X ? at.X - max.X : 0;
                    if (dx >= bestD) continue;
                    float dy = at.Y < min.Y ? min.Y - at.Y : at.Y > max.Y ? at.Y - max.Y : 0;
                    if (dx * dx + dy * dy >= bestD * bestD) continue;
                    float d = LineDist(RoadLines[ri].Points, at);
                    if (d < bestD) { bestD = d; village = RoadLines[ri].Village; }
                }
            }
            found.Add((MathHelper.WrapAngle(b), (village ? 0 : 10) + (RoadDist(p + PlacePlan.Dir(b) * r * 1.6f) < 2 ? 1 : 0)));
        }
        return found.OrderByDescending(f => f.Weight).Select(f => f.Bearing).ToArray();
    }

    /// The bearings toward water within r of p (every 15 degrees, at half and full reach), merged into runs.
    float[] WaterBearings(Vector2 p, float r)
    {
        const int N = 24;
        var hit = new bool[N];
        for (int i = 0; i < N; i++) hit[i] = Wet(p + PlacePlan.Dir(i * MathF.Tau / N) * r * 0.5f) || Wet(p + PlacePlan.Dir(i * MathF.Tau / N) * r);
        bool all = hit.All(h => h);
        var found = new List<float>();
        for (int i = 0; i < N; i++)
        {
            if (!hit[i] || (all ? i != 0 : hit[(i + N - 1) % N])) continue;
            int len = 0;
            while (len < N && hit[(i + len) % N]) len++;
            found.Add(MathHelper.WrapAngle((i + (len - 1) / 2f) * MathF.Tau / N));
        }
        return found.ToArray();
    }

    /// Where a party stands at a place: out before its gate, turned toward dry ground if the gate looks onto water.
    Vector2 DoorstepOf(Vector2 p, float front, float radius)
    {
        for (int k = 0; k < 12; k++)
        {
            float b = front + (k % 2 == 0 ? 1 : -1) * (k + 1) / 2 * MathF.PI / 6;
            var at = p + PlacePlan.Dir(b) * (radius + 2.2f);
            if (!Wet(at, 0.5f)) return at;
        }
        return p + PlacePlan.Dir(front) * (radius + 2.2f);
    }

    static float LineDist(Vector2[] pts, Vector2 p)
    {
        float best = float.MaxValue;
        for (int i = 0; i + 1 < pts.Length; i++) best = MathF.Min(best, SegDist(pts[i], pts[i + 1], p));
        return best;
    }

    /// The distance from p to the segment a-b.
    static float SegDist(Vector2 a, Vector2 b, Vector2 p)
    {
        var ab = b - a;
        float k = ab.LengthSquared() < 1e-6f ? 0 : Math.Clamp(Vector2.Dot(p - a, ab) / ab.LengthSquared(), 0, 1);
        return Vector2.Distance(p, a + ab * k);
    }
}
