using Microsoft.Xna.Framework;

namespace Ironfield;

/// Describes one round of a realm's cultural tournament format.
public sealed record TourneyRoundDef(string Name, string Mode, int TeamSize, bool Mounted, bool Archery, bool NoShield);

/// Full 7-culture tournament system (docs/pre-demo/LIVING_WORLD.md LW2 & LW3).
public sealed partial class Campaign
{
    public const int HostTournamentCost = 600, SponsorEntryCost = 30;

    /// The 3-round cultural format for a host people ("azure", "crimson", "northern", "steppe", "southern", "league", "order").
    public static TourneyRoundDef[] TournamentRounds(string people) => people switch
    {
        "azure" => new[]
        {
            new TourneyRoundDef("4v4 TEAM MELEE", "lists", 4, false, false, false),
            new TourneyRoundDef("MOUNTED LANCE TILT", "joust", 1, true, false, false),
            new TourneyRoundDef("CHAMPION'S BOUT", "lists", 1, false, false, false),
        },
        "crimson" => new[]
        {
            new TourneyRoundDef("ROSE OPENING DUEL", "lists", 1, false, false, true),
            new TourneyRoundDef("BLADEMASTER SEMI-FINAL", "lists", 1, false, false, true),
            new TourneyRoundDef("GRAND ROSE DUEL", "lists", 1, false, false, true),
        },
        "northern" => new[]
        {
            new TourneyRoundDef("BLOOD-RING OPENING", "lists", 1, false, false, false),
            new TourneyRoundDef("SHIELDLESS HOLMGANG", "lists", 1, false, false, true),
            new TourneyRoundDef("THE JARL'S RING", "lists", 1, false, false, false),
        },
        "steppe" => new[]
        {
            new TourneyRoundDef("MOUNTED ARCHERY SKIRMISH", "archery", 2, true, true, true),
            new TourneyRoundDef("UNMOUNTED CLOSE BOUT", "lists", 1, false, false, true),
            new TourneyRoundDef("3v3 TUMEN SKIRMISH", "joust", 3, true, false, false),
        },
        "southern" => new[]
        {
            new TourneyRoundDef("FURUSIYYA HORSE PASS", "joust", 2, true, false, false),
            new TourneyRoundDef("CURVED-BLADE DUEL", "lists", 1, false, false, false),
            new TourneyRoundDef("4v4 OASIS GUARD MELEE", "lists", 4, false, false, false),
        },
        "league" => new[]
        {
            new TourneyRoundDef("6v6 COMPANY DRILL", "lists", 6, false, false, false),
            new TourneyRoundDef("8v8 ARSENAL PROVING", "lists", 8, false, false, false),
            new TourneyRoundDef("10v10 GRAND PROVING", "lists", 10, false, false, false),
        },
        "order" => new[]
        {
            new TourneyRoundDef("TRIAL OF TWO BLADES (1v2)", "lists", 1, false, false, false),
            new TourneyRoundDef("TRIAL OF THE PASS (1v3)", "lists", 1, false, false, false),
            new TourneyRoundDef("TRIAL OF THE GREY LIGHT (1v4)", "lists", 1, false, false, false),
        },
        _ => new[]
        {
            new TourneyRoundDef("OPENING MELEE", "lists", 4, false, false, false),
            new TourneyRoundDef("SEMI-FINAL BOUT", "lists", 1, false, false, false),
            new TourneyRoundDef("GRAND FINAL", "lists", 1, false, false, false),
        },
    };

    public static string TournamentSignatureText(string people) => people switch
    {
        "azure" => "Win to crown a Patron of the Lists (+20 House opinion & courtship).",
        "crimson" => "No shields. Win to claim a Favour from the finalist or settle a grudge.",
        "northern" => "Option in the Final: face a captured Crag-Bear for double renown.",
        "steppe" => "Horse bows, close steel, and steppe riding. Prize: pedigreed warhorse.",
        "southern" => "Highest purses and wager caps in Roven under the Unblinking Sun.",
        "league" => "Your best company fights beside you. Win for +15% contract pay (30 days).",
        "order" => "Outnumbered foot trials with no Craft. Direct Aura Wall breakthrough.",
        _ => "Three rounds of blunted steel for the purse, prize and champion's laurel.",
    };

    /// Build the 8-entrant tournament roster from attending lords, nearby order champions, and local named fighters.
    internal void BuildTournamentRoster(WorldGathering g)
    {
        var wr = WorldRng;
        var host = SettlementById(g.SettlementId);
        string people = g.Culture != "" ? g.Culture : host != null ? Factions.PeopleOf(host.Culture) : "azure";
        var ts = new TournamentState();
        int nextEid = 1;

        // 1. Add arrived / attending AI lords first.
        var lordIds = g.ArrivedLords.Concat(g.AttendingLords).Distinct().ToList();
        foreach (int pid in lordIds)
        {
            if (ts.Entrants.Count >= 6) break;
            if (PartyById(pid) is not Party lp || lp.Down || lp.Captive) continue;
            if (CharacterOf(lp) is not Character ch || ch.Dead) continue;
            ts.Entrants.Add(new TournamentEntrant
            {
                Id = nextEid++, CharId = ch.Id, Name = ch.Name, Culture = Factions.PeopleOf(ch.Culture),
                Title = NobleTitleOf(ch), Faction = lp.Faction, Tier = Math.Clamp(lp.Tier, 2, 6),
                Aura = ChampionAura(lp), Order = lp.KnightOrder,
                Skill = 30 + lp.Tier * 8 + ch.TournamentWins * 6 + ChampionAura(lp) * 7,
            });
        }

        // 2. Add a Knight Order champion if the realm has a patron order.
        if (ts.Entrants.Count < 7 && host != null)
        {
            var ord = S.Orders.FirstOrDefault(o => !o.Gone && o.Patron == host.Faction);
            if (ord != null && KnightOrders.Find(ord.Id) is OrderDef odef)
            {
                var cmd = S.Characters.FirstOrDefault(c => !c.Dead && c.Order == ord.Id && c.Kind == "knight" && !ts.Entrants.Any(e => e.CharId == c.Id));
                string cname = cmd?.Name ?? $"Brother {wr.Pick(Names.Get().MenOf(host.Culture))}";
                ts.Entrants.Add(new TournamentEntrant
                {
                    Id = nextEid++, CharId = cmd?.Id ?? -1, Name = cname, Culture = people,
                    Title = odef.Short, Faction = host.Faction, Tier = 5, Aura = Math.Max(1, cmd?.Aura ?? 1), Order = ord.Id,
                    Skill = 62 + (cmd?.Aura ?? 1) * 7,
                });
            }
        }

        // 3. Fill remaining slots up to 8 with local named champions of the host culture.
        var pool = Names.Get().MenOf(host?.Culture ?? people);
        var ep = Names.Get().Epithets;
        while (ts.Entrants.Count < 8)
        {
            string baseName = wr.Pick(pool);
            string full = wr.Chance(0.45f) && ep.Count > 0 ? $"{baseName} {wr.Pick(ep)}" : $"{baseName} of {host?.Name ?? "the Lists"}";
            if (ts.Entrants.Any(e => e.Name == full)) full = $"{baseName} the Bold";
            int tier = Math.Clamp(2 + wr.Next(3) + (int)(Captain.Renown / 220), 2, 5);
            ts.Entrants.Add(new TournamentEntrant
            {
                Id = nextEid++, CharId = -1, Name = full, Culture = people,
                Title = people switch { "northern" => "Huscarl", "steppe" => "Outrider", "southern" => "Mamluk", "order" => "Sworn Brother", _ => "Free Champion" },
                Faction = host?.Faction ?? 0, Tier = tier, Skill = 26 + tier * 7 + wr.Range(-4, 6),
            });
        }
        g.Tourney = ts;
    }

    static string NobleTitleOf(Character ch) => ch.Peerage switch
    {
        3 => "Duke", 2 => "Count", 1 => "Baron",
        _ => ch.Order != "" ? "Order Knight" : "Lord",
    };

    /// Why you cannot enter this tournament, or null.
    public string? CannotEnterTournament(WorldGathering g)
    {
        if (g.Kind != GatheringKind.Tournament || g.Phase != GatheringPhase.Open) return "THE LISTS ARE NOT OPEN";
        var host = SettlementById(g.SettlementId);
        if (host != null && Refuses(host)) return "THIS TOWN REFUSES YOUR BANNER";
        if (S.Hours < Captain.WoundedUntil) return "YOU ARE TOO HURT TO FIGHT";
        if (g.Tourney is { Entered: true }) return "YOU ARE ALREADY IN THE LISTS";
        if (g.Tourney is { Finished: true }) return "THE TOURNAMENT IS OVER";
        return null;
    }

    /// Enter the open tournament (optionally sponsoring up to 2 fit companions for 30c each).
    public string? EnterTournament(WorldGathering g, IEnumerable<int>? sponsorCharIds = null)
    {
        if (CannotEnterTournament(g) is string why) return why;
        if (g.Tourney == null) BuildTournamentRoster(g);
        var ts = g.Tourney!;

        var sponsors = (sponsorCharIds ?? Array.Empty<int>()).Distinct().Take(2)
            .Select(id => S.Characters.FirstOrDefault(c => c.Id == id && c.Kind == "companion" && Fit(c)))
            .Where(c => c != null).Cast<Character>().ToList();
        int fee = sponsors.Count * SponsorEntryCost;
        if (S.Gold < fee) return $"NEEDS {fee} CROWNS TO SPONSOR COMPANIONS";
        S.Gold -= fee;

        // Replace last local champion slot with the player captain.
        int replaceIdx = ts.Entrants.FindLastIndex(e => e.CharId < 0);
        if (replaceIdx < 0) replaceIdx = ts.Entrants.Count - 1;
        ts.Entrants[replaceIdx] = new TournamentEntrant
        {
            Id = ts.Entrants[replaceIdx].Id, CharId = -2, Name = Me.Name, Culture = Factions.PeopleOf(Me.Culture),
            Title = "Your Banner", Faction = Captain.Contract, Tier = Math.Clamp(2 + Captain.Level / 2, 2, 6),
            Aura = Captain.AuraTier, Skill = Skill("Arms") + Captain.AuraTier * 8,
        };

        // Sponsor up to 2 companions into local champion slots.
        ts.SponsoredChars.Clear();
        foreach (var comp in sponsors)
        {
            int idx = ts.Entrants.FindLastIndex(e => e.CharId == -1);
            if (idx < 0) break;
            ts.Entrants[idx] = new TournamentEntrant
            {
                Id = ts.Entrants[idx].Id, CharId = comp.Id, Name = comp.Name, Culture = Factions.PeopleOf(comp.Culture),
                Title = comp.Role, Faction = Captain.Contract, Tier = Math.Clamp(2 + comp.Level / 2, 2, 6),
                Sponsored = true, Skill = 30 + comp.Level * 5,
            };
            ts.SponsoredChars.Add(comp.Id);
        }

        ts.Entered = true;
        g.PlayerJoined = true;
        LogYours($"You enter {g.Title} at {SettlementById(g.SettlementId)?.Name}.");
        return null;
    }

    /// Find the player's opponent for the current round (first alive non-player entrant, strongest saved for the Final).
    public TournamentEntrant? NextTournamentOpponent(WorldGathering g)
    {
        var ts = g.Tourney;
        if (ts == null || !ts.Entered || ts.Finished) return null;
        var foes = ts.Entrants.Where(e => !e.Eliminated && e.CharId != -2).OrderBy(e => e.Skill).ToList();
        if (foes.Count == 0) return null;
        // Round 0: weaker opponent; Round 1: mid; Final: strongest surviving champion!
        return ts.Round >= 2 ? foes[^1] : ts.Round == 1 ? foes[foes.Count / 2] : foes[0];
    }

    public int MaxTournamentWager(WorldGathering g) => g.Culture == "southern" ? 500 : 300;

    /// Odds multiplier for betting on yourself in the current round (1.5x to 3.0x based on opponent strength).
    public float TournamentWagerOdds(WorldGathering g)
    {
        var foe = NextTournamentOpponent(g);
        if (foe == null) return 1.6f;
        float myScore = Skill("Arms") + Captain.AuraTier * 8;
        float diff = (foe.Skill - myScore) / 40f;
        return MathF.Round(Math.Clamp(1.8f + diff * 0.6f, 1.4f, 3.0f) * 10f) / 10f;
    }

    public string? PlaceTournamentWager(WorldGathering g, int amount)
    {
        var ts = g.Tourney;
        if (ts == null || !ts.Entered || ts.Finished) return "NOT IN THE LISTS";
        if (ts.WagerRound == ts.Round) return "ALREADY WAGERED THIS ROUND";
        if (amount <= 0 || amount > MaxTournamentWager(g)) return $"WAGER 1-{MaxTournamentWager(g)} CROWNS";
        if (S.Gold < amount) return $"NEEDS {amount} CROWNS";
        S.Gold -= amount;
        ts.Wager = amount;
        ts.WagerRound = ts.Round;
        return null;
    }

    /// Build a playable 3D BattleSetup for the current round of a cultural tournament.
    public BattleSetup PrepareTournamentRound(WorldGathering g)
    {
        if (g.Tourney == null) BuildTournamentRoster(g);
        var ts = g.Tourney!;
        var host = SettlementById(g.SettlementId)!;
        string people = g.Culture != "" ? g.Culture : Factions.PeopleOf(host.Culture);
        var rounds = TournamentRounds(people);
        var rd = rounds[Math.Clamp(ts.Round, 0, rounds.Length - 1)];
        var foe = NextTournamentOpponent(g) ?? ts.Entrants.First(e => e.CharId != -2);

        bool beastFinal = people == "northern" && ts.Round >= 2 && ts.BeastFinal;
        int oppCount = people == "order" ? ts.Round + 2 : rd.TeamSize; // Tarn: 1v2, 1v3, 1v4
        int mineCount = rd.TeamSize;

        var myCompanies = new List<Company>();
        var enemyCompanies = new List<Company>();

        // Player side allies for team rounds (Brevon 4v4, Naryn 2v2/3v3, Qadir 2v2/4v4, Brinemere 6v6/8v8/10v10).
        if (mineCount > 1)
        {
            int needed = mineCount - 1;
            string role = rd.Mounted ? "horse" : "infantry";
            string troop = rd.Archery ? Armies.LineTroop("horse", Math.Clamp(2 + ts.Round, 2, 5), Math.Max(0, host.Faction))
                : PickBestPlayerTroop(rd.Mounted) ?? Armies.LineTroop(role, Math.Clamp(2 + ts.Round, 2, 5), Math.Max(0, host.Faction));
            myCompanies.Add(new Company(troop, needed, Rules.TroopRole(troop), -1, "Your Retinue", 90));
        }

        // Enemy side: either captured Crag-Bear (Skar Beast-Ring), Tarn waves, or enemy champion + team.
        UnitType foeLeader = BuildTournamentChampionType(foe, rd, host);
        if (beastFinal)
        {
            enemyCompanies.Add(new Company("bear", 1, "infantry", -1, "Captured Crag-Bear", 95));
        }
        else if (oppCount > 1)
        {
            string eRole = rd.Archery ? "horse" : rd.Mounted ? "horse" : "infantry";
            int eTier = Math.Clamp(foe.Tier, 2, 5);
            string eTroop = people == "order"
                ? Armies.LineTroop("infantry", Math.Clamp(3 + ts.Round, 3, 5), host.Faction)
                : Armies.LineTroop(eRole, eTier, Math.Max(0, host.Faction));
            enemyCompanies.Add(new Company(eTroop, oppCount - 1, Rules.TroopRole(eTroop), -1, $"{foe.Name}'s Band", 85));
        }

        // Collect heraldry banners of attending lords to fly on pavilions around the Lists!
        var specArms = new List<Heraldry>();
        foreach (int pid in g.AttendingLords.Take(6))
            if (PartyById(pid) is Party lp && ArmsOf(lp) is Heraldry h) specArms.Add(h);

        int mePal = PlayerPalette;
        int foePal = Style.PaletteOf(Math.Max(0, foe.Faction));
        if (foePal == mePal) foePal = 3;

        var foeChar = foe.CharId >= 0 ? S.Characters.FirstOrDefault(c => c.Id == foe.CharId) : null;
        var foeParty = foeChar != null ? PartyOfChar(foeChar) : null;

        var opts = new BattleOptions
        {
            Tournament = true,
            Duel = !beastFinal && mineCount == 1 && oppCount == 1,
            DuelMounted = rd.Mounted,
            NoRout = true,
            Cap = 40,
            Scouted = true,
            PlayerOnFoot = !rd.Mounted,
            EnemyLeader = beastFinal ? Troops.Get("bear").Clone() : foeLeader,
            EnemyVoice = foeChar != null ? VoiceProfile.ForCharacter(foeChar) : null,
            EnemyAura = beastFinal ? 0 : foe.Aura,
            EnemyForms = !beastFinal && foeParty != null ? ChampionFormsOf(foeParty) : Array.Empty<string>(),
            EnemyArms = foeParty != null ? ArmsOf(foeParty) : null,
            PlayerArms = PlayerBanner(),
            EnemyDamage = Settings.Current.EnemyDamage,
            Ground = TerrainParams.Lists,
            Weather = new Weather(13, 0, 0, people == "northern" && Winter),
            Palette = new[] { mePal, foePal },
            ArenaMode = rd.Mode,
            SpectatorArms = specArms,
        }.WithCaptain(Captain);

        // Enforce format rules on captain kit (shieldless for Vespra/Skar R2/Naryn R2; horse + bow for Naryn R1; mount for jousts).
        if (rd.NoShield && opts.PlayerType != null) { opts.PlayerType = opts.PlayerType.Clone(); opts.PlayerType.Look = opts.PlayerType.Look with { Shield = "none" }; }
        if (rd.Mounted && opts.PlayerMount == null) opts.PlayerMount = Mount.Courser;
        if (rd.Archery && opts.PlayerType != null && opts.PlayerType.Range <= 0)
        {
            var bow = Troops.Get("steppe_bows");
            opts.PlayerType = opts.PlayerType.Clone();
            opts.PlayerType.Range = bow.Range;
            opts.PlayerType.Ammo = 24;
            opts.PlayerType.Damage = MathF.Max(18, bow.Damage);
            opts.PlayerType.Reload = bow.Reload;
            opts.PlayerType.Look = opts.PlayerType.Look with { Weapon = "bow_horn", Shield = "none" };
        }

        string foeLabel = beastFinal ? "The Blood-Ring Crag-Bear" : $"{foe.Name} ({rd.Name})";
        return new BattleSetup
        {
            Seed = Rng.Mix(S.Seed, g.Id, ts.Round, 173),
            EnemyName = foeLabel,
            Activity = "tournament_round",
            ActivityId = g.Id,
            ActivityTag = foe.Id.ToString(),
            Player = new ArmySpec(Me.Name, 0, myCompanies),
            Enemy = new ArmySpec(foeLabel, 0, enemyCompanies),
            Options = opts,
        };
    }

    string? PickBestPlayerTroop(bool mounted)
    {
        var q = Player.Companies.SelectMany(c => c.Stacks.Where(st => st.Men > 0 && (mounted ? st.Type.Mount != null : st.Type.Mount == null)));
        return q.OrderByDescending(st => st.Type.Tier).ThenByDescending(st => st.Men).FirstOrDefault()?.Troop;
    }

    UnitType BuildTournamentChampionType(TournamentEntrant e, TourneyRoundDef rd, Settlement host)
    {
        var t = Troops.Get("captain").Clone();
        int up = Math.Clamp(e.Tier - 2, 0, 5);
        t.MaxHp += 10 * up;
        t.Damage += 2 * up;
        t.Armor += up;
        if (rd.NoShield) t.Look = t.Look with { Shield = "none" };
        if (rd.Mounted) t.Mount = Mount.Courser;
        else t.Mount = null;
        if (rd.Archery)
        {
            var bow = Troops.Get("steppe_bows");
            t.Range = bow.Range; t.Ammo = 24; t.Damage = bow.Damage; t.Reload = bow.Reload;
            t.Look = t.Look with { Weapon = "bow_horn", Shield = "none" };
        }
        if (up >= 2)
            t.Look = t.Look with { Head = e.Culture == "northern" ? "spangenhelm" : "greathelm", Body = "plate", Legs = "plate", Feet = "sabatons" };
        return t;
    }

    /// Headless / quick resolution of the player's current tournament round (for Pilot & tests).
    public BattleReport AutoResolveTournamentRound(WorldGathering g)
    {
        var setup = PrepareTournamentRound(g);
        var foe = NextTournamentOpponent(g);
        float mySkill = Skill("Arms") + Captain.AuraTier * 8 + (g.Culture == "steppe" ? Skill("Riding") * 0.3f + Skill("Bowcraft") * 0.3f : 0);
        float foeSkill = foe?.Skill ?? 45;
        bool won = WorldRng.Chance(Math.Clamp(0.5f + (mySkill - foeSkill) / 80f, 0.15f, 0.9f));
        return FinishTournamentRound(new BattleResult(won ? 0 : 1, 0, new List<CompanyResult>(), won ? LeaderFate.Unhurt : LeaderFate.Wounded, LeaderFate.Unhurt, 0), setup);
    }

    /// Resolve a fought tournament round, advance the rest of the bracket, pay wagers & prizes.
    BattleReport FinishTournamentRound(BattleResult r, BattleSetup setup)
    {
        var g = GatheringById(setup.ActivityId);
        if (g?.Tourney == null)
            return Report = new BattleReport(r.Winner == 0, setup.EnemyName, new List<CompanyResult>().Select(_ => default(CompanyReport)!).ToList(), 0, 0, 0, 0, 0, LeaderFate.Unhurt);

        var ts = g.Tourney;
        var host = SettlementById(g.SettlementId)!;
        bool won = r.Winner == 0;
        int foeId = int.TryParse(setup.ActivityTag, out int fid) ? fid : -1;
        var foe = ts.Entrants.FirstOrDefault(e => e.Id == foeId) ?? NextTournamentOpponent(g);
        var rounds = TournamentRounds(g.Culture);
        var rd = rounds[Math.Clamp(ts.Round, 0, rounds.Length - 1)];

        var skillsBefore = new Dictionary<string, float>(Captain.Skills);
        Practise("Arms", (won ? 2.5f : 1.2f) + (r.Parries + r.Ripostes) * 0.15f);
        if (rd.Mounted) Practise("Riding", won ? 2f : 1f);
        if (rd.Archery) Practise("Bowcraft", won ? 2.5f : 1f);
        GainAura((won ? 2.5f : 1f) + r.Parries * 0.25f);

        float coinGain = 0, renownGain = won ? 6 : 2;
        if (ts.WagerRound == ts.Round && ts.Wager > 0)
        {
            if (won)
            {
                float winGold = MathF.Round(ts.Wager * TournamentWagerOdds(g));
                S.Gold += winGold;
                coinGain += winGold;
                ts.RoundLog.Add($"Round {ts.Round + 1}: Won wager (+{winGold:0}c).");
            }
            else ts.RoundLog.Add($"Round {ts.Round + 1}: Lost wager ({ts.Wager}c).");
            ts.Wager = 0;
        }

        // Resolve other pairs in the bracket deterministically.
        var others = ts.Entrants.Where(e => !e.Eliminated && e.CharId != -2 && e != foe).ToList();
        for (int i = 0; i + 1 < others.Count; i += 2)
        {
            var a = others[i]; var b = others[i + 1];
            bool aWins = WorldRng.Chance(Math.Clamp(0.5f + (a.Skill - b.Skill) / 70f, 0.2f, 0.8f));
            var loser = aWins ? b : a;
            var winner = aWins ? a : b;
            loser.Eliminated = true;
            if (winner.Sponsored && S.Characters.FirstOrDefault(c => c.Id == winner.CharId) is Character sc)
            {
                GainXp(sc, 2);
                Stir(sc, 2);
                ts.RoundLog.Add($"{sc.Name} advanced past {loser.Name}!");
            }
        }

        string prize = "";
        ItemQuality make = ItemQuality.Plain;
        string mark = "";

        if (won)
        {
            if (foe != null)
            {
                foe.Eliminated = true;
                ts.RoundLog.Add($"Round {ts.Round + 1}: You bested {foe.Name}.");
                // Rival / respect reaction from defeated real AI lords.
                if (foe.CharId >= 0 && S.Characters.FirstOrDefault(c => c.Id == foe.CharId) is Character lc && lc.Kind == "lord")
                {
                    if (lc.Traits.Contains("Honourable")) Remember(lc, Me, $"fought fairly at {g.Title}", 6);
                    else if (lc.Traits.Contains("Proud") || lc.Traits.Contains("Reckless")) Remember(lc, Me, $"unhorsed me at {g.Title}", -8);
                }
            }
            ts.Round++;
            if (ts.Round >= 3 || ts.Entrants.Count(e => !e.Eliminated) <= 1)
            {
                // Tournament Victory!
                ts.Finished = true;
                ts.Won = true;
                bool beastWin = g.Culture == "northern" && ts.BeastFinal;
                float purse = g.Purse * (beastWin ? 1.5f : 1f);
                S.Gold += purse;
                coinGain += purse;
                renownGain += beastWin ? 35 : 18;
                Me.TournamentWins++;
                S.RealmChampions[g.Culture] = Me.Id;
                g.WinnerCharId = Me.Id;
                g.WinnerName = Me.Name;
                g.Summary = $"{Me.Name} won {g.Title} at {host.Name} (purse {purse:0}c).";
                host.Unrest = Math.Clamp(host.Unrest - 4, 0, 100);

                // Cultural signature bonuses
                if (g.Culture == "league")
                {
                    S.MercPayBonusUntil = (float)S.Hours + 30 * 24f;
                    LogYours("Brinemere's Guild Syndics raise your contract pay by 15% for 30 days!");
                }
                else if (g.Culture == "order")
                {
                    if (Captain.AuraTier < 4 && Captain.AuraWall) BreakThrough($"You stood the Pass Trials at {host.Name}.");
                    if (S.Orders.FirstOrDefault(o => o.Id == "ashen") is OrderState tarn) tarn.Standing = Math.Clamp(tarn.Standing + 15, -100, 100);
                }
                else if (g.Culture == "northern" && beastWin)
                {
                    foreach (var nl in S.Characters.Where(c => c.Kind == "lord" && !c.Dead && Factions.PeopleOf(c.Culture) == "northern"))
                        Remember(nl, Me, "fought the Crag-Bear in the Blood-Ring", 12);
                }
                else if (Captain.AuraTier < DuelBreaksBelow)
                {
                    BreakThrough($"You won {g.Title} at {host.Name}.");
                }

                // Guaranteed fine/masterwork prize (warhorse for Naryn, cultural piece elsewhere).
                prize = g.Culture == "steppe" && Gear.All.Any(x => x.Id == "warhorse") ? "warhorse" : SpoilFrom(1100);
                if (prize != "")
                {
                    make = host.Prosperity >= 65 || beastWin ? ItemQuality.Masterwork : ItemQuality.Fine;
                    mark = MarkFor(Gear.Get(prize).Slot);
                    Own(prize, make, mark, $"won at {g.Title}, day {Day}");
                }
                Deed($"Won {g.Title} at {host.Name}, taking {purse:0} crowns and the champion's laurel.", "tournaments");
                RecordVerse("tourney", host.Name, host.Pos, $"Claim the laurel at {g.Title} in {host.Name}.", foe?.Name ?? host.Name);
                // Keep gathering open briefly if Brevon Patron / Vespra Favour can be claimed, else resolve cleanly.
                if (g.Culture is not ("azure" or "crimson")) ResolveGathering(g);
            }
        }
        else
        {
            ts.Finished = true;
            ts.Won = false;
            var playerE = ts.Entrants.FirstOrDefault(e => e.CharId == -2);
            if (playerE != null) playerE.Eliminated = true;
            ts.RoundLog.Add($"Round {ts.Round + 1}: Eliminated by {foe?.Name ?? "your opponent"}.");
            LogYours($"You are eliminated from {g.Title} in round {ts.Round + 1}.");
            if (r.Captain != LeaderFate.Unhurt) Captain.WoundedUntil = MathF.Max(Captain.WoundedUntil, (float)S.Hours + 24);
            ResolveGathering(g);
        }

        Captain.Renown += renownGain;
        var fate = r.Captain == LeaderFate.Unhurt ? LeaderFate.Unhurt : LeaderFate.Wounded;
        Report = new BattleReport(won, setup.EnemyName, new List<CompanyReport>(), coinGain, 0, 0, renownGain, 0, fate, prize)
        {
            Rises = Skills.Rises(Captain, skillsBefore),
            Aura = TakeAuraNews(),
            SpoilMake = make,
            SpoilMark = mark,
        };
        return Report;
    }

    /// Brevon Grand Lists bonus: crown a Patron of the Lists (+20 House opinion & courtship leap).
    public string? CrownTournamentPatron(WorldGathering g, Character patron)
    {
        if (g.Tourney is not { Won: true } ts || g.Culture != "azure" || ts.PatronCharId >= 0) return "NO PATRON TO CROWN";
        ts.PatronCharId = patron.Id;
        Remember(patron, Me, $"crowned me Patron of {g.Title}", 20);
        if (HouseOf(patron) is House h)
            foreach (var m in Members(h)) Remember(m, Me, $"honoured our house at {g.Title}", 8);
        if (patron.Kind == "kin") patron.Courted = Math.Min(3, patron.Courted + 1);
        LogYours($"You lay the laurel before {patron.Name} as Patron of {g.Title}. The stands erupt.");
        ResolveGathering(g);
        return null;
    }

    /// Vespra Rose Court bonus: claim a Favour from the defeated lord finalist.
    public string? ClaimRoseCourtFavour(WorldGathering g)
    {
        if (g.Tourney is not { Won: true } ts || g.Culture != "crimson" || ts.FavourClaimed) return "NO FAVOUR TO CLAIM";
        var lordFinalist = ts.Entrants.Where(e => e.CharId >= 0)
            .Select(e => S.Characters.FirstOrDefault(c => c.Id == e.CharId && c.Kind == "lord"))
            .FirstOrDefault(c => c != null);
        ts.FavourClaimed = true;
        if (lordFinalist != null)
        {
            Owe(lordFinalist, 1);
            LogYours($"{lordFinalist.Name} bows in the Rose Court and owes you a Favour.");
        }
        else
        {
            Captain.Renown += 10;
            LogYours("The Rose Court acclaims your blade (+10 renown).");
        }
        ResolveGathering(g);
        return null;
    }

    /// Host a Tournament at one of your own fiefs (town or castle).
    public string? HostTournament(Settlement fief)
    {
        if (fief.Owner != Player.Id || fief.Kind == SettlementKind.Village) return "ONLY AT YOUR OWN TOWN OR CASTLE";
        if (fief.Besieged) return "NOT WHILE BESIEGED";
        if (GatheringAt(fief) != null) return "A GATHERING IS ALREADY SCHEDULED HERE";
        if (S.Gold < HostTournamentCost) return $"NEEDS {HostTournamentCost} CROWNS";
        S.Gold -= HostTournamentCost;
        fief.Prosperity = MathF.Min(100, fief.Prosperity + 4);
        if (fief.Kind == SettlementKind.Castle) fief.Nobles = Math.Min(Scaled(B.NobleRecruitsMax), fief.Nobles + Scaled(2));
        SpawnWorldGathering(GatheringKind.Tournament, fief, playerHosted: true);
        AudioEngine.Current?.Play(Cue.Horn, 0.75f);
        return null;
    }

    /// Resolve a tournament headlessly when the player didn't win/attend — a real AI lord claims the laurel!
    void ResolveTournamentGathering(WorldGathering g)
    {
        if (g.WinnerName != "") return;
        if (g.Tourney == null) BuildTournamentRoster(g);
        var ts = g.Tourney!;
        var alive = ts.Entrants.Where(e => !e.Eliminated && e.CharId != -2).ToList();
        if (alive.Count == 0) alive = ts.Entrants.Where(e => e.CharId != -2).ToList();
        if (alive.Count == 0) { g.Summary = $"{g.Title} closed without a victor."; return; }

        // Simulate remaining bouts to pick a deterministic champion.
        var wr = WorldRng;
        while (alive.Count > 1)
        {
            var next = new List<TournamentEntrant>();
            for (int i = 0; i < alive.Count; i += 2)
            {
                if (i + 1 >= alive.Count) { next.Add(alive[i]); break; }
                var a = alive[i]; var b = alive[i + 1];
                bool aWins = wr.Chance(Math.Clamp(0.5f + (a.Skill - b.Skill) / 70f, 0.2f, 0.8f));
                next.Add(aWins ? a : b);
            }
            alive = next;
        }
        var champ = alive[0];
        ts.Finished = true;
        g.WinnerCharId = champ.CharId;
        g.WinnerName = champ.Name;
        if (champ.CharId >= 0 && S.Characters.FirstOrDefault(c => c.Id == champ.CharId) is Character lc)
        {
            lc.TournamentWins++;
            S.RealmChampions[g.Culture] = lc.Id;
            if (PartyOfChar(lc) is Party lp) lp.Gold += g.Purse;
        }
        var host = SettlementById(g.SettlementId);
        g.Summary = $"{champ.Name} won {g.Title} at {host?.Name ?? "the Lists"}.";
        Log(g.Summary, LogLevel.Notable);
    }

    /// Name of the reigning tournament champion for a realm culture, or "".
    public string RealmChampionName(string people)
    {
        if (!S.RealmChampions.TryGetValue(people, out int cid)) return "";
        if (cid == Me.Id) return Me.Name;
        return S.Characters.FirstOrDefault(c => c.Id == cid && !c.Dead)?.Name ?? "";
    }
}
