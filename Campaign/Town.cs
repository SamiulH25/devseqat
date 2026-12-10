using Microsoft.Xna.Framework;

namespace Ironfield;

/// A piece of tavern talk about something real on the map, with its category and concrete gameplay impact.
public sealed record Rumour(string Text, Vector2 At, int Site = -1, string Kind = "intel", string Impact = "", int TargetId = -1, int LeadId = -1);

/// Town life (docs/archive/SIDE_CONTENT.md S5): the tavern's rumours, tournaments fought as small real battles with blunt
/// weapons, and the line that says what a town is like.
public sealed partial class Campaign
{
    /// A tournament you entered (the event's "lists" effect), waiting for the map to start the fight.
    public Settlement? Lists;
    /// The purse, and how many of your men ride into the lists beside you.
    public const float TournamentPurse = 300;
    public const int TournamentMen = 6;

    /// The fight in the lists: your captain and a few of your best men against the town's champions, on flat ground.
    public BattleSetup PrepareTournament(Settlement t)
    {
        var setup = new BattleSetup { EnemyName = $"Champions of {t.Name}", Tournament = t.Id };
        setup.Seed = Rng.Mix(S.Seed, (int)(S.Hours * 4), t.Id, 77);
        var best = Player.Companies.SelectMany(c => c.Stacks.Where(st => st.Men > 0).Select(st => (c, st))).OrderByDescending(x => x.st.Type.Tier).ThenByDescending(x => x.st.Men).FirstOrDefault();
        var mine = new List<Company>();
        if (best.st != null) mine.Add(new Company(best.st.Troop, Math.Min(TournamentMen, best.st.Men), Rules.RoleOf(best.c), best.c.Id, best.c.Name, 85));
        setup.Player = new ArmySpec("Your champions", 0, mine);
        int tier = Math.Clamp(2 + (int)(Captain.Renown / 150), 2, 5);
        setup.Enemy = new ArmySpec(setup.EnemyName, 0, new List<Company> { new(Armies.LineTroop("infantry", tier, t.Faction), TournamentMen + 1, "infantry", -1, "Champions", 80) });
        int mePal = Style.PaletteOf(Math.Max(0, Captain.Contract)), townPal = Style.PaletteOf(t.Faction);
        setup.Options = new BattleOptions
        {
            Tournament = true, Cap = 40, Scouted = true,
            PlayerWounded = S.Hours < Captain.WoundedUntil, EnemyDamage = Settings.Current.EnemyDamage,
            Ground = TerrainParams.Lists, Weather = new Weather(13),
            Palette = new[] { mePal, townPal == mePal ? 3 : townPal },
        }.WithCaptain(Captain);
        return setup;
    }

    /// Without a fight (the stand-in captain, or a quick resolve): your skill at arms decides.
    public BattleReport AutoTournament(Settlement t)
    {
        Lists = null;
        bool won = rng.Chance(0.3f + Skill("Arms") / 300f);
        return FinishTournament(new BattleResult(won ? 0 : 1, 0, new List<CompanyResult>(), LeaderFate.Unhurt, LeaderFate.Unhurt, 0), t);
    }

    /// After the lists: no one dies (blunt weapons), half of the men who fell are bruised for a while, and the winner takes
    /// the purse and the crowd's cheers.
    BattleReport FinishTournament(BattleResult r, Settlement t)
    {
        Encounter = null;
        bool won = r.Winner == 0;
        var rows = new List<CompanyReport>();
        foreach (var cr in r.Companies.Where(x => x.Team == 0))
        {
            if (Player.Companies.FirstOrDefault(c => c.Id == cr.Id) is not CompanyRecord co) continue;
            var st = co.Stacks.Where(x => x.Men > 0).OrderByDescending(x => x.Type.Tier).FirstOrDefault();
            int hurt = Math.Min(st?.Men ?? 0, cr.Fallen / 2);
            if (st != null) { st.Men -= hurt; st.Wounded += hurt; st.AddXp(cr.Kills * 15 + cr.Start * 5); }
            rows.Add(new CompanyReport(co.Id, co.Name, co.Troop, 0, cr.Start, cr.Start - hurt, 0, hurt, 0, 0, cr.Kills * 15 + cr.Start * 5, false, true));
        }
        float renown = won ? 10 : 2;
        Captain.Renown += renown;
        var skillsBefore = new Dictionary<string, float>(Captain.Skills);
        Practise("Arms", (won ? 2 : 1) + (r.Parries + r.Ripostes) * 0.15f);
        if (won && Captain.AuraTier < DuelBreaksBelow) BreakThrough($"You win the lists at {t.Name}."); // a trial like a duel (docs/archive/ARCANA.md AR1)
        GainAura((won ? 3 : 1) + r.Parries * 0.3f);
        if (won) { S.Gold += TournamentPurse; t.Unrest = Math.Clamp(t.Unrest - 3, 0, 100); }
        var fate = r.Captain == LeaderFate.Unhurt ? LeaderFate.Unhurt : LeaderFate.Wounded;
        if (fate == LeaderFate.Wounded) Captain.WoundedUntil = MathF.Max(Captain.WoundedUntil, (float)S.Hours + 24);
        if (won) Deed($"You win the tournament at {t.Name} and its purse of {TournamentPurse:0} crowns.", "tournaments");
        else Log($"You are beaten in the lists at {t.Name}. The crowd cheers you anyway.");
        string prize = won && rng.Chance(TournamentPrizeChance) ? SpoilFrom(900) : ""; // the lord of the lists gives a prize (P1)
        // The lord of the lists gives a fine piece, a great town's lists sometimes a masterwork (C11).
        var make = prize == "" ? ItemQuality.Plain : t.Prosperity >= 70 && rng.Chance(0.3f) ? ItemQuality.Masterwork : ItemQuality.Fine;
        Report = new BattleReport(won, $"Champions of {t.Name}", rows, won ? TournamentPurse : 0, 0, 0, renown, 0, fate, prize)
            { Rises = Skills.Rises(Captain, skillsBefore), SpoilMake = make, SpoilTier = 3, SpoilMark = prize == "" ? "" : MarkFor(Gear.Get(prize).Slot) };
        return Report;
    }

    // ---------- the tavern ----------

    static readonly string[] TavernAdj = { "Iron", "Broken", "Gilded", "Red", "Black", "Crooked", "Silver", "Weary", "Amber", "Rusted", "Salt", "Ashen" };
    static readonly string[] TavernNoun = { "Stag", "Wheel", "Lantern", "Flagon", "Boar", "Hound", "Crown", "Anvil", "Pike", "Anchor", "Raven", "Kettle" };

    /// Deterministic tavern name for a town.
    public string TavernName(Settlement t)
    {
        int h = Rng.Mix(S.Seed, t.Id, 41) & int.MaxValue; // Mix may be negative
        return $"The {TavernAdj[h % TavernAdj.Length]} {TavernNoun[(h / 13) % TavernNoun.Length]}";
    }

    /// Cost to buy a round for the tavern room (scales modestly with company size).
    public int BuyRoundPrice => Math.Clamp(20 + Player.Men / 3, 20, 60);
    public const int TipInnkeeperPrice = 30;

    /// Buy a round for the room: boosts cohesion, warms the room for 24 h (+15% haggle, +1 patience, extra rumour).
    public string? BuyRound(Settlement s)
    {
        if (s.Kind != SettlementKind.Town) return "ONLY IN A TOWN TAVERN";
        if (IsTavernWarm(s)) return "THE ROOM IS ALREADY WARM";
        if (S.Gold < BuyRoundPrice) return $"NEEDS {BuyRoundPrice} CROWNS";
        S.Gold -= BuyRoundPrice;
        S.TavernWarmUntil[s.Id] = (float)S.Hours + 24;
        foreach (var c in Player.Companies) c.Cohesion = MathF.Min(100, c.Cohesion + 4);
        LogYours($"You buy a round at {TavernName(s)} in {s.Name}. Tongues loosen and spirits rise.");
        AudioEngine.Current?.Play(Cue.FeastToast, 0.65f);
        return null;
    }

    public bool CanTipInnkeeper(Settlement s) => s.Kind == SettlementKind.Town && S.TavernTippedUntil.GetValueOrDefault(s.Id) <= S.Hours;

    /// Tip the innkeeper for a guaranteed hidden lead (a secret high-pay bounty or a hidden stash on the map).
    public (string? Error, HiddenLead? Lead) TipInnkeeper(Settlement s)
    {
        if (s.Kind != SettlementKind.Town) return ("ONLY IN A TOWN TAVERN", null);
        if (!CanTipInnkeeper(s)) return ("THE INNKEEPER HAS NOTHING NEW YET", null);
        if (S.Gold < TipInnkeeperPrice) return ($"NEEDS {TipInnkeeperPrice} CROWNS", null);
        S.Gold -= TipInnkeeperPrice;
        S.TavernTippedUntil[s.Id] = (float)S.Hours + 3 * 24;

        // Prefer a secret high-pay bounty if a worthy bandit/monster is nearby and not already a lead; otherwise a hidden stash.
        float far = 130 * Map.Spread;
        var existingTargets = S.Leads.Where(l => !l.Claimed && l.TargetPartyId >= 0).Select(l => l.TargetPartyId).ToHashSet();
        var quarry = S.Parties.Where(p => !p.Down && (p.Kind == PartyKind.Bandit || p.Kind == PartyKind.Monster) && !existingTargets.Contains(p.Id) && Vector2.Distance(p.Pos, s.Pos) < far)
            .OrderByDescending(p => Rules.Strength(p)).FirstOrDefault();

        HiddenLead lead;
        if (quarry != null && rng.Chance(0.55f))
        {
            float pay = MathF.Round((180 + Rules.PerMan(Rules.Strength(quarry) * 0.65f)) * 1.35f * FamePay);
            lead = new HiddenLead
            {
                Id = S.NextId++, SettlementId = s.Id, TargetPartyId = quarry.Id, Kind = "bounty",
                Title = $"Secret bounty: {quarry.Name}",
                Detail = $"A merchant syndicate quietly offers {pay:0}c to wipe out {quarry.Name} ({quarry.Men} strong), {Bearing(s.Pos, quarry.Pos)}.",
                Pos = quarry.Pos, Reward = pay, Until = (float)S.Hours + 10 * 24,
            };
        }
        else
        {
            float angle = rng.Float() * MathF.Tau;
            float dist = rng.Range(35, 80) * Map.Spread;
            var pos = Map.InLand(s.Pos + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * dist);
            float pay = MathF.Round(rng.Range(140, 240));
            string[] names = { "Smuggler's Cache", "Sunken Paychest", "Abandoned Supply Wain", "Brigand Lockbox" };
            string what = rng.Pick(names);
            lead = new HiddenLead
            {
                Id = S.NextId++, SettlementId = s.Id, Kind = "stash",
                Title = $"{what} ({Bearing(s.Pos, pos)})",
                Detail = $"Hidden {Bearing(s.Pos, pos)} of {s.Name}. Ride there to claim ~{pay:0}c, supplies, and possible gear.",
                Pos = pos, Reward = pay, Until = (float)S.Hours + 12 * 24,
            };
        }
        S.Leads.Add(lead);
        LogYours($"Tavern lead: {lead.Title}.");
        AudioEngine.Current?.Play(Cue.ScrollUnroll, 0.7f);
        return (null, lead);
    }

    /// Accept a secret bounty uncovered in a tavern directly as an open contract (with pre-scouted intel!).
    public string? AcceptLeadBounty(Settlement s, HiddenLead lead)
    {
        if (lead.Claimed || lead.Kind != "bounty") return "LEAD NO LONGER AVAILABLE";
        if (S.Contracts.Count >= 3) return "YOU ALREADY HOLD THREE CONTRACTS";
        if (PartyById(lead.TargetPartyId) is not Party target || target.Down) { lead.Claimed = true; return "THE QUARRY IS ALREADY GONE"; }
        var c = new Contract
        {
            Id = S.NextId++, Kind = "clear", Target = target.Id, Faction = -1, From = s.Id,
            Employer = TavernName(s), Deadline = lead.Until, Reward = lead.Reward, BaseReward = lead.Reward,
            Text = $"Secret bounty: destroy {target.Name}.",
        };
        lead.Claimed = true;
        S.Contracts.Add(c);
        AddIntel(target.Id, false, target.Name);
        if (target.Kind == PartyKind.Monster) TrackQuarry(target.Id);
        LogYours($"Accepted tavern bounty: {c.Text} (pre-scouted & +25% spoils).");
        AudioEngine.Current?.Play(Cue.ScrollUnroll, 0.75f);
        return null;
    }

    /// Record actionable battle/loot intel on a target party or settlement.
    public void AddIntel(int targetId, bool isSettlement, string label)
    {
        S.Intel.RemoveAll(i => i.TargetId == targetId && i.IsSettlement == isSettlement);
        S.Intel.Add(new RumorIntel { TargetId = targetId, IsSettlement = isSettlement, Until = (float)S.Hours + 10 * 24, Label = label });
    }

    public bool HasIntelOn(Party p) => S.Intel.Any(i => !i.IsSettlement && i.TargetId == p.Id && i.Until > S.Hours);

    /// Consume any active intel on the defeated foes; returns true if intel applied.
    bool ConsumeIntel(IEnumerable<Party> foes)
    {
        var ids = foes.Select(f => f.Id).ToHashSet();
        int removed = S.Intel.RemoveAll(i => !i.IsSettlement && ids.Contains(i.TargetId) && i.Until > S.Hours);
        return removed > 0;
    }

    /// Active hidden leads associated with a settlement (unclaimed & unexpired).
    public List<HiddenLead> LeadsAt(Settlement s) => S.Leads.Where(l => !l.Claimed && l.SettlementId == s.Id && l.Until > S.Hours).ToList();

    /// Hourly: expire old intel/leads and claim any hidden stash the player rides onto.
    void CheckLeads()
    {
        S.Intel.RemoveAll(i => i.Until <= S.Hours);
        S.Leads.RemoveAll(l => l.Claimed || l.Until <= S.Hours);
        foreach (var lead in S.Leads.Where(l => !l.Claimed && l.Kind == "stash").ToList())
        {
            if (Vector2.Distance(Player.Pos, lead.Pos) < 6 * Map.Spread)
            {
                lead.Claimed = true;
                S.Gold += lead.Reward;
                Player.Food += 3;
                string gearNote = "";
                if (rng.Chance(0.35f))
                {
                    string item = SpoilFrom(500);
                    if (item != "") { Own(item, ItemQuality.Fine, "", $"found in {lead.Title}, day {Day}", 3); gearNote = $" and a fine {Gear.Get(item).Name}"; }
                }
                Deed($"Found {lead.Title}: +{lead.Reward:0} crowns, 3 days supplies{gearNote}.", "sites");
                AudioEngine.Current?.Play(Cue.Coin);
            }
        }
    }

    /// What they are saying in the tavern: real threats, sites, enemy movements, and uncovered leads, each with a gameplay effect.
    public List<Rumour> Rumours(Settlement t)
    {
        var all = new List<Rumour>();
        float far = 160 * Map.Spread;
        string Where(Vector2 p) => Map.ProvinceAt(p).Id == t.Province ? $"{Bearing(t.Pos, p)}, not far from here" : $"{Bearing(t.Pos, p)}, in {Map.ProvinceAt(p).Title}";
        foreach (var g in ActiveGatherings.OrderBy(x => Vector2.Distance(SettlementById(x.SettlementId)?.Pos ?? t.Pos, t.Pos)).Take(2))
        {
            if (SettlementById(g.SettlementId) is not Settlement gs) continue;
            string when = g.Phase == GatheringPhase.Open ? "is underway now" : $"opens in {Math.Max(1, (int)MathF.Ceiling((g.OpensAt - (float)S.Hours) / 24f))} days";
            string extra = g.Kind == GatheringKind.Tournament ? $"Purse: {g.Purse}c" : g.Kind == GatheringKind.Fair ? "LIVE AUCTION · +35% EXOTIC GOODS" : $"{g.AttendingLords.Count} LORDS";
            all.Add(new Rumour($"{g.Title} at {gs.Name} {when} ({Where(gs.Pos)}).", gs.Pos, -1, "gathering", extra));
        }
        foreach (var b in S.Bindings.Where(b => b.Stage >= Failing || Vector2.Distance(b.Pos, t.Pos) < far * 2))
        {
            var (name, _, _, _, _, _) = Underlain[b.Kind];
            if (b.Stage != Quiet) name = $"{name}, the {UnderlainByword(b.Kind, Factions.PeopleOf(t.Culture))}";
            var at = b.Stage == Woken && PartyById(b.PartyId) is Party walking ? walking.Pos : b.Pos;
            all.Add(new Rumour(b.Stage switch
            {
                Quiet => $"There is an old stone to the {Where(at)}. Granfer says {name} lies under it, and not to work magic near.",
                Stirring => $"The old stone to the {Where(at)} leans, and the wells there taste of iron. Something called {name} is turning over.",
                Failing => $"Nothing grows to the {Where(at)}. If the stone goes, {name} gets up.",
                _ => $"{name} walks to the {Where(at)}. Whole farms are empty.",
            }, at, -1, "threat", "THE UNDERLAIN", b.Stage == Woken ? b.PartyId : -1));
        }
        foreach (var h in Lairs.Where(h => Vector2.Distance(h.Pos, t.Pos) < far))
        {
            string msg = h.Breed == "spider"
                ? h.Stage >= 2 ? $"Spider webs choke the roads to the {Where(h.Pos)}. Caravans will not pass." : $"Giant spiders nest to the {Where(h.Pos)}."
                : h.Breed == "undead" ? $"A barrow wakes to the {Where(h.Pos)} — the dead walk from it every night."
                : h.Stage >= 2 ? $"A goblin hold has risen to the {Where(h.Pos)} — a whole warhost gathers there."
                : h.Stage == 1 ? $"Goblins have dug a warren to the {Where(h.Pos)}."
                : $"Goblins have dug in to the {Where(h.Pos)}. They come down at night for sheep and children.";
            all.Add(new Rumour(msg, h.Pos, -1, "threat", "PRE-SCOUTED +25% SPOILS", h.Id));
        }
        foreach (var pr in S.Provinces.Where(pr => pr.Wildness >= 55 && Vector2.Distance(pr.Center, t.Pos) < far).OrderByDescending(pr => pr.Wildness).Take(1))
            all.Add(new Rumour($"{pr.Title} is growing {WildnessWord(pr.Wildness).ToLowerInvariant()} — monsters stalk the roads.", pr.Center, -1, "threat", "WILD LANDS"));
        foreach (var w in WolfPacks.Where(w => Vector2.Distance(w.Pos, t.Pos) < far))
            all.Add(new Rumour($"A wolf pack hunts to the {Where(w.Pos)}. The shepherds will not go out alone.", w.Pos, -1, "intel", "PRE-SCOUTED +25% SPOILS", w.Id));
        foreach (var b in S.Parties.Where(p => p.Kind == PartyKind.Bandit && !p.Down && Vector2.Distance(p.Pos, t.Pos) < far * 1.5f).OrderByDescending(p => p.CharId >= 0 ? 1 : 0).Take(2))
        {
            string msg = b.CharId >= 0
                ? $"The {b.Name} ride to the {Where(b.Pos)}, and a king leads them."
                : $"The {b.Name} ({b.Men} men) camp to the {Where(b.Pos)}, laden with stolen coin.";
            all.Add(new Rumour(msg, b.Pos, -1, "intel", "PRE-SCOUTED +25% SPOILS", b.Id));
        }
        foreach (var car in Caravans.Where(p => p.HomeId == t.Id && p.GoalSettlement >= 0 && SettlementById(p.GoalSettlement) is Settlement d && d != t))
            all.Add(new Rumour($"The {car.Name} are on the road to {SettlementById(car.GoalSettlement).Name}, heavy with goods.", car.Pos, -1, "intel", "RICH CARAVAN", car.Id));
        foreach (var site in Sites.Where(x => !SiteSeen(x) && Vector2.Distance(x.Pos, t.Pos) < far).OrderBy(x => Vector2.Distance(x.Pos, t.Pos)).Take(2))
            all.Add(new Rumour(site.Kind switch
            {
                "ruin" => $"They say the {site.Name}, to the {Bearing(t.Pos, site.Pos)}, still hold a king's gold.",
                "battlefield" => $"Swords rust in the grass at the {site.Name}, to the {Bearing(t.Pos, site.Pos)}.",
                "spring" => $"The water of the {site.Name}, to the {Bearing(t.Pos, site.Pos)}, closes wounds.",
                "hermit" => $"The {site.Name}, to the {Bearing(t.Pos, site.Pos)}, sees what others do not.",
                "inn" => $"Stop at {site.Name}, to the {Bearing(t.Pos, site.Pos)}. The beds are dry and the ale is honest.",
                "toll" => $"They want silver to cross at {site.Name}, to the {Bearing(t.Pos, site.Pos)}.",
                _ => $"Have you seen {(site.Name.StartsWith("St ", StringComparison.OrdinalIgnoreCase) || site.Name.StartsWith("The ", StringComparison.OrdinalIgnoreCase) ? site.Name : "the " + site.Name)}? Ride {Bearing(t.Pos, site.Pos)} and you will find it.",
            }, site.Pos, site.Id, "site", "UNDISCOVERED SITE"));
        foreach (var l in S.Parties.Where(p => p.Kind == PartyKind.Lord && !p.Down && Captain.Contract >= 0 && FactionsAtWar(p.Faction, Captain.Contract) && Vector2.Distance(p.Pos, t.Pos) < far).Take(1))
            all.Add(new Rumour($"{l.Name} was seen with {l.Men} men to the {Where(l.Pos)}.", l.Pos, -1, "intel", "PRE-SCOUTED +25% SPOILS", l.Id));
        if (all.Count == 0) return new List<Rumour> { new("All is quiet on the roads, they say. Too quiet, says the innkeeper.", t.Pos, -1, "rumour", "") };
        // The day's talk: a stable choice for today, nearest things more likely. A warmed room reveals one extra rumour.
        int day = (int)(S.Hours / 24);
        int take = IsTavernWarm(t) ? 4 : 3;
        var talk = all.OrderBy(x => (x.Kind == "gathering" ? 0.15f : x.Impact == "THE UNDERLAIN" ? 0.3f : 1f) * Vector2.Distance(x.At, t.Pos) * (0.5f + (Rng.Mix(day, t.Id, x.Text.Length) & 255) / 255f)).ToList();
        var told = talk.Take(take).ToList();
        // Word of a gathering always gets round: near troubles must not crowd it out.
        if (told.All(x => x.Kind != "gathering") && talk.Find(x => x.Kind == "gathering") is { } news) told[^1] = news;
        return told;
    }

    /// Ride where a rumour points, granting actionable intel against combat targets or tracking quarries.
    public void Follow(Rumour r)
    {
        if (r.TargetId >= 0 && PartyById(r.TargetId) is Party target && !target.Down)
        {
            AddIntel(target.Id, false, target.Name);
            if (target.Kind == PartyKind.Monster) TrackQuarry(target.Id);
            LogYours($"Intel noted on {target.Name}: pre-scouted & +25% spoils in battle.");
        }
        if (SiteById(r.Site) is Site s) GoTo(s);
        else
        {
            if (S.Parties.FirstOrDefault(p => !p.Down && p.Kind == PartyKind.Monster && Vector2.Distance(p.Pos, r.At) < 4 * Map.Spread) is Party q)
                TrackQuarry(q.Id); // WI4: following a monster rumour tracks the quarry
            MoveTo(r.At);
        }
    }

    /// One line on what a town is like: its people, its wealth, its mood and who holds it.
    public string Flavour(Settlement s)
    {
        string folk = Factions.Culture(s.Culture)?.Flavour ?? "Thatch and mud lanes";
        string wealth = s.Prosperity >= 70 ? "The streets are full and the stalls are fat" : s.Prosperity >= 40 ? "Trade is steady" : "Half the shops are shut";
        string mood = s.Unrest >= RevoltAt ? "Men talk of rebellion openly." : s.Unrest >= 40 ? "There is grumbling about the taxes." : s.Besieged ? "The walls are manned day and night." : "The people seem content.";
        string holder = s.Owner == Player.Id ? " It is yours." : HolderOf(s) is Character h ? $" {h.Name} holds it." : "";
        return $"{folk}. {wealth}. {mood}{holder}";
    }
}
