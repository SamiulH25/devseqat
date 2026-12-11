using Microsoft.Xna.Framework;

namespace Ironfield;

/// Battle: Valour's deeds (docs/pre-demo/SUPERNATURAL.md "Valour"). Nothing here has a button of its own: Defy and Stand
/// hold while Valour is not spent, the rest happen through the lit blade (ALT, tier II) and how its bearer moves.
public partial class Battle
{
    public const int CleaveMen = 3;
    public const float CleaveShare = 0.7f, CleaveThrow = 2f, BreakThroughSpeed = 0.8f, BreakThroughCost = 3, RoarCost = 8, RoarEvery = 12, RoarReach = 7;
    float roarReady, standTick;

    /// A man whose Valour holds against being thrown or cowed: the captain, an enemy champion, a knight of Valour III.
    bool Valiant(Unit u) => u.ValourRank >= 3 && KnightLit(u) || (u.IsPlayer ? AuraTier > 0 && !Spent : u == EnemyCaptain && FoeTier > 0 && FoeAura >= AuraLow);

    /// Defy: the share of a spell that reaches a man (60% at tier I down to 20% at tier V); the rest is paid in Valour.
    float Defied(Unit t, float damage)
    {
        if (KnightLit(t)) return KnightDefy(t, damage);
        if (!Valiant(t)) return damage;
        float soaked = damage * (0.3f + 0.1f * (t.IsPlayer ? AuraTier : FoeTier));
        if (t.IsPlayer) Aura = MathF.Max(0, Aura - soaked * SoakCost * 0.5f);
        else FoeAura = MathF.Max(0, FoeAura - soaked * SoakCost * 0.5f);
        Flash("defy", t.Pos, 1, t.Team);
        return damage - soaked;
    }

    /// Cleave and Sunder: a blow of the lit blade breaks the shield it meets and throws the men beside it.
    void Cleave(Unit p, Unit struck)
    {
        Sunder(struck);
        foreach (var t in Near(p.Pos, p.Type.Reach + 1.2f, nearKill).Where(t => t != struck && t.Active && t.Team != p.Team
                         && Vector2.Dot(t.Pos - p.Pos, p.Dir) > 0.3f * Vector2.Distance(t.Pos, p.Pos))
                     .OrderBy(t => Vector2.DistanceSquared(t.Pos, p.Pos)).ThenBy(t => t.Index).Take(CleaveMen).ToList())
        {
            Sunder(t);
            Damage(p, t, p.Type.Damage * CleaveShare, 3, BladePierce);
            Knock(p, t, CleaveThrow);
        }
        Flash("cleave", p.Pos + p.Dir * p.Type.Reach, 2, p.Team);
        if (struck.Active) Knock(p, struck, CleaveThrow);
        else Roar(p);
    }

    void Sunder(Unit t)
    {
        if (!t.HasShield) return;
        t.ShieldHp = 0;
        t.ShieldBroken = true;
        Flash("shield_break", t.Pos, 1, t.Team);
    }

    /// Roar: a man felled by the lit blade; the foes round reel and your running men turn back.
    void Roar(Unit p)
    {
        if (Time < roarReady || Aura < RoarCost) return;
        roarReady = Time + RoarEvery;
        Aura -= RoarCost;
        foreach (var u in Near(p.Pos, RoarReach, nearKill).ToList())
            if (u.Active && u.Team != p.Team) { u.Morale -= 10; Stagger(u, 0.8f); }
        foreach (var u in Units)
            if (u.Active && u.Team == p.Team && u.Routing && u.Routs <= 1 && Vector2.DistanceSquared(u.Pos, p.Pos) < 15 * 15)
            { u.Routing = false; u.Morale = MathF.Max(u.Morale, RallyAt + 10); }
        PlayerHit = ("ROAR", Time);
        Flash("roar", p.Pos, RoarReach, p.Team);
        Sound(Cue.Shout, p.Pos, priority: true);
    }

    /// Breakthrough (tier III, running with the blade lit): men in the way fly aside. Stand (tier II, still with it lit): the
    /// companies round you will not break.
    void Deeds(Unit p, float dt)
    {
        if (!AuraBlade) return;
        float top = p.Mounted ? p.Horse!.Gallop : p.Type.Speed;
        if (AuraTier >= 3 && p.Vel.Length() > top * BreakThroughSpeed)
        {
            var ahead = Vector2.Normalize(p.Vel);
            foreach (var t in Near(p.Pos + ahead * 0.9f, 1.3f, nearKill).Where(t => t.Active && t.Team != p.Team && t.Action != UnitAction.Stagger).ToList())
            {
                if (t.Type.Huge || Aura < BreakThroughCost) break;
                Aura -= BreakThroughCost;
                Damage(p, t, p.Type.Damage * 0.4f, 4, BladePierce);
                Knock(p, t, 2.5f);
                Flash("cleave", t.Pos, 1.5f, p.Team);
            }
        }
        else if (p.Vel.LengthSquared() < 0.25f && (standTick -= dt) <= 0)
        {
            standTick = 0.5f;
            foreach (var s in Squads)
                if (s.Team == p.Team && s.Alive > 0 && Vector2.Distance(s.Center, p.Pos) < InspireReach + s.Radius) AddTimed(s, Presence_("held"), 1);
        }
    }
}
