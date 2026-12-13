using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ironfield;

/// Immediate-mode interface kit for the campaign screens, in the DESIGN.md panel style: draw and handle a widget in one call
/// (`if (ui.Button(...))`). Panels remember their rectangles so a click on the interface never reaches the map beneath.
sealed class Ui
{
    public readonly SpriteBatch Sb;
    readonly Art art;
    readonly PixelFont font;
    public float S = 1;
    public int W, H;
    public Point Mouse;
    bool click;
    List<Rectangle> blockers = new(), last = new();

    /// Every button click calls this (the host plays a click).
    public static Action? OnClick;
    /// Called when the mouse comes onto a new button (a soft tick).
    public static Action? OnHover;
    static Rectangle hoverWas;
    static int hoverKey;
    static bool hoverSeen;

    /// The mouse is on button `r` this frame: tick once when it arrives on a new one.
    public static void Hovered(Rectangle r)
    {
        if (hoverSeen) return;
        hoverSeen = true;
        if (hoverKey != 0 || r != hoverWas) { hoverKey = 0; hoverWas = r; OnHover?.Invoke(); }
    }

    /// The mouse is on a moving control identified by a stable key (e.g. an animating street building): tick once on arrival.
    public static void Hovered(int key)
    {
        if (hoverSeen) return;
        hoverSeen = true;
        if (key != hoverKey || hoverWas != Rectangle.Empty) { hoverKey = key; hoverWas = Rectangle.Empty; OnHover?.Invoke(); }
    }

    /// End of a frame: forget the hovered button once the mouse has left every button.
    /// The mouse is on an enabled button this frame (the game's cursor warms up over one).
    public static bool OverButton => hoverSeen;
    public static void FrameEnd() { if (!hoverSeen) { hoverWas = Rectangle.Empty; hoverKey = 0; } hoverSeen = false; }
    /// Characters typed since the last frame (the window's text input), for renaming companies.
    public static readonly Queue<char> Typed = new();

    public Ui(SpriteBatch sb, Art art, PixelFont font) { Sb = sb; this.art = art; this.font = font; }

    // ---------- motion (docs/archive/VISUALS.md V5) ----------

    /// Real time in seconds (not the sim's), set by the host each frame; every interface animation runs on it.
    public static float Now;
    /// Screenshot runs: every animation is at its end at once, so staged shots never catch a panel half faded in.
    public static bool Instant;
    static readonly Dictionary<int, (float V, float Lag, float First, float Last)> anims = new();

    static (float V, float Lag, float First, float Last) Entry(int key, float start)
    {
        if (anims.TryGetValue(key, out var e) && Now - e.Last < 0.2f) return e;
        if (anims.Count > 4000) foreach (var k in anims.Where(a => Now - a.Value.Last > 5).Select(a => a.Key).ToList()) anims.Remove(k);
        return (start, start, Now, Now); // new, or not drawn for a while: start fresh
    }

    /// A value that follows `target` smoothly (`rate` per second: 25 is about 80 ms, 8 about a quarter second). A key not seen
    /// in the last frames starts at the target, so a panel that opens shows its values as they are.
    public static float Anim(int key, float target, float rate = 12)
    {
        var e = Entry(key, target);
        float dt = Math.Clamp(Now - e.Last, 0, 0.1f);
        e.V = Instant ? target : e.V + (target - e.V) * (1 - MathF.Exp(-rate * dt));
        e.Last = Now;
        anims[key] = e;
        return e.V;
    }

    /// Like Anim, and also a slow trailing value that only falls (the "lost" part of a bar drains after a drop).
    public static (float Shown, float Lag) AnimLag(int key, float target)
    {
        var e = Entry(key, target);
        float dt = Math.Clamp(Now - e.Last, 0, 0.1f);
        e.V = Instant ? target : e.V + (target - e.V) * (1 - MathF.Exp(-14 * dt));
        if (Instant || target >= e.Lag) e.Lag = e.V; // rising (or settled): nothing lost to show
        else e.Lag = MathF.Max(e.V, e.Lag + (target - e.Lag) * (1 - MathF.Exp(-2.5f * dt)));
        e.Last = Now;
        anims[key] = e;
        return (e.V, e.Lag);
    }

    /// Seconds since `key` began to be drawn, frame after frame (a gap restarts it): drives fade-ins and tooltip delays.
    public static float Since(int key)
    {
        if (Instant) return 99;
        var e = Entry(key, 0);
        e.Last = Now;
        anims[key] = e;
        return Now - e.First;
    }

    /// A number that counts up from 0 to `value` over about a second when first shown (results screens).
    public static int Count(int key, int value)
    {
        if (Instant) return value;
        float t = Since(key ^ 0x5bd1e995);
        return (int)MathF.Round(value * Ease.OutCubic(t / 1.1f));
    }

    public static int Key(Rectangle r, int salt = 0) => HashCode.Combine(r.X, r.Y, r.Width, r.Height, salt);

    /// Start a frame for a caller that runs its own SpriteBatch (the battle HUD): scale, size and mouse, no clicks.
    public void Reset(float scale, int w, int h, Point mouse) { S = scale; W = w; H = h; Mouse = mouse; click = false; blockers.Clear(); }

    public void Begin(Viewport vp, Point mouse, bool clicked)
    {
        W = vp.Width; H = vp.Height;
        S = Settings.UiFor(W, H);
        Mouse = mouse;
        click = clicked;
        blockers.Clear();
        Sb.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.AlphaBlend);
    }

    /// The frame's tooltip, drawn last so nothing drawn after its owner covers it (`Kit.Tooltip`).
    public Action? Tip;

    public void End()
    {
        Tip?.Invoke();
        Tip = null;
        if (preview is var (pg, pp)) GearPreview(pg, pp);
        preview = null;
        Sb.End(); (last, blockers) = (blockers, last);
    }

    (GearDef, int)? preview;

    /// The hovered piece's 3D model in three-quarter view, in a framed box beside the mouse (made by `Portrait3D.Item`).
    void GearPreview(GearDef g, int palette)
    {
        if (Portrait3D.Now?.Item(g, palette) is not Texture2D tex) return;
        int side = U(84), pad = U(4);
        var r = new Rectangle(Mouse.X + U(14), Mouse.Y + U(10), side + 2 * pad, side + 2 * pad);
        if (r.Right > W) r.X = Mouse.X - U(14) - r.Width;
        if (r.Bottom > H) r.Y = H - r.Height;
        this.PlateBody(r, Style.Brass);
        float k = Math.Min(side / (float)tex.Width, side / (float)tex.Height);
        k = k >= 1 ? MathF.Floor(k) : k;
        var c = r.Center.ToVector2();
        Sb.Draw(tex, c, null, Color.White, 0, new Vector2(tex.Width / 2f, tex.Height / 2f), k, SpriteEffects.None, 0);
    }

    /// Was the interface (as drawn last frame) under p?
    public bool Blocks(Point p) => last.Any(r => r.Contains(p));
    public void Block(Rectangle r) => blockers.Add(r);
    public int U(float v) => (int)(v * S);

    public void Rect(Rectangle r, Color c) => Sb.Draw(font.Texture, r, font.White, c); // from the font's texture, so boxes and text share a batch
    /// The 1x1 white texture, for drawing rotated lines.
    public Texture2D Pixel => art.Pixel;
    /// The font's texture with its white texel: lines and boxes drawn from it batch with the text.
    public Texture2D FontTexture => font.Texture;
    public Rectangle FontWhite => font.White;

    static readonly RasterizerState Scissor = new() { ScissorTestEnable = true };

    /// Draw `draw` clipped to `r` via the GPU scissor test (for vignettes and fitted portraits).
    public void Clip(Rectangle r, Action draw)
    {
        var gd = Sb.GraphicsDevice;
        var vp = gd.Viewport.Bounds;
        var clip = Rectangle.Intersect(r, vp);
        if (clip.Width <= 0 || clip.Height <= 0) return;
        Sb.End();
        var prev = gd.ScissorRectangle;
        gd.ScissorRectangle = clip;
        Sb.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.AlphaBlend, rasterizerState: Scissor);
        draw();
        Sb.End();
        gd.ScissorRectangle = prev;
        Sb.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.AlphaBlend);
    }

    public void Frame(Rectangle r, Color c, int t)
    {
        Rect(new Rectangle(r.X, r.Y, r.Width, t), c);
        Rect(new Rectangle(r.X, r.Bottom - t, r.Width, t), c);
        Rect(new Rectangle(r.X, r.Y, t, r.Height), c);
        Rect(new Rectangle(r.Right - t, r.Y, t, r.Height), c);
    }

    /// The iron plate (Kit.PlateBody): the one panel. Emphasis comes from the edge colour and weight.
    public void Panel(Rectangle r, Color? edge = null, int thick = 1) => this.PlateBody(r, edge ?? Kit.Rivet, thick, 0.92f);

    /// Dim everything behind a modal panel (and swallow clicks outside it).
    public void Dim(float a = 0.5f) { Rect(new Rectangle(0, 0, W, H), Color.Black * (a * Ease.Out(Since(0x0d1a) / 0.15f))); Block(new Rectangle(0, 0, W, H)); }

    /// Text at whole-pixel positions (a half-pixel offset makes the point-sampled glyphs lose rows).
    public void Text(string s, float x, float y, Color c, int scale = 2)
    {
        s = Casing.Line(s);
        if (Overflow.On) Overflow.Text(s, MathF.Floor(x), MathF.Floor(y), TW(s, scale));
        font.DrawSerif(Sb, s, new Vector2(MathF.Floor(x), MathF.Floor(y)), c, scale, S, shadow: true);
    }
    /// Text without the built-in black drop shadow (for dark letters on a bright background, where a shadow smears them).
    public void TextPlain(string s, float x, float y, Color c, int scale = 2)
    {
        if (Overflow.On) Overflow.Text(s, MathF.Floor(x), MathF.Floor(y), TW(s, scale));
        font.DrawSerif(Sb, s, new Vector2(MathF.Floor(x), MathF.Floor(y)), c, scale, S, shadow: false);
    }
    /// Writing in ink on paper: no black shadow (it would be the colour of the letters), a pale edge under each stroke
    /// instead, so dark words stand clear of the sheet. `cx` centres the line on x.
    public void Ink(string s, float x, float y, Color c, int scale = 1, bool cx = false)
    {
        if (cx) x -= TW(s, scale) / 2f;
        if (Overflow.On) Overflow.Text(s, MathF.Floor(x), MathF.Floor(y), TW(s, scale));
        var at = new Vector2(MathF.Floor(x), MathF.Floor(y));
        font.DrawSerif(Sb, s, at + new Vector2(0, MathF.Max(1f, S)), new Color(250, 242, 216) * 0.72f, scale, S, shadow: false);
        font.DrawSerif(Sb, s, at, c, scale, S, shadow: false);
    }
    /// Prose in ink on paper, capitals and lowercase as written (the event book): a line wants `U(10)` a scale, not 8.
    public void InkProse(string s, float x, float y, Color c, int scale = 1, float grow = 1)
    {
        if (Overflow.On) Overflow.Text(s, MathF.Floor(x), MathF.Floor(y), font.MeasureSerif(s, scale, S * grow, prose: true));
        var at = new Vector2(MathF.Floor(x), MathF.Floor(y));
        font.DrawSerif(Sb, s, at + new Vector2(0, MathF.Max(1f, S)), new Color(250, 242, 216) * 0.55f, scale, S * grow, shadow: false, prose: true);
        font.DrawSerif(Sb, s, at, c, scale, S * grow, shadow: false, prose: true);
    }
    /// The width of a line of prose (`InkProse`), wider than the capitals' at some scales.
    public int ProseW(string s, int scale = 1, float grow = 1) => font.MeasureSerif(s, scale, S * grow, prose: true);
    public int TW(string s, int scale = 2) => font.MeasureSerif(Casing.Line(s), scale, S);
    public void TextC(string s, float cx, float y, Color c, int scale = 2) => Text(s, cx - TW(s, scale) / 2f, y, c, scale);
    public void TextPlainC(string s, float cx, float y, Color c, int scale = 2) => TextPlain(s, cx - TW(s, scale) / 2f, y, c, scale);
    public void TextR(string s, float rx, float y, Color c, int scale = 2) => Text(s, rx - TW(s, scale), y, c, scale);

    /// A bar on a dark trough, the fill shaded top to bottom with a lit top line once it is tall enough to show one.
    /// The fill slides to a new value; a drop leaves a pale "lost" stretch that drains after it.
    public void Bar(Rectangle r, float frac, Color c, int? animKey = null)
    {
        var chrome = UiChrome.For(Sb.GraphicsDevice);
        chrome.Draw9(Sb, r, UiChrome.Trough, 4, Math.Max(2, U(2)), Color.White);
        var (shown, lag) = AnimLag(animKey ?? Key(r, 0xba2), Math.Clamp(frac, 0, 1));
        var f = new Rectangle(r.X, r.Y, (int)(r.Width * shown), r.Height);
        int lost = (int)(r.Width * lag) - f.Width;
        if (lost > 0) Rect(new Rectangle(f.Right, r.Y, lost, r.Height), Color.Lerp(c, new Color(255, 236, 220), 0.55f) * 0.8f);
        if (f.Width <= 0) return;
        if (r.Height < U(4)) { Rect(f, c); return; }
        chrome.Draw9(Sb, f, UiChrome.GaugeFill, 3, Math.Max(2, U(2)), c);
    }

    public bool Hover(Rectangle r) => r.Contains(Mouse);

    /// A clicked rectangle (consumes the click).
    public bool Clicked(Rectangle r)
    {
        if (!click || !r.Contains(Mouse)) return false;
        click = false;
        return true;
    }

    /// The one button, a bevelled plate: label centred (or left, with a key or note on the right); gold edge and wash on
    /// hover or when active; dark and dim when disabled.
    public bool Button(Rectangle r, string label, bool enabled = true, string note = "", bool active = false)
    {
        bool hover = enabled && Hover(r);
        if (hover) Hovered(r);
        float h = Anim(Key(r, 0xb7), hover ? 1 : 0, 25); // hover brightens over about 80 ms
        Overflow.Button(r, label);
        if (r.Height >= U(18)) Rect(new Rectangle(r.X + U(1), r.Y + U(2), r.Width, r.Height), Color.Black * 0.4f);
        var chrome = UiChrome.For(Sb.GraphicsDevice);
        var bodyCol = active ? new Color(118, 92, 42)
            : enabled ? Color.Lerp(new Color(50, 45, 48), new Color(98, 78, 40), h)
            : new Color(32, 30, 33);
        var edgeCol = active ? Kit.Gilt
            : enabled ? Color.Lerp(Kit.Rivet, Kit.Gilt, h)
            : new Color(72, 68, 66);
        int b = Math.Max(3, U(6));
        chrome.Draw9(Sb, r, UiChrome.BtnFill, 8, b, bodyCol);
        chrome.Draw9(Sb, r, UiChrome.BtnFrame, 8, b, edgeCol);
        var c = enabled ? (hover || active ? new Color(255, 246, 222) : Style.Text) : Style.Dim * 0.78f;
        int scale = r.Height >= U(26) ? 2 : 1;
        // A label too wide for big letters (beside its note, if it has one) drops to small ones.
        if (scale == 2 && TW(label, 2) + (note == "" ? 0 : TW(note, 1) + U(12)) > r.Width - U(8)) scale = 1;
        int ty = r.Y + (r.Height - (int)(7 * scale * S)) / 2;
        if (note == "") TextC(label, r.X + r.Width / 2f, ty, c, scale);
        else { Text(label, r.X + U(6), ty, c, scale); TextR(note, r.Right - U(6), r.Y + (r.Height - 7 * S) / 2f, Style.Dim, 1); }
        Block(r);
        bool hit = enabled && Clicked(r);
        if (hit) OnClick?.Invoke();
        return hit;
    }

    /// A painted bust portrait (docs/archive/LORDS.md LD1) fitted into `box`, centred at the bottom: whole pixels when it
    /// is big enough, else a copy averaged down to the size it is drawn at.
    public void Face(Face f, Rectangle box, Color? tint = null)
    {
        float k = MathF.Min(box.Width / (float)PortraitPainter.W, box.Height / (float)PortraitPainter.H);
        int w = (int)(PortraitPainter.W * (k >= 1 ? MathF.Floor(k) : k)), h = (int)(PortraitPainter.H * (k >= 1 ? MathF.Floor(k) : k));
        var tex = k >= 1 ? Portraits.Of(Sb.GraphicsDevice, f) : Portraits.Sized(Sb.GraphicsDevice, f, w, h);
        Sb.Draw(tex, new Rectangle(box.Center.X - w / 2, box.Bottom - h, w, h), tint ?? Color.White);
    }

    /// The head and shoulders of a painted face (`PortraitPainter.HeadCrop`), square: bigger in a short row than the
    /// whole bust would be (docs/archive/COMPANY.md C1).
    public void FaceHead(Face f, Rectangle box, Color? tint = null)
    {
        int m = Math.Min(box.Width, box.Height), full = PortraitPainter.HeadCrop.Width;
        int w = m >= full ? m / full * full : m;
        var at = new Rectangle(box.Center.X - w / 2, box.Center.Y - w / 2, w, w);
        if (m >= full) Sb.Draw(Portraits.Of(Sb.GraphicsDevice, f), at, PortraitPainter.HeadCrop, tint ?? Color.White);
        else Sb.Draw(Portraits.Sized(Sb.GraphicsDevice, f, w, w, head: true), at, tint ?? Color.White);
    }

    /// A troop portrait cropped to `box`; `k` is the pixel scale (default: the UI scale).
    /// One sprite from the atlas, at the largest whole scale that fits the box, centred (a weapon, a shield, a horse's head).
    /// A long thin sprite in a wide box is laid on its side (a quarter turn keeps the pixels square), point to the right.
    public bool HasSprite(string key) => art.Has(key);

    public void Sprite(string key, Rectangle box, Color? tint = null)
    {
        if (!art.Has(key)) return;
        var src = art[key];
        bool lay = src.Height > src.Width * 2 && box.Width > box.Height;
        int sw = lay ? src.Height : src.Width, sh = lay ? src.Width : src.Height;
        int k = Math.Max(1, Math.Min(box.Width / sw, box.Height / sh));
        var c = box.Center.ToVector2();
        Sb.Draw(art.Atlas, c, src, tint ?? Color.White, lay ? MathF.PI / 2 : 0, new Vector2(src.Width / 2f, src.Height / 2f), k, SpriteEffects.None, 0);
    }

    /// One sprite fitted cleanly inside `box`: whole-pixel scale when smaller, smooth downscale when larger (long polearms in compact tiles).
    public void SpriteFit(string key, Rectangle box, Color? tint = null, bool layTall = true)
    {
        if (!art.Has(key) || box.Width <= 0 || box.Height <= 0) return;
        var src = art[key];
        bool lay = layTall && src.Height > src.Width * 2 && box.Width >= box.Height;
        // In a square slot a long weapon lies corner to corner, where it is longest.
        bool slant = lay && box.Width < box.Height * 3 / 2;
        int sw = lay ? src.Height : src.Width, sh = lay ? src.Width : src.Height;
        float fit = slant ? box.Width * 1.3f / sw : Math.Min((float)box.Width / sw, (float)box.Height / sh);
        float scale = fit >= 1f ? MathF.Floor(fit) : fit;
        var c = box.Center.ToVector2();
        Sb.Draw(art.Atlas, c, src, tint ?? Color.White, slant ? MathF.PI / 4 : lay ? MathF.PI / 2 : 0, new Vector2(src.Width / 2f, src.Height / 2f), scale, SpriteEffects.None, 0);
    }

    /// The generic icon for any gear piece (weapon, shield, body armour, helm, mount or troop kit) fitted inside `box`;
    /// hovering it shows the piece's own 3D model (`PreviewGear`, drawn by `End`).
    public void GearSprite(GearDef g, Rectangle box, int palette = 2)
    {
        if (IconKind(g) is not string kind) return;
        // A modelled piece shows its own model; a coat is cut to the head and body, the legs would only shrink it.
        if (g.Wears != "" && Portrait3D.Now is { On: true } pics && pics.Item(g, palette) is Texture2D tex)
        {
            int w = tex.Width, h = tex.Height;
            Sb.Draw(tex, box, g.Slot == "body" ? new Rectangle(w * 22 / 100, h * 4 / 100, w * 56 / 100, h * 56 / 100) : new Rectangle(0, 0, w, h), Color.White);
        }
        else SpriteFit($"icon.{kind}/n", box, layTall: false);
        if (Hover(box) && Portrait3D.Now is { On: true }) preview = (g, palette);
    }

    /// Which generic icon stands for a piece (`icon.<kind>/n`, SpriteSheet.Icons.cs); null for nothing (on foot, no helm).
    public static string? IconKind(GearDef g)
    {
        // shortcut: helm and shield kinds are read from the look's name; give gear.json an icon field if these misfile.
        bool Any(params string[] words) => words.Any(g.Look.Contains);
        switch (g.Slot)
        {
            case "weapon":
                var w = Weapons.Of(g.Look);
                return w.Grip switch
                {
                    Grip.Bow => "bow",
                    Grip.Crossbow => "crossbow",
                    Grip.Thrown or Grip.Sling => "javelin",
                    Grip.Lance => "lance",
                    Grip.Staff => "staff",
                    Grip.Pole => g.Thrust ? "spear" : "polearm",
                    Grip.Two => g.Hits == "blunt" ? "maul" : Any("axe") || w.Has("cleaves") && !w.Has("longblade") ? "greataxe" : "greatsword",
                    _ => w.Has("knife") ? "dagger" : g.Hits == "blunt" ? "mace" : Any("axe", "tabarzin") ? "axe" : "sword",
                };
            case "shield":
                return g.Look == "none" ? null : Any("round", "kalkan", "dhal", "rotella", "targe", "buckler") ? "shield_round"
                    : Any("kite") ? "shield_kite" : Any("pavise", "tower", "plank") ? "shield_pavise" : "shield_heater";
            case "body":
                return g.Kind switch { "plate" => "body_plate", "mail" or "scale" => "body_mail", "leather" => "body_leather", _ => "body_cloth" };
            case "helm":
                return g.Look == "none" ? null
                    : Any("great", "bucket", "armet", "bascinet", "barbute", "frogmouth", "faceplate", "mask", "visor", "lens", "slit", "lily") ? "helm_great"
                    : Any("coif", "hood", "cap", "bonnet", "cowl", "litham", "turban", "kulah", "hat", "veil", "fur") ? "helm_cap" : "helm_open";
            case "horse":
                return g.Mount == "" ? null : Troops.Mount(g.Mount).Barding switch { "boar" => "boar", "bear" => "bear", _ => "horse" };
            case "legs": return "legs";
            case "feet": return "boot";
            case "hands": return g.Look == "skin" ? null : "gauntlet";
        }
        return null;
    }

    /// The baked sprite for a looted goods kind (`arms`, `armour`, `harness`, `silver`, `trinkets`, `furs`).
    public void GoodsSprite(string kind, Rectangle box) => SpriteFit($"goods.{kind}/n", box, layTall: false);

    /// The baked sprite for a company store icon (`food`, `horse`, `wagon`, `vault`).
    public void StoreSprite(string kind, Rectangle box) => SpriteFit($"store.{kind}/n", box, layTall: false);

    public void Portrait(UnitType t, Rectangle box, float k = 0, float top = 1.92f, int palette = 0) => Hud.Portrait(Sb, art, t, box, k > 0 ? k : S, top, palette);
}
