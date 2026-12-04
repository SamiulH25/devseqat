using Microsoft.Xna.Framework;

namespace Ironfield;

/// SelfTest: Living World & Single-Player Activities (docs/pre-demo/LIVING_WORLD.md LW1-LW9).
public static partial class SelfTest
{
    static void LivingWorldGatherings()
    {
        var c = Campaign.New(77);
        Check(c.ActiveGatherings.Count() >= Campaign.GatheringsMin, $"Day 1 has at least {Campaign.GatheringsMin} gatherings ({c.ActiveGatherings.Count()})");
        Check(c.ActiveGatherings.Any(g => g.Kind == GatheringKind.Tournament && g.Phase == GatheringPhase.Open), "Day 1 opens with a live Tournament");
        Check(c.ActiveGatherings.Any(g => g.AttendingLords.Count > 0), "AI lords are invited to gatherings");

        // Tick 16 days headless: lords travel, gatherings open and resolve cleanly on their own with real AI winners.
        int seenAttend = 0;
        for (int i = 0; i < 16 * 24; i++)
        {
            c.Tick(1f);
            c.Encounter = null;
            c.Arrived = null;
            if (c.S.Parties.Any(p => p.Kind == PartyKind.Lord && p.Task == "attend")) seenAttend++;
        }
        Check(seenAttend > 0, $"AI lords actively take the 'attend' task on the map ({seenAttend} hours seen)");
        Check(c.RecentGatherings.Any(g => g.Summary != ""), "missed gatherings resolve headlessly with Chronicle summaries");
        Check(c.ActiveGatherings.Count() >= Campaign.GatheringsMin, "seasonal scheduler keeps 3-4 gatherings running");

        // Tavern rumours surface active gatherings.
        var town = c.S.Settlements.First(s => s.Kind == SettlementKind.Town);
        Check(c.Rumours(town).Any(r => r.Kind == "gathering"), "tavern rumours surface active World Gatherings");

        // Persistence round-trip.
        var back = CampaignState.Deserialize(c.S.Serialize());
        Check(back.Gatherings.Count == c.S.Gatherings.Count, "gatherings survive save/load");
        Check(back.RealmChampions.Count == c.S.RealmChampions.Count, "realm champions survive save/load");
        Check(back.WorldRng == c.S.WorldRng, "WorldRng stream survives save/load");
    }

    static void LivingWorldTournaments()
    {
        var c = Campaign.New(81);
        c.Captain.Contract = -1; // independent free captain welcome in all 7 realms
        c.S.Gold = 3000;
        string[] peoples = { "azure", "crimson", "northern", "steppe", "southern", "league", "order" };

        // Verify all 7 cultural formats build valid brackets and playable 3D setups.
        foreach (var p in peoples)
        {
            var rounds = Campaign.TournamentRounds(p);
            Check(rounds.Length == 3, $"{p} tournament has 3 rounds");
            var host = c.S.Settlements.FirstOrDefault(s => s.Kind == SettlementKind.Town && Factions.PeopleOf(s.Culture) == p)
                ?? c.S.Settlements.First(s => s.Kind == SettlementKind.Town);
            var g = c.SpawnWorldGathering(GatheringKind.Tournament, host)!;
            g.Culture = p;
            g.Phase = GatheringPhase.Open;
            c.BuildTournamentRoster(g);
            Check(g.Tourney!.Entrants.Count == 8, $"{p} bracket has 8 entrants");

            Check(c.EnterTournament(g) == null, $"can enter {p} tournament");
            Check(c.PlaceTournamentWager(g, 50) == null, $"can wager in {p} tournament");
            var setup = c.PrepareTournamentRound(g);
            Check(setup.Activity == "tournament_round" && setup.Options.Tournament && setup.Options.ArenaMode != "", $"{p} builds playable Lists BattleSetup");

            // Step actual Battle sim for 2 seconds to verify zero crashes on every cultural format!
            var b = new Battle(setup.Seed, setup.Player, setup.Enemy, setup.Options);
            for (int t = 0; t < 120 && b.Winner < 0; t++) b.Update(1f / 60f);

            // Force-win all 3 rounds and verify crown, purse, champion title, and cultural bonuses.
            for (int r = 0; r < 3 && !g.Tourney.Finished; r++)
            {
                var rs = c.PrepareTournamentRound(g);
                c.FinishBattle(new BattleResult(0, 12, new List<CompanyResult>(), LeaderFate.Unhurt, LeaderFate.Unhurt, 0), rs);
            }
            Check(g.Tourney.Won && c.RealmChampionName(p) == c.Me.Name, $"{p} tournament crowns player as reigning champion");
            if (p == "league") Check(c.S.MercPayBonusUntil > c.S.Hours, "Brinemere Proving grants 30-day contract pay bonus");
            if (p == "crimson") Check(c.ClaimRoseCourtFavour(g) == null, "Vespra Rose Court allows claiming favour");
        }

        // Hosting a tournament in player's own fief.
        var fief = c.S.Settlements.First(s => s.Kind == SettlementKind.Town && c.GatheringAt(s) == null);
        fief.Owner = c.Player.Id;
        Check(c.HostTournament(fief) == null, "player can host a tournament in their own fief");
        Check(c.GatheringAt(fief) is { Kind: GatheringKind.Tournament, PlayerHosted: true }, "hosted tournament appears at fief");
    }

    static void LivingWorldArenaAndDice()
    {
        var c = Campaign.New(83);
        c.S.Gold = 1000;
        var town = c.S.Settlements.First(s => s.Kind == SettlementKind.Town && !c.Refuses(s));

        // Practice Arena bouts: pit brawl, tilt, archery, free spar.
        float goldBefore = c.S.Gold;
        var bSetup = c.PrepareArenaBout(town, "brawl");
        Check(bSetup.Activity == "arena" && bSetup.Options.Tournament, "pit brawl builds blunted arena battle");
        c.FinishBattle(new BattleResult(0, 15, new List<CompanyResult>(), LeaderFate.Unhurt, LeaderFate.Unhurt, 0), bSetup);
        Check(c.S.Gold > goldBefore, "winning pit brawl pays coin purse");
        Check(!c.ArenaPaidReady(town), "paid arena bout sets 24h cooldown");
        Check(c.CannotEnterArena(town, paid: false) == null, "free sparring stays available during paid cooldown");

        var archSetup = c.PrepareArenaBout(town, "archery");
        Check(archSetup.Options.PlayerType!.Range > 0 && archSetup.Options.ArenaMode == "archery", "archery bout equips bow");

        // Your own horse stays outside a bout fought on foot; each people's yard has its own bout.
        c.Captain.Kit.Horse = Gear.InSlot("horse").First(g => g.Mount != "").Id;
        foreach (var mode in new[] { "brawl", "archery", "spar" })
            Check(c.PrepareArenaBout(town, mode).Options.PlayerOnFoot, $"{mode} is fought on foot though you own a horse");
        string was = town.Culture;
        c.Captain.Kit.Horse = Gear.InSlot("horse").First(g => g.Mount == "").Id;
        foreach (var f in Factions.All.Select(f => f.Culture).Distinct())
        {
            town.Culture = f;
            var yard = ArenaDef.Of(f);
            var bout = c.PrepareArenaBout(town, "signature");
            bout.Options.AutoPlayer = true;
            var whole = new Battle(bout.Seed, bout.Player, bout.Enemy, bout.Options);
            for (int i = 0; i < 60 * 300 && whole.Winner < 0; i++) whole.Update(1 / 60f);
            Console.WriteLine($"yard {f}: {yard.Bout} {(whole.Winner < 0 ? "unfinished" : whole.Winner == 0 ? "won" : "lost")} in {whole.Time:0} s");
            Check(whole.Winner >= 0, $"{f}: the bout comes to an end");
            bout.Options.AutoPlayer = false;
            Check(yard.Name != "THE PRACTICE YARD" && bout.Options.ArenaPeople == f, $"{f} has its own yard");
            Check(bout.Options.PlayerOnFoot != yard.Mounted, $"{f}: the horse only for a mounted bout, lent if you own none");
            Check(bout.Player.Companies.Sum(k => k.Count) == yard.Allies, $"{f}: your side");
            var b = new Battle(bout.Seed, bout.Player, bout.Enemy, bout.Options);
            for (int i = 0; i < 60; i++) b.Update(1 / 60f);
            Check(b.Player.Active && b.Winner < 0 && b.Units.All(u => u.Active && u.Pos.Length() < 14), $"{f}: both sides start inside the marks and the bout is on");
        }
        town.Culture = was;

        // A ring puts a man out; first blood ends it.
        var ring = Battle.Empty(5, new BattleOptions { RingRadius = 7 });
        ring.Player.Pos = new Vector2(9, 0);
        ring.Update(1 / 60f);
        Check(!ring.Player.Active && ring.Winner == 1, "stepping out of the ring loses");
        var blood = Battle.Empty(6, new BattleOptions { YieldBelow = 0.67f });
        blood.EnemyCaptain.Hp = blood.EnemyCaptain.Type.MaxHp * 0.5f;
        blood.Update(1 / 60f);
        Check(blood.Winner == 0, "first blood wins the bout");

        // Crowns & Bones tavern dice.
        Check(c.StartDiceGame(town, "regular", 40) == null && c.ActiveDice != null, "starts Crowns & Bones dice game");
        var d = c.ActiveDice!;
        for (int round = 0; round < 3 && !d.Done; round++)
        {
            c.DiceRoll();
            Check(d.Rolled && d.MyDice.All(v => v >= 1 && v <= 6), "dice roll produces 1-6 values");
            d.Hold[0] = true;
            c.DiceRoll(); // reroll
            c.DiceStand();
        }
        Check(d.Done, "Crowns & Bones finishes cleanly in <= 3 rounds");
        Check(Campaign.ScoreDiceHand(new[] { 4, 4, 4 }, "azure").Score > Campaign.ScoreDiceHand(new[] { 6, 6, 5 }, "azure").Score, "Crowns beat Knights");
    }

    static void LivingWorldHuntsFeastsFairsVigils()
    {
        var c = Campaign.New(85);
        c.S.Gold = 3000;
        var town = c.S.Settlements.First(s => s.Kind == SettlementKind.Town && !c.Refuses(s));

        // 1. Royal Hunt
        var hunt = c.SpawnWorldGathering(GatheringKind.Hunt, town)!;
        hunt.Phase = GatheringPhase.Open;
        c.ChooseHuntApproach(hunt, "smoke");
        var hSetup = c.PrepareHuntBattle(hunt);
        Check(hSetup.Activity == "hunt" && hSetup.Options.EnemyMorale < 0, "smoke approach shakes quarry morale");
        int trophiesBefore = c.Me.HuntTrophies;
        c.FinishBattle(new BattleResult(0, 20, new List<CompanyResult>(), LeaderFate.Unhurt, LeaderFate.Slain, 0), hSetup);
        Check(c.Me.HuntTrophies == trophiesBefore + 1 && c.GoodsCount > 0, "winning Royal Hunt awards trophy and spoils");

        // 2. Grand Feast + HallFolk + Recite Deeds + Dawn Duel
        var castle = c.S.Settlements.First(s => s.Kind != SettlementKind.Village && c.GatheringAt(s) == null && !c.Refuses(s));
        var feast = c.SpawnWorldGathering(GatheringKind.Feast, castle)!;
        feast.Phase = GatheringPhase.Open;
        foreach (int pid in feast.AttendingLords) if (!feast.ArrivedLords.Contains(pid)) feast.ArrivedLords.Add(pid);
        var hall = c.HallFolk(castle);
        Check(hall.Count >= feast.ArrivedLords.Count(id => c.PartyById(id) is { Down: false, Captive: false }), "Feast attendees appear in 3D HallFolk");
        Check(c.ReciteFeastDeeds(feast) == null && feast.FeastDeedsDone, "can recite deeds at Feast");
        Check(c.GiftAtFeast(feast) == null && feast.FeastGiftDone, "can present gifts at Feast");
        if (hall.FirstOrDefault(ch => ch.Kind == "lord" && !ch.Traits.Contains("Cautious")) is Character duelLord)
        {
            var dSetup = c.PrepareDawnDuel(feast, duelLord);
            c.FinishBattle(new BattleResult(0, 10, new List<CompanyResult>(), LeaderFate.Unhurt, LeaderFate.Wounded, 0), dSetup);
            Check(duelLord.Favour >= 1, "winning Dawn Duel earns a lord's Favour");
        }

        // 3. Great Trade Fair + Live Auction + Smuggling
        var fairTown = c.S.Settlements.First(s => s.Kind == SettlementKind.Town && c.GatheringAt(s) == null && !c.Refuses(s));
        var fair = c.SpawnWorldGathering(GatheringKind.Fair, fairTown)!;
        fair.Phase = GatheringPhase.Open;
        c.BuildFairLots(fair);
        Check(fair.Lots.Count >= 3, "Fair generates auction lots");
        var lot = fair.Lots[0];
        for (int tries = 0; tries < 5 && !lot.Sold; tries++) c.PlaceAuctionBid(fair, lot);
        Check(lot.Sold, "Live auction lot resolves cleanly through bidding");
        fairTown.Besieged = true;
        c.Player.Food = 10;
        var (smErr, smBattle) = c.AttemptBlockadeRun(fairTown);
        Check(smErr == null, "blockade run succeeds or launches picket fight");
        if (smBattle != null) c.FinishBattle(new BattleResult(0, 10, new List<CompanyResult>(), LeaderFate.Unhurt, LeaderFate.Slain, 0), smBattle);

        // 4. Night Vigil (verify multi-wave spawning in actual Battle!) & Ruin Delve
        var shrine = c.Sites.First(x => x.Kind is "shrine" or "stones");
        var vSetup = c.PrepareNightVigil(shrine, solo: false);
        Check(vSetup.Options.VigilWaves == 2 && vSetup.Options.ArenaMode == "vigil", "Night Vigil configures 2 reinforcement waves");
        var vb = new Battle(vSetup.Seed, vSetup.Player, vSetup.Enemy, vSetup.Options);
        // Kill opening enemy wave -> Battle.CheckEnd must spawn Wave 2 instead of ending immediately!
        foreach (var u in vb.Units.Where(u => u.Team == 1)) { u.Hp = 0; u.Dead = true; }
        vb.Update(1f / 60f);
        Check(vb.Winner < 0 && vb.Units.Any(u => u.Team == 1 && u.Active), "clearing Night Vigil wave 1 raises wave 2 of the Unquiet");
        c.FinishBattle(new BattleResult(0, 40, new List<CompanyResult>(), LeaderFate.Unhurt, LeaderFate.Slain, 0), vSetup);
        Check(c.S.Relic, "winning Night Vigil grants/fills Saint's Relic");

        var ruin = c.Sites.First(x => x.Kind == "ruin");
        var delveSetup = c.PrepareRuinDelve(ruin);
        Check(delveSetup.Activity == "delve" && delveSetup.Options.ArenaMode == "delve", "Ruin Delve builds compact delve battle");
        var delveRep = c.FinishBattle(new BattleResult(0, 25, new List<CompanyResult>(), LeaderFate.Unhurt, LeaderFate.Slain, 0), delveSetup);
        Check(delveRep.Won && delveRep.Loot > 0, "winning Ruin Delve pays hoard spoils");
    }
}
