using Microsoft.Xna.Framework;

namespace Ironfield;

/// BattleScreen: the opening film's places (docs/pre-demo/FIRST_HOUR.md). Sergeant Alden tells the new captain, at a campfire
/// tonight, how the company lost the last one: the fire, the battle he remembers (browned, so it reads as the past), the graves
/// that evening, and the fire again. The fire and the graves are posed: their men stand where they are put and nothing fights.
partial class BattleScreen
{
    enum Place { None, Camp, Past, Graves }
    Place filmPlace;
    Battle? campSet, warSet, graveSet;
    CampStage? propShop;
    readonly List<CampProp3D> filmProps = new();
    Unit? alden;

    /// The middle of the posed scenes, where the fire burns or the graves lie.
    static readonly Vector2 Hearth = new(0, -20);
    /// Where you sit at the fire. You are never drawn there: your origin and face are not chosen yet, so the camera is your eyes.
    static readonly Vector2 Seat = Hearth + new Vector2(2.3f, -0.9f);
    static readonly Color Firelight = new(255, 150, 66);

    public void BeginOpeningFilm(Action done)
    {
        var rng = new Random(21);
        int men = Math.Min(260, Settings.Current.BattleSize / 2);
        campaignBattle = null; memory = null; firstFight = null; battleTutStep = -1; lastQuickConfig = null;
        replaySaved = true; // not a battle of yours
        campSet = PosedField(22.5f);
        graveSet = PosedField(16.6f);
        warSet = new Battle(21, Armies.Divide(Armies.Large(rng, 3, 0, men)), Armies.Divide(Armies.Large(rng, 3, 1, men * 4 / 3)),
            new BattleOptions { AutoPlayer = true, Weather = new Weather(8.2f, 0, 0.1f), Cap = men * 3, Ground = TerrainParams.Meadow with { Layouts = new[] { FieldLayout.Open } } });
        PoseCamp(campSet);
        PoseGraves(graveSet);
        battle = campSet;
        const string A = "SERGEANT ALDEN";
        Film(new List<FilmShot>
        {
            // Tonight.
            new(5.2f, At(Place.Camp, () => Aim(Hearth, 1.75f, 0.24f, 19, 36)), "SIT DOWN. BEFORE YOU LEAD THIS COMPANY, HEAR HOW WE LOST OUR LAST CAPTAIN.", Turn: 0.03f, Push: -0.04f, Speaker: A, Card: "THE COMPANY'S CAMP", Under: "TONIGHT"),
            new(5.0f, At(Place.Camp, () => FromSeat()), "THE NAME WAS ORRIN. I WAS ORRIN'S SERGEANT FOR SIX YEARS.", Turn: 0.015f, Push: -0.03f, Speaker: A),
            // Last autumn.
            new(5.4f, At(Place.Past, () => Over(0.30f, 120, 1.2f)), "LAST AUTUMN THE KINGDOM OF BREVON WENT TO WAR WITH VESPRA.", Turn: 0.05f, Push: -0.05f, Run: 1.2f, Speaker: A, Card: "ALDEN'S STORY", Under: "LAST AUTUMN"),
            new(4.8f, () => FilmAim(0, 10, -0.9f, 0.10f, 46), "BREVON HIRED US TO FIGHT FOR THEM. THAT'S US AND THEM, IN BLUE.", Turn: 0.10f, Push: -0.05f, With: 0, Run: 1.2f, Speaker: A),
            new(4.8f, () => FilmAim(1, 12, 1.1f, 0.10f, 62), "VESPRA CAME IN RED, AND THERE WERE FAR MORE OF THEM.", Turn: -0.09f, Push: -0.06f, With: 1, Run: 1.2f, Speaker: A),
            new(5.2f, () => Face(battle.Player, -0.6f), "I ASKED ORRIN TO PULL US BACK. ORRIN SAID WE'D TAKEN THE MONEY, SO WE WOULD STAND.", Turn: 0.05f, Push: -0.03f, Follow: true, Speaker: A),
            new(4.2f, () => Horse(1, 0.07f, 48), "SO WE STOOD, AND THEY CAME AT US.", Turn: -0.12f, Push: -0.06f, Contact: true, Run: 1.5f, Speaker: A),
            new(4.6f, () => Hot(0.08f, 30, 0.5f, 26), "WE HELD THEM ALL MORNING.", Turn: 0.14f, Push: -0.05f, Speaker: A),
            new(4.6f, () => Hot(0.06f, 24, 2.3f, 24), "ORRIN FOUGHT IN THE FRONT RANK, WHERE EVERYONE COULD SEE.", Turn: 0.08f, Push: -0.08f, Speaker: A),
            new(4.8f, () => Over(0.42f, 110, 0.6f), "BY NOON VESPRA HAD HAD ENOUGH. BREVON WON.", Turn: 0.08f, Push: 0.05f, Tilt: 0.02f, Speaker: A),
            // That evening.
            new(5.2f, At(Place.Graves, () => Aim(Hearth, 1.2f, 0.20f, 20, 36)), "WE BURIED FORTY OF OUR OWN BEFORE DARK.", Turn: 0.05f, Push: -0.04f, Speaker: A, Card: "", Under: "THAT EVENING"),
            new(5.0f, () => Aim(Hearth + new Vector2(0, 1), 1.5f, 0.17f, 7.5f, 32), "ORRIN WAS THE LAST OF THEM. WE HAVEN'T HAD A CAPTAIN SINCE.", Turn: -0.03f, Push: -0.03f, Speaker: A),
            // Tonight again.
            new(4.8f, At(Place.Camp, () => Aim(Hearth, 0.9f, 0.16f, 15, 36)), "THE ONES WHO LIVED ARE ROUND THIS FIRE. THEY'LL FOLLOW SOMEONE WHO CAN KEEP THEM FED AND ALIVE.", Turn: 0.03f, Push: -0.03f, Speaker: A, Under: "TONIGHT"),
            new(5.4f, () => FromSeat(), "I KEPT ORRIN'S SWORD. TAKE IT, AND THE COMPANY IS YOURS.", Turn: 0.02f, Push: -0.05f, Speaker: A),
        }, () => { campSet = warSet = graveSet = null; filmProps.Clear(); filmPlace = Place.None; done(); });
    }

    /// The camera close on one man's face and chest, `turn` to the side of the way he looks.
    bool Face(Unit u, float turn)
    {
        if (!u.Active) return Hot(0.1f, 26, 0.5f, 28);
        Aim(u.Pos, u.Facing + MathF.PI + turn, 0.03f, u.Mounted ? 10.5f : 6.5f, 30);
        camYaw = u.Facing + MathF.PI + turn; // the men beside him may be in the way: he is what we came to see
        filmLift = u.Mounted ? 1.9f : 1.15f;
        return true;
    }

    /// Through your eyes: Alden across the corner of the fire, looking at you.
    bool FromSeat(float lift = 1.15f)
    {
        var d = alden!.Pos - Seat;
        SetCommand(true); blend = 1;
        camFocus = alden.Pos; camYaw = MathF.Atan2(d.Y, d.X); filmLift = lift;
        camPitch = MathF.Asin(Math.Clamp((1.3f - lift) / d.Length(), 0, 0.5f)); zoom = d.Length(); pressFov = 42;
        return true;
    }

    /// Go to a place, then set the camera there.
    Func<bool> At(Place place, Func<bool> then) => () =>
    {
        filmPlace = place;
        battle = place switch { Place.Camp => campSet!, Place.Graves => graveSet!, _ => warSet! };
        SetWorld();
        filmProps.Clear();
        if (place == Place.Camp) CampDressing(); else if (place == Place.Graves) GraveDressing();
        return then();
    };

    bool FilmPosed => film != null && filmPlace is Place.Camp or Place.Graves && firstFight == null;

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

    /// Rows of fresh graves, and the men standing at the head of them.
    void PoseGraves(Battle b)
    {
        b.Player.Fled = true;
        b.Units.Remove(b.Player); // you were not there
        Turn(b.Spawn(AldenType, 0, null, Hearth + new Vector2(0, 2.6f)), Hearth, seated: true);
        for (int i = 0; i < 9; i++)
            Put(b, i % 2 == 0 ? "brevon_fyrd" : "men_at_arms", Hearth + new Vector2((i - 4) * 1.5f + (i % 2) * 0.3f, 5.2f + (i % 3) * 0.7f), Hearth);
    }

    void Prop(string kind, float x, float z, float turn, Color tint)
    {
        var at = Hearth + new Vector2(x, z);
        filmProps.Add(new(kind, new Vector3(at.X, battle.Terrain.Height(at), at.Y), turn, tint));
    }

    void CampDressing()
    {
        var canvas = new Color(196, 182, 152);
        for (int i = 0; i < 6; i++) Prop("tent", -9.5f + i * 3.7f, 8.5f + (i % 2) * 1.4f, MathF.PI + (i - 2.5f) * 0.09f, i % 2 == 0 ? canvas : Kit.Mul(canvas, 0.86f));
        Prop("tent", -9, 1.5f, 1.8f, canvas);
        Prop("tent", 9.2f, 1.8f, -1.8f, Kit.Mul(canvas, 0.9f));
        Prop("wagon", 8.2f, 6.2f, -0.5f, canvas);
        Prop("spears", -5.2f, 5.2f, 0.3f, Style.Sides[0].Cloth);
        Prop("barrels", 5.2f, 4.8f, 0.2f, Color.White);
        Prop("sacks", -5.6f, 2.8f, 0.5f, Color.White);
        Prop("log", -3.6f, 0.2f, 1.4f, Color.White);
        Prop("hearth", 0, 0, 0, Color.White);
    }

    void GraveDressing()
    {
        for (int row = 0; row < 5; row++)
            for (int i = 0; i < 10; i++)
                if (row > 2 || i is not (4 or 5)) Prop("grave", (i - 4.5f) * 1.5f, -row * 2.9f, Ease.Hash(row * 17 + i) * 0.16f - 0.08f, Color.White);
        Prop("grave", 0, 0.2f, 0, Kit.Gilt); // Orrin's, with the helm on it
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
        if (!FilmPosed || filmPlace != Place.Camp) return;
        float t = Ui.Instant ? filmT : realTime, flick = 1 + 0.10f * MathF.Sin(t * 11) + 0.07f * MathF.Sin(t * 17.3f);
        AddGlow(Hearth, 1.1f, Firelight, 1.7f * flick, 9);
        AddGlow(Hearth, 3.2f, new Color(255, 120, 50), 0.6f * flick, 18);
    }

    void FilmFlames()
    {
        if (!FilmPosed || filmPlace != Place.Camp) return;
        Spray(Hearth, 0.30f, 2, new Color(255, 196, 84), 0.45f, 0.55f, 0.16f, heavy: false, grow: -0.12f, fall: -1.6f);
        Spray(Hearth, 0.22f, 2, new Color(255, 120, 40), 0.5f, 0.7f, 0.20f, heavy: false, grow: -0.12f, fall: -1.5f);
        if (filmClock * 60 % 6 < 1) Spray(Hearth, 0.9f, 1, new Color(255, 170, 90), 0.6f, 2.2f, 0.045f, heavy: false, fall: -0.9f);
    }
}
