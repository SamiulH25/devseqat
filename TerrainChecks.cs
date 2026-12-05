using Microsoft.Xna.Framework;

namespace Ironfield;

/// What a battlefield measures and the rules every field should pass (docs/pre-demo/BATTLEFIELDS.md BF0-BF1). Headless.
public static class TerrainChecks
{
    /// The two deployment boxes of a field at scale 1: |x| up to `DeployHalf`, |z| from `DeployNear` to `DeployFar`.
    public const float DeployHalf = 50, DeployNear = 55, DeployFar = 85;
    /// Water deeper than this bars the way.
    const float Wade = 0.5f;
    /// The least width (m) open across the middle, counting only ways that run from one deployment to the other.
    public const float MinFrontage = 20;
    /// The steepest ground a line may be drawn up on (rise per metre, its 95th share of the box).
    public const float MaxDeploySlope = 0.45f;
    /// How much higher one deployment may lie than the other (metres).
    public const float MaxHeightGap = 6;

    /// `Relief`: spread of heights in the middle (10th to 90th share). `Cover`, `Rough`: share of the middle with cover, and with
    /// ground that slows. `Frontage`: metres of the middle a man can cross by. `HeightGap`, `CoverGap`: team 1's deployment less
    /// team 0's. `Slope`: the worst deployment's slope. `Blocked`: share of the worse deployment no man can stand on.
    public record struct Measure(float Relief, float Cover, float Rough, float Frontage, int Houses, float HeightGap, float CoverGap, float Slope, float Blocked);

    public static Measure Of(Terrain t)
    {
        float s = t.Params.Scale;
        var heights = new List<float>();
        int cover = 0, rough = 0, n = 0;
        for (float z = -45 * s; z <= 45 * s; z += 3)
            for (float x = -60 * s; x <= 60 * s; x += 3)
            {
                var p = new Vector2(x, z);
                heights.Add(t.Height(p));
                n++;
                if (t.CoverAt(p) >= 0.2f) cover++;
                if (t.GroundDefAt(p).FootSpeed < 0.92f) rough++;
            }
        heights.Sort();
        Span<float> h = stackalloc float[2], c = stackalloc float[2], slope = stackalloc float[2], blocked = stackalloc float[2];
        for (int team = 0; team < 2; team++)
        {
            var slopes = new List<float>();
            int count = 0, bad = 0;
            for (float z = DeployNear; z <= DeployFar; z += 3)
                for (float x = -DeployHalf * s; x <= DeployHalf * s; x += 3)
                {
                    var p = new Vector2(x, (team == 0 ? -z : z) * s);
                    count++;
                    h[team] += t.Height(p);
                    c[team] += t.CoverAt(p);
                    slopes.Add(t.Gradient(p).Length());
                    if (!Stands(t, p)) bad++;
                }
            slopes.Sort();
            h[team] /= count; c[team] /= count; blocked[team] = bad / (float)count;
            slope[team] = slopes[slopes.Count * 95 / 100];
        }
        return new Measure(heights[n * 9 / 10] - heights[n / 10], cover / (float)n, rough / (float)n, Frontage(t),
            t.Foliage.Count(f => f.Kind == FoliageKind.House), h[1] - h[0], c[1] - c[0], MathF.Max(slope[0], slope[1]), MathF.Max(blocked[0], blocked[1]));
    }

    /// Whether a man can stand at p: no deep water, no house.
    static bool Stands(Terrain t, Vector2 p) => t.WaterDepth(p) <= Wade && !t.House(p);

    /// Metres of the line across the middle (Z = 0) that lie on a way from team 0's deployment to team 1's: a flood over the
    /// terrain's cells from each side, past deep water, houses, hedges and fences.
    static float Frontage(Terrain t)
    {
        float s = t.Params.Scale, cell = Terrain.BattleStep;
        int nx = (int)(2 * 100 * s / cell) + 1, nz = (int)(2 * DeployNear * s / cell) + 1;
        Vector2 At(int x, int z) => new(-100 * s + x * cell, -DeployNear * s + z * cell);
        bool[] Flood(int row)
        {
            var seen = new bool[nx * nz];
            var open = new Queue<(int X, int Z)>();
            for (int x = 0; x < nx; x++)
                if (Stands(t, At(x, row))) { seen[row * nx + x] = true; open.Enqueue((x, row)); }
            while (open.Count > 0)
            {
                var (x, z) = open.Dequeue();
                for (int d = 0; d < 4; d++)
                {
                    int ax = x + (d == 0 ? 1 : d == 1 ? -1 : 0), az = z + (d == 2 ? 1 : d == 3 ? -1 : 0);
                    if (ax < 0 || az < 0 || ax >= nx || az >= nz || seen[az * nx + ax]) continue;
                    var to = At(ax, az);
                    if (!Stands(t, to) || t.CrossesFeature(At(x, z), to, false)) continue;
                    seen[az * nx + ax] = true;
                    open.Enqueue((ax, az));
                }
            }
            return seen;
        }
        bool[] a = Flood(0), b = Flood(nz - 1);
        int mid = nz / 2, open = 0;
        for (int x = 0; x < nx; x++) if (a[mid * nx + x] && b[mid * nx + x]) open++;
        return open * cell;
    }

    /// The rules the field breaks (empty: sound). A side that chose its ground may stand higher.
    public static List<string> Problems(Terrain t)
    {
        var m = Of(t);
        var found = new List<string>();
        if (m.Frontage < MinFrontage) found.Add($"only {m.Frontage:0} m open between the armies");
        if (m.Blocked > 0.1f) found.Add($"{m.Blocked:P0} of a deployment cannot be stood on");
        if (m.Slope > MaxDeploySlope) found.Add($"a deployment slopes {m.Slope:0.00}");
        if (MathF.Abs(m.HeightGap) > MaxHeightGap && t.Params.Favour < 0) found.Add($"one side stands {MathF.Abs(m.HeightGap):0.0} m higher");
        return found;
    }

    /// How alike two fields' middles are, -1 to 1: the correlation of their heights.
    public static float Likeness(Terrain a, Terrain b)
    {
        var x = new List<float>(); var y = new List<float>();
        for (float z = -90; z <= 90; z += 5)
            for (float px = -90; px <= 90; px += 5) { x.Add(a.Height(px, z)); y.Add(b.Height(px, z)); }
        float mx = x.Average(), my = y.Average(), xy = 0, xx = 0, yy = 0;
        for (int i = 0; i < x.Count; i++) { float dx = x[i] - mx, dy = y[i] - my; xy += dx * dy; xx += dx * dx; yy += dy * dy; }
        return xx * yy > 0 ? xy / MathF.Sqrt(xx * yy) : 1;
    }
}
