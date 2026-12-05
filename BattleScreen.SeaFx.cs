using Microsoft.Xna.Framework;

namespace Ironfield;

/// What the water shows (docs/post-demo/NAVAL.md NV4): wakes, spray off the bows, and a ram's burst of foam and splinters.
/// Drawing only, on the screen's own dice; it goes into the men's pass with the sea.
sealed partial class BattleScreen
{
    // Alpha 0, as every colour of that pass (BattleScreen.Sea.cs).
    static readonly Color FoamCol = new(214, 232, 236, 0), SplinterCol = new(126, 90, 54, 0);

    struct Droplet { public Vector3 Pos, Vel; public float Life, Size; public Color Col; }
    readonly List<Droplet> droplets = new();
    readonly Dictionary<Vessel, List<(Vector2 At, float Time)>> wakes = new();
    readonly Random seaDice = new(7);
    int ramsSeen;
    float seaFxAt;
    object? seaFxFor;

    float Spread(float by) => ((float)seaDice.NextDouble() - 0.5f) * 2 * by;

    void Splash(Vector2 at, float y, Vector2 carry, int count, float force, Color col, float size = 0.16f)
    {
        for (int i = 0; i < count && droplets.Count < 900; i++)
            droplets.Add(new Droplet
            {
                Pos = new(at.X + Spread(0.8f), y, at.Y + Spread(0.8f)),
                Vel = new(carry.X + Spread(force), force * (0.5f + (float)seaDice.NextDouble()), carry.Y + Spread(force)),
                Life = 0.6f + (float)seaDice.NextDouble() * 0.9f, Size = size * (0.6f + (float)seaDice.NextDouble()), Col = col,
            });
    }

    /// Wakes, spray and what the last rams threw up, advanced by the battle's clock and drawn.
    void DrawSeaFx(Sea sea)
    {
        if (seaFxFor != battle) { seaFxFor = battle; droplets.Clear(); wakes.Clear(); ramsSeen = 0; seaFxAt = battle.Time; }
        float now = battle.Time, dt = MathHelper.Clamp(now - seaFxAt, 0, 0.1f);
        seaFxAt = now;
        for (; ramsSeen < battle.RamHits.Count; ramsSeen++) RamFelt(battle.RamHits[ramsSeen], sea);

        foreach (var v in battle.Vessels)
        {
            if (!v.Afloat) continue;
            if (!wakes.TryGetValue(v, out var trail)) wakes[v] = trail = new();
            var stern = v.World(new(-v.HalfLength, 0));
            if (trail.Count == 0 || now - trail[^1].Time > 0.25f && MathF.Abs(v.Speed) > 0.8f) trail.Add((stern, now));
            trail.RemoveAll(w => now - w.Time > 5);
            float fast = MathF.Abs(v.Speed);
            if (dt > 0 && fast > 2.5f)
            {
                // the bow throws water to both sides, more the harder she drives
                foreach (float side in new[] { -1f, 1f })
                {
                    var at = v.World(new(v.HalfLength * 0.92f, side * v.HalfBeam * 0.8f));
                    var off = Vessel.Rotate(v.Forward, side * 1.2f) * fast * 0.45f + v.Forward * v.Speed * 0.5f;
                    if (seaDice.NextDouble() < fast * dt * 6) Splash(at, sea.Height(at, now) + 0.4f, off, 7, 1.8f + fast * 0.3f, FoamCol, 0.16f);
                }
            }
            // the wake: two lines of foam opening astern and fading back into the sea
            for (int i = 1; i < trail.Count; i++)
            {
                var (a, ta) = trail[i - 1];
                var (b, tb) = trail[i];
                var along = b - a;
                if (along.LengthSquared() < 0.01f) continue;
                var n = Vector2.Normalize(new Vector2(-along.Y, along.X));
                float wa = v.HalfBeam * 0.5f + (now - ta) * 1.1f, wb = v.HalfBeam * 0.5f + (now - tb) * 1.1f;
                var col = Color.Lerp(FoamCol, SeaCrestCol, MathHelper.Clamp((now - tb) / 5, 0, 1));
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 On(Vector2 p) => new(p.X, sea.Height(p, now) + 0.12f, p.Y);
                    Quad3D(On(a + n * side * wa), On(b + n * side * wb), On(b + n * side * (wb + 0.5f)), On(a + n * side * (wa + 0.5f)), Vector3.UnitY, col);
                }
            }
        }

        for (int i = droplets.Count - 1; i >= 0; i--)
        {
            var d = droplets[i];
            d.Life -= dt;
            d.Vel.Y -= 9.8f * dt;
            d.Pos += d.Vel * dt;
            if (d.Life <= 0 || d.Pos.Y < sea.Height(new(d.Pos.X, d.Pos.Z), now) - 0.3f) { droplets.RemoveAt(i); continue; }
            droplets[i] = d;
            Beam3D(d.Pos, d.Pos + d.Vel * 0.08f + new Vector3(0, d.Size, 0), d.Size * 0.45f, d.Col); // a streak, not a block
        }
    }

    /// A ram: foam and splinters where the bow went in, the word of it across the screen, and a jolt if it was near you.
    void RamFelt(Battle.RamHit hit, Sea sea)
    {
        if (battle.Time - hit.At > 1) return;
        float y = sea.Height(hit.Where, battle.Time) + 0.5f, hard = MathHelper.Clamp(hit.Closing / 6, 0.5f, 1);
        Splash(hit.Where, y, hit.By.Forward * 2, (int)(260 * hard), 11 * hard, FoamCol, 0.6f);
        Splash(hit.Where, y + 1, hit.By.Forward * 3, (int)(110 * hard), 9 * hard, SplinterCol, 0.45f);
        bool mine = battle.Player.Vessel is { } on && (on == hit.By || on == hit.Into);
        if (mine)
        {
            Kick(0.35f + 0.5f * hard);
            KickDir(new Vector3(hit.By.Forward.X, -0.4f, hit.By.Forward.Y), 3 * hard);
        }
        string name = hit.Into.Name.ToUpperInvariant();
        hud.SeaShout(hit.Into.Sinking > 0 ? $"THE {name} IS GOING DOWN!" : $"{hit.By.Name.ToUpperInvariant()} RAMS THE {name}!", hit.Into.Team != 0);
    }
}
