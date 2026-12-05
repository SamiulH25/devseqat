using Microsoft.Xna.Framework;

namespace Ironfield;

/// What the water shows (docs/post-demo/NAVAL.md NV4, NV5): wakes, spray off the bows, and what a knock of timber throws up:
/// spray, rings on the water, planks and oars that tumble, splash down and float.
/// Drawing only, on the screen's own dice; it goes into the men's pass with the sea.
sealed partial class BattleScreen
{
    // Alpha 0, as every colour of that pass (BattleScreen.Sea.cs).
    static readonly Color FoamCol = new(214, 232, 236, 0), SplinterCol = new(126, 90, 54, 0);

    struct Droplet { public Vector3 Pos, Vel; public float Life, Size; public Color Col; }
    readonly List<Droplet> droplets = new();
    readonly Dictionary<Vessel, List<(Vector2 At, float Time)>> wakes = new();
    readonly Random seaDice = new(7);
    int knocksSeen;
    /// Where a stem went in: her own measure, and how hard (drawn with her hurts for the rest of the fight).
    readonly List<(Vessel On, Vector2 At, float Hard)> breaches = new();
    struct Flotsam { public Vector3 Pos, Vel, Axis, Spin; public float Life, Length, Width; public bool Afloat; public Color Col; }
    readonly List<Flotsam> flotsam = new();
    readonly List<(Vector2 At, float Time, float Reach)> rings = new();
    static readonly Color SandCol = new(176, 156, 112, 0), OarCol = new(160, 126, 82, 0);
    float seaFxAt;
    object? seaFxFor;

    float Spread(float by) => ((float)seaDice.NextDouble() - 0.5f) * 2 * by;

    void Splash(Vector2 at, float y, Vector2 carry, int count, float force, Color col, float size = 0.16f)
    {
        for (int i = 0; i < count && droplets.Count < 2400; i++)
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
        if (seaFxFor != battle) { seaFxFor = battle; droplets.Clear(); wakes.Clear(); flotsam.Clear(); rings.Clear(); breaches.Clear(); knocksSeen = 0; seaFxAt = battle.Time; }
        float now = battle.Time, dt = MathHelper.Clamp(now - seaFxAt, 0, 0.1f);
        seaFxAt = now;
        for (; knocksSeen < battle.SeaKnocks.Count; knocksSeen++) KnockFelt(battle.SeaKnocks[knocksSeen], sea);
        DrawRings(sea, now);
        DrawFlotsam(sea, now, dt);

        foreach (var v in battle.Vessels)
        {
            if (!v.Afloat) continue;
            Collar(v, sea, now);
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
                    if ((i + (side > 0 ? 1 : 0)) % 3 == 0) continue; // broken foam, not a painted rail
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
            float thin = MathF.Min(1, d.Life * 1.6f); // it breaks up as it falls
            Beam3D(d.Pos, d.Pos + d.Vel * 0.018f + new Vector3(0, d.Size * 0.5f, 0), d.Size * 0.42f * thin, d.Col); // a fleck, drawn out a little the way it flies
        }
    }

    /// Water breaking along her side: a ragged, shifting line of foam, broad at the stem when she has way on.
    void Collar(Vessel v, Sea sea, float now)
    {
        float way = MathHelper.Clamp(MathF.Abs(v.Speed) / 4, 0, 1), l = v.HalfLength, w = v.HalfBeam;
        Span<Vector2> plan = stackalloc Vector2[] { new(l, 0), new(l * 0.6f, w), new(-l * 0.6f, w), new(-l, w * 0.35f), new(-l, -w * 0.35f), new(-l * 0.6f, -w), new(l * 0.6f, -w), new(l, 0) };
        int n = 0;
        for (int e = 0; e < plan.Length - 1; e++)
        {
            Vector2 a = plan[e], side = plan[e + 1] - a;
            float length = side.Length();
            var outward = Vector2.Normalize(new Vector2(-side.Y, side.X));
            if (Vector2.Dot(outward, a + side / 2) < 0) outward = -outward;
            for (float s = 0; s < length; s += 0.22f, n++)
            {
                // flecks, each on its own beat, strewn out from the planking: never a line of tiles
                float dice = n * 0.61803f % 1, other = n * 0.41421f % 1, lap = MathF.Sin(now * (1.6f + dice) + n * 2.4f);
                float bow = MathHelper.Clamp((a.X + side.X * s / length) / l, 0, 1), spread = 0.25f + way * (0.4f + 1.2f * bow * bow);
                if (lap < other * 1.4f - 0.8f) continue;
                var at = v.World(a + side * (s / length) + outward * (0.06f + other * other * spread * (0.7f + 0.3f * lap)));
                var foot = new Vector3(at.X, sea.Height(at, now) + 0.13f, at.Y);
                float size = 0.05f + 0.1f * dice * (1 - other * 0.5f);
                Vector3 x = new(size, 0, size * (other - 0.5f)), z = new(size * (dice - 0.5f), 0, size * 0.8f);
                Quad3D(foot - x, foot - z, foot + x, foot + z, Vector3.UnitY, Color.Lerp(FoamCol, SeaCrestCol, 0.15f + 0.5f * other));
            }
        }
    }

    /// A knock of timber: how much it throws up goes by its kind and how fast they met. Yours shakes the camera.
    void KnockFelt(Battle.SeaKnock hit, Sea sea)
    {
        if (battle.Time - hit.At > 1) return;
        float water = sea.Height(hit.Where, battle.Time), y = water + 0.5f, hard = MathHelper.Clamp(hit.Closing / 6, 0.2f, 1);
        var dir = hit.Dir;
        var across = new Vector2(-dir.Y, dir.X);
        float shake = 0;
        switch (hit.Kind)
        {
            case Battle.SeaKnockKind.Ram:
                // a sheet thrown high, and a thick low burst of white water round the stem
                Splash(hit.Where, y - 0.2f, dir * 2, (int)(220 * hard), 5 * hard, FoamCol, 0.14f);
                Splash(hit.Where, water, dir, (int)(200 * hard), 2.5f * hard, FoamCol, 0.2f);
                Splash(hit.Where, water + 0.4f, Vector2.Zero, (int)(240 * hard), 11 * hard, FoamCol, 0.12f); // and a column straight up between them
                for (int i = 0; i < 4; i++) Mist(hit.Where, water + 0.6f + i * 1.1f, (int)(7 * hard) + 2, 1.5f - i * 0.2f);
                Throw(hit.Where, water + 1.6f, dir * 3, (int)(6 + 8 * hard), 6 * hard + 3, 3.2f, 0.09f, SplinterCol); // whole strakes torn out
                Splash(hit.Where, y + 1, dir * 3, (int)(60 * hard), 6 * hard, SplinterCol, 0.16f);
                // broken timber: heavy plank ends and long splinters, bright where they tore
                Throw(hit.Where, water + 1.4f, dir * 2, (int)(10 + 14 * hard), 5 * hard + 2, 1.7f, 0.2f, OarCol);
                Throw(hit.Where, water + 1.4f, dir * 2, (int)(18 + 20 * hard), 7 * hard + 2, 0.9f, 0.07f, SplinterCol);
                breaches.Add((hit.Into, hit.Into.Local(hit.Where), hard));
                rings.Add((hit.Where, battle.Time, 16 * hard));
                rings.Add((hit.Where, battle.Time + 0.25f, 10 * hard));
                shake = 0.35f + 0.5f * hard;
                break;
            case Battle.SeaKnockKind.Oars:
                for (int i = -2; i <= 2; i++)
                {
                    var at = hit.Where + dir * i * 1.8f;
                    Splash(at, y, dir * 2, 18, 4, FoamCol, 0.3f);
                    Throw(at, water + 1, dir * 2.5f, 3, 4.5f, 2.6f, 0.05f, OarCol);
                    Throw(at, water + 1, dir * 2, 3, 3.5f, 0.6f, 0.07f, SplinterCol);
                }
                rings.Add((hit.Where, battle.Time, 8));
                shake = 0.3f;
                break;
            case Battle.SeaKnockKind.Ground:
                Splash(hit.Where, y - 0.3f, -dir, (int)(60 + 120 * hard), 3 + 5 * hard, FoamCol, 0.4f);
                Splash(hit.Where, y - 0.3f, -dir, (int)(30 + 60 * hard), 2 + 4 * hard, SandCol, 0.35f);
                Throw(hit.Where, water + 0.5f, -dir, (int)(10 * hard), 3, 0.8f, 0.07f, SplinterCol);
                rings.Add((hit.Where, battle.Time, 6 + 6 * hard));
                shake = 0.2f + 0.4f * hard;
                break;
            default: // a bump or a lashing: the sea squeezed up between the sides
                for (int i = -1; i <= 1; i++)
                    Splash(hit.Where + across * i * 1.5f, y - 0.3f, Vector2.Zero, (int)(14 + 40 * hard), 2.5f + 4 * hard, FoamCol, 0.28f);
                Throw(hit.Where, water + 1.2f, dir, (int)(3 + 12 * hard), 3, 0.5f, 0.05f, SplinterCol);
                rings.Add((hit.Where, battle.Time, 4 + 8 * hard));
                shake = 0.1f + 0.3f * hard;
                break;
        }
        bool mine = battle.Player.Vessel is { } on && (on == hit.By || on == hit.Into);
        if (mine)
        {
            Kick(shake);
            KickDir(new Vector3(dir.X, -0.4f, dir.Y), 3 * hard);
        }
        string name = hit.Into.Name.ToUpperInvariant();
        if (hit.Kind == Battle.SeaKnockKind.Ram)
            hud.SeaShout(hit.Into.Sinking > 0 ? $"THE {name} IS GOING DOWN!" : $"{hit.By.Name.ToUpperInvariant()} RAMS THE {name}!", hit.Into.Team != 0);
        else if (hit.Kind == Battle.SeaKnockKind.Ground && mine) hud.SeaShout($"THE {name} IS AGROUND!", true);
    }

    int knocksBefore;

    /// Shots only: put your flagship bow-on to an enemy's side with way on her, and look at the spot from the side she comes from.
    void StageRam()
    {
        var by = battle.Flagship!;
        var into = battle.Vessels.First(v => v.Team == 1 && v.Afloat);
        battle.StageRam(by, into);
        knocksBefore = battle.SeaKnocks.Count;
        var side = new Vector2(-into.Forward.Y, into.Forward.X);
        camFocus = into.Pos + side * into.HalfBeam; camYaw = MathF.Atan2(-side.Y, -side.X) + 1; camPitch = 0.6f; zoom = 45;
    }

    /// Shots only: when the staged ram struck.
    float? RamStruck() => battle.SeaKnocks.Skip(knocksBefore).Where(k => k.Kind == Battle.SeaKnockKind.Ram).Select(k => (float?)k.At).FirstOrDefault();

    /// Soft clouds of spray hanging where water was struck hard.
    void Mist(Vector2 at, float y, int count, float size) => Spray(at, y - battle.Terrain.Height(at), count, new Color(214, 228, 236), 2.2f, 1.4f, size, false, 1.2f);

    /// Timber thrown up: each piece tumbles on its own.
    void Throw(Vector2 at, float y, Vector2 carry, int count, float force, float length, float width, Color col)
    {
        for (int i = 0; i < count && flotsam.Count < 400; i++)
            flotsam.Add(new Flotsam
            {
                Pos = new(at.X + Spread(1), y + Spread(0.4f), at.Y + Spread(1)),
                Vel = new(carry.X + Spread(force * 0.7f), force * (0.4f + (float)seaDice.NextDouble() * 0.7f), carry.Y + Spread(force * 0.7f)),
                Axis = Vector3.Normalize(new Vector3(Spread(1), Spread(1), Spread(1) + 0.01f)), Spin = new(Spread(9), Spread(9), Spread(9)),
                Life = 6 + (float)seaDice.NextDouble() * 5, Length = length * (0.4f + (float)seaDice.NextDouble()), Width = width, Col = col,
            });
    }

    /// Fly, splash down, then lie on the swell and drift till it goes under.
    void DrawFlotsam(Sea sea, float now, float dt)
    {
        for (int i = flotsam.Count - 1; i >= 0; i--)
        {
            var f = flotsam[i];
            f.Life -= dt;
            if (f.Life <= 0) { flotsam.RemoveAt(i); continue; }
            var at = new Vector2(f.Pos.X, f.Pos.Z);
            float water = sea.Height(at, now) + 0.1f;
            if (!f.Afloat)
            {
                f.Vel.Y -= 9.8f * dt;
                f.Pos += f.Vel * dt;
                if (dt > 0 && f.Spin.LengthSquared() > 0.01f)
                    f.Axis = Vector3.Transform(f.Axis, Matrix.CreateFromAxisAngle(Vector3.Normalize(f.Spin), f.Spin.Length() * dt));
                if (f.Vel.Y < 0 && f.Pos.Y <= water)
                {
                    f.Afloat = true;
                    Splash(at, water, Vector2.Zero, 5, 1.6f, FoamCol, 0.14f);
                    f.Axis = Vector3.Normalize(new Vector3(f.Axis.X, 0, f.Axis.Z + 0.01f));
                }
            }
            if (f.Afloat)
            {
                f.Vel *= MathF.Exp(-1.5f * dt);
                f.Pos.X += f.Vel.X * dt;
                f.Pos.Z += f.Vel.Z * dt;
                f.Pos.Y = water - 0.1f - f.Width * 0.35f - MathF.Max(0, 1 - f.Life) * 0.4f; // awash; the last second it goes under
            }
            flotsam[i] = f;
            var half = f.Axis * (f.Length / 2);
            Beam3D(f.Pos - half, f.Pos + half, f.Width, f.Col);
        }
    }

    /// A ring of foam running out over the water from a blow, thinning as it goes.
    void DrawRings(Sea sea, float now)
    {
        rings.RemoveAll(r => now - r.Time > 1.8f);
        foreach (var (at, from, reach) in rings)
        {
            float t = (now - from) / 1.8f;
            if (t < 0) continue;
            float r = 1 + reach * (1 - (1 - t) * (1 - t)), width = 0.5f * (1 - t) + 0.08f;
            var col = Color.Lerp(FoamCol, SeaCrestCol, t);
            const int Sides = 48;
            for (int i = 0; i < Sides; i++)
            {
                if (i * 7 % 11 < 5) continue; // torn into arcs, not a drawn circle
                Vector3 On(int k, float radius)
                {
                    var p = at + new Vector2(MathF.Cos(k * MathF.Tau / Sides), MathF.Sin(k * MathF.Tau / Sides)) * radius;
                    return new(p.X, sea.Height(p, now) + 0.16f, p.Y);
                }
                Quad3D(On(i, r), On(i + 1, r), On(i + 1, r + width), On(i, r + width), Vector3.UnitY, col);
            }
        }
    }
}
