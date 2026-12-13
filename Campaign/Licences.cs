using Microsoft.Xna.Framework;

namespace Ironfield;

/// You and the knight orders: a licence, not an oath. Do jobs for an order, win its trial duel and pay the fee; then its
/// chapter house lets you take and train its troops. Three ranks; the highest may ask for one of its armies. You serve
/// whoever you like and may hold several. Kept by a yearly fee, suspended while your realm is at war with the order's,
/// lost only by fighting its men.
public sealed partial class Campaign
{
    public static readonly string[] LicenceRanks = { "Unlicensed", "Licensed", "Trusted", "Honoured" };
    /// Jobs done for an order that each rank needs (index = rank). Honoured also needs a hard one.
    public static readonly int[] LicenceJobs = { 0, 2, 7, 17 };
    public const int LicenceFee = 400, RenewFee = 200, LicenceDays = 120;
    /// How long a requested army rides with you, and how often it may be asked (days).
    public const int AidDays = 7, AidEvery = 30;
    /// Brothers the chapter spares you at a time, and how often (days).
    public const int LevyMen = 4;
    public const float LevyDays = 7;

    /// The trial you asked for at a chapter house, for the map screen to start (as `Lists` starts a tournament).
    public string? TrialPending;

    /// Your realm and the order's are at war: its licence does nothing until peace.
    public bool Suspended(OrderState o) => FactionsAtWar(Captain.Contract, o.Patron);
    public bool Lapsed(OrderState o) => o.Licence > 0 && S.Hours >= o.PaidUntil;
    /// The rank you can use today (0: none, lapsed or suspended).
    public int Privilege(OrderState o) => o.Gone || Lapsed(o) || Suspended(o) ? 0 : o.Licence;
    public int Privilege(string order) => OrderById(order) is OrderState o ? Privilege(o) : 0;
    public int BestLicence => S.Orders.Select(Privilege).DefaultIfEmpty(0).Max();
    public float StandingWith(string order) => OrderById(order)?.Standing ?? 0;

    internal void RaiseStanding(string order, float by)
    {
        if (by > 0) by *= 1 + Gift("standing");
        if (OrderById(order) is OrderState o) o.Standing = Math.Clamp(o.Standing + by, -100, 100);
    }

    /// The order whose chapter house is this town, if any.
    public OrderState? ChapterAt(Settlement s) => S.Orders.FirstOrDefault(o => !o.Gone && o.Chapter == s.Id);

    // ---- the trial and the licence ----

    /// Why this order will not set you its trial, or null.
    public string? CannotSeekTrial(string order)
    {
        var o = OrderById(order);
        if (o == null || o.Gone) return "THAT ORDER IS GONE";
        if (S.OwnOrder != null) return "YOU LEAD AN ORDER OF YOUR OWN";
        if (o.Licence > 0) return "YOU HOLD ITS LICENCE ALREADY";
        if (Suspended(o)) return $"YOU SERVE A REALM AT WAR WITH {FactionNames[o.Patron].ToUpperInvariant()}";
        if (o.Jobs < LicenceJobs[1]) return $"DO THEIR WORK FIRST ({o.Jobs} OF {LicenceJobs[1]} JOBS)";
        if (S.Gold < LicenceFee) return $"THE LICENCE COSTS {LicenceFee} CROWNS";
        if (S.Hours < Captain.WoundedUntil) return "YOU ARE TOO HURT TO FIGHT";
        return null;
    }

    /// The order's knight who tests you: a knight-brother, more than a match for a green captain.
    public static UnitType TrialKnight() => Troops.Leader(2, plate: true);

    /// The trial: a duel in the chapter's yard with one of its knights.
    public BattleSetup PrepareTrial(string order)
    {
        var def = KnightOrders.Get(order);
        var o = OrderById(order)!;
        var setup = new BattleSetup { EnemyName = $"A knight of {def.Short}", Trial = order };
        setup.Seed = Rng.Mix(S.Seed, (int)(S.Hours * 4), Rng.Of(order) & 0xffff, 93);
        setup.Player = new ArmySpec("You", 0, new List<Company>());
        setup.Enemy = new ArmySpec(setup.EnemyName, 0, new List<Company>());
        int mine = Style.PaletteOf(Math.Max(0, Captain.Contract)), his = Style.PaletteOf(o.Patron);
        setup.Options = new BattleOptions
        {
            Duel = true, Cap = 10, Scouted = true,
            EnemyLeader = TrialKnight(), EnemyDamage = Settings.Current.EnemyDamage,
            Ground = TerrainParams.Lists, Weather = new Weather(11),
            Palette = new[] { mine, his == mine ? 3 : his },
        }.WithCaptain(Captain);
        return setup;
    }

    /// Without a fight (the stand-in captain, or a quick resolve): your skill at arms and your aura decide.
    public BattleReport AutoTrial(string order)
    {
        bool won = rng.Chance(0.25f + Skill("Arms") / 250f + 0.1f * AuraInBattle);
        return FinishTrial(new BattleResult(won ? 0 : 1, 0, new List<CompanyResult>(), LeaderFate.Unhurt, LeaderFate.Unhurt, 0), order);
    }

    /// After the trial: won, you buy the licence; lost, they think a little better of you for trying, and you nurse a wound.
    BattleReport FinishTrial(BattleResult r, string order)
    {
        bool won = r.Winner == 0;
        var def = KnightOrders.Get(order);
        var skillsBefore = new Dictionary<string, float>(Captain.Skills);
        Practise("Arms", (won ? 2 : 1) + (r.Parries + r.Ripostes) * 0.15f);
        AuraAfterDuel(r, won, $"a knight of {def.Short}");
        if (won) Grant(order);
        else
        {
            RaiseStanding(order, 2);
            Captain.WoundedUntil = MathF.Max(Captain.WoundedUntil, (float)S.Hours + 24 * 2);
            Log($"The knight of {def.Short} puts you down in the yard. You may try again when you are healed.");
        }
        var fate = won ? LeaderFate.Unhurt : LeaderFate.Wounded;
        Report = new BattleReport(won, $"The trial of {def.Short}", new List<CompanyReport>(), 0, 0, 0, 0, 0, fate) { Rises = Skills.Rises(Captain, skillsBefore), Aura = TakeAuraNews() };
        return Report;
    }

    /// Pay the fee and take the licence, at its first rank.
    internal void Grant(string order)
    {
        if (OrderById(order) is not OrderState o) return;
        var def = KnightOrders.Get(order);
        S.Gold = Math.Max(0, S.Gold - LicenceFee);
        o.Licence = 1;
        o.PaidUntil = (float)S.Hours + LicenceDays * 24;
        if (Captain.Rival < 0) DrawRival(def);
        Deed($"{def.Name} grants you its licence.", "oaths");
        AudioEngine.Current?.PlayStinger("sting_oath");
    }

    /// Why you may not rise a rank with this order, or null.
    public string? CannotRise(string order)
    {
        if (OrderById(order) is not { Licence: > 0 } o) return "YOU HOLD NO LICENCE";
        if (Suspended(o)) return "SUSPENDED WHILE YOUR REALMS ARE AT WAR";
        if (Lapsed(o)) return "RENEW YOUR LICENCE FIRST";
        if (o.Licence >= LicenceRanks.Length - 1) return "THERE IS NO HIGHER RANK";
        int next = o.Licence + 1;
        if (o.Jobs < LicenceJobs[next]) return $"NEEDS {LicenceJobs[next]} JOBS (YOU HAVE {o.Jobs})";
        if (next == 3 && o.HardJobs < 1) return "NEEDS A HARD JOB: A GREAT BEAST OR A HOST";
        return null;
    }

    /// Rise a rank with an order (at its chapter house); returns null or why not.
    public string? Rise(string order)
    {
        if (CannotRise(order) is string why) return why;
        var o = OrderById(order)!;
        o.Licence++;
        Captain.Renown += 5 * o.Licence;
        Deed($"{KnightOrders.Get(order).Name} names you {LicenceRanks[o.Licence]}.", "oaths");
        return null;
    }

    /// Pay another year on a licence.
    public string? Renew(string order)
    {
        if (OrderById(order) is not { Licence: > 0 } o) return "YOU HOLD NO LICENCE";
        if (S.Gold < RenewFee) return $"NEEDS {RenewFee} CROWNS";
        S.Gold -= RenewFee;
        o.PaidUntil = MathF.Max(o.PaidUntil, (float)S.Hours) + LicenceDays * 24;
        return null;
    }

    /// The licence torn up: its rank and your jobs with it.
    internal void Revoke(OrderState o)
    {
        o.Licence = o.Jobs = o.HardJobs = 0;
        o.AidParty = -1;
    }

    // ---- jobs ----

    /// After a battle with you in it: fight an order's men (outside a war) and its licence is gone; beat what it hunts, or
    /// its realm's enemies, and it thinks the better of you.
    internal void OrderAfterBattle(bool won, List<Party> foes)
    {
        foreach (var o in S.Orders.Where(o => !o.Gone))
        {
            var def = KnightOrders.Get(o.Id);
            if (foes.Any(f => f.KnightOrder == o.Id))
            {
                RaiseStanding(o.Id, -10);
                if (!Suspended(o) && (o.Licence > 0 || o.Jobs > 0))
                {
                    if (o.Licence > 0) Deed($"You raise steel against {def.Short}. Your licence is torn up.", "oaths");
                    Revoke(o);
                }
                continue;
            }
            if (!won) continue;
            bool hunted = foes.Any(f => Hunted(def, f));
            if (!hunted && !foes.Any(f => FactionsAtWar(o.Patron, SideOf(f)))) continue;
            RaiseStanding(o.Id, hunted ? 3 : 2);
        }
        WolfShare(won, foes);
        CrusadeWon(won, foes);
    }

    void JobDone(OrderState o, bool hard)
    {
        o.Jobs++;
        if (hard) o.HardJobs++;
        int next = o.Licence + 1;
        if (next < LicenceRanks.Length && o.Jobs == LicenceJobs[next])
            Log(o.Licence == 0 ? $"{KnightOrders.Get(o.Id).Name} has heard of your work. Seek their trial at their chapter house."
                : $"You have done enough work for {KnightOrders.Get(o.Id).Short} to rise. Go to their chapter house.");
    }

    /// Is this party what the order hunts?
    static bool Hunted(OrderDef def, Party f) => def.Hunts switch
    {
        "undead" => f.Breed == "undead",
        "monsters" => f.Kind == PartyKind.Monster,
        "bandits" => f.Kind == PartyKind.Bandit,
        _ => false,
    };

    // ---- the chapter house and the army ----

    /// A few of the order's own troop, of your rank, from its chapter; returns null or why not.
    public string? RecruitBrothers(Settlement s)
    {
        if (ChapterAt(s) is not OrderState o || Privilege(o) < 1) return "YOU HOLD NO LICENCE HERE";
        if (S.Hours < o.NextLevy) return $"THE CHAPTER HAS NO BROTHERS TO SPARE FOR {(o.NextLevy - S.Hours) / 24:0} DAYS";
        string troop = BrotherTroop(o);
        int price = BrothersPrice(o);
        if (S.Gold < price) return $"NEEDS {price} CROWNS";
        string role = Rules.TroopRole(troop);
        var into = Player.Companies.FirstOrDefault(c => c.Troop == troop && Rules.Room(c, troop) >= Scaled(LevyMen));
        if (into == null && Player.Companies.Count >= Slots) return "NO FREE COMPANY";
        if (Scaled(LevyMen) > RoomForMen) return "PARTY IS FULL";
        S.Gold -= price;
        if (into == null) Player.Companies.Add(NewCompany(troop, role, Scaled(LevyMen), 0, s));
        else Enlist(into, troop, Scaled(LevyMen), s);
        o.NextLevy = (float)S.Hours + LevyDays * 24;
        Log($"{Scaled(LevyMen)} brothers of {KnightOrders.Get(o.Id).Short} ride with you.");
        return null;
    }

    public int BrotherMen => Scaled(LevyMen);
    public string BrotherTroop(OrderState o) => KnightOrders.Get(o.Id).Troops[Math.Clamp(o.Licence - 1, 0, 2)];
    public int BrothersPrice(OrderState o) => (int)(Scaled(LevyMen) * Rules.PerMan(20 * Troops.Get(BrotherTroop(o)).Tier));

    /// Why this order will send you no army, or null.
    public string? CannotRequestAid(string order)
    {
        if (OrderById(order) is not OrderState o || Privilege(o) < 3) return "ONLY THE HONOURED MAY ASK FOR AN ARMY";
        if (S.Hours < o.NextAid) return $"THEY CANNOT SPARE ONE FOR {(o.NextAid - S.Hours) / 24:0} DAYS";
        if (!OrderParties(o.Id).Any(p => !p.Down && p.BattleId < 0)) return "THEY HAVE NO ARMY IN THE FIELD";
        return null;
    }

    /// One of the order's armies, the nearest, rides with you for a week.
    public string? RequestAid(string order)
    {
        if (CannotRequestAid(order) is string why) return why;
        var o = OrderById(order)!;
        o.NextAid = (float)S.Hours + AidEvery * 24;
        SendArmy(o, AidDays);
        return null;
    }

    /// The order's nearest free army joins you for some days.
    void SendArmy(OrderState o, int days)
    {
        var p = OrderParties(o.Id).Where(p => !p.Down && p.BattleId < 0).OrderBy(p => Vector2.Distance(p.Pos, Player.Pos)).ThenBy(p => p.Id).First();
        o.AidParty = p.Id;
        o.AidUntil = (float)S.Hours + days * 24;
        p.TaskUntil = 0;
        Log($"{p.Name} of {KnightOrders.Get(o.Id).Short} rides to join you for {days} days.");
    }
}
