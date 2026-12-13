using Microsoft.Xna.Framework;

namespace Ironfield;

/// BattleScreen: the opening film's fights, staged. Left to the AI, a fight was wherever it happened to be when a shot came
/// round; here each has its own clear field, with the companies (and the beast, `Star`) put where the lens wants them and sent in
/// on cue. The blows, falls and horses are the sim's own. They are made off the main thread while the film runs.
partial class BattleScreen
{
    static readonly TerrainParams FilmGround = TerrainParams.Meadow with { HillsMin = 0, HillsMax = 0, Woods = 0, LoneTrees = 0, Bushes = 30, Layouts = new[] { FieldLayout.Open } };

    /// Every fight's beast or leading man, by place.
    readonly Dictionary<Place, Unit> filmStars = new();
    Unit Star => filmStars[filmPlace];

    void StageFilm()
    {
        filmSets.Clear();
        filmWorlds.Clear();
        filmStop.Cancel();
        var stop = (filmStop = new()).Token; // a film skipped leaves the rest unmade
        filmStars.Clear();
        Abilities.Get("lightning"); Ironfield.Effects.Has(""); Troops.Get("troll"); // loaded once, here, before another thread asks
        var camp = PosedField(22.5f);
        PoseCamp(camp);
        filmSets[Place.Camp] = Task.FromResult(camp);
        filmWorlds[Place.Camp] = Bake(camp);
        var first = TheStoneback();
        filmSets[Place.Stoneback] = Task.FromResult(first);
        filmWorlds[Place.Stoneback] = Bake(first);
        // The rest follow one another in the order they are wanted.
        Task last = Task.CompletedTask;
        void Make(Place p, Func<Battle> make)
        {
            var t = last.ContinueWith(_ => make(), stop, TaskContinuationOptions.None, TaskScheduler.Default);
            filmSets[p] = t;
            filmWorlds[p] = t.ContinueWith(b => new World(b.Result.Terrain), stop, TaskContinuationOptions.None, TaskScheduler.Default);
            last = filmWorlds[p];
        }
        Make(Place.Hosts, TheHosts);
        Make(Place.Charge, TheCharge);
        Make(Place.Siege, TheSiege);
        Make(Place.Kobs, TheKobs);
        Make(Place.Wyrms, TheWyrms);
        Make(Place.Brood, TheBrood);
        Make(Place.Dead, TheDead);
        Make(Place.Magic, TheMagic);
        Make(Place.Knight, TheKnight);
        Make(Place.Giant, TheGiant);
    }

    static Task<World> Bake(Battle b) => Task.Run(() => new World(b.Terrain));

    static Battle StagedField(float hour, TerrainParams? look = null, float fog = 0.1f, float rain = 0, bool snow = false, int aura = 0, int seed = 41) =>
        new(seed, new ArmySpec("", 0, Array.Empty<Company>()), new ArmySpec("", 1, Array.Empty<Company>()),
            new BattleOptions { Lesson = true, Leaderless = true, PlayerOnFoot = true, NoRout = true, AuraTier = aura, Weather = new Weather(hour, rain, fog, snow),
                Ground = (look ?? FilmGround) with { HillsMin = 0, HillsMax = 0, River = false, Layouts = new[] { FieldLayout.Open } } });

    /// Your captain has no part in this one: he is not chosen yet.
    static Battle Empty(Battle b)
    {
        b.Player.Fled = true;
        b.Units.Remove(b.Player);
        return b;
    }

    /// A row of companies abreast, facing the enemy, the middle of their front at `z`.
    static List<Squad> Row(Battle b, int team, float z, int cols, int men, params string[] troops)
    {
        var f = new Vector2(0, team == 0 ? 1 : -1);
        var made = new List<Squad>();
        float wide = cols * 1.25f + 2.5f;
        for (int i = 0; i < troops.Length; i++)
        {
            var t = Troops.Get(troops[i]);
            float w = t.Mount != null ? wide * 1.5f : wide;
            made.Add(b.AddSquad(team, t, men, new Vector2((i - (troops.Length - 1) / 2f) * w, z), cols, f));
        }
        return made;
    }

    static void Send(IEnumerable<Squad> who, Squad at) { foreach (var s in who) { s.Order = Order.Charge; s.Target = at; } }

    Unit One(Battle b, Place p, string troop, float x, float z)
    {
        var s = b.AddSquad(1, Troops.Get(troop), 1, new Vector2(x, z), 1, -Vector2.UnitY);
        return filmStars[p] = s.Units[0];
    }

    static void Roll(Battle b, float seconds) { for (float t = 0; t < seconds; t += 1 / 60f) b.Update(1 / 60f); b.Flashes.Clear(); b.Sounds.Clear(); }

    /// The middle of the foremost horse and of the foremost men, and the gap in the wall.
    Vector2 Horse1 => Mean(battle.Units.Where(u => u.Team == 0 && u.Active && u.Mounted).OrderByDescending(u => u.Pos.Y).Take(14));
    Vector2 Front => Mean(battle.Units.Where(u => u.Team == 0 && u.Active).OrderByDescending(u => u.Pos.Y).Take(18));
    Vector2 Breach => battle.Wall!.Segments.FirstOrDefault(x => x.Breached) is { } gap ? gap.Mid : battle.Wall.MainGate.Pos;

    Vector2 Mean(IEnumerable<Unit> men)
    {
        var all = men.ToList();
        return all.Count == 0 ? camFocus : all.Aggregate(Vector2.Zero, (s, u) => s + u.Pos) / all.Count;
    }

    /// The flyer, and the camera raised to its height as it comes down.
    Vector2? Lifted() { filmLift += (Star.Altitude + 1.4f - filmLift) * MathF.Min(1, frameDt * 5); return Star.Pos; }

    /// Morning snow, a shield line, and what comes out of the pines at it.
    Battle TheStoneback()
    {
        var b = Empty(StagedField(9, TerrainParams.Taiga, 0.25f, 0.5f, true));
        var line = Row(b, 0, 0, 12, 36, "men_at_arms", "manor_foot", "men_at_arms");
        var troll = One(b, Place.Stoneback, "troll", 0.5f, 13.5f).Squad!;
        Send(new[] { troll }, line[1]);
        return b;
    }

    /// Two hosts drawn up, sixty metres apart.
    static Battle TheHosts()
    {
        var b = Empty(StagedField(8.2f));
        Row(b, 0, -28, 15, 60, "manor_foot", "men_at_arms", "men_at_arms", "manor_foot");
        Row(b, 0, -44, 15, 30, "crossbowmen", "crossbowmen");
        Row(b, 1, 28, 15, 60, "greatswords", "vespra_billmen", "greatswords", "vespra_billmen", "greatswords");
        Row(b, 1, 44, 15, 60, "longbowmen", "greatswords", "greatswords", "longbowmen");
        Row(b, 1, 64, 12, 36, "hobilars", "vespra_lancers", "hobilars");
        return b;
    }

    /// Our horse at the gallop, a red line waiting for them.
    static Battle TheCharge()
    {
        var b = Empty(StagedField(16.8f));
        var line = Row(b, 1, 4, 16, 48, "greatswords", "vespra_billmen", "greatswords");
        Send(Row(b, 0, -38, 12, 36, "vespra_lancers", "vespra_lancers"), line[1]);
        Roll(b, 1.3f);
        return b;
    }

    /// A castle, ladders up, a breach open and the engines at work.
    static Battle TheSiege()
    {
        var mine = new ArmySpec("", 0, new[] { new Company("men_at_arms", 60, "infantry", 1), new Company("manor_foot", 60, "infantry", 2), new Company("men_at_arms", 60, "infantry", 3), new Company("crossbowmen", 40, "archers", 4) });
        var theirs = new ArmySpec("", 1, new[] { new Company("vespra_billmen", 50, "infantry", 1), new Company("greatswords", 40, "infantry", 2), new Company("longbowmen", 40, "archers", 3) });
        var b = new Battle(12, mine, theirs, new BattleOptions
        {
            Siege = true, FortressKind = FortressKind.Castle, WallsLevel = 2, Breaches = 1, Ladders = 3, WallHp = 400, AutoPlayer = true, PlayerOnFoot = true, NoRout = true, Cap = 400,
            Weather = new Weather(15.5f, 0, 0.1f), Ground = TerrainParams.Meadow,
            Engines = { new EngineSpec { Team = 0, Id = "mangonel" }, new EngineSpec { Team = 0, Id = "trebuchet" } },
        });
        Empty(b);
        Roll(b, 34);
        return b;
    }

    /// Moonlight, and a great many small feet.
    Battle TheKobs()
    {
        var b = Empty(StagedField(20.8f, TerrainParams.Farmland with { Bushes = 60 }, 0.05f));
        var line = Row(b, 0, -22, 14, 42, "men_at_arms", "manor_foot");
        var kobs = Row(b, 1, 9, 12, 84, "goblin", "goblin", "goblin", "goblin", "goblin");
        Send(kobs, line[0]);
        filmStars[Place.Kobs] = kobs[2].Units[6];
        return b;
    }

    /// High ground, and wings over it.
    Battle TheWyrms()
    {
        var b = Empty(StagedField(11, TerrainParams.Highlands, 0.1f));
        var line = Row(b, 0, 0, 12, 36, "men_at_arms", "longbowmen", "men_at_arms");
        var star = One(b, Place.Wyrms, "wyvern", 0, 30);
        var more = b.AddSquad(1, Troops.Get("wyvern"), 3, new Vector2(6, 46), 3, -Vector2.UnitY);
        Send(new[] { star.Squad!, more }, line[1]);
        Roll(b, 0.6f);
        return b;
    }

    /// A dim wood, and the widow at home.
    Battle TheBrood()
    {
        var b = Empty(StagedField(17.4f, TerrainParams.Forest, 0.2f));
        var line = Row(b, 0, -4, 12, 36, "men_at_arms", "manor_foot");
        var star = One(b, Place.Brood, "brood_mother", 0, 13);
        var young = b.AddSquad(1, Troops.Get("spider"), 16, new Vector2(0, 17), 8, -Vector2.UnitY);
        Send(new[] { star.Squad!, young }, line[0]);
        return b;
    }

    /// Fog, and the last war's men up again behind the one who called them.
    Battle TheDead()
    {
        var b = Empty(StagedField(20.8f, TerrainParams.Badlands, 0.25f));
        var line = Row(b, 0, -20, 14, 42, "men_at_arms", "manor_foot");
        var dead = Row(b, 1, 20, 12, 48, "skeleton", "ghoul", "skeleton");
        dead.AddRange(Row(b, 1, 27, 6, 6, "death_knight"));
        Send(dead, line[0]);
        var star = One(b, Place.Dead, "necromancer", 0, 12.5f);
        Send(new[] { star.Squad! }, line[0]);
        return b;
    }

    /// Rain, rune singers behind the shields, and a red host that should have stayed in bed.
    static Battle TheMagic()
    {
        var b = Empty(StagedField(15, FilmGround, 0.15f, 0.8f));
        Row(b, 0, -8, 12, 36, "men_at_arms", "manor_foot", "men_at_arms");
        b.AddSquad(0, Troops.Get("galdr_masters"), 14, new Vector2(0, -14), 7, Vector2.UnitY);
        var red = Row(b, 1, 30, 14, 56, "greatswords", "vespra_billmen", "greatswords");
        Send(red, b.SquadsOf(0).First());
        Roll(b, 1.6f);
        return b;
    }

    /// One knight with the blade alight, and a ring of men who wish they had not come.
    static Battle TheKnight()
    {
        var b = StagedField(16.8f, aura: 4);
        b.Player.Pos = Vector2.Zero;
        b.Player.Facing = b.Player.Heading = b.Player.ViewFacing = b.Player.ViewHeading = MathHelper.PiOver2;
        b.Player.Hp = 4000;
        b.Input = new PlayerInput { Facing = MathHelper.PiOver2, Dir = AttackDir.Right };
        Row(b, 0, -9, 12, 36, "men_at_arms", "men_at_arms");
        var foes = b.AddSquad(1, Troops.Get("brevon_fyrd"), 5, new Vector2(0, 5.5f), 5, -Vector2.UnitY);
        Row(b, 1, 15, 12, 48, "greatswords", "vespra_billmen", "greatswords");
        foes.Order = Order.Charge;
        return b;
    }

    /// The company, and a thing three times its height.
    Battle TheGiant()
    {
        var b = Empty(StagedField(9.5f, FilmGround));
        Row(b, 0, -22, 12, 36, "men_at_arms", "manor_foot", "men_at_arms", "manor_foot");
        var star = One(b, Place.Giant, "hill_giant", 0, 8);
        star.Hp = 9000; // until we say so
        Send(new[] { star.Squad! }, b.SquadsOf(0).First());
        return b;
    }
}
