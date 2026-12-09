namespace Ironfield;

/// Landless honours (docs/pre-demo/NOBLE_HOUSES.md NH3): what stands between a sworn knight and a baron with a seat. A banneret leads
/// a banner of men under his own arms; a baronet bears a hereditary title and a pension, and may knight his companions. Each people
/// has its own words; Tarn's brothers are granted none. Lords with no land wear them too: a house driven from its seat is baronets.
public enum Landless { None, Banneret, Baronet }

/// What a station asks of you: renown, the ruler's regard, crowns for the patent, and what it opens.
public sealed record StationDef(Landless Rank, float Renown, float Opinion, int Fee, int Men, int Pension, string Opens);

public sealed partial class Campaign
{
    public static readonly StationDef[] Stations =
    {
        new(Landless.Banneret, 180, 5, 150, 3, 5, "A BANNER OF YOUR OWN: 3 MORE MEN, A PENSION OF 5 CROWNS A WEEK"),
        new(Landless.Baronet, 260, 10, 500, 6, 12, "KNIGHT YOUR COMPANIONS, 6 MORE MEN, A PENSION OF 12 CROWNS A WEEK, THE TITLE PASSES TO YOUR HEIR"),
    };

    /// Each people's words for banneret and baronet; none for the order.
    static readonly Dictionary<string, string[]> StationWords = new()
    {
        ["azure"] = new[] { "Banneret", "Baronet" },
        ["crimson"] = new[] { "Condottiere", "Cadet Signor" },
        ["northern"] = new[] { "Hird-Captain", "Sea-King" },
        ["southern"] = new[] { "Ghazi", "Caravan Provost" },
        ["steppe"] = new[] { "Bagatur", "Tarkhan" },
        ["league"] = new[] { "Ensign", "Guild Captain" },
    };

    string PeopleOfRealm(int f) => f >= 0 && f < S.Factions.Count ? Factions.PeopleOf(Factions.CultureOf(f)) : "azure";

    /// Whether this realm's people grant landless honours.
    public bool GrantsStations(int f) => StationWords.ContainsKey(PeopleOfRealm(f));

    public string StationWord(int f, Landless s, bool female = false) => s == Landless.None || !StationWords.TryGetValue(PeopleOfRealm(f), out var w) ? "" : w[(int)s - 1];

    /// Your landless honour now: kept while sworn to a realm whose people grant it.
    public Landless MyStation => Captain.Fealty && GrantsStations(Captain.Contract) ? (Landless)Captain.Station : Landless.None;

    /// A lord with no seat of his own and a knight's title: a baronet if his house has lost its old seat (a title the house keeps), a
    /// banneret if it is a great one, else a plain knight. Derived, never saved.
    public Landless StationOf(Character c)
    {
        if (c.Kind != "lord" || c.Faction < 0 || !GrantsStations(c.Faction) || SeatsOf(c) > 0 || PeerOf(c) != Peer.Knight) return Landless.None;
        var h = HouseOf(c);
        if (h == null) return Landless.None;
        if (h.Seat >= 0 && !HoldsSeat(h)) return Landless.Baronet;
        return h.Prestige >= 25 ? Landless.Banneret : Landless.None;
    }

    /// Men (before the army scale) a station adds to the limit.
    public static int StationMen(CaptainState c) => !c.Fealty || c.Station <= 0 ? 0 : Stations[Math.Min(c.Station, Stations.Length) - 1].Men;

    public StationDef? NextStation => MyPeer != Peer.Knight || MyStation == Landless.Baronet || !GrantsStations(Captain.Contract) ? null : Stations[(int)MyStation];

    /// Why your ruler will not grant the next landless honour now; null if he will.
    public string? CannotSeekStation()
    {
        if (!Captain.Fealty) return "SWEAR FEALTY FIRST";
        if (!GrantsStations(Captain.Contract)) return "THIS PEOPLE GRANTS NO LANDLESS HONOURS";
        if (MyPeer >= Peer.Baron) return "A LANDED TITLE OUTRANKS IT";
        if (NextStation is not StationDef d) return "NO HIGHER LANDLESS HONOUR";
        var ruler = RulerOf(Captain.Contract);
        if (ruler == null) return "THE REALM HAS NO RULER";
        var need = new List<string>();
        if (Captain.Renown < d.Renown) need.Add($"{d.Renown - Captain.Renown:0} MORE RENOWN");
        if (OpinionOfYou(ruler) < d.Opinion) need.Add($"THE RULER'S REGARD {d.Opinion:+0} ({OpinionOfYou(ruler):+0;-0;0})");
        if (S.Gold < d.Fee) need.Add($"{d.Fee} CROWNS");
        return need.Count == 0 ? null : "NEEDS " + string.Join(", ", need);
    }

    /// Ask your ruler for the next landless honour and pay for the patent.
    public string? SeekStation()
    {
        if (CannotSeekStation() is string why) return why;
        var d = NextStation!;
        S.Gold -= d.Fee;
        Captain.Station = (int)d.Rank;
        CheckRank();
        var ruler = RulerOf(Captain.Contract)!;
        string word = StationWord(Captain.Contract, d.Rank, Captain.Female);
        Deed($"{ruler.Name} makes you {word} of the {FactionNames[Captain.Contract]}.", "oaths");
        LogYours($"{ruler.Name} makes you {word}.");
        Beat = (word.ToUpperInvariant(), new[] { $"{ruler.Name.ToUpperInvariant()} GRANTS YOU YOUR ARMS.", d.Opens + "." });
        return null;
    }

    internal void StationsWeeklyForTest() => StationsWeekly();

    /// Weekly: a landless honour pays its pension (a landed title lives off its land).
    void StationsWeekly()
    {
        if (MyPeer >= Peer.Baron || MyStation == Landless.None) return;
        S.Gold += Stations[(int)MyStation - 1].Pension;
    }
}
