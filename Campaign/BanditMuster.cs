using Microsoft.Xna.Framework;

namespace Ironfield;

/// Campaign: how big a roaming brigand band is. Bands scale independently of the player from the world day,
/// province state (war-torn or wild frontier) and outlaw archetype, and never exceed `BanditMenMax` so they
/// remain a regional nuisance rather than curbstomping AI lords.
/// Also what brigands shout as they come on (Data/dialogue/barks.json, cultures "bandit" and "bandit_<breed>").
public sealed partial class Campaign
{
    /// The most men any regular band brings.
    public int BandCap => Scaled(B.BanditMenMax);

    /// A regular band: roaming brigands with no captain over them. A camp has its chief; kings, pretenders and rebels their own leader.
    public static bool RegularBand(Party p) => p.Kind == PartyKind.Bandit && !p.Lair && p.CharId < 0 && p.HomeId < 0;

    /// What a party's fit men cost to hire.
    public static float Worth(Party p) => p.Companies.Sum(c => c.Stacks.Sum(s => s.Men * s.Type.Cost));

    /// Bands the world raised (not the first fight's, the tutorial's or a test's: those have no province).
    bool Musters(Party p) => RegularBand(p) && !p.Down && p.BattleId < 0 && p.PatrolProvince >= 0 && p.PatrolProvince < S.Provinces.Count
        && p.Breed != "" && p.Id != S.TutorialBanditId;

    /// Outlaw tier for a roaming band, driven solely by world time, province danger and breed (never the player).
    internal int WorldBandTier(Province prov, string breed)
    {
        int baseTier = 1 + Day / (int)MathF.Max(1, B.BanditTierPerDays);
        bool wild = prov.Kind is "Highlands" or "Badlands" or "Taiga" or "Marsh";
        bool war = prov.Faction >= 0 && IsAtWar(prov.Faction);
        int bump = (war || wild) && Day >= 20 ? 1 : 0;
        return breed switch
        {
            "robbers" => Math.Clamp(baseTier + 1, 3, BandTierMax),
            "deserters" or "corsairs" => Math.Clamp(baseTier + bump, 2, 3),
            _ => Math.Clamp(baseTier + (bump > 0 && baseTier == 1 ? 1 : 0), 1, 3),
        };
    }

    /// Outlaw headcount for a roaming band, driven solely by world time, province state and breed (never the player).
    internal int WorldBandMen(Province prov, string breed)
    {
        int span = Math.Max(1, B.BanditBandMax - B.BanditBandMin);
        int dayGrow = Math.Min(8, Day / (int)MathF.Max(1, B.BanditGrowPerDays));
        int warBump = prov.Faction >= 0 && IsAtWar(prov.Faction) ? 2 : 0;
        int raw = B.BanditBandMin + rng.Next(span) + dayGrow + warBump;
        float mult = breed switch { "robbers" => 0.7f, "deserters" or "reivers" or "corsairs" => 1.15f, _ => 1f };
        return Math.Clamp(Scaled((int)MathF.Round(raw * mult)), Scaled(B.BanditMenMin), BandCap);
    }

    /// Hourly: keep any existing roaming bands (including from older saves) within the world cap, without re-scaling to the player.
    internal void MusterBands(bool evenInSight = false)
    {
        float sight2 = evenInSight ? 0 : PlayerSight * PlayerSight;
        var playerPos = Player.Pos;
        int cap = BandCap;
        var parties = S.Parties;
        for (int i = 0; i < parties.Count; i++)
        {
            var p = parties[i];
            if (!Musters(p)) continue;
            if (!evenInSight && Vector2.DistanceSquared(p.Pos, playerPos) < sight2) continue;
            if (p.Men > cap) HoldToCap(p);
        }
    }

    /// How much of a band's headcount follows your company rather than the world (the rest: province, breed and day).
    const float PlayerShare = 0.2f;

    /// The headcount that would answer your company: the mean of your men and what your men are worth in this band's troops
    /// (`BanditWorth` times your company's cost, over the band's cost a man).
    float PlayerBandMen(List<(string Troop, int Men)> mix)
    {
        int parts = Math.Max(1, mix.Sum(m => m.Men));
        float perMan = MathF.Max(1, mix.Sum(m => m.Men * (float)Troops.Get(m.Troop).Cost) / parts);
        return (Player.Men + Worth(Player) * B.BanditWorth / perMan) / 2;
    }

    /// Populate a regular roaming band: 80% by its province, breed and world day, 20% by your company's numbers and worth.
    internal void MusterBand(Party p)
    {
        var prov = S.Provinces[p.PatrolProvince];
        int tier = WorldBandTier(prov, p.Breed);
        var mix = BandMix(p, tier, prov);
        int men = (int)MathF.Round((1 - PlayerShare) * WorldBandMen(prov, p.Breed) + PlayerShare * PlayerBandMen(mix));
        men = Math.Clamp(men, Scaled(B.BanditMenMin), BandCap);
        p.Tier = tier;
        p.Companies.Clear();
        CunningFolk(p);
        int room = Math.Max(1, Math.Min(men, BandCap) - p.Men);
        int parts = mix.Sum(m => m.Men), dealt = 0, seen = 0;
        foreach (var (troop, n) in mix)
        {
            seen += n;
            int upTo = (int)((long)room * seen / parts);
            Raise(p, troop, upTo - dealt);
            dealt = upTo;
        }
        p.MusteredFor = 0;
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

    /// A band keeps the world's own measure, held to the cap.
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

    /// A roaming band of a breed for the shots.
    internal Party? ShotBand(string breed)
    {
        var p = S.Parties.FirstOrDefault(Musters);
        if (p == null) return null;
        p.Breed = breed;
        p.Name = OutlawBandName(breed, p.Pos, S.Provinces[p.PatrolProvince]);
        MusterBand(p);
        return p;
    }
}
