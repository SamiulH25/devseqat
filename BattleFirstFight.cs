using Microsoft.Xna.Framework;

namespace Ironfield;

/// A new player's first fight (docs/pre-demo/FIRST_HOUR.md): a small battle run as a string of lessons, each done by doing it.
/// Headless: it stages the foes, says what is asked and how far along it is, and never moves on by a timer, so nobody is
/// taught something they have not done. It drives a battle with `BattleOptions.Lesson` set (no enemy general, no end) until
/// the last lesson, which is the fight itself. The screen draws it (BattleScreen.FirstFight.cs).
public sealed class FirstFight
{
    public enum Step { Walk, Strike, Block, Follow, Hold, Command, Charge, Win, Done }

    public const int Lessons = 8, Guards = 2;
    public const float RingRadius = 3.5f, LineRadius = 11;
    /// How long a finished lesson shows its tick before the next one is given.
    public const float Beat = 1.1f;

    public readonly Battle B;
    public Step At { get; private set; } = Step.Walk;
    /// The lesson is done and its tick is showing (battle time it was done; under 0 while it is still asked).
    public float DoneAt { get; private set; } = -1;
    /// The spot the lesson is about, if it has one, and how wide.
    public Vector2? Mark { get; private set; }
    public float MarkRadius { get; private set; } = RingRadius;
    /// The foes the lesson is about.
    public Squad? Foe { get; private set; }
    /// Alden pulled you up this long ago (battle time; -100 never).
    public float RaisedAt { get; private set; } = -100;

    readonly UnitType foeType;
    readonly int warband;
    int blocksBefore;
    float spawnAt = -1;

    /// The spot you begin at; your companies are drawn up behind it.
    public static readonly Vector2 Start = new(0, -42);

    public FirstFight(Battle b, string foeTroop, int warbandMen)
    {
        B = b;
        foeType = Troops.Get(foeTroop);
        warband = warbandMen;
        b.Player.Pos = Start;
        foreach (var s in b.Commanded) { s.HoldInPlace(); s.Anchor = new Vector2(s.Anchor.X, s.Anchor.Y - 3); b.SnapSquad(s); }
        Mark = Start + new Vector2(0, 11);
    }

    /// The options a first fight is fought with: on foot, soft blows, no general and no end until the lessons allow it.
    public static BattleOptions Prepare(BattleOptions o)
    {
        o.Lesson = true;
        o.Leaderless = true;
        o.PlayerOnFoot = true;
        o.EnemyDamage = 0.4f;
        o.Scouted = true;
        o.Tide = 0;
        // Every lesson is for a hand weapon: a captain who bears a bow or a lance borrows the plain sword for the morning.
        if (o.PlayerType is null or { Ammo: > 0 } or { ThrustOnly: true }) { o.PlayerType = UnitType.Captain; o.PlayerSide = null; }
        return o;
    }

    /// How far along the lesson is: done and wanted (wanted 1: no count to show).
    public (int Got, int Of) Progress => At switch
    {
        Step.Block => (Math.Min(Guards, Blocked), Guards),
        Step.Win when Foe is { StartCount: > 0 } f => (f.Units.Count(u => !u.Active || u.Routing), f.StartCount),
        _ => (DoneAt >= 0 ? 1 : 0, 1),
    };

    int Blocked => B.Blocks + B.Parries - blocksBefore;

    /// One tick, after the battle's own.
    public void Update()
    {
        Spare();
        if (At == Step.Done) return;
        if (DoneAt >= 0) { if (B.Time - DoneAt >= Beat) Next(); return; }
        if (At is Step.Strike or Step.Block) Stage();
        if (Met()) { DoneAt = B.Time; Mark = null; }
    }

    /// Nobody is lost while learning: a captain near falling is pulled back up, and the men sent at you keep their nerve.
    void Spare()
    {
        var p = B.Player;
        if (p.Active && p.Hp < p.Type.MaxHp * 0.5f) { p.Hp = p.Type.MaxHp * 0.8f; p.Stamina = 100; RaisedAt = B.Time; }
        if (At is Step.Strike or Step.Block && Foe != null) foreach (var u in Foe.Units) if (u.Active) u.Morale = 100;
        if (At < Step.Charge) foreach (var u in B.Units) if (u.Team == 0 && u.Active) u.Morale = MathF.Max(u.Morale, 70);
    }

    bool Met() => At switch
    {
        Step.Walk => Mark is Vector2 m && Vector2.Distance(B.Player.Pos, m) < RingRadius,
        Step.Strike => Foe != null && !Foe.Units.Any(u => u.Active),
        Step.Block => Blocked >= Guards,
        Step.Follow => B.Commanded.Any(s => s.Alive > 0 && s.Order == Order.Follow),
        Step.Hold or Step.Command => Mark is Vector2 m && Posted(m),
        Step.Charge => B.Commanded.Any(s => s.Alive > 0 && s.Order == Order.Charge),
        Step.Win => Foe == null || !Foe.Units.Any(u => u.Active && !u.Routing),
        _ => false,
    };

    /// A company drawn up on the mark, or several side by side with their middle on it.
    bool Posted(Vector2 m)
    {
        var held = B.Commanded.Where(s => s.Alive > 0 && s.Order == Order.Hold).Select(s => s.Anchor).ToList();
        return held.Any(a => Vector2.Distance(a, m) < LineRadius)
            || held.Count > 0 && Vector2.Distance(held.Aggregate((a, b) => a + b) / held.Count, m) < LineRadius;
    }

    /// Keep a man to fight in front of you: one to strike down, then one at a time to block.
    void Stage()
    {
        if (Foe != null && Foe.Units.Any(u => u.Active)) return;
        if (At == Step.Strike && Foe != null) return; // he is down: the lesson is met
        if (spawnAt < 0) { spawnAt = B.Time + (Foe == null ? 0 : 0.8f); if (Foe != null) return; }
        if (B.Time < spawnAt) return;
        spawnAt = -1;
        var p = B.Player;
        Foe = B.AddSquad(1, foeType, 1, p.Pos + new Vector2(0, At == Step.Strike ? 10 : 12), 1, -Vector2.UnitY);
        Foe.Order = Order.Charge;
    }

    void Next()
    {
        DoneAt = -1;
        At++;
        MarkRadius = RingRadius;
        switch (At)
        {
            case Step.Strike: Foe = null; Stage(); break;
            case Step.Block: Foe = null; blocksBefore = B.Blocks + B.Parries; Stage(); break;
            case Step.Follow:
                foreach (var s in B.Commanded) if (s.Order == Order.Follow) s.HoldInPlace(); // the household follows unasked: the lesson is to ask
                Clear();
                break;
            case Step.Hold: Put(B.Player.Pos + new Vector2(0, 16)); break;
            case Step.Command:
            {
                var c = B.Commanded.Where(s => s.Alive > 0).Select(s => s.Anchor).DefaultIfEmpty(B.Player.Pos).First();
                Put(c + new Vector2(c.X > 0 ? -34 : 34, 4));
                break;
            }
            case Step.Charge: Warband(); break;
            case Step.Win: B.Options.Lesson = false; break;
        }
    }

    void Put(Vector2 at) { Mark = new Vector2(Math.Clamp(at.X, -60, 60), Math.Clamp(at.Y, -60, 0)); MarkRadius = LineRadius; }

    /// Whoever was sent to spar with you runs: the next lessons are for your men.
    void Clear()
    {
        if (Foe == null) return;
        foreach (var u in Foe.Units) if (u.Active) u.Fled = true;
        Foe = null;
    }

    /// The band itself, over the rise: shaken men, fewer than yours. They stand until you charge.
    void Warband()
    {
        var c = B.Centroid(0);
        Foe = B.AddSquad(1, foeType, warband, new Vector2(c.X, MathF.Max(c.Y + 50, 24)), Battle.ColumnsFor(warband), -Vector2.UnitY);
        Foe.Order = Order.Hold;
        foreach (var u in Foe.Units) u.Morale = 48;
    }
}
