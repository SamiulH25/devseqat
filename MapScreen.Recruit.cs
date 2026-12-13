using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ironfield;

/// The recruiting yard (the barracks, the village green, a castle's muster and esquires, the companies for hire): the men on
/// offer stand in rank in a painted yard, those you choose step forward, and they cheer when they are sworn in.
sealed partial class MapScreen
{
    CampStage? yardStage;
    CampStage? menStage, beastStage;
    readonly List<Unit> yardMen = new();
    /// Where the yard was last drawn, and what stands in it: the figures are rendered before the next frame's sprites.
    Rectangle yardRect;
    (UnitType[] Men, int Palette, int Forward) yardWant;
    bool yardShown;
    /// What the texture now holds, against what was asked for: shots wait until they agree.
    string yardHas = "", yardAsked = "";
    public bool YardSettling => panel == PanelKind.Settlement && yardAsked != "" && tab is "RECRUIT" or "BEAST" or "ESQUIRES" or "MUSTER" or "MERCENARIES" && yardHas != yardAsked;
    long yardTick, cheerUntil;
    EventArt? yardArt;
    Texture2D? yardTex;
    string yardFor = "";
    /// How many are chosen for each offer, and the last swearing-in ("+12 SWORN IN") with when it was.
    readonly Dictionary<string, int> chosen = new();
    string swornWord = "";
    long swornAt;
    int hirePick;
    bool nobleMounted;

    const int YardFiles = 12;

    /// Draw the yard's figures into their texture (from `Draw`, before the interface).
    void PrepareYard()
    {
        if (!yardShown || yardRect.Width < 16) return;
        yardShown = false;
        bool big = yardWant.Men.Any(t => t.Mount is { Deck: > 0 }); // a Great Beast stands further off
        ref var stage = ref big ? ref beastStage : ref menStage;
        yardStage = stage ??= new CampStage(gd, art, shading, campKit, () => lifeQuality,
            big ? new Vector3(0, 3.6f, 19f) : new Vector3(0, 1.9f, 9f), new Vector3(0, big ? 2.6f : 1.05f, 0), 0.36f);
        long now = Environment.TickCount64;
        float dt = yardTick == 0 ? 0 : Math.Min(0.1f, (now - yardTick) / 1000f);
        yardTick = now;
        yardStage.Frame(yardRect.Width, yardRect.Height);
        yardMen.Clear();
        var (men, palette, forward) = yardWant;
        float half = yardStage.HalfWidth(0) - 0.7f;
        float gap = men.Length == 0 ? 1 : MathF.Min(men.Any(t => t.Mount != null) ? 1.9f : 1.05f, half * 2 / men.Length);
        for (int i = 0; i < men.Length; i++)
        {
            var t = men[i];
            bool step = i < forward;
            var u = new Unit
            {
                Index = i + 1, Type = t, Palette = palette, Coat = (i * 5 + 2) % Style.Coats.Length, Hp = t.MaxHp, Anim = Ease.Hash(i * 31 + 7) * 2, EnemyDist = float.MaxValue,
                Pos = new Vector2((i - (men.Length - 1) / 2f) * gap, step ? 0.7f : -0.7f),
                Facing = MathF.PI / 2, ViewFacing = MathF.PI / 2, Heading = MathF.PI / 2, ViewHeading = MathF.PI / 2,
            };
            if (t.Mount != null) { u.Horse = t.Mount; u.HorseHp = t.Mount.Hp; u.Facing = u.ViewFacing = u.Heading = u.ViewHeading = 0.9f; }
            yardMen.Add(u);
        }
        yardStage.ArmsOf = null;
        yardStage.Render(yardRect.Width, yardRect.Height, yardMen, EncPixel, 0.95f, now < cheerUntil, dt);
        yardHas = YardKey(yardRect, yardWant.Men, yardWant.Palette, yardWant.Forward);
    }

    static string YardKey(Rectangle r, UnitType[] men, int palette, int forward) => $"{r}/{palette}/{forward}/{string.Join(',', men.Select(m => m.Id))}";

    /// The painted yard with its men, a name on it and how many wait.
    void YardScene(Rectangle r, Settlement s, UnitType[] men, int palette, int forward, string title, string right)
    {
        Overflow.Box(r);
        yardRect = r;
        yardWant = (men, palette, forward);
        yardShown = true;
        yardAsked = YardKey(r, men, palette, forward);
        if (yardArt == null || yardFor != $"{s.Id}/{palette}")
        {
            yardFor = $"{s.Id}/{palette}";
            yardArt = new EventArt("yard" + s.Id, "yard", EventSky.Golden, C.Winter, Style.Sides[palette]);
            yardTex ??= new Texture2D(ui.Sb.GraphicsDevice, EventArt.W, EventArt.H);
            yardTex.SetData(yardArt.Px);
        }
        // A band of the painting as wide as the scene is, its ground under the men's feet.
        int band = Math.Clamp(EventArt.W * r.Height / Math.Max(1, r.Width), 20, EventArt.H);
        ui.Sb.Draw(yardTex!, r, new Rectangle(0, Math.Clamp(66 - band * 55 / 100, 0, EventArt.H - band), EventArt.W, band), Color.White);
        if (yardStage?.Texture is { } tex) ui.Sb.Draw(tex, r, Color.White);
        ui.VGrad(new Rectangle(r.X, r.Y, r.Width, ui.U(26)), Color.Black * 0.7f, Color.Black * 0f, 2);
        ui.TextFit(title, r.X + ui.U(10), r.Y + ui.U(7), r.Width * 2 / 3, Style.Text, 2);
        ui.TextR(right, r.Right - ui.U(10), r.Y + ui.U(10), Kit.Gilt, 1);
        ui.Frame(r, Kit.GiltDark, ui.U(2));
        float t = Seconds(swornAt);
        if (swornWord != "" && !Ui.Instant && t < 1.8f)
        {
            int y = r.Center.Y - (int)(Ease.Out(Math.Min(1, t / 1.8f)) * ui.U(26));
            ui.TextC(swornWord, r.Center.X, y, Kit.Gilt * Math.Clamp((1.8f - t) * 2, 0, 1), 3);
        }
    }

    void Swear(string word)
    {
        swornWord = word;
        swornAt = Environment.TickCount64;
        cheerUntil = swornAt + 1800;
        AudioEngine.Current?.Play(Cue.EquipArmor, 0.8f);
        AudioEngine.Current?.Play(Cue.WaxSeal, 0.6f);
    }

    /// A troop's worth as four bars.
    void TroopBars(UnitType t, int x, int y, int w)
    {
        var rows = new[] { ("HEALTH", t.MaxHp, 220f), ("ATTACK", t.Damage, 50f), ("ARMOUR", Armour.Shown(t.Armor), 150f), ("SPEED", t.Speed, t.Mount != null ? 9f : 5f) };
        foreach (var (name, v, max) in rows)
        {
            ui.Text(name, x, y, Style.Dim, 1);
            ui.Gauge(new Rectangle(x + ui.U(48), y + ui.U(1), w - ui.U(82), ui.U(6)), Math.Clamp(v / max, 0.04f, 1), Kit.Gilt);
            ui.TextR(name == "SPEED" ? $"{v:0.0}" : $"{v:0}", x + w, y, Style.Text, 1);
            y += ui.U(13);
        }
    }

    /// The whole offer: the yard, then who they are, how many you take, and the swearing-in.
    void TroopOffer(Settlement s, Rectangle r, UnitType t, int palette, string kind, int ready, Func<int, int> cost, string[] facts, string? barred, Func<int, string?> buy, string key)
    {
        int strip = ui.U(86), per = Math.Max(1, (int)Balance.Get().ArmyScale);
        var scene = new Rectangle(r.X, r.Y, r.Width, r.Height - strip - ui.U(8));
        int most = barred == null ? C.CanTake(ready, cost) : 0;
        int n = Math.Clamp(chosen.GetValueOrDefault(key, most), Math.Min(1, most), most);
        // One figure stands for a few men: the rank shows how deep the offer is, the step forward how much of it you take.
        int figures = Math.Min(YardFiles, (ready + per - 1) / per);
        int forward = ready == 0 ? 0 : (int)MathF.Ceiling(figures * n / (float)ready);
        YardScene(scene, s, Enumerable.Repeat(t, figures).ToArray(), palette, forward, t.Name.ToUpperInvariant(), ready > 0 ? $"{ready} READY" : "NO ONE LEFT");

        int y = scene.Bottom + ui.U(8);
        var who = new Rectangle(r.X, y, ui.U(250), strip);
        var k = Card(who, Style.Sides[palette].Cloth);
        for (int i = 0; i < Troops.MaxTier; i++) ui.Rect(new Rectangle(k.X + i * ui.U(7), k.Y - ui.U(3), ui.U(5), ui.U(5)), i < t.Tier ? Kit.Gilt : Color.White * 0.1f);
        ui.TextFit($"TIER {Style.Numerals[t.Tier]} . {kind}", k.X + ui.U(48), k.Y - ui.U(4), k.Width - ui.U(48), Style.Dim, 1);
        TroopBars(t, k.X, k.Y + ui.U(11), k.Width);

        var buyBox = new Rectangle(r.Right - ui.U(230), y, ui.U(230), strip);
        var count = new Rectangle(who.Right + ui.U(8), y, buyBox.X - who.Right - ui.U(16), strip);
        var cb = Card(count, Kit.Gilt);
        // - -  N  + +, and under it what comes with them.
        int bw = ui.U(34), cx = cb.Center.X, by = cb.Y - ui.U(4);
        foreach (var (label, step, off) in new[] { ($"-{per * 3}", -per * 3, -128), ("-1", -1, -90), ("+1", 1, 56), ($"+{per * 3}", per * 3, 94) })
            if (ui.Button(new Rectangle(cx + ui.U(off), by, bw, ui.U(24)), label, step < 0 ? n > Math.Min(1, most) : n < most)) { chosen[key] = Math.Clamp(n + step, Math.Min(1, most), most); AudioEngine.Current?.Play(Cue.Click, 0.5f); }
        ui.TextC($"{n}", cx - ui.U(1), by + ui.U(2), n > 0 ? Style.Text : Style.Dim, 3);
        int fy = by + ui.U(32);
        foreach (var fact in facts.Take(3)) { ui.TextC(Kit.Fit(ui, fact, cb.Width, 1), cx, fy, Style.Dim, 1); fy += ui.U(11); }

        string why = barred ?? (ready == 0 ? "NO ONE LEFT TO TAKE" : most == 0 ? C.FreeRoom == 0 ? "YOUR COMPANY IS FULL" : "NOT ENOUGH CROWNS" : "");
        if (why == "")
        {
            Price(buyBox.X + ui.U(4), buyBox.Y + ui.U(6), cost(n), $"OF {C.S.Gold:0} CROWNS");
            ui.Text($"{C.FreeRoom} PLACES LEFT IN YOUR COMPANY", buyBox.X + ui.U(4), buyBox.Y + ui.U(21), Style.Dim, 1);
        }
        else { ui.Icon("chain", buyBox.X + ui.U(4), buyBox.Y + ui.U(8), Style.Warn, 1); int ly = buyBox.Y + ui.U(8); foreach (var line in ui.Wrap(why, buyBox.Width - ui.U(20)).Take(3)) { ui.Text(line, buyBox.X + ui.U(18), ly, Style.Warn, 1); ly += ui.U(11); } }
        if (ui.Gilded(new Rectangle(buyBox.X, buyBox.Bottom - ui.U(40), buyBox.Width, ui.U(40)), n > 0 ? $"SWEAR IN {n}" : "SWEAR THEM IN", "", why == "" && n > 0))
        {
            var err = buy(n);
            note = err ?? "";
            if (err == null) { chosen.Remove(key); Swear($"+{n} SWORN IN"); }
        }
    }

    /// Recruit tab: local levies who will take your coin.
    void RecruitTab(Settlement s, Rectangle body)
    {
        var levy = Troops.Get(C.RecruitTroopFor(s));
        string people = s.Culture.Replace('_', ' ').ToUpperInvariant();
        TroopOffer(s, body, levy, Style.PaletteOf(s.Faction), $"{people} MEN", C.RecruitsForYou(s), n => C.LevyCost(s, n),
            new[] { "THEY JOIN A COMPANY OF THEIR KIND, OR FORM ONE", $"THEY TRAIN INTO THE {people} LINES" },
            s.ThreatUntil > C.S.Hours ? "THE VILLAGE WAS THREATENED: NO RECRUITS FOR NOW" : null, n => C.RecruitLevies(s, n), $"levy{s.Id}");
    }

    /// Esquires tab (docs/pre-demo/NOBILITY.md N2): a castle's house sends noble recruits, on foot and mounted, with its own captains.
    void NoblesTab(Settlement s, Rectangle body)
    {
        int bw = (body.Width - ui.U(8)) / 2;
        bool allRide = Campaign.NobleTroop(s.Culture, false) == Campaign.NobleTroop(s.Culture, true);
        bool singleMounted = allRide && Troops.Get(Campaign.NobleTroop(s.Culture, false)).Mount != null;
        foreach (bool mounted in allRide ? new[] { singleMounted } : new[] { false, true })
            if (ui.Button(new Rectangle(body.X + (mounted && !allRide ? bw + ui.U(8) : 0), body.Y, allRide ? body.Width : bw, ui.U(24)), $"{(mounted ? "MOUNTED" : "ON FOOT")}: {Troops.Get(Campaign.NobleTroop(s.Culture, mounted)).Name.ToUpperInvariant()}", true, "", nobleMounted == mounted || allRide))
                nobleMounted = mounted;
        bool horse = allRide ? singleMounted : nobleMounted;
        var recruit = Troops.Get(Campaign.NobleTroop(s.Culture, horse));
        string line = Weapons.Of(recruit.Look.Weapon).Has("powder") ? "POWDER CADET TO PROVOST TO PROOFMASTER" : "ONLY THE NOBLE LINES: KNIGHTS AND ORDERS";
        TroopOffer(s, new Rectangle(body.X, body.Y + ui.U(30), body.Width, body.Height - ui.U(30)), recruit, Style.PaletteOf(s.Faction), "NOBLE",
            s.Nobles, n => C.NobleCost(s, horse, n), new[] { line, "NO DRILL MAKES COMMON MEN NOBLE" },
            C.CannotRecruitNobles(s), n => C.RecruitNobles(s, horse, n), $"noble{s.Id}{horse}");
    }

    /// The Great Beast (Campaign/GreatBeast.cs): a Qadir town sells one, crew and all.
    void BeastTab(Settlement s, Rectangle body) =>
        TroopOffer(s, body, Troops.Get(Campaign.GreatBeast), Style.PaletteOf(s.Faction), "RARE", C.BeastReady(s) ? 1 : 0, n => n * Campaign.BeastPrice,
            new[] { "SOLD ONLY IN QADIR'S TOWNS", $"ANOTHER IS BROKEN IN AFTER {Campaign.BeastDays} DAYS" },
            null, _ => C.BuyGreatBeast(s), $"beast{s.Id}");

    /// Companies for hire: pick a banner on the left and look its men over in the yard.
    void MercenariesTab(Settlement s, Rectangle body)
    {
        var list = s.Mercenaries.Take(6).ToList();
        if (list.Count == 0)
        {
            YardScene(new Rectangle(body.X, body.Y, body.Width, body.Height), s, Array.Empty<UnitType>(), Style.PaletteOf(s.Faction), 0, "NO COMPANIES FOR HIRE", "NEW ONES COME EVERY WEEK");
            return;
        }
        hirePick = Math.Clamp(hirePick, 0, list.Count - 1);
        int lw = ui.U(280), rh = Math.Min(ui.U(56), body.Height / list.Count);
        for (int i = 0; i < list.Count; i++)
        {
            var m = list[i];
            var row = new Rectangle(body.X, body.Y + i * rh, lw, rh - ui.U(5));
            bool sel = i == hirePick;
            ui.VGrad(row, sel ? Kit.Mul(Kit.Gilt, 0.3f) : Color.White * (ui.Hover(row) ? 0.09f : 0.04f), sel ? Kit.Mul(Kit.Gilt, 0.08f) : Color.White * 0.015f, 1);
            ui.Frame(row, sel ? Kit.Gilt : Color.White * 0.08f, ui.U(1));
            PortraitWell(m.Type, new Rectangle(row.X + ui.U(3), row.Y + ui.U(3), row.Height - ui.U(6), row.Height - ui.U(6)), 3);
            int tx = row.X + row.Height + ui.U(4), tw = row.Right - ui.U(6) - tx;
            ui.TextFit(m.Name.ToUpperInvariant(), tx, row.Y + ui.U(9), tw, sel ? Kit.Gilt : Style.Text, 1);
            ui.Text($"{m.Men} MEN", tx, row.Y + ui.U(25), Style.Dim, 1);
            Price(tx + ui.U(70), row.Y + ui.U(25), C.MercenaryPrice(m));
            if (ui.Clicked(row) && !sel) { hirePick = i; AudioEngine.Current?.Play(Cue.Click, 0.5f); }
        }
        var c = list[hirePick];
        var right = new Rectangle(body.X + lw + ui.U(10), body.Y, body.Width - lw - ui.U(10), body.Height);
        var stacks = c.Stacks.Where(x => x.Men > 0).ToList();
        int figures = c.Type.Class == UnitClass.Caster ? c.Men : Math.Min(YardFiles * 2 / 3, Math.Max(1, c.Men / 4));
        var men = Enumerable.Range(0, figures).Select(i => stacks[Math.Min(stacks.Count - 1, i * stacks.Count / figures)].Type).ToArray();
        var scene = new Rectangle(right.X, right.Y, right.Width, right.Height - ui.U(94));
        YardScene(scene, s, men, 3, 0, c.Name.ToUpperInvariant(), $"{c.Men} MEN");
        var info = new Rectangle(right.X, scene.Bottom + ui.U(8), right.Width - ui.U(188), ui.U(86));
        var k = Card(info, Kit.Gilt);
        TroopBars(stacks[0].Type, k.X, k.Y - ui.U(2), ui.U(220));
        int ix = k.X + ui.U(234), iy = k.Y - ui.U(2), iw = k.Right - ix;
        foreach (var st in stacks.Take(3)) { ui.TextFit($"{st.Men} {st.Type.Name.ToUpperInvariant()} {Style.Numerals[st.Type.Tier]}", ix, iy, iw, Style.Text, 1); iy += ui.U(12); }
        if (c.Honours.Count > 0) ui.TextFit("HONOURS: " + string.Join(", ", c.Honours.Select(h => Honours.Get(h)?.Name.ToUpperInvariant() ?? h)), ix, iy + ui.U(2), iw, Kit.Gilt, 1);
        int price = C.MercenaryPrice(c);
        if (ui.Gilded(new Rectangle(info.Right + ui.U(8), info.Y, ui.U(180), info.Height), "HIRE THEM", $"{price}", C.S.Gold >= price))
        {
            string name = c.Name.ToUpperInvariant();
            var err = C.Hire(s, c);
            note = err ?? "";
            if (err == null) Swear($"{name} MARCHES WITH YOU");
        }
    }
}
