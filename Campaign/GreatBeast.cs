namespace Ironfield;

/// Qadir's Great Beast (docs/pre-demo/TROOP_DESIGN.md, Qadir): off every troop tree, bought whole in a Qadir town, one at a time.
public sealed partial class Campaign
{
    public const string GreatBeast = "fire_tower";
    /// Crowns for the beast and its crew, and the days before that town has another to sell.
    public const int BeastPrice = 3000, BeastDays = 30;

    public static bool SellsBeast(Settlement s) => s.Kind == SettlementKind.Town && Factions.PeopleOf(s.Culture) == "southern";
    public bool BeastReady(Settlement s) => SellsBeast(s) && S.Hours >= s.BeastBack;

    public string? BuyGreatBeast(Settlement s)
    {
        if (!SellsBeast(s)) return "ONLY QADIR'S TOWNS BREED THE GREAT BEAST";
        if (!BeastReady(s)) return "NO BEAST READY";
        if (S.Gold < BeastPrice) return $"NEEDS {BeastPrice} CROWNS";
        if (RoomForMen < 1) return "PARTY IS FULL (RENOWN RAISES THE LIMIT)";
        string role = Rules.TroopRole(GreatBeast);
        var co = Player.Companies.FirstOrDefault(c => Rules.Room(c, GreatBeast) > 0);
        if (co == null)
        {
            if (Player.Companies.Count >= Slots) return $"MAX {Slots} COMPANIES, ALL FULL";
            co = NewCompany(GreatBeast, role, 0, 0, s);
            Player.Companies.Add(co);
        }
        Enlist(co, GreatBeast, 1, s);
        S.Gold -= BeastPrice;
        s.BeastBack = S.Hours + BeastDays * 24;
        Log($"A Great Beast and its crew leave {s.Name} under your banner.");
        return null;
    }
}
