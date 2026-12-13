using Microsoft.Xna.Framework;

namespace Ironfield;

/// A scripted stand-in captain for headless runs (roadmap F0): it plays the campaign the way a careful player would, by
/// the same public actions the map screen uses, so `--balance` can measure pacing and the self-test can check that a career
/// is reachable. It is not an AI opponent; it only drives your party.
public sealed class Pilot
{
    internal enum Style { Average, Cautious, Aggressive, Mercenary, Noble, Trader, Seeker }
    internal Style Profile { get; init; }
    internal int LotsBought, WorkTaken;
    internal float FightRatio => Profile switch { Style.Cautious or Style.Trader => 1.3f, Style.Aggressive => 0.85f, _ => 1.05f };
    float ThreatRatio => Profile switch { Style.Cautious or Style.Trader => 0.7f, Style.Aggressive => 1.2f, _ => 0.9f };
    float HuntRatio => Profile switch { Style.Cautious => 1.65f, Style.Aggressive => 0.95f, _ => 1.3f };
    readonly Campaign c;
    /// Fights you won and lost, played by the pilot (auto-resolved).
    public int Battles, Won;
    /// Pacing telemetry (F9): men promoted, the day the first tier V man stood in the ranks, and seats taken by assault.
    public int Promotions, FirstT5Day = -1, Taken, RenownForVassalDay = -1;
    /// The day each career stage was first reached (stage name -> day).
    public readonly Dictionary<string, int> StageDay = new();
    float nextThink, nextTalk;
    /// Talk telemetry (LD7): topics raised and how many went its way.
    public int Talks, TalksWon;
    /// Arcana telemetry (docs/archive/ARCANA.md AR0): battles with casters on either side and on the enemy's, vigils kept, rites worked,
    /// and the day each aura tier was first reached (index = tier; -1 = not yet).
    public int MagicBattles, EnemyMagic, Vigils, Rites, LordBattles, LordMagic;
    public readonly int[] AuraDay = { 0, -1, -1, -1, -1, -1 };
    /// Roll telemetry (docs/archive/COMPANY.md C8): sergeants chosen, men mentioned, men pensioned.
    public int Mentioned, Pensioned;
    /// A seeker (AR0) goes after the arcane as a player who wants it would: it rides to a vigil when its aura stands at a
    /// wall and works its circle's rites. Off by default, so the pacing runs and tests play as before.
    public bool Seeker;

    /// The realm the company started in (docs/archive/WORLD.md W5): the pilot takes service there.
    readonly int StartRealm;

    public Pilot(Campaign campaign)
    {
        c = campaign; StageDay[c.Stage] = c.Day;
        StartRealm = Math.Max(0, c.Player.Faction);
        if (c.S.Hours < 1 && c.Captain.Kit.Horse == "courser") c.ChooseRoad("lance"); // the road (P5): a horse keeps the captain alive
    }

    Party Me => c.Player;
    Balance B => Balance.Get();

    /// Advance the campaign by `hours`, playing every decision on the way.
    public void Run(float hours)
    {
        double until = c.S.Hours + hours;
        while (c.S.Hours < until && !c.S.GameOver)
        {
            c.Tick(MathF.Min(1, (float)(until - c.S.Hours)));
            if (c.Encounter != null) Fight();
            if (c.Arrived is Settlement s) { c.Arrived = null; Visit(s); }
            if (c.Report is { Spoil.Length: > 0 }) c.TakeSpoil(); // a beaten chief's gear is free
            if (c.Report != null) Roll();
            c.Report = null;
            c.Beat = null;
            if (c.S.Event is { Id: "aura_vigil" }) Vigils++;
            if (c.S.Event != null) { c.Choose(c.EventOf0()); c.EventOutcome = null; } // the stand-in takes the first choice it can afford
            if (c.Lists is Settlement lists) c.AutoTournament(lists);
            if (c.S.Hours >= nextThink) { Think(); nextThink = (float)c.S.Hours + 2; }
            if (!StageDay.ContainsKey(c.Stage)) StageDay[c.Stage] = c.Day;
            StageDay.TryAdd(Campaign.RankName(c.Rank), c.Day); // pacing targets are ranks; titles differ by realm
            if (RenownForVassalDay < 0 && c.Captain.Renown >= Campaign.VassalRenown) RenownForVassalDay = c.Day;
            if (FirstT5Day < 0 && Me.Companies.Any(co => co.Stacks.Any(st => st.Men > 0 && st.Type.Tier >= 5))) FirstT5Day = c.Day;
            for (int t = 1; t <= c.Captain.AuraTier && t < AuraDay.Length; t++) if (AuraDay[t] < 0) AuraDay[t] = c.Day;
        }
    }

    void Fight()
    {
        var e = c.Encounter!;
        if (c.Meeting(e)) { if (c.CharacterOf(e) is { Kind: "lord" } met) Talk(met); c.Part(); return; } // a friendly meeting, not a fight
        var setup = c.PrepareBattle(e);
        static bool Casts(IEnumerable<Party> side) => side.Any(p => p.Companies.Any(k => Rules.RoleOf(k) == "casters"));
        bool foeCasts = Casts(setup.Side1);
        if (foeCasts || Casts(setup.Side0)) { MagicBattles++; if (foeCasts) EnemyMagic++; }
        if (setup.Side1.Any(p => p.Kind == PartyKind.Lord)) { LordBattles++; if (foeCasts) LordMagic++; }
        float me = setup.Side0.Sum(Rules.Strength), them = setup.Side1.Sum(Rules.Strength) * c.Edge(e); // a den or the night fights for them
        // Auto-resolve swings 15% either way: take anything close to even, and pay off brigands rather than bleed.
        // Retreating again and again bleeds the rearguard dry: after two in a day, stand.
        retreats.RemoveAll(t => t < c.S.Hours - 24);
        if (me >= them * FightRatio || !c.CanRetreat(out _) || (retreats.Count >= 2 && me >= them * 0.7f))
        {
            var r = c.AutoResolveEncounter();
            Battles++;
            if (r.Won) Won++;
            return;
        }
        int price = c.ParleyPrice(e);
        if (price > 0 && price < c.S.Gold * 0.5f && c.Parley()) return;
        c.Retreat();
        retreats.Add((float)c.S.Hours);
        Refuge(e);
    }

    readonly List<float> retreats = new();

    /// Run for the nearest friendly town or castle.
    /// Skips seats under siege or with a strong enemy at the gates, and prefers ones that lie away from the threat.
    void Refuge(Party? threat = null)
    {
        float mine = Rules.Strength(Me);
        bool Safe(Settlement t) => !t.Besieged && !c.S.Parties.Any(p => !p.Down && c.Hostile(Me, p) && Rules.Strength(p) > mine * ThreatRatio && Vector2.Distance(p.Pos, t.Pos) < 25 * c.Map.Spread);
        var seat = c.S.Settlements.Where(t => t.Kind != SettlementKind.Village && !c.Refuses(t) && Safe(t))
            .OrderBy(t => Vector2.Distance(t.Pos, Me.Pos) - (threat != null ? 0.5f * Vector2.Distance(t.Pos, threat.Pos) : 0)).FirstOrDefault();
        if (seat != null) c.GoTo(seat);
    }

    /// What to do on arrival: food, wounded, promotions, recruits, contracts.
    void Visit(Settlement s)
    {
        c.ChooseUsualGifts();
        if (c.Refuses(s)) return;
        if (Me.Food < 10) c.BuyFood(14 - (int)Me.Food);
        if (s.Kind != SettlementKind.Village && c.PrisonerCount > 0) c.SellPrisoners(s);
        if (s.Kind == SettlementKind.Town && c.GoodsCount > 0) c.SellGoods(s);
        foreach (int id in Me.Captives.ToList()) if (c.PartyById(id) is Party lord && s.Kind != SettlementKind.Village) c.RansomLord(lord, s);
        Promote();
        // Recruit while there is room and a reserve of gold for a few weeks' upkeep.
        // Keep trading capital out of recruitment and equipment spending.
        float reserve = Reserve + (Profile == Style.Trader ? 250 : 0);
        int room = Rules.MenLimit(c.Captain) - Me.Men - Me.Wounded;
        float levy = MathF.Max(0.1f, Rules.PerMan(Troops.Get(c.RecruitTroopFor(s)).Cost) * c.RecruitPriceFactor(s));
        if (room > 0 && s.Recruits > 0 && c.S.Gold > reserve) c.RecruitLevies(s, Math.Min(room, (int)((c.S.Gold - reserve) / levy)));
        if (s.Kind == SettlementKind.Town)
        {
            foreach (var m in s.Mercenaries.ToList())
                if (c.S.Gold - c.MercenaryPrice(m) > reserve * 1.5f && m.Men <= room) { c.Hire(s, m); room -= m.Men; }
            // Only work it can win: brigands or a lord clearly weaker than the company, not too far away.
            if (Profile != Style.Trader && c.Captain.Contract >= 0 && c.Captain.Contract == s.Faction && c.S.Contracts.Count < 2)
                foreach (var o in c.Offers(s).Where(o => o.Kind == "clear" && c.PartyById(o.Target) is Party t
                             && Rules.Strength(t) * (Profile == Style.Mercenary ? 1.15f : 1.5f) < Rules.Strength(Me) && Vector2.Distance(t.Pos, Me.Pos) < 150 * c.Map.Spread).Take(1).ToList())
                  {
                      int before = c.S.Contracts.Count;
                      c.Accept(s, o);
                      if (c.S.Contracts.Count > before) WorkTaken++;
                  }
        }
        if (Me.Wounded > Me.Men / 3 && s.Kind != SettlementKind.Village) c.Rest(24);
        if (Profile != Style.Trader) Kit(s);
        // A chapter house whose order knows us: take its trial (fought out of sight, as the lists are).
        if (c.ChapterAt(s) is OrderState chapter && c.CannotSeekTrial(chapter.Id) == null) c.AutoTrial(chapter.Id);
        visited[s.Id] = (float)c.S.Hours;
    }

    /// The captain's own kit (P1): the armour and horse that do the most for the money, with plenty of gold to spare;
    /// wear the best piece owned in each slot (spoils included). Weapons stay as they are: the pilot does not fight by hand.
    void Kit(Settlement s)
    {
        foreach (var g in c.ArmourerStock(s).Where(g => g.Slot is "body" or "helm" or "horse").OrderByDescending(g => g.Cost))
            if (c.CannotBuy(g) == null && c.S.Gold - Campaign.PriceOf(g, ItemQuality.Plain) > Reserve * 3 && Worth(g) > Worth(Gear.Get(Worn(g.Slot)))) c.BuyGear(g);
        foreach (var slot in new[] { "body", "helm", "horse" })
            if (Gear.InSlot(slot).Where(g => c.Owns(g.Id) && c.CannotUse(g) == null).MaxBy(Worth) is GearDef best && best.Id != Worn(slot)) c.Equip(best.Id);
        // Sell surplus unworn looted gear in towns/castles so baggage stays light.
        if (s.Kind is SettlementKind.Town or SettlementKind.Castle)
            foreach (var spare in c.Captain.Baggage.Where(i => !Campaign.IsWorn(c.Captain, i) && i.Name == "").ToList())
                c.SellGearAt(s, spare);
    }

    string Worn(string slot) => slot switch { "body" => c.Captain.Kit.Body, "helm" => c.Captain.Kit.Helm, _ => c.Captain.Kit.Horse };
    static float Worth(GearDef g) => g.Slot == "horse" ? (g.Mount == "" ? 0 : Troops.Mount(g.Mount).Hp) : g.Armor;

    /// When the pilot last did its business in each settlement, so it does not camp in one.
    readonly Dictionary<int, float> visited = new();
    bool Fresh(Settlement s) => !visited.TryGetValue(s.Id, out float at) || c.S.Hours - at > 48;

    /// Gold kept back: a month of what upkeep costs after contract pay and the liege's retainer, plus a margin.
    float Reserve => MathF.Max(0, Me.Companies.Sum(Rules.Upkeep) * (1 - c.ContractPayRate) - c.Retainer)
        * (Profile switch { Style.Cautious => 6, Style.Aggressive => 2, _ => 4 }) + 60;

    /// Promotions the purse can pay for while keeping a reserve for upkeep.
    IEnumerable<(CompanyRecord Company, TroopStack Stack, string To)> Affordable() =>
        c.PromotionChoices().Where(p => c.PromotableAnywhere(p.Company, p.Stack, p.To, c.S.Gold - Reserve, out _) > 0);

    /// Spend ready promotions, keeping a reserve for upkeep.
    void Promote()
    {
        foreach (var (co, st, to) in Affordable().ToList())
        {
            if (!co.Stacks.Contains(st)) continue;
            int n = c.Promotable(Me, co, st, to, st.Ready, c.S.Gold - Reserve, out _, out _);
            if (n > 0 && c.Promote(co, st, to, n) == null) Promotions += n;
        }
    }

    /// Take every perk the skills have opened, on the branch in order (the stand-in captain has no favourites).
    void TakePerks()
    {
        foreach (var sk in Skills.All)
            foreach (var pk in sk.Perks)
                if (Skills.Picks(c.Captain, sk.Id) > 0 && !c.Has(pk.Id)) c.TakePerk(pk.Id);
        // A rank's free choice (P5) goes to the first perk anywhere that is open to it.
        foreach (var sk in Skills.All)
            foreach (var pk in sk.Perks)
                if (c.Captain.FreePerks > 0 && Skills.Locked(c.Captain, sk, pk) == null) c.TakePerk(pk.Id);
    }

    /// The roll (C4) as a careful player keeps it: post notables to companies, mention the
    /// day's best man, and send home the old and the thrice-wounded when the purse can spare it.
    void Roll()
    {
        foreach (var m in c.Notables.Where(m => c.PostOf(m) == null).ToList())
            if (Me.Companies.FirstOrDefault(k => k.Notable == 0) is CompanyRecord free) c.PostNotable(free, m.Id);
        var men = c.S.MentionPool.Select(c.LivingMan).OfType<Soldier>().OrderByDescending(m => m.Kills).ThenByDescending(m => m.Battles);
        // Only from a full purse: early crowns go to men (a careful player mentions and pensions once the company is paid for).
        if (men.FirstOrDefault() is Soldier hero && c.S.Gold - B.MentionPurse > Reserve * 3 && c.Mention(hero) == null) Mentioned++;
        foreach (var m in Me.Companies.SelectMany(k => k.Roll).ToList())
            if (c.S.Gold - B.PensionCost > Reserve * 3 && c.CannotPension(m) == null && c.Pension(m) == null) Pensioned++;
    }

    void Think()
    {
        TakePerks();
        Roll();
        Promote(); // men up to tier III rise in camp (docs/archive/HOLDS.md HD1); the rest wait for a town
        if (c.S.Hours >= nextTalk && c.S.Parties.Where(p => p.Kind == PartyKind.Lord && !p.Down && !c.Hostile(Me, p) && Vector2.Distance(p.Pos, Me.Pos) <= Campaign.TalkReach)
                .Select(c.CharacterOf).FirstOrDefault(l => l != null && c.CannotTalk(l) == null) is Character talkTo)
        { Talk(talkTo); nextTalk = (float)c.S.Hours + (Profile == Style.Noble ? 1 : 5) * 24; }
        if (c.Captain.Contract < 0) c.SignContract(c.S.Factions.Count > 0 ? StartRealm : -1);
        if (Profile is not (Style.Mercenary or Style.Trader) && c.CanSwearFealty(out _)) c.SwearFealty(); // the career (F5): kneel as soon as the liege will have us
        if (c.CannotSeekTitle() == null) c.SeekTitle();
        float mine = Rules.Strength(Me);
        // Danger first: a hostile party our size or bigger close by sends us behind walls.
        bool danger = c.S.Parties.Any(p => p != Me && !p.Down && c.Hostile(Me, p) && Rules.Strength(p) > mine * ThreatRatio && Vector2.Distance(p.Pos, Me.Pos) < 30 * c.Map.Spread);
        if (danger && c.S.GoalSite >= 0) shunned[c.S.GoalSite] = (float)c.S.Hours + 5 * 24; // danger near a vigil: try another site
        if (danger) { var near = c.S.Parties.Where(p => p != Me && !p.Down && c.Hostile(Me, p)).OrderBy(p => Vector2.Distance(p.Pos, Me.Pos)).First(); Refuge(near); return; }
        if (Me.Moving && Me.ChaseId >= 0 && c.PartyById(Me.ChaseId) is Party q && Rules.Strength(q) * (Profile == Style.Average || Profile == Style.Seeker ? 1.1f : FightRatio) < mine) return;
        if (Profile is not (Style.Mercenary or Style.Trader) && Siege(mine)) return;
        // The marshal's summons (F7): ride to the host.
        if (c.S.Summons is Summons sm && Me.GoalSettlement != sm.Seat) { var seat = c.SettlementById(sm.Seat); if (!c.Refuses(seat)) c.GoTo(seat); else c.MoveTo(seat.Pos + new Vector2(12, 0)); return; }
        var friendlyTowns = c.S.Settlements.Where(t => t.Kind == SettlementKind.Town && !c.Refuses(t)).ToList();
        Settlement Nearest(IEnumerable<Settlement> list) => list.OrderBy(t => Vector2.Distance(t.Pos, Me.Pos)).First();
        // Business where we stand (we may have stopped here without "arriving").
        if (c.SettlementAt(Me.Pos) is Settlement here && !c.Refuses(here) && Fresh(here)) Visit(here);
        // Running low on food: buy where we stand, else ride to the nearest friendly settlement of any kind.
        if (Me.Food < 5 && c.SettlementAt(Me.Pos) is Settlement shop && !c.Refuses(shop)) c.BuyFood(14 - (int)Me.Food);
        if (Me.Food < 5 && c.S.Settlements.Where(t => !c.Refuses(t)).OrderBy(t => Vector2.Distance(t.Pos, Me.Pos)).FirstOrDefault() is Settlement larder
            && c.SettlementAt(Me.Pos) != larder)
        { if (Me.GoalSettlement != larder.Id) { visited.Remove(larder.Id); c.GoTo(larder); } return; }
        // Badly hurt or holding promotions it can pay for that only a town allows: go to a town.
        bool hurt = Me.Wounded > Me.Men / 2;
        if ((hurt || Affordable().Any(a => !c.CanTrainHere(Me, a.To)) || c.PrisonerCount > 20) && friendlyTowns.Count > 0)
        {
            var t = Nearest(friendlyTowns);
            if (c.SettlementAt(Me.Pos) == t) { if (hurt) c.Rest(12); else visited.Remove(t.Id); }
            else if (!Me.Moving || Me.GoalSettlement != t.Id) { c.GoTo(t); return; }
            if (hurt) return;
        }
        if (Seeker && Arcane()) return;
        if (Me.Moving && Me.ChaseId < 0) return;
        if (Profile == Style.Trader && Trade(friendlyTowns)) return;
        // Room for men and money for them: the nearest settlement with recruits (villages, and towns and castles raise levies too).
        int room = Rules.MenLimit(c.Captain) - Me.Men - Me.Wounded;
        float reserve = Reserve;
        if (room >= 6 && c.S.Gold > reserve + 30)
        {
            var v = c.S.Settlements.Where(s => s.Recruits >= 3 * B.ArmyScale && !c.Refuses(s) && Fresh(s))
                .OrderBy(s => Vector2.Distance(s.Pos, Me.Pos)).FirstOrDefault();
            if (v != null && Vector2.Distance(v.Pos, Me.Pos) < 150 * c.Map.Spread) { c.GoTo(v); return; }
        }
        // A contract target we outmatch, then any hostile party we clearly outmatch.
        var targets = S(c.S.Contracts.Where(k => k.Kind is "clear" or "hunt").Select(k => c.PartyById(k.Target)))
            .Concat(c.S.Parties.Where(p => Vector2.Distance(p.Pos, Me.Pos) < B.Vision * 3 * c.Map.Spread)) // a player rides out after work
            .Where(p => p != Me && !p.Down && c.Hostile(Me, p) && Rules.Strength(p) * c.Edge(p) * HuntRatio < mine);
        var prey = Profile == Style.Mercenary
            ? targets.OrderByDescending(p => c.S.Contracts.Any(k => k.Target == p.Id)).ThenBy(p => Vector2.Distance(p.Pos, Me.Pos)).FirstOrDefault()
            : targets.OrderBy(p => Vector2.Distance(p.Pos, Me.Pos)).FirstOrDefault();
        if (prey != null) { c.Chase(prey); return; }
        // Otherwise ride to a friendly settlement in reach and look for work there.
        var next = c.S.Settlements.Where(s => s.Kind != SettlementKind.Village && !c.Refuses(s) && Vector2.Distance(s.Pos, Me.Pos) > 10 * c.Map.Spread)
            .OrderBy(s => Vector2.Distance(s.Pos, Me.Pos) + c.Rand(80) * c.Map.Spread).FirstOrDefault();
        if (next != null) c.GoTo(next);
    }

    // Buy one profitable cargo at the current market. Actual sale prices can change during travel.
    bool Trade(List<Settlement> towns)
    {
        var here = c.SettlementAt(Me.Pos);
        var stops = towns.Where(t => t != here && !t.Besieged && Fresh(t))
            .OrderBy(t => Vector2.DistanceSquared(t.Pos, Me.Pos)).ToList();
        if (stops.Count == 0) return false;
        Settlement destination = stops[0];
        if (here is { Kind: SettlementKind.Town } && !c.Refuses(here) && c.GoodsCount == 0)
        {
            int budget = (int)MathF.Max(0, (c.S.Gold - 30) * 0.6f);
            string cargo = "";
            int count = 0, best = 0;
            foreach (var (kind, stock) in c.MarketGoodsStock(here))
            {
                var goods = Campaign.GoodsOf(kind);
                int price = c.GoodsBuyPrice(goods, here);
                if (price <= 0) continue;
                int lots = Math.Min(stock, budget / price);
                foreach (var town in stops)
                {
                    int gain = lots * (c.GoodsPrice(goods, town) - price);
                    if (gain <= best) continue;
                    best = gain; cargo = kind; count = lots; destination = town;
                }
            }
            if (count > 0 && c.BuyGoods(here, cargo, count) == null) LotsBought += count;
        }
        c.GoTo(destination);
        return true;
    }

    /// The seeker's errands (AR0): at a wall it can break by a vigil, ride to the nearest site that holds one (the vigil comes
    /// as an event on arrival, and the stand-in keeps it); with a circle, bless the company in town now and then and have a
    /// cracked core mended. True while riding to a vigil.
    bool Arcane()
    {
        var cap = c.Captain;
        if (c.HasCircle && c.SettlementAt(Me.Pos) is Settlement town && town.Kind == SettlementKind.Town && c.S.Gold > Reserve + 120)
        {
            if (cap.Wounds.Contains("core") && c.Rite("mend_core") == null) Rites++;
            else if (c.S.Hours >= nextRite && c.Rite("bless") == null) { Rites++; nextRite = (float)c.S.Hours + 7 * 24; }
        }
        if (!cap.AuraWall || cap.AuraTier >= Campaign.VigilBreaksBelow || cap.Wounds.Contains("core")) return false;
        if (c.S.GoalSite >= 0 && Me.Moving) return true;
        var site = c.Sites.Where(x => Campaign.VigilSites.Contains(x.Kind) && c.SiteReady(x) && shunned.GetValueOrDefault(x.Id) <= c.S.Hours && Vector2.Distance(x.Pos, Me.Pos) < 200 * c.Map.Spread)
            .OrderBy(x => Vector2.Distance(x.Pos, Me.Pos)).FirstOrDefault();
        if (site == null) return false;
        c.GoTo(site);
        return true;
    }
    float nextRite;
    /// Sites the seeker fled from on the way, until when.
    readonly Dictionary<int, float> shunned = new();

    /// Sieges (F9, so the stand-in can earn fiefs and rank): once sworn, take a weakly held enemy seat in reach: besiege, wait for
    /// the ladders, then storm it on paper. Returns true while busy with a siege.
    bool Siege(float mine)
    {
        if (c.Besieging is Settlement b)
        {
            if (c.LaddersIn(b) > 0) return true;
            float odds = mine / MathF.Max(1, Rules.Strength(c.GarrisonParty(b)) * 1.4f);
            if (odds >= 1.1f) { var r = c.AutoResolveAssault(b); Battles++; if (r.Won) { Won++; Taken++; } }
            else c.LiftSiege();
            return true;
        }
        if (c.Rank < Rank.SwornSword || Me.Men < 40 * B.ArmyScale || Me.Wounded > Me.Men / 4 || Me.Food < 6) return false;
        var target = c.S.Settlements.Where(s => s.Kind != SettlementKind.Village && c.CanBesiege(s, out _) && Vector2.Distance(s.Pos, Me.Pos) < 140 * c.Map.Spread
                && mine > Rules.Strength(c.GarrisonParty(s)) * 2.2f
                && !c.S.Parties.Any(p => !p.Down && p.Kind == PartyKind.Lord && c.Hostile(Me, p) && Rules.Strength(p) > mine * 0.6f && Vector2.Distance(p.Pos, s.Pos) < 50 * c.Map.Spread))
            .OrderBy(s => Vector2.Distance(s.Pos, Me.Pos)).FirstOrDefault();
        if (target == null) return false;
        if (Vector2.Distance(target.Pos, Me.Pos) > 6) { c.MoveTo(target.Pos + Vector2.Normalize(Me.Pos - target.Pos + new Vector2(0.01f, 0)) * 4); return true; }
        c.Besiege(target);
        return true;
    }

    /// A word with a lord (LD7): the news, work when it has little, a gift to a lord of its own realm when it is rich, and a
    /// request that he back it in council once it is sworn.
    void Talk(Character lord)
    {
        void Ask(string topic, params string[] args)
        {
            if (c.CannotAsk(lord, topic) != null || !c.TopicsFor(lord).Any(t => t.Id == topic)) return;
            Talks++;
            if (c.Say(lord, topic, args).Ok) TalksWon++;
        }
        Ask("news");
        if (Profile != Style.Trader && c.S.Contracts.Count < 2) Ask("work");
        if (Profile != Style.Trader && c.S.Gold > Reserve + (Profile == Style.Noble ? 200 : 500) && lord.Faction == c.Captain.Contract) Ask("gift");
        if (c.Captain.Fealty && lord.Faction == c.Captain.Contract && c.Odds(lord, "council") > 0.5f) Ask("council", "honour");
    }

    static IEnumerable<Party> S(IEnumerable<Party?> list) => list.Where(p => p != null)!;
}
