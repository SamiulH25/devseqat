using Microsoft.Xna.Framework;

namespace Ironfield;

/// Campaign: outlaw archetypes, hideout camps, regional naming and tailored bandit AI.
/// Replaces uniform random bandit spam with clearable camps, biome-fitted archetypes
/// (highwaymen, poachers, deserters, reivers, corsairs, robber knights), and strict local density caps.
public sealed partial class Campaign
{
    /// A realm's outlaws, four lines each, by tier from II. Where a land breeds no riders, Horse is its heavy sort.
    static readonly Dictionary<string, (string[] Foot, string[] Bows, string[] Horse, string[] Extra)> OutlawLines = new()
    {
        ["azure"] = (new[] { "brigands", "marauders", "reavers", "bandit_chieftains" },
            new[] { "poachers", "forest_stalkers", "black_arrows", "master_poachers" },
            new[] { "highwaymen", "freebooters", "black_riders", "outlaw_captains" },
            new[] { "hedge_spears", "hedge_pikes" }),
        ["crimson"] = (new[] { "deserters_blade", "free_swords", "black_guard", "condotta_captains" },
            new[] { "alley_slingers", "stray_crossbows", "hired_bolts" },
            new[] { "camp_pikes", "unpaid_halberds", "black_band" },
            new[] { "bravos", "knife_duellists", "masked_blades" }),
        ["northern"] = (new[] { "outlawed_karls", "wolfsheads", "bare_sarks", "outlaw_jarls" },
            new[] { "winter_hunters", "frost_stalkers" },
            new[] { "boar_thieves", "tusk_raiders", "bear_breakers" },
            new[] { "snaremen", "trappers", "pelt_lords" }),
        ["southern"] = (new[] { "tomb_robbers", "glass_knives", "caravan_breakers" },
            new[] { "sand_snipers", "dune_archers", "night_arrows" },
            new[] { "dune_thieves", "camel_raiders", "saltroad_lancers", "raider_provosts" },
            new[] { "road_slingers", "well_poisoners", "fire_thieves" }),
        ["steppe"] = (new[] { "camp_followers", "felt_axes" },
            new[] { "horse_thieves", "reiver_bows", "black_arrow_riders", "bannerless_noyans" },
            new[] { "rustlers", "moss_troopers", "wolf_lancers" },
            new[] { "lasso_men", "drag_riders" }),
        ["league"] = (new[] { "sea_rovers", "corsairs", "dread_corsairs", "pirate_captains" },
            new[] { "wreckers", "corsair_bows", "harpoon_masters" },
            new[] { "eel_men", "reed_spears", "mire_stalkers" },
            new[] { "wharf_rats", "deck_throwers", "grapnel_men" }),
        ["order"] = (new[] { "pass_thieves", "toll_guards", "gate_breakers" },
            new[] { "goat_hunters", "cliff_crossbows" },
            new[] { "lapsed_novices", "forsworn_sergeants", "fallen_brothers", "grey_apostates" },
            new[] { "rock_throwers", "crag_ambushers" }),
    };

    /// The land whose outlaw lines a troop belongs to, or null.
    internal static string? OutlawHome(string troop)
    {
        foreach (var (land, l) in OutlawLines)
            if (l.Foot.Contains(troop) || l.Bows.Contains(troop) || l.Horse.Contains(troop) || l.Extra.Contains(troop)) return land;
        return null;
    }

    /// Active stationary outlaw camps (hideouts) on the map.
    public IEnumerable<Party> BanditCamps => S.Parties.Where(p => p.Kind == PartyKind.Bandit && p.Lair && !p.Down);

    /// Target number of outlaw camps across the world (~1 per 6.5 provinces).
    public int BanditCampsWanted => Math.Max(2, (int)MathF.Round(S.Provinces.Count / 6.5f));

    /// Roaming (non-camp) bandit parties currently near the player.
    internal int RoamingBanditsNearPlayer => S.Parties.Count(p => p.Kind == PartyKind.Bandit && !p.Lair && !p.Down && Vector2.Distance(p.Pos, Player.Pos) < BanditReach);

    static string OutlawTroop(string[] line, int tier) => line[Math.Clamp(tier - 2, 0, line.Length - 1)];

    string OutlawLand(Province prov)
    {
        var people = prov.Faction >= 0 && prov.Faction < S.Factions.Count ? Factions.PeopleOf(Factions.Get(prov.Faction).Culture) : "";
        return OutlawLines.ContainsKey(people) ? people : "azure";
    }

    /// Choose an outlaw archetype fitting the province's terrain, wars and campaign day.
    string PickOutlawBreed(Province prov, int tier, bool forCamp)
    {
        if (!forCamp && prov.Faction >= 0 && (IsAtWar(prov.Faction) || S.Graves.Any(g => Map.ProvinceAt(g.Pos).Id == prov.Id)) && rng.Chance(0.32f))
            return "deserters";
        if (tier >= 3 && rng.Chance(RobberKnightChance)) return "robbers";
        return prov.Kind switch
        {
            "Coast" => rng.Chance(0.75f) ? "corsairs" : "highwaymen",
            "Forest" or "Taiga" or "Marsh" => rng.Chance(0.72f) ? "poachers" : "highwaymen",
            "Steppe" or "Highlands" or "Hills" or "Badlands" => rng.Chance(0.68f) ? "reivers" : "highwaymen",
            _ => rng.Chance(0.22f) ? "reivers" : rng.Chance(0.22f) ? "poachers" : "highwaymen",
        };
    }

    bool IsAtWar(int faction) => faction >= 0 && S.Wars.Any(w => w.Active && (w.A == faction || w.B == faction));

    /// Short place name for a position: nearest settlement if close, else the province's name.
    string OutlawPlaceName(Vector2 pos, Province prov)
    {
        var near = S.Settlements.OrderBy(s => Vector2.DistanceSquared(s.Pos, pos)).FirstOrDefault();
        if (near != null && Vector2.Distance(near.Pos, pos) < 22 * Map.Spread) return near.Name;
        return prov.Name;
    }

    /// Region + Archetype nameplate for roaming outlaws (e.g. "Nanteuil Poachers", "Brevon Deserters").
    string OutlawBandName(string breed, Vector2 pos, Province prov)
    {
        if (breed == "deserters" && prov.Faction >= 0 && prov.Faction < FactionNames.Length)
        {
            string rname = FactionNames[prov.Faction]
                .Replace("Kingdom of ", "").Replace("Duchy of ", "").Replace("Principality of ", "")
                .Replace("Republic of ", "").Replace("Collegium of ", "").Replace("Grand ", "").Replace("The ", "");
            return $"{rname} Deserters";
        }
        string place = OutlawPlaceName(pos, prov);
        return breed switch
        {
            "poachers" => $"{place} Poachers",
            "reivers" => $"{place} Reivers",
            "corsairs" => $"{place} Sea Raiders",
            "robbers" => $"{place} Robber Knights",
            "deserters" => $"{place} Deserters",
            _ => $"{place} Highwaymen",
        };
    }

    /// Proper hideout name for a stationary outlaw camp (e.g. "Nanteuil Poacher Camp", "Presnay Corsair Cove").
    string OutlawCampName(string breed, Vector2 pos, Province prov)
    {
        string place = OutlawPlaceName(pos, prov);
        return breed switch
        {
            "poachers" => $"{place} Poacher Camp",
            "reivers" => $"{place} Reiver Camp",
            "corsairs" => $"{place} Corsair Cove",
            "robbers" => $"{place} Black Hold",
            _ => $"{place} Bandit Camp",
        };
    }

    internal static IEnumerable<string> OutlawRoster => OutlawLines.Values.SelectMany(l => l.Foot.Concat(l.Bows).Concat(l.Horse).Concat(l.Extra));

    /// The troops a band of this kind, tier and size turns out (for the self-test).
    internal List<string> OutlawMix(string breed, int tier, int men, int faction)
    {
        var p = new Party { Lair = true };
        FillOutlawCompanies(p, breed, tier, Scaled(men), new Province { Faction = faction });
        return p.Companies.Select(x => x.Stacks[0].Troop).ToList();
    }

    /// Populate a bandit party or camp with companies matching its archetype and tier.
    void FillOutlawCompanies(Party p, string breed, int tier, int men, Province prov)
    {
        void AddBand(string troop, int count) => p.Companies.Add(NewCompany(troop, Rules.TroopRole(troop), count, 0));

        if (breed == "deserters")
        {
            int fac = prov.Faction >= 0 ? prov.Faction : rng.Next(S.Factions.Count);
            string foot = Armies.LineTroop("infantry", Math.Clamp(tier, 1, Troops.MaxTier), fac);
            for (int l = tier; Troops.Get(foot).Noble && l > 1;) foot = Armies.LineTroop("infantry", --l, fac);
            int main = Math.Max(Scaled(5), (int)(men * 0.65f));
            AddBand(foot, main);
            int rest = Math.Max(Scaled(3), men - main);
            string role2 = rng.Chance(0.55f) ? "archers" : "spears";
            string sup = Armies.LineTroop(role2, Math.Clamp(tier, 1, Troops.MaxTier), fac);
            for (int l = tier; Troops.Get(sup).Noble && l > 1;) sup = Armies.LineTroop(role2, --l, fac);
            AddBand(sup, rest);
        }
        else
        {
            // Each kind of band: its main men, then those who fill out what the main men cannot do. Who they are is
            // by whose land they haunt; sea raiders are Brinemere's sort on any coast.
            var l = OutlawLines[breed == "corsairs" ? "league" : OutlawLand(prov)];
            var kinds = breed switch
            {
                "poachers" => new[] { (l.Bows, 0.45f), (l.Extra, 0.3f), (l.Foot, 0.25f) },
                "reivers" => new[] { (l.Horse, 0.45f), (l.Foot, 0.3f), (l.Bows, 0.25f) },
                "corsairs" => new[] { (l.Foot, 0.45f), (l.Bows, 0.3f), (l.Extra, 0.25f) },
                "robbers" => new[] { (l.Horse, 0.4f), (l.Foot, 0.35f), (l.Extra, 0.25f) },
                _ => new[] { (l.Foot, 0.45f), (l.Extra, 0.25f), (l.Bows, 0.15f), (l.Horse, 0.15f) },
            };
            int skill = breed == "robbers" ? Math.Max(4, tier) : tier, left = men;
            // A kind too few to stand as a company stays home; the main men make up the number.
            foreach (var (line, share) in kinds.Skip(1))
            {
                int n = (int)(men * share);
                if (n < Scaled(3)) continue;
                AddBand(OutlawTroop(line, skill), n);
                left -= n;
            }
            AddBand(OutlawTroop(kinds[0].Item1, skill), Math.Max(Scaled(4), left));
            p.Companies.Insert(0, p.Companies[^1]); // the main men lead the roll
            p.Companies.RemoveAt(p.Companies.Count - 1);
        }
        if (!p.Lair) CunningFolk(p);
    }

    /// Raise a stationary outlaw camp tucked away from settlements and other camps.
    internal bool SpawnBanditCamp()
    {
        if (S.Provinces.Count == 0) return false;
        for (int attempt = 0; attempt < 24; attempt++)
        {
            var prov = rng.Pick(S.Provinces);
            if (BanditCamps.Any(c => c.PatrolProvince == prov.Id)) continue;
            var at = prov.Center + new Vector2(rng.Range(-15, 15), rng.Range(-15, 15)) * Map.Spread;
            if (Map.ProvinceAt(at).Id != prov.Id) continue;
            if (S.Settlements.Any(s => Vector2.Distance(s.Pos, at) < 9 * Map.Spread)) continue;
            if (BanditCamps.Any(c => Vector2.Distance(c.Pos, at) < 26 * Map.Spread)) continue;
            int tier = Math.Clamp(2 + Day / (int)MathF.Max(1, B.BanditTierPerDays), 2, 4);
            string breed = PickOutlawBreed(prov, tier, forCamp: true);
            int men = Scaled(B.BanditBandMin + 4 + rng.Next(6) + Math.Min(8, Day / (int)MathF.Max(1, B.BanditGrowPerDays * 1.4f)));
            var camp = new Party
            {
                Id = S.NextId++, Kind = PartyKind.Bandit, Breed = breed, Lair = true,
                Name = OutlawCampName(breed, at, prov),
                Pos = at, Goal = at, Task = "hold", PatrolProvince = prov.Id, Tier = tier,
                Gold = B.HoldoutStartHoard + rng.Next(40),
                NextRaid = (float)S.Hours + (2.5f + rng.Range(0f, 3.5f)) * 24,
            };
            FillOutlawCompanies(camp, breed, tier, men, prov);
            S.Parties.Add(camp);
            return true;
        }
        return false;
    }

    /// Dispatch a roaming outlaw band from an active camp (sized from the world/province, never the player).
    Party? SpawnFromBanditCamp(Party camp)
    {
        var prov = camp.PatrolProvince >= 0 && camp.PatrolProvince < S.Provinces.Count
            ? S.Provinces[camp.PatrolProvince] : Map.ProvinceAt(camp.Pos);
        var pos = camp.Pos + new Vector2(rng.Range(-4, 4), rng.Range(-4, 4)) * Map.Spread;
        var band = new Party
        {
            Id = S.NextId++, Kind = PartyKind.Bandit, Breed = camp.Breed, LairId = camp.Id,
            Name = OutlawBandName(camp.Breed, pos, prov),
            Pos = pos, Goal = pos, PatrolProvince = prov.Id,
        };
        MusterBand(band);
        S.Parties.Add(band);
        camp.NextRaid = (float)S.Hours + (2f + rng.Range(0f, 2f)) * 24;
        band.NextRaid = (float)S.Hours + rng.Range(2f, 24f); // sent out to take something
        return band;
    }

    /// Daily outlaw ecosystem: grow camps, dispatch roaming bands (respecting global & local caps),
    /// replace cleared camps slowly, and raise war-zone deserters.
    void BanditsDaily()
    {
        int totalBandits = S.Parties.Count(p => p.Kind == PartyKind.Bandit && !p.Down);
        // 1. Existing camps grow slowly, hoard loot, and send out at most 2 active roaming bands each.
        foreach (var camp in BanditCamps.ToList())
        {
            camp.Gold += B.HoldoutHoardPerDay * 0.75f;
            int cap = Scaled(B.BanditBandMax + 8 + Math.Min(8, Day / (int)MathF.Max(1, B.BanditGrowPerDays)));
            if (camp.Men < cap && camp.Companies.Count > 0)
            {
                var c0 = camp.Companies[0];
                int room = Rules.Room(c0, c0.Troop);
                if (room > 0) c0.Stacks[0].Men += Math.Min(room, Math.Max(1, Scaled(1)));
            }
            if (S.Hours >= camp.NextRaid && totalBandits < BanditsWanted)
            {
                int active = S.Parties.Count(p => p.Kind == PartyKind.Bandit && !p.Lair && !p.Down && p.LairId == camp.Id);
                bool nearPlayer = Vector2.Distance(camp.Pos, Player.Pos) < BanditReach;
                if (active < 3 && (!nearPlayer || BanditsNearPlayer < B.BanditNearMax))
                {
                    SpawnFromBanditCamp(camp);
                    totalBandits++;
                }
                else camp.NextRaid = (float)S.Hours + 48;
            }
        }
        // 2. Slowly establish new camps in unguarded provinces if under target.
        for (int n = Math.Max(1, BanditCampsWanted / 6); n > 0; n--)
            if (BanditCamps.Count() < BanditCampsWanted && rng.Chance(0.28f)) SpawnBanditCamp();

        // 3. War-zone deserters & stray roaming bands (respecting both world cap and local near-player cap).
        for (int n = 0; n < BanditSpawnsWanted; n++)
        {
            if (S.Parties.Count(p => p.Kind == PartyKind.Bandit && !p.Down) >= BanditsWanted || !rng.Chance(B.BanditSpawnChance)) break;
            bool near = rng.Chance(B.BanditNearPlayer) && BanditsNearPlayer < B.BanditNearMax;
            SpawnBandits(near);
        }
        // 4. Keep at least BanditNearMin bands somewhere in the player's broad region so early play has targets.
        for (int n = BanditsNearPlayer; n < B.BanditNearMin; n++) SpawnBandits(near: true);
    }

    /// Spawn a single roaming outlaw band of an archetype suited to its location (scaled independently of the player).
    void SpawnBandits(bool near = false)
    {
        var at = BanditVillage(near);
        var pos = at.Pos + new Vector2(rng.Range(-14, 14), rng.Range(-14, 14)) * Map.Spread;
        var prov = Map.ProvinceAt(pos);
        int tier = Math.Clamp(1 + Day / (int)MathF.Max(1, B.BanditTierPerDays), 1, 4);
        string breed = PickOutlawBreed(prov, tier, forCamp: false);
        var band = new Party
        {
            Id = S.NextId++, Kind = PartyKind.Bandit, Breed = breed,
            Name = OutlawBandName(breed, pos, prov),
            Pos = pos, Goal = pos, PatrolProvince = prov.Id,
        };
        MusterBand(band);
        S.Parties.Add(band);
    }

    /// Outlaw camp cleared: log it and reward the victor.
    void BanditCampCleared(Party camp, Party? taker)
    {
        if (taker == Player)
        {
            Captain.Renown += 12;
            Log($"You clear {camp.Name}, making the roads safer for a time.");
        }
        else if (taker != null)
            LogAll($"{taker.Name} clears {camp.Name}.");
    }

    /// How many bands hunt you at once; the rest go about their business.
    const int BandHunters = 4;

    /// Archetype-driven outlaw AI: camps hold fast; highwaymen stalk caravans; poachers keep to woods;
    /// reivers and robber knights range wide and strike boldly; deserters hold their nerve better.
    void BanditThink(Party p)
    {
        if (p.Lair) { p.Moving = false; p.ChaseId = -1; p.Task = "hold"; p.TaskUntil = (float)S.Hours + 24; return; }
        float me = Rules.Strength(p);
        float sight = p.Breed is "reivers" or "robbers" ? B.Vision * 1.3f : B.Vision * 1.15f;
        var near = Visible(p, sight).Where(q => Hostile(p, q) && !Spared(q)).ToList();

        float fleeRatio = B.OutlawBoldness * (p.Breed switch { "robbers" => 1.25f, "deserters" or "corsairs" => 1.15f, _ => 1.05f });
        float chaseRatio = B.OutlawBoldness * (p.Breed switch { "robbers" => 1.05f, "deserters" or "corsairs" => 0.96f, _ => 0.90f });

        if (near.FirstOrDefault(q => !q.Lair && Rules.Strength(q) * Dread(q) > me * fleeRatio * (q.Kind == PartyKind.Lord ? 0.9f : 1f)) is Party threat)
        {
            var away = p.Pos - threat.Pos;
            p.Goal = p.Pos + (away.LengthSquared() > 0.01f ? Vector2.Normalize(away) : Vector2.UnitX) * 20 * Map.Spread;
            p.ChaseId = -1; p.Moving = true; p.Task = "flee"; p.TaskUntil = (float)S.Hours + 2;
            return;
        }

        // Highwaymen and reivers prioritize merchant caravans when spotted.
        if (p.Breed is "highwaymen" or "reivers" or "robbers")
        {
            var caravan = near.Where(q => q.Kind == PartyKind.Caravan && Rules.Strength(q) * Dread(q) < me * chaseRatio)
                .OrderBy(q => Vector2.Distance(q.Pos, p.Pos)).FirstOrDefault();
            if (caravan != null)
            {
                p.ChaseId = caravan.Id; p.Moving = true; p.Task = "raid"; p.TaskUntil = (float)S.Hours + 4;
                return;
            }
        }

        // At most BandHunters bands chase the player at once; bandits are wary of armed lords and only jump severely weakened ones.
        int hunters = 0;
        var parties = S.Parties;
        int playerId = Player.Id;
        for (int i = 0; i < parties.Count; i++)
        {
            var q = parties[i];
            if (q != p && q.Kind == PartyKind.Bandit && !q.Down && q.ChaseId == playerId && ++hunters >= BandHunters) break;
        }
        bool crowded = hunters >= BandHunters;
        if (near.Where(q => !q.Lair && q.Kind != PartyKind.Monster && !(crowded && q == Player)
                && Rules.Strength(q) * Dread(q) < me * chaseRatio * (q.Kind == PartyKind.Lord ? 0.75f : 1f))
            .OrderBy(q => Vector2.Distance(q.Pos, p.Pos)).FirstOrDefault() is Party prey)
        {
            p.ChaseId = prey.Id; p.Moving = true; p.Task = "hunt"; p.TaskUntil = (float)S.Hours + 4;
            return;
        }

        p.ChaseId = -1;
        if (BandRaid(p)) return;
        p.Task = "roam";
        // Stay roughly tethered to home camp or patrol province so outlaws don't all drift into one clump.
        Vector2 anchor = p.Pos;
        if (p.LairId >= 0 && PartyById(p.LairId) is Party camp && !camp.Down) anchor = camp.Pos;
        else if (p.PatrolProvince >= 0 && p.PatrolProvince < S.Provinces.Count) anchor = S.Provinces[p.PatrolProvince].Center;

        float roamR = p.Breed is "reivers" or "robbers" ? 28 : p.Breed == "poachers" ? 16 : 20;
        var toAnchor = anchor - p.Pos;
        if (toAnchor.Length() > roamR * Map.Spread)
            p.Goal = anchor + new Vector2(rng.Range(-10, 10), rng.Range(-10, 10)) * Map.Spread;
        else
            p.Goal = p.Pos + new Vector2(rng.Range(-18, 18), rng.Range(-18, 18)) * Map.Spread;
        // Too many in your country: those you cannot see drift off, or bands nothing can beat would gather round you.
        if (Musters(p))
        {
            var out_ = p.Pos - Player.Pos;
            float d2 = out_.LengthSquared();
            float pSight = PlayerSight, reach = pSight * B.BanditNearRange;
            if (d2 > pSight * pSight && d2 < reach * reach && BanditsNearPlayer > B.BanditNearMax)
                p.Goal = p.Pos + Vector2.Normalize(out_) * 24 * Map.Spread;
        }
        p.Moving = true; p.TaskUntil = (float)S.Hours + 2.5f;
    }

    /// With nothing to hunt, a band looks for a village to sack: now and then one is picked, marched on and set upon.
    bool BandRaid(Party p)
    {
        if (!RegularBand(p)) return false;
        if (p.RaidOn < 0)
        {
            if (S.Hours < p.NextRaid) return false;
            // A band new to the land (or an old save's) takes a few days to find its feet, not all on one night.
            bool fresh = p.NextRaid <= 0;
            p.NextRaid = (float)S.Hours + B.RaidEveryDays * 24 * rng.Range(0.5f, 1.5f);
            if (fresh) return false;
            p.RaidOn = RaidTarget(p, B.RaidRange)?.Id ?? -1;
            if (p.RaidOn < 0) return false;
        }
        var v = SettlementById(p.RaidOn);
        if (!CanRaid(v)) { p.RaidOn = -1; return false; }
        if (Vector2.Distance(p.Pos, v.Pos) < 2.5f * Map.Spread) { p.RaidOn = -1; return BeginRaid(p, v); }
        p.Task = "raid"; p.Goal = v.Pos; p.Moving = true; p.TaskUntil = (float)S.Hours + 2;
        return true;
    }

    /// Short uppercase role label for tooltips and encounter panels.
    public string OutlawAllegiance(Party p)
    {
        if (p.CharId >= 0 && CharacterById(p.CharId) is Character ch)
            return ch.Kind == "pretender" ? "REBEL PRETENDER" : "BRIGAND KING";
        if (p.HomeId >= 0) return "REBELS";
        if (p.Lair)
        {
            return p.Breed switch
            {
                "poachers" => "POACHER CAMP — ARCHER HIDEOUT",
                "reivers" => "REIVER CAMP — MOUNTED HIDEOUT",
                "corsairs" => "CORSAIR COVE — SEA RAIDER HIDEOUT",
                "robbers" => "ROBBER KNIGHT HOLD",
                _ => "BANDIT CAMP — OUTLAW HIDEOUT",
            };
        }
        return p.Breed switch
        {
            "poachers" => "FOREST POACHERS — ARCHERS",
            "deserters" => p.PatrolProvince >= 0 && p.PatrolProvince < S.Provinces.Count && S.Provinces[p.PatrolProvince].Faction >= 0
                ? $"DESERTERS OF THE {FactionNames[S.Provinces[p.PatrolProvince].Faction].ToUpperInvariant()}"
                : "WAR DESERTERS",
            "reivers" => "BORDER REIVERS — MOUNTED RAIDERS",
            "corsairs" => "SEA RAIDERS — COASTAL REAVERS",
            "robbers" => "ROBBER KNIGHTS — ELITE OUTLAWS",
            _ => "HIGHWAYMEN — ROAD BANDITS",
        };
    }
}
