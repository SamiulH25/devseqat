using Microsoft.Xna.Framework;

namespace Ironfield;

/// Battle: the Underlain and their lesser creatures (docs/pre-demo/SUPERNATURAL.md). Leapers (Whinners, Harrock) jump
/// into the middle of a company; Grubbers travel under the ground and burst up beneath men; and each of the three great
/// ones has the one thing it cannot bear: Sallow dry ground, Harrock fire and a man of Valour, Gorm the hammer.
public partial class Battle
{
    public const float LeapMin = 5, LeapMax = 15, LeapTime = 0.9f, LeapHigh = 4, LeapEvery = 7, ChargeHeld = 3, LurkBurst = 2.5f;
    /// Sallow in water or mud: the share of its health it knits a second and of a blow that reaches it; out of them, what it takes.
    public const float SallowKnit = 0.03f, SallowWet = 0.4f, SallowDry = 1.4f;
    /// Harrock knits until burnt, and stays unknit this long; fire bites it this many times over.
    public const float HarrockKnit = 0.015f, BurnHolds = 10, HarrockFire = 3;
    /// Gorm: what a hammer, an edge and an arrow do to it, and how many hammer blows break a joint (three joints).
    public const float GormHammer = 2, GormEdge = 0.3f, GormArrow = 0.12f;
    public const int JointBlows = 12, Joints = 3;

    bool Wet(Vector2 at) => Terrain.GroundAt(at) is GroundKind.Mud or GroundKind.Ford or GroundKind.Water;

    /// Where Sallow fights there is standing water: pools on its half of the field, with dry ground between and behind you.
    void SetupUnderlain(ArmySpec enemy)
    {
        if (!enemy.Companies.Any(c => c.Troop == "sallow")) return;
        for (int i = 0; i < 9; i++)
            Terrain.Paint(new Vector2((i % 3 - 1) * 24 + rng.Next(-6, 7), 8 + i / 3 * 15 + rng.Next(-5, 6)), 7 + rng.Next(0, 5), GroundKind.Mud);
    }

    void UpdateUnderlain(Unit u, float dt)
    {
        var t = u.Type;
        if (t.Has("lurk")) Lurk(u);
        if (t.Has("leap")) Leap(u, dt);
        if (u.Hp >= t.MaxHp) return;
        if (t.Has("sallow") && Wet(u.Pos)) u.Hp = MathF.Min(t.MaxHp, u.Hp + t.MaxHp * SallowKnit * dt);
        if (t.Has("harrock") && Time - u.BurnedAt > BurnHolds) u.Hp = MathF.Min(t.MaxHp, u.Hp + t.MaxHp * HarrockKnit * dt);
    }

    /// Over the front rank and down among the men behind. A man of Valour under a great one stops it dead.
    void Leap(Unit u, float dt)
    {
        if (u.LeapAt >= 0)
        {
            float k = (Time - u.LeapAt) / LeapTime;
            u.Pos = Vector2.Lerp(u.LeapFrom, u.LeapTo, MathF.Min(1, k));
            u.Altitude = MathF.Sin(MathF.Min(1, k) * MathF.PI) * LeapHigh;
            u.Wish = Vector2.Zero;
            if (k < 1) return;
            u.LeapAt = -1;
            u.Altitude = 0;
            Land(u);
            return;
        }
        if (u.Spit > 0) { u.Spit -= dt; return; }
        if (Wall != null || u.Routing || u.Action != UnitAction.None || Webbed(u)) return;
        var (foe, d) = Nearest(u);
        if (foe == null || d < LeapMin || d > LeapMax) { u.Spit = 0.4f; return; }
        var to = foe.Squad is { Alive: > 3 } s && Vector2.Distance(u.Pos, s.Center) < LeapMax ? s.Center : foe.Pos;
        u.Spit = LeapEvery + rng.NextSingle() * 3;
        u.LeapAt = Time;
        u.LeapFrom = u.Pos;
        u.LeapTo = to;
        u.Face(to - u.Pos);
        Sound(Cue.WolfSnarl, u.Pos);
    }

    void Land(Unit u)
    {
        bool great = u.Type.Huge;
        float reach = great ? 4 : 1.6f;
        if (great && Near(u.Pos, reach + 1, nearBeast).FirstOrDefault(m => m.Active && m.Team != u.Team && Valiant(m)) is Unit holds)
        {
            Stagger(u, ChargeHeld);
            Flash("defy", holds.Pos, 1, holds.Team);
            if (holds.IsPlayer) PlayerHit = ("YOU HOLD ITS CHARGE", Time);
            return;
        }
        foreach (var m in Near(u.Pos, reach, nearBeast).Where(m => m.Active && m.Team != u.Team && !Airborne(m)).Take(great ? 12 : 3).ToList())
        {
            Damage(u, m, u.Type.Damage * (great ? 0.8f : 0.5f), 4, 0.2f);
            Knock(u, m, great ? 2.5f : 1, 0.9f, 2);
        }
        Flash("stone", u.Pos, reach, u.Team);
        Sound(Cue.Hit, u.Pos);
    }

    /// Under the ground until there are feet over it.
    void Lurk(Unit u)
    {
        if (!u.Buried) return;
        var (foe, d) = Nearest(u);
        if (foe == null || d > LurkBurst && Time - u.HurtAt > 0.5f) return;
        u.Buried = false;
        foreach (var m in Near(u.Pos, LurkBurst, nearBeast).Where(m => m.Active && m.Team != u.Team).Take(2).ToList())
        {
            Damage(u, m, u.Type.Damage * 0.7f, 6, 0.3f);
            Knock(u, m, 1.2f, 1, 3);
        }
        Flash("stone", u.Pos, 1.6f, u.Team);
        Sound(Cue.Hit, u.Pos);
    }

    /// What each great one makes of a blow.
    internal float UnderlainMult(Unit a, Unit t, bool ranged)
    {
        if (t.Type.Has("sallow")) return Wet(t.Pos) ? SallowWet : SallowDry;
        if (t.Type.Has("harrock")) return ranged && Throws(a, "burns") ? HarrockFire : 1;
        if (!t.Type.Has("gorm")) return 1;
        if (a.Type.Class == UnitClass.Caster) return 1;
        bool hammer = !ranged && a.Type.Hits == BlowKind.Blunt && !a.Type.Wild;
        if (hammer && ++t.HammerBlows % JointBlows == 0 && t.HammerBlows <= JointBlows * Joints)
        {
            Log("A joint of Gorm breaks!");
            Flash("stone", t.Pos, 2, t.Team);
            Stagger(t, 1.5f);
        }
        return (hammer ? GormHammer : ranged ? GormArrow : GormEdge) * (1 + 0.25f * Broken(t));
    }

    static int Broken(Unit u) => Math.Min(Joints, u.HammerBlows / JointBlows);

    /// Gorm walks slower for each broken joint.
    static float Lame(Unit u) => 1 - 0.22f * Broken(u);

    /// Fire has touched it.
    void Burned(Unit u) => u.BurnedAt = Time;
    float FireOn(Unit u, float damage) => u.Type.Has("harrock") ? damage * HarrockFire : damage;
}
