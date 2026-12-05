using System.Text.Json;
using Microsoft.Xna.Framework;

namespace Ironfield;

/// Roadmap E5: a battle's seed, armies and options plus every tick's input reproduce it exactly.
/// The screen records each battle and keeps the last one; `--replay file` plays it back headless and checks the outcome.
public sealed class Replay
{
    public const int CurrentVersion = 2;
    public int Version = CurrentVersion, Seed;
    /// The battlefield generation it was recorded on (`Terrain.Version`); 0 in replays from before it was kept.
    public int TerrainVersion;
    public ArmySpec Player = null!, Enemy = null!;
    public BattleOptions Options = new();
    /// Where every man stood when the fighting began (after deployment).
    public List<Vector2> Start = new();
    public List<float> StartFacing = new();
    public List<Frame> Frames = new();
    /// The outcome when recorded (to check a playback against).
    public int Winner = -1, Dead;
    public float Time;

    public sealed class Frame
    {
        public float Dt;
        public PlayerInput Input;
        public bool Commanding, Withdraw;
        public List<SquadOrder>? Orders;
        public List<GoalOrder>? Goals;
        /// Companies (by index) that planted stakes this tick.
        public List<int>? Stakes;
        /// Companies folded into others this tick (from, into; Battle.Merge).
        public List<int[]>? Merges;
        /// Reliefs (tired, fresh) and splits (company) started this tick (BattleRelief.cs).
        public List<int[]>? Reliefs;
        public List<int>? Splits;
        /// The horn sounded this tick, and reserve companies called up (team, reserve index, division or -1) (docs/archive/SERGEANTS.md).
        public bool Horn;
        public List<int[]>? CallUps;
        /// Orders given to ships this tick (BattleSail.cs).
        public List<ShipOrder>? ShipOrders;
    }

    public sealed class ShipOrder
    {
        /// Set: a post given, not an order.
        public SeaPost? Post;
        public int Ship, Target = -1;
        public SeaOrder Order;
        public Vector2 Goal;
    }

    /// Changes made in deployment before the first tick: [0, company, division or -1] moves a company to a sergeant or the
    /// captain; [1, team, reserve index, division or -1] calls a reserve company up (docs/archive/SERGEANTS.md SG1);
    /// [2, ship, x cm, y cm, yaw mrad] places one of your ships (BattleHelm.cs).
    public List<int[]>? Setup;

    /// A goal you sent one of your divisions (it then rides to him inside the sim, so it replays exactly).
    public sealed class GoalOrder
    {
        public int Division, Target = -1, Side = 1;
        /// A horn plan, not a goal (docs/archive/SERGEANTS.md SG2).
        public bool Plan;
        public Post Post;
        public Stance Stance;
    }

    /// One of your companies' orders, recorded when it changes.
    public sealed class SquadOrder
    {
        public int Squad, Target = -1, Columns;
        public Order Order;
        public Vector2 Anchor, Front;
        public Formation Formation;
        public bool FireAtWill, Override, Pursue, HoldSpells, Reckless;
        public int CastSpell = -1;
        public Vector2 CastAt;
        public float CastSince;
        public List<OrderStep>? Queue;
        public StandingRule Rule;
        public bool RuleFired;
        /// The spot an engine this company works was told to shoot at (docs/archive/SIEGECRAFT.md A5).
        public Vector2? Mark;
    }

    static readonly JsonSerializerOptions Json = new() { IncludeFields = true };

    public string Serialize() => JsonSerializer.Serialize(this, Json);
    public static Replay Deserialize(string json) => JsonSerializer.Deserialize<Replay>(json, Json) ?? throw new InvalidDataException("empty replay");

    public static string Folder => Path.Combine(Settings.Folder, "replays");

    public void Save(string name)
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllText(Path.Combine(Folder, name + ".json"), Serialize());
    }

    /// Play it back from the start; returns the battle as it ended.
    public Battle Play()
    {
        var b = new Battle(Seed, Player, Enemy, Options);
        if (Setup != null)
            foreach (var x in Setup)
            {
                var into = x[0] != 2 && x[^1] >= 0 ? b.Divisions[x[^1]] : null;
                if (x[0] == 2) b.PlaceShip(b.Vessels[x[1]], new(x[2] / 100f, x[3] / 100f), x[4] / 1000f);
                else if (x[0] == 0) b.Assign(b.Squads[x[1]], into); else b.CallUp(x[1], x[2], into);
            }
        for (int i = 0; i < Start.Count && i < b.Units.Count; i++)
        {
            b.Units[i].Pos = Start[i];
            b.Units[i].Facing = b.Units[i].Heading = StartFacing[i];
        }
        foreach (var f in Frames)
        {
            // Folds, reliefs and splits first: the orders recorded on the same tick already see the companies they made.
            if (f.Merges != null) foreach (var m in f.Merges) b.ReplayMerge(m[0], m[1], m.Length > 2 ? m[2] : 0);
            if (f.Reliefs != null) foreach (var m in f.Reliefs) b.ReplayRelief(m[0], m[1]);
            if (f.Splits != null) foreach (int i in f.Splits) b.ReplaySplit(i);
            if (f.Orders != null)
                foreach (var o in f.Orders)
                {
                    var s = b.Squads[o.Squad];
                    s.Order = o.Order; s.Anchor = o.Anchor; s.Front = o.Front; s.Columns = o.Columns; s.Formation = o.Formation; s.FireAtWill = o.FireAtWill; s.Override = o.Override; s.Pursue = o.Pursue; s.Reckless = o.Reckless;
                    s.HoldSpells = o.HoldSpells; s.CastSpell = o.CastSpell; s.CastAt = o.CastAt; s.CastSince = o.CastSince;
                    s.Target = o.Target >= 0 ? b.Squads[o.Target] : null;
                    s.Queue.Clear();
                    if (o.Queue != null) s.Queue.AddRange(o.Queue);
                    s.Rule = o.Rule; s.RuleFired = o.RuleFired;
                    if (s.Works != null) s.Works.Mark = o.Mark;
                }
            if (f.Goals != null)
                foreach (var g in f.Goals)
                {
                    var goal = Goal.Of(g.Post, g.Stance);
                    if (g.Plan) b.SetHornPlan(b.Divisions[g.Division], goal); else b.IssueGoal(b.Divisions[g.Division], goal);
                }
            if (f.CallUps != null) foreach (var c in f.CallUps) b.CallUp(c[0], c[1], c[2] >= 0 ? b.Divisions[c[2]] : null);
            if (f.Horn) b.SoundHorn(0);
            if (f.Stakes != null) foreach (int i in f.Stakes) b.PlantStakes(b.Squads[i]);
            if (f.ShipOrders != null) foreach (var o in f.ShipOrders)
                if (o.Post is { } post) b.PostShip(b.Vessels[o.Ship], post);
                else b.OrderShip(b.Vessels[o.Ship], o.Order, o.Target >= 0 ? b.Vessels[o.Target] : null, o.Goal);
            b.Input = f.Input;
            b.Commanding = f.Commanding;
            if (f.Withdraw) b.Withdraw();
            b.Update(f.Dt);
        }
        return b;
    }

    /// Does a playback end as the recording did?
    public bool Matches(Battle b) => b.Winner == Winner && MathF.Abs(b.Time - Time) < 1e-3f && b.Units.Count(u => u.Dead) == Dead;

    /// `--replay file`: play a saved battle headless and report whether it reproduces.
    public static void Run(string path)
    {
        var r = Deserialize(File.ReadAllText(path));
        if (r.TerrainVersion != Terrain.Version)
        {
            Console.WriteLine($"replay {Path.GetFileName(path)} was recorded on older ground (version {r.TerrainVersion}, now {Terrain.Version}): it cannot be played back");
            return;
        }
        var b = r.Play();
        Console.WriteLine($"replay {Path.GetFileName(path)}: {r.Frames.Count} ticks, winner {b.Winner} after {b.Time:0.0}s, {b.Units.Count(u => u.Dead)} dead");
        Console.WriteLine(r.Matches(b) ? "replay matches the recording" : $"REPLAY DIVERGED: recorded winner {r.Winner} after {r.Time:0.0}s, {r.Dead} dead");
    }
}

public sealed partial class Battle
{
    /// When set, every Update is recorded into it (the screen sets it for each battle).
    public Replay? Recording;
    readonly Dictionary<int, string> lastOrders = new();
    bool withdrawRequested;

    public void StartRecording(int seed)
    {
        Recording = new Replay { Seed = seed, TerrainVersion = Terrain.Version, Player = Armies[0]!, Enemy = Armies[1]!, Options = Options };
    }

    void RecordFrame(float dt)
    {
        var r = Recording!;
        if (r.Frames.Count == 0)
        {
            r.Start = Units.Select(u => u.Pos).ToList();
            r.StartFacing = Units.Select(u => u.Facing).ToList();
        }
        var f = new Replay.Frame { Dt = dt, Input = Input, Commanding = Commanding, Withdraw = withdrawRequested, Goals = goalRecords, Stakes = stakeRecords, Merges = mergeRecords?.Select(m => m.Count > 0 ? new[] { m.From, m.Into, m.Count } : new[] { m.From, m.Into }).ToList() };
        mergeRecords = null;
        f.ShipOrders = shipRecords;
        shipRecords = null;
        f.Reliefs = reliefRecords?.Select(m => new[] { m.Tired, m.Fresh }).ToList();
        f.Splits = splitRecords;
        f.Horn = hornRecorded;
        f.CallUps = callUpRecords;
        hornRecorded = false;
        callUpRecords = null;
        reliefRecords = null;
        splitRecords = null;
        goalRecords = null;
        stakeRecords = null;
        withdrawRequested = false;
        for (int i = 0; i < Squads.Count; i++)
        {
            var s = Squads[i];
            if (s.Team != 0 || s.AiControlled || Options.AutoPlayer) continue;
            int target = s.Target != null ? Squads.IndexOf(s.Target) : -1;
            string sig = $"{s.Order}|{target}|{s.Anchor.X:R},{s.Anchor.Y:R}|{s.Front.X:R},{s.Front.Y:R}|{s.Columns}|{s.Formation}|{s.FireAtWill}|{s.Override}|{s.Pursue}|{s.Reckless}|{s.HoldSpells}|{s.CastSpell}|{s.CastAt.X:R},{s.CastAt.Y:R}|{s.CastSince:R}|{s.Rule}|{s.RuleFired}|{string.Join(";", s.Queue)}|{s.Works?.Mark?.X:R},{s.Works?.Mark?.Y:R}";
            if (lastOrders.TryGetValue(i, out var last) && last == sig) continue;
            lastOrders[i] = sig;
            (f.Orders ??= new()).Add(new Replay.SquadOrder
            {
                Squad = i, Target = target, Order = s.Order, Anchor = s.Anchor, Front = s.Front, Columns = s.Columns, Formation = s.Formation, FireAtWill = s.FireAtWill, Override = s.Override, Pursue = s.Pursue, Reckless = s.Reckless,
                HoldSpells = s.HoldSpells, CastSpell = s.CastSpell, CastAt = s.CastAt, CastSince = s.CastSince,
                Queue = s.Queue.Count > 0 ? s.Queue.ToList() : null, Rule = s.Rule, RuleFired = s.RuleFired, Mark = s.Works?.Mark,
            });
        }
        r.Frames.Add(f);
    }

    /// Close the recording with the outcome so far.
    public Replay? FinishRecording()
    {
        if (Recording == null) return null;
        Recording.Winner = Winner;
        Recording.Time = Time;
        Recording.Dead = Units.Count(u => u.Dead);
        return Recording;
    }
}
