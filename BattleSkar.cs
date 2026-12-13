using Microsoft.Xna.Framework;

namespace Ironfield;

/// Skar's own ways (docs/pre-demo/TROOP_DESIGN.md): thick hides turn missiles ("thickhide"), tall men run onto a foe
/// like a horse ("onrush"), boar and bear riders hit like nothing else ("goring"), and the Holtmen throw nets over riders
/// and great beasts ("netter").
public sealed partial class Battle
{
    public static readonly (string Trait, string Name, string Line)[] SkarTraits =
    {
        ("thickhide", "THICK HIDE", "Arrows, bolts and thrown spears do nearly a third less."),
        ("onrush", "ONRUSH", "Long legs carry him fast, and a blow struck at the run throws a man back."),
        ("goring", "BOAR AND BEAR", "The charge hits enormously hard, and foes close by lose heart."),
        ("netter", "NETTER", "Throws a net over riders and great beasts and holds them fast."),
    };

    /// The share of a missile's wound that gets through a thick hide.
    public const float HideSoak = 0.7f;
    /// How much faster "onrush" men move, and how much harder a "goring" mount's lance and body strike.
    public const float StrideSpeed = 1.18f, GoreCharge = 1.8f;
    /// A man at this share of his top speed is running; within RushFresh seconds of it, his next blow lands with his weight.
    public const float RushPace = 0.8f, RushFresh = 0.7f, RushBlow = 1.4f, RushThrow = 0.9f;
    public const float NetRange = 9, NetPin = 2.5f, NetReady = 11;

    static float Gore(Unit rider) => rider.Type.Has("goring") ? GoreCharge : 1;

    /// A runner remembers that he was running when he gets to his man.
    void Rush(Unit u)
    {
        float run = u.Type.Speed * RushPace;
        if (!u.Mounted && !u.Routing && u.Vel.LengthSquared() > run * run) u.RushedAt = Time;
    }

    /// The running blow: harder, and it throws the man back. One blow for each run.
    float Onrush(Unit a, Unit t)
    {
        if (a.Mounted || Time - a.RushedAt > RushFresh) return 1;
        a.RushedAt = -9;
        if (!t.Mounted && !Braced(t)) Knock(a, t, RushThrow, 0.5f, 1);
        return RushBlow;
    }

    /// A net goes over the nearest rider or great beast in reach: it is all but held where it stands for a moment.
    void CastNet(Unit u, float dt)
    {
        if ((u.Spit -= dt) > 0 || u.Routing || u.Action != UnitAction.None || u.EnemyDist > NetRange) return;
        Unit? mark = null;
        float best = NetRange * NetRange;
        foreach (var o in Near(u.Pos, NetRange, nearBeast))
        {
            float d = Vector2.DistanceSquared(o.Pos, u.Pos);
            if (d < best && o.Active && o.Team != u.Team && (o.Mounted || o.Type.Huge) && !Airborne(o) && !Webbed(o)) (mark, best) = (o, d);
        }
        if (mark == null) { u.Spit = 0.5f; return; }
        u.Spit = NetReady + rng.NextSingle() * 4;
        mark.WebbedUntil = Time + NetPin;
        mark.Speed = 0;
        mark.Couched = false;
        u.Face(mark.Pos - u.Pos);
        Flash("web", mark.Pos, 1.4f, u.Team, "", mark.Pos - u.Pos);
        Sound(Cue.WebSpit, u.Pos);
    }
}
