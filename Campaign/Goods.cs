namespace Ironfield;

/// A kind of goods taken from a beaten foe, and what one lot of it is worth at an ordinary market.
public sealed record GoodsKind(string Id, string Name, int Value);

/// Campaign: goods from the field. Most of a won battle's loot comes as goods you carry (CampaignState.Goods, kind -> lots)
/// and sell in a town's market; only a share (Balance.LootCoinShare) comes as crowns at once.
public partial class Campaign
{
    public static readonly GoodsKind[] GoodsKinds =
    {
        new("arms", "Arms", 12), new("armour", "Armour", 30), new("harness", "Harness", 20),
        new("silver", "Silver plate", 45), new("trinkets", "Trinkets", 8), new("furs", "Furs and hides", 10),
        // WI3: spoils of the wild (trophies & reagents)
        new("troll_hide", "Troll hide", 65), new("wyvern_sting", "Wyvern sting", 85), new("spider_silk", "Spider silk", 55),
        new("bear_pelt", "Bear pelt", 40), new("dire_fang", "Dire fang", 35), new("grave_dust", "Grave dust", 45),
        new("basilisk_eye", "Basilisk eye", 75), new("harpy_quills", "Harpy quills", 35),
    };

    public static GoodsKind GoodsOf(string id) => GoodsKinds.First(k => k.Id == id);

    /// What a fallen man or beast of this troop leaves on the field (WI3).
    public static string GoodsFrom(UnitType t) => t.Wild ? t.Breed switch
    {
        "troll" => "troll_hide",
        "wyvern" => "wyvern_sting",
        "spider" => "spider_silk",
        "bear" or "boar" or "werewolf" => "bear_pelt",
        "wolf" => t.Tier >= 3 ? "dire_fang" : "furs",
        "undead" => "grave_dust",
        "basilisk" or "wurm" => "basilisk_eye",
        "harpy" or "griffon" => "harpy_quills",
        "goblin" => "trinkets",
        _ => "furs",
    } : t.Mount != null ? "harness" : t.Tier >= 3 ? "armour" : "arms";

    /// Lots of goods you carry.
    public int GoodsCount => S.Goods.Values.Sum();

    /// What a town's market pays for one lot: more in a prosperous town, a third more for the kind it wants this week,
    /// and cultural premiums for monster spoils (WI3). 0 where it will not buy (villages, castles, towns that refuse you).
    public int GoodsPrice(GoodsKind k, Settlement s)
    {
        if (s.Kind != SettlementKind.Town || Refuses(s)) return 0;
        float mul = 0.85f + s.Prosperity / 400f;
        if (WantedGoods(s) == k.Id) mul *= 1.3f;
        string people = Factions.PeopleOf(s.Culture);
        if ((people == "northern" && k.Id is "troll_hide" or "bear_pelt")
            || (people == "southern" && k.Id is "spider_silk" or "wyvern_sting")
            || (people == "league" && k.Id is "spider_silk" or "grave_dust")
            || (people == "crimson" && k.Id is "grave_dust" or "wyvern_sting")
            || (people == "steppe" && k.Id is "wyvern_sting" or "troll_hide")) mul *= 1.35f;
        else if (people == "steppe" && k.Id == "dire_fang") mul *= 0.5f; // steppe clans hold wolves sacred
        if (Captain.Birth == "guild") mul *= 1.15f;
        mul *= FairGoodsMultiplier(k, s);
        return Math.Max(1, (int)MathF.Round(k.Value * mul));
    }

    /// The kind of goods a town is short of this week (it changes each week and differs from town to town).
    public string WantedGoods(Settlement s) => GoodsKinds[(int)((s.Id * 7 + (long)(S.Hours / (24 * 7))) % GoodsKinds.Length)].Id;

    /// Sell lots of one kind (or of every kind when kind is null) in a town's market. Returns why not.
    public string? SellGoods(Settlement s, string? kind = null, int maxCount = int.MaxValue)
    {
        if (s.Kind != SettlementKind.Town) return "ONLY TOWN MARKETS BUY GOODS";
        if (Refuses(s)) return "THIS TOWN WILL NOT TRADE WITH YOU";
        if (maxCount <= 0) return "NOTHING TO SELL";
        var kinds = S.Goods.Where(g => g.Value > 0 && (kind == null || g.Key == kind)).ToList();
        if (kinds.Count == 0) return "NO GOODS TO SELL";
        EnsureMarketStock(s);
        int gold = 0, lots = 0;
        foreach (var (id, have) in kinds)
        {
            int take = Math.Min(have, maxCount);
            if (take <= 0) continue;
            gold += take * GoodsPrice(GoodsOf(id), s);
            lots += take;
            int left = have - take;
            if (left <= 0) S.Goods.Remove(id); else S.Goods[id] = left;
            s.MarketGoods[id] = s.MarketGoods.GetValueOrDefault(id) + take;
        }
        if (lots == 0) return "NO GOODS TO SELL";
        S.Gold += gold;
        LogYours($"You sell {lots} lots of goods in {s.Name} for {gold} crowns.");
        AudioEngine.Current?.Play(Cue.Coin);
        return null;
    }

    /// A won battle's loot, by kind of goods, into crowns and goods: LootCoinShare comes as crowns, the rest as whole lots
    /// (fractional remainders roll probabilistically into a lot or fall back to crowns; guaranteed trophies always drop).
    (float Coin, List<(string Kind, int Count)> Goods) TakeLoot(Dictionary<string, float> worth, Dictionary<string, int>? guaranteed = null)
    {
        float coin = 0;
        var taken = new List<(string Kind, int Count)>();
        foreach (var k in GoodsKinds)
        {
            int guar = guaranteed != null ? guaranteed.GetValueOrDefault(k.Id) : 0;
            bool hasWorth = worth.TryGetValue(k.Id, out float w) && w > 0;
            if (guar <= 0 && !hasWorth) continue;
            int n = guar;
            if (hasWorth)
            {
                coin += w * B.LootCoinShare;
                float rest = MathF.Max(0, w * (1 - B.LootCoinShare) - guar * k.Value * 0.5f);
                int extra = (int)(rest / k.Value);
                float rem = rest - extra * k.Value;
                if (rem > 0 && rng.Chance(rem / k.Value)) extra++;
                else coin += rem;
                n += extra;
            }
            if (n <= 0) continue;
            S.Goods[k.Id] = S.Goods.GetValueOrDefault(k.Id) + n;
            taken.Add((k.Id, n));
        }
        return (coin, taken);
    }
}
