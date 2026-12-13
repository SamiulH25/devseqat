using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ironfield;

/// The recruiting yard (the barracks, the village green, a castle's muster and esquires, the companies for hire): the men on
/// offer stand in rank in a painted yard, those you choose step forward, and they cheer when they are sworn in.
sealed partial class MapScreen
{
    CampStage? yardStage;
    CampStage? menStage, riderStage, beastStage;
    readonly List<Unit> yardMen = new();
    /// Where the yard was last drawn, and what stands in it: the figures are rendered before the next frame's sprites.
    Rectangle yardRect;
    (UnitType[] Men, int Palette, int Forward) yardWant;
    bool yardShown;
    /// What the texture now holds, against what was asked for: shots wait until they agree.
    string yardHas = "", yardAsked = "";
    public bool YardSettling => yardAsked != "" && yardHas != yardAsked && (panel == PanelKind.Party || panel == PanelKind.Upgrade || panel == PanelKind.Settlement && tab is "RECRUIT" or "BEAST" or "ESQUIRES" or "MUSTER" or "MERCENARIES" or "GARRISON" or "ARENA" or "TRAIN");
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
        bool ridden = yardWant.Men.Any(t => t.Mount != null); // a rider on a tall mount needs the camera back too
        ref var stage = ref big ? ref beastStage : ref ridden ? ref riderStage : ref menStage;
        yardStage = stage ??= new CampStage(gd, art, shading, campKit, () => lifeQuality,
            big ? new Vector3(0, 3.6f, 19f) : ridden ? new Vector3(0, 2.6f, 13f) : new Vector3(0, 1.9f, 9f), new Vector3(0, big ? 2.6f : ridden ? 1.6f : 1.05f, 0), 0.36f);
        long now = Environment.TickCount64;
        float dt = yardTick == 0 ? 0 : Math.Min(0.1f, (now - yardTick) / 1000f);
        yardTick = now;
        yardStage.Frame(yardRect.Width, yardRect.Height);
        yardMen.Clear();
        var (men, palette, forward) = yardWant;
        // As many as fit without touching (a broad man with his weapon needs room), sampled evenly from those on offer.
        float half = yardStage.HalfWidth(0) - 1.3f, room = men.Any(t => t.Mount != null) ? 2.8f : 1.4f;
        int fit = Math.Clamp((int)(half * 2 / room) + 1, 0, men.Length);
        int ahead = men.Length == 0 ? 0 : (int)MathF.Ceiling(fit * forward / (float)men.Length);
        var shown = Enumerable.Range(0, fit).Select(i => men[i * men.Length / fit]).ToArray();
        (men, forward) = (shown, ahead);
        float gap = men.Length < 2 ? 0 : MathF.Min(room * 1.2f, half * 2 / (men.Length - 1));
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
            else Drill(u, i, men.Length, Ui.Instant ? DrillShot : now / 1000f);
            yardMen.Add(u);
        }
        yardStage.ArmsOf = null;
        yardStage.Render(yardRect.Width, yardRect.Height, yardMen, EncPixel, 0.95f, now < cheerUntil, dt);
        yardHas = YardKey(yardRect, yardWant.Men, yardWant.Palette, yardWant.Forward);
    }

    const float DrillShot = 0.62f; // shots catch the sparring pair mid-blow

    /// Nobody waits in a yard with his arms hanging: they spar in pairs, one cutting and one taking it on his guard, a third
    /// stands ready and a fourth at ease; bowmen practise the draw. A man left without a partner stands ready.
    static void Drill(Unit u, int i, int count, float time)
    {
        var t = u.Type;
        int part = i % 4;
        if (part == 0 && i + 1 >= count) part = 2;
        void Turn(float a) => u.Facing = u.ViewFacing = u.Heading = u.ViewHeading = a;
        if (Look.Ranged(t.Look.Weapon))
        {
            u.Ammo = 5;
            if (part == 3) return;
            float k = (time * 0.4f + i * 0.37f) % 1; // nock, draw, hold, loose
            u.EnemyDist = 20;
            u.Pull = k < 0.75f ? Math.Clamp((k - 0.1f) / 0.45f, 0, 1) : 0;
            if (Look.GripOf(t.Look.Weapon) == Grip.Crossbow && i % 2 == 0) u.Cooldown = 3 * (1 - k * 0.8f); // every other man is still spanning
            if (k >= 0.75f) { u.Action = UnitAction.Recover; u.ActionTimer = 0.25f * (1 - k) / 0.25f; }
            Turn(MathF.PI / 2 - 0.7f);
            return;
        }
        if (part == 3) return; // at ease
        u.EnemyDist = 8;
        if (part == 2) return; // on guard, facing you
        Turn(part == 0 ? 0.55f : MathF.PI - 0.55f); // the pair face each other, a little open to you
        const float Act = 0.16f;
        float s = (time + i / 4 * 0.7f) % (t.Windup + Act + t.Recover + 0.6f);
        if (part == 1)
        {
            if (s > t.Windup * 0.5f && s < t.Windup + Act + 0.2f) { u.Action = UnitAction.Block; u.GuardDir = AttackDir.Right; }
            return;
        }
        u.Swing = (i / 4 % 2 == 0) ? AttackDir.Overhead : AttackDir.Right;
        u.ActiveDuration = Act;
        if (s < t.Windup) { u.Action = UnitAction.Windup; u.WindupDuration = t.Windup; u.ActionTimer = t.Windup - s; }
        else if ((s -= t.Windup) < Act) { u.Action = UnitAction.Active; u.ActionTimer = Act - s; u.SwingProgress = s / Act; }
        else if ((s -= Act) < t.Recover) { u.Action = UnitAction.Recover; u.ActionTimer = t.Recover - s; u.SwingProgress = 1; }
    }

    static string YardKey(Rectangle r, UnitType[] men, int palette, int forward) => $"{r}/{palette}/{forward}/{string.Join(',', men.Select(m => m.Id))}";

    /// The painted yard with its men, a name on it and how many wait.
    void YardScene(Rectangle r, Settlement? s, UnitType[] men, int palette, int forward, string title, string right)
    {
        Overflow.Box(r);
        yardRect = r;
        yardWant = (men, palette, forward);
        yardShown = true;
        yardAsked = YardKey(r, men, palette, forward);
        if (yardArt == null || yardFor != $"{s?.Id ?? -1}/{palette}")
        {
            yardFor = $"{s?.Id ?? -1}/{palette}";
            yardArt = new EventArt("yard" + (s?.Id ?? -1), "yard", EventSky.Golden, C.Winter, Style.Sides[palette]);
            yardTex ??= new Texture2D(ui.Sb.GraphicsDevice, EventArt.W, EventArt.H);
            yardTex.SetData(yardArt.Px);
        }
        // A band of the painting as wide as the scene is, its ground under the men's feet.
        int band = Math.Clamp(EventArt.W * r.Height / Math.Max(1, r.Width), 20, EventArt.H);
        ui.Sb.Draw(yardTex!, r, new Rectangle(0, Math.Clamp(66 - band * 55 / 100, 0, EventArt.H - band), EventArt.W, band), Color.White);
        if (yardStage?.Texture is { } tex) ui.Sb.Draw(tex, r, Color.White);
        if (title != "") ui.VGrad(new Rectangle(r.X, r.Y, r.Width, ui.U(26)), Color.Black * 0.7f, Color.Black * 0f, 2);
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
        int strip = ui.U(88), per = Math.Max(1, (int)Balance.Get().ArmyScale);
        var scene = new Rectangle(r.X, r.Y, r.Width, r.Height - strip - ui.U(8));
        int most = barred == null ? C.CanTake(ready, cost) : 0;
        int n = Math.Clamp(chosen.GetValueOrDefault(key, most), Math.Min(1, most), most);
        // One figure stands for a few men: the rank shows how deep the offer is, the step forward how much of it you take.
        int figures = Math.Clamp((ready + per - 1) / per, 1, YardFiles); // one stands even when none are ready: you see who it is
        int forward = ready == 0 ? 0 : (int)MathF.Ceiling(figures * n / (float)ready);
        YardScene(scene, s, Enumerable.Repeat(t, figures).ToArray(), palette, forward, t.Name.ToUpperInvariant(), ready > 0 ? $"{ready} READY" : "NO ONE LEFT");

        int y = scene.Bottom + ui.U(8);
        var who = new Rectangle(r.X, y, ui.U(264), strip);
        var k = Card(who, Style.Sides[palette].Cloth);
        for (int i = 0; i < Troops.MaxTier; i++) ui.Rect(new Rectangle(k.X + i * ui.U(8), k.Y - ui.U(4), ui.U(4), ui.U(4)), i < t.Tier ? Kit.Gilt : Color.White * 0.1f);
        ui.Text(kind, k.X + ui.U(56), k.Y - ui.U(4), Style.Dim, 1);
        TroopBars(t, k.X, k.Y + ui.U(12), k.Width);

        var buyBox = new Rectangle(r.Right - ui.U(232), y, ui.U(232), strip);
        var count = new Rectangle(who.Right + ui.U(8), y, buyBox.X - who.Right - ui.U(16), strip);
        Card(count);
        // - -  N  + +
        int bw = ui.U(32), cx = count.Center.X, by = count.Center.Y - ui.U(16);
        foreach (var (label, step, off) in new[] { ($"-{per * 3}", -per * 3, -112), ("-1", -1, -72), ("+1", 1, 40), ($"+{per * 3}", per * 3, 80) })
            if (ui.Button(new Rectangle(cx + ui.U(off), by, bw, ui.U(32)), label, step < 0 ? n > Math.Min(1, most) : n < most)) { chosen[key] = Math.Clamp(n + step, Math.Min(1, most), most); AudioEngine.Current?.Play(Cue.Click, 0.5f); }
        ui.TextC($"{n}", cx, by + ui.U(4), n > 0 ? Style.Text : Style.Dim, 3);

        string why = barred ?? (ready == 0 ? "NO ONE LEFT TO TAKE" : most == 0 ? C.FreeRoom == 0 ? "YOUR COMPANY IS FULL" : "NOT ENOUGH CROWNS" : "");
        if (why == "")
        {
            Price(buyBox.X + ui.U(4), buyBox.Y + ui.U(16), cost(n));
            string free = $"{C.FreeRoom} FREE";
            ui.TextR(free, buyBox.Right - ui.U(4), buyBox.Y + ui.U(16), Style.Dim, 1);
            ui.Icon("helm", buyBox.Right - ui.U(16) - ui.TW(free, 1), buyBox.Y + ui.U(16), Style.Dim, 1);
        }
        else { ui.Icon("chain", buyBox.X + ui.U(4), buyBox.Y + ui.U(12), Style.Warn, 1); int ly = buyBox.Y + ui.U(12); foreach (var line in ui.Wrap(why, buyBox.Width - ui.U(20)).Take(3)) { ui.Text(line, buyBox.X + ui.U(20), ly, Style.Warn, 1); ly += ui.U(12); } }
        if (ui.Gilded(new Rectangle(buyBox.X, buyBox.Bottom - ui.U(48), buyBox.Width, ui.U(48)), n > 0 ? $"SWEAR IN {n}" : "SWEAR IN", "", why == "" && n > 0))
        {
            var err = buy(n);
            note = err ?? "";
            if (err == null) { chosen.Remove(key); Swear($"+{n} SWORN IN"); }
        }
        if (ui.Hover(who)) ui.Tooltip(ui.Mouse.X, ui.Mouse.Y - ui.U(64), t.Name.ToUpperInvariant(), facts);
    }

    /// Recruit tab: local levies who will take your coin.
    void RecruitTab(Settlement s, Rectangle body)
    {
        var levy = Troops.Get(C.RecruitTroopFor(s));
        string people = s.Culture.Replace('_', ' ').ToUpperInvariant();
        TroopOffer(s, body, levy, Style.PaletteOf(s.Faction), $"TIER {Style.Numerals[levy.Tier]}", C.RecruitsForYou(s), n => C.LevyCost(s, n),
            new[] { "THEY JOIN A COMPANY OF THEIR KIND, OR FORM ONE", $"THEY TRAIN INTO THE {people} LINES" },
            s.ThreatUntil > C.S.Hours ? "VILLAGE THREATENED: NO RECRUITS" : null, n => C.RecruitLevies(s, n), $"levy{s.Id}");
    }

    /// Elites tab (tab id ESQUIRES; docs/pre-demo/NOBILITY.md N2): a castle's house sends noble recruits, on foot and mounted, with its own captains.
    void NoblesTab(Settlement s, Rectangle body)
    {
        int bw = (body.Width - ui.U(8)) / 2;
        bool allRide = Campaign.NobleTroop(s.Culture, false) == Campaign.NobleTroop(s.Culture, true);
        bool singleMounted = allRide && Troops.Get(Campaign.NobleTroop(s.Culture, false)).Mount != null;
        foreach (bool mounted in allRide ? Array.Empty<bool>() : new[] { false, true })
            if (ui.Button(new Rectangle(body.X + (mounted ? bw + ui.U(8) : 0), body.Y, bw, ui.U(24)), $"{(mounted ? "MOUNTED" : "ON FOOT")}: {Troops.Get(Campaign.NobleTroop(s.Culture, mounted)).Name.ToUpperInvariant()}", true, "", nobleMounted == mounted))
                nobleMounted = mounted;
        bool horse = allRide ? singleMounted : nobleMounted;
        var recruit = Troops.Get(Campaign.NobleTroop(s.Culture, horse));
        string line = Weapons.Of(recruit.Look.Weapon).Has("powder") ? "POWDER CADET TO PROVOST TO PROOFMASTER" : "ONLY THE NOBLE LINES: KNIGHTS AND ORDERS";
        int top = allRide ? 0 : ui.U(32);
        TroopOffer(s, new Rectangle(body.X, body.Y + top, body.Width, body.Height - top), recruit, Style.PaletteOf(s.Faction), "ELITE",
            s.Nobles, n => C.NobleCost(s, horse, n), new[] { line, "NO DRILL MAKES COMMON MEN NOBLE" },
            C.CannotRecruitNobles(s), n => C.RecruitNobles(s, horse, n), $"noble{s.Id}{horse}");
    }

    /// The Great Beast (Campaign/GreatBeast.cs): a Qadir town sells one, crew and all.
    void BeastTab(Settlement s, Rectangle body) =>
        TroopOffer(s, body, Troops.Get(Campaign.GreatBeast), Style.PaletteOf(s.Faction), "RARE", C.BeastReady(s) ? 1 : 0, n => n * Campaign.BeastPrice,
            new[] { "SOLD ONLY IN QADIR'S TOWNS", $"ANOTHER IS BROKEN IN AFTER {Campaign.BeastDays} DAYS" },
            null, _ => C.BuyGreatBeast(s), $"beast{s.Id}");

    /// Companies for hire: pick a company from the cards and look its men over in the yard.
    void MercenariesTab(Settlement s, Rectangle body)
    {
        var list = s.Mercenaries.Take(6).ToList();
        if (list.Count == 0)
        {
            YardScene(new Rectangle(body.X, body.Y, body.Width, body.Height), s, Array.Empty<UnitType>(), Style.PaletteOf(s.Faction), 0, "NO COMPANIES FOR HIRE", "NEW ONES COME EVERY WEEK");
            return;
        }
        hirePick = Math.Clamp(hirePick, 0, list.Count - 1);
        int cw = Math.Min(ui.U(216), (body.Width - ui.U(8) * (list.Count - 1)) / list.Count), ch = ui.U(128);
        int left = body.X + (body.Width - cw * list.Count - ui.U(8) * (list.Count - 1)) / 2;
        for (int i = 0; i < list.Count; i++)
        {
            var m = list[i];
            var card = new Rectangle(left + i * (cw + ui.U(8)), body.Y, cw, ch);
            bool sel = i == hirePick;
            ui.VGrad(card, sel ? Kit.Mul(Kit.Gilt, 0.3f) : Color.White * (ui.Hover(card) ? 0.09f : 0.04f), sel ? Kit.Mul(Kit.Gilt, 0.08f) : Color.White * 0.015f, 1);
            ui.Frame(card, sel ? Kit.Gilt : Color.White * 0.08f, ui.U(sel ? 2 : 1));
            PortraitWell(m.Type, new Rectangle(card.Center.X - ui.U(32), card.Y + ui.U(8), ui.U(64), ui.U(64)), 3);
            int ny = card.Y + ui.U(80);
            foreach (var line in ui.Wrap(m.Name.ToUpperInvariant(), cw - ui.U(8)).Take(2)) { ui.TextC(line, card.Center.X, ny, sel ? Kit.Gilt : Style.Text, 1); ny += ui.U(12); }
            int fy = card.Bottom - ui.U(20);
            ui.Icon("helm", card.X + ui.U(12), fy, Style.Dim, 1);
            ui.Text($"{m.Men}", card.X + ui.U(24), fy, Style.Text, 1);
            int cost = C.MercenaryPrice(m);
            Price(card.Right - ui.U(24) - ui.TW($"{cost}", 1), fy, cost);
            if (ui.Clicked(card) && !sel) { hirePick = i; AudioEngine.Current?.Play(Cue.Click, 0.5f); }
        }
        var c = list[hirePick];
        var stacks = c.Stacks.Where(x => x.Men > 0).ToList();
        int figures = c.Type.Class == UnitClass.Caster ? c.Men : Math.Min(YardFiles, c.Men);
        var men = Enumerable.Range(0, figures).Select(i => stacks[Math.Min(stacks.Count - 1, i * stacks.Count / figures)].Type).ToArray();
        int strip = ui.U(88);
        var scene = new Rectangle(body.X, body.Y + ch + ui.U(8), body.Width, body.Height - ch - strip - ui.U(16));
        YardScene(scene, s, men, 3, 0, stacks[0].Type.Name.ToUpperInvariant(), "");

        var info = new Rectangle(body.X, scene.Bottom + ui.U(8), ui.U(264), strip);
        var k = Card(info, Kit.Gilt);
        TroopBars(stacks[0].Type, k.X, k.Y + ui.U(8), k.Width);
        var buyBox = new Rectangle(body.Right - ui.U(232), info.Y, ui.U(232), strip);
        // Who is in it, in pictures; names on hover.
        var made = new Rectangle(info.Right + ui.U(8), info.Y, buyBox.X - info.Right - ui.U(16), strip);
        Card(made);
        int sx = made.X + ui.U(8);
        string? hover = null;
        foreach (var st in stacks.Take(4))
        {
            var port = new Rectangle(sx, made.Y + ui.U(8), ui.U(56), ui.U(56));
            PortraitWell(st.Type, port, 3);
            ui.TextC($"{st.Men}", port.Center.X, port.Bottom + ui.U(4), Style.Text, 1);
            if (ui.Hover(port)) hover = $"{st.Type.Name.ToUpperInvariant()} {Style.Numerals[st.Type.Tier]}";
            sx += ui.U(64);
        }
        int price = C.MercenaryPrice(c);
        if (C.S.Gold < price) ui.Text("NOT ENOUGH CROWNS", buyBox.X + ui.U(4), buyBox.Y + ui.U(16), Style.Warn, 1);
        else if (c.Honours.Count > 0) ui.TextFit(string.Join(", ", c.Honours.Select(h => Honours.Get(h)?.Name.ToUpperInvariant() ?? h)), buyBox.X + ui.U(4), buyBox.Y + ui.U(16), buyBox.Width - ui.U(8), Kit.Gilt, 1);
        if (ui.Gilded(new Rectangle(buyBox.X, buyBox.Bottom - ui.U(48), buyBox.Width, ui.U(48)), "HIRE", "", C.S.Gold >= price))
        {
            string name = c.Name.ToUpperInvariant();
            var err = C.Hire(s, c);
            note = err ?? "";
            if (err == null) Swear($"{name} MARCHES WITH YOU");
        }
        if (hover != null) ui.Tooltip(ui.Mouse.X, ui.Mouse.Y - ui.U(48), hover);
    }
}
