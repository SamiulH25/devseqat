using Microsoft.Xna.Framework;

namespace Ironfield;

/// Outcome of turning in a completed contract at its issuing settlement, lord, or chapter.
public sealed record TurnInResult(
    string Title,
    string Giver,
    float TotalReward,
    float AdvancePaid,
    float BalancePaid,
    float RenownGained,
    string ExtraEffect);

/// Contract eligibility (faction-unlocked peacetime/bounty jobs vs realm-only war jobs), negotiation, turn-in, and abandonment.
public sealed partial class Campaign
{
    /// War contracts (hunting enemy lords, scouting enemy towns, taking castles) require serving the town's realm.
    public static bool IsWarContract(Contract c) => c.Kind is "hunt" or "take" or "scout";

    /// Work a realm gives only to its own: its wars, and carrying a ransom in its name. A free company is never offered these.
    public static bool NeedsService(Contract c) => IsWarContract(c) || c.Kind == "deliver";

    /// Whether the tavern room at this settlement is warmed (bought a round within 24 h): improves haggling and reveals extra rumours.
    public bool IsTavernWarm(Settlement s) => S.TavernWarmUntil.GetValueOrDefault(s.Id) > S.Hours;

    /// Hours remaining on the warm-room tavern bonus at this settlement (0 if none).
    public float TavernWarmHours(Settlement s) => MathF.Max(0, S.TavernWarmUntil.GetValueOrDefault(s.Id) - (float)S.Hours);

    /// Why this offer cannot be accepted right now (null = can accept).
    public string? CannotAccept(Settlement s, Contract c)
    {
        if (Refuses(s)) return "THEY WILL NOT DEAL WITH YOU";
        if (NeedsService(c) && c.Faction >= 0 && Captain.Contract != c.Faction)
            return "SIGN WITH THIS REALM FOR ITS OWN JOBS";
        if (S.Contracts.Count >= 3) return "YOU ALREADY HOLD THREE CONTRACTS";
        return null;
    }

    /// Rough threat rating (1..3) for displaying on contract cards.
    public int ContractThreat(Contract c)
    {
        if (c.Kind == "take") return 3;
        if (c.Kind is "hunt" or "clear" or "rescue" && PartyById(c.Target) is Party p && !p.Down)
        {
            float ratio = Rules.Strength(p) / MathF.Max(10, Rules.Strength(Player));
            return ratio >= 1.15f ? 3 : ratio >= 0.6f ? 2 : 1;
        }
        return c.Kind is "escort" or "defend" ? 2 : 1;
    }

    /// Probability (0.15..0.92) that the employer agrees to a negotiation ask ("pay", "advance", "time").
    public float HaggleChance(Settlement s, Contract c, string ask)
    {
        float baseChance = ask switch
        {
            "pay" => 0.56f - 0.14f * c.PayBumps,
            "advance" => 0.68f,
            "time" => 0.74f - 0.12f * c.TimeBumps,
            _ => 0.5f,
        };
        float bonus = Skill("Charm") * 0.003f
            + MathF.Min(0.15f, Captain.Renown / 1500f)
            + (Has("Haggler") ? 0.14f : 0)
            + (IsTavernWarm(s) ? 0.15f : 0);
        return Math.Clamp(baseChance + bonus, 0.15f, 0.92f);
    }

    /// Negotiate a contract offer before accepting: "pay" (+15% up to 3x), "advance" (25% upfront once), or "time" (+3 days up to 2x).
    public (bool Ok, bool Walked, string Message) Negotiate(Settlement s, Contract c, string ask)
    {
        if (CannotAccept(s, c) is string why && why != "YOU ALREADY HOLD THREE CONTRACTS")
            return (false, false, why);
        if (c.Patience <= 0) return (false, true, "THEY WILL HEAR NO MORE OF IT.");
        if (c.BaseReward <= 0) c.BaseReward = c.Reward;
        if (ask == "pay" && c.PayBumps >= 3) return (false, false, "THEY WILL NOT GO ANY HIGHER.");
        if (ask == "advance" && (c.AdvanceAsked || c.Reward <= 0)) return (false, false, c.AdvanceAsked ? "ADVANCE ALREADY AGREED." : "PAY IS SETTLED ON ARRIVAL.");
        if (ask == "time" && c.TimeBumps >= 2) return (false, false, "NO MORE TIME CAN BE SPARED.");

        // First haggle with a warm tavern grants a bonus point of patience once.
        if (IsTavernWarm(s) && c.Patience == 3 && c.PayBumps == 0 && c.TimeBumps == 0 && !c.AdvanceAsked)
            c.Patience = 4;

        float chance = HaggleChance(s, c, ask);
        if (rng.Chance(chance))
        {
            c.Patience = Math.Max(1, c.Patience - 1);
            switch (ask)
            {
                case "pay":
                    c.PayBumps++;
                    c.Reward = MathF.Round(c.BaseReward * (1 + 0.15f * c.PayBumps));
                    return (true, false, $"AGREED: PAY RAISED TO {c.Reward:0} CROWNS.");
                case "advance":
                    c.AdvanceAsked = true;
                    float adv = MathF.Round(c.Reward * 0.25f);
                    return (true, false, $"AGREED: {adv:0} CROWNS PAID UPFRONT ON SIGNING.");
                case "time":
                    c.TimeBumps++;
                    c.Deadline += 3 * 24;
                    return (true, false, "AGREED: DEADLINE EXTENDED BY 3 DAYS.");
            }
        }

        c.Patience -= ask == "pay" && c.PayBumps >= 2 ? 2 : 1;
        if (c.Patience <= 0)
        {
            s.Offers.Remove(c);
            return (false, true, "THE EMPLOYER LOST PATIENCE AND PULLED THE OFFER.");
        }
        return (false, false, "THEY REFUSE — THEIR PATIENCE WEARS THIN.");
    }

    /// Settlement where a completed contract must be turned in (null = any friendly town).
    public Settlement? TurnInSettlement(Contract c)
    {
        if (c.Order != "" && S.Orders.FirstOrDefault(o => o.Id == c.Order) is OrderState ord && SettlementById(ord.Chapter) is Settlement ch)
            return ch;
        if (c.From >= 0 && c.From < S.Settlements.Count)
            return S.Settlements[c.From];
        if (c.Giver >= 0 && CharacterById(c.Giver) is Character giver && PartyById(giver.PartyId) is Party gp && gp.HomeId >= 0)
            return SettlementById(gp.HomeId);
        return null;
    }

    /// Human-readable place name for turning in a completed contract.
    public string TurnInPlaceName(Contract c) => TurnInSettlement(c) is Settlement st ? st.Name : "any friendly town";

    /// Whether a completed contract can be turned in at settlement s.
    public bool CanTurnInAt(Contract c, Settlement s)
    {
        if (!c.Ready || Refuses(s)) return false;
        if (TurnInSettlement(c) is Settlement req) return req.Id == s.Id;
        return s.Kind == SettlementKind.Town;
    }

    /// All completed contracts ready to turn in at this settlement.
    public List<Contract> ReadyToTurnInAt(Settlement s) => S.Contracts.Where(c => CanTurnInAt(c, s)).ToList();

    /// Whether the player can demand a hazard bonus on turn-in (high Charm, high Renown, or warmed tavern).
    public bool CanDemandHazardBonus(Contract c, Settlement? s) =>
        c.Reward > 0 && (Skill("Charm") >= 30 || Captain.Renown >= 120 || (s != null && IsTavernWarm(s)));

    /// Complete and turn in a ready contract. Choice: "coin" (full pay), "goodwill" (half pay, double renown/standing), "hazard" (+20% pay).
    public TurnInResult? TurnIn(Contract c, string choice = "coin", Settlement? at = null)
    {
        if (!c.Ready || !S.Contracts.Contains(c)) return null;
        float balance = MathF.Max(0, c.Reward - c.AdvancePaid);
        float paid = balance;
        float renown = 5;
        string extra = "";

        if (choice == "goodwill")
        {
            paid = MathF.Round(balance * 0.5f);
            renown = 12;
            extra = "Word of your generosity spreads (+12 renown";
            if (at != null) { at.Unrest = Math.Clamp(at.Unrest - 4, 0, 100); at.Prosperity = Math.Clamp(at.Prosperity + 4, 0, 100); extra += $", {at.Name} prospers"; }
            extra += ").";
        }
        else if (choice == "hazard" && CanDemandHazardBonus(c, at))
        {
            float bonus = MathF.Round(c.Reward * 0.2f);
            paid = balance + bonus;
            renown = 3;
            extra = $"Negotiated +{bonus:0} crowns hazard pay.";
        }

        S.Gold += paid;
        S.Contracts.Remove(c);
        Captain.Renown += renown;
        if (Captain.Contract >= 0 && (c.Faction == Captain.Contract || c.Faction < 0)) Captain.ServiceDeeds++;
        if (CharacterById(c.Giver) is Character giver)
            Remember(giver, Me, choice == "goodwill" ? "you asked little for great service" : "you did what I asked of you", choice == "goodwill" ? 25 : 15);
        if (CharacterById(c.Giver) is { Kind: "lord", Dead: false } owing) Owe(owing, 1); // Favours.cs
        if (c.From >= 0 && c.From < S.Settlements.Count && S.Settlements[c.From] is { Kind: SettlementKind.Village } v)
        {
            v.Prosperity = Math.Clamp(v.Prosperity + (choice == "goodwill" ? 8 : 3), 0, 100);
            if (c.Kind == "militia") { v.ThreatUntil = 0; Practise("Training", 1); }
        }
        if (c.Order != "")
        {
            RaiseStanding(c.Order, choice == "goodwill" ? 14 : 8);
            if (c.Order == Captain.Order) Captain.OrderDeeds++;
        }

        Deed($"Contract done: {c.Text} (+{paid:0} crowns).", "quests");
        RecordQuest(c, true);
        AudioEngine.Current?.Play(Cue.Coin);
        return new TurnInResult(c.Text, GiverOf(c, at), c.Reward, c.AdvancePaid, paid, renown, extra);
    }

    /// Voluntarily abandon an active contract (with renown/standing penalty, and returning any advance if able).
    public string? AbandonContract(Contract c)
    {
        if (!S.Contracts.Contains(c)) return "CONTRACT NOT FOUND";
        S.Contracts.Remove(c);
        float pen = 4;
        if (c.AdvancePaid > 0)
        {
            if (S.Gold >= c.AdvancePaid) S.Gold -= c.AdvancePaid;
            else { S.Gold = 0; pen += 4; }
        }
        Captain.Renown = MathF.Max(0, Captain.Renown - pen);
        if (CharacterById(c.Giver) is Character giver) Remember(giver, Me, "you walked away from your word", -6);
        Log($"Contract abandoned: {c.Text}");
        RecordQuest(c, false);
        OrderContractLost(c);
        return null;
    }
}
