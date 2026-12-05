using Microsoft.Xna.Framework;

namespace Ironfield;

/// Hull against hull (docs/post-demo/NAVAL.md NV2): speed and angle make a ram; a pass alongside shears oars.
public partial class Battle
{
    public const float RamSpeed = 3, RamDamage = 20;
    static readonly Vector2[] Outline = { new(1, 0), new(1, 0.4f), new(1, -0.4f), new(0.6f, 1), new(0.6f, -1), new(0, 1), new(0, -1), new(-0.6f, 1), new(-0.6f, -1), new(-1, 0) };

    static int Touches(Vessel a, Vessel b)
    {
        for (int i = 0; i < Outline.Length; i++)
            if (b.Contains(a.World(new(Outline[i].X * a.HalfLength, Outline[i].Y * a.HalfBeam)))) return i;
        return -1;
    }

    void Collide(float dt)
    {
        foreach (var v in Vessels) (v.RamReady, v.KnockReady) = (MathF.Max(0, v.RamReady - dt), MathF.Max(0, v.KnockReady - dt));
        for (int i = 0; i < Vessels.Count; i++)
            for (int j = i + 1; j < Vessels.Count; j++)
            {
                Vessel a = Vessels[i], b = Vessels[j];
                if (a.Escaped || b.Escaped || Vector2.DistanceSquared(a.Pos, b.Pos) > (a.HalfLength + b.HalfLength + 1) * (a.HalfLength + b.HalfLength + 1) || Grappled(a, b)) continue;
                int ab = Touches(a, b), ba = Touches(b, a);
                if (ab < 0 && ba < 0) continue;
                Vector2 drive = a.Forward * a.Speed + a.Slip - b.Forward * b.Speed - b.Slip;
                float closing = Vector2.Dot(drive, Unit1(b.Pos - a.Pos));
                if (ab is >= 0 and < 3 && a.RamReady <= 0) Ram(a, b); // the first three are her stem
                else if (ba is >= 0 and < 3 && b.RamReady <= 0) Ram(b, a);
                // any other touch that has way on it: a bump, or sides grinding past
                if (closing > 0.5f || drive.Length() > 1.5f)
                    Knocked(SeaKnockKind.Bump, (a.Clamp(b.Pos) + b.Clamp(a.Pos)) / 2, Unit1(drive), MathF.Max(closing, drive.Length() * 0.4f), a, b);
                LayAboard(a, b);
                LayAboard(b, a);
                Shove(a, b);
                // and out of each other, the lighter giving more ground
                var apart = Unit1(b.Pos - a.Pos) * 8 * dt;
                float share = b.Heft / (a.Heft + b.Heft);
                if (!a.Sunk && !Linked(a)) Carry(a, a.Pos - apart * share, a.Yaw);
                if (!b.Sunk && !Linked(b)) Carry(b, b.Pos + apart * (1 - share), b.Yaw);
            }
    }

    /// How far two hulls' plank lines stand inside each other: the shortest way to move `b` clear of `a` (zero: clear).
    public static Vector2 Overlap(Vessel a, Vessel b)
    {
        float reach = a.HalfLength + a.HalfBeam + b.HalfLength + b.HalfBeam;
        if (Vector2.DistanceSquared(a.Pos, b.Pos) > reach * reach) return default;
        Span<Vector2> p = stackalloc Vector2[8], q = stackalloc Vector2[8];
        Plan(a, p); Plan(b, q);
        float least = float.MaxValue;
        Vector2 way = default;
        for (int i = 0; i < 16; i++)
        {
            var side = i < 8 ? p[(i + 1) % 8] - p[i] : q[(i - 7) % 8] - q[i - 8];
            var n = Unit1(new(side.Y, -side.X));
            float aLo = float.MaxValue, aHi = float.MinValue, bLo = float.MaxValue, bHi = float.MinValue;
            for (int k = 0; k < 8; k++)
            {
                float u = Vector2.Dot(p[k], n), w = Vector2.Dot(q[k], n);
                (aLo, aHi, bLo, bHi) = (MathF.Min(aLo, u), MathF.Max(aHi, u), MathF.Min(bLo, w), MathF.Max(bHi, w));
            }
            float on = aHi - bLo, back = bHi - aLo;
            if (on <= 0 || back <= 0) return default;
            if (on < least) (least, way) = (on, n);
            if (back < least) (least, way) = (back, -n);
        }
        return way * least;

        // her sides as `Vessel.Contains` has them: full beam amidships, drawn in to stem and stern
        static void Plan(Vessel v, Span<Vector2> into)
        {
            float l = v.HalfLength, w = v.HalfBeam, m = l * 0.6f;
            into[0] = v.World(new(l, w * 0.4f)); into[1] = v.World(new(m, w)); into[2] = v.World(new(-m, w)); into[3] = v.World(new(-l, w * 0.4f));
            into[4] = v.World(new(-l, -w * 0.4f)); into[5] = v.World(new(-m, -w)); into[6] = v.World(new(m, -w)); into[7] = v.World(new(l, -w * 0.4f));
        }
    }

    /// Timber does not pass through timber: after the blows are struck, every pair still standing in each other is set clear.
    void Unfoul()
    {
        for (int pass = 0; pass < 3; pass++)
            for (int i = 0; i < Vessels.Count; i++)
                for (int j = i + 1; j < Vessels.Count; j++)
                {
                    Vessel a = Vessels[i], b = Vessels[j];
                    if (a.Escaped || b.Escaped || a.Sunk || b.Sunk) continue;
                    var clear = Overlap(a, b);
                    if (clear == default) continue;
                    float share = b.Heft / (a.Heft + b.Heft);
                    Carry(a, a.Pos - clear * share, a.Yaw);
                    Carry(b, b.Pos + clear * (1 - share), b.Yaw);
                }
    }

    /// Timber on timber: the way that drives them together is traded by weight, and a blow off the middle swings them.
    void Shove(Vessel a, Vessel b)
    {
        var n = Unit1(b.Pos - a.Pos);
        var at = (a.Clamp(b.Pos) + b.Clamp(a.Pos)) / 2;
        float closing = Vector2.Dot(a.Forward * a.Speed + a.Slip - b.Forward * b.Speed - b.Slip, n);
        if (closing <= 0) return; // already coming apart: you can always back or turn off
        float push = closing * 1.15f / (1 / a.Heft + 1 / b.Heft);
        Take(a, -n * push, at);
        Take(b, n * push, at);

        static void Take(Vessel v, Vector2 blow, Vector2 at)
        {
            if (v.Sunk) return;
            var change = blow / v.Heft;
            float ahead = Vector2.Dot(change, v.Forward);
            v.Speed += ahead;
            v.Slip += change - v.Forward * ahead;
            var arm = at - v.Pos;
            v.Turn += MathHelper.Clamp((arm.X * change.Y - arm.Y * change.X) * 3 / (v.HalfLength * v.HalfLength), -0.4f, 0.4f);
        }
    }

    /// Shots only: both hulls cut loose, the rammer set a few metres off the other's side, driving.
    public void StageRam(Vessel by, Vessel into)
    {
        Unlash(by); Unlash(into);
        var side = new Vector2(-into.Forward.Y, into.Forward.X);
        var from = into.Pos + side * (into.HalfBeam + by.HalfLength + 4);
        Carry(by, from, MathF.Atan2(-side.Y, -side.X));
        (by.Speed, by.Slip, by.RamReady, into.RamReady, into.Speed, into.Slip) = (9, default, 0, 0, 0, default);
        Helm(by, SeaOrder.Ram, into, default);
    }

    /// A ship that has run into the one she was sent to ram goes on to board her.
    void LayAboard(Vessel v, Vessel struck)
    {
        if (v.Order == SeaOrder.Ram && v.Target == struck && v.Team != struck.Team && v.Squad != null) v.Order = SeaOrder.Board;
    }

    public enum SeaKnockKind { Ram, Oars, Bump, Ground, Lash }

    /// Timber just struck, for the screen: what kind, where, which way, how fast, by whom and into whom (aground: herself).
    public readonly record struct SeaKnock(SeaKnockKind Kind, float At, Vector2 Where, Vector2 Dir, float Closing, Vessel By, Vessel Into);
    public readonly List<SeaKnock> SeaKnocks = new();

    /// Tell a knock to the screen and sound it. A hull grinding on says so only now and then; a ram and a lashing always do.
    void Knocked(SeaKnockKind kind, Vector2 where, Vector2 dir, float closing, Vessel by, Vessel into)
    {
        bool always = kind is SeaKnockKind.Ram or SeaKnockKind.Oars or SeaKnockKind.Lash;
        if (!always && (by.KnockReady > 0 || into.KnockReady > 0)) return;
        by.KnockReady = into.KnockReady = 1.2f;
        SeaKnocks.Add(new(kind, Time, where, dir, closing, by, into));
        switch (kind)
        {
            case SeaKnockKind.Ram: Sound(Cue.Ram, where, priority: true); Sound(Cue.Crash, where, priority: true); Sound(Cue.Splash, where); break;
            case SeaKnockKind.Oars: Sound(Cue.Crash, where, priority: true); Sound(Cue.ShieldSplinter, where); Sound(Cue.Scrape, where); break;
            case SeaKnockKind.Ground: Sound(Cue.Scrape, where, priority: true); Sound(closing > 3 ? Cue.Crash : Cue.Hollow, where); Sound(Cue.Splash, where); break;
            default:
                Sound(Cue.Scrape, where);
                if (closing > 1.2f) { Sound(Cue.Hollow, where); Sound(Cue.Splash, where); }
                break;
        }
        // a hard bump rocks both hulls (a ram and a lashing rock them where they happen)
        if (kind == SeaKnockKind.Bump && closing > 1.2f) (by.Jolt, into.Jolt) = (MathF.Min(0.06f, closing * 0.015f), -MathF.Min(0.06f, closing * 0.015f));
    }

    void Ram(Vessel by, Vessel into)
    {
        if (!by.Afloat || by.Sunk || into.Sunk) return;
        float closing = Vector2.Dot(by.Forward * by.Speed - into.Forward * into.Speed, by.Forward);
        if (closing < RamSpeed || by.Team == into.Team) return;
        by.RamReady = into.RamReady = 10;
        by.Rammed = into;
        if (MathF.Abs(Vector2.Dot(by.Forward, into.Forward)) > 0.92f)
        {
            into.Oars *= 0.5f; // a pass along her side: her oars go
            by.Oars *= 0.8f;
            Hurt(into, closing * 6, SeaWay.Ram);
            Log($"{by.Name} shears the oars of {into.Name}.");
            Knocked(SeaKnockKind.Oars, into.Clamp(by.Pos), by.Forward, closing, by, into);
        }
        else
        {
            // a great ship stoves in a small one: weight tells
            float blow = closing * closing * RamDamage * by.Def.Ram * MathHelper.Clamp(by.Def.Hp / into.Def.Hp, 0.6f, 2);
            into.Jolt = MathF.Min(0.22f, closing * 0.03f) * (into.Local(by.Pos).Y > 0 ? -1 : 1);
            by.Jolt = into.Jolt * 0.35f;
            Hurt(into, blow, SeaWay.Ram);
            Hurt(by, blow * 0.15f, SeaWay.Ram);
            Log($"{by.Name} rams {into.Name}.");
            Knocked(SeaKnockKind.Ram, by.World(new(by.HalfLength, 0)), by.Forward, closing, by, into); // after the blow: the screen asks if she is going down
            foreach (var u in Units)
                if (u.Active && u.Vessel == into && !u.IsPlayer && rng.NextSingle() < 0.8f)
                {
                    Stagger(u, 1.4f);
                    u.Pos += by.Forward * 1.1f;
                }
        }
    }

    /// Damage to a ship: her hull, and a few of her sailors with it. At nothing she begins to go down.
    void Hurt(Vessel v, float amount, SeaWay way)
    {
        v.Hp = MathF.Max(0, v.Hp - amount);
        v.Crew = MathF.Max(0, v.Crew - amount * 0.008f);
        if (v.Hp > 0 || v.Sinking > 0) return;
        v.Sinking = 0.001f;
        v.LostBy = way;
        Log($"{v.Name} is going down.");
    }
}
