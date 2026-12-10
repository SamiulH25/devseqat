using Microsoft.Xna.Framework;

namespace Ironfield;

/// MapScreen: the unified town MARKET tab — left pane buys trade goods, gear, horses, wagons and provisions from the town;
/// right pane sells anything from your baggage (goods, unworn gear instances, surplus horses, wagons, provisions).
partial class MapScreen
{
    int mktBuyTab, mktSellTab, mktBuyScroll, mktSellScroll;
    static readonly string[] MarketCats = { "ALL", "GOODS", "GEAR", "STORES" };

    sealed record MarketBuyEntry(string Kind, string Id, GearItem? Gear, int Stock, int Price);
    sealed record MarketSellEntry(string Kind, string Id, GearItem? Gear, int Count, int Price, bool Wanted, bool Worn);

    void MarketWell(Settlement s, Rectangle body)
    {
        C.EnsureMarketStock(s);
        int footH = ui.U(22), gap = ui.U(10);
        int paneH = body.Height - footH - ui.U(6);
        int half = (body.Width - gap) / 2;

        var left = Well(new Rectangle(body.X, body.Y, half, paneH), $"BUY FROM {s.Name.ToUpperInvariant()}", Kit.Gilt);
        var right = Well(new Rectangle(body.X + half + gap, body.Y, body.Width - half - gap, paneH), "SELL FROM YOUR BAGGAGE", Kit.Gilt);

        MarketBuyPane(s, left);
        MarketSellPane(s, right);
        MarketFooter(s, new Rectangle(body.X, body.Bottom - footH, body.Width, footH));
    }

    List<MarketBuyEntry> BuildBuyEntries(Settlement s)
    {
        var list = new List<MarketBuyEntry>();
        bool wantGoods = mktBuyTab is 0 or 1;
        bool wantGear = mktBuyTab is 0 or 2;
        bool wantStores = mktBuyTab is 0 or 3;

        if (wantStores)
        {
            list.Add(new("horse", "horse", null, s.Horses, C.HorsePrice));
            list.Add(new("wagon", "wagon", null, Math.Max(0, Balance.Get().MaxWagons - C.Player.Wagons), Balance.Get().WagonPrice));
            list.Add(new("food", "food", null, 99, C.FoodPrice(3)));
            if (s.Owner == C.Player.Id && Campaign.Level(s, "kennel") > 0)
                list.Add(new("hounds", "war_hounds", null, s.Hounds, C.HoundPrice));
        }
        if (wantGoods)
        {
            var stock = C.MarketGoodsStock(s);
            foreach (var gk in Campaign.GoodsKinds)
                if (stock.TryGetValue(gk.Id, out int n) && n > 0)
                    list.Add(new("goods", gk.Id, null, n, C.GoodsBuyPrice(gk, s)));
        }
        if (wantGear)
        {
            foreach (var item in C.MarketGearStock(s).OrderBy(i => Array.IndexOf(Gear.Slots, Gear.Get(i.Def).Slot)).ThenBy(i => Gear.Get(i.Def).Cost))
                if (Gear.Find(item.Def) is GearDef g)
                    list.Add(new("gear", g.Id, item, 1, Campaign.PriceOf(g, item.Quality, item.Marks.Count)));
        }
        return list;
    }

    List<MarketSellEntry> BuildSellEntries(Settlement s)
    {
        var list = new List<MarketSellEntry>();
        bool wantGoods = mktSellTab is 0 or 1;
        bool wantGear = mktSellTab is 0 or 2;
        bool wantStores = mktSellTab is 0 or 3;
        string wanted = C.WantedGoods(s);

        if (wantGoods)
        {
            foreach (var gk in Campaign.GoodsKinds)
                if (C.S.Goods.TryGetValue(gk.Id, out int n) && n > 0)
                    list.Add(new("goods", gk.Id, null, n, C.GoodsPrice(gk, s), gk.Id == wanted, false));
        }
        if (wantGear)
        {
            // Unworn gear first (ready to sell), then worn gear (clearly badged so players can take off & sell).
            var bag = C.Captain.Baggage.Where(i => Gear.Find(i.Def) is GearDef g && !g.Free)
                .OrderBy(i => Campaign.IsWorn(C.Captain, i) ? 1 : 0)
                .ThenBy(i => (int)i.Quality)
                .ThenByDescending(i => Campaign.SellPrice(Gear.Get(i.Def), i));
            foreach (var item in bag)
            {
                var g = Gear.Get(item.Def);
                list.Add(new("gear", g.Id, item, 1, Campaign.SellPrice(g, item), false, Campaign.IsWorn(C.Captain, item)));
            }
        }
        if (wantStores)
        {
            if (C.Player.Horses > 0) list.Add(new("horse", "horse", null, C.Player.Horses, C.HorseSellPrice, false, false));
            if (C.Player.Wagons > 0) list.Add(new("wagon", "wagon", null, C.Player.Wagons, Balance.Get().WagonPrice / 2, false, false));
            if (C.Player.Food >= 3) list.Add(new("food", "food", null, (int)C.Player.Food, C.FoodSellPrice(3), false, false));
        }
        return list;
    }

    void MarketBuyPane(Settlement s, Rectangle c)
    {
        if (ui.WordTabs(c.X, c.Y, MarketCats, mktBuyTab) is int nt and >= 0) { mktBuyTab = nt; mktBuyScroll = 0; }
        var entries = BuildBuyEntries(s);
        int top = c.Y + ui.U(22), rh = ui.U(36), barH = ui.U(20);
        int listH = c.Bottom - top - barH - ui.U(2);
        int vis = Math.Max(1, listH / rh);
        int maxScroll = Math.Max(0, entries.Count - vis);
        var area = new Rectangle(c.X, top, c.Width, listH);
        int wheel = ms.ScrollWheelValue - pms.ScrollWheelValue;
        if (wheel != 0 && ui.Hover(area)) mktBuyScroll = Math.Clamp(mktBuyScroll - Math.Sign(wheel), 0, maxScroll);
        mktBuyScroll = Math.Clamp(mktBuyScroll, 0, maxScroll);

        if (entries.Count == 0)
            ui.TextFit("NOTHING OF THIS KIND FOR SALE THIS WEEK.", c.X + ui.U(2), top + ui.U(8), c.Width - ui.U(4), Style.Dim, 1);

        int y = top;
        for (int i = mktBuyScroll; i < entries.Count && i < mktBuyScroll + vis; i++)
        {
            MarketBuyRow(s, entries[i], new Rectangle(c.X, y, c.Width, rh - ui.U(3)));
            y += rh;
        }
        MarketScrollBar(new Rectangle(c.X, c.Bottom - barH, c.Width, barH), ref mktBuyScroll, maxScroll, $"{entries.Count} LISTED");
    }

    void MarketBuyRow(Settlement s, MarketBuyEntry e, Rectangle r)
    {
        TownRow(r);
        int sSize = r.Height - ui.U(6);
        var sbox = new Rectangle(r.X + ui.U(3), r.Y + ui.U(3), sSize, sSize);
        ui.Rect(sbox, Color.Black * 0.45f);
        int tx = sbox.Right + ui.U(6);

        if (e.Kind == "goods")
        {
            var gk = Campaign.GoodsOf(e.Id);
            ui.Frame(sbox, Kit.Mul(Kit.Gilt, 0.45f), ui.U(1));
            ui.GoodsSprite(gk.Id, Kit.Inset(sbox, ui.U(2)));
            int bw = ui.U(44), b5x = r.Right - ui.U(3) - bw, b1x = b5x - bw - ui.U(3);
            int tw = b1x - tx - ui.U(6);
            ui.TextFit($"{gk.Name.ToUpperInvariant()} (X{e.Stock})", tx, r.Y + ui.U(5), tw, Style.Text, 1);
            ui.TextFit($"{e.Price}C EACH . BASE {gk.Value}C", tx, r.Y + ui.U(18), tw, Kit.Gilt, 1);
            int by = r.Center.Y - ui.U(10), bh = ui.U(20);
            if (ui.Button(new Rectangle(b1x, by, bw, bh), "+1", C.CannotBuyGoods(s, gk.Id, 1) == null))
                note = C.BuyGoods(s, gk.Id, 1) ?? $"BOUGHT 1 {gk.Name.ToUpperInvariant()}";
            int lot5 = Math.Min(5, e.Stock);
            if (ui.Button(new Rectangle(b5x, by, bw, bh), $"+{lot5}", C.CannotBuyGoods(s, gk.Id, lot5) == null))
                note = C.BuyGoods(s, gk.Id, lot5) ?? $"BOUGHT {lot5} {gk.Name.ToUpperInvariant()}";
            if (ui.Hover(new Rectangle(r.X, r.Y, b1x - r.X, r.Height)))
                ui.Tooltip(r.Center.X, r.Y - ui.U(2), gk.Name.ToUpperInvariant(), new[] { $"BUY FOR {e.Price} CROWNS A LOT ({e.Stock} IN STOCK).", "SELL FOR MORE IN TOWNS THAT WANT IT, OR USE AT A SMITH." });
            return;
        }
        if (e.Kind == "gear" && e.Gear is GearItem item && Gear.Find(item.Def) is GearDef g)
        {
            var qcol = MakeColour(item.Quality);
            ui.Frame(sbox, Kit.Mul(qcol, 0.65f), ui.U(1));
            ui.GearSprite(g, Kit.Inset(sbox, ui.U(2)), C.PlayerPalette);
            int bw = ui.U(66), bx = r.Right - ui.U(3) - bw;
            int tw = bx - tx - ui.U(6);
            string title = Campaign.ItemName(item, g).ToUpperInvariant();
            if (item.Marks.Count > 0 && Effects.Has(item.Marks[0])) title += " *";
            ui.TextFit(title, tx, r.Y + ui.U(5), tw, qcol, 1);
            string sub = $"{e.Price}C . {GearStats(g, Campaign.TierOf(g, item))}";
            ui.TextFit(sub, tx, r.Y + ui.U(18), tw, Style.Dim, 1);
            string? why = C.CannotBuyMarketGear(s, item);
            var btn = new Rectangle(bx, r.Center.Y - ui.U(10), bw, ui.U(20));
            if (ui.Button(btn, "BUY", why == null))
                note = C.BuyMarketGear(s, item, equipNow: false) ?? $"BOUGHT {Campaign.ItemName(item, g).ToUpperInvariant()}";
            if (ui.Hover(r))
            {
                var lines = new List<string> { GearStats(g, Campaign.TierOf(g, item)), $"PRICE: {e.Price} CROWNS." };
                var cmp = Compare(g, Campaign.TierOf(g, item));
                if (cmp.Count > 0) lines.Add(string.Join("  ", cmp.Select(x => x.Text)) + " VS WORN");
                foreach (var m in item.Marks.Where(Effects.Has).Select(Effects.Get))
                    lines.AddRange(ui.Wrap($"{m.Name.ToUpperInvariant()}: {m.Line.ToUpperInvariant()}", ui.U(210)));
                if (why != null) lines.Add(why);
                else if (C.CannotUse(g, Campaign.TierOf(g, item)) is string need) lines.Add($"NOTE: {need} TO WEAR");
                ui.Tooltip(r.Center.X, r.Y - ui.U(2), Campaign.ItemName(item, g).ToUpperInvariant(), lines.ToArray());
            }
            return;
        }
        // Stores: horses, wagons, food, war hounds.
        int by2 = r.Center.Y - ui.U(10), bh2 = ui.U(20), bw2 = ui.U(46);
        int b2x = r.Right - ui.U(3) - bw2, b1x2 = b2x - bw2 - ui.U(3), tw2 = b1x2 - tx - ui.U(6);
        switch (e.Kind)
        {
            case "horse":
                ui.Frame(sbox, Kit.Mul(Kit.Gilt, 0.45f), ui.U(1));
                ui.StoreSprite("horse", Kit.Inset(sbox, ui.U(2)));
                ui.TextFit($"HORSES ({s.Horses} STOCK)", tx, r.Y + ui.U(5), tw2, Style.Text, 1);
                ui.TextFit($"{C.HorsePrice}C EACH . YOU HAVE {C.Player.Horses}", tx, r.Y + ui.U(18), tw2, Kit.Gilt, 1);
                if (ui.Button(new Rectangle(b1x2, by2, bw2, bh2), "+1", s.Horses > 0 && C.S.Gold >= C.HorsePrice))
                    note = C.BuyHorses(s, 1) ?? "BOUGHT 1 HORSE";
                int h5 = Math.Min(5, s.Horses);
                if (ui.Button(new Rectangle(b2x, by2, bw2, bh2), $"+{Math.Max(1, h5)}", s.Horses > 0 && C.S.Gold >= Math.Max(1, h5) * C.HorsePrice))
                    note = C.BuyHorses(s, 5) ?? $"BOUGHT {h5} HORSES";
                break;
            case "wagon":
                ui.Frame(sbox, Kit.Mul(Kit.Gilt, 0.45f), ui.U(1));
                ui.StoreSprite("wagon", Kit.Inset(sbox, ui.U(2)));
                ui.TextFit($"BAGGAGE WAGON ({C.Player.Wagons}/{Balance.Get().MaxWagons})", tx, r.Y + ui.U(5), tw2 + bw2, Style.Text, 1);
                ui.TextFit($"{Balance.Get().WagonPrice}C . +{Balance.Get().BaggagePerWagon:0} BAGGAGE ROOM", tx, r.Y + ui.U(18), tw2 + bw2, Kit.Gilt, 1);
                string? cantW = C.CannotBuyWagon(s);
                if (ui.Button(new Rectangle(b2x - ui.U(14), by2, bw2 + ui.U(14), bh2), "BUY", cantW == null))
                    note = C.BuyWagon(s) ?? "BOUGHT A WAGON";
                break;
            case "food":
                ui.Frame(sbox, Kit.Mul(Kit.Gilt, 0.45f), ui.U(1));
                ui.StoreSprite("food", Kit.Inset(sbox, ui.U(2)));
                ui.TextFit($"PROVISIONS ({C.Player.Food:0}D HELD)", tx, r.Y + ui.U(5), tw2, Style.Text, 1);
                ui.TextFit($"3D: {C.FoodPrice(3)}C . 7D: {C.FoodPrice(7)}C", tx, r.Y + ui.U(18), tw2, Kit.Gilt, 1);
                if (ui.Button(new Rectangle(b1x2, by2, bw2, bh2), "+3D", C.S.Gold >= C.FoodPrice(3)))
                    note = C.BuyFood(3) ?? "BOUGHT 3 DAYS FOOD";
                if (ui.Button(new Rectangle(b2x, by2, bw2, bh2), "+7D", C.S.Gold >= C.FoodPrice(7)))
                    note = C.BuyFood(7) ?? "BOUGHT 7 DAYS FOOD";
                break;
            case "hounds":
                PortraitWell(Troops.Get("war_hounds"), sbox, 2);
                ui.TextFit($"WAR HOUNDS ({s.Hounds} READY)", tx, r.Y + ui.U(5), tw2, Style.Text, 1);
                ui.TextFit($"{C.HoundPrice}C EACH AT YOUR KENNEL", tx, r.Y + ui.U(18), tw2, Kit.Gilt, 1);
                if (ui.Button(new Rectangle(b1x2, by2, bw2, bh2), "+3", s.Hounds > 0))
                    note = C.RaiseHounds(s, 3) ?? "THE HOUNDS JOIN YOU";
                if (ui.Button(new Rectangle(b2x, by2, bw2, bh2), "ALL", s.Hounds > 0))
                    note = C.RaiseHounds(s, s.Hounds) ?? "THE HOUNDS JOIN YOU";
                break;
        }
    }

    void MarketSellPane(Settlement s, Rectangle c)
    {
        if (ui.WordTabs(c.X, c.Y, MarketCats, mktSellTab) is int nt and >= 0) { mktSellTab = nt; mktSellScroll = 0; }
        // Quick bulk-sell buttons at the top-right of the sell pane.
        int goodsTotal = Campaign.GoodsKinds.Sum(k => C.S.Goods.GetValueOrDefault(k.Id) * C.GoodsPrice(k, s));
        var wornJunk = C.SurplusWornGear();
        int wornTotal = wornJunk.Sum(i => Campaign.SellPrice(Gear.Get(i.Def), i));
        int qx = c.Right;
        if (goodsTotal > 0)
        {
            string lbl = $"SELL GOODS +{goodsTotal}C";
            int qw = Math.Min(ui.U(124), ui.TW(lbl, 1) + ui.U(12));
            qx -= qw;
            if (ui.Button(new Rectangle(qx, c.Y - ui.U(1), qw, ui.U(18)), ui.Fit(lbl, qw - ui.U(6))))
                note = C.SellGoods(s) ?? $"SOLD ALL GOODS FOR {goodsTotal} CROWNS";
            qx -= ui.U(4);
        }
        if (wornJunk.Count > 0 && qx - c.X > ui.U(330))
        {
            string lbl = $"SELL WORN +{wornTotal}C";
            int qw = Math.Min(ui.U(108), ui.TW(lbl, 1) + ui.U(12));
            qx -= qw;
            if (ui.Button(new Rectangle(qx, c.Y - ui.U(1), qw, ui.U(18)), ui.Fit(lbl, qw - ui.U(6))))
                note = C.SellWornGear(s) ?? $"SOLD {wornJunk.Count} WORN PIECES";
        }

        var entries = BuildSellEntries(s);
        int top = c.Y + ui.U(22), rh = ui.U(36), barH = ui.U(20);
        int listH = c.Bottom - top - barH - ui.U(2);
        int vis = Math.Max(1, listH / rh);
        int maxScroll = Math.Max(0, entries.Count - vis);
        var area = new Rectangle(c.X, top, c.Width, listH);
        int wheel = ms.ScrollWheelValue - pms.ScrollWheelValue;
        if (wheel != 0 && ui.Hover(area)) mktSellScroll = Math.Clamp(mktSellScroll - Math.Sign(wheel), 0, maxScroll);
        mktSellScroll = Math.Clamp(mktSellScroll, 0, maxScroll);

        if (entries.Count == 0)
            ui.TextFit("NOTHING TO SELL HERE. WIN BATTLES FOR LOOT OR BUY GOODS TO TRADE.", c.X + ui.U(2), top + ui.U(8), c.Width - ui.U(4), Style.Dim, 1);

        int y = top;
        for (int i = mktSellScroll; i < entries.Count && i < mktSellScroll + vis; i++)
        {
            MarketSellRow(s, entries[i], new Rectangle(c.X, y, c.Width, rh - ui.U(3)));
            y += rh;
        }
        MarketScrollBar(new Rectangle(c.X, c.Bottom - barH, c.Width, barH), ref mktSellScroll, maxScroll, $"{entries.Count} CARRIED");
    }

    void MarketSellRow(Settlement s, MarketSellEntry e, Rectangle r)
    {
        TownRow(r);
        int sSize = r.Height - ui.U(6);
        var sbox = new Rectangle(r.X + ui.U(3), r.Y + ui.U(3), sSize, sSize);
        ui.Rect(sbox, Color.Black * 0.45f);
        int tx = sbox.Right + ui.U(6), by = r.Center.Y - ui.U(10), bh = ui.U(20);

        if (e.Kind == "goods")
        {
            var gk = Campaign.GoodsOf(e.Id);
            ui.Frame(sbox, e.Wanted ? Kit.Gilt : Kit.Mul(Kit.Gilt, 0.45f), ui.U(1));
            ui.GoodsSprite(gk.Id, Kit.Inset(sbox, ui.U(2)));
            int bwA = ui.U(48), bw1 = ui.U(36);
            int bax = r.Right - ui.U(3) - bwA, b1x = bax - bw1 - ui.U(3), tw = b1x - tx - ui.U(6);
            ui.TextFit($"{e.Count} {gk.Name.ToUpperInvariant()}" + (e.Wanted ? " . WANTED" : ""), tx, r.Y + ui.U(5), tw, e.Wanted ? Kit.Gilt : Style.Text, 1);
            ui.TextFit($"{e.Price}C EACH . TOTAL {e.Price * e.Count}C", tx, r.Y + ui.U(18), tw, e.Wanted ? Style.Ok : Style.Dim, 1);
            if (ui.Button(new Rectangle(b1x, by, bw1, bh), "-1"))
                note = C.SellGoods(s, gk.Id, 1) ?? $"SOLD 1 {gk.Name.ToUpperInvariant()}";
            if (ui.Button(new Rectangle(bax, by, bwA, bh), "ALL"))
                note = C.SellGoods(s, gk.Id) ?? $"SOLD {e.Count} {gk.Name.ToUpperInvariant()}";
            return;
        }
        if (e.Kind == "gear" && e.Gear is GearItem item && Gear.Find(item.Def) is GearDef g)
        {
            var qcol = e.Worn ? Kit.Gilt : MakeColour(item.Quality);
            ui.Frame(sbox, item.Battered ? Style.Bad : Kit.Mul(qcol, 0.65f), ui.U(1));
            ui.GearSprite(g, Kit.Inset(sbox, ui.U(2)), C.PlayerPalette);
            string slot = Campaign.WornSlotOf(C.Captain, item);
            int bwS = ui.U(64), bwW = ui.U(44);
            int bsx = r.Right - ui.U(3) - bwS, bwx = bsx - bwW - ui.U(3), tw = bwx - tx - ui.U(6);
            string title = Campaign.ItemName(item, g).ToUpperInvariant() + (e.Worn ? (slot == "weapon" ? " . HAND" : slot == "side" ? " . 2ND" : " . WORN") : "");
            ui.TextFit(title, tx, r.Y + ui.U(5), tw, qcol, 1);
            int tier = Campaign.TierOf(g, item);
            string sub = e.Worn ? GearStats(g, tier) : $"{e.Price}C . {GearStats(g, tier)}";
            ui.TextFit(sub, tx, r.Y + ui.U(18), tw, Style.Dim, 1);
            if (e.Worn)
            {
                if (slot != "weapon" && ui.Button(new Rectangle(bsx, by, bwS, bh), "TAKE OFF"))
                    note = C.TakeOff(slot) ?? "TAKEN OFF";
                else if (slot == "weapon")
                    ui.TextR("IN HAND", r.Right - ui.U(6), r.Y + ui.U(12), Kit.Gilt, 1);
            }
            else
            {
                string? cant = C.CannotUse(g, tier);
                if (ui.Button(new Rectangle(bwx, by, bwW, bh), "WEAR", cant == null))
                    note = C.EquipItem(item) ?? $"WEARING {Campaign.ItemName(item, g).ToUpperInvariant()}";
                if (ui.Button(new Rectangle(bsx, by, bwS, bh), $"SELL {e.Price}"))
                    note = C.SellGearAt(s, item) ?? $"SOLD FOR {e.Price} CROWNS";
            }
            if (ui.Hover(new Rectangle(r.X, r.Y, bwx - r.X, r.Height)))
            {
                var lines = new List<string> { GearStats(g, tier), $"SELLS FOR {e.Price} CROWNS." };
                if (item.From != "") lines.AddRange(ui.Wrap(item.From.ToUpperInvariant() + ".", ui.U(210)));
                foreach (var m in item.Marks.Where(Effects.Has).Select(Effects.Get))
                    lines.AddRange(ui.Wrap($"{m.Name.ToUpperInvariant()}: {m.Line.ToUpperInvariant()}", ui.U(210)));
                ui.Tooltip(r.Center.X, r.Y - ui.U(2), Campaign.ItemName(item, g).ToUpperInvariant(), lines.ToArray());
            }
            return;
        }
        // Stores: horses, wagons, food.
        int bw2 = ui.U(46), b2x = r.Right - ui.U(3) - bw2, b1x2 = b2x - bw2 - ui.U(3), tw2 = b1x2 - tx - ui.U(6);
        switch (e.Kind)
        {
            case "horse":
                ui.Frame(sbox, Kit.Mul(Kit.Gilt, 0.45f), ui.U(1));
                ui.StoreSprite("horse", Kit.Inset(sbox, ui.U(2)));
                ui.TextFit($"SPARE HORSES (X{e.Count})", tx, r.Y + ui.U(5), tw2, Style.Text, 1);
                ui.TextFit($"{e.Price}C EACH . 6 MAX FOR BAGGAGE", tx, r.Y + ui.U(18), tw2, Style.Dim, 1);
                if (ui.Button(new Rectangle(b1x2, by, bw2, bh), "-1"))
                    note = C.SellHorses(s, 1) ?? $"SOLD 1 HORSE FOR {e.Price}C";
                int sellN = Math.Min(5, e.Count);
                if (ui.Button(new Rectangle(b2x, by, bw2, bh), $"-{sellN}"))
                    note = C.SellHorses(s, sellN) ?? $"SOLD {sellN} HORSES";
                break;
            case "wagon":
                ui.Frame(sbox, Kit.Mul(Kit.Gilt, 0.45f), ui.U(1));
                ui.StoreSprite("wagon", Kit.Inset(sbox, ui.U(2)));
                ui.TextFit($"BAGGAGE WAGONS (X{e.Count})", tx, r.Y + ui.U(5), tw2 + bw2, Style.Text, 1);
                ui.TextFit($"SELLS FOR {e.Price}C EACH", tx, r.Y + ui.U(18), tw2 + bw2, Style.Dim, 1);
                if (ui.Button(new Rectangle(b2x - ui.U(14), by, bw2 + ui.U(14), bh), "SELL 1"))
                    note = C.SellWagon(s) ?? $"SOLD WAGON FOR {e.Price}C";
                break;
            case "food":
                ui.Frame(sbox, Kit.Mul(Kit.Gilt, 0.45f), ui.U(1));
                ui.StoreSprite("food", Kit.Inset(sbox, ui.U(2)));
                ui.TextFit($"PROVISIONS ({e.Count} DAYS)", tx, r.Y + ui.U(5), tw2 + bw2, Style.Text, 1);
                ui.TextFit($"3 DAYS SELL FOR {e.Price}C", tx, r.Y + ui.U(18), tw2 + bw2, Style.Dim, 1);
                if (ui.Button(new Rectangle(b2x - ui.U(14), by, bw2 + ui.U(14), bh), "SELL 3D"))
                    note = C.SellFood(s, 3) ?? $"SOLD 3 DAYS FOOD FOR {e.Price}C";
                break;
        }
    }

    void MarketScrollBar(Rectangle r, ref int scroll, int maxScroll, string summary)
    {
        ui.Text(summary, r.X, r.Y + ui.U(6), Style.Dim, 1);
        if (maxScroll <= 0) return;
        // A bar with a thumb where you are in the list; click it to leap there.
        var track = new Rectangle(r.Right - Math.Min(r.Width / 2, ui.U(200)), r.Y + ui.U(5), Math.Min(r.Width / 2, ui.U(200)), ui.U(9));
        int thumb = Math.Max(ui.U(16), track.Width / (maxScroll + 1));
        ui.Rect(track, Color.Black * 0.6f);
        ui.Rect(new Rectangle(track.X + (track.Width - thumb) * Math.Min(scroll, maxScroll) / maxScroll, track.Y, thumb, track.Height), ui.Hover(track) ? Kit.Gilt : Kit.GiltDark);
        ui.TextR("MOUSE WHEEL", track.X - ui.U(8), r.Y + ui.U(6), Style.Dim, 1);
        if (ui.Clicked(track)) scroll = Math.Clamp((ui.Mouse.X - track.X) * (maxScroll + 1) / track.Width, 0, maxScroll);
    }

    void MarketFooter(Settlement s, Rectangle r)
    {
        var (gearLoad, goodsLoad, total, room, drag) = C.BaggageLoadBreakdown();
        bool over = total > room;
        ui.Rect(new Rectangle(r.X, r.Y - ui.U(2), r.Width, 1), Kit.Mul(Kit.Gilt, 0.35f));
        var col = over ? Style.Bad : Style.Text;
        string loadText = over
            ? $"BAGGAGE {total}/{room} (GEAR {gearLoad} . GOODS {goodsLoad}) . MARCH {(1 - drag) * 100:0}% SLOWER"
            : $"BAGGAGE {total}/{room} (GEAR {gearLoad} . GOODS {goodsLoad})";
        ui.Icon("horse", r.X, r.Y + ui.U(5), col, 1);
        ui.TextFit(loadText, r.X + ui.U(12), r.Y + ui.U(7), r.Width - ui.U(260), col, 1);
        var want = Campaign.GoodsOf(C.WantedGoods(s));
        ui.TextR($"WANTED HERE: {want.Name.ToUpperInvariant()} (+30%)", r.Right, r.Y + ui.U(7), Kit.Gilt, 1);
    }
}
