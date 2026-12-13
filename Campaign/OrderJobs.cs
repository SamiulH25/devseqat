using Microsoft.Xna.Framework;

namespace Ironfield;

/// One kind of mission an order lays on its war table: the contract kind it runs as, its picture and its name.
public sealed record Mission(string Kind, string Icon, string Title);

/// The orders' work (README "Knight orders"): each chapter lays up to three missions of its own on a war table, and each
/// rank past the first is won by one of its great works. Each order also does one thing for any traveller: the Pyre's
/// surgeons, the Wolfsworn's bounty, the Pearls for hire and the Far Wing's word of where armies and beasts are.
public sealed partial class Campaign
{
    public const int JobDays = 15, HireDays = 7, HireFee = 300, WordFee = 100, WordDays = 3, BoardDays = 5;
    public const float JobPay = 100;
    /// How near an order's army must be for its help to reach you (map units before the map's spread).
    const float LilyReach = 30, WolfReach = 60;

    bool OrderNear(string order, Vector2 at, float reach) =>
        S.Orders.Any(o => o.Id == order && !o.Gone && !Suspended(o)) && OrderParties(order).Any(p => !p.Down && Vector2.Distance(p.Pos, at) < reach * Map.Spread);

    // ---- the war table ----

    public static IReadOnlyList<Mission> Missions(string order) => order switch
    {
        "lily" => new Mission[] { new("clear", "skull", "Burn the Restless"), new("defend", "shield", "Hold the Gate"), new("visitsite", "fire", "Purge the Old Field") },
        "wolf" => new Mission[] { new("clear", "skull", "Bring Down the Beast"), new("find", "eye", "Read the Tracks"), new("defend", "shield", "Guard the Steading") },
        "lantern" => new Mission[] { new("clear", "sword", "Clear the Road"), new("escort", "coin", "Walk the Caravan"), new("deliver", "scroll", "Carry the Purse") },
        _ => new Mission[] { new("find", "eye", "Shadow Them"), new("scout", "flag", "Count Their Walls"), new("visitsite", "tower", "Ride to the Far Post") },
    };

    /// The great work that wins rank 2 or 3.
    public static Mission GreatWork(string order, int rank) => (order, rank) switch
    {
        ("lily", 2) => new("clear", "fire", "The Night of Ash"), ("lily", _) => new("clear", "skull", "The Black Barrow"),
        ("wolf", 2) => new("clear", "skull", "The Winter Hunt"), ("wolf", _) => new("clear", "skull", "The Old One"),
        ("lantern", 2) => new("clear", "sword", "The Pearl Debt"), ("lantern", _) => new("clear", "sword", "The Broken Contract"),
        (_, 2) => new("find", "eye", "Beyond the Wind"), _ => new("find", "eye", "The Far Eye"),
    };

    public Contract? JobFor(string order) => S.Contracts.FirstOrDefault(c => c.Order == order);

    /// The next rank's great work is ready to be asked of you.
    public bool GreatDue(OrderState o) => o.Licence is > 0 and < 3 && o.Jobs >= LicenceJobs[o.Licence + 1] && Captain.Renown >= LicenceRenown[o.Licence + 1];

    /// What lies on the order's war table now: the great work first, when one is due.
    public List<Contract> OrderBoard(string order)
    {
        if (OrderById(order) is not { Gone: false } o || Suspended(o) || SettlementById(o.Chapter) is not Settlement ch) return new();
        o.Board.RemoveAll(c => !OfferValid(c));
        if (S.Hours >= o.BoardAt || GreatDue(o) != o.BoardGreat) LayTable(o, ch);
        return o.Board;
    }

    void LayTable(OrderState o, Settlement ch)
    {
        o.Board.Clear();
        o.BoardAt = (float)S.Hours + BoardDays * 24;
        o.BoardGreat = GreatDue(o);
        var used = new HashSet<(string, int)>();
        void Lay(Mission m, bool great)
        {
            if (o.Board.Count >= 3 || MissionTarget(o, ch, m, great, used) is not int target) return;
            used.Add((m.Kind, target));
            var c = new Contract { Id = S.NextId++, Kind = m.Kind, Target = target, Faction = -1, Order = o.Id, Hard = great, From = ch.Id, Title = m.Title };
            c.Reward = MissionPay(c, ch);
            c.Text = MissionText(c, o.Id);
            o.Board.Add(c);
        }
        if (GreatDue(o)) Lay(GreatWork(o.Id, o.Licence + 1), true);
        foreach (var m in Missions(o.Id)) Lay(m, false);
    }

    /// The party, settlement or site a mission would send you to (null: nothing of that sort just now).
    int? MissionTarget(OrderState o, Settlement ch, Mission m, bool great, HashSet<(string, int)> used)
    {
        bool Free(int id) => !used.Contains((m.Kind, id));
        float To(Vector2 p) => Vector2.Distance(p, ch.Pos);
        switch (m.Kind)
        {
            case "clear" or "find":
                var quarry = Quarry(o, m.Kind).Where(p => Free(p.Id) && !used.Contains(("clear", p.Id))).ToList();
                if (great) return quarry.OrderByDescending(p => Danger(p)).ThenBy(p => To(p.Pos)).ThenBy(p => p.Id).Select(p => (int?)p.Id).FirstOrDefault();
                // The Pyre goes first to whoever is burning a village, or to the dead.
                return quarry.OrderBy(p => o.Id == "lily" && !(Sacking(p) != null || p.Breed == "undead") ? 1 : 0).ThenBy(p => To(p.Pos)).ThenBy(p => p.Id).Select(p => (int?)p.Id).FirstOrDefault();
            case "defend":
                var threat = S.Parties.Where(p => !p.Down && p.Kind is PartyKind.Bandit or PartyKind.Monster).ToList();
                return S.Settlements.Select((s, i) => (s, i)).Where(x => x.s.Kind == SettlementKind.Village && x.s.Faction == o.Patron && Free(x.i))
                    .OrderBy(x => threat.Count == 0 ? To(x.s.Pos) : threat.Min(p => Vector2.Distance(p.Pos, x.s.Pos)) + To(x.s.Pos) * 0.5f).Select(x => (int?)x.i).FirstOrDefault();
            case "scout":
                return S.Settlements.Select((s, i) => (s, i)).Where(x => x.s.Kind != SettlementKind.Village && x.s.Faction != o.Patron && Free(x.i))
                    .OrderBy(x => To(x.s.Pos)).Select(x => (int?)x.i).FirstOrDefault();
            case "deliver":
                return S.Settlements.Select((s, i) => (s, i)).Where(x => x.s.Kind == SettlementKind.Town && x.s != ch && !FactionsAtWar(x.s.Faction, o.Patron) && Free(x.i))
                    .OrderBy(x => To(x.s.Pos)).Select(x => (int?)x.i).FirstOrDefault();
            case "visitsite":
                string[] kinds = o.Id == "lily" ? new[] { "battlefield", "ruin", "stones" } : new[] { "watchtower", "stones", "ruin" };
                return Sites.Where(x => kinds.Contains(x.Kind) && Free(x.Id)).OrderBy(x => To(x.Pos)).ThenBy(x => x.Id).Select(x => (int?)x.Id).FirstOrDefault();
            default: // escort: the caravan leaves when you take the job
                return ch.Besieged ? null : -1;
        }
    }

    IEnumerable<Party> Quarry(OrderState o, string kind) => S.Parties.Where(p => p != Player && !p.Down && p.KnightOrder == "" && o.Id switch
    {
        "lily" => p.Breed == "undead" || Sacking(p) != null || p.Kind == PartyKind.Bandit,
        "wolf" => p.Kind == PartyKind.Monster,
        "lantern" => p.Kind == PartyKind.Bandit,
        _ => (p.Kind == PartyKind.Monster || p.Kind == PartyKind.Lord && FactionsAtWar(o.Patron, p.Faction)) && !InSight(p.Pos),
    });

    int Danger(Party p) => p.Men + (p.Kind == PartyKind.Monster && Rules.HasBeasts(p) ? Scaled(30) : 0);

    /// How dangerous a mission looks: 1 to 3.
    public int MissionDanger(Contract c) => c.Hard ? 3 : c.Kind switch
    {
        "clear" when PartyById(c.Target) is Party p => Danger(p) >= Scaled(30) ? 3 : Danger(p) >= Scaled(12) ? 2 : 1,
        "defend" or "escort" => 2,
        _ => 1,
    };

    float MissionPay(Contract c, Settlement ch) => MathF.Round(c.Kind switch
    {
        "clear" when PartyById(c.Target) is Party p => (JobPay + Rules.PerMan(Rules.Strength(p) / 3)) * (c.Hard ? 3 : 1),
        "find" => JobPay * (c.Hard ? 4 : 1),
        "defend" or "escort" => JobPay * 1.5f,
        _ => JobPay + MathF.Min(300, PlaceOf(c).Place is Vector2 at ? Vector2.Distance(at, ch.Pos) * 0.25f : 0),
    });

    /// The line the quests screen keeps.
    string MissionText(Contract c, string order)
    {
        string who = KnightOrders.Get(order).Short, where = PlaceOf(c).Where;
        return c.Kind switch
        {
            "clear" => $"{c.Title}: destroy {where} for {who}.",
            "find" => $"{c.Title}: find {where} and come back to {who}.",
            "defend" => $"{c.Title}: stand a day at {where} for {who}.",
            "scout" => $"{c.Title}: look over {where} for {who}.",
            "deliver" => $"{c.Title}: ride to {where} for {who}.",
            "visitsite" => $"{c.Title}: ride to the {where} for {who}.",
            _ => $"{c.Title}: see a caravan of {who} safe to market.",
        };
    }

    /// Why this order has no mission for you, or null.
    public string? CannotTakeJob(string order)
    {
        if (OrderById(order) is not OrderState o || o.Gone) return "THAT ORDER IS GONE";
        if (Suspended(o)) return $"YOU SERVE A REALM AT WAR WITH {FactionNames[o.Patron].ToUpperInvariant()}";
        if (JobFor(order) != null) return "YOU HAVE THEIR MISSION ALREADY";
        if (OrderBoard(order).Count == 0) return "THEY HAVE NOTHING FOR YOU NOW";
        return null;
    }

    /// Take the mission at `pick` on the war table; returns null or why not.
    public string? TakeJob(string order, int pick = 0)
    {
        if (CannotTakeJob(order) is string why) return why;
        var o = OrderById(order)!;
        var board = OrderBoard(order);
        if (pick < 0 || pick >= board.Count) return "THAT MISSION IS GONE";
        var c = board[pick];
        float pay = c.Reward;
        if (SetUp(SettlementById(o.Chapter)!, c) is string no) return no;
        c.Reward = pay;
        c.Deadline = (float)S.Hours + JobDays * 24;
        board.RemoveAt(pick);
        S.Contracts.Add(c);
        Log($"{KnightOrders.Get(order).Name} gives you work: {c.Text}");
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
