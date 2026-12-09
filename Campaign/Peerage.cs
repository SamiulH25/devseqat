using Microsoft.Xna.Framework;

namespace Ironfield;

/// The noble ranks of a realm, lowest first. A knight has sworn; a baron holds a seat; counts and dukes hold several; the crown rules.
public enum Peer { None, Knight, Baron, Count, Duke, Crown }

/// What a title asks of you: seats, renown, the ruler's opinion, crowns for the patent, and (a duke) a town among the seats.
public sealed record PatentDef(Peer Title, int Seats, float Renown, float Opinion, int Fee, bool Town, string Opens);

/// Titles (docs/PEERAGE.md): what each people calls them, how you and the lords rise, and what each lets you do. Your title is
/// granted by your ruler and kept, so a lost castle does not unmake you; `Rank.Lord` is what a count and above read as.
public sealed partial class Campaign
{
    public static readonly PatentDef[] Patents =
    {
        new(Peer.Baron, 1, 250, 10, 300, false, "KNIGHT YOUR COMPANIONS, CALL THE LEVY, TAX +10%, 5 MORE MEN"),
        new(Peer.Count, 2, 480, 15, 800, false, "RAISE VASSALS, MOVE FOR WAR, HOLD COURT, TAX +20%, 10 MORE MEN"),
        new(Peer.Duke, 4, 900, 25, 2000, true, "CALL BANNERS, MAKE COUNTS, TWO MORE VOTES, TAX +30%, 20 MORE MEN"),
    };

    public const int DubCost = 150, MakeCountCost = 500, LevyWait = 14, CourtDays = 20, BannerDays = 14, LevyPerVillage = 4, BannerLords = 3;
    public const float DubBond = 15;

    /// Each people's words for knight, baron, count, duke and crown: a man's, then a woman's where it differs.
    static readonly Dictionary<string, (string[] Man, string[] Woman)> PeerWords = new()
    {
        ["azure"] = (new[] { "Knight", "Baron", "Count", "Duke", "King" }, new[] { "Dame", "Baroness", "Countess", "Duchess", "Queen" }),
        ["crimson"] = (new[] { "Cavalier", "Signor", "Margrave", "High Signor", "First Signor" }, new[] { "Cavalier", "Signora", "Margravine", "High Signora", "First Signora" }),
        ["northern"] = (new[] { "Hirdman", "Hersir", "Jarl", "Great Jarl", "High Jarl" }, new[] { "Shieldmaid", "Hersir", "Jarl", "Great Jarl", "High Jarl" }),
        ["southern"] = (new[] { "Retainer", "Provost", "Warden", "High Warden", "Archon" }, new[] { "Retainer", "Provost", "Warden", "High Warden", "Archon" }),
        ["steppe"] = (new[] { "Nokor", "Darkhan", "Noyan", "Tumen-Noyan", "Khagan" }, new[] { "Nokor", "Darkhan", "Noyan", "Tumen-Noyan", "Khatun" }),
        ["league"] = (new[] { "Freeman", "Reeve", "Syndic", "Grand Syndic", "Doge" }, new[] { "Freewoman", "Reeve", "Syndic", "Grand Syndic", "Dogaressa" }),
        ["order"] = (new[] { "Knight-Brother", "Pass-Warden", "Commander", "Grand Commander", "Grand Master" }, new[] { "Knight-Sister", "Pass-Warden", "Commander", "Grand Commander", "Grand Mistress" }),
    };

    /// What realm `f` calls a title.
    public string PeerWord(int f, Peer p, bool female = false)
    {
        if (p == Peer.None) return "";
        string people = f >= 0 && f < S.Factions.Count ? Factions.PeopleOf(Factions.CultureOf(f)) : "azure";
        var s = PeerWords.GetValueOrDefault(people, PeerWords["azure"]);
        return (female ? s.Woman : s.Man)[(int)p - 1];
    }

    /// Your title now: the crown if you rule, what your ruler granted while you are sworn, else none.
    public Peer MyPeer => Rank == Rank.King ? Peer.Crown : Captain.Fealty ? (Peer)Math.Max((int)Peer.Knight, Captain.Peerage) : Peer.None;
    public string MyStyle => MyPeer == Peer.Knight && MyStation != Landless.None ? StationWord(Captain.Contract, MyStation, Captain.Female) : PeerWord(Captain.Contract, MyPeer, Captain.Female);

    /// A lord's title: the crown for a ruler, else what he has been raised to (a knight at least).
    public Peer PeerOf(Character c) => c == Me ? MyPeer : c.Kind is not "lord" ? Peer.None
        : c.Faction >= 0 && c.Faction < S.Factions.Count && S.Factions[c.Faction].Ruler == c.Id ? Peer.Crown : (Peer)Math.Clamp(c.Peerage, (int)Peer.Knight, (int)Peer.Duke);
    public string StyleOf(Character c) => c != Me && PeerOf(c) == Peer.Knight && StationOf(c) is var st && st != Landless.None ? StationWord(c.Faction, st, c.Female) : PeerWord(c == Me ? Captain.Contract : c.Faction, PeerOf(c), c == Me ? Captain.Female : c.Female);

    /// A rank's name as your realm says it: a vassal and a lord read as their titles.
    public string RankTitle(Rank r) => r switch
    {
        Rank.Vassal => (MyPeer is Peer.Baron ? MyStyle : PeerWord(Captain.Contract, Peer.Knight, Captain.Female)).ToUpperInvariant(),
        Rank.Lord => (MyPeer is Peer.Duke ? MyStyle : PeerWord(Captain.Contract, Peer.Count, Captain.Female)).ToUpperInvariant(),
        Rank.King => PeerWord(Captain.Contract, Peer.Crown, Captain.Female).ToUpperInvariant(),
        _ => RankName(r),
    };

    public static Peer PeerForSeats(int seats) => seats >= 4 ? Peer.Duke : seats >= 2 ? Peer.Count : seats == 1 ? Peer.Baron : Peer.Knight;

    /// More votes in the council for a count (one) and a duke (two).
    float TitleVotes(Character c) => PeerOf(c) switch { Peer.Count => 1, Peer.Duke => 2, _ => 0 };

    /// What your title adds to what your fiefs pay.
    float TitleTax => MyPeer switch { Peer.Baron => 1.1f, Peer.Count => 1.2f, Peer.Duke or Peer.Crown => 1.3f, _ => 1 };

    /// Men (before the army scale) a title adds to the limit.
    public static int TitleMen(CaptainState c) => c.BestRank >= (int)Rank.King ? 20 : !c.Fealty ? 0 : (Peer)c.Peerage switch { Peer.Baron => 5, Peer.Count => 10, Peer.Duke => 20, _ => StationMen(c) };

    /// Once on load and on a new world: lords take the title their seats are worth, and a sworn captain from before titles
    /// keeps the powers he had.
    void EnsurePeers()
    {
        var lords = S.Characters.Where(c => c.Kind == "lord" && !c.Dead).ToList();
        if (lords.All(c => c.Peerage == 0)) // a new world, or a save from before titles; a lord made later starts a knight
            for (int f = 0; f < S.Factions.Count; f++) SeedPeers(lords.Where(c => c.Faction == f && c.Id != S.Factions[f].Ruler).ToList());
        foreach (var k in S.Characters.Where(k => k.Ambition == "knighthood" && k.AmbitionTold == 2)) k.Knighted = true;
        if (!Captain.Fealty || Captain.Peerage > 0) return;
        var earned = Patents.Where(d => FiefSeats >= d.Seats && Captain.Renown >= d.Renown && (!d.Town || Fiefs.Any(t => t.Kind == SettlementKind.Town))).Select(d => d.Title).DefaultIfEmpty(Peer.Knight).Max();
        if (Captain.BestRank >= (int)Rank.Lord && earned < Peer.Count) earned = Peer.Count;
        Captain.Peerage = (int)earned;
    }

    /// Most seats are the crown's own land at the start, so titles go by house: of a realm's lords about one in eight is a duke,
    /// a quarter are counts and a third barons, the greatest houses first; the rest are knights.
    void SeedPeers(List<Character> lords)
    {
        int n = lords.Count, dukes = n >= 5 ? Math.Max(1, n / 8) : 0, counts = (n + 2) / 4, barons = (n + 2) / 3, i = 0;
        foreach (var c in lords.OrderByDescending(c => HouseOf(c)?.Prestige ?? 0).ThenBy(c => c.Id))
        {
            var p = i < dukes ? Peer.Duke : i < dukes + counts ? Peer.Count : i < dukes + counts + barons ? Peer.Baron : Peer.Knight;
            c.Peerage = Math.Max((int)p, (int)PeerForSeats(SeatsOf(c)));
            i++;
        }
    }

    /// Weekly: a lord who holds more than his title says is raised a step.
    void PeersWeekly()
    {
        foreach (var c in S.Characters.Where(c => c.Kind == "lord" && !c.Dead).ToList())
        {
            int worth = (int)PeerForSeats(SeatsOf(c));
            // Your own vassals rise by your hand, not by themselves.
            if (worth <= c.Peerage || c.Liege == S.CaptainChar || PeerOf(c) == Peer.Crown) continue;
            c.Peerage = Math.Max(c.Peerage, (int)Peer.Knight) + 1;
            if (c.Faction == Captain.Contract) Log($"{c.Name} is made {StyleOf(c)} in the {FactionNames[c.Faction]}.");
        }
    }

    public int SeatsHeld(Character c) => SeatsOf(c);

    // ---------- your own rise ----------

    /// The next title you could be given, if any.
    public PatentDef? NextPatent => MyPeer is Peer.None or Peer.Crown ? null : Patents.FirstOrDefault(d => d.Title == MyPeer + 1);

    /// Why your ruler will not raise you now; null if he will.
    public string? CannotSeekTitle()
    {
        if (Rank == Rank.King) return "NONE STANDS ABOVE YOU";
        if (!Captain.Fealty) return "SWEAR FEALTY FIRST";
        if (NextPatent is not PatentDef d) return "ONLY THE CROWN IS HIGHER";
        var ruler = RulerOf(Captain.Contract);
        if (ruler == null) return "THE REALM HAS NO RULER";
        var need = new List<string>();
        if (FiefSeats < d.Seats) need.Add(d.Seats - FiefSeats == 1 ? "1 MORE SEAT" : $"{d.Seats - FiefSeats} MORE SEATS");
        if (d.Town && !Fiefs.Any(t => t.Kind == SettlementKind.Town)) need.Add("A TOWN");
        if (Captain.Renown < d.Renown) need.Add($"{d.Renown - Captain.Renown:0} MORE RENOWN");
        if (OpinionOfYou(ruler) < d.Opinion) need.Add($"THE RULER'S REGARD {d.Opinion:+0} ({OpinionOfYou(ruler):+0;-0;0})");
        if (S.Gold < d.Fee) need.Add($"{d.Fee} CROWNS");
        return need.Count == 0 ? null : "NEEDS " + string.Join(", ", need);
    }

    /// Ask your ruler for the next title and pay for the patent.
    public string? SeekTitle()
    {
        if (CannotSeekTitle() is string why) return why;
        var d = NextPatent!;
        S.Gold -= d.Fee;
        Captain.Peerage = (int)d.Title;
        CheckRank();
        var ruler = RulerOf(Captain.Contract)!;
        Deed($"{ruler.Name} makes you {MyStyle} of the {FactionNames[Captain.Contract]}.", "oaths");
        LogYours($"{ruler.Name} makes you {MyStyle}.");
        Beat = (MyStyle.ToUpperInvariant(), new[] { $"{ruler.Name.ToUpperInvariant()} RAISES YOU BEFORE THE COURT.", d.Opens + "." });
        return null;
    }

    // ---------- what a title lets you do ----------

    string Needs(Peer p) => $"FOR A {PeerWord(Captain.Contract, p, Captain.Female).ToUpperInvariant()} OR HIGHER";
    string? Waits(float until) => S.Hours < until ? $"AGAIN IN {MathF.Ceiling((until - (float)S.Hours) / 24):0} DAYS" : null;

    /// Why this companion cannot be knighted now (baron and up); null if you can.
    public string? CannotDub(Character k) => k.Kind != "companion" || k.Dead ? "NOT A COMPANION" : k.Knighted ? "A KNIGHT ALREADY"
        : MyPeer < Peer.Baron && MyStation < Landless.Baronet ? Needs(Peer.Baron) : !Fit(k) ? "NOT FIT FOR IT NOW"
        : k.Bond < DubBond && !(k.Ambition == "knighthood" && k.AmbitionTold == 1) ? "YOU HARDLY KNOW EACH OTHER YET"
        : S.Gold < DubCost ? $"THE ARMS COST {DubCost} CROWNS" : null;

    /// Knight a companion: one more command, and a bond the dearer if it was the thing they wanted of life.
    public string? Dub(Character k)
    {
        if (CannotDub(k) is string why) return why;
        S.Gold -= DubCost;
        k.Knighted = true;
        if (!k.Name.StartsWith("Sir ") && !k.Name.StartsWith("Dame ")) k.Name = (k.Female ? "Dame " : "Sir ") + k.Name;
        k.Command = Math.Min(10, k.Command + 1);
        LogYours($"You knight {k.Name} under the banner.");
        if (k.Ambition == "knighthood" && k.AmbitionTold < 2) AmbitionMet(k);
        else { Remember(k, Me, "you knighted me", 8); Stir(k, 4); Closer(k, 5); }
        RefreshHeroes();
        return null;
    }

    IEnumerable<Settlement> LevyVillages => S.Settlements.Where(v => v.Kind == SettlementKind.Village && v.Owner == Player.Id && RecruitsForYou(v) > 0).OrderBy(v => v.Id);
    Settlement? NearestFief => Fiefs.Where(t => t.Kind != SettlementKind.Village).MinBy(t => Vector2.DistanceSquared(t.Pos, Player.Pos));

    /// The levy (baron): your villages send men to you without pay.
    public string? CannotLevy() => MyPeer < Peer.Baron ? Needs(Peer.Baron) : Waits(Captain.LevyAt)
        ?? (NearestFief is not Settlement n ? "YOU HOLD NO SEAT" : Vector2.Distance(n.Pos, Player.Pos) > 40 * Map.Spread ? "TOO FAR FROM YOUR LANDS"
        : !LevyVillages.Any() ? "YOUR VILLAGES HAVE NO MEN TO SEND" : RoomForMen <= 0 ? "PARTY IS FULL" : null);

    public string? CallLevy()
    {
        if (CannotLevy() is string why) return why;
        int before = Player.Men;
        string? last = null;
        foreach (var v in LevyVillages.ToList())
        {
            int n = Math.Min(Scaled(LevyPerVillage), RoomForMen);
            if (n <= 0) break;
            if (RecruitLevies(v, n, 0) is string no) { last = no; continue; }
            var seat = SeatOf(v);
            seat.Unrest = MathF.Min(100, seat.Unrest + 3);
        }
        int came = Player.Men - before;
        if (came == 0) return last ?? "NOBODY CAME";
        Captain.LevyAt = (float)S.Hours + LevyWait * 24;
        LogYours($"You call the levy: {came} men come in from your villages.");
        return null;
    }

    Settlement? CourtSeat => NearestFief is Settlement n && Vector2.Distance(n.Pos, Player.Pos) <= 8 * Map.Spread ? n : null;

    /// Court (count): hear your people's quarrels at a seat you hold.
    public string? CannotHoldCourt() => MyPeer < Peer.Count ? Needs(Peer.Count) : Waits(Captain.CourtAt) ?? (CourtSeat == null ? "STAND AT A SEAT YOU HOLD" : null);

    public string? HoldCourt()
    {
        if (CannotHoldCourt() is string why) return why;
        var seat = CourtSeat!;
        seat.Unrest = MathF.Max(0, seat.Unrest - 25);
        seat.Prosperity = MathF.Min(100, seat.Prosperity + 5);
        Captain.CourtAt = (float)S.Hours + CourtDays * 24;
        LogYours($"You hold court at {seat.Name} and hear what its people have to say.");
        return null;
    }

    IEnumerable<Party> Banners => S.Parties.Where(p => p.Kind == PartyKind.Lord && p.Faction == Captain.Contract && !p.Down && !p.Captive && p.KnightOrder == "" && CharacterOf(p) is Character ch
        && PeerOf(ch) < MyPeer && OpinionOfYou(ch) >= 0).OrderBy(p => Vector2.DistanceSquared(p.Pos, Player.Pos)).ThenBy(p => p.Id).Take(BannerLords);

    /// Banners (duke): the nearest lords beneath you, if they do not think ill of you, ride to the province you stand in.
    public string? CannotCallBanners() => MyPeer < Peer.Duke ? Needs(Peer.Duke) : Waits(Captain.BannersAt) ?? (Banners.Any() ? null : "NO LORD BENEATH YOU WILL COME");

    public string? CallBanners()
    {
        if (CannotCallBanners() is string why) return why;
        var come = Banners.ToList();
        foreach (var p in come) { p.PatrolProvince = Map.ProvinceAt(Player.Pos).Id; p.TaskUntil = 0; }
        Captain.BannersAt = (float)S.Hours + BannerDays * 24;
        LogYours($"You call your banners: {string.Join(", ", come.Select(p => p.Name))} ride to you.");
        return null;
    }

    /// Raising a lord who answers to you: a duke makes his vassals counts; the crown makes counts and dukes.
    public string? CannotRaise(Character c)
    {
        if (PartyById(c.PartyId) is not Party p || !IsVassal(p)) return "NOT YOUR VASSAL";
        var to = PeerOf(c) + 1;
        if (MyPeer < Peer.Duke) return Needs(Peer.Duke);
        if (to >= MyPeer || to > Peer.Duke) return "AS HIGH AS YOU CAN RAISE";
        return S.Gold < MakeCountCost ? $"NEEDS {MakeCountCost} CROWNS" : null;
    }

    public string? RaiseTitle(Character c)
    {
        if (CannotRaise(c) is string why) return why;
        S.Gold -= MakeCountCost;
        c.Peerage = (int)PeerOf(c) + 1;
        Remember(c, Me, "you raised my title", 15);
        LogYours($"You make {c.Name} {StyleOf(c)}.");
        return null;
    }
}
