using System;
using System.Collections.Generic;
using System.Linq;

namespace Ironfield;

/// Your hand on a fief's garrison (docs/pre-demo/SUPERNATURAL.md): recruit into it from the villages round it, set how full
/// it is kept, and promote the men who have drilled on its walls.
public sealed partial class Campaign
{
    public const int GarrisonCompanies = 6;
    /// Weeks of drill on your walls that make a man ready to be promoted.
    const float GarrisonDrillWeeks = 4;

    IEnumerable<Settlement> RecruitVillages(Settlement s) =>
        S.Settlements.Where(v => v.Province == s.Province && v.Kind == SettlementKind.Village && v.ThreatUntil <= S.Hours && v.Recruits > 0);

    /// How many of `n` the villages round `s` can send to its walls, and what they cost.
    public (int Men, int Cost) GarrisonQuote(Settlement s, int n)
    {
        int men = 0;
        float cost = 0;
        foreach (var v in RecruitVillages(s))
        {
            int k = Math.Min(n - men, v.Recruits);
            if (k <= 0) break;
            men += k;
            cost += k * Rules.PerMan(Troops.Get(RecruitTroopFor(v)).Cost) * RecruitPriceFactor(v);
        }
        return (men, (int)MathF.Ceiling(cost));
    }

    public string? RecruitGarrison(Settlement s, int n)
    {
        if (s.Owner != Player.Id) return "ONLY IN YOUR OWN FIEFS";
        if (s.Besieged) return "NOT UNDER SIEGE";
        var (men, cost) = GarrisonQuote(s, n);
        if (men == 0) return "NO RECRUITS IN THE VILLAGES ROUND HERE";
        if (S.Gold < cost) return $"NEEDS {cost} CROWNS";
        int taken = 0;
        float paid = 0;
        foreach (var v in RecruitVillages(s).ToList())
        {
            string levy = RecruitTroopFor(v);
            while (taken < men && v.Recruits > 0)
            {
                var c = s.Garrison.FirstOrDefault(c => Rules.Fits(c, levy) && Rules.Room(c, levy) > 0);
                if (c == null)
                {
                    if (s.Garrison.Count >= GarrisonCompanies) break;
                    s.Garrison.Add(c = NewCompany(levy, Rules.TroopRole(levy) == "horse" ? "horse" : "infantry", 0, 0, v));
                }
                int k = Math.Min(Math.Min(men - taken, v.Recruits), Rules.Room(c, levy));
                if (k <= 0) break;
                Enlist(c, levy, k, v);
                v.Recruits -= k;
                taken += k;
                paid += k * Rules.PerMan(Troops.Get(levy).Cost) * RecruitPriceFactor(v);
            }
        }
        if (taken == 0) return "THE WALLS ARE FULL";
        S.Gold -= (int)MathF.Ceiling(paid);
        LogYours($"{taken} recruits go up on the walls of {s.Name}.");
        return null;
    }

    /// Weekly, in your fiefs: the men on the walls drill.
    void DrillGarrison(Settlement s)
    {
        foreach (var st in s.Garrison.SelectMany(c => c.Stacks).Where(st => st.Men > 0 && st.Type.UpgradesTo.Any()))
            st.Xp = MathF.Min(st.PoolCap, st.Xp + st.Men * st.Type.UpgradeXp / GarrisonDrillWeeks);
    }

    /// The drilled men of a garrison company who can rise without leaving it, and what that costs. Null if none.
    public (TroopStack From, string To, int Men, int Cost)? GarrisonPromotion(CompanyRecord c)
    {
        foreach (var st in c.Stacks.Where(st => st.Ready > 0))
        {
            var to = st.Type.UpgradesTo.FirstOrDefault(t => Rules.TroopRole(t) == Rules.TroopRole(st.Troop) && !Troops.Get(t).Noble && !Rules.NeedsHorse(st.Troop, t));
            if (to == null) continue;
            // A better man may fill more places: only as many rise as the company can still hold.
            float more = Rules.Weight(Rules.RoleOf(c), Troops.Get(to)) - Rules.Weight(Rules.RoleOf(c), st.Type);
            int men = more > 0 ? Math.Min(st.Ready, (int)(MathF.Max(0, Rules.Cap(Rules.RoleOf(c)) - Rules.Places(c)) / more)) : st.Ready;
            if (men <= 0) continue;
            return (st, to, men, (int)MathF.Ceiling(men * Rules.PerMan(Math.Max(5, Troops.Get(to).Cost - st.Type.Cost))));
        }
        return null;
    }

    public string? PromoteGarrison(Settlement s, CompanyRecord c)
    {
        if (s.Owner != Player.Id) return "ONLY IN YOUR OWN FIEFS";
        if (GarrisonPromotion(c) is not var (from, to, men, cost)) return "NO MAN IS READY";
        if (S.Gold < cost) return $"NEEDS {cost} CROWNS";
        S.Gold -= cost;
        from.Take(men);
        Rules.AddMen(c, to, men);
        LogYours($"{men} men on the walls of {s.Name} become {Troops.Get(to).Name}.");
        return null;
    }
}
