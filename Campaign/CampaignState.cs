using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Xna.Framework;

namespace Ironfield;

// Persistent campaign data: plain classes with public fields, serialised as JSON (docs/CAMPAIGN.md 10.3).
// Nothing here references MonoGame graphics: the self-test runs whole campaigns headless.

public enum SettlementKind { Village, Town, Castle }
/// Monster: creatures of the wild (docs/archive/CREATURES.md), hostile to every party of men; Party.Breed says what they are.
public enum PartyKind { Player, Lord, Bandit, Garrison, Monster, Caravan }

/// A persistent company (CAMPAIGN_OVERHAUL.md 2): a banner with a role, a history and an officer, holding troop stacks of any
/// troops that fit its role. The company's face (portrait, name in battle) is its largest stack.
public sealed class CompanyRecord
{
    public int Id, Battles, Kills;
    public string Name = "", Role = "";
    public float Cohesion = 10;
    /// The named man posted to it (a Soldier id on any of your rolls, 0 = none): the company fights with his skill.
    public int Notable;
    /// The companion who leads it into battle as a hero unit, while fit ("" = none); kept by Campaign.RefreshHeroes.
    public string Hero = "";
    /// Standing marks of the company ("household": the guard, which never deserts).
    public List<string> Traits = new();
    public List<TroopStack> Stacks = new();
    /// Where the company was raised (2.4): its culture and home settlement.
    public string Culture = "", Home = "";
    /// The charge on its banner (an Emblem); the field is the colour of the side it fights for.
    public int Banner;
    /// Its own banner design (null: a variant of yours; docs/pre-demo/BANNERS.md BN5).
    public BannerDesign? Design;
    /// Veteran honours earned by its history (at most three), and the counters that earn them.
    public List<string> Honours = new();
    public int HorseKills, Assaults, SinceRout;
    /// Its last battles, newest last (at most LedgerSize).
    public List<LedgerEntry> Ledger = new();
    public const int LedgerSize = 8;
    /// Your companies' named men (docs/archive/LEGACY.md L1): the few who earned a name, each one of the men of his stack.
    public List<Soldier> Roll = new();
    /// A circle of mages (docs/archive/MAGIC_AURA.md 3.2-3.3): spells learned beyond its line's, those you prepared for battle
    /// (empty = its line's), its master (a Soldier id on the roll, 0 = none) and until when it is leaderless (hours).
    public List<string> Spells = new(), Prepared = new();
    /// A circle's doctrine (docs/archive/ARCANA.md AR4; "" = none chosen): its spells cost less Will, it may learn one more spell
    public int Master;
    public double LeaderlessUntil;
    /// Battle honours (L5): the names of notable wins sewn on its banner, kept for ever; and those a realm took when the
    /// company broke before it, until it beats that realm again.
    public List<string> BattleHonours = new();
    public List<LostHonour> LostHonours = new();
    [JsonIgnore] public int Men { get { int n = 0; for (int i = 0; i < Stacks.Count; i++) n += Stacks[i].Men; return n; } }
    [JsonIgnore] public int Wounded { get { int n = 0; for (int i = 0; i < Stacks.Count; i++) n += Stacks[i].Wounded; return n; } }
    /// The largest stack (ties go to the higher tier): the company's portrait and battle name.
    [JsonIgnore] public TroopStack? Main
    {
        get
        {
            int n = Stacks.Count;
            if (n == 0) return null;
            if (n == 1) return Stacks[0];
            TroopStack best = Stacks[0];
            int bestCount = best.Men + best.Wounded;
            int bestTier = best.Type.Tier;
            for (int i = 1; i < n; i++)
            {
                var s = Stacks[i];
                int count = s.Men + s.Wounded;
                if (count > bestCount || (count == bestCount && s.Type.Tier > bestTier))
                {
                    best = s; bestCount = count; bestTier = s.Type.Tier;
                }
            }
            return best;
        }
    }
    [JsonIgnore] public string Troop => Main?.Troop ?? "brevon_fyrd";
    [JsonIgnore] public UnitType Type => Main?.Type ?? Troops.Get("brevon_fyrd");
    /// Men ready for promotion in all stacks together.
    [JsonIgnore] public int Ready { get { int n = 0; for (int i = 0; i < Stacks.Count; i++) n += Stacks[i].Ready; return n; } }

    /// The stack of this troop, created empty if the company has none yet.
    public TroopStack Stack(string troop)
    {
        var s = Stacks.FirstOrDefault(x => x.Troop == troop);
        if (s == null) Stacks.Add(s = new TroopStack { Troop = troop });
        return s;
    }

    public void Prune() => Stacks.RemoveAll(s => s.Men + s.Wounded <= 0);

    /// Take up to n fit men out of the company: lowest tiers first (deserters, the rearguard's dead), or spread across the stacks
    /// by size. Their share of each stack's XP pool goes with them. Returns how many were taken from each troop.
    public List<(string Troop, int Men)> RemoveFit(int n, bool lowestFirst)
    {
        var taken = new List<(string, int)>();
        n = Math.Min(n, Men);
        if (n <= 0) return taken;
        if (lowestFirst)
            foreach (var s in Stacks.OrderBy(s => s.Type.Tier).ToList())
            {
                int k = Math.Min(n, s.Men);
                if (k <= 0) continue;
                s.Take(k);
                taken.Add((s.Troop, k));
                n -= k;
                if (n == 0) break;
            }
        else
        {
            int total = Men, left = n;
            foreach (var s in Stacks.OrderByDescending(s => s.Men).ToList())
            {
                int k = Math.Min(s.Men, Math.Min(left, (int)MathF.Ceiling(n * s.Men / (float)total)));
                if (k <= 0) continue;
                s.Take(k);
                taken.Add((s.Troop, k));
                left -= k;
            }
            for (; left > 0 && Men > 0; left--) // rounding: take the rest one by one from the biggest stacks
            {
                var s = Stacks.Where(x => x.Men > 0).OrderByDescending(x => x.Men).First();
                s.Take(1);
                taken.Add((s.Troop, 1));
            }
        }
        return taken;
    }
}

/// One troop type in a company (2.1): its fit men, its wounded, and the XP pool they share. The pool is a total, not a per-man
/// average: recruits add men, not XP, so refilling a veteran stack does not dilute it; a promotion spends one man's upgradeXp.
public sealed class TroopStack
{
    public string Troop = "";
    public int Men, Wounded;
    public float Xp;

    [JsonIgnore] string? cachedTroop;
    [JsonIgnore] UnitType? cachedType;
    [JsonIgnore] public UnitType Type => cachedTroop == Troop && cachedType != null ? cachedType : (cachedType = Troops.Get(cachedTroop = Troop));
    /// The most XP the pool may hold: what its fit men could spend.
    [JsonIgnore] public float PoolCap => Type.UpgradeXp > 0 && Type.UpgradesTo.Length > 0 ? Type.UpgradeXp * Men : 0;
    /// Men the pool could promote now (ignoring gold and place).
    [JsonIgnore] public int Ready => PoolCap <= 0 ? 0 : Math.Min(Men, (int)(Xp / Type.UpgradeXp + 1e-4f));

    public void AddXp(float xp) => Xp = Math.Clamp(Xp + xp, 0, PoolCap);

    /// Remove k fit men and their share of the pool.
    public void Take(int k)
    {
        k = Math.Min(k, Men);
        if (k <= 0) return;
        Xp -= Men > 0 ? Xp * k / Men : 0;
        Men -= k;
        Xp = Math.Clamp(Xp, 0, PoolCap);
    }
}

/// A named man of one of your companies (docs/archive/LEGACY.md L1). He is one of the men of the stack of his troop: hurt while
/// among its wounded. When he leaves the roll he goes to CampaignState.Fallen with how (Fate), where (DiedAt) and his
/// company (Company, CompanyName), so he is remembered after the company itself is gone.
/// Your own knight order (docs/archive/KNIGHT_ORDERS.md 8, K8): founded from your company. Its creed (three vows), the form it
/// teaches, the day it was founded, its knights (named men's ids) and how many grand masters it has had.
public sealed class FoundedOrder
{
    public string Name = "", Company = "";
    public List<string> Vows = new();
    public List<int> Knights = new();
    public int Day, Masters = 1;
    /// Its look and arms as you designed them ("" = as trained): modelled gear ids, a weapon, one power, and its banner.
    public string Body = "", Helm = "", Shield = "", Weapon = "", Power = "";
    public BannerDesign? Banner;
}

public sealed class Soldier
{
    public int Id, Battles, Kills, Wounds, Joined, DiedDay, Company = -1;
    /// His age (docs/archive/COMPANY.md C1): 17-30 when named, a year older each year; 0 on an old save (`AgeOf` makes one up).
    public int Age;
    public string Name = "", Troop = "", Fate = "", DiedAt = "", CompanyName = "";
    /// The battle he fell in, by its name (docs/archive/COMPANY.md C7: the book groups under it); "" before C7 or off the field.
    public string Field = "";
    /// His nature, one word (docs/archive/COMPANY.md C2: Campaign.Natures), and the place he comes from.
    public string Nature = "", Home = "";
    /// His skill as a notable (a Campaign.NotableSkills id): what the company he is posted to gets from him.
    public string Skill = "";
    /// The people he was born to, fixed when he is named: what he speaks like, whatever troop he becomes (VoiceProfile.cs).
    public string People = "";
    /// Ties to other named men, at most two (docs/archive/COMPANY.md C3), and whether he fights his next battle to avenge one.
    public List<SoldierTie> Ties = new();
    public bool Avenging;
    /// Your hand on the roll (C4): times you mentioned him after a win (three make him "of the banner"), and what you armed
    /// him with ("" = his own kit): a name for the deed line, and the gear id or "arms" for a lot of looted arms.
    public int Mentions;
    public string Carries = "", CarriesDef = "";
    public bool Hurt;
    /// Knighted into your own order (docs/archive/KNIGHT_ORDERS.md 8, K8).
    public bool Knight;
    /// What he is known for, newest last (at most MaxDeeds).
    public List<string> Deeds = new();
    public const int MaxDeeds = 4;

    /// His age, or one made up from his id for a man named before ages were kept.
    public static int AgeOf(Soldier m) => m.Age > 0 ? m.Age : 18 + m.Id * 37 % 12;

    public void Deed(string d) { Deeds.Add(d); if (Deeds.Count > MaxDeeds) Deeds.RemoveAt(1); } // the first, how he got his name, stays
}

/// A tie between two named men (C3): Brothers, Kin, Rivals, Master (he is the other's master) or Lad (the other is his).
public sealed class SoldierTie
{
    public int Other;
    public string Kind = "";
}

/// A lord's standard taken in battle (BN7): whose, where and when, and how it looked.
public sealed class TakenStandard
{
    public string From = "", Field = "";
    public int Lord = -1, Faction = -1, Palette, Day;
    public BannerDesign? Design;
}

/// A battle honour a realm took from a company (L5).
public sealed class LostHonour
{
    public string Name = "";
    public int Faction = -1;
}

/// One line of a company's ledger (2.4).
public sealed class LedgerEntry
{
    public int Day, Lost, Kills;
    public string Foe = "";
    /// The battle's name (L5), "" for battles before names.
    public string Name = "";
    public bool Won;
}

/// Captured men held by a party (B3).
public sealed class PrisonerGroup
{
    public string Troop = "";
    public int Count;
}

/// A contract from a steward's board, village elders, lord, tavern bounty, or knight order.
public sealed class Contract
{
    public int Id, Target, Faction;
    /// A lord's quest (F8): the character who asked (-1 = board/elders/tavern); he rewards you mostly with his favour.
    public int Giver = -1;
    public string Kind = "", Text = "", Employer = "";
    /// How the job reads on a board (ContractWriting.cs): its name, who asks, their words; wanted in haste for more coin.
    public string Title = "", Patron = "", Pitch = "";
    public bool Rush;
    /// Which words it is written with when its kind alone does not say ("" = by kind).
    public string Story = "";
    public float Deadline, Reward, BaseReward, AdvancePaid, Progress;
    /// The issuing settlement (-1 = none / any friendly town). Used for return-to-turn-in.
    public int From = -1;
    /// Objective complete, waiting to be turned in to the giver/settlement.
    public bool Ready;
    /// Negotiation state while on an offer board (0 = walked away).
    public int Patience = 3, PayBumps, TimeBumps;
    public bool AdvanceAsked;
    /// The next step of a quest of more than one step, put on your list when this one is done.
    public Contract? Then;
    /// A knight order's job (OrderJobs.cs): the order that gave it ("" = none) and whether it counts as a hard one.
    public string Order = "";
    public bool Hard;
}

/// Actionable intel learned from a tavern rumour: gives a battle/loot edge against a target party or settlement.
public sealed class RumorIntel
{
    public int TargetId;
    public bool IsSettlement;
    public float Until;
    public string Label = "";
}

/// A hidden opportunity uncovered in a tavern (salvage stash on the map or a secret high-pay bounty).
public sealed class HiddenLead
{
    public int Id, SettlementId, TargetPartyId = -1;
    public string Kind = "", Title = "", Detail = "";
    public Vector2 Pos;
    public float Reward, Until;
    public bool Claimed;
}

/// A realm's army: lords who ride together under a leader against a seat ("siege") or to relieve one of their own ("relieve").
public sealed class LordArmy
{
    public int Id, Faction, Leader, Target = -1;
    public string Aim = "siege";
    public float Since, Until;
    public List<int> Members = new();
}

/// Endgame world crisis state (docs/pre-demo/THE_WILD.md WI8). Stage: 0 dormant, 1 omens, 2 active, 3 ended.
public sealed class WorldCrisis
{
    public string Kind = "";
    public int Stage, SeatId = -1, StartedDay, EndedDay, TownsFallen;
}

public sealed class Party
{
    public int Id, Faction = -1, HomeId = -1, ChaseId = -1, GoalSettlement = -1, PatrolProvince = -1, Horses, Wagons, Tier = 1;
    /// The lord's Character (F3); -1 for parties without one.
    public int CharId = -1;
    public string Name = "", Task = "patrol";
    public PartyKind Kind;
    public Vector2 Pos, Goal;
    public bool Moving, Down, Resting;
    /// A way round the sea (docs/archive/WORLDMAP.md WM2, WM4: Campaign.SeaRoute): the points still to walk and the goal they were
    /// planned for. Saved, so a loaded game walks on as one that never saved (a way planned again from here would differ).
    public List<Vector2> SeaWay = new();
    public Vector2 SeaGoal;
    /// At sea (docs/archive/WORLDMAP.md WM7, Campaign/Ships.cs): the points of the lane still to sail, and the port sailed for.
    public List<Vector2> Voyage = new();
    public int VoyageTo = -1;
    /// Travellers you chose to rob (S4): hostile to you whatever their realm.
    public bool Prey;
    public float Gold, Cooldown, DownUntil, TaskUntil, Facing;
    public List<CompanyRecord> Companies = new();
    public List<PrisonerGroup> Prisoners = new();
    public List<int> Captives = new();   // lords you hold for ransom
    /// A vassal's standing order from you (F6): "defend" your lands, "follow" you, or join the realm's "host".
    public string Order = "";
    /// Rides with you until then, as a favour (Favours.cs).
    public float RideUntil;
    public bool Captive;                 // a lord held by you
    public float Food = 10;              // days of food (yours; lords are fed by their faction)
    public int SiegeTarget = -1;         // the settlement this party is besieging
    /// Engines of war (docs/archive/SIEGECRAFT.md): the light engines that march with it (its train, A4), and the works its camp builds
    /// at a siege (A3), good only while it still besieges WorksAt.
    public List<string> Train = new();
    public List<SiegeWork> SiegeWorks = new();
    public int WorksAt = -1;
    /// Monsters (docs/archive/CREATURES.md): what they are ("goblin"); a holdout is a Lair party that never moves, its Gold the
    /// hoard; a raiding band names its holdout (LairId, a party id) and the village it is going to plunder (RaidOn).
    public string Breed = "";
    public bool Lair;
    public int LairId = -1, RaidOn = -1;
    /// A roaming brigand band near you: what it was last mustered to be worth, and the men that gave it (BanditMuster.cs).
    public float MusteredFor;
    public int MusteredMen;
    public float NextRaid;               // a holdout's next raid (campaign hours)
    /// A holdout whose raiders plundered a realm's village is hunted by that realm's lords until HuntedUntil.
    public int HuntedBy = -1;
    public float HuntedUntil;
    /// A realm takes a while to muster an answer: its lords stay home until then, so the player can get there first.
    public float HuntedFrom;
    /// A knight order's army (docs/archive/KNIGHT_ORDERS.md 4.3): the order's id, "" for every other party.
    public string KnightOrder = "";
    /// The army this lord rides in (CampaignState.Armies, LordArmies.cs); -1 for none.
    public int ArmyId = -1;
    /// Active live map skirmish (CampaignState.Skirmishes, Campaign/Skirmishes.cs); -1 when not locked in battle.
    public int BattleId = -1;
    /// Growth stage for monster lairs and bridge trolls (docs/pre-demo/THE_WILD.md WI2): 0 base, 1 warren/brood/ford, 2 hold/webbed/barrow.
    public int Stage;
    /// Named regional apex monster (WI7) and world crisis seat/host (WI8).
    public bool Legendary, Crisis;
    /// Active World Gathering this party is riding to or attending (Campaign/Gatherings.cs); -1 = none.
    public int GatheringId = -1;

    /// Cache: last goal verified OverLand from this party's straight line (saved with SeaWay/SeaGoal so save/load stays deterministic).
    public Vector2 ClearGoal;
    public bool HasClearGoal;

    public int Men { get { int n = 0; for (int i = 0; i < Companies.Count; i++) n += Companies[i].Men; return n; } }
    public int Wounded { get { int n = 0; for (int i = 0; i < Companies.Count; i++) n += Companies[i].Wounded; return n; } }
}

public sealed class MapSkirmish
{
    public int Id, Seed, Step;
    public Vector2 Pos;
    public List<int> SideA = new(), SideB = new();
    public float EdgeA = 1, EdgeB = 1, Hours, StartMenA, StartMenB;
    public Dictionary<string, SkirmishStack> Stacks = new();
}

public sealed class SkirmishStack
{
    public int Start, Fallen, Fled;
}

public sealed class Settlement
{
    public int Id, Province, Faction, Recruits, Horses;
    /// Levies you already took from the current pool, so taking your share leaves 0 willing instead of re-scaling the remainder.
    public int RecruitsTaken;
    /// How full you keep your fief's garrison, as a share of full companies; 0 = as its realm would (Campaign/Garrisons.cs).
    public float GarrisonTarget;
    /// Esquires a castle's house will send with you (docs/pre-demo/NOBILITY.md N2); only castles raise them.
    public int Nobles;
    /// The hour a Qadir town has a Great Beast to sell again (Campaign/GreatBeast.cs).
    public double BeastBack;
    /// War hounds ready at this place's kennel (docs/archive/CREATURES.md phase 4).
    public int Hounds;
    public string Name = "";
    /// The culture its people belong to (F2): it keeps it when the settlement changes hands, so its recruits do too.
    public string Culture = "common";
    public SettlementKind Kind;
    public Vector2 Pos;
    public float ThreatUntil;
    public List<CompanyRecord> Mercenaries = new();
    public List<CompanyRecord> Garrison = new();   // towns and castles (B1)
    public List<Contract> Offers = new();          // the steward's contract board (towns), the elders' jobs (villages)
    public float OffersAt;                         // when the elders next think of work for you (villages)
    public float Supplies = 30;                    // days a garrison can hold out under siege
    public int Owner = -1;                         // party id of the holder of the fief (-1: the faction)
    public bool Besieged;
    public float SiegeSince;                       // when the siege began (ladders take 12 hours)
    /// How far engines have battered its walls (0-1, docs/archive/SIEGECRAFT.md A3); mended a little each day it is not besieged.
    public float Battered;
    /// Siege works against this place (docs/pre-demo/SIEGES.md SE6): hour a sap/mine finishes (> 0), and whether its ditch is filled.
    public float SapReadyAt;
    public bool DitchFilled;
    /// When it was last raided (game hours; villages): its model shows burnt houses and smoke for some days (docs/archive/SETTLEMENTS.md SM5).
    public float RaidedAt = -1e6f;
    /// A village being sacked: the party at it (-1 none) and since when; and burnt out until when (Campaign/Raids.cs).
    public int Raider = -1;
    public float RaidSince, BurntUntil;
    /// Fiefs (F6): prosperity scales income and recruits; unrest above 70 raises rebels and at 100 the place defects.
    public float Prosperity = 50, Unrest;
    /// Buildings by id and level (towns and castles), and the one under construction until a time.
    public Dictionary<string, int> Buildings = new();
    public string Building = "";
    public float BuildUntil;
    /// Tax level: 0 low, 1 normal, 2 high (set by the holder; a seat's villages pay at its rate).
    public int Tax = 1;
    /// A village's holder (docs/archive/HOLDS.md HD3): the id of the castle or town whose demesne it is (-1 until bound; not villages).
    public int Holder = -1;
    /// A castle's size (docs/archive/HOLDS.md HD5): 1 tower house, 2 castle, 3 great castle; 0 for towns, villages and castles of old
    /// saves and generated maps (read as a castle: `Size`).
    public int Rank;
    public int Size => Kind == SettlementKind.Castle ? (Rank == 0 ? 2 : Rank) : 0;
    /// What it is, in the words the UI shows: TOWN, VILLAGE, or a castle by its size (TOWER HOUSE, CASTLE, GREAT CASTLE).
    public string KindWord => Kind switch { SettlementKind.Town => "TOWN", SettlementKind.Village => "VILLAGE", _ => Size switch { 1 => "TOWER HOUSE", 3 => "GREAT CASTLE", _ => "CASTLE" } };
    /// The keep vault at your own town or castle: gear and goods stored off the road (Campaign/Storage.cs).
    public List<GearItem> Vault = new();
    public SortedDictionary<string, int> VaultGoods = new();
    /// Weekly market stock for this settlement (Campaign/Market.cs): refreshed when MarketWeek != current week.
    public int MarketWeek = -1;
    public List<GearItem> MarketGear = new();
    public SortedDictionary<string, int> MarketGoods = new();
}

/// A siege work (docs/archive/SIEGECRAFT.md A3): which engine, and the hour it is ready.
public sealed class SiegeWork
{
    public string Id = "";
    public double ReadyAt;
}

/// Where a big battle's dead lie unburied, how many, and since when.
public sealed class Grave
{
    public int Id, Dead;
    public Vector2 Pos;
    public double Hours;
}

/// A well you (or a realm) consecrated or bound (docs/archive/ARCANA.md AR2): the tradition it was turned to, by whom and when.
public sealed class WellMark
{
    public string Tradition = "";
    public int Faction = -1, Day;
}

public sealed class Province
{
    public int Id, Faction;
    public string Name = "", Kind = "Meadow";
    /// The province as the land knows it: "the Greywater Hills", "Oakhollow Forest" (S1).
    [JsonIgnore] public string Title => string.Format(Lands.Of(Kind).Title, Name);
    public Vector2 Center;
    public List<int> Neighbors = new();
    /// How wet its ground is from recent rain, 0-1 (docs/archive/TERRAIN.md T7; Campaign.RainDaily).
    public float Wet;
    /// How wild and monster-ridden the province is, 0-100 (docs/pre-demo/THE_WILD.md WI1; Campaign.WildnessDaily).
    public float Wildness;
}

/// A knight order on the map (docs/archive/KNIGHT_ORDERS.md 4): its patron realm, chapter house, grand master and commanders,
/// its standing with you, and how it fares.
public sealed class OrderState
{
    public string Id = "";
    /// The realm it rides for (-1: none, a free order you can hire) and its chapter house (a settlement id).
    public int Patron = -1, Chapter = -1;
    /// Character ids: the grand master and the knight-commanders who lead its armies.
    public int GrandMaster = -1;
    public List<int> Commanders = new();
    /// What the order thinks of you (-100..100) and of the other orders (by order id).
    public float Standing;
    public Dictionary<string, float> Regard = new();
    /// It died out (its patron fell and nobody took it in, or the Black Flame took it).
    public bool Gone;
    /// Your licence with it (Licences.cs): rank 0-3 and the missions done for it.
    public int Licence, Jobs;
    /// The missions on its war table (OrderJobs.cs) and when it next lays out new ones.
    public List<Contract> Board = new();
    public float BoardAt;
    /// Whether the next rank's great work was due when the table was laid.
    public bool BoardGreat;
    /// The army you asked for: its party, until when, and when you may ask again.
    public int AidParty = -1;
    public float AidUntil, NextAid;
    /// A crusade it has called (docs/archive/KNIGHT_ORDERS.md 4.6): the party it rides against, until when.
    public int CrusadeOn = -1;
    public float CrusadeUntil;
    /// When it next raises a knight-commander's army, and when its chapter next has brothers to spare you (campaign hours).
    public float NextArmy, NextLevy;
}

public sealed class FactionState
{
    public int Id;
    public string Name = "";
    public float Treasury, WarScore;
    /// The realm's ruler and marshal (F5): character ids, -1 until the council fills them. The marshal leads its hosts.
    public int Ruler = -1, Marshal = -1;
    /// The court's other offices (NH4, Campaign/Offices.cs): an `Office` name to the character id who holds it.
    public Dictionary<string, int> Offices = new();
    /// A tributary realm pays its overlord a quarter of its income and joins its wars until a time (F7); -1 = free.
    public int TributaryOf = -1;
    public float TributeUntil;
    /// The settlement the realm's hosts march on (7.1, chosen by the marshal), -1 = none.
    public int Objective = -1;
    /// When the council next sits (campaign hours), how many times it has sat, and what it decided last time.
    public float NextCouncil;
    public int Councils;
    public List<string> LastCouncil = new();
    /// Seats taken and not yet granted: the council decides who holds them.
    public List<Grant> Pending = new();
    /// A motion for war on this realm (faction id, -1 = none) and who proposed it (a character id).
    public int WarMotion = -1, WarMotionBy = -1;
    /// A realm founded in play (5.4): it has no entry in factions.json, so it carries its own culture and heraldry, and
    /// fields the troop lines of the listed realm `Template`.
    public bool Founded;
    public string Culture = "";
    public int Palette = 2, Template, Capital = -1;
}

/// A captured seat waiting for the council (5.3), and who took it (a character id, -1 = nobody in particular).
public sealed class Grant
{
    public int Seat, Captor = -1;
}

/// The state between two factions (B6): at war, or in truce until a time. Score: what each side has won from the other.
public sealed class War
{
    public int A, B;
    public bool Active = true;
    public float TruceUntil, ScoreA, ScoreB;
    /// War exhaustion of each side, 0-100 (F7): losses, lost seats and the war's length; it pushes a realm to sue for peace.
    public float ExhA, ExhB;
    /// When this war (or the last one) began, in campaign hours.
    public float Since;
}

/// An alliance between two realms against a shared enemy (F7), until a time.
public sealed class Pact
{
    public int A, B;
    public float Until;
}

/// Gold owed under peace terms (F7): paid each week until the weeks run out.
public sealed class Payment
{
    public int From, To, Weeks;
    public float PerWeek;
}

/// The marshal's call to the host (F7): where to come, by when, and who called.
public sealed class Summons
{
    public int Faction, Seat, From;
    public float Until;
}

public sealed class CaptainState
{
    public float Renown = 50, WoundedUntil;
    /// The captain is a woman (LD6: whom you may court); the creator does not ask yet, so false.
    public bool Female;
    /// The relative who left home with the captain (Family.cs; -1: none).
    public int Relative = -1;
    /// Before the armoury (P1) gear was three tiers; a save that still has them is moved onto the kit when loaded (`Campaign.MigrateGear`).
    public int ArmorTier, HelmTier, HorseTier, Contract = 0; // Contract: faction you serve, -1 = none
    /// What the captain wears and carries (docs/archive/PROGRESSION.md P1).
    public CaptainKit Kit = new();
    /// Every piece the captain owns as a thing (docs/archive/COMPANY.md C9): make, marks, name, story. Free plain pieces need none.
    public List<GearItem> Baggage = new();
    /// Career (F5): you swore fealty to the realm you serve (a vassal, not a hired sword); when this contract began;
    /// and the highest rank reached so far (an int of Rank), so each career beat is shown once.
    public bool Fealty;
    /// Your noble title while sworn (an int of `Peer`), and when its powers may be used again (campaign hours; Peerage.cs).
    public int Peerage;
    /// Your landless honour (a `Station`: 0 none, 1 banneret, 2 baronet), kept while sworn (Campaign/Stations.cs).
    public int Station;
    /// The office (an int of `Office`) you have asked the ruler for, weighed at the next council; -1 none (Campaign/Offices.cs).
    public int SeekOffice = -1;
    /// Your chosen party at court (NH5, Campaign/Intrigue.cs): -1 independent, 0..2 a party of the realm you serve.
    public int CourtParty = -1;
    /// Your named heir and the minor (ward) in whose name a regent holds command, character ids (-1 none; Campaign/YourHouse.cs).
    public int Heir = -1, Ward = -1;
    public float LevyAt, CourtAt, BannersAt;
    public float ContractSince;
    public int BestRank;
    /// The realm you were born into (chosen in the character creator, -1 = none); favoured there without starting on its payroll.
    public int Homeland = -1;
    /// Contracts finished or battles won in your current employer's service (towards Sworn Sword).
    public int ServiceDeeds;
    /// Skills 0-100 (step F4) by id, and the perks taken from their branches (Skills.cs).
    public Dictionary<string, float> Skills = new();
    public List<string> Perks = new();
    /// Core captain progression: level, XP, allocatable Skill Points (+Balance.SkillPerPoint to any skill), Focus Points (+50% learning rate, 0-3 pips per skill).
    public int Level = 1;
    public float Xp;
    public int SkillPoints = 3;
    public int FocusPoints = 1;
    public Dictionary<string, int> Focus = new();
    /// Perks forgotten for gold so far; each costs more than the last (P3).
    public int Retrained;
    /// Lasting wounds the captain carries (P4: "scar", "knee", "hand", "eye"; `Campaign.LastingWounds`).
    public List<string> Wounds = new();
    /// Perk choices given by rank, free of any branch's 25-point marks (P5: one at Sworn Sword), and the perks taken with them.
    public int FreePerks;
    public List<string> BonusPerks = new();
    /// The aura (docs/archive/KNIGHT_ORDERS.md 5): tier 0-5, XP towards the next, and the wall (XP full, a trial needed).
    public int AuraTier;
    public float AuraXp;
    public bool AuraWall;
    /// Battles won while the first wall stands (docs/archive/ARCANA.md AR1): a fought one counts two; at `Campaign.SeasonWins` it wakes.
    public int WallWins;
    /// The Banner path (docs/pre-demo/PATHS.md): tier 0-5 and XP towards the next; the gifts taken on both paths.
    public int BannerTier;
    public float BannerXp;
    public List<string> Gifts = new();
    /// Saves from before the paths: "banner" or "hearth" becomes banner tiers on load.
    public string Path = "";
    /// When a cracked core (the `core` wound, K5) mends of itself.
    public float CoreUntil;
    /// The Black Flame in you (docs/archive/KNIGHT_ORDERS.md 7).
    public float Corruption;
    /// The Black Flame (docs/archive/KNIGHT_ORDERS.md 7, K7): the Hollow Crown's pact taken; the highest threshold (25 each) whose
    /// price you have paid; purged once (no second bargain); how it ended ("" = it has not; "crown" or "burnt").
    public bool Pact, Purged;
    public int FlameSeen;
    public string FlameEnd = "";
    /// Your rival in the order (a knight character id, -1 = none; docs/archive/KNIGHT_ORDERS.md 6.2).
    public int Rival = -1;
    /// Who the captain was before the company (the character creator, Data/origins.json): birth and past ids ("" = a save
    /// from before origins, or a campaign started without the creator), and the face chosen (a Variety visage, -1 = the plain head).
    public string Birth = "", Origin = "", Road = "";
    public int Visage = -1;
    /// The colour of the captain's Valour: a hidden number, given once (-1 until then).
    public int Hue = -1;
    /// The painted face chosen in the creator (null: derived from the captain's id) and the arms on your first banners (-1: none chosen).
    public CaptainLook? Likeness;
    public int Arms = -1, BannerField = -1, BannerTrim = -1;
    public int BannerDivision, BannerField2 = -1, BannerBorder, BannerCut;
    /// The banner designed in the workshop (null: the plain arms above) and the parts earned (BannerParts.Earn).
    public BannerDesign? Design;
    public List<string> BannerEarned = new();
    /// Standards taken from lords, and times yours was lost to a realm and not yet won back (BN7).
    public List<TakenStandard> Standards = new();
    public List<int> StandardLostTo = new();
}

/// The captain's painted face as chosen in the creator (PortraitPainter numbers: cut 0 short .. 4 bald, beard 0 none, 1 full,
/// 2 moustache, 3 forked; eye, brow, nose, jaw and scar as `Face`).
public sealed class CaptainLook
{
    public int Cut, Beard = 1, Eye, Brow = 1, Nose = 1, Jaw = 1, Scar;
    /// The body (0..1 each, 0.5 = the average of the people you were born among; `Physique.FromSliders`): height, breadth of
    /// shoulder and weight.
    public float Height = 0.5f, Breadth = 0.5f, Heft = 0.5f;
}

/// The captain's kit: gear ids from Data/gear.json worn in each slot, the second weapon ("" = none), and the gear bought
/// (free gear is always yours and is not listed).
public sealed class CaptainKit
{
    public string Weapon = "worn_blade", Side = "", Shield = "no_shield", Body = "tunic", Helm = "bare_head", Horse = "on_foot";
    /// Old saves only: the gear ids owned before pieces were things; `Campaign.MigrateGear` moves them into `CaptainState.Baggage`.
    public List<string> Owned = new();
    /// Specific item instance ids worn per slot (optional; falls back to first matching Def in Baggage for old saves).
    public Dictionary<string, int> WornIds = new();
    public IEnumerable<string> Worn => new[] { Weapon, Side, Shield, Body, Helm, Horse }.Where(id => id != "");
}

/// How much of the news the feed shows: only what touches you and your men, that plus the realm's news (the default), or all of it.
public enum LogLevel { Yours, Notable, Everything }

public sealed class LogEntry
{
    public double At;
    public string Text = "";
    /// The least log level that shows it (saves from before levels read as Notable).
    public LogLevel Level = LogLevel.Notable;
}

/// A campaign buff: an effect id (Data/effects.json) and the hour it ends.
public sealed class Buff
{
    public string Effect = "";
    public double Until;
}

public sealed class CampaignState
{
    /// Version 4 is the campaign overhaul (troop stacks and everything after): older saves are refused, not migrated.
    public const int CurrentVersion = 4;
    public const string TooOld = "this save is from before the campaign overhaul and cannot be loaded";
    public int Version = CurrentVersion, Seed, NextId = 1, UnpaidWeeks;
    /// Ids of named men (L1), counted apart from NextId so naming men moves no other id.
    public int NextSoldier = 1;
    /// Every named man your companies have lost (L3), never trimmed.
    public List<Soldier> Fallen = new();
    /// Cairns over your named men where they fell (docs/archive/COMPANY.md C7), at most `Campaign.MaxCairns`; captains who died
    /// in the field (the opt-in rule `CaptainDeath`, set from the settings for new campaigns).
    public List<Cairn> Cairns = new();
    /// Your last battle and the named men in it, for the party screen (docs/archive/COMPANY.md C8); null before your first.
    public LastFight? LastFight;
    public List<DeadCaptain> DeadCaptains = new();
    public bool CaptainDeath;
    /// The named men you may mention after the last won battle (C4); emptied by a mention or the next battle.
    public List<int> MentionPool = new();
    /// Villages a pensioned man went home to (C4): their recruits come a little readier.
    public List<string> Pensioned = new();
    /// You retired on the company's legend (L7), and how many captains have led it since you began (handing over).
    public bool Retired;
    public int Generation;
    /// Nothing hunts you before this hour: the first days, and after you are beaten (Campaign/Raids.cs).
    public double MercyUntil;
    /// Your last fought battle's deployment, by company (docs/archive/COMBAT_QOL.md Q6), whether to start the next one from it, and
    /// your control groups in battle (digit -> company ids).
    public List<DeploySpot> LastDeploy = new();
    public bool DeployAsLast = true;
    public Dictionary<int, List<int>> ControlGroups = new();
    /// Preferred order of commanded companies on the battle roster (company ids) and custom division hotkeys (company id -> key).
    public List<int> DivisionOrder = new();
    public Dictionary<int, string> DivisionBinds = new();
    /// How far the provinces of this save's map reach (WorldMap.Extent for new campaigns; older saves have their own).
    public float MapExtent = WorldMap.PreviousExtent;
    /// The land you have seen, a bit a cell (FogOfWar.cs); empty until first looked at.
    public byte[] Explored = Array.Empty<byte>();
    /// How the map lays out its realms (WorldMap.Layout): saves from before docs/archive/WORLD.md W1 have none and keep the old bands.
    public int Layout = WorldMap.LegacyLayout;
    /// How many realms Data/factions.json held when the campaign began (older saves: three). Realms past it are founded in play.
    public int DataRealms = 3;
    public double Hours;
    public ulong Rng;
    /// The roll's own stream (L1), so naming men never moves the campaign's main draws.
    public ulong RollRng;
    /// The knight orders' own random stream (docs/archive/KNIGHT_ORDERS.md), so they move nothing else's draws.
    public ulong OrderRng;
    /// The houses' stream (families, births, deaths, marriages; Campaign/Houses.cs).
    public ulong KinRng;
    /// The events' stream (Rng.Events): the director, casts and checks, so a new event never moves the world's dice.
    public ulong EventRng;
    /// The living-world stream (Rng.World): gatherings, tournaments, dice, auctions, hunts, vigils.
    public ulong WorldRng;
    /// The intrigue stream (Rng.Intrigue; NH5-NH6): secrets, rumours, plots, so intrigue never moves other dice.
    public ulong IntrigueRng;
    /// Lords' secrets (NH5, Campaign/Intrigue.cs).
    public List<Secret> Secrets = new();
    /// Last day a tavern whisper was bought (cooldown per realm, NH5).
    public int LastWhisperDay = -100;
    /// The noble houses (Campaign/Houses.cs).
    public List<House> Houses = new();
    /// The knight orders (docs/archive/KNIGHT_ORDERS.md 4), made on load for saves from before them.
    public List<OrderState> Orders = new();
    /// The order you founded (K8); null until then.
    public FoundedOrder? OwnOrder;
    public float Gold, LastWeekBalance;
    /// Goods from the field you carry to sell (kind id -> lots; Campaign/Goods.cs).
    public SortedDictionary<string, int> Goods = new();
    /// Monotonic id for GearItem instances in baggage and keep vaults (Campaign/Storage.cs).
    public int NextItemId = 1;
    public bool Ironman, GameOver;
    /// The campaign's save folder (Campaign/Saves.cs), given on its first save and set from the folder on load.
    public string CampaignId = "";
    /// Why the campaign ended ("" = the Ironman captain was not ransomed), and whether it was won (5.5; play may go on).
    public string EndReason = "";
    public bool Won;
    public List<War> Wars = new();
    /// Lords' armies in the field (LordArmies.cs).
    public List<LordArmy> Armies = new();
    public CaptainState Captain = new();
    public List<Party> Parties = new();
    /// Sites (docs/archive/SIDE_CONTENT.md S2): when each can be used again (campaign hours; absent = now), the ones you have
    /// been to, and the site you are riding to (-1 = none).
    public Dictionary<int, float> SiteUntil = new();
    public List<int> SitesSeen = new();
    public int GoalSite = -1;
    public List<Settlement> Settlements = new();
    public List<Province> Provinces = new();
    public List<FactionState> Factions = new();
    /// Ongoing AI-vs-AI battles simulated incrementally on the map (Campaign/Skirmishes.cs).
    public List<MapSkirmish> Skirmishes = new();
    /// Monster parties you have tracked via contracts or rumours (docs/pre-demo/THE_WILD.md WI4: quarry edge in battle).
    public HashSet<int> TrackedQuarries = new();
    /// The Underlain and their stones (Underlain.cs).
    public List<Binding> Bindings = new();
    public List<LogEntry> Log = new();
    public List<Contract> Contracts = new();   // the contracts you have accepted
    /// The quests screen (docs/archive/PLAYTEST.md PT3): finished and failed quests, oldest first; and the one pinned to the HUD (-1: none).
    public List<QuestRecord> QuestHistory = new();
    public int PinnedQuest = -1;
    /// The last day a brigand king was abroad (0 = never): the next waits `Balance.BrigandKingGap` days after it.
    public int KingSeenDay;
    /// The day the brigand king abroad was crowned: his host's quality and his early safety count from it.
    public int KingCrownedDay;
    /// First-campaign interactive tutorial progress (-1 = inactive/done, 0..4 = active step; Campaign/Tutorial.cs).
    public int TutorialStep = -1, TutorialBanditId = -1, TutorialStartMen, TutorialWins, TutorialUpgrades;
    public float TutorialStartFood;
    /// The storyline (Campaign/Story.cs): false in the sandbox. The step you are on, the steps done, whether the step's
    /// scene has been raised, and what has been counted since the step began.
    public bool Story, StorySceneShown;
    public string StoryStep = "";
    public List<string> StoryDone = new();
    public Dictionary<string, int> StoryCounts = new();
    /// Diplomacy (F7): alliances, gold owed under terms, the record of treaties (newest last), and the marshal's summons to you.
    public List<Pact> Pacts = new();
    public List<Payment> Payments = new();
    public List<string> Treaties = new();
    public Summons? Summons;
    /// Events (docs/pre-demo/EVENTS.md): the one waiting for your answer, the quiet before the director may draw another,
    /// and when each last fired.
    public PendingEvent? Event;
    public float NextEvent = 72;
    public Dictionary<string, float> EventsFired = new();
    /// Events the world raised while another waited, and follow-ups due later (EV1, EV2); drained before anything is drawn.
    public List<QueuedEvent> EventQueue = new();
    /// What you chose in each event, newest last (read by the `chose:` and `seen:` conditions).
    public List<EventMemory> EventHistory = new();
    /// The director's memory of the moments it has seen: the place you were last at, the province, the day of the last camp,
    /// the battle it last answered (Campaign/EventDirector.cs).
    public int EventPlace = -1, EventProvince = -1;
    /// Causes not yet answered (cause -> hour) and the figures last seen, to notice a change (Campaign/EventDirector.cs).
    public Dictionary<string, float> EventCauses = new(), EventWatch = new();
    public bool LastBattleWon;
    public float EventBattle = -9999;
    /// Grave fields of big battles whose dead were not buried (docs/archive/CREATURES.md phase 5): one may rise as an undead host.
    public List<Grave> Graves = new();
    public float LastSummons = -1000;
    public int LastBattleFoe = -1;             // the last party you defeated (for hunt contracts)
    /// All party IDs defeated by the player (reliable contract credit even across multiple fights in one hour).
    public HashSet<int> DefeatedFoes = new();
    /// Tavern economy & rumour impact: warmed rooms, innkeeper tip cooldowns, actionable battle intel, and hidden leads.
    public Dictionary<int, float> TavernWarmUntil = new();
    public Dictionary<int, float> TavernTippedUntil = new();
    public List<RumorIntel> Intel = new();
    public List<HiddenLead> Leads = new();
    public float LastBattleAt = -9999;         // when you last fought (the after_battle events, S6)
    /// Things the events remember (a "flag:name" effect sets name to the hour; read by the `flag:name` condition).
    public Dictionary<string, float> Flags = new();
    /// Your deeds for the chronicle and the end summary (S7), what you did counted by kind, and a watchtower's long view.
    public List<LogEntry> Deeds = new();
    public List<int> SitesVisited = new();
    /// Effects on your company for a while (docs/archive/COMPANIONS_MAGIC.md A5): a shrine's blessing, a feast, hunger, a rite.
    /// Carried into every battle until they end (Campaign/Buffs.cs).
    public List<Buff> Buffs = new();
    /// Omen (C2): craft draws it; it fades a point a day and, past thresholds, draws ill events.
    public float Omen;
    /// The day after your last camp rite (one a day), and the relic you carry with its charges (Campaign/Rites.cs).
    public int RiteDay, RelicCharges;
    public bool Relic;
    public Dictionary<string, int> Tally = new();
    /// Favours (Campaign/Favours.cs): men lent you, crowns borrowed, realms that let you pass and lords who gave their word (until).
    public List<LentMen> Lent = new();
    public List<Loan> Loans = new();
    public SortedDictionary<int, float> Passage = new(), Parole = new();
    public float FarSightUntil;
    /// The Sky-Sworn's word is good until this hour (OrderJobs.cs).
    public float WordUntil;
    /// Lords, companions, wanderers and you (F3); CaptainChar is your own record.
    /// Wells consecrated or bound, by site id (docs/archive/ARCANA.md AR2); the rest are as the map made them.
    public Dictionary<int, WellMark> WellMarks = new();
    /// Workings on the map (docs/archive/ARCANA.md AR7): the day each province was last blighted, and until when its dead are calmed.
    public Dictionary<int, int> Blights = new();
    public Dictionary<int, double> Calmed = new();
    public List<Character> Characters = new();
    public int CaptainChar = -1;
    /// The day a man last earned a name in battle (names are hard won).
    public int NamedDay;
    /// World crisis state (docs/pre-demo/THE_WILD.md WI8) and regions that have spawned a legendary apex (WI7).
    public WorldCrisis Crisis = new();
    public HashSet<string> LegendRegions = new();
    /// The captain's earned Legend Verses (docs/pre-demo/LEGENDS.md LG1) and whether this run has sealed into legends.json.
    public List<LegendVerse> Verses = new();
    public bool LegendSealed;
    /// Snapshot of active past Legends loaded at Campaign.New (LG4: deterministic per save even if legends.json changes later).
    public List<SealedLegend> WorldLegends = new();
    /// Ids of past Legends whose monuments were visited or whose relics were claimed in this campaign.
    public HashSet<string> LegendMonumentsVisited = new();
    public HashSet<string> LegendRelicsClaimed = new();
    /// Living World Gatherings (docs/pre-demo/LIVING_WORLD.md): scheduled & active tournaments, hunts, feasts, fairs, pilgrimages.
    public int NextGatheringId = 1;
    public List<WorldGathering> Gatherings = new();
    /// Reigning tournament champion per realm culture (culture people id -> Character id).
    public Dictionary<string, int> RealmChampions = new();
    public float NextGatheringAt;
    /// Town practice arena paid-bout cooldowns (settlement id -> next hour), smuggling cooldowns, and Brinemere Proving pay bonus.
    public Dictionary<int, float> ArenaPaidAt = new();
    public Dictionary<int, float> SmuggleUntil = new();
    public float MercPayBonusUntil;

    static readonly JsonSerializerOptions Json = new() { IncludeFields = true, WriteIndented = true };

    public string Serialize() => JsonSerializer.Serialize(this, Json);

    public static CampaignState Deserialize(string json)
    {
        // Read the version on its own first: an old save's shape no longer matches these classes.
        using (var doc = JsonDocument.Parse(json))
        {
            int v = doc.RootElement.TryGetProperty("Version", out var ve) && ve.TryGetInt32(out int vi) ? vi : 0;
            if (v < CurrentVersion) throw new InvalidDataException(TooOld);
            if (v > CurrentVersion) throw new InvalidDataException($"save version {v} is newer than this build reads ({CurrentVersion})");
        }
        var state = JsonSerializer.Deserialize<CampaignState>(json, Json) ?? throw new InvalidDataException("empty save");
        MigrateLegacyTroops(state);
        DropCutOrders(state);
        return state;
    }

    /// A save that names a knight order no longer in Data/orders.json (the Burning Falcon) forgets it.
    static void DropCutOrders(CampaignState s)
    {
        static string Kept(string id) => id == "" || id != "ashen" && KnightOrders.Find(id) != null ? id : ""; // Tarn is a realm, not an order
        s.Orders.RemoveAll(o => Kept(o.Id) == "");
        foreach (var c in s.Characters) c.Order = Kept(c.Order);
        foreach (var p in s.Parties) p.KnightOrder = Kept(p.KnightOrder);
    }

    static string MapLegacyTroop(string id, string culture)
    {
        if (id == "" || Troops.Has(id)) return id;
        string cul = culture != "" && culture != Ironfield.Factions.Common ? culture : "azure";
        return Troops.Resolve(id switch
        {
            "levies" => Ironfield.Factions.Root(cul),
            "shieldmen" => "manor_foot",
            "spearrunners" => "shire_billmen",
            "bowmen" => "commons_bowmen",
            "outriders" => "march_scouts",
            "lancers" => "brevon_lancers",
            "billmen" => "vespra_billmen",
            "acolytes" => Ironfield.Factions.MageRoot(cul),
            "esquires" => Ironfield.Factions.NobleFoot(cul),
            "mounted_esquires" => Ironfield.Factions.NobleHorse(cul),
            _ => id,
        });
    }

    static void MigrateLegacyTroops(CampaignState s)
    {
        static void FixCompany(CompanyRecord co)
        {
            foreach (var st in co.Stacks) st.Troop = MapLegacyTroop(st.Troop, co.Culture);
            foreach (var r in co.Roll) r.Troop = MapLegacyTroop(r.Troop, co.Culture);
            // The old Qadir Household companies now train as ranged foot, even when their ids survived.
            if (co.Stacks.Count > 0 && co.Stacks.All(st => st.Troop is "ghulam_foot" or "faris_foot" or "mamluk_foot"))
                co.Role = Rules.TroopRole(co.Stacks[0].Troop);
        }
        foreach (var p in s.Parties)
        {
            foreach (var co in p.Companies) FixCompany(co);
            foreach (var pg in p.Prisoners) pg.Troop = MapLegacyTroop(pg.Troop, "");
        }
        foreach (var st in s.Settlements)
        {
            foreach (var co in st.Garrison) FixCompany(co);
            foreach (var co in st.Mercenaries) FixCompany(co);
        }
    }

    public static string SaveDir => Environment.GetEnvironmentVariable("IRONFIELD_SAVES") is { Length: > 0 } d ? d
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Ironfield", "saves");

    /// Write to a temporary file first and keep the previous save as .bak, so a crash mid-save never loses a campaign.
    /// Where saves go is `Saves` (Campaign/Saves.cs): a folder a campaign.
    public void SaveFile(string p)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(p))!);
        string tmp = p + ".tmp";
        File.WriteAllText(tmp, Serialize());
        if (File.Exists(p)) File.Copy(p, p + ".bak", true);
        File.Move(tmp, p, true);
    }

    /// True after Load had to fall back to the .bak file.
    public static bool RestoredFromBackup;

    /// Why the last Load returned null for a save that exists (an old or unreadable file), for the screens to show.
    public static string? LoadError;

    public static CampaignState? LoadFile(string p)
    {
        RestoredFromBackup = false;
        LoadError = null;
        if (!File.Exists(p)) { LoadError = "the save is gone"; return null; }
        try { return Deserialize(File.ReadAllText(p)); }
        catch (Exception e)
        {
            // A save from before the overhaul is refused outright (no migration, by design); a damaged one falls back to its backup.
            if (e.Message != TooOld && File.Exists(p + ".bak"))
            {
                Console.WriteLine($"save {p} unreadable ({e.Message}); restoring the backup");
                try { var back = Deserialize(File.ReadAllText(p + ".bak")); RestoredFromBackup = true; return back; }
                catch (Exception e2) { e = e2; }
            }
            LoadError = e.Message;
            Console.WriteLine($"save {p} not loaded: {e.Message}");
            return null;
        }
    }
}

/// Deterministic random numbers whose state lives in the save (System.Random cannot be saved). xorshift64*.
public sealed class Rng
{
    /// A stable mix of numbers into one (splitmix64 steps). Use it, never `HashCode.Combine` or `string.GetHashCode`, for
    /// anything the campaign decides by: those are seeded afresh in every process, so a loaded save, or the same seed run
    /// again, would get other weather, other battle seeds and other stock.
    public static int Mix(params int[] values)
    {
        ulong h = 0x9E3779B97F4A7C15UL;
        foreach (int v in values)
        {
            h ^= (uint)v;
            h += 0x9E3779B97F4A7C15UL;
            h = (h ^ (h >> 30)) * 0xBF58476D1CE4E5B9UL;
            h = (h ^ (h >> 27)) * 0x94D049BB133111EBUL;
            h ^= h >> 31;
        }
        return (int)(h ^ (h >> 32));
    }

    /// A stable number for a string (FNV-1a), for `Mix`.
    public static int Of(string s)
    {
        uint h = 2166136261;
        foreach (char ch in s) { h ^= ch; h *= 16777619; }
        return (int)h;
    }

    readonly CampaignState s;
    readonly bool roll, orders, kin, events, world, intrigue;
    public Rng(CampaignState state) { s = state; if (s.Rng == 0) s.Rng = 0x9E3779B97F4A7C15UL ^ (ulong)(uint)s.Seed; }
    /// The roll's own stream (CampaignState.RollRng), seeded apart from the main one.
    public Rng(CampaignState state, bool roll) : this(state) { this.roll = roll; if (roll && s.RollRng == 0) s.RollRng = 0xD1B54A32D192ED03UL ^ (ulong)(uint)s.Seed; }
    /// The knight orders' stream (CampaignState.OrderRng).
    public static Rng Orders(CampaignState state)
    {
        var r = new Rng(state, false, true);
        if (state.OrderRng == 0) state.OrderRng = 0xA0761D6478BD642FUL ^ (ulong)(uint)state.Seed;
        return r;
    }
    Rng(CampaignState state, bool roll, bool orders) : this(state) { this.roll = roll; this.orders = orders; }
    /// The houses' stream (CampaignState.KinRng).
    public static Rng Kin(CampaignState state)
    {
        var r = new Rng(state, false, false) { kinStream = true };
        if (state.KinRng == 0) state.KinRng = 0xE7037ED1A0B428DBUL ^ (ulong)(uint)state.Seed;
        return r;
    }
    bool kinStream { init => kin = value; }
    /// The events' stream (CampaignState.EventRng).
    public static Rng Events(CampaignState state)
    {
        var r = new Rng(state, false, false) { eventStream = true };
        if (state.EventRng == 0) state.EventRng = 0x8EBC6AF09C88C6E3UL ^ (ulong)(uint)state.Seed;
        return r;
    }
    bool eventStream { init => events = value; }
    /// The living-world stream (CampaignState.WorldRng).
    public static Rng World(CampaignState state)
    {
        var r = new Rng(state, false, false) { worldStream = true };
        if (state.WorldRng == 0) state.WorldRng = 0x6A09E667F3BCC909UL ^ (ulong)(uint)state.Seed;
        return r;
    }
    bool worldStream { init => world = value; }
    /// The intrigue stream (CampaignState.IntrigueRng; NH5-NH6).
    public static Rng Intrigue(CampaignState state)
    {
        var r = new Rng(state, false, false) { intrigueStream = true };
        if (state.IntrigueRng == 0) state.IntrigueRng = 0x517CC1B727220A95UL ^ (ulong)(uint)state.Seed;
        return r;
    }
    bool intrigueStream { init => intrigue = value; }

    public ulong NextU()
    {
        ulong x = intrigue ? s.IntrigueRng : world ? s.WorldRng : events ? s.EventRng : kin ? s.KinRng : orders ? s.OrderRng : roll ? s.RollRng : s.Rng;
        x ^= x >> 12; x ^= x << 25; x ^= x >> 27;
        if (intrigue) s.IntrigueRng = x; else if (world) s.WorldRng = x; else if (events) s.EventRng = x; else if (kin) s.KinRng = x; else if (orders) s.OrderRng = x; else if (roll) s.RollRng = x; else s.Rng = x;
        return x * 0x2545F4914F6CDD1DUL;
    }

    public float Float() => (NextU() >> 40) / (float)(1UL << 24);
    public int Next(int max) => max <= 0 ? 0 : (int)(NextU() % (ulong)max);
    public int Next(int min, int max) => min + Next(max - min);
    public float Range(float a, float b) => a + (b - a) * Float();
    public bool Chance(float p) => Float() < p;
    public T Pick<T>(IReadOnlyList<T> list) => list[Next(list.Count)];
}

/// Campaign balance numbers (Data/campaign.json overrides these defaults).
public sealed class Balance
{
    /// Fief buildings (F6); the built-in defaults when empty.
    public List<BuildingDef> Buildings = new();
    /// Veteran honours (F1); the built-in defaults when empty.
    public List<HonourDef> Honours = new();
    /// The captain's skill tree (F4); the built-in defaults when empty.
    public List<SkillDef> Skills = new();
    public float HourSeconds = 1.0f, FootSpeed = 8.25f, HorseSpeed = 13.5f, RoadBonus = 1.3f, Vision = 55, EncounterRadius = 3.5f, JoinRadius = 10;
    /// How much closer two AI parties must be before they fight (the player's own encounters use EncounterRadius).
    public float AiClashRadius = 5.5f;
    /// Ships (docs/archive/WORLDMAP.md WM7): map units an hour under sail, the master's fee, and the fare a man for each hundred units.
    public float ShipSpeed = 21, ShipFare = 10, ShipFareMan = 0.3f;
    public float StartGold = 300, StartRenown = 15;
    /// Wages by tier (docs/post-demo/TIERS.md TI0, TI4): a man's wage is figured from his `cost` bent toward `WageAnchor` by
    /// `WageCurve` (1 = his cost as it is; under 1 the dear troops cost less to keep and the cheap ones more). Hire prices keep `cost`.
    public float WageCurve = 0.45f, WageAnchor = 19;
    /// The share of the price difference a promotion into tier II and tier III costs; higher tiers pay all of it.
    public float PromoteRateT2 = 0, PromoteRateT3 = 0.6f;
    /// Share of upkeep a captain with no employer still takes in (spoils, village gifts).
    public float NoContractPay = 0.25f;
    public float UpkeepRate = 0.1f, FreeContractPay = 0.35f, ContractPay = 0.85f, VassalContractPay = 0.45f, LordContractPay = 0.25f, LootRate = 0.45f, LootCoinShare = 0.3f, RansomRate = 1, MercMarkup = 1.5f;
    public float WoundBase = 0.3f, WoundArmor = 40, WoundMin = 0.25f, WoundMax = 0.7f, CaptureChance = 0.5f, FledReturnOnDefeat = 0.7f;
    public float XpParticipation = 10, XpVictory = 1.5f, XpPerKillTier = 6;
    /// Your men learn this share of that (battles and drill): promotions are rarer, and each one is worth marking.
    public float PlayerXpRate = 0.45f;
    public float RenownPerVictory = 9, RenownStrengthDivisor = 75;
    /// What the captain's baggage carries (docs/archive/COMPANY.md C9): a base, and more for each spare horse (to six).
    public float BaggageBase = 20, BaggagePerHorse = 5, BaggagePerWagon = 25;
    public int WagonPrice = 350, MaxWagons = 4;
    /// Your hand on the roll (C4): the purse for a man you mention, and a pension for a man you send home.
    public int MentionPurse = 20, PensionCost = 40;
    /// What a company's senior named man's nature adds to its might in auto-resolve (docs/archive/COMPANY.md C2).
    public float NatureWeight = 0.05f;
    public float CompanySlotsBase = 10, MenBase = 20, MenRenownDivisor = 15;
    /// Men per company, party, band and garrison are this many times the base numbers below; per-man prices are divided by it.
    public float ArmyScale = 3;
    /// How much drill adds to a company's strength in auto-resolve (Rules.Might): x(1 + this x drill). Fought battles
    /// reward drill (docs/archive/MELEE.md D8); --agree measures it (5: equal-might fights one to four tiers apart near a coin toss).
    public float DrillWeight = 5;
    /// How much a tier V-VII troop's attack style and passive traits add to its strength in auto-resolve, per style rank
    /// (1-3 at tiers V-VII): x(1 + this x rank). --agree measures it (docs/archive/COMPANIONS_MAGIC.md D5).
    public float TraitWeight = 0.1f;
    /// What an aura tier adds to the side its holder leads in auto-resolve (you, or an order knight leading his army): x(1 +
    /// this x tier). Worth a company, never an army (docs/archive/KNIGHT_ORDERS.md 5.7, K6).
    /// The Underlain: drain a day from the world, and per working cast near a stone.
    public float BindingCreep = 0.35f, CastDrain = 1.5f;
    public float AuraWeight = 0.03f;
    /// How much the Tide (docs/archive/ARCANA.md AR3) moves a side's circles in auto-resolve: x(1 + mage share x this x (tide - 1)).
    public float TideWeight = 0.75f;
    /// A feast in town, crowns a man (docs/archive/COMPANIONS_MAGIC.md A5).
    public float FeastPerMan = 8;
    /// Named men a company keeps at most (L1), and how much more often a named man lives through what kills his stack (L2).
    public int RollSize = 6;
    /// Earning a name: kills by one man in one battle, the most named men your army keeps, and days between new names.
    public int NamedKills = 8, NamedMax = 12, NamedGapDays = 4;
    public float VeteranSurvival = 0.6f;
    /// Cohesion a company loses with each named man killed or lost (L3).
    public float FallenCohesion = 1.5f;
    public int VillageRecruitsMax = 8, LordsPerFaction = 8, BanditsMax = 28;
    /// Noble recruits (docs/pre-demo/NOBILITY.md N2): a castle's pool of esquires (times ArmyScale), the days between each new batch, the price against a levy's, the renown a house wants of you.
    public int NobleRecruitsMax = 4, NobleRefillDays = 3;
    public float NobleMarkup = 1.6f, NobleRenown = 140;
    /// A bandit band appears this many times a day while below BanditsMax (0-1) — the roll for each attempt.
    public float BanditSpawnChance = 0.85f;
    /// How many bands the world tries to raise each day (while under BanditsMax), so a big map fills up quickly.
    /// It scales with the map's area, so a bigger world stays populated: Campaign.BanditSpawnsWanted.
    public int BanditSpawnsPerDay = 2;
    /// Brigands near the player: the share of each day's bands raised near him, the min/max bands kept in his
    /// region, and how far "near" reaches in player sights (Campaign.BanditReach).
    public float BanditNearPlayer = 0.15f;
    /// No brigand king before this day, and this many days of peace between one and the next.
    public int BrigandKingDay = 90, BrigandKingGap = 120;
    /// His host: men joining a day and the most it holds (both before ArmyScale), and the days he is still rising.
    public int BrigandKingGrow = 2, BrigandKingMax = 157, BrigandKingRiseDays = 60;
    public int BanditNearMin = 5;
    public int BanditNearMax = 7;
    public float BanditNearRange = 2.5f;
    /// Lords per faction and bandit bands are quoted per the original 26-province map and multiply by how much world there
    /// is (Campaign.LordsWanted, Campaign.BanditsWanted), so a realm has as many parties as its ground needs.
    /// Bandit bands are rolled 1-3 strong, and gain a man for every this many days of campaign (they grow as you do).
    public int BanditBandMin = 5, BanditBandMax = 12;
    public float BanditGrowPerDays = 30;
    /// Legacy field kept for save/JSON compatibility; roaming bands scale from world/regional state, not the player.
    public float BanditWorth = 1.15f;
    /// The captain's skills (Skills.cs): points a spent Skill Point adds, Skill Points a level grants, the share of the use-based
    /// practice that sticks (1 = as it was), and the captain XP each point of skill raised by use is worth.
    public float SkillPerPoint = 2, SkillPractice = 0.25f, SkillXpPerPoint = 5;
    public int SkillPointsPerLevel = 1;
    public int BanditMenMin = 4, BanditMenMax = 22;
    public float BanditTierPerDays = 75;
    /// Daily chance (0-1) that a lord who sees no enemy province to raid marches to a neighbouring faction's front instead:
    /// how often the AI picks a fight on its own.
    public float LordAggression = 0.35f;
    public float HealField = 0.08f, HealTown = 0.25f, DrillCamp = 0.6f, DrillTown = 1.2f;
    /// The highest tier men may be promoted into away from a town or yard (docs/archive/HOLDS.md HD1).
    public int CampTier = 2;
    /// The castle's MUSTER (docs/archive/HOLDS.md HD2): the highest tier its yard trains, the castellan's cut on pooled recruits, the
    /// granary's reserve (garrison days kept back) and how many mouths a day of its stores feeds, the stables' stock and breeding.
    public int CastleYardTier = 4;
    public float MusterMarkup = 1.15f, GranaryReserve = 10, GranaryMouths = 60, CastleHorsesMax = 15, CastleHorsesWeek = 4;
    /// Villages and their castle (HD3): days of stores a whole village sends a week at prosperity 50 (scaled by it), how near
    /// its villages (km before Spread) the castellan rides out at brigands, and by how much his garrison must outweigh them.
    public float GranaryPrice = 0.8f, VillageFood = 2.5f, SallyReach = 14, SallyOdds = 1.5f;
    public float TownIncome = 150, CastleIncome = 90, VillageIncome = 40, LordWage = 1.3f;
    public float TruceDays = 30, BountyBandits = 90, BountyLord = 120;
    /// Goblin holdouts (docs/archive/CREATURES.md): how many per forest or hill province, the daily chance one is raised while
    /// under that, how far from any settlement, and (in base men, times ArmyScale) their size when raised, their cap,
    /// daily growth and when a boss appears. Raids leave every HoldoutRaidDays once the holdout has HoldoutRaidMen,
    /// with HoldoutRaidBand men, at a village within HoldoutRaidRange. Gold: hoard to start, per day and per raid.
    public float HoldoutsPerWildProvince = 0.45f, HoldoutSpawnChance = 0.45f, HoldoutClearance = 12;
    public float HoldoutStartMen = 10, HoldoutMaxMen = 45, HoldoutGrowPerDay = 0.7f, HoldoutBossMen = 25;
    public float HoldoutRaidDays = 2.5f, HoldoutRaidMen = 18, HoldoutRaidBand = 10, HoldoutRaidRange = 45;
    /// The events' director (docs/pre-demo/EVENTS.md EV1): days of quiet after an event (EventHeavyQuiet more after a weighty
    /// one), at most EventWeekCap drawn in seven days; the chance a grave cause (battle, death, pay, food) or a place draws
    /// one; after EventAmbientDays of silence the chance an hour of camp or road does.
    public float EventQuietMin = 1.5f, EventQuietMax = 3, EventHeavyQuiet = 1.5f, EventWeekCap = 3;
    public float EventCauseChance = 0.85f, EventPlaceChance = 0.4f, EventAmbientChance = 0.2f, EventAmbientDays = 4;
    /// A check (EV2): the odds of a score against a difficulty are 0.5 + (score - against) / EventCheckSpread, kept within
    /// EventCheckFloor and 1 - EventCheckFloor; the best and worst EventCheckEdge of each side are a great or an awful result.
    public float EventCheckSpread = 60, EventCheckFloor = 0.05f, EventCheckEdge = 0.2f;
    /// A holdout's host counts this many times its strength in an auto-resolved fight: it fights from its holes.
    public float HoldoutDefence = 2.5f;
    /// Days a realm's lords hunt a holdout after its raiders plunder one of their villages.
    public float HoldoutHuntDays = 6;
    public float HuntMusterDays = 4;
    /// Wolf packs: how many per forest province, the daily chance one appears while under that, and their size in base
    /// men (times ArmyScale; a wolf more for every 30 days), plus the dire wolf that leads each.
    public float WolfPacksPerForest = 0.45f, WolfSpawnChance = 0.15f, WolfPackMin = 4, WolfPackMax = 9;
    public float HoldoutStartHoard = 60, HoldoutHoardPerDay = 4, HoldoutRaidLoot = 40, BountyHoldout = 80;
    // Rare monsters (docs/archive/CREATURES.md phase 3): how many trolls, how many in each, the bounty on one.
    public float RareStart = 3, RareEvery = 60, RareMax = 8, RareSpawnChance = 0.3f, TrollMen = 2, BountyTroll = 300;
    /// A troll's weight in an auto-resolve by night and by day (a battle at night or noon shows the same).
    public float TrollNight = 1.0f, TrollDay = 0.85f;
    /// Creatures for you (phase 4): hounds a kennel breeds a week, and the most it keeps.
    public float KennelPerWeek = 4, KennelMax = 12;
    /// The chance a town's mercenary board offers ogres each week, and how many.
    public float OgreOfferChance = 0.05f, OgreMen = 1;
    /// The dead rise (phase 5): fallen men that make a grave field, how many days until it may rise, its nightly chance,
    /// the days before it rests for good, the chance a realm buries a battle's dead in its lands, the most undead hosts at once.
    public float GraveMin = 40, GraveRiseDays = 3, GraveRiseChance = 0.45f, GraveDays = 15, RealmBuryChance = 0.92f, UndeadMax = 3;
    /// An undead host: the share of a field's dead that rise as skeletons, its size bounds (times ArmyScale), the share of
    /// the fallen it raises after a win, what it hunts, its auto-resolve weight by night and by day, and its bounty.
    public float UndeadShare = 0.5f, UndeadMinMen = 10, UndeadMaxMen = 50, UndeadGrowShare = 0.3f, UndeadPreyAt = 1.1f, UndeadNight = 1.3f, UndeadDay = 0.8f, BountyUndead = 250;
    /// Spider nests (docs/archive/MONSTERS.md): how many per forest or fen province, the daily chance a missing one is spun,
    /// its spiders at first and at most (base men), and how many hatch a day. They raid like holdouts, by night.
    public float NestsPerWood = 0.2f, NestSpawnChance = 0.35f, NestStartMen = 6, NestMaxMen = 28, NestGrowPerDay = 0.5f;
    /// Cave bears: how many sleuths per hill or forest province, the daily chance a missing one wakes, bears in each
    /// (base men, a bear more every 90 days), and the bounty.
    public float BearsPerWild = 0.12f, BearSpawnChance = 0.1f, BearMen = 2, BountyBear = 120;
    /// Wyverns: how many at the start, one more every WyvernEvery days up to WyvernMax, the daily chance a missing one comes
    /// to roost, wyverns in each (base men), and the bounty.
    public float WyvernStart = 1, WyvernEvery = 75, WyvernMax = 4, WyvernSpawnChance = 0.25f, WyvernMen = 1, BountyWyvern = 450;
    /// The hourly chance a troll or wyvern with no prey in sight picks a village to ravage.
    public float MonsterRavageChance = 0.3f;
    /// Villages burn (Campaign/Raids.cs): hours a sack takes, days the ashes last, how often a band looks for a village and
    /// how far, and the most of all villages in ashes at once. Boldness scales what brigands dare; mercy is the days after a
    /// start or a defeat that nothing hunts you.
    public float RaidHours = 12, RaidBurnDays = 25, RaidEveryDays = 5, RaidRange = 40, RaidBurntShare = 0.25f, OutlawBoldness = 1.25f, MercyDays = 4;
    public float HorseCostRate = 0.5f;

    static Balance? loaded;
    public static Balance Get()
    {
        if (loaded != null) return loaded;
        loaded = new Balance();
        foreach (var dir in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
        {
            var p = Path.Combine(dir, "Data", "campaign.json");
            if (!File.Exists(p)) continue;
            loaded = JsonSerializer.Deserialize<Balance>(File.ReadAllText(p), new JsonSerializerOptions { IncludeFields = true, ReadCommentHandling = JsonCommentHandling.Skip })!;
            break;
        }
        return loaded;
    }
}

/// One culture's name pools.
public sealed class CultureNames
{
    public List<string> Places = new(), Lords = new(), Men = new(), Ladies = new();
}

/// Name lists (Data/names.json).
public sealed class Names
{
    public List<string> Places = new(), Lords = new(), Epithets = new(), Bandits = new(), Sergeants = new(), Prefixes = new(), Suffixes = new(), Ladies = new();
    public Dictionary<string, List<string>> Nouns = new();
    /// Each culture's own places and lords (docs/archive/SIDE_CONTENT.md S1).
    public Dictionary<string, CultureNames> Cultures = new();

    public List<string> PlacesOf(string culture) => Cultures.TryGetValue(culture, out var c) && c.Places.Count > 0 ? c.Places : Places;
    public List<string> LordsOf(string culture) => Cultures.TryGetValue(culture, out var c) && c.Lords.Count > 0 ? c.Lords : Lords;
    /// Common soldiers' names of a culture (L1); the sergeants' list when it has none.
    public List<string> MenOf(string culture) => Cultures.TryGetValue(culture, out var c) && c.Men.Count > 0 ? c.Men : Sergeants;
    /// Women's names of a culture (docs/archive/LORDS.md LD0); the common list when it has none.
    public List<string> LadiesOf(string culture) => Cultures.TryGetValue(culture, out var c) && c.Ladies.Count > 0 ? c.Ladies : Ladies;

    static Names? loaded;
    public static Names Get()
    {
        if (loaded != null) return loaded;
        foreach (var dir in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
        {
            var p = Path.Combine(dir, "Data", "names.json");
            if (!File.Exists(p)) continue;
            return loaded = JsonSerializer.Deserialize<Names>(File.ReadAllText(p), new JsonSerializerOptions { IncludeFields = true, PropertyNameCaseInsensitive = true })!;
        }
        throw new FileNotFoundException("Data/names.json not found");
    }
}
