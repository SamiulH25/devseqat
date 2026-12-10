namespace Ironfield;

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

/// Fog of war as drawn (rules in Campaign/FogOfWar.cs): a texture over the land for the world shader (red = explored,
/// green = in sight now), and a shade over the minimap.
partial class MapScreen
{
    Texture2D? veil, miniVeil;
    readonly Color[] veilPx = new Color[Campaign.FogCells * Campaign.FogCells];
    const int MiniVeilSize = 96;
    readonly Color[] miniVeilPx = new Color[MiniVeilSize * MiniVeilSize];
    (Campaign? C, Vector2 At, float Sight, int Hour) veilKey;
    /// Art shots of far places want them uncovered (`Stage` sets it; the env var covers the rest).
    bool Unveiled => stagedClear || NoFog;
    bool stagedClear;
    static readonly bool NoFog = Environment.GetEnvironmentVariable("IRONFIELD_NOFOG") != null || Environment.GetEnvironmentVariable("IRONFIELD_STREET_ONLY") != null;

    bool Sees(Party p) => Unveiled || C.Shown(p);
    bool Knows(Vector2 p) => Unveiled || C.IsExplored(p);
    bool Watches(Vector2 p) => Unveiled || C.InSight(p);

    void UpdateVeil()
    {
        var (at, range, hour) = (C.Player.Pos, C.PlayerSight, (int)C.S.Hours);
        if (veil != null && C == veilKey.C && Vector2.DistanceSquared(at, veilKey.At) < 9 && range == veilKey.Sight && hour == veilKey.Hour) return;
        veilKey = (C, at, range, hour);
        C.Scout();
        float half = C.Map.GroundHalf, cell = half * 2 / Campaign.FogCells;
        var walls = C.Fiefs.Where(f => f.Kind != SettlementKind.Village).Select(f => f.Pos).ToList();
        float reach = 30 * C.Map.Spread;
        float Sight(Vector2 p)
        {
            float s = Within(p, at, range);
            foreach (var w in walls) s = MathF.Max(s, Within(p, w, reach));
            return s;
        }
        for (int y = 0; y < Campaign.FogCells; y++)
            for (int x = 0; x < Campaign.FogCells; x++)
            {
                var p = new Vector2((x + 0.5f) * cell - half, (y + 0.5f) * cell - half);
                float sight = Sight(p);
                veilPx[y * Campaign.FogCells + x] = new Color(C.IsExplored(p) ? 255 : 0, (int)(sight * 255), 0, 255);
            }
        veil ??= new Texture2D(gd, Campaign.FogCells, Campaign.FogCells);
        veil.SetData(veilPx);
        for (int y = 0; y < MiniVeilSize; y++)
            for (int x = 0; x < MiniVeilSize; x++)
            {
                var p = World.MinimapToWorld(new Vector2((x + 0.5f) / MiniVeilSize, (y + 0.5f) / MiniVeilSize), terrain.MinimapRange);
                float a = !C.IsExplored(p) ? 0.82f : 0.35f * (1 - Sight(p));
                miniVeilPx[y * MiniVeilSize + x] = new Color(26, 28, 34) * a;
            }
        miniVeil ??= new Texture2D(gd, MiniVeilSize, MiniVeilSize);
        miniVeil.SetData(miniVeilPx);
    }

    /// 1 well inside a circle of sight, fading to 0 across its rim.
    static float Within(Vector2 p, Vector2 at, float radius) => Math.Clamp((radius * 1.08f - Vector2.Distance(p, at)) / (radius * 0.22f), 0, 1);

    void SetVeil(Shading sh)
    {
        if (Unveiled) return;
        UpdateVeil();
        sh.WarMap = veil;
        float cell = C.Map.GroundHalf * 2 / Campaign.FogCells;
        sh.War = new Vector4(0.5f / C.Map.GroundHalf, 1, cell * 1.6f, 0);
    }
}
