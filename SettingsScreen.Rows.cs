namespace Ironfield;

/// What is on each page of the settings: every row's name, its line of help, and the value it reads and writes.
sealed partial class SettingsScreen
{
    enum Page { Video, Camera, Screen, Audio, Controls, Game }
    enum Kind { Heading, Switch, Choice, Slider, Button }

    static readonly (Page Page, string Name, string Icon, string About)[] Pages =
    {
        (Page.Video, "VIDEO", "eye", "THE WINDOW, THE PICTURE AND HOW HARD THE MACHINE WORKS FOR IT."),
        (Page.Camera, "CAMERA", "play", "HOW THE FIGHT LOOKS AND FEELS THROUGH YOUR CAPTAIN."),
        (Page.Screen, "SCREEN", "pause", "WHAT IS WRITTEN AND DRAWN OVER THE PICTURE."),
        (Page.Audio, "AUDIO", "spread", "HOW LOUD EACH PART OF THE GAME IS."),
        (Page.Controls, "CONTROLS", "relieve", "THE MOUSE AND EVERY KEY. CLICK A KEY TO CHANGE IT."),
        (Page.Game, "GAME", "stakes", "HOW HARD THE WAR IS, AND THE RULES OF NEW CAMPAIGNS."),
    };

    sealed class Row
    {
        public Kind Kind;
        public string Label = "", Help = "";
        public Func<float>? Get;
        public Action<float>? Set;
        public Action? Reset, Press;
        public Func<string>? Text;
        public Func<bool>? Enabled;
        public (float, string)[]? Options;
        public float Min, Max, Step;
        public Func<float, string>? Show;
        public Act? Act;
    }

    static readonly (int W, int H)[] Resolutions = { (1280, 720), (1600, 900), (1920, 1080), (2560, 1440), (0, 0) };

    static Settings S => Settings.Current;
    static Row Head(string label) => new() { Kind = Kind.Heading, Label = label };
    /// A row's default is what a fresh `Settings` reads.
    static Action Restore(Func<Settings, float> get, Action<float> set) => () => set(get(new Settings()));

    Row On(string label, string help, Func<Settings, bool> get, Action<bool> set) => new()
    {
        Kind = Kind.Switch, Label = label, Help = help, Get = () => get(S) ? 1 : 0, Set = v => set(v > 0.5f),
        Reset = () => set(get(new Settings())),
    };

    Row Pick(string label, string help, Func<Settings, float> get, Action<float> set, params (float, string)[] options) => new()
    {
        Kind = Kind.Choice, Label = label, Help = help, Get = () => get(S), Set = set, Options = options, Reset = Restore(get, set),
    };

    Row Slide(string label, string help, Func<Settings, float> get, Action<float> set, float min, float max, float step, Func<float, string> show) => new()
    {
        Kind = Kind.Slider, Label = label, Help = help, Get = () => get(S), Set = set, Min = min, Max = max, Step = step, Show = show, Reset = Restore(get, set),
    };

    static Row Press(string label, string help, Func<string> text, Action press, bool enabled = true) => new()
    {
        Kind = Kind.Button, Label = label, Help = help, Text = text, Press = press, Enabled = () => enabled,
    };

    static string Percent(float v) => $"{v * 100:0}%";
    static string Number(float v) => $"{v:0}";

    List<Row> Rows(Page page) => page switch
    {
        Page.Video => VideoRows(),
        Page.Camera => CameraRows(),
        Page.Screen => ScreenRows(),
        Page.Audio => AudioRows(),
        Page.Controls => ControlRows(),
        _ => GameRows(),
    };

    List<Row> VideoRows()
    {
        bool Shaded() => host.Quality != Quality.Low;
        bool Can3D() => host.Shading != null && host.MeshKit != null && Shaded();
        float Resolution(Settings s) => Array.FindIndex(Resolutions, r => r.W == s.Width && r.H == s.Height);
        void Video(Action change) { change(); host.ApplyVideo(); }
        Row Needs(Func<bool> when, Row row) { row.Enabled = when; return row; }
        // An advanced row shows what the preset gives until it is changed; its default is to follow the preset again.
        Row Tier(string label, string help, Func<Settings, float> get, Action<int> set, params string[] names)
        {
            var row = Needs(Shaded, Pick(label, help, get, v => set((int)v), names.Select((n, i) => ((float)i, n)).ToArray()));
            row.Reset = () => set(-1);
            return row;
        }
        var graphics = Pick("GRAPHICS PRESET", "SETS THE ADVANCED ROWS BELOW.",
            _ => (float)host.Quality, v => host.SetPreset((Quality)(int)v),
            ((float)Quality.High, "HIGH"), ((float)Quality.Medium, "MEDIUM"));
        graphics.Reset = () => host.SetPreset(Quality.High);
        return new List<Row>
        {
            Head("DISPLAY"),
            Pick("WINDOW", "BORDERLESS FILLS THE SCREEN AND LETS YOU SWITCH AWAY QUICKLY. FULLSCREEN TAKES THE DISPLAY OVER.",
                s => !s.Fullscreen ? 0 : s.Borderless ? 1 : 2,
                v => Video(() => { S.Fullscreen = v > 0; S.Borderless = v != 2; }), (0, "WINDOWED"), (1, "BORDERLESS"), (2, "FULLSCREEN")),
            Needs(() => !(S.Fullscreen && S.Borderless), Pick("RESOLUTION", "THE SIZE OF THE WINDOW OR FULL SCREEN. BORDERLESS ALWAYS USES THE DESKTOP'S OWN.", Resolution,
                v => { if (v >= 0) Video(() => (S.Width, S.Height) = Resolutions[(int)v]); },
                Resolutions.Select((r, i) => ((float)i, r.H == 0 ? "NATIVE" : $"{r.H}P")).ToArray())),
            On("VSYNC", "WAIT FOR THE SCREEN, SO THE PICTURE NEVER TEARS.", s => s.VSync, v => Video(() => S.VSync = v)),
            Pick("FRAME RATE LIMIT", "THE MOST FRAMES DRAWN A SECOND. SAVES HEAT AND BATTERY.", s => s.FrameLimit, v => S.FrameLimit = (int)v,
                (0, "NONE"), (30, "30"), (60, "60"), (120, "120"), (144, "144"), (240, "240")),
            Pick("PERFORMANCE OVERLAY", "SHOW LIVE FPS, FRAME LATENCY, STUTTERS AND TIMINGS (F8 CYCLES; SHIFT+F8 SAVES A REPORT).",
                s => s.PerfLevel, v => { S.PerfOverlay = (int)v; S.ShowFps = S.PerfOverlay > 0; },
                (0, "OFF"), (1, "COMPACT"), (2, "FULL")),
            Pick("INTERFACE SCALE", $"AUTO FITS THE WINDOW. NOW: BATTLE PANELS {Settings.HudUi(ui.W, ui.H):0.###}X, KEY WRITING (HEALTH, WHO ORDERS GO TO) {Settings.HudTextUi(ui.W, ui.H):0.###}X.", s => s.UiScale, v => S.UiScale = v,
                Settings.UiScales.Select(u => (u, u == 0 ? "AUTO" : $"{u:0.##}X")).ToArray()),
            Head("PERFORMANCE"),
            graphics,
            Pick("BATTLE SIZE", "THE MOST MEN ON THE FIELD AT ONCE; THE REST WAIT AS REINFORCEMENTS. LOWER IT FIRST ON A SLOW COMPUTER.", s => s.BattleSize, v => S.BattleSize = (int)v,
                Settings.BattleSizes.Select(n => ((float)n, $"{n} MEN")).ToArray()),
            Needs(Can3D, Slide("MODEL DETAIL", "HOW MUCH SHAPE THE MEN KEEP.", s => s.ModelDetail, v => S.ModelDetail = v, 0.2f, 1, 0.05f, Percent)),
            Needs(Can3D, On("DYNAMIC DETAIL", "LOWER THE DETAIL OF FAR MEN WHEN THE FRAME RATE FALLS.", s => s.DynamicLod, v => S.DynamicLod = v)),
            Head("ADVANCED GRAPHICS"),
            Tier("SHADOWS", "SUN SHADOWS AND HOW SHARP THEY ARE. COSTLY IN BIG BATTLES.", s => s.ShadowLevel(host.Quality), v => S.Shadows = v, "OFF", "LOW", "HIGH", "ULTRA"),
            Tier("EFFECTS", "IN BATTLE: DUST, SPELL SPARKS AND MOVING LIGHTS.", s => s.EffectsLevel(host.Quality), v => S.EffectsDetail = v, "LOW", "MEDIUM", "HIGH"),
            Tier("BATTLE REMAINS", "HOW MANY DEAD AND MARKS STAY ON THE FIELD. LOW: NO BLOOD OR MARKS.", s => s.RemainsLevel(host.Quality), v => S.Remains = v, "LOW", "MEDIUM", "HIGH"),
            On("GRASS", "TUFTS AND FLOWERS ON THE BATTLEFIELD.", s => s.Grass, v => S.Grass = v),
            Needs(Shaded, Pick("SUPERSAMPLING", "DRAW THE LAND LARGER AND SHRINK IT: SMOOTHER EDGES, MUCH MORE WORK FOR THE GRAPHICS CARD.",
                s => s.RenderScale, v => S.RenderScale = v, (1, "OFF"), (1.5f, "1.5X"), (2, "2X"))),
            Needs(Shaded, On("EDGE SMOOTHING (FXAA)", "A CHEAP SOFTENING OF JAGGED EDGES.", s => s.Fxaa, v => S.Fxaa = v)),
            Head("PICTURE"),
            Needs(Shaded, Slide("BRIGHTNESS", "LIFTS OR DEEPENS THE SHADOWS.", s => s.Brightness, v => S.Brightness = v, 0.6f, 1.6f, 0.05f, Percent)),
            Needs(Shaded, On("GLOW (BLOOM)", "BRIGHT THINGS GLOW, AND THE SUN THROWS SHAFTS.", s => s.Bloom, v => S.Bloom = v)),
            Needs(Shaded, On("DARK CORNERS", "SHADE THE EDGES OF THE PICTURE.", s => s.Vignette, v => S.Vignette = v)),
        };
    }

    List<Row> CameraRows() => new()
    {
        Head("VIEW"),
        Pick("FIGHT VIEW", "FROM BEHIND YOUR CAPTAIN, OR THROUGH THE CAPTAIN'S EYES.", s => s.FirstPerson ? 1 : 0, v => host.Battle.PickPerspective(v > 0), (0, "3RD PERSON"), (1, "1ST PERSON")),
        Slide("1ST PERSON FIELD OF VIEW", "HOW WIDE YOU SEE THROUGH THE EYES.", s => s.FirstPersonFov, v => S.FirstPersonFov = v, 60, 100, 2, Number),
        Slide("3RD PERSON FIELD OF VIEW", "HOW WIDE THE CAMERA BEHIND YOU SEES.", s => s.ThirdPersonFov, v => S.ThirdPersonFov = v, 50, 90, 2, Number),
        Head("MOTION"),
        Pick("MOTION BLUR", "SMEARS THE PICTURE AS YOU TURN. NEEDS HIGH OR MEDIUM GRAPHICS.", s => s.MotionBlur, v => S.MotionBlur = v, (0, "OFF"), (0.35f, "LOW"), (0.65f, "MEDIUM"), (1, "HIGH")),
        Pick("HEAD BOB", "THE HEAD MOVES WITH THE STRIDE, IN FIRST PERSON.", s => s.HeadBob, v => S.HeadBob = v, (0, "OFF"), (0.5f, "SOFT"), (1, "FULL")),
        Pick("CAMERA SHAKE", "THE KICK OF THE CAMERA WHEN BLOWS LAND.", s => s.CameraShake, v => S.CameraShake = v, (0, "OFF"), (0.5f, "SOFT"), (1, "FULL")),
        On("SPEED AND CHARGE ZOOM", "THE VIEW WIDENS AT A RUN AND CLOSES ON A CHARGED BLOW OR DRAWN BOW.", s => s.FovEffects, v => S.FovEffects = v),
        Head("IMPACT"),
        On("HIT PAUSE", "THE MOMENT HOLDS FOR A BREATH WHEN YOUR BLOW LANDS.", s => s.HitPause, v => S.HitPause = v),
        On("HELMET VISOR (1ST PERSON)", "SUBTLE STEEL BRIM OR VISOR FRAMING BY WORN HELMET, WITH ENCLOSED ACOUSTICS.", s => s.HelmetVisor, v => S.HelmetVisor = v),
        On("RAIN & MUD ON THE LENS", "RAINDROPS, MUD SPECKS AND GALLOP WIND ON THE FIGHT VIEW.", s => s.WeatherLens, v => S.WeatherLens = v),
        On("BLOOD ON THE LENS", "SPATTER ON THE SCREEN IN FIRST PERSON.", s => s.ScreenBlood, v => S.ScreenBlood = v),
        On("RED FLASH ON A KILL", "THE EDGE OF THE SCREEN PULSES.", s => s.KillFlash, v => S.KillFlash = v),
        On("CINEMATIC MOMENTS", "SLOW THE VIEW FOR A GREAT MOMENT; ALSO THE OPENING AND ARRIVAL SCENES.", s => s.Cinematics, v => S.Cinematics = v),
    };

    List<Row> ScreenRows() => new()
    {
        Head("IN BATTLE"),
        Pick("FIGHT HUD MODE", "FULL: ALWAYS SHOWN. DYNAMIC: FADES WHEN CALM, HIDES ARCADE BANNERS. MINIMAL: DIEGETIC COMBAT.",
            s => s.HudMode, v => S.HudMode = (int)v, (0, "FULL"), (1, "DYNAMIC"), (2, "MINIMAL")),
        On("AIMING MARK", "THE MARK IN THE MIDDLE OF THE FIGHT VIEW.", s => s.Crosshair, v => S.Crosshair = v),
        On("HIGH CONTRAST MARK", "A BRIGHTER MARK WITH A HEAVIER EDGE, FOR BUSY GROUND.", s => s.HighContrastMark, v => S.HighContrastMark = v),
        On("DAMAGE NUMBERS", "NUMBERS OVER THE MEN HIT.", s => s.DamageNumbers, v => S.DamageNumbers = v),
        On("KILL STREAK BANNERS", "A BANNER FOR A RUN OF KILLS.", s => s.KillBanners, v => S.KillBanners = v),
        Pick("MEN'S CALLOUTS", "WHAT YOUR MEN SAY. KEY ONLY: NAMED MEN AND DUELS.", s => s.BattleBarks, v => S.BattleBarks = (int)v, (0, "OFF"), (1, "KEY ONLY"), (2, "ALL")),
        On("PAUSE ON ALERTS", "STOP WHEN A COMPANY BREAKS OR HORSE REACH A FLANK.", s => s.PauseOnAlerts, v => S.PauseOnAlerts = v),
        On("CONTROL HINTS", "KEY REMINDERS IN COMBAT, CAMERA KEYS TOO. ALERTS STAY.", s => !s.HideControlHints, v => S.HideControlHints = !v),
        Head("EVERYWHERE"),
        Pick("CAMPAIGN NEWS", "HOW MUCH THE MAP'S FEED TELLS YOU.", s => (float)s.LogLevel, v => S.LogLevel = (LogLevel)(int)v,
            ((float)LogLevel.Yours, "YOURS"), ((float)LogLevel.Notable, "NOTABLE"), ((float)LogLevel.Everything, "EVERYTHING")),
    };

    List<Row> AudioRows()
    {
        Row Volume(string label, string help, Func<Settings, float> get, Action<float> set) => Slide(label, help, get, set, 0, 1, 0.05f, Percent);
        var rows = new List<Row>
        {
            Head("VOLUME"),
            Volume("MASTER", "EVERYTHING.", s => s.MasterVolume, v => S.MasterVolume = v),
            Volume("EFFECTS", "BLOWS, HOOVES, HORNS.", s => s.SfxVolume, v => S.SfxVolume = v),
            Volume("AMBIENCE", "WIND, RAIN, CROWDS.", s => s.AmbienceVolume, v => S.AmbienceVolume = v),
            Volume("MUSIC", "THE SCORE.", s => s.MusicVolume, v => S.MusicVolume = v),
            Volume("VOICES", "PEOPLE SPEAKING.", s => s.VoiceVolume, v => S.VoiceVolume = v),
            Head("OTHER"),
            On("MUTE IN THE BACKGROUND", "SILENT WHILE ANOTHER WINDOW IS IN FRONT.", s => s.MuteUnfocused, v => S.MuteUnfocused = v),
        };
        if (host.Audio == null || !host.Audio.Enabled) rows.Insert(0, Head("NO AUDIO DEVICE FOUND: THE GAME IS SILENT"));
        return rows;
    }

    List<Row> ControlRows()
    {
        var c = host.Ctl;
        Row Sens(string label, string help, Func<float> get, Action<float> set, float def) => new()
        {
            Kind = Kind.Slider, Label = label, Help = help, Get = get, Set = set, Min = 0.2f, Max = 4, Step = 0.1f, Show = v => $"{v:0.0}", Reset = () => set(def),
        };
        var rows = new List<Row>
        {
            Head("MOUSE"),
            Sens("MOUSE SENSITIVITY", "HOW FAR THE VIEW TURNS FOR THE HAND.", () => c.Sensitivity, v => c.Sensitivity = v, 1),
            Sens("1ST PERSON SENSITIVITY", "MULTIPLIES THE MOUSE SENSITIVITY WHEN YOU SEE THROUGH THE EYES.", () => S.FirstPersonSensitivity, v => S.FirstPersonSensitivity = v, 1),
            new() { Kind = Kind.Switch, Label = "INVERT Y", Help = "PUSH THE MOUSE FORWARD TO LOOK DOWN.", Get = () => c.InvertY ? 1 : 0, Set = v => c.InvertY = v > 0.5f },
            Pick("MELEE DIRECTION", "AIM A SWING BY FLICKING THE MOUSE, OR WITH THE MOVE KEYS.", s => s.MoveDirControl ? 1 : 0, v => S.MoveDirControl = v > 0, (0, "MOUSE"), (1, "MOVE KEYS")),
            Pick("COMMAND MODE", "HOLD THE KEY, OR PRESS IT ONCE TO SWITCH.", s => s.ToggleFieldCommand ? 1 : 0, v => S.ToggleFieldCommand = v > 0, (0, "HOLD"), (1, "TOGGLE")),
            Head("KEYS"),
        };
        foreach (var a in Enum.GetValues<Act>())
            rows.Add(new Row
            {
                Kind = Kind.Button, Label = Controls.Labels.TryGetValue(a, out var l) ? l : a.ToString().ToUpperInvariant(),
                Help = "CLICK, THEN PRESS THE NEW KEY OR MOUSE BUTTON. ESC CANCELS.", Act = a,
                Text = () => listening == a ? "PRESS A KEY..." : c.Name(a), Press = () => listening = a,
            });
        return rows;
    }

    List<Row> GameRows() => new()
    {
        Head("THE WAR"),
        Pick("DIFFICULTY", "EASY: ENEMIES HIT 20% SOFTER, CONTRACTS PAY 15% MORE. HARD: THE OPPOSITE.", s => (float)s.Difficulty, v => S.Difficulty = (Difficulty)(int)v,
            ((float)Difficulty.Easy, "EASY"), ((float)Difficulty.Normal, "NORMAL"), ((float)Difficulty.Hard, "HARD")),
        Head("NEW CAMPAIGNS"),
        On("IRONMAN", "ONE AUTOSAVE, NO QUICK LOAD, AND A CAPTURED CAPTAIN IS EXECUTED: THE CAMPAIGN ENDS.", s => s.Ironman, v => S.Ironman = v),
        On("MORTAL CAPTAIN", "A CAPTAIN WHO FALLS ON A LOST FIELD MAY DIE (1 IN 6). A COMPANION TAKES COMMAND, IF YOU HAVE ONE.", s => s.CaptainDeath, v => S.CaptainDeath = v),
        Head("HELP"),
        On("COLOUR-BLIND SIDES", "HERALDRY THAT STAYS APART WITH RED-GREEN COLOUR BLINDNESS. APPLIES ON RESTART.", s => s.ColorBlind, v => S.ColorBlind = v),
        Press("TIPS", "SHOW THE ONE-TIME TIPS AGAIN.", () => "SHOW TIPS AGAIN", () => { S.TipsSeen.Clear(); S.Save(); }, S.TipsSeen.Count > 0),
        Press("TUTORIAL", "THE NEXT NEW CAMPAIGN BEGINS WITH THE LESSONS.", () => "REPLAY TUTORIAL", () => { S.TutorialDone = false; S.Save(); }, S.TutorialDone),
        // (greyed while the film is switched off)
        Press("OPENING FILM", "WATCH THE OPENING FROM THE TITLE SCREEN.", () => "WATCH OPENING", () => { Close(); host.PlayFilm(); }, ScreenHost.OpeningFilmEnabled && host.AtTitle),
    };

    /// Put the open page back as it came.
    void Defaults()
    {
        listening = null;
        if (tab == Page.Controls) { host.Ctl.ResetDefaults(); host.Ctl.SaveUser(); }
        foreach (var row in Rows(tab)) row.Reset?.Invoke();
    }
}
