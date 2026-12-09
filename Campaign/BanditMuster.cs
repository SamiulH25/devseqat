using Microsoft.Xna.Framework;

namespace Ironfield;

/// Campaign: how big a roaming brigand band is. Near you it is mustered against your party: its men cost `BanditWorth` times
/// what yours cost, so what troops you lead sets its size and its tier more than how many. No band passes `BanditMenMax`.
/// Also what brigands shout as they come on (Data/dialogue/barks.json, cultures "bandit" and "bandit_<breed>").
public sealed partial class Campaign
{
    /// The most men any regular band brings, whatever you lead.
    public int BandCap => Scaled(B.BanditMenMax);

    /// A regular band: roaming brigands with no captain over them. A camp has its chief; kings, pretenders and rebels their own leader.
    public static bool RegularBand(Party p) => p.Kind == PartyKind.Bandit && !p.Lair && p.CharId < 0 && p.HomeId < 0;

    /// What a party's fit men cost to hire: how a band is measured against yours.
    public static float Worth(Party p) => p.Companies.Sum(c => c.Stacks.Sum(s => s.Men * s.Type.Cost));

    /// What a band near you should be worth.
    internal float BandBudget => Worth(Player) * B.BanditWorth;

    /// Bands the world raised (not the first fight's, the tutorial's or a test's: those have no province).
    bool Musters(Party p) => RegularBand(p) && !p.Down && p.BattleId < 0 && p.PatrolProvince >= 0 && p.PatrolProvince < S.Provinces.Count
        && p.Breed != "" && p.Id != S.TutorialBanditId;

    /// Hourly: bands in your country but out of your sight grow or thin out to your measure. One you can see never changes.
    internal void MusterBands(bool evenInSight = false)
    {
        float budget = BandBudget;
        foreach (var p in S.Parties)
        {
            if (!Musters(p)) continue;
            float d = Vector2.Distance(p.Pos, Player.Pos);
            if (d > BanditReach || !evenInSight && d < PlayerSight) continue;
            // As it was when last mustered: leave it be, or a band at the cap would be raised again every hour.
            if (p.MusteredFor > 0 && MathF.Abs(budget - p.MusteredFor) < p.MusteredFor * 0.1f && p.Men >= p.MusteredMen * 0.9f) continue;
            MusterBand(p, budget);
        }
    }

    /// Fill a band to what `budget` buys. It starts at the tier of your own men and climbs while the cap would leave money
    /// over; cheap cutthroats make up the numbers when its trade is too dear to outnumber you.
    internal void MusterBand(Party p, float budget)
    {
        var prov = S.Provinces[p.PatrolProvince];
        int mine = Player.Men, cap = BandCap;
        float tiers = Player.Companies.Sum(c => c.Stacks.Sum(s => s.Men * (float)s.Type.Tier));
        int tier = Math.Clamp(mine > 0 ? (int)MathF.Round(tiers / mine) - 1 : 1, 1, BandTierMax); // outlaws are a tier behind your regulars
        p.MusteredFor = MathF.Max(1, budget);
        p.Companies.Clear();
        CunningFolk(p);
        budget -= Worth(p);
        cap -= p.Men;
        float rabble = Troops.Get(Cutthroats).Cost;
        budget = MathF.Max(budget, Scaled(B.BanditMenMin) * rabble);
        List<(string Troop, int Men)> mix;
        float each;
        while (true)
        {
            mix = BandMix(p, tier, prov);
            each = mix.Sum(m => m.Men * (float)Troops.Get(m.Troop).Cost) / mix.Sum(m => m.Men);
            if (tier >= BandTierMax || budget / each <= cap) break;
            tier++;
        }
        // `Party.Tier` stays the world's: it sets a band's pace, and auto-resolve would count the men's tier twice.
        // Men of the trade, and the cutthroats beside them.
        int want = Math.Clamp(Math.Max(mine + Math.Max(1, mine * (10 + p.Id % 15) / 100), Scaled(B.BanditMenMin)), 1, cap);
        float core = budget / each, extra = 0;
        if (core < want && each > rabble + 0.1f)
        {
            core = MathF.Max(0, (budget - rabble * want) / (each - rabble));
            extra = MathF.Min(want - core, (budget - core * each) / rabble);
        }
        float trim = MathF.Min(1, cap / MathF.Max(1, core + extra));
        int all = Math.Clamp((int)MathF.Round((core + extra) * trim), 1, cap), men = Math.Min(all, (int)MathF.Ceiling(core * trim - 0.01f));
        int parts = mix.Sum(m => m.Men), dealt = 0, seen = 0;
        foreach (var (troop, n) in mix) // dealt by running totals, so the shares add up to the whole
        {
            seen += n;
            int upTo = (int)((long)men * seen / parts);
            Raise(p, troop, upTo - dealt);
            dealt = upTo;
        }
        Raise(p, Cutthroats, all - men);
        p.MusteredMen = p.Men;
    }

    const string Cutthroats = "cutthroats";

    /// The best tier a roaming band ever fields (the chieftains and captains of tier V lead camps and kings, not bands on the road).
    const int BandTierMax = 4;

    /// The proportions a band of this breed and tier comes in, troop by troop.
    List<(string Troop, int Men)> BandMix(Party p, int tier, Province prov)
    {
        var pattern = new Party { Id = p.Id, Breed = p.Breed, Tier = 0 }; // tier 0: no cunning folk in the pattern
        FillOutlawCompanies(pattern, p.Breed, tier, Scaled(20), prov);
        return pattern.Companies.Select(c => (tier == 1 && (c.Troop is "brigands" or "sea_rovers") ? Cutthroats : c.Troop, c.Men)).ToList();
    }

    /// Add men to a band in companies of a size the troop can fill.
    void Raise(Party p, string troop, int men)
    {
        string role = Rules.TroopRole(troop);
        int full = Math.Max(1, Rules.CapOf(troop, role));
        for (; men > 0; men -= full) p.Companies.Add(NewCompany(troop, role, Math.Min(men, full), 0));
    }

    /// A band far from you keeps the world's own measure, held to the cap.
    void HoldToCap(Party p)
    {
        int men = p.Men, cap = BandCap;
        if (men <= cap) return;
        foreach (var s in p.Companies.SelectMany(c => c.Stacks)) s.Men = Math.Max(1, (int)((long)s.Men * cap / men));
    }

    /// What a band calls across the field before the fight: bold when it is the stronger, uneasy when it is not. The same band
    /// says the same thing while the odds hold.
    public string BandQuip(Party p) => !RegularBand(p) ? ""
        : BattleBarks.Pick(Rules.Might(p) >= Rules.Might(Player) * 0.8f ? "band_hail" : "band_wary", "", p.Id, "bandit_" + p.Breed);

    /// A roaming band of a breed mustered against you, for the shots.
    internal Party? ShotBand(string breed)
    {
        var p = S.Parties.FirstOrDefault(Musters);
        if (p == null) return null;
        p.Breed = breed;
        p.Name = OutlawBandName(breed, p.Pos, S.Provinces[p.PatrolProvince]);
        MusterBand(p, BandBudget);
        return p;
    }
}
