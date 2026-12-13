using Microsoft.Xna.Framework;

namespace Ironfield;

/// Campaign: battles with you (PrepareBattle, FinishBattle, auto-resolve, retreat, parley) and applying any battle's result (Apply).
public partial class Campaign
{
    // ---------- applying a battle ----------

    /// Apply a battle's result to the campaign (played or auto-resolved). Returns the report for the results screen.
    public BattleReport Apply(BattleResult r, IReadOnlyList<Party> side0, IReadOnlyList<Party> side1, string enemyName, bool siegeBattle = false)
    {
        var lookup = new Dictionary<int, (Party P, CompanyRecord C, int Team)>();
        foreach (var p in side0) foreach (var c in p.Companies) lookup[c.Id] = (p, c, 0);
        foreach (var p in side1) foreach (var c in p.Companies) lookup[c.Id] = (p, c, 1);
        float startStrength0 = side0.Sum(Rules.Strength), startStrength1 = side1.Sum(Rules.Strength);
        var before = side0.Concat(side1).ToDictionary(p => p, p => p.Men);
        bool playerIn = side0.Contains(Player) || side1.Contains(Player);
        int playerTeam = side0.Contains(Player) ? 0 : 1;
        if (playerIn) S.LastBattleWon = r.Winner == playerTeam;
        if (playerIn) Signal(r.Winner == playerTeam ? "won" : "lost");
        bool won = r.Winner == playerTeam;
        float loot = 0, ransom = 0;
        var worth = new Dictionary<string, float>(); // the loot by kind of goods, before it is split into crowns and goods
        var guaranteedGoods = new Dictionary<string, int>(); // guaranteed trophies from slain great beasts
        var beatenHumanTroops = new List<(UnitType Type, int Lost)>(); // defeated human troops for salvaged gear & provisions
        var reports = new List<CompanyReport>();
        rollNews.Clear();
        rollFell.Clear();
        claim = null;
        if (playerIn) S.MentionPool.Clear(); // the last battle's men of the day (C4)
        // L5: the battle's name, and whether a win here is worth a battle honour (outnumbered, their captain slain, a wall taken).
        string field = playerIn ? BattleName(Player.Pos, siegeBattle) : "";
        if (playerIn && won) field = WorkingRemembered(r, field); // a great working of yours names the day (docs/archive/ARCANA.md AR8)
        rollField = field; // the fallen are kept under it (C7)
        if (playerIn) SnapshotRoll(); // what the battle does to each named man, for the party screen (C8)
        float mine = playerTeam == 0 ? startStrength0 : startStrength1, theirs = playerTeam == 0 ? startStrength1 : startStrength0;
        bool notable = playerIn && won && (theirs >= 1.5f * MathF.Max(1, mine) || r.EnemyLeader == LeaderFate.Slain || siegeBattle);
        float odds = Math.Clamp(theirs / MathF.Max(1, mine), 0.3f, 2f); // beating the weak teaches and earns little
        int foeFaction = (playerTeam == 0 ? side1 : side0).Select(SideOf).FirstOrDefault(f => f >= 0, -1);

        foreach (var cr in r.Companies)
        {
            if (!lookup.TryGetValue(cr.Id, out var e)) continue;
            var (p, c, team) = e;
            bool teamWon = r.Winner == team;
            int menBefore = c.Men;
            string foe = team == 0 ? side1.FirstOrDefault()?.Name ?? "" : side0.FirstOrDefault()?.Name ?? "";
            float surgeon = p == Player ? Skill("Medicine") / 500f + (Has("Surgeon") ? 0.1f : 0) + Gift("survive") : 0;
            int killedAll = 0, woundedAll = 0, capturedAll = 0, fledLostAll = 0;
            // Casualties come off each stack by its own armour (2.3); a battle without a breakdown counts as the company's face.
            var parts = cr.Stacks ?? new[] { new StackResult(c.Troop, cr.Start, cr.Standing, cr.Fled, cr.Fallen) };
            foreach (var sr in parts)
            {
                var st = c.Stacks.FirstOrDefault(x => x.Troop == sr.Troop);
                if (st == null) continue;
                var (killed, wounded, captured, fledBack) = StackLosses(p, c, cr, sr, st, teamWon, surgeon, foe);
                killedAll += killed; woundedAll += wounded; capturedAll += captured; fledLostAll += sr.Fled - fledBack;
                if (playerIn && team != playerTeam && won)
                {
                    int lost = sr.Fallen + sr.Fled;
                    if (lost > 0)
                    {
                        string kind = GoodsFrom(st.Type);
                        worth[kind] = worth.GetValueOrDefault(kind) + lost * Rules.PerMan(st.Type.Cost) * B.LootRate;
                        if (st.Type.Wild)
                        {
                            // Great beasts and major wild creatures always yield trophies when slain (fixes integer truncation to 0).
                            if (sr.Fallen > 0 && (st.Type.Tier >= 4 || st.Type.Huge || st.Type.Flying))
                                guaranteedGoods[kind] = guaranteedGoods.GetValueOrDefault(kind) + sr.Fallen;
                        }
                        else beatenHumanTroops.Add((st.Type, lost));
                    }
                    if (!st.Type.Wild || st.Type.Breed == "goblin" && !st.Type.Has("boss")) // of the creatures, only goblins are taken alive (as thralls)
                        TakePrisoners(st.Troop, (int)MathF.Round(captured * MathF.Max(0, 1 + (Has("Pursuit") ? 0.25f : 0) + Gift("prisoners")))); // held, not ransomed at once (B3)
                }
            }
            // XP into each stack's pool: participation per surviving man, and the company's kill XP split by men (2.2).
            float xpPerMan = 0;
            if (cr.Deployed && c.Men > 0)
            {
                float killXp = 0;
                for (int t = 0; t < cr.KillsByTier.Length; t++) killXp += cr.KillsByTier[t] * Math.Max(1, t) * B.XpPerKillTier;
                xpPerMan = B.XpParticipation * (teamWon ? B.XpVictory : 1) + killXp / c.Men;
                int men = c.Men;
                float learn = p == Player ? B.PlayerXpRate * Math.Clamp(odds, 0.6f, 1.5f) : 1;
                xpPerMan *= learn;
                foreach (var st in c.Stacks) st.AddXp((st.Men * (B.XpParticipation * (teamWon ? B.XpVictory : 1)) + killXp * st.Men / men) * learn);
            }
            if (cr.Deployed) { c.Battles++; c.Kills += cr.Kills; }
            float lostFrac = menBefore > 0 ? (menBefore - c.Men) / (float)menBefore : 0;
            float steady = 1 - MathF.Min(0.4f, c.Roll.Count(m => !m.Hurt && (OfBanner(m) || m.Carries != "")) * 0.1f); // armed & banner veterans steady post-battle cohesion (PF3)
            c.Cohesion = Math.Clamp(c.Cohesion + (teamWon ? 5 : -5) - lostFrac * 10 * steady, 0, 30);
            if (cr.Deployed && p == Player) NotableToCompanion(c);
            if (cr.HeroFell && p == Player) HeroFell(c, foe);
            Chronicle(c, cr, teamWon, menBefore - c.Men, foe, siegeBattle, p, field);
            if (p == Player) BannerAfterBattle(c, cr, teamWon, notable, field, foeFaction);
            if (playerIn) reports.Add(new CompanyReport(c.Id, c.Name, c.Troop, team == playerTeam ? 0 : 1, menBefore, c.Men, killedAll, woundedAll, capturedAll,
                fledLostAll, xpPerMan, Rules.UpgradeReady(c), cr.Deployed));
            c.Prune();
            if (p == Player) SyncRoll(c, true, foe);
        }
        foreach (var p in side0.Concat(side1)) p.Companies.RemoveAll(c => c.Men + c.Wounded <= 0);
        if (playerIn) NameFromBattle(won);
        if (playerIn)
        {
            if (r.Duration > 0) RelicSpent(); // a fought battle (an auto-resolve has no length)
            if (r.RelicRaised) RelicSpent(); // raised in the fight (MA5)
            if (r.Duration > 0) S.Buffs.RemoveAll(b => b.Effect == "craft_marks"); // craft marks last one battle
            CompanionsAfterBattle(r, playerTeam); // XP, levels, bonds (Callings.cs, Bonds.cs)
            CompanionsReact(won ? "won" : "lost");
            if (siegeBattle) TastesReact("siege");
            CompanionsHaveWords(won);
            if (r.Omen > 0) { S.Omen += r.Omen; CompanionsReact("craft"); } // craft draws Omen (C2)
            if (r.BlackCasts > 0) BlackWorked(r.BlackCasts);
            if (won)
            {
                string foeName = (playerTeam == 0 ? side1 : side0).FirstOrDefault()?.Name ?? "the enemy";
                if (notable) RecordVerse("first_blood", field, Player.Pos, $"Won a notable victory at {field} against {foeName}.");
                int ourStart = reports.Where(x => x.Team == 0).Sum(x => x.MenBefore);
                int foeStart = reports.Where(x => x.Team == 1).Sum(x => x.MenBefore);
                if (ourStart >= 15 && foeStart >= ourStart * 1.6f)
                    RecordVerse("against_odds", field, Player.Pos, $"Defeated {foeStart} foes with {ourStart} men at {field}.");
                if (siegeBattle)
                    RecordVerse("wall_breaker", field, Player.Pos, $"Stormed {field} and broke the garrison.");
            }
            SyncLegendVerses();
            CircleDaily(); // a fallen master leaves the circle leaderless (Circle.cs)
        }

        // What the land pays for the magic: counted casts, or a guess from the circles of a fight settled off the field.
        DrainBindings(side0.Concat(side1).First().Pos, r.Duration > 0 ? r.Workings : 2 * side0.Concat(side1).Sum(p => p.Companies.Count(c => Rules.RoleOf(c) == "casters")));

        // Aftermath for each party.
        var winners = r.Winner == 0 ? side0 : side1;
        var losers = r.Winner == 0 ? side1 : side0;
        float lostStrength = (r.Winner == 0 ? startStrength1 - side1.Sum(Rules.Strength) : startStrength0 - side0.Sum(Rules.Strength));
        foreach (var p in winners) { p.Cooldown = 6; if (p.Kind is PartyKind.Lord) p.Gold += Rules.PerMan(lostStrength * 2); }
        FoughtTogether(winners); // lords remember who stood by them (LD2)
        if (playerIn && won && losers.Any(p => p.Kind == PartyKind.Lord)) HelpedWant("glory", c => PartyById(c.PartyId) is Party gp && winners.Contains(gp), "we won a great battle together");
        foreach (var p in losers)
        {
            p.Cooldown = 12;
            p.ChaseId = -1;
            if (p.Kind == PartyKind.Garrison) continue;
            if (p.Kind == PartyKind.Monster)
            {
                p.Down = true;
                OnMonsterCleared(p, playerIn && won);
                if (p.Breed == "troll") LogAll($"{p.Name} is slain near {Map.ProvinceAt(p.Pos).Name}.");
                if (p.Breed == "undead") LogAll($"{p.Name} are laid to rest.");
                if (p.Lair) { var taker = winners.FirstOrDefault(w => w.Kind is PartyKind.Player or PartyKind.Lord); if (taker != null && taker != Player) taker.Gold += p.Gold; HoldoutCleared(p, taker); }
                continue;
            }
            if (p.Kind == PartyKind.Caravan) { p.Down = true; CaravanLost(p); var robber = winners.FirstOrDefault(w => w != Player); if (robber != null) robber.Gold += p.Gold; continue; }
            if (p.Kind == PartyKind.Bandit) { p.Down = true; if (p.HomeId >= 0) RebelsBeaten(p); if (p.CharId >= 0) ThreatFalls(p, playerIn && won); if (p.Lair) { var taker = winners.FirstOrDefault(w => w.Kind is PartyKind.Player or PartyKind.Lord); if (taker != null && taker != Player) taker.Gold += p.Gold; BanditCampCleared(p, taker); } continue; }
            if (p.Kind == PartyKind.Lord && (p.Men < before[p] * 0.25f || p.Men == 0))
            {
                p.Down = true;
                p.DownUntil = (float)S.Hours + 5 * 24;
                p.Pos = SettlementById(p.HomeId).Pos;
                p.SiegeTarget = -1;
                if (playerIn && won && rng.Chance(0.5f))
                {
                    p.Captive = true;
                    p.DownUntil = float.MaxValue;
                    Player.Captives.Add(p.Id);
                    Log($"{p.Name} is your prisoner.");
                }
                else { Log($"{p.Name}'s army is scattered.", playerIn ? LogLevel.Yours : LogLevel.Everything); MaybeSlain(p, playerIn && won, winners.Select(CharacterOf).FirstOrDefault(c => c is { Kind: "lord" })); }
                if (p.Captive && CharacterOf(p) is Character held) Remember(held, Me, "you took me captive", -8);
            }
        }
        if (playerIn) RelationsAfterBattle(winners, losers, won);
        var skillsBefore = new Dictionary<string, float>(Captain.Skills);
        if (playerIn) SkillsAfterBattle(r, won, playerTeam == 0 ? startStrength0 : startStrength1, playerTeam == 0 ? startStrength1 : startStrength0, before[Player], playerTeam);
        if (playerIn) OrderAfterBattle(won, playerTeam == 0 ? side1.ToList() : side0.ToList());
        if (playerIn && r.BrokeThrough) BreakThrough("You felled a champion in the field, and the wall broke as he fell."); // MA7
        if (playerIn) AuraAfterBattle(r, won, (playerTeam == 0 ? startStrength1 : startStrength0) / MathF.Max(1, playerTeam == 0 ? startStrength0 : startStrength1));
        if (playerIn)
        {
            var mineMen = reports.Where(x => x.Team == playerTeam).Sum(x => x.MenBefore);
            float lost = reports.Where(x => x.Team == playerTeam).Sum(x => x.MenBefore - x.MenAfter) / (float)Math.Max(1, mineMen);
            CommandAfterBattle(won, lost, (playerTeam == 0 ? startStrength1 : startStrength0) / MathF.Max(1, playerTeam == 0 ? startStrength0 : startStrength1), r.Duration > 0);
        }
        int wf = winners.Select(SideOf).FirstOrDefault(f => f >= 0, -1), lf = losers.Select(SideOf).FirstOrDefault(f => f >= 0, -1);
        if (wf >= 0 && lf >= 0) Score(wf, lf, Rules.PerMan(lostStrength));
        AfterTheBattle(r, lookup, winners, losers, playerIn);
        CourtMagesAfterBattle(side0.Concat(side1), playerIn); // a court mage falls with his circle (CourtMages.cs)
        S.Parties.RemoveAll(p => (Outlaw(p) || p.Kind == PartyKind.Caravan) && p.Down);

        var report = new BattleReport(won, enemyName, reports, 0, 0, 0, 0, 0, r.Captain);
        if (!playerIn) return report;
        S.LastBattleAt = (float)S.Hours;
        ItemsAfterBattle(r);
        Count("battles");
        if (won) Count("victories");
        if (r.PlayerKills >= 5) Count("frontline");
        if (won && (playerTeam == 0 ? startStrength1 / MathF.Max(1, startStrength0) : startStrength0 / MathF.Max(1, startStrength1)) >= 1.5f) Count("outnumbered");
        float bounty = 0, renown = 0, foodLoot = 0;
        int horses = 0;
        List<(string Kind, int Count)> goods = new();
        List<GearItem> lootGear = new();
        // Personal goals met (P6): renown and a lesson each.
        foreach (var id in r.GoalsMet)
        {
            Captain.Renown += GoalRenown;
            renown += GoalRenown;
            Practise(Battle.Goal(id).Skill, GoalPractice);
        }
        if (won)
        {
            foreach (var e in losers.Where(e => e.Lair || e.Kind == PartyKind.Caravan)) loot += e.Gold; // a holdout's hoard, a caravan's purse
            // A lord's baggage holds silver plate, a brigand's his trinkets: a fifth of the arms and armour comes as those instead.
            string? rich = losers.Any(e => e.Kind == PartyKind.Lord) ? "silver" : losers.Any(e => e.Kind == PartyKind.Bandit) ? "trinkets" : null;
            if (rich != null)
                foreach (var k in new[] { "arms", "armour" })
                    if (worth.TryGetValue(k, out float w)) { worth[k] = w * 0.8f; worth[rich] = worth.GetValueOrDefault(rich) + w * 0.2f; }
            if (Gift("spoils") != 0) foreach (var k in worth.Keys.ToList()) worth[k] *= 1 + Gift("spoils");
            if (ConsumeIntel(losers)) { foreach (var k in worth.Keys.ToList()) worth[k] *= 1.25f; LogYours("Your tavern intel paid off (+25% spoils)."); }
            (float coin, goods) = TakeLoot(worth, guaranteedGoods);
            loot += coin;
            if (beatenHumanTroops.Count > 0)
            {
                int humanLost = beatenHumanTroops.Sum(x => x.Lost);
                float extraFood = losers.Any(e => e.Kind == PartyKind.Caravan) ? 1.5f : 0f;
                foodLoot = MathF.Round(Math.Clamp(humanLost / (B.ArmyScale * 7f) + extraFood, 0.5f, 5f) * 2f) / 2f;
                Player.Food += foodLoot;
            }
            foreach (var e in losers)
                bounty += (e.Kind == PartyKind.Monster || e.Lair ? 1 + Gift("monster_bounty") : 1) * (e.Breed == "troll" ? B.BountyTroll : e.Breed == "undead" ? B.BountyUndead : e.Breed == "wyvern" ? B.BountyWyvern : e.Breed == "bear" ? B.BountyBear
                    : e.Lair ? B.BountyHoldout + Rules.PerMan(Rules.Strength(e) / 10)
                    : Outlaw(e) ? B.BountyBandits + Rules.PerMan(Rules.Strength(e) / 10)
                    : Captain.Contract >= 0 ? B.BountyLord + Rules.PerMan((startStrength1 + startStrength0) / 20) : 0);
            bounty *= 1 + Gift("bounty");
            renown += B.RenownPerVictory + (playerTeam == 0 ? startStrength1 : startStrength0) / (B.RenownStrengthDivisor * B.ArmyScale);
            renown *= (1 + Gift("renown_win")) * Math.Max(0.7f, odds);
            horses = r.HorsesTaken;
            S.Gold += loot + ransom + bounty;
            foreach (var e in losers) { S.LastBattleFoe = e.Id; S.DefeatedFoes.Add(e.Id); }
            if (Captain.Contract >= 0 && losers.Any(e => FactionsAtWar(Captain.Contract, e.Faction) || (Outlaw(e) && Map.ProvinceAt(e.Pos).Faction == Captain.Contract))) Captain.ServiceDeeds++;
            Captain.Renown += renown - GoalRenown * r.GoalsMet.Count;
            renown += VictoryMilestones(losers, theirs / MathF.Max(1, mine));
            Player.Horses += horses;
        }
        else if (Player.Men > 0)
        {
            // Beaten but not taken: fall back.
            var away = Player.Pos - (losers == side0 ? side1 : side0)[0].Pos;
            Player.Pos += (away.LengthSquared() > 0.01f ? Vector2.Normalize(away) : Vector2.UnitX) * 8;
        }
        string lasting = "";
        if (r.Captain is LeaderFate.Wounded or LeaderFate.Captured)
        {
            Captain.WoundedUntil = (float)S.Hours + 24 * rng.Range(3, 5) * (Has("Bonesetter") ? 0.5f : 1);
            lasting = MaybeLastingWound();
        }
        string? died = MaybeCaptainDies(won, r.Captain, field); // the opt-in rule (C7)
        if (died != null) Log(died);
        if (died == null && r.Captain == LeaderFate.Captured && S.Ironman)
        {
            S.GameOver = true;
            Log("You are taken, and your captors will not ransom you. Your war is over.");
            SealCurrentLegend("Fallen");
        }
        else if (r.Captain == LeaderFate.Captured || (!won && Player.Men == 0))
        {
            S.Gold *= 0.7f;
            var refuge = S.Settlements.Where(t => t.Kind == SettlementKind.Town && !Refuses(t)).OrderBy(t => Vector2.Distance(t.Pos, Player.Pos)).First();
            Player.Pos = refuge.Pos + new Vector2(5, 0);
            Player.Moving = false;
            if (Player.Men == 0 && Player.Wounded == 0) Player.Companies.Add(NewCompany(RecruitTroop(Math.Max(0, Captain.Contract)), "infantry", 10, 0, refuge));
            Log($"You are taken, and ransomed. Your men regroup at {refuge.Name}.");
        }
        if (!won) S.MercyUntil = S.Hours + B.MercyDays * 24; // beaten, you are let be a while (Raids.cs)
        string spoilName = "";
        var (spoil, spoilMake, spoilMark) = won ? BattleSpoil(losers, r, out spoilName) : ("", ItemQuality.Plain, "");
        if (won && beatenHumanTroops.Count > 0) lootGear = BattleGearLoot(losers, beatenHumanTroops, enemyName, spoil);
        if (r.Captain != LeaderFate.Unhurt) BatterOne();
        Report = report with { Loot = loot, Ransom = ransom, Bounty = bounty, Renown = renown, Horses = horses, Food = foodLoot, LootGear = lootGear, Spoil = spoil, SpoilName = spoilName, SpoilMake = spoilMake, SpoilTier = spoil == "" ? 2 : SpoilTier(losers, r, spoil, spoilName), SpoilMark = spoilMark, Goods = goods, Rises = Skills.Rises(Captain, skillsBefore), LastingWound = lasting, Aura = TakeAuraNews(),
            Goals = r.Goals.Select((id, i) => (i < r.GoalTexts.Count ? r.GoalTexts[i] : Battle.Goal(id).Text, r.GoalsMet.Contains(id))).ToList(),
            Roll = RollNewsOrdered().Where(n => n.Item1 is not ("HONOUR" or "LOST")).ToList(),
            Honours = RollNewsOrdered().Where(n => n.Item1 is "HONOUR" or "LOST").ToList(), Field = field, Wonders = r.Wonders };
        RaiseCairn(field); // C7: stones over the named men it cost
        NoteLastFight(field, enemyName, won);
        rollField = "";
        if (won) RaiseBurial();
        Log(won ? $"Victory over {enemyName}." : $"Defeat against {enemyName}.");
        return Report;
    }

    // ---------- encounters with you ----------

    /// One stack's share of a battle: the fallen split into killed, wounded and taken by its armour and your surgeons,
    /// the fled who come back, the men taken off the stack, and its named men's fates. Returns the counts for the report.
    (int Killed, int Wounded, int Captured, int FledBack) StackLosses(Party p, CompanyRecord c, CompanyResult cr, StackResult sr, TroopStack st, bool teamWon, float surgeon, string foe)
    {
        int stBefore = st.Men;
        float pw = Math.Clamp(B.WoundBase + st.Type.Armor / B.WoundArmor + surgeon + (p == Player && SeniorNature(c) == "Gentle" ? 0.05f : 0), B.WoundMin, B.WoundMax); // a gentle man carries the hurt off (C2)
        int wounded = (int)MathF.Round(sr.Fallen * pw), killed = sr.Fallen - wounded;
        int captured = teamWon ? 0 : (int)MathF.Round(wounded * B.CaptureChance);
        wounded -= captured;
        int fledBack = teamWon ? sr.Fled : (int)MathF.Round(sr.Fled * B.FledReturnOnDefeat);
        int standing = cr.Deployed ? sr.Standing : stBefore;
        int after = Math.Clamp(standing + fledBack, 0, stBefore);
        if (after < stBefore) st.Take(stBefore - after);
        st.Wounded += wounded;
        if (p == Player && cr.Deployed)
        {
            if (cr.Named != null) RollFought(c, st, cr.Named, teamWon, pw, foe);
            else RollFates(c, st, stBefore, killed, wounded, captured + sr.Fled - fledBack, foe);
            // A named man who fell and lives is one of the wounded, even when the stack's rounded odds said killed.
            int more = Math.Min(c.Roll.Count(m => m.Troop == st.Troop && m.Hurt) - st.Wounded, killed + captured);
            if (more > 0)
            {
                int fromKilled = Math.Min(more, killed);
                killed -= fromKilled; captured -= more - fromKilled;
                wounded += more; st.Wounded += more;
            }
        }
        return (killed, wounded, captured, fledBack);
    }

    /// Nearby parties (and live skirmish fighters) that would join each side of a battle against `enemy`.
    public (List<Party> Allies, List<Party> Foes) BattleJoiners(Party enemy)
    {
        var allies = new List<Party>();
        var foes = new List<Party>();
        // If the enemy is locked in a live map skirmish, pull both sides' fighters into the battle at their current strength.
        if (SkirmishOf(enemy) is MapSkirmish sk)
        {
            bool enemyInA = sk.SideA.Contains(enemy.Id);
            foreach (int id in enemyInA ? sk.SideB : sk.SideA)
                if (PartyById(id) is Party p && !p.Down && p != Player && !Hostile(p, Player) && !allies.Contains(p)) allies.Add(p);
            foreach (int id in enemyInA ? sk.SideA : sk.SideB)
                if (PartyById(id) is Party p && !p.Down && p != enemy && !foes.Contains(p)) foes.Add(p);
        }
        foreach (var p in S.Parties)
        {
            if (p == Player || p == enemy || p.Down || allies.Contains(p) || foes.Contains(p) || Vector2.Distance(p.Pos, Player.Pos) > B.JoinRadius) continue;
            if (Hostile(p, enemy) && !Hostile(p, Player)) allies.Add(p);
            else if (Hostile(p, Player) && !Hostile(p, enemy) && !(RegularBand(p) && foes.Prepend(enemy).All(RegularBand) && foes.Prepend(enemy).Sum(q => q.Men) + p.Men > BandCap)) foes.Add(p); // bands together keep to one band's cap
        }
        return (allies, foes);
    }

    /// The parties that fight with you and against you: anyone close enough joins the side they are friendly to (unless `fightAlone` denies your allies).
    public BattleSetup PrepareBattle(Party enemy, bool fightAlone = false)
    {
        var setup = new BattleSetup { EnemyName = enemy.Name, Field = BattleName(Player.Pos) };
        setup.Side0.Add(Player);
        setup.Side1.Add(enemy);
        var (allies, foes) = BattleJoiners(enemy);
        if (!fightAlone) setup.Side0.AddRange(allies);
        setup.Side1.AddRange(foes);
        bool unpaid = S.UnpaidWeeks > 0;
        bool hasIntel = setup.Side1.Any(HasIntelOn);
        setup.Player = WithCircle(WithHeroes(WithNotables(Rules.Army("Your company", setup.Side0, (unpaid ? -15 : 0) + (Has("Rallying") ? 5 : 0) + (hasIntel ? 6 : 0))))); // callings (Callings.cs), the circle (Circle.cs)
        setup.Enemy = WithChampion(Armies.Divide(Rules.Army(enemy.Name, setup.Side1)), enemy);
        setup.Seed = BattleSeed(enemy);
        bool scouts = setup.Side0.SelectMany(p => p.Companies).Any(c => c.Men > 0 && c.Type.Mount != null);
        var tide = TideAt(enemy.Pos); // the well that reaches the field (Wells.cs, BattleTide.cs)
        setup.Options = new BattleOptions
        {
            Tide = tide.Strength, TideTradition = tide.Tradition,
            EnemyPlans = true,
            AuraRadius = (Has("Bannerman") ? 16 : 12) + Skill("Leadership") * 0.08f + (Rank >= Rank.Lord ? LordBanner : 0),
            KingsCharge = Rank == Rank.King,
            Goals = true, Banner = true, LastStand = true, // personal goals, your banner, the last stand (P6)
            RallyBonus = (Has("WarCry") ? 35 : 25) + Skill("Leadership") * 0.25f,
            RallyCooldown = Has("WarCry") ? 9 : 12,
            IronWill = Has("IronWill"),
            Cap = Settings.Current.BattleSize,
            PlayerWounded = S.Hours < Captain.WoundedUntil,
            Scouted = scouts || Has("Tactician") || hasIntel,
            EnemyDamage = Settings.Current.EnemyDamage, EnemyMorale = DuelMoraleFor(enemy),
            Ground = GroundFor(enemy, GroundChooser(enemy, setup.Side0)), // the map's field, the rain, who chose it (Ground.cs)
            EnemyAggression = SideOf(enemy) >= 0 ? Factions.Get(SideOf(enemy)).Aggression : 1.5f, // a realm's temper; brigands do not wait long
            Grudge = GrudgeOf(enemy), // he comes for you himself (Grudges.cs)
            LeaderTraits = enemy.Kind == PartyKind.Lord && CharacterOf(enemy) is Character lord ? lord.Traits.ToArray() : Array.Empty<string>(), // he fights as he is (BattleNature.cs)
            Leaderless = setup.Side1.All(RegularBand), Band = RegularBand(enemy) ? "bandit_" + enemy.Breed : "", // a regular band has no captain, and its own mouth (BanditMuster.cs)
            EnemyVoice = enemy.Kind == PartyKind.Lord && CharacterOf(enemy) is Character speaks ? VoiceProfile.ForCharacter(speaks) : null,
            EnemyLeader = LeaderOf(enemy) ?? LordFighter(enemy) ?? CaptainOf(enemy), // a lord takes the field as himself (LordSheets.cs); a monster host is led by one of its own, not a man (Beasts.cs)
            EnemyAura = ChampionAura(enemy), FoeHue = FoeHueOf(enemy), EnemyBanner = BannerOf(enemy), Madness = MadnessInBattle, // an order knight leads with his aura (K6)
            Weather = WeatherFor(enemy),
            Palette = new[] { PlayerPalette, Style.PaletteOf(SideOf(enemy)) },
            OwnKinds = OwnKinds(),
            Rag = BrigandKing(enemy) is Character king ? RagOf(king) : null,
            PlayerArms = PlayerBanner(), EnemyArms = ArmsOf(enemy), Standards = StandardOf(enemy),
            Standing = ActiveBuffs.Concat(RelicReady ? new[] { "relic" } : Array.Empty<string>()).Concat(KnowsQuarry(enemy) ? new[] { "quarry_known" } : Array.Empty<string>()).ToArray(), // a shrine's blessing, a feast, hunger (Buffs.cs); your relic (Rites.cs); tracked quarry (WI4)
        }.WithCaptain(Captain);
        DressArmies(setup);
        return setup;
    }

    public BattleReport FinishBattle(BattleResult r, BattleSetup setup)
    {
        if (setup.Activity != "" && FinishActivityBattle(r, setup) is BattleReport actRep) return actRep;
        if (setup.Tournament >= 0) return FinishTournament(r, S.Settlements[setup.Tournament]);
        if (setup.Duel >= 0 && PartyById(setup.Duel) is Party foe) return FinishDuel(r, foe);
        if (setup.Trial != "") return FinishTrial(r, setup.Trial);
        if (setup.Side1.FirstOrDefault(p => p.BattleId >= 0) is Party foeInSk && SkirmishOf(foeInSk) is MapSkirmish sk) CancelSkirmish(sk);
        Encounter = null;
        duelWith = -1;
        bool walls = setup.SiegeOf >= 0;
        if (r.Winner == 0) BannerAfterWin(setup); // before the beaten host is struck off
        var beaten = setup.Side1.Select(p => (p, SideOf(p))).FirstOrDefault(x => x.p.Kind == PartyKind.Lord || x.p.Kind == PartyKind.Garrison);
        var report = Apply(r, setup.Side0, setup.Side1, setup.EnemyName, setup.SiegeOf >= 0);
        if (r.Winner == 1 && setup.SiegeOf >= 0 && setup.Side0.Contains(Player)) TrainLost();
        if (setup.Options.Standards && beaten.p != null) StandardsAfterBattle(r, setup, beaten.p, beaten.Item2);
        if (walls && r.Winner == 0) EarnBanner("wall");
        if (setup.SiegeOf >= 0) AfterAssault(S.Settlements[setup.SiegeOf], r.Winner == 0);
        if (r.Winner == 0 && S.TutorialStep == 2) { S.TutorialWins++; UpdateTutorial(); }
        return Report ?? report;
    }

    public BattleReport AutoResolveEncounter(bool fightAlone = false)
    {
        BreakVow("no_auto", "send your men to fight without you at their head");
        var setup = PrepareBattle(Encounter!, fightAlone);
        var r = Rules.AutoResolve(setup.Side0, setup.Side1, rng, AutoEdge(setup, Encounter!), Edge(Encounter!));
        if (r.Winner == 1 && S.Hours >= Captain.WoundedUntil && rng.Chance(0.5f)) r = r with { Captain = LeaderFate.Wounded };
        return FinishBattle(r, setup);
    }

    /// Your side's edge in auto-resolve: aura, tactics, buffs, the duel, the ground, the Tide and the engines.
    float AutoEdge(BattleSetup setup, Party enemy) =>
        (1 + B.AuraWeight * (AuraInBattle + 0.5f * Captain.BannerTier)) * TacticsEdge * BuffEdge * DuelEdge(enemy) * HuntEdge(enemy) * GroundEdge(setup.Options.Ground!, setup.Side0, setup.Side1, setup.Seed)
        * TideEdge(setup.Options.Tide, setup.Side0, setup.Side1);

    /// What auto-resolve against this party would likely bring, for the encounter screen: the share of tries you win and the
    /// range of your own men who fall (middle 80% of the tries), and each side's strength as auto-resolve weighs it (edges, the
    /// tier gap and walls in). A dry run on its own dice: the campaign's stream is untouched.
    public (float Win, int FewFall, int ManyFall, float Mine, float Theirs) AutoForecast(Party enemy, int tries = 40, bool fightAlone = false)
    {
        var setup = PrepareBattle(enemy, fightAlone);
        float edge = AutoEdge(setup, enemy), wall = Edge(enemy);
        var dice = new Rng(new CampaignState { Seed = Rng.Mix(S.Seed, enemy.Id, 0x5eed) });
        var mine = Player.Companies.Select(c => c.Id).ToHashSet();
        var fallen = new List<int>(tries);
        int wins = 0;
        for (int i = 0; i < tries; i++)
        {
            var r = Rules.AutoResolve(setup.Side0, setup.Side1, dice, edge, wall);
            if (r.Winner == 0) wins++;
            fallen.Add(r.Companies.Where(c => c.Team == 0 && mine.Contains(c.Id)).Sum(c => c.Fallen));
        }
        fallen.Sort();
        var (w0, w1) = Rules.AutoWeights(setup.Side0, setup.Side1, edge, wall);
        return (wins / (float)tries, fallen[tries / 10], fallen[tries - 1 - tries / 10], w0, w1);
    }

    public bool CanRetreat(out string why)
    {
        var e = Encounter!;
        bool horse = e.Companies.Any(c => c.Men > 0 && c.Type.Mount != null);
        why = e.Breed == "wyvern" ? "YOU CANNOT OUTRUN WINGS"
            : e.Breed == "wolf" && Speed(e) > Speed(Player) ? "THE WOLVES WILL RUN YOU DOWN"
            : horse && Speed(e) > Speed(Player) ? "THEIR HORSE WILL RIDE YOU DOWN" : "";
        return why == "";
    }

    /// Escape, leaving a rearguard: the slowest company loses 10-25% of its men.
    public void Retreat()
    {
        duelWith = -1;
        var e = Encounter!;
        if (Rules.Strength(e) < Rules.Strength(Player)) Count("fled"); // running from a weaker foe is what makes a coward (P4)
        BreakVow("no_desert", "flee from battle");
        var rear = Player.Companies.Where(c => c.Men > 0).OrderBy(c => c.Type.Mount != null ? 1 : 0).ThenByDescending(c => c.Men).FirstOrDefault();
        if (rear != null)
        {
            int lost = Math.Max(1, (int)(rear.Men * rng.Range(0.1f, 0.25f) * (Has("Ambusher") ? 0.5f : 1)));
            rear.RemoveFit(lost, false);
            rear.Prune();
            SyncRoll(rear, true, e.Name); // a named man among them fell, he did not walk home
            Log($"You escape. {rear.Name} lose {lost} men covering the retreat.");
        }
        var away = Player.Pos - e.Pos;
        Player.Pos += (away.LengthSquared() > 0.01f ? Vector2.Normalize(away) : Vector2.UnitX) * 8;
        Player.Cooldown = e.Cooldown = 4;
        Player.Companies.RemoveAll(c => c.Men + c.Wounded <= 0);
        Encounter = null;
    }

    public int ParleyPrice(Party e) => e.Kind == PartyKind.Bandit ? (int)(Rules.PerMan(Rules.Strength(e) * 2) + 50) : -1;

    public bool Parley()
    {
        var e = Encounter!;
        int price = ParleyPrice(e);
        if (price < 0 || S.Gold < price) return false;
        S.Gold -= price;
        Log($"You pay {e.Name} {price} crowns to go their way.");
        Part();
        return true;
    }
}
