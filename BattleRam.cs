using Microsoft.Xna.Framework;

namespace Ironfield;

/// Hull against hull (docs/post-demo/NAVAL.md NV2): speed and angle make a ram; a pass alongside shears oars.
public partial class Battle
{
    public const float RamSpeed = 3, RamDamage = 20;
    static readonly Vector2[] Outline = { new(1, 0), new(0.6f, 1), new(0.6f, -1), new(0, 1), new(0, -1), new(-0.6f, 1), new(-0.6f, -1), new(-1, 0) };

    static int Touches(Vessel a, Vessel b)
    {
        for (int i = 0; i < Outline.Length; i++)
            if (b.Contains(a.World(new(Outline[i].X * a.HalfLength, Outline[i].Y * a.HalfBeam)))) return i;
        return -1;
    }

    void Collide(float dt)
    {
        foreach (var v in Vessels) v.RamReady = MathF.Max(0, v.RamReady - dt);
        for (int i = 0; i < Vessels.Count; i++)
            for (int j = i + 1; j < Vessels.Count; j++)
            {
                Vessel a = Vessels[i], b = Vessels[j];
                if (a.Escaped || b.Escaped || Vector2.DistanceSquared(a.Pos, b.Pos) > (a.HalfLength + b.HalfLength + 1) * (a.HalfLength + b.HalfLength + 1) || Grappled(a, b)) continue;
                int ab = Touches(a, b), ba = Touches(b, a);
                if (ab < 0 && ba < 0) continue;
                if (ab == 0 && a.RamReady <= 0) Ram(a, b);
                else if (ba == 0 && b.RamReady <= 0) Ram(b, a);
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

    /// A ship that has run into the one she was sent to ram goes on to board her.
    void LayAboard(Vessel v, Vessel struck)
    {
        if (v.Order == SeaOrder.Ram && v.Target == struck && v.Team != struck.Team && v.Squad != null) v.Order = SeaOrder.Board;
    }

    /// A blow just struck, for the screen: where, how fast she came on, who by and into whom.
    public readonly record struct RamHit(float At, Vector2 Where, float Closing, Vessel By, Vessel Into);
    public readonly List<RamHit> RamHits = new();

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
            Sound(Cue.Crash, by.Pos);
        }
        else
        {
            // a great ship stoves in a small one: weight tells
            float blow = closing * closing * RamDamage * by.Def.Ram * MathHelper.Clamp(by.Def.Hp / into.Def.Hp, 0.6f, 2);
            into.Jolt = MathF.Min(0.22f, closing * 0.03f) * (into.Local(by.Pos).Y > 0 ? -1 : 1);
            by.Jolt = into.Jolt * 0.35f;
            RamHits.Add(new(Time, by.World(new(by.HalfLength, 0)), closing, by, into));
            Hurt(into, blow, SeaWay.Ram);
            Hurt(by, blow * 0.15f, SeaWay.Ram);
            Log($"{by.Name} rams {into.Name}.");
            Sound(Cue.Ram, by.World(new(by.HalfLength, 0)), priority: true);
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
