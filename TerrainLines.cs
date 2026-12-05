using Microsoft.Xna.Framework;

namespace Ironfield;

/// Terrain: the lines that cross a field at an angle (docs/pre-demo/BATTLEFIELDS.md BF4): the road, the river and the stone
/// walls of the open country. Their angles come from their own stream.
public sealed partial class Terrain
{
    /// The way the road runs (a unit vector), and the river's turn from east-west (radians).
    public Vector2 RoadAxis { get; private set; } = Vector2.UnitX;
    float riverTurn;

    /// Angles for this field's river and road: a river stays between the armies, a road crosses it or runs any way.
    void ShapeLines(Random rng)
    {
        riverTurn = rng.NextSingle() * 0.56f - 0.28f;
        float road = Params.River ? riverTurn + MathHelper.PiOver2 + rng.NextSingle() * 0.9f - 0.45f : rng.NextSingle() * MathF.PI;
        if (Layout == FieldLayout.Village && !Params.River) road = rng.NextSingle() * 1.1f - 0.55f; // a village strung along its road lies between the armies
        // The map's own lines where it gave them: a river still has to lie between the armies, as near its true slant as that allows.
        if (Params.RiverBearing is { } rb) riverTurn = Math.Clamp(MathF.IEEERemainder(rb, MathF.PI), -0.4f, 0.4f);
        if (Params.RoadBearing is { } road2)
        {
            road = road2;
            if (Params.River && MathF.Abs(MathF.Sin(road - riverTurn)) < 0.5f) road = riverTurn + MathHelper.PiOver2; // it has to cross
            else if (Layout == FieldLayout.Village) road = Math.Clamp(MathF.IEEERemainder(road, MathF.PI), -0.55f, 0.55f);
        }
        RoadAxis = new Vector2(MathF.Cos(road), MathF.Sin(road));
    }

    static Vector2 Turn(Vector2 p, float a) => new(p.X * MathF.Cos(a) - p.Y * MathF.Sin(a), p.X * MathF.Sin(a) + p.Y * MathF.Cos(a));

    /// The road's offset from its axis, `u` metres along it.
    float RoadOff(float u) => roadZ + MathF.Sin(u * 0.018f + roadPhase) * roadAmp;

    /// The point of the road's centre line `u` metres along it from the middle.
    public Vector2 RoadAt(float u) => RoadAxis * u + new Vector2(-RoadAxis.Y, RoadAxis.X) * RoadOff(u);

    /// Dry-stone walls on open country: short runs at any slant between the armies, with ways round and through.
    void PlaceWalls(Random rng)
    {
        float chance = Params.Name switch { "Highlands" or "Hills" => 0.5f, "Meadow" or "Tundra" => 0.3f, "Steppe" or "Coast" => 0.12f, _ => 0 };
        if (Wall != null || Layout is not (FieldLayout.Open or FieldLayout.Ridge or FieldLayout.WoodedFlank or FieldLayout.TwoHills) || rng.NextSingle() >= chance) return;
        float s = Params.Scale, turn = rng.NextSingle() * 1.2f - 0.6f;
        for (int i = rng.Next(1, 4); i > 0; i--)
        {
            var mid = new Vector2((rng.NextSingle() * 110 - 55) * s, (rng.NextSingle() * 30 - 15) * s);
            var half = Turn(new Vector2(14 + rng.NextSingle() * 14, 0), turn + (rng.Next(4) == 0 ? MathHelper.PiOver2 * 0.8f : 0));
            int before = Features.Count;
            FeatureLine(FeatureKind.Wall, mid - half, mid + half, 11, 5, rng);
            for (int k = Features.Count - 1; k >= before; k--)
            {
                var f = Features[k];
                var m = (f.A + f.B) / 2;
                if (MathF.Abs(f.A.Y) > 26 * s || MathF.Abs(f.B.Y) > 26 * s || RoadDist(m) < 5 || RoadDist(f.A) < 4 || RoadDist(f.B) < 4 || WaterDepth(m) > 0
                    || Blocked(m, 1) || Rivers.Any(r => r.Dist(m) < r.Width / 2 + 6)) RemoveFeatureAt(k);
            }
        }
    }
}
