using Microsoft.Xna.Framework;

namespace Ironfield;

/// How a village is laid out: strung along its street, ringed round a green, or scattered crofts.
public enum VillagePlan { Street, Green, Scattered }

/// Terrain: what people built on a field (docs/pre-demo/BATTLEFIELDS.md BF5): villages, farmsteads, orchards, standing stones.
public sealed partial class Terrain
{
    /// Village: its plan, the way its long side runs, and its half length and half width.
    public VillagePlan Plan { get; private set; }
    Vector2 villageAxis = Vector2.UnitX;
    float villageRx = 40, villageRz = 18;
    /// The least distance between two houses' centres: a lane a company can file through.
    const float Lane = 8.6f;
    /// Houses keep within this of the centre line, clear of both deployments.
    const float HouseDepth = 21.5f;

    void ShapeVillage(Random rng)
    {
        Plan = (VillagePlan)rng.Next(3);
        villageRx = 34 + rng.NextSingle() * 18;
        villageRz = 17 + rng.NextSingle() * 4;
        // On the road where there is one, along it.
        float u = (rng.NextSingle() * 44 - 22) * Params.Scale;
        if (Params.Road)
        {
            VillageAt = RoadAt(u);
            villageAxis = Vector2.Normalize(RoadAt(u + 6) - RoadAt(u - 6));
        }
        else
        {
            villageAxis = Turn(Vector2.UnitX, rng.NextSingle() * 0.8f - 0.4f);
            VillageAt = new Vector2(u, rng.NextSingle() * 6 - 3);
        }
        float lean = Params.Favour < 0 ? 0 : Params.Favour == 0 ? -7 : 7; // on the chooser's side
        VillageAt = new Vector2(VillageAt.X, Params.Road ? Math.Clamp(VillageAt.Y, -12, 12) : VillageAt.Y + lean);
    }

    /// A `Foliage.Dry` that marks a rock as a standing stone.
    public const float Menhir = 9;

    /// How far out of the village p lies: 0 at its middle, 1 at its edge.
    float InVillage(Vector2 p)
    {
        var d = p - VillageAt;
        float u = Vector2.Dot(d, villageAxis), v = d.Y * villageAxis.X - d.X * villageAxis.Y;
        return MathF.Sqrt(Sq(u / villageRx) + Sq(v / villageRz));
    }

    /// A point `u` along the village and `v` across it.
    public Vector2 VillagePoint(float u, float v) => VillageAt + villageAxis * u + new Vector2(-villageAxis.Y, villageAxis.X) * v;

    /// A house at p facing `yaw`, if there is room for it and its lanes.
    bool BuildHouse(Vector2 p, float yaw, Random rng, float scale = 1)
    {
        if (MathF.Abs(p.Y) > HouseDepth * Params.Scale || RoadDist(p) < 4.8f || WaterDepth(p) > 0 || Rivers.Any(r => r.Dist(p) < r.Width / 2 + 6) || AtSea(p)) return false;
        if (Foliage.Any(f => f.Kind == FoliageKind.House && Vector2.DistanceSquared(f.Pos, p) < Lane * Lane) || Blocked(p, 3.5f)) return false;
        float s = scale > 1.2f ? scale : scale * (0.85f + rng.NextSingle() * 0.3f);
        Add(new Foliage(FoliageKind.House, p, s, 2.6f * (scale > 1.2f ? 1.2f : MathF.Min(1.05f, s)), rng.Next(), yaw == 0 ? MathF.Tau : yaw)); // Dry holds the yaw a house is drawn at
        return true;
    }

    /// A fence from a to b where it is on dry ground and off the road.
    void YardFence(Vector2 a, Vector2 b)
    {
        var m = (a + b) / 2;
        if (RoadDist(a) > 4 && RoadDist(b) > 4 && RoadDist(m) > 4 && !Rivers.Any(r => MathF.Min(r.Dist(m), MathF.Min(r.Dist(a), r.Dist(b))) < r.Width / 2 + 5) && WaterDepth(a) == 0 && WaterDepth(b) == 0 && MathF.Abs(a.Y) < 28 && MathF.Abs(b.Y) < 28 && !House(m, 1.5f))
            AddFeature(FeatureKind.Fence, a, b);
    }

    void PlaceVillage(Random rng)
    {
        float along = MathF.Atan2(villageAxis.Y, villageAxis.X);
        switch (Plan)
        {
            case VillagePlan.Street: // two rows facing each other across the street, a few crofts behind
                for (float u = -villageRx + 4; u < villageRx - 2; u += 9 + rng.NextSingle() * 2)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var p = VillagePoint(u + rng.NextSingle() * 2 - 1, side * (7.5f + rng.NextSingle() * 1.5f));
                        if (rng.Next(7) == 0 || !BuildHouse(p, along, rng)) continue;
                        if (rng.Next(4) == 0) BuildHouse(VillagePoint(u + 2, side * 17), along + MathHelper.PiOver2, rng, 0.8f);
                        else if (rng.Next(2) == 0) YardFence(VillagePoint(u - 3.5f, side * 13.5f), VillagePoint(u + 3.5f, side * 13.5f));
                    }
                break;
            case VillagePlan.Green: // a ring of houses looking onto open ground
                int round = 11 + rng.Next(6);
                for (int i = 0; i < round; i++)
                {
                    float a = i * MathF.Tau / round + rng.NextSingle() * 0.12f;
                    var p = VillagePoint(MathF.Cos(a) * villageRx * 0.72f, MathF.Sin(a) * villageRz * 0.85f);
                    BuildHouse(p, along + a + MathHelper.PiOver2, rng);
                }
                for (int i = 0; i < 40; i++) // a few more outside the ring
                    BuildHouse(VillagePoint((rng.NextSingle() * 2 - 1) * villageRx, (rng.Next(2) * 2 - 1) * (villageRz * 0.7f + rng.NextSingle() * 6)), along, rng, 0.8f);
                break;
            default: // crofts wherever there was room, each with its yard
                for (int i = 0, placed = 0; i < 200 && placed < 18; i++)
                {
                    var p = VillagePoint((rng.NextSingle() * 2 - 1) * villageRx, (rng.NextSingle() * 2 - 1) * villageRz);
                    if (InVillage(p) > 0.95f || Foliage.Any(f => f.Kind == FoliageKind.House && Vector2.DistanceSquared(f.Pos, p) < 11 * 11)) continue;
                    float yaw = rng.NextSingle() * MathF.Tau;
                    if (!BuildHouse(p, yaw, rng)) continue;
                    placed++;
                    if (rng.Next(2) == 0) { var side = Turn(new Vector2(0, 5), yaw); YardFence(p + side - Turn(new Vector2(4, 0), yaw), p + side + Turn(new Vector2(4, 0), yaw)); }
                }
                break;
        }
        // A barn or two on the edge, and a well in the middle of things.
        for (int i = 0, barns = 0; i < 30 && barns < 1; i++)
            if (BuildHouse(VillagePoint((rng.NextSingle() * 2 - 1) * villageRx, (rng.Next(2) * 2 - 1) * villageRz * (0.7f + 0.4f * rng.NextSingle())), along, rng, 1.4f)) barns++;
        for (int i = 0; i < 20; i++)
        {
            var w = Plan == VillagePlan.Green ? VillagePoint(rng.NextSingle() * 6 - 3, rng.NextSingle() * 4 - 2) : VillagePoint(rng.NextSingle() * 24 - 12, (rng.Next(2) * 2 - 1) * 5.5f);
            if (RoadDist(w) < 3 || WaterDepth(w) > 0 || Blocked(w, 2) || Rivers.Any(r => r.Dist(w) < r.Width / 2 + 5)) continue;
            Add(new Foliage(FoliageKind.Well, w, 1.5f, 1.1f, rng.Next()));
            break;
        }
        // The fence round the village, broken by gaps for lanes.
        const int segs = 24;
        for (int i = 0; i < segs; i++)
        {
            if (rng.Next(3) == 0) continue;
            float a0 = i * MathF.Tau / segs, a1 = (i + 0.7f) * MathF.Tau / segs;
            YardFence(VillagePoint(MathF.Cos(a0) * villageRx * 1.05f, MathF.Sin(a0) * villageRz * 1.12f), VillagePoint(MathF.Cos(a1) * villageRx * 1.05f, MathF.Sin(a1) * villageRz * 1.12f));
        }
    }

    /// Something someone left on open country: a farmstead, an orchard or a ring of old stones, to one side of the middle.
    void PlaceSite(Random rng)
    {
        if (Wall != null || Params.HillsMax == 0 || Layout is not (FieldLayout.Open or FieldLayout.Ridge or FieldLayout.WoodedFlank or FieldLayout.RiverLine or FieldLayout.Shore or FieldLayout.TwoHills)) return;
        bool settled = Params.Name is "Meadow" or "Farmland" or "Coast" or "Oasis", wild = Params.Name is "Steppe" or "Highlands" or "Tundra" or "Hills" or "Desert" or "Badlands";
        if (rng.NextSingle() > (settled ? 0.6f : wild ? 0.3f : 0.15f)) return;
        var at = new Vector2((rng.Next(2) * 2 - 1) * (26 + rng.NextSingle() * 36) * Params.Scale, rng.NextSingle() * 20 - 10);
        if (RoadDist(at) < 10 || Rivers.Any(r => r.Dist(at) < r.Width / 2 + 14) || AtSea(at) || Blocked(at, 9)) return;
        float turn = rng.NextSingle() * MathF.Tau;
        Vector2 At(float x, float y) => at + Turn(new Vector2(x, y), turn);
        if (!settled) // standing stones
        {
            int n = 6 + rng.Next(4);
            for (int i = 0; i < n; i++)
            {
                var p = At(MathF.Cos(i * MathF.Tau / n) * 8, MathF.Sin(i * MathF.Tau / n) * 8);
                float s = 0.85f + rng.NextSingle() * 0.5f;
                if (rng.Next(6) > 0) Add(new Foliage(FoliageKind.Rock, p, s, 0.55f * s, rng.Next(), Menhir));
            }
        }
        else if (rng.Next(2) == 0) // a farmstead round its yard
        {
            BuildHouse(At(-6, 0), turn + MathHelper.PiOver2, rng, 1.05f);
            BuildHouse(At(3, -8), turn, rng, 1.4f); // the barn
            if (!Blocked(At(1, 2), 1.5f) && WaterDepth(At(1, 2)) == 0) Add(new Foliage(FoliageKind.Well, At(1, 2), 1.4f, 1f, rng.Next()));
            if (rng.Next(2) == 0) BuildHouse(At(7, 5), turn + MathHelper.PiOver2, rng, 0.8f);
            YardFence(At(-8, 9), At(0, 9));
            YardFence(At(11, -8), At(11, 0));
            YardFence(At(-11, -8), At(-11, 8));
        }
        else // an orchard in rows
            for (int i = -2; i <= 2; i++)
                for (int j = -1; j <= 1; j++)
                {
                    var p = At(i * 6, j * 6);
                    if (rng.Next(8) == 0 || RoadDist(p) < 4 || WaterDepth(p) > 0 || MathF.Abs(p.Y) > MiddleDepth) continue;
                    Add(new Foliage(FoliageKind.Broadleaf, p, 0.65f, 0.22f, rng.Next()));
                }
    }
}
