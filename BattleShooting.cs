using Microsoft.Xna.Framework;

namespace Ironfield;

/// Battle: whom a shooter marks. He looks over every enemy company in range, not only the nearest man: the one with no shield
/// toward him, the thin-armoured, the wounded and the one coming at him are worth a shaft more than a shield front, and men
/// fighting his own side are left to them (trained bows) while there are others behind.
public partial class Battle
{
    /// Men weighed in each company in range when a shooter looks for a new mark, and how long he waits after finding none.
    const int MarksPerCompany = 6;
    const float LookAgain = 0.5f;

    /// The man `u` is shooting at, kept until he falls or cannot be shot; a new one picked after each shaft.
    Unit? Mark(Unit u, Squad s)
    {
        if (u.ShotAt is { } held && CanMark(u, s, held)) return held;
        u.ShotAt = null;
        if (Time < u.LookAt) return null;
        // The company's ordered target first; if none of it can be shot, anyone.
        var best = s.Target is { Alive: > 0 } ordered && ordered.Team != u.Team ? BestMark(u, s, ordered, 0).unit : null;
        if (best == null)
        {
            float score = 0;
            foreach (var e in Squads)
                if (e.Team != u.Team && e.Alive > 0) (best, score) = BestMark(u, s, e, score) is { unit: { } found } b ? (found, b.score) : (best, score);
            if (Player.Team != u.Team && CanMark(u, s, Player) && MarkWorth(u, Player) > score && Loft(u, Player) > 0) best = Player;
        }
        if (best == null) u.LookAt = Time + LookAgain;
        return u.ShotAt = best;
    }

    (Unit? unit, float score) BestMark(Unit u, Squad s, Squad e, float above)
    {
        float reach = u.Type.Range * 1.3f + e.Radius;
        if (Vector2.DistanceSquared(u.Pos, e.Center) > reach * reach) return (null, above);
        Unit? best = null;
        int step = Math.Max(1, e.Units.Count / MarksPerCompany);
        for (int i = rng.Next(step); i < e.Units.Count; i += step)
        {
            var t = e.Units[i];
            if (!CanMark(u, s, t)) continue;
            // A little chance in it, so a company's shafts are spread over the weak places and not all at one man.
            float worth = MarkWorth(u, t) * (0.6f + 0.8f * rng.NextSingle());
            if (worth > above && Loft(u, t) > 0) (best, above) = (t, worth);
        }
        return (best, above);
    }

    bool CanMark(Unit u, Squad s, Unit t)
    {
        if (!t.Active || t.Team == u.Team) return false;
        float d = Vector2.DistanceSquared(u.Pos, t.Pos);
        if (d <= PressedRange * PressedRange) return false;
        float range = MathF.Min(Weather.Vision, u.Type.Range * HeightRange(Terrain.Height(u.Pos) - Terrain.Height(t.Pos)));
        return d < range * range && !HoldsFire(s, t) && Visible(t, u.Team); // only at what your side can see
    }

    /// A bow may be raised to drop its shaft over a crest or a wall: these times the flat flight. Anything else shoots flat.
    static readonly float[] Lofts = { 1, 1.5f, 2.2f }, Flat = { 1 };
    /// A shaft must pass this far over the ground between, sampled every so many metres.
    const float ArcClearance = 0.3f, ArcStep = 2f;

    /// How much longer than flat u's shaft must fly to reach t over the ground between; 0 if no arc of his weapon does.
    float Loft(Unit u, Unit t)
    {
        var kind = Look.GripOf(u.Type.Look.Weapon);
        float time = Vector2.Distance(u.Pos, t.Pos) / ProjectileSpeed(kind, u.Type.Look.Weapon);
        float from = Terrain.Height(u.Pos) + (u.Mounted ? 2.2f : 1.5f) + u.Deck, land = Terrain.Height(t.Pos) + (t.Mounted ? 1.5f : 1.0f) + t.Altitude;
        foreach (float loft in kind == Grip.Bow ? Lofts : Flat)
            if (ArcClear(u.Pos, from, t.Pos, land, time * loft)) return loft;
        return 0;
    }

    /// Does a shaft thrown from `a` at height `from`, landing at `b` at height `land` after `time`, miss the ground on its way?
    bool ArcClear(Vector2 a, float from, Vector2 b, float land, float time)
    {
        float d = Vector2.Distance(a, b);
        for (float x = ArcStep; x < d - ArcStep / 2; x += ArcStep)
        {
            float k = x / d;
            if (MathHelper.Lerp(from, land, k) + 0.5f * Gravity * time * time * k * (1 - k) < Terrain.Height(Vector2.Lerp(a, b, k)) + ArcClearance) return false;
        }
        return true;
    }

    /// What a shaft at him is worth: how near, how open, how much of him it would take.
    float MarkWorth(Unit u, Unit t)
    {
        float d = Vector2.Distance(u.Pos, t.Pos);
        float worth = 1 / (1 + d / 25); // a near mark is seldom missed
        bool open = !t.HasShield || SideOf(u, t) != Side.Front;
        worth *= open ? 1.8f : t.Squad?.Formation == Formation.ShieldWall ? 0.4f : 1;
        float bite = CoatSoak(t.Type.Torso.Coat, u.Type.Hits, u.Type.Damage * ArrowForce, t.Type.Torso.Armor + (t.Mods.Armour + t.Mods.ArrowArmour), u.Type.Pierce);
        worth *= 0.4f + MathF.Min(1, 2 * bite / MathF.Max(1, t.Hp)); // thin armour, or already hurt
        if (t.Routing) worth *= 0.25f;
        else if (t.Squad is { Order: Order.Charge } && d < 30) worth *= 1.3f; // coming at us
        return worth;
    }
}
