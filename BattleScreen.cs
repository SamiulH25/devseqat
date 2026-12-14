using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Ironfield;

/// The battle screen: rendering, camera and input around a headless Battle. Two views with an eased camera blend between them,
/// each with its own HUD and its own way to give orders (docs/archive/PLAYTEST.md PT4, "As rebuilt"): fight (third person, you are the
/// captain; arms listen on number keys, orders go where you look) and command (free orbit camera and a cursor; you pick
/// companies and order them from the deck, at the battle's own speed while the captain keeps his guard).
/// The world (terrain, foliage, sky) is 3D geometry from World; units are 2D sprite puppets. Hosted by ScreenHost.
sealed partial class BattleScreen
{
    readonly ScreenHost host;
    GraphicsDevice GraphicsDevice => host.GraphicsDevice;
    bool IsActive => host.IsActive;
    bool IsMouseVisible { set => host.IsMouseVisible = value; }
    void Exit() => host.Exit();
    int wallSeen; // the battle's WallVersion when the wall's meshes were last built
    SpriteBatch sb => host.Sb;
    Art art => host.Art;
    PixelFont font => host.Font;
    Controls ctl => host.Ctl;
    Shading? shading => host.Shading;
    Quality quality { get => host.Quality; set => host.Quality = value; }

    const float RingTimeScale = 0.2f, BlendTime = 0.45f, DoubleClick = 0.35f;
    /// Battle speeds ([ and ], docs/archive/COMBAT_QOL.md Q4), and the one chosen (3 = normal 1x).
    static readonly float[] Speeds = { 0.1f, 0.25f, 0.5f, 1, 2, 3, 4 };
    const int HalfSpeed = 2, NormalSpeed = 3;
    int speed = NormalSpeed;
    /// Alerts already looked at for pausing (Settings.PauseOnAlerts).
    int alertsSeen;
    /// Campaign memory (docs/archive/COMBAT_QOL.md Q6): the save the battle came from, the layout before the remembered one was
    /// laid on, the layout as the fight began, and control groups (digit -> company keys; one-off squads are negative).
    CampaignState? memory;
    List<DeploySpot> defaultDeploy = new();
    List<DeploySpot>? deployed;
    readonly Dictionary<int, List<int>> groups = new();
    int lastGroup = -1;
    float lastGroupAt;
    static readonly Color Gold = Hud.Gold, Sel = new(255, 236, 90), Friendly = Hud.Friendly, Foe = Hud.Foe, ArrowColor = new(70, 50, 30), ArrowStreak = new(150, 146, 132), ArrowHead = new(214, 214, 206), StoneColor = new(60, 58, 54), TracerHead = new(255, 236, 170), TracerTail = new(214, 120, 52);

    Puppet puppet = null!;
    Puppet3D? puppet3D;
    readonly Verts<VertexPNCT> units3D = new();
    int pixelScale => shading?.PixelScale ?? 1;
    Hud hud = null!;
    World world = null!;
    AlphaTestEffect spriteFx = null!;
    BattleSetup? campaignBattle;               // the battle in progress came from the campaign map
    bool deploying;
    /// First times on the ground (docs/archive/TERRAIN.md T6): a river, a wood, a field with places to hide.
    void GroundTips()
    {
        var t = battle.Terrain;
        if (t.Rivers.Count > 0)
            Tips.Show("river", $"A river. Deep water is slow, tiring and breaks your ranks. Companies sent over it go by the ford\nor the bridge if one is near (pale blue on the ground map). Press {ctl.First(Act.GroundView)} for the ground map.");
        else if (battle.Places.Any(p => p.Kind == PlaceKind.WoodEdge))
            Tips.Show("wood", "A wood. It slows horse, breaks formations and stops arrows, and men inside it are seen only up close.\nHover the ground in command view to see what it does. A company given AMBUSH waits in a wood, unseen.");
        else if (battle.Places.Any(p => p.Kind is PlaceKind.Crest or PlaceKind.Knoll))
            Tips.Show("height", "High ground. Men fighting downhill hit harder, archers shoot further, and a crest hides what is behind it.\nAn enemy on good ground may wait for you to come to him.");
    }

    /// First times with aura and magic (docs/archive/MAGIC_AURA.md 7): your forms, the blade, being spent, a curse, the relic, your circle.
    void MagicTips()
    {
        var b = battle;
        if (!b.Player.Active) return;
        if (b.Fevered || b.Quenched)
            Tips.Show("cursed", "An enemy curse is on you: an Evil eye quenches your blade, Fever slows your breath.\nAura armour (Valour Expert) halves a curse. Their mages are worth hunting: your lit blade breaks a working.");
        else if (b.Spent)
            Tips.Show("spent", "Your valour is spent (under 20): your blows land lighter and your breath comes back slowly.\nIt returns twice as fast standing still with no foe within 30 m.");
        else if (b.AuraTier >= 2)
            Tips.Show("blade", $"Hold {ctl.First(Act.AuraBlade)} to light the valour blade: harder blows through armour, paid from your valour.");
        if (b.HasRelic && !b.RelicRaised)
            Tips.Show("relic", $"You carry the relic. Press {ctl.First(Act.Relic)} once this battle to raise it: a Blessing on the companies\naround you and valour for you. It costs a charge.");
        if (!Settings.Current.TipsSeen.Contains("circle") && b.Squads.Any(s => s.Team == 0 && s.Spells.Length > 0 && s.Units.Any(u => u.Active && u.Type.Spells.Length > 0)))
            Tips.Show("circle", $"Your circle casts on its own when a spell fits. In command view select it and press {ctl.First(Act.Cast)}\nto pick a spell, then click the ground to cast it there.");
    }

    /// The ground map, as you last set it (null: shown while deploying only).
    bool? groundView;
    Vector3 focusPoint;                        // what the camera looks at (the shadow map is centred here)
    BasicEffect shadowFx = null!, lineFx = null!;
    Battle battle = null!;
    readonly HashSet<Squad> selected = new();
    readonly Verts<VertexPositionColorTexture> sprites = new();
    readonly Verts<VertexPositionColorTexture> soft = new(); // dust and smoke, blended over the men
    readonly Verts<VertexPositionTexture> shadows = new();
    readonly Verts<VertexPositionColor> lines = new();
    readonly Verts<VertexPositionColor> bands = new(); // ground marks as soft ribbons (Band)

    bool command, fieldCommand, infoMode, paused, menuOpen, helpOpen, wheelOpen, skipMouse = true, shotNoMouse, attackMoveMode;
    float yaw, pitch, fieldDist = 3.4f;       // field camera: grounded OTS behind the player (Pillar 3 P3.1)
    float camYaw, camPitch, zoom = 45;        // command camera: free orbit around camFocus
    // CR1/P3.1 combat camera state: critically damped focus height, speed-reactive pullback, dynamic FOV, camera mode (0=OTS, 1=close duel, 2=first-person).
    float camFocusY, camFocusYVel, camShoulder = 0.68f, camSpeedPull, camFov = 62f;
    bool camInit;

    bool wheelDown;
    float wheelSince;
    float blend, frameDt, realTime, simAcc, soundscapeAcc, lastCardClick, lastFieldClick;
    bool replaySaved;
    Squad? lastCardSquad, lastFieldSquad;
    /// A company card being dragged (reorder/merge in deployment, merge same-type in battle).
    Squad? dragCard;
    Point dragStartPos, dragGrabOffset;
    bool dragMoved;
    /// A company whose hotkey badge was clicked in deployment and is waiting for a key press.
    Squad? rebindingSquad;
    Vector2 camFocus, mouseGround, aimAcc, wheelVec;
    Point wheelOrigin;
    AttackDir aimDir = AttackDir.Overhead;    // picked by the direction the mouse last moved
    Vector2? dragStart;                       // RMB drag on the ground (command view)
    Point? boxStart;                          // LMB drag on the screen (command view)
    KeyboardState kb, pkb;
    MouseState ms, pms;
    Matrix view, proj;
    Vector3 eye;

    // Debug: IRONFIELD_SHOTS=/dir stages a few camera shots, saves them as PNGs and quits.
    readonly string? shotDir = Environment.GetEnvironmentVariable("IRONFIELD_SHOTS") is { Length: > 0 } sd ? sd : null;
    // IRONFIELD_SHOTS_FROM=clash starts the script at the melee clashes (docs/archive/MELEE.md), =magic at the magic scenes,
    // =spectacle at the spectacle scenes (docs/archive/SPECTACLE.md), skipping the rest.
    int shotIndex = Environment.GetEnvironmentVariable("IRONFIELD_SHOTS_FROM") switch { "fpanim" => 395, "immersion" => 390, "contact" => 380, "thirdperson" => 370, "clash" => 53, "magic" => 57, "spectacle" => 61, "workings" => 67, "poses" => 83, "roster" => 89, "life" => 97, "beasts" => 99, "captain" => 106, "hunted" => 108, "arrows" => 110, "named" => 116, "banners" => 900, "bannercharge" => 910, "hollow" => 330, "gunpowder" => 340, "doctrines" => 150, "planning" => 124, "hud" => 125, "spells" => 400, "pillar3" => 310, "pillar4" => 320, "firstperson" => 360, _ => 0 }, shotFrames;
    string? pendingShot;
    bool shotWheel, hudHidden;
    /// The captain's ring (hold its key in the fight view): open, held since, a choice waiting to go into the next input.
    bool capWheel, capDown, shotCapWheel;
    float capSince;
    Hud.CapCmd? capPending;
    Point? shotMouse; // a shot points the mouse at something to show its hover card
    Vector2? shotGround; // a shot points the 3D command banner cursor at a ground/enemy spot

    public BattleScreen(ScreenHost host) { this.host = host; }

    /// Called when a campaign battle is over and its result should go back to the map.
    public Action<BattleResult>? OnCampaignBattleOver;
    public Action? OnTitle;
    public Action<QuickBattleConfig?>? OnQuickSetup;
    QuickBattleConfig? lastQuickConfig;
    public Battle Battle => battle;
    public bool InCampaign => campaignBattle != null;
    public string? PendingShot { get => pendingShot; set => pendingShot = value; }
    public bool HasShots => shotDir != null || BrollActive;

    Ui tipUi = null!;

    /// Build the GPU mesh atlas and battle puppet workers on first battle entry rather than at boot.
    void Ensure3D()
    {
        if (puppet3D != null || host.MeshKit == null) return;
        meshAtlas = new MeshAtlas3D(GraphicsDevice, host.MeshKit);
        int nW = Math.Clamp(Environment.ProcessorCount, 1, 8);
        allBatches = new InstanceBatch[nW + 1];
        for (int i = 0; i < allBatches.Length; i++) allBatches[i] = new InstanceBatch();
        puppet3D = new Puppet3D(host.MeshKit, units3D) { SkinnedWargs = true, FxPuppet = puppet, Atlas = meshAtlas, InstBatch = allBatches[0], Ragdolls = ragdolls };
        workerVerts = new Verts<VertexPNCT>[nW];
        workerPuppets = new Puppet3D[nW];
        for (int i = 0; i < nW; i++)
        {
            workerVerts[i] = new Verts<VertexPNCT>();
            workerPuppets[i] = new Puppet3D(host.MeshKit, workerVerts[i]) { SkinnedWargs = true, FxPuppet = puppet, DeferHaze = true, Atlas = meshAtlas, InstBatch = allBatches[i + 1], Ragdolls = ragdolls };
        }
    }

    public void Load()
    {
        tipUi = new Ui(sb, art, font);
        puppet = new Puppet(art, sprites) { Soft = soft };
        hud = new Hud(sb, art, font);
        spriteFx = new AlphaTestEffect(GraphicsDevice)
        {
            Texture = art.Atlas, VertexColorEnabled = true, AlphaFunction = CompareFunction.Greater, ReferenceAlpha = 128,
            FogEnabled = true, FogColor = World.Horizon.ToVector3(), FogStart = World.FogStart, FogEnd = World.FogEnd,
        };
        shadowFx = new BasicEffect(GraphicsDevice) { TextureEnabled = true, Texture = art.Shadow };
        lineFx = new BasicEffect(GraphicsDevice) { VertexColorEnabled = true };
        // Every real entry builds its own battle; one made here costs seconds of boot and only scripted runs use it.
        if (HasShots || Clip.On || GpuReport.Requested) NewBattle();
    }

    // ---------- campaign hand-off ----------

    /// The quick battle's field. IRONFIELD_GROUND=preset[,river] (or just "river") picks it, IRONFIELD_LAYOUT=Ridge its shape;
    /// otherwise a meadow, and a third of quick battles have a river.
    TerrainParams QuickGround(Random rng)
    {
        var env = (Environment.GetEnvironmentVariable("IRONFIELD_GROUND") ?? "").Split(',');
        bool river = env.Contains("river") || (shotDir == null && rng.NextSingle() < 0.33f);
        var ground = env.Select(TerrainParams.Named).FirstOrDefault(g => g != null) ?? TerrainParams.Meadow;
        ground = ground with { River = river || ground.River };
        return Enum.TryParse<FieldLayout>(Environment.GetEnvironmentVariable("IRONFIELD_LAYOUT"), true, out var l) ? ground with { Layouts = new[] { l } } : ground;
    }

    /// A battle handed over by the campaign map: it opens in the deployment phase.
    public void BeginCampaign(BattleSetup s, CampaignState? keep = null)
    {
        campaignBattle = s;
        firstFight = null; setPiece = null;
        memory = keep;
        battleTutStep = keep is { TutorialStep: 2 } && !s.Options.Duel ? 0 : -1;
        battleTutTimer = 0;
        deployed = null;
        battle = new Battle(s.Seed, s.Player, s.Enemy, s.Options);
        groups.Clear();
        if (keep != null)
        {
            foreach (var (k, v) in keep.ControlGroups) groups[k] = v.ToList();
            if (keep.DivisionOrder.Count > 0)
            {
                int ord = 0;
                foreach (int cid in keep.DivisionOrder)
                    foreach (var sq in battle.Commanded.Where(s => s.Company?.Id == cid)) sq.RosterOrder = ord++;
                foreach (var sq in battle.Commanded.Where(s => s.Company == null || !keep.DivisionOrder.Contains(s.Company.Id))) sq.RosterOrder = ord++;
            }
            // The keys you gave companies last time, held to the rules of a key given now: one refused or doubled is dropped or traded.
            foreach (var why in CompanyKeys.Restore(battle.Commanded.ToList(), keep.DivisionBinds, ctl, battle.CompanyLabel)) battle.Log(why);
        }
        defaultDeploy = battle.DeploymentOf();
        if (keep is { DeployAsLast: true, LastDeploy.Count: > 0 } && !s.Options.Duel && battle.ApplyDeployment(keep.LastDeploy) > 0)
            battle.Log("Your companies stand as they did in your last battle.");
        battle.StartRecording(s.Seed);
        replaySaved = false;
        SetWorld();
        selected.Clear();
        yaw = MathHelper.PiOver2;
        pitch = 0.3f;
        paused = menuOpen = helpOpen = wheelOpen = fieldCommand = infoMode = false;
        kb = pkb = Inp.Keys();
        ms = pms = Inp.Mouse();
        if (s.Options.Duel)
        {
            // Single combat (P2): no lines to draw up, straight into your own eyes.
            deploying = false;
            SetCommand(false);
            UpdateCamera();
            battle.Log($"Single combat with {s.EnemyName}. The armies watch.");
            return;
        }
        StartDeployment();
        UpdateCamera();
        battle.Log((s.Field != "" ? $"The battle of {s.Field}, against {s.EnemyName}" : $"Battle against {s.EnemyName}") + $": {s.Options.Ground?.Name.ToLowerInvariant() ?? "open"} ground, {s.Options.Weather.Describe}.");
        if (!s.Options.Scouted) battle.Log("No scouts: you cannot see their ranks until the fight starts.");
    }

    public void StartDeployment()
    {
        deploying = true;
        SetCommand(true);
        blend = 1;
        intro = shotDir == null && !Ui.Instant ? 0 : -1;
    }

    // The opening sweep over the field (seconds into it; -1 = done) and the closing beat (seconds since the winner was known).
    float intro = -1, ending = -1;
    bool pursuing, pursuitEnded;
    const float IntroTime = 4.5f, EndBeat = 1.6f;
    /// The battle is decided but the result is not up yet: the field plays on at half speed and the camera rises.
    bool Ending => ending >= 0 && ending < EndBeat && shotDir == null;

    /// Debug staging for the host's campaign screenshots.
    public void StageCommandView(Vector2 focus, float camPitch2, float zoom2, bool startFight, bool bare = false)
    {
        if (bare) hudHidden = true;
        if (startFight) deploying = false;
        SetCommand(true);
        blend = 1;
        camFocus = focus; camPitch = camPitch2; zoom = zoom2;
    }

    /// Reproducible staging for IRONFIELD_QUICK_BENCH=1 (does not affect normal play).
    public void BenchStage(int stage)
    {
        intro = -1;
        hudHidden = false;
        if (stage == 0)
        {
            // Seeded quick battle with AutoPlayer so both armies advance and clash when unpaused.
            var rng = new Random(7);
            int men = int.TryParse(Environment.GetEnvironmentVariable("IRONFIELD_MEN"), out var m) ? m : Settings.Current.BattleSize / 2;
            battle = new Battle(7, Armies.Divide(Armies.Large(rng, 3, 0, men)), Armies.Divide(Armies.Large(rng, 3, 1, men)),
                new BattleOptions { Weather = Weather.Clear, Cap = Math.Max(Settings.Current.BattleSize, men * 2 + 20), Ground = TerrainParams.Meadow, AutoPlayer = true });
            SetWorld();
            deploying = true; paused = false;
            SetCommand(true); blend = 1;
            var mid = (battle.Centroid(0) + battle.Centroid(1)) * 0.5f;
            var d = battle.Centroid(1) - battle.Centroid(0);
            camFocus = mid; camYaw = MathF.Atan2(d.Y, d.X) + 0.55f; camPitch = 0.55f; zoom = 95f;
            UpdateCamera();
        }
        else if (stage == 1)
        {
            // Advance 22s into thick melee clash, then switch to Field View behind captain.
            deploying = false; paused = false;
            for (int i = 0; i < 22 * 60 && battle.Winner < 0; i++) battle.Update(1 / 60f);
            SetCommand(false); blend = 0;
            var d = battle.Centroid(1) - battle.Player.Pos;
            yaw = battle.Player.Heading = MathF.Atan2(d.Y, d.X); pitch = 0.16f;
            UpdateCamera();
        }
        else if (stage == 2)
        {
            // Active melee: Command Overview over the clash.
            deploying = false; paused = false;
            SetCommand(true); blend = 1;
            var mid = (battle.Centroid(0) + battle.Centroid(1)) * 0.5f;
            var d = battle.Centroid(1) - battle.Centroid(0);
            camFocus = mid; camYaw = MathF.Atan2(d.Y, d.X) + 0.65f; camPitch = 0.52f; zoom = 85f;
            UpdateCamera();
        }
    }

    void FinishCampaignBattle()
    {
        var r = battle.Result();
        if (memory != null)
        {
            // Remember this battle's deployment and your groups for the next (docs/archive/COMBAT_QOL.md Q6).
            if (deployed is { Count: > 0 }) memory.LastDeploy = deployed;
            memory.ControlGroups = groups.ToDictionary(g => g.Key, g => g.Value.Where(id => id > 0).ToList());
            memory.DivisionOrder = battle.Commanded.Where(s => s.Company is { Id: > 0 }).Select(s => s.Company!.Id).ToList();
            memory.DivisionBinds = battle.Commanded.Where(s => s.Company is { Id: > 0 } && s.CustomBind != null)
                .ToDictionary(s => s.Company!.Id, s => s.CustomBind!.Value.ToString());
            memory = null;
        }
        campaignBattle = null;
        deploying = false;
        OnCampaignBattleOver?.Invoke(r);
    }

    /// Launch a battle configured in the Battle Lab / Quick Battle tool.
    public void BeginQuickBattle(QuickBattleConfig cfg)
    {
        lastQuickConfig = cfg;
        campaignBattle = null;
        memory = null;
        firstFight = null; setPiece = null;
        battleTutStep = -1;
        deployed = null;
        var (seed, pArmy, eArmy, opts) = cfg.Build();
        battle = new Battle(seed, pArmy, eArmy, opts);
        battle.StartRecording(seed);
        replaySaved = false;
        SetWorld();
        battle.Log($"Battle Lab ({cfg.Preset}): {pArmy.Name} vs {eArmy.Name}, {(opts.Ground?.Name ?? "open").ToLowerInvariant()} ground, {opts.Weather.Describe}.");
        foreach (var p in ctl.Problems) battle.Log(p);
        selected.Clear();
        yaw = MathHelper.PiOver2;
        pitch = 0.3f;
        blend = 0;
        paused = menuOpen = helpOpen = wheelOpen = fieldCommand = infoMode = false;
        SetCommand(false);
        kb = pkb = Inp.Keys();
        ms = pms = Inp.Mouse();
        if (cfg.Mode == QuickBattleMode.Duel || cfg.SkipDeploy)
        {
            deploying = false;
            if (Spectating) InitSpectator();
            else SetCommand(cfg.AutoPlayer);
        }
        else StartDeployment();
        UpdateCamera();
    }

    public void NewBattle()
    {
        // Stand-in for the campaign map: both armies arrive with companies upgraded to some level (1-4).
        InitBroll();
        int seed = BrollActive ? brollSeed : shotDir != null ? PressSeed ?? 7 : Environment.TickCount;
        var rng = new Random(seed);
        var levels = (Environment.GetEnvironmentVariable("IRONFIELD_LEVELS") ?? (shotDir != null ? "4,3" : "")).Split(',');
        int mine = int.TryParse(levels[0], out var l0) ? l0 : rng.Next(1, 5);
        int theirs = levels.Length > 1 && int.TryParse(levels[1], out var l1) ? l1 : Math.Clamp(mine + rng.Next(-1, 2), 1, 4);
        // IRONFIELD_WEATHER=hour,rain,fog picks the weather; otherwise mostly fair days, sometimes dawn, dusk or rain.
        var wv = (Environment.GetEnvironmentVariable("IRONFIELD_WEATHER") ?? "").Split(',').Select(v => float.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var f) ? f : -1).ToArray();
        var weather = wv.Length >= 1 && wv[0] >= 0 ? new Weather(wv[0], wv.Length > 1 ? Math.Max(0, wv[1]) : 0, wv.Length > 2 ? Math.Max(0, wv[2]) : 0)
            : shotDir != null ? Weather.Clear : Weather.For(rng.NextSingle() < 0.7f ? 9 + rng.Next(8) : rng.Next(2) == 0 ? 6.5f : 18.5f, rng.Next(3), seed);
        // A quick battle fills the field: about half the battle size a side (IRONFIELD_MEN=n sets the men a side).
        int men = int.TryParse(Environment.GetEnvironmentVariable("IRONFIELD_MEN"), out var m) ? m : Settings.Current.BattleSize / 2;
        // IRONFIELD_AURA=tier[,order] gives the quick battle's captain an aura, a banner (docs/archive/KNIGHT_ORDERS.md), e.g. 4,rose.
        var aura = (Environment.GetEnvironmentVariable("IRONFIELD_AURA") ?? "").Split(',');
        int auraTier = int.TryParse(aura[0], out var at) ? Math.Clamp(at, 0, 5) : 0;
        battle = new Battle(seed, Armies.Divide(WithMages(Armies.Large(rng, Math.Clamp(mine, 1, 4), 0, men), 0)), Armies.Divide(WithMages(Armies.Large(rng, Math.Clamp(theirs, 1, 4), 1, men), 1)),
            new BattleOptions
            {
                EnemyDamage = Settings.Current.EnemyDamage, Weather = weather, Cap = Math.Max(Settings.Current.BattleSize, men * 2 + 20),
                Ground = QuickGround(rng), AuraTier = auraTier, BannerTier = auraTier, Gifts = Gifts.Usual(Gifts.Blade, auraTier).Concat(Gifts.Usual(Gifts.Banner, auraTier)).ToHashSet(),
                Motif = aura.Length > 1 ? aura[1] : "", AutoPlayer = (PressSeed != null && shotDir != null) || BrollActive,
            });
        battle.StartRecording(seed);
        replaySaved = false;
        SetWorld();
        battle.Log($"Your company (level {mine}) faces a level {theirs} host: {weather.Describe}.");
        foreach (var p in ctl.Problems) battle.Log(p);
        selected.Clear();
        yaw = MathHelper.PiOver2;
        pitch = 0.3f;
        blend = 0;
        paused = menuOpen = helpOpen = wheelOpen = fieldCommand = infoMode = false;
        SetCommand(false);
        kb = pkb = Inp.Keys();
        ms = pms = Inp.Mouse();
        // A quick battle opens deployed, like a campaign one. Shot runs start straight in, except the planning shots.
        if (shotDir == null || Environment.GetEnvironmentVariable("IRONFIELD_SHOTS_FROM") == "planning") StartDeployment();
        UpdateCamera();
    }

    /// IRONFIELD_MAGES=troop:team[:count],... adds companies of mages to the quick battle (e.g. galdr_masters:0,crimson_crones:1).
    static ArmySpec WithMages(ArmySpec army, int team)
    {
        var extra = (Environment.GetEnvironmentVariable("IRONFIELD_MAGES") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(e => e.Split(':')).Where(p => p.Length >= 2 && p[1] == team.ToString() && Troops.All.Any(t => t.Id == p[0]))
            .Select((p, i) => new Company(p[0], p.Length > 2 && int.TryParse(p[2], out var n) ? n : Rules.MaxMages, "casters", team * 1000 + 900 + i)).ToList();
        return extra.Count == 0 ? army : army with { Companies = army.Companies.Concat(extra).ToList() };
    }

    /// `baked`: this field's meshes, already made off the main thread (a film's cuts cannot wait for them).
    void SetWorld(World? baked = null)
    {
        Ensure3D();
        Looks.Grounded = false;
        Sky.Set(battle.Weather, nightFloor: film != null && filmPlace is Place.Kobs or Place.Dead ? 0.85f : 0.42f); // moonlight: dark, but you can still see who is who
        ResetMagicFx();
        ResetArrows();
        ResetSpectacle();
        ResetLod();
        markCount = markNext = 0; falling.Clear(); bearers.Clear(); ResetDebris(); trauma = hitPause = fovKick = killFlash = streakTimer = simAcc = soundscapeAcc = 0; killStreak = 0; killBannerText = ""; killBannerAt = -10; ending = -1; pursuing = pursuitEnded = false; lastHitAt = lastPlayerHp = -1; lastPlayerKills = 0;
        camInit = false; camKick = camKickVel = Vector3.Zero;
        Array.Clear(trample); trampleAt = 0; trampleDirty = true;
        world?.Dispose();
        World.BattleArms = battle.Options.EnemyArms;
        World.ArenaOptions = battle.Options;
        try
        {
            if (baked != null) (world = baked).Upload(GraphicsDevice);
            else world = new World(GraphicsDevice, battle.Terrain);
        }
        finally { World.ArenaOptions = null; }
        NewFieldLife();
    }

    void SetCommand(bool on)
    {
        bool wasCommand = command;
        command = on;
        fieldCommand = false;
        hudSynced = false;
        attackMoveMode = false;
        wheelOpen = false;
        holdHeld = -1;
        dragStart = null;
        boxStart = null;
        if (on)
        {
            camFocus = battle.Player.Pos; camYaw = yaw; camPitch = 0.95f;
            if (!wasCommand && !deploying) speed = HalfSpeed;
        }
        else
        {
            skipMouse = true;
            speed = NormalSpeed;
        }
    }

    /// A battle tip's step is done by doing it (the click or ENTER still steps it too).
    void TipDeeds()
    {
        bool ordered = ms.RightButton == ButtonState.Released && pms.RightButton == ButtonState.Pressed;
        if (deploying && ordered) Tips.Did("deploy", 0);
        else if (command)
        {
            if (ordered) Tips.Did("command", 0);
            if (ctl.Pressed(Act.Pause)) Tips.Did("command", 1);
            if (ctl.Pressed(Act.CommandView)) Tips.Did("command", 2);
        }
        else
        {
            if (ctl.Pressed(Act.Forward) || ctl.Pressed(Act.Back) || ctl.Pressed(Act.Left) || ctl.Pressed(Act.Right)) Tips.Did("field", 0);
            if (ctl.Pressed(Act.Attack) || ctl.Pressed(Act.Block)) Tips.Did("field", 1);
            if (ctl.Pressed(Act.CameraView) || ctl.Pressed(Act.CommandView) || ctl.Pressed(Act.Help)) Tips.Did("field", 2);
            if (ctl.Pressed(Act.Charge)) Tips.Did("listen", 0);
            if (ctl.Pressed(Act.HoldPosition) || ctl.Pressed(Act.OrderWheel)) Tips.Did("listen", 1);
        }
    }

    bool Pressed(Keys k) => kb.IsKeyDown(k) && !pkb.IsKeyDown(k);
    bool Overlay => menuOpen || helpOpen || (battle.Winner >= 0 && !pursuing && firstFight == null && setPiece == null);
    /// Tips wait while the menu, the controls or the result is up, so they never cover its buttons.
    bool TipsHeld => Overlay;
    bool LmbPressed => ms.LeftButton == ButtonState.Pressed && pms.LeftButton == ButtonState.Released;
    bool LmbReleased => ms.LeftButton == ButtonState.Released && pms.LeftButton == ButtonState.Pressed;

    /// One frame of the battle (the host has already updated the controls).
    public void Update(float dt)
    {
        if (BrollFixedDt() is float bdt) dt = bdt;
        pkb = kb; pms = ms;
        kb = Inp.Keys(); ms = Inp.Mouse();
        realTime += dt;
        if (film != null) { FilmUpdate(dt); return; } // BattleScreen.Film.cs
        if (battle.Winner >= 0 && !replaySaved && shotDir == null)
        {
            // Keep the last battle as a replay (roadmap E5): `--replay` plays it back exactly.
            replaySaved = true;
            try { battle.FinishRecording()?.Save("last-battle"); } catch (Exception e) { Console.WriteLine("replay not saved: " + e.Message); }
        }
        // One Enter is one step, by what was showing when this update began (EnterRoute): a tip, the start of the battle, the end
        // of the pursuit or the tally.
        var enterTo = Pressed(Keys.Enter)
            ? EnterRoute.Of(menuOpen || helpOpen, !TipsHeld && Tips.Active, deploying, pursuing, battle.Winner >= 0 && !pursuing && firstFight == null && !Ending)
            : EnterRoute.To.Nothing;
        if (enterTo == EnterRoute.To.Tip) Tips.Dismiss();
        if (SpectatorDevKeys()) return;
        else if (!TipsHeld && LmbPressed && Tips.Active && command && tipUi.Blocks(ms.Position)) Tips.Dismiss();
        if (!Settings.Current.TipsSeen.Contains("rescue"))
            for (int i = 0; i < battle.Units.Count; i++)
                if (battle.Rescuable(battle.Units[i]))
                {
                    Tips.Show("rescue", "One of your named men is down (the gold mark). Stand over him while the fight goes on\nand you carry him out alive, if you are quick.");
                    break;
                }
        if (deploying && !battle.Options.Duel) Tips.Show("deploy", $"Deployment. Select a company (click its card or press 1-9), then hold RMB and drag to draw its line.\nDrag your captain to choose where you start. Drag chosen companies to move them, {ctl.First(Act.RotateLeft)}/{ctl.First(Act.RotateRight)} to turn them. They stand behind the blue line. Press ENTER (or START BATTLE) to begin.");
        else if (!deploying) Tips.Drop("deploy");
        if (!deploying && !command && battle.Player.Active)
        {
            Tips.Show("field", $"Field view: you fight. On horseback {ctl.First(Act.Forward)}/{ctl.First(Act.Back)} rein, {ctl.First(Act.Left)}/{ctl.First(Act.Right)} turn, {ctl.First(Act.Sprint)} gallops.\nMove the mouse to choose a swing direction, {ctl.First(Act.Attack)} to attack, {ctl.First(Act.Block)} to block (match the red mark to parry).\n{ctl.First(Act.CameraView)}: see through his eyes, or from behind him. {ctl.First(Act.CommandView)}: the overhead command view. {ctl.First(Act.Help)}: all the keys.");
            if (battle.Time > 12 && !Settings.Current.HideControlHints)
                Tips.Show("fieldcmd", Settings.Current.ToggleFieldCommand
                    ? $"Command mode: press {ctl.First(Act.FieldCommand)} in the field view and the mouse is yours. Pick companies from the list at the left, then right-click the ground or use the bar below.\nPress {ctl.First(Act.FieldCommand)} again to fight on. {ctl.First(Act.CommandView)} is different: it lifts you to the overhead view of the whole field, and {ctl.First(Act.CommandView)} again brings you back."
                    : $"Command mode: hold {ctl.First(Act.FieldCommand)} in the field view and the mouse is yours. Pick companies from the list at the left, then right-click the ground or use the bar below.\nLet go of {ctl.First(Act.FieldCommand)} to fight on. {ctl.First(Act.CommandView)} is different: it lifts you to the overhead view of the whole field, and {ctl.First(Act.CommandView)} again brings you back.");
            if (battle.Time > 6) Tips.Show("listen", $"Your men listen in groups: 1 left, 2 centre, 3 right of the foot, 4 bows, 5 horse, 0 all. {ctl.First(Act.Charge)} sends them at the company you look at.\nHold {ctl.First(Act.HoldPosition)} and let go: they draw up on the ground you look at. Hold {ctl.Name(Act.OrderWheel)}: the order ring.");
        }
        if (command && !deploying)
        {
            Tips.Show("command", $"Command view: you are the general. Select companies, RMB to move them, RMB-drag to draw a line, RMB on an enemy to attack it.\nThe deck at the bottom right shows what they can do. {ctl.First(Act.Pause)} pauses; the bars at the top left set the speed.\nYour captain keeps his guard but does not strike: FIGHT ({ctl.First(Act.CommandView)}) steps back into him, and he inspires the men near him.");
        }
        if (deploying) GroundTips();
        else MagicTips();
        if (!TipsHeld) TipDeeds();

        if (ctl.Pressed(Act.Menu)) { if (helpOpen) helpOpen = false; else if (battle.Winner < 0 || pursuing) menuOpen = !menuOpen; skipMouse = true; }
        if (ctl.Pressed(Act.Help)) { helpOpen = !helpOpen; skipMouse = true; }
        // Pillar 4 P4.4: Victory ride-down pursuit state while routing enemies remain on the field.
        if (firstFight != null) pursuing = false;
        else if (battle.Winner == 0 && !pursuitEnded && !battle.Options.Duel && battle.Player.Active && shotDir == null)
        {
            bool foesFleeing = false;
            for (int i = 0; i < battle.Units.Count; i++)
                if (battle.Units[i].Team == 1 && battle.Units[i].Active && battle.Units[i].Routing) { foesFleeing = true; break; }
            pursuing = foesFleeing;
            if (!foesFleeing) pursuitEnded = true;
            else if (!menuOpen && !helpOpen && (enterTo == EnterRoute.To.Pursuit || ctl.Pressed(Act.CommandView)))
            {
                pursuing = false;
                pursuitEnded = true;
            }
        }
        else if (battle.Winner != 0) pursuing = false;
        SyncHud();

        bool alive = battle.Player.Active;
        infoMode = !Overlay && ctl.Down(Act.InfoMode);
        if (Overlay || SetPieceCutting)
        {
            battle.Input = new PlayerInput { Dir = aimDir };
            wheelOpen = false;
            fieldCommand = false;
            if (enterTo == EnterRoute.To.Result) { if (campaignBattle != null) FinishCampaignBattle(); else NewBattle(); }
            else if (!Ending && LmbPressed && hud.MenuAt(ms.Position) is MenuItem m) MenuChoice(m);
        }
        else
        {
            bool spectating = Spectating && !deploying;
            if (spectating)
            {
                if (ctl.Pressed(Act.Pause)) paused = !paused;
                if (ctl.Pressed(Act.Slower) && speed > 0) speed--;
                if (ctl.Pressed(Act.Faster) && speed < Speeds.Length - 1) speed++;
                SpectatorControls(dt);
            }
            else
            {
                bool falling = immersion.StepKnockdown(alive, !deploying && !command && shotDir == null, dt, hurtSide);
                if ((!alive && !falling || deploying) && !command) SetCommand(true);
                else if (alive && !deploying && ctl.Pressed(Act.CommandView))
                    SetCommand(!command);
                if (shotDir == null)
                {
                    bool wasFieldCmd = fieldCommand;
                    if (!command && !deploying && alive)
                    {
                        if (Settings.Current.ToggleFieldCommand) { if (ctl.Pressed(Act.FieldCommand)) fieldCommand = !fieldCommand; }
                        else fieldCommand = ctl.Down(Act.FieldCommand);
                    }
                    else fieldCommand = false;
                    if (fieldCommand != wasFieldCmd)
                    {
                        dragStart = null; boxStart = null; attackMoveMode = false; holdHeld = -1;
                        if (fieldCommand) { wheelOpen = capWheel = capDown = false; }
                        else skipMouse = true;
                    }
                }
                if (deploying && (ctl.Pressed(Act.Pause) || enterTo == EnterRoute.To.Start || (LmbPressed && hud.StartAt(ms.Position))))
                {
                    BeginFight(); // the horn, and the drop onto the captain (BattleScreen.Planning.cs)
                    if (Spectating) InitSpectator();
                    return;
                }
                else if (ctl.Pressed(Act.Pause))
                {
                    // On foot in field view, Space dodges when shared with Act.Dodge; in command view or mounted it pauses.
                    bool dodgeSharesPause = !command && !fieldCommand && !battle.Player.Mounted && ctl.Binds.TryGetValue(Act.Pause, out var pb) && ctl.Binds.TryGetValue(Act.Dodge, out var db) && pb.Any(db.Contains);
                    if (!dodgeSharesPause) paused = !paused;
                }
                if (ctl.Pressed(Act.Slower) && speed > 0) speed--;
                if (ctl.Pressed(Act.Faster) && speed < Speeds.Length - 1) speed++;
                OrderKeys();
                if (command) CommandControls(dt); else FieldControls(dt);
            }
        }
        IsMouseVisible = command || fieldCommand || Overlay;
        battle.Commanding = command;
        if (!deploying) battle.SettleKeyPlaces();

        // The opening sweep runs until it ends or you press anything.
        if (intro >= 0) { intro += dt; if (intro > IntroTime || LmbPressed || Inp.Keys().GetPressedKeyCount() > 0) intro = -1; }
        if (battle.Winner >= 0) ending = ending < 0 ? 0 : ending + dt;
        if (BrollActive) { deploying = false; paused = false; }
        if (tpShots != null && !tpDrawn) return; // the strips step once a drawn frame, so the springs see every tick
        tpDrawn = false;
        float scale = paused || menuOpen || helpOpen || deploying ? 0 : wheelOpen || capWheel ? RingTimeScale : 1; // the rings slow the field while you choose
        scale *= Speeds[speed];
        if (Ending && !pursuing) scale = 0.5f; // the last moments of the fight, slowed, before the result
        if (hitPause > 0) { hitPause -= dt; scale = 0; } // your blow lands: the moment holds (the sim simply waits; replays are unchanged)
        scale *= BeatScale; // the battle's cinematic beat slows the view (docs/archive/SPECTACLE.md S1); each tick's step is recorded
        scale *= SetPieceSlow; // a story fight's cutscenes and prompts (BattleScreen.SetPiece.cs)
        if (scale > 0 && Settings.Current.PauseOnAlerts && battle.Alerts.Count > alertsSeen
            && battle.Alerts.Skip(alertsSeen).Any(a => a.Kind is "breaking" or "horse" or "leaderless")) { paused = true; scale = 0; battle.Log("Paused: see the alert."); }
        alertsSeen = battle.Alerts.Count;
        if (singleStep)
        {
            singleStep = false;
            const float FixedDt = 1f / 60f;
            battle.Update(FixedDt);
            firstFight?.Update();
            if (battle.Sounds.Count > 0) { PlaySounds(); LeaveMarks(); }
            Effects(FixedDt);
            PlayPlayerSounds(); TrackArrows(); Feel(); Trample();
            if (battle.WallVersion != wallSeen) { wallSeen = battle.WallVersion; world.RebuildFoliage(); }
            SpectacleFrame(FixedDt);
        }
        else if (scale > 0)
        {
            // Fixed-timestep accumulator (60 Hz) avoids both over-ticking above 60 fps and the 2x-tick cliff at 59 fps.
            float FixedDt = 1f / 60f * (Clip.On ? MathF.Min(1, Clip.Speed) : SetPieceSlow); // a clip's or a story's slow motion steps finer
            simAcc = MathF.Min(simAcc + dt * scale, FixedDt * 8f);
            bool stepped = false;
            int simTicks = 0;
            FrameProf.Begin("simTick");
            while (simAcc >= FixedDt)
            {
                battle.Update(FixedDt);
                firstFight?.Update();
                simAcc -= FixedDt;
                stepped = true;
                simTicks++;
                if (battle.Sounds.Count > 0) { PlaySounds(); LeaveMarks(); }
            }
            FrameProf.End("simTick");
            if (FrameProf.On) FrameProf.Count("simTicks", simTicks);
            FrameProf.Begin("fxPost");
            Effects(dt * scale);
            UpdateDebris(frameDt);
            if (killFlash > 0) killFlash = MathF.Max(0, killFlash - frameDt * 3.2f);
            if (streakTimer > 0) { streakTimer -= frameDt; if (streakTimer <= 0) killStreak = 0; }
            if (stepped) { PlayPlayerSounds(); TrackArrows(); Feel(); Trample(); if (battle.WallVersion != wallSeen) { wallSeen = battle.WallVersion; world.RebuildFoliage(); } }
            SpectacleFrame(dt);
            FrameProf.End("fxPost");
        }
        FieldLife(dt * scale);
        FirstFightFrame(dt);
        SetPieceFrame(dt);
        soundscapeAcc += dt;
        if (soundscapeAcc >= 0.1f || battle.Winner >= 0) { soundscapeAcc = 0; Soundscape(); }
        blend = PlanningFrame(dt) ?? Math.Clamp(blend + (command ? dt : -dt) / BlendTime, 0, 1); // the drop onto the captain runs its own time
        frameDt = dt;
        if (BrollActive) { BrollScript(); hudSynced = false; }
        else if (shotDir != null) { shotFrames++; if (PressSeed != null) PressScript(); else ShotScript(); hudSynced = false; }
        UpdateCamera();
        StepImmersion(dt);
    }

    readonly List<(Cue Cue, Vector2 Pos)> sortedSounds = new();
    Battle? suiteFor;
    string foeCultureSuite = "battle_azure";

    /// Battle sound cues, heard from the camera (in command view from the ground focus so zooming out never silences the fight).
    void PlaySounds()
    {
        var audio = host.Audio;
        if (audio == null || !audio.Enabled) return;
        var right = Matrix.Invert(view).Right;
        var listener = Vector3.Lerp(eye, focusPoint + new Vector3(0, 8f, 0), blend);
        var listener2 = new Vector2(listener.X, listener.Z);
        float zoomScale = 1f + MathF.Max(0, zoom - 45f) * 0.01f * blend;
        if (battle.Sounds.Count > 0)
        {
            sortedSounds.Clear();
            sortedSounds.AddRange(battle.Sounds);
            sortedSounds.Sort((a, b) => Vector2.DistanceSquared(a.Pos, listener2).CompareTo(Vector2.DistanceSquared(b.Pos, listener2)));
            foreach (var (cue, p) in sortedSounds)
            {
                float range = cue switch
                {
                    Cue.Shout or Cue.Horn or Cue.Rout or Cue.Cheer or Cue.HornRetreat or Cue.TrollRoar or Cue.WolfHowl or Cue.WyvernScreech or Cue.AuraBreakthrough => 220,
                    Cue.Crash or Cue.CrowSwarm or Cue.WallFall => 260,
                    Cue.Ram or Cue.RamSwing or Cue.EngineRelease or Cue.EngineWinch or Cue.RaiseDead or Cue.ChampionClash or Cue.BearRoar => 180,
                    Cue.Volley => 150,
                    _ => 120,
                } * zoomScale;
                bool nearPlayer = battle.Player.Active && Vector2.DistanceSquared(p, battle.Player.Pos) < 9f;
                audio.PlayAt(cue, new Vector3(p.X, battle.Terrain.Height(p) + 1, p.Y), listener, right, range, priority: nearPlayer);
            }
        }
    }

    void PlayPlayerSounds()
    {
        var audio = host.Audio;
        if (audio == null || !audio.Enabled) return;
        var pl = battle.Player;
        if (pl.Active && !command && pl.Hp < pl.Type.MaxHp * 0.28f && (pulseTimer -= frameDt) <= 0)
        {
            pulseTimer = 0.95f;
            audio.Play(Cue.LowHpPulse, 0.55f, priority: true);
        }
        bool spanning = pl.Active && Look.GripOf(pl.Type.Look.Weapon) == Grip.Crossbow && pl.Cooldown > 0.35f;
        if (spanning && !wasSpanning)
        {
            var right = Matrix.Invert(view).Right;
            audio.PlayAt(Cue.CrossbowSpan, new Vector3(pl.Pos.X, battle.Terrain.Height(pl.Pos) + 1, pl.Pos.Y), eye, right, 35, priority: true);
        }
        wasSpanning = spanning;
    }
    float pulseTimer;
    bool wasSpanning;

    /// Water within earshot of the camera's ground point (a few points round it), for the river bed.
    bool NearWater(Vector2 ear)
    {
        for (int i = 0; i < 6; i++)
        {
            float a = i * MathF.Tau / 6;
            if (battle.Terrain.WaterDepth(ear + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 25f) > 0.01f) return true;
        }
        return false;
    }

    /// Ambient beds and music: galloping and melee din by how much is near the camera; 4-stem adaptive battle suites and outcome scores.
    void Soundscape()
    {
        var audio = host.Audio;
        if (audio == null) return;
        if (suiteFor != battle)
        {
            suiteFor = battle;
            string culture = "azure";
            if (battle.Armies[1] is { } a1)
                foreach (var c in a1.Companies)
                {
                    string cc = Troops.Get(c.Troop).Culture;
                    if (cc is not ("common" or "wild" or "")) { culture = cc; break; }
                }
            foeCultureSuite = culture switch
            {
                "crimson" => "battle_crimson",
                "northern" => "battle_north",
                "southern" => "battle_sunward",
                "steppe" => "battle_steppe",
                "league" => "battle_league",
                "order" => "battle_order",
                _ => "battle_azure",
            };
        }
        var ear = new Vector2(focusPoint.X, focusPoint.Z);
        float range = 25 + 30 * blend;
        int horses = 0, fighting = 0, field = 0, marching = 0, men = 0, nearMen = 0;
        float closestEnemyDist = float.MaxValue;
        bool foeUndead = false, foeWild = false;
        foreach (var u in battle.Units)
        {
            if (u.Team == 1)
            {
                if (u.Type.Has("bones") || u.Type.Has("raise") || u.Type.Look.Face == "ghoul") foeUndead = true;
                if (u.Type.Wild) foeWild = true;
            }
            if (!u.Active) continue;
            men++;
            closestEnemyDist = MathF.Min(closestEnemyDist, u.EnemyDist);
            if (u.EnemyDist < 4) field++; // men in contact anywhere: the roar of the whole battle
            float d2 = Vector2.DistanceSquared(u.Pos, ear);
            if (d2 < 70 * 70) nearMen++;
            if (d2 > range * range) continue;
            if (u.Mounted && MathF.Abs(u.Speed) > 5) horses++;
            else if (!u.Mounted && MathF.Abs(u.Speed) > 0.8f && u.EnemyDist > 4) marching++;
            if (u.Action is UnitAction.Windup or UnitAction.Active or UnitAction.Recover && u.Type.Ammo == 0) fighting++;
        }
        bool hushed = paused || menuOpen; // a pause holds the field's air but stills the fight
        float hush = 1 - 0.6f * MathF.Max(BeatAmount, Sky.OmenDark); // a beat or a gathering working quiets the field
        float fight = hushed ? 0 : MathF.Min(1, fighting / 10f) * hush;
        float roar = hushed ? 0 : MathF.Min(1, MathF.Sqrt(field / 300f)) * hush;
        bool snow = battle.Weather.Snow;
        // The field's own air, there from the first moment of deployment: wind, and by day birds, by night crickets,
        // both driven off as the fighting grows.
        float calm = 1 - MathF.Min(1, MathF.Max(fight, MathF.Max(roar * 1.5f, audio.DistantBattle)));
        float crestWind = Math.Clamp((battle.Terrain.Height(ear) - 4f) / 14f, 0f, 0.35f);
        float windBoost = (!command ? immersion.GallopWind * 0.45f : 0f) + crestWind;
        audio.Beds(Math.Clamp(0.55f + 0.35f * (1 - Sky.OmenDark * 0.8f) * (1 - fight * 0.5f) + windBoost, 0f, 1.35f),
            hushed ? 0 : MathF.Min(1, horses / 4f) * hush, fight,
            roar, hushed ? 0 : MathF.Min(1, marching / 20f) * hush, snow ? 0 : battle.Weather.Rain);
        if (!snow && battle.Weather.Rain < 0.4f)
        {
            audio.SetBed(Bed.Birds, (1 - Sky.Night) * calm * 0.7f);
            audio.SetBed(Bed.Crickets, Sky.Night * calm * 0.8f);
        }
        // The army: men standing to, harness, horses, a cough and a word, by how many stand near.
        audio.SetBed(Bed.Host, MathF.Min(1, MathF.Sqrt(nearMen / 160f)) * (1 - fight * 0.6f));
        audio.SetBed(Bed.FarBattle, hushed ? 0 : MathF.Max(audio.DistantBattle, roar * 0.5f) * hush);
        if (snow) audio.SetBed(Bed.Blizzard, 0.65f);
        if (battle.Terrain.WaterDepth(ear) > 0.01f || NearWater(ear)) audio.SetBed(Bed.River, 0.55f);
        if (battle.Terrain.GroundAt(ear) is GroundKind.Wood or GroundKind.DenseWood) audio.SetBed(Bed.Forest, 0.7f);
        if (Sky.OmenDark > 0.05f) audio.SetBed(Bed.OmenDrone, Sky.OmenDark);

        string suiteId = battle.Options.Duel ? "battle_duel"
            : battle.Options.Tournament ? "battle_tournament"
            : battle.Options.Siege ? "battle_siege"
            : battle.Options.Madness > 0 ? "battle_hollow"
            : foeUndead ? "battle_undead"
            : foeWild ? "battle_beasts"
            : foeCultureSuite;

        float s0 = 1f, s1 = 0f, s2 = 0f, s3 = 0f;
        if (!deploying)
        {
            int totalUnits = battle.Units.Count;
            float casualtyRatio = totalUnits == 0 ? 0f : (totalUnits - men) / (float)totalUnits;
            s0 = 1f;
            // The pulse is in from the advance; the melee stem comes in with the first blows, not at a third of the field.
            s1 = Math.Clamp(battle.Arrows.Count > 0 || closestEnemyDist < 90f ? 0.5f + 0.5f * MathF.Min(1f, field / 30f + battle.Arrows.Count / 10f) : 0.3f, 0f, 1f);
            s2 = men == 0 || field < 6 ? 0f : Math.Clamp(0.45f + 4f * field / men, 0f, 1f);
            s3 = battle.ClashOn || battle.BrokeThrough || Sky.OmenDark > 0.2f || battle.Wall is { AnyGateOpen: true }
                ? 1f
                : Math.Clamp((casualtyRatio - 0.32f) * 2.5f, 0f, 1f);
        }

        string outcomeId = battle.Winner == 0
            ? (battle.Options.Duel || battle.Options.Tournament ? "victory_duel" : (battle.Options.Siege || battle.BrokeThrough || battle.Units.Count > 250 ? "victory_heroic" : "victory_field"))
            : battle.Winner == 1
                ? (battle.Options.Siege || !battle.Player.Active ? "defeat_fallen" : "defeat_field")
                : "";

        if (filmMusic != "")
        {
            if (filmMusic == "silence") audio.Music(MusicTrack.None);
            else audio.UpdateBattleMusic(filmMusic, false, false, "", filmStems.X, filmStems.Y, filmStems.Z, filmStems.W);
            return;
        }
        audio.UpdateBattleMusic(suiteId, battle.Winner == 0, battle.Winner == 1, outcomeId, s0, s1, s2, s3);
        if (battle.Winner == 0 && !cheered) { cheered = true; audio.Play(Cue.Cheer, 0.9f); } // your men cheer the day
        if (battle.Winner < 0) cheered = false;
    }
    bool cheered;

    /// The dotted way the first chosen company would take while you draw an order (round a river by the ford, through a hedge's gap).
    List<Vector2>? route;
    Vector2? routeAt;
    bool hudSynced;

    /// Hand the HUD everything it shows, and lay it out (also used for clicks).
    void SyncHud()
    {
        hudSynced = true;
        hud.B = battle; hud.Selected = selected; hud.Ctl = ctl; hud.Minimap = world.Minimap; hud.GroundMap = world.GroundMap;
        bool tac = command || fieldCommand;
        hud.GroundView = groundView ?? deploying; // the ground map is up while you deploy, until you close it
        hud.GroundLine = tac && shotMouse == null && !hud.Over(ms.Position) && dragStart == null ? Grounds.Describe(battle.Terrain.GroundAt(mouseGround)) : null;
        hud.OrderWarning = tac && dragStart != null && Targets().Count > 0 ? battle.GroundWarning(Targets(), mouseGround) : null;
        if (tac && dragStart != null && Targets() is { Count: > 0 } ts)
        {
            if (routeAt == null || Vector2.DistanceSquared(routeAt.Value, mouseGround) > 4) { route = battle.Route(ts[0], mouseGround); routeAt = mouseGround; }
        }
        else { route = null; routeAt = null; }
        hud.CastBy = castBy; hud.CastPick = castPick;
        hud.HoldPlace = tac ? -1 : holdHeld; hud.LookFoe = !tac && !deploying && !Overlay && Targets().Count > 0 ? LookFoe() : null;
        hud.Command = command; hud.FieldCommand = fieldCommand; hud.InfoMode = infoMode; hud.Paused = paused; hud.Speed = Speeds[speed]; hud.SpeedIdx = speed; hud.AttackMoveMode = attackMoveMode; hud.MenuOpen = menuOpen; hud.HelpOpen = helpOpen;
        hud.Pursuing = pursuing;
        hud.VictorySince = ending;
        hud.ShowResult = battle.Winner >= 0 && !pursuing && !helpOpen && !Ending;
        hud.InCampaign = campaignBattle != null;
        hud.Deploying = deploying;
        hud.TipOwnsEnter = !TipsHeld && Tips.Active;
        hud.DeployLast = memory is { LastDeploy.Count: > 0 } && !battle.Options.Siege && !battle.Options.Tournament ? memory.DeployAsLast : null;
        if (!deploying) rebindingSquad = null;
        hud.RebindingSquad = rebindingSquad;
        hud.Dragging = dragCard is { } dc && dragMoved ? dc : null;
        hud.DragGrabOffset = dragGrabOffset;
        hud.WheelOpen = wheelOpen; hud.CapWheelOpen = capWheel; hud.WheelSector = WheelSector() ?? -1; hud.WheelCenter = command && wheelOpen ? wheelOrigin : null;
        hud.Aim = aimDir; hud.View = view; hud.Proj = proj; hud.Mouse = shotMouse ?? (shotNoMouse ? new Point(-999, -999) : ms.Position);
        hud.HudMode = EffectiveHudMode; hud.TopVis = immersion.TopVis; hud.VitalsVis = immersion.VitalsVis; hud.OrdersVis = immersion.OrdersVis;
        hud.Box = boxStart is Point b && command ? BoxOf(b, ms.Position) : null;
        hud.HoverSquad = tac && shotMouse == null && !shotNoMouse && !hud.Over(ms.Position) ? PickSquad(mouseGround, 1) ?? PickSquad(mouseGround, 0) : null;
        if (hud.Box is { Width: < 6, Height: < 6 }) hud.Box = null;
        hud.Layout(GraphicsDevice.Viewport);
    }

    void MenuChoice(MenuItem m)
    {
        switch (m)
        {
            case MenuItem.Resume: menuOpen = false; skipMouse = true; break;
            case MenuItem.Controls: helpOpen = true; break;
            case MenuItem.NewBattle:
                if (lastQuickConfig != null) BeginQuickBattle(lastQuickConfig);
                else NewBattle();
                break;
            case MenuItem.BattleSetup: menuOpen = false; OnQuickSetup?.Invoke(lastQuickConfig); break;
            case MenuItem.Quit: Exit(); break;
            case MenuItem.Withdraw when firstFight != null: LeaveFirstFight(false); break;
            case MenuItem.Withdraw when setPiece != null: LeaveSetPiece(); break;
            case MenuItem.Withdraw: battle.Withdraw(); menuOpen = false; break;
            case MenuItem.Settings: host.OpenSettings(); break;
            case MenuItem.Continue: FinishCampaignBattle(); break;
            case MenuItem.Title: menuOpen = false; OnTitle?.Invoke(); break;
        }
    }
}
