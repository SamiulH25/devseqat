using Microsoft.Xna.Framework;

namespace Ironfield;

/// What a weapon met.
public enum HitRegion { Head, Torso, Arm, Leg, Shield, Weapon, Horse }

/// A part of a man in world space: a line with a thickness.
public readonly record struct Capsule(Vector3 A, Vector3 B, float R, HitRegion Region);

/// A man's own frame in the world: x to his right, y up, z ahead, scaled by his size.
public readonly struct ManFrame
{
    public readonly Vector3 Origin, Right, Fwd;
    public readonly float Scale;
    public ManFrame(Vector3 origin, float facing, float scale)
    {
        float c = MathF.Cos(facing), s = MathF.Sin(facing);
        (Origin, Scale) = (origin, scale);
        Fwd = new(c, 0, s);
        Right = new(-s, 0, c); // a Left swing starts at negative angles: his right is positive
    }
    public Vector3 Dir(Vector3 d) => Right * d.X + Vector3.Up * d.Y + Fwd * d.Z;
    public Vector3 World(Vector3 p) => Origin + Dir(p) * Scale;
}

/// A weapon as a line from the hand: the striking part runs from Strike to Tip (metres for a man of size 1).
public readonly record struct WeaponGeo(float Strike, float Tip, float Radius)
{
    static readonly Dictionary<string, WeaponGeo> cache = new();

    public static WeaponGeo Of(string look)
    {
        lock (cache)
        {
            if (cache.TryGetValue(look, out var g)) return g;
            return cache[look] = Make(Weapons.Of(look));
        }
    }

    static WeaponGeo Make(WeaponDef w)
    {
        float tip = 0, strike = float.MaxValue, radius = 0.025f;
        foreach (var (p, y, s, down) in Weapons.Place(w))
        {
            tip = MathF.Max(tip, down ? y : y + p.Length * s);
            if (p.Slot is not ("blade" or "head")) continue;
            strike = MathF.Min(strike, y);
            if (p.Slot == "head") radius = 0.07f;
        }
        if (tip <= 0.2f) tip = w.Grip switch { Grip.Two or Grip.Staff => 1.3f, Grip.Pole => 1.8f, Grip.Lance => 2.6f, _ => 0.75f }; // no recipe: clubs, staves
        if (strike > tip) strike = tip * 0.4f;
        return new(MathF.Max(0.05f, strike), tip, radius);
    }
}

/// One man's swing as the sweep needs it: his frame, the path, the weapon, and how far he steps into it.
public readonly record struct Swung(ManFrame Frame, StrikePath Path, WeaponGeo Geo, float Step)
{
    public (Vector3 Hand, Vector3 Tip) At(float s)
    {
        var p = Path.At(s);
        var hand = Frame.World(p.Hand + new Vector3(0, 0, Step * s));
        return (hand, hand + Frame.Dir(p.Dir) * (Geo.Tip * Frame.Scale));
    }
}

/// The first thing a sweep met: whose shape (the index given with it), where, how far up the weapon (0 hand, 1 point),
/// how fast that point moved (m/s) and how far into the swing (0..1).
/// Dir is the way the weapon's point was travelling.
public readonly record struct Touch(int Owner, HitRegion Region, Vector3 Point, Vector3 Normal, float Along, float Speed, float At, Vector3 Dir);

/// Weapon lines against body shapes. Headless and exact: no rng, no allocation.
public static class Contact
{
    /// The tip moves at most this far between two samples (a head is 0.26 m across).
    const float Stride = 0.14f;
    const int MaxSamples = 10;

    /// Sweeps the weapon from s0 to s1 of its path (taking `seconds`) and gives the earliest touch. At one moment a shield
    /// or blade in the way wins over the body behind it, else the deepest.
    public static bool Sweep(in Swung sw, float s0, float s1, float seconds, ReadOnlySpan<Capsule> shapes, ReadOnlySpan<int> owners, out Touch touch)
    {
        touch = default;
        if (shapes.Length == 0 || s1 <= s0) return false;
        var (h0, t0) = sw.At(s0);
        float travel = Vector3.Distance(t0, sw.At(s1).Tip) * 1.2f;
        int n = Math.Clamp((int)MathF.Ceiling(travel / Stride), 1, MaxSamples);
        float sub = MathF.Max(1e-4f, seconds / n), wr = sw.Geo.Radius * sw.Frame.Scale;
        var last = t0;
        for (int i = 1; i <= n; i++)
        {
            float s = MathHelper.Lerp(s0, s1, i / (float)n);
            var (hand, tip) = sw.At(s);
            int best = -1;
            float bestScore = float.MaxValue, along = 0;
            Vector3 onWeapon = default, onShape = default;
            for (int k = 0; k < shapes.Length; k++)
            {
                var c = shapes[k];
                float d2 = Closest(hand, tip, c.A, c.B, out float u, out var p, out var q);
                float reach = c.R + wr;
                if (d2 >= reach * reach) continue;
                float score = MathF.Sqrt(d2) - reach - (c.Region is HitRegion.Shield or HitRegion.Weapon ? 10 : 0);
                if (score >= bestScore) continue;
                (best, bestScore, along, onWeapon, onShape) = (k, score, u, p, q);
            }
            if (best >= 0)
            {
                var off = onWeapon - onShape;
                var normal = off.LengthSquared() > 1e-8f ? Vector3.Normalize(off) : -sw.Frame.Fwd;
                touch = new(owners[best], shapes[best].Region, onShape + normal * shapes[best].R, normal, along, Vector3.Distance(tip, last) / sub * along, s,
                    Vector3.DistanceSquared(tip, last) > 1e-8f ? Vector3.Normalize(tip - last) : sw.Frame.Fwd);
                return true;
            }
            last = tip;
        }
        return false;
    }

    /// Squared distance between two segments, how far along the first the nearest point is, and both points.
    public static float Closest(Vector3 p1, Vector3 q1, Vector3 p2, Vector3 q2, out float s, out Vector3 c1, out Vector3 c2)
    {
        Vector3 d1 = q1 - p1, d2 = q2 - p2, r = p1 - p2;
        float a = d1.LengthSquared(), e = d2.LengthSquared(), f = Vector3.Dot(d2, r), t;
        if (a <= 1e-8f && e <= 1e-8f) { s = t = 0; }
        else if (a <= 1e-8f) { s = 0; t = Math.Clamp(f / e, 0, 1); }
        else
        {
            float c = Vector3.Dot(d1, r);
            if (e <= 1e-8f) { t = 0; s = Math.Clamp(-c / a, 0, 1); }
            else
            {
                float b = Vector3.Dot(d1, d2), denom = a * e - b * b;
                s = denom > 1e-8f ? Math.Clamp((b * f - c * e) / denom, 0, 1) : 0;
                t = (b * s + f) / e;
                if (t < 0) { t = 0; s = Math.Clamp(-c / a, 0, 1); }
                else if (t > 1) { t = 1; s = Math.Clamp((b - c) / a, 0, 1); }
            }
        }
        c1 = p1 + d1 * s; c2 = p2 + d2 * t;
        return Vector3.DistanceSquared(c1, c2);
    }
}
