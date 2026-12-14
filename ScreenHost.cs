using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Ironfield;

/// The MonoGame Game: owns the device and everything the screens share (art, font, shaders, controls),
/// switches between the title, campaign map and battle screens, and hands battles between the campaign and the battle screen.
sealed partial class ScreenHost : Game
{
    public SpriteBatch Sb = null!;
    public Art Art = null!;
    public PixelFont Font = null!;
    public Shading? Shading;
    public MeshKit3D? MeshKit;
    // Read on workers while the window opens (no GPU calls in them).
    readonly Task<MeshKit3D?> meshes = Task.Run(MeshKit3D.TryLoad);
    readonly Task<SpriteSheet> spriteSheet = Task.Run(() => new SpriteSheet());
    public readonly Controls Ctl = Controls.Load();
    GpuReport? gpuReport;
    // LOW (flat sprites) is only the fallback for a card that cannot run the shaders, never a saved choice.
    public Quality Quality = Enum.TryParse<Quality>(Settings.Current.Quality, out var q0) ? q0 == Quality.Low ? Quality.Medium : q0 : Quality.High;
    public AudioEngine? Audio;
    public SettingsScreen SettingsPanel = null!;
    readonly GraphicsDeviceManager gdm;

    enum Mode { Title, Map, Battle, Loading }
    Mode mode = Mode.Title;
    // The screen last drawn and when it changed: each new screen rises out of black (docs/archive/VISUALS.md V6).
    Mode shown = Mode.Title;
    float fadeAt = -10;
    // The plate over a battle's opening fade: its name, then the ground and weather.
    string plateName = "", plateNote = "";
    Ui fadeUi = null!;
    BattleScreen battle = null!;
    MapScreen map = null!;
    TitleScreen title = null!;
    Campaign? campaign;
    BattleSetup? setup;

    // Debug: IRONFIELD_CAMPAIGN_SHOTS=/dir walks through the campaign screens, saving a PNG of each, then quits.
    readonly string? campaignShots = Environment.GetEnvironmentVariable("IRONFIELD_CAMPAIGN_SHOTS") is { Length: > 0 } cs ? cs : null;
    static readonly bool mapBench = Environment.GetEnvironmentVariable("IRONFIELD_MAP_BENCH") == "1";
    int mapBenchStage, mapBenchFrames;
    long lastAllocBytes;
    int cStage, shotFrames;
    bool shotInventory; bool shotMarket; bool shotQuests; bool shotQuestMap;
    int townShot;
    static readonly (string Name, string Tab, string Where)[] TownShots =
    {
        ("town-street", "", "town"), ("castle-street", "", "castle"), ("village-street", "", "village"), ("town-train", "TRAIN", "town"), ("town-recruit", "RECRUIT", "town"), ("town-beast", "BEAST", "town"), ("town-hire", "MERCENARIES", "town"), ("town-tavern", "TAVERN", "town"), ("town-arena", "ARENA", "town"),
        ("town-market", "MARKET", "town"), ("town-workshop", "WORKSHOP", "town"), ("town-food", "FOOD", "town"), ("town-rest", "REST", "town"),
        ("town-hall", "HALL", "town"), ("town-armourer", "ARMOURER", "town"), ("castle-muster", "MUSTER", "castle"), ("castle-esquires", "ESQUIRES", "castle"), ("town-captives", "CAPTIVES", "town"), ("town-contract", "CONTRACT", "town"), ("castle-rest", "REST", "castle"), ("castle-contract", "CONTRACT", "castle"), ("town-signed", "SIGNED", "town"), ("town-handin", "HANDIN", "town"), ("town-paid", "PAID", "town"),
        ("village-recruit", "RECRUIT", "village"), ("village-forage", "FORAGE", "village"), ("village-elders", "ELDERS", "village"),
        ("fief-fief", "FIEF", "fief"), ("fief-garrison", "GARRISON", "fief"), ("upgrade-tree", "UPGRADE", "town"), ("party-board", "PARTY", "town"),
    };
    /// Debug: with IRONFIELD_TOWN_ONLY=1 a campaign shots run saves only the settlement screen's tabs (`town-*.png` and the like).
    static readonly bool townOnly = Environment.GetEnvironmentVariable("IRONFIELD_TOWN_ONLY") == "1";
    static readonly string? townCulture = Environment.GetEnvironmentVariable("IRONFIELD_TOWN_CULTURE");
    /// Debug: with IRONFIELD_STREET_ONLY=1 a campaign shots run saves only the bare streets of a town, castle and village by day,
    /// dusk and night (and the town in winter), as `street-<culture>-<place>-<when>.png`; IRONFIELD_TOWN_CULTURE paints them as that
    /// people (or subculture) builds. For the street art (MapScreen.Street*.cs).
    static readonly bool streetOnly = Environment.GetEnvironmentVariable("IRONFIELD_STREET_ONLY") == "1";
    static readonly (string Where, int Hour, bool Winter)[] StreetShots =
    {
        ("town", 11, false), ("town", 18, false), ("town", 23, false), ("castle", 11, false), ("castle", 18, false), ("castle", 23, false),
        ("village", 11, false), ("village", 18, false), ("village", 23, false), ("town", 11, true),
    };
    /// Debug: with IRONFIELD_MAP_ONLY=1 a campaign shots run saves only the map: the overview, the land and its life, each kind of country.
    static readonly bool mapOnly = Environment.GetEnvironmentVariable("IRONFIELD_MAP_ONLY") == "1";
    /// Debug: with IRONFIELD_SAVES_ONLY=1 a campaign shots run writes a few saves (with their map pictures) into IRONFIELD_SAVES,
    /// and a second campaign's, then saves the save screens: `campaign-save-as.png`, `campaign-load.png`.
    static readonly bool savesOnly = Environment.GetEnvironmentVariable("IRONFIELD_SAVES_ONLY") == "1";
    static readonly bool legendsOnly = Environment.GetEnvironmentVariable("IRONFIELD_LEGENDS_ONLY") == "1";
    /// Debug: with IRONFIELD_CAMP_ONLY=1 a campaign shots run saves only the camp (docs/archive/COMPANY.md C5): by day after a
    /// won field, at night, at dusk after a lost one, and a man's page (`campaign-camp-*.png`, `campaign-man.png`).
    static readonly bool campOnly = Environment.GetEnvironmentVariable("IRONFIELD_CAMP_ONLY") == "1";
    int campShot;
    /// Debug: with IRONFIELD_EVENTS_ONLY=1 a campaign shots run saves only the event book (docs/pre-demo/EVENTS.md EV3): a camp
    /// event with two faces, a lord's, a check, a barred choice, the outcome pages, and one page for each painted scene.
    static readonly bool eventsOnly = Environment.GetEnvironmentVariable("IRONFIELD_EVENTS_ONLY") == "1";
    int eventShot;
    /// Debug: with IRONFIELD_ENCOUNTER_ONLY=1 a campaign shots run saves only the encounter scene: brigands by day and night,
    /// a lord, a troll, the dead, a holdout (`campaign-encounter-<name>.png`).
    static readonly bool encounterOnly = Environment.GetEnvironmentVariable("IRONFIELD_ENCOUNTER_ONLY") == "1";
    /// Debug: IRONFIELD_TALK_ONLY=1 with IRONFIELD_CAMPAIGN_SHOTS saves only the audiences (`talk-<what>-<people>.png`).
    static readonly bool talkOnly = Environment.GetEnvironmentVariable("IRONFIELD_TALK_ONLY") == "1";
    int talkShot;
    int encounterShot;
    int saveShot;
    /// Debug: IRONFIELD_PLACES=1 (or a filter: a style id's part, e.g. "steppe") with IRONFIELD_CAMPAIGN_SHOTS saves only the
    /// settlements close up, one of each style and kind, labels and parties hidden (docs/archive/SETTLEMENTS.md).
    static readonly string? placesOnly = Environment.GetEnvironmentVariable("IRONFIELD_PLACES");
    List<(string Name, Settlement Place, string Variant)>? placeShots;
    string? fieldShot; // a battlefield of the place's people, staged and waiting for its frames (SM6)
    int placeShot;
    string? pendingShot;
    KeyboardState kb;
    MouseState ms;

    public ScreenHost()
    {
        CampStage.Preload();
        LegendArchive.Live = true;
        var s = Settings.Current;
        var (winW, winH) = WindowSize(s);
        if (Environment.GetEnvironmentVariable("IRONFIELD_RES") is { Length: > 0 } resEnv)
        {
            var rp = resEnv.ToLowerInvariant().Split('x');
            if (rp.Length == 2 && int.TryParse(rp[0], out var rw) && int.TryParse(rp[1], out var rh) && rw >= 320 && rh >= 240)
            { winW = rw; winH = rh; }
        }
        gdm = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = winW, PreferredBackBufferHeight = winH, GraphicsProfile = GraphicsProfile.HiDef,
            IsFullScreen = s.Fullscreen, SynchronizeWithVerticalRetrace = s.VSync,
        };
        bool anyShots = Environment.GetEnvironmentVariable("IRONFIELD_SHOTS") is { Length: > 0 }
            || Environment.GetEnvironmentVariable("IRONFIELD_CAMPAIGN_SHOTS") is { Length: > 0 }
            || Environment.GetEnvironmentVariable("IRONFIELD_CREATOR_SHOTS") is { Length: > 0 }
            || Environment.GetEnvironmentVariable("IRONFIELD_TITLE_SHOTS") is { Length: > 0 }
            || BattleScreen.BrollActive || Clip.On;
        gdm.HardwareModeSwitch = !s.Borderless;
        IsFixedTimeStep = anyShots && !BattleScreen.BrollActive && !Clip.On;
        if (Clip.On) { InactiveSleepTime = TimeSpan.Zero; gdm.SynchronizeWithVerticalRetrace = false; gdm.IsFullScreen = false; }
        Window.AllowUserResizing = true;
        Window.Title = "Ironfield";
        Window.TextInput += (_, e) => { if (Ui.Typed.Count < 32) Ui.Typed.Enqueue(e.Character); };
        if (OperatingSystem.IsWindows()) WinTime.Begin();
    }

    /// The back buffer asked for: the chosen size, or the desktop's own (always so when borderless).
    static (int, int) WindowSize(Settings s)
    {
        if (s.Width > 0 && !(s.Fullscreen && s.Borderless)) return (s.Width, s.Height);
        var d = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
        return (d.Width, d.Height);
    }

    /// Apply resolution, fullscreen and vsync from the settings.
    public void ApplyVideo()
    {
        var s = Settings.Current;
        (gdm.PreferredBackBufferWidth, gdm.PreferredBackBufferHeight) = WindowSize(s);
        gdm.HardwareModeSwitch = !s.Borderless;
        gdm.IsFullScreen = s.Fullscreen;
        gdm.SynchronizeWithVerticalRetrace = s.VSync;
        gdm.ApplyChanges();
    }

    /// A clip script counts as the player at the window (Clip.cs).
    public new bool IsActive => Clip.On || base.IsActive;

    public void OpenSettings() => SettingsPanel.Open = true;

    protected override void LoadContent()
    {
        Sb = new SpriteBatch(GraphicsDevice);
        if (FrameProf.On) GraphicsDevice.Metrics = new GraphicsMetrics();
        Art = new Art(GraphicsDevice, spriteSheet.GetAwaiter().GetResult());
        if (Environment.GetEnvironmentVariable("IRONFIELD_DUMP_ATLAS") is { Length: > 0 } atlasPath)
        {
            using var file = File.Create(atlasPath); // debug: inspect the generated sprite sheet
            Art.Atlas.SaveAsPng(file, Art.Atlas.Width, Art.Atlas.Height);
        }


        Font = new PixelFont(GraphicsDevice);
        SettingsPanel = new SettingsScreen(this); // needs Sb and Font
        fadeUi = new Ui(Sb, Art, Font);
        if (Environment.GetEnvironmentVariable("IRONFIELD_QUALITY") is { Length: > 0 } q && Enum.TryParse<Quality>(q, true, out var qv)) Quality = qv;
        string? shaderError = null;
        try { Shading = new Shading(GraphicsDevice); Shading.WarmUp(); }
        catch (Exception e) { Console.WriteLine("shaders unavailable: " + e.Message); Quality = Quality.Low; shaderError = e.Message; }
        MeshKit = meshes.GetAwaiter().GetResult();
        if (Shading != null && MeshKit != null) Portrait3D.Now = new(GraphicsDevice, Shading, MeshKit, () => Quality != Quality.Low);
        if (Environment.GetEnvironmentVariable("IRONFIELD_TROOPS") is { Length: > 0 } troopDir)
        {
            TroopSheet.Write(GraphicsDevice, Art, Shading, MeshKit, troopDir); // debug: every troop as a transparent PNG
            Environment.Exit(0);
        }
        if (Environment.GetEnvironmentVariable("IRONFIELD_ITEMS") is { Length: > 0 } itemDir && Portrait3D.Now is { } pics)
        {
            // debug: the hover pictures of the captain's gear (`Portrait3D.Item`), one PNG a piece; IRONFIELD_ITEMS_ONLY=a,b narrows them
            Directory.CreateDirectory(itemDir);
            var only = Environment.GetEnvironmentVariable("IRONFIELD_ITEMS_ONLY")?.Split(',');
            var pieces = Gear.All.Where(g => !g.Free && (only == null || only.Contains(g.Id))).ToList();
            foreach (var g in pieces) pics.Item(g, 0);
            pics.Flush();
            foreach (var g in pieces) { using var f = File.Create(Path.Combine(itemDir, g.Id + ".png")); var t = pics.Item(g, 0)!; t.SaveAsPng(f, t.Width, t.Height); }
            Environment.Exit(0);
        }
        if (Environment.GetEnvironmentVariable("IRONFIELD_FACES") is { Length: > 0 } facesDir)
        {
            TroopSheet.Faces(GraphicsDevice, Art, Shading, MeshKit, facesDir); // debug: portraits beside the figures made from them
            Environment.Exit(0);
        }
        if (Environment.GetEnvironmentVariable("IRONFIELD_ANIM") is { Length: > 0 } animDir)
        {
            AnimSheet.Write(GraphicsDevice, Art, Shading, animDir, Environment.GetEnvironmentVariable("IRONFIELD_ANIM_ONLY") ?? ""); // debug: the animation strips
            Environment.Exit(0);
        }
        if (Environment.GetEnvironmentVariable("IRONFIELD_ARMOR_SHEET") is { Length: > 0 } armorDir)
        {
            AnimSheet.WriteArmorShowcase(GraphicsDevice, Art, Shading, armorDir);
            Environment.Exit(0);
        }
        if (Environment.GetEnvironmentVariable("IRONFIELD_FACE_SHEET") is { Length: > 0 } faceDir)
        {
            AnimSheet.WriteFaceShowcase(GraphicsDevice, Art, Shading, faceDir);
            Environment.Exit(0);
        }
        if (GpuReport.Requested) { InactiveSleepTime = TimeSpan.Zero; gpuReport = new GpuReport(this, Shading != null, shaderError); }

        Audio = new AudioEngine();
        AudioEngine.Current = Audio;
        Ui.OnClick = () => Audio.Play(Cue.Click, 0.6f);
        Ui.OnHover = () => Audio.Play(Cue.Hover, 0.5f);
        battle = new BattleScreen(this);
        battle.Load();
        battle.OnCampaignBattleOver = FinishCampaignBattle;
        battle.OnTitle = ToTitle;
        battle.OnQuickSetup = OpenQuickBattle;
        map = new MapScreen(GraphicsDevice, Sb, Art, Font, Shading, MeshKit, Ctl) { OnBattle = StartCampaignBattle, OnTitle = ToTitle, OnSettings = OpenSettings };
        map.OnLoadSave = LoadSave;
        title = new TitleScreen(this);
        if (battle.HasShots) mode = Mode.Battle;
        if (campaignShots != null) StartCampaign(3);
        if (mapBench) { InactiveSleepTime = TimeSpan.Zero; gdm.SynchronizeWithVerticalRetrace = false; gdm.ApplyChanges(); StartCampaign(3); }
        if (Environment.GetEnvironmentVariable("IRONFIELD_ARENA") is { Length: > 0 } arenaSpec)
        {
            if (QuickBattleConfig.ParseArenaEnv(arenaSpec) is { } acfg) QuickBattle(acfg);
            else OpenQuickBattle(QuickBattleConfig.FromPreset("AI ARENA"));
            return;
        }
        if (Environment.GetEnvironmentVariable("IRONFIELD_DUEL") is { Length: > 0 } duelSpec)
        {
            if (QuickBattleConfig.ParseDuelEnv(duelSpec) is { } dcfg) QuickBattle(dcfg);
            else OpenQuickBattle(QuickBattleConfig.FromPreset("DUEL"));
            return;
        }
        if (Clip.On) return; // the script says what opens
        if (SetPieceAsked is var (id, birth)) { SetPieceAsked = null; StartSetPiece(id, birth); return; }
        if (mode == Mode.Title && gpuReport == null && title.ShotsDir == null) Boot();
    }

    // ---------- modes ----------

    /// A new campaign; `making` is the captain from the character creator (it also chose the road, so no road event).
    /// The world is made on a worker thread behind the loading screen (it takes several seconds); shots runs make it at once.
    public void StartCampaign(int seed, int realm = 0, CaptainMaking? making = null, bool story = false)
    {
        Campaign Make()
        {
            loadStage = "SHAPING THE LAND AND ITS REALMS";
            var c = Campaign.New(seed, realm, making);
            if (story) c.StartOpening(); // Act 1: you and your neighbours, the raid first
            if (campaignShots == null && making == null) c.OfferRoad(); // the first choice: how the captain fights (P5)
            if (campaignShots == null || openingOnly) c.S.Hours = MorningStart; // the first thing seen of the land is by daylight
            if (campaignShots == null && !story && !Settings.Current.TutorialDone) c.BeginTutorial(); // first-campaign interactive tutorial
            return c;
        }
        if (campaignShots != null)
        {
            campaign = Make();
            if (Environment.GetEnvironmentVariable("IRONFIELD_MAP_HOUR") is { Length: > 0 } hour) campaign.S.Hours = double.Parse(hour, System.Globalization.CultureInfo.InvariantCulture); // shots at a chosen hour
            map.Open(campaign); mode = Mode.Map; return;
        }
        newCampaign = true;
        Load(story ? "A NEW CAMPAIGN" : "A NEW SANDBOX", Make);
    }

    // ---------- loading ----------

    Task<(Campaign C, MapScreen.Prepared P)>? loading;
    volatile string loadStage = "";
    // The share of the work behind us once the stage now running ends: the loading screen's blade creeps toward it.
    volatile float loadGoal;

    /// Make a campaign and its map terrain off the main thread while the loading screen shows (`TitleScreen.Loading.cs`);
    /// `Update` opens it when done.
    void Load(string what, Func<Campaign> make)
    {
        loadStage = "";
        loadGoal = 0.6f;
        title.BeginLoading(what);
        mode = Mode.Loading;
        loading = Task.Run(() =>
        {
            var c = make();
            loadStage = "RAISING THE HILLS AND RIVERS";
            loadGoal = 0.95f;
            return (c, MapScreen.Prepare(c));
        });
    }

    /// The loading task finished: open the map, or go back to the title with the reason it failed.
    void FinishLoading()
    {
        var task = loading!;
        loading = null;
        if (task.IsFaulted)
        {
            var e = task.Exception!.GetBaseException();
            Console.WriteLine("campaign failed to load: " + e);
            TitleNote = ("the campaign could not be made: " + e.Message).ToUpperInvariant();
            mode = Mode.Title;
            return;
        }
        campaign = task.Result.C;
        map.Open(campaign, task.Result.P);
        mode = Mode.Map;
        if (newCampaign) OpenNewCampaign();
    }

    /// A message for the title screen (why a save would not load).
    public string TitleNote = "";

    public bool CanContinue => Saves.Latest() != null;

    /// CONTINUE: the newest save of a campaign still at war (Campaign/Saves.cs).
    public void ContinueCampaign()
    {
        if (Saves.Latest() is not SaveEntry latest) return;
        if (LoadSave(latest.Path) is string why) TitleNote = why;
    }

    /// Open a save file behind the loading screen; the reason it cannot be read otherwise (nothing changes then).
    public string? LoadSave(string path)
    {
        if (Saves.Load(path) is not CampaignState s) return (CampaignState.LoadError ?? "the save could not be read").ToUpperInvariant();
        TitleNote = "";
        newCampaign = false;
        Load("THE CAMPAIGN GOES ON", () => { loadStage = "READING THE CHRONICLE"; return new Campaign(s); });
        return null;
    }

    public void QuickBattle()
    {
        battle.NewBattle();
        battle.StartDeployment();
        mode = Mode.Battle;
    }

    public void QuickBattle(QuickBattleConfig cfg)
    {
        battle.BeginQuickBattle(cfg);
        mode = Mode.Battle;
    }

    public void OpenQuickBattle(QuickBattleConfig? cfg = null)
    {
        mode = Mode.Title;
        title.OpenQuickBattle(cfg);
    }

    void StartCampaignBattle(BattleSetup s)
    {
        Saves.Save(campaign!.S, SaveKind.Auto);
        setup = s;
        battle.BeginCampaign(s, campaign!.S);
        mode = Mode.Battle;
        plateName = s.Field != "" ? $"THE BATTLE OF {s.Field.ToUpperInvariant()}" : s.Tournament >= 0 ? "THE LISTS" : $"AGAINST {s.EnemyName.ToUpperInvariant()}";
        plateNote = $"{(s.Options.Ground?.Name ?? "open").ToUpperInvariant()} GROUND, {s.Options.Weather.Describe.ToUpperInvariant()}";
    }

    void FinishCampaignBattle(BattleResult r)
    {
        campaign!.FinishBattle(r, setup!);
        setup = null;
        mode = Mode.Map;
        map.ShowResults();
    }

    public void CycleQuality() => SetPreset(Quality == Quality.High ? Quality.Medium : Quality.High);

    /// Choosing a preset puts the advanced rows back to following it.
    public void SetPreset(Quality q)
    {
        Quality = Shading == null ? Quality.Low : q;
        var s = Settings.Current;
        s.Quality = Quality.ToString();
        s.Shadows = s.EffectsDetail = s.Remains = -1;
    }

    // ---------- the loop ----------

    protected override void Update(GameTime gameTime)
    {
        FrameProf.Begin("update");
        perf.BeginUpdate();
        if (Clip.On && !Clip.Step(this)) { perf.EndUpdate(); SuppressDraw(); return; } // a clip script: its clock, its input (Clip.cs)
        Inp.Focused = IsActive;
        Inp.Settle();
        kb = Inp.Keys(); ms = Inp.Mouse();
        Ctl.Update(kb, ms);
        HandlePerfKeys();
        float dt = Clip.On ? Clip.Dt * Clip.Speed : MathF.Min((float)gameTime.ElapsedGameTime.TotalSeconds, 1 / 30f);
        if (SettingsPanel.Open)
        {
            IsMouseVisible = true;
            SettingsPanel.Update();
            Audio?.Overlay();
            base.Update(gameTime);
            perf.EndUpdate();
            FrameProf.End("update");
            return;
        }
        if (Ctl.Pressed(Act.Graphics))
        {
            CycleQuality();
            if (mode == Mode.Battle) battle.Battle.Log("Graphics: " + Quality switch { Quality.High => "high (shadows, post)", Quality.Medium => "medium (no shadows)", _ => "low (basic)" });
        }
        AudioEngine.Focused = IsActive || Clip.On;
        Audio?.Update(dt);
        Tips.InBattle = mode == Mode.Battle;
        Tips.Taught = mode == Mode.Battle ? battle.InSetPiece || battle.InFirstFight || battle.Teaching || battle.Filming : campaign is { TutorialActive: true } || map.Arriving;
        switch (mode)
        {
            case Mode.Title:
                if (shown != Mode.Title) title.InvalidateSaves();
                IsMouseVisible = !title.MakerPlaying;
                title.Update(dt);
                Audio?.Music(title.MakerPlaying ? MusicTrack.None : title.InCreator ? MusicTrack.Creator : MusicTrack.Title);
                if (title.InCreator)
                {
                    string cc = title.CreatorCulture;
                    Audio?.SetStemWeights(1f, cc is "azure" or "crimson" or "northern" ? 0.9f : 0f, cc is "southern" or "steppe" ? 0.9f : 0f, cc is "league" or "order" ? 0.9f : 0f);
                }
                Audio?.Beds(title.MakerPlaying ? 0 : title.InCreator ? 0.25f : 0.6f, 0, 0);
                break;
            case Mode.Map:
                IsMouseVisible = true;
                if (mapBench) map.BenchStep(mapBenchStage, dt);
                if (campaignShots == null && campaign is { StoryFight.Length: > 0 }) { PlayStoryFight(); break; } // a loaded save still owes it
                map.Update(dt, IsActive);
                map.Soundscape(Audio, dt);
                break;
            case Mode.Loading:
                IsMouseVisible = true;
                Audio?.Beds(0.4f, 0, 0);
                // The work done, the blade's light runs out to the point (about a third of a second), then the map opens.
                if (title.Loading(dt, loading is { IsCompleted: true } ? 1 : loadGoal)) FinishLoading();
                break;
            default: battle.Update(dt); break;
        }
        SetPieceShots();
        if (campaignShots != null) { shotFrames++; if (openingOnly) OpeningShots(); else CampaignShots(); }
        base.Update(gameTime);
        perf.EndUpdate();
        FrameProf.End("update");
    }

    bool wantCursor;
    /// Linux draws its own cursor: on some Fedora sessions (Wayland, a missing cursor theme) SDL's system cursor never shows,
    /// and the whole UI is mouse driven. `IRONFIELD_SYSTEM_CURSOR=1` goes back to the system one.
    static readonly bool SoftCursor = OperatingSystem.IsLinux() && Environment.GetEnvironmentVariable("IRONFIELD_SYSTEM_CURSOR") != "1";

    /// The game's own cursor (docs/DEVELOPING.md, "The cursor"): the shape comes from what the mouse would do, set by the
    /// screen as `Cursors.Want` (battle: attack, move, select, aim, cast, box, turn; map: attack, move, hand), a button under
    /// the mouse makes it the gauntlet, loading shows the hourglass. Drawn in whole pixels over everything, with a soft shadow,
    /// a little darker while the left button is held.
    void DrawCursor()
    {
        var want = Cursors.Want;
        Cursors.Want = CursorKind.Pointer;
        if (Clip.NoCursor || !SoftCursor || !wantCursor || !IsActive) return;
        var m = Inp.Mouse();
        var vp = GraphicsDevice.Viewport;
        if (!vp.Bounds.Contains(m.Position)) return;
        var kind = mode == Mode.Loading ? CursorKind.Wait : want == CursorKind.Pointer && Ui.OverButton ? CursorKind.Hand : want;
        var shape = Cursors.Of(kind);
        var tex = Cursors.Texture(GraphicsDevice, kind);
        int u = Math.Max(2, vp.Height / 360);
        bool down = m.LeftButton == ButtonState.Pressed;
        var at = new Point(m.X - shape.Hot.X * u, m.Y - shape.Hot.Y * u + (down ? u : 0));
        Sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        Sb.Draw(tex, new Rectangle(at.X + u, at.Y + u, shape.W * u, shape.H * u), Color.Black * 0.32f);
        Sb.Draw(tex, new Rectangle(at.X, at.Y, shape.W * u, shape.H * u), down ? new Color(200, 200, 200) : Color.White);
        Sb.End();
    }

    readonly PerfStats perf = new();
    PerfOverlay? perfUi;
    bool prevF8;
    int perfCalls, perfPrims, perfTargets;

    /// F8 cycles the native performance overlay (Off -> Compact -> Full -> Off); Shift+F8 writes a diagnostic report.
    void HandlePerfKeys()
    {
        bool f8 = !Clip.On && kb.IsKeyDown(Keys.F8);
        if (f8 && !prevF8)
        {
            if (kb.IsKeyDown(Keys.LeftShift) || kb.IsKeyDown(Keys.RightShift))
            {
                var pp = GraphicsDevice.PresentationParameters;
                var st = Settings.Current;
                if (perf.SaveReport(mode.ToString(), Quality.ToString(), pp.BackBufferWidth, pp.BackBufferHeight, st.VSync, st.FrameLimit, GraphicsAdapter.DefaultAdapter.Description) is { } file)
                {
                    perfUi ??= new PerfOverlay(Sb, Art, Font);
                    perfUi.NotifySaved(file, Ui.Now);
                }
            }
            else
            {
                var st = Settings.Current;
                st.PerfOverlay = (st.PerfLevel + 1) % 3;
                st.ShowFps = st.PerfOverlay > 0;
                st.Save();
            }
        }
        prevF8 = f8;
    }

    void DrawPerf()
    {
        int level = Settings.Current.PerfLevel;
        if (level <= 0 || Ui.Instant || Clip.On) return;
        perfUi ??= new PerfOverlay(Sb, Art, Font);
        perfUi.Draw(GraphicsDevice, perf, level, mode.ToString(), Quality, mode == Mode.Battle ? battle.LodLevel : 1f, Ui.Now);
    }

    protected override void Draw(GameTime gameTime)
    {
        Portrait3D.Now?.Flush(); // before any sprite batch: it renders into its own targets
        FrameProf.Begin("draw");
        perf.BeginDraw();
        wantCursor = IsMouseVisible; // the cursor is drawn by the game on Linux (see DrawCursor)
        if (SoftCursor) IsMouseVisible = false;
        Ui.Now = Clip.On ? Clip.Now : (float)gameTime.TotalGameTime.TotalSeconds;
        if (Clip.On) Clip.DrawBegin();
        Ui.Instant = campaignShots != null || setPieceShots != null || title.ShotsDir != null || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("IRONFIELD_SHOTS")) || BattleScreen.BrollActive;
        Overflow.Frame(GraphicsDevice.Viewport.Width, GraphicsDevice.Viewport.Height);
        Tips.InBattle = mode == Mode.Battle;
        BannerStage.Render(GraphicsDevice, Shading, MeshKit);
        switch (mode)
        {
            case Mode.Title: title.Draw(); break;
            case Mode.Loading: title.DrawLoading(loadStage); break;
            case Mode.Map:
                try { map.Draw(Quality); }
                catch (Exception e) when (Quality != Quality.Low)
                {
                    Console.WriteLine("shader pipeline failed on the map, falling back: " + e);
                    GraphicsDevice.SetRenderTarget(null);
                    Quality = Quality.Low;
                }
                break;
            default: battle.Draw(); break;
        }
        Fade();
        if (SettingsPanel.Open) SettingsPanel.Draw();
        DrawPerf();
        CaptureShot();
        DrawCursor();
        if (Clip.On) Clip.Capture(GraphicsDevice);
        if (gpuReport != null)
        {
            if (mode != Mode.Battle) QuickBattle();
            else if (gpuReport.Frame(Quality, battle)) Exit();
        }
        Ui.FrameEnd();
        base.Draw(gameTime);
        perf.EndDraw();
        FrameProf.End("draw");
        if (FrameProf.On || Settings.Current.PerfLevel >= 2 || PerfStats.LogOn)
        {
            var m = GraphicsDevice.Metrics;
            perfCalls = (int)m.DrawCount;
            perfPrims = (int)m.PrimitiveCount;
            perfTargets = (int)m.TargetCount;
            if (FrameProf.On)
            {
                FrameProf.Count("drawCalls", m.DrawCount);
                FrameProf.Count("primK", m.PrimitiveCount / 1000);
                FrameProf.Count("targets", m.TargetCount);
                long allocNow = GC.GetTotalAllocatedBytes(false);
                if (lastAllocBytes > 0) FrameProf.Count("allocKB", (allocNow - lastAllocBytes) / 1024);
                lastAllocBytes = allocNow;
            }
        }
        if (mapBench && mode == Mode.Map)
        {
            FrameProf.Tick();
            mapBenchFrames++;
            if (mapBenchFrames == 30) FrameProf.Reset(); // skip warmup
            else if (mapBenchFrames >= 180)
            {
                string[] names = { "map-paused-near", "map-paused-far", "map-speed1-pan", "map-speed8-fast" };
                FrameProf.Flush(names[mapBenchStage]);
                Console.WriteLine($"  render: {map.RenderCost} | GC gen0={GC.CollectionCount(0)} gen1={GC.CollectionCount(1)} gen2={GC.CollectionCount(2)}");
                mapBenchFrames = 0;
                if (++mapBenchStage >= names.Length) Exit();
            }
        }
        else FrameProf.Frame(mode.ToString());
    }

    long frameStart = System.Diagnostics.Stopwatch.GetTimestamp();

    /// Hold the frame back until its share of a second has passed (`Settings.FrameLimit`); never in shots or clips.
    /// Runs after Present so VSync paces at the monitor refresh without sleep-induced missed vblanks; on Windows uses a
    /// high-resolution waitable timer + 1.5 ms spin tail for ~0.01 ms frame-pacing accuracy (no Thread.Sleep jitter).
    void LimitFrames()
    {
        int limit = Settings.Current.FrameLimit;
        if (limit > 0 && !IsFixedTimeStep && !Clip.On)
        {
            long freq = System.Diagnostics.Stopwatch.Frequency;
            long deadline = frameStart + (long)(freq / (double)limit);
            long spinTail = freq * 15 / 10000; // 1.5 ms spin tail absorbs kernel wake-up latency
            long now = System.Diagnostics.Stopwatch.GetTimestamp();
            long rem = deadline - now;
            if (rem > spinTail)
            {
                if (OperatingSystem.IsWindows()) WinTime.SleepTicks(rem - spinTail, freq);
                else Thread.Sleep(Math.Max(1, (int)((rem - spinTail) * 1000 / freq)));
                now = System.Diagnostics.Stopwatch.GetTimestamp();
            }
            while (now < deadline)
            {
                if (deadline - now > spinTail) Thread.Sleep(1);
                else Thread.SpinWait(64);
                now = System.Diagnostics.Stopwatch.GetTimestamp();
            }
        }
        frameStart = System.Diagnostics.Stopwatch.GetTimestamp();
    }

    protected override void EndDraw()
    {
        FrameProf.Begin("present");
        perf.BeginPresent();
        base.EndDraw();
        perf.EndPresent();
        FrameProf.End("present");
        perf.BeginLimit();
        LimitFrames();
        perf.EndLimit();
        perf.EndFrame(Settings.Current.PerfLevel > 0 || PerfStats.LogOn, perfCalls, perfPrims, perfTargets);
    }

    /// Black over a screen that just came up, lifting over 0.35 s (a battle holds it longer under its name plate).
    void Fade()
    {
        if (mode != shown)
        {
            if (mode != Mode.Battle) plateName = "";
            shown = mode;
            fadeAt = Ui.Now;
        }
        if (Ui.Instant) return;
        bool plate = plateName != "" && mode == Mode.Battle;
        float hold = plate ? 1.1f : 0, lift = plate ? 0.7f : 0.35f;
        float t = (Ui.Now - fadeAt - hold) / lift;
        if (t >= 1) { plateName = ""; return; }
        float a = 1 - Ease.InOut(Math.Clamp(t, 0, 1));
        var ui = fadeUi;
        ui.Begin(GraphicsDevice.Viewport, Point.Zero, false);
        ui.Rect(new Rectangle(0, 0, ui.W, ui.H), Color.Black * a);
        if (plate)
        {
            // The name comes up first, then a gilt rule draws out under it, then the ground and weather.
            float since = Ui.Now - fadeAt, ta = Ease.OutCubic(Math.Clamp(since / 0.4f, 0, 1)) * a;
            int cx = ui.W / 2, y = ui.H / 2 - ui.U(24) + (int)((1 - ta) * ui.U(6));
            ui.TextC(plateName, cx, y, Kit.Gilt * ta, 3);
            int w = (int)(ui.TW(plateName, 3) * Ease.OutCubic(Math.Clamp((since - 0.2f) / 0.5f, 0, 1)));
            ui.Rect(new Rectangle(cx - w / 2, y + ui.U(30), w, Math.Max(1, ui.U(1))), Kit.Gilt * (0.7f * a));
            ui.TextC(plateNote, cx, y + ui.U(40), Kit.Parchment * (Math.Clamp((since - 0.4f) / 0.4f, 0, 1) * a), 1);
        }
        ui.End();
    }

    FileStream? brollStream;
    byte[]? brollBuf;

    void CaptureBrollFrame()
    {
        if (!battle.PendingBrollFrame || string.IsNullOrEmpty(battle.BrollOutputDir)) return;
        battle.PendingBrollFrame = false;
        var gd = GraphicsDevice;
        int w = gd.PresentationParameters.BackBufferWidth, h = gd.PresentationParameters.BackBufferHeight;
        if (brollStream == null)
        {
            Directory.CreateDirectory(battle.BrollOutputDir);
            brollStream = File.Create(Path.Combine(battle.BrollOutputDir, "frames.rgba"));
            File.WriteAllText(Path.Combine(battle.BrollOutputDir, "meta.json"), $"{{\"width\":{w},\"height\":{h},\"fps\":{battle.BrollFps}}}");
        }
        int bytes = w * h * 4;
        if (brollBuf == null || brollBuf.Length != bytes) brollBuf = new byte[bytes];
        gd.GetBackBufferData(brollBuf);
        brollStream.Write(brollBuf, 0, bytes);
    }

    protected override void OnExiting(object sender, ExitingEventArgs args)
    {
        Inp.Release();
        if (OperatingSystem.IsWindows()) WinTime.End();
        Clip.Cut();
        brollStream?.Dispose();
        brollStream = null;
        base.OnExiting(sender, args);
    }

    /// Windows high-resolution frame pacing: requests 1 ms process timer resolution and creates a Win10/11
    /// CREATE_WAITABLE_TIMER_HIGH_RESOLUTION waitable timer so frame-limit waits never stall on 15.6 ms ticks.
    static class WinTime
    {
        const uint HighResFlag = 0x00000002, TimerAllAccess = 0x001F0003;
        static bool active;
        static IntPtr timer;
        [System.Runtime.InteropServices.DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint ms);
        [System.Runtime.InteropServices.DllImport("winmm.dll")] static extern uint timeEndPeriod(uint ms);
        [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        static extern IntPtr CreateWaitableTimerExW(IntPtr attr, string? name, uint flags, uint access);
        [System.Runtime.InteropServices.DllImport("kernel32.dll")]
        static extern bool SetWaitableTimer(IntPtr handle, ref long dueTime, int period, IntPtr comp, IntPtr arg, bool resume);
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern uint WaitForSingleObject(IntPtr handle, uint ms);
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);

        public static void Begin()
        {
            if (!active) try { active = timeBeginPeriod(1) == 0; } catch { }
            if (timer == IntPtr.Zero) try { timer = CreateWaitableTimerExW(IntPtr.Zero, null, HighResFlag, TimerAllAccess); } catch { }
        }

        public static void SleepTicks(long ticks, long freq)
        {
            if (timer != IntPtr.Zero)
            {
                long due100ns = -(ticks * 10_000_000L / freq);
                if (due100ns < -1000 && SetWaitableTimer(timer, ref due100ns, 0, IntPtr.Zero, IntPtr.Zero, false))
                {
                    WaitForSingleObject(timer, 100);
                    return;
                }
            }
            Thread.Sleep(1);
        }

        public static void End()
        {
            if (timer != IntPtr.Zero) { try { CloseHandle(timer); } catch { } timer = IntPtr.Zero; }
            if (active) { active = false; try { timeEndPeriod(1); } catch { } }
        }
    }

    void CaptureShot()
    {
        CaptureBrollFrame();
        if (Portrait3D.Now?.Pending == true) return; // soldier pictures still to be made: shoot next frame
        string? name = pendingShot ?? battle.PendingShot ?? title.PendingShot;
        string? dir = campaignShots ?? setPieceShots ?? title.ShotsDir ?? Environment.GetEnvironmentVariable("IRONFIELD_SHOTS");
        if (name == null || string.IsNullOrEmpty(dir)) return;
        if (mode == Mode.Map && map.YardSettling) return; // the next frame has the men in it
        var gd = GraphicsDevice;
        int w = gd.PresentationParameters.BackBufferWidth, h = gd.PresentationParameters.BackBufferHeight;
        var data = new Color[w * h];
        gd.GetBackBufferData(data);
        using var tex = new Texture2D(gd, w, h);
        tex.SetData(data);
        Directory.CreateDirectory(dir);
        using var file = File.Create(Path.Combine(dir, name + ".png"));
        tex.SaveAsPng(file, w, h);
        Overflow.Flush(dir, name);
        // What the frame cost to draw, so a heavy effect shows up between runs (docs/archive/VISUALS.md V8).
        if (mode == Mode.Battle) File.AppendAllText(Path.Combine(dir, "render.txt"), $"{name}: {battle.RenderCost}\n");
        if (mode == Mode.Map && map.RenderCost is { } mc) File.AppendAllText(Path.Combine(dir, "render.txt"), $"{name}: {mc}\n");
        pendingShot = null;
        battle.PendingShot = null;
        title.PendingShot = null;
    }

    int lifeShots;
    double dayHours;

    /// The tavern pictures in a shots run: (culture, hour, winter) for each; a culture with no town of its own borrows one.
    static readonly (string Culture, int Hour, bool Winter)[] TavernLooks =
    {
        ("league", 23, false), ("league", 11, false), ("azure", 23, false), ("azure", 11, false), ("crimson", 23, false), ("crimson", 18, false),
        ("order", 23, false), ("order", 11, false), ("northern", 23, false), ("northern", 11, true), ("southern", 23, false), ("southern", 11, false),
        ("steppe", 23, false), ("steppe", 11, false), ("azure", 23, true),
    };
    int tavernShots = -1;
    double streetHours;
    double tavernHours;
    Settlement? tavernTown;
    string tavernCulture = "";

    /// Gives back the culture a town lent to a tavern picture.
    void RestoreTavernTown()
    {
        if (tavernTown != null) tavernTown.Culture = tavernCulture;
        tavernTown = null;
    }

    /// A staged step of the shots run was refused by the campaign: stop with the reason instead of crashing later.
    void StagingRefused(string why)
    {
        Console.Error.WriteLine($"campaign shots: staged step {cStage} refused ({why})");
        throw new InvalidOperationException("campaign shots staging refused: " + why);
    }

    /// The settlements close up (IRONFIELD_PLACES): the first place of each style and kind, by day.
    void PlaceShots(Campaign c)
    {
        string[] only = placesOnly!.Split(':'); // "steppe:field": a style id's part, then one variant (plain, rich, poor, siege, raided, field)
        placeShots ??= Architecture.All.Where(a => only[0] is "1" or "" || a.Id.Contains(only[0]))
            .SelectMany(a => new (string Kind, Func<Settlement, bool> Is)[]
            {
                ("town", t => t.Kind == SettlementKind.Town), ("tower", t => t.Size == 1), ("castle", t => t.Size == 2),
                ("great", t => t.Size == 3), ("village", t => t.Kind == SettlementKind.Village),
            }.Select(k => ($"place-{a.Id}-{k.Kind}", c.S.Settlements.FirstOrDefault(t => t.Culture == a.Id && k.Is(t)))))
            .Where(x => x.Item2 != null)
            // A town, castle and village also rich (every work built, walls at their highest) and poor (SM4); a town and castle
            // besieged and breached, a village just raided (SM5); the assault on a town or castle and a fight in a village, on the
            // battlefield, built as their people build (SM6).
            .SelectMany(x => x.Item1.EndsWith("-town") || x.Item1.EndsWith("-castle")
                ? new[] { (x.Item1, x.Item2!, ""), (x.Item1 + "-rich", x.Item2!, "rich"), (x.Item1 + "-poor", x.Item2!, "poor"), (x.Item1 + "-siege", x.Item2!, "siege"), (x.Item1 + "-field", x.Item2!, "field") }
                : x.Item1.EndsWith("-village")
                ? new[] { (x.Item1, x.Item2!, ""), (x.Item1 + "-rich", x.Item2!, "rich"), (x.Item1 + "-poor", x.Item2!, "poor"), (x.Item1 + "-raided", x.Item2!, "raided"), (x.Item1 + "-field", x.Item2!, "field") }
                : new[] { (x.Item1, x.Item2!, "") })
            .Where(x => only.Length < 2 || x.Item3 == (only[1] == "plain" ? "" : only[1])).ToList();
        if (fieldShot != null) { pendingShot = fieldShot; fieldShot = null; return; }
        mode = Mode.Map; // back from a battlefield
        if (placeShot >= placeShots.Count) { Exit(); return; }
        var (name, place, variant) = placeShots[placeShot++];
        if (variant == "field")
        {
            // The assault (or a fight in the village) handed to the battle screen and seen from the attackers' side.
            c.S.Hours = Math.Floor(c.S.Hours / 24) * 24 + 11.5;
            var setup = place.Kind == SettlementKind.Village ? c.PrepareBattle(c.S.Parties.First(p => p.Kind == PartyKind.Lord && !p.Down)) : c.PrepareAssault(place);
            if (place.Kind == SettlementKind.Village) setup.Options.Ground = c.Map.BattleGround(place.Pos) with { Layouts = new[] { FieldLayout.Village } };
            setup.Options.Weather = new Weather(11); // clear, to judge the buildings
            StartCampaignBattle(setup);
            var at = place.Kind == SettlementKind.Village ? battle.Battle.Terrain.VillageAt : new Vector2(0, 34);
            battle.StageCommandView(at, place.Kind == SettlementKind.Village ? 0.7f : 0.5f, place.Kind == SettlementKind.Village ? 50 : 70, false, bare: true);
            fieldShot = name;
            shotFrames = 0;
            return;
        }
        if (variant == "rich")
        {
            place.Prosperity = 95;
            if (place.Kind != SettlementKind.Village)
            {
                foreach (var id in PlaceState.WorkIds) if (place.Kind == SettlementKind.Town || id is not ("market" or "stables")) place.Buildings[id] = 1;
                place.Buildings["walls"] = 3;
            }
        }
        else if (variant == "poor") { place.Prosperity = 10; place.Buildings.Clear(); }
        c.S.Hours = Math.Floor(c.S.Hours / 24) * 24 + 11.5;
        if (variant == "raided") place.RaidedAt = (float)c.S.Hours - 10;
        if (variant == "siege" && c.S.Parties.FirstOrDefault(p => p.Kind == PartyKind.Lord && !p.Down && p.Faction != place.Faction) is Party camp)
        {
            place.Prosperity = 50; place.Besieged = true; place.Battered = 1;
            camp.SiegeTarget = place.Id; camp.WorksAt = place.Id;
            camp.SiegeWorks = PlaceState.EngineIds.Select(id => new SiegeWork { Id = id, ReadyAt = 0 }).ToList();
        }
        map.Stage("place", place);
        map.ShotLife = variant is "siege" or "raided";
        pendingShot = name;
        shotFrames = 0;
    }

    /// The save screens over the map (IRONFIELD_SAVES_ONLY): a quicksave and a named save of this campaign, another campaign's.
    int legendShot;

    /// The Legends shots (IRONFIELD_LEGENDS_ONLY): living illuminated scroll and sealed monument visit.
    void LegendShots(Campaign c)
    {
        switch (legendShot++)
        {
            case 0:
                c.Captain.Design = BannerPresets.Draw(4242, true);
                c.RecordVerse("first_blood", "Ashby Ford", c.Player.Pos, "Won a notable victory at Ashby Ford against the Red Lances.");
                c.RecordVerse("apex_slayer", "The Highlands", c.Player.Pos + new Vector2(10, 4), "Slew the legendary Ash-Wing in the Highlands.");
                c.RecordVerse("wall_breaker", "Lowmoor", c.Player.Pos + new Vector2(-8, 6), "Stormed the walls of Lowmoor and broke the garrison.");
                c.RecordVerse("maker_knights", "Orvalle", c.Player.Pos, "Knighted Cuddy of Fallowby Shields as Foot Knight.");
                map.Stage("legend-scroll");
                pendingShot = "campaign-legend-scroll";
                break;
            case 1:
                var sealedLeg = c.SealCurrentLegend("Retired", force: true)!;
                c.S.WorldLegends.Add(sealedLeg);
                c.RestoreLegendMonuments();
                var mon = c.Sites.First(s => s.Kind == "monument" && s.LegendId == sealedLeg.Id);
                c.ActiveMonument = (mon, sealedLeg);
                c.MonumentOutcome = "";
                map.Stage("monument");
                pendingShot = "campaign-legend-monument";
                break;
            default: Exit(); return;
        }
        shotFrames = 0;
    }

    void SaveShots(Campaign c)
    {
        switch (saveShot++)
        {
            case 0: map.Stage("map"); break;
            case 1: c.S.Story = true; map.ShotSave(SaveKind.Quick); break;
            case 2: map.Stage("close"); c.S.Hours += 50; map.ShotSave(SaveKind.Named, "BEFORE THE SIEGE"); break;
            case 3: Saves.Save(Campaign.New(77).S, SaveKind.Auto); map.Stage("saveas"); pendingShot = "campaign-save-as"; break;
            case 4: map.Stage("load"); pendingShot = "campaign-load"; break;
            default: Exit(); return;
        }
        shotFrames = 0;
    }

    /// The camp's shots (IRONFIELD_CAMP_ONLY): named men in four companies, then each hour and mood, then a man's page.
    void CampShots(Campaign c)
    {
        var steps = new (string Name, int Hour, bool? Won, bool Man)[] { ("camp-day", 11, true, false), ("camp-night", 22, null, false), ("camp-lost", 18, false, false), ("man", 11, null, true), ("camp-event", 11, null, false), ("household", 11, null, false), ("family", 11, null, false), ("family-lord", 11, null, false), ("lords", 11, null, false), ("companions", 11, null, false), ("companions-night", 22, null, false), ("companion", 11, null, false), ("companion-word", 11, null, false), ("companion-work", 11, null, false), ("memorial", 11, null, false), ("memorial-words", 11, null, false), ("book", 11, null, false), ("party", 11, null, false), ("legend", 11, null, false), ("peerage-landless", 11, null, false), ("peerage-house", 11, null, false), ("cairn", 11, null, false), ("cairn-event", 11, null, false), ("binding-0", 11, null, false), ("binding-1", 11, null, false), ("binding-2", 11, null, false), ("binding-3", 11, null, false), ("career", 11, null, false), ("peerage", 11, null, false), ("court", 11, null, false), ("court-ask", 11, null, false), ("court-king", 11, null, false), ("court-parties", 11, null, false), ("end", 11, null, false) };
        if (Environment.GetEnvironmentVariable("IRONFIELD_BANNER_ONLY") == "1") // the workshop, a drawer each (docs/pre-demo/BANNERS.md)
            steps = new[] { "layers", "shapes", "paint", "cloth", "hem", "finial", "presets", "company", "taken" }.Select(n => ("banner-" + n, 11, (bool?)null, false)).Append(("party", 11, null, false)).ToArray();
        if (campShot >= steps.Length) { Exit(); return; }
        if (campShot == 0) map.Stage("campmen");
        var (name, hour, won, man) = steps[campShot++];
        c.S.Hours = Math.Floor(c.S.Hours / 24) * 24 + hour;
        foreach (var k in c.Player.Companies) k.Ledger.Clear();
        if (won is bool w) c.Player.Companies[0].Ledger.Add(new LedgerEntry { Day = c.Day, Won = w, Foe = "the Red Lances" });
        c.Encounter = null; c.S.Event = null; c.Beat = null;
        if (name == "book") c.StageFallen(); // C7: men lost at two fields, a cairn by you, a captain before you
        if (name == "camp-event" && c.RaiseEvent("men_side_by_side") != null) map.Stage("event"); // a camp event with its two men's faces
        else if (name is "companions" or "companion" or "memorial") map.Stage(name);
        else if (name.StartsWith("companion") || name == "memorial-words") map.Stage(name switch { "companions-night" => "camp", "companion-word" => "companionword", "companion-work" => "companionwork", _ => "memorial2" });
        else if (name is "book" or "cairn" or "party" || name.StartsWith("banner-") || name.StartsWith("binding-")) map.Stage(name);
        else if (name == "legend") // C8: honours as pennants, one taken
        {
            var k0 = c.Player.Companies[0];
            k0.BattleHonours.AddRange(new[] { "Harrow Ford", "Greywater" }); k0.Battles = 12;
            c.Player.Companies[1].BattleHonours.Add("Corwen Walls"); c.Player.Companies[1].Battles = 6;
            c.Player.Companies[1].LostHonours.Add(new LostHonour { Name = "Ashby Bridge", Faction = 1 });
            map.Stage("legend");
        }
        else if (name == "household") // C8: two companions as cards, one risen from the ranks
        {
            var k0 = c.Player.Companies[0];
            if (k0.Roll.Count > 1) c.S.Characters.Add(new Character { Id = c.S.NextId++, Kind = "companion", Name = "Garrick Fenn", Culture = "common", Calling = "Shield", Role = "Drillmaster", Level = 3, Age = 34, PartyId = c.Player.Id, CompanyId = k0.Id, Ranks = k0.Roll[^1], FromCompany = k0.Id});
            map.Stage("household");
        }
        else if (name is "family" or "family-lord")
        {
            if (c.MyHouse == null) c.FoundFamily(Origins.Find("yeoman")!, c.CapitalOf(c.Player.Faction)!);
            map.Stage(name);
        }
        else if (name == "cairn-event") { c.S.Event = new PendingEvent { Id = "cairn_visit", Company = c.S.Cairns[^1].Company, Cairn = c.S.Cairns[^1].Id }; map.Stage("event"); }
        else if (name == "peerage-house") // a baron with a wife and three children, the eldest son his heir
        {
            if (c.Captain.Contract < 0) c.Captain.Contract = 0;
            c.Captain.Fealty = true; c.Captain.Peerage = (int)Peer.Baron; c.Captain.Renown = 300; c.S.Gold = 4000;
            foreach (var t in c.S.Settlements.Where(t => t.Faction == c.Captain.Contract && t.Kind != SettlementKind.Village).Take(1)) t.Owner = c.Player.Id;
            Character Kin(string first, bool female, int age, int father = -1, int mother = -1) { var k = new Character { Id = c.S.NextId++, Kind = "kin", Name = first, First = first, Female = female, Age = age, Faction = c.Captain.Contract, Culture = c.Me.Culture, Father = father, Mother = mother }; c.S.Characters.Add(k); return k; }
            var wife = Kin("Mira", true, 36); c.Me.Spouse = wife.Id; wife.Spouse = c.Me.Id;
            foreach (var (n, f, a) in new[] { ("Aldous", false, 17), ("Edda", true, 13), ("Tam", false, 6) }) { var k = Kin(n, f, a, c.Me.Id, wife.Id); c.Me.Children.Add(k.Id); wife.Children.Add(k.Id); }
            c.EnsureMyHouse();
            foreach (var k in c.S.Characters.Where(k => k.House == c.Me.House && k.Kind == "kin")) { var h = c.MyHouse!; k.Name = (k.Age >= Campaign.ComeOfAge ? (k.Female ? "Lady " : "Lord ") : "") + k.First; }
            map.Stage("peerage");
        }
        else if (name == "peerage-landless") // a sworn knight with no land: the road to banneret and baronet, and a house driven out
        {
            if (c.Captain.Contract < 0) c.Captain.Contract = 0;
            c.Captain.Fealty = true; c.Captain.Peerage = (int)Peer.Knight; c.Captain.Renown = 300; c.S.Gold = 4000;
            if (c.RulerOf(c.Captain.Contract) is Character ruler) ruler.Opinion[c.Me.Id] = 40;
            foreach (var h in c.S.Houses.Where(h => !h.Extinct && h.Seat >= 0 && h.Faction == c.Captain.Contract).Take(2)) if (c.SeatPlace(h) is Settlement s0) { s0.Faction = (h.Faction + 1) % c.S.Factions.Count; s0.Owner = -1; }
            c.SeatsWeeklyForTest();
            map.Stage("peerage");
        }
        else if (name == "lords")
        {
            if (c.Captain.Contract < 0) c.Captain.Contract = 0;
            c.S.Factions[0].Offices.Clear();
            c.CouncilOfficesForTest(0);
            foreach (var l in c.S.Characters.Where(x => x.Kind == "lord" && x.Faction == 0)) l.WantKnown = true;
            map.Stage("lords");
        }
        else if (name == "court-parties") // NH5: court parties and spymaster's ledger of uncovered secrets
        {
            if (c.Captain.Contract < 0) c.Captain.Contract = 0;
            c.Captain.Fealty = true; c.Captain.Peerage = (int)Peer.Count; c.Captain.Renown = 600; c.S.Gold = 4000;
            c.JoinCourtParty(0);
            for (int k = 0; k < 3; k++) c.UncoverSecret(c.Captain.Contract);
            map.Stage("court-parties");
        }
        else if (name is "court" or "court-ask" or "court-king") // the court (NH4): a count at the council, or as king granting chairs
        {
            if (c.Captain.Contract < 0) c.Captain.Contract = 0;
            c.Captain.Fealty = true; c.Captain.Peerage = (int)(name == "court-king" ? Peer.Crown : Peer.Count); c.Captain.Renown = 600; c.S.Gold = 4000;
            if (name == "court-king") c.S.Factions[c.Captain.Contract].Ruler = c.Me.Id;
            else if (c.RulerOf(c.Captain.Contract) is Character ruler) ruler.Opinion[c.Me.Id] = 80;
            c.Captain.SeekOffice = name == "court" ? (int)Office.Spymaster : -1;
            c.S.Factions[c.Captain.Contract].Offices.Clear();
            if (name != "court-king") c.CouncilOfficesForTest(c.Captain.Contract);
            else foreach (var l in c.S.Characters.Where(x => x.Kind == "lord" && x.Faction == c.Captain.Contract)) l.WantKnown = true;
            if (name == "court-ask") { c.S.Factions[c.Captain.Contract].Offices.Remove(nameof(Office.Warden)); c.SeekOffice(Office.Chancellor); }
            map.Stage("court");
        }
        else if (name is "career" or "peerage") // the titles (docs/PEERAGE.md): a baron with the land and the name to be a count
        {
            if (c.Captain.Contract < 0) c.Captain.Contract = 0;
            c.Captain.Fealty = true; c.Captain.Peerage = (int)Peer.Baron; c.Captain.Renown = 520; c.S.Gold = 4000;
            foreach (var t in c.S.Settlements.Where(t => t.Faction == c.Captain.Contract && t.Kind != SettlementKind.Village).Take(2)) t.Owner = c.Player.Id;
            map.Stage(name);
        }
        else if (name == "end") { c.S.Retired = true; c.S.EndReason = "YOU HANDED THE BANNER ON."; map.Stage("gameover"); }
        else map.Stage(man ? "campman" : "camp");
        pendingShot = "campaign-" + name; shotFrames = 0;
    }

    /// The audiences' shots (IRONFIELD_TALK_ONLY).
    void TalkShots(Campaign c)
    {
        var steps = new (string What, string People, int Hour)[]
        {
            ("talk", "azure", 11), ("hall", "azure", 11), ("favour", "azure", 11), ("answer", "azure", 18), ("case", "azure", 22), ("scene", "azure", 11), ("ask", "azure", 11), ("deal", "azure", 11),
            ("debt", "northern", 11), ("hall", "northern", 22), ("talk", "southern", 11), ("hall", "southern", 18), ("talk", "steppe", 11), ("hall", "steppe", 11),
            ("talk", "league", 11), ("talk", "crimson", 11), ("talk", "order", 11), ("hall", "order", 18), ("field", "azure", 11), ("captive", "azure", 18), ("field", "northern", 22),
        };
        if (talkShot >= steps.Length) { Exit(); return; }
        var (what, people, hour) = steps[talkShot++];
        c.S.Event = null; c.Beat = null;
        c.S.Hours = Math.Floor(c.S.Hours / 24) * 24 + hour;
        map!.StageTalk(what, people);
        pendingShot = $"talk-{what}-{people}-{hour}"; shotFrames = 0;
    }

    /// The encounter scene's shots (IRONFIELD_ENCOUNTER_ONLY): `campaign-encounter-<name>.png`.
    void EncounterShots(Campaign c)
    {
        var steps = new (string Name, int Hour, Func<Party?> Foe)[]
        {
            ("brigands", 11, () => c.ShotBand("highwaymen")),
            ("brigands-night", 23, () => c.ShotBand("deserters")),
            ("lord", 16, () => c.S.Parties.FirstOrDefault(p => p.Kind == PartyKind.Lord && c.Hostile(p, c.Player)) ?? c.S.Parties.FirstOrDefault(p => p.Kind == PartyKind.Lord && p.Faction != Math.Max(0, c.Captain.Contract))),
            ("parley-bandit", 11, () => c.ShotBand("highwaymen")),
            ("parley", 16, () => {
                var lp = c.S.Parties.FirstOrDefault(p => p.Kind == PartyKind.Lord && c.Hostile(p, c.Player)) ?? c.S.Parties.FirstOrDefault(p => p.Kind == PartyKind.Lord && p.Faction != Math.Max(0, c.Captain.Contract));
                if (lp != null && c.CharacterOf(lp) is Character ch && lp.Faction >= 0 && c.Captain.Contract >= 0 && !c.FactionsAtWar(lp.Faction, c.Captain.Contract))
                    ch.Opinion[c.S.CaptainChar] = -50;
                return lp;
            }),
            ("troll", 23, () => c.Rares.FirstOrDefault()),
            ("dead", 22, () => c.RaiseHost(new Grave { Pos = c.Player.Pos + new Vector2(6, 4), Dead = 150, Hours = c.S.Hours })),
            ("holdout", 13, () => c.Holdouts.OrderByDescending(h => h.Men).FirstOrDefault()),
        };
        if (encounterShot >= steps.Length) { Exit(); return; }
        var (name, hour, foe) = steps[encounterShot++];
        c.Encounter = null; c.S.Event = null; c.Beat = null;
        c.S.Hours = Math.Floor(c.S.Hours / 24) * 24 + hour;
        if (foe() is not Party e) { shotFrames = 0; return; }
        if (encounterShot == 1) map.Stage("campmen"); // named companies with a mix of troops
        e.Pos = c.Player.Pos + new Vector2(2, 0);
        c.Encounter = e;
        map.Stage(name.StartsWith("parley") ? "parley" : "encounter");
        pendingShot = "campaign-encounter-" + name; shotFrames = 0;
    }

    /// The event book's shots (IRONFIELD_EVENTS_ONLY): `campaign-event-<name>.png`.
    void EventShots(Campaign c)
    {
        var lord = c.S.Characters.First(k => k.Kind == "lord" && !k.Dead && k.Faction != c.Captain.Contract);
        var town = c.S.Settlements.First(s => s.Kind == SettlementKind.Town);
        var steps = new (string Name, Action Raise)[]
        {
            ("camp", () => c.RaiseEvent("men_side_by_side")),
            ("lord", () => c.S.Event = new PendingEvent { Id = "lord_insult", Lord = lord.Id }),
            ("check", () => c.S.Event = new PendingEvent { Id = "pretender", Lord = lord.Id, Settlement = town.Id }),
            ("blocked", () => { c.S.Gold = 20; c.S.Event = new PendingEvent { Id = "famine", Settlement = town.Id }; }),
            ("outcome", () => { c.S.Gold = 500; c.S.Event = new PendingEvent { Id = "famine", Settlement = town.Id }; c.Choose(0); }),
            ("outcome-check", () => { c.S.Event = new PendingEvent { Id = "kob_tracks" }; c.Choose(0); }),
            ("outcome-chain", () => { c.S.Event = new PendingEvent { Id = "dying_stranger" }; c.Choose(0); }),
            ("road", () => c.S.Event = new PendingEvent { Id = "broken_axle" }),
            ("ford", () => c.S.Event = new PendingEvent { Id = "ford_toll" }),
            ("forest", () => c.S.Event = new PendingEvent { Id = "weaver_road" }),
            ("hills", () => c.S.Event = new PendingEvent { Id = "hill_shepherds" }),
            ("sea", () => c.S.Event = new PendingEvent { Id = "coast_wreck" }),
            ("flame", () => c.S.Event = new PendingEvent { Id = "flame_bargain" }),
            ("village", () => c.S.Event = new PendingEvent { Id = "recruits_square" }),
            ("field", () => c.S.Event = new PendingEvent { Id = "battle_wounded_foe" }),
            ("shrine", () => c.S.Event = new PendingEvent { Id = "lector_blessing" }),
            ("town", () => c.S.Event = new PendingEvent { Id = "smith_offer" }),
            ("voiced-town", () => c.RaiseEvent("tavern_brawl")),
            ("voiced-war", () => { c.S.Gold = 500; c.RaiseEvent("pay_merchant"); }),
            ("voiced-man", () => { c.NameMan(c.Player.Companies[0], "Held the line."); c.RaiseEvent("men_dice"); }),
            ("voiced-man-reply", () => { c.S.Gold = 500; c.NameMan(c.Player.Companies[0], "Held the line."); c.RaiseEvent("men_dice"); c.Choose(0); }),
            ("voiced", () => c.S.Event = new PendingEvent { Id = "ford_toll" }),
            ("voiced-reply", () => { c.S.Gold = 500; c.S.Event = new PendingEvent { Id = "ford_toll" }; c.Choose(0); }),
            ("voiced-fail", () => { c.S.Event = new PendingEvent { Id = "broken_axle" }; c.Choose(1); }),
            ("story", () => c.S.Event = new PendingEvent { Id = "act1_judge" }),
            ("story-card", () => { c.S.Story = true; c.S.StoryStep = "road"; c.S.StorySceneShown = true; c.S.StoryDone = new() { "raid", "judge" }; }),
            ("story-journal", () => { }),
        };
        if (eventShot >= steps.Length) { Exit(); return; }
        if (eventShot == 0) map.Stage("campmen");
        var (name, raise) = steps[eventShot++];
        c.S.Hours = Math.Floor(c.S.Hours / 24) * 24 + 11;
        c.Encounter = null; c.S.Event = null; c.EventOutcome = null; c.Beat = null;
        raise();
        map.Stage(name == "story-card" ? "" : name == "story-journal" ? "story" : "event");
        pendingShot = "campaign-event-" + name; shotFrames = 0;
    }

    void CampaignShots()
    {
        var c = campaign!;
        if (shotFrames < 20 || pendingShot != null) return;
        void Shot(string name) { pendingShot = name; shotFrames = 0; cStage++; }
        if (placesOnly != null) { PlaceShots(c); return; }
        string[] stages = { "farm", "life", "village", "road", "night", "map", "river", "lands-Desert", "lands-Tundra", "lands-Taiga", "lands-Highlands",
            "lands-Steppe", "lands-Coast", "lands-Hills", "lands-Meadow", "lands-Oasis", "lands-Forest", "lands-Badlands", "port", "sail", "harbour", "holds", "near", "raid", "fog" }; // and its ports and ships (WM7), a tower house (HD5), the camera at its closest (WS5)
        if (c.Map.Sites.Any(x => x.Kind == "inn")) stages = stages.Append("inn").ToArray(); // the draft's roadside inns (WS1)
        if (cStage == 2 && lifeShots < (c.Map.Designed ? stages.Length : 7)) // the land and its life (docs/archive/WORLD_LIFE.md WL3-WL5), in spring before the year turns; on the drawn map each kind of country (WM3, docs/archive/WORLD_DRESS.md)
        {
            if (lifeShots == 4) { dayHours = c.S.Hours; c.S.Hours = Math.Floor(c.S.Hours / 24) * 24 + 22.5; } // lamplight
            if (lifeShots == 5) { c.S.Hours = dayHours; lifeShots++; return; } // daylight again ("map" is shot first)
            if (lifeShots >= 7) c.S.Hours = Math.Floor(c.S.Hours / 24) * 24 + 11.5; // the new lands by day (the clock steps back a few hours)
            map.Stage(stages[lifeShots]);
            pendingShot = "campaign-" + stages[lifeShots]; shotFrames = 0; lifeShots++;
            return;
        }
        if (mapOnly && cStage == 2) { Exit(); return; }
        if (savesOnly) { SaveShots(c); return; }
        if (legendsOnly) { LegendShots(c); return; }
        if (campOnly) { CampShots(c); return; }
        if (eventsOnly) { EventShots(c); return; }
        if (talkOnly) { TalkShots(c); return; }
        if (encounterOnly) { EncounterShots(c); return; }
        if ((townOnly || streetOnly) && cStage < 56) cStage = 56;
        switch (cStage)
        {
            case 0: map.Stage("map"); Shot("campaign-map"); break;
            case 1: map.Stage("close"); Shot("campaign-close"); break;
            case 2: { var st0 = c.Player.Companies[0].Main!; st0.Xp = st0.PoolCap * 0.6f; } c.Captain.Renown = 120; map.Stage("party"); Shot("campaign-party"); break;
            case 3: map.Stage("upgrade"); Shot("campaign-upgrade"); break;
            case 4: map.Stage("settlement"); Shot("campaign-town"); break;
            case 5:
            {
                var bandit = c.S.Parties.First(p => p.Kind == PartyKind.Bandit);
                bandit.Pos = c.Player.Pos + new Vector2(2, 0);
                c.Encounter = bandit;
                map.Stage("encounter"); Shot("campaign-encounter"); break;
            }
            case 6: c.AutoResolveEncounter(); map.Stage("results"); Shot("campaign-results"); break;
            case 7:
            {
                map.Stage("map");
                var lord = c.S.Parties.First(p => p.Kind == PartyKind.Lord && p.Faction != Math.Max(0, c.Captain.Contract));
                lord.Pos = c.Player.Pos + new Vector2(2, 0);
                c.Encounter = lord;
                StartCampaignBattle(c.PrepareBattle(lord));
                cStage++; shotFrames = 0; break;
            }
            case 8: Shot("campaign-deploy"); break;
            case 9: battle.StageCommandView(battle.Battle.Centroid(0), 0.8f, 50, true); cStage++; break;
            case 10 when battle.Battle.Time > 7: battle.StageCommandView(battle.Battle.Centroid(0), 0.8f, 50, false); Shot("campaign-battle"); break;
            case 11:
            {
                mode = Mode.Map;
                c.TakePrisoners("brevon_fyrd", 12);
                map.Stage("contract");
                Shot("campaign-contract");
                break;
            }
            case 12:
            {
                var castle = c.S.Settlements.Where(s => s.Kind != SettlementKind.Village && c.FactionsAtWar(c.Captain.Contract, s.Faction)).OrderBy(s => Vector2.Distance(s.Pos, c.Player.Pos)).First();
                foreach (var co in c.Player.Companies) co.Main!.Men = Math.Max(co.Main!.Men, (int)(20 * Balance.Get().ArmyScale));
                c.Player.Pos = castle.Pos + new Vector2(4, 0);
                if (!c.CanBesiege(castle, out var why)) StagingRefused($"besiege {castle.Name}: {why}");
                c.Besiege(castle);
                castle.SiegeSince -= 13;
                map.Stage("siege", castle);
                Shot("campaign-siege-panel");
                break;
            }
            case 13: StartCampaignBattle(c.PrepareAssault(c.Besieging!)); cStage++; shotFrames = 0; break;
            case 14: Shot("campaign-siege-deploy"); break;
            case 15: battle.StageCommandView(new Vector2(0, 0), 0.9f, 60, true); cStage++; break;
            case 16 when battle.Battle.Time > 10: battle.StageCommandView(new Vector2(-10, 6), 0.75f, 45, false); Shot("campaign-siege"); break;
            case 17:
            {
                // Winter at midday, with a village burning nearby.
                mode = Mode.Map;
                c.Player.SiegeTarget = -1;
                c.S.Hours = 100 * 24 + 12;
                c.Encounter = null; c.Player.Cooldown = 1e6f;
                var v = c.S.Settlements.Where(s => s.Kind == SettlementKind.Village).OrderBy(s => Vector2.Distance(s.Pos, c.Player.Pos)).First();
                v.ThreatUntil = (float)c.S.Hours + 100;
                map.Stage("map");
                cStage++; shotFrames = 0; break;
            }
            case 18: Shot("campaign-winter"); break;
            case 19:
            {
                c.Captain.Skills["Arms"] = 62; c.Captain.Skills["Leadership"] = 41; c.Captain.Skills["Logistics"] = 27;
                c.TakePerk("WarCry");
                map.Stage("skills");
                Shot("campaign-skills");
                break;
            }
            case 20:
            {
                // The career (F5): a lord of the realm with two fiefs, then a king.
                c.Captain.Fealty = true;
                c.Captain.Peerage = (int)Peer.Count;
                c.Captain.Renown = 420;
                foreach (var t in c.S.Settlements.Where(t => t.Faction == c.Captain.Contract && t.Kind != SettlementKind.Village)
                             .OrderByDescending(t => t.Kind == SettlementKind.Town).Take(2)) t.Owner = c.Player.Id;
                c.S.Factions[c.Captain.Contract].LastCouncil = new() { "Uffing is granted to you.", "The host is to march on Lowmoor." };
                c.Beat = null;
                map.Stage("realm");
                Shot("campaign-realm");
                break;
            }
            case 21:
            {
                // The marshal's summons (F7), as a vassal sees it.
                var m = c.MarshalOf(c.Captain.Contract)!;
                var seat = c.S.Settlements.First(t => t.Kind != SettlementKind.Village && c.FactionsAtWar(c.Captain.Contract, t.Faction));
                c.S.Summons = new Summons { Faction = c.Captain.Contract, Seat = seat.Id, From = m.Id, Until = (float)c.S.Hours + 96 };
                c.Beat = ("THE MARSHAL SUMMONS YOU", new[] { $"{m.Name.ToUpperInvariant()} CALLS THE HOST TO {seat.Name.ToUpperInvariant()}.", $"COME WITHIN 4 DAYS. ANSWERING WINS {(m.Female ? "HER" : "HIS")} FAVOUR. IGNORING {(m.Female ? "HER" : "HIM")} COSTS IT." });
                map.Stage("beat");
                Shot("campaign-summons");
                break;
            }
            case 22: c.S.Summons = null; c.DeclareIndependence(); map.Stage("beat"); Shot("campaign-beat"); break;
            case 23:
            {
                c.Beat = null;
                int me = c.Captain.Contract;
                var w = c.WarBetween(me, 0) ?? c.S.Wars.FirstOrDefault(x => x.A == me || x.B == me);
                if (w != null) { if (w.A == me) { w.ScoreA = 1800; w.ExhB = 41; w.ExhA = 12; } else { w.ScoreB = 1800; w.ExhA = 41; w.ExhB = 12; } }
                map.Stage("career");
                Shot("campaign-realm-king");
                break;
            }
            case 24:
            {
                // A fief of the new realm (F6): a market built, walls going up, a little unrest from high taxes.
                c.Beat = null;
                var fief = c.Fiefs.First(t => t.Kind == SettlementKind.Town);
                c.S.Gold = 3000;
                fief.Buildings["market"] = 1; fief.Buildings["yard"] = 2;
                c.SetTax(fief, 2);
                fief.Prosperity = 68; fief.Unrest = 34;
                c.Build(fief, "walls");
                map.Stage("fief", fief);
                Shot("campaign-fief");
                break;
            }
            case 25:
            {
                var t = c.S.Settlements.First(s => s.Kind == SettlementKind.Town && s.Faction != c.Captain.Contract);
                var w = new Character { Id = c.S.NextId++, Kind = "wanderer", Name = "Osric Longshanks", Culture = t.Culture, Role = "Steward", AtSettlement = t.Id };
                c.S.Characters.Add(w);
                c.S.Characters.Add(new Character { Id = c.S.NextId++, Kind = "wanderer", Name = "Wynn Ashdown", Culture = t.Culture, Role = "Surgeon", AtSettlement = t.Id + 1000 });
                c.HireWanderer(t);
                // Enough seats and renown to raise a vassal, whatever the earlier stages left on this map (the 4x draft's realm
                // shots leave a vassal with one seat).
                c.Captain.Renown = MathF.Max(c.Captain.Renown, Campaign.LordRenown);
                foreach (var extra in c.S.Settlements.Where(s => s.Kind == SettlementKind.Castle && s.Faction != c.Captain.Contract).Take(Math.Max(1, Campaign.LordFiefs - c.FiefSeats))) { extra.Faction = c.Captain.Contract; extra.Owner = c.Player.Id; }
                c.RaiseVassal(c.Companions.First());
                c.SetOrder(c.Vassals.First(), "follow");
                var w2 = c.S.Characters.First(k => k.Name == "Wynn Ashdown"); w2.AtSettlement = t.Id; c.HireWanderer(t);
                map.Stage("household");
                Shot("campaign-household");
                break;
            }
            case 26:
            {
                // Events (F8): a lord asks a favour; then a brigand king rises.
                var lord = c.S.Characters.First(k => k.Kind == "lord" && !k.Dead && k.Faction != 0);
                c.S.Event = new PendingEvent { Id = "lord_favour", Lord = lord.Id };
                map.Stage("event");
                Shot("campaign-event");
                break;
            }
            case 27:
            {
                c.S.Event = null;
                var band = c.S.Parties.First(p => p.Kind == PartyKind.Bandit && !p.Down && p.CharId < 0);
                c.Crown(band);
                map.Stage("event");
                Shot("campaign-brigand-king");
                break;
            }
            case 28 when !shotQuests: c.S.Event = null; map.Stage("quests"); Shot("campaign-quests"); cStage--; shotQuests = true; break; // the quests screen (PT3)
            case 28 when !shotQuestMap: map.Stage("questmap"); Shot("campaign-quest-map"); cStage--; shotQuestMap = true; break; // and the pinned one on the map
            case 28:
            {
                c.S.Event = null;
                var co = c.Player.Companies.First(x => x.Men > 0);
                if (c.Notables.Count() < 3) c.NameMan(co, "Stood out in the line."); // a few faces to choose between
                if (c.Notables.Count() < 3) c.NameMan(c.Player.Companies.Last(x => x.Men > 0), "Held when others ran.");
                if (c.Notables.FirstOrDefault() is { } nm) c.PostNotable(co, nm.Id);
                map.Stage("party");
                Shot("campaign-notables");
                break;
            }
            case 29:
            {
                // A goblin holdout (docs/archive/CREATURES.md) at your feet.
                map.Stage("map");
                var lair = c.Holdouts.OrderByDescending(h => h.Men).First();
                c.Player.Pos = lair.Pos + new Vector2(2, 0);
                c.Encounter = lair;
                map.Stage("encounter"); Shot("campaign-holdout"); break;
            }
            case 30:
            {
                // A troll, abroad by night.
                map.Stage("map");
                c.Encounter = null;
                var troll = c.Rares.First();
                c.S.Hours = Math.Floor(c.S.Hours / 24) * 24 + 23;
                c.Player.Pos = troll.Pos + new Vector2(2, 0);
                c.Encounter = troll;
                map.Stage("encounter"); Shot("campaign-troll"); break;
            }
            case 31:
            {
                // The dead of an unburied field, walking in the dark.
                map.Stage("map");
                c.Encounter = null;
                var host = c.RaiseHost(new Grave { Pos = c.Player.Pos + new Vector2(6, 4), Dead = 150, Hours = c.S.Hours });
                c.Player.Pos = host.Pos + new Vector2(2, 0);
                c.Encounter = host;
                map.Stage("encounter"); Shot("campaign-undead"); break;
            }
            case 32:
            {
                // Sites (docs/archive/SIDE_CONTENT.md S2): the country around a ruin, then the ruin's event.
                c.Encounter = null;
                foreach (var p in c.S.Parties.Where(p => p != c.Player && p.Kind != PartyKind.Lord)) p.Down = true; // a clear view
                var ruin = c.Sites.OrderByDescending(x => c.Sites.Count(y => Vector2.Distance(x.Pos, y.Pos) < 60)).First();
                c.Player.Pos = ruin.Pos + new Vector2(8, 6);
                c.S.SitesSeen.Add(ruin.Id);
                map.Stage("sites");
                Shot("campaign-sites");
                break;
            }
            case 33:
            {
                var ruin = c.Sites.First(x => x.Kind == "ruin");
                c.S.Event = new PendingEvent { Id = "site_ruin", Site = ruin.Id };
                map.Stage("event");
                Shot("campaign-site-event");
                break;
            }
            case 34:
            {
                // A caravan met on the road (S4).
                c.S.Event = null;
                var car = c.SpawnCaravan()!;
                car.Faction = c.Captain.Contract;
                car.Pos = c.Player.Pos + new Vector2(2, 0);
                c.Encounter = car;
                map.Stage("encounter");
                Shot("campaign-caravan");
                break;
            }
            case 35 when tavernShots < TavernLooks.Length:
            {
                // The street of one town of each culture, by night and by day, in winter and at dusk (MapScreen.Street).
                if (tavernShots < 0) { tavernHours = c.S.Hours; tavernShots = 0; }
                RestoreTavernTown();
                var (cul, hour, winter) = TavernLooks[tavernShots++];
                var town = c.S.Settlements.FirstOrDefault(s => s.Kind == SettlementKind.Town && s.Culture == cul && !c.Refuses(s))
                    ?? c.S.Settlements.First(s => s.Kind == SettlementKind.Town && !c.Refuses(s));
                if (town.Culture != cul) { tavernTown = town; tavernCulture = town.Culture; town.Culture = cul; }
                double day = Math.Floor(tavernHours / 24);
                day = Math.Floor(day / 120) * 120 + (winter ? 95 : 40); // a winter day of the same year, or one in summer
                c.S.Hours = day * 24 + hour;
                c.Encounter = null; map.Stage("street", town);
                Shot($"tavern-{cul}-{(winter ? "winter-" : "")}{(hour is >= 20 or < 5 ? "night" : hour >= 17 ? "dusk" : "day")}");
                cStage--;
                break;
            }
            case 35:
                RestoreTavernTown();
                c.S.Hours = tavernHours;
                c.Encounter = null; map.Stage("tavern"); Shot("campaign-tavern"); break;
            case 36: map.Stage("elders"); Shot("campaign-elders"); break;
            case 37:
            {
                // The end of the war (S7): the summary of what you did.
                c.S.GameOver = true;
                c.S.EndReason = "YOU ARE TAKEN, AND YOUR CAPTORS WILL NOT RANSOM YOU.";
                c.S.Tally["quests"] = 6; c.S.Tally["sites"] = 4; c.S.Tally["tournaments"] = 1;
                map.Stage("gameover");
                Shot("campaign-gameover");
                break;
            }
            case 38: map.Stage("atlas"); Shot("campaign-atlas"); break;
            case 39 when !shotMarket: map.Stage("market"); Shot("campaign-market"); cStage--; shotMarket = true; break; // the town's MARKET: horses and goods
            case 39: map.Stage("armourer"); Shot("campaign-armourer"); break; // also stages the pieces the inventory shows
            case 40 when !shotInventory: map.Stage("inventory"); Shot("campaign-inventory"); cStage--; shotInventory = true; break;
            case 40:
            {
                // Single combat (P2): the encounter with a lord, then the duel itself.
                mode = Mode.Map;
                var lord = c.S.Parties.FirstOrDefault(p => p.Kind == PartyKind.Lord && c.CharacterOf(p) != null && c.Hostile(p, c.Player))
                    ?? c.S.Parties.First(p => p.Kind == PartyKind.Lord && c.CharacterOf(p) != null && p.Faction != Math.Max(0, c.Captain.Contract));
                c.CharacterOf(lord)!.Traits = new List<string> { "Reckless" };
                if (!c.Hostile(lord, c.Player)) lord.Prey = true;
                c.Player.Pos = c.S.Settlements.First(s => s.Kind == SettlementKind.Town).Pos + new Vector2(4, 0);
                lord.Pos = c.Player.Pos + new Vector2(2, 0);
                c.Captain.WoundedUntil = 0;
                c.Encounter = lord;
                map.Stage("encounter"); Shot("campaign-encounter-lord"); break;
            }
            case 41: StartCampaignBattle(c.PrepareDuel(c.Encounter!)); cStage++; shotFrames = 0; break;
            case 42 when battle.Battle.Time > 3: Shot("campaign-duel"); break;
            case 43:
            {
                // The roll (docs/archive/LEGACY.md L1-L3): a company's named men and its fallen.
                mode = Mode.Map;
                var co = c.Player.Companies.OrderByDescending(k => k.Men).First();
                for (int i = 0; i < 6; i++) if (c.NameMan(co, i % 2 == 0 ? "Killed 6 against the Red Lances." : "Stood when half the company fell.") is Soldier m) { m.Battles = 3 + i * 2; m.Kills = i * 3; }
                if (co.Roll.Count > 0) co.Roll[^1].Hurt = true;
                c.S.Fallen.Add(new Soldier { Name = "Wat the Grey", Troop = co.Troop, Battles = 9, Fate = "fell", DiedAt = "the Red Lances", DiedDay = c.Day, Company = co.Id, CompanyName = co.Name });
                map.Stage("roll");
                Shot("campaign-roll");
                break;
            }
            case 44:
            {
                // The report with your named men above the companies (L3).
                var lines = c.Player.Companies.Select(k => new CompanyReport(k.Id, k.Name, k.Troop, 0, k.Men + 6, k.Men, 4, 2, 0, 0, 14, false, true)).ToList();
                lines.Add(new CompanyReport(9001, "Red Lances Foot", "footmen", 1, 48, 12, 24, 12, 0, 0, 0, false, true));
                lines.Add(new CompanyReport(9002, "Red Lances Bows", "archers", 1, 32, 10, 14, 8, 0, 0, 0, false, true));
                lines.Add(new CompanyReport(9003, "Red Lances Horse", "horsemen", 1, 20, 4, 10, 6, 0, 0, 0, false, true));
                c.Report = new BattleReport(true, "the Red Lances", lines, 120, 0, 0, 6, 2, LeaderFate.Unhurt) { Roll = new List<(string, string)> { ("FELL", "Wat the Grey, Levies, the company. 9 battles, 4 kills. Killed 6 against the Red Lances."), ("HURT", "Hob of Ashby, the company."), ("NAMED", "Tam Longshanks, Spearmen, the company. Killed 5 against the brigands.") } };
                map.Stage("results");
                Shot("campaign-results-roll");
                break;
            }
            case 45:
            {
                // The upgrade cards of a tier IV company: tier V choices show their attack style (docs/archive/COMPANIONS_MAGIC.md D2).
                var st = c.Player.Companies[0].Main!;
                st.Troop = "hearthguard";
                st.Xp = st.PoolCap;
                c.S.Gold = 5000;
                map.Stage("upgrade");
                Shot("campaign-upgrade-elite");
                break;
            }
            case 46:
            {
                // The knight orders (docs/archive/KNIGHT_ORDERS.md K4): licensed by one, at its chapter house; then THE ORDERS on the realm screen.
                var o = c.S.Orders.FirstOrDefault(x => x.Patron == c.Captain.Contract) ?? c.S.Orders[0];
                o.Jobs = 9;
                c.Grant(o.Id);
                c.Captain.AuraTier = 2;
                o.Licence = 2;
                c.Captain.Contract = o.Patron; // the hall in force, not shut by war
                map.Stage("chapter", c.SettlementById(o.Chapter));
                Shot("campaign-chapter");
                break;
            }
            case 47: map.Stage("orders"); Shot("campaign-orders"); break;
            case 48:
            {
                // The Black Flame on the captain sheet (docs/archive/KNIGHT_ORDERS.md K7): the pact, corruption, a wall to burn.
                c.S.GameOver = false; // set for the summary shot above
                c.TakePact();
                c.Captain.Corruption = 35;
                c.Captain.AuraWall = true;
                map.Stage("skills");
                Shot("campaign-flame");
                break;
            }
            case 49:
            {
                // Your own order (docs/archive/KNIGHT_ORDERS.md K8): the legend tab before founding (the vows to choose), then after.
                c.Captain.Pact = false; c.Captain.Corruption = 0; c.Captain.AuraTier = 3;
                var co = c.Player.Companies.OrderByDescending(k => k.Men).First();
                co.Battles = Math.Max(co.Battles, 60);
                if (co.BattleHonours.Count < 3) co.BattleHonours.AddRange(new[] { "Ashby Ford", "Hollin Hill", "Wyck Moor" });
                map.Stage("legend");
                Shot("campaign-legend-found");
                break;
            }
            case 50:
            {
                c.FoundOrder(new[] { "no_rob", "no_slaves", "contract" });
                foreach (var m in c.Player.Companies.SelectMany(k => k.Roll).OrderByDescending(m => m.Battles).Take(2)) { m.Battles = Math.Max(m.Battles, 5); c.Knight(m); }
                map.Stage("legend");
                Shot("campaign-legend-order");
                break;
            }
            case 51:
                // Lords' faces and houses (docs/archive/LORDS.md LD1).
                map.Stage("lords");
                Shot("campaign-lords");
                break;
            case 52:
                // Talking to a lord, and a hall (docs/archive/LORDS.md LD3, LD5).
                map.Stage("talk");
                Shot("campaign-talk");
                break;
            case 53:
                map.Stage("hall");
                Shot("campaign-hall");
                break;
            case 54:
                // The captain sheet with a woken aura at a wall (docs/archive/ARCANA.md AR1, AR6): the gifts to choose and the trial card.
                c.Captain.AuraTier = 1; c.Captain.AuraWall = true; c.Captain.AuraXp = Campaign.AuraNeeds[1];
                c.Captain.BannerTier = 2; c.Captain.BannerXp = 20; c.Captain.Gifts = new() { "hard_edge", "marching_drum" };
                map.Stage("skills");
                Shot("campaign-aura");
                break;
            case 55:
            {
                // A castle's esquires (docs/pre-demo/NOBILITY.md N2): the noble recruits tab.
                var castle = c.S.Settlements.First(s => s.Kind == SettlementKind.Castle && s.Faction >= 0);
                c.Captain.Contract = castle.Faction; c.Captain.Renown = 120; c.S.Gold = 1500; castle.Nobles = c.Scaled(3);
                map.Stage("esquires", castle); Shot("campaign-esquires"); break;
            }
            case 56 when streetOnly && townShot < StreetShots.Length:
            {
                var town = c.S.Settlements.OrderByDescending(s => c.ChapterAt(s) != null).FirstOrDefault(s => s.Kind == SettlementKind.Town && s.Faction >= 0 && (townCulture == null || Factions.PeopleOf(s.Culture) == Factions.PeopleOf(townCulture)))
                    ?? c.S.Settlements.First(s => s.Kind == SettlementKind.Town && s.Faction >= 0);
                if (townShot == 0) { streetHours = c.S.Hours; c.Captain.Contract = town.Faction; } // a friend: every building's sign shows
                var (where, hour, winter) = StreetShots[townShot++];
                var place = where switch
                {
                    "castle" => c.S.Settlements.First(s => s.Kind == SettlementKind.Castle && s.Faction == town.Faction),
                    "village" => c.S.Settlements.First(s => s.Kind == SettlementKind.Village && s.Faction == town.Faction),
                    _ => town,
                };
                if (townCulture != null) place.Culture = townCulture; // the run quits after: the save is never written
                double day = Math.Floor(Math.Floor(streetHours / 24) / 120) * 120 + (winter ? 95 : 40);
                c.S.Hours = day * 24 + hour;
                c.Encounter = null; c.S.Event = null; c.Beat = null;
                map.Stage("street", place);
                string people = townCulture ?? Factions.PeopleOf(town.Culture);
                Shot($"street-{people}-{where}-{(winter ? "winter" : hour >= 20 ? "night" : hour >= 17 ? "dusk" : "day")}"); cStage--; break;
            }
            case 56 when streetOnly: Exit(); break;
            case 56 when townShot < TownShots.Length:
            {
                // Every tab of the settlement screen (docs/archive/PLAYTEST.md PT2), at a town, a castle, a village and a fief of yours,
                // with something in each: wounded, prisoners, a captive lord, an engine or two.
                var town = (townCulture != null ? c.S.Settlements.FirstOrDefault(s => s.Kind == SettlementKind.Town && s.Faction >= 0 && Factions.PeopleOf(s.Culture) == townCulture) : null) ?? c.S.Settlements.First(s => s.Kind == SettlementKind.Town && s.Faction >= 0 && s.Mercenaries.Count > 0);
                var castle = c.S.Settlements.First(s => s.Kind == SettlementKind.Castle && s.Faction == town.Faction);
                var village = c.S.Settlements.First(s => s.Kind == SettlementKind.Village && s.Faction == town.Faction);
                var fief = c.S.Settlements.Last(s => s.Kind == SettlementKind.Town && s.Faction == town.Faction);
                if (townShot == 0)
                {
                    c.Encounter = null; c.S.Event = null; c.Beat = null;
                    c.Captain.Contract = town.Faction; c.S.Gold = 1500; c.Player.Food = 5;
                    var main = c.Player.Companies[0].Main!;
                    main.Wounded = 14; main.Xp = main.PoolCap * 0.7f;
                    c.Player.Prisoners.Clear();
                    foreach (var (troop, n) in new[] { ("brevon_fyrd", 23), ("spearmen", 9), ("archers", 6) }) if (Troops.Has(troop)) c.Player.Prisoners.Add(new PrisonerGroup { Troop = troop, Count = n });
                    if (c.S.Parties.FirstOrDefault(p => p.Kind == PartyKind.Lord && p.Faction != town.Faction) is Party lord && !c.Player.Captives.Contains(lord.Id)) c.Player.Captives.Add(lord.Id);
                    foreach (var def in Campaign.TrainDefs.Take(2)) c.Player.Train.Add(def.Id);
                    fief.Owner = c.Player.Id; fief.Prosperity = 68; fief.Unrest = 34;
                }
                var (name, tab, where) = TownShots[townShot++];
                if (tab == "PARTY")
                {
                    // The company board with a second company to look at and a named man posted.
                    c.Split(c.Player.Companies[0]); c.Split(c.Player.Companies[^1]);
                    if (!c.Notables.Any()) c.NameMan(c.Player.Companies[0], "Stood out in the line.");
                    if (c.Notables.FirstOrDefault() is { } posted) c.PostNotable(c.Player.Companies[0], posted.Id);
                    map.Stage("party");
                }
                else if (tab is "SIGNED" or "HANDIN" or "PAID") { map.Stage("tab:CONTRACT", town); map.StageJob(c, town, tab); }
                else if (tab == "UPGRADE") { map.Stage("tab:TRAIN", town); map.Stage("upgrade"); } // the promotion screen, in a town where men can be promoted
                else map.Stage("tab:" + tab, where switch { "castle" => castle, "village" => village, "fief" => fief, _ => town });
                Shot(name); cStage--; break;
            }
            case 56: map.Stage("own-order"); Shot("campaign-own-order"); break;
            case 57: Exit(); break;
        }
    }
}
