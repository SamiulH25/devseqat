using Microsoft.Xna.Framework;

namespace Ironfield;

/// Battle: the distance a man on foot keeps in a melee. In reach of a foe he holds his ground against the friends behind him
/// (`HoldsGround`, read in Separate), who queue instead of walking into his back (`Queue`, in Move); his attack step never
/// carries him inside his fighting distance (`AttackStep`), and a man pressed too close backs off between blows (`KeepDistance`).
/// None of it against beasts and giants (`Unit.NearBeast`): men must crowd in on those.
public sealed partial class Battle
{
    /// Fighting distance and the least he puts up with, as shares of his reach. Long weapons (past LongReach) close in more,
    /// so the second rank's points reach over the first.
    public const float FightShare = 0.85f, CrowdShare = 0.7f, LongReach = 2.2f, LongFight = 0.65f, LongCrowd = 0.5f;
    float FightDist(Unit u) => ReachOf(u) is var r && r > LongReach ? r * LongFight : r * FightShare;
    float CrowdDist(Unit u) => ReachOf(u) is var r && r > LongReach ? r * LongCrowd : r * CrowdShare;
    /// How much harder a man at blows is for a friend to shove, and how far off his slot a ranked man may back.
    const float HoldWeight = 20, GiveSlot = 0.5f;
    readonly List<Unit> nearQueue = new(32);

    /// In reach of a foe on foot: he stands where he is, and the men behind give way.
    bool HoldsGround(Unit u) => Wall == null && !u.NearBeast && !u.Type.Wild && !u.Mounted && !u.Routing && u.EnemyDist <= ReachOf(u);

    /// The step into a blow (metres a second, fading over LungeTimer): only as far as his fighting distance.
    float AttackStep(Unit u)
    {
        if (u.NearBeast || u.Type.Wild || u.Type.Look.Beast) return 2.4f;
        if (u.Target is not { Active: true } t) return 0;
        float cap = u.Swing == AttackDir.Thrust || t.Action == UnitAction.Stagger ? 3.4f : 2.6f;
        float spare = Vector2.Distance(u.Pos, t.Pos) - FightDist(u);
        return Math.Clamp(spare / 0.05f, 0, cap);
    }

    /// Between blows a man keeps his fighting distance: pressed too close he steps back, guard toward his foe; one at the
    /// very end of his reach steps in. A ranked man steps no farther off his place than half a metre. Not from horse, beasts or the broken, nor in a siege's press.
    void KeepDistance(Unit u, Unit enemy, float d, bool ranked)
    {
        if (Wall != null || u.Action != UnitAction.None || u.Type.Wild || u.Type.Look.Beast || enemy.Mounted || enemy.Type.Wild || enemy.Routing) return;
        bool back = d < CrowdDist(u);
        if (!back && d <= FightDist(u) + 0.1f || d < 1e-3f) return;
        var away = (u.Pos - enemy.Pos) / (back ? d : -d);
        if (ranked && Vector2.DistanceSquared(u.Pos, u.Slot) > GiveSlot * GiveSlot && Vector2.Dot(away, u.Slot - u.Pos) < 0) return;
        u.Wish = away * u.Type.Speed * 0.5f;
        u.Face(enemy.Pos - u.Pos);
    }

    /// A man going forward (or back) with a friend at a stand right in his way waits behind him; one out of any ranks goes
    /// round to the side he leans to, if there is room.
    Vector2 Queue(Unit u, Vector2 wish)
    {
        float l = wish.Length();
        if (Wall != null || l < 0.1f || u.EnemyDist > 8 || u.NearBeast || u.Type.Wild || u.Type.Look.Beast || u.Type.Huge || u.Squad is not { } s || u.Ring != null || FightsInRanks(u, s)) return wish; // ranked men keep their files
        var dir = wish / l;
        if (!Barred(u, dir)) return wish;
        if (Vector2.Dot(dir, u.Dir) < 0) return Vector2.Zero;
        var side = new Vector2(-dir.Y, dir.X) * ((u.Index & 1) == 0 ? 1 : -1);
        return (Barred(u, side) ? -side : side) * l * 0.7f;
    }

    /// A friend standing at blows within a pace along `dir`.
    bool Barred(Unit u, Vector2 dir)
    {
        foreach (var o in Near(u.Pos, 1, nearQueue))
        {
            if (o == u || o.Team != u.Team || o.Mounted || o.Routing || o.IsPlayer || !HoldsGround(o)) continue;
            var to = o.Pos - u.Pos;
            float d2 = to.LengthSquared();
            if (d2 < 0.81f && d2 > 1e-4f && Vector2.Dot(to, dir) > 0.8f * MathF.Sqrt(d2)) return true;
        }
        return false;
    }
}
