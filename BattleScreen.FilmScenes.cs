using Microsoft.Xna.Framework;

namespace Ironfield;

/// BattleScreen: the opening film (docs/pre-demo/FIRST_HOUR.md). Sergeant Alden gives the new captain the rules of the trade at the
/// campfire, and the picture runs ahead of the telling: wars, kobs, wyrms, the dead, lightning, a giant brought down, and his notes on the
/// things that bite. The fire is posed: its men stand where they are put and nothing fights. The fights are in FilmBattles.
partial class BattleScreen
{
    enum Place { None, Camp, Stoneback, Hosts, Charge, Siege, Kobs, Wyrms, Brood, Dead, Magic, Knight, Giant }
    Place filmPlace;
    readonly Dictionary<Place, Task<Battle>> filmSets = new();
    readonly Dictionary<Place, Task<World>> filmWorlds = new();
    CancellationTokenSource filmStop = new();
    CampStage? propShop;
    readonly List<CampProp3D> filmProps = new();
    Unit? alden, lurker;

    /// The middle of the posed camp, where the fire burns.
    static readonly Vector2 Hearth = new(0, -20);
    /// Where you sit at the fire. You are never drawn there: your origin and face are not chosen yet, so the camera is your eyes.
    static readonly Vector2 Seat = Hearth + new Vector2(2.3f, -0.9f);
    static readonly Color Firelight = new(255, 150, 66);

    /// The score everything but the camp is cut to, and its four stems.
    const string FilmScore = "battle_crimson";
    static readonly Vector4 Low = new(0.9f, 0.5f, 0, 0), Mid = new(0.9f, 1, 0.5f, 0), Full = new(0.9f, 1, 1, 0.4f), All = Vector4.One;

    public void BeginOpeningFilm(Action done)
    {
        campaignBattle = null; memory = null; firstFight = null; battleTutStep = -1; lastQuickConfig = null;
        replaySaved = true; // not a battle of yours
        StageFilm();
        battle = filmSets[Place.Camp].Result;
        var l = AldenLines.Opening;
        var f = new List<FilmShot>();

        // Rule one.
        f.Add(Say(l[0], At(Place.Stoneback, () => Cam(new Vector2(0.8f, 1), 1.48f, 0.04f, 9.5f, 44, 1.9f)), push: -0.02f) with
        {
            Cut = true, Track = () => Star.Pos * 0.28f + new Vector2(0.8f, 0), Grip = 3, Hand = 1.6f, Music = FilmScore, Stems = All,
            Cues = new (float, Action)[] { (0.1f, () => Cry(Cue.TrollRoar)), (0.9f, Thud), (1.6f, Thud), (2.3f, Thud), (2.9f, Thud) },
        });
        f.Add(Say(l[1], () => Cam(Star.Pos, 0.35f, 0.12f, 14, 40, 1.9f), turn: 0.14f, push: -0.03f) with
        {
            Cut = true, Roll = 0.06f, Hand = 2, Track = () => Star.Pos, Grip = 4, Run = t => t < 1.5f ? 0.8f : 0.4f,
            Cues = new (float, Action)[] { (0.1f, () => Cry(Cue.TrollSweep)), (0.9f, () => Jolt(0.8f)), (1.7f, () => Jolt(0.6f)), (2.6f, Stamp) },
            Note = ("STONEBACK", "WHATEVER YOU CUT OFF IT\nGROWS BACK, SO CUT FASTER", 2.6f, () => Star, 1.8f),
        });

        // Tonight.
        f.Add(Say(l[2], At(Place.Camp, () => FromSeat()), turn: 0.02f, push: -0.04f) with { Cut = true, Music = "tavern_reel_1", Stems = Vector4.One });

        // The work by day.
        f.AddRange(Span(l[3], // along the blue shields one way, and the red ones back
            new FilmShot(1, At(Place.Hosts, () => Cam(new Vector2(-34, -27), 0.75f, 0.10f, 10, 44, 1.7f))) { Cut = true, Hand = 1, Music = FilmScore, Stems = Mid, Track = () => new Vector2(-34 + filmT * 15, -26.5f), Grip = 30, Cues = new (float, Action)[] { (0.1f, () => Cry(Cue.Horn)) } },
            new FilmShot(1, () => Cam(new Vector2(-34, 27), -0.75f, 0.10f, 10, 44, 1.7f)) { Hand = 1, Track = () => new Vector2(-34 + filmT * 15, 26.5f), Grip = 30, Cues = new (float, Action)[] { (0.1f, () => Cry(Cue.Shout)) } }));
        f.AddRange(Span(l[4],
            new FilmShot(4, At(Place.Charge, () => Cam(Vector2.Zero, -1.95f, 0.07f, 15, 42, 1.7f)), Turn: 0.12f) { Cut = true, Hand = 2.5f, Track = () => Horse1, Grip = 12, Roll = -0.05f, Stems = Full, Cues = new (float, Action)[] { (0.05f, () => Cry(Cue.HornCharge)) } },
            new FilmShot(3, () => Cam(new Vector2(0, -1), -1.5f, 0.09f, 12, 48, 1.4f), Push: -0.05f) { Hand = 3 },
            new FilmShot(4, () => Cam(Horse1, 0.1f, 0.20f, 17, 42, 1.4f), Turn: 0.25f) { Hand = 2, Track = () => Horse1, Grip = 5, Run = _ => 0.6f, Cues = new (float, Action)[] { (0.25f, () => { Cry(Cue.LanceImpact); Jolt(0.8f); }), (0.8f, () => Cry(Cue.LanceShatter)) } },
            new FilmShot(4, () => Cam(new Vector2(3, 2.5f), 2.75f, 0.16f, 13, 44, 1.3f), Turn: -0.14f) { Hand = 3, Run = _ => 0.8f, Cues = new (float, Action)[] { (0.1f, () => Jolt(0.6f)) } }));
        f.AddRange(Span(l[5],
            new FilmShot(1, At(Place.Siege, () => Cam(battle.Wall!.MainGate.Pos - new Vector2(4, 14), 1.15f, 0.22f, 56, 40, 3)), Turn: 0.12f, Push: -0.22f) { Cut = true, Hand = 1, Cues = new (float, Action)[] { (0.2f, () => Cry(Cue.EngineRelease)), (1.2f, () => { Cry(Cue.WallFall); Jolt(0.7f); }) } },
            new FilmShot(1, () => Cam(Breach, 1.25f, 0.26f, 24, 42, 1.5f), Turn: 0.14f, Push: -0.10f) { Hand = 2 }));

        // The odd jobs.
        f.Add(Say(l[6], At(Place.Kobs, () => Cam(new Vector2(0, -10), 1.5f, 0.07f, 18, 46, 1.5f)), turn: 0.04f, push: -0.04f) with
            { Stems = Low, Hand = 0.8f, Cues = new (float, Action)[] { (0.4f, () => Cry(Cue.WolfHowl)), (2.4f, () => Cry(Cue.GoblinShriek)) } });
        f.Add(Say(l[7], () => Cam(Star.Pos, 1.1f, 0.10f, 5.2f, 44, 0.8f), turn: 0.12f) with
        {
            Cut = true, Whip = 0.8f, Hand = 2, Track = () => Star.Pos, Grip = 12, Stems = Mid, Cues = new (float, Action)[] { (0.1f, () => Cry(Cue.GoblinShriek)), (1.4f, Stamp) },
            Note = ("KOBS", "KILL THE FIRST TEN AND\nTHE REST WILL RUN", 1.4f, () => Star, 0.5f),
        });
        f.Add(Say(l[8], At(Place.Wyrms, () => Cam(Star.Pos, 0.9f, -0.02f, 13, 46, 4)), turn: -0.10f) with
        {
            Cut = true, Whip = -0.9f, Hand = 2, Roll = -0.08f, Track = Lifted, Grip = 8, Stems = Full,
            Cues = new (float, Action)[] { (0.1f, () => Cry(Cue.WyvernScreech)), (0.8f, () => Cry(Cue.WyvernFlap)), (1.7f, Stamp) },
            Note = ("CRAG-WYRM", "IT HAS TO LAND TO EAT YOU.\nTHAT'S WHEN YOU HIT IT", 1.7f, () => Star, 2.4f),
        });
        f.Add(Say(l[9], At(Place.Brood, () => Cam(Star.Pos, 2.0f, 0.10f, 12.5f, 42, 1.3f)), turn: 0.12f, push: -0.05f) with
        {
            Cut = true, Whip = 0.8f, Hand = 1.6f, Track = () => Star.Pos, Grip = 6,
            Cues = new (float, Action)[] { (0.1f, () => Cry(Cue.SpiderChitter)), (1.0f, () => Cry(Cue.WebSpit)), (1.9f, Stamp) },
            Note = ("BROOD-WIDOW", "THE SMALL ONES\nARE HER CHILDREN", 1.9f, () => Star, 1.5f),
        });
        f.Add(Say(l[10], At(Place.Dead, () => Cam(new Vector2(0, 10), 1.0f, 0.09f, 15, 40, 1.3f)), push: -0.16f, turn: 0.06f) with
        {
            Stems = Low, Hand = 0.6f, Track = () => Star.Pos, Grip = 4, Cues = new (float, Action)[] { (0.4f, () => Cry(Cue.RaiseDead)), (2.2f, () => Cry(Cue.BoneHit)), (3.4f, Stamp) },
            Note = ("THE RISEN", "THEY KEEP GETTING UP.\nHIT THE ONE WITH THE STAFF", 3.4f, () => Star, 2.2f),
        });

        // What the company brings.
        f.AddRange(Span(l[11],
            new FilmShot(1, At(Place.Magic, () => Cam(new Vector2(-1, -14), 1.2f, 0.04f, 11, 42, 1.4f)), Push: -0.03f) { Cut = true, Hand = 1, Stems = Mid, Cues = new (float, Action)[] { (0.1f, () => Cry(Cue.CastGaldr)) } },
            new FilmShot(1.6f, () => Cam(new Vector2(0, 14), 0.75f, 0.13f, 17, 46, 2.2f), Turn: 0.14f)
            { Hand = 2, Stems = Full, Cues = new (float, Action)[] { (0.15f, () => Strike(-5, 16)), (0.6f, () => Strike(4, 18)), (1.05f, () => Blaze(0, 14)), (1.5f, () => Strike(8, 16)), (1.95f, () => Strike(-9, 18)), (2.35f, () => Strike(1, 17)) } }));
        f.Add(Say(l[12], At(Place.Knight, () => Cam(battle.Player.Pos, 0.15f, 0.10f, 8, 40, 1.2f)), turn: 0.24f, push: -0.05f) with
        {
            Cut = true, Hand = 1.5f, Track = () => battle.Player.Pos + new Vector2(0, 0.8f), Grip = 6, Run = t => t < 1.0f ? 1 : t < 2.6f ? 0.5f : 0.8f,
            Cues = new (float, Action)[] { (0.1f, () => { battle.Input.Aura = true; Cry(Cue.AuraIgnite); Jolt(0.4f); }), (0.9f, () => Swing(true)), (1.5f, () => Swing(false)), (2.2f, () => Swing(true)), (2.8f, () => Swing(false)), (3.1f, () => Swing(true)), (3.7f, () => Swing(false)) },
        });
        f.Add(Say(l[13], At(Place.Giant, () => Cam(Star.Pos, 1.35f, -0.02f, 11, 44, 1.4f)), tilt: -0.02f, rise: 0.25f) with
        {
            Cut = true, Hand = 1, Track = () => Star.Pos, Grip = 4, Stems = Low, Run = _ => 0.8f, Cues = new (float, Action)[] { (0.2f, Thud), (1.0f, Thud), (1.8f, Thud), (2.0f, () => Cry(Cue.TrollRoar)), (2.7f, Stamp) },
            Note = ("HILL GIANT", "IT THROWS ROCKS, SO\nDON'T STAND IN A CLUMP", 2.7f, () => Star, 4f),
        });
        f.AddRange(Span(l[14],
            new FilmShot(1.5f, () => Cam(Front, 2.5f, 0.05f, 11, 42, 1.2f), Turn: -0.08f) { Cut = true, Hand = 3, Track = () => Front, Grip = 8, Stems = All, Cues = new (float, Action)[] { (0.05f, () => { Loose(); Cry(Cue.HornCharge); }), (0.4f, () => Cry(Cue.Shout)) } },
            new FilmShot(1.2f, () => Cam(Vector2.Lerp(Front, Star.Pos, 0.5f), 0.1f, 0.09f, 24, 40, 1.4f)) { Hand = 2, Track = () => Vector2.Lerp(Front, Star.Pos, 0.6f), Grip = 5 },
            new FilmShot(2.0f, () => Cam(Star.Pos, 0.35f, 0.24f, 14, 42, 1.7f), Turn: 0.15f) { Hand = 2.5f, Track = () => Star.Pos, Grip = 5, Run = _ => 0.8f, Cues = new (float, Action)[] { (0.3f, () => Cry(Cue.TrollSweep)), (0.7f, () => Jolt(0.6f)) } },
            new FilmShot(2.4f, () => Cam(Star.Pos, -0.5f, 0.30f, 14, 42, 1.4f), Turn: 0.25f, Push: 0.06f)
            { Hand = 1.5f, Track = () => Star.Pos, Grip = 3, Run = t => t < 0.2f ? 1 : t < 1.4f ? 0.4f : 1, Cues = new (float, Action)[] { (0.1f, () => Star.Hp = 1), (0.15f, Fell), (1.5f, () => Cry(Cue.Cheer)) } }));

        // Tonight again, and rule one.
        f.Add(Say(l[15], At(Place.Camp, () => FromSeat()), turn: 0.015f, push: -0.02f) with { Cut = true, Music = "tavern_reel_1", Stems = Vector4.One });
        f.Add(Say(l[16], () => Cam(Hearth, 0.75f, 0.30f, 14, 38, 0.6f), turn: 0.04f, push: -0.04f) with
            { Cut = true, Cues = new (float, Action)[] { (3.0f, () => Step(0.25f)), (4.0f, () => Step(0.4f)) } });
        f.AddRange(Span(l[17],
            new FilmShot(1.6f, () => FromSeat()) { Music = "silence", Cut = true, Cues = new (float, Action)[] { (0.5f, () => Step(0.5f)), (1.3f, () => Step(0.6f)) } },
            new FilmShot(3.3f, () => { Lurk(); return FromSeat(1.5f); }, Push: 0.05f, Rise: 0.15f)
            { Cues = new (float, Action)[] { (0.02f, () => Step(0.8f)), (2.4f, () => { Cry(Cue.TrollRoar); Jolt(1); }) } }));
        Film(f, () => { filmStop.Cancel(); filmSets.Clear(); filmWorlds.Clear(); filmProps.Clear(); filmPlace = Place.None; alden = lurker = null; done(); });
    }

    /// The camera set just so: what it looks at, which way (1.57 faces the enemy), how far down, how far off, and how high its subject is.
    bool Cam(Vector2 at, float yaw2, float pitch2, float dist, float fov, float lift)
    {
        SetCommand(true); blend = 1;
        camFocus = at; camYaw = yaw2; camPitch = pitch2; zoom = dist; pressFov = fov; filmLift = lift;
        return true;
    }

    /// Through your eyes: Alden across the corner of the fire, looking at you.
    bool FromSeat(float lift = 1.15f)
    {
        var d = alden!.Pos - Seat;
        Cam(alden.Pos, MathF.Atan2(d.Y, d.X), MathF.Asin(Math.Clamp((1.3f - lift) / d.Length(), 0, 0.5f)), d.Length(), 42, lift);
        return true;
    }

    /// Go to a place, then set the camera there.
    Func<bool> At(Place place, Func<bool> then) => () =>
    {
        filmPlace = place;
        battle = filmSets[place].Result;
        SetWorld(filmWorlds[place].Result);
        if (place == Place.Camp) filmWorlds[place] = Bake(battle); // it is come back to, and a world left is a world thrown away
        filmProps.Clear();
        if (place == Place.Camp) CampDressing();
        return then();
    };

    bool FilmPosed => film != null && filmPlace == Place.Camp && firstFight == null;

    // ---------- cues ----------

    void Cry(Cue c) => host.Audio?.Play(c, 0.95f, priority: true);
    void Jolt(float k) => Kick(k);
    void Thud() { Jolt(0.45f); Cry(Cue.Impact); }
    void Step(float k) { Jolt(k); host.Audio?.Play(Cue.Impact, k, distant: k < 0.45f, priority: true); }
    void Stamp() { Cry(Cue.AnvilRing); Cry(Cue.Page); Jolt(0.45f); }
    void Swing(bool down) { battle.Input.Attack = down; if (down) battle.Input.Dir = battle.Input.Dir == AttackDir.Right ? AttackDir.Left : AttackDir.Right; }

    /// Lightning where we want it.
    void Strike(float x, float z)
    {
        var by = battle.Squads.First(s => s.Team == 0 && s.Units[0].Type.Spells.Length > 0);
        battle.Casts.Add(new Cast { A = Abilities.Get("lightning"), By = by, At = new Vector2(x, z), Started = battle.Time, FireAt = battle.Time + 1.7f, Power = 1.6f });
        PlaySpell("lightning", new Vector2(x, z), by.Center, 5.5f);
        Flash(0.5f); Jolt(0.5f); Cry(Cue.Thunder);
    }

    /// And fire.
    void Blaze(float x, float z)
    {
        var by = battle.Squads.First(s => s.Team == 0 && s.Units[0].Type.Spells.Length > 0);
        battle.Casts.Add(new Cast { A = Abilities.Get("fire"), By = by, At = new Vector2(x, z), Started = battle.Time, FireAt = battle.Time + 1, Power = 1.5f });
        PlaySpell("fire", new Vector2(x, z), by.Center, 7.5f, 14);
        Jolt(0.7f);
    }

    /// Our men go in.
    void Loose()
    {
        var giant = Star.Squad!;
        giant.Order = Order.Charge;
        foreach (var s in battle.SquadsOf(0)) { s.Order = Order.Charge; s.Target = giant; }
    }

    /// The giant goes down.
    void Fell()
    {
        var by = battle.Units.Where(u => u.Active && u.Team == 0).MinBy(u => Vector2.DistanceSquared(u.Pos, Star.Pos));
        if (by != null && Star.Active) battle.Kill(Star, by);
        Jolt(0.9f); Cry(Cue.KillBoss);
    }

    // ---------- the camp ----------

    static Battle PosedField(float hour) => new(33, new ArmySpec("", 0, Array.Empty<Company>()), new ArmySpec("", 0, Array.Empty<Company>()),
        new BattleOptions { Lesson = true, Leaderless = true, PlayerOnFoot = true, Weather = new Weather(hour, 0, 0.1f), Ground = TerrainParams.Meadow with { Layouts = new[] { FieldLayout.Open } } });

    /// Alden as his card shows him: bareheaded, bald and bearded, no shield on his arm.
    static UnitType AldenType
    {
        get
        {
            var t = Troops.Get("men_at_arms");
            return new UnitType { Id = "alden", Name = "Sergeant Alden", Culture = t.Culture, Class = t.Class, Tier = t.Tier, MaxHp = t.MaxHp,
                Look = t.Look with { Head = "none", Plume = false, Shield = "none", Features = Variety.PackFeatures(4, 1, 0, 1, 0, 1, 0), Visage = 1 + 1 * Variety.Skins.Length + 3 * Variety.Skins.Length * Variety.Hairs.Length } };
        }
    }

    /// A man put somewhere, facing somewhere.
    static Unit Put(Battle b, string troop, Vector2 at, Vector2 toward, bool seated = false)
    {
        var u = b.Spawn(Troops.Get(troop), 0, null, at);
        return Turn(u, toward, seated);
    }

    static Unit Turn(Unit u, Vector2 toward, bool seated = false)
    {
        u.Face(toward - u.Pos);
        u.Heading = u.ViewFacing = u.ViewHeading = u.Facing;
        u.Seated = seated;
        return u;
    }

    /// Ten men round the fire, Alden on the far side of it, facing your seat.
    void PoseCamp(Battle b)
    {
        b.Player.Fled = true;
        b.Units.Remove(b.Player);
        alden = Turn(b.Spawn(AldenType, 0, null, Hearth + new Vector2(0, 2.3f)), Seat);
        for (int i = 0; i < 7; i++)
        {
            float a = i < 4 ? 2.55f + i * 0.42f : -2.3f + (i - 4) * 0.28f;
            Put(b, i % 2 == 0 ? "brevon_fyrd" : "men_at_arms", Hearth + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (3.2f + 0.3f * (i % 2)), Hearth, seated: i % 3 != 2);
        }
        Put(b, "brevon_fyrd", Hearth + new Vector2(-7.5f, 6), Hearth + new Vector2(-12, 14)); // the watch
    }

    /// Something has come up behind Alden while he talked.
    void Lurk()
    {
        var d = Vector2.Normalize(alden!.Pos - Seat);
        var at = alden.Pos + d * 3.4f + new Vector2(-d.Y, d.X) * 0.5f;
        lurker = Turn(battle.Spawn(Troops.Get("troll"), 1, null, at), Seat);
    }

    void Prop(string kind, float x, float z, float turn, Color tint)
    {
        var at = Hearth + new Vector2(x, z);
        filmProps.Add(new(kind, new Vector3(at.X, battle.Terrain.Height(at), at.Y), turn, tint));
    }

    void CampDressing()
    {
        var canvas = new Color(196, 182, 152);
        for (int i = 0; i < 6; i++) Prop("tent", -9.5f + i * 3.7f, 10.5f + (i % 2) * 1.4f, MathF.PI + (i - 2.5f) * 0.09f, i % 2 == 0 ? canvas : Kit.Mul(canvas, 0.86f));
        Prop("tent", -9, 1.5f, 1.8f, canvas);
        Prop("tent", 9.2f, 1.8f, -1.8f, Kit.Mul(canvas, 0.9f));
        Prop("wagon", 8.2f, 6.2f, -0.5f, canvas);
        Prop("spears", -5.2f, 5.2f, 0.3f, Style.Sides[0].Cloth);
        Prop("barrels", 5.2f, 4.8f, 0.2f, Color.White);
        Prop("sacks", -5.6f, 2.8f, 0.5f, Color.White);
        Prop("log", -3.6f, 0.2f, 1.4f, Color.White);
        Prop("cauldron", -1.7f, 1.2f, 0.4f, Color.White);
        Prop("hearth", 0, 0, 0, Color.White);
    }

    /// The dressing's triangles, drawn with the men.
    void FilmDressing()
    {
        if (film == null || filmProps.Count == 0) return;
        propShop ??= new CampStage(GraphicsDevice, host.Art);
        var mesh = propShop.PropMesh(filmProps);
        for (int i = 0; i < mesh.N; i++) units3D.Add(mesh.A[i]);
    }

    /// The fire's light (each frame drawn) and its flames (each step).
    void FilmLights()
    {
        if (film != null && filmPlace == Place.Dead) AddGlow(Star.Pos, 2.4f, new Color(120, 255, 130), 1.3f, 12);
        if (film != null && filmPlace == Place.Kobs) AddGlow(Star.Pos - new Vector2(0, 2.5f), 2.2f, Firelight, 0.3f, 10);
        if (!FilmPosed) return;
        float t = Ui.Instant ? filmT : realTime, flick = 1 + 0.10f * MathF.Sin(t * 11) + 0.07f * MathF.Sin(t * 17.3f);
        AddGlow(Hearth, 1.1f, Firelight, 1.0f * flick, 9);
        AddGlow(Hearth, 3.2f, new Color(255, 120, 50), 0.45f * flick, 18);
        if (lurker != null) AddGlow(lurker.Pos - Vector2.Normalize(lurker.Pos - Seat) * 1.8f, 3.2f, new Color(255, 110, 50), 0.4f * flick, 7);
    }

    void FilmFlames()
    {
        if (!FilmPosed) return;
        Spray(Hearth, 0.30f, 2, new Color(255, 196, 84), 0.45f, 0.55f, 0.16f, heavy: false, grow: -0.12f, fall: -1.6f);
        Spray(Hearth, 0.22f, 2, new Color(255, 120, 40), 0.5f, 0.7f, 0.20f, heavy: false, grow: -0.12f, fall: -1.5f);
        if (filmClock * 60 % 6 < 1) Spray(Hearth, 0.9f, 1, new Color(255, 170, 90), 0.6f, 2.2f, 0.045f, heavy: false, fall: -0.9f);
    }
}
