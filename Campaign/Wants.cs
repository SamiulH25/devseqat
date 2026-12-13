using Microsoft.Xna.Framework;

namespace Ironfield;

/// Campaign: lords' wants (docs/archive/LORDS.md LD4). Each lord wants one thing at a time, from his nature and his lot: a fief, revenge
/// on a house, peace, the marshal's staff, wealth, a match for his daughter, glory, or a monster gone from his land. You learn
/// it by asking; helping it is the surest way to win him, and a promise you make and break is remembered. Wants drive his AI
/// (revenge picks his prey, peace weighs on his realm's war, a fief he wants is asked for at the council).
public sealed partial class Campaign
{
    public const int WantDays = 15, PromiseDays = 40;

    /// The want in words, as he would tell it.
    public string WantText(Character ch) => ch.Want switch
    {
        "fief" => Words.Of("I want land of my own.", "I seek an estate of my own.", "I want land.", "What I long for is land of my own.", "I want grazing of my own.", "I want property. Land, in my name.", "I want land of my own, to hold justly.").In(CultureOfCharacter(ch)),
        "revenge" => string.Format(Words.Of("I want {0} to pay for my kin.", "I require redress from {0} for my family.", "{0} owes me blood.", "I wish {0} to answer for my kin.", "{0} owes my herd blood. I want it.", "{0} owes me for my family. I mean to collect.", "I want {0} to answer for my dead.").In(CultureOfCharacter(ch)), HouseById(ch.WantOn)?.Name ?? "my enemies"),
        "peace" => Words.Of("I want this war to end.", "I wish to see this war concluded.", "I want this war done.", "I long for this war to end.", "I want the war over and the herds home.", "I want this war over. It's ruinous.", "I pray for this war to end.").In(CultureOfCharacter(ch)),
        "marshal" => Words.Of("I want the marshal's staff.", "I seek appointment as marshal.", "I want the marshal's staff.", "I would dearly hold the marshal's staff.", "I want to lead the hosts. The staff.", "I want the marshal's staff, and the pay with it.", "I want the marshal's staff, to serve rightly.").In(CultureOfCharacter(ch)),
        "office" => Words.Of("I want a place at court. I would serve the crown better than the fools who sit there now.", "I seek an office at court. I would discharge it better than the present holders.", "I want a seat at court. The ones there are fools.", "I would have a place at court, and serve better than those who sit there.", "I want a place at the Khan's side. The ones there couldn't herd goats.", "I want an office at court. I'd manage it better than that lot.", "I seek a place at court. I would serve more faithfully than those there now.").In(CultureOfCharacter(ch)),
        "wealth" => Words.Of("I want gold. A lord cannot live on honour.", "I require funds. Honour does not maintain a household.", "Gold. Honour doesn't feed anyone.", "I have need of gold. One cannot dine on honour.", "I want silver. Honour won't winter a herd.", "Money. Honour doesn't pay the bills.", "I need gold. Honour alone feeds no one.").In(CultureOfCharacter(ch)),
        "match" => string.Format(Words.Of("I want a good match for {0}.", "I wish to arrange a suitable marriage for {0}.", "I want {0} married well.", "I wish to see {0} well married.", "I want a good rider for {0}.", "I'm looking for a sound match for {0}.", "I wish {0} a good and godly match.").In(CultureOfCharacter(ch)), CharacterById(ch.WantOn)?.Name ?? "my daughter"),
        "glory" => Words.Of("I want a name in the songs: a great battle won.", "I wish to be remembered for a great victory.", "I want a great battle. A song after.", "I would have my name in the songs, for a great victory.", "I want them singing my name after a big fight.", "I want a famous victory. It raises a man's price.", "I would win a great battle, and be remembered.").In(CultureOfCharacter(ch)),
        "monster" => string.Format(Words.Of("I want {0} gone from our land.", "I require the removal of {0} from our territory.", "I want {0} dead.", "I wish our land rid of {0}.", "I want {0} off our grass.", "I want {0} gone. They cost me dearly.", "I want our land delivered from {0}.").In(CultureOfCharacter(ch)), PartyById(ch.WantOn)?.Name ?? "the beasts"),
        "seat" => string.Format(Words.Of("My fathers sat at {0} for {1} years. I want it back.", "My forebears held {0} for {1} years. I intend to recover it.", "My fathers held {0} {1} years. I want it back.", "My fathers sat at {0} for {1} years. I long to have it again.", "My fathers camped at {0} {1} years. I want it back.", "{0} was in the family {1} years. I want it back.", "My fathers held {0} for {1} years. God grant I win it back.").In(CultureOfCharacter(ch)), ch.WantOn >= 0 && ch.WantOn < S.Settlements.Count ? S.Settlements[ch.WantOn].Name : "my hall", HouseOf(ch) is House sh ? SeatYears(sh) : 0),
        _ => Words.Of("I want for nothing.", "I have no requirements.", "I want nothing.", "I am content, thanks be.", "I've all I need.", "Nothing. Books are balanced.", "I want for nothing, thank God.").In(CultureOfCharacter(ch)),
    };

    /// Whether his want has come true (or no longer makes sense).
    bool WantDone(Character ch) => ch.Want switch
    {
        "fief" => SeatsOf(ch) > 0,
        "revenge" => HouseById(ch.WantOn) is not House h || h.Extinct || !(HouseOf(ch)?.Feuds.Contains(h.Id) ?? false),
        "peace" => !Enumerable.Range(0, S.Factions.Count).Any(g => FactionsAtWar(ch.Faction, g)),
        "marshal" => MarshalOf(ch.Faction) == ch,
        "office" => OfficeOf(ch) != null,
        "match" => CharacterById(ch.WantOn) is not { Dead: false, Spouse: < 0 },
        "monster" => PartyById(ch.WantOn) is not { Down: false },
        "seat" => HouseOf(ch) is not House sh || sh.Extinct || HoldsSeat(sh),
        _ => false,
    };

    /// Every WantDays: wants come true or lapse, new ones form, promises are kept or broken.
    internal void WantsDaily()
    {
        // Nobody goes long without a want: the first is chosen as he comes into his own, the rest with the fortnight.
        foreach (var ch in S.Characters)
            if (ch.Want == "" && ch.Kind == "lord" && !ch.Dead && ch.Faction >= 0 && (Day <= 1 || (Day + ch.Id) % 5 == 0)) ChooseWant(ch);
        foreach (var ch in S.Characters)
            if (ch.Promise != "" && Day - ch.PromiseDay > PromiseDays) BrokenWord(ch);
        if (Day % WantDays != 0) return;
        foreach (var ch in S.Characters.Where(c => c.Kind == "lord" && !c.Dead && c.Faction >= 0).ToList())
        {
            if (ch.Want != "" && WantDone(ch)) WantMet(ch, null);
            else if (ch.Want is "wealth" or "glory" && ch.Promise == "" && KRng.Chance(0.25f)) ch.Want = ""; // a passing fancy
            if (ch.Want == "") ChooseWant(ch);
        }
    }

    void BrokenWord(Character ch)
    {
        ch.Promise = "";
        if (ch.Dead) return;
        Remember(ch, Me, "you broke your word", -15);
        Owe(ch, -1);
        LogYours($"You promised {ch.Name} your help, and the time for it is gone.");
    }

    /// The first wants, as a campaign begins.
    void FirstWants() { foreach (var ch in S.Characters) if (ch.Want == "" && ch.Kind == "lord" && !ch.Dead && ch.Faction >= 0) ChooseWant(ch); }

    /// What a promise to help asks of you, and where to go for it (the talk screen and the quests screen).
    public (string Task, Vector2? Place) WantTask(Character ch) => ch.Want switch
    {
        "fief" => ($"Take a seat while you serve the {RealmWord(ch.Faction)}, or carry {ch.Name}'s claim in council", null),
        "seat" => ($"Take {(ch.WantOn >= 0 && ch.WantOn < S.Settlements.Count ? S.Settlements[ch.WantOn].Name : "the old seat")} back for {HouseOf(ch)?.Name ?? "his house"}, or carry the claim in council", ch.WantOn >= 0 && ch.WantOn < S.Settlements.Count ? S.Settlements[ch.WantOn].Pos : null),
        "marshal" => ($"Win the council's votes for {ch.Name} as marshal", null),
        "office" => ($"Speak for {ch.Name} when the ruler next grants an office", null),
        "revenge" => ($"Beat {HouseById(ch.WantOn)?.Name ?? "the enemy house"} in the field", PlaceOfHouse(ch.WantOn)),
        "peace" => ($"Win the {RealmWord(ch.Faction)} their peace", null),
        "wealth" => ($"Fill {ch.Name}'s coffers ({CofferCrowns} crowns)", PartyOfChar(ch)?.Pos),
        "match" => ($"Wed {CharacterById(ch.WantOn)?.Name ?? "the daughter of the house"}", null),
        "glory" => ($"Win a great battle beside the {RealmWord(ch.Faction)}", null),
        "monster" => ($"Destroy {PartyById(ch.WantOn)?.Name ?? "the beasts"}", PartyById(ch.WantOn)?.Pos),
        _ => ("", null),
    };
    Vector2? PlaceOfHouse(int house) => S.Characters.FirstOrDefault(c => c.Kind == "lord" && !c.Dead && c.House == house && PartyById(c.PartyId) is { Down: false }) is Character f ? PartyById(f.PartyId)!.Pos : null;
    /// A realm's name without its article ("the The Skarlands").
    string RealmWord(int f) => f >= 0 && f < FactionNames.Length ? FactionNames[f].StartsWith("The ") ? FactionNames[f][4..] : FactionNames[f] : "realm";

    void ChooseWant(Character ch)
    {
        bool Is(string t) => ch.Traits.Contains(t);
        var options = new List<(string Want, int On, float Weight)>();
        if (HouseOf(ch) is House h && h.Feuds.Count > 0) options.Add(("revenge", h.Feuds[0], 3));
        if (HouseOf(ch) is House dh && dh.Lost > 0 && dh.Seat >= 0 && !HoldsSeat(dh)) options.Add(("seat", dh.Seat, 6)); // driven from the old hall: it comes before anything else (Seats.cs)
        bool atWar = Enumerable.Range(0, S.Factions.Count).Any(g => FactionsAtWar(ch.Faction, g));
        if (atWar && (Is("Cautious") || Exhaustion(ch.Faction) > 40)) options.Add(("peace", -1, Is("Cautious") ? 2 : 1));
        if (SeatsOf(ch) == 0) options.Add(("fief", -1, Is("Ambitious") || Is("Greedy") ? 2 : 0.6f));
        if (Is("Ambitious") && MarshalOf(ch.Faction) != ch) options.Add(("marshal", -1, 1));
        if (Is("Greedy")) options.Add(("wealth", -1, 1.5f));
        if ((Is("Ambitious") || Is("Greedy")) && OfficeOf(ch) == null && RulerOf(ch.Faction) != ch) options.Add(("office", -1, 0.8f)); // a chair at court (Offices.cs)
        if (ch.Children.Select(CharacterById).FirstOrDefault(k => k is { Dead: false, Female: true, Spouse: < 0 } && k.Age >= 16) is Character d) options.Add(("match", d.Id, 1.2f));
        if (atWar && (Is("Reckless") || Is("Ambitious"))) options.Add(("glory", -1, 1));
        if (Holdouts.FirstOrDefault(m => !m.Down && Map.ProvinceAt(m.Pos) is Province pr && S.Provinces[pr.Id].Faction == ch.Faction) is Party lair) options.Add(("monster", lair.Id, 1));
        if (options.Count == 0) return;
        float total = options.Sum(o => o.Weight), roll = KRng.Float() * total;
        foreach (var o in options)
        {
            roll -= o.Weight;
            if (roll > 0) continue;
            ch.Want = o.Want; ch.WantOn = o.On; ch.WantKnown = false; ch.Promise = "";
            return;
        }
    }

    /// His want came true. If you brought it about (`byYou`), or had promised to, he remembers it.
    void WantMet(Character ch, string? byYou)
    {
        if (byYou != null) { Remember(ch, Me, byYou, 25); Owe(ch, ch.Promise != "" ? 2 : 1); }
        else if (ch.Promise == ch.Want && ch.Promise != "") { Remember(ch, Me, "you kept your word", 10); Owe(ch, 1); }
        ch.Want = ""; ch.WantOn = -1; ch.Promise = ""; ch.WantKnown = false;
    }

    /// How hard a realm's lords press for peace (LD4): 4 for each lord who wants it, to its weariness.
    float PeaceWanted(int f) => 4 * S.Characters.Count(c => c.Kind == "lord" && !c.Dead && c.Faction == f && c.Want == "peace");

    /// A lord who wants revenge on q's house hunts q first.
    bool Revenge(Party p, Party q) => CharacterOf(p) is { Want: "revenge" } ch && CharacterOf(q) is Character t && t.House == ch.WantOn;

    /// You did something lords may have wanted: credit each lord whose want it was.
    void HelpedWant(string want, Func<Character, bool> fits, string what)
    {
        foreach (var ch in S.Characters.Where(c => c.Kind == "lord" && !c.Dead && c.Want == want && fits(c)).ToList()) WantMet(ch, what);
    }
}
