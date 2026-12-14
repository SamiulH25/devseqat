using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Ironfield;

/// Where every screen reads the keyboard and the mouse: the devices, or a clip script's hands (Clip.cs).
static class Inp
{
    /// Set by the host each frame. The devices report what is held anywhere on the desktop, so a window in the background
    /// must not read them: clicks in another program would work its buttons.
    public static bool Focused = true;
    static bool stale; // buttons held since we lost focus (the click that comes back) count for nothing until let go
    public static KeyboardState Keys() => Clip.On ? new KeyboardState(Clip.Held.ToArray()) : Focused ? Keyboard.GetState() : default;
    static MouseState Device()
    {
        var m = Microsoft.Xna.Framework.Input.Mouse.GetState();
        if (looking) m = new MouseState(centre.X, centre.Y, m.ScrollWheelValue, m.LeftButton, m.MiddleButton, m.RightButton, m.XButton1, m.XButton2);
        bool held = m.LeftButton == ButtonState.Pressed || m.RightButton == ButtonState.Pressed || m.MiddleButton == ButtonState.Pressed;
        stale = !Focused || stale && held;
        return stale ? new MouseState(m.X, m.Y, m.ScrollWheelValue, default, default, default, default, default) : m;
    }
    public static MouseState Mouse() => !Clip.On ? Device()
        : new MouseState((int)Clip.Cursor.X, (int)Clip.Cursor.Y, Clip.Wheel, B(Clip.Lmb), B(Clip.Mmb), B(Clip.Rmb), ButtonState.Released, ButtonState.Released);
    public static void Warp(int x, int y) { if (Clip.On) Clip.Cursor = new Vector2(x, y); else Microsoft.Xna.Framework.Input.Mouse.SetPosition(x, y); }

    // Mouse look takes SDL's relative mode on Linux. On Windows DesktopGL4, mgruntime does not export SDL2 symbols, so we
    // read the live OS cursor via Win32 GetCursorPos + ClipCursor (synchronous, avoiding queued WM_MOUSEMOVE warp feedback).
    delegate int SetRelative(int on);
    delegate uint RelativeState(out int x, out int y);
    delegate int SetHint(byte[] name, byte[] value);
    static SetRelative? relative = Clipboard.Fn<SetRelative>("SDL_SetRelativeMouseMode");
    static readonly RelativeState? moved = Clipboard.Fn<RelativeState>("SDL_GetRelativeMouseState");
    static bool looking, lookAsked, winLooking;
    static Point centre;
    static WinPoint winOrigin;

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    struct WinPoint { public int X, Y; }
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    struct WinRect { public int Left, Top, Right, Bottom; }

    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetClientRect(IntPtr hWnd, out WinRect rect);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr hWnd, ref WinPoint pt);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetCursorPos(out WinPoint pt);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool ClipCursor(ref WinRect rect);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool ClipCursor(IntPtr zero);

    /// How far the mouse moved since the last look; the cursor is held in the middle while a screen keeps asking.
    public static Vector2 Look(Point middle)
    {
        if (!Clip.On && relative != null && moved != null)
        {
            if (!looking)
            {
                // The system's pointer speed, as the cursor had it.
                Clipboard.Fn<SetHint>("SDL_SetHint")?.Invoke("SDL_MOUSE_RELATIVE_SYSTEM_SCALE\0"u8.ToArray(), "1\0"u8.ToArray());
                if (relative(1) != 0) relative = null;
                else { looking = true; moved(out _, out _); }
            }
            if (looking)
            {
                lookAsked = true; centre = middle;
                moved(out int x, out int y);
                return new Vector2(x, y);
            }
        }
        if (!Clip.On && OperatingSystem.IsWindows() && Focused)
        {
            var hwnd = GetForegroundWindow();
            if (hwnd != IntPtr.Zero && GetClientRect(hwnd, out var rc) && rc.Right > rc.Left && rc.Bottom > rc.Top)
            {
                var tl = new WinPoint { X = rc.Left, Y = rc.Top };
                var br = new WinPoint { X = rc.Right, Y = rc.Bottom };
                ClientToScreen(hwnd, ref tl);
                ClientToScreen(hwnd, ref br);
                var clip = new WinRect { Left = tl.X, Top = tl.Y, Right = br.X, Bottom = br.Y };
                var mid = new WinPoint { X = (tl.X + br.X) / 2, Y = (tl.Y + br.Y) / 2 };
                lookAsked = true; centre = middle;
                if (!winLooking)
                {
                    ClipCursor(ref clip);
                    SetCursorPos(mid.X, mid.Y);
                    winOrigin = mid;
                    winLooking = looking = true;
                    return Vector2.Zero;
                }
                if (winOrigin.X != mid.X || winOrigin.Y != mid.Y) { ClipCursor(ref clip); winOrigin = mid; }
                if (GetCursorPos(out var cur))
                {
                    int dx = cur.X - winOrigin.X, dy = cur.Y - winOrigin.Y;
                    if (dx != 0 || dy != 0) SetCursorPos(winOrigin.X, winOrigin.Y);
                    return new Vector2(dx, dy);
                }
            }
        }
        var d = (Mouse().Position - middle).ToVector2();
        Warp(middle.X, middle.Y);
        return d;
    }

    /// Once an update: frees the mouse when no screen looked with it in the last one.
    public static void Settle()
    {
        if ((looking || winLooking) && (!lookAsked || !Focused)) Release();
        lookAsked = false;
    }

    /// Immediately release relative mouse mode and any OS cursor clip (also called on exit).
    public static void Release()
    {
        if (winLooking) { try { ClipCursor(IntPtr.Zero); } catch { } winLooking = false; }
        if (looking) { relative?.Invoke(0); looking = false; }
    }
    static ButtonState B(bool on) => on ? ButtonState.Pressed : ButtonState.Released;
}

/// Records real gameplay for trailers (docs/MEDIA_HARNESS.md): `IRONFIELD_CLIP=script` runs a script of inputs on a fixed clock
/// through every screen (title, map, battle), each drawn frame piped to ffmpeg, and the game's own sound mixed to the frame.
/// Clips land in `IRONFIELD_CLIP_OUT` as NAME.mp4. The commands are in `Run`.
static class Clip
{
    static readonly string? Script = Environment.GetEnvironmentVariable("IRONFIELD_CLIP") is { Length: > 0 } s ? s : null;
    static readonly string Out = Environment.GetEnvironmentVariable("IRONFIELD_CLIP_OUT") ?? ".";
    public static bool On => Script != null;
    public const int Fps = 60;
    public const float Dt = 1f / Fps;
    /// Slow motion (`slow 0.25`): the game runs at this share of its pace, and the battle steps that much finer, so every frame is a true one.
    public static float Speed = 1;
    public static float Now { get; private set; }

    public static readonly HashSet<Keys> Held = new();
    public static Vector2 Cursor = new(960, 540);
    public static int Wheel;
    public static bool NoCursor;
    public static bool NoCaptions;
    public static bool Lmb, Rmb, Mmb;

    static ScreenHost host = null!;
    static IEnumerator<bool>? run;
    static readonly List<Func<bool>> tweens = new();
    static readonly List<string> bots = new();

    /// SDL's offscreen driver keeps the surface the window was born with, so under it the window must be born at the clip's size
    /// (MonoGame makes it 800x480 and resizes it after). Called before the game is made.
    public static void SizeWindow()
    {
        if (!On || (Environment.GetEnvironmentVariable("IRONFIELD_RES") ?? "1920x1080").Split('x') is not { Length: 2 } r) return;
        foreach (var (n, v) in new[] { ("DefaultBackBufferWidth", int.Parse(r[0])), ("DefaultBackBufferHeight", int.Parse(r[1])) })
        {
            var f = typeof(GraphicsDeviceManager).GetField(n)!;
            _ = f.GetValue(null);
            var m = new System.Reflection.Emit.DynamicMethod("set" + n, null, new[] { typeof(int) }, typeof(GraphicsDeviceManager).Module, true);
            var il = m.GetILGenerator();
            il.Emit(System.Reflection.Emit.OpCodes.Ldarg_0); il.Emit(System.Reflection.Emit.OpCodes.Stsfld, f); il.Emit(System.Reflection.Emit.OpCodes.Ret);
            ((Action<int>)m.CreateDelegate(typeof(Action<int>)))(v);
        }
    }

    // ---------- the frame ----------

    /// One frame of the script, before the screens update. False: leave this frame undrawn and unstepped (still loading sounds).
    public static bool Step(ScreenHost h)
    {
        host = h;
        if (AudioEngine.Current is { Enabled: true, Loaded: false }) { Thread.Sleep(20); return false; }
        run ??= Lines().GetEnumerator();
        Now += Dt;
        for (int i = tweens.Count - 1; i >= 0; i--) if (tweens[i]()) tweens.RemoveAt(i);
        try
        {
            if (!run.MoveNext()) { Cut(); h.Exit(); return false; }
        }
        catch (Exception e)
        {
            Console.WriteLine($"CLIP FAILED at '{line}': {e.GetBaseException().Message}");
            Cut();
            Environment.Exit(3);
        }
        if (run.Current) h.SuppressDraw(); // fast forward
        if (bots.Count > 0 && Mode == "Battle") h.Battle.Bot(bots);
        if (enc != null) clock++;
        return true;
    }

    static string line = "";

    static IEnumerable<bool> Lines()
    {
        foreach (var raw in File.ReadAllLines(Script!))
        {
            line = raw.Trim();
            if (line.Length == 0 || line[0] == '#') continue;
            foreach (bool skip in Run(line.Split(' ', StringSplitOptions.RemoveEmptyEntries))) yield return skip;
        }
    }

    static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    static int Frames(float sec) => Math.Max(1, (int)MathF.Round(sec * Fps));
    static string Mode => Get(host, "mode")!.ToString()!;
    static Point Size => host.GraphicsDevice.Viewport.Bounds.Size;

    static IEnumerable<bool> Run(string[] a)
    {
        string rest = string.Join(' ', a.Skip(1));
        switch (a[0])
        {
            case "wait": for (int i = Frames(F(a[1])); i > 0; i--) yield return false; break;
            case "slow": Speed = F(a[1]); break;
            case "ff": for (int i = Frames(F(a[1])); i > 0; i--) yield return true; break; // run on without drawing
            case "until": // until Map|Battle|Title|contact N|dead N|near N|winner, at most 90 s
                for (int i = 0; i < 90 * Fps && !Reached(a); i++) yield return Mode == "Battle" && enc == null;
                break;
            case "rec": Start(a[1]); break;
            case "cut": Cut(); break;
            case "snap": snap = a[1]; yield return false; break;
            case "title": Set(host, "mode", Enum.Parse(Get(host, "mode")!.GetType(), "Title")); break;
            case "boot": host.ClipBoot(); break;
            case "load": { if (host.LoadSave(Directory.GetFiles(Path.Combine(Saves.Root, a[1]), "named-*.json")[0]) is string why) throw new Exception(why); break; }
            case "quick": host.QuickBattle(Config(rest)); yield return false; break;
            case "begin": Held.Add(Keys.Enter); yield return false; Held.Remove(Keys.Enter); yield return false; break;
            case "key": Held.Add(K(a[1])); for (int i = Frames(a.Length > 2 ? F(a[2]) : 0.08f); i > 0; i--) yield return false; Held.Remove(K(a[1])); yield return false; break;
            case "down": Held.Add(K(a[1])); break;
            case "up": Held.Remove(K(a[1])); break;
            case "type": foreach (char c in rest) { Ui.Typed.Enqueue(c); for (int i = 0; i < 5; i++) yield return false; } break;
            case "move": foreach (var _ in Glide(At(a[1], a[2]), a.Length > 3 ? F(a[3]) : 0.6f)) yield return false; break;
            case "to": foreach (var _ in Glide(Find(rest), 0.55f)) yield return false; break;
            case "click": case "rclick":
                if (rest != "") foreach (var _ in Glide(a.Length == 3 && float.TryParse(a[1], CultureInfo.InvariantCulture, out float _x) ? At(a[1], a[2]) : Find(rest), 0.55f)) yield return false;
                for (int i = 0; i < 7; i++) yield return false;
                if (a[0] == "click") Lmb = true; else Rmb = true;
                for (int i = 0; i < 5; i++) yield return false;
                Lmb = Rmb = false;
                yield return false;
                break;
            case "drag": case "rdrag": // x1 y1 x2 y2 seconds
                foreach (var _ in Glide(At(a[1], a[2]), 0.4f)) yield return false;
                if (a[0] == "drag") Lmb = true; else Rmb = true;
                yield return false;
                foreach (var _ in Glide(At(a[3], a[4]), F(a[5]))) yield return false;
                Lmb = Rmb = false; yield return false;
                break;
            case "button": { bool on = a[2] == "down"; if (a[1] == "L") Lmb = on; else if (a[1] == "R") Rmb = on; else Mmb = on; break; }
            case "wheel": { int n = Frames(F(a[2])); float total = F(a[1]) * 120, done = 0; for (int i = 1; i <= n; i++) { float w = total * Ease.InOut(i / (float)n); Wheel += (int)w - (int)done; done = w; yield return false; } break; }
            case "place": // the cursor to a settlement or party on the map: town|castle|village|foe|me
            {
                foreach (var _ in Glide(host.Map.ScreenOf(Who(a[1])), 0.7f)) yield return false;
                break;
            }
            case "bot": bots.Clear(); bots.AddRange(a.Skip(1).Where(x => x != "off")); if (bots.Count == 0) { Held.Clear(); Lmb = Rmb = false; } break;
            case "stage": host.Map.Stage(a[1], a.Length > 2 ? host.Map.ClipPlace(a[2]) : null); break;
            case "do": host.ClipStage(rest); break;
            case "view": host.Battle.ClipView(rest); break;
            case "set": { var (o, n) = Path_(a[1]); Set(o, n, Parse(Get(o, n)!, string.Join(' ', a.Skip(2)))); break; }
            case "tween": // path value seconds: a float moved smoothly while the script goes on (+x and -x are relative)
            {
                var (o, n) = Path_(a[1]);
                bool dbl = Get(o, n) is double;
                float from = Convert.ToSingle(Get(o, n)), to = a[2][0] is '+' or '-' ? from + F(a[2]) : F(a[2]);
                int len = Frames(F(a[3])), at = 0;
                bool linear = a.Length > 4;
                tweens.Add(() => { float t = ++at / (float)len; float v = MathHelper.Lerp(from, to, linear ? t : Ease.InOut(t)); Set(o, n, dbl ? (object)(double)v : v); return at >= len; });
                break;
            }
            case "seen": foreach (var (t, p) in texts) Console.WriteLine($"  {p.X / Size.X:0.00} {p.Y / Size.Y:0.00} {t}"); break;
            case "state": Console.WriteLine($"  {Mode} {host.Battle.ClipState()}"); break;
            case "captions": NoCaptions = a[1] == "off"; break; // a film's lines, bars and dips to black
            case "cursor": NoCursor = a[1] == "off"; break;
            case "quit": Cut(); host.Exit(); break;
            default: throw new Exception("unknown command " + a[0]);
        }
    }

    static bool Reached(string[] a)
    {
        if (a[1] is "Map" or "Battle" or "Title" or "Loading") return Mode == a[1];
        var b = host.Battle.Battle;
        return a[1] switch
        {
            "contact" => b.Units.Count(u => u.Active && u.EnemyDist < 2.5f) >= int.Parse(a[2]) || b.Winner >= 0,
            "dead" => b.Units.Count(u => u.Dead) >= int.Parse(a[2]) || b.Winner >= 0,
            "near" => b.Units.Any(u => u.Team == 1 && u.Active && Vector2.Distance(u.Pos, b.Player.Pos) < F(a[2])) || b.Winner >= 0,
            "gap" => host.Battle.ClipGap < F(a[2]) || b.Winner >= 0,
            "time" => b.Time >= F(a[2]),
            "arrows" => b.Arrows.Count(x => x.Stuck < 0) >= int.Parse(a[2]) || b.Winner >= 0,
            "winner" => b.Winner >= 0,
            _ => throw new Exception("until what?"),
        };
    }

    static Keys K(string s) => Enum.Parse<Keys>(s switch { "Shift" => "LeftShift", "Ctrl" => "LeftControl", "Alt" => "LeftAlt", "Esc" => "Escape", _ when s.Length == 1 && char.IsDigit(s[0]) => "D" + s, _ => s }, true);
    static Vector2 At(string x, string y) => new(F(x) * Size.X, F(y) * Size.Y);
    static Vector2 Who(string w) => host.Map.ClipWho(w);

    static IEnumerable<bool> Glide(Vector2 to, float sec)
    {
        var from = Cursor;
        for (int n = Frames(sec), i = 1; i <= n; i++) { Cursor = Vector2.Lerp(from, to, Ease.InOut(i / (float)n)); yield return false; }
    }

    /// The middle of a text drawn on the last frame: the whole text if one matches, else the first that holds it. `TEXT#2` the second.
    static Vector2 Find(string what)
    {
        int nth = 1;
        if (what.Contains('#')) { nth = int.Parse(what.Split('#')[1]); what = what.Split('#')[0]; }
        var hits = texts.Where(t => t.Text.Equals(what, StringComparison.OrdinalIgnoreCase)).ToList();
        if (hits.Count < nth) hits = texts.Where(t => t.Text.Contains(what, StringComparison.OrdinalIgnoreCase)).ToList();
        if (hits.Count < nth) throw new Exception($"'{what}' is not on the screen: " + string.Join(" | ", texts.Select(t => t.Text).Distinct()));
        return hits[nth - 1].At;
    }

    static readonly List<(string Text, Vector2 At)> texts = new();
    public static void DrawBegin() => texts.Clear();
    /// The font tells of each text it draws, so a script can point at it by its words.
    public static void Text(string s, Vector2 at, Vector2 size) { if (s.Length > 0) texts.Add((s, at + size / 2)); }

    // ---------- fields by name ----------

    const BindingFlags All = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    static (object, string) Path_(string p)
    {
        var parts = p.Split('.');
        object o = parts[0] switch { "map" => host.Map, "battle" => host.Battle, "sim" => host.Battle.Battle, "settings" => Settings.Current, "c" => host.Map.ClipCampaign, "state" => host.Map.ClipCampaign.S, _ => host };
        foreach (var n in parts.Skip(1).Take(parts.Length - 2)) o = Get(o, n)!;
        return (o, parts[^1]);
    }

    static object? Get(object o, string n) => o.GetType().GetField(n, All) is { } f ? f.GetValue(o) : (o.GetType().GetProperty(n, All) ?? throw new Exception("no field " + n)).GetValue(o);
    static void Set(object o, string n, object v)
    {
        if (o.GetType().GetField(n, All) is { } f) f.SetValue(o, v);
        else (o.GetType().GetProperty(n, All) ?? throw new Exception("no field " + n)).SetValue(o, v);
    }

    static object Parse(object like, string s) => like switch
    {
        float => F(s), double => (double)F(s), int => int.Parse(s), bool => bool.Parse(s),
        Vector2 => s.Split(',') is { Length: 2 } v && float.TryParse(v[0], CultureInfo.InvariantCulture, out float x) ? new Vector2(x, F(v[1])) : Who(s),
        Enum e => Enum.Parse(e.GetType(), s, true), _ => s,
    };

    /// "OPEN FIELD; Hour=17; Player.Men=300; Enemy.Faction=3; Player.Companies=knights:40+archers:30"
    static QuickBattleConfig Config(string spec)
    {
        var parts = spec.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var c = QuickBattleConfig.FromPreset(parts[0]);
        foreach (var kv in parts.Skip(1).Select(p => p.Split('=', 2)))
        {
            object o = kv[0].StartsWith("Player.") ? c.Player : kv[0].StartsWith("Enemy.") ? c.Enemy : c;
            string n = kv[0][(kv[0].IndexOf('.') + 1)..];
            if (n == "Layout") c.Layout = Enum.Parse<FieldLayout>(kv[1], true);
            else if (n == "Companies")
            {
                var side = (QuickSideConfig)o;
                side.Custom = true;
                side.Companies = kv[1].Split('+').Select(x => x.Split(':')).Select(x => Troops.Has(x[0]) ? (x[0], int.Parse(x[1])) : throw new Exception("no troop " + x[0])).ToList();
            }
            else Set(o, n, Parse(Get(o, n)!, kv[1]));
        }
        return c;
    }

    /// The graphics card encodes (the processor is busy with the battle); IRONFIELD_CLIP_CODEC sets another, such as "-c:v libx264 -threads 2 -crf 14".
    static string Codec => Environment.GetEnvironmentVariable("IRONFIELD_CLIP_CODEC") ?? "-vf format=nv12,hwupload -c:v h264_vulkan -qp 22";

    // ---------- picture ----------

    static Process? enc;
    static string clip = "";
    static string? snap;
    static int clock; // frames since the recording began
    static byte[] buf = Array.Empty<byte>();

    static void Start(string name)
    {
        Cut();
        clip = name; clock = 0; sounds.Clear(); beds.Clear();
        Directory.CreateDirectory(Out);
        var vp = host.GraphicsDevice.PresentationParameters;
        var info = new ProcessStartInfo("ffmpeg", $"-y -loglevel error {(Codec.Contains("vulkan") ? "-init_hw_device vulkan=v " : "")}-filter_threads 1 -f rawvideo -pixel_format rgba -video_size {vp.BackBufferWidth}x{vp.BackBufferHeight} -framerate {Fps} -i - "
            + $"{Codec} \"{Path.Combine(Out, name + ".video.mp4")}\"") { RedirectStandardInput = true, UseShellExecute = false };
        enc = Process.Start(info);
    }

    public static void Capture(GraphicsDevice gd)
    {
        if (enc == null && snap == null) return;
        int w = gd.PresentationParameters.BackBufferWidth, h = gd.PresentationParameters.BackBufferHeight;
        if (snap != null)
        {
            Directory.CreateDirectory(Out);
            var px = new Color[w * h];
            gd.GetBackBufferData(px);
            using var tex = new Texture2D(gd, w, h);
            tex.SetData(px);
            using var f = File.Create(Path.Combine(Out, snap + ".png"));
            tex.SaveAsPng(f, w, h);
            snap = null;
        }
        if (enc == null) return;
        if (buf.Length != w * h * 4) buf = new byte[w * h * 4];
        gd.GetBackBufferData(buf);
        enc.StandardInput.BaseStream.Write(buf, 0, buf.Length);
    }

    /// End the recording: close the picture, mix the sound heard in it, and join them.
    public static void Cut()
    {
        if (enc == null) return;
        enc.StandardInput.Close();
        enc.WaitForExit();
        enc = null;
        string v = Path.Combine(Out, clip + ".video.mp4"), w = Path.Combine(Out, clip + ".wav");
        Mix(w);
        var p = Process.Start(new ProcessStartInfo("ffmpeg", $"-y -loglevel error -i \"{v}\" -i \"{w}\" -c:v copy -c:a aac -b:a 256k -shortest -movflags +faststart \"{Path.Combine(Out, clip + ".mp4")}\"") { UseShellExecute = false })!;
        p.WaitForExit();
        if (p.ExitCode == 0) { File.Delete(v); File.Delete(w); }
        Console.WriteLine($"clip {clip}: {clock / (float)Fps:0.0} s, {sounds.Count} sounds");
    }

    // ---------- sound ----------

    static readonly List<(int Frame, float[] Pcm, float Vol, float Pitch, float Pan)> sounds = new();
    static readonly Dictionary<Bed, (float[] Pcm, Dictionary<int, float> Level)> beds = new();

    public static void Sound(float[] pcm, float vol, float pitch, float pan) { if (enc != null) sounds.Add((clock, pcm, vol, pitch, Math.Clamp(pan, -1, 1))); }
    public static void Bed(Bed b, float[] pcm, float level)
    {
        if (enc == null) return;
        if (!beds.TryGetValue(b, out var e)) beds[b] = e = (pcm, new());
        e.Level[clock] = Math.Clamp(level, 0, 1);
    }

    static void Mix(string path)
    {
        const int step = Synth.Rate / Fps;
        int n = Math.Max(1, clock) * step;
        var l = new float[n]; var r = new float[n];
        foreach (var (frame, pcm, vol, pitch, pan) in sounds)
        {
            double rate = Math.Pow(2, pitch), at = 0;
            float gl = vol * MathF.Cos((pan + 1) * MathHelper.PiOver4) * 1.2f, gr = vol * MathF.Sin((pan + 1) * MathHelper.PiOver4) * 1.2f;
            for (int i = frame * step; i < n && at < pcm.Length - 1; i++, at += rate)
            {
                int k = (int)at;
                float s = pcm[k] + (pcm[k + 1] - pcm[k]) * (float)(at - k);
                l[i] += s * gl; r[i] += s * gr;
            }
        }
        foreach (var (pcm, level) in beds.Values)
        {
            float was = 0;
            bool first = true;
            for (int f = 0; f * step < n; f++)
            {
                float to = level.GetValueOrDefault(f, was);
                if (first) { was = to; first = false; }
                for (int i = 0; i < step && f * step + i < n; i++)
                {
                    float s = pcm[(f * step + i) % pcm.Length] * MathHelper.Lerp(was, to, i / (float)step) * 0.8f;
                    l[f * step + i] += s; r[f * step + i] += s;
                }
                was = to;
            }
        }
        // A crowd of blows sums far past full scale: ride the level down under it, then soft-clip what is left.
        float env = 0;
        using var o = new BinaryWriter(File.Create(path));
        o.Write("RIFF"u8); o.Write(36 + n * 4); o.Write("WAVEfmt "u8); o.Write(16); o.Write((short)1); o.Write((short)2);
        o.Write(Synth.Rate); o.Write(Synth.Rate * 4); o.Write((short)4); o.Write((short)16); o.Write("data"u8); o.Write(n * 4);
        for (int i = 0; i < n; i++)
        {
            float peak = MathF.Max(MathF.Abs(l[i]), MathF.Abs(r[i]));
            env = peak > env ? env + (peak - env) * 0.05f : env * 0.99992f;
            float g = env > 0.7f ? 0.7f / env : 1;
            o.Write((short)(MathF.Tanh(l[i] * g * 1.1f) * 32000)); o.Write((short)(MathF.Tanh(r[i] * g * 1.1f) * 32000));
        }
    }
}
