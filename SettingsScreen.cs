using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Ironfield;

/// The settings overlay (video, audio, controls with key rebinding, game), opened from the title, map or battle menus.
sealed class SettingsScreen
{
    readonly ScreenHost host;
    Ui? uiMade;
    /// Made on first use: the screen is built in the host's constructor, before the sprite batch, art and font exist.
    Ui ui => uiMade ??= new Ui(host.Sb, host.Art, host.Font);
    string tab = "VIDEO";
    Act? listening;
    int page;
    MouseState ms, pms;
    bool click;
    public bool Open;

    static readonly (int W, int H)[] Resolutions = { (1280, 720), (1600, 900), (1920, 1080), (2560, 1440) };

    public SettingsScreen(ScreenHost host) => this.host = host;

    public void Update()
    {
        pms = ms;
        ms = Inp.Mouse();
        if (listening is Act a)
        {
            // Waiting for a key: the first key or mouse button pressed becomes the binding (Escape cancels).
            if (host.Ctl.AnyPressed() is Bind b)
            {
                if (b.Key != Keys.Escape) { host.Ctl.Binds[a] = new List<Bind> { b }; host.Ctl.SaveUser(); }
                listening = null;
            }
            return;
        }
        if (ms.LeftButton == ButtonState.Pressed && pms.LeftButton == ButtonState.Released) click = true;
        if (host.Ctl.Pressed(Act.Menu)) Close();
    }

    void Close()
    {
        Open = false;
        Settings.Current.Quality = host.Quality.ToString();
        Settings.Current.Save();
        host.Ctl.SaveUser();
    }

    public void Draw()
    {
        var gd = host.GraphicsDevice;
        ui.Begin(gd.Viewport, ms.Position, click);
        click = false;
        ui.Dim(0.6f);
        int rw = Math.Min(ui.U(820), ui.W - ui.U(20)), rh = Math.Min(ui.U(540), ui.H - ui.U(20));
        var r = new Rectangle((ui.W - rw) / 2, (ui.H - rh) / 2, rw, rh);
        ui.Panel(r);
        ui.TextC("SETTINGS", r.X + r.Width / 2f, r.Y + ui.U(12), Style.Accent, 3);
        string[] tabs = { "VIDEO", "AUDIO", "CONTROLS", "GAME" };
        int tw = ui.U(150), tx = r.X + (r.Width - tabs.Length * (tw + ui.U(6))) / 2;
        for (int i = 0; i < tabs.Length; i++)
            if (ui.Button(new Rectangle(tx + i * (tw + ui.U(6)), r.Y + ui.U(50), tw, ui.U(26)), tabs[i], true, "", tab == tabs[i])) { tab = tabs[i]; page = 0; }
        var body = new Rectangle(r.X + ui.U(30), r.Y + ui.U(92), r.Width - ui.U(60), r.Height - ui.U(150));
        var s = Settings.Current;
        int y = body.Y;
        void Label(string t) => ui.Text(t, body.X, y + ui.U(6), Style.Text);
        bool Choice(int i, string label, bool on) => ui.Button(new Rectangle(body.X + ui.U(260) + i * ui.U(124), y, ui.U(118), ui.U(26)), label, true, "", on);
        void Row() => y += ui.U(tab == "VIDEO" ? 31 : 34);

        switch (tab)
        {
            case "VIDEO":
                Label("RESOLUTION");
                for (int i = 0; i < Resolutions.Length; i++)
                    if (Choice(i, $"{Resolutions[i].W}X{Resolutions[i].H}", s.Width == Resolutions[i].W && s.Height == Resolutions[i].H))
                    { s.Width = Resolutions[i].W; s.Height = Resolutions[i].H; host.ApplyVideo(); }
                Row();
                Label("FULLSCREEN");
                if (Choice(0, "OFF", !s.Fullscreen)) { s.Fullscreen = false; host.ApplyVideo(); }
                if (Choice(1, "ON", s.Fullscreen)) { s.Fullscreen = true; host.ApplyVideo(); }
                Row();
                Label("INTERFACE SCALE");
                for (int i = 0; i < Settings.UiScales.Length; i++)
                {
                    float sc = Settings.UiScales[i];
                    string lbl = sc == 0 ? "AUTO" : sc == MathF.Floor(sc) ? $"{(int)sc}X" : $"{sc:0.##}X";
                    if (ui.Button(new Rectangle(body.X + ui.U(260) + i * ui.U(63), y, ui.U(58), ui.U(26)), lbl, true, "", MathF.Abs(s.UiScale - sc) < 0.01f)) s.UiScale = sc;
                }
                Row();
                Label("GRAPHICS");
                foreach (var (q, i) in new[] { (Quality.High, 0), (Quality.Medium, 1), (Quality.Low, 2) })
                    if (Choice(i, q.ToString().ToUpperInvariant(), host.Quality == q) && (host.Shading != null || q == Quality.Low)) host.Quality = q;
                Row();
                Label("3D PIXEL ART");
                bool can3D = host.Shading != null && host.MeshKit != null && host.Quality != Quality.Low;
                if (Choice(0, "OFF", !s.PixelArt || !can3D)) s.PixelArt = false;
                if (Choice(1, "ON", can3D && s.PixelArt) && can3D) s.PixelArt = true;
                Row();
                Label("MODEL DETAIL");
                if (ui.Button(new Rectangle(body.X + ui.U(260), y, ui.U(34), ui.U(26)), "-")) s.ModelDetail = MathF.Max(0.2f, MathF.Round((s.ModelDetail - 0.1f) * 10f) / 10f);
                var lodBar = new Rectangle(body.X + ui.U(300), y + ui.U(7), ui.U(170), ui.U(12));
                ui.Bar(lodBar, (s.ModelDetail - 0.2f) / 0.8f, Style.Accent);
                if (ui.Clicked(lodBar)) s.ModelDetail = Math.Clamp(0.2f + (ui.Mouse.X - lodBar.X) / (float)lodBar.Width * 0.8f, 0.2f, 1f);
                if (ui.Button(new Rectangle(body.X + ui.U(476), y, ui.U(34), ui.U(26)), "+")) s.ModelDetail = Math.Min(1f, MathF.Round((s.ModelDetail + 0.1f) * 10f) / 10f);
                ui.Text($"{s.ModelDetail * 100:0}%", body.X + ui.U(518), y + ui.U(6), Style.Text);
                if (ui.Button(new Rectangle(body.X + ui.U(574), y, ui.U(136), ui.U(26)), s.DynamicLod ? "DYNAMIC: ON" : "DYNAMIC: OFF", true, "", s.DynamicLod)) s.DynamicLod = !s.DynamicLod;
                Row();
                Label("VSYNC");
                if (Choice(0, "OFF", !s.VSync)) { s.VSync = false; host.ApplyVideo(); }
                if (Choice(1, "ON", s.VSync)) { s.VSync = true; host.ApplyVideo(); }
                Row();
                Label("EDGE SMOOTHING (FXAA)");
                if (Choice(0, "OFF", !s.Fxaa)) s.Fxaa = false;
                if (Choice(1, "ON", s.Fxaa)) s.Fxaa = true;
                Row();
                Label("CAMERA SHAKE");
                foreach (var (v, name, i) in new[] { (0f, "OFF", 0), (0.5f, "SOFT", 1), (1f, "FULL", 2) })
                    if (Choice(i, name, MathF.Abs(s.CameraShake - v) < 0.01f)) s.CameraShake = v;
                Row();
                Label("HIT PAUSE");
                if (Choice(0, "OFF", !s.HitPause)) s.HitPause = false;
                if (Choice(1, "ON", s.HitPause)) s.HitPause = true;
                Row();
                Label("MELEE DIRECTION");
                if (Choice(0, "MOUSE", !s.MoveDirControl)) s.MoveDirControl = false;
                if (Choice(1, "MOVE KEYS", s.MoveDirControl)) s.MoveDirControl = true;
                Row();
                Label("CINEMATIC MOMENTS");
                if (Choice(0, "OFF", !s.Cinematics)) s.Cinematics = false;
                if (Choice(1, "ON", s.Cinematics)) s.Cinematics = true;
                Row();
                Label("PAUSE ON ALERTS");
                if (Choice(0, "OFF", !s.PauseOnAlerts)) s.PauseOnAlerts = false;
                if (Choice(1, "ON", s.PauseOnAlerts)) s.PauseOnAlerts = true;
                Row();
                ui.Text("HIGH: SHADERS, SUN SHADOWS, POST. MEDIUM: NO SHADOWS. LOW: BASIC (ALSO THE FALLBACK).", body.X, y + ui.U(6), Style.Dim, 1);
                break;
            case "AUDIO":
                void Volume(string label, Func<float> get, Action<float> set)
                {
                    Label(label);
                    if (ui.Button(new Rectangle(body.X + ui.U(260), y, ui.U(40), ui.U(26)), "-")) set(MathF.Max(0, get() - 0.1f));
                    ui.Bar(new Rectangle(body.X + ui.U(310), y + ui.U(9), ui.U(260), ui.U(8)), get(), Style.Accent);
                    if (ui.Button(new Rectangle(body.X + ui.U(580), y, ui.U(40), ui.U(26)), "+")) set(MathF.Min(1, get() + 0.1f));
                    ui.Text($"{get() * 100:0}%", body.X + ui.U(632), y + ui.U(6), Style.Text);
                    Row();
                }
                Volume("MASTER", () => s.MasterVolume, v => s.MasterVolume = v);
                Volume("EFFECTS", () => s.SfxVolume, v => s.SfxVolume = v);
                Volume("AMBIENCE", () => s.AmbienceVolume, v => s.AmbienceVolume = v);
                Volume("MUSIC", () => s.MusicVolume, v => s.MusicVolume = v);
                if (host.Audio == null || !host.Audio.Enabled) ui.Text("NO AUDIO DEVICE FOUND: THE GAME IS SILENT.", body.X, y + ui.U(6), Style.Warn, 1);
                break;
            case "CONTROLS":
            {
                var c = host.Ctl;
                Label("MOUSE SENSITIVITY");
                if (ui.Button(new Rectangle(body.X + ui.U(260), y, ui.U(40), ui.U(26)), "-")) c.Sensitivity = MathF.Max(0.2f, c.Sensitivity - 0.1f);
                ui.Text($"{c.Sensitivity:0.0}", body.X + ui.U(316), y + ui.U(6), Style.Text);
                if (ui.Button(new Rectangle(body.X + ui.U(360), y, ui.U(40), ui.U(26)), "+")) c.Sensitivity = MathF.Min(4, c.Sensitivity + 0.1f);
                if (ui.Button(new Rectangle(body.X + ui.U(430), y, ui.U(150), ui.U(26)), c.InvertY ? "INVERT Y: ON" : "INVERT Y: OFF")) c.InvertY = !c.InvertY;
                if (ui.Button(new Rectangle(body.Right - ui.U(170), y, ui.U(170), ui.U(26)), "RESET DEFAULTS")) { c.ResetDefaults(); c.SaveUser(); }
                Row();
                var acts = Enum.GetValues<Act>();
                Label("FIGHT VIEW");
                if (Choice(0, "3RD PERSON", !s.FirstPerson)) host.Battle.PickPerspective(false);
                if (Choice(1, "1ST PERSON", s.FirstPerson)) host.Battle.PickPerspective(true);
                if (Choice(2, s.ScreenBlood ? "LENS BLOOD: ON" : "LENS BLOOD: OFF", s.ScreenBlood)) s.ScreenBlood = !s.ScreenBlood;
                Row();
                Label("1ST PERSON: FIELD OF VIEW");
                if (ui.Button(new Rectangle(body.X + ui.U(260), y, ui.U(40), ui.U(26)), "-")) s.FirstPersonFov = MathF.Max(60, s.FirstPersonFov - 2);
                ui.Text($"{s.FirstPersonFov:0}", body.X + ui.U(316), y + ui.U(6), Style.Text);
                if (ui.Button(new Rectangle(body.X + ui.U(360), y, ui.U(40), ui.U(26)), "+")) s.FirstPersonFov = MathF.Min(100, s.FirstPersonFov + 2);
                if (ui.Button(new Rectangle(body.X + ui.U(430), y, ui.U(170), ui.U(26)), s.HeadBob <= 0 ? "HEAD BOB: OFF" : s.HeadBob < 1 ? "HEAD BOB: SOFT" : "HEAD BOB: FULL")) s.HeadBob = s.HeadBob >= 1 ? 0 : s.HeadBob + 0.5f;
                Row();
                const int per = 7;
                int pages = (acts.Length + per - 1) / per;
                foreach (var a in acts.Skip(page * per).Take(per))
                {
                    ui.Text(Controls.Labels.TryGetValue(a, out var l) ? l : a.ToString().ToUpperInvariant(), body.X, y + ui.U(5), Style.Dim, 1);
                    bool waiting = listening == a;
                    if (ui.Button(new Rectangle(body.X + ui.U(330), y, ui.U(200), ui.U(22)), waiting ? "PRESS A KEY..." : c.Name(a), true, "", waiting)) listening = a;
                    y += ui.U(27);
                }
                if (ui.Button(new Rectangle(body.X, body.Bottom - ui.U(24), ui.U(100), ui.U(24)), "< PREV", page > 0)) page--;
                ui.TextC($"PAGE {page + 1} / {pages}", body.X + body.Width / 2f, body.Bottom - ui.U(18), Style.Dim, 1);
                if (ui.Button(new Rectangle(body.Right - ui.U(100), body.Bottom - ui.U(24), ui.U(100), ui.U(24)), "NEXT >", page < pages - 1)) page++;
                break;
            }
            case "GAME":
                Label("DIFFICULTY");
                foreach (var (d, i) in new[] { (Difficulty.Easy, 0), (Difficulty.Normal, 1), (Difficulty.Hard, 2) })
                    if (Choice(i, d.ToString().ToUpperInvariant(), s.Difficulty == d)) s.Difficulty = d;
                Row();
                ui.Text("EASY: ENEMIES HIT 20% SOFTER, CONTRACTS PAY 15% MORE. HARD: THE OPPOSITE.", body.X, y, Style.Dim, 1);
                y += ui.U(20);
                Label("BATTLE SIZE");
                for (int i = 0; i < Settings.BattleSizes.Length; i++)
                    if (Choice(i, $"{Settings.BattleSizes[i]} MEN", s.BattleSize == Settings.BattleSizes[i])) s.BattleSize = Settings.BattleSizes[i];
                Row();
                ui.Text("THE MOST MEN ON THE FIELD AT ONCE. THE REST WAIT AS REINFORCEMENTS. LOWER IT ON A SLOW COMPUTER.", body.X, y, Style.Dim, 1);
                y += ui.U(26);
                Label("IRONMAN (NEW CAMPAIGNS)");
                if (Choice(0, "OFF", !s.Ironman)) s.Ironman = false;
                if (Choice(1, "ON", s.Ironman)) s.Ironman = true;
                Row();
                ui.Text("IRONMAN: ONE AUTOSAVE, NO QUICK LOAD, AND A CAPTURED CAPTAIN IS EXECUTED: THE CAMPAIGN ENDS.", body.X, y, Style.Dim, 1);
                y += ui.U(26);
                Label("THE CAPTAIN CAN DIE (NEW CAMPAIGNS)");
                if (Choice(0, "OFF", !s.CaptainDeath)) s.CaptainDeath = false;
                if (Choice(1, "ON", s.CaptainDeath)) s.CaptainDeath = true;
                Row();
                ui.Text("A CAPTAIN WHO FALLS ON A LOST FIELD MAY DIE (1 IN 6). A COMPANION TAKES COMMAND; WITH NONE, THE CAMPAIGN ENDS.", body.X, y, Style.Dim, 1);
                y += ui.U(26);
                Label("COLOUR-BLIND SIDES");
                if (Choice(0, "OFF", !s.ColorBlind)) s.ColorBlind = false;
                if (Choice(1, "ON", s.ColorBlind)) s.ColorBlind = true;
                Row();
                ui.Text("BLUE, VERMILION AND PURPLE HERALDRY THAT STAY APART WITH RED-GREEN COLOUR BLINDNESS. APPLIES ON RESTART.", body.X, y, Style.Dim, 1);
                y += ui.U(26);
                Label("COMMAND MODE");
                if (Choice(0, "HOLD", !s.ToggleFieldCommand)) s.ToggleFieldCommand = false;
                if (Choice(1, "TOGGLE", s.ToggleFieldCommand)) s.ToggleFieldCommand = true;
                if (Choice(2, s.HideControlHints ? "HINTS: OFF" : "HINTS: ON", !s.HideControlHints)) s.HideControlHints = !s.HideControlHints;
                Row();
                if (ui.Button(new Rectangle(body.X, y, ui.U(240), ui.U(26)), "SHOW TIPS AGAIN", s.TipsSeen.Count > 0)) { s.TipsSeen.Clear(); s.Save(); }
                if (ui.Button(new Rectangle(body.X + ui.U(252), y, ui.U(240), ui.U(26)), "REPLAY TUTORIAL", s.TutorialDone)) { s.TutorialDone = false; s.Save(); }
                if (host.AtTitle && ui.Button(new Rectangle(body.X + ui.U(504), y, ui.U(200), ui.U(26)), "WATCH OPENING")) { Close(); host.PlayFilm(); }
                break;
        }
        if (ui.Button(new Rectangle(r.X + r.Width / 2 - ui.U(90), r.Bottom - ui.U(44), ui.U(180), ui.U(30)), "CLOSE")) Close();
        ui.End();
    }
}
