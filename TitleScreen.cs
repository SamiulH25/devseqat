using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Ironfield;

/// The title screen: the name and the menu down the left of a painted dusk (TitleScreen.Scene.cs), and a card for the last save.
/// New campaign, continue, load (the save screen, SaveScreen.cs), quick battle, settings, quit; the mouse or the arrow keys and Enter.
sealed partial class TitleScreen
{
    readonly ScreenHost host;
    readonly Ui ui;
    MouseState ms, pms;
    KeyboardState kb, pkb;
    bool click;
    readonly CreatorScreen creator;
    /// CAMPAIGN (the storyline) or SANDBOX was picked.
    bool storyMode = true;
    readonly QuickBattleScreen quickBattle;
    // Debug: IRONFIELD_CREATOR_SHOTS=/dir saves a PNG of each creator step, IRONFIELD_TITLE_SHOTS=/dir one of the title; then quits.
    static readonly string? creatorShots = Environment.GetEnvironmentVariable("IRONFIELD_CREATOR_SHOTS") is { Length: > 0 } d ? d : null;
    static readonly string? titleShots = Environment.GetEnvironmentVariable("IRONFIELD_TITLE_SHOTS") is { Length: > 0 } d ? d : null;
    static readonly string? qbShots = Environment.GetEnvironmentVariable("IRONFIELD_QB_SHOTS") is { Length: > 0 } d ? d : null;
    public readonly string? ShotsDir = creatorShots ?? titleShots ?? qbShots;
    public string? PendingShot;
    int shotStep = -1, shotFrames;
    float time;
    public bool InCreator => creator.Open;
    public void OpenQuickBattle(QuickBattleConfig? cfg = null) => quickBattle.Show(cfg);
    public string CreatorCulture => creator.CurrentCulture;
    /// LOAD: every campaign and its saves.
    readonly SaveScreen saves = new();
    readonly LegendScreen legends = new();

    public TitleScreen(ScreenHost host)
    {
        this.host = host;
        ui = new Ui(host.Sb, host.Art, host.Font);
        saves.OnLoad = p => { if (host.LoadSave(p) is string why) host.TitleNote = why; };
        creator = new CreatorScreen(ui, m => host.StartCampaign(Environment.TickCount & 0xFFFF, m.Realm, m, storyMode), new CreatorStage(host.GraphicsDevice, host.Art, host.Shading, host.MeshKit, () => host.Quality));
        quickBattle = new QuickBattleScreen(ui, host.QuickBattle);
        if (creatorShots != null || Environment.GetEnvironmentVariable("IRONFIELD_TITLE_PICK") != null) creator.Show();
        if (qbShots != null) quickBattle.Show();
    }

    float lastDt = 1 / 60f;
    // The menu: the chosen row follows the mouse when it moves and the arrow keys otherwise.
    static readonly string[] Items = { "CAMPAIGN", "SANDBOX", "CONTINUE", "LOAD", "LEGENDS", "QUICK BATTLE", "SETTINGS", "QUIT" };
    int sel = -1, nav;
    bool go, mouseMoved;

    bool savesDirty = true, wasModal;
    SaveMeta? cachedSave;
    bool cachedCanContinue, cachedHasSaves;
    int cachedLegCount;
    Heraldry cachedArms = Style.Sides[0];

    /// Mark cached save/legend metadata dirty (called when returning to Title or after Save/Legend screens close).
    public void InvalidateSaves() => savesDirty = true;

    void RefreshSaveCache()
    {
        if (!savesDirty && !Ui.Instant) return;
        savesDirty = false;
        var latest = Saves.Latest();
        cachedSave = latest?.Meta;
        cachedCanContinue = latest != null;
        cachedHasSaves = Saves.Campaigns().Count > 0;
        cachedLegCount = LegendArchive.Load().Count;
        cachedArms = cachedSave != null ? cachedSave.Banner() : Style.Sides[0];
    }

    public void Update(float dt = 1 / 60f)
    {
        bool modal = saves.Open || legends.Open;
        if (wasModal && !modal) savesDirty = true;
        wasModal = modal;
        pms = ms;
        ms = Inp.Mouse();
        if (ms.LeftButton == ButtonState.Pressed && pms.LeftButton == ButtonState.Released) click = true;
        if (ms.Position != pms.Position) mouseMoved = true;
        pkb = kb; kb = Inp.Keys();
        lastDt = dt;
        if (MakerStep(dt)) { nav = 0; go = false; return; }
        if (IntroStep(dt)) { time += dt; nav = 0; go = false; return; }
        if (VigilStep(dt)) { nav = 0; go = false; click = false; time += dt; return; }
        bool Hit(Keys k) => kb.IsKeyDown(k) && !pkb.IsKeyDown(k);
        if (saves.Open) { if (Hit(Keys.Escape)) saves.Close(); }
        else if (legends.Open) { if (Hit(Keys.Escape)) legends.Close(); }
        else if (!creator.Open && !quickBattle.Open)
        {
            if (Hit(Keys.Down) || Hit(Keys.S)) nav++;
            if (Hit(Keys.Up) || Hit(Keys.W)) nav--;
            if (Hit(Keys.Enter)) go = true;
        }
        time = titleShots != null ? 3f : time + dt;
    }

    int U(float v) => ui.U(v);

    /// Start a frame of the picture (the title, the loading screen).
    void BeginPicture()
    {
        var gd = host.GraphicsDevice;
        PrepareVista(); // the 3D picture goes to its texture before the frame's sprites
        gd.Clear(Kit.Night);
        ui.Begin(gd.Viewport, ms.Position, click);
        click = false;
    }

    public void Draw()
    {
        if (titleShots != null && shotFrames is >= 24 and <= 36) { DrawLoading("SHAPING THE LAND AND ITS REALMS"); TitleShot(); return; }
        if (MakerPlaying) { var gd = host.GraphicsDevice; gd.Clear(Kit.Night); ui.Begin(gd.Viewport, ms.Position, click); click = false; DrawMaker(); ui.End(); if (titleShots != null) TitleShot(); return; }
        creator.Prepare(lastDt); // the living captain, drawn to its texture before the frame's sprites begin
        BeginPicture();
        RefreshSaveCache();
        var save = cachedSave;
        Scene();
        if (creator.Open)
        {
            nav = 0; go = false;
            creator.Draw(kb, pkb, time);
            ui.End();
            if (creatorShots != null) Shots();
            return;
        }
        if (quickBattle.Open)
        {
            nav = 0; go = false;
            quickBattle.Draw(kb, pkb, ms.ScrollWheelValue - pms.ScrollWheelValue);
            ui.End();
            if (qbShots != null) QbShots();
            return;
        }

        int x = U(64) - VigilAway, ty = (int)(ui.H * 0.115f), k = Math.Max(U(9), ui.H / 60);
        var kick = IntroShake();
        if (!Entering || introT >= SwordAt) Sword(x + kick.X - SwordOff(x + 60 * k), ty + 7 * k + U(22) + kick.Y, 53 * k);
        Logo(x + kick.X, ty + kick.Y, k);
        IntroSparks(x + kick.X, ty + 7 * k + kick.Y, k);
        Spaced("A CAPTAIN'S WAR", x + U(40), ty + 7 * k + U(42), Kit.Parchment, 2, U(5), Entering ? (int)((introT - WordsAt) / 0.03f) : 99);
        if (saves.Open) nav = 0;
        int menuY = (int)(ui.H * 0.39f);
        Menu(x, menuY, save);
        if (host.TitleNote != "") ui.Text(host.TitleNote, x, menuY + Items.Length * U(35) + U(10), Style.Warn, 1);
        if (save != null) Company(save, x, ui.H - U(100) + (int)((1 - Furniture) * U(120)));
        if (saves.Open) saves.Draw(ui, ms.ScrollWheelValue - pms.ScrollWheelValue, kb, pkb);
        else if (legends.Open) legends.Draw(ui, ms.ScrollWheelValue - pms.ScrollWheelValue, kb, pkb);
        IntroCut();
        DrawVigil();
        if (Furniture < 1 || veil > 0) { ui.End(); if (titleShots != null) TitleShot(); return; }
        string hints = "W/S CHOOSE   ENTER SELECT   F2 GRAPHICS";
        int hw = ui.TW(hints, 1) + U(16);
        var hPill = new Rectangle(ui.W - U(18) - hw, ui.H - U(24), hw, U(15));
        ui.Rect(hPill, Color.Black * 0.52f); ui.Frame(hPill, Kit.Gilt * 0.25f, U(1));
        ui.TextR(hints, ui.W - U(24), ui.H - U(20), Style.Text * 0.88f, 1);
        ui.End();
        if (titleShots != null) TitleShot();
    }

    /// The name in tall gilt letters: each pixel of the font a bevelled block, bright at the top and bronze at the foot,
    /// standing on a dark extrusion, with a gleam that crosses it now and then.
    void Logo(int x, int y, int k)
    {
        const string word = "IRONFIELD";
        int b = Math.Max(1, k / 6);
        float gleam = Entering ? (introT - GleamAt) * 70 - 4 : Ui.Instant ? -99 : (time % 9f) * 30 - 12; // in font pixels, left to right
        bool On(int ch, int col, int row) => ch >= 0 && ch < word.Length && PixelFont.Lit(word[ch], col, row);
        for (int pass = 0; pass < 3; pass++)
            for (int ch = 0; ch < word.Length; ch++)
            {
                if (Hang(ch, y + 7 * k) is not int up) continue;
                for (int row = 0; row < 7; row++)
                    for (int col = 0; col < 5; col++)
                    {
                        if (!On(ch, col, row)) continue;
                        int px = x + (ch * 6 + col) * k, py = y + row * k - up;
                        if (pass == 0) { ui.Rect(new Rectangle(px + k * 3 / 4, py + k, k, k), Color.Black * 0.35f); continue; }
                        if (pass == 1) { ui.Rect(new Rectangle(px + k / 3, py + k / 2, k, k), new Color(52, 30, 18)); continue; }
                        float f = row / 6f;
                        var c = f < 0.45f ? Color.Lerp(new Color(255, 238, 172), Kit.Gilt, f / 0.45f) : Color.Lerp(Kit.Gilt, new Color(150, 100, 40), (f - 0.45f) / 0.55f);
                        float g = MathF.Max(0, 1 - MathF.Abs(ch * 6 + col + row * 0.6f - gleam) / 2.5f);
                        c = Color.Lerp(c, new Color(255, 252, 232), g * 0.7f);
                        ui.Rect(new Rectangle(px, py, k, k), c);
                        if (!On(ch, col, row - 1)) ui.Rect(new Rectangle(px, py, k, b), Color.Lerp(c, Color.White, 0.55f));
                        if (!On(ch, col - 1, row)) ui.Rect(new Rectangle(px, py, b, k), Color.Lerp(c, Color.White, 0.3f));
                        if (!On(ch, col + 1, row)) ui.Rect(new Rectangle(px + k - b, py, b, k), Kit.Mul(c, 0.72f));
                        if (!On(ch, col, row + 1)) ui.Rect(new Rectangle(px, py + k - b, k, b), Kit.Mul(c, 0.55f));
                    }
            }
    }

    /// A sword laid under the name, hilt to the left: pommel, grip, cross and a long blade tapering to its point.
    /// `lit` under 1 (the loading screen) leaves the blade past that share of its length in cold iron, a flare where the light ends.
    void Sword(int x, int y, int w, float lit = 1)
    {
        int u = Math.Max(1, U(1));
        var steel = new Color(206, 212, 222); var shade = new Color(128, 136, 152);
        ui.Rect(new Rectangle(x + U(4), y + U(5), w - U(10), U(2)), Color.Black * 0.35f);
        ui.Disc(new Vector2(x + U(5), y), U(5), Kit.GiltDark); ui.Disc(new Vector2(x + U(5), y - u), U(3.5f), Kit.Gilt);
        ui.Rect(new Rectangle(x + U(9), y - U(2), U(22), U(5)), new Color(84, 52, 36));
        for (int i = 0; i < 5; i++) ui.Rect(new Rectangle(x + U(11 + i * 4), y - U(2), u, U(5)), new Color(52, 32, 24));
        ui.Rect(new Rectangle(x + U(31), y - U(11), U(5), U(23)), Kit.GiltDark);
        ui.Rect(new Rectangle(x + U(31), y - U(11), U(3), U(22)), Kit.Gilt);
        ui.Rect(new Rectangle(x + U(31), y - U(11), U(5), U(2)), new Color(255, 232, 160));
        int bx = x + U(36), bw = w - U(36), tip = U(22), body = bx + bw - tip;
        // The blade from `from` on to its point.
        void Blade(int from, Color top, Color under, Color edge, Color fuller)
        {
            void Run(int x0, int x1, int ry, int rh, Color c) { x0 = Math.Max(x0, from); if (x1 > x0) ui.Rect(new Rectangle(x0, ry, x1 - x0, rh), c); }
            Run(bx, body, y - U(3), U(3), top);
            Run(bx, body, y, U(3), under);
            Run(bx, body, y - U(3), u, edge);
            Run(bx + U(4), bx + U(4) + (bw - tip) * 3 / 4, y - u / 2, u, fuller);
            for (int i = 0; i < 3; i++) // the point, narrowing in three steps
            {
                int h = U(2 - i) + (i == 2 ? u : 0), sx = body + i * tip / 3;
                Run(sx, sx + tip / 3, y - h, h, top);
                Run(sx, sx + tip / 3, y, h, under);
            }
        }
        Blade(bx, steel, shade, Color.White * 0.8f, new Color(86, 92, 108));
        if (lit >= 1) return;
        int head = bx + (int)(bw * Math.Clamp(lit, 0, 1));
        Blade(head, new Color(58, 62, 76), new Color(36, 40, 52), new Color(84, 90, 106), new Color(24, 26, 34));
        Flare(head, y);
    }

    /// Text with its letters set apart by `gap` pixels.
    void Spaced(string s, float x, float y, Color c, int scale, int gap, int shown = 99)
    {
        foreach (char ch in s) { if (shown-- <= 0) return; ui.Text(ch.ToString(), x, y, c, scale); x += ui.TW("A", scale) + gap; }
    }

    /// The menu down the left, lettered straight onto the picture; a pennant in your colours unfurls behind the chosen row.
    void Menu(int x, int y, SaveMeta? save)
    {
        bool hasSaves = cachedHasSaves;
        int legCount = cachedLegCount;
        bool[] can = { true, true, cachedCanContinue, hasSaves, legCount > 0, true, true, true };
        if (sel < 0 || !can[sel]) sel = can[2] ? 2 : 0;
        for (; nav != 0; nav -= Math.Sign(nav))
            do sel = (sel + Math.Sign(nav) + Items.Length) % Items.Length; while (!can[sel]);
        int w = U(270), h = U(30), gap = U(5), totalH = Items.Length * (h + gap) - gap;
        int hit = -1;
        for (int i = 0; i < Items.Length; i++)
        {
            var r = new Rectangle(x - U(10) + RowOff(i), y + i * (h + gap), w, h);
            if (can[i] && mouseMoved && !saves.Open && !legends.Open && ui.Hover(r)) sel = i;
            bool hot = sel == i;
            float a = Ui.Anim(0x7171 + i, hot ? 1 : 0, 16);
            Overflow.Box(r);
            if (a > 0.01f) Pennant(r, a);
            var c = !can[i] ? new Color(150, 140, 150) * 0.75f : Color.Lerp(Kit.Parchment, new Color(255, 250, 230), a);
            var at = new Vector2(r.X + U(30) + U(6) * a, r.Y + (h - U(14)) / 2f);
            ui.Text(Items[i], at.X + U(2), at.Y + U(2), Color.Black * 0.7f, 2);
            ui.Text(Items[i], at.X, at.Y, c, 2);
            string note = i == 2 ? (save != null ? $"DAY {save.Day}" : can[2] ? "" : "NO SAVE")
                : i == 4 ? (legCount > 0 ? $"{legCount} SEALED" : "NONE YET") : "";
            if (note != "") ui.TextR(note, r.Right - U(12), r.Y + (h - U(7)) / 2f, i == 4 && can[i] ? Kit.Gilt : Style.Dim * (can[i] ? 1 : 0.78f), 1);
            ui.Block(r);
            if (can[i] && !saves.Open && !legends.Open && ui.Clicked(r)) hit = i;
        }
        mouseMoved = false;
        if (go && can[sel] && !saves.Open && !legends.Open) hit = sel;
        go = false;
        if (hit < 0) return;
        Ui.OnClick?.Invoke();
        switch (hit)
        {
            case 0: storyMode = true; creator.Show(); break;
            case 1: storyMode = false; creator.Show(); break;
            case 2: host.ContinueCampaign(); break;
            case 3: saves.Show(SaveScreen.Use.Load, null); break;
            case 4: legends.Show(); break;
            case 5: quickBattle.Show(); break;
            case 6: host.OpenSettings(); break;
            default: host.Exit(); break;
        }
    }

    /// A swallow-tailed pennant on a gilt-headed staff, rippling, drawn out to `a` of its length behind a menu row.
    void Pennant(Rectangle r, float a)
    {
        var arms = Colours;
        int len = (int)((r.Width + U(10)) * a), step = Math.Max(2, U(3));
        for (int dx = 0; dx < len; dx += step)
        {
            float k = dx / (float)len;
            int wave = (int)(MathF.Sin(time * 5 - dx / (float)U(24)) * U(2.5f) * k), top = r.Y + wave + (int)(U(3) * k), high = r.Height - (int)(U(6) * k);
            float fold = 0.82f + 0.2f * MathF.Cos(time * 5 - dx / (float)U(24));
            int notch = (int)(Math.Max(0, k - 0.84f) / 0.16f * high * 0.8f), half = (high - notch) / 2;
            foreach (int y in new[] { top, top + high - half })
                ui.Rect(new Rectangle(r.X + dx, y, step, half), Kit.Mul(arms.Cloth, fold * 0.85f));
            ui.Rect(new Rectangle(r.X + dx, top, step, U(2)), Kit.Mul(Kit.Gilt, fold));
            ui.Rect(new Rectangle(r.X + dx, top + high - U(2), step, U(2)), Kit.Mul(Kit.Gilt, fold * 0.8f));
        }
        ui.Rect(new Rectangle(r.X - U(4), r.Y - U(5), U(4), r.Height + U(10)), new Color(84, 52, 36));
        ui.Rect(new Rectangle(r.X - U(5), r.Y - U(8), U(6), U(4)), Kit.Gilt);
    }

    /// The last save as the company's card: its arms, the captain, whom he serves, the day, the purse and the men.
    void Company(SaveMeta save, int x, int y)
    {
        var c = ui.Plate(new Rectangle(x - U(10), y, U(296), U(78)), null, Kit.Gilt);
        ui.Shield(new Rectangle(c.X - U(2), c.Y + U(2), U(42), U(50)), save.Banner());
        int tx = c.X + U(50);
        int modeW = ui.TW(save.Mode, 1);
        ui.TextR(save.Mode, c.Right, c.Y + U(2), Style.Dim, 1);
        ui.TextFit(save.Captain, tx, c.Y - U(2), c.Right - tx - modeW - U(8), Kit.Gilt, ui.FitScale(save.Captain, c.Right - tx - modeW - U(8)));
        string loc = save.Place != "" ? $"{save.Place} · {TimeLabel(save.Hour)}" : $"{save.Biome.ToUpperInvariant()} · {TimeLabel(save.Hour)}";
        ui.TextFit(save.Service, tx, c.Y + U(16), c.Right - tx, Style.Dim, 1);
        ui.TextFit(loc, tx, c.Y + U(26), c.Right - tx, Kit.Parchment * 0.76f, 1);
        ui.Rect(new Rectangle(tx, c.Y + U(37), c.Right - tx, Math.Max(1, U(1))), Kit.Gilt * 0.3f);
        int sy = c.Y + U(43);
        ui.Icon("clock", tx, sy, Style.Dim, 1); ui.Text($"DAY {save.Day}", tx + U(12), sy, Style.Text, 1);
        ui.Icon("coin", tx + U(72), sy, Kit.Gilt, 1); ui.Text($"{save.Gold:N0}", tx + U(84), sy, Style.Text, 1);
        ui.Icon("shield", tx + U(144), sy, Style.Dim, 1); ui.Text($"{save.Men} MEN", tx + U(156), sy, Style.Text, 1);
    }

    /// The title as one PNG and the loading screen, part done, as another (IRONFIELD_TITLE_SHOTS), then quit.
    void TitleShot()
    {
        if (++shotFrames == 10) PendingShot = "title";
        if (shotFrames == 12 && Saves.Campaigns().Count > 0) saves.Show(SaveScreen.Use.Load, null);
        if (shotFrames == 18 && saves.Open) PendingShot = "title-load";
        if (shotFrames == 20) saves.Close();
        if (shotFrames == 24) { BeginLoading("A NEW CAMPAIGN"); loadBar = 0.62f; }
        if (shotFrames == 34) PendingShot = "loading";
        if (shotFrames > 36 && PendingShot == null) // the entrance, moment by moment
        {
            int i = (shotFrames - 37) / 2;
            if (i >= IntroShots.Length + MakerShots.Length)
            {
                int v = i - IntroShots.Length - MakerShots.Length;
                if (v >= VigilShots.Length) { host.Exit(); return; }
                introT = IntroEnd; makerT = float.MaxValue;
                StageVigil(VigilShots[v]);
                if ((shotFrames - 37) % 2 == 1) PendingShot = $"title-vigil-{v + 1}";
                return;
            }
            if (i >= IntroShots.Length)
            {
                makerT = MakerShots[i - IntroShots.Length];
                if ((shotFrames - 37) % 2 == 1) PendingShot = $"title-maker-{i - IntroShots.Length + 1}";
                return;
            }
            introT = IntroShots[i];
            if ((shotFrames - 37) % 2 == 1) PendingShot = $"title-intro-{i + 1}";
        }
    }

    void QbShots()
    {
        if (PendingShot != null) return;
        shotFrames++;
        if (shotStep < 0) { quickBattle.C = QuickBattleConfig.FromPreset("OPEN FIELD"); shotStep = 0; shotFrames = 0; }
        if (shotStep == 0 && shotFrames == 4) { PendingShot = "qb-field"; shotStep = 1; shotFrames = 0; }
        else if (shotStep == 1 && shotFrames == 1) quickBattle.C = QuickBattleConfig.FromPreset("TOWN SIEGE");
        else if (shotStep == 1 && shotFrames == 4) { PendingShot = "qb-siege"; shotStep = 2; shotFrames = 0; }
        else if (shotStep == 2 && shotFrames == 1) { quickBattle.C = QuickBattleConfig.FromPreset("ARCANA"); quickBattle.C.Player.Custom = true; }
        else if (shotStep == 2 && shotFrames == 4) { PendingShot = "qb-custom"; shotStep = 3; shotFrames = 0; }
        else if (shotStep == 3 && shotFrames == 1) quickBattle.C = QuickBattleConfig.FromDuel(1, 3);
        else if (shotStep == 3 && shotFrames == 4) { PendingShot = "qb-duel"; shotStep = 4; shotFrames = 0; }
        else if (shotStep >= 4) host.Exit();
    }

    /// The creator's steps one by one as PNGs (IRONFIELD_CREATOR_SHOTS), with a made-up captain, then quit.
    void Shots()
    {
        if (PendingShot != null) return;
        shotFrames++;
        if (shotStep < 0) { creator.M.Name = "ALDRIC THE GREY"; creator.M.Company = "THE LANTERN COMPANY"; creator.M.Realm = int.TryParse(Environment.GetEnvironmentVariable("IRONFIELD_CREATOR_REALM"), out int realm) ? realm : 1; creator.TakeHomeland(); shotStep = 0; shotFrames = 0; }
        if (shotStep >= CreatorScreen.Steps.Length) { host.Exit(); return; }
        if (shotFrames == 1) creator.Go(shotStep);  // show the step, let it settle, then take it
        if (shotFrames < 12) return;
        PendingShot = $"creator-{shotStep + 1}-{CreatorScreen.Steps[shotStep].ToLowerInvariant().Replace(' ', '-')}";
        shotStep++;
        shotFrames = 0;
    }
}
