using System.Globalization;
using Microsoft.Xna.Framework;

namespace Ironfield;

/// `--fields dir [ground] [seeds]`: battlefields seen from above (docs/pre-demo/BATTLEFIELDS.md BF0), one PNG a preset with a
/// tile a seed, and fields.csv with each field's measures and the rules it breaks. Headless.
public static class FieldDump
{
    const int Tile = 400;      // pixels a field
    const float Reach = 130;   // metres from the middle to a tile's edge

    public static void Run(string dir, string? ground, int seeds)
    {
        Directory.CreateDirectory(dir);
        var presets = new[] { TerrainParams.Meadow, TerrainParams.Farmland, TerrainParams.Forest, TerrainParams.Hills, TerrainParams.Marsh,
            TerrainParams.Steppe, TerrainParams.Badlands, TerrainParams.Coast, TerrainParams.Taiga, TerrainParams.Highlands, TerrainParams.Tundra,
            TerrainParams.Desert, TerrainParams.Oasis };
        if (ground != null) // a ground, or Ground:Layout
        {
            var parts = ground.Split(':');
            var one = TerrainParams.Named(parts[0]) ?? throw new ArgumentException($"no ground '{parts[0]}'");
            if (parts.Length > 1) one = one with { Layouts = new[] { Enum.Parse<FieldLayout>(parts[1], true) } };
            presets = new[] { one };
        }
        var csv = new List<string> { "ground,seed,layout,form,relief,cover,rough,frontage,houses,height_gap,cover_gap,slope,blocked,problems" };
        int broken = 0;
        foreach (var p in presets)
        {
            int cols = Math.Min(seeds, 4), rows = (seeds + cols - 1) / cols, w = cols * (Tile + 4), h = rows * (Tile + 4);
            var px = new Color[w * h];
            var fields = new List<Terrain>();
            for (int i = 0; i < seeds; i++)
            {
                var t = new Terrain(i + 1, p);
                fields.Add(t);
                Paint(t, px, w, i % cols * (Tile + 4), i / cols * (Tile + 4));
                var m = TerrainChecks.Of(t);
                var bad = TerrainChecks.Problems(t);
                if (bad.Count > 0) broken++;
                csv.Add(string.Create(CultureInfo.InvariantCulture, $"{p.Name},{i + 1},{(t.Layout == FieldLayout.Village ? $"Village-{t.Plan}" : t.Layout.ToString())},{t.Form},{m.Relief:0.0},{m.Cover:0.00},{m.Rough:0.00},{m.Frontage:0},{m.Houses},{m.HeightGap:0.0},{m.CoverGap:0.00},{m.Slope:0.00},{m.Blocked:0.00},\"{string.Join("; ", bad)}\""));
            }
            File.WriteAllBytes(Path.Combine(dir, p.Name.ToLowerInvariant() + ".png"), Png.Encode(px, w, h));
            var alike = (from i in Enumerable.Range(0, seeds) from j in Enumerable.Range(0, i) select TerrainChecks.Likeness(fields[i], fields[j])).DefaultIfEmpty(0).Average();
            var ms = fields.Select(TerrainChecks.Of).ToList();
            Console.WriteLine($"{p.Name,-10} relief {ms.Average(m => m.Relief),4:0.0} m  cover {ms.Average(m => m.Cover),4:P0}  rough {ms.Average(m => m.Rough),4:P0}  frontage {ms.Min(m => m.Frontage),3:0}+ m  likeness {alike:0.00}  layouts {fields.Select(f => f.Layout).Distinct().Count()}");
        }
        File.WriteAllLines(Path.Combine(dir, "fields.csv"), csv);
        Console.WriteLine($"{broken} of {csv.Count - 1} fields break a rule; images and fields.csv in {dir}");
    }

    /// One field: ground colours shaded by slope, 2 m contours, woods and rocks, houses, hedges and the two deployments.
    static void Paint(Terrain t, Color[] px, int w, int ox, int oy)
    {
        float m = 2 * Reach / Tile;
        Vector2 At(int x, int y) => new(-Reach + x * m, Reach - y * m); // team 0 at the bottom
        void Dot(Vector2 p, float r, Color c)
        {
            int cx = (int)((p.X + Reach) / m), cy = (int)((Reach - p.Y) / m), n = Math.Max(1, (int)(r / m));
            for (int y = cy - n; y <= cy + n; y++)
                for (int x = cx - n; x <= cx + n; x++)
                    if (x >= 0 && y >= 0 && x < Tile && y < Tile && (x - cx) * (x - cx) + (y - cy) * (y - cy) <= n * n) px[(oy + y) * w + ox + x] = c;
        }
        for (int y = 0; y < Tile; y++)
            for (int x = 0; x < Tile; x++)
            {
                var p = At(x, y);
                var c = ColourOf(t.GroundAt(p));
                var g = t.Gradient(p);
                float light = Math.Clamp(1 + (g.X - g.Y) * 1.6f + t.Height(p) * 0.012f, 0.45f, 1.5f); // lit from the north-west, higher paler
                if (MathF.Floor(t.Height(p) / 2) != MathF.Floor(t.Height(At(x + 1, y)) / 2) || MathF.Floor(t.Height(p) / 2) != MathF.Floor(t.Height(At(x, y + 1)) / 2)) light *= 0.8f;
                px[(oy + y) * w + ox + x] = new Color((int)(c.R * light), (int)(c.G * light), (int)(c.B * light));
            }
        foreach (var f in t.Foliage)
        {
            if (f.Kind is FoliageKind.Broadleaf or FoliageKind.Pine) Dot(f.Pos, 1.6f * f.Scale, f.Kind == FoliageKind.Pine ? new Color(30, 60, 48) : new Color(48, 84, 40));
            else if (f.Kind == FoliageKind.Rock && f.Radius > 0) Dot(f.Pos, f.Radius, new Color(110, 108, 104));
            else if (f.Kind == FoliageKind.House) Dot(f.Pos, f.Radius, new Color(150, 60, 44));
        }
        foreach (var f in t.Features)
            for (float k = 0; k <= 1; k += 0.05f) Dot(Vector2.Lerp(f.A, f.B, k), 0.8f, f.Kind == FeatureKind.Hedge ? new Color(34, 56, 28) : f.Kind == FeatureKind.Wall ? new Color(220, 216, 204) : new Color(92, 66, 40));
        float s = t.Params.Scale;
        for (int team = 0; team < 2; team++)
        {
            float side = team == 0 ? -1 : 1;
            var edge = team == 0 ? new Color(60, 90, 220) : new Color(210, 50, 40);
            for (float x = -TerrainChecks.DeployHalf; x <= TerrainChecks.DeployHalf; x += 1)
                foreach (float z in new[] { TerrainChecks.DeployNear, TerrainChecks.DeployFar }) Dot(new Vector2(x, side * z) * s, 0.4f, edge);
            for (float z = TerrainChecks.DeployNear; z <= TerrainChecks.DeployFar; z += 1)
                foreach (float x in new[] { -TerrainChecks.DeployHalf, TerrainChecks.DeployHalf }) Dot(new Vector2(x, side * z) * s, 0.4f, edge);
        }
    }

    static Color ColourOf(GroundKind k) => k switch
    {
        GroundKind.Road => new(160, 136, 96), GroundKind.Crops => new(176, 160, 76), GroundKind.Scrub => new(112, 122, 64),
        GroundKind.Stony => new(136, 132, 122), GroundKind.Mud => new(96, 76, 54), GroundKind.Wood => new(70, 104, 52),
        GroundKind.DenseWood => new(46, 76, 40), GroundKind.Ford => new(110, 150, 170), GroundKind.Water => new(52, 94, 140),
        GroundKind.Bridge => new(130, 100, 66), GroundKind.Street => new(146, 130, 108), GroundKind.Sand => new(196, 176, 128),
        _ => new(104, 140, 66),
    };
}
