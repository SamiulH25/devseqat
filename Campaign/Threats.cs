using Microsoft.Xna.Framework;

namespace Ironfield;

/// Lord quests and the named threats the world raises (step F8): a lord's favour as a quest, a price on a band's head,
/// brigand kings and pretenders. Their events come through the events' queue (Campaign/EventDirector.cs).
public sealed partial class Campaign
{
    /// A band this big (scaled) can be crowned: under the roaming cap (`Balance.BanditMenMax`), or there would be no king.
    public const int BrigandKingMen = 18;

    // ---------- lord quests (8) ----------

    /// A lord's quest, on the contract machinery: find his father's sword (S3), hunt a lord at war with his realm, or clear the
    /// worst band near his home.
    /// The reward is mostly his favour.
    string? GiveQuest(Character giver)
    {
        var home = PartyById(giver.PartyId) is Party gp && gp.HomeId >= 0 ? SettlementById(gp.HomeId) : null;
        var at = home?.Pos ?? Player.Pos;
        float deadline = (float)S.Hours + 12 * 24;
        Contract? q = null;
        if (rng.Chance(0.35f) && RelicQuest(giver, at) is Contract relic)
            q = relic;
        else if (S.Parties.Where(p => p.Kind == PartyKind.Lord && !p.Down && FactionsAtWar(giver.Faction, p.Faction) && Hostile(Player, p))
                .OrderBy(p => Vector2.Distance(p.Pos, at)).FirstOrDefault() is Party rival)
            q = new Contract { Kind = "hunt", Target = rival.Id, Reward = 150, Text = $"Defeat {rival.Name} for {giver.Name}." };
        else if (S.Parties.Where(p => p.Kind == PartyKind.Bandit && !p.Down).OrderBy(p => Vector2.Distance(p.Pos, at)).FirstOrDefault() is Party band)
            q = new Contract { Kind = "clear", Target = band.Id, Reward = 100, Text = $"Destroy the {band.Name} for {giver.Name}." };
        if (q == null) return "He finds there is nothing you can do after all.";
        q.Id = S.NextId++;
        q.Faction = Captain.Contract;
        q.Deadline = deadline;
        q.Giver = giver.Id;
        S.Contracts.Add(q);
        return $"Quest: {q.Text}";
    }

    /// A price on a band's head, as a contract of your own.
    string? Bounty(Party? band)
    {
        if (band == null || band.Down || S.Contracts.Any(k => k.Target == band.Id)) return null;
        S.Contracts.Add(new Contract
        {
            Id = S.NextId++, Kind = "clear", Target = band.Id, Faction = Captain.Contract, Deadline = (float)S.Hours + 15 * 24,
            Reward = 200 + Rules.PerMan(Rules.Strength(band) / 2) + (band.CharId >= 0 ? 400 : 0), Text = $"Destroy the {band.Name}.",
        });
        return $"A bounty is posted on the {band.Name}.";
    }

    // ---------- named threats (8) ----------

    /// A job on a living brigand king's head never runs out: he rides where he likes, often far off.
    public bool Untimed(Contract c) => c.Kind is "hunt" or "clear" && PartyById(c.Target) is { Down: false } p && CharacterOf(p) is { Kind: "brigand" };

    /// Daily: the largest band, grown past a size, crowns its chief a brigand king; a king grows, and burns villages near him.
    void BrigandKingsDaily()
    {
        var king = S.Parties.FirstOrDefault(p => p.Kind == PartyKind.Bandit && !p.Down && p.CharId >= 0 && CharacterById(p.CharId) is { Kind: "brigand" });
        if (king != null) S.KingSeenDay = Day;
        if (king == null && Day >= B.BrigandKingDay && (S.KingSeenDay == 0 || Day - S.KingSeenDay >= B.BrigandKingGap))
        {
            var big = S.Parties.Where(p => p.Kind == PartyKind.Bandit && !p.Lair && !p.Down && p.HomeId < 0 && p.CharId < 0 && p.Men >= Scaled(BrigandKingMen) && Vector2.Distance(p.Pos, Player.Pos) > BanditReach).OrderByDescending(p => p.Men).FirstOrDefault();
            if (big != null) Crown(big);
        }
        else if (king != null)
        {
            if (S.KingCrownedDay == 0) S.KingCrownedDay = Day; // an older save's king starts his rise now
            GrowHost(king);
            // His riders need no hours at it: a village a day goes up.
            if (RaidTarget(king, 25) is Settlement v) BurnVillage(v, king);
        }
    }

    /// Each day more outlaws come in to him, better armed the longer he reigns, until his host is as big as it can be.
    void GrowHost(Party king)
    {
        int men = Math.Min(Scaled(B.BrigandKingGrow), Scaled(B.BrigandKingMax) - king.Men);
        if (men <= 0) return;
        var own = OutlawSignature.GetValueOrDefault(OutlawLand(Map.ProvinceAt(king.Pos)), OutlawFoot);
        var kind = (Day % 4) switch { 1 => OutlawBows, 3 => OutlawHorse, 2 => own, _ => OutlawFoot };
        Enlist(king, OutlawTroop(kind, Math.Clamp(2 + (Day - S.KingCrownedDay) / 20, 2, BandTierMax)), men);
    }

    /// Men into the companies of their kind that have room, and new companies for the rest.
    void Enlist(Party p, string troop, int men)
    {
        foreach (var c in p.Companies)
        {
            if (men <= 0 || c.Stacks.All(s => s.Troop != troop)) continue;
            int n = Math.Min(men, Rules.Room(c, troop));
            c.Stack(troop).Men += n;
            men -= n;
        }
        if (men > 0) Raise(p, troop, men);
    }

    /// For his first two months a brigand king is gathering his host: no AI army can bring him to battle and no crusade is
    /// called, so only you can end him early.
    bool KingRising(Party p) => p.CharId >= 0 && CharacterOf(p) is { Kind: "brigand" } && Day - S.KingCrownedDay < B.BrigandKingRiseDays;

    /// A band's chief becomes a brigand king: a named character with a growing host.
    internal void Crown(Party band)
    {
        var n = Names.Get();
        var ch = NewCharacter("brigand", PersonName(Factions.Common), -1, Factions.Common, 2);
        ch.PartyId = band.Id;
        band.CharId = ch.Id;
        S.KingSeenDay = S.KingCrownedDay = Day;
        band.Name = $"{ch.Name.Split(' ')[0]}'s Host";
        string troop = band.Companies.FirstOrDefault()?.Troop ?? "brevon_fyrd";
        band.Companies.Add(NewCompany(troop, Rules.TroopRole(troop), Scaled(16), 0));
        Log($"{ch.Name} gathers the brigands of the land and calls himself their king.");
        Force("brigand_king", new PendingEvent { Party = band.Id, Lord = ch.Id });
    }

    /// A brigand king or a pretender beaten in the field is gone for good.
    internal void ThreatFalls(Party p, bool byYou)
    {
        if (CharacterOf(p) is not Character ch) return;
        if (byYou && ch.Kind == "brigand")
        {
            // The trophy: his banner is yours, to burn or to lay before your liege.
            Captain.Standards.Add(new TakenStandard { From = ch.Name, Field = Map.ProvinceAt(p.Pos).Name, Lord = ch.Id, Palette = 3, Day = Day, Design = KingArms(ch).Design });
            LogYours($"You carry off the banner of {ch.Name}.");
        }
        ch.Dead = true;
        ch.PartyId = -1;
        if (ch.Kind == "brigand") S.KingSeenDay = Day; // the peace is counted from his fall
        if (ch.Kind == "brigand") Log($"{ch.Name}, the brigand king, is dead{(byYou ? " by your hand" : "")}.");
        if (ch.Kind == "pretender") Log($"{ch.Name} is beaten and the rising is over.");
        if (byYou) Captain.Renown += ch.Kind == "brigand" ? 25 : 15;
    }

    /// A rising led by a pretender: a named leader, and a seat that opens its gates sooner while he is at large.
    void RaisePretender(Settlement s, Party rebels)
    {
        var n = Names.Get();
        var ch = NewCharacter("pretender", rng.Pick(n.LordsOf(s.Culture)) + " of " + s.Name, s.Faction, s.Culture, 2);
        ch.PartyId = rebels.Id;
        rebels.CharId = ch.Id;
        rebels.Name = $"{ch.Name.Split(' ')[0]}'s Rising";
        rebels.Companies.Add(NewCompany(Factions.Root(s.Culture), Rules.TroopRole(Factions.Root(s.Culture)) == "horse" ? "horse" : "infantry", 12, 0, s));
        Log($"{ch.Name} claims {s.Name} and leads its rebels.");
        if (s.Owner == Player.Id) Force("pretender", new PendingEvent { Settlement = s.Id, Party = rebels.Id, Lord = ch.Id });
    }

    /// While a pretender is abroad his seat goes over at 85 unrest rather than 100.
    float DefectThreshold(Settlement s) => Rebels(s) is Party r && CharacterOf(r) is { Kind: "pretender" } ? 85 : DefectAt;
}
