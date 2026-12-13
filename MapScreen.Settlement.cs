using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Ironfield;

/// MapScreen: the settlement screen's tabs (train, recruit, market, food, rest, contracts, fief). The street they open from is
/// MapScreen.Street.cs; the pieces they are built from (cards, stats, the rail of tabs) are in MapScreen.Town.cs.
partial class MapScreen
{
    readonly Dictionary<string, Texture2D> sceneArt = new();

    /// A band of the event painting `scene`, in the colours of the place.
    void SceneArt(Rectangle r, Settlement s, string scene)
    {
        int palette = Style.PaletteOf(s.Faction);
        string key = $"{scene}/{s.Id}/{palette}/{C.Winter}";
        if (!sceneArt.TryGetValue(key, out var tex))
        {
            tex = new Texture2D(ui.Sb.GraphicsDevice, EventArt.W, EventArt.H);
            tex.SetData(new EventArt(scene + s.Id, scene, EventSky.Golden, C.Winter, Style.Sides[palette]).Px);
            sceneArt[key] = tex;
        }
        Overflow.Box(r);
        int band = Math.Clamp(EventArt.W * r.Height / Math.Max(1, r.Width), 20, EventArt.H);
        ui.Sb.Draw(tex, r, new Rectangle(0, (EventArt.H - band) / 2, EventArt.W, band), Color.White);
        ui.Frame(r, Kit.GiltDark, ui.U(2));
    }

    /// The open tab's body, drawn into `body` (the street's business panel, MapScreen.Street.cs).
    void TabBody(Settlement s, Rectangle body)
    {
        // The tabs with only a few rows open on a painting of what is done there, the rows under it.
        var (scene, tall) = tab switch
        {
            "HARBOUR" => ("sea", 304), "TRAIN" => ("yard", 256), "REST" => ("men_song", 240),
            "WORKSHOP" => ("smith_offer", 232), "CAPTIVES" => ("prisoners_trouble", 232), "FORAGE" => ("village", 264), _ => ("", 0),
        };
        if (tall > 0)
        {
            var band = new Rectangle(body.X, body.Y, body.Width, ui.U(tall));
            if (tab != "TRAIN") SceneArt(band, s, scene);
            else // the men who would drill stand in the yard themselves
                YardScene(band, s, C.Player.Companies.SelectMany(k => k.Stacks).Where(k => k.Men > 0).SelectMany(k => Enumerable.Repeat(k.Type, Math.Max(1, k.Men / 10))).Take(YardFiles).ToArray(),
                    C.PlayerPalette, 0, "THE DRILL YARD", "");
            body = new Rectangle(body.X, body.Y + ui.U(tall + 16), body.Width, body.Height - ui.U(tall + 16));
        }
        switch (tab)
        {
            case "RECRUIT": RecruitTab(s, body); break;
            case "ESQUIRES": NoblesTab(s, body); break;
            case "BEAST": BeastTab(s, body); break;
            case "MERCENARIES": MercenariesTab(s, body); break;
            case "TAVERN": TavernTab(s, body); break;
            case "HALL": HallTab(s, body); break;
            case "MARKET": MarketTab(s, body); break;
            case "ARMOURER": ArmourerWell(s, body); break;
            case "WORKSHOP": WorkshopTab(s, body); break;
            case "TRAIN": TrainTab(s, body); break;
            case "MUSTER": MusterTab(s, body); break;
            case "REST": RestTab(s, body); break;
            case "FOOD": FoodTab(s, body); break;
            case "FORAGE": ForageTab(s, body); break;
            case "CAPTIVES": CaptivesTab(s, body); break;
            case "GARRISON": GarrisonTab(s, body); break;
            case "FIEF": FiefTab(s, body); break;
            case "CONTRACT": ContractTab(s, body); break;
            case "ELDERS": EldersTab(s, body); break;
            case "HARBOUR": HarbourTab(s, body); break;
            case "TOURNAMENT": TournamentTab(s, body); break;
            case "ARENA": ArenaTab(s, body); break;
            case "FAIR": FairTab(s, body); break;
            case "HUNT": HuntTab(s, body); break;
            case "SMUGGLE": SmuggleTab(s, body); break;
        }
    }

    /// The tabs a place shows: what its kind offers, less the ones with nothing in them now (no company for hire, no
    /// prisoners to sell), plus its chapter house and, if it is your fief, the fief's own.
    string[] TownTabs(Settlement s, bool fief)
    {
        var tabs = s.Kind switch
        {
            SettlementKind.Village when C.Refuses(s) => new[] { "FORAGE" },
            SettlementKind.Village => new[] { "RECRUIT", "FOOD", "FORAGE", "REST", "ELDERS" },
            SettlementKind.Castle when C.Refuses(s) => new[] { "HALL", "CAPTIVES", "CONTRACT" },
            SettlementKind.Castle => new[] { "MUSTER", "TRAIN", "ARMOURER", "ARENA", "HALL", "ESQUIRES", "REST", "CAPTIVES", "CONTRACT" },
            _ => new[] { "TRAIN", "RECRUIT", "MERCENARIES", "ARENA", "TAVERN", "HALL", "MARKET", "ARMOURER", "WORKSHOP", "FOOD", "REST", "CAPTIVES", "CONTRACT" },
        };
        if (Campaign.SellsBeast(s) && !C.Refuses(s)) tabs = tabs.Append("BEAST").ToArray();
        return tabs.Where(t => t switch { "MERCENARIES" => s.Mercenaries.Count > 0, "CAPTIVES" => C.PrisonerCount > 0, _ => true })
            .Concat(C.OpenGatheringAt(s, GatheringKind.Tournament) != null && !C.Refuses(s) ? new[] { "TOURNAMENT" } : Array.Empty<string>())
            .Concat(C.OpenGatheringAt(s, GatheringKind.Hunt) != null && !C.Refuses(s) ? new[] { "HUNT" } : Array.Empty<string>())
            .Concat(C.GatheringAt(s) is { Kind: GatheringKind.Fair } && !C.Refuses(s) ? new[] { "FAIR" } : Array.Empty<string>())
            .Concat(s.Kind != SettlementKind.Village && (s.Besieged || s.Unrest >= 50) ? new[] { "SMUGGLE" } : Array.Empty<string>())
            .Concat(C.IsPort(s) && !C.Refuses(s) ? new[] { "HARBOUR" } : Array.Empty<string>())
            .Concat(C.ChapterAt(s) != null ? new[] { "CHAPTER" } : Array.Empty<string>())
            .Concat(fief ? new[] { "FIEF", "GARRISON" } : Array.Empty<string>()).ToArray();
    }

    /// Harbour tab (docs/archive/WORLDMAP.md WM7): the ports ships sail to from here, a card each: whose it is and where it lies,
    /// how long at sea, the fare for the whole company.
    void HarbourTab(Settlement s, Rectangle body)
    {
        int y = Heading(body.X, body.Y, body.Width, "SHIPS SAIL FROM HERE TO", $"PASSAGE FOR {C.Player.Men + C.Player.Wounded} MEN");
        foreach (var (to, lane) in C.Sailings(s).OrderBy(x => x.Lane.Length))
        {
            int rh = ui.U(56);
            if (y + rh > body.Bottom) break;
            var row = new Rectangle(body.X, y, body.Width, rh - ui.U(6));
            Card(row, SideColor(to.Faction), true);
            ui.Shield(new Rectangle(row.X + ui.U(10), row.Y + ui.U(7), ui.U(30), ui.U(36)), C.ArmsOver(to));
            int tx = row.X + ui.U(50), tw = row.Right - ui.U(196) - tx;
            ui.TextFit(to.Name.ToUpperInvariant(), tx, row.Y + ui.U(5), tw, Style.Text, 2);
            ui.TextFit($"{to.KindWord} {OfRealm(to.Faction)}, TO THE {Campaign.Bearing(s.Pos, to.Pos).ToUpperInvariant()}", tx, row.Y + ui.U(23), tw, Style.Dim, 1);
            float hours = C.SailHours(lane), days = hours / 24;
            string time = hours < 24 ? $"{hours:0} HOURS AT SEA" : $"{days:0.#} DAYS AT SEA";
            ui.Icon("clock", tx, row.Bottom - ui.U(13), Style.Dim, 1);
            ui.Text(time, tx + ui.U(11), row.Bottom - ui.U(13), Style.Dim, 1);
            if (C.Player.Food < days) ui.Text($"YOU CARRY {C.Player.Food:0} DAYS OF FOOD", tx + ui.U(22) + ui.TW(time, 1), row.Bottom - ui.U(13), Style.Bad, 1);
            string? why = C.CannotSail(s, to);
            if (ui.Button(new Rectangle(row.Right - ui.U(180), row.Center.Y - ui.U(13), ui.U(172), ui.U(26)), why ?? "SAIL", why == null, why == null ? $"{C.Fare(lane)}" : ""))
            {
                note = C.Sail(s, to) ?? "";
                if (C.Sailing) { panel = PanelKind.None; follow = true; if (speed == 0) speed = 1; }
            }
            y += rh;
        }
    }

    /// A row in a town list: a faint plate that lights under the mouse.
    void TownRow(Rectangle row) => ui.Rect(row, Color.White * (ui.Hover(row) ? 0.07f : 0.03f));

    /// A portrait in a framed well tinted with a side's cloth.
    void PortraitWell(UnitType t, Rectangle port, int palette)
    {
        ui.VGrad(port, Kit.Mul(Style.Sides[palette].Cloth, 0.5f), Kit.IronDark, 2);
        ui.Portrait(t, port, Math.Max(1, port.Height / ui.U(36)) * ui.S);
        ui.Frame(port, Color.Black * 0.6f, ui.U(1));
    }

    /// A troop's fighting numbers as icons: damage, armour, speed.
    void TroopStats(UnitType t, int x, int y)
    {
        foreach (var (icon, v) in new[] { ("sword", $"{t.Damage:0}"), ("shield", $"{Armour.Shown(t.Armor):0}"), ("boot", $"{t.Speed:0.0}") })
        { ui.Icon(icon, x, y, Style.Dim, 1); ui.Text(v, x + ui.U(11), y, Style.Text, 1); x += ui.U(40); }
    }

    /// Train tab: promote men with enough XP up their line; each row shows the man he is and the man he becomes.
    void TrainTab(Settlement s, Rectangle body)
    {
        int y = Heading(body.X, body.Y, body.Width, "THE DRILL YARD", "MEN WITH THE XP RISE UP THEIR LINE"), rh = ui.U(52);
        foreach (var (c, st) in C.Player.Companies.SelectMany(c => c.Stacks.Select(st => (c, st))).OrderByDescending(x => x.st.Ready).ToList())
        {
            if (y + rh - ui.U(4) > body.Bottom) break;
            var row = new Rectangle(body.X, y, body.Width, rh - ui.U(4));
            var nextIds = st.Type.UpgradesTo.Where(to => C.CanEnterLine(C.Player, c, st.Troop, to, out _)).ToList();
            bool top = nextIds.Count == 0, ready = st.Ready > 0;
            Card(row, ready ? Kit.Gilt : null, true);
            int ph = row.Height - ui.U(8), px = row.X + ui.U(8);
            PortraitWell(st.Type, new Rectangle(px, row.Y + ui.U(4), ph, ph), 2);
            if (!top)
            {
                ui.Text(">", px + ph + ui.U(6), row.Center.Y - ui.U(7), ready ? Kit.Gilt : Style.Dim, 2);
                var next = new Rectangle(px + ph + ui.U(22), row.Y + ui.U(4), ph, ph);
                PortraitWell(Troops.Get(nextIds[0]), next, 2);
                if (!ready) ui.Rect(next, Kit.IronDark * 0.55f);
                if (nextIds.Count > 1) ui.Text($"+{nextIds.Count - 1}", next.Right + ui.U(3), next.Bottom - ui.U(9), Style.Dim, 1);
            }
            int tx = px + ph * 2 + ui.U(44), tw = row.Right - ui.U(250) - tx;
            ui.TextFit($"{st.Men} {st.Type.Name.ToUpperInvariant()} {Style.Numerals[st.Type.Tier]}{(st.Type.Noble ? " [NOBLE]" : "")}", tx, row.Y + ui.U(6), tw, st.Type.Noble ? Kit.Gilt : Style.Text, 1);
            string sub = c.Name.ToUpperInvariant();
            if (!top)
            {
                var nt = Troops.Get(nextIds[0]);
                var gains = new List<string>();
                if (nt.MaxHp > st.Type.MaxHp) gains.Add($"+{nt.MaxHp - st.Type.MaxHp:0} HP");
                if (nt.Damage > st.Type.Damage) gains.Add($"+{nt.Damage - st.Type.Damage:0} DMG");
                if (nt.Armor > st.Type.Armor) gains.Add($"+{Armour.Shown(nt.Armor - st.Type.Armor):0} ARM");
                if (nt.Mount != null && st.Type.Mount == null) gains.Add("MOUNTED");
                if (nt.Look.Shield is not ("" or "none") && st.Type.Look.Shield is "" or "none") gains.Add("SHIELD");
                sub = $"{sub}  >  {nt.Name.ToUpperInvariant()} {Style.Numerals[nt.Tier]}" + (gains.Count > 0 ? $" ({string.Join(", ", gains.Take(3))})" : "");
            }
            ui.TextFit(sub, tx, row.Y + ui.U(18), tw, Style.Dim, 1);
            bool nobleBlocked = top && st.Type.UpgradesTo.Any(to => !C.CanEnterLine(C.Player, c, st.Troop, to, out var rsn) && rsn == "NOBLE BIRTH ONLY");
            if (top) ui.TextFit(nobleBlocked ? "NOBLE BIRTH ONLY — KNIGHT NAMED VETERANS ON THE ROLL" : "AT THE TOP OF ITS LINE", tx, row.Y + ui.U(31), tw, nobleBlocked ? Kit.Gilt * 0.85f : Style.Dim, 1);
            else
            {
                ui.Gauge(new Rectangle(tx, row.Y + ui.U(32), Math.Min(tw, ui.U(260)), ui.U(6)), st.PoolCap <= 0 ? 0 : st.Xp / st.PoolCap, ready ? Kit.Gilt : Style.Friendly);
                ui.Text($"{st.Xp:0} / {st.PoolCap:0} XP", tx + Math.Min(tw, ui.U(260)) + ui.U(8), row.Y + ui.U(31), Style.Dim, 1);
                int bx = row.Right - ui.U(236);
                ui.Text($"{st.Ready}", bx, row.Y + ui.U(10), ready ? Kit.Gilt : Style.Dim, 2);
                ui.Text("READY", bx, row.Y + ui.U(28), Style.Dim, 1);
                if (ui.Button(new Rectangle(row.Right - ui.U(158), row.Center.Y - ui.U(13), ui.U(150), ui.U(26)), "PROMOTE...", ready, "", ready))
                { upgrading = c; upStack = st; panel = PanelKind.Upgrade; note = ""; }
            }
            y += rh;
        }
    }

    /// Rest tab: the fit and the wounded as one bar, how fast they heal here, and the two ways to wait.
    void RestTab(Settlement s, Rectangle body)
    {
        bool town = s.Kind == SettlementKind.Town;
        int fit = C.Player.Men, hurt = C.Player.Wounded, all = Math.Max(1, fit + hurt);
        float coh = C.Player.Companies.Count == 0 ? 0 : C.Player.Companies.Average(k => k.Cohesion);
        var card = new Rectangle(body.X, body.Y, body.Width, ui.U(132));
        var c = Card(card, hurt > 0 ? Style.Warn : Style.Ok);
        ui.Ring(new Vector2(c.X + ui.U(44), c.Y + ui.U(46)), ui.U(36), fit / (float)all, hurt > 0 ? Style.Warn : Style.Ok, $"{hurt}", "WOUNDED");
        int tx = c.X + ui.U(104), tw = c.Right - tx;
        ui.Text(town ? "A TOWN'S BEDS AND BARBERS" : s.Kind == SettlementKind.Castle ? "A COLD BILLET" : "BARNS AND STRAW", tx, c.Y, Style.Text, 2);
        var bar = new Rectangle(tx, c.Y + ui.U(24), tw, ui.U(12));
        int fw = (int)(bar.Width * (fit / (float)all));
        ui.Rect(bar, Color.Black * 0.5f);
        ui.VGrad(new Rectangle(bar.X, bar.Y, fw, bar.Height), Style.Ok, Kit.Mul(Style.Ok, 0.6f), 1);
        if (hurt > 0) ui.VGrad(new Rectangle(bar.X + fw, bar.Y, bar.Width - fw, bar.Height), Style.Warn, Kit.Mul(Style.Warn, 0.6f), 1);
        ui.Frame(bar, Color.Black * 0.6f, ui.U(1));
        ui.Text($"{fit} FIT", tx, bar.Bottom + ui.U(4), Style.Ok, 1);
        ui.TextR($"{hurt} WOUNDED", bar.Right, bar.Bottom + ui.U(4), hurt > 0 ? Style.Warn : Style.Dim, 1);
        int oy = bar.Bottom + ui.U(22), half = tw / 2;
        ui.Text("HEALING", tx, oy + ui.U(4), Style.Dim, 1);
        for (int i = 0; i < 3; i++) ui.Icon("up", tx + ui.U(54) + i * ui.U(17), oy, i < (town ? 3 : 1) ? Style.Ok : new Color(52, 56, 64), 2);
        ui.Text(town ? "FAST" : "SLOW", tx + ui.U(110), oy + ui.U(4), town ? Style.Ok : Style.Warn, 1);
        ui.Text("COHESION", tx + half, oy + ui.U(4), Style.Dim, 1);
        ui.Gauge(new Rectangle(tx + half + ui.U(60), oy + ui.U(4), half - ui.U(96), ui.U(7)), Math.Clamp(coh / 25f, 0, 1), Style.Friendly);
        ui.TextR($"{coh:0}", c.Right, oy + ui.U(4), Style.Text, 1);
        Outcome(tx, oy + ui.U(22), tw, "heart", town ? "RESTING IN A TOWN ALSO RESTORES COHESION, UP TO 20" : "NO COHESION GAIN HERE - REST IN A TOWN FOR UP TO 20", town ? 1 : 0);
        int by = card.Bottom + ui.U(12), bw = (body.Width - ui.U(12)) / 2;
        if (BigButton(new Rectangle(body.X, by, bw, ui.U(44)), "clock", "REST 1 DAY")) { C.Rest(24); note = $"RESTED. WOUNDED: {C.Player.Wounded}"; }
        if (BigButton(new Rectangle(body.X + bw + ui.U(12), by, bw, ui.U(44)), "heart", "REST UNTIL HEALED", hurt > 0, "", hurt > 0))
        {
            for (int d = 0; d < 10 && C.Player.Wounded > 0 && C.Encounter == null; d++) C.Rest(24);
            note = $"RESTED. WOUNDED: {C.Player.Wounded}";
        }
        // Each company: its fit and wounded as a bar, its cohesion beside it.
        int y = Heading(body.X, by + ui.U(56), body.Width - ui.U(170), "YOUR COMPANIES"), n = 0, colW = (body.Width - ui.U(12)) / 2;
        var campB = new Rectangle(body.Right - ui.U(160), by + ui.U(50), ui.U(160), ui.U(18));
        if (ui.Button(campB, "SEE THE CAMP", note: ctl.Name(Act.CampScreen))) { OpenScreen(PanelKind.Camp); campMan = null; return; } // C5: the men at rest
        foreach (var k in C.Player.Companies)
        {
            var row = new Rectangle(body.X + n % 2 * (colW + ui.U(12)), y + n / 2 * ui.U(34), colW, ui.U(30));
            n++;
            if (row.Bottom > body.Bottom) break;
            Card(row, k.Wounded > 0 ? Style.Warn : null);
            PortraitWell(k.Main?.Type ?? UnitType.Captain, new Rectangle(row.X + ui.U(5), row.Y + ui.U(3), ui.U(24), ui.U(24)), 2);
            ui.TextFit(k.Name.ToUpperInvariant(), row.X + ui.U(34), row.Y + ui.U(4), row.Width - ui.U(170), Style.Text, 1);
            int m = Math.Max(1, k.Men + k.Wounded), mw = row.Width - ui.U(250), mf = mw * k.Men / m;
            ui.Rect(new Rectangle(row.X + ui.U(34), row.Y + ui.U(17), mw, ui.U(6)), Color.Black * 0.5f);
            ui.Rect(new Rectangle(row.X + ui.U(34), row.Y + ui.U(17), mf, ui.U(6)), Kit.Mul(Style.Ok, 0.85f));
            if (k.Wounded > 0) ui.Rect(new Rectangle(row.X + ui.U(34) + mf, row.Y + ui.U(17), mw - mf, ui.U(6)), Style.Warn);
            ui.Text(k.Wounded > 0 ? $"{k.Wounded} HURT" : $"{k.Men} FIT", row.X + ui.U(40) + mw, row.Y + ui.U(16), k.Wounded > 0 ? Style.Warn : Style.Dim, 1);
            ui.Icon("heart", row.Right - ui.U(96), row.Y + ui.U(5), Style.Friendly, 1);
            ui.Gauge(new Rectangle(row.Right - ui.U(84), row.Y + ui.U(6), ui.U(76), ui.U(5)), Math.Clamp(k.Cohesion / 25f, 0, 1), Style.Friendly);
            ui.TextR($"COHESION {k.Cohesion:0}", row.Right - ui.U(8), row.Y + ui.U(16), Style.Dim, 1);
        }
    }

    /// Food tab: the larder as three weeks of days (a lot under the mouse shows what it would add), then three lots to buy.
    void FoodTab(Settlement s, Rectangle body)
    {
        float days = C.Player.Food;
        var lots = new[] { (Days: 3, Name: "BREAD AND CHEESE", Loaves: 1), (Days: 7, Name: "GRAIN AND SALT PORK", Loaves: 2), (Days: 14, Name: "A WAGON OF STORES", Loaves: 3) };
        int cw = (body.Width - ui.U(24)) / 3, cy = body.Y + ui.U(120), preview = 0;
        Rectangle Lot(int i) => new(body.X + i * (cw + ui.U(12)), cy, cw, Math.Min(ui.U(150), body.Bottom - cy));
        for (int i = 0; i < 3; i++) if (ui.Hover(Lot(i))) preview = lots[i].Days;
        var top = Card(new Rectangle(body.X, body.Y, body.Width, ui.U(108)), days < 3 ? Style.Bad : Style.Ok);
        ui.Ring(new Vector2(top.X + ui.U(40), top.Y + ui.U(40)), ui.U(32), Math.Clamp(days / 14f, 0, 1), days < 3 ? Style.Bad : Style.Ok, $"{days:0}", "DAYS");
        int tx = top.X + ui.U(96), tw = top.Right - tx;
        ui.TextFit($"{C.Season.ToUpperInvariant()}{(C.Winter ? ": MEN EAT HALF AGAIN AS MUCH" : "")}", tx, top.Y, tw, C.Winter ? Style.Warn : Style.Text, 2);
        const int cells = 21;
        int gap = ui.U(3), cellW = (tw - gap * (cells - 1)) / cells;
        for (int i = 0; i < cells; i++)
        {
            var cell = new Rectangle(tx + i * (cellW + gap), top.Y + ui.U(24), cellW, ui.U(16));
            bool have = i < (int)days, more = !have && i < (int)days + preview;
            ui.Rect(cell, have ? (days < 3 ? Style.Bad : Kit.Gilt) : more ? Kit.Mul(Style.Ok, 0.75f) : Color.White * 0.07f);
            if (have || more) ui.Rect(new Rectangle(cell.X, cell.Bottom - ui.U(4), cell.Width, ui.U(4)), Color.Black * 0.25f);
            if (i % 7 == 6) ui.TextR($"{(i + 1) / 7} WEEK{(i > 6 ? "S" : "")}", cell.Right, cell.Bottom + ui.U(3), Style.Dim, 1);
        }
        int oy = top.Y + ui.U(62);
        Outcome(tx, oy, tw / 2 - ui.U(8), "skull", "STARVING MEN LOSE COHESION, THEN DESERT", days < 3 ? -1 : 0);
        if (C.PrisonerCount > 0) Outcome(tx + tw / 2, oy, tw / 2 - ui.U(110), "chain", $"YOUR {C.PrisonerCount} PRISONERS EAT TOO", -1);
        if (C.CannotSellFood(s, 3) == null)
        {
            int pay = C.FoodSellPrice(3);
            if (ui.Button(new Rectangle(top.Right - ui.U(104), oy - ui.U(2), ui.U(104), ui.U(22)), $"SELL 3D +{pay}C"))
                note = C.SellFood(s, 3) ?? $"SOLD 3 DAYS FOR {pay}C";
        }
        for (int i = 0; i < 3; i++)
        {
            var k = Card(Lot(i), Kit.GiltDark, true);
            for (int j = 0; j < lots[i].Loaves; j++) ui.Icon("bread", k.X + j * ui.U(32), k.Y, Kit.Gilt, 4);
            ui.Text($"+{lots[i].Days} DAYS", k.X, k.Y + ui.U(36), Kit.Gilt, 3);
            ui.TextFit(lots[i].Name, k.X, k.Y + ui.U(62), k.Width, Style.Dim, 1);
            int price = C.FoodPrice(lots[i].Days);
            if (ui.Button(new Rectangle(k.X, k.Bottom - ui.U(26), k.Width, ui.U(26)), "BUY", C.S.Gold >= price, $"{price}")) note = C.BuyFood(lots[i].Days) ?? "BOUGHT";
        }
    }

    /// Workshop tab (docs/archive/SIEGECRAFT.md A4): light engines for your train; each takes a crew from a foot company in battle.
    void WorkshopTab(Settlement s, Rectangle body)
    {
        var train = C.Player.Train;
        var top = Card(new Rectangle(body.X, body.Y, body.Width, ui.U(50)), Kit.GiltDark);
        ui.Text("YOUR TRAIN", top.X, top.Y, Kit.Gilt, 1);
        int cx = top.X;
        foreach (var g in train.GroupBy(id => id)) cx += ui.Chip(cx, top.Y + ui.U(14), $"{g.Count()} {Engines.Get(g.Key).Name.ToUpperInvariant()}", Style.Text, "hammer") + ui.U(4);
        if (train.Count == 0) ui.Text("NO ENGINES YET", top.X, top.Y + ui.U(16), Style.Dim, 1);
        Stat(top.Right - ui.U(120), top.Y, "boot", $"-{train.Count * Campaign.TrainDrag * 100:0}%", "MARCH SPEED", train.Count > 0 ? Style.Warn : Style.Dim);
        int half = (body.Width - ui.U(12)) / 2, y = body.Y + ui.U(60);
        Outcome(body.X, y, half, "helm", "ENGINES FIGHT IN ASSAULTS, NOT IN THE FIELD");
        Outcome(body.X + half + ui.U(12), y, half, "skull", "A LOST ASSAULT LOSES THE TRAIN", -1);
        y += ui.U(24);
        float far = Math.Max(1, Campaign.TrainDefs.Max(d => d.Range));
        int n = 0;
        foreach (var def in Campaign.TrainDefs)
        {
            var row = new Rectangle(body.X + n % 2 * (half + ui.U(12)), y + n / 2 * ui.U(110), half, ui.U(102));
            n++;
            if (row.Bottom > body.Bottom) break;
            int owned = train.Count(id => id == def.Id);
            var k = Card(row, owned > 0 ? Kit.Gilt : null, true);
            int tw = k.Width - ui.U(130);
            ui.TextFit(def.Name.ToUpperInvariant(), k.X, k.Y, tw - ui.U(46), Style.Text, 2);
            if (owned > 0) ui.TextR($"OWNED {owned}", k.X + tw, k.Y + ui.U(4), Kit.Gilt, 1);
            int dy = k.Y + ui.U(18);
            foreach (var line in ui.Wrap(def.Line.ToUpperInvariant(), tw).Take(2)) { ui.Text(line, k.X, dy, Style.Dim, 1); dy += ui.U(11); }
            int sx = k.X, sy2 = k.Y + ui.U(44);
            foreach (var (icon, v) in new[] { ("arrow", $"{def.Range:0} M"), ("helm", $"CREW {def.Crew}"), ("spear", $"THROUGH {def.Pierce}") })
            { ui.Icon(icon, sx, sy2, Style.Dim, 1); ui.Text(v, sx + ui.U(11), sy2, Style.Text, 1); sx += ui.U(22) + ui.TW(v, 1); }
            ui.Text("RANGE", k.X, k.Y + ui.U(60), Style.Dim, 1);
            ui.Gauge(new Rectangle(k.X + ui.U(38), k.Y + ui.U(61), tw - ui.U(38), ui.U(6)), def.Range / far, Style.Friendly);
            var why = C.CannotBuyEngine(s, def.Id);
            var buy = new Rectangle(k.Right - ui.U(120), k.Y + ui.U(2), ui.U(120), ui.U(26));
            if (ui.Button(buy, "BUY", why == null, $"{def.Cost:0}")) note = C.BuyEngine(s, def.Id) ?? "BOUGHT";
            if (why != null && ui.Hover(buy)) note = why;
            if (ui.Button(new Rectangle(buy.X, buy.Bottom + ui.U(6), buy.Width, ui.U(26)), "SELL", owned > 0, $"{def.Cost / 2:0}")) note = C.SellEngine(def.Id) ?? "SOLD";
        }
    }

    /// Forage tab: take food from a village by force; what it gains and costs you as pictured lines.
    void ForageTab(Settlement s, Rectangle body)
    {
        bool foe = C.Refuses(s), spent = s.ThreatUntil > C.S.Hours;
        var card = new Rectangle(body.X, body.Y, body.Width, ui.U(124));
        var c = Card(card, foe ? Style.Bad : Style.Warn);
        ui.Icon("wheat", c.X + ui.U(6), c.Y + ui.U(10), Kit.Gilt, 7);
        int tx = c.X + ui.U(76), tw = c.Right - tx;
        ui.Text(foe ? "AN ENEMY VILLAGE" : "TAKE IT BY FORCE", tx, c.Y, Style.Text, 2);
        ui.Text(foe ? "ITS PEOPLE BAR THEIR DOORS." : "YOUR MEN CAN TAKE WHAT THEY NEED.", tx, c.Y + ui.U(20), Style.Dim, 1);
        int y = c.Y + ui.U(38);
        y = Outcome(tx, y, tw, "bread", "A WEEK OF FOOD", 1);
        y = Outcome(tx, y, tw, "helm", "THE VILLAGE GIVES NO RECRUITS FOR A WEEK", -1);
        if (foe) Outcome(tx, y, tw, "sword", "RAIDING AN ENEMY'S VILLAGE COUNTS IN THE WAR", 1);
        else Outcome(tx, y, tw, "star", "-5 RENOWN: YOUR LIEGE'S PEOPLE WILL REMEMBER IT", -1);
        if (BigButton(new Rectangle(body.X, card.Bottom + ui.U(12), ui.U(320), ui.U(44)), "wheat", spent ? "ALREADY STRIPPED" : "FORAGE", !spent)) note = C.Forage(s) ?? "FORAGED";
    }

    /// Captives tab: the prisoners by kind with what they fetch, and the lords you hold, each under his realm's arms.
    void CaptivesTab(Settlement s, Rectangle body)
    {
        int y = Heading(body.X, body.Y, body.Width, "PRISONERS", $"{C.PrisonerCount} HELD");
        if (C.PrisonerCount == 0)
        {
            var e = Card(new Rectangle(body.X, y, body.Width, ui.U(40)));
            ui.Icon("chain", e.X, e.Y + ui.U(3), Style.Dim, 2);
            ui.TextFit("NONE. MEN CAPTURED IN BATTLE ARE KEPT UNTIL YOU SELL THEM HERE.", e.X + ui.U(24), e.Y + ui.U(7), e.Width - ui.U(24), Style.Dim, 1);
            y += ui.U(52);
        }
        else
        {
            var sale = Card(new Rectangle(body.Right - ui.U(230), y, ui.U(230), ui.U(84)), Kit.Gilt);
            ui.Icon("coin", sale.X, sale.Y + ui.U(2), Kit.Gilt, 3);
            ui.Text($"{C.PrisonerValue:0}", sale.X + ui.U(28), sale.Y + ui.U(5), Kit.Gilt, 2);
            ui.Text("CROWNS FOR THEM ALL", sale.X, sale.Y + ui.U(27), Style.Dim, 1);
            if (ui.Button(new Rectangle(sale.X, sale.Bottom - ui.U(24), sale.Width, ui.U(24)), "SELL THEM ALL")) note = C.SellPrisoners(s) ?? "SOLD";
            int gw = ui.U(164), cols = Math.Max(1, (body.Width - ui.U(240)) / (gw + ui.U(6))), i = 0;
            foreach (var g in C.Player.Prisoners.Take(cols * 2))
            {
                var cell = new Rectangle(body.X + i % cols * (gw + ui.U(6)), y + i / cols * ui.U(44), gw, ui.U(38));
                var t = Troops.Get(g.Troop);
                Card(cell);
                PortraitWell(t, new Rectangle(cell.X + ui.U(4), cell.Y + ui.U(4), ui.U(30), ui.U(30)), 3);
                ui.Text($"{g.Count}", cell.X + ui.U(40), cell.Y + ui.U(5), Style.Text, 2);
                ui.TextFit(t.Name.ToUpperInvariant(), cell.X + ui.U(40), cell.Y + ui.U(24), gw - ui.U(44), Style.Dim, 1);
                i++;
            }
            if (C.Player.Prisoners.Count > cols * 2) ui.Text($"+{C.Player.Prisoners.Count - cols * 2} MORE KINDS", body.X, y + ui.U(90), Style.Dim, 1);
            y += ui.U(104);
        }
        y = Heading(body.X, y, body.Width, "LORDS YOU HOLD FOR RANSOM");
        if (C.Player.Captives.Count == 0)
        {
            var e = Card(new Rectangle(body.X, y, body.Width, ui.U(40)));
            ui.Icon("crown", e.X, e.Y + ui.U(3), Style.Dim, 2);
            ui.TextFit("NONE. A LORD BEATEN BY YOUR HAND MAY BE TAKEN.", e.X + ui.U(24), e.Y + ui.U(7), e.Width - ui.U(24), Style.Dim, 1);
        }
        foreach (int id in C.Player.Captives.ToList())
        {
            if (C.PartyById(id) is not Party lord || y + ui.U(40) > body.Bottom) continue;
            var row = new Rectangle(body.X, y, body.Width, ui.U(40));
            Card(row, SideColor(lord.Faction), true);
            ui.Shield(new Rectangle(row.X + ui.U(10), row.Y + ui.U(5), ui.U(25), ui.U(30)), C.ArmsOf(lord));
            ui.TextFit(lord.Name.ToUpperInvariant(), row.X + ui.U(44), row.Y + ui.U(7), row.Width - ui.U(520), Style.Text, 2);
            ui.Text(C.FactionNames[lord.Faction].ToUpperInvariant(), row.X + ui.U(44), row.Y + ui.U(26), SideColor(lord.Faction), 1);
            if (C.CharacterOf(lord) is Character held && ui.Button(new Rectangle(row.Right - ui.U(462), row.Y + ui.U(7), ui.U(82), ui.U(26)), "TALK")) { OpenTalk(held, PanelKind.Settlement); return; }
            if (ui.Button(new Rectangle(row.Right - ui.U(372), row.Y + ui.U(7), ui.U(200), ui.U(26)), "RANSOM", true, $"{C.LordRansom(lord)}")) note = C.RansomLord(lord, s) ?? "RANSOMED";
            if (ui.Button(new Rectangle(row.Right - ui.U(164), row.Y + ui.U(7), ui.U(156), ui.U(26)), "SET FREE", true, "+RENOWN")) C.FreeLord(lord);
            y += ui.U(46);
        }
    }

    /// Mercenaries tab: companies for hire.
    /// Market tab: unified buy/sell trading post (MapScreen.Market.cs).
    void MarketTab(Settlement s, Rectangle body) => MarketWell(s, body);

    /// Your accepted contracts, under the overview map.
    void Contracts()
    {
        questTop = ui.H - ui.U(10);
        if (C.S.Contracts.Count == 0) { questTop = StoryCard(questTop); return; }
        // One quest only (docs/archive/PLAYTEST.md PT3): the pinned one, else any ready to turn in, else soonest due.
        var show = C.S.Contracts.FirstOrDefault(c => c.Id == C.S.PinnedQuest) ?? C.S.Contracts.OrderByDescending(c => c.Ready).ThenBy(c => c.Deadline).First();
        int more = C.S.Contracts.Count - 1;
        int w = ui.U(270), x = ui.U(10);
        var lines = new List<string> { ui.Fit(show.Text.ToUpperInvariant(), w - ui.U(16)) };
        int h = ui.U(37) + lines.Count * ui.U(13) + (more > 0 ? ui.U(14) : 0), y = ui.H - h - ui.U(10);
        var r = new Rectangle(x, y, w, h);
        questTop = y;
        ui.Panel(r);
        ui.Block(r);
        ui.Text(show.Ready ? "READY TO TURN IN" : show.Id == C.S.PinnedQuest ? "PINNED QUEST" : "QUEST", x + ui.U(8), y + ui.U(6), show.Ready ? Style.Ok : Style.Accent, 1);
        ui.TextR(ctl.First(Act.QuestsScreen), r.Right - ui.U(8), y + ui.U(6), Style.Dim, 1);
        if (ui.Clicked(r)) OpenScreen(PanelKind.Quests);
        if (more > 0) ui.Text($"+{more} MORE ON THE QUESTS SCREEN", x + ui.U(8), r.Bottom - ui.U(13), Kit.Gilt, 1);
        y += ui.U(20);
        foreach (var c in new[] { show })
        {
            foreach (var t in lines) { ui.Text(t, x + ui.U(8), y, Style.Text, 1); y += ui.U(13); }
            y -= ui.U(11);
            bool open = c.Ready || C.Untimed(c); // done, the pay waits; a brigand king's bounty waits for him
            float days = open ? float.MaxValue : (c.Deadline - (float)C.S.Hours) / 24;
            // Reward and time as on the quests screen: a coin, a clock.
            int qx = x + ui.U(8);
            if (c.Reward > 0) { ui.Icon("coin", qx, y + ui.U(11), Kit.Gilt, 1); ui.Text($"{c.Reward:0}", qx + ui.U(11), y + ui.U(11), Kit.Gilt, 1); qx += ui.U(18) + ui.TW($"{c.Reward:0}", 1); }
            ui.Icon("clock", qx, y + ui.U(11), days < 2 ? Style.Warn : Style.Dim, 1);
            string extra = c.Ready ? $"  RETURN TO {C.TurnInPlaceName(c).ToUpperInvariant()}" : c.Kind switch { "defend" => $"  {c.Progress:0}/24 H", "militia" => $"  {c.Progress:0}/{Campaign.MilitiaHours} H", _ => c.Then != null ? "  MORE TO DO" : "" };
            ui.Text((open ? "NO LIMIT" : days < 2 ? $"{days:0.0} DAYS" : $"{days:0} DAYS") + extra, qx + ui.U(11), y + ui.U(11), c.Ready ? Style.Ok : days < 2 ? Style.Warn : Style.Text, 1);
            y += ui.U(26);
        }
        questTop = StoryCard(questTop - ui.U(6));
    }
}
