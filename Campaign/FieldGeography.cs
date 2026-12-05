using Microsoft.Xna.Framework;

namespace Ironfield;

/// The map read into a battlefield (docs/pre-demo/BATTLEFIELDS.md BF7): the ground at a spot is its own wherever and whenever
/// you fight on it, and its road, river and slope lie as the map has them, seen from the way you came.
public sealed partial class WorldMap
{
    /// Spots within a square this wide share one ground.
    const float FieldCell = 4;
    /// A map slope (rise per unit) from which a field is tilted.
    const float FieldSlope = 0.08f;

    /// `t` seeded by the spot and turned for an army facing `forward` (map space) at p.
    public TerrainParams FieldAt(TerrainParams t, Vector2 p, Vector2 forward)
    {
        // Eight ways to come at a place; north when the two stand on one another.
        float way = forward.LengthSquared() > 1e-4f ? MathF.Round(MathF.Atan2(forward.Y, forward.X) / MathHelper.PiOver4) * MathHelper.PiOver4 : MathHelper.PiOver2;
        // A map direction's angle on the field, where `way` is +Z (team 0 looks up the field).
        float OnField(Vector2 d) => MathF.Atan2(d.Y, d.X) - way + MathHelper.PiOver2;
        var road = NearestLine(RoadLines.Select(r => r.Points), p);
        var river = NearestLine(Rivers.Select(r => r.Path), p);
        var rise = new Vector2(Height(p.X + 4, p.Y) - Height(p.X - 4, p.Y), Height(p.X, p.Y + 4) - Height(p.X, p.Y - 4)) / 8;
        return t with
        {
            GroundSeed = Rng.Mix(Seed, (int)MathF.Floor(p.X / FieldCell), (int)MathF.Floor(p.Y / FieldCell)),
            RoadBearing = road is { } a ? OnField(a) : null,
            RiverBearing = river is { } b ? OnField(b) : null,
            Uphill = rise.Length() > FieldSlope ? OnField(rise) : null,
        };
    }

    /// The way the nearest of these lines runs where it passes p (within 12 units), or null.
    static Vector2? NearestLine(IEnumerable<Vector2[]> lines, Vector2 p)
    {
        Vector2? way = null;
        float best = 12 * 12;
        foreach (var line in lines)
            for (int i = 0; i < line.Length - 1; i++)
            {
                var ab = line[i + 1] - line[i];
                if (ab.LengthSquared() < 1e-6f) continue;
                float k = Math.Clamp(Vector2.Dot(p - line[i], ab) / ab.LengthSquared(), 0, 1), d = Vector2.DistanceSquared(p, line[i] + ab * k);
                if (d < best) { best = d; way = ab; }
            }
        return way;
    }
}
