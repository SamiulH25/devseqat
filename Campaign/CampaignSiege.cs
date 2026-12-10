using Microsoft.Xna.Framework;

namespace Ironfield;

/// Roadmap B1/B2: garrisons, sieges (yours and the lords'), the capture of towns and castles, and fiefs.
public sealed partial class Campaign
{
    /// The tier-1 recruits a faction's villages give (the Northmarch raise clansmen; the others levies).
    public static string RecruitTroop(int faction) => Armies.LineTroop("infantry", 1, Math.Max(0, faction));
    /// What a settlement's people enlist as: its culture's T1 root, whoever holds it now (4.2).
    public static string RecruitTroop(Settlement s) => Factions.Root(s.Culture);

    /// What a settlement yields a week: to its faction's treasury, or to you when it is your fief (with its province's villages).
    public float Income(Settlement t) => t.Kind switch
    {
        SettlementKind.Town => B.TownIncome, SettlementKind.Castle => B.CastleIncome * SizeFactor(t),
        _ => t.ThreatUntil > S.Hours && !(t.Owner == Player.Id && Has("Castellan")) ? 0 : B.VillageIncome,
    } * (t.Besieged ? 0.25f : 1) * FiefFactor(t) * (t.Owner == Player.Id ? TitleTax : 1);

    public IEnumerable<Settlement> Fiefs => S.Settlements.Where(t => t.Owner == Player.Id);

    // ---------- garrisons ----------

    /// How a castle's size (HD5) weighs its income, garrison and walls: a tower house 0.6, a castle 1, a great castle 1.4.
    public static float SizeFactor(Settlement s) => s.Size switch { 1 => 0.6f, 3 => 1.4f, _ => 1 };

    /// Towns and great castles keep infantry, archers and spears behind their walls; castles infantry and archers; a tower
    /// house a smaller garrison of the two.
    void RaiseGarrison(Settlement s, float fill = 0.8f)
    {
        if (s.Kind == SettlementKind.Village) return;
        int tier = Math.Clamp(2 + Day / 45, 2, 5);
        var roles = s.Kind == SettlementKind.Town || s.Size == 3 ? new[] { "infantry", "archers", "spears" } : new[] { "infantry", "archers" };
        if (s.Size == 1) fill *= 0.6f;
        foreach (var role in roles)
        {
            if (s.Garrison.Any(c => Rules.RoleOf(c) == role)) continue;
            string troop = Armies.LineTroop(role, tier, s.Faction);
            s.Garrison.Add(NewCompany(troop, role, Math.Max(4, (int)(Rules.CapOf(troop, role) * MathF.Min(1, fill * GarrisonTemper(s)))), 0, s));
        }
    }

    /// How full a realm keeps its garrisons (its temper, docs/archive/WORLD.md W5); towns and castles of no realm as the rule says.
    static float GarrisonTemper(Settlement s) => s.Faction >= 0 ? Factions.Get(s.Faction).Garrison : 1;

    /// The garrison as a party for a battle; it shares the settlement's company list, so losses stick.
    public Party GarrisonParty(Settlement s) => new()
    {
        Id = -1000 - s.Id, Kind = PartyKind.Garrison, Faction = s.Faction, Name = "the garrison of " + s.Name, Pos = s.Pos, Companies = s.Garrison,
        Tier = s.Garrison.Count == 0 ? 1 : Math.Clamp((int)MathF.Round((float)s.Garrison.Average(c => c.Type.Tier)), 1, 7), HomeId = s.Id,
    };

    public int GarrisonMen(Settlement s) => s.Garrison.Sum(c => c.Men);

    /// Days a garrison can hold out when its stores are full: walls and a granary add to it (F6).
    public static float MaxSupplies(Settlement s) => 30 + 10 * Level(s, "walls") + 15 * Level(s, "granary");

    /// Weekly: each faction pays to bring its garrisons back up (not while besieged); wounded heal.
    internal void GarrisonsWeekly()
    {
        foreach (var s in S.Settlements.Where(s => s.Kind != SettlementKind.Village && !s.Besieged))
        {
            foreach (var st in s.Garrison.SelectMany(c => c.Stacks)) { st.Men += st.Wounded; st.Wounded = 0; }
            var fs = S.Factions[s.Faction];
            RaiseGarrison(s, 0.4f);
            bool yours = s.Owner == Player.Id;
            if (yours) DrillGarrison(s);
            foreach (var c in s.Garrison.Where(c => c.Type.Tier <= 5))
            {
                int want = (int)(Rules.CapOf(c.Troop, Rules.RoleOf(c)) * (yours && s.GarrisonTarget > 0 ? s.GarrisonTarget : (0.8f + 0.07f * Level(s, "walls")) * GarrisonTemper(s) * (s.Size == 1 ? 0.6f : 1))) - c.Men;
                want = Math.Min(want, Math.Max(1, Rules.CapOf(c.Troop, Rules.RoleOf(c)) / WardenFill(s.Faction))); // ranks fill over weeks: a stripped realm stays weak
                int n = Math.Min(Math.Min(want, Rules.Room(c, c.Troop)), (int)(MathF.Max(0, fs.Treasury - 300) / Rules.PerMan(20))); // the chest keeps the floor lords' wages keep
                n = (int)(n * HeldShare(s)); // a seat fills its ranks from its villages (HD3): struck villages mean weaker lords
                if (n <= 0) continue;
                Rules.AddMen(c, c.Troop, n);
                fs.Treasury -= n * Rules.PerMan(20);
            }
            s.Supplies = MathF.Min(MaxSupplies(s), s.Supplies + (s.Kind == SettlementKind.Castle ? 2 + VillageFood(s) : 7)); // a castle lives off its villages (HD3)
        }
    }

    /// Leave one of your companies to hold your fief (it joins the garrison and costs no upkeep while there).
    public string? Station(CompanyRecord c, Settlement s)
    {
        if (s.Owner != Player.Id) return "ONLY IN YOUR OWN FIEFS";
        if (Player.Companies.Count <= 1) return "YOU NEED ONE COMPANY WITH YOU";
        Player.Companies.Remove(c);
        s.Garrison.Add(c);
        Log($"{c.Name} stay to hold {s.Name}.");
        return null;
    }

    public string? Withdraw(CompanyRecord c, Settlement s)
    {
        if (s.Owner != Player.Id) return "ONLY IN YOUR OWN FIEFS";
        if (Player.Companies.Count >= Rules.CompanySlots(Captain)) return "NO FREE COMPANY";
        if (c.Men > Rules.MenLimit(Captain) - Player.Men - Player.Wounded) return "PARTY IS FULL";
        s.Garrison.Remove(c);
        Player.Companies.Add(c);
        return null;
    }

    // ---------- your sieges ----------

    public Settlement? Besieging => Player.SiegeTarget >= 0 ? S.Settlements[Player.SiegeTarget] : null;

    public bool CanBesiege(Settlement s, out string why)
    {
        why = s.Kind == SettlementKind.Village ? "VILLAGES HAVE NO WALLS"
            : Captain.Contract < 0 ? "SIGN WITH A FACTION FIRST"
            : !FactionsAtWar(Captain.Contract, s.Faction) ? "YOU ARE NOT AT WAR WITH THEM"
            : Player.Men < Scaled(20) ? $"TOO FEW MEN ({Scaled(20)} OR MORE)"
            : Player.SiegeTarget >= 0 && Player.SiegeTarget != s.Id ? "YOU ARE BESIEGING ANOTHER PLACE" : "";
        return why == "";
    }

    public void Besiege(Settlement s)
    {
        if (!CanBesiege(s, out _)) return;
        Player.SiegeTarget = s.Id;
        Player.Moving = false;
        Player.Pos = s.Pos + Vector2.Normalize(Player.Pos - s.Pos + new Vector2(0.01f, 0)) * 4;
        if (!s.Besieged) { s.Besieged = true; s.SiegeSince = (float)S.Hours; }
        Log($"You lay siege to {s.Name}. Ladders will be ready by morning.");
    }

    public void LiftSiege()
    {
        if (Besieging is not Settlement s) return;
        Player.SiegeTarget = -1;
        if (!S.Parties.Any(p => p.SiegeTarget == s.Id && p != Player)) s.Besieged = false;
        Log($"You lift the siege of {s.Name}.");
    }

    /// Hours until your men have built ladders and a ram (0 = ready).
    public float LaddersIn(Settlement s) => MathF.Max(0, s.SiegeSince + (Has("Siegecraft") ? 6 : 12) - (float)S.Hours);

    public BattleSetup PrepareAssault(Settlement s)
    {
        var g = GarrisonParty(s);
        var setup = PrepareBattle(g);
        setup.EnemyName = g.Name;
        setup.Field = BattleName(Player.Pos, true);
        setup.SiegeOf = s.Id;
        // Lords of the town's faction resting inside fight too (PrepareBattle adds anyone near and friendly to them).
        setup.Options.Siege = true;
        setup.Options.Ladders = LaddersIn(s) > 0 ? 0 : Player.Men >= Scaled(90) ? 4 : 2;
        setup.Options.GateHp = (s.Kind == SettlementKind.Town ? 1800 : 1200 * SizeFactor(s)) + 450 * Level(s, "walls");
        setup.Options.WallHp = (s.Kind == SettlementKind.Town ? 900 : 700 * SizeFactor(s)) + 250 * Level(s, "walls"); // what engines must break (docs/archive/SIEGECRAFT.md A2)
        setup.Options.WallEngines = Level(s, "walls"); // springalds on the walkway, one for each level of walls
        setup.Options.WallHp *= 1 - 0.7f * MathF.Min(1, s.Battered); // what the camp's stones have done (SiegeWorks.cs)
        setup.Options.Breaches = BreachesOf(s);
        setup.Options.Engines = EnginesFor(setup);
        setup.Options.Palette[1] = Style.PaletteOf(s.Faction);
        // The fortress field built from the place's own plan (docs/pre-demo/SIEGES.md SE1).
        setup.Options.WallsLevel = Level(s, "walls");
        setup.Options.SiegeSupplies = (int)MathF.Round(s.Supplies);
        setup.Options.FortressKind = s.Kind switch
        {
            SettlementKind.Village => FortressKind.WalledVillage,
            SettlementKind.Town => FortressKind.Town,
            _ => s.Size switch { 1 => FortressKind.TowerHouse, 3 => FortressKind.GreatCastle, _ => FortressKind.Castle },
        };
        setup.Options.Fortress = Map.Plans.TryGetValue(s.Id, out var plan)
            ? FortressSpec.FromPlan(plan, s, setup.Options.WallsLevel)
            : FortressSpec.Procedural(s.Id * 31 + S.Seed, setup.Options.FortressKind, setup.Options.WallsLevel, setup.Options.SiegeSupplies);
        if (s.DitchFilled) setup.Options.Fortress.HasDitch = false;
        // The wall, the towers and the houses behind them as its people build them (docs/archive/SETTLEMENTS.md SM6).
        setup.Options.Ground = Map.BattleGround(s.Pos) with { Road = false, Style = s.Culture is "" ? null : s.Culture, Castle = s.Kind != SettlementKind.Town, Banner = setup.Options.Palette[1] };
        return setup;
    }

    public BattleReport AutoResolveAssault(Settlement s)
    {
        var setup = PrepareAssault(s);
        var r = Rules.AutoResolve(setup.Side0, setup.Side1, rng, TacticsEdge, wall: WallFactor(s, setup.Options.Ladders > 0, ReadyWorks(Player).Concat(Player.Train)));
        return FinishBattle(r, setup);
    }

    /// What you do with a place after storming it (docs/pre-demo/SIEGES.md SE6, owner decision 2026-11-21).
    public enum StormAction { Occupy, Ransom, Sack }
    /// Settlement id just stormed by the player, waiting for Occupy / Ransom / Sack choice (-1 = none).
    public int PendingStorm = -1;
    int pendingStormOldFaction = -1;

    /// True when the besieging force is large enough to seal the place completely (SE6).
    public bool TightEncirclement(Settlement s)
    {
        int besiegers = S.Parties.Where(p => p.SiegeTarget == s.Id && !p.Down).Sum(p => p.Men);
        return besiegers >= Scaled(30) || besiegers >= GarrisonMen(s) * 0.5f;
    }

    /// Can you offer honourable surrender terms to a besieged garrison? (SE6)
    public bool CanOfferTerms(Settlement s, out string why)
    {
        int besiegers = S.Parties.Where(p => p.SiegeTarget == s.Id && !p.Down).Sum(p => p.Men);
        int gar = GarrisonMen(s);
        bool starving = s.Supplies <= 8;
        bool hopeless = besiegers >= gar * 2.5f && (s.Supplies <= 18 || s.Battered >= 0.75f || SapReady(s));
        why = Besieging != s ? "BESIEGE IT FIRST"
            : !(starving || hopeless) ? "THEY WILL NOT YIELD WHILE WELL SUPPLIED AND STRONG"
            : "";
        return why == "";
    }

    /// Offer terms of honourable surrender: the garrison marches out with their arms, no storm casualties, good opinion (SE6).
    public string? OfferTerms(Settlement s)
    {
        if (!CanOfferTerms(s, out string why)) return why;
        s.Garrison.Clear();
        Capture(s, Captain.Contract, Player.Id, S.CaptainChar);
        Captain.Renown += 5;
        LogYours($"{s.Name} yields on honourable terms. The garrison marches out under safe conduct.");
        return null;
    }

    /// Apply the player's post-storm choice: occupy cleanly, ransom the town, or sack it (SE6).
    public void StormChoice(Settlement s, StormAction action)
    {
        PendingStorm = -1;
        pendingStormOldFaction = -1;
        switch (action)
        {
            case StormAction.Ransom:
                int ransom = s.Kind == SettlementKind.Town ? 350 : 180;
                S.Gold += ransom;
                s.Prosperity = MathF.Max(10, s.Prosperity - 8);
                LogYours($"You ransom {s.Name} for {ransom} crowns.");
                break;
            case StormAction.Sack:
                int loot = s.Kind == SettlementKind.Town ? 650 : 320;
                S.Gold += loot;
                s.Prosperity = MathF.Max(5, s.Prosperity - 25);
                s.Unrest = MathF.Min(90, s.Unrest + 25);
                foreach (var c in Player.Companies) c.Cohesion = MathF.Min(100, c.Cohesion + 10);
                LogYours($"Your men sack {s.Name}! +{loot} crowns and high spirits, at the cost of unrest and bitter enmity.");
                break;
            default:
                LogYours($"You occupy {s.Name} in good order.");
                break;
        }
    }

    /// Sally out from a besieged fief against the besiegers' camp (SE6).
    public BattleSetup? PrepareSally(Settlement s)
    {
        var foe = S.Parties.FirstOrDefault(p => p.SiegeTarget == s.Id && !p.Down);
        if (foe == null) return null;
        return PrepareBattle(foe);
    }

    /// After an assault (played or on paper): a win takes the place; a defeat ends your siege.
    internal void AfterAssault(Settlement s, bool won)
    {
        if (won)
        {
            int oldFaction = s.Faction;
            int taken = s.Garrison.Sum(c => c.Men + c.Wounded);
            foreach (var c in s.Garrison) TakePrisoners(c.Troop, (c.Men + c.Wounded) / 2);
            s.Garrison.Clear();
            Capture(s, Captain.Contract, Player.Id, S.CaptainChar);
            Captain.Renown += s.Kind == SettlementKind.Town ? 25 : 15;
            Milestone("first_seat", 40, "A seat taken", "You have taken a walled place. Its owner will want it back.");
            PendingStorm = s.Id;
            pendingStormOldFaction = oldFaction;
            if (CannotClaimCrown(s) == null) Force("free_crown", new PendingEvent { Settlement = s.Id }); // keep it for yourself? (P5)
            if (taken > 0) Log($"{taken / 2} of the garrison are your prisoners.");
        }
        else
        {
            Player.SiegeTarget = -1;
            if (!S.Parties.Any(p => p.SiegeTarget == s.Id)) s.Besieged = false;
        }
    }

    // ---------- capture ----------

    /// `f` takes settlement s (and its province, with the villages): the new holder raises a small garrison.
    /// Who holds it as a fief is a career question (F5): `owner` is the party that asks for it and `captor` the character who
    /// took it; the grant itself comes from GrantOnCapture (at once, or at the next council).
    void Capture(Settlement s, int f, int owner, int captor = -1)
    {
        int old = s.Faction, oldOwner = s.Owner;
        owner = GrantOnCapture(s, f, owner, captor);
        s.Faction = f;
        s.Owner = owner;
        SeatTaken(s, oldOwner, owner); // its old holder remembers (LD2)
        s.Besieged = false;
        s.Supplies = 15;
        s.SapReadyAt = 0;
        s.DitchFilled = false;
        s.Offers.Clear();
        s.Mercenaries.Clear();
        // A drawn province can hold several seats (docs/archive/WORLDMAP.md WM4): the seat takes the villages it is the seat of, and the
        // province changes hands once no seat in it holds out for the old realm (with one seat a province, as every generated
        // map has, both are the whole province, as before).
        if (!S.Settlements.Any(t => t != s && t.Province == s.Province && t.Kind != SettlementKind.Village && t.Faction == old)) S.Provinces[s.Province].Faction = f;
        foreach (var v in S.Settlements.Where(v => v.Kind == SettlementKind.Village && SeatOf(v) == s)) { v.Faction = f; v.Owner = owner; }
        foreach (var p in S.Parties.Where(p => p.SiegeTarget == s.Id)) { p.SiegeTarget = -1; if (p.Kind == PartyKind.Lord) p.TaskUntil = 0; }
        RaiseGarrison(s, 0.4f);
        Score(f, old, 600);
        // Lords who lived there move to another of their faction's seats; with none left, the faction is broken.
        var seats = S.Settlements.Where(t => t.Faction == old && t.Kind != SettlementKind.Village).ToList();
        foreach (var l in S.Parties.Where(p => p.Kind == PartyKind.Lord && p.HomeId == s.Id))
        {
            if (seats.Count > 0) l.HomeId = seats.OrderBy(t => Vector2.Distance(t.Pos, l.Pos)).First().Id;
            else { l.Down = true; l.DownUntil = float.MaxValue; }
        }
        Log(owner == Player.Id ? (Rank == Rank.King ? $"{s.Name} is yours." : $"{s.Name} is yours: the {FactionNames[f]} grant it to you as a fief.")
            : captor == S.CaptainChar ? $"You take {s.Name} for the {FactionNames[f]}. {(Captain.Fealty ? "The council will decide who holds it." : "Only a sworn vassal holds land: the realm keeps it.")}"
            : $"The {FactionNames[f]} take {s.Name} from the {FactionNames[old]}.");
        if (!Alive(old)) Log($"The {FactionNames[old]} hold no town or castle: their realm is broken.");
        AudioEngine.Current?.Play(Cue.Horn);
    }

    // ---------- the lords' sieges ----------

    /// A lord campaigning in an enemy province besieges its seat when he and the friendly lords nearby outmatch the garrison.
    bool TryBesiege(Party p)
    {
        if (p.PatrolProvince < 0) return false;
        var seat = S.Settlements.FirstOrDefault(t => t.Province == p.PatrolProvince && t.Kind != SettlementKind.Village);
        if (seat == null || !FactionsAtWar(p.Faction, seat.Faction) || Vector2.Distance(p.Pos, seat.Pos) > 30 * Map.Spread) return false;
        var host = S.Parties.Where(q => q.Kind == PartyKind.Lord && !q.Down && q.Faction == p.Faction && Vector2.Distance(q.Pos, seat.Pos) < 30 * Map.Spread).ToList();
        if (host.Sum(Rules.Strength) < Rules.Strength(GarrisonParty(seat)) * 1.6f / Factions.Get(p.Faction).Siege) return false; // a realm's siege appetite (W5)
        foreach (var q in host)
        {
            q.SiegeTarget = seat.Id;
            q.Task = "siege";
            q.ChaseId = -1;
            q.Goal = seat.Pos + new Vector2(rng.Range(-5, 5), rng.Range(-5, 5)) * Map.Spread;
            q.Moving = true;
        }
        if (!seat.Besieged)
        {
            seat.Besieged = true;
            seat.SiegeSince = (float)S.Hours;
            Log(seat.Owner == Player.Id ? $"Your fief {seat.Name} is besieged by the {FactionNames[p.Faction]}!" : $"The {FactionNames[p.Faction]} besiege {seat.Name}.");
        }
        return true;
    }

    /// Hourly: a siege you walk away from is over.
    void SiegeHourly()
    {
        if (Besieging is Settlement s && Vector2.Distance(Player.Pos, s.Pos) > 10) LiftSiege();
    }

    /// Daily: the besieged eat their stores, then starve; lords assault after two days.
    void SiegesDaily()
    {
        BatterDaily(); // engines at the walls (SiegeWorks.cs)
        foreach (var s in S.Settlements.Where(s => s.Besieged))
        {
            var besiegers = S.Parties.Where(p => p.SiegeTarget == s.Id && !p.Down).ToList();
            if (besiegers.Count == 0) { s.Besieged = false; s.SapReadyAt = 0; s.DitchFilled = false; continue; }
            // Encirclement (SE6): a tight ring cuts supplies off; a loose one lets half trickle through.
            s.Supplies -= TightEncirclement(s) ? 1f : 0.5f;
            if (s.Supplies <= 0)
            {
                s.Supplies = 0;
                foreach (var c in s.Garrison) { c.RemoveFit((int)MathF.Ceiling(c.Men * 0.1f), true); c.Prune(); }
                s.Garrison.RemoveAll(c => c.Men + c.Wounded <= 0);
            }
            // Camp sickness in long sieges (past 14 days, SE6).
            if (S.Hours - s.SiegeSince > 14 * 24)
            {
                foreach (var b in besiegers)
                    foreach (var c in b.Companies)
                        if (c.Men > 4 && rng.Chance(0.25f)) c.RemoveFit(1, false);
            }
            int f = besiegers[0] == Player ? Captain.Contract : besiegers[0].Faction;
            if (GarrisonMen(s) == 0 && f >= 0) { Log($"{s.Name}'s garrison is starved out."); if (besiegers.Contains(Player)) AfterAssault(s, true); else Capture(s, f, -1, besiegers[0].CharId); continue; }
            // AI garrison sally when odds favour them and stores run low (SE6).
            if (!besiegers.Contains(Player) && s.Supplies < 12 && GarrisonMen(s) >= besiegers.Sum(p => p.Men) * 0.85f && rng.Chance(0.35f))
            {
                var gar = new List<Party> { GarrisonParty(s) };
                var sr = Rules.AutoResolve(gar, besiegers, rng);
                Apply(sr, gar, besiegers, "");
                if (sr.Winner == 0)
                {
                    foreach (var bp in besiegers) { bp.SiegeTarget = -1; bp.TaskUntil = 0; }
                    s.Besieged = false;
                    Log($"The garrison of {s.Name} sallied and broke the siege!");
                    continue;
                }
            }
            var lords = besiegers.Where(p => p.Kind == PartyKind.Lord).ToList();
            if (lords.Count == 0 || S.Hours - s.SiegeSince < 48 || !rng.Chance(0.5f)) continue;
            var defenders = new List<Party> { GarrisonParty(s) };
            defenders.AddRange(S.Parties.Where(p => p.Kind == PartyKind.Lord && !p.Down && p.Faction == s.Faction && Vector2.Distance(p.Pos, s.Pos) < 8 * Map.Spread));
            var r = Rules.AutoResolve(lords, defenders, rng, wall: WallFactor(s, true, lords.SelectMany(ReadyWorks)));
            Apply(r, lords, defenders, "");
            if (r.Winner == 0) Capture(s, lords[0].Faction, -1, lords[0].CharId);
            else
            {
                foreach (var l in lords) l.SiegeTarget = -1;
                if (!besiegers.Contains(Player)) s.Besieged = false;
                Log($"The assault on {s.Name} is thrown back.");
            }
        }
    }
}
