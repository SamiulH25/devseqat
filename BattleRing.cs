using Microsoft.Xna.Framework;

namespace Ironfield;

/// The men round one lone foe: a few attackers (`Unit.RingTier` 0) at their fighting distance, the next waiting in a ring, the
/// rest in rings beyond (tier 1 and up). Places are angles in the world, not round his facing, and a man keeps his.
public sealed class Ring
{
    public Unit Foe = null!;
    public readonly List<Unit> Men = new();
}

/// Battle: the ring. DuelThink (BattleDuelAI.cs) joins a man to the ring of the foe he faces; ten times a second the ring deals its
/// places and its turns to strike. Only attackers strike, save a man the foe himself comes at. All of it is sim state
/// taken in the order of `Units`, so replays stay exact.
public sealed partial class Battle
{
    /// Places at the foe's side, the first ring's distance, the gap between rings, and the room a man has in one.
    const int RingInner = 6;
    const float RingDist = 3.5f, RingGap = 1.8f, RingRoom = 1.1f;
    /// Blows an attacker strikes before he lets another in, and how long he then waits for his next turn.
    const int RingTurn = 2;
    const float RingPause = 2.5f;
    readonly List<Ring> rings = new();

    /// How many may be mid-blow at one man at once: 2 / 3 / 4 at you by difficulty, 3 at anyone else.
    internal int RingSwings(Unit foe) => !foe.IsPlayer ? 3 : Options.EnemyDamage < 0.9f ? 2 : Options.EnemyDamage > 1.1f ? 4 : 3;

    /// How many stand at his side to strike: two more than may strike at once, since each takes a breath between blows.
    int RingCap(Unit foe) => Math.Min(RingInner, RingSwings(foe) + 2);

    /// May one more of them swing now: fewer than the limit are mid-blow.
    bool MaySwing(Ring r)
    {
        int n = 0;
        foreach (var o in r.Men) if (o.Action is UnitAction.Windup or UnitAction.Active) n++;
        return n < RingSwings(r.Foe);
    }

    static float RingRadius(int tier) => RingDist + (tier - 1) * RingGap;
    static int RingPlaces(int tier) => tier == 0 ? RingInner : (int)(MathHelper.TwoPi * RingRadius(tier) / RingRoom);
    static float RingAngle(Unit u) => MathHelper.TwoPi * u.RingPlace / RingPlaces(u.RingTier);
    static float AngleFrom(Unit foe, Unit u) => MathF.Atan2(u.Pos.Y - foe.Pos.Y, u.Pos.X - foe.Pos.X);

    void JoinRing(Unit u, Unit foe)
    {
        u.RingSeen = tick;
        if (u.Ring?.Foe == foe) return;
        LeaveRing(u);
        Ring? ring = null;
        foreach (var r in rings) if (r.Foe == foe) ring = r;
        if (ring == null) rings.Add(ring = new Ring { Foe = foe });
        u.Ring = ring;
        u.RingTier = 1;
        u.RingPlace = -1;
        u.RingBlows = 0;
        ring.Men.Add(u);
    }

    static void LeaveRing(Unit u)
    {
        u.Ring?.Men.Remove(u);
        u.Ring = null;
    }

    /// Ten times a second: drop the fallen and those gone elsewhere, pass the turn to strike on, and deal places.
    void UpdateRings()
    {
        if (tick % 6 != 0) return;
        for (int i = rings.Count - 1; i >= 0; i--)
        {
            var r = rings[i];
            for (int k = r.Men.Count - 1; k >= 0; k--)
            {
                var u = r.Men[k];
                bool gone = u.Action is UnitAction.None or UnitAction.Block && tick - u.RingSeen > 12; // mid-swing he does not think
                if (!u.Active || u.Routing || gone || !r.Foe.Active || r.Foe.Routing) { u.Ring = null; r.Men.RemoveAt(k); }
            }
            if (r.Men.Count == 0) { rings.RemoveAt(i); continue; }
            r.Men.Sort((a, b) =>
            {
                int c = Vector2.DistanceSquared(a.Pos, r.Foe.Pos).CompareTo(Vector2.DistanceSquared(b.Pos, r.Foe.Pos));
                return c != 0 ? c : a.Index.CompareTo(b.Index);
            });
            PassTurns(r);
            DealPlaces(r);
        }
    }

    /// An attacker who has struck his blows, is staggered or has been left behind falls back; the nearest rested man takes his
    /// turn, one the foe has his back to first.
    void PassTurns(Ring r)
    {
        int cap = RingCap(r.Foe), on = 0;
        bool others = r.Men.Count > cap;
        foreach (var u in r.Men)
        {
            if (u.RingTier != 0) continue;
            bool mid = u.Action is UnitAction.Windup or UnitAction.Active or UnitAction.Recover;
            bool spent = others && !mid && (u.RingBlows >= RingTurn || u.Action == UnitAction.Stagger || Vector2.Distance(u.Pos, r.Foe.Pos) > RingDist + 2);
            if (spent || on >= cap)
            {
                u.RingTier = 1;
                u.RingPlace = -1;
                u.RingBlows = 0;
                u.RingRest = Time + RingPause;
            }
            else on++;
        }
        while (on < cap)
        {
            Unit? best = null;
            float bs = float.MaxValue;
            foreach (var u in r.Men)
            {
                if (u.RingTier == 0 || u.Action == UnitAction.Stagger) continue;
                float d = Vector2.Distance(u.Pos, r.Foe.Pos);
                bool behind = Vector2.Dot(u.Pos - r.Foe.Pos, r.Foe.Dir) < -0.25f * d;
                float score = d - (behind ? 1.5f : 0) + (Time < u.RingRest ? 10 : 0);
                if (score < bs) { bs = score; best = u; }
            }
            if (best == null) break;
            best.RingTier = 0;
            best.RingPlace = -1;
            best.RingBlows = 0;
            on++;
        }
    }

    /// Men keep their places; a man without one takes the nearest free in the innermost ring with room, and a place come
    /// free in an inner ring draws in the nearest man from the rings outside it.
    static void DealPlaces(Ring r)
    {
        int tier = 1;
        Span<bool> inner = stackalloc bool[RingInner];
        foreach (var u in r.Men) if (u.RingTier == 0 && u.RingPlace >= 0) inner[u.RingPlace] = true;
        foreach (var u in r.Men) if (u.RingTier == 0 && u.RingPlace < 0) u.RingPlace = TakePlace(inner, AngleFrom(r.Foe, u));
        int left = r.Men.Count(u => u.RingTier > 0);
        while (left > 0 && tier < 64)
        {
            int n = RingPlaces(tier), want = Math.Min(n, left), have = 0;
            var taken = new bool[n];
            foreach (var u in r.Men) if (u.RingTier == tier && u.RingPlace >= 0) { taken[u.RingPlace] = true; have++; }
            foreach (var u in r.Men) // nearest first
            {
                if (have >= want) break;
                if (u.RingTier < tier || u.RingTier == tier && u.RingPlace >= 0) continue;
                u.RingTier = tier;
                u.RingPlace = TakePlace(taken, AngleFrom(r.Foe, u));
                have++;
            }
            foreach (var u in r.Men) if (u.RingTier == tier && u.RingPlace < 0) u.RingTier = tier + 1; // full: the ring beyond
            left -= have;
            tier++;
        }
    }

    /// The free place nearest an angle.
    static int TakePlace(Span<bool> taken, float angle)
    {
        int n = taken.Length, best = 0;
        float bd = float.MaxValue;
        for (int k = 0; k < n; k++)
        {
            float d = MathF.Abs(MathHelper.WrapAngle(MathHelper.TwoPi * k / n - angle));
            if (!taken[k] && d < bd) { bd = d; best = k; }
        }
        taken[best] = true;
        return best;
    }

    /// The next step to his place: round the foe at his ring's distance, never across him.
    Vector2 RingStep(Unit u, Unit foe, float radius)
    {
        float at = AngleFrom(foe, u), off = u.RingPlace < 0 ? 0 : MathHelper.WrapAngle(RingAngle(u) - at);
        float a = at + Math.Clamp(off, -0.45f, 0.45f);
        return foe.Pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * radius;
    }

    /// A man waiting his turn: to his place at an easy pace, guard toward the foe. He strikes only if the foe comes at him.
    void WaitInRing(Unit u, Unit foe, float d, float reach)
    {
        bool guard = u.Action == UnitAction.Block;
        float radius = RingRadius(u.RingTier);
        if (!guard && MaySwing(u.Ring!) && d <= reach && u.Cooldown <= 0 && d < radius - 0.8f && Vector2.Dot(u.Pos - foe.Pos, foe.Dir) > 0.7f * d && Vector2.Dot(foe.Vel, u.Pos - foe.Pos) > 0.5f * d)
        {
            StartSwing(u, foe, SmartSwingDir(u, foe));
            return;
        }
        var to = Via(u, RingStep(u, foe, radius)) - u.Pos;
        float l = to.Length();
        if (l < 0.25f) return;
        u.Wish = to / l * u.Type.Speed * (guard ? 0.42f : l > 3 ? 1 : l > 1 ? 0.85f : 0.5f);
    }
}
