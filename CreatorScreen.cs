using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Ironfield;

/// The character creator, opened by NEW CAMPAIGN on the title screen: six steps (homeland, birth, past, arms, likeness,
/// the oath) beside a living portrait of the captain and a ledger of what the choices give. Every number on it comes
/// from `Origins.Preview`, the same call the new campaign makes, so the ledger never lies.
sealed class CreatorScreen
{
    readonly Ui ui;
    readonly Action<CaptainMaking> begin;
    readonly Random dice = new();
    public bool Open;
    public CaptainMaking M = new();
    public int Step;
    public static readonly string[] Steps = { "HOMELAND", "BIRTH", "PAST", "ARMS", "LIKENESS", "BANNER", "THE OATH" };
    /// Which text field takes the keyboard: 0 none, 1 the captain's name, 2 the company's.
    int typing;
    bool helm = true;
    float time, stepAt, scrollAt;
    string scrollKey = "";
    // The preview captain, rebuilt only when the making changes.
    string previewKey = "";
    CaptainState preview = new();
    UnitType look = UnitType.Captain;

    static readonly string[] CutNames = { "SHORT", "LONG", "TIED", "CROPPED", "BALD", "WAR MANE", "BRAIDS" };
    static readonly string[] BeardNames = { "NONE", "FULL", "MOUSTACHE", "FORKED", "BRAIDED" };
    static readonly string[] BrowNames = { "FINE", "PLAIN", "HEAVY" };
    static readonly string[] NoseNames = { "SHORT", "PLAIN", "LONG" };
    static readonly string[] JawNames = { "BROAD", "PLAIN", "NARROW" };
    static readonly string[] ScarNames = { "NONE", "BROW", "CHEEK" };
    static readonly string[] EyeNames = { "BLUE", "BROWN", "GREEN", "DARK" };
    /// The charges you may bear on your banner (every one but the plain field).
    static readonly Emblem[] Charges = Enum.GetValues<Emblem>().Where(e => e != Emblem.None).ToArray();
    static readonly string[] SkinNames = { "FAIR", "OLIVE", "TAWNY", "DARK" };
    static readonly string[] HairNames = { "BLACK", "BROWN", "CHESTNUT", "FLAXEN", "RED", "GREY" };
    // The living captain in the well (null: the still portrait), the well's size last frame, and the choices last seen.
    readonly CreatorStage? stage;
    Rectangle well;
    string choiceKey = "";
    bool dragging, mouseDown;
    int dragX;
    float lastDt = 1 / 60f;

    public CreatorScreen(Ui ui, Action<CaptainMaking> begin, CreatorStage? stage = null) { this.ui = ui; this.begin = begin; this.stage = stage; }

    /// What the captain does on this step: stands for the homeland, marches out, acts out the past, shows the road,
    /// turns its face to you, stands ready for the oath.
    CreatorStage.Act Act => Step switch
    {
        1 => CreatorStage.Act.March,
        2 => ActOf(M.Past),
        3 => ActOf(M.Road),
        4 => CreatorStage.Act.Turn,
        _ => CreatorStage.Act.Stand,
    };
    static CreatorStage.Act ActOf(string id) => Enum.TryParse<CreatorStage.Act>(Origins.Find(id)?.Act, true, out var a) ? a : CreatorStage.Act.Stand;

    /// Draw the living captain into its texture; called before the frame's sprites begin (a render target cannot change
    /// in the middle of them). Uses the well's size from the last frame.
    public void Prepare(float dt)
    {
        lastDt = dt;
        if (!Open || stage == null || well.Width <= 0) return;
        Refresh();
        stage.Arms = Arms;
        stage.Render(well.Width, well.Height, preview, !helm, Act, dt, Palette);
    }

    /// Open on a fresh, randomly named captain of the first realm.
    public void Show()
    {
        Open = true;
        Step = 0;
        typing = 0;
        M = new CaptainMaking();
        (autoName, autoCompany, autoFace, autoDesign) = ("", "", "", null);
        TakeHomeland();
        stepAt = time;
        dragging = false;
        stage?.ResetYaw(instant: true);
    }

    // What the creator rolled itself, so a change of homeland re-rolls only what the player has not made their own.
    string autoName = "", autoCompany = "", autoFace = "";
    BannerDesign? autoDesign;
    string Features => $"{M.Skin}|{M.Hair}|{M.Eye}|{M.Cut}|{M.Beard}|{M.Brow}|{M.Nose}|{M.Jaw}|{M.Scar}|{M.Height:0.00}|{M.Breadth:0.00}|{M.Heft:0.00}";

    /// Born somewhere else: the birth, past and road become that people's, and what was rolled for the last one is rolled again.
    public void TakeHomeland()
    {
        if (Origins.Find(M.Birth)?.People != Culture) M.Birth = Origins.BirthsOf(Culture)[0].Id;
        if (Origins.Find(M.Past)?.People != Culture) M.Past = Origins.PastsOf(Culture)[0].Id;
        if (Origins.Find(M.Road)?.People != Culture) M.Road = Origins.RoadsOf(Culture)[0].Id;
        if (M.Name == autoName) M.Name = autoName = RandomName();
        if (M.Company == autoCompany || M.Company == "") M.Company = autoCompany = RandomCompany();
        if (autoFace == "" || Features == autoFace) { RandomFace(); autoFace = Features; }
        if (M.Design == null || ReferenceEquals(M.Design, autoDesign)) M.Design = autoDesign = BannerPresets.Draw(dice.Next(), dice.Next(2) == 0, Culture);
    }

    int U(float v) => ui.U(v);
    string Culture => Factions.All[Math.Clamp(M.Realm, 0, Factions.All.Count - 1)].Culture;
    int Palette => Origins.Free(M) ? 2 : Factions.All[Math.Clamp(M.Realm, 0, Factions.All.Count - 1)].Palette;

    string RandomName()
    {
        var n = Names.Get();
        var firsts = n.LordsOf(Culture);
        string first = firsts.Count > 0 ? firsts[dice.Next(firsts.Count)] : "Aldric";
        return (dice.Next(3) == 0 || n.Epithets.Count == 0 ? first : first + " " + n.Epithets[dice.Next(n.Epithets.Count)]).ToUpperInvariant();
    }

    string RandomCompany() => Origins.People(Culture).Companies is { Count: > 0 } names ? names[dice.Next(names.Count)] : "THE FREE COMPANY";

    /// Every choice drawn at random (the dice button); the name and company too.
    void Randomise()
    {
        M.Realm = dice.Next(Factions.All.Count);
        var (births, pasts, roads) = (Origins.BirthsOf(Culture), Origins.PastsOf(Culture), Origins.RoadsOf(Culture));
        M.Birth = births[dice.Next(births.Count)].Id;
        M.Past = pasts[dice.Next(pasts.Count)].Id;
        M.Road = roads[dice.Next(roads.Count)].Id;
        RandomFace();
        M.Arms = (int)Charges[dice.Next(Charges.Length)];
        M.BannerField = dice.Next(Style.BannerFields.Length);
        M.BannerTrim = dice.Next(Style.BannerTrims.Length);
        M.BannerDivision = dice.Next(Style.BannerDivisions.Length);
        M.BannerField2 = M.BannerDivision > 0 ? (M.BannerField + 1 + dice.Next(Style.BannerFields.Length - 1)) % Style.BannerFields.Length : -1;
        M.BannerBorder = dice.Next(Style.BannerBorders.Length);
        M.BannerCut = dice.Next(Style.BannerCuts.Length);
        M.Design = BannerPresets.Draw(dice.Next(), dice.Next(2) == 0, Culture);
        M.Name = RandomName();
        M.Company = RandomCompany();
    }

    /// A new face at random: your people's colouring, hair and beards, and any features.
    void RandomFace()
    {
        var folk = Origins.People(Culture);
        int Of(int[] from) => from[dice.Next(from.Length)];
        (M.Skin, M.Hair, M.Eye) = (Of(folk.Skins), Of(folk.Hairs), dice.Next(EyeNames.Length));
        (M.Cut, M.Beard) = (Of(folk.Cuts), Of(folk.Beards));
        (M.Brow, M.Nose, M.Jaw) = (dice.Next(3), dice.Next(3), dice.Next(3));
        M.Scar = dice.Next(3) == 0 ? 1 + dice.Next(2) : 0;
        float Near() => Math.Clamp(0.5f + ((float)dice.NextDouble() + (float)dice.NextDouble() - 1f) * 0.6f, 0, 1); // most near their people's average
        (M.Height, M.Breadth, M.Heft) = (Near(), Near(), Near());
    }

    public void Go(int step)
    {
        if (step == Step) return;
        Step = Math.Clamp(step, 0, Steps.Length - 1);
        typing = 0;
        stepAt = time;
        dragging = false;
        stage?.ResetYaw();
        helm = Step != 4; // the likeness step shows the face bare
        AudioEngine.Current?.Play(Cue.ScrollUnroll, 0.65f);
    }

    public string CurrentCulture => Culture;

    void Refresh()
    {
        string choices = $"{M.Realm}|{M.FreeStart}|{M.Birth}|{M.Past}|{M.Road}|{M.Visage}|{M.Cut}|{M.Beard}|{M.Eye}|{M.Brow}|{M.Nose}|{M.Jaw}|{M.Scar}|{M.Arms}|{M.Design?.Number}|{M.BannerField}|{M.BannerTrim}|{M.BannerDivision}|{M.BannerField2}|{M.BannerBorder}|{M.BannerCut}";
        if (choices != choiceKey)
        {
            if (choiceKey != "")
                AudioEngine.Current?.Play(Step == 3 ? Cue.EquipBlade : Cue.Page, 0.50f);
            choiceKey = choices;
        }
        string key = $"{choices}|{helm}|{M.Height:0.000}|{M.Breadth:0.000}|{M.Heft:0.000}"; // the body moves the preview without a page turn
        if (key == previewKey) return;
        previewKey = key;
        preview = Origins.Preview(M);
        var t = Rules.CaptainType(preview);
        if (!helm) t.Look = t.Look with { Head = "none", Plume = false };
        look = t;
    }

    /// Keys and typing: Escape steps back (or closes), Enter steps on; a focused field takes the letters.
    void Keys(KeyboardState kb, KeyboardState pkb)
    {
        bool Pressed(Keys k) => kb.IsKeyDown(k) && !pkb.IsKeyDown(k);
        if (typing != 0)
        {
            string text = typing == 1 ? M.Name : M.Company;
            int field = typing;
            while (Ui.Typed.Count > 0)
            {
                char ch = Ui.Typed.Dequeue();
                if (ch == '\b') { if (text.Length > 0) text = text[..^1]; }
                else if (ch is '\r' or '\n' or (char)27) typing = 0;
                else if (text.Length < 24 && (char.IsLetterOrDigit(ch) || ch is ' ' or '\'' or '-')) text += char.ToUpperInvariant(ch);
            }
            if (field == 1) M.Name = text; else M.Company = text;
            if (Pressed(Microsoft.Xna.Framework.Input.Keys.Escape)) typing = 0;
            return;
        }
        Ui.Typed.Clear();
        if (Pressed(Microsoft.Xna.Framework.Input.Keys.Escape)) { if (Step == 0) Open = false; else Go(Step - 1); }
        else if (Pressed(Microsoft.Xna.Framework.Input.Keys.Enter)) { if (Step < Steps.Length - 1) Go(Step + 1); else Begin(); }
        else if (Pressed(Microsoft.Xna.Framework.Input.Keys.Right)) Go(Step + 1);
        else if (Pressed(Microsoft.Xna.Framework.Input.Keys.Left)) Go(Step - 1);
        if (stage != null)
        {
            if (kb.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.Q)) stage.Spin(2.4f * lastDt);
            if (kb.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.E)) stage.Spin(-2.4f * lastDt);
        }
    }

    void Begin()
    {
        if (M.Name.Trim() == "") { Go(4); typing = 1; return; }
        Open = false;
        AudioEngine.Current?.Play(Cue.WaxSeal, 0.85f);
        M.Design ??= Style.Sides[Palette].Design; // an untouched banner is the homeland's
        begin(M);
    }

    public void Draw(KeyboardState kb, KeyboardState pkb, float now)
    {
        time = now;
        Keys(kb, pkb);
        Refresh();
        DrawScreen();
    }

    void DrawScreen()
    {
        ui.Dim(0.55f);

        int margin = U(16), top = U(16);
        // Title and the steps along the top.
        ui.Ribbon(ui.W / 2, top, "RAISE YOUR CAPTAIN", Kit.Gilt, 2);
        var tabs = new Rectangle(margin + U(40), top + U(40), ui.W - 2 * margin - U(80), U(20));
        var labels = Steps.Select((s, i) => $"{i + 1}  {s}").ToArray();
        int hit = ui.Tabs(tabs, labels, Step);
        if (hit >= 0) Go(hit);

        int bodyY = tabs.Bottom + U(14), footH = U(34), bodyH = ui.H - bodyY - footH - U(18);
        int avail = ui.W - 2 * margin - 2 * U(10);
        int leftW = (int)(avail * 0.27f), rightW = (int)(avail * 0.24f), midW = avail - leftW - rightW;
        var left = new Rectangle(margin, bodyY, leftW, bodyH);
        var mid = new Rectangle(left.Right + U(10), bodyY, midW, bodyH);
        var right = new Rectangle(mid.Right + U(10), bodyY, rightW, bodyH);

        if (Step == 5) mid = new Rectangle(margin, bodyY, ui.W - 2 * margin, bodyH); // the workshop takes the whole floor
        else { Likeness(left); Ledger(right); }
        // The middle plate slides in a little each time the step changes.
        float t = Ui.Instant ? 1 : Ease.Out(Math.Clamp((time - stepAt) / 0.25f, 0, 1));
        var m = new Rectangle(mid.X + (int)((1 - t) * U(24)), mid.Y, mid.Width, mid.Height);
        var inner = ui.Plate(m, Steps[Step], Kit.Gilt);
        switch (Step)
        {
            case 0: Homeland(inner); break;
            case 1: Choices(inner, Origins.BirthsOf(Culture), M.Birth, id => M.Birth = id, Origins.People(Culture).Birth); break;
            case 2: Choices(inner, Origins.PastsOf(Culture), M.Past, id => M.Past = id, Origins.People(Culture).Past); break;
            case 3: Choices(inner, Origins.RoadsOf(Culture), M.Road, id => M.Road = id, Origins.People(Culture).Road); break;
            case 4: Face(inner); break;
            case 5: BannerStep(inner); break;
            default: Oath(inner); break;
        }
        Footer(new Rectangle(margin, ui.H - footH - U(12), ui.W - 2 * margin, footH));
        foreach (var tip in late) tip(); // tooltips last
        late.Clear();
        hoverCard?.Invoke();
    }

    // ---------- the portrait ----------

    /// The captain as they stand now: a dusk well with their banner behind, the portrait breathing, name and origin beneath.
    void Likeness(Rectangle r)
    {
        var inner = ui.Plate(r, null, Kit.Gilt);
        var def = Factions.All[M.Realm];
        var arms = Arms;
        int wellH = Math.Max(U(150), Math.Min(Math.Min((int)(inner.Height * 0.7f), U(440)), inner.Height - U(150))); // what lies beneath (face, chips, company) needs about 150
        var well = new Rectangle(inner.X, inner.Y, inner.Width, wellH);
        ui.VGrad(well, Kit.Mul(arms.Cloth, 0.45f), new Color(16, 12, 14), 2);
        ui.Stars(new Rectangle(well.X, well.Y, well.Width, well.Height / 2), time, 24);
        ui.Banner(well.Right - U(34), well.Y + U(10), U(34), U(96), arms, time * 1.4f);
        ui.Hills(well, well.Bottom - U(30), U(10), 2.3f + M.Realm, new Color(40, 30, 34));
        ui.Hills(well, well.Bottom - U(14), U(6), 5.1f, new Color(22, 18, 20));
        // Embers drifting up through the well.
        for (int i = 0; i < 10; i++)
        {
            float life = 4 + i % 3, f = ((time + i * 0.83f) % life) / life;
            var p = new Vector2(well.X + well.Width * ((i * 0.618f) % 1) + MathF.Sin(f * 5 + i) * U(6), well.Bottom - well.Height * 0.8f * f);
            ui.Disc(p, Math.Max(1, U(1.5f)), Color.Lerp(new Color(255, 200, 120), Kit.Ember, f) * (1 - f) * 0.7f);
        }
        if (stage?.Texture is { } tex && this.well.Size == well.Size)
        {
            // The living captain: a soft shadow at their feet, then the puppet drawn into the stage's texture.
            var f = stage.Feet + well.Location.ToVector2();
            for (int i = 0; i < 6; i++)
            {
                float t = i / 6f, hw = stage.ShadowW * 0.5f * MathF.Sqrt(1 - t * t);
                ui.Rect(new Rectangle((int)(f.X - hw), (int)(f.Y - U(3) + i * U(1)), (int)(hw * 2), U(1)), Color.Black * 0.22f);
                ui.Rect(new Rectangle((int)(f.X - hw), (int)(f.Y - U(3) - i * U(1)), (int)(hw * 2), U(1)), Color.Black * 0.12f);
            }
            ui.Sb.Draw(tex, well, Color.White);
        }
        else
        {
            int k = Math.Max(1, (int)(well.Height / (1.75f / Art.Px)));
            int breathe = Ui.Instant ? 0 : (int)MathF.Round(MathF.Sin(time * 1.6f) * U(1));
            ui.Portrait(look, new Rectangle(well.X, well.Y + U(4) + breathe, well.Width, well.Height - U(4)), k, 2.3f, palette: Palette);
        }
        this.well = well;
        ui.Frame(well, Color.Black * 0.6f, U(1));
        ui.Shield(new Rectangle(well.X + U(6), well.Bottom - U(46), U(32), U(40)), arms);
        if (stage != null)
        {
            int bw = U(18), bh = U(18), pad = U(6);
            var rightBtn = new Rectangle(well.Right - pad - bw, well.Bottom - pad - bh, bw, bh);
            var leftBtn = new Rectangle(rightBtn.X - U(4) - bw, rightBtn.Y, bw, bh);
            bool onBtn = leftBtn.Contains(ui.Mouse) || rightBtn.Contains(ui.Mouse);
            if (ui.Button(leftBtn, "<")) stage.TurnBy(MathHelper.PiOver4);
            if (ui.Button(rightBtn, ">")) stage.TurnBy(-MathHelper.PiOver4);
            var ms = Inp.Mouse();
            bool down = ms.LeftButton == ButtonState.Pressed;
            if (down && !mouseDown && well.Contains(ms.Position) && !onBtn) { dragging = true; dragX = ms.X; }
            if (!down) dragging = false;
            if (dragging)
            {
                int dx = ms.X - dragX;
                if (dx != 0) { stage.Spin(-dx * (MathHelper.TwoPi / Math.Max(120, well.Width))); dragX = ms.X; }
            }
            mouseDown = down;
        }

        // The painted face beside the name, as lords will see it.
        int y = well.Bottom + U(10), fw = U(48), fh = U(60);
        var medal = new Rectangle(inner.X, y, fw, fh);
        ui.Face(PortraitPainter.Of(M), medal);
        ui.Frame(Kit.Inset(medal, -U(1)), Kit.Gilt * 0.8f, U(1));
        int tx = medal.Right + U(8), tw = inner.Right - tx;
        string name = M.Name.Trim() == "" ? "NAMELESS" : M.Name;
        int sc = ui.FitScale(name, tw);
        ui.TextFit(name, tx, y, tw, M.Name.Trim() == "" ? Style.Dim : Style.Text, sc); y += U(sc == 2 ? 20 : 12);
        var birth = Origins.Find(M.Birth); var past = Origins.Find(M.Past);
        ui.TextFit($"{(birth?.Name ?? "").ToUpperInvariant()}", tx, y, tw, Kit.Gilt, 1); y += U(10);
        ui.TextFit($"ONCE A {(past?.Name ?? "").ToUpperInvariant()}", tx, y, tw, Kit.Gilt, 1); y += U(14);
        y = Math.Max(y, medal.Bottom + U(6));
        int cx = inner.X;
        cx += ui.Chip(cx, y, $"AGE {Origins.Age(M)}", Style.Dim, "clock") + U(4);
        ui.Chip(cx, y, Origins.Free(M) ? "FREE COMPANY" : $"BORN OF {def.Name.ToUpperInvariant()}", Origins.Free(M) ? Style.Warn : arms.Ui, "flag");
        y += U(18);
        cx = inner.X;
        cx += ui.Chip(cx, y, $"{Kit.N((int)Gold)} CROWNS", Kit.Gilt, "coin") + U(4);
        cx += ui.Chip(cx, y, $"{Renown:0} RENOWN", Kit.Gilt, "star") + U(4);
        if (cx + U(60) < inner.Right) ui.Chip(cx, y, $"{Men} MEN", Style.Text, "shield");
        else ui.Chip(inner.X, y + U(16), $"{Men} MEN", Style.Text, "shield");
        y += U(34);
        if (y + U(12) < inner.Bottom) ui.TextFit(M.Company.Trim() == "" ? "YOUR COMPANY" : M.Company, inner.X, y, inner.Width, Style.Dim, 1);
    }

    float Gold => MathF.Max(0, Balance.Get().StartGold + Origins.Sum(M, "gold"));
    float Renown => MathF.Max(0, Balance.Get().StartRenown + Origins.Sum(M, "renown"));
    int Men => Origins.Men(M).Where(x => x.Troop != "brevon_fyrd").Sum(x => x.Men);

    // ---------- the ledger ----------

    /// Skills as bars (the usual start dim, what your choices add in gilt), then perks and the kit you carry.
    void Ledger(Rectangle r)
    {
        hoverCard = null;
        LedgerBody(r);
    }

    readonly List<Action> late = new();

    /// A tooltip at the mouse, wrapped to a sensible width and kept on the screen; drawn after everything else so no panel paints over it.
    void Tip(string title, params string[] text)
    {
        int mx = ui.Mouse.X, my = ui.Mouse.Y;
        late.Add(() =>
        {
            var lines = text.SelectMany(t => ui.Wrap(t, U(190))).ToArray();
            int w = Math.Max(ui.TW(title, 1), lines.Select(l => ui.TW(l, 1)).DefaultIfEmpty(0).Max()) + U(16);
            int x = Math.Clamp(mx + U(12), w / 2 + U(4), ui.W - w / 2 - U(4));
            ui.Tooltip(x, Math.Max(my, U(22 + 11 * lines.Length)), title, lines);
        });
    }

    Action? hoverCard;

    /// A hover card: a sprite or a troop's portrait beside a title and a line, drawn after the ledger.
    void Card(string title, string line, string? key, Color? tint, UnitType? troop)
    {
        int mx = ui.Mouse.X, my = ui.Mouse.Y;
        hoverCard = () =>
        {
            if (Ui.Since(System.HashCode.Combine(title, 0x7e)) < 0.25f) return;
            int sz = U(48), pad = U(8);
            var lines = ui.Wrap(line, U(140));
            int tw = Math.Max(ui.TW(title, 1), lines.Select(l => ui.TW(l, 1)).DefaultIfEmpty(0).Max());
            var box = new Rectangle(0, 0, sz + pad * 3 + tw, Math.Max(sz, U(14) + lines.Count * U(11)) + pad * 2);
            box.X = Math.Max(U(4), mx - box.Width - U(12)); box.Y = Math.Clamp(my - box.Height / 2, U(4), Math.Max(U(4), ui.H - box.Height - U(4)));
            ui.Rect(new Rectangle(box.X + U(2), box.Y + U(3), box.Width, box.Height), Color.Black * 0.4f);
            ui.Rect(box, new Color(10, 10, 14) * 0.95f);
            ui.Frame(box, Kit.Gilt * 0.8f, U(1));
            var cell = new Rectangle(box.X + pad, box.Y + pad, sz, sz);
            ui.VGrad(cell, new Color(34, 30, 30), new Color(16, 14, 16), 2);
            ui.Frame(cell, new Color(124, 104, 53), U(1));
            if (troop != null) ui.Portrait(troop, Kit.Inset(cell, U(2)), 0, 2.3f);
            else if (key != null) ui.Sprite(key, Kit.Inset(cell, U(4)), tint);
            ui.Text(title, cell.Right + pad, box.Y + pad, Kit.Gilt, 1);
            for (int i = 0; i < lines.Count; i++) ui.Text(lines[i], cell.Right + pad, box.Y + pad + U(14) + i * U(11), Style.Dim, 1);
        };
    }

    void LedgerBody(Rectangle r)
    {
        var inner = ui.Plate(r, "LEDGER", Kit.Rivet);
        var plain = new CaptainState();
        Campaign.StartingSkills(plain);
        int y = inner.Y;
        int rowH = Math.Clamp((int)(inner.Height * 0.46f) / Math.Max(1, Skills.All.Count), U(13), U(24));
        foreach (var s in Skills.All)
        {
            float was = Skills.Level(plain, s.Id), now = Skills.Level(preview, s.Id);
            ui.Text(s.Name.ToUpperInvariant(), inner.X, y, now > was ? Style.Text : Style.Dim, 1);
            ui.TextR($"{now:0}", inner.Right, y, now > was ? Kit.Gilt : Style.Dim, 1);
            var bar = new Rectangle(inner.X, y + U(9), inner.Width, U(3));
            ui.Rect(bar, Color.Black * 0.6f);
            const float span = 50; // the bars read to 50: no starting captain comes near 100
            int wasW = (int)(bar.Width * MathF.Min(1, was / span));
            float shown = Ui.Anim(Ui.Key(bar, s.Id.Length), now, 10);
            int nowW = (int)(bar.Width * MathF.Min(1, shown / span));
            ui.Rect(new Rectangle(bar.X, bar.Y, nowW, bar.Height), Kit.Gilt);
            ui.Rect(new Rectangle(bar.X, bar.Y, Math.Min(wasW, nowW), bar.Height), Kit.Mul(Kit.Rivet, 1.1f));
            if (ui.Hover(new Rectangle(inner.X, y, inner.Width, rowH)))
                Tip(s.Name.ToUpperInvariant(), s.Governs + ".", "RISES WITH: " + s.Rises + ".");
            y += rowH;
        }
        y += U(6);
        ui.Divider(inner.X, y, inner.Width, Kit.Gilt * 0.6f); y += U(10);
        ui.Text("PERKS", inner.X, y, Kit.Gilt, 1); y += U(14);
        foreach (var id in Origins.Perks(M))
            if (Skills.Perk(id) is PerkDef p && y + U(14) < inner.Bottom)
            {
                ui.Chip(inner.X, y, p.Name.ToUpperInvariant(), Kit.Gilt, "up");
                if (ui.Hover(new Rectangle(inner.X, y, inner.Width, U(13)))) Tip(p.Name.ToUpperInvariant(), p.Text);
                y += U(16);
            }
        void Section() { y += U(4); ui.Divider(inner.X, y, inner.Width, Kit.Gilt * 0.45f); y += U(12); }
        var boons = Origins.Boons(M).ToList();
        if (boons.Count > 0 && y + U(40) < inner.Bottom)
        {
            Section();
            ui.Text("BOONS", inner.X, y, Kit.Gilt, 1); ui.TextR("ON THE MAP", inner.Right, y, Style.Dim, 1); y += U(14);
            foreach (var (fx, days) in boons)
            {
                if (y + U(14) > inner.Bottom) break;
                var row = new Rectangle(inner.X, y, inner.Width, U(13));
                ui.Rect(row, Color.Black * (ui.Hover(row) ? 0.45f : 0.25f));
                ui.Rect(new Rectangle(row.X, row.Y, U(2), row.Height), days <= 0 ? Kit.Gilt : Kit.Rivet);
                ui.Icon(fx.Icon, row.X + U(5), row.Y + U(3), days <= 0 ? Kit.Gilt : new Color(178, 188, 203), 1);
                string span = Origins.BoonSpan(days);
                ui.TextFit(fx.Name.ToUpperInvariant(), row.X + U(16), row.Y + U(3), row.Width - U(22) - ui.TW(span, 1), Style.Text, 1);
                ui.TextR(span, row.Right - U(4), row.Y + U(3), days <= 0 ? Kit.Gilt : Style.Dim, 1);
                if (ui.Hover(row)) Tip(fx.Name.ToUpperInvariant(), fx.Line.ToUpperInvariant() + (days <= 0 ? " LASTS THE WHOLE CAMPAIGN." : $" FOR THE FIRST {days:0} DAYS."));
                y += U(16);
            }
        }
        if (y + U(30) > inner.Bottom) return;
        Section();
        ui.Text("KIT", inner.X, y, Kit.Gilt, 1); y += U(14);
        var kit = preview.Kit;
        foreach (var (slot, id) in new[] { ("HAND", kit.Weapon), ("SIDE", kit.Side), ("SHIELD", Gear.Get(kit.Weapon).TwoHanded && !Gear.Get(kit.Weapon).Slings(kit.Shield) ? "" : kit.Shield), ("BODY", kit.Body), ("HELM", kit.Helm), ("HORSE", kit.Horse) })
        {
            if (id == "" || y + U(10) > inner.Bottom) continue;
            ui.Text(slot, inner.X, y, Style.Dim, 1);
            ui.TextFit(Gear.Get(id).Name.ToUpperInvariant(), inner.X + U(50), y, inner.Width - U(50), Style.Text, 1);
            if (ui.Hover(new Rectangle(inner.X, y, inner.Width, U(10))))
            {
                var g = Gear.Get(id);
                int pal = Origins.Free(M) ? 2 : Factions.All[M.Realm].Palette;
                string[] tries = slot == "SHIELD" ? new[] { $"shield.{g.Look}/{pal}" } : slot == "BODY" ? new[] { $"torso.{g.Look}.f/{pal}", $"torso.{g.Look}.f/0" } : slot == "HELM" ? new[] { $"helm.{g.Look}.f/{pal}", $"helm.{g.Look}.f/0" } : slot == "HORSE" ? new[] { "hhead/n" } : new[] { g.Look + "/0" };
                string? key = tries.FirstOrDefault(k => ui.HasSprite(k));
                Card(g.Name.ToUpperInvariant(), g.Text.ToUpperInvariant(), key, slot == "HORSE" ? new Color(Style.Coats[0]) : null, null);
            }
            y += U(10);
        }
        if (y + U(40) > inner.Bottom) return;
        Section();
        ui.Text("COMPANY", inner.X, y, Kit.Gilt, 1); y += U(14);
        var muster = Muster();
        if (muster.Count == 0)
            ui.TextFit("NONE YET - RECRUIT IN YOUR HOMELAND", inner.X, y, inner.Width, Style.Dim, 1);
        foreach (var (troop, men) in muster)
        {
            if (y + U(10) > inner.Bottom) break;
            ui.TextR($"{men}", inner.X + U(26), y, Style.Text, 1);
            ui.TextFit(Troops.Get(troop).Name.ToUpperInvariant(), inner.X + U(34), y, inner.Width - U(34), Style.Dim, 1);
            if (ui.Hover(new Rectangle(inner.X, y, inner.Width, U(10)))) { var t = Troops.Get(troop); Card(t.Name.ToUpperInvariant(), $"TIER {t.Tier} {t.Class}. HP {t.MaxHp:0}, DAMAGE {t.Damage:0}, ARMOUR {t.Armor:0}.".ToUpperInvariant(), null, null, t); }
            y += U(10);
        }
    }

    /// The men you start with, by troop: only the followers your birth and past bring (PF1: no default levies).
    List<(string Troop, int Men)> Muster()
    {
        return Origins.Men(M).Where(x => x.Troop != "brevon_fyrd")
            .GroupBy(x => x.Troop)
            .Select(g => (g.Key, g.Sum(x => x.Men)))
            .Where(x => x.Item2 > 0)
            .ToList();
    }

    // ---------- the steps ----------

    /// Seven realms down the left; the one under the mouse (or chosen) drawn large on the right: shield, people, how they fight.
    void Homeland(Rectangle r)
    {
        ui.Text("WHERE WERE YOU BORN?", r.X, r.Y, Style.Dim, 1);
        int listW = (int)(r.Width * 0.46f), y = r.Y + U(14);
        int rowH = Math.Min(U(54), (r.Height - U(14)) / Math.Max(1, Factions.All.Count));
        int show = M.Realm;
        for (int f = 0; f < Factions.All.Count; f++)
        {
            var def = Factions.All[f];
            var row = new Rectangle(r.X, y, listW, rowH - U(4));
            if (ui.Hover(row)) show = f;
            if (ui.Button(row, "", active: f == M.Realm && !M.FreeStart)) { M.Realm = f; M.FreeStart = false; TakeHomeland(); }
            int sh = Math.Min(row.Height - U(8), U(30));
            ui.Shield(new Rectangle(row.X + U(8), row.Center.Y - sh / 2, sh * 5 / 6, sh), Style.Sides[def.Palette]);
            int tx = row.X + U(16) + sh;
            bool on = f == M.Realm && !M.FreeStart;
            if (Factions.Culture(def.Culture) is { } cul && row.Height >= U(30))
            {
                var style = ui.Wrap(cul.Text.ToUpperInvariant(), row.Right - tx - U(6)).Take(row.Height >= U(36) ? 2 : 1).ToList();
                int ny = row.Center.Y - U(7 + 10 * style.Count) / 2 - U(2);
                ui.TextFit(def.Name.ToUpperInvariant(), tx, ny, row.Right - tx - U(6), on ? new Color(255, 246, 222) : Style.Text, 1);
                for (int i = 0; i < style.Count; i++) ui.TextFit(style[i], tx, ny + U(12 + 10 * i), row.Right - tx - U(6), on ? Kit.Parchment : Style.Dim, 1);
            }
            else ui.TextFit(def.Name.ToUpperInvariant(), tx, row.Y + (row.Height - U(7)) / 2, row.Right - tx - U(6), on ? new Color(255, 246, 222) : Style.Text, 1);
            y += rowH;
        }
        var d = Factions.All[show];
        var pane = new Rectangle(r.X + listW + U(12), r.Y + U(14), r.Width - listW - U(12), r.Height - U(14));
        ui.Rect(pane, Color.Black * 0.25f);
        ui.Frame(pane, Kit.Rivet * 0.5f, U(1));
        int bw = Math.Min(U(70), pane.Width / 3);
        ui.Banner(pane.Center.X, pane.Y + U(10), bw, (int)(bw * 1.9f), Style.Sides[d.Palette], time * 1.3f);
        int py = pane.Y + U(20) + (int)(bw * 1.9f);
        ui.TextFitC(d.Name.ToUpperInvariant(), pane.Center.X, py, pane.Width - U(12), Kit.Gilt, ui.FitScale(d.Name.ToUpperInvariant(), pane.Width - U(12))); py += U(22);
        var culture = Factions.Culture(d.Culture);
        if (culture != null)
        {
            ui.TextFitC($"{culture.Name.ToUpperInvariant()} PEOPLE", pane.Center.X, py, pane.Width - U(12), Style.Text, 1); py += U(14);
            foreach (var line in ui.Wrap(culture.Text.ToUpperInvariant(), pane.Width - U(20)))
            { ui.TextC(line, pane.Center.X, py, Style.Dim, 1); py += U(10); }
            py += U(4);
            foreach (var line in ui.Wrap(culture.Flavour.ToUpperInvariant() + ".", pane.Width - U(20)))
            { ui.TextC(line, pane.Center.X, py, Kit.Parchment * 0.8f, 1); py += U(10); }
        }
        py += U(8);
        foreach (var line in ui.Wrap("YOUR HOMELAND: YOU START AT ITS CAPITAL, SWORN TO NO ONE. ITS LORDS AND VILLAGES FAVOUR YOU.", pane.Width - U(20)))
        { ui.TextC(line, pane.Center.X, py, Style.Dim, 1); py += U(10); }
        py += U(8);
        // Its soldiers at their prime: foot, bow and horse.
        string[] roles = { "infantry", "archers", "horse" };
        var ties = Factions.Relations.Where(x => x.A == d.Name || x.B == d.Name).OrderByDescending(x => x.War).ToList();
        int ps = Math.Min((pane.Width - U(40)) / 3, U(82));
        int availH = pane.Bottom - py - U(24) - (ties.Count == 0 ? U(20) : U(26) + ties.Count * U(10));
        if (availH < ps) ps = Math.Max(U(48), availH);
        if (ps < U(30)) return;
        float pk = ps / (float)U(44) * ui.S;
        int px = pane.Center.X - (3 * ps + 2 * U(10)) / 2;
        for (int k = 0; k < 3; k++)
        {
            var pr = new Rectangle(px + k * (ps + U(10)), py, ps, ps);
            var troop = Troops.Get(Factions.Line(show, roles[k], 4));
            ui.VGrad(pr, Kit.Mul(Style.Sides[d.Palette].Cloth, 0.5f), Kit.IronDark, 2);
            ui.Portrait(troop, pr, pk, palette: d.Palette);
            ui.Frame(pr, Color.Black * 0.6f, U(1));
            ui.TextFitC(troop.Name.ToUpperInvariant(), pr.Center.X, pr.Bottom + U(5), ps + U(4), Style.Dim, 1);
        }
        // Its wars and truces: what you inherit by starting here.
        int ty = py + ps + U(20), tx0 = pane.X + U(14), tw0 = pane.Width - U(28);
        ui.Divider(tx0, ty, tw0, Kit.Gilt * 0.45f); ty += U(8);
        if (ties.Count == 0) { ui.TextC("AT PEACE WITH EVERY REALM", pane.Center.X, ty, Style.Dim, 1); return; }
        int rowStep = ties.Count > 4 ? U(10) : U(11);
        foreach (var t in ties)
        {
            if (ty + U(9) > pane.Bottom - U(4)) break;
            string other = (t.A == d.Name ? t.B : t.A).ToUpperInvariant();
            ui.Text(t.War ? "AT WAR" : "TRUCE", tx0, ty, t.War ? Style.Bad : Kit.Gilt, 1);
            ui.TextFit(other + (t.War ? "" : $", {t.TruceDays:0} DAYS"), tx0 + U(56), ty, tw0 - U(56), t.War ? Style.Text : Style.Dim, 1);
            ty += rowStep;
        }
    }

    /// What a row in the list says under the name: a road in its own words; a birth or past its perk and its own rules,
    /// each whole, as many as `max` lines hold.
    List<string> RowLines(OriginDef o, int width, int max)
    {
        if (Origins.Roads.Contains(o)) return ui.Wrap(o.Text.ToUpperInvariant(), width).Take(max).ToList();
        var says = new List<string>();
        if (Skills.Perk(o.Perk) is PerkDef p) says.Add("PERK: " + p.Name.ToUpperInvariant());
        says.AddRange(o.Gifts.Where(g => Origins.GiftText.ContainsKey(g.Key)).Select(g => Origins.GiftText[g.Key](g.Value)));
        var lines = new List<string>();
        foreach (var say in says)
        {
            var wrapped = ui.Wrap(say, width);
            if (lines.Count + wrapped.Count <= max) lines.AddRange(wrapped);
        }
        return lines;
    }

    /// A list of origins on the left, the one under the mouse (or chosen) told in full on the right with what it gives.
    void Choices(Rectangle r, IReadOnlyList<OriginDef> list, string chosen, Action<string> pick, string question)
    {
        ui.Text(question, r.X, r.Y, Style.Dim, 1);
        int listW = (int)(r.Width * (r.Height < U(440) ? 0.48f : 0.42f)), y = r.Y + U(14); // a short screen gives the list more width: its names and sub lines run long
        // Wider again for a people whose names would be cut: a name, its icon and its boon's seal take U(66) besides the letters.
        listW = Math.Clamp(list.Max(o => ui.TW(o.Name.ToUpperInvariant(), 1)) + U(66), listW, Math.Max(listW, (int)(r.Width * 0.5f)));
        int rowH = Math.Min(U(list.Count <= 6 ? 84 : 58), (r.Height - U(14)) / Math.Max(1, list.Count));
        var show = list.FirstOrDefault(o => o.Id == chosen) ?? list[0];
        // One size for every name in the list: large when they all fit.
        int nameScale = rowH - U(4) >= U(44) && list.All(o => ui.TW(o.Name.ToUpperInvariant(), 2) <= listW - U(66)) ? 2 : 1;
        foreach (var o in list)
        {
            var row = new Rectangle(r.X, y, listW, rowH - U(4));
            if (ui.Hover(row)) show = o;
            bool on = o.Id == chosen;
            if (ui.Button(row, "", active: on)) pick(o.Id);
            if (o.Icon != "") ui.Icon(o.Icon, row.X + U(8), row.Y + (row.Height - U(14)) / 2, on ? new Color(255, 246, 222) : Kit.Gilt, 2);
            int tx = row.X + U(32), right = row.Right - U(4);
            // A boon's mark at the row's end: a small seal with the boon's icon.
            if (Origins.Boons(o).FirstOrDefault() is { Effect: not null } boon)
            {
                var seal = new Vector2(row.Right - U(17), row.Center.Y);
                ui.Disc(seal, U(12), boon.Days <= 0 ? Kit.Mul(Kit.Gilt, 0.85f) : new Color(143, 152, 166));
                ui.Disc(seal, U(11), on ? Kit.Mul(Kit.Gilt, 0.35f) : new Color(20, 16, 14));
                ui.Icon(boon.Effect.Icon, (int)seal.X - U(7), (int)seal.Y - U(7), boon.Days <= 0 ? Kit.Gilt : new Color(178, 188, 203), 2);
                right = row.Right - U(34);
            }
            bool two = row.Height >= U(26);
            int sc = two ? nameScale : 1;
            var subs = RowLines(o, right - tx, row.Height >= U(64) ? 3 : 1);
            int nameY = two ? row.Y + (row.Height - U(7 * sc + 7 + 10 * subs.Count)) / 2 : row.Y + (row.Height - U(7)) / 2;
            ui.TextFit(o.Name.ToUpperInvariant(), tx, nameY, right - tx, on ? new Color(255, 246, 222) : Style.Text, sc);
            if (two) for (int i = 0; i < subs.Count; i++) ui.TextFit(subs[i], tx, nameY + U(7 * sc + 7 + 10 * i), right - tx, on ? Kit.Parchment : Style.Dim, 1);
            y += rowH;
        }
        Detail(new Rectangle(r.X + listW + U(12), r.Y + U(14), r.Width - listW - U(12), r.Height - U(14)), show, show.Id == chosen);
    }

    /// One origin told in full: its icon large, its story on parchment, and what it gives as gilt lines.
    void Detail(Rectangle pane, OriginDef o, bool chosen)
    {
        ui.Rect(pane, Color.Black * 0.25f);
        ui.Frame(pane, (chosen ? Kit.Gilt : Kit.Rivet) * 0.6f, U(1));
        int x = pane.X + U(12), w = pane.Width - U(24), y = pane.Y + U(12);
        if (o.Icon != "") ui.Icon(o.Icon, x, y, Kit.Gilt, 4);
        int sc = ui.FitScale(o.Name.ToUpperInvariant(), w - U(40));
        ui.TextFit(o.Name.ToUpperInvariant(), x + U(40), y + U(sc == 2 ? 2 : 6), w - U(40), Style.Text, sc);
        ui.Text(chosen ? "CHOSEN" : "CLICK TO CHOOSE", x + U(40), y + U(18), chosen ? Kit.Gilt : Style.Dim, 1);
        y += U(40);
        ui.Divider(x, y, w, Kit.Gilt * 0.5f); y += U(10);
        // The story on a scroll that unrolls each time another origin is shown.
        if (o.Id != scrollKey) { scrollKey = o.Id; scrollAt = time; }
        int tw = w - U(54);
        const int ts = 1;
        int lh = U(12);
        var lines = ui.Wrap(o.Text.ToUpperInvariant(), tw, ts);
        var parch = new Rectangle(x + U(10), y, w - U(20), lines.Count * lh + U(48));
        int shown = ui.Scroll(parch, Unroll(scrollAt, 0.45f));
        int ly = parch.Y + U(26);
        foreach (var line in lines) { if (ly + lh - U(4) <= shown) ui.Ink(line, x + U(27), ly, Kit.InkDeep, ts); ly += lh; }
        y = parch.Bottom + U(12);
        if (o.Age > 0) { ui.Text($"+{o.Age} YEARS", x, y, Style.Dim, 1); y += U(14); }
        ui.Text("GIVES", x, y, Kit.Gilt, 1); y += U(12);
        foreach (var g in Origins.Roads.Contains(o) ? new List<string>() : Origins.Describe(o).Where(g => !g.StartsWith("BOON:")))
        {
            if (y + U(10) > pane.Bottom - U(18)) break;
            bool bad = g.StartsWith("-") || g.Contains(" -") && !g.StartsWith("PERK") || g.StartsWith("NO ") || g.StartsWith("BUT ");
            ui.Rect(new Rectangle(x, y + U(2), U(3), U(3)), bad ? Style.Warn : Kit.Gilt);
            foreach (var line in ui.Wrap(g, w - U(8))) { ui.Text(line, x + U(8), y, bad ? Style.Warn : g.StartsWith("PERK") ? Kit.Gilt : Style.Text, 1); y += U(10); }
            y += U(2);
        }
        y += U(10);
        if (Origins.Roads.Contains(o)) y = RoadKit(x, y, w, o, pane.Bottom - U(8));
        if (o.Pros.Count + o.Cons.Count > 0) y = InTheField(x, y, w, o, pane.Bottom - U(8));
        foreach (var (fx, days) in Origins.Boons(o))
            if (y + U(40) < pane.Bottom - U(20)) y += BoonCard(new Rectangle(x, y, w, 0), fx, days) + U(8);
        y += U(10);
        if (o.Line != "" && y + U(30) < pane.Bottom - U(20))
        {
            ui.Divider(x, y, w, Kit.Gilt * 0.4f); y += U(12);
            foreach (var line in ui.Wrap($"\"{o.Line.ToUpperInvariant()}\"", w - U(20)))
            { ui.TextC(line, pane.Center.X, y, Kit.Parchment * 0.85f, 1); y += U(10); }
        }
        if (Campaign.Events.Any(e => e.When.Contains("origin:" + o.Id)) && y + U(24) < pane.Bottom)
        {
            y += U(10);
            string hint = Origins.Births.Contains(o) ? "WHERE YOU CAME FROM MAY CALL YOU BACK." : "YOUR PAST MAY CATCH UP WITH YOU.";
            var hintLines = ui.Wrap(hint, pane.Width - U(40)); // wrapped, and kept inside the pane
            ui.Icon("scroll", x, y - U(1), Style.Dim, 1);
            foreach (var hl in hintLines) { if (y + U(10) > pane.Bottom - U(4)) break; ui.Text(hl, x + U(14), y, Style.Dim, 1); y += U(10); }
        }
    }

    /// The kit a road puts in your hands, drawn: one framed cell per piece with its sprite and its name. Returns the y below.
    int RoadKit(int x, int y, int w, OriginDef road, int bottom)
    {
        // The captain this road makes with your birth and past: the kit you will really carry (a past's horse and all).
        var c = Origins.Preview(new CaptainMaking { Realm = M.Realm, FreeStart = M.FreeStart, Birth = M.Birth, Past = M.Past, Road = road.Id });
        var weapon = Gear.Get(c.Kit.Weapon);
        var pieces = new List<(string Slot, GearDef G, string Key, Color? Tint)> { ("IN HAND", weapon, weapon.Look + "/0", null) };
        if ((!weapon.TwoHanded || weapon.Slings(c.Kit.Shield)) && c.Kit.Shield != "" && Gear.Get(c.Kit.Shield).Look is var sl && sl != "none") pieces.Add(("SHIELD", Gear.Get(c.Kit.Shield), $"shield.{sl}/{(Origins.Free(M) ? 2 : Factions.All[M.Realm].Palette)}", null));
        if (c.Kit.Side != "" && c.Kit.Side != c.Kit.Weapon) pieces.Add(("SIDE", Gear.Get(c.Kit.Side), Gear.Get(c.Kit.Side).Look + "/0", null));
        if (c.Kit.Horse != "") pieces.Add(("HORSE", Gear.Get(c.Kit.Horse), "hhead/n", new Color(Style.Coats[0])));
        ui.Text("YOUR KIT", x, y, Kit.Gilt, 1); y += U(12);
        int n = Math.Max(3, pieces.Count), gap = U(6), cw = (w - gap * (n - 1)) / n;
        // The cells shrink, down to a small thumbnail, when the pane is short, so the road's field notes below still have room.
        int ch = Math.Clamp(bottom - y - U(12 + 36 + 80), U(28), Math.Min(U(48), cw));
        for (int i = 0; i < pieces.Count; i++)
        {
            var (slot, g, key, tint) = pieces[i];
            var cell = new Rectangle(x + i * (cw + gap), y, cw, ch);
            ui.VGrad(cell, new Color(34, 30, 30), new Color(16, 14, 16), 2);
            ui.Frame(cell, new Color(124, 104, 53), U(1));
            ui.Sprite(key, Kit.Inset(cell, U(6)), tint);
            ui.TextFitC(slot, cell.Center.X, cell.Bottom + U(4), cw, Kit.Gilt, 1);
            int ny = cell.Bottom + U(14);
            foreach (var line in ui.Wrap(g.Name.ToUpperInvariant(), cw).Take(2)) { ui.TextFitC(line, cell.Center.X, ny, cw, Style.Text, 1); ny += U(10); }
        }
        return y + ch + U(36);
    }

    /// A road in the field: what it is good at (gilt) and where it fails (warned), each line with its mark. Returns the y below.
    int InTheField(int x, int y, int w, OriginDef o, int bottom)
    {
        ui.Divider(x, y, w, Kit.Gilt * 0.4f); y += U(10);
        ui.Text("IN THE FIELD", x, y, Kit.Gilt, 1); y += U(14);
        foreach (var (line, good) in o.Pros.Select(p => (p, true)).Concat(o.Cons.Select(c => (c, false))))
        {
            var wrapped = ui.Wrap(line.ToUpperInvariant(), w - U(14));
            if (y + wrapped.Count * U(10) > bottom) break; // never past the pane
            ui.Text(good ? "+" : "-", x + U(2), y, good ? Kit.Gilt : Style.Warn, 1);
            foreach (var l in wrapped) { ui.Text(l, x + U(14), y, good ? Style.Text : Style.Warn, 1); y += U(10); }
            y += U(4);
        }
        return y + U(6);
    }

    /// A boon an origin lays on the map, as a card: its icon on a seal, its name, how long it lasts and what it does.
    /// Returns the card's height (`r.Height` is ignored).
    int BoonCard(Rectangle r, EffectDef fx, float days)
    {
        bool lasting = days <= 0;
        var text = ui.Wrap(fx.Line.ToUpperInvariant(), r.Width - U(44));
        var card = new Rectangle(r.X, r.Y, r.Width, U(26) + text.Count * U(10));
        var edge = lasting ? Kit.Gilt : new Color(143, 152, 166);
        ui.Rect(card, new Color(20, 24, 34));
        ui.Frame(card, new Color(124, 104, 53), U(1));
        ui.Rect(new Rectangle(card.X, card.Y, U(2), card.Height), edge);
        var seal = new Vector2(card.X + U(19), card.Y + U(16));
        ui.Disc(seal, U(12), edge);
        ui.Disc(seal, U(11), new Color(20, 16, 14));
        ui.Icon(fx.Icon, (int)seal.X - U(7), (int)seal.Y - U(7), lasting ? Kit.Gilt : new Color(178, 188, 203), 2);
        string span = Origins.BoonSpan(days);
        int spanW = ui.TW(span, 1) + U(8);
        ui.TextFit(fx.Name.ToUpperInvariant(), card.X + U(36), card.Y + U(6), card.Width - U(44) - spanW, Style.Text, 1);
        ui.TextR(span, card.Right - U(6), card.Y + U(6), lasting ? Kit.Gilt : Style.Dim, 1);
        int ty = card.Y + U(18);
        foreach (var line in text) { ui.Text(line, card.X + U(36), ty, Style.Dim, 1); ty += U(10); }
        return card.Height;
    }

    /// The captain's face and names: two fields, then the features on the left and the painted face large on the right,
    /// with the arms you bear beneath it.
    void Face(Rectangle r)
    {
        int x = r.X, w = r.Width, y = r.Y;
        y = Field(x, y, w, 1, "YOUR NAME", M.Name, () => M.Name = RandomName());
        y = Field(x, y, w, 2, "YOUR COMPANY", M.Company, () => M.Company = RandomCompany());
        int pw = Math.Min(w * 2 / 5, (r.Bottom - y - U(70)) * PortraitPainter.W / PortraitPainter.H);
        int lw = w - pw - U(16), px = x + lw + U(16);

        // The features. On a short screen (the 2x scale on 1080p leaves 540 high) the rows pack closer so the helm button still fits.
        bool tight = r.Height < U(440);
        int sp = U(tight ? 25 : 32), stp = U(tight ? 22 : 26), sz = U(tight ? 18 : 26);
        int ly = y;
        ui.Text("SKIN", x, ly, Kit.Gilt, 1); ui.Text(SkinNames[M.Skin], x + ui.TW("SKIN", 1) + U(8), ly, Style.Text, 1); ly += U(11);
        M.Skin = Swatches(x, ly, lw, Variety.Skins, M.Skin, sz); ly += sp;
        ui.Text("HAIR", x, ly, Kit.Gilt, 1); ui.Text(HairNames[M.Hair], x + ui.TW("HAIR", 1) + U(8), ly, Style.Text, 1); ly += U(11);
        M.Hair = Swatches(x, ly, lw, Variety.Hairs, M.Hair, sz); ly += sp;
        ui.Text("EYES", x, ly, Kit.Gilt, 1); ui.Text(EyeNames[M.Eye], x + ui.TW("EYES", 1) + U(8), ly, Style.Text, 1); ly += U(11);
        M.Eye = Swatches(x, ly, lw, PortraitPainter.EyeColours, M.Eye, sz); ly += sp + U(2);
        M.Cut = Stepper(x, ly, lw, "HAIR", CutNames, M.Cut); ly += stp;
        M.Beard = Stepper(x, ly, lw, "BEARD", BeardNames, M.Beard); ly += stp;
        M.Brow = Stepper(x, ly, lw, "BROW", BrowNames, M.Brow); ly += stp;
        M.Nose = Stepper(x, ly, lw, "NOSE", NoseNames, M.Nose); ly += stp;
        M.Jaw = Stepper(x, ly, lw, "CHIN", JawNames, M.Jaw); ly += stp;
        M.Scar = Stepper(x, ly, lw, "SCAR", ScarNames, M.Scar); ly += stp + U(4);
        ly = Body(x, ly, lw, tight);
        int bw = (lw - U(8)) / 2;
        if (ui.Button(new Rectangle(x, ly, bw, U(22)), ui.Fit(helm ? "TAKE OFF THE HELM" : "PUT ON THE HELM", bw - U(6)))) helm = !helm;
        if (ui.Button(new Rectangle(x + bw + U(8), ly, bw, U(22)), "ANOTHER FACE")) RandomFace();
        ly += U(tight ? 26 : 30);
        foreach (var line in ui.Wrap("YOUR FACE IS YOURS IN EVERY BATTLE AND EVERY HALL. YOUR ARMS FLY OVER YOUR FIRST COMPANIES.", lw))
        { if (ly + U(10) > r.Bottom) break; ui.Text(line, x, ly, Style.Dim, 1); ly += U(10); }

        // The face, painted, as lords will see it (sized tightly to its whole-pixel bust so there is no dead gap above it).
        int maxPh = pw * PortraitPainter.H / PortraitPainter.W;
        int fk = Math.Max(1, Math.Min(pw / PortraitPainter.W, maxPh / PortraitPainter.H));
        int fw = PortraitPainter.W * fk + U(12), fh = PortraitPainter.H * fk + U(12);
        var frame = new Rectangle(px + (pw - fw) / 2, y, fw, fh);
        ui.Rect(frame, Color.Black * 0.55f);
        ui.Face(PortraitPainter.Of(M), Kit.Inset(frame, U(6)));
        ui.Frame(frame, Kit.Gilt * 0.8f, U(1));
        ui.Frame(Kit.Inset(frame, U(3)), Color.Black * 0.4f, U(1));

        // Preview badge beneath the face linking straight to the dedicated BANNER step.
        int ay = frame.Bottom + U(12);
        var arms = Arms;
        var shieldBox = new Rectangle(frame.Center.X - U(22), ay, U(44), U(52));
        ui.Shield(shieldBox, arms);
        if (ui.Button(new Rectangle(px, shieldBox.Bottom + U(8), pw, U(22)), "CUSTOMISE BANNER")) Go(5);
    }

    /// Dedicated BANNER step: choose from 28 heraldic designs and custom field/charge colours.
    void BannerStep(Rectangle r)
    {
        ui.Text("DESIGN YOUR BANNER. PARTS YOU HAVE YET TO EARN ARE DARK.", r.X, r.Y, Style.Dim, 1);
        var body = new Rectangle(r.X, r.Y + U(16), r.Width, r.Height - U(16));
        workshop.Base = Style.Sides[Palette];
        if (!ReferenceEquals(workshop.Design, Arms.Design) || workshopFor != Palette) { workshop.Load(BannerDesign.From(Arms)); workshopFor = Palette; }
        if (workshop.Draw(ui, body, time)) M.Design = Made(workshop.Design);
    }

    readonly BannerWorkshop workshop = new();
    int workshopFor = -1;
    /// The banner as it stands: the workshop's design, else the realm's own.
    Heraldry Arms => M.Design != null ? Style.Sides[Palette] with { Design = M.Design } : Style.Sides[Palette];
    BannerDesign Made(BannerDesign d) { var o = BannerParts.PlainOnly(d); if (!ReferenceEquals(o, d)) workshop.Design = o; return o; }

    static readonly string[] FrameNames = { "NARROW", "SLIGHT", "AVERAGE", "BROAD", "MASSIVE" };
    static readonly string[] HeftNames = { "GAUNT", "LEAN", "AVERAGE", "STOUT", "HEAVY" };
    static string Band(string[] names, float v) => names[Math.Clamp((int)(v * names.Length), 0, names.Length - 1)];

    /// The body: height, frame and weight, each a slider about the average of the people you were born among (the Skar
    /// stand a head over the rest whatever you choose). Returns the row beneath.
    int Body(int x, int y, int w, bool tight)
    {
        int row = U(tight ? 22 : 26);
        bool held = Inp.Mouse().LeftButton == ButtonState.Pressed;
        var p = Physique.FromSliders(Culture, M.Height, M.Breadth, M.Heft);
        float h = M.Height, b = M.Breadth, k = M.Heft;
        ui.Slider(new Rectangle(x, y, w, row), "HEIGHT", ref h, held, $"{p.Height * Physique.Metres:0.00} M"); y += row;
        ui.Slider(new Rectangle(x, y, w, row), "FRAME", ref b, held, Band(FrameNames, b)); y += row;
        ui.Slider(new Rectangle(x, y, w, row), "WEIGHT", ref k, held, Band(HeftNames, k)); y += row + U(4);
        (M.Height, M.Breadth, M.Heft) = (h, b, k);
        return y;
    }

    /// A feature to step through: its name, then the choice between two arrows (click the name to go round).
    int Stepper(int x, int y, int w, string label, string[] names, int v)
    {
        ui.Text(label, x, y + U(7), Kit.Gilt, 1);
        int bx = x + U(56), bw = U(22), vw = w - (bx - x) - bw * 2 - U(8);
        if (ui.Button(new Rectangle(bx, y, bw, U(22)), "<")) v = (v + names.Length - 1) % names.Length;
        var mid = new Rectangle(bx + bw + U(4), y, vw, U(22));
        ui.Rect(mid, Color.Black * 0.4f);
        ui.Frame(mid, ui.Hover(mid) ? Kit.Mul(Kit.Gilt, 0.7f) : Style.PanelEdge, U(1));
        ui.TextC(names[v], mid.Center.X, y + U(7), Style.Text, 1);
        if (ui.Clicked(mid)) { v = (v + 1) % names.Length; Ui.OnClick?.Invoke(); }
        if (ui.Button(new Rectangle(mid.Right + U(4), y, bw, U(22)), ">")) v = (v + 1) % names.Length;
        return v;
    }

    /// How far a scroll has unrolled, `seconds` after `from` (whole in shots).
    float Unroll(float from, float seconds) => Ui.Instant ? 1 : Ease.Out(Math.Clamp((time - from) / seconds, 0, 1));

    /// A text box with a dice button; click it to type (Enter or Escape ends).
    int Field(int x, int y, int w, int which, string label, string value, Action roll)
    {
        ui.Text(label, x, y, Kit.Gilt, 1); y += U(12);
        var box = new Rectangle(x, y, w - U(80), U(24));
        bool on = typing == which;
        ui.Rect(box, Color.Black * (on ? 0.7f : 0.5f));
        ui.Frame(box, on ? Kit.Gilt : ui.Hover(box) ? Kit.Mul(Kit.Gilt, 0.7f) : Style.PanelEdge, U(1));
        string shown = value + (on && (Ui.Instant || time % 1 < 0.55f) ? "_" : "");
        ui.TextFit(shown == "" ? "TYPE A NAME" : shown, box.X + U(8), box.Y + U(5), box.Width - U(16), shown == "" ? Style.Dim : on ? Kit.Gilt : Style.Text, 2);
        if (ui.Clicked(box)) { typing = on ? 0 : which; Ui.Typed.Clear(); }
        if (ui.Button(new Rectangle(box.Right + U(8), y, U(72), U(24)), "RANDOM")) { roll(); typing = 0; }
        return y + U(ui.H / ui.S < 640 ? 31 : 34);
    }

    int Swatches(int x, int y, int w, Color[] colours, int chosen, int size = 0)
    {
        int s = Math.Min(size > 0 ? size : U(26), (w - U(8) * (colours.Length - 1)) / colours.Length);
        for (int i = 0; i < colours.Length; i++)
        {
            var r = new Rectangle(x + i * (s + U(8)), y, s, s);
            bool on = i == chosen, hover = ui.Hover(r);
            ui.Rect(new Rectangle(r.X + U(2), r.Y + U(3), r.Width, r.Height), Color.Black * 0.4f);
            ui.VGrad(r, Color.Lerp(colours[i], Color.White, 0.15f), Kit.Mul(colours[i], 0.75f), 2);
            ui.Frame(r, on ? Kit.Gilt : hover ? Kit.Mul(Kit.Gilt, 0.6f) : Color.Black * 0.7f, U(on ? 2 : 1));
            if (ui.Clicked(r)) { chosen = i; Ui.OnClick?.Invoke(); }
        }
        return chosen;
    }

    /// The last step: the whole making read back as an oath on parchment, then BEGIN.
    void Oath(Rectangle r)
    {
        var def = Factions.All[M.Realm];
        var birth = Origins.Find(M.Birth)!; var past = Origins.Find(M.Past)!; var road = Origins.Find(M.Road)!;
        string name = M.Name.Trim() == "" ? "A CAPTAIN WITH NO NAME" : M.Name.Trim();
        string company = M.Company.Trim() == "" ? "MY COMPANY" : M.Company.Trim();
        string service = Origins.Free(M) ? "UNDER NO KING'S COLOURS, ONLY MY OWN" : $"BORN OF THE {def.Name.ToUpperInvariant()}, UNDER MY OWN BANNER";
        string lead = Men > 0 ? $"I LEAD {company}, {Men} MEN, {service}." : $"I RAISE {company}, {service}.";
        string text = $"I, {name}, {birth.Name.ToUpperInvariant()} AND ONCE A {past.Name.ToUpperInvariant()}, TAKE UP THE CAPTAIN'S STAFF AT {Origins.Age(M)} YEARS. " +
            $"I FIGHT WITH {road.Name.ToUpperInvariant()}. {lead} {Origins.People(Culture).Oath}.";
        var parch = new Rectangle(r.X + U(24), r.Y + U(6), r.Width - U(48), r.Height - U(60));
        int shown = ui.Scroll(parch, Unroll(stepAt, 1.1f));
        bool Seen(int y, int h) => y + h <= shown;
        int sc = 1, lh = U(13);
        var oath = ui.Wrap(text, parch.Width - U(56), sc);
        var tale = ui.Wrap(string.Join(" ", new[] { birth.Line, past.Line }.Where(l => l != "")).ToUpperInvariant(), parch.Width - U(60));
        int height = U(40) + oath.Count * lh + U(16) + tale.Count * U(12);
        int y = Math.Max(parch.Y + U(32), parch.Center.Y - height / 2 - U(10));
        if (Seen(y, U(14))) ui.Ink("THE OATH OF THE COMPANY", parch.Center.X, y, Kit.InkDeep, 2, cx: true);
        y += U(24);
        if (Seen(y, U(2))) ui.Divider(parch.X + U(40), y, parch.Width - U(80), Kit.Mul(Kit.Ink, 0.9f));
        y += U(16);
        foreach (var line in oath) { if (Seen(y, lh - U(6))) ui.Ink(line, parch.Center.X, y, Kit.InkDeep, sc, cx: true); y += lh; }
        y += U(16);
        foreach (var line in tale) if (y + U(40) < parch.Bottom) { if (Seen(y, U(8))) ui.Ink(line, parch.Center.X, y, Kit.Ink, 1, cx: true); y += U(12); }
        // A wax seal in the realm's colour.
        var colours = Origins.Free(M) ? Style.Sides[2] : Style.Sides[def.Palette];
        var seal = new Vector2(parch.Right - U(48), parch.Bottom - U(44));
        if (!Seen((int)seal.Y, U(20))) goto Button;
        ui.Disc(seal + new Vector2(U(2), U(3)), U(20), Color.Black * 0.25f);
        ui.Disc(seal, U(20), Kit.Mul(colours.Cloth, 0.8f));
        ui.Disc(seal, U(15), Kit.Mul(colours.Cloth, 0.6f));
        ui.Shield(new Rectangle((int)seal.X - U(9), (int)seal.Y - U(11), U(18), U(22)), Arms);
        Button:
        if (ui.Gilded(new Rectangle(r.Center.X - U(162), parch.Bottom + U(14), U(324), U(34)), "BEGIN THE CAMPAIGN", "ENTER", M.Name.Trim() != "", tone: Style.Ok)) Begin();
    }

    void Footer(Rectangle r)
    {
        if (ui.Gilded(new Rectangle(r.X, r.Y, U(150), r.Height), Step == 0 ? "CANCEL" : "BACK", "ESC")) { if (Step == 0) Open = false; else Go(Step - 1); }
        if (ui.Gilded(new Rectangle(r.Center.X - U(96), r.Y, U(192), r.Height), "ROLL THE DICE")) Randomise();
        bool last = Step == Steps.Length - 1;
        if (!last && ui.Gilded(new Rectangle(r.Right - U(150), r.Y, U(150), r.Height), "NEXT", "ENTER")) Go(Step + 1);
        // On the oath, BEGIN THE CAMPAIGN under the scroll is the one way on (Enter too).
    }
}
