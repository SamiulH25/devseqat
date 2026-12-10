using Microsoft.Xna.Framework;

namespace Ironfield;

/// Battle: the duel lock. A front-rank man who meets a foe on foot locks onto him and fights him with the duelling brain
/// (DuelThink) until something real lets him go: the foe falls, runs or rides off, the two are parted, he is drawn too far
/// from his place, his company is pulled out, or its own tactic moves him (BattleTactics.cs: rotation, wrap, re-form, regroup). While locked, the general's and the officer's orders wait on his company and
/// take him when he is free; the ranks behind keep fighting from their places. No dice: replays stay exact.
public sealed partial class Battle
{
    /// How many may lock onto one man of the line (the captain, heroes and leaders keep the ring's own cap, BattleRing.cs).
    public const int LockCap = 2;
    /// Parted this far (m) for `LockApart` seconds, the lock breaks; drawn this far from his place, a man of the line lets go.
    public const float LockGap = 6, LockApart = 1.5f, LockLeash = 8;
    /// The least time a lock holds before he may turn to another foe winding up at him.
    const float LockHold = 1;

    /// He may lock: foot, not shooting, a man of the line's front (or out of a broken company), a foe in reach who is a man.
    bool MayLock(Unit u, Squad s, Unit? foe, float d)
    {
        if (foe == null || !foe.Active || foe.Routing || foe.Mounted || foe.Type.Look.Beast || foe.Type.Huge || foe.Type.Flying) return false;
        if (u.Mounted || u.Ammo > 0 || u.Type.Look.Beast || u.Type.Huge || u.Type.Wild || s.Works != null || s.BreakOffUntil > Time) return false;
        if (d > ReachOf(u) + 0.6f) return false;
        bool front = u.Rank == 0 || u.Rank == 1 && ReachOf(u) > LongReach;
        if (Ranked(s) && !s.Broken && !front) return false; // the ranks behind wait their turn (BattleRanks.cs)
        if (OuterFile(u, s)) return false; // going round the foe's end with his file (BattleTactics.Wrap)
        if (TooFarFromPlace(u, s)) return false; // or KeepLock lets go at once, and lock and release take turns every tick
        return MayTake(foe);
    }

    /// A man of a standing line drawn too far from his place to keep a duel.
    bool TooFarFromPlace(Unit u, Squad s) => Ranked(s) && !s.Broken && !s.Chasing && Vector2.Distance(u.Pos, u.Slot) > LockLeash;

    /// How many may be locked onto him: the ring's cap round a captain, hero or leader, else `LockCap`.
    int LockLimit(Unit foe) => foe.IsPlayer || foe.IsLeader || foe.Hero ? RingCap(foe) : LockCap;

    /// How many are locked onto him now.
    int Lockers(Unit foe)
    {
        int n = 0;
        if (foe.AsFoe is { } r) foreach (var o in r.Men) if (o.Duel == foe) n++;
        return n;
    }

    /// Hold the lock, turn it, or let it go. Returns the foe he duels this tick, or null (back to his company's brain).
    Unit? KeepLock(Unit u, Squad s, Unit? near, float nearD)
    {
        var f = u.Duel!;
        float d = Vector2.Distance(u.Pos, f.Pos);
        bool gone = !f.Active || f.Routing || f.Fled || f.Mounted && MathF.Abs(f.Speed) > 3;
        bool pulled = s.BreakOffUntil > Time || TooFarFromPlace(u, s);
        float reach = ReachOf(u);
        if (d > reach + 0.5f) { if (u.DuelApart < 0) u.DuelApart = Time; } else u.DuelApart = -1; // out of his reach since
        float apart = u.DuelApart < 0 ? 0 : Time - u.DuelApart;
        if (gone || pulled || d > LockGap && apart > LockApart) { Unlock(u); return null; }
        if (apart <= LockHold || Time - u.DuelSince <= LockHold) return f;
        // His foe out of reach a while (gone behind his own front rank, or pushed off): he turns to a man winding up at him,
        // else to the nearest in reach, if that man is not already taken by enough.
        var t = Threat(u) ?? (near != null && near != f && nearD <= reach + 0.3f ? near : null);
        if (t != null && t != f && MayTake(t)) { Lock(u, t); return t; }
        return f;
    }

    bool MayTake(Unit t) => t.Active && !t.Routing && !t.Mounted && !t.Type.Look.Beast && !t.Type.Huge && Lockers(t) < LockLimit(t);

    void Lock(Unit u, Unit foe)
    {
        u.Duel = foe;
        u.DuelSince = Time;
        u.DuelApart = -1;
        JoinRing(u, foe);
    }

    void Unlock(Unit u)
    {
        u.Duel = null;
        u.DuelApart = -1;
        LeaveRing(u);
    }

    /// His file is bent forward round the foe's end (Squad.Bend): he follows it, not a duel.
    static bool OuterFile(Unit u, Squad s) => s.Bend > 0 && MathF.Abs(Vector2.Dot(u.Slot - s.Anchor, new Vector2(-s.Front.Y, s.Front.X))) > s.BendFrom;

    /// A company's tactic moves all its men (re-form, regroup): every duel in it ends.
    void UnlockAll(Squad s) { foreach (var u in s.Units) if (u.Duel != null) Unlock(u); }

    readonly List<Unit> lockNear = new(16);

    /// The foe whose blow at him lands first (a windup aimed at him within 3.5 m), or null.
    Unit? Threat(Unit u)
    {
        Unit? threat = null;
        foreach (var o in Near(u.Pos, 3.5f, lockNear))
            if (o.Team != u.Team && o.Active && !o.Routing && o.Action == UnitAction.Windup && o.Target == u && (threat == null || o.ActionTimer < threat.ActionTimer)) threat = o;
        return threat;
    }

    /// Away from other foes at his side or behind him (not the one he duels, nor the line in front with him): the way to step
    /// so they come round in front of him; zero when none.
    Vector2 Crowd(Unit u, Unit foe)
    {
        var away = Vector2.Zero;
        var ahead = foe.Pos - u.Pos;
        if (ahead.LengthSquared() > 1e-4f) ahead.Normalize();
        foreach (var o in Near(u.Pos, 3f, lockNear))
        {
            if (o == foe || o.Team == u.Team || !o.Active || o.Routing) continue;
            var a = u.Pos - o.Pos;
            float l = a.Length();
            if (l < 0.01f || Vector2.Dot(-a / l, ahead) > 0.5f) continue; // in front with his foe: not a flanker
            away += a / (l * l);
        }
        return away;
    }
}
