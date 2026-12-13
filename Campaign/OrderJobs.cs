using Microsoft.Xna.Framework;

namespace Ironfield;

/// The orders' work (docs/README "Knight orders"): each chapter posts one job of its own kind, which earns the licence and its
/// ranks, and each order does one thing for any traveller: the Pyre's surgeons, the Wolfsworn's bounty, the Lanterns for hire
/// and the Far Wing's word of where armies and beasts are.
public sealed partial class Campaign
{
    public const int JobDays = 15, HireDays = 7, HireFee = 300, WordFee = 100, WordDays = 3;
    public const float JobPay = 100;
    /// How near an order's army must be for its help to reach you (map units before the map's spread).
    const float LilyReach = 30, WolfReach = 60;

    bool OrderNear(string order, Vector2 at, float reach) =>
        S.Orders.Any(o => o.Id == order && !o.Gone && !Suspended(o)) && OrderParties(order).Any(p => !p.Down && Vector2.Distance(p.Pos, at) < reach * Map.Spread);

    // ---- the job ----

    public Contract? JobFor(string order) => S.Contracts.FirstOrDefault(c => c.Order == order);

    static string JobWork(string order) => order switch
    {
        "lily" => "RAIDERS AND THE DEAD", "wolf" => "BEASTS AND THEIR LAIRS", "lantern" => "BRIGANDS", _ => "WHAT IS OUT THERE: FIND IT AND COME BACK",
    };

    /// What the order's job is about, for its chapter house.
    public static string JobKind(string order) => JobWork(order);

    /// What the order would send you after: the nearest of its quarry, or (for the rank that needs it) the nearest hard one.
    Party? JobTarget(OrderState o, Vector2 from, out bool hard)
    {
        bool Raiding(Party p) => Sacking(p) != null;
        var quarry = S.Parties.Where(p => p != Player && !p.Down && o.Id switch
        {
            "lily" => p.Breed == "undead" || Raiding(p) || p.Kind == PartyKind.Bandit,
            "wolf" => p.Kind == PartyKind.Monster,
            "lantern" => p.Kind == PartyKind.Bandit,
            _ => (p.Kind == PartyKind.Monster || p.Kind == PartyKind.Lord && FactionsAtWar(o.Patron, p.Faction)) && !InSight(p.Pos),
        }).ToList();
        bool Hard(Party p) => p.Men >= Scaled(30) || p.Kind == PartyKind.Monster && Rules.HasBeasts(p);
        var pick = o.Licence == 2 && o.HardJobs == 0 ? quarry.Where(Hard).ToList() : new List<Party>();
        if (pick.Count == 0) pick = quarry;
        // The Bell goes first to whoever is burning a village, or to the dead.
        var best = pick.OrderBy(p => o.Id == "lily" && !(Raiding(p) || p.Breed == "undead") ? 1 : 0).ThenBy(p => Vector2.Distance(p.Pos, from)).ThenBy(p => p.Id).FirstOrDefault();
        hard = best != null && Hard(best);
        return best;
    }

    /// Why this order has no job for you, or null.
    public string? CannotTakeJob(string order)
    {
        if (OrderById(order) is not OrderState o || o.Gone) return "THAT ORDER IS GONE";
        if (Suspended(o)) return $"YOU SERVE A REALM AT WAR WITH {FactionNames[o.Patron].ToUpperInvariant()}";
        if (JobFor(order) != null) return "YOU HAVE THEIR JOB ALREADY (SEE QUESTS)";
        if (SettlementById(o.Chapter) is not Settlement ch || JobTarget(o, ch.Pos, out _) == null) return "THEY HAVE NOTHING FOR YOU NOW";
        return null;
    }

    public string? TakeJob(string order)
    {
        if (CannotTakeJob(order) is string why) return why;
        var o = OrderById(order)!;
        var def = KnightOrders.Get(order);
        var ch = SettlementById(o.Chapter)!;
        var t = JobTarget(o, ch.Pos, out bool hard)!;
        bool find = order == "sky";
        var near = S.Settlements.OrderBy(s => Vector2.Distance(s.Pos, t.Pos)).First();
        string text = find ? $"Find {t.Name}, last seen near {near.Name}, and come back to {def.Short}." : $"Destroy {t.Name} near {near.Name} for {def.Short}.";
        S.Contracts.Add(new Contract
        {
            Id = S.NextId++, Kind = find ? "find" : "clear", Target = t.Id, Faction = -1, Order = order, Hard = hard, From = ch.Id,
            Deadline = (float)S.Hours + JobDays * 24, Reward = hard ? JobPay * 3 : JobPay, Text = text,
        });
        Log($"{def.Name} gives you work: {text}");
        return null;
    }

    // ---- what each does for any traveller ----

    /// The Lily's surgeons: your wounded mend half as fast again near one of its armies.
    float LilyCare => OrderNear("lily", Player.Pos, LilyReach) ? 1.5f : 1;

    /// The Wolfsworn pay a share for a beast brought down near their hunters.
    void WolfShare(bool won, List<Party> foes)
    {
        if (!won) return;
        var beasts = foes.Where(f => f.Kind == PartyKind.Monster && f.KnightOrder == "").ToList();
        if (beasts.Count == 0 || !OrderNear("wolf", beasts[0].Pos, WolfReach)) return;
        int share = 50 + beasts.Sum(f => f.Men) * 3;
        S.Gold += share;
        Log($"The Wolfsworn were on the same trail: your share of the bounty is {share} crowns.");
    }

    public string? CannotHireLanterns()
    {
        if (OrderById("lantern") is not OrderState o || o.Gone) return "THAT ORDER IS GONE";
        if (Suspended(o)) return "THEY WILL NOT TAKE AN ENEMY'S COIN";
        if (S.Hours < o.AidUntil) return "THEY ARE WITH YOU ALREADY";
        if (S.Gold < HireFee) return $"NEEDS {HireFee} CROWNS";
        if (!OrderParties(o.Id).Any(p => !p.Down && p.BattleId < 0)) return "THEY HAVE NO ARMY IN THE FIELD";
        return null;
    }

    /// Hire one of the Pearl Company's armies for a week; no licence needed.
    public string? HireLanterns()
    {
        if (CannotHireLanterns() is string why) return why;
        S.Gold -= HireFee;
        SendArmy(OrderById("lantern")!, HireDays);
        return null;
    }

    public string? CannotBuyWord()
    {
        if (OrderById("sky") is not OrderState o || o.Gone) return "THAT ORDER IS GONE";
        if (Suspended(o)) return "THEY WILL NOT TELL AN ENEMY WHAT THEY SEE";
        if (S.Hours < S.WordUntil) return $"YOU HAVE THEIR WORD FOR {(S.WordUntil - S.Hours) / 24:0} DAYS YET";
        if (S.Gold < WordFee) return $"NEEDS {WordFee} CROWNS";
        return null;
    }

    /// The Far Wing's word: for three days the map shows every lord's army and beast within four times your sight.
    public string? BuyWord()
    {
        if (CannotBuyWord() is string why) return why;
        S.Gold -= WordFee;
        S.WordUntil = (float)S.Hours + WordDays * 24;
        Log("The Far Wing's riders will send you word of every army and beast for three days.");
        return null;
    }

    bool OnTheWind(Party p) => S.Hours < S.WordUntil && p.Kind is PartyKind.Lord or PartyKind.Monster && Vector2.Distance(p.Pos, Player.Pos) < PlayerSight * 4;
}
