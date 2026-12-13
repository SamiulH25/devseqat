namespace Ironfield;

using Microsoft.Xna.Framework;

/// Fog of war: the land you have ever laid eyes on (saved), and what is in sight now (InSight, Campaign.cs).
public partial class Campaign
{
    /// The explored land is kept as a square grid of this many cells a side over the whole map, a bit each.
    public const int FogCells = 192;

    float FogCell => Map.GroundHalf * 2 / FogCells;

    /// Whether you have ever seen this spot.
    public bool IsExplored(Vector2 p)
    {
        if (S.Explored.Length == 0) Scout();
        int x = (int)((p.X + Map.GroundHalf) / FogCell), y = (int)((p.Y + Map.GroundHalf) / FogCell);
        if (x < 0 || y < 0 || x >= FogCells || y >= FogCells) return false;
        int i = y * FogCells + x;
        return (S.Explored[i >> 3] & 1 << (i & 7)) != 0;
    }

    /// Whether the map shows this party: those in sight, the one you ride at or have met, the quarry or charge of a job
    /// you took, and holds you have found.
    public bool Shown(Party p) => p == Player || p == Encounter || p.Id == Player.ChaseId || InSight(p.Pos) || p.Lair && IsExplored(p.Pos) || OnAJob(p.Id) || OnTheWind(p);

    bool OnAJob(int party)
    {
        foreach (var c in S.Contracts)
            if (c.Target == party && c.Kind is "hunt" or "clear" or "rescue" or "escort") return true;
        return false;
    }

    /// Mark what you and your walls can see as explored. A new campaign (or an older save) starts knowing the country
    /// round you twice as far as you can see.
    public void Scout()
    {
        bool first = S.Explored.Length == 0;
        if (first) S.Explored = new byte[(FogCells * FogCells + 7) / 8];
        Explore(Player.Pos, PlayerSight * (first ? 2 : 1));
        foreach (var f in Fiefs)
            if (f.Kind != SettlementKind.Village) Explore(f.Pos, 30 * Map.Spread);
    }

    void Explore(Vector2 at, float radius)
    {
        float cell = FogCell, half = Map.GroundHalf;
        int x0 = Math.Max(0, (int)((at.X - radius + half) / cell)), x1 = Math.Min(FogCells - 1, (int)((at.X + radius + half) / cell));
        int y0 = Math.Max(0, (int)((at.Y - radius + half) / cell)), y1 = Math.Min(FogCells - 1, (int)((at.Y + radius + half) / cell));
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                var mid = new Vector2((x + 0.5f) * cell - half, (y + 0.5f) * cell - half);
                if (Vector2.DistanceSquared(mid, at) > radius * radius) continue;
                int i = y * FogCells + x;
                S.Explored[i >> 3] |= (byte)(1 << (i & 7));
            }
    }
}
