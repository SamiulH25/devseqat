using Microsoft.Xna.Framework;

namespace Ironfield;

/// Battle: what the eighteen spells do to bodies (docs/pre-demo/SUPERNATURAL.md "Magic redone"): men flung, reeling or
/// driven back, the fallen getting up, a red madness, shields crumbling, life drawn out. BattleAbilities.cs casts them.
public partial class Battle
{
    /// A fallen man can be brought back this long after he fell, once.
    public const float MendWindow = 30;

    /// Drive a man off for a while, away from `from`: he goes whatever his orders say.
    void Shove(Unit u, Vector2 from, float seconds)
    {
        if (u.IsPlayer || u.Type.Huge || u.Type.Has("fearless") || Valiant(u)) return;
        var away = u.Pos - from;
        u.Shove = away.LengthSquared() > 1e-4f ? Vector2.Normalize(away) : -u.Dir;
        u.ShoveUntil = Time + seconds;
    }

    /// Thrown off their feet (`Throw` metres: out from the middle, or all one way before a gale), left reeling, or driven back.
    void Buffet(AbilityDef a, Vector2 at, Vector2 from, int team, float power)
    {
        if (a.Stagger <= 0 && a.Throw <= 0 && a.Push <= 0 && (a.Shock <= 0 || a.Damage > 0)) return;
        foreach (var t in Near(at, a.Radius + 0.5f, nearKill).ToList())
        {
            if (!t.Active || t.Team == team || Vector2.DistanceSquared(t.Pos, at) > a.Radius * a.Radius || Valiant(t)) continue;
            if (a.Damage <= 0) t.Morale -= a.Shock * power;
            if (a.Throw > 0 && !t.Type.Huge && !t.Mounted && Wall == null) // no throwing men through a siege wall
            {
                var away = a.Id == "gale" ? at - from : t.Pos - at; // a wind carries them all the same way
                if (away.LengthSquared() < 1e-4f) away = -t.Dir;
                NudgePos(t, Vector2.Normalize(away) * a.Throw * MathF.Min(1.2f, power));
            }
            if (a.Stagger > 0) Stagger(t, a.Stagger, true);
            if (a.Push > 0) Shove(t, at, a.Push);
        }
    }

    /// Wounds close, and the lately fallen who are still whole get up.
    void MendMen(AbilityDef a, Vector2 at, int team, float power)
    {
        foreach (var u in Units)
            if (u.Active && u.Team == team && Vector2.DistanceSquared(u.Pos, at) < a.Radius * a.Radius) u.Hp = MathF.Min(u.Type.MaxHp, u.Hp + a.Heal * power);
        foreach (var u in Units.Where(u => Mendable(u, team) && Vector2.DistanceSquared(u.Pos, at) < a.Radius * a.Radius)
                     .OrderByDescending(u => u.DiedAt).ThenBy(u => u.Index).Take((int)MathF.Round(a.MaxHit * power)).ToList())
            GetUp(u, MathF.Min(u.Type.MaxHp, u.Type.MaxHp * 0.5f * power));
    }

    bool Mendable(Unit u, int team) => u.Dead && u.Team == team && !u.Raised && !u.Mended && u.DiedSever == Sever.None && Time - u.DiedAt < MendWindow && Raisable(u);

    void GetUp(Unit u, float hp)
    {
        u.Dead = false;
        u.Mended = true;
        u.Hp = hp;
        u.Routing = false;
        u.Morale = MathF.Max(u.Morale, 60);
        u.Poison = 0;
        Stagger(u, 2);
        Downed.Remove(u);
        Flash("revive", u.Pos, 1, u.Team, u.Index.ToString());
    }

    /// The fallen near the spot stand up for the caster.
    void RaiseAt(AbilityDef a, Unit by, Vector2 at, float power)
    {
        foreach (var c in Units.Where(c => Corpse(c) && Vector2.DistanceSquared(c.Pos, at) < a.Radius * a.Radius)
                     .OrderBy(c => Vector2.DistanceSquared(c.Pos, at)).ThenBy(c => c.Index).Take((int)MathF.Round(a.MaxHit * power)).ToList())
            if ((risen[by.Team]?.StartCount ?? 0) < RaiseMax) Rise(by, c);
    }

    bool Corpse(Unit c) => c.Dead && !c.Raised && Time - c.DiedAt > 1 && Raisable(c);

    /// A red madness: some of them forget which side they are on.
    void Madden(AbilityDef a, Vector2 at, int team, float power)
    {
        foreach (var t in Near(at, a.Radius + 0.5f, nearKill).Where(t => t.Active && t.Team != team && !t.IsPlayer && !t.IsLeader && !t.Type.Huge && !t.Type.Has("fearless")
                         && Vector2.DistanceSquared(t.Pos, at) < a.Radius * a.Radius).OrderBy(t => Vector2.DistanceSquared(t.Pos, at)).ThenBy(t => t.Index).Take(a.MaxHit).ToList())
            t.FrenzyUntil = Time + a.Duration * MathF.Min(1.3f, power);
    }

    /// A maddened man goes for the nearest of his own.
    void Frenzied(Unit u)
    {
        Unit? mate = null;
        float best = float.MaxValue;
        foreach (var o in Near(u.Pos, 6, nearKill))
        {
            float d = Vector2.DistanceSquared(o.Pos, u.Pos);
            if (o != u && o.Active && o.Team == u.Team && !o.IsPlayer && d < best) { best = d; mate = o; }
        }
        u.Wish = Vector2.Zero;
        if (mate == null || u.Action == UnitAction.Stagger) return;
        var to = mate.Pos - u.Pos;
        u.Face(to);
        if (best > 1.8f * 1.8f) { u.Wish = Vector2.Normalize(to) * u.Type.Speed; return; }
        if (u.Cooldown > 0) return;
        u.Cooldown = 1.3f;
        u.Action = UnitAction.Recover;
        u.ActionTimer = 0.45f;
        Sound(Cue.Clash, u.Pos);
        Damage(u, mate, u.Type.Damage * 0.8f, 3);
    }

    /// Shields fall to pieces on their arms.
    void Crumble(AbilityDef a, Vector2 at, int team)
    {
        foreach (var t in Near(at, a.Radius + 0.5f, nearKill).Where(t => t.Active && t.Team != team && t.HasShield && Vector2.DistanceSquared(t.Pos, at) < a.Radius * a.Radius)
                     .OrderBy(t => Vector2.DistanceSquared(t.Pos, at)).ThenBy(t => t.Index).Take(a.MaxHit).ToList())
        {
            t.ShieldHp = 0;
            t.ShieldBroken = true;
            Flash("shield_break", t.Pos, 1, t.Team);
        }
    }

    /// Life taken from them is shared among the caster's wounded.
    void Drink(AbilityDef a, Unit by, Vector2 at, int team, float power)
    {
        float taken = 0;
        foreach (var t in Near(at, a.Radius + 0.5f, nearKill).Where(t => t.Active && t.Team != team && Vector2.DistanceSquared(t.Pos, at) < a.Radius * a.Radius)
                     .OrderBy(t => Vector2.DistanceSquared(t.Pos, at)).ThenBy(t => t.Index).Take(a.MaxHit).ToList())
        {
            float had = t.Hp;
            Blast(by, t, a, power);
            taken += had - MathF.Max(0, t.Hp);
        }
        foreach (var u in Units.Where(u => u.Active && u.Team == team && u.Hp < u.Type.MaxHp && Vector2.DistanceSquared(u.Pos, by.Pos) < 25 * 25)
                     .OrderBy(u => u.Hp / u.Type.MaxHp).ThenBy(u => u.Index).ToList())
        {
            if (taken <= 0) break;
            float give = MathF.Min(taken, u.Type.MaxHp - u.Hp);
            u.Hp += give;
            taken -= give;
        }
    }
}
