namespace Ironfield;

/// The captain's armoury (docs/archive/PROGRESSION.md P1): owning, buying, selling and wearing gear from Data/gear.json.
public sealed partial class Campaign
{
    /// What the armourer pays back for a piece you sell.
    public const float SellBack = 0.45f;

    /// A save from before the armoury: its plate, helm and horse tiers become the matching gear, and every worn piece is owned.
    internal void MigrateGear()
    {
        var c = Captain;
        var k = c.Kit;
        if (c.ArmorTier > 0) k.Body = "plate";
        if (c.HelmTier > 0) k.Helm = "great_helm";
        if (c.HorseTier >= 1) { k.Horse = "warhorse"; Own("warhorse"); }
        if (c.HorseTier >= 2) k.Horse = "destrier";
        c.ArmorTier = c.HelmTier = c.HorseTier = 0;
        // Runs on every load: only adds what is missing, never touches a piece already held (a worn make stays worn).
        foreach (var id in k.Worn.ToList())
            if (Gear.Find(id) == null) Unequip(id);
            else if (ItemOf(c, id) == null) Own(id);
        // Before pieces were things (C9): each owned id becomes a plain piece.
        foreach (var id in k.Owned) if (Gear.Find(id) != null && ItemOf(c, id) == null) Own(id);
        k.Owned.Clear();
        c.Baggage.RemoveAll(i => Gear.Find(i.Def) == null);
        EnsureItemIds();
    }

    /// The road the captain came by (P5, the Free Company's reward), chosen once at the start: the sword (Arms 20 and a
    /// kite shield), the lance (Riding 20, a warhorse, a boar spear as the second weapon) or the bow (Bowcraft 20, a
    /// hunting bow in hand and the sword at the side). Returns the line the event shows.
    public string ChooseRoad(string road) { var s = TakeRoad(Captain, road); EnsureItemIds(); return s; }

    /// The road on any captain: the event above, and the character creator's preview (Origins.Shape).
    public static string TakeRoad(CaptainState c, string road)
    {
        c.Road = road;
        var k = c.Kit;
        var curWep = Gear.Get(k.Weapon);
        string sidearm = !curWep.TwoHanded && !curWep.Ranged && k.Weapon != "worn_blade" ? k.Weapon : "arming_sword";
        switch (road)
        {
            case "lance":
                c.Skills["Riding"] = MathF.Max(Skills.Level(c, "Riding"), 10);
                Own(c, "lance"); Own(c, sidearm); Own(c, "courser");
                (k.Weapon, k.Side) = ("lance", sidearm);
                if (k.Horse is "" or "on_foot") k.Horse = "courser";
                return "You ride a courser with a lance in hand and a blade at your side.";
            case "bow":
                c.Skills["Bowcraft"] = MathF.Max(Skills.Level(c, "Bowcraft"), 10);
                Own(c, "hunting_bow"); Own(c, sidearm);
                (k.Weapon, k.Side) = ("hunting_bow", sidearm);
                return "You carry a hunting bow and the eye to use it.";
            case "great":
                c.Skills["Arms"] = MathF.Max(Skills.Level(c, "Arms"), 10);
                Own(c, "greatsword"); Own(c, sidearm);
                (k.Weapon, k.Side) = ("greatsword", sidearm);
                k.Shield = "no_shield";
                return "You fight with a greatsword in both hands, and no shield.";
            case "pole":
                c.Skills["Arms"] = MathF.Max(Skills.Level(c, "Arms"), 8);
                c.Skills["Tactics"] = MathF.Max(Skills.Level(c, "Tactics"), 8);
                Own(c, "billhook"); Own(c, sidearm);
                (k.Weapon, k.Side) = ("billhook", sidearm);
                k.Shield = "no_shield";
                return "You carry a billhook and learned your trade in the line.";
            default:
                c.Skills["Arms"] = MathF.Max(Skills.Level(c, "Arms"), 10);
                c.Skills["Tactics"] = MathF.Max(Skills.Level(c, "Tactics"), 6);
                Own(c, "arming_sword"); Own(c, "iron_round"); Own(c, "nasal");
                k.Weapon = "arming_sword";
                if (k.Shield is "" or "no_shield" or "round_shield") k.Shield = "iron_round";
                return "You fight on foot with sword, iron-bound shield and a nasal helm in your pack.";
        }
    }

    /// Offer the starting road as the first event of a new campaign (the title screen calls it).
    public void OfferRoad() => Force("start_road", new PendingEvent());

    GearItem? Own(string id, ItemQuality q = ItemQuality.Plain, string mark = "", string from = "", int tier = 2)
    {
        var i = Own(Captain, id, q, mark, from, tier);
        if (i != null && i.Id <= 0) i.Id = S.NextItemId++;
        return i;
    }
    /// Take a piece into the baggage (one of each kind; a better make of one you hold replaces it). Free plain pieces need no item.
    internal static GearItem? Own(CaptainState c, string id, ItemQuality q = ItemQuality.Plain, string mark = "", string from = "", int tier = 2)
    {
        var g = Gear.Get(id);
        if (g.Free && q == ItemQuality.Plain && mark == "") return null;
        if (g.Slot != "weapon") tier = 2;
        if (ItemOf(c, id) is GearItem had)
        {
            if (!Better(tier, q, had)) return had;
            c.Baggage.Remove(had);
        }
        var i = new GearItem { Def = id, Quality = q, From = from, Tier = tier };
        if (mark != "") i.Marks.Add(mark);
        c.Baggage.Add(i);
        return i;
    }

    /// Whether a piece of this grade and make would be worth having over the one held; a named piece is never replaced.
    static bool Better(int tier, ItemQuality q, GearItem had) => had.Name == "" && (tier > had.Tier || tier == had.Tier && q > had.Quality);

    /// A worn piece the data no longer has goes back to the free piece of its slot.
    void Unequip(string id)
    {
        var k = Captain.Kit;
        if (k.Side == id) { k.Side = ""; return; }
        string Free(string slot) => Gear.InSlot(slot).First(g => g.Free).Id;
        if (k.Weapon == id) k.Weapon = Free("weapon");
        if (k.Shield == id) k.Shield = Free("shield");
        if (k.Body == id) k.Body = Free("body");
        if (k.Helm == id) k.Helm = Free("helm");
        if (k.Horse == id) k.Horse = Free("horse");
    }

    public bool Owns(string id) => Gear.Find(id) is GearDef g && (g.Free || ItemOf(Captain, id) != null);
    public bool Wears(string id) => Captain.Kit.Worn.Contains(id);

    /// Why the captain may not use this piece (the skill it needs), or null.
    public string? CannotUse(GearDef g, int tier = 2)
    {
        int needs = Math.Max(g.Needs, g.Slot == "weapon" ? TierNeeds(tier) : 0);
        return Skill(g.Skill) < needs ? $"NEEDS {g.Skill.ToUpperInvariant()} {needs}" : null;
    }

    /// Why the captain may not buy it: owned (as well made), rank, skill or gold.
    public string? CannotBuy(GearDef g, ItemQuality q = ItemQuality.Plain, string mark = "", int tier = 2)
    {
        if (Owns(g.Id) && (ItemOf(Captain, g.Id) is not GearItem had || !Better(tier, q, had))) return "OWNED";
        int rank = Math.Max(g.Rank, g.Slot == "weapon" ? TierRank(tier) : 0);
        if ((int)Rank < rank) return $"FOR A {RankTitle((Rank)rank)}";
        int cost = PriceOf(g, q, mark == "" ? 0 : 1, tier);
        return CannotUse(g, tier) ?? (S.Gold < cost ? $"NEEDS {cost} CROWNS" : null);
    }

    /// The make and mark the armourer of this place offers a piece at this week: mostly plain, some fine (and in a town a few
    /// masterworks); fine and up carry a mark. Seeded like the stock, so looking again does not reroll it.
    public (ItemQuality Quality, string Mark) StockMake(Settlement s, GearDef g)
    {
        int week = (int)(S.Hours / (24 * 7));
        uint h = (uint)Rng.Mix(S.Seed, s.Id, week, Rng.Of(g.Id), 77);
        int roll = (int)(h % 100);
        var q = s.Kind == SettlementKind.Town && roll < 8 ? ItemQuality.Masterwork : roll < (s.Kind == SettlementKind.Village ? 10 : 30) ? ItemQuality.Fine : ItemQuality.Plain;
        var marks = MarksFor(g.Slot).ToList();
        string mark = q >= ItemQuality.Fine && marks.Count > 0 ? marks[(int)(h / 100 % (uint)marks.Count)].Id : "";
        return (q, mark);
    }

    /// What the armourer of this place has this week: most of the list in a town, less in a castle, little in a village.
    /// Only the place's own people's kit and kit every people wears; a town now and then has a foreign piece brought in.
    /// The same all week (seeded by place and week), so looking again does not reroll it.
    public List<GearDef> ArmourerStock(Settlement s)
    {
        int week = (int)(S.Hours / (24 * 7));
        int chance = s.Kind switch { SettlementKind.Town => 70, SettlementKind.Castle => 45, _ => 20 };
        int maxCost = s.Kind switch { SettlementKind.Village => 300, SettlementKind.Castle => 900, _ => int.MaxValue };
        string people = Factions.PeopleOf(s.Culture);
        int Chance(GearDef g) => PeoplesOf(g) is var ps && (ps.Length == 0 || ps.Contains(people)) ? chance : s.Kind == SettlementKind.Town ? chance / 10 : 0;
        return Gear.All.Where(g => !g.Free && g.Cost <= maxCost
            && (uint)Rng.Mix(S.Seed, s.Id, week, Rng.Of(g.Id)) % 100 < Chance(g)).ToList();
    }

    static Dictionary<string, string[]>? gearPeoples;
    /// The realm cultures a piece belongs to: its `people` in gear.json, else every people whose troops wear its look (a
    /// weapon make, its makers). Empty for kit no people owns (worn by every people, or only by outlaws and beasts).
    public static string[] PeoplesOf(GearDef g)
    {
        lock (Gear.All) gearPeoples ??= Gear.All.ToDictionary(p => p.Id, p => p.People.Length > 0 ? p.People : Wearers(p));
        return gearPeoples.GetValueOrDefault(g.Id) ?? g.People;
    }

    static string[] Wearers(GearDef g)
    {
        if (g.Slot == "weapon" && Weapons.Of(g.Look).People is { Length: > 0 } makers) return makers.Select(Factions.PeopleOf).Distinct().ToArray();
        string? Worn(UnitType t) => g.Slot switch
        {
            "weapon" => Weapons.Of(t.Look.Weapon).Art, "shield" => t.Look.Shield, "body" => t.Look.Body, "helm" => t.Look.Head, "horse" => t.Mount?.Id, _ => null,
        };
        // A troop's weapon is its people's make; the piece is matched by the make's base (`Art`).
        var key = g.Slot == "horse" ? g.Mount : g.Slot == "weapon" ? Weapons.Of(g.Look).Art : g.Look;
        var ps = Troops.All.Where(t => Worn(t) == key && t.Culture is not ("common" or "bandit" or "wild"))
            .Select(t => Factions.PeopleOf(t.Culture)).Distinct().ToArray();
        // Worn by most peoples: common kit, every armourer has it.
        return ps.Length >= 4 ? Array.Empty<string>() : ps;
    }

    /// Buy a piece (of a make, with a mark) and wear it at once (a weapon goes in the main hand).
    public string? BuyGear(GearDef g, ItemQuality q = ItemQuality.Plain, string mark = "", int tier = 2)
    {
        if (CannotBuy(g, q, mark, tier) is string why) return why;
        S.Gold -= PriceOf(g, q, mark == "" ? 0 : 1, tier);
        var i = Own(g.Id, q, mark, $"bought in {SettlementAt(Player.Pos)?.Name ?? "a market"}, day {Day}", tier);
        LogYours($"You buy a {ItemName(i, g).ToLowerInvariant()}.");
        AudioEngine.Current?.Play(Cue.AnvilRing, 0.7f);
        return Equip(g.Id);
    }

    /// Wear a piece you own; `side` puts a weapon in the second hand (the one N swaps to).
    public string? Equip(string id, bool side = false)
    {
        if (Gear.Find(id) is not GearDef g) return "NO SUCH GEAR";
        if (!Owns(id)) return "NOT YOURS";
        var k = Captain.Kit;
        var item = Captain.Baggage.Where(i => i.Def == id).OrderByDescending(i => CannotUse(g, TierOf(g, i)) == null)
            .ThenByDescending(i => i.Tier).ThenByDescending(i => i.Quality).ThenByDescending(i => i.Marks.Count).FirstOrDefault();
        if (CannotUse(g, TierOf(g, item)) is string why) return why;
        switch (g.Slot)
        {
            case "weapon":
                if (side)
                {
                    if (k.Weapon == id && (item == null || ItemInSlot(Captain, "weapon") == item))
                    {
                        if (k.Side == "") return "IN YOUR MAIN HAND";
                        (k.Weapon, k.Side) = (k.Side, id);
                        var prevSideId = k.WornIds.GetValueOrDefault("side");
                        if (prevSideId > 0) k.WornIds["weapon"] = prevSideId; else k.WornIds.Remove("weapon");
                    }
                    else k.Side = id;
                    if (item is { Id: > 0 }) k.WornIds["side"] = item.Id; else k.WornIds.Remove("side");
                }
                else
                {
                    if (k.Side == id && (item == null || ItemInSlot(Captain, "side") == item))
                    {
                        k.Side = k.Weapon;
                        var prevWepId = k.WornIds.GetValueOrDefault("weapon");
                        if (prevWepId > 0) k.WornIds["side"] = prevWepId; else k.WornIds.Remove("side");
                    }
                    k.Weapon = id;
                    if (item is { Id: > 0 }) k.WornIds["weapon"] = item.Id; else k.WornIds.Remove("weapon");
                }
                break;
            case "shield": k.Shield = id; if (item is { Id: > 0 }) k.WornIds["shield"] = item.Id; else k.WornIds.Remove("shield"); break;
            case "body": k.Body = id; if (item is { Id: > 0 }) k.WornIds["body"] = item.Id; else k.WornIds.Remove("body"); break;
            case "helm": k.Helm = id; if (item is { Id: > 0 }) k.WornIds["helm"] = item.Id; else k.WornIds.Remove("helm"); break;
            default: k.Horse = id; if (item is { Id: > 0 }) k.WornIds["horse"] = item.Id; else k.WornIds.Remove("horse"); break;
        }
        AudioEngine.Current?.Play(g.Slot == "weapon" ? Cue.EquipBlade : g.Slot == "horse" ? Cue.HorseTack : Cue.EquipArmor, 0.7f);
        return null;
    }

    /// Carry no second weapon.
    public void ClearSide() { Captain.Kit.Side = ""; Captain.Kit.WornIds.Remove("side"); }

    /// Sell a piece you own and do not wear, for part of its price.
    public string? SellGear(GearDef g)
    {
        if (!Owns(g.Id) || g.Free) return "NOT FOR SALE";
        if (Wears(g.Id)) return "TAKE IT OFF FIRST";
        var i = ItemOf(Captain, g.Id);
        S.Gold += SellPrice(g, i);
        LogYours($"You sell your {ItemName(i, g).ToLowerInvariant()}.");
        if (i != null) Captain.Baggage.Remove(i);
        return null;
    }

    /// What the armourer pays for it: part of its price for its make and marks.
    public static int SellPrice(GearDef g, GearItem? i = null) => (int)(Worth(g, i?.Quality ?? ItemQuality.Plain, i?.Marks.Count ?? 0, TierOf(g, i)) * SellBack);

    // ---------- spoils ----------

    public const float TournamentPrizeChance = 0.5f;
    /// The dearest piece a beaten leader may leave you, by who he was.
    public const int SpoilBrigand = 120, SpoilLord = 450, SpoilGreat = 900;

    /// After a win: a piece of the beaten leader's gear, sure from a lord you cut down, likelier from a lord than a brigand.
    /// Brigands carry cheap kit (SpoilBrigand); lords better (SpoilLord); a champion or brigand king the best (SpoilGreat).
    /// Monsters and caravans carry nothing you would wear. Its make goes by who wore it (C11): a brigand's is often worn, a
    /// lord's may be fine, an order knight's or a brigand king's is fine or better with a mark.
    (string Id, ItemQuality Make, string Mark) BattleSpoil(IReadOnlyList<Party> losers, BattleResult r) => BattleSpoil(losers, r, out _);

    (string Id, ItemQuality Make, string Mark) BattleSpoil(IReadOnlyList<Party> losers, BattleResult r, out string name)
    {
        name = "";
        bool lord = losers.Any(p => p.Kind == PartyKind.Lord), brigand = losers.Any(p => p.Kind == PartyKind.Bandit);
        if (!lord && !brigand) return ("", ItemQuality.Plain, "");
        bool downed = r.EnemyLeader != LeaderFate.Unhurt;
        float chance = lord ? (downed ? 1 : 0.4f) : downed ? 0.55f : 0.25f;
        if (!rng.Chance(chance)) return ("", ItemQuality.Plain, "");
        bool great = losers.Any(p => ChampionAura(p) > 0 || p.Kind == PartyKind.Bandit && CharacterById(p.CharId) is { Kind: "brigand" });
        string id = SpoilFrom(great ? SpoilGreat : lord ? SpoilLord : SpoilBrigand);
        if (id == "") return ("", ItemQuality.Plain, "");
        var make = SpoilMake(lord, great, downed);
        // A lord who is slain or taken leaves what he wore (NH1): his house's heirloom if he held it, else his dearest piece. The dice above
        // were thrown as ever.
        if (lord && !great && r.EnemyLeader is LeaderFate.Slain or LeaderFate.Captured && losers.FirstOrDefault(p => p.Kind == PartyKind.Lord) is Party own && LordSpoil(own) is { Id: not "" } mine)
        {
            name = mine.Name;
            return (mine.Id, mine.Make, mine.Make >= ItemQuality.Fine ? MarkFor(Gear.Get(mine.Id).Slot) : "");
        }
        return (id, make, make >= ItemQuality.Fine ? MarkFor(Gear.Get(id).Slot) : "");
    }

    /// Salvageable gear pieces recovered from defeated human troops: matches their actual weapons/armour where captain-usable,
    /// otherwise rolls fitting pieces for their tier. Added directly to Captain.Baggage as distinct instances (duplicates allowed
    /// so you can wear upgrades and sell the rest at any market). Excludes `excludeDef` so it never collides with BattleSpoil.
    List<GearItem> BattleGearLoot(IReadOnlyList<Party> losers, List<(UnitType Type, int Lost)> beatenTroops, string enemyName, string excludeDef)
    {
        var looted = new List<GearItem>();
        int totalLost = beatenTroops.Sum(x => x.Lost);
        if (totalLost <= 0) return looted;
        bool lord = losers.Any(p => p.Kind == PartyKind.Lord);
        bool caravan = losers.Any(p => p.Kind == PartyKind.Caravan);
        bool lair = losers.Any(p => p.Lair);
        int count = totalLost >= 5 ? 1 : rng.Chance(totalLost / 5f) ? 1 : 0;
        count += totalLost / 22;
        if (lord || lair || caravan) count++;
        count = Math.Clamp(count, 0, 5);
        if (count == 0) return looted;

        int totalWeight = beatenTroops.Sum(x => Math.Max(1, x.Lost * Math.Max(1, x.Type.Tier)));
        string[] gearSlots = { "weapon", "shield", "body", "helm" };
        for (int n = 0; n < count; n++)
        {
            // Pick a beaten troop weighted by losses * tier.
            int roll = rng.Next(Math.Max(1, totalWeight)), acc = 0;
            UnitType picked = beatenTroops[0].Type;
            foreach (var (t, lost) in beatenTroops)
            {
                acc += Math.Max(1, lost * Math.Max(1, t.Tier));
                if (roll < acc) { picked = t; break; }
            }
            var validSlots = gearSlots.Where(s => s != "shield" || picked.HasShield).ToList();
            string slot = rng.Pick(validSlots);
            string look = slot switch { "weapon" => picked.Look.Weapon, "shield" => picked.Look.Shield, "body" => picked.Look.Body, _ => picked.Look.Head };
            GearDef? def = look is not ("" or "none") ? Gear.PieceOf(slot, look) : null;
            if (def != null && (def.Troop || def.Free || def.Id == excludeDef)) def = null;
            if (def == null)
            {
                int maxCost = picked.Tier switch { <= 1 => 140, 2 => 260, 3 => 450, 4 => 750, 5 => 1200, _ => 1800 };
                var pool = Gear.InSlot(slot).Where(g => !g.Free && g.Cost <= maxCost && g.Id != excludeDef).ToList();
                if (pool.Count == 0) pool = Gear.InSlot(slot).Where(g => !g.Free && g.Id != excludeDef).ToList();
                if (pool.Count == 0) continue;
                def = rng.Pick(pool);
            }
            float qRoll = rng.Float();
            ItemQuality q = lord || picked.Tier >= 4
                ? (qRoll < 0.08f ? ItemQuality.Masterwork : qRoll < 0.42f ? ItemQuality.Fine : qRoll < 0.90f ? ItemQuality.Plain : ItemQuality.Worn)
                : picked.Tier == 3 || caravan
                    ? (qRoll < 0.03f ? ItemQuality.Masterwork : qRoll < 0.22f ? ItemQuality.Fine : qRoll < 0.80f ? ItemQuality.Plain : ItemQuality.Worn)
                    : (qRoll < 0.10f ? ItemQuality.Fine : qRoll < 0.52f ? ItemQuality.Plain : ItemQuality.Worn);
            string mark = q >= ItemQuality.Fine && rng.Chance(0.6f) ? MarkFor(def.Slot) : "";
            float roll2 = rng.Float();
            int tier = lord || picked.Tier >= 5 ? (roll2 < 0.08f ? 4 : roll2 < 0.6f ? 3 : 2)
                : picked.Tier == 4 ? (roll2 < 0.4f ? 3 : 2) : picked.Tier == 3 ? (roll2 < 0.15f ? 3 : 2) : roll2 < 0.4f ? 1 : 2;
            looted.Add(AddItem(def.Id, q, mark, $"looted from {enemyName}, day {Day}", def.Slot == "weapon" ? tier : 2));
        }
        return looted;
    }

    /// The make of a spoil: brigands' gear is often worn; a lord's may be fine; a champion's, an order knight's or a brigand
    /// king's is fine or better, and masterwork more often when you cut him down yourself.
    internal ItemQuality SpoilMake(bool lord, bool great, bool downed)
    {
        float roll = rng.Float();
        if (great) return roll < (downed ? 0.5f : 0.25f) ? ItemQuality.Masterwork : ItemQuality.Fine;
        if (lord) return roll < 0.08f ? ItemQuality.Masterwork : roll < 0.4f ? ItemQuality.Fine : ItemQuality.Plain;
        return roll < 0.45f ? ItemQuality.Worn : roll < 0.9f ? ItemQuality.Plain : ItemQuality.Fine;
    }

    /// The grade of a leader's weapon: a brigand's is poor, a lord's tempered or better, a champion's a knight's at the least,
    /// and a great house's heirloom as high as its title. Drawn from its own hash, so the campaign's dice are left alone.
    internal int SpoilTier(IReadOnlyList<Party> losers, BattleResult r, string id, string name)
    {
        if (Gear.Find(id) is not { Slot: "weapon" }) return 2;
        var lord = losers.FirstOrDefault(p => p.Kind == PartyKind.Lord);
        if (name != "" && lord != null && CharacterOf(lord) is Character c) return PeerOf(c) >= Peer.Duke ? 5 : 4;
        float roll = Ease.Hash(Rng.Mix(S.Seed, Day, Rng.Of(id), 5150));
        bool downed = r.EnemyLeader != LeaderFate.Unhurt;
        bool great = losers.Any(p => ChampionAura(p) > 0 || p.Kind == PartyKind.Bandit && CharacterById(p.CharId) is { Kind: "brigand" });
        return great ? (downed && roll < 0.25f ? 5 : 4) : lord != null ? (roll < 0.15f ? 4 : 3) : roll < 0.5f ? 1 : 2;
    }

    /// A mark that fits a slot, on the campaign's dice ("" when none fits).
    string MarkFor(string slot)
    {
        var marks = MarksFor(slot).ToList();
        return marks.Count == 0 ? "" : rng.Pick(marks).Id;
    }

    /// A piece you do not own, of no rank, up to a price.
    string SpoilFrom(int maxCost)
    {
        var pool = Gear.All.Where(g => !g.Free && g.Rank == 0 && g.Cost <= maxCost && !Owns(g.Id)).ToList();
        return pool.Count == 0 ? "" : rng.Pick(pool).Id;
    }

    /// Take the spoil the last report offers (it is yours; wear it at an armourer or from the report). Returns why not.
    public string? TakeSpoil()
    {
        if (Report is not { Spoil.Length: > 0 } rep || Gear.Find(rep.Spoil) is not GearDef g) return "NOTHING TO TAKE";
        var taken = Own(g.Id, rep.SpoilMake, rep.SpoilMark, $"taken from {rep.Enemy}, day {Day}", rep.SpoilTier);
        if (taken != null && rep.SpoilName != "") taken.Name = rep.SpoilName; // a house's heirloom keeps its name
        Report = rep with { Spoil = "" };
        LogYours($"You take the {g.Name.ToLowerInvariant()}. Wear it from the armourer in any market.");
        Count("spoils");
        return null;
    }
}
