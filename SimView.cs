using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Ironfield;

/// Colour coding modes for the 2D top-down dot simulator.
public enum SimColorMode { TeamState, Behavior, Morale, Stamina }

/// Headless configuration and CLI parser for `--sim` (kept free of graphics types so tests can exercise it).
public sealed class SimConfig
{
    public static readonly string[] PresetNames =
    {
        "WINGS", "OPEN FIELD", "RIVER", "CAVALRY", "VILLAGE",
        "MONSTERS", "ARCANA", "TOWN SIEGE", "CASTLE SIEGE", "GREAT CASTLE", "AI ARENA",
    };

    public static readonly FieldLayout?[] Layouts =
        new FieldLayout?[] { null }.Concat(Enum.GetValues<FieldLayout>().Select(l => (FieldLayout?)l)).ToArray();

    public string Preset = "WINGS";
    public string? CustomSpec;
    public int Seed = 7;
    public int? Faction0, Faction1;
    public int? Men0, Men1;
    public FieldLayout? LayoutOverride;
    public bool NoRout;
    public SimColorMode InitialMode = SimColorMode.TeamState;

    /// Parse `--sim` arguments into a ready-to-build config.
    public static SimConfig Parse(string[] args)
    {
        var cfg = new SimConfig();
        for (int i = 0; i < args.Length; i++)
        {
            string a = args[i];
            string low = a.ToLowerInvariant();
            if (low == "--seed" && i + 1 < args.Length && int.TryParse(args[++i], out int s))
                cfg.Seed = Math.Clamp(s, 1, 99999);
            else if (low == "--layout" && i + 1 < args.Length && Enum.TryParse<FieldLayout>(args[++i], true, out var lay))
                cfg.LayoutOverride = lay;
            else if (low == "--men" && i + 1 < args.Length)
                ParseMen(args[++i], cfg);
            else if (low == "--f0" && i + 1 < args.Length)
                cfg.Faction0 = ParseFaction(args[++i]);
            else if (low == "--f1" && i + 1 < args.Length)
                cfg.Faction1 = ParseFaction(args[++i]);
            else if (low == "--norout")
                cfg.NoRout = true;
            else if (low == "--mode" && i + 1 < args.Length)
                cfg.InitialMode = ParseMode(args[++i]);
            else if (!a.StartsWith("--"))
            {
                string? preset = PresetNames.FirstOrDefault(p => p.Equals(a, StringComparison.OrdinalIgnoreCase));
                if (preset != null) { cfg.Preset = preset; cfg.CustomSpec = null; }
                else { cfg.CustomSpec = a; cfg.Preset = "CUSTOM"; }
            }
        }
        return cfg;
    }

    static void ParseMen(string s, SimConfig cfg)
    {
        var parts = s.ToLowerInvariant().Split('v');
        if (parts.Length == 2 && int.TryParse(parts[0], out int a) && int.TryParse(parts[1], out int b))
        {
            cfg.Men0 = Math.Clamp(a, 1, 2000);
            cfg.Men1 = Math.Clamp(b, 1, 2000);
        }
        else if (int.TryParse(s, out int n))
        {
            cfg.Men0 = cfg.Men1 = Math.Clamp(n, 1, 2000);
        }
    }

    public static int? ParseFaction(string s)
    {
        string low = s.Trim().ToLowerInvariant();
        if (low is "bandit" or "bandits") return -1;
        if (low is "monster" or "monsters" or "beasts" or "wild") return -2;
        if (int.TryParse(low, out int id)) return Math.Clamp(id, -2, Factions.All.Count - 1);
        for (int i = 0; i < Factions.All.Count; i++)
            if (Factions.All[i].Name.Contains(low, StringComparison.OrdinalIgnoreCase)) return i;
        return null;
    }

    public static SimColorMode ParseMode(string? s) => (s ?? "").Trim().ToLowerInvariant() switch
    {
        "behavior" or "behaviour" or "ai" => SimColorMode.Behavior,
        "morale" => SimColorMode.Morale,
        "stamina" or "urge" => SimColorMode.Stamina,
        _ => SimColorMode.TeamState,
    };

    /// Build a QuickBattleConfig with AutoPlayer enabled so both sides are fully AI-commanded.
    public QuickBattleConfig ToQuickConfig()
    {
        var q = (!string.IsNullOrWhiteSpace(CustomSpec)
            ? QuickBattleConfig.ParseArenaEnv(CustomSpec)
            : null) ?? QuickBattleConfig.FromPreset(Preset, Seed);
        q.Seed = Seed;
        q.AutoPlayer = true;
        if (NoRout) q.NoRout = true;
        if (LayoutOverride != null) q.Layout = LayoutOverride;
        if (Faction0 is int f0) { q.Player.Faction = f0; q.Player.Custom = false; }
        if (Faction1 is int f1) { q.Enemy.Faction = f1; q.Enemy.Custom = false; }
        if (Men0 is int m0) { q.Player.Men = m0; q.Player.Custom = false; }
        if (Men1 is int m1) { q.Enemy.Men = m1; q.Enemy.Custom = false; }
        return q;
    }

    /// Build a fresh headless Battle and record the resolved factions.
    public (Battle Battle, QuickBattleConfig Quick) BuildBattle()
    {
        var q = ToQuickConfig();
        var (seed, pArmy, eArmy, opts) = q.Build();
        return (new Battle(seed, pArmy, eArmy, opts), q);
    }

    public void CyclePreset(int delta)
    {
        int idx = Array.FindIndex(PresetNames, p => p.Equals(Preset, StringComparison.OrdinalIgnoreCase));
        if (idx < 0) idx = 0;
        idx = (idx + delta + PresetNames.Length) % PresetNames.Length;
        Preset = PresetNames[idx];
        CustomSpec = null;
        Faction0 = Faction1 = null;
        Men0 = Men1 = null;
        LayoutOverride = null;
    }

    public void CycleLayout(int delta)
    {
        int idx = Array.IndexOf(Layouts, LayoutOverride);
        if (idx < 0) idx = 0;
        LayoutOverride = Layouts[(idx + delta + Layouts.Length) % Layouts.Length];
    }

    public int CycleFaction(int team, int current, int delta)
    {
        int min = -2, max = Factions.All.Count - 1, span = max - min + 1;
        int next = min + ((current - min + delta + span) % span);
        if (team == 0) Faction0 = next;
        else Faction1 = next;
        return next;
    }
}

/// Non-headless 2D top-down dot battle simulator for visually studying AI tactics, formations, and behaviour collisions.
/// Launches standalone from `Program.cs --sim` without loading 3D meshes, sprite sheets, or audio.
public sealed partial class SimView : Game
{
    static readonly float[] SpeedSteps = { 0.25f, 0.5f, 1f, 2f, 4f, 8f, 16f };
    const float FixedDt = 1f / 60f;
    const int TopBarH = 44, BottomBarH = 34, InspectorW = 304;

    readonly GraphicsDeviceManager gdm;
    readonly SimConfig config;
    SpriteBatch sb = null!;
    PixelFont font = null!;
    Texture2D px = null!, discTex = null!, ringTex = null!, diamondTex = null!, ovalTex = null!, arcTex = null!;
    Texture2D? terrainTex;
    float terrainExtent = 140f;

    Battle battle = null!;
    QuickBattleConfig activeQuick = null!;
    float simAccum;
    int speedIdx = 2; // 1.0x
    bool paused;
    bool showInspector = true;
    SimColorMode colorMode;

    // Toggleable tactical overlays (keys 1..7)
    bool ovOrders = true;     // [1] squad anchors, targets, formation brackets & bend
    bool ovLabels = true;     // [2] compact squad headers & mini morale bar
    bool ovSlots;             // [3] unit pos -> formation slot lines
    bool ovDuels;             // [4] unit duel/target/shotAt lines & leader rings
    bool ovArrows = true;     // [5] arrows, bolts, javelins, engine shots
    bool ovPaths = true;      // [6] cavalry rally points & obstacle flow/waypoints
    bool ovDead = true;       // [7] fallen corpse markers

    // Camera (world X -> screen right, world Y -> screen up)
    Vector2 camCenter;
    float zoom = 4.5f; // pixels per world metre
    bool dragging;
    Point dragStart;
    Vector2 dragCamStart;

    // Selection & hover
    Squad? selectedSquad;
    Unit? selectedUnit;
    Squad? hoveredSquad;
    Unit? hoveredUnit;
    bool followSelected;

    // Input state
    KeyboardState prevKb;
    MouseState prevMs;

    // Clickable UI hit-targets rebuilt each Draw
    readonly List<(Rectangle Rect, Action OnClick, string Tip)> buttons = new();
    string hoverTip = "";

    // Headless shot capture mode (IRONFIELD_SIM_SHOTS)
    readonly string? shotDir;
    readonly int shotFrames;
    readonly float shotStep;
    readonly float shotWarmup;
    readonly float shotZoomMul;
    readonly bool shotFollowAction;
    readonly int shotSelectIdx;
    int shotIndex;
    bool shotWarmupDone;
    RenderTarget2D? shotRt;

    public SimView(string[] args)
    {
        config = SimConfig.Parse(args);
        colorMode = config.InitialMode;

        shotDir = Environment.GetEnvironmentVariable("IRONFIELD_SIM_SHOTS");
        if (!string.IsNullOrWhiteSpace(shotDir))
        {
            shotFrames = EnvInt("IRONFIELD_SIM_FRAMES", 48);
            shotStep = EnvFloat("IRONFIELD_SIM_STEP", 0.5f);
            shotWarmup = EnvFloat("IRONFIELD_SIM_WARMUP", 0f);
            shotZoomMul = EnvFloat("IRONFIELD_SIM_ZOOM", 1f);
            shotFollowAction = EnvInt("IRONFIELD_SIM_FOLLOW", 0) != 0;
            shotSelectIdx = EnvInt("IRONFIELD_SIM_SELECT", -1);
            var envMode = Environment.GetEnvironmentVariable("IRONFIELD_SIM_MODE");
            if (!string.IsNullOrWhiteSpace(envMode)) colorMode = SimConfig.ParseMode(envMode);
            if (EnvInt("IRONFIELD_SIM_SLOTS", 0) != 0) ovSlots = true;
            if (EnvInt("IRONFIELD_SIM_DUELS", 0) != 0) ovDuels = true;
        }

        gdm = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 1280,
            PreferredBackBufferHeight = 720,
            GraphicsProfile = GraphicsProfile.HiDef,
            SynchronizeWithVerticalRetrace = string.IsNullOrWhiteSpace(shotDir),
        };
        IsMouseVisible = true;
        Window.AllowUserResizing = true;
        Window.Title = "Ironfield — 2D Tactical Sim";
        IsFixedTimeStep = false;
    }

    static int EnvInt(string name, int fallback) =>
        int.TryParse(Environment.GetEnvironmentVariable(name), out int v) ? v : fallback;

    static float EnvFloat(string name, float fallback) =>
        float.TryParse(Environment.GetEnvironmentVariable(name), System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out float v) ? v : fallback;

    protected override void LoadContent()
    {
        sb = new SpriteBatch(GraphicsDevice);
        font = new PixelFont(GraphicsDevice);
        px = new Texture2D(GraphicsDevice, 1, 1);
        px.SetData(new[] { Color.White });
        BuildShapeTextures();
        RebuildBattle();
        if (!string.IsNullOrWhiteSpace(shotDir))
        {
            Directory.CreateDirectory(shotDir);
            shotRt = new RenderTarget2D(GraphicsDevice, 1280, 720, false, SurfaceFormat.Color, DepthFormat.None);
        }
    }

    protected override void UnloadContent()
    {
        terrainTex?.Dispose();
        shotRt?.Dispose();
        px?.Dispose();
        discTex?.Dispose();
        ringTex?.Dispose();
        diamondTex?.Dispose();
        ovalTex?.Dispose();
        arcTex?.Dispose();
        sb?.Dispose();
        base.UnloadContent();
    }

    void RebuildBattle()
    {
        (battle, activeQuick) = config.BuildBattle();
        simAccum = 0;
        selectedSquad = null;
        selectedUnit = null;
        followSelected = false;
        BuildTerrainTexture();
        FitCamera();
        if (shotSelectIdx >= 0)
        {
            var live = battle.Squads.Where(s => s.Units.Any(u => u.Active && !u.IsPlayer)).ToList();
            if (live.Count > 0) selectedSquad = live[Math.Clamp(shotSelectIdx, 0, live.Count - 1)];
        }
        Window.Title = $"Ironfield 2D Sim — {config.Preset} (Seed {config.Seed})";
    }

    Rectangle ViewportRect()
    {
        int w = GraphicsDevice.Viewport.Width;
        int h = GraphicsDevice.Viewport.Height;
        int right = showInspector ? w - InspectorW : w;
        return new Rectangle(0, TopBarH, Math.Max(120, right), Math.Max(120, h - TopBarH - BottomBarH));
    }

    void FitCamera()
    {
        var vp = ViewportRect();
        float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
        bool any = false;
        foreach (var u in battle.Units)
        {
            if (!u.Active) continue;
            any = true;
            if (u.Pos.X < minX) minX = u.Pos.X;
            if (u.Pos.X > maxX) maxX = u.Pos.X;
            if (u.Pos.Y < minY) minY = u.Pos.Y;
            if (u.Pos.Y > maxY) maxY = u.Pos.Y;
        }
        if (battle.Wall is Fortress fort)
        {
            foreach (var v in fort.OuterRing)
            {
                any = true;
                if (v.X < minX) minX = v.X;
                if (v.X > maxX) maxX = v.X;
                if (v.Y < minY) minY = v.Y;
                if (v.Y > maxY) maxY = v.Y;
            }
        }
        if (!any) { minX = -60; maxX = 60; minY = -60; maxY = 60; }
        float pad = 18f;
        float spanX = MathF.Max(32f, (maxX - minX) + pad * 2);
        float spanY = MathF.Max(32f, (maxY - minY) + pad * 2);
        camCenter = new Vector2((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);
        zoom = Math.Clamp(MathF.Min(vp.Width / spanX, vp.Height / spanY), 1.4f, 22f);
    }

    Vector2 WorldToScreen(Vector2 w)
    {
        var vp = ViewportRect();
        return new Vector2(
            vp.X + vp.Width * 0.5f + (w.X - camCenter.X) * zoom,
            vp.Y + vp.Height * 0.5f - (w.Y - camCenter.Y) * zoom);
    }

    Vector2 ScreenToWorld(Point p)
    {
        var vp = ViewportRect();
        return new Vector2(
            camCenter.X + (p.X - (vp.X + vp.Width * 0.5f)) / zoom,
            camCenter.Y - (p.Y - (vp.Y + vp.Height * 0.5f)) / zoom);
    }

    protected override void Update(GameTime gameTime)
    {
        if (!string.IsNullOrWhiteSpace(shotDir))
        {
            UpdateShotMode();
            base.Update(gameTime);
            return;
        }

        float dt = Math.Clamp((float)gameTime.ElapsedGameTime.TotalSeconds, 0f, 0.05f);
        HandleInput(dt);

        if (!paused && battle.Winner < 0)
        {
            simAccum += dt * SpeedSteps[speedIdx];
            int steps = 0;
            while (simAccum >= FixedDt && steps < 32 && battle.Winner < 0)
            {
                battle.Update(FixedDt);
                simAccum -= FixedDt;
                steps++;
            }
            if (steps == 32) simAccum = 0;
        }

        if (followSelected && selectedSquad is { Alive: > 0 } sq)
            camCenter = Vector2.Lerp(camCenter, sq.Center, MathF.Min(1f, dt * 7f));

        base.Update(gameTime);
    }

    void UpdateShotMode()
    {
        if (!shotWarmupDone)
        {
            shotWarmupDone = true;
            StepBattleSeconds(shotWarmup);
            FitCamera();
            zoom = Math.Clamp(zoom * shotZoomMul, 1.4f, 26f);
            if (shotFollowAction) CenterOnAction(1f);
            return;
        }
        if (shotIndex > 0)
        {
            StepBattleSeconds(shotStep);
            if (shotFollowAction) CenterOnAction(0.35f);
        }
    }

    void StepBattleSeconds(float seconds)
    {
        int n = Math.Max(0, (int)MathF.Round(seconds / FixedDt));
        for (int i = 0; i < n && battle.Winner < 0; i++) battle.Update(FixedDt);
    }

    void CenterOnAction(float lerp)
    {
        Vector2 sum = Vector2.Zero;
        int n = 0;
        foreach (var u in battle.Units)
        {
            if (!u.Active || u.Routing) continue;
            bool engaged = u.Squad is { InContact: true } || u.Action != UnitAction.None || u.Duel != null;
            if (!engaged) continue;
            sum += u.Pos;
            n++;
        }
        if (n == 0)
        {
            foreach (var u in battle.Units) if (u.Active && !u.Routing) { sum += u.Pos; n++; }
        }
        if (n > 0) camCenter = Vector2.Lerp(camCenter, sum / n, lerp);
    }

    void HandleInput(float dt)
    {
        var kb = Keyboard.GetState();
        var ms = Mouse.GetState();
        bool Pressed(Keys k) => kb.IsKeyDown(k) && !prevKb.IsKeyDown(k);
        bool shift = kb.IsKeyDown(Keys.LeftShift) || kb.IsKeyDown(Keys.RightShift);

        if (Pressed(Keys.Escape)) { Exit(); return; }
        if (Pressed(Keys.Space)) paused = !paused;
        if (Pressed(Keys.OemPeriod))
        {
            paused = true;
            int n = shift ? 15 : 1;
            for (int i = 0; i < n && battle.Winner < 0; i++) battle.Update(FixedDt);
        }
        if (Pressed(Keys.OemOpenBrackets)) speedIdx = Math.Max(0, speedIdx - 1);
        if (Pressed(Keys.OemCloseBrackets)) speedIdx = Math.Min(SpeedSteps.Length - 1, speedIdx + 1);
        if (Pressed(Keys.C)) colorMode = (SimColorMode)(((int)colorMode + 1) % 4);
        if (Pressed(Keys.Tab)) showInspector = !showInspector;
        if (Pressed(Keys.F) || Pressed(Keys.Home)) { followSelected = false; FitCamera(); }
        if (Pressed(Keys.G) && selectedSquad != null) followSelected = !followSelected;

        // Overlays 1..7
        if (Pressed(Keys.D1)) ovOrders = !ovOrders;
        if (Pressed(Keys.D2)) ovLabels = !ovLabels;
        if (Pressed(Keys.D3)) ovSlots = !ovSlots;
        if (Pressed(Keys.D4)) ovDuels = !ovDuels;
        if (Pressed(Keys.D5)) ovArrows = !ovArrows;
        if (Pressed(Keys.D6)) ovPaths = !ovPaths;
        if (Pressed(Keys.D7)) ovDead = !ovDead;

        // Scenario hotkeys
        if (Pressed(Keys.R)) RebuildBattle();
        if (Pressed(Keys.N)) { config.Seed = (config.Seed % 9999) + 1; RebuildBattle(); }
        if (Pressed(Keys.P)) { config.CyclePreset(shift ? -1 : 1); RebuildBattle(); }
        if (Pressed(Keys.L)) { config.CycleLayout(shift ? -1 : 1); RebuildBattle(); }
        if (Pressed(Keys.F1)) { config.CycleFaction(0, activeQuick.Player.Faction, shift ? -1 : 1); RebuildBattle(); }
        if (Pressed(Keys.F2)) { config.CycleFaction(1, activeQuick.Enemy.Faction, shift ? -1 : 1); RebuildBattle(); }

        // Keyboard pan & zoom
        var pan = Vector2.Zero;
        if (kb.IsKeyDown(Keys.W) || kb.IsKeyDown(Keys.Up)) pan.Y += 1;
        if (kb.IsKeyDown(Keys.S) || kb.IsKeyDown(Keys.Down)) pan.Y -= 1;
        if (kb.IsKeyDown(Keys.A) || kb.IsKeyDown(Keys.Left)) pan.X -= 1;
        if (kb.IsKeyDown(Keys.D) || kb.IsKeyDown(Keys.Right)) pan.X += 1;
        if (pan.LengthSquared() > 0)
        {
            followSelected = false;
            camCenter += Vector2.Normalize(pan) * (420f / zoom) * dt;
        }
        if (kb.IsKeyDown(Keys.OemPlus) || kb.IsKeyDown(Keys.Add)) zoom = Math.Clamp(zoom * MathF.Pow(2.4f, dt), 1.2f, 32f);
        if (kb.IsKeyDown(Keys.OemMinus) || kb.IsKeyDown(Keys.Subtract)) zoom = Math.Clamp(zoom * MathF.Pow(2.4f, -dt), 1.2f, 32f);

        var vp = ViewportRect();
        var mPos = ms.Position;
        bool inMap = vp.Contains(mPos);

        // Mouse zoom to cursor
        int scroll = ms.ScrollWheelValue - prevMs.ScrollWheelValue;
        if (scroll != 0 && inMap)
        {
            var before = ScreenToWorld(mPos);
            float factor = scroll > 0 ? 1.18f : 1f / 1.18f;
            zoom = Math.Clamp(zoom * factor, 1.2f, 32f);
            var after = ScreenToWorld(mPos);
            camCenter += before - after;
        }

        // RMB / MMB drag pan
        bool dragBtn = ms.RightButton == ButtonState.Pressed || ms.MiddleButton == ButtonState.Pressed;
        bool prevDragBtn = prevMs.RightButton == ButtonState.Pressed || prevMs.MiddleButton == ButtonState.Pressed;
        if (dragBtn && !prevDragBtn && inMap)
        {
            dragging = true;
            dragStart = mPos;
            dragCamStart = camCenter;
            followSelected = false;
        }
        else if (!dragBtn) dragging = false;
        if (dragging)
        {
            var delta = mPos - dragStart;
            camCenter = dragCamStart + new Vector2(-delta.X / zoom, delta.Y / zoom);
        }

        // Hover tooltip for UI buttons or map picking
        hoverTip = "";
        hoveredUnit = null;
        hoveredSquad = null;
        bool overButton = false;
        foreach (var b in buttons)
        {
            if (b.Rect.Contains(mPos)) { hoverTip = b.Tip; overButton = true; break; }
        }
        if (!overButton && inMap)
        {
            var world = ScreenToWorld(mPos);
            PickAt(world, out hoveredUnit, out hoveredSquad);
        }

        // Left click: UI button first, else pick unit/squad on map
        bool clicked = ms.LeftButton == ButtonState.Pressed && prevMs.LeftButton == ButtonState.Released;
        if (clicked)
        {
            bool handled = false;
            foreach (var b in buttons)
            {
                if (b.Rect.Contains(mPos)) { b.OnClick(); handled = true; break; }
            }
            if (!handled && inMap)
            {
                var world = ScreenToWorld(mPos);
                PickAt(world, out var u, out var sq);
                selectedUnit = u;
                selectedSquad = u?.Squad ?? sq;
                followSelected = false;
            }
        }

        prevKb = kb;
        prevMs = ms;
    }

    void PickAt(Vector2 world, out Unit? unit, out Squad? squad)
    {
        unit = null;
        squad = null;
        float uRad = MathF.Max(1.4f, 10f / zoom);
        float bestU = uRad * uRad;
        foreach (var u in battle.Units)
        {
            if (!u.Active) continue;
            float d2 = Vector2.DistanceSquared(u.Pos, world);
            if (d2 < bestU) { bestU = d2; unit = u; }
        }
        if (unit != null) { squad = unit.Squad; return; }

        float bestS = float.MaxValue;
        foreach (var s in battle.Squads)
        {
            if (s.Alive <= 0) continue;
            float d = Vector2.Distance(s.Center, world);
            float rad = MathF.Max(s.Radius + 2.5f, 18f / zoom);
            if (d < rad && d < bestS) { bestS = d; squad = s; }
        }
    }

    protected override void Draw(GameTime gameTime)
    {
        if (shotRt != null) GraphicsDevice.SetRenderTarget(shotRt);

        GraphicsDevice.Clear(new Color(14, 17, 21));
        buttons.Clear();

        sb.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied, SamplerState.LinearClamp, null, null);
        DrawWorld();
        sb.End();

        sb.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied, SamplerState.PointClamp, null, null);
        DrawUi();
        sb.End();

        if (shotRt != null)
        {
            GraphicsDevice.SetRenderTarget(null);
            SaveShotFrame();
            shotIndex++;
            if (shotIndex >= shotFrames || battle.Winner >= 0 && shotIndex >= Math.Min(shotFrames, 12))
                Exit();
        }

        base.Draw(gameTime);
    }

    void SaveShotFrame()
    {
        string path = Path.Combine(shotDir!, $"frame_{shotIndex:D4}.png");
        using var fs = File.Create(path);
        shotRt!.SaveAsPng(fs, shotRt.Width, shotRt.Height);
    }
}
