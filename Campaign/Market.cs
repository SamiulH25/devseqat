namespace Ironfield;

/// Unified settlement market (buying and selling gear instances, trade goods, horses, and provisions).
/// Settlement.MarketGear and Settlement.MarketGoods hold each place's weekly stock (refreshed deterministically
/// per week; buying removes from stock and selling adds to stock — ready for a post-demo trade economy).
public sealed partial class Campaign
{
    public int CurrentMarketWeek => (int)(S.Hours / (24 * 7));

    /// Ensure this settlement's weekly market stock (gear pieces and trade goods) is populated for the current week.
    /// Deterministic from (Seed, Settlement.Id, week) via Rng.Mix so browsing never perturbs Campaign.rng.
    public void EnsureMarketStock(Settlement s)
    {
        int week = CurrentMarketWeek;
        if (s.MarketWeek == week) return;
        s.MarketWeek = week;

        // 1. Weekly armourer/merchant gear stock as real GearItem instances (towns & castles).
        s.MarketGear.Clear();
        if (s.Kind is SettlementKind.Town or SettlementKind.Castle)
        {
            foreach (var g in ArmourerStock(s))
            {
                var (q, mark) = StockMake(s, g);
                var item = new GearItem { Id = 0, Def = g.Id, Quality = q, From = $"stocked in {s.Name}" };
                if (mark != "") item.Marks.Add(mark);
                s.MarketGear.Add(item);

                // Beside the soldier's weapon he sometimes has a better one: tempered in castles and towns, a knight's in towns,
                // a master's only where a great smith works.
                if (g.Slot != "weapon") continue;
                int roll = (int)((uint)Rng.Mix(S.Seed, s.Id, week, Rng.Of(g.Id), 91) % 100);
                bool town = s.Kind == SettlementKind.Town;
                int tier = town && GreatSmith(s) && roll < 5 ? 5 : town && roll < 17 ? 4 : roll < (town ? 55 : 40) ? 3 : 0;
                if (tier > 0) s.MarketGear.Add(new GearItem { Id = 0, Def = g.Id, Tier = tier, From = item.From });
            }
        }

        // 2. Weekly buyable trade goods stock (towns only).
        s.MarketGoods.Clear();
        if (s.Kind == SettlementKind.Town)
        {
            string wanted = WantedGoods(s);
            string[] core = { "arms", "armour", "harness", "furs", "trinkets", "silver" };
            foreach (var id in core)
            {
                if (id == wanted) continue; // a town is short of what it wants, so it does not sell it
                uint h = (uint)Rng.Mix(S.Seed, s.Id, week, Rng.Of(id), 311);
                int chance = id is "arms" or "armour" ? 85 : id == "silver" ? 55 : 72;
                if (s.Prosperity >= 60) chance += 10;
                if ((int)(h % 100) >= chance) continue;
                int maxLots = id == "silver" ? 5 : id is "armour" or "harness" ? 8 : 12;
                int lots = 2 + (int)((h / 100) % (uint)Math.Max(1, maxLots - 1)) + (int)(s.Prosperity / 35f);
                s.MarketGoods[id] = lots;
            }
            // Frontier / wild provinces occasionally stock small lots of monster spoils.
            float wild = s.Province >= 0 && s.Province < S.Provinces.Count ? S.Provinces[s.Province].Wildness : 0f;
            if (wild >= 25f)
            {
                string[] wildGoods = { "bear_pelt", "dire_fang", "spider_silk", "grave_dust", "troll_hide", "harpy_quills" };
                foreach (var id in wildGoods)
                {
                    if (id == wanted) continue;
                    uint h = (uint)Rng.Mix(S.Seed, s.Id, week, Rng.Of(id), 577);
                    if ((int)(h % 100) >= 28) continue;
                    s.MarketGoods[id] = 1 + (int)((h / 100) % 3);
                }
            }
        }
    }

    // ---------- market gear (buy & sell instances) ----------

    /// The gear pieces currently for sale in this settlement's market (towns & castles).
    public IReadOnlyList<GearItem> MarketGearStock(Settlement s)
    {
        EnsureMarketStock(s);
        return s.MarketGear;
    }

    /// Why you may not buy this stocked gear piece here, or null. Unlike legacy Armoury.CannotBuy, allows buying duplicates.
    public string? CannotBuyMarketGear(Settlement s, GearItem stockItem)
    {
        if (s.Kind is not (SettlementKind.Town or SettlementKind.Castle)) return "NO ARMOURER HERE";
        if (Refuses(s)) return "THIS PLACE WILL NOT TRADE WITH YOU";
        EnsureMarketStock(s);
        if (!s.MarketGear.Contains(stockItem)) return "NO LONGER IN STOCK";
        if (Gear.Find(stockItem.Def) is not GearDef g) return "NO SUCH GEAR";
        int rank = Math.Max(g.Rank, g.Slot == "weapon" ? TierRank(stockItem.Tier) : 0);
        if ((int)Rank < rank) return $"FOR A {RankTitle((Rank)rank)}";
        int cost = PriceOf(g, stockItem.Quality, stockItem.Marks.Count, stockItem.Tier);
        return S.Gold < cost ? $"NEEDS {cost} CROWNS" : null;
    }

    /// Buy a stocked gear piece into Captain.Baggage (and optionally equip it if usable).
    public string? BuyMarketGear(Settlement s, GearItem stockItem, bool equipNow = false)
    {
        if (CannotBuyMarketGear(s, stockItem) is string why) return why;
        var g = Gear.Get(stockItem.Def);
        int cost = PriceOf(g, stockItem.Quality, stockItem.Marks.Count, stockItem.Tier);
        S.Gold -= cost;
        s.MarketGear.Remove(stockItem);
        stockItem.Id = S.NextItemId++;
        stockItem.From = $"bought in {s.Name}, day {Day}";
        Captain.Baggage.Add(stockItem);
        LogYours($"You buy a {ItemName(stockItem, g).ToLowerInvariant()} in {s.Name} for {cost} crowns.");
        AudioEngine.Current?.Play(Cue.AnvilRing, 0.7f);
        if (equipNow && CannotUse(g, TierOf(g, stockItem)) == null) EquipItem(stockItem);
        return null;
    }

    /// Why you may not sell this gear piece here, or null.
    public string? CannotSellGearAt(Settlement s, GearItem item)
    {
        if (s.Kind is not (SettlementKind.Town or SettlementKind.Castle)) return "ONLY TOWNS AND CASTLES BUY GEAR";
        if (Refuses(s)) return "THIS PLACE WILL NOT TRADE WITH YOU";
        if (!Captain.Baggage.Contains(item) || Gear.Find(item.Def) == null) return "NOT YOURS";
        if (IsWorn(Captain, item)) return "TAKE IT OFF FIRST";
        return null;
    }

    /// Sell a specific GearItem instance at a town or castle market; the merchant adds it to their stock.
    public string? SellGearAt(Settlement s, GearItem item)
    {
        if (CannotSellGearAt(s, item) is string why) return why;
        EnsureMarketStock(s);
        var g = Gear.Get(item.Def);
        int pay = SellPrice(g, item);
        S.Gold += pay;
        Captain.Baggage.Remove(item);
        s.MarketGear.Add(item);
        LogYours($"You sell your {ItemName(item, g).ToLowerInvariant()} in {s.Name} for {pay} crowns.");
        AudioEngine.Current?.Play(Cue.Coin, 0.7f);
        return null;
    }

    /// Unworn, unnamed worn-quality pieces in baggage that can be safely bulk-sold as battle salvage.
    public List<GearItem> SurplusWornGear() =>
        Captain.Baggage.Where(i => i.Quality == ItemQuality.Worn && i.Name == "" && !IsWorn(Captain, i) && Gear.Find(i.Def) != null).ToList();

    /// Sell all unworn, unnamed worn-quality gear pieces in one click.
    public string? SellWornGear(Settlement s)
    {
        if (s.Kind is not (SettlementKind.Town or SettlementKind.Castle)) return "ONLY TOWNS AND CASTLES BUY GEAR";
        if (Refuses(s)) return "THIS PLACE WILL NOT TRADE WITH YOU";
        var junk = SurplusWornGear();
        if (junk.Count == 0) return "NO WORN GEAR TO SELL";
        EnsureMarketStock(s);
        int gold = 0;
        foreach (var item in junk)
        {
            var g = Gear.Get(item.Def);
            gold += SellPrice(g, item);
            Captain.Baggage.Remove(item);
            s.MarketGear.Add(item);
        }
        S.Gold += gold;
        LogYours($"You sell {junk.Count} worn pieces in {s.Name} for {gold} crowns.");
        AudioEngine.Current?.Play(Cue.Coin, 0.7f);
        return null;
    }

    // ---------- trade goods buying ----------

    /// The trade goods currently for sale in a town's market (kind -> lots).
    public IReadOnlyDictionary<string, int> MarketGoodsStock(Settlement s)
    {
        EnsureMarketStock(s);
        return s.MarketGoods;
    }

    /// What a town's market charges to buy one lot of goods: strictly above its own GoodsPrice so there is no
    /// same-town exploit, while still rewarding hauling goods to a town that wants them.
    public int GoodsBuyPrice(GoodsKind k, Settlement s)
    {
        int sell = GoodsPrice(k, s);
        if (sell <= 0) return 0;
        float spread = 1.24f;
        if (Captain.Birth == "guild") spread -= 0.05f;
        if (Has("Haggler")) spread -= 0.06f;
        return Math.Max(sell + 2, (int)MathF.Ceiling(sell * spread));
    }

    /// Why you may not buy `count` lots of `kind` here, or null.
    public string? CannotBuyGoods(Settlement s, string kind, int count = 1)
    {
        if (s.Kind != SettlementKind.Town) return "ONLY TOWN MARKETS SELL GOODS";
        if (Refuses(s)) return "THIS TOWN WILL NOT TRADE WITH YOU";
        if (count <= 0) return "NOTHING TO BUY";
        EnsureMarketStock(s);
        int stock = s.MarketGoods.GetValueOrDefault(kind);
        if (stock < count) return stock == 0 ? "OUT OF STOCK" : $"ONLY {stock} IN STOCK";
        int cost = count * GoodsBuyPrice(GoodsOf(kind), s);
        return S.Gold < cost ? $"NEEDS {cost} CROWNS" : null;
    }

    /// Buy `count` lots of a trade good from a town's market into your baggage.
    public string? BuyGoods(Settlement s, string kind, int count = 1)
    {
        if (CannotBuyGoods(s, kind, count) is string why) return why;
        var gk = GoodsOf(kind);
        int cost = count * GoodsBuyPrice(gk, s);
        S.Gold -= cost;
        int left = s.MarketGoods[kind] - count;
        if (left <= 0) s.MarketGoods.Remove(kind); else s.MarketGoods[kind] = left;
        S.Goods[kind] = S.Goods.GetValueOrDefault(kind) + count;
        LogYours($"You buy {count} lots of {gk.Name.ToLowerInvariant()} in {s.Name} for {cost} crowns.");
        AudioEngine.Current?.Play(Cue.Coin, 0.7f);
        return null;
    }

    // ---------- selling horses & surplus food ----------

    /// What a town or castle stable pays for a spare horse.
    public int HorseSellPrice => Math.Max(5, (int)(HorsePrice * 0.5f));

    public string? CannotSellHorses(Settlement s, int count = 1)
    {
        if (s.Kind is not (SettlementKind.Town or SettlementKind.Castle)) return "ONLY TOWNS AND CASTLES BUY HORSES";
        if (Refuses(s)) return "THIS PLACE WILL NOT TRADE WITH YOU";
        if (count <= 0 || Player.Horses < count) return Player.Horses == 0 ? "NO HORSES TO SELL" : $"ONLY {Player.Horses} HORSES";
        return null;
    }

    public string? SellHorses(Settlement s, int count = 1)
    {
        if (CannotSellHorses(s, count) is string why) return why;
        int pay = count * HorseSellPrice;
        Player.Horses -= count;
        s.Horses += count;
        S.Gold += pay;
        LogYours($"You sell {count} {(count == 1 ? "horse" : "horses")} in {s.Name} for {pay} crowns.");
        AudioEngine.Current?.Play(Cue.Coin, 0.7f);
        return null;
    }

    /// What a market pays for surplus days of provisions.
    public int FoodSellPrice(int days) => Math.Max(1, (int)(FoodPrice(days) * 0.5f));

    public string? CannotSellFood(Settlement s, int days)
    {
        if (s.Kind is not (SettlementKind.Town or SettlementKind.Village)) return "NO PROVISION BUYER HERE";
        if (Refuses(s)) return "THIS PLACE WILL NOT TRADE WITH YOU";
        if (days <= 0 || Player.Food < days) return $"YOU CARRY ONLY {Player.Food:0} DAYS";
        return null;
    }

    public string? SellFood(Settlement s, int days)
    {
        if (CannotSellFood(s, days) is string why) return why;
        int pay = FoodSellPrice(days);
        Player.Food = MathF.Max(0, Player.Food - days);
        S.Gold += pay;
        LogYours($"You sell {days} days of provisions in {s.Name} for {pay} crowns.");
        AudioEngine.Current?.Play(Cue.Coin, 0.6f);
        return null;
    }
}
