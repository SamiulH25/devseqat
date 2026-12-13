namespace Ironfield;

/// Your house (docs/pre-demo/NOBLE_HOUSES.md NH8): a captain with a wife or husband, children or a title founds a house; he names an
/// heir, and when he hands over or falls the heir takes command as the captain, carrying the family, the seat, the kit, the banner and
/// the roll, and a third of the lords' regard. A child too young to ride is a ward: the spouse (or a companion) holds command until
/// the child comes of age. Own dice: none (the house's name is the first free place name).
public sealed partial class Campaign
{
    /// Your house, if you have founded one (Me.House).
    public House? MyHouse => HouseOf(Me);

    /// Founds your house once you are wed, have children, or hold a title: named for your seat (or a free place of your people), and
    /// your family joins it. Returns true when it was just founded.
    internal bool EnsureMyHouse()
    {
        if (Me.House >= 0) return RaiseFamily();
        if (!(Me.Spouse >= 0 || Me.Children.Count > 0 || MyPeer >= Peer.Baron)) return false;
        var seat = S.Settlements.Where(t => t.Owner == Player.Id && t.Kind != SettlementKind.Village).OrderBy(t => t.Id).FirstOrDefault();
        string culture = Me.Culture is "" or "common" ? (Captain.Contract >= 0 ? Factions.CultureOf(Captain.Contract) : "common") : Me.Culture;
        string name = seat != null && !S.Houses.Any(x => !x.Extinct && x.Name == "House " + seat.Name) ? "House " + seat.Name : FreeHouseName(culture) ?? "House of " + Me.Name;
        var h = new House
        {
            Id = S.NextId++, Faction = Captain.Contract, Culture = culture, Founded = Day, Name = name, Charge = Me.Id % 8, Field = Me.Id % 4,
            Epithet = "", Prestige = 10 + MyPeer switch { Peer.Baron => 10, Peer.Count => 20, Peer.Duke => 30, Peer.Crown => 40, _ => 0 } + (int)(Fame / 20f),
            Seated = true,
        };
        if (seat != null) { h.Seat = seat.Id; h.SeatSince = Day; }
        S.Houses.Add(h);
        Me.House = h.Id;
        foreach (var k in S.Characters.Where(k => !k.Dead && (k.Id == Me.Spouse || k.Father == Me.Id || k.Mother == Me.Id))) k.House = h.Id;
        Deed($"{Me.Name} founds {h.Name}.");
        return true;
    }

    /// Who is next in line: the named heir, else the eldest living child (sons first), else grown kin of your house.
    public Character? HeirApparent()
    {
        Character? Live(int id) => CharacterById(id) is { Dead: false } k && (k.Kind == "kin" || k.Kind == "companion" && IsFamily(k)) ? k : null;
        if (Live(Captain.Heir) is Character named) return named;
        var kids = Me.Children.Select(Live).OfType<Character>().ToList();
        // Then the relative who left with you, then your own generation and younger: never the elders who stayed at home.
        var elders = new[] { Me.Father, Me.Mother }.Select(CharacterById).OfType<Character>().ToList();
        bool Elder(Character k) => elders.Any(p => p.Id == k.Id || p.Father >= 0 && p.Father == k.Father || p.Id == k.Spouse);
        return kids.Where(k => !k.Female).OrderByDescending(k => k.Age).FirstOrDefault()
            ?? kids.OrderByDescending(k => k.Age).FirstOrDefault()
            ?? Relative
            ?? (MyHouse is House h ? Members(h).Where(k => k.Kind == "kin" && k.Age >= ComeOfAge && k.Id != Me.Spouse && k.Age < 60 && !Elder(k)).OrderByDescending(k => k.Age).FirstOrDefault() : null);
    }

    /// Who takes command now, and the ward (a minor heir) for whom he holds it. A grown heir takes it himself; a minor's spouse
    /// (your widow) or a companion holds it; with none, the minor cannot.
    Character? Succession(out Character? ward)
    {
        ward = null;
        var heir = HeirApparent();
        if (heir != null && heir.Age >= ComeOfAge) return heir;
        var regent = CharacterById(Me.Spouse) is { Dead: false, Kind: "kin" } w && w.Age >= ComeOfAge ? w : CompanionSuccessor;
        if (heir != null && regent != null) { ward = heir; return regent; }
        return regent ?? heir; // a minor with no regent: a child is better than the end of the story
    }

    /// Name the heir (a living child or kin of yours); null clears it.
    public string? NameHeir(Character? k)
    {
        if (k != null && (k.Dead || k.Kind != "kin" && !(k.Kind == "companion" && IsFamily(k)) || k.House != Me.House && k.Father != Me.Id && k.Mother != Me.Id)) return "NOT OF YOUR HOUSE";
        Captain.Heir = k?.Id ?? -1;
        if (k != null) LogYours($"{k.Name} is named your heir.");
        return null;
    }

    /// A kinsman takes the captain's place (TakeCommand, Legacy.cs): the family, the regard a third.
    void InheritFamily(Character heir)
    {
        var old = new Character
        {
            Id = S.NextId++, Name = Me.Name, Kind = "kin", Culture = Me.Culture, Faction = Me.Faction, Age = Me.Age, Female = Captain.Female, House = Me.House,
            Dead = true, Children = Me.Children.ToList(), Spouse = Me.Spouse, Father = Me.Father, Mother = Me.Mother, First = Me.First,
        };
        S.Characters.Add(old);
        // The elders' lists of children follow the two who change places.
        foreach (var (who, now) in new[] { (Me, old.Id), (heir, Me.Id) })
            foreach (var p in new[] { who.Father, who.Mother }.Select(CharacterById).OfType<Character>())
                if (p.Children.IndexOf(who.Id) is int i and >= 0) p.Children[i] = now;
        if (heir.Id == Captain.Relative) Captain.Relative = -1;
        int hf = heir.Father == Me.Id ? old.Id : heir.Father, hm = heir.Mother == Me.Id ? old.Id : heir.Mother;
        foreach (var kid in old.Children.Select(CharacterById).OfType<Character>())
        {
            if (kid.Father == Me.Id) kid.Father = old.Id;
            if (kid.Mother == Me.Id) kid.Mother = old.Id;
        }
        var oldSpouse = CharacterById(old.Spouse);
        bool regent = oldSpouse == heir;
        var kids = heir.Children.ToList();
        foreach (var kid in kids.Select(CharacterById).OfType<Character>())
        {
            if (kid.Father == heir.Id) kid.Father = Me.Id;
            if (kid.Mother == heir.Id) kid.Mother = Me.Id;
        }
        var heirSpouse = CharacterById(heir.Spouse);
        if (oldSpouse != null && !regent) oldSpouse.Spouse = -1;
        Me.Spouse = regent ? -1 : heirSpouse?.Id ?? -1;
        if (!regent && heirSpouse != null) heirSpouse.Spouse = Me.Id;
        Me.Children = kids;
        Me.Father = hf; Me.Mother = hm;
        Me.First = heir.First;
        Captain.Female = heir.Female;
        Me.Female = heir.Female;
        heir.Spouse = -1; heir.Children = new();
        foreach (var l in S.Characters.Where(l => l.Kind == "lord" && l.Opinion.ContainsKey(Me.Id))) l.Opinion[Me.Id] /= 3f; // a third of the regard carries
        Deed($"{heir.Name} takes up {old.Name}'s command, and the house with it.");
    }

    /// Yearly: a ward who has come of age takes command from the regent.
    internal void WardsYearly()
    {
        if (CharacterById(Captain.Ward) is not Character ward) { Captain.Ward = -1; return; }
        if (ward.Dead) { Captain.Ward = -1; return; }
        if (ward.Age < ComeOfAge) return;
        string old = Me.Name;
        Captain.Ward = -1;
        TakeCommand(ward, keepRenown: true);
        LogYours($"{ward.Name} comes of age and takes command from {old}.");
    }

    internal void WardsYearlyForTest() => WardsYearly();
    internal bool TakeCommandForTest(Character heir) { TakeCommand(heir); return true; }
}
