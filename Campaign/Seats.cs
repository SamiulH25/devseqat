namespace Ironfield;

/// Campaign: ancestral seats (docs/pre-demo/NOBLE_HOUSES.md NH2). A house has a seat, a settlement it has held for years (a world
/// begins with seats held for generations). A lord who holds his house's old seat will not leave his realm; a house driven from it
/// keeps the claim and wants it back; the council hears the old house's claim when the seat is granted again.
public sealed partial class Campaign
{
    /// Years a seat must have been held before a lord is bound to it, and before losing it makes a claim.
    public const int RootedYears = 20;

    /// A settlement is held by a house while its realm holds it and no other house has been given it.
    public bool HoldsSeat(House h) => h.Seat >= 0 && h.Seat < S.Settlements.Count && S.Settlements[h.Seat] is var s && s.Faction == h.Faction
        && (s.Owner < 0 || PartyById(s.Owner) is Party p && CharacterOf(p) is { } c && c.House == h.Id);

    public Settlement? SeatPlace(House h) => h.Seat >= 0 && h.Seat < S.Settlements.Count ? S.Settlements[h.Seat] : null;

    /// How long it has been the house's seat, in years (a negative `SeatSince` is the age before the world began).
    public int SeatYears(House h) => h.Seat < 0 ? 0 : Math.Max(0, (Day - h.SeatSince) / DaysPerYear);

    /// A lord who holds the old seat of his house: he will not go over to another realm.
    public bool Rooted(Character c) => c.Kind == "lord" && HouseOf(c) is House h && SeatYears(h) >= RootedYears && HoldsSeat(h);

    /// "Count of Marren": his title with the seat's name, for a lord who holds his house's seat.
    public string TitleOf(Character c) => HouseOf(c) is House h && SeatPlace(h) is Settlement s && HoldsSeat(h) && PeerOf(c) >= Peer.Baron ? $"{StyleOf(c)} of {s.Name}" : StyleOf(c);

    /// A line for his plate: "SEAT OF MARREN, 212 YEARS" or, driven out, "DRIVEN FROM MARREN, 212 YEARS".
    public string SeatLine(Character c) => HouseOf(c) is House h && SeatPlace(h) is Settlement s
        ? $"{(HoldsSeat(h) ? "SEAT" : "DRIVEN FROM")} {s.Name.ToUpperInvariant()}, {SeatYears(h)} YEARS" : "";

    /// Give each house without one a seat: the nearest town or castle to where its head musters that no other house holds. Once on
    /// load, and weekly for houses made since. No dice; a world begins with houses already old, one made in play begins today.
    void EnsureSeats()
    {
        var taken = S.Houses.Where(h => !h.Extinct && h.Seat >= 0).Select(h => h.Seat).ToHashSet();
        foreach (var h in S.Houses.Where(h => !h.Extinct && h.Seat < 0 && !h.Seated).OrderBy(h => h.Id).ToList())
        {
            var head = Members(h).FirstOrDefault(c => c.Kind == "lord" && PartyById(c.PartyId) != null);
            if (head == null) continue; // kin with no banner yet: wait for one
            h.Seated = true;
            var party = PartyById(head.PartyId)!;
            var home = party.HomeId >= 0 && party.HomeId < S.Settlements.Count ? SeatOf(S.Settlements[party.HomeId]) : null;
            var seat = home == null ? null : S.Settlements.Where(t => t.Kind != SettlementKind.Village && t.Faction == h.Faction && !taken.Contains(t.Id))
                .OrderBy(t => t == home ? 0 : 1).ThenBy(t => Microsoft.Xna.Framework.Vector2.DistanceSquared(t.Pos, home.Pos)).FirstOrDefault();
            if (seat == null) continue; // a landless house: its sons ride for others
            h.Seat = seat.Id;
            taken.Add(seat.Id);
            // A world's houses are old, the richer the older; one founded later begins now.
            int years = Day <= 1 ? 25 + (int)(h.Prestige * 3.5f) + (int)(Ease.Hash(Rng.Mix(h.Id, 0x5ea7)) * 120) : 0;
            h.SeatSince = Day - years * DaysPerYear;
            // A house is named for its seat (House Sandnes): a world's houses and houses made in play take the name; an old save's keep theirs.
            string named = "House " + seat.Name;
            if (Day <= 1 || h.Founded >= Day - 7)
            {
                var clash = S.Houses.FirstOrDefault(o => o != h && !o.Extinct && o.Name == named);
                if (clash == null || clash.Seat < 0 && FreeHouseName(clash.Culture) is string other && (clash.Name = other) != "") h.Name = named; // the other house, unseated, gives the name up
            }
        }
    }

    /// A house name from the culture's places that no living house bears and no town or castle is called, for a house that gave its name to a seat.
    string? FreeHouseName(string culture) => Names.Get().PlacesOf(culture).Select(p => "House " + p)
        .FirstOrDefault(n => !S.Houses.Any(x => !x.Extinct && x.Name == n) && !S.Settlements.Any(t => t.Kind != SettlementKind.Village && "House " + t.Name == n));

    /// Weekly: a house driven from its seat is noted and wants it back; one that wins it home again is restored.
    void SeatsWeekly()
    {
        EnsureSeats();
        foreach (var h in S.Houses.Where(h => !h.Extinct && h.Seat >= 0))
        {
            bool held = HoldsSeat(h);
            if (!held && h.Lost == 0 && SeatYears(h) >= RootedYears)
            {
                h.Lost = Day;
                if (SeatPlace(h) is Settlement s) LogAll($"{h.Name} is driven from {s.Name}, which it held {SeatYears(h)} years.");
            }
            else if (held && h.Lost > 0)
            {
                h.Lost = 0;
                if (SeatPlace(h) is Settlement s) LogAll($"{h.Name} is back at {s.Name}.");
            }
        }
    }

    internal void SeatsWeeklyForTest() => SeatsWeekly();

    /// The old house of a seat the council is about to grant, if it is a realm's and lives: its lord is heard first.
    internal Character? OldHouseOf(Settlement seat, int faction) => S.Houses.FirstOrDefault(h => !h.Extinct && h.Seat == seat.Id && h.Faction == faction) is House h
        ? Members(h).FirstOrDefault(c => c.Kind == "lord" && PartyById(c.PartyId) is { Captive: false }) : null;
}
