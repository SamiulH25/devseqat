using Microsoft.Xna.Framework;

namespace Ironfield;

/// MapScreen: your own town or castle. FIEF is a painted yard where each building stands on its plot (bare stakes until it
/// is built) and is picked by clicking it; GARRISON shows the men on the walls, with the companies under them.
partial class MapScreen
{
    string fiefPick = "";
    int wallScroll, withScroll;

    void FiefTab(Settlement s, Rectangle body)
    {
        FiefDials(s, new Rectangle(body.X, body.Y, body.Width, ui.U(56)));
        var defs = Campaign.BuildingDefs.Where(d => s.Kind == SettlementKind.Castle ? d.Castle : d.Town).ToList();
        var counter = new Rectangle(body.X, body.Bottom - ui.U(104), body.Width, ui.U(104));
        var yard = new Rectangle(body.X, body.Y + ui.U(72), body.Width, counter.Y - ui.U(16) - body.Y - ui.U(72));
        if (defs.All(d => d.Id != fiefPick)) fiefPick = defs.FirstOrDefault()?.Id ?? "";
        FiefYard(s, yard, defs);
        if (Campaign.BuildingOf(fiefPick) is { } pick) FiefCounter(s, counter, pick);
    }

    void FiefDials(Settlement s, Rectangle r)
    {
        float income = C.Income(s) + C.S.Settlements.Where(v => v.Province == s.Province && v.Kind == SettlementKind.Village && v.Owner == C.Player.Id).Sum(C.Income);
        float pd = C.ProsperityDrift(s);
        var (drift, why) = C.UnrestDrift(s);
        bool revolt = s.Unrest >= Campaign.RevoltAt;
        void Dial(int x, float v, Color c, string name, float d, bool good, string[] tip)
        {
            ui.Ring(new Vector2(x + ui.U(28), r.Y + ui.U(28)), ui.U(24), v / 100f, c, $"{v:0}");
            ui.Text(name, x + ui.U(64), r.Y + ui.U(12), Style.Text, 1);
            if (MathF.Abs(d) >= 0.005f) ui.Icon(d > 0 ? "up" : "down", x + ui.U(64), r.Y + ui.U(32), good ? Style.Ok : Style.Warn, 1);
            ui.Text($"{MathF.Abs(d):0.00}", x + ui.U(76), r.Y + ui.U(32), Style.Dim, 1);
            if (ui.Hover(new Rectangle(x, r.Y, ui.U(152), r.Height))) ui.Tooltip(x + ui.U(76), r.Bottom + ui.U(64), name, tip);
        }
        Dial(r.X, s.Prosperity, Style.Ok, "PROSPERITY", pd, pd >= 0, new[] { $"WILDNESS {C.WildnessOf(s.Province):0}%" });
        Dial(r.X + ui.U(168), s.Unrest, revolt ? Style.Bad : Style.Warn, revolt ? "REVOLT" : "UNREST", drift, drift <= 0,
            why.Count == 0 ? new[] { "THE PEOPLE ARE CONTENT." } : why.ToArray());
        ui.Icon("coin", r.X + ui.U(336), r.Y + ui.U(12), Kit.Gilt, 2);
        ui.Text($"{income:0}", r.X + ui.U(360), r.Y + ui.U(12), Kit.Gilt, 2);
        ui.Text("A WEEK", r.X + ui.U(336), r.Y + ui.U(32), Style.Dim, 1);

        ui.Text("TAXES", r.Right - ui.U(264), r.Y + ui.U(4), Style.Dim, 1);
        string[] tips = { "INCOME -30%. CALMER.", "AS THEY STAND.", "INCOME +35%. UNREST." };
        for (int i = 0; i < 3; i++)
        {
            var b = new Rectangle(r.Right - ui.U(264) + i * ui.U(88), r.Y + ui.U(20), ui.U(88), ui.U(32));
            if (ui.Button(b, Campaign.TaxNames[i], true, "", s.Tax == i)) note = C.SetTax(s, i) ?? "";
            if (ui.Hover(b)) ui.Tooltip(b.Center.X, b.Bottom + ui.U(48), Campaign.TaxNames[i], tips[i]);
        }
    }

    void FiefYard(Settlement s, Rectangle r, List<BuildingDef> defs)
    {
        Overflow.Box(r);
        var cloth = Style.Sides[Style.PaletteOf(s.Faction)].Cloth;
        ui.VGrad(r, new Color(70, 84, 120), new Color(196, 160, 128), ui.U(4));
        ui.Hills(r, r.Y + ui.U(56), ui.U(24), 3, new Color(70, 78, 80), ui.U(4));
        ui.VGrad(new Rectangle(r.X, r.Y + ui.U(64), r.Width, r.Height - ui.U(64)), new Color(96, 108, 62), new Color(62, 70, 40), ui.U(4));
        int cols = 3, rows = Math.Max(1, (defs.Count + cols - 1) / cols), pw = r.Width / cols, ph = (r.Height - ui.U(8)) / rows;
        for (int i = 0; i < defs.Count; i++)
        {
            var d = defs[i];
            var plot = new Rectangle(r.X + i % cols * pw + ui.U(8), r.Y + ui.U(4) + i / cols * ph, pw - ui.U(16), ph - ui.U(4));
            bool hover = ui.Hover(plot), picked = d.Id == fiefPick;
            int ground = plot.Bottom - ui.U(20), lv = Campaign.Level(s, d.Id);
            ui.Rect(new Rectangle(plot.X + ui.U(24), ground - ui.U(4), plot.Width - ui.U(48), ui.U(8)), new Color(122, 100, 68));
            if (picked || hover) ui.Frame(plot, Kit.Gilt * (picked ? 1 : 0.4f), ui.U(picked ? 4 : 1));
            int tall = Math.Min(ui.U(112), ground - plot.Y - ui.U(4));
            var art = new Rectangle(plot.Center.X - tall * 3 / 4, ground - tall, tall * 3 / 2, tall);
            BuildingArt(d.Id, art, cloth, ghost: lv == 0); // unbuilt: its shape, faint, so you know what would stand here
            if (s.Building == d.Id) Scaffold(art);
            string name = d.Name.ToUpperInvariant();
            int nw = ui.TW(name, 1) + ui.U(16);
            var sign = new Rectangle(plot.Center.X - nw / 2, plot.Bottom - ui.U(16), nw, ui.U(16));
            ui.Rect(sign, Kit.IronDark * 0.9f);
            ui.TextC(name, plot.Center.X, sign.Y + ui.U(4), picked ? Kit.Gilt : lv > 0 ? Style.Text : Style.Dim, 1);
            for (int k = 0; k < d.Max; k++) ui.Rect(new Rectangle(plot.Right - ui.U(12), plot.Bottom - ui.U(20) - k * ui.U(12), ui.U(8), ui.U(8)), k < lv ? Kit.Gilt : Kit.IronDark);
            if (ui.Clicked(plot)) fiefPick = d.Id;
        }
        ui.Frame(r, Kit.GiltDark, ui.U(2));
    }

    /// A scaffold over a plot while the masons work.
    void Scaffold(Rectangle r)
    {
        var wood = Kit.StallPlank;
        foreach (int x in new[] { r.X + ui.U(12), r.Center.X, r.Right - ui.U(16) }) ui.Rect(new Rectangle(x, r.Y + r.Height / 4, ui.U(4), r.Height * 3 / 4), wood);
        for (int i = 1; i < 4; i++) ui.Rect(new Rectangle(r.X + ui.U(8), r.Bottom - r.Height * i / 5, r.Width - ui.U(16), ui.U(4)), wood);
        ui.Icon("hammer", r.Center.X - ui.U(12), r.Y + r.Height / 8, Kit.Gilt, 3);
    }

    void BuildingArt(string id, Rectangle r, Color cloth, bool ghost)
    {
        int g = r.Bottom, x = r.X, w = r.Width, h = r.Height;
        Color stone = new(146, 140, 132), dark = new(44, 34, 30), timber = new(150, 108, 70), thatch = new(178, 140, 70),
            tile = new(150, 66, 50), slate = new(78, 82, 100), lit = new(250, 196, 96);
        // The art is drawn on a 104 x 96 sheet stretched over the plot.
        void Box(int dx, int up, int bw, int bh, Color c) => ui.Rect(new Rectangle(x + dx * w / 104, g - up * h / 96, (dx + bw) * w / 104 - dx * w / 104, up * h / 96 - (up - bh) * h / 96),
            ghost ? Color.Lerp(c, new Color(120, 132, 110), 0.8f) * 0.55f : c);
        void Roof(int dx, int up, int bw, int rise, Color c)
        {
            for (int i = 0; i < rise; i += 4)
                Box(dx + bw * i / rise / 2, up + i + 4, Math.Max(4, bw - bw * i / rise), 4, i % 8 == 0 ? c : Kit.Mul(c, 0.85f));
        }
        void House(int dx, int bw, int wall, Color walls, Color roof)
        {
            Box(dx, wall, bw, wall, walls); Box(dx, wall, bw, 4, Kit.Mul(walls, 0.7f));
            Box(dx + bw / 2 - 6, 18, 12, 18, dark);
            Box(dx + 8, wall - 10, 8, 8, lit); Box(dx + bw - 16, wall - 10, 8, 8, lit);
            Roof(dx - 4, wall, bw + 8, 28, roof);
        }
        switch (id)
        {
            case "walls":
                Box(8, 36, 88, 36, stone);
                for (int i = 8; i < 96; i += 16) Box(i, 44, 8, 8, stone);
                foreach (int t in new[] { 0, 80 }) { Box(t, 56, 24, 56, Kit.Mul(stone, 0.86f)); Roof(t - 4, 56, 32, 20, slate); Box(t + 8, 36, 8, 12, dark); }
                Box(40, 28, 24, 28, dark); for (int i = 44; i < 64; i += 8) Box(i, 28, 2, 28, stone * 0.6f);
                break;
            case "watchtower":
                foreach (int px in new[] { 36, 64 }) Box(px, 56, 4, 56, timber);
                for (int y = 16; y < 56; y += 16) Box(36, y, 32, 4, timber);
                Box(28, 64, 48, 12, Kit.Mul(timber, 0.8f)); Roof(24, 64, 56, 16, tile); Box(48, 60, 8, 6, lit);
                break;
            case "market":
                for (int i = 0; i < 3; i++)
                {
                    int dx = i * 36;
                    Box(dx, 32, 4, 32, timber); Box(dx + 26, 32, 4, 32, timber); Box(dx - 2, 16, 34, 12, timber);
                    for (int k = 0; k < 32; k += 8) Box(dx - 2 + k, 44, 8, 14, k % 16 == 0 ? cloth : Kit.Parchment);
                    for (int k = 2; k < 26; k += 10) Box(dx + k, 22, 6, 6, i == 0 ? tile : i == 1 ? lit : thatch);
                }
                break;
            case "granary":
                foreach (int px in new[] { 20, 48, 76 }) Box(px, 10, 8, 10, stone);
                Box(14, 46, 76, 36, timber); for (int i = 22; i < 90; i += 8) Box(i, 46, 2, 36, Kit.Mul(timber, 0.7f));
                Roof(8, 46, 88, 30, thatch); Box(44, 40, 16, 24, dark); Box(48, 24, 8, 8, thatch);
                break;
            case "stables":
                Box(0, 36, 104, 36, timber); Roof(-4, 36, 112, 22, thatch);
                for (int i = 8; i < 100; i += 32) { Box(i, 28, 22, 28, dark); Box(i + 6, 22, 10, 10, new Color(132, 86, 54)); Box(i, 14, 22, 4, Kit.Mul(timber, 1.2f)); }
                break;
            case "chapel":
                House(8, 56, 32, stone, slate);
                Box(68, 56, 24, 56, Kit.Mul(stone, 0.9f)); Roof(66, 56, 28, 24, slate);
                Box(78, 92, 4, 14, Kit.Gilt); Box(74, 88, 12, 4, Kit.Gilt); Box(76, 42, 8, 14, lit);
                break;
            case "kennel":
                foreach (int dx in new[] { 8, 56 }) { Box(dx, 22, 40, 22, timber); Roof(dx - 4, 22, 48, 18, tile); Box(dx + 12, 16, 16, 16, dark); }
                Box(46, 14, 12, 10, new Color(120, 88, 60)); Box(54, 20, 8, 8, new Color(120, 88, 60));
                break;
            case "yard":
                for (int i = 0; i <= 96; i += 16) Box(i, 16, 4, 16, timber);
                Box(0, 12, 100, 3, timber);
                foreach (int dx in new[] { 20, 68 }) { Box(dx + 6, 44, 4, 44, timber); Box(dx - 4, 34, 24, 4, timber); Box(dx + 2, 56, 12, 12, thatch); Box(dx, 42, 16, 18, thatch); }
                Box(50, 56, 2, 56, timber); Box(52, 56, 14, 12, cloth);
                break;
            default: // barracks, and any building added later
                House(8, 88, 34, id == "barracks" ? stone : timber, tile);
                Box(2, 60, 2, 60, timber); Box(4, 60, 14, 12, cloth);
                break;
        }
    }

    void FiefCounter(Settlement s, Rectangle r, BuildingDef d)
    {
        ui.Rect(r, Color.Black * 0.3f);
        int x = r.X + ui.U(16), lv = Campaign.Level(s, d.Id);
        ui.Text(d.Name.ToUpperInvariant(), x, r.Y + ui.U(12), Style.Text, 2);
        ui.Pips(new Rectangle(x, r.Y + ui.U(36), ui.U(24) * d.Max, ui.U(8)), lv / (float)Math.Max(1, d.Max), Kit.Gilt, d.Max);
        if (ui.Hover(new Rectangle(x, r.Y, ui.U(200), ui.U(48)))) ui.Tooltip(x + ui.U(120), r.Y, d.Name.ToUpperInvariant(), ui.Wrap(d.Text.ToUpperInvariant(), ui.U(240)).ToArray());
        DrawFiefHosting(s, x, r.Bottom - ui.U(40), ui.U(440));

        var pay = new Rectangle(r.Right - ui.U(240), r.Bottom - ui.U(56), ui.U(232), ui.U(48));
        bool can = C.CanBuild(s, d, out string why, out int cost);
        if (Campaign.BuildingOf(s.Building) is { } doing)
        {
            float left = MathF.Max(0, (s.BuildUntil - (float)C.S.Hours) / 24);
            ui.TextFitC($"{doing.Name.ToUpperInvariant()}: {left:0.0} DAYS", pay.Center.X, r.Y + ui.U(12), pay.Width, Kit.Gilt, 1);
            ui.Gauge(new Rectangle(pay.X, r.Y + ui.U(24), pay.Width, ui.U(8)), Math.Clamp(1 - left / Math.Max(1, doing.Days), 0, 1), Kit.Gilt);
        }
        else if (lv < d.Max && !can) ui.TextFitC(why, pay.Center.X, pay.Y - ui.U(16), pay.Width, Style.Warn, 1);
        else if (can) CoinTag(pay.Center.X, pay.Y - ui.U(24), cost, true);
        if (ui.Gilded(pay, lv >= d.Max ? "BUILT" : lv > 0 ? "IMPROVE" : "BUILD", "", can)) note = C.Build(s, d.Id) ?? "WORK BEGINS";
    }

    void GarrisonTab(Settlement s, Rectangle body)
    {
        float income = C.Income(s) + C.S.Settlements.Where(v => v.Province == s.Province && v.Kind == SettlementKind.Village).Sum(C.Income);
        int men = s.Garrison.Sum(g => g.Men);
        var strip = new Rectangle(body.X, body.Bottom - ui.U(56), body.Width, ui.U(56));
        var cards = new Rectangle(body.X, strip.Y - ui.U(176), body.Width, ui.U(160));
        var scene = new Rectangle(body.X, body.Y, body.Width, cards.Y - ui.U(16) - body.Y);
        var types = s.Garrison.Select(g => g.Type).ToArray();
        // One figure for every few men, the companies in turn.
        var figures = s.Garrison.SelectMany(g => Enumerable.Repeat(g.Type, Math.Max(1, g.Men / 12))).Take(YardFiles).ToArray();
        YardScene(scene, s, figures, Style.PaletteOf(s.Faction), 0, men == 0 ? "THE WALLS ARE BARE" : "ON THE WALLS", $"{men} MEN");

        int half = (cards.Width - ui.U(16)) / 2;
        WallCards(s, new Rectangle(cards.X, cards.Y, half, cards.Height));
        WithCards(s, new Rectangle(cards.X + half + ui.U(16), cards.Y, half, cards.Height));

        ui.Icon("coin", strip.X, strip.Y + ui.U(20), Kit.Gilt, 2);
        ui.Text($"{income:0}/WK", strip.X + ui.U(24), strip.Y + ui.U(24), Kit.Gilt, 1);
        ui.Icon("wheat", strip.X + ui.U(96), strip.Y + ui.U(20), Style.Text, 2);
        ui.Text($"{s.Supplies:0} DAYS", strip.X + ui.U(120), strip.Y + ui.U(24), s.Supplies < 5 ? Style.Warn : Style.Text, 1);

        ui.Text("KEEP AT", strip.X + ui.U(216), strip.Y + ui.U(4), Style.Dim, 1);
        int i = 0;
        foreach (var (label, share) in new[] { ("NORMAL", 0f), ("HALF", 0.5f), ("FULL", 1f) })
            if (ui.Button(new Rectangle(strip.X + ui.U(216) + i++ * ui.U(80), strip.Y + ui.U(16), ui.U(80), ui.U(32)), label, true, "", MathF.Abs(s.GarrisonTarget - share) < 0.01f))
                s.GarrisonTarget = share;

        var (quote, cost) = C.GarrisonQuote(s, 20);
        var pay = new Rectangle(strip.Right - ui.U(240), strip.Bottom - ui.U(48), ui.U(232), ui.U(48));
        if (quote > 0) CoinTag(pay.X - ui.U(40), pay.Y + ui.U(16), cost, C.S.Gold >= cost);
        if (ui.Gilded(pay, quote > 0 ? $"RECRUIT {quote}" : "NO RECRUITS", "", quote > 0 && C.S.Gold >= cost)) note = C.RecruitGarrison(s, 20) ?? "";
    }

    const int WallSlots = 4;

    /// A company as a card: who they are, how many, and what you may do with them.
    Rectangle CompanyCard(Rectangle half, int slot, UnitType type, int palette, string name, int men)
    {
        int w = (half.Width - ui.U(8) * (WallSlots - 1)) / WallSlots;
        var card = new Rectangle(half.X + slot * (w + ui.U(8)), half.Y + ui.U(16), w, half.Height - ui.U(16));
        ui.VGrad(card, Color.White * 0.06f, Color.White * 0.02f, 1);
        PortraitWell(type, new Rectangle(card.Center.X - ui.U(24), card.Y + ui.U(8), ui.U(48), ui.U(48)), palette);
        int y = card.Y + ui.U(60);
        foreach (var line in ui.Wrap(name.ToUpperInvariant(), w - ui.U(8)).Take(2)) { ui.TextFitC(line, card.Center.X, y, w - ui.U(8), Style.Text, 1); y += ui.U(12); }
        ui.TextC($"{men} MEN", card.Center.X, card.Y + ui.U(88), Style.Dim, 1);
        return card;
    }

    void WallCards(Settlement s, Rectangle r)
    {
        ui.Text("ON THE WALLS", r.X, r.Y, Kit.Gilt, 1);
        var list = s.Garrison.ToList();
        wallScroll = Scroll(r, wallScroll, list.Count);
        if (list.Count == 0) ui.Text("NO ONE", r.X, r.Y + ui.U(32), Style.Dim, 1);
        for (int i = 0; i < WallSlots && i + wallScroll < list.Count; i++)
        {
            var g = list[i + wallScroll];
            var card = CompanyCard(r, i, g.Type, Style.PaletteOf(s.Faction), g.Name, g.Men);
            var take = new Rectangle(card.X + ui.U(4), card.Bottom - ui.U(28), card.Width - ui.U(8), ui.U(24));
            if (ui.Button(take, "TAKE")) note = C.Withdraw(g, s) ?? "";
            if (C.GarrisonPromotion(g) is var (_, _, ready, price) && ui.Button(new Rectangle(take.X, take.Y - ui.U(28), take.Width, ui.U(24)), $"RAISE {ready}", C.S.Gold >= price, $"{price}"))
                note = C.PromoteGarrison(s, g) ?? "";
        }
    }

    void WithCards(Settlement s, Rectangle r)
    {
        ui.Text("WITH YOU", r.X, r.Y, Kit.Gilt, 1);
        var list = C.Player.Companies.ToList();
        withScroll = Scroll(r, withScroll, list.Count);
        for (int i = 0; i < WallSlots && i + withScroll < list.Count; i++)
        {
            var c = list[i + withScroll];
            var card = CompanyCard(r, i, c.Main?.Type ?? UnitType.Captain, C.PlayerPalette, c.Name, c.Men);
            if (ui.Button(new Rectangle(card.X + ui.U(4), card.Bottom - ui.U(28), card.Width - ui.U(8), ui.U(24)), "STATION", list.Count > 1)) note = C.Station(c, s) ?? "";
        }
    }

    /// The wheel moves a row of cards that does not fit, with how many more lie that way.
    int Scroll(Rectangle r, int at, int count)
    {
        int wheel = ms.ScrollWheelValue - pms.ScrollWheelValue;
        if (wheel != 0 && ui.Hover(r)) at -= Math.Sign(wheel);
        at = Math.Clamp(at, 0, Math.Max(0, count - WallSlots));
        if (count > WallSlots) ui.TextR($"{at + 1}-{at + WallSlots} OF {count}", r.Right, r.Y, Style.Dim, 1);
        return at;
    }
}
