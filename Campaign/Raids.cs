using Microsoft.Xna.Framework;

namespace Ironfield;

/// Campaign: villages burn. Raiders (brigands, beasts, an enemy lord) must hold a village for some hours to sack it; the
/// smoke gives you, or anyone strong enough, that long to ride there and drive them off. Left alone it burns: no recruits,
/// food or rents for weeks, and the raiders come away the stronger.
public sealed partial class Campaign
{
    public bool Burnt(Settlement v) => v.BurntUntil > S.Hours;

    /// You, while mercy lasts: nobody sets out after you (a new company, or a beaten one).
    bool Spared(Party q) => q.Kind == PartyKind.Player && S.Hours < S.MercyUntil;

    /// The village this party is sacking now, or null.
    public Settlement? Sacking(Party p) => S.Settlements.FirstOrDefault(v => v.Raider == p.Id);

    /// Hours before a village under attack goes up in flames.
    public int HoursToBurn(Settlement v) => (int)MathF.Max(1, MathF.Ceiling(B.RaidHours - (float)(S.Hours - v.RaidSince)));

    /// A village of your fief, your employer or your homeland, or one near enough to see burning: you hear of it.
    public bool Concerns(Settlement v) => v.Owner == Player.Id || v.Faction == Captain.Contract || v.Faction == Captain.Homeland
        || Vector2.Distance(v.Pos, Player.Pos) < PlayerSight * 2;

    bool CanRaid(Settlement v) => v.Kind == SettlementKind.Village && v.Raider < 0 && !Burnt(v) && v.ThreatUntil <= S.Hours;

    /// The land has so much to give: past this share of villages in ashes, raiders leave the rest be.
    bool LandBurntOut()
    {
        int villages = 0, burnt = 0;
        foreach (var v in S.Settlements)
        {
            if (v.Kind != SettlementKind.Village) continue;
            villages++;
            if (v.Raider >= 0 || Burnt(v)) burnt++;
        }
        return burnt >= villages * B.RaidBurntShare;
    }

    /// The nearest village raiders could fall on, within `range` map units of spread 1.
    Settlement? RaidTarget(Party p, float range) => LandBurntOut() ? null : S.Settlements
        .Where(v => CanRaid(v) && Vector2.Distance(v.Pos, p.Pos) < range * Map.Spread)
        .OrderBy(v => Vector2.DistanceSquared(v.Pos, p.Pos)).FirstOrDefault();

    internal bool BeginRaid(Party p, Settlement v)
    {
        if (!CanRaid(v) || LandBurntOut() || Sacking(p) != null) return false;
        v.Raider = p.Id;
        v.RaidSince = v.RaidedAt = (float)S.Hours;
        p.Moving = false; p.ChaseId = -1; p.Task = "pillage"; p.TaskUntil = (float)S.Hours + 1;
        if (Concerns(v)) Log($"{v.Name} is under attack by {p.Name}!");
        return true;
    }

    /// A party at its sack stays at it, unless something much stronger is bearing down; true while it is.
    bool Pillaging(Party p)
    {
        if (Sacking(p) is not Settlement v) return false;
        float me = Rules.Might(p);
        if (Visible(p, B.Vision * 0.6f).Any(q => Hostile(p, q) && !q.Lair && Rules.Might(q) > me * 2.2f)) { v.Raider = -1; return false; }
        p.Moving = false; p.ChaseId = -1; p.Task = "pillage"; p.TaskUntil = (float)S.Hours + 1;
        return true;
    }

    /// Hourly: each sack goes on, is broken off, or ends in ashes.
    internal void RaidsHourly()
    {
        foreach (var v in S.Settlements)
        {
            if (v.Raider < 0) continue;
            var p = PartyById(v.Raider);
            if (p == null || p.Down || Vector2.Distance(p.Pos, v.Pos) > 6 * Map.Spread) { SaveVillage(v); continue; }
            v.RaidedAt = (float)S.Hours;
            if (p.BattleId >= 0 || Encounter == p) { v.RaidSince += 1; continue; } // fighting, not looting
            if (S.Hours - v.RaidSince >= B.RaidHours) BurnVillage(v, p);
        }
    }

    /// The raiders are gone before the end. If you were there to do it, its people remember.
    void SaveVillage(Settlement v)
    {
        v.Raider = -1;
        if (Vector2.Distance(Player.Pos, v.Pos) < 8 * Map.Spread)
        {
            Captain.Renown += 4;
            v.Prosperity = MathF.Min(100, v.Prosperity + 5);
            v.Recruits += Scaled(2);
            Log($"You save {v.Name}. Its young men ask to follow you.");
        }
        else if (Concerns(v)) Log($"The raiders are driven from {v.Name}.");
    }

    internal void BurnVillage(Settlement v, Party p)
    {
        v.Raider = -1;
        p.TaskUntil = (float)S.Hours;
        if (p.Kind == PartyKind.Monster) { Plunder(p, v); if (p.Task == "pillage") p.Task = "home"; }
        else
        {
            Raided(v);
            if (p.Kind == PartyKind.Lord) { Score(p.Faction, v.Faction, 20); p.Task = "patrol"; }
            else
            {
                p.Gold += B.HoldoutRaidLoot;
                p.Task = "roam";
                // Brigands come away with new hands: the longer they are let be, the worse they are.
                if (p.Companies.Count > 0 && p.Men < BandCap)
                {
                    var c = p.Companies[0];
                    c.Stacks[0].Men += Math.Min(Math.Min(BandCap - p.Men, Rules.Room(c, c.Troop)), Math.Max(1, p.Men / 8));
                }
            }
        }
        v.BurntUntil = v.ThreatUntil = (float)S.Hours + B.RaidBurnDays * 24;
        v.RaidedAt = (float)S.Hours;
        v.Recruits = v.RecruitsTaken = 0;
        var seat = SeatOf(v);
        v.Prosperity = MathF.Max(0, v.Prosperity - 20);
        if (seat != v) seat.Unrest = MathF.Min(100, seat.Unrest + 6);
        if (Concerns(v)) Log($"{v.Name} burns.");
    }
}
