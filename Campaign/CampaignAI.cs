using Microsoft.Xna.Framework;

namespace Ironfield;

/// Campaign: AI parties and realms (spawning lords and bandits, LordThink, BanditThink, refits, FactionAI).
public partial class Campaign
{
    // ---------- AI ----------

    /// How much of a company's full strength a garrison keeps when a new lord draws from it.
    const float HoldingShare = 0.4f;

    int SpareMen(CompanyRecord g) => Math.Max(0, g.Men - (int)(Rules.CapOf(g.Troop, Rules.RoleOf(g)) * HoldingShare));

    /// A lord of `faction` takes the field. At the world's start he comes with his army; one raised later (`fromGarrison`)
    /// takes only what a town or castle can spare and recruits the rest (docs/pre-demo/SUPERNATURAL.md). False if none can.
    bool SpawnLord(int faction, bool fromGarrison = false)
    {
        var towns = S.Settlements.Where(t => t.Faction == faction && t.Kind != SettlementKind.Village).ToList();
        if (towns.Count == 0) return false;
        if (fromGarrison)
        {
            towns = towns.Where(t => !t.Besieged && t.Garrison.Sum(SpareMen) >= Scaled(8)).OrderByDescending(t => t.Garrison.Sum(SpareMen)).Take(1).ToList();
            if (towns.Count == 0) return false;
        }
        var home = rng.Pick(towns);
        var n = Names.Get();
        var lord = new Party
        {
            Id = S.NextId++, Kind = PartyKind.Lord, Faction = faction, HomeId = home.Id, Pos = home.Pos + new Vector2(rng.Range(-4, 4), rng.Range(-4, 4)),
            Gold = 400, Tier = 1 + rng.Next(2),
        };
        MakeLord(lord);
        lord.Goal = lord.Pos;
        if (fromGarrison) MarchOut(lord, home);
        else
        {
            int tier = Math.Clamp(1 + rng.Next(2) + Day / 30, 1, Troops.MaxTier);
            foreach (var role in new[] { "infantry", "archers", rng.Next(2) == 0 ? "spears" : "horse" })
            {
                int t = Math.Clamp(tier + rng.Next(-1, 1), 1, Troops.MaxTier);
                string troop = Armies.LineTroop(role, t, faction);
                // Common levy/line companies stay common; noble retinues ride in their own company (NOBILITY.md N4).
                for (int lower = t; Troops.Get(troop).Noble && lower > 1;) troop = Armies.LineTroop(role, --lower, faction);
                string actualRole = Rules.TroopRole(troop);
                lord.Companies.Add(NewCompany(troop, actualRole, (int)(Rules.CapOf(troop, actualRole) * rng.Range(0.7f, 1f)), 0, home));
            }
            // High-tier lords bring a dedicated noble household retinue alongside their common levies (N4).
            if (tier >= 4)
            {
                string nRole = rng.Next(2) == 0 ? "horse" : "infantry";
                if (CharacterOf(lord) is Character house) nRole = Gear.Get(SheetOf(house).Horse).Mount != "" && Troops.Get(SheetOf(house).Household).Class == UnitClass.Cavalry ? "horse" : "infantry"; // his own taste (the dice above stay thrown)
                string noble = Armies.LineTroop(nRole, tier, faction);
                if (!Troops.Get(noble).Noble)
                {
                    noble = NobleTroop(Factions.CultureOf(faction), nRole == "horse");
                    // A realm whose own lines hold no knights (Brevon) sends them further up the noble line, a tier under the lord's.
                    if (!Troops.Get(Armies.LineTroop(nRole, Troops.MaxTier, faction)).Noble) noble = UpNobleLine(noble, tier - 1);
                }
                string actualNobleRole = Rules.TroopRole(noble);
                lord.Companies.Add(NewCompany(noble, actualNobleRole, Math.Max(Scaled(3), (int)(Rules.CapOf(noble, actualNobleRole) * 0.45f)), 0, home));
            }
            // About one lord in three rides with a circle (docs/pre-demo/SUPERNATURAL.md), as his realm's arcana says; only a
            // great lord's is a full one. No dice, so the campaign's draws stay as they were.
            if (KeepsCircle(lord))
            {
                string mage = tier >= 3 ? Armies.MageTroop(Factions.CultureOf(faction), tier - 1) : Factions.MageRoot(Factions.CultureOf(faction));
                lord.Companies.Add(NewCompany(mage, "casters", Math.Max(2, (int)(Rules.CapOf(mage, "casters") * (tier >= 5 ? 0.8f : 0.35f))), 0, home));
                NameCourtMage(lord, lord.Companies[^1]); // a named court mage leads it (CourtMages.cs)
            }
        }
        S.Parties.Add(lord);
        return true;
    }

    /// A new lord's first men: each garrison company's spare, with the practice they had.
    void MarchOut(Party lord, Settlement home)
    {
        foreach (var g in home.Garrison.Where(g => SpareMen(g) > 0).ToList())
        {
            var st = g.Stacks.OrderByDescending(x => x.Men).First();
            int n = Math.Min(SpareMen(g), st.Men);
            float xp = st.Xp / st.Men;
            st.Take(n);
            lord.Companies.Add(NewCompany(st.Troop, Rules.RoleOf(g), n, xp, home));
        }
        lord.Tier = Math.Clamp((int)MathF.Round((float)lord.Companies.Average(c => c.Type.Tier)), 1, Troops.MaxTier);
    }

    /// A band name no band on the map carries now, if one is left (S1).
    string BandName()
    {
        var all = Names.Get().Bandits;
        var free = all.Where(b => !S.Parties.Any(p => !p.Down && p.Name == b)).ToList();
        return rng.Pick(free.Count > 0 ? free : all);
    }

    /// Bands within this reach of the player count as his (BanditNearRange sights), and a band raised near him comes up
    /// at a village out of his sight but inside this reach, so it walks in rather than popping up beside him.
    float BanditReach => PlayerSight * B.BanditNearRange;
    internal int BanditsNearPlayer
    {
        get
        {
            float reach2 = BanditReach * BanditReach;
            var playerPos = Player.Pos;
            int count = 0;
            var parties = S.Parties;
            for (int i = 0; i < parties.Count; i++)
            {
                var p = parties[i];
                if (p.Kind == PartyKind.Bandit && !p.Down && Vector2.DistanceSquared(p.Pos, playerPos) < reach2) count++;
            }
            return count;
        }
    }

    /// A village to raise a band at: anywhere, or (near) one just past the player's sight, else the nearest past it.
    Settlement BanditVillage(bool near)
    {
        var villages = S.Settlements.Where(v => v.Kind == SettlementKind.Village).ToList();
        if (!near) return rng.Pick(villages);
        var out_ = villages.Where(v => Vector2.Distance(v.Pos, Player.Pos) >= PlayerSight).ToList();
        var ring = out_.Where(v => Vector2.Distance(v.Pos, Player.Pos) < BanditReach).ToList();
        if (ring.Count > 0) return rng.Pick(ring);
        return out_.Count > 0 ? out_.MinBy(v => Vector2.Distance(v.Pos, Player.Pos))! : rng.Pick(villages);
    }

    void OfferCircle(Settlement t)
    {
        string mage = Day >= 60 ? Armies.MageTroop(t.Culture, TideAt(t.Pos).Strength >= 3 && Day >= 120 ? 5 : 4) : Factions.MageRoot(t.Culture);
        var m = NewCompany(mage, "casters", (int)(Rules.CapOf(mage, "casters") * 0.8f), 0);
        m.Name = Day >= 60 ? $"The {t.Name} {Troops.Get(mage).Name}" : $"{Troops.Get(mage).Name} of {t.Name}";
        t.Mercenaries.Add(m);
    }

    internal void RefreshMercenaries(Settlement t)
    {
        t.Mercenaries.Clear();
        int offers = (Map.Designed ? 2 : 1) + rng.Next(2); // the drawn world has few towns (HD4): each has more bands for hire
        for (int i = 0; i < offers; i++)
        {
            string role = rng.Pick(new[] { "infantry", "archers", "spears", "horse" });
            int tier = Math.Clamp(2 + Day / 40 + (rng.Chance(0.35f) ? 1 : 0), 2, 6);
            // Sellswords come from every realm: a foreign company is the other way to field a culture's elite lines (4.2).
            int from = rng.Chance(0.5f) ? t.Faction : rng.Next(S.Factions.Count);
            if (i == 0 && Factions.Culture(Factions.PeopleOf(t.Culture))?.Hires.Length > 0) (role, from) = ("archers", t.Faction); // no bows of their own: their towns always have some for hire
            string troop = Armies.LineTroop(role, tier, from);
            for (int lower = tier; Troops.Get(troop).Noble && lower > 1;) troop = Armies.LineTroop(role, --lower, from); // sellswords are commoners: nobles serve their own lords (docs/pre-demo/NOBILITY.md N2)
            if (Troops.Get(troop).Noble) troop = Armies.LineTroop(role = "infantry", tier, from); // a people whose riders are all noble hires out foot instead
            var m = NewCompany(troop, role, (int)(Rules.CapOf(troop, role) * rng.Range(0.6f, 0.9f)), 0);
            m.Culture = Factions.CultureOf(from);
            m.Stacks[0].AddXp(rng.Range(0, Math.Max(1, m.Type.UpgradeXp) * 0.5f) * m.Men);
            m.Name = Rules.CompanyName(rng, role);
            t.Mercenaries.Add(m);
        }
        // Mages are rare: a town with a chapel, or a shrine or hermit near it, has a circle to hire one week in three (its own
        // week, no dice); Acolytes at first, from day 60 its culture's mages (E1).
        // Where a well reaches (docs/archive/ARCANA.md AR2), or at a chapel; a strong tide brings a seasoned circle later on.
        int tide = TideAt(t.Pos).Strength;
        if ((Level(t, "chapel") > 0 || tide > 0) && (t.Id + Day / 7) % 3 == 0) OfferCircle(t);
        // Now and then a few ogres sell their clubs (docs/archive/CREATURES.md phase 4): costly, and the only big beasts for hire.
        if (rng.Chance(B.OgreOfferChance))
        {
            var o = NewCompany("ogre", Rules.TroopRole("ogre"), Scaled(B.OgreMen), 0);
            o.Name = "Ogre Sellswords";
            t.Mercenaries.Add(o);
        }
    }

    const float VisibleCell = 48f;
    readonly Dictionary<long, List<(int Order, Party Party)>> visibleCells = new(512);
    readonly List<List<(int Order, Party Party)>> visiblePool = new(256);
    bool visibleGridReady;
    int visibleGridCount;

    void BuildVisibleGrid()
    {
        visibleCells.Clear();
        int used = 0;
        var parties = S.Parties;
        for (int i = 0; i < parties.Count; i++)
        {
            var q = parties[i];
            int gx = (int)MathF.Floor(q.Pos.X / VisibleCell), gy = (int)MathF.Floor(q.Pos.Y / VisibleCell);
            long key = ((long)gx << 32) | (uint)gy;
            if (!visibleCells.TryGetValue(key, out var bucket))
            {
                if (used < visiblePool.Count) { bucket = visiblePool[used++]; bucket.Clear(); }
                else { bucket = new List<(int, Party)>(4); visiblePool.Add(bucket); used++; }
                visibleCells[key] = bucket;
            }
            bucket.Add((i, q));
        }
        visibleGridCount = parties.Count;
        visibleGridReady = true;
    }

    IEnumerable<Party> Visible(Party p, float range)
    {
        float r2 = range * range;
        if (!visibleGridReady || S.Parties.Count != visibleGridCount)
        {
            var fallback = new List<Party>();
            var parties = S.Parties;
            for (int i = 0; i < parties.Count; i++)
            {
                var q = parties[i];
                if (q != p && !q.Down && Vector2.DistanceSquared(p.Pos, q.Pos) < r2) fallback.Add(q);
            }
            return fallback;
        }
        var found = new List<(int Order, Party Party)>();
        int x0 = (int)MathF.Floor((p.Pos.X - range) / VisibleCell), x1 = (int)MathF.Floor((p.Pos.X + range) / VisibleCell);
        int y0 = (int)MathF.Floor((p.Pos.Y - range) / VisibleCell), y1 = (int)MathF.Floor((p.Pos.Y + range) / VisibleCell);
        for (int gx = x0; gx <= x1; gx++)
            for (int gy = y0; gy <= y1; gy++)
            {
                if (!visibleCells.TryGetValue(((long)gx << 32) | (uint)gy, out var bucket)) continue;
                for (int i = 0; i < bucket.Count; i++)
                {
                    var entry = bucket[i];
                    var q = entry.Party;
                    if (q != p && !q.Down && Vector2.DistanceSquared(p.Pos, q.Pos) < r2) found.Add(entry);
                }
            }
        if (found.Count > 1) found.Sort((a, b) => a.Order.CompareTo(b.Order));
        var result = new List<Party>(found.Count);
        for (int i = 0; i < found.Count; i++) result.Add(found[i].Party);
        return result;
    }

    /// Lords of a realm whose temper sends them after monsters first (docs/archive/WORLD.md W5).
    /// A knight order's armies hunt what their order hunts: monsters and the dead (docs/archive/KNIGHT_ORDERS.md 4.4).
    bool MonsterHunter(Party p) => p.Faction >= 0 && Factions.Get(p.Faction).Hunts == "monsters" || OrderOf(p)?.Hunts is "monsters" or "undead";

    internal void LordThink(Party p)
    {
        var home = SettlementById(p.HomeId);
        float me = Rules.Strength(p), side = p.ArmyId >= 0 ? SideStrength(p) : me; // an army's lord stands with the lords beside him
        var hostiles = Visible(p, B.Vision).Where(q => Hostile(p, q) && !Spared(q)).ToList();
        // Traits drive the odds a lord takes (3.1): the Reckless stand against worse, the Cautious run sooner and hunt only easy prey.
        var who = CharacterOf(p);
        float runAt = who?.Traits.Contains("Reckless") == true ? 1.7f : who?.Traits.Contains("Cautious") == true ? 1.1f : 1.3f;
        float preyAt = who?.Traits.Contains("Reckless") == true ? 1.25f : who?.Traits.Contains("Cautious") == true ? 0.75f : 1f;
        var threat = hostiles.Where(q => !q.Lair && (Rules.HasBeasts(q) ? Rules.Outweighs(q, p) > runAt : Rules.Strength(q) > side * runAt) && Vector2.Distance(q.Pos, p.Pos) < 25) // beasts weighed as a fight weighs them (Rules.MightAgainst)
            .OrderBy(q => Vector2.Distance(q.Pos, p.Pos)).FirstOrDefault();
        // Go home to refit when the company is thin, or to spend an upgrade it can already pay for. Refit buys what the
        // purse allows and the faction treasury covers the rest, so a lord who has lost men goes home even when it is poor.
        bool needsRefit = p.Men < Scaled(45) || p.Companies.Count < 3
            || p.Companies.Sum(c => c.Ready) >= Scaled(6) && p.Gold >= 150;
        if (threat != null)
        {
            if (p.SiegeTarget >= 0) LogAll($"{p.Name} abandons the siege of {SettlementById(p.SiegeTarget).Name}.");
            p.SiegeTarget = -1;
            p.Task = "flee"; p.ChaseId = -1; p.Goal = home.Pos; p.Moving = true; p.TaskUntil = (float)S.Hours + 3;
        }
        else if (p.ArmyId >= 0 && ArmyThink(p, p.Men < Scaled(30) || p.Companies.Count == 0, hostiles)) { } // only a badly thinned lord leaves for home // riding in an army comes before anything of his own
        else if (!needsRefit && OrderMarches(p)) { } // a crusade, or riding with you as its grand master (K6)
        else if (p.KnightOrder != "" && S.Hours < OrderHoldDays * 24)
        {
            p.Task = "hall"; p.ChaseId = -1; p.Goal = home.Pos; p.Moving = Vector2.Distance(p.Pos, home.Pos) > 4; p.TaskUntil = (float)S.Hours + 8;
        }
        else if (p.SiegeTarget >= 0)
        {
            p.Task = "siege"; p.ChaseId = -1; p.Moving = false; p.TaskUntil = (float)S.Hours + 4;
        }
        else if (p.Order == "follow" && IsVassal(p) && p.Men >= Scaled(15) && Vector2.Distance(p.Pos, Player.Pos) > 6) // follows unless nearly broken
        {
            p.Task = "follow"; p.ChaseId = -1; p.Goal = Player.Pos + new Vector2(-3, 3); p.Moving = true; p.TaskUntil = (float)S.Hours + 1;
        }
        else if (p.RideUntil > S.Hours && !p.Captive) // a favour: he rides with you (Favours.cs)
        {
            p.Task = "follow"; p.ChaseId = -1; p.TaskUntil = (float)S.Hours + 1;
            p.Goal = Player.Pos + new Vector2(-3, 3); p.Moving = Vector2.Distance(p.Pos, Player.Pos) > 6;
        }
        else if (!needsRefit && S.Skirmishes.FirstOrDefault(sk => sk.SideA.Concat(sk.SideB).Any(id => PartyById(id) is Party ally && !Hostile(p, ally) && ally.Kind == PartyKind.Lord)
            && Vector2.Distance(sk.Pos, p.Pos) < B.Vision * Map.Spread) is MapSkirmish joinSk)
        {
            p.Task = "reinforce"; p.ChaseId = -1; p.Goal = joinSk.Pos; p.Moving = true; p.TaskUntil = (float)S.Hours + 2;
        }
        else if (!needsRefit && TryBesiege(p)) { }
        else if (needsRefit || p.Task == "refit")
        {
            p.Task = "refit"; p.ChaseId = -1; p.Goal = home.Pos; p.Moving = true;
            if (Vector2.Distance(p.Pos, home.Pos) < 2 * Map.Spread) { Refit(p, home); p.Task = "rest"; p.TaskUntil = (float)S.Hours + 12; }
        }
        // A holdout is dug in: a lord goes after one only when its raiders have plundered his realm, and he is clearly the stronger.
        // A realm that hunts monsters (the Order, W5) digs out any holdout it outweighs and goes after beasts before men.
        // What a free lord hunts comes in order: beasts first for a realm that hunts them, then enemy lords, then rabble. At war he
        // leaves rabble alone unless it is on his own realm's land (or has plundered it).
        else if (hostiles.Where(q => !Rabble(q) || !AtWarWithAnyone(p.Faction) || q.HuntedBy == p.Faction || MonsterHunter(p) || Map.ProvinceAt(q.Pos).Faction == p.Faction)
                     // Monsters are left to others until they have done a realm real harm (docs/pre-demo/SUPERNATURAL.md).
                     .Where(q => q.Kind != PartyKind.Monster || q.HuntedBy == p.Faction && Hunted(q) || MonsterHunter(p))
                     .Where(q => !Rabble(q) || q.HuntedBy == p.Faction || Vector2.Distance(q.Pos, p.Pos) < 28) // lords clear nearby rabble on patrol rather than chasing bands across the province
                     .Where(q => !KingRising(q))
                     .Where(q => !q.Lair || (q.HuntedBy == p.Faction && Hunted(q) || MonsterHunter(p)) && Rules.Strength(q) * B.HoldoutDefence * 1.2f < me * preyAt)
                     .Where(q => (Rules.HasBeasts(q) ? Rules.Outweighs(q, p) * 1.5f * me : Rules.Strength(q) * (q.Breed is "troll" or "undead" or "wyvern" ? 2 : 1)) < me * preyAt * (p.PatrolProvince >= 0 && S.Provinces[p.PatrolProvince].Faction != p.Faction ? 1.3f : 1f)) // great beasts only when clearly outweighed as a fight weighs them; the dead with twice their weight
                     .OrderBy(q => Revenge(p, q) ? -1 : MonsterHunter(p) && q.Kind == PartyKind.Monster ? 0 : Rabble(q) ? 2 : 1).ThenBy(q => Vector2.Distance(q.Pos, p.Pos)).FirstOrDefault() is Party prey) // a lord on campaign takes even fights
        {
            p.Task = "hunt"; p.ChaseId = prey.Id; p.Moving = true; p.TaskUntil = (float)S.Hours + 6;
        }
        else if (!needsRefit && AttendGatheringThink(p)) { } // invited to a tournament, feast, hunt or fair (Gatherings.cs)
        else if (KeepsHall(p)) // at home, where you may find him
        {
            p.Task = "hall"; p.ChaseId = -1; p.Goal = home.Pos; p.Moving = Vector2.Distance(p.Pos, home.Pos) > 0.5f; p.TaskUntil = (float)S.Hours + 8;
        }
        else
        {
            p.Task = "patrol"; p.ChaseId = -1;
            var prov = p.PatrolProvince >= 0 ? S.Provinces[p.PatrolProvince] : S.Provinces[home.Province];
            var ordered = OrderedProvince(p); // your vassals keep to their standing orders (F6)
            if (ordered != null) prov = ordered;
            // A lord with no enemy in sight marches for the front rather than idling around home, so armies meet on their own.
            else if (AtWarWithAnyone(p.Faction) && rng.Chance(MathF.Min(0.95f, B.LordAggression * Factions.Get(p.Faction).Aggression)) && EnemyProvinceNear(prov, p.Faction) is Province front) prov = front;
            p.Goal = prov.Center + new Vector2(rng.Range(-20, 20), rng.Range(-20, 20)) * Map.Spread;
            p.Moving = true;
            p.TaskUntil = (float)S.Hours + 10;
            // A lord in an enemy province puts its villages to the torch.
            if (FactionsAtWar(p.Faction, prov.Faction)
                && S.Settlements.Where(v => v.Province == prov.Id && CanRaid(v) && Vector2.Distance(v.Pos, p.Pos) < 18 * Map.Spread)
                    .OrderBy(v => Vector2.DistanceSquared(v.Pos, p.Pos)).FirstOrDefault() is Settlement mark)
            {
                if (Vector2.Distance(p.Pos, mark.Pos) < 3 * Map.Spread) BeginRaid(p, mark);
                else { p.Goal = mark.Pos; p.TaskUntil = (float)S.Hours + 3; }
            }
        }
    }

    /// The nearest province held by a faction `f` is at war with, reachable through `from` (or `from` itself when it is enemy ground).
    Province? EnemyProvinceNear(Province from, int f)
    {
        if (FactionsAtWar(f, from.Faction) && from.Faction >= 0) return from;
        var enemy = S.Provinces.Where(p => FactionsAtWar(f, p.Faction) && p.Neighbors.Contains(from.Id)).OrderBy(p => Vector2.Distance(p.Center, from.Center)).FirstOrDefault();
        if (enemy != null) return enemy;
        // Two hops out, so a lord behind its own border still finds a front to march to.
        return S.Provinces.Where(p => FactionsAtWar(f, p.Faction) && p.Neighbors.Any(n => S.Provinces[n].Neighbors.Contains(from.Id)))
            .OrderBy(p => Vector2.Distance(p.Center, from.Center)).FirstOrDefault();
    }

    /// At home: recruit levies, upgrade companies that are ready, by the same rules and prices as yours. A lord who cannot
    /// pay draws on his faction's war chest, up to a share of it per visit, so a beaten lord rebuilds instead of dying broke
    /// while the chest still has money to raise new lords.
    /// What a realm's chest keeps back from its lords' refits.
    public const float RefitReserve = 150;

    void Refit(Party p, Settlement home)
    {
        var fs = S.Factions[Math.Max(0, p.Faction)];
        // A beaten lord may draw on the war chest, but only his share of it: half the chest is split between the realm's
        // lords, so a run of refits costs the realm at most half of what it holds and it can still raise new lords (600).
        int lordsOfFaction = Math.Max(1, S.Parties.Count(q => q.Kind == PartyKind.Lord && q.Faction == p.Faction));
        // Above a small reserve (RefitReserve): a beaten realm's refits halved its chest again and again toward nothing, and a
        // realm with an empty chest can raise no new lord (the drawn map's Order of the Ashen Sun, six seats, ran down to 50).
        float share = MathF.Min(250 * Map.LordScale, MathF.Max(0, fs.Treasury - RefitReserve) * 0.5f / lordsOfFaction);
        float budget = Math.Clamp(share, 0, 250 * Map.LordScale);
        string levy = RecruitTroop(p.Faction);
        if (p.Companies.Count == 0) p.Companies.Add(NewCompany(levy, Rules.TroopRole(levy) == "horse" ? "horse" : "infantry", Scaled(12), 0, home)); // the lord's household, raised again
        if (p.KnightOrder != "") RefitOrder(p, home); // a knight order's own brothers come from its chapter
        foreach (var v in S.Settlements.Where(v => v.Province == home.Province))
        {
            int affordable = (int)((p.Gold + budget) / Rules.PerMan(10));
            int avail = v.Kind == SettlementKind.Town ? Math.Max(0, v.Recruits - Scaled(4)) : v.Recruits;
            int n = Math.Min(avail, Math.Max(0, affordable));
            if (n <= 0) continue;
            levy = RecruitTroop(v); // each village raises its own culture's men (4.2)
            // Recruits fill the green companies; a lord keeps his veterans' companies for promoted men.
            var into = p.Companies.Where(c => c.Type.Tier <= 1 && Rules.Room(c, levy) > 0).OrderByDescending(c => Rules.Room(c, levy)).FirstOrDefault();
            string newRole = Rules.TroopRole(levy) == "horse" ? "horse" : rng.Pick(new[] { "infantry", "spears", "archers" });
            if (into == null && p.Companies.Count < 5) p.Companies.Add(into = NewCompany(levy, newRole, 0, 0, v));
            if (into == null) break;
            n = Math.Min(n, Rules.Room(into, levy));
            if (n <= 0) break;
            Enlist(into, levy, n, v);
            v.Recruits -= n;
            v.RecruitsTaken = v.Recruits > 0 ? Math.Max(0, v.RecruitsTaken - n) : 0;
            int bill = (int)MathF.Ceiling(n * Rules.PerMan(10));
            int fromChest = Math.Min(bill, (int)budget);
            fs.Treasury -= fromChest;
            budget -= fromChest;
            p.Gold -= bill - fromChest;
        }
        // Promotions come from the lord's own purse; the chest only tops up a lord who came home beaten (thin), or a run of
        // refits for a few ready men would bleed the realm dry.
        if (p.Men >= Scaled(45) && p.Companies.Count >= 3) budget = 0;
        PromoteAll(p, ref budget);
        if (p.Companies.Count > 0) p.Tier = Math.Clamp((int)MathF.Round((float)p.Companies.Average(c => c.Type.Tier)), 1, Troops.MaxTier);
        RaiseCircle(p, home, fs);
    }

    /// Does this lord keep a circle (docs/archive/ARCANA.md AR5)? Of six, as many as his realm's arcana, one more where a steady well
    /// or better reaches his home; by his id, not the dice.
    bool KeepsCircle(Party p)
    {
        int share = Factions.Get(Math.Max(0, p.Faction)).Arcana;
        if (p.HomeId >= 0 && p.HomeId < S.Settlements.Count && TideAt(S.Settlements[p.HomeId].Pos).Strength >= 2) share++;
        return p.Id % 6 < share;
    }

    /// A great lord's circle (docs/archive/COMPANIONS_MAGIC.md E1): a lord who keeps one (`KeepsCircle`) and whose men stand at
    /// tier IV or more raises a circle of his realm's mages when he refits, from day 60 (as the towns' own circles), paid from the
    /// war chest. A lord only got one when first raised before, and lords are raised at low tiers, so no army ever fielded mages.
    void RaiseCircle(Party p, Settlement home, FactionState fs)
    {
        if (p.Kind != PartyKind.Lord || p.KnightOrder != "" || p.Tier < 2 || Day < 10 || !KeepsCircle(p)) return;
        if (p.Companies.Any(c => Rules.RoleOf(c) == "casters") || p.Companies.Count >= 6) return;
        string mage = Armies.MageTroop(Factions.CultureOf(p.Faction), p.Tier);
        int men = Math.Max(2, (int)(Rules.CapOf(mage, "casters") * (p.Tier >= 5 ? 0.8f : 0.35f)));
        int price = (int)MathF.Ceiling(men * Rules.PerMan(Troops.Get(mage).Cost));
        if (fs.Treasury < price + 600) return; // the realm can still raise a lord after paying
        fs.Treasury -= price;
        p.Companies.Add(NewCompany(mage, "casters", men, 0, home));
        NameCourtMage(p, p.Companies[^1]);
    }

    /// How much bigger brigands think a party is: an Aura Master's name goes before him (MA8), so they flee one up to half again their weight.
    public const float AuraDread = 1.5f;
    internal float Dread(Party q) => q.Kind == PartyKind.Player && Captain.AuraTier >= 4 ? AuraDread : 1;

    /// A faction lives while it holds a town or castle.
    public bool Alive(int f) => S.Settlements.Any(s => s.Faction == f && s.Kind != SettlementKind.Village);

    /// A broken realm's lords leave the field, however it lost its last seat (a siege, a defection, a revolt, terms).
    void RealmBroken(int f)
    {
        foreach (var l in S.Parties.Where(p => p.Kind == PartyKind.Lord && p.Faction == f && !p.Down && p != Player).ToList())
        {
            if (S.Armies.FirstOrDefault(a => a.Id == l.ArmyId) is LordArmy a) LeaveArmy(a, l);
            l.Down = true; l.DownUntil = float.MaxValue;
        }
    }

    void FactionAI()
    {
        for (int f = 0; f < S.Factions.Count; f++)
        {
            var fs = S.Factions[f];
            if (!Alive(f)) { RealmBroken(f); continue; }
            float income = S.Settlements.Where(t => t.Faction == f && t.Owner != Player.Id).Sum(Income);
            fs.Treasury += income / 7 * StewardShare(f);
            var lords = S.Parties.Where(p => p.Kind == PartyKind.Lord && p.Faction == f).ToList();
            int orderArmies = lords.Count(p => p.KnightOrder != ""); // the knight orders' armies ride with the realm but are not its lords
            // A realm raises lords with the ground it holds: more provinces, more armies, but never more than the seats (and
            // their villages' recruits) can actually pay for, or the chest is bled dry fielding companies that starve.
            int seatsHeld = S.Settlements.Count(s => s.Faction == f && s.Kind != SettlementKind.Village && s.Owner != Player.Id);
            int affordable = Math.Max(1, seatsHeld * 2 + 2);
            int wanted = Math.Min(LordsWantedOf(f), affordable);
            // Keep a reserve in the chest before a new lord is raised, so a run of defeats does not leave the realm broke.
            if (lords.Count - orderArmies < wanted && fs.Treasury >= 600 + 400 && SpawnLord(f, fromGarrison: true)) fs.Treasury -= 600;
            var front = S.Provinces.Where(p => p.Faction == f && p.Neighbors.Any(n => FactionsAtWar(f, S.Provinces[n].Faction))).ToList();
            var enemyFront = S.Provinces.Where(p => FactionsAtWar(f, p.Faction) && p.Neighbors.Any(n => S.Provinces[n].Faction == f)).ToList();
            var idle = lords.Where(l => !l.Down && l.Task == "patrol" && l.ArmyId < 0 && !(IsVassal(l) && l.Order is "defend" or "follow")).ToList();
            // The marshal's objective (F5) draws the host; without one the realm picks a province on the front.
            // An ally's host marches on your objective when it has none of its own (joint hosts, F7).
            var objective = ObjectiveOf(f) ?? S.Pacts.Where(p => p.Until > S.Hours && (p.A == f || p.B == f)).Select(p => ObjectiveOf(p.A == f ? p.B : p.A))
                .FirstOrDefault(o => o != null && FactionsAtWar(f, o.Faction));
            // Armies: relieve a besieged seat first, then march on the objective or the front (LordArmies.cs).
            var target = objective != null ? S.Provinces[objective.Province] : enemyFront.Count > 0 ? rng.Pick(enemyFront) : null;
            if (RealmArmies(f, lords, idle, rng.Chance(objective != null ? 0.5f : 0.35f) ? target : null)) { }
            else
                foreach (var l in idle.Where(l => l.PatrolProvince < 0 || rng.Chance(0.15f)))
                    l.PatrolProvince = front.Count > 0 ? rng.Pick(front).Id : S.Settlements[l.HomeId].Province;
        }
    }
}
