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
    /// Raiders cannot break while more than this share of their group is still standing.
    public float Nerve = 0.3f;
    public float[] Start = { 0, 0 };
    public Dictionary<string, float[]> Spots = new();
    public Dictionary<string, SetPieceGroup> Groups = new();
    public List<SetPieceBeat> Beats = new();
    /// A cart that can be driven off (`SetPieceAct.Roll`).
    public SetPieceCart? Cart;
    /// The lines of the won screen, by what happened.
    public List<SetPieceEnd> Ends = new();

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
            var choices = b.Late == null ? b.Choose : b.Choose.Append(b.Late).ToList();
            foreach (var a in b.Do.Concat(choices.SelectMany(c => c.Do)))
            {
                if ((a.Roll || a.Away) && Cart == null) yield return $"{b.Task}: no cart";
                foreach (var g in new[] { a.Spawn, a.Move, a.Leave, a.Follow }) if (g != "" && !Groups.ContainsKey(g)) yield return $"{b.Task}: no group {g}";
                foreach (var s in new[] { a.Fire, a.To }) if (s != "" && !Spots.ContainsKey(s)) yield return $"{b.Task}: no spot {s}";
            }
            foreach (var g in b.Until.Joined.Concat(b.Until.Beaten)) if (!Groups.ContainsKey(g)) yield return $"{b.Task}: no group {g}";
            foreach (var s in b.Choose.Select(c => c.Mark).Append(b.Mark)) if (s != "" && s != "cart" && !Spots.ContainsKey(s)) yield return $"{b.Task}: no spot {s}";
            if (b.Target != "" && !Groups.ContainsKey(b.Target)) yield return $"{b.Task}: no group {b.Target}";
            foreach (var shot in b.Cut) if (shot.At is not ("cart" or "kin") && !Spots.ContainsKey(shot.At) && !Groups.ContainsKey(shot.At)) yield return $"{b.Task}: no spot {shot.At}";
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
    /// Walks with the cart until you come at them.
    public bool Cart;
    /// Stays at its post until you come at it.
    public bool Stays;
    /// Cannot be killed: the group that appears kneeling where he is struck down.
    public string Yields = "";
    /// A prisoner on his knees; he takes no part.
    public bool Kneels;
}

public sealed class SetPieceCart
{
    /// The way out, [along, across] points; `Seconds` to drive all of it.
    public float[][] Path = Array.Empty<float[]>();
    public float Seconds = 60;
}

public sealed class SetPieceEnd
{
    public string If = "", Unless = "", Text = "";
}

/// One shot of a beat's cutscene: what the camera looks at, who speaks and what is said.
public sealed class SetPieceShot
{
    public string At = "", Who = "", Text = "";
    public float Seconds = 4;
}

public sealed class SetPieceAct
{
    public string Spawn = "", Fire = "", Move = "", To = "";
    public float After;
    /// A headline for the screen when this happens.
    public string News = "";
    /// The cart sets off; `Away`: it is whipped up and will not be caught.
    public bool Roll, Away;
    /// The relative comes out of it badly hurt.
    public bool Hurt;
    /// A group that is gone from the fight.
    public string Leave = "";
    /// A group that falls in behind you again.
    public string Follow = "";
    /// You and your relative get your breath back.
    public bool Mend;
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
    /// Seconds to choose in; `Late` is what happens if you do not.
    public float Limit;
    public SetPieceChoice? Late;
    /// A group the goal is to bring down, marked with `Label` wherever it goes.
    public string Target = "", Label = "";
    /// Played only when this flag is set.
    public string If = "";
    /// Shown before the beat is yours.
    public List<SetPieceShot> Cut = new();
}

/// Runs a set piece over a battle. Headless: the screen reads `Fires`, `Marks`, `Beat` and draws them.
public sealed class SetPiece
{
    /// How near you must come to bring people out, or to choose a place; how near a waiting raider may let you come.
    public const float Reach = 6, Provoke = 7;
    /// Seconds left of the breather (0: they are coming).
    public float Waiting => MathF.Max(0, goAt - B.Time);
    float goAt;
    /// Seconds left to choose (0: the beat has no limit).
    public float Left => Beat.Limit > 0 && At >= 0 && !Over ? MathF.Max(0, chooseBy - B.Time) : 0;
    float chooseBy, rolledAt, cartSpeed = 1;
    /// The beats played so far and in all, the ones that hang on a choice counted as one.
    public int Step { get; private set; } = -1;
    public int Steps => Def.Beats.Count(b => b.If == "") + (Def.Beats.Any(b => b.If != "") ? 1 : 0);
    /// How far along its way the cart is (0..1), and whether it has been sent off and is still to be seen.
    public float CartAlong { get; private set; }
    public bool Rolling { get; private set; }
    public bool CartShown => Def.Cart != null && rolled && CartAlong < 1;
    bool rolled;
    /// The cutscene shot on screen, and seconds into it.
    public SetPieceShot? Shot => At >= 0 && At < Def.Beats.Count && shot < Beat.Cut.Count ? Beat.Cut[shot] : null;
    public int ShotIndex => shot;
    public float ShotTime { get; private set; }
    int shot;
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
        o.EnemyDamage = 0.35f;
        o.Tide = 0;
        o.Weather = new Weather(def.Hour, 0, 0.1f);
        o.Ground = TerrainParams.Meadow with { Layouts = new[] { FieldLayout.Village }, Road = false, River = false };
        o.CachedTerrain = new Terrain(def.Seed, o.Ground);
        return o;
    }

    /// The way the raid comes, as the village lies.
    public Vector2 Toward => Vector2.Normalize(B.Terrain.VillagePoint(10, 0) - B.Terrain.VillagePoint(0, 0));
    Vector2 Spot(float[] at) => Clear(B.Terrain.VillagePoint(at[0], at[1]));
    public Vector2 Spot(string name) => name == "cart" ? CartPos : name == "kin" && Kin is { } k ? k.Pos : Group(name)?.Units.FirstOrDefault()?.Pos ?? Spot(Def.Spots[name]);

    Vector2 CartPoint(float along)
    {
        if (Def.Cart is not { Path.Length: > 1 } c) return default;
        var p = c.Path.Select(q => B.Terrain.VillagePoint(q[0], q[1])).ToArray();
        float left = Math.Clamp(along, 0, 1) * Enumerable.Range(1, p.Length - 1).Sum(i => Vector2.Distance(p[i - 1], p[i]));
        for (int i = 1; i < p.Length; i++)
        {
            float d = Vector2.Distance(p[i - 1], p[i]);
            if (left <= d) return Vector2.Lerp(p[i - 1], p[i], left / MathF.Max(0.01f, d));
            left -= d;
        }
        return p[^1];
    }
    public Vector2 CartPos => CartPoint(CartAlong);
    public float CartHeading
    {
        get
        {
            var d = CartPoint(MathF.Min(1, CartAlong + 0.03f)) - CartPoint(MathF.Max(0, CartAlong - 0.03f));
            return MathF.Atan2(d.Y, d.X);
        }
    }
    IEnumerable<string> CartMen => Def.Groups.Where(g => g.Value.Cart).Select(g => g.Key);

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
            if (Shot != null) yield break;
            foreach (var c in Beat.Choose) yield return (Spot(c.Mark), Fill(c.Label));
            foreach (var id in Beat.Until.Joined.Where(id => !joined.Contains(id))) if (squads.TryGetValue(id, out var s)) yield return (s.Anchor, "");
            if (Beat.Mark != "") yield return (Spot(Beat.Mark), "");
            if (Group(Beat.Target)?.Units.FirstOrDefault(u => u.Active) is { } foe) yield return (foe.Pos, Fill(Beat.Label));
        }
    }

    public (int Got, int Of) Progress => Beat.Until.Joined.Count > 0 ? (Beat.Until.Joined.Count(joined.Contains), Beat.Until.Joined.Count) : (0, 1);

    /// One tick, after the battle's own.
    public void Update()
    {
        if (Over) return;
        Roll();
        Spare();
        TakePrisoners();
        if (Shot != null) return; // nothing is decided while the story is being shown
        foreach (var (id, s) in squads) // men who were busy turn on you when you reach them
            if (s.Team == 1 && !Def.Groups[id].Cart && s.Order == Order.Hold && !held.Contains(s)
                && s.Units.Any(u => u.Active && Vector2.Distance(u.Pos, B.Player.Pos) < Provoke)) s.Order = Order.Charge;
        if (held.Count > 0 && (Waiting <= 0 || held.Any(s => s.Units.Any(u => u.Active && Vector2.Distance(u.Pos, B.Player.Pos) < Provoke)))) Loose();
        foreach (var due in later.Where(l => B.Time >= l.At).ToList()) { later.Remove(due); Do(due.Act); }
        Gather();
        var beat = Beat;
        if (beat.Choose.Count > 0)
        {
            var pick = beat.Choose.FirstOrDefault(c => Vector2.Distance(B.Player.Pos, Spot(c.Mark)) < Reach);
            if (pick == null && beat.Limit > 0 && B.Time >= chooseBy) pick = beat.Late;
            if (pick == null) return;
            foreach (var flag in pick.Flag.Split(' ', StringSplitOptions.RemoveEmptyEntries)) Flags.Add(flag);
            foreach (var a in pick.Do) Queue(a);
            Next();
            return;
        }
        // A beat waits for what it has still to bring.
        if (later.Any(l => l.Act.Spawn != "")) return;
        bool met = beat.Until.Joined.All(joined.Contains) && beat.Until.Beaten.All(Beaten) && beat.Until.Joined.Count + beat.Until.Beaten.Count + beat.Cut.Count > 0; // a beat of talk ends with it
        if (met) Next();
    }

    /// The cart drives on while anyone is left to drive it. It gets away at the end of its road; cut its men down first and
    /// the grain stays.
    void Roll()
    {
        float dt = B.Time - rolledAt;
        rolledAt = B.Time;
        if (!Rolling || Def.Cart == null) return;
        if (cartSpeed == 1 && CartMen.All(Beaten))
        {
            Rolling = false;
            Flags.Add("grain_saved");
            News.Enqueue("THE GRAIN IS SAVED");
            return;
        }
        CartAlong = MathF.Min(1, CartAlong + dt * cartSpeed / Def.Cart.Seconds);
        bool gone = CartAlong >= 1;
        foreach (var id in CartMen)
        {
            if (!squads.TryGetValue(id, out var s)) continue;
            if (gone) Remove(id);
            else if (cartSpeed > 1 || !s.Units.Any(u => u.Active && Vector2.Distance(u.Pos, B.Player.Pos) < Provoke)) { s.Order = Order.Hold; s.Anchor = CartPos; }
            else s.Order = Order.Charge;
        }
        if (!gone) return;
        Rolling = false;
        News.Enqueue("THE GRAIN IS GONE");
    }

    void Remove(string id) { if (squads.TryGetValue(id, out var s)) foreach (var u in s.Units) u.Fled = true; }

    /// The screen runs the cutscene; `SkipCut` ends it (and headless runs have no other use for it).
    public void CutFrame(float dt)
    {
        if (Shot is not { } s) return;
        ShotTime += dt;
        if (ShotTime < s.Seconds) return;
        shot++; ShotTime = 0;
        if (Shot == null) Ready();
    }

    public void SkipCut()
    {
        if (Shot == null) return;
        shot = Beat.Cut.Count; ShotTime = 0;
        Ready();
    }

    /// The beat is yours: its clocks start.
    void Ready()
    {
        goAt = Beat.Ready > 0 ? B.Time + Beat.Ready : 0;
        chooseBy = B.Time + Beat.Limit;
    }

    /// The breather is over: they come.
    void Loose()
    {
        goAt = 0;
        foreach (var s in held) s.Order = Order.Charge;
        held.Clear();
        News.Enqueue("HERE THEY COME");
    }

    /// Your people keep their nerve, raiders keep theirs until most of their group is down, and the relative is never killed by the script's fight.
    void Spare()
    {
        foreach (var u in B.Units) if (u.Team == 0 && u.Active) u.Morale = MathF.Max(u.Morale, 70);
        if (Kin is { Active: true } k && k.Hp < k.Type.MaxHp * 0.3f) { k.Hp = k.Type.MaxHp * 0.3f; Flags.Add("kin_hurt"); }
        foreach (var (id, s) in squads)
        {
            if (s.Team == 1 && s.Units.Count(u => u.Active) > s.Units.Count * Def.Nerve)
                foreach (var u in s.Units) (u.Morale, u.Routing) = (MathF.Max(u.Morale, 70), false);
            foreach (var u in s.Units)
            {
                if (Def.Groups[id].Yields != "") u.Morale = 100; // he does not run: he is taken
                if (Def.Groups[id].Kneels) (u.Hp, u.Action, u.Seated, u.BareHanded, s.Order) = (u.Type.MaxHp, UnitAction.None, true, true, Order.Hold);
            }
        }
    }

    /// A man who would have died kneels where he was struck.
    void TakePrisoners()
    {
        foreach (var (id, def) in Def.Groups)
        {
            if (def.Yields == "" || squads.ContainsKey(def.Yields) || !squads.TryGetValue(id, out var s) || s.Units.FirstOrDefault(u => u.Fled) is not { } man) continue;
            Do(new SetPieceAct { Spawn = def.Yields, News = "THEIR CHIEF YIELDS" });
            foreach (var u in Group(def.Yields)!.Units) { u.Pos = man.Pos; u.Facing = man.Facing; }
        }
    }

    /// Neighbours wait at their doors until you reach them, then follow you.
    void Gather()
    {
        foreach (var (id, s) in squads)
        {
            if (s.Team != 0 || Def.Groups[id].Kneels || joined.Contains(id)) continue;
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
            if (g.Yields != "") foreach (var u in s.Units) u.Yields = true;
            if (g.Cart || g.Stays || Beat.Choose.Count > 0 && g.Team == 1) s.Order = Order.Hold; // they have their own business until you come
            else if (g.Team == 1 && (Waiting > 0 || Beat.Ready > 0 && Shot != null)) { s.Order = Order.Hold; held.Add(s); }
            else if (g.Team == 1) s.Order = Order.Charge;
            else if (g.Joined) { joined.Add(a.Spawn); s.Order = Order.Follow; }
        }
        if (a.Fire != "") Fires.Add(Roof(a.Fire));
        if (a.Roll) { Rolling = rolled = true; rolledAt = B.Time; }
        if (a.Away) cartSpeed = 4;
        if (a.Hurt && Kin is { } hurt) { hurt.Hp = MathF.Min(hurt.Hp, hurt.Type.MaxHp * 0.3f); Flags.Add("kin_hurt"); }
        if (a.Leave != "") Remove(a.Leave);
        if (a.Follow != "" && squads.TryGetValue(a.Follow, out var back)) back.Order = Order.Follow;
        if (a.Mend) foreach (var u in new[] { B.Player, Kin }) if (u is { Active: true }) u.Hp = u.Type.MaxHp;
        if (a.Move != "" && squads.TryGetValue(a.Move, out var m))
        {
            var to = Spot(a.To);
            m.Order = Order.Hold; m.Anchor = to;
            foreach (var u in m.Units) u.Pos = to; // cut off: they are there already
        }
    }

    void Next()
    {
        do At++; while (At < Def.Beats.Count && Def.Beats[At].If != "" && !Flags.Contains(Def.Beats[At].If));
        BeatAt = B.Time;
        if (At >= Def.Beats.Count) { Won = true; return; }
        Step++;
        shot = 0; ShotTime = 0;
        if (Shot == null) Ready();
        else goAt = 0;
        foreach (var a in Beat.Do) Queue(a);
    }
}
