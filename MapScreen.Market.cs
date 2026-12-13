using Microsoft.Xna.Framework;

namespace Ironfield;

/// MapScreen: the town MARKET: trade goods, horses, wagons, provisions and hounds on a stall, to buy or to sell.
/// Gear is the armourer's (MapScreen.Armoury.cs).
partial class MapScreen
{
    bool mktSelling;
    int mktQty = 1;
    string mktQtyFor = "";
    static readonly string[] TradeModes = { "BUY", "SELL" };

    /// One trade on the counter: `Max` how many can be traded now, `Total` the price of n, `Trade` does it.
    sealed record Deal(Ware Ware, int Max, Func<int, int> Total, Func<int, string?> Why, Func<int, string?> Trade, int Unit = 1);

    void MarketWell(Settlement s, Rectangle body)
    {
        C.EnsureMarketStock(s);
        if (ui.WordTabs(body.X, body.Y + ui.U(4), TradeModes, mktSelling ? 1 : 0) is int m and >= 0) { mktSelling = m == 1; stallPick = ""; stallScroll = 0; }
        int goodsTotal = Campaign.GoodsKinds.Sum(k => C.S.Goods.GetValueOrDefault(k.Id) * C.GoodsPrice(k, s));
        if (mktSelling && goodsTotal > 0 && ui.Button(new Rectangle(body.Right - ui.U(160), body.Y, ui.U(160), ui.U(24)), $"ALL GOODS +{goodsTotal}"))
            note = C.SellGoods(s) ?? $"SOLD FOR {goodsTotal}";

        var counter = new Rectangle(body.X, body.Bottom - ui.U(144), body.Width, ui.U(144));
        var shelf = new Rectangle(body.X, body.Y + ui.U(32), body.Width, counter.Y - ui.U(16) - body.Y - ui.U(32));
        var deals = mktSelling ? SellDeals(s) : BuyDeals(s);
        var picked = Stall(shelf, deals.Select(d => d.Ware).ToList(), 4, 2, mktSelling ? "NOTHING TO SELL" : "SOLD OUT");
        DealCounter(counter, deals.FirstOrDefault(d => d.Ware == picked));
    }

    Action<Rectangle> GoodsPic(string id) => box => ui.GoodsSprite(id, box);
    Action<Rectangle> StorePic(string id) => box => ui.StoreSprite(id, box);

    List<Deal> BuyDeals(Settlement s)
    {
        var list = new List<Deal>();
        string wanted = C.WantedGoods(s);
        void Add(string key, string name, int stock, int price, Action<Rectangle> pic, string tip, int max, Func<int, int> total, Func<int, string?> why, Func<int, string?> trade, int unit = 1) =>
            list.Add(new(new Ware(key, name, stock, price, why(1) == null, Style.Text, pic, new[] { tip }), max, total, why, trade, unit));
        string? Gold(int cost) => C.S.Gold < cost ? $"NEEDS {cost} CROWNS" : null;

        var stockOf = C.MarketGoodsStock(s);
        foreach (var gk in Campaign.GoodsKinds)
            if (stockOf.TryGetValue(gk.Id, out int n) && n > 0)
            {
                int price = C.GoodsBuyPrice(gk, s);
                Add(gk.Id, gk.Name.ToUpperInvariant(), n, price, GoodsPic(gk.Id), "SELL WHERE WANTED, OR SMITH.", n,
                    q => q * price, q => C.CannotBuyGoods(s, gk.Id, q), q => C.BuyGoods(s, gk.Id, q));
            }
        Add("horse", "HORSE", s.Horses, C.HorsePrice, StorePic("horse"), $"YOU HOLD {C.Player.Horses}", s.Horses,
            q => q * C.HorsePrice, q => s.Horses < q ? "OUT OF STOCK" : Gold(q * C.HorsePrice), q => C.BuyHorses(s, q));
        int wagons = Math.Max(0, Balance.Get().MaxWagons - C.Player.Wagons);
        Add("wagon", "WAGON", wagons, Balance.Get().WagonPrice, StorePic("wagon"), $"+{Balance.Get().BaggagePerWagon:0} BAGGAGE ROOM", Math.Min(1, wagons),
            _ => Balance.Get().WagonPrice, _ => C.CannotBuyWagon(s), _ => C.BuyWagon(s));
        Add("food", "3 DAYS' FOOD", 0, C.FoodPrice(3), StorePic("food"), $"YOU HOLD {C.Player.Food:0} DAYS", 10,
            q => C.FoodPrice(3 * q), q => Gold(C.FoodPrice(3 * q)), q => C.BuyFood(3 * q), 3);
        if (s.Owner == C.Player.Id && Campaign.Level(s, "kennel") > 0)
            Add("hounds", "WAR HOUND", s.Hounds, C.HoundPrice, box => PortraitWell(Troops.Get("war_hounds"), box, 2), "RAISED AT YOUR KENNEL", s.Hounds,
                q => q * C.HoundPrice, q => s.Hounds < q ? "NONE READY" : Gold(q * C.HoundPrice), q => C.RaiseHounds(s, q));
        return list;
    }

    List<Deal> SellDeals(Settlement s)
    {
        var list = new List<Deal>();
        string wanted = C.WantedGoods(s);
        void Add(string key, string name, int have, int price, Action<Rectangle> pic, string tip, int max, Func<int, int> total, Func<int, string?> trade, int unit = 1, string badge = "") =>
            list.Add(new(new Ware(key, name, have, price, true, Style.Text, pic, new[] { tip }, badge), max, total, _ => null, trade, unit));

        foreach (var gk in Campaign.GoodsKinds)
            if (C.S.Goods.TryGetValue(gk.Id, out int n) && n > 0)
            {
                int price = C.GoodsPrice(gk, s);
                Add(gk.Id, gk.Name.ToUpperInvariant(), n, price, GoodsPic(gk.Id), gk.Id == wanted ? "THIS TOWN PAYS 30% MORE." : $"BASE PRICE {gk.Value}", n,
                    q => q * price, q => C.SellGoods(s, gk.Id, q), 1, gk.Id == wanted ? "WANTED" : "");
            }
        if (C.Player.Horses > 0)
            Add("horse", "HORSE", C.Player.Horses, C.HorseSellPrice, StorePic("horse"), "SPARE HORSES CARRY BAGGAGE.", C.Player.Horses,
                q => q * C.HorseSellPrice, q => C.SellHorses(s, q));
        if (C.Player.Wagons > 0)
            Add("wagon", "WAGON", C.Player.Wagons, Balance.Get().WagonPrice / 2, StorePic("wagon"), "LESS ROOM WITHOUT IT.", 1,
                _ => Balance.Get().WagonPrice / 2, _ => C.SellWagon(s));
        if (C.Player.Food >= 3)
            Add("food", "3 DAYS' FOOD", 0, C.FoodSellPrice(3), StorePic("food"), $"YOU HOLD {C.Player.Food:0} DAYS", (int)C.Player.Food / 3,
                q => C.FoodSellPrice(3 * q), q => C.SellFood(s, 3 * q), 3);
        return list;
    }

    void DealCounter(Rectangle r, Deal? deal)
    {
        ui.Rect(r, Color.Black * 0.3f);
        var pay = new Rectangle(r.Right - ui.U(240), r.Bottom - ui.U(56), ui.U(232), ui.U(48));
        BaggageGauge(new Rectangle(pay.X, r.Y + ui.U(16), pay.Width, ui.U(24)));
        if (deal == null) return;
        var w = deal.Ware;
        if (mktQtyFor != w.Key + mktSelling) { mktQtyFor = w.Key + mktSelling; mktQty = 1; }
        int max = Math.Max(1, deal.Max);
        mktQty = Math.Clamp(mktQty, 1, max);

        var pic = new Rectangle(r.X + ui.U(8), r.Y + ui.U(8), ui.U(128), ui.U(128));
        ui.Rect(pic, Color.Black * 0.45f);
        w.Draw(Kit.Inset(pic, ui.U(8)));
        int x = pic.Right + ui.U(16);
        ui.Text(w.Name, x, r.Y + ui.U(16), Style.Text, 2);

        var row = new Rectangle(x, r.Bottom - ui.U(56), ui.U(48), ui.U(48));
        if (ui.Button(row, "-1", mktQty > 1)) mktQty--;
        row.X += ui.U(56);
        ui.Rect(row, Color.Black * 0.5f);
        ui.TextC($"{mktQty * deal.Unit}", row.Center.X, row.Y + ui.U(16), Style.Text, 2);
        row.X += ui.U(56);
        if (ui.Button(row, "+1", mktQty < max)) mktQty++;
        row.X += ui.U(56);
        if (ui.Button(row, "ALL", mktQty < max)) mktQty = max;

        string? why = deal.Why(mktQty);
        int total = deal.Total(mktQty);
        if (why != null) ui.TextFitC(why, pay.Center.X, pay.Y - ui.U(16), pay.Width, Style.Warn, 1);
        else CoinTag(pay.Center.X, pay.Y - ui.U(24), total, true);
        if (ui.Gilded(pay, mktSelling ? "SELL" : "BUY", "", why == null && deal.Max > 0))
        {
            string done = $"{(mktSelling ? "SOLD" : "BOUGHT")} {mktQty * deal.Unit} {w.Name}";
            note = deal.Trade(mktQty) ?? (w.Key == "food" ? mktSelling ? "FOOD SOLD" : "FOOD BOUGHT" : done);
            mktQty = 1;
        }
    }
}
