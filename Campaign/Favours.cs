using Microsoft.Xna.Framework;

namespace Ironfield;

/// Men a lord lent you (a company of yours until then), and crowns you borrowed of one.
public sealed class LentMen { public int Lord = -1, Company = -1, Men; public float Until; }
public sealed class Loan { public int Lord = -1, Amount; public float Due; }

/// Campaign: favours (docs/pre-demo/AUDIENCE.md). A lord you helped owes you; you spend what he owes on something real (his
/// men, his company on the road, a vote, safe passage, a word with his king). A lord who likes you gives one on trust, and
/// then you owe him: he calls it in, and leaving it unpaid costs you.
public sealed partial class Campaign
{
    public const int FavourMax = 3, RideDays = 7, LentDays = 14, PassageDays = 10, ParoleDays = 20, LoanDays = 30, OweDays = 25;
    public const int LoanCrowns = 400, LoanDue = 460, CofferCrowns = 300, RepayCrowns = 250;
    /// What a favour is spent on: topics of the group FAVOUR.
    public static readonly string[] FavourTopics = { "ride", "men", "council", "passage", "word", "esquires", "remounts" };
    public const float TrustAt = 25;

    /// Favours between you and a lord: above 0 he owes you, below 0 you owe him.
    internal void Owe(Character ch, int n)
    {
        int was = ch.Favour;
        ch.Favour = Math.Clamp(ch.Favour + n, -FavourMax, FavourMax);
        if (ch.Favour < 0 && was >= 0) ch.FavourDay = Day;
    }

    /// Why he will not do you a favour (null: he will): he must owe you one, or like you well enough to give one on trust.
    string? CannotSpend(Character ch)
    {
        if (ch.Favour > 0 || ch.Favour == 0 && OpinionOfYou(ch) >= TrustAt) return null;
        if (ch.Favour < 0) return "YOU ALREADY OWE " + (ch.Female ? "HER" : "HIM");
        return (ch.Female ? "SHE" : "HE") + " OWES YOU NOTHING";
    }

    string? CannotFavour(Character ch, string topic)
    {
        if (CannotSpend(ch) is string why) return why;
        string he = ch.Female ? "SHE" : "HE";
        var p = PartyOfChar(ch);
        switch (topic)
        {
            case "ride" when p == null || p.Down || OnDuty(p) || p.RideUntil > S.Hours: return $"{he} HAS DUTIES";
            case "men" when p == null || p.Men < Scaled(30): return $"{he} HAS NO MEN TO SPARE";
            case "men" when LentStack(p) == null: return $"{he} HAS NO MEN TO SPARE";
            case "men" when Player.Companies.Count >= Slots: return "NO FREE COMPANY";
            case "men" when RoomForMen < Scaled(4): return "YOUR PARTY IS FULL";
            case "men" when S.Lent.Any(l => l.Lord == ch.Id): return $"{he} HAS LENT YOU MEN ALREADY";
            case "council" when ch.Faction != Captain.Contract || !Captain.Fealty: return "ONLY A LORD OF YOUR OWN REALM VOTES IN YOUR COUNCIL";
            case "council" when ch.Pledge >= 0: return $"{he} IS PLEDGED ALREADY";
            case "word" when RulerOf(ch.Faction) is not Character king || king == ch || king == Me: return $"{he} ANSWERS TO NO KING";
            case "esquires" when RoomForMen < Scaled(3): return "YOUR PARTY IS FULL";
            case "esquires" when Player.Companies.Count >= Slots: return "NO FREE COMPANY";
        }
        return null;
    }

    static TroopStack? LentStack(Party p) => p.Companies.Where(c => Rules.RoleOf(c) != "casters").SelectMany(c => c.Stacks)
        .Where(s => s.Men >= 4 && !s.Type.Wild && !s.Type.Noble && s.Type.Order == "").OrderByDescending(s => Math.Min(s.Men, 40)).ThenBy(s => s.Type.Tier).FirstOrDefault();

    /// Do the favour; what it gave, in words (the purse of favours is drawn on).
    string DoFavour(Character ch, string topic)
    {
        var p = PartyOfChar(ch);
        string given = "";
        switch (topic)
        {
            case "ride":
                p!.RideUntil = (float)S.Hours + RideDays * 24; p.Task = "follow"; p.TaskUntil = 0; p.ChaseId = -1;
                Remember(ch, Me, "we rode together", 3);
                given = $"{p.Men} men ride with you for {RideDays} days."; break;
            case "men":
                var st = LentStack(p!)!;
                int n = Math.Min(Math.Min(st.Men, Scaled(13)), RoomForMen);
                var co = NewCompany(st.Troop, Rules.TroopRole(st.Troop), n, 0);
                n = Math.Min(n, Math.Max(1, (int)(Rules.Cap(Rules.RoleOf(co)) / MathF.Max(0.1f, Rules.Weight(Rules.RoleOf(co), st.Type)))));
                co.Stacks[0].Men = n;
                co.Name = $"{HouseOf(ch)?.Name ?? ch.Name}'s Men";
                st.Men -= n;
                Player.Companies.Add(co);
                S.Lent.Add(new LentMen { Lord = ch.Id, Company = co.Id, Men = n, Until = (float)S.Hours + LentDays * 24 });
                given = $"{n} {Troops.Get(st.Troop).Name} are yours for {LentDays} days."; break;
            case "council": ch.Pledge = S.CaptainChar; given = "The vote is pledged to you."; break;
            case "passage": S.Passage[ch.Faction] = (float)S.Hours + PassageDays * 24; given = $"The road is open to you for {PassageDays} days."; break;
            case "word": Remember(RulerOf(ch.Faction)!, Me, $"{ch.Name} spoke for you", 15); given = $"{RulerOf(ch.Faction)!.Name} will hear of it."; break;
            case "esquires":
                int k = Math.Min(Scaled(3), RoomForMen);
                string troop = NobleTroop(ch.Culture is "" or "common" ? Factions.CultureOf(ch.Faction) : ch.Culture, false);
                Player.Companies.Add(NewCompany(troop, Rules.TroopRole(troop), k, 0));
                given = $"{k} {Troops.Get(troop).Name} join you."; break;
            case "remounts": Player.Horses += Scaled(2); given = $"{Scaled(2)} horses are led to your lines."; break;
        }
        Owe(ch, -1);
        Log($"{ch.Name} does you a favour. {given}");
        return given;
    }

    /// The lord you promised `want` to (a fief, the staff) in this realm, if any.
    Character? Backed(int f, string want) => S.Characters.FirstOrDefault(c => c.Kind == "lord" && !c.Dead && c.Faction == f && c.Promise == want && c.Want == want);

    /// A lord pledged to a candidate votes for that candidate; the pledge is spent.
    Character? Pledged(Character voter, IReadOnlyList<Character> cands)
    {
        if (voter.Pledge < 0) return null;
        var c = cands.FirstOrDefault(x => x.Id == voter.Pledge);
        if (c != null) voter.Pledge = -1;
        return c;
    }

    /// Daily: lent men go home, loans fall due, debts go sour, promises of peace lapse.
    internal void FavoursDaily()
    {
        foreach (var l in S.Lent.Where(l => S.Hours >= l.Until).ToList()) MenGoHome(l);
        foreach (var l in S.Loans.Where(l => S.Hours >= l.Due).ToList())
        {
            S.Loans.Remove(l);
            if (CharacterById(l.Lord) is not { Dead: false } ch) continue;
            Remember(ch, Me, "you never repaid my loan", -25);
            Owe(ch, -2);
            LogYours($"{ch.Name}'s loan is overdue. Word of it goes round.");
        }
        foreach (var ch in S.Characters)
            if (ch.Favour < 0 && Day - ch.FavourDay > OweDays && !ch.Dead)
            {
                Remember(ch, Me, "you never paid what you owed", -12);
                ch.Favour++; ch.FavourDay = Day;
                LogYours($"{ch.Name} has waited long enough for the favour you owe.");
            }
        if (S.Passage.Count > 0) foreach (int f in S.Passage.Where(x => x.Value <= S.Hours).Select(x => x.Key).ToList()) S.Passage.Remove(f);
        if (S.Parole.Count > 0) foreach (int id in S.Parole.Where(x => x.Value <= S.Hours).Select(x => x.Key).ToList()) S.Parole.Remove(id);
    }

    void MenGoHome(LentMen l)
    {
        S.Lent.Remove(l);
        var ch = CharacterById(l.Lord);
        var co = Player.Companies.FirstOrDefault(c => c.Id == l.Company);
        int back = co == null ? 0 : co.Men + co.Wounded;
        if (co != null)
        {
            Player.Companies.Remove(co);
            if (ch != null && PartyOfChar(ch) is { Down: false } home) home.Companies.Add(co);
        }
        if (ch == null || ch.Dead) return;
        LogYours(back == 0 ? $"None of {ch.Name}'s men come home." : $"{back} of {ch.Name}'s {l.Men} men go home.");
        if (back == 0) { Remember(ch, Me, "my men never came home", -15); Owe(ch, -1); } // dead to the last, or kept in your own ranks
        else if (back < l.Men * 0.4f) Remember(ch, Me, "you spent my men", -10);
        else Remember(ch, Me, "you brought my men home", 4);
    }

    /// He gave you his word (or his realm safe conduct): he will not fight you, nor you him.
    internal bool Sworn(Party p) => S.Passage.Count > 0 && p.Kind == PartyKind.Lord && S.Passage.TryGetValue(SideOf(p), out float u) && u > S.Hours
        || S.Parole.Count > 0 && p.CharId >= 0 && S.Parole.TryGetValue(p.CharId, out float v) && v > S.Hours;

    /// Whether a lord with nothing pressing keeps his hall these two days (by his id and the day, not the dice): two lords in
    /// five in peace, one in five at war.
    internal bool KeepsHall(Party p) => p.KnightOrder == "" && p.HomeId >= 0 && (uint)Rng.Mix(p.Id, Day / 2, 0x4a11) % 5 < (AtWarWithAnyone(p.Faction) ? 1 : 2)
        && SettlementById(p.HomeId) is { } h && h.Faction == p.Faction && Vector2.Distance(p.Pos, h.Pos) < 160 * Map.Spread;

    // ---------- what he knows ----------

    /// The last place a lord told you of, for SHOW ME on the talk screen.
    public (Vector2 Pos, string What)? TalkMark;

    /// The weakest seat of a realm he (or you) fights, with its garrison.
    string WallsNews(Character ch)
    {
        int us = Captain.Contract >= 0 && !FactionsAtWar(ch.Faction, Captain.Contract) ? Captain.Contract : ch.Faction;
        var weak = S.Settlements.Where(s => s.Kind != SettlementKind.Village && (FactionsAtWar(ch.Faction, s.Faction) || FactionsAtWar(us, s.Faction)) && s.Faction != ch.Faction)
            .OrderBy(s => GarrisonParty(s).Men + Vector2.Distance(s.Pos, Player.Pos) * 0.15f).FirstOrDefault();
        if (weak == null) return Words.Of("Nobody has given us cause to count spears.", "No party has given us reason to assess defences.", "Nobody's walls I'm watching.", "No one has given us reason to count spears.", "Nobody we're riding on just now.", "No wars on the books, so I haven't looked.", "None has given us cause to number their spears.").In(CultureOfCharacter(ch));
        AddIntel(weak.Id, true, weak.Name);
        TalkMark = (weak.Pos, weak.Name);
        return string.Format(Words.Of("{0} is thin: {1} men on its walls.", "{0} is weakly held, with {1} men on the walls.", "{0}'s weak. {1} on the walls.", "{0} is poorly guarded, only {1} upon its walls.", "{0}'s thin. {1} on the walls.", "{0}'s going cheap: {1} men on the walls.", "{0} stands weak, with {1} men on the walls.").In(CultureOfCharacter(ch)), weak.Name, GarrisonParty(weak).Men);
    }

    /// The lord likeliest to leave his king: worst opinion of him, not loyal.
    string HeartsNews(Character ch)
    {
        Character? who = null; float worst = 0;
        foreach (var l in S.Characters.Where(c => c.Kind == "lord" && !c.Dead && c != ch && !c.Traits.Contains("Loyal") && c.Faction >= 0 && PartyById(c.PartyId) is { Captive: false }))
            if (RulerOf(l.Faction) is Character k && k != l && OpinionOf(l, k) is float o && o < worst) { worst = o; who = l; }
        if (who == null) return Words.Of("They all love their kings, or say so.", "All profess loyalty to their sovereigns.", "All love their kings. So they say.", "All love their kings, or so they tell me.", "Every one rides for their king, they say.", "Everyone's loyal, according to everyone.", "All profess love for their kings. God knows the truth.").In(CultureOfCharacter(ch));
        who.WantKnown = true;
        if (PartyOfChar(who) is { Down: false } p) TalkMark = (p.Pos, who.Name);
        return string.Format(Words.Of("{0} would not weep for {1} king.", "{0} would not greatly mourn {1} sovereign.", "{0} won't cry for {1} king.", "I think {0} would shed no tear for {1} king.", "{0} wouldn't ride far for {1} king.", "{0} is open to offers, where {1} king's concerned.", "{0} would not weep for {1} king, God forgive.").In(CultureOfCharacter(ch)), who.Name, His(who)) + " " + Want3(who);
    }

    /// A lord's want told by another.
    string Want3(Character ch) => ch.Want switch
    {
        "fief" => "Land would turn that head.", "revenge" => $"It is {HouseById(ch.WantOn)?.Name ?? "an old enemy"} that rankles.",
        "peace" => "Too many sons buried.", "marshal" => "Passed over for the staff.", "office" => "He covets a chair at court.", "wealth" => "The debts there are no secret.",
        "match" => "There is a daughter to marry.", "glory" => "A song would do it.", "monster" => "Nobody has cleared the beasts from that land.", _ => "",
    };
}
