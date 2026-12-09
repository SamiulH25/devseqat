using Microsoft.Xna.Framework;

namespace Ironfield;

/// A companion's work away from your side (docs/COMPANIONS.md): errands of a few days by his role, keeping one of your fiefs, and
/// what becomes of his ambition. Outcomes follow from who he is, not from dice.
public sealed partial class Campaign
{
    /// An errand: what it is called, who may go ("" = anyone), the days, the crowns he takes, the bond it asks, and what it brings.
    public sealed record ErrandDef(string Id, string Label, string Role, int Days, int Cost, int Bond, string Line);

    public static readonly ErrandDef[] ErrandList =
    {
        new("scout", "RIDE AHEAD", "Scout", 3, 0, 0, "The bands about you named, and two places worth a visit."),
        new("buy", "BUY STORES", "Quartermaster", 3, 60, 0, "Eight days of food, bought where it is cheap."),
        new("herbs", "GATHER HERBS", "Surgeon", 3, 0, 0, "Poultices for ten days: wounds close half as fast again."),
        new("drill", "VISIT A DRILL YARD", "Drillmaster", 4, 40, 0, "Every man in your companies learns from it."),
        new("ledger", "CALL IN DEBTS", "Steward", 4, 0, 0, "Coin owed you: more if you hold land."),
        new("recruit", "SPEAK FOR YOU IN A VILLAGE", "", 5, 50, 1, "Men from the nearest friendly village, if your companies have room."),
        new("word", "CARRY WORD TO A LORD", "", 5, 0, 2, "The nearest lord who does not love you thinks better of you."),
        new("spy", "LISTEN AT COURT", "", 4, 40, 0, "Uncovers a secret kept by a lord of the realm for leverage."),
        new("leave", "GO HOME A WHILE", "", 6, 0, 0, "A few days among their own people, and back in better heart."),
    };

    public IEnumerable<ErrandDef> ErrandsFor(Character k) => ErrandList.Where(e => e.Role == "" || e.Role == k.Role);

    Settlement? ErrandVillage(Character k) => S.Settlements.Where(s => s.Kind == SettlementKind.Village && s.Recruits > 0 && s.ThreatUntil <= S.Hours && !(Captain.Contract >= 0 && FactionsAtWar(s.Faction, Captain.Contract)))
        .OrderBy(s => Vector2.Distance(s.Pos, Player.Pos)).FirstOrDefault();

    Character? ErrandLord() => S.Parties.Where(p => p.Kind == PartyKind.Lord && !p.Down && !(Captain.Contract >= 0 && FactionsAtWar(p.Faction, Captain.Contract)))
        .OrderBy(p => Vector2.Distance(p.Pos, Player.Pos)).Select(CharacterOf).FirstOrDefault(l => l != null && !l.Dead && OpinionOfYou(l) < 20);

    public string? CannotSend(Character k, ErrandDef e)
    {
        if (S.Hours < k.WoundedUntil) return "WOUNDED";
        if (!Fit(k)) return "AWAY";
        if (Besieging != null) return "NOT DURING A SIEGE";
        if (BondLevel(k) < e.Bond) return e.Bond == 1 ? "YOU HARDLY KNOW EACH OTHER YET" : "YOU DO NOT TRUST EACH OTHER YET";
        if (S.Gold < e.Cost) return $"NEEDS {e.Cost} CROWNS";
        if (e.Id == "recruit" && ErrandVillage(k) == null) return "NO VILLAGE NEAR HAS MEN TO SPARE";
        if (e.Id == "word" && ErrandLord() == null) return "NO LORD NEAR NEEDS WINNING";
        return null;
    }

    /// Send him: his company fights without him until he is back.
    public string? Send(Character k, ErrandDef e)
    {
        if (CannotSend(k, e) is string why) return why;
        S.Gold -= e.Cost;
        k.Errand = e.Id;
        k.AwayUntil = (float)S.Hours + e.Days * 24;
        LogYours($"{k.Name} rides out: {e.Label.ToLowerInvariant()}. Back in {Nl(e.Days, "day")}.");
        RefreshHeroes();
        return null;
    }

    /// How well he does it: his level, his spirits, and a liking for the road (about 0.8 to 1.5).
    internal static float ErrandWorth(Character k) => Math.Clamp(1 + k.Level * 0.03f + k.Spirits * 0.02f + (k.Loves == "The road" ? 0.1f : 0), 0.8f, 1.5f);

    /// He is back: what he brought.
    void ErrandDaily(Character k)
    {
        if (k.Errand == "" || S.Hours < k.AwayUntil) return;
        float w = ErrandWorth(k);
        string did = "";
        switch (k.Errand)
        {
            case "scout":
                var sites = Sites.Where(s => !SiteSeen(s)).OrderBy(s => Vector2.Distance(s.Pos, Player.Pos)).Take(2).ToList();
                foreach (var s in sites) S.SitesSeen.Add(s.Id);
                var near = S.Parties.Where(p => !p.Down && p != Player && (Hostile(Player, p) || p.Kind == PartyKind.Monster)).OrderBy(p => Vector2.Distance(p.Pos, Player.Pos)).Take(3).ToList();
                did = (near.Count > 0 ? "Near you: " + string.Join("; ", near.Select(p => $"{p.Name} ({p.Men}) to the {Bearing(Player.Pos, p.Pos)}")) + "." : "The country is quiet.")
                    + (sites.Count > 0 ? " Marked: " + string.Join(", ", sites.Select(s => s.Name)) + "." : "");
                break;
            case "buy": { float days = MathF.Round(8 * w); Player.Food += days; did = $"{days:0} days of food."; break; }
            case "herbs": AddBuff("poultices", MathF.Round(10 * w)); did = "Herbs and clean linen for the hurt."; break;
            case "drill": foreach (var st in Player.Companies.SelectMany(c => c.Stacks)) st.AddXp(st.Men * 6 * w); did = "New drill for every company."; break;
            case "ledger": { int coin = (int)((60 + 50 * Fiefs.Count() + Skill("Stewardship")) * w); S.Gold += coin; did = $"{coin} crowns that were owed you."; break; }
            case "recruit":
                if (ErrandVillage(k) is Settlement v)
                {
                    string levy = RecruitTroopFor(v);
                    int room = Math.Min(RoomForMen, Player.Companies.Sum(c => Rules.Fits(c, levy) ? Rules.Room(c, levy) : 0));
                    int n = Math.Min(Math.Min(v.Recruits, room), (int)(Scaled(5) * w)), left = n;
                    foreach (var c in Player.Companies.Where(c => Rules.Fits(c, levy)))
                    {
                        int take = Math.Min(left, Rules.Room(c, levy));
                        if (take <= 0) continue;
                        Rules.AddMen(c, levy, take); left -= take;
                    }
                    v.Recruits -= n;
                    did = n > 0 ? $"{Nl(n, "man", "men")} from {v.Name}." : $"No room for the men {v.Name} offered.";
                }
                else did = "No village would give him men.";
                break;
            case "word":
                if (ErrandLord() is Character l) { Remember(l, Me, $"{k.Name} spoke well of you", 8 * w); did = $"{l.Name} heard him out, and thinks better of you."; }
                else did = "He found no lord who needed winning.";
                break;
            case "spy":
                int f = Captain.Contract >= 0 ? Captain.Contract : (S.Settlements.OrderBy(s => Vector2.Distance(s.Pos, Player.Pos)).FirstOrDefault()?.Faction ?? -1);
                if (UncoverSecret(f) is Secret sec && CharacterById(sec.Lord) is Character target)
                    did = $"Uncovered a secret on {target.Name} ({SecretKindWord(sec.Kind).ToLowerInvariant()}).";
                else did = "The halls were tight-lipped; nothing new turned up.";
                break;
            case "leave": k.Spirits = Math.Max(k.Spirits, 0); Stir(k, 7); Closer(k, 3); Remember(k, Me, "you let me go home a while", 4); did = "Rested, and glad of it."; break;
        }
        GainXp(k, k.Errand == "leave" ? 0 : 3);
        if (k.Errand != "leave") { Closer(k, 2); Stir(k, k.Loves == "The road" ? 2 : 0.5f); }
        k.Errand = ""; k.AwayUntil = 0;
        LogYours($"{k.Name} is back. {did}");
        RefreshHeroes();
    }

    // ---------- keeping a fief ----------

    /// Your towns and castles with nobody to keep them for you.
    public IEnumerable<Settlement> KeeperPosts => Fiefs.Where(s => s.Kind != SettlementKind.Village && !Companions.Any(k => k.PostAt == s.Id));

    public string? CannotKeep(Character k) =>
        !Fit(k) ? "NOT FIT FOR IT NOW" : BondLevel(k) < 2 ? "YOU MUST TRUST EACH OTHER FIRST" : !KeeperPosts.Any() ? "YOU HAVE NO FIEF WITHOUT A KEEPER" : null;

    /// Give him a fief to keep: it is calmer and richer in his hands, and he is out of the field until you call him back.
    public string? Keep(Character k, Settlement s)
    {
        if (CannotKeep(k) is string why) return why;
        if (!KeeperPosts.Contains(s)) return "NOT YOURS TO GIVE";
        k.PostAt = s.Id; k.CompanyId = -1; k.PartyId = -1; k.Word = "";
        Remember(k, Me, $"you gave me {s.Name} to keep", 8);
        LogYours($"{k.Name} takes the keys of {s.Name}.");
        RefreshHeroes();
        return null;
    }

    /// Call him back to the company: he rides two days.
    public void Recall(Character k, string why = "")
    {
        if (k.PostAt < 0) return;
        string where = S.Settlements.FirstOrDefault(s => s.Id == k.PostAt)?.Name ?? "his post";
        k.PostAt = -1; k.PartyId = Player.Id; k.AwayUntil = (float)S.Hours + 48;
        LogYours(why != "" ? why : $"{k.Name} leaves {where} and rides to join you.");
        RefreshHeroes();
    }

    void FiefKeepersDaily()
    {
        foreach (var k in Companions.Where(k => k.PostAt >= 0).ToList())
        {
            var s = S.Settlements.FirstOrDefault(s => s.Id == k.PostAt);
            if (s == null || s.Owner != Player.Id) { Recall(k, $"{s?.Name ?? "His post"} is lost. {k.Name} gets out and rides to you."); continue; }
            float able = 1 + (k.Role is "Steward" or "Quartermaster" ? 0.5f : 0) + k.Level * 0.05f;
            s.Unrest = MathF.Max(0, s.Unrest - 0.4f * able * (k.Traits.Contains("Cruel") ? 0.5f : 1));
            s.Prosperity = MathF.Min(100, s.Prosperity + 0.15f * able);
        }
    }

    // ---------- his ambition ----------

    public const int WealthShare = 500, HomeBattles = 8, MasteryLevel = 6, CommandMet = 3;

    public static string AmbitionText(string a) => a switch
    {
        "land" => "land to hold from you",
        "command" => "a division to lead, and the name of a captain",
        "mastery" => "to be the best at the trade, and teach one who will be better",
        "home" => "to go home one day with honour",
        "knighthood" => "to be made a knight",
        "wealth" => "enough coin never to ask a man for any",
        _ => "",
    };

    /// What stands between him and what he wants (null: you can give it to him now).
    public string? CannotFulfil(Character k) => k.AmbitionTold switch { 0 => "NOT TOLD YOU YET", 2 => "GRANTED", _ => k.Ambition switch
    {
        "land" => CanRaiseVassal(k, out string why) ? null : why,
        "command" => k.CommandBattles < CommandMet ? $"MUST LEAD A DIVISION IN {CommandMet} BATTLES ({k.CommandBattles} SO FAR)" : null,
        "mastery" => k.Level < MasteryLevel ? $"LEVEL {MasteryLevel} FIRST" : k.Student == 0 ? "NEEDS A STUDENT" : null,
        "home" => BattlesOf(k) < HomeBattles ? $"{HomeBattles} BATTLES WITH YOU FIRST ({BattlesOf(k)} SO FAR)" : Companions.Count() < 2 ? "YOU HAVE NOBODY ELSE" : null,
        "knighthood" => CannotDub(k),
        "wealth" => S.Gold < WealthShare ? $"THE SHARE IS {WealthShare} CROWNS" : null,
        _ => "NOTHING",
    } };

    /// Battles he has fought since he joined (with others of the household, or alone by his levels).
    static int BattlesOf(Character k) => Math.Max(k.Together.Values.DefaultIfEmpty(0).Max(), k.Xp / 8);

    /// Give him what he wants.
    public string? Fulfil(Character k)
    {
        if (CannotFulfil(k) is string why) return why;
        switch (k.Ambition)
        {
            case "land": return RaiseVassal(k); // marks the ambition met, and he rides off a lord
            case "command": k.Command = Math.Min(10, k.Command + 2); LogYours($"You name {k.Name} a captain before the whole company."); break;
            case "mastery":
                if (LedBy(k) is CompanyRecord co) foreach (var st in co.Stacks) st.AddXp(st.Men * 20);
                LogYours($"{k.Name} opens a school among the tents. {LedBy(k)?.Name ?? "The company"} learns from it.");
                break;
            case "knighthood":
                return Dub(k); // marks the ambition met
            case "wealth": S.Gold -= WealthShare; LogYours($"You pay {k.Name} a full share: {WealthShare} crowns."); break;
            case "home": GoHome(k); return null;
        }
        AmbitionMet(k);
        RefreshHeroes();
        return null;
    }

    void AmbitionMet(Character k)
    {
        k.AmbitionTold = 2;
        if (k.Word == "ready") k.Word = "";
        Remember(k, Me, "you gave me what I wanted of life", 20);
        Stir(k, 8);
        Closer(k, 10);
    }

    /// He goes home with honour: his name on the stone among the living, and his people send you more of their sons.
    void GoHome(Character k)
    {
        AmbitionMet(k);
        var home = S.Settlements.Where(s => s.Kind == SettlementKind.Village && s.Culture == k.Culture).OrderBy(s => Vector2.Distance(s.Pos, Player.Pos)).FirstOrDefault()
            ?? S.Settlements.Where(s => s.Kind == SettlementKind.Village).OrderBy(s => Vector2.Distance(s.Pos, Player.Pos)).First();
        k.Kind = "home"; k.Lost = "home"; k.DiedDay = Day; k.AtSettlement = home.Id; k.DiedAt = home.Name;
        k.CompanyId = -1; k.PartyId = -1; k.Word = "";
        foreach (var o in Companions.Where(o => o.Sworn == k.Id)) o.Sworn = -1;
        LogYours($"{k.Name} hangs up the {(k.Calling == "" ? "sword" : k.Calling.ToLowerInvariant())} and goes home to {home.Name}. The village will speak well of you.");
        RefreshHeroes();
    }

    /// A village where one of yours went home to sends you a quarter more of its recruits.
    float HomecomerShare(Settlement s) => S.Characters.Any(k => k.Kind == "home" && k.AtSettlement == s.Id) ? 0.25f : 0;
}
