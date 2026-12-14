using System.Text.Json;

namespace Ironfield;

public enum Difficulty { Easy, Normal, Hard }

/// Player settings, saved as settings.json in the user's Ironfield folder (next to saves/).
public sealed class Settings
{
    public int Width = 1280, Height = 720;
    public float UiScale; // 0 = automatic (0.25x steps fitted to window width & height)
    // Width and Height 0 = the desktop's own size.
    public static readonly float[] UiScales = { 0f, 1f, 1.25f, 1.5f, 1.75f, 2f, 2.5f, 3f };
    public bool Fullscreen, Fxaa = true, VSync = true, Ironman, ColorBlind;
    /// New campaigns: a captain who falls on a lost field may die, and a companion takes command (docs/archive/COMPANY.md C7).
    public bool CaptainDeath;
    public string Quality = "High";
    /// Advanced graphics: -1 follows the GRAPHICS preset. Shadows 0 off, 1 low, 2 high, 3 ultra; the others 0..2.
    public int Shadows = -1, EffectsDetail = -1, Remains = -1;
    public bool Grass = true;
    public int ShadowLevel(Quality q) => q == Ironfield.Quality.Low ? 0 : Shadows >= 0 ? Shadows : q == Ironfield.Quality.High ? 2 : 0;
    public int EffectsLevel(Quality q) => Level(EffectsDetail, q);
    public int RemainsLevel(Quality q) => Level(Remains, q);
    // High is 2, Medium 1, Low 0; the basic renderer takes no override.
    static int Level(int chosen, Quality q) => q == Ironfield.Quality.Low ? 0 : chosen >= 0 ? Math.Min(chosen, 2) : 2 - (int)q;
    /// The pixel-art grid is a fixed number of lines tall on any screen: each art pixel is the whole number of screen
    /// pixels nearest to screen height / PixelLines (720p 2x, 1080p 3x, 1440p 4x, 4K 6x), so the art looks the same everywhere.
    public const int PixelLines = 360;
    /// Continuous 3D model detail slider (0.20..1.00) + automatic FPS-driven dynamic LOD scaling.
    public float ModelDetail = 1f;
    public bool DynamicLod = true;

    static readonly int? EnvPixelScale = int.TryParse(Environment.GetEnvironmentVariable("IRONFIELD_PIXEL_SCALE"), out var eps) && eps is >= 1 and <= 4 ? eps : null;

    /// Screen pixels per art pixel for a screen this tall (`IRONFIELD_PIXEL_SCALE` pins it).
    public static int PixelScaleFor(int screenHeight) => EnvPixelScale ?? Math.Max(1, (int)MathF.Round(screenHeight / (float)PixelLines));
    public float MasterVolume = 0.8f, SfxVolume = 1, AmbienceVolume = 0.85f, MusicVolume = 0.6f, VoiceVolume = 0.9f;
    /// Battle flavor bubbles & voice callouts: 2 = All, 1 = Key Only (sergeants & duels), 0 = Off.
    public int BattleBarks = 2;
    /// The field camera's kick when blows land (0 off, 0.5 soft, 1 full), and the brief hold when your own blow lands.
    public float CameraShake = 1;
    public bool HitPause = true;
    /// Melee direction control: false = mouse-flick (default, lock-on-press), true = movement keys (WASD).
    public bool MoveDirControl;
    /// The fight view is through the captain's eyes (BattleScreen.FirstPerson.cs), as you last left it.
    public bool FirstPerson;
    /// First person: its field of view (degrees, top to bottom), how much the head moves with the stride, blood on the lens.
    public float FirstPersonFov = 74, HeadBob = 1;
    public bool ScreenBlood = true;
    /// Subtle helmet brim / visor framing in first person by worn helmet type (never blocks combat sightlines).
    public bool HelmetVisor = true;
    /// Rain droplets, mud splashes and breath mist on the lens in fight view.
    public bool WeatherLens = true;
    /// Fight HUD presentation: 0 = Full, 1 = Dynamic (auto-fades when calm, hides arcade streak banners), 2 = Minimal (diegetic).
    public int HudMode = 1;
    /// Third person's field of view (degrees, top to bottom).
    public float ThirdPersonFov = 62;
    /// Smear of the picture as you turn in the fight view: 0 off, 1 full (needs High or Medium graphics).
    public float MotionBlur;
    /// The view widening at a run and closing on a charged blow or drawn bow, and its jolt when a blow lands.
    public bool FovEffects = true;
    /// The red pulse at the screen's edge on a kill.
    public bool KillFlash = true;
    /// Picture: brightness (1 = as painted), glow round bright things, darkened corners.
    public float Brightness = 1;
    public bool Bloom = true, Vignette = true;
    /// On the screen in battle: numbers over the men hit, the kill-streak banner, the aiming mark, frames a second.
    public bool DamageNumbers = true, KillBanners = true, Crosshair = true, ShowFps;
    /// Native performance overlay mode (F8 cycles): 0 = off, 1 = compact FPS/latency bar, 2 = full telemetry + sparkline.
    public int PerfOverlay;
    public int PerfLevel => PerfOverlay > 0 ? Math.Clamp(PerfOverlay, 0, 2) : ShowFps ? 1 : 0;
    public bool MuteUnfocused;
    /// Fullscreen as a borderless window over the desktop, rather than taking the display over.
    public bool Borderless = true;
    /// Most frames drawn a second (0 = no limit).
    public int FrameLimit;
    /// The 3D land is drawn this many times the window's size and shrunk onto it (1 = off).
    public float RenderScale = 1;
    public float FirstPersonSensitivity = 1;
    /// How much of the news the campaign feed shows (Campaign.Log levels): Yours, Notable or Everything.
    public LogLevel LogLevel = LogLevel.Notable;
    /// The battle's one cinematic moment (docs/archive/SPECTACLE.md): a great working, a breakthrough or a clash slows the view
    /// for a breath and draws bars top and bottom.
    public bool Cinematics = true;
    /// Pause the battle when a company breaks, enemy horse reaches a flank, or a division loses its sergeant (docs/archive/COMBAT_QOL.md Q5).
    public bool PauseOnAlerts;
    /// On-horseback Command Mode (Left Ctrl): false = hold, true = toggle (Pillar 1).
    public bool ToggleFieldCommand;
    /// A brighter, heavier-edged aiming mark that reads over sky, grass, dark armour and red cloth alike.
    public bool HighContrastMark;
    /// Hide the passive key reminders in combat: the opening strip, the camera keys and the F1 tag (alerts, prompts and the F1 list stay).
    public bool HideControlHints;
    public Difficulty Difficulty = Difficulty.Normal;
    /// Most men on a battlefield at once, both sides together (the rest wait as reinforcements).
    public int BattleSize = 1500;
    public static readonly int[] BattleSizes = { 400, 800, 1500, 3000 };
    public HashSet<string> TipsSeen = new();
    /// Set once the player completes or skips the first-campaign interactive tutorial (never shown again unless reset in Settings).
    public bool TutorialDone;

    public static string Folder => Environment.GetEnvironmentVariable("IRONFIELD_SAVES") is { Length: > 0 } d ? Path.GetDirectoryName(Path.GetFullPath(d)) ?? d
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Ironfield");
    static string FilePath => Path.Combine(Folder, "settings.json");
    static readonly JsonSerializerOptions Json = new() { IncludeFields = true, WriteIndented = true };

    public static Settings Current { get; private set; } = Load();

    static Settings Load()
    {
        try { if (File.Exists(FilePath)) return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath), Json) ?? new Settings(); }
        catch (Exception e) { Console.WriteLine("settings.json unreadable, using defaults: " + e.Message); }
        return new Settings();
    }

    public void Save()
    {
        try { Directory.CreateDirectory(Folder); File.WriteAllText(FilePath, JsonSerializer.Serialize(this, Json)); }
        catch (Exception e) { Console.WriteLine("could not save settings: " + e.Message); }
    }

    /// The interface scale for a window size, in 0.25x steps from 1.0x (720p) to 3.0x (4K), fitted to both axes so
    /// 900p (1.25x), 1080p (1.5x), 1440p (2.0x) and 4K (3.0x) keep consistent proportions without jumping 1 -> 2 -> 3.
    public static float UiFor(int width, int height)
    {
        float fit = MathF.Min(width / 1280f, height / 720f);
        float most = Math.Clamp(MathF.Floor(fit * 4f + 0.05f) / 4f, 1f, 3f);
        // A chosen size is held to what the window can hold: panels are laid out for 1280x720 units.
        return Current.UiScale > 0 ? Math.Clamp(Current.UiScale, 0.75f, most) : most;
    }
    public static float UiFor(int height) => UiFor(height * 16 / 9, height);

    /// The scale the battle HUD lays its panels out at: the window's scale less an eighth, so nine company cards, the gauges
    /// and the deck all fit at 1280x720.
    public static float HudUi(int width, int height)
    {
        float most = MathF.Max(0.75f, MathF.Min(width / 1280f, height / 720f) * 0.95f);
        return Math.Clamp(MathF.Floor(MathF.Min(UiFor(width, height) * 0.875f, most) * 8f + 0.5f) / 8f, 0.75f, 2.25f);
    }

    /// The scale of the HUD's essential writing (the captain's health, who an order goes to): the size you asked for, up to a
    /// third over the panels, so a larger setting is seen even in a window too small to grow the panels.
    public static float HudTextUi(int width, int height)
    {
        float panel = HudUi(width, height), asked = Current.UiScale > 0 ? Current.UiScale : UiFor(width, height);
        return Math.Clamp(MathF.Floor(MathF.Min(asked, panel * 4f / 3f) * 8f + 0.5f) / 8f, panel, 2.5f);
    }

    /// Difficulty knobs: how hard enemies hit in battle, and how well contracts pay.
    public float EnemyDamage => Difficulty switch { Difficulty.Easy => 0.8f, Difficulty.Hard => 1.2f, _ => 1f };
    public float PayFactor => Difficulty switch { Difficulty.Easy => 1.15f, Difficulty.Hard => 0.85f, _ => 1f };

    /// Show a one-time tip: true the first time a key is asked for.
    public bool FirstTime(string key)
    {
        if (!TipsSeen.Add(key)) return false;
        Save();
        return true;
    }
}

/// Crash safety: unhandled exceptions are written to crash logs next to the saves.
public static class CrashLog
{
    public static void Install() => AppDomain.CurrentDomain.UnhandledException += (_, e) => Write(e.ExceptionObject as Exception);

    public static string? Write(Exception? e)
    {
        try
        {
            Directory.CreateDirectory(Settings.Folder);
            var path = Path.Combine(Settings.Folder, $"crash-{DateTime.Now:yyyyMMdd-HHmmss}.log");
            File.WriteAllText(path, $"Ironfield crashed at {DateTime.Now:u}\n{Environment.OSVersion}, .NET {Environment.Version}\n\n{e}");
            Console.Error.WriteLine("crash log written to " + path);
            return path;
        }
        catch { return null; }
    }
}
