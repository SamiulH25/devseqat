using Microsoft.Xna.Framework;

namespace Ironfield;

/// Fire, shot and sinking at sea (docs/post-demo/NAVAL.md NV2).
public partial class Battle
{
    public const float SinkTime = 20, PotRange = 40, MountRange = 90;

    void Burning(float dt)
    {
        foreach (var v in Vessels)
        {
            if (!v.Afloat) continue;
            if (v.Sinking > 0) { Founder(v, dt); continue; }
            v.PotReady -= dt;
            if (v.Order == SeaOrder.Burn && v.Pots > 0 && v.PotReady <= 0 && v.Crew > 1 && v.Target is { Afloat: true } foe && Vector2.Distance(v.Pos, foe.Pos) < PotRange)
            {
                v.Pots--;
                v.PotReady = 6;
                if (rng.NextSingle() < 0.65f * (1 - Weather.Rain * 0.7f)) foe.Fire = MathF.Min(1, foe.Fire + 0.35f);
            }
            if (v.Fire <= 0) continue;
            // the sailors fight it by themselves, slower with a fight on their deck; rain helps
            float fought = 0.045f * v.CrewShare * (v.Blood > 0 ? 0.5f : 1) + Weather.Rain * 0.03f;
            v.Fire = MathHelper.Clamp(v.Fire + (0.025f + 0.03f * v.Fire - fought) * dt, 0, 1);
            v.Crew = MathF.Max(0, v.Crew - v.Fire * 0.25f * dt);
            Hurt(v, 22 * v.Fire * dt, SeaWay.Burn);
            if (v.Fire < 0.35f) continue;
            foreach (var p in Planks)
                if (!p.Broken && (p.A == v || p.B == v) && (p.A == v ? p.B : p.A) is var next) next.Fire = MathF.Min(1, next.Fire + 0.04f * dt);
        }
    }

    void Founder(Vessel v, float dt)
    {
        if (v.Sunk) return;
        v.Sinking += dt;
        v.DeckY = v.Def.Deck * (1 - MathF.Min(1, v.Sinking / SinkTime));
        if (v.Sinking < SinkTime) return;
        v.Sunk = true;
        v.Speed = 0;
        Unlash(v);
        foreach (var u in Units)
            if (u.Active && u.Vessel == v) LoseOverboard(u);
    }

    /// Whether a shot from `from` comes in over her stern and runs the length of her.
    static bool Rakes(Vector2 from, Vessel v) => Vector2.Dot(Unit1(from - v.Pos), v.Forward) < -0.85f;

    /// The engines mounted on a hull, worked by her sailors.
    void Shooting(float dt)
    {
        foreach (var v in Vessels)
        {
            v.Blood = MathF.Max(0, v.Blood - dt);
            if (!v.Afloat || v.Sinking > 0 || v.Def.Engines == 0 || v.Order == SeaOrder.Flee || v.Crew < 2) continue;
            if ((v.EngineReady -= dt * v.Def.Engines * v.CrewShare) > 0) continue;
            Vessel? mark = null;
            float best = MountRange;
            foreach (var o in Vessels)
                if (o.Team != v.Team && o.Afloat && !o.Struck && o.Sinking <= 0 && Vector2.Distance(o.Pos, v.Pos) is var d && d < best) (mark, best) = (o, d);
            if (mark == null) { v.EngineReady = 1; continue; }
            v.EngineReady = 7;
            if (rng.NextSingle() > 0.8f - best / 200) continue;
            Hurt(mark, Rakes(v.Pos, mark) ? 130 : 65, SeaWay.Shoot);
            var aboard = Units.Where(u => u.Active && u.Vessel == mark && !u.IsPlayer).ToList();
            if (aboard.Count > 0 && rng.NextSingle() < 0.5f) FellDead(aboard[rng.Next(aboard.Count)]);
        }
    }

    /// Arrows into a ship find her sailors too, and rake her from astern.
    void ShotAtSea(Unit shooter, Unit mark)
    {
        if (mark.Vessel is not { } v || v == shooter.Vessel || v.Team == shooter.Team) return;
        bool rake = Rakes(shooter.Pos, v);
        v.Crew = MathF.Max(0, v.Crew - (rake ? 0.1f : 0.04f));
        if (rake) mark.Morale -= 1;
    }

    /// What a man's ship does to his heart, points a second.
    float SeaMorale(Unit u)
    {
        var v = u.Vessel!;
        return (v.Sinking > 0 ? -4 : 0) - (v.Fire > 0.15f ? 2.5f * v.Fire : 0) - (v.Hp < v.Def.Hp * 0.35f ? 0.7f : 0);
    }
}
