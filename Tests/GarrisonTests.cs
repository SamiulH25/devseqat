namespace Ironfield;

public static partial class SelfTest
{
    static void GarrisonOrders()
    {
        var c = Campaign.New(5);
        var s = c.S.Settlements.First(t => t.Kind != SettlementKind.Village && c.GarrisonQuote(t, 20).Men > 0);
        Check(c.RecruitGarrison(s, 20) != null, "only your own fiefs take your recruits");
        s.Owner = c.Player.Id;
        c.S.Gold = 100000;
        int men = c.GarrisonMen(s), gold = (int)c.S.Gold;
        Check(c.RecruitGarrison(s, 20) == null && c.GarrisonMen(s) > men && c.S.Gold < gold, "recruits go onto the walls and are paid for");
        for (int week = 0; week < 5; week++) c.GarrisonsWeekly();
        var g = s.Garrison.FirstOrDefault(g => c.GarrisonPromotion(g) != null);
        Check(g != null, "men who drilled on the walls can rise");
        men = g!.Men;
        Check(c.PromoteGarrison(s, g) == null && g.Men == men, "they rise without leaving the company");
    }
}
