namespace Ironfield;

/// The court (docs/pre-demo/NOBLE_HOUSES.md NH4): each realm's offices beside the marshal's staff (Steward, Chancellor, Spymaster,
/// Master of Horse, Warden of the March), granted by the ruler at the council for a term. Each gives the realm a perk while a living
/// lord of it holds it. Offices are patronage: the one who gets it thanks the ruler, those who sought it and were passed over
/// remember it. A count or better sworn to the realm may seek one; a king grants them himself.
public enum Office { Steward, Chancellor, Spymaster, MasterOfHorse, Warden }

/// An office: what it gives the realm, what it gives you if you hold it, the trait a ruler looks for, and its weekly stipend.
public sealed record OfficeDef(Office Id, string Perk, string Yours, string Fits, int Stipend);

public sealed partial class Campaign
{
    /// Councils an office is held before it is granted again (staggered by office, so not all fall due at once).
    public const int OfficeTerm = 4;
    /// Passed over for an office you sought, the house that got it, and the thanks of the one who did.
    public const float OfficeSnub = -6, OfficeRivalry = -3, OfficeThanks = 10;

    public static readonly OfficeDef[] Offices =
    {
        new(Office.Steward, "THE REALM'S CHEST TAKES A TENTH MORE FROM ITS SEATS", "A STIPEND OF 25 CROWNS A WEEK", "Greedy", 25),
        new(Office.Chancellor, "LORDS BEAR MORE BEFORE THEY GO OVER TO ANOTHER CROWN", "YOUR VOICE COUNTS TWICE IN COUNCIL", "Honourable", 10),
        new(Office.Spymaster, "A LORD ABOUT TO TURN COAT IS OFTEN FOUND OUT", "YOU KNOW WHAT EVERY LORD OF THE REALM WANTS", "Cruel", 10),
        new(Office.MasterOfHorse, "THE REALM'S HOSTS MARCH FASTER", "HORSES COST A FIFTH LESS", "Reckless", 10),
        new(Office.Warden, "THE REALM'S GARRISONS FILL FASTER", "A STIPEND OF 10 CROWNS A WEEK", "Cautious", 10),
    };

    /// Each people's words for its offices, in `Office` order. A people without hereditary titles fills the same chairs.
    static readonly Dictionary<string, string[]> OfficeWords = new()
    {
        ["azure"] = new[] { "Steward", "Chancellor", "Spymaster", "Master of Horse", "Warden of the March" },
        ["crimson"] = new[] { "Treasurer", "Chancellor", "Master of Secrets", "Constable", "Warden of the Passes" },
        ["northern"] = new[] { "Hall-Steward", "Lawspeaker", "Eye of the Jarl", "Horse-Thegn", "Shore-Warden" },
        ["southern"] = new[] { "Keeper of Wells", "Chancellor of the Colleges", "Master of Whispers", "Master of the Stud", "Warden of the Sands" },
        ["steppe"] = new[] { "Keeper of the Treasury", "Speaker of the Khuriltai", "Master of Scouts", "Master of the Herds", "Warden of the Marches" },
        ["league"] = new[] { "Chamberlain of the Counting", "Chancellor", "Keeper of Secrets", "Master of Remounts", "Warden of the Fens" },
        ["order"] = new[] { "Treasurer", "Seneschal", "Master of the Watch", "Turcopolier", "Warden of the Passes" },
    };

    public string OfficeWord(int f, Office o) => (OfficeWords.TryGetValue(PeopleOfRealm(f), out var w) ? w : OfficeWords["azure"])[(int)o];

    /// Who holds an office now: a living lord of the realm, or you while sworn to it; null if the chair is empty.
    public Character? HolderOf(int f, Office o)
    {
        if (f < 0 || f >= S.Factions.Count || !S.Factions[f].Offices.TryGetValue(o.ToString(), out int id)) return null;
        if (id == S.CaptainChar) return Captain.Fealty && Captain.Contract == f && Rank != Rank.King ? Me : null;
        return CharacterById(id) is { Kind: "lord", Dead: false } c && c.Faction == f ? c : null;
    }

    /// Whether a realm's office is filled (its perk works).
    public bool Filled(int f, Office o) => HolderOf(f, o) != null;

    /// The office you hold in the realm you serve, if any.
    public Office? MyOffice => Captain.Fealty ? Enum.GetValues<Office>().Cast<Office?>().FirstOrDefault(o => HolderOf(Captain.Contract, o!.Value) == Me) : null;

    /// The office a lord holds in his realm, if any.
    public Office? OfficeOf(Character c) => c.Faction < 0 ? null : Enum.GetValues<Office>().Cast<Office?>().FirstOrDefault(o => HolderOf(c.Faction, o!.Value) == c);

    /// Why you may not seek this office now; null if you may (the ruler weighs you at the next council).
    public string? CannotSeekOffice(Office o)
    {
        int f = Captain.Contract;
        if (!Captain.Fealty || f < 0) return "SWEAR FEALTY FIRST";
        if (RulerOf(f) == Me) return "YOU GRANT THE OFFICES";
        if (MyPeer < Peer.Count) return $"A {PeerWord(f, Peer.Count).ToUpperInvariant()} OR HIGHER HOLDS OFFICE";
        if (MyOffice == o) return "YOU HOLD IT";
        if (MyOffice != null) return "YOU HOLD AN OFFICE ALREADY";
        return Captain.SeekOffice == (int)o ? AskedOffice : null;
    }

    public const string AskedOffice = "YOU HAVE ASKED: THE COUNCIL WILL DECIDE";

    /// Ask the ruler for an office: you stand for it when it next falls due at the council (one at a time).
    public string? SeekOffice(Office o)
    {
        if (CannotSeekOffice(o) is string why) return why;
        Captain.SeekOffice = (int)o;
        LogYours($"You let it be known at court that you would serve as {OfficeWord(Captain.Contract, o)}.");
        return null;
    }

    /// Give up the office you hold.
    public string? ResignOffice()
    {
        if (MyOffice is not Office o) return "YOU HOLD NO OFFICE";
        S.Factions[Captain.Contract].Offices.Remove(o.ToString());
        LogYours($"You lay down the office of {OfficeWord(Captain.Contract, o)}.");
        return null;
    }

    /// As king: why you may not grant this office to this lord; null if you may.
    public string? CannotGrantOffice(Office o, Character c)
    {
        int f = Captain.Contract;
        if (f < 0 || RulerOf(f) != Me) return "ONLY THE RULER GRANTS OFFICES";
        if (c.Kind != "lord" || c.Dead || c.Faction != f) return "NOT A LORD OF YOUR REALM";
        if (HolderOf(f, o) == c) return "HE HOLDS IT";
        if (OfficeOf(c) != null) return "HE HOLDS ANOTHER OFFICE";
        return null;
    }

    /// As king: grant an office. The lord thanks you; those who wanted a place at court and did not get it remember.
    public string? GrantOffice(Office o, Character c)
    {
        if (CannotGrantOffice(o, c) is string why) return why;
        Appoint(Captain.Contract, o, c, Me);
        return null;
    }

    /// Lords of the realm who could hold an office: none holds another, the ruler and the marshal are busy.
    IEnumerable<Character> OfficeCandidates(int f, Office o) => S.Characters.Where(c => c.Kind == "lord" && !c.Dead && c.Faction == f
        && c.Id != S.Factions[f].Ruler && c.Id != S.Factions[f].Marshal && PartyById(c.PartyId) is { Captive: false }
        && (OfficeOf(c) is not Office held || held == o));

    /// How much the ruler would like this man in this chair: his regard, the trait it wants, his house's standing, a lord who
    /// wants a place at court, the sitting holder, and the lord you promised to speak for.
    float OfficeScore(int f, Office o, Character ruler, Character c, Character? backed)
    {
        if (c == Me) return OpinionOfYou(ruler) + 10 + (Captain.Renown / 50f);
        float s = OpinionOf(ruler, c) + (c.Traits.Contains(Offices[(int)o].Fits) ? 15 : 0) + (HouseOf(c)?.Prestige ?? 0) / 5f;
        if (c.Want == "office") s += 8;
        if (HolderOf(f, o) == c) s += 10;
        if (c == backed) s += 25;
        return s;
    }

    /// Council: the offices. An empty chair is filled at once; a held one again when its term is up. The ruler grants it; you
    /// stand if you asked; a lord you promised a place is spoken for. Returns true if it concerned you.
    bool CouncilOffices(int f, FactionState fs, bool mine, List<string> said)
    {
        var ruler = CharacterById(fs.Ruler);
        if (ruler == null || ruler == Me) return false; // a king grants his own (GrantOffice)
        bool touched = false;
        var backed = mine ? Backed(f, "office") : null;
        foreach (var o in Enum.GetValues<Office>())
        {
            var holder = HolderOf(f, o);
            if (holder != null && (fs.Councils + (int)o) % OfficeTerm != 0) continue;
            var cands = OfficeCandidates(f, o).ToList();
            bool standing = mine && Captain.SeekOffice == (int)o && CannotSeekOffice(o) == AskedOffice;
            if (standing || holder == Me) cands.Add(Me);
            if (cands.Count == 0) { fs.Offices.Remove(o.ToString()); continue; }
            var pick = cands.OrderByDescending(c => OfficeScore(f, o, ruler, c, backed)).ThenBy(c => c.Id).First();
            if (standing) { Captain.SeekOffice = -1; touched = true; }
            if (pick == holder) continue;
            if (holder == Me) touched = true;
            Appoint(f, o, pick, ruler);
            if (pick == Me) touched = true;
            said.Add(pick == Me ? $"You are made {OfficeWord(f, o)}." : $"{pick.Name} is made {OfficeWord(f, o)}.");
        }
        return touched;
    }

    /// Put a man in an office: he thanks the one who gave it; lords who wanted a place and the man he replaced remember.
    void Appoint(int f, Office o, Character pick, Character giver)
    {
        var fs = S.Factions[f];
        var was = HolderOf(f, o);
        fs.Offices[o.ToString()] = pick.Id;
        string word = OfficeWord(f, o);
        if (pick != Me)
        {
            Remember(pick, giver, $"made me {word}", OfficeThanks);
            if (pick.Want == "office") WantMet(pick, pick.Promise == "office" && giver != Me ? "you spoke for me at court" : giver == Me ? "you gave me a place at court" : null);
        }
        else
        {
            Deed($"{giver.Name} makes you {word} of the {FactionNames[f]}.", "oaths");
            LogYours($"You are made {word}.");
        }
        foreach (var lost in S.Characters.Where(c => c.Kind == "lord" && !c.Dead && c.Faction == f && c != pick && (c.Want == "office" || c == was)).ToList())
        {
            Remember(lost, giver, $"passed me over for {word}", OfficeSnub);
            if (pick != Me) Remember(lost, pick, $"took the office of {word}", OfficeRivalry);
        }
        if (was == Me && pick != Me) LogYours($"The office of {word} goes to {pick.Name}.");
    }

    internal bool CouncilOfficesForTest(int f) => CouncilOffices(f, S.Factions[f], Captain.Contract == f, new List<string>());

    internal void OfficesWeeklyForTest() => OfficesWeekly();

    /// Weekly: your stipend; as spymaster you learn what the realm's lords want.
    void OfficesWeekly()
    {
        if (MyOffice is not Office o) return;
        S.Gold += Offices[(int)o].Stipend;
        if (o == Office.Spymaster)
            foreach (var c in S.Characters.Where(c => c.Kind == "lord" && !c.Dead && c.Faction == Captain.Contract)) c.WantKnown = true;
    }

    // ---- the perks, read where the realm does the thing ----

    /// The Steward: a realm's weekly take from its seats.
    float StewardShare(int f) => Filled(f, Office.Steward) ? 1.1f : 1;
    /// The Chancellor: how low a lord's regard for his liege must fall before he goes over.
    float TurnCoatAt(int f) => Filled(f, Office.Chancellor) ? -40 : -30;
    /// The Spymaster: a would-be turncoat is found out (every other one, by his id and the day; no dice).
    bool FoundOut(int f, Character lord) => HolderOf(f, Office.Spymaster) is Character spy && spy != lord && (lord.Id + Day) % 2 == 0;
    /// The Master of Horse: the pace of a realm's hosts.
    float HorseMasterPace(int f) => Filled(f, Office.MasterOfHorse) ? 1.05f : 1;
    /// The Warden: a garrison company refills a quarter of its strength a week, not a sixth.
    int WardenFill(int f) => Filled(f, Office.Warden) ? 4 : 6;
}
