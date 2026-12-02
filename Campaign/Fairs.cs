using Microsoft.Xna.Framework;

namespace Ironfield;

/// Great Trade Fairs, Live Auctions vs AI Lords, Regional Trade Surges & Wartime Smuggling (docs/pre-demo/LIVING_WORLD.md LW7).
public sealed partial class Campaign
{
    public const int SmuggleFoodReq = 5, SmuggleCooldownHours = 72;

    /// Spawn extra caravans converging on a newly opened Great Fair.
    void SpawnFairCaravans(WorldGathering g)
    {
        var host = SettlementById(g.SettlementId);
        if (host == null || host.Besieged) return;
        var sources = S.Settlements.Where(t => t.Kind == SettlementKind.Town && t != host && !t.Besieged && !FactionsAtWar(t.Faction, host.Faction))
            .OrderBy(t => Vector2.Distance(t.Pos, host.Pos)).Take(2).ToList();
        foreach (var src in sources)
        {
            if (SpawnCaravan(src) is Party car)
            {
                car.GoalSettlement = host.Id;
                car.Goal = host.Pos;
                car.Name = $"Fair Convoy of {src.Name}";
                car.Gold += 120;
            }
        }
    }

    /// Build 4 rare auction lots for a Great Trade Fair, with hidden AI lord bidding ceilings.
    internal void BuildFairLots(WorldGathering g)
    {
        var wr = WorldRng;
        var host = SettlementById(g.SettlementId);
        g.Lots.Clear();
        int nextLot = 1;

        var rivals = g.ArrivedLords.Concat(g.AttendingLords).Distinct()
            .Select(PartyById).Where(p => p != null && !p.Down)
            .Select(p => (Party: p!, Char: CharacterOf(p!)))
            .Where(x => x.Char != null).Take(3).ToList();

        void AddLot(string kind, string title, string detail, string itemId, ItemQuality q, string mark, int count, int basePrice)
        {
            var lot = new AuctionLot
            {
                Id = nextLot++, Kind = kind, Title = title, Detail = detail, ItemId = itemId,
                Quality = q, Mark = mark, Count = count, BasePrice = basePrice, CurrentBid = basePrice,
            };
            foreach (var (lp, ch) in rivals)
            {
                float mult = ch!.Traits.Contains("Greedy") ? 1.55f : ch.Traits.Contains("Proud") ? 1.7f : 1.35f;
                int cap = (int)MathF.Min(lp.Gold + 350, basePrice * wr.Range(1.15f, mult));
                lot.RivalChars.Add(ch.Id);
                lot.RivalCeilings.Add(cap);
            }
            g.Lots.Add(lot);
        }

        // Lot 1: Masterwork/Fine weapon or armour
        string gearId = SpoilFrom(1200);
        if (gearId != "")
        {
            var gd = Gear.Get(gearId);
            string mark = MarkFor(gd.Slot);
            var qual = host != null && host.Prosperity >= 60 ? ItemQuality.Masterwork : ItemQuality.Fine;
            AddLot("gear", $"{qual} {gd.Name}", $"A fairground prize ({gd.Slot}{(mark != "" ? $", marked" : "")}).", gearId, qual, mark, 1, Math.Max(220, (int)(gd.Cost * 0.7f)));
        }

        // Lot 2: Pedigreed Warhorses / Remounts
        AddLot("horses", "Pedigreed Warhorses (6)", "+6 swift remounts for baggage & cavalry companies.", "", ItemQuality.Fine, "", 6, 180);

        // Lot 3: Exotic Monster Spoils Crate
        string spoil = g.Culture switch
        {
            "northern" => "troll_hide", "southern" => "wyvern_sting", "league" => "spider_silk",
            "crimson" => "grave_dust", "steppe" => "basilisk_eye", _ => "silver",
        };
        AddLot("goods", $"Rare Crate: 5x {GoodsOf(spoil).Name}", "High-value spoils for smith marks or far-realm resale.", spoil, ItemQuality.Plain, "", 5, GoodsOf(spoil).Value * 4);

        // Lot 4: Saint's Relic OR Foreign Sellsword Charter
        if (!S.Relic && wr.Chance(0.5f))
            AddLot("relic", "Lost Saint's Relic", "Carry before your company for battle blessings and camp rites.", "", ItemQuality.Masterwork, "", 1, 320);
        else
            AddLot("merc", "Foreign Charter: Ogre Sellswords", "Immediate banner charter for an Ettin / Ogre company (if you have room).", "ogre", ItemQuality.Plain, "", Math.Max(1, Scaled(1)), 380);
    }

    /// Place a bid on an auction lot (+step above current bid); attending AI lords respond in real time!
    public string? PlaceAuctionBid(WorldGathering g, AuctionLot lot)
    {
        if (g.Kind != GatheringKind.Fair || g.Phase != GatheringPhase.Open) return "THE FAIR IS NOT OPEN";
        if (lot.Sold) return "LOT ALREADY SOLD";
        int step = Math.Max(25, lot.BasePrice / 8);
        int nextBid = lot.HighBidderCharId == -1 ? lot.BasePrice : lot.CurrentBid + step;
        if (lot.HighBidderCharId == -2) return "YOU HOLD THE HIGH BID — PRESS HAMMER TO CLOSE";
        if (S.Gold < nextBid) return $"NEEDS {nextBid} CROWNS";

        lot.CurrentBid = nextBid;
        lot.HighBidderCharId = -2;
        lot.HighBidderName = Me.Name;
        lot.Round++;
        AudioEngine.Current?.Play(Cue.Coin, 0.6f);

        // Check if any rival AI lord outbids you!
        int counterBid = lot.CurrentBid + step;
        int bestIdx = -1;
        for (int i = 0; i < lot.RivalChars.Count; i++)
            if (lot.RivalCeilings[i] >= counterBid && (bestIdx < 0 || lot.RivalCeilings[i] > lot.RivalCeilings[bestIdx])) bestIdx = i;

        if (bestIdx >= 0 && lot.Round < 4)
        {
            int cid = lot.RivalChars[bestIdx];
            var lc = S.Characters.FirstOrDefault(c => c.Id == cid);
            lot.CurrentBid = counterBid;
            lot.HighBidderCharId = cid;
            lot.HighBidderName = lc?.Name ?? "A Rival Lord";
        }
        else
        {
            // No rival tops your bid — hammer falls!
            CloseAuctionLot(g, lot);
        }
        return null;
    }

    /// Close an auction lot immediately when the player holds the high bid or passes.
    public string? CloseAuctionLot(WorldGathering g, AuctionLot lot)
    {
        if (lot.Sold) return "ALREADY SOLD";
        lot.Sold = true;
        if (lot.HighBidderCharId == -2)
        {
            if (S.Gold < lot.CurrentBid) return $"NEEDS {lot.CurrentBid} CROWNS";
            S.Gold -= lot.CurrentBid;
            switch (lot.Kind)
            {
                case "gear": Own(lot.ItemId, lot.Quality, lot.Mark, $"won at {g.Title}, day {Day}"); break;
                case "horses": Player.Horses += lot.Count; break;
                case "goods": S.Goods[lot.ItemId] = S.Goods.GetValueOrDefault(lot.ItemId) + lot.Count; break;
                case "relic": S.Relic = true; S.RelicCharges = (int)RelicCharges; break;
                case "merc":
                    if (Player.Companies.Count < Slots)
                        Player.Companies.Add(NewCompany("ogre", Rules.TroopRole("ogre"), lot.Count, 0));
                    else { S.Gold += lot.CurrentBid; lot.Sold = false; return "NO FREE COMPANY SLOT"; }
                    break;
            }
            // Outbid rival lords notice!
            foreach (int cid in lot.RivalChars)
                if (S.Characters.FirstOrDefault(c => c.Id == cid) is Character rl && rl.Traits.Contains("Greedy"))
                    Remember(rl, Me, $"outbid me at {g.Title}", -4);
            LogYours($"Sold! You win {lot.Title} at {g.Title} for {lot.CurrentBid} crowns.");
            AudioEngine.Current?.Play(Cue.WaxSeal, 0.75f);
        }
        else if (lot.HighBidderCharId >= 0)
        {
            Log($"{lot.HighBidderName} wins {lot.Title} at {g.Title} for {lot.CurrentBid} crowns.", LogLevel.Notable);
        }
        return null;
    }

    /// Fair trade price multiplier for Goods.GoodsPrice: +35% on non-local exotic goods during an open Fair!
    internal float FairGoodsMultiplier(GoodsKind k, Settlement s)
    {
        if (OpenGatheringAt(s, GatheringKind.Fair) == null) return 1f;
        return k.Id is "silver" or "spider_silk" or "wyvern_sting" or "basilisk_eye" or "troll_hide" ? 1.35f : 1.15f;
    }

    void ResolveFairGathering(WorldGathering g)
    {
        var host = SettlementById(g.SettlementId);
        if (host != null) host.Prosperity = MathF.Min(100, host.Prosperity + 3);
        int aiSold = 0;
        foreach (var lot in g.Lots.Where(l => !l.Sold))
        {
            lot.Sold = true;
            if (lot.RivalChars.Count > 0)
            {
                int idx = 0;
                for (int i = 1; i < lot.RivalCeilings.Count; i++) if (lot.RivalCeilings[i] > lot.RivalCeilings[idx]) idx = i;
                var buyer = S.Characters.FirstOrDefault(c => c.Id == lot.RivalChars[idx]);
                lot.HighBidderCharId = lot.RivalChars[idx];
                lot.HighBidderName = buyer?.Name ?? "A Guild Factor";
                aiSold++;
            }
        }
        g.Summary = $"{g.Title} at {host?.Name ?? "market"} closed after brisk trade ({aiSold} lots taken by visiting lords).";
        Log(g.Summary, LogLevel.Notable);
    }

    // ---------- Wartime Smuggling / Blockade Running ----------

    public string? CannotSmuggle(Settlement s)
    {
        if (s.Kind == SettlementKind.Village) return "ONLY TOWNS AND CASTLES NEED SMUGGLERS";
        if (!s.Besieged && s.Unrest < 50) return "NO BLOCKADE OR SHORTAGE HERE";
        if (S.SmuggleUntil.GetValueOrDefault(s.Id) > S.Hours) return "THE PICKETS ARE ON HIGH ALERT HERE";
        if (Player.Food < SmuggleFoodReq + 1) return $"NEEDS AT LEAST {SmuggleFoodReq + 1} DAYS OF FOOD TO DELIVER";
        return null;
    }

    /// Attempt to run supplies through a siege blockade or unrest cordon.
    /// Returns (error, caughtBattle): if caughtBattle != null, launch nighttime picket skirmish!
    public (string? Error, BattleSetup? CaughtBattle) AttemptBlockadeRun(Settlement s)
    {
        if (CannotSmuggle(s) is string why) return (why, null);
        S.SmuggleUntil[s.Id] = (float)S.Hours + SmuggleCooldownHours;

        float stealth = 0.45f
            + Skill("Scouting") / 200f
            + (HasCompanion("Scout") ? 0.15f : 0f)
            + (Night ? 0.15f : 0f)
            + (Captain.Origin is "outlaw" or "poacher" or "deserter" ? 0.12f : 0f)
            + (Factions.PeopleOf(s.Culture) is "league" ? 0.08f : 0f);

        if (Captain.Contract >= 0 && FactionsAtWar(Captain.Contract, s.Faction))
            BreakVow("contract", $"smuggle supplies into enemy {s.Name}");

        if (WorldRng.Chance(Math.Clamp(stealth, 0.25f, 0.9f)))
        {
            PaySmuggleReward(s);
            return (null, null);
        }

        // Caught by the besieger's night pickets — sharp small-band fight to break through!
        var besieger = S.Parties.FirstOrDefault(p => !p.Down && p.SiegeTarget == s.Id);
        int foeFac = besieger?.Faction ?? Math.Max(0, (s.Faction + 1) % Math.Max(1, S.Factions.Count));
        string fTroop = Armies.LineTroop("infantry", 3, foeFac);
        string mTroop = PickBestPlayerTroop(false) ?? Armies.LineTroop("infantry", 2, Math.Max(0, s.Faction));
        var setup = new BattleSetup
        {
            Seed = Rng.Mix(S.Seed, s.Id, (int)S.Hours, 419),
            EnemyName = $"Blockade Pickets outside {s.Name}",
            Activity = "smuggle",
            ActivityId = s.Id,
            Player = new ArmySpec("Smuggling Band", 0, new List<Company> { new(mTroop, 6, Rules.TroopRole(mTroop), -1, "Picked Men", 90) }),
            Enemy = new ArmySpec("Siege Pickets", 0, new List<Company> { new(fTroop, 9, "infantry", -1, "Night Pickets", 80) }),
            Options = new BattleOptions
            {
                Cap = 40, Scouted = true, EnemyDamage = Settings.Current.EnemyDamage,
                Ground = TerrainParams.Lists, Weather = new Weather(23, 0, 0.35f, Winter),
                Palette = new[] { PlayerPalette, Style.PaletteOf(foeFac) },
                PlayerArms = PlayerBanner(),
                ArenaMode = "delve",
            }.WithCaptain(Captain),
        };
        LogYours($"The night pickets spot your supply carts outside {s.Name}! Fight through!");
        return (null, setup);
    }

    void PaySmuggleReward(Settlement s)
    {
        Player.Food = MathF.Max(0, Player.Food - SmuggleFoodReq);
        s.Supplies += SmuggleFoodReq * 1.5f;
        int pay = (int)(260 + s.Prosperity * 2.5f + (s.Besieged ? 140 : 0));
        S.Gold += pay;
        Captain.Renown += 6;
        if (HolderOf(s) is Character h) Remember(h, Me, $"ran supplies into {s.Name}", 12);
        Practise("Scouting", 2.5f);
        LogYours($"You slip {SmuggleFoodReq} days of supplies past the lines into {s.Name} (+{pay}c, +12 holder opinion).");
        AudioEngine.Current?.Play(Cue.Coin, 0.8f);
    }

    BattleReport FinishSmuggleBattle(BattleResult r, BattleSetup setup)
    {
        bool won = r.Winner == 0;
        var s = SettlementById(setup.ActivityId);
        var skillsBefore = new Dictionary<string, float>(Captain.Skills);
        float coin = 0;
        if (won && s != null)
        {
            float before = S.Gold;
            PaySmuggleReward(s);
            coin = S.Gold - before;
        }
        else if (s != null)
        {
            Player.Food = MathF.Max(0, Player.Food - SmuggleFoodReq);
            LogYours($"The pickets seize your supply carts outside {s.Name}!");
        }
        Report = new BattleReport(won, setup.EnemyName, new List<CompanyReport>(), coin, 0, 0, won ? 8 : 0, 0, r.Captain)
        {
            Rises = Skills.Rises(Captain, skillsBefore),
        };
        return Report;
    }
}
