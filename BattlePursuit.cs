using Microsoft.Xna.Framework;

namespace Ironfield;

/// Your army runs down a routing enemy: every company once the field is won, and before that a company charging a
/// company that has broken.
public partial class Battle
{
    /// A pursuer runs this much faster than his usual pace, so a man on foot can catch one who is running away (1.15).
    const float PursuitPace = 1.6f;

    bool Chases(Squad s) => s.Team == 0 && !Options.Duel && s.Works == null
        && (Winner == 0 || s.Order == Order.Charge && s.Target is { Alive: > 0 } t && Broke(t));

    /// After the man he is chasing, unless an unbroken foe is close enough to deal with first. True if he is chasing.
    bool Pursuit(Unit u, Unit? enemy, float d)
    {
        if (enemy != null && d < (Winner == 0 ? 6 : 12)) return false;
        // He keeps after the same man until that one falls, gets away or rallies: no search of the field every thought.
        if (u.Quarry is not { Active: true, Routing: true }) u.Quarry = NearestRunner(u);
        if (u.Quarry is not { } q) return false;
        var to = q.Pos - u.Pos;
        float far = to.Length();
        u.EnemyDist = far;
        u.Couched = false;
        float reach = u.Mounted ? MathF.Min(u.Type.Reach, MountedMeleeReach) + 0.7f : ReachOf(u);
        if (far <= reach && u.Cooldown <= 0) { u.Target = q; StartSwing(u, q); }
        var way = Via(u, q.Pos) - u.Pos;
        way /= MathF.Max(0.01f, way.Length());
        if (u.Mounted) Ride(u, u.Pos + way * 10, u.Horse!.Gallop, q.Pos);
        else
        {
            u.Face(to);
            u.Wish = far > reach * 0.8f ? way * MathF.Max(u.Type.Speed, q.Type.Speed) * PursuitPace : Vector2.Zero; // a heavy man still gains on a light one
        }
        return true;
    }

    Unit? NearestRunner(Unit u)
    {
        Unit? best = null;
        float bd = float.MaxValue;
        foreach (var o in Units)
        {
            if (o.Team == u.Team || !o.Active || !o.Routing) continue;
            float d = Vector2.DistanceSquared(o.Pos, u.Pos);
            if (d < bd) (best, bd) = (o, d);
        }
        return best;
    }
}
