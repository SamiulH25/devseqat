using Microsoft.Xna.Framework;

namespace Ironfield;

/// Royal Hunts & Great Beast Drives (docs/pre-demo/LIVING_WORLD.md LW5).
/// Ties into THE_WILD (Wild.cs, Monsters.cs, Goods.cs): AI lords ride out after apex beasts; player can join or host.
public sealed partial class Campaign
{
    public const int HostHuntCost = 300;

    /// Pick a worthy beast quarry currently roaming the map for a Royal Hunt.
    Party? PickHuntQuarry(Vector2? near = null)
    {
        var q = S.Parties.Where(p => !p.Down && p.Kind == PartyKind.Monster && !p.Crisis
            && (p.Legendary || p.Breed is "troll" or "wyvern" or "bear" or "spider" or "boar" or "werewolf" or "griffon" or "basilisk"));
        if (near is Vector2 pos) q = q.OrderBy(p => Vector2.Distance(p.Pos, pos));
        else q = q.OrderByDescending(p => p.Legendary ? 1 : 0).ThenByDescending(p => Rules.Strength(p));
        return q.FirstOrDefault();
    }

    public string? CannotJoinHunt(WorldGathering g)
    {
        if (g.Kind != GatheringKind.Hunt || g.Phase != GatheringPhase.Open) return "THE HUNT IS NOT READY TO RIDE";
        var host = SettlementById(g.SettlementId);
        if (host != null && Refuses(host)) return "THIS PLACE REFUSES YOUR BANNER";
        if (S.Hours < Captain.WoundedUntil) return "YOU ARE TOO HURT TO HUNT";
        if (PartyById(g.TargetId) is not Party q || q.Down) return "THE QUARRY IS ALREADY GONE";
        return null;
    }

    /// Choose a tracking approach ("dawn", "smoke", "ride") before launching the playable Hunt battle.
    public void ChooseHuntApproach(WorldGathering g, string approach)
    {
        g.HuntTracked = true;
        g.HuntApproach = approach;
        if (PartyById(g.TargetId) is Party q && !q.Down) TrackQuarry(q.Id);
    }

    /// Build a playable small-band Hunt battle: Captain + Companions + 8 picked hunters + attending lords' hunting retinues vs the apex beast!
    public BattleSetup PrepareHuntBattle(WorldGathering g)
    {
        var host = SettlementById(g.SettlementId)!;
        var quarry = PartyById(g.TargetId);
        string breed = quarry?.Breed ?? "bear";
        bool dawn = g.HuntApproach == "dawn";
        bool smoke = g.HuntApproach == "smoke";
        bool ride = g.HuntApproach == "ride";
        bool skilledScout = HasCompanion("Scout") || Captain.Origin is "poacher" or "marcher";

        var myCompanies = new List<Company>();
        string myTroop = PickBestPlayerTroop(ride) ?? Armies.LineTroop(ride ? "horse" : "archers", Math.Clamp(2 + Captain.Level / 3, 2, 5), Math.Max(0, host.Faction));
        myCompanies.Add(new Company(myTroop, 8, Rules.TroopRole(myTroop), -1, "Your Hunting Band", 92));

        // Add small 4-man hunting retinues for each arrived AI lord (capped at 3 lords so the clearing stays intimate).
        int allies = 0;
        foreach (int pid in g.ArrivedLords.Concat(g.AttendingLords).Distinct().Take(3))
        {
            if (PartyById(pid) is not Party lp || lp.Down) continue;
            string lTroop = Armies.LineTroop(ride ? "horse" : "spears", Math.Clamp(lp.Tier, 2, 5), Math.Max(0, lp.Faction));
            myCompanies.Add(new Company(lTroop, 4, Rules.TroopRole(lTroop), -1, $"{lp.Name}'s Hunters", 88));
            allies++;
        }

        // Build quarry force from the actual monster party (clamped to hunt clearing scale).
        var enemyCompanies = new List<Company>();
        if (quarry != null && quarry.Companies.Count > 0)
        {
            foreach (var co in quarry.Companies.Take(2))
            {
                int cnt = Math.Clamp(co.Men, 1, co.Type.Tier >= 4 ? 4 : 10);
                enemyCompanies.Add(new Company(co.Troop, cnt, Rules.RoleOf(co), -1, co.Name != "" ? co.Name : quarry.Name, smoke ? 65 : 85));
            }
        }
        else
        {
            enemyCompanies.Add(new Company("bear", 2, "infantry", -1, "Great Crag-Bears", smoke ? 65 : 85));
        }

        string quarryName = quarry?.Name ?? "The Great Beast";
        var opts = new BattleOptions
        {
            Cap = 60,
            Scouted = true,
            PlayerOnFoot = !ride,
            EnemyMorale = (smoke ? -18 : 0) + (skilledScout ? -8 : 0),
            EnemyDamage = Settings.Current.EnemyDamage,
            EnemyLeader = quarry != null ? LeaderOf(quarry) : Troops.Get("bear").Clone(),
            Ground = ride ? TerrainParams.Lists : GroundFor(quarry ?? Player, 0),
            Weather = new Weather(dawn ? 7 : 13, 0, dawn ? 0.25f : 0, Winter && Factions.PeopleOf(host.Culture) == "northern"),
            Palette = new[] { PlayerPalette, 3 },
            PlayerArms = PlayerBanner(),
            ArenaMode = "hunt",
            Standing = ActiveBuffs.Concat(new[] { "quarry_known" }).ToArray(),
        }.WithCaptain(Captain);

        return new BattleSetup
        {
            Seed = Rng.Mix(S.Seed, g.Id, 241),
            EnemyName = quarryName,
            Activity = "hunt",
            ActivityId = g.Id,
            ActivityTag = breed,
            Player = new ArmySpec("The Royal Hunt", 0, myCompanies),
            Enemy = new ArmySpec(quarryName, 0, enemyCompanies),
            Options = opts,
        };
    }

    public BattleReport AutoResolveHunt(WorldGathering g)
    {
        var setup = PrepareHuntBattle(g);
        bool won = WorldRng.Chance(Math.Clamp(0.55f + Skill("Arms") / 200f + (HasCompanion("Scout") ? 0.12f : 0), 0.25f, 0.9f));
        return FinishHuntBattle(new BattleResult(won ? 0 : 1, 0, new List<CompanyResult>(), LeaderFate.Unhurt, LeaderFate.Slain, 0), setup);
    }

    BattleReport FinishHuntBattle(BattleResult r, BattleSetup setup)
    {
        bool won = r.Winner == 0;
        var g = GatheringById(setup.ActivityId);
        var host = g != null ? SettlementById(g.SettlementId) : null;
        var quarry = g != null ? PartyById(g.TargetId) : null;
        string breed = setup.ActivityTag != "" ? setup.ActivityTag : quarry?.Breed ?? "bear";
        var skillsBefore = new Dictionary<string, float>(Captain.Skills);

        Practise("Arms", won ? 2.5f : 1.2f);
        Practise("Scouting", won ? 2.5f : 1f);

        float coin = 0, renown = won ? 18 : 3;
        if (won && g != null)
        {
            if (quarry != null) { quarry.Down = true; S.DefeatedFoes.Add(quarry.Id); }
            coin = g.Purse;
            S.Gold += coin;
            Me.HuntTrophies++;
            // Award beast spoil lots into player's Goods.
            string spoilId = breed switch
            {
                "troll" => "troll_hide", "wyvern" => "wyvern_sting", "spider" => "spider_silk",
                "basilisk" => "basilisk_eye", "harpy" or "griffon" => "harpy_quills", "wolf" => "dire_fang",
                _ => "bear_pelt",
            };
            S.Goods[spoilId] = S.Goods.GetValueOrDefault(spoilId) + 3;
            AddBuff("feasted", 3);

            // Opinion & cultural ripples.
            if (g.HostCharId >= 0 && S.Characters.FirstOrDefault(c => c.Id == g.HostCharId) is Character hc)
                Remember(hc, Me, $"claimed the trophy at {g.Title}", 15);
            foreach (int pid in g.ArrivedLords.Concat(g.AttendingLords).Distinct())
                if (PartyById(pid) is Party lp && CharacterOf(lp) is Character lc)
                    Remember(lc, Me, $"rode in {g.Title} together", 6);
            if (breed == "wolf")
                foreach (var sl in S.Characters.Where(c => c.Kind == "lord" && !c.Dead && Factions.PeopleOf(c.Culture) == "steppe"))
                    Remember(sl, Me, "hunted sacred wolves", -10);
            else if (breed is "bear" or "troll" && host != null && Factions.PeopleOf(host.Culture) == "northern")
                foreach (var nl in S.Characters.Where(c => c.Kind == "lord" && !c.Dead && Factions.PeopleOf(c.Culture) == "northern"))
                    Remember(nl, Me, $"slew the {breed} at {g.Title}", 10);

            if (host != null) S.Provinces[host.Province].Wildness = MathF.Max(0, S.Provinces[host.Province].Wildness - 18);
            g.WinnerCharId = Me.Id;
            g.WinnerName = Me.Name;
            g.Summary = $"{Me.Name} claimed the trophy of {setup.EnemyName} in {g.Title}.";
            Deed($"Claimed the trophy of {setup.EnemyName} in {g.Title} (+3 {GoodsOf(spoilId).Name}).", "hunts");
            RecordVerse("hunter", host?.Name ?? "the wilds", host?.Pos ?? Player.Pos, $"Bring down {setup.EnemyName} in {g.Title}.", setup.EnemyName);
            ResolveGathering(g);
        }
        else if (g != null)
        {
            LogYours($"{setup.EnemyName} broke through the hunting line and escaped into the wilds.");
            if (r.Captain != LeaderFate.Unhurt) Captain.WoundedUntil = MathF.Max(Captain.WoundedUntil, (float)S.Hours + 48);
            ResolveGathering(g);
        }

        Captain.Renown += renown;
        Report = new BattleReport(won, setup.EnemyName, new List<CompanyReport>(), coin, 0, 0, renown, 0, r.Captain)
        {
            Rises = Skills.Rises(Captain, skillsBefore),
        };
        return Report;
    }

    /// Host a Great Hunt from one of your own fiefs.
    public string? HostHunt(Settlement fief)
    {
        if (fief.Owner != Player.Id || fief.Kind == SettlementKind.Village) return "ONLY AT YOUR OWN TOWN OR CASTLE";
        if (fief.Besieged) return "NOT WHILE BESIEGED";
        if (GatheringAt(fief) != null) return "A GATHERING IS ALREADY SCHEDULED HERE";
        if (S.Gold < HostHuntCost) return $"NEEDS {HostHuntCost} CROWNS";
        var quarry = PickHuntQuarry(fief.Pos);
        if (quarry == null) return "NO GREAT BEAST STALKS THESE LANDS";
        S.Gold -= HostHuntCost;
        SpawnWorldGathering(GatheringKind.Hunt, fief, playerHosted: true, targetId: quarry.Id);
        AudioEngine.Current?.Play(Cue.Horn, 0.7f);
        return null;
    }

    /// Headless AI resolution when the player didn't join the hunt.
    void ResolveHuntGathering(WorldGathering g)
    {
        if (g.WinnerName != "") return;
        var quarry = PartyById(g.TargetId);
        var host = SettlementById(g.SettlementId);
        var hunters = g.ArrivedLords.Concat(g.AttendingLords).Distinct()
            .Select(PartyById).Where(p => p != null && !p.Down && !p.Captive).Cast<Party>().ToList();
        if (hunters.Count == 0 || quarry == null || quarry.Down)
        {
            g.Summary = $"{g.Title} dispersed without bringing the quarry to bay.";
            return;
        }
        var wr = WorldRng;
        var lead = wr.Pick(hunters);
        if (wr.Chance(0.68f))
        {
            quarry.Down = true;
            if (host != null) S.Provinces[host.Province].Wildness = MathF.Max(0, S.Provinces[host.Province].Wildness - 12);
            if (CharacterOf(lead) is Character lc) { lc.HuntTrophies++; g.WinnerCharId = lc.Id; }
            g.WinnerName = lead.Name;
            g.Summary = $"{lead.Name} brought down {quarry.Name} during {g.Title}.";
        }
        else
        {
            if (CharacterOf(lead) is Character lc) lc.WoundedUntil = (float)S.Hours + 4 * 24f;
            g.WinnerName = quarry.Name;
            g.Summary = $"{quarry.Name} mauled {lead.Name}'s hunting party and escaped {g.Title}!";
        }
        Log(g.Summary, LogLevel.Notable);
    }
}
