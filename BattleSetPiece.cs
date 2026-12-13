using System.Text.Json;
using Microsoft.Xna.Framework;

namespace Ironfield;

/// A story fight as data (Data/setpieces/*.json; docs/SETPIECES.md): no deployment, a string of beats, each with a goal, a
/// line, things that happen and what ends it.
public sealed class SetPieceDef
{
    public string Title = "", Won = "";
    public float Hour = 12;
    public int Seed = 1;
    public float[] Start = { 0, 0 };
    public Dictionary<string, float[]> Spots = new();
    public Dictionary<string, SetPieceGroup> Groups = new();
    public List<SetPieceBeat> Beats = new();

    public static SetPieceDef Load(string id)
    {
        string file = Path.Combine("Data", "setpieces", id + ".json");
        string path = new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() }.Select(d => Path.Combine(d, file)).FirstOrDefault(File.Exists)
            ?? throw new FileNotFoundException("set piece not found", file);
        var opts = new JsonSerializerOptions { IncludeFields = true, PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        return JsonSerializer.Deserialize<SetPieceDef>(File.ReadAllText(path), opts)!;
    }

    /// Every name a beat speaks of exists.
    public IEnumerable<string> Validate()
    {
        foreach (var (id, g) in Groups)
        {
            if (!Troops.Has(g.Troop)) yield return $"{id}: no troop {g.Troop}";
            if (!Spots.ContainsKey(g.At)) yield return $"{id}: no spot {g.At}";
        }
        foreach (var b in Beats)
        {
            foreach (var a in b.Do.Concat(b.Choose.SelectMany(c => c.Do)))
            {
                foreach (var g in new[] { a.Spawn, a.Move }) if (g != "" && !Groups.ContainsKey(g)) yield return $"{b.Task}: no group {g}";
                foreach (var s in new[] { a.Fire, a.To }) if (s != "" && !Spots.ContainsKey(s)) yield return $"{b.Task}: no spot {s}";
            }
            foreach (var g in b.Until.Joined.Concat(b.Until.Beaten)) if (!Groups.ContainsKey(g)) yield return $"{b.Task}: no group {g}";
            foreach (var s in b.Choose.Select(c => c.Mark).Append(b.Mark)) if (s != "" && !Spots.ContainsKey(s)) yield return $"{b.Task}: no spot {s}";
        }
    }
}

public sealed class SetPieceGroup
{
    public int Team, Men = 1;
    public string Troop = "", At = "";
    public float[] Off = { 0, 0 };
    /// Yours from the start; the relative who fights beside you.
    public bool Joined, Kin;
}

public sealed class SetPieceAct
{
    public string Spawn = "", Fire = "", Move = "", To = "";
    public float After;
    /// A headline for the screen when this happens.
    public string News = "";
}

public sealed class SetPieceUntil
{
    public List<string> Joined = new(), Beaten = new();
}

public sealed class SetPieceChoice
{
    public string Mark = "", Label = "", Flag = "";
    public List<SetPieceAct> Do = new();
}

public sealed class SetPieceBeat
{
    public string Task = "", Line = "", Mark = "";
    /// What to do, with key names in braces ({move}, {block}, ...; BattleScreen.SetPiece.cs).
    public string Tip = "";
    /// A breather: the beat's raiders hold back this many seconds, or until you go to them.
    public float Ready;
    public List<SetPieceAct> Do = new();
    public SetPieceUntil Until = new();
    public List<SetPieceChoice> Choose = new();
}

/// Runs a set piece over a battle. Headless: the screen reads `Fires`, `Marks`, `Beat` and draws them.
public sealed class SetPiece
{
    /// How near you must come to bring people out, or to choose a place; how near a waiting raider may let you come.
    public const float Reach = 6, Provoke = 7;
    /// Seconds left of the breather (0: they are coming).
    public float Waiting => MathF.Max(0, goAt - B.Time);
    float goAt;
    readonly List<Squad> held = new();
    /// Headlines not yet shown.
    public readonly Queue<string> News = new();
    public readonly Battle B;
    public readonly SetPieceDef Def;
    public readonly string KinName, Relation;
    public int At { get; private set; } = -1;
    public float BeatAt { get; private set; }
    public bool Won { get; private set; }
    public bool Lost => !B.Player.Active;
    public bool Over => Won || Lost;
    public SetPieceBeat Beat => Def.Beats[Math.Clamp(At, 0, Def.Beats.Count - 1)];
    public readonly HashSet<string> Flags = new();
    public readonly List<Vector2> Fires = new();
    readonly Dictionary<string, Squad> squads = new();
    readonly HashSet<string> joined = new();
    readonly List<(float At, SetPieceAct Act)> later = new();

    public SetPiece(Battle b, SetPieceDef def, string kinName, string relation)
    {
        (B, Def, KinName, Relation) = (b, def, kinName, relation);
        b.Player.Pos = Spot(def.Start);
        b.Player.Facing = b.Player.Heading = MathF.Atan2(Toward.Y, Toward.X);
        Next();
    }

    /// The village field and the rules a set piece is fought under: on foot, no general, no end but the script's.
    public static BattleOptions Prepare(SetPieceDef def, BattleOptions o)
    {
        o.Lesson = o.Leaderless = o.PlayerOnFoot = o.Scouted = true;
        o.TrackSkills = false;
        o.EnemyDamage = 0.5f;
        o.Tide = 0;
        o.Weather = new Weather(def.Hour, 0, 0.1f);
        o.Ground = TerrainParams.Meadow with { Layouts = new[] { FieldLayout.Village }, Road = false, River = false };
        o.CachedTerrain = new Terrain(def.Seed, o.Ground);
        return o;
    }

    /// The way the raid comes, as the village lies.
    public Vector2 Toward => Vector2.Normalize(B.Terrain.VillagePoint(10, 0) - B.Terrain.VillagePoint(0, 0));
    Vector2 Spot(float[] at) => Clear(B.Terrain.VillagePoint(at[0], at[1]));
    public Vector2 Spot(string name) => Spot(Def.Spots[name]);

    /// The nearest open ground to p: nobody is put inside a house.
    Vector2 Clear(Vector2 p)
    {
        for (float r = 0; r < 14; r += 1)
            for (int i = 0; i < (r == 0 ? 1 : 12); i++)
            {
                var q = p + r * new Vector2(MathF.Cos(i * MathF.Tau / 12), MathF.Sin(i * MathF.Tau / 12));
                if (!B.Terrain.Blocked(q, 2.2f)) return q;
            }
        return p;
    }

    /// The house a spot's fire takes: the nearest roof not already alight.
    Vector2 Roof(string spot)
    {
        var at = B.Terrain.VillagePoint(Def.Spots[spot][0], Def.Spots[spot][1]);
        return B.Terrain.Foliage.Where(f => f.Kind == FoliageKind.House && !Fires.Contains(f.Pos))
            .OrderBy(f => Vector2.DistanceSquared(f.Pos, at)).Select(f => f.Pos).DefaultIfEmpty(at).First();
    }

    public Squad? Group(string id) => squads.GetValueOrDefault(id);
    public Unit? Kin => Def.Groups.Where(g => g.Value.Kin).Select(g => Group(g.Key)).FirstOrDefault()?.Units.FirstOrDefault();
    bool Beaten(string id) => squads.TryGetValue(id, out var s) && s.Units.All(u => !u.Active || u.Routing);
    public int Fallen => squads.Where(p => !Def.Groups[p.Key].Kin && p.Value.Team == 0).Sum(p => p.Value.Units.Count(u => u.Dead));
    public string Fill(string text) => text.Replace("{name}", KinName.ToUpperInvariant()).Replace("{relation}", Relation.ToUpperInvariant());

    /// The places the goal is about now, with what each is called ("" for none).
    public IEnumerable<(Vector2 At, string Label)> Marks
    {
        get
        {
            if (Over) yield break;
            foreach (var c in Beat.Choose) yield return (Spot(c.Mark), Fill(c.Label));
            foreach (var id in Beat.Until.Joined.Where(id => !joined.Contains(id))) if (squads.TryGetValue(id, out var s)) yield return (s.Anchor, "");
            if (Beat.Mark != "") yield return (Spot(Beat.Mark), "");
        }
    }

    public (int Got, int Of) Progress => Beat.Until.Joined.Count > 0 ? (Beat.Until.Joined.Count(joined.Contains), Beat.Until.Joined.Count) : (0, 1);

    /// One tick, after the battle's own.
    public void Update()
    {
        if (Over) return;
        Spare();
        if (held.Count > 0 && (Waiting <= 0 || held.Any(s => s.Units.Any(u => u.Active && Vector2.Distance(u.Pos, B.Player.Pos) < Provoke)))) Loose();
        foreach (var due in later.Where(l => B.Time >= l.At).ToList()) { later.Remove(due); Do(due.Act); }
        Gather();
        var beat = Beat;
        if (beat.Choose.Count > 0)
        {
            var pick = beat.Choose.FirstOrDefault(c => Vector2.Distance(B.Player.Pos, Spot(c.Mark)) < Reach);
            if (pick == null) return;
            Flags.Add(pick.Flag);
            if (pick.Flag != "kin") Flags.Add("kin_hurt");
            foreach (var a in pick.Do) Queue(a);
            Next();
            return;
        }
        // A beat waits for what it has still to bring.
        if (later.Any(l => l.Act.Spawn != "")) return;
        bool met = beat.Until.Joined.All(joined.Contains) && beat.Until.Beaten.All(Beaten) && beat.Until.Joined.Count + beat.Until.Beaten.Count > 0;
        if (met) Next();
    }

    /// The breather is over: they come.
    void Loose()
    {
        goAt = 0;
        foreach (var s in held) s.Order = Order.Charge;
        held.Clear();
        News.Enqueue("HERE THEY COME");
    }

    /// Your people keep their nerve, and the relative is never killed by the script's fight.
    void Spare()
    {
        foreach (var u in B.Units) if (u.Team == 0 && u.Active) u.Morale = MathF.Max(u.Morale, 70);
        if (Kin is { Active: true } k && k.Hp < k.Type.MaxHp * 0.3f) { k.Hp = k.Type.MaxHp * 0.3f; Flags.Add("kin_hurt"); }
    }

    /// Neighbours wait at their doors until you reach them, then follow you.
    void Gather()
    {
        foreach (var (id, s) in squads)
        {
            if (s.Team != 0 || joined.Contains(id)) continue;
            if (Vector2.Distance(B.Player.Pos, s.Anchor) < Reach) { joined.Add(id); s.Order = Order.Follow; B.Log($"{Def.Groups[id].Men} neighbours join you"); }
            else s.Order = Order.Hold;
        }
    }

    void Queue(SetPieceAct a) { if (a.After > 0) later.Add((B.Time + Waiting + a.After, a)); else Do(a); }

    void Do(SetPieceAct a)
    {
        if (a.News != "") News.Enqueue(Fill(a.News));
        if (a.Spawn != "" && !squads.ContainsKey(a.Spawn))
        {
            var g = Def.Groups[a.Spawn];
            var at = Spot(g.At) + new Vector2(g.Off[0], g.Off[1]);
            at = Clear(at);
            var s = B.AddSquad(g.Team, Troops.Get(g.Troop), g.Men, at, Math.Min(5, g.Men), g.Team == 0 ? Toward : -Toward);
            B.SnapSquad(s);
            squads[a.Spawn] = s;
            if (g.Team == 1 && Waiting > 0) { s.Order = Order.Hold; held.Add(s); }
            else if (g.Team == 1) s.Order = Order.Charge;
            else if (g.Joined) { joined.Add(a.Spawn); s.Order = Order.Follow; }
        }
        if (a.Fire != "") Fires.Add(Roof(a.Fire));
        if (a.Move != "" && squads.TryGetValue(a.Move, out var m))
        {
            var to = Spot(a.To);
            m.Order = Order.Hold; m.Anchor = to;
            foreach (var u in m.Units) u.Pos = to; // cut off: they are there already
        }
    }

    void Next()
    {
        At++;
        BeatAt = B.Time;
        if (At >= Def.Beats.Count) { Won = true; return; }
        goAt = Beat.Ready > 0 ? B.Time + Beat.Ready : 0;
        foreach (var a in Beat.Do) Queue(a);
    }
}
