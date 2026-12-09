namespace Ironfield;

/// What kind of secret a lord keeps (docs/pre-demo/NOBLE_HOUSES.md NH5).
public enum SecretKind { Debt, Bastard, Heresy, Murder, Treason, Embezzled, Loveless }

/// One secret held by a lord (NH5): uncovered by spies, tavern whispers or your Spymaster's office, then spent as leverage
/// (blackmail for a favour or council vote, exposed at court for scandal and feud, or traded to a rival).
public sealed class Secret
{
    public int Id, Lord, Target = -1, FoundDay;
    public SecretKind Kind;
    public string Text = "";
    public bool Known, Spent, Exposed;
}

/// One of the three parties at a realm's court (NH5): its index (0 Crown/Loyal, 1 Hawks/War, 2 Coin/Old Houses), name, leaning and line.
public sealed record CourtPartyDef(int Index, string Name, string Leaning, string Line);

/// Campaign: court parties, secrets and leverage (docs/pre-demo/NOBLE_HOUSES.md NH5). Intrigue is a layer, never mandatory:
/// all rolls come from `CampaignState.IntrigueRng` so nothing else's dice shift.
public sealed partial class Campaign
{
    Rng? intrigueRng;
    Rng IRng => intrigueRng ??= Rng.Intrigue(S);

    public const int WhisperCost = 80, WhisperDays = 7;
    public const float PartySameRegard = 8, PartyRivalRegard = -6;

    /// Three named parties at court per people: 0 = Crown/Order, 1 = Martial/Hawks, 2 = Houses/Coin.
    static readonly Dictionary<string, CourtPartyDef[]> PeopleParties = new()
    {
        ["azure"] = new[]
        {
            new CourtPartyDef(0, "The Crown's Men", "LOYAL", "Uphold the royal writ, the Lectors and the realm's peace."),
            new CourtPartyDef(1, "The Marcher Lords", "HAWK", "Press the borders, demand blood-price and ride first to war."),
            new CourtPartyDef(2, "The River Dukes", "HOUSES", "Guard ancient seats, river tolls and the rights of blood."),
        },
        ["crimson"] = new[]
        {
            new CourtPartyDef(0, "The Signorial Ring", "LOYAL", "Keep the Council of Signors united around the First Signor."),
            new CourtPartyDef(1, "The Pass-Margraves", "HAWK", "Hold the mountain gates with hired blades and iron tolls."),
            new CourtPartyDef(2, "The Red Rose", "HOUSES", "Trade in silver, duels and quiet reckonings behind silk."),
        },
        ["northern"] = new[]
        {
            new CourtPartyDef(0, "The Hearth-Thanes", "LOYAL", "Stand by the High Jarl's hall and the oaths of the Ting."),
            new CourtPartyDef(1, "The Sea-Raiders", "HAWK", "Measure a ruler by plunder, keels and winter raids."),
            new CourtPartyDef(2, "The Old Ting", "HOUSES", "Speak for fjord-halls, blood-price and ancient custom."),
        },
        ["southern"] = new[]
        {
            new CourtPartyDef(0, "The High Colleges", "LOYAL", "Rule by star-charts, charters and the Archon's seal."),
            new CourtPartyDef(1, "The Canal Wardens", "HAWK", "Fortify the garden-valleys and strike raiders before the walls."),
            new CourtPartyDef(2, "The Salt Caravans", "HOUSES", "Weigh every war against wells, tracks and silver trade."),
        },
        ["steppe"] = new[]
        {
            new CourtPartyDef(0, "The Khagan's Blood", "LOYAL", "Keep the banners gathered under the Naryn bloodline."),
            new CourtPartyDef(1, "The Free Tumens", "HAWK", "Ride where the pasture is green and the plunder richest."),
            new CourtPartyDef(2, "The Salt-Beys", "HOUSES", "Guard the walled harbours, tribute and quiet bargains."),
        },
        ["league"] = new[]
        {
            new CourtPartyDef(0, "The Great Counting", "LOYAL", "Protect the Doge's charter, credit and the salt-tax."),
            new CourtPartyDef(1, "The Arsenal Guilds", "HAWK", "Arm the hired pikes and expand the League's reach by steel."),
            new CourtPartyDef(2, "The Fen Reeves", "HOUSES", "Defend local leases and keep the Doge's collectors at bay."),
        },
        ["order"] = new[]
        {
            new CourtPartyDef(0, "The Inner Chapter", "LOYAL", "Hold fast to the vows, penance and the Grand Master's word."),
            new CourtPartyDef(1, "The Pass-Wardens", "HAWK", "Keep the canyon gates and strike every threat beyond the wall."),
            new CourtPartyDef(2, "The Ashen Flame", "HOUSES", "Whisper of sterner doctrines and older, darker duties."),
        },
    };

    public CourtPartyDef[] CourtPartiesOf(int f) => PeopleParties.TryGetValue(PeopleOfRealm(f), out var p) ? p : PeopleParties["azure"];

    /// Which court party (0..2) a lord belongs to: derived from his role, traits, want and house so houses tend to stand together.
    public int CourtPartyOf(Character c)
    {
        if (c == Me) return Captain.Fealty ? Captain.CourtParty : -1;
        if (c.Kind != "lord" || c.Faction < 0 || c.Faction >= S.Factions.Count) return -1;
        if (S.Factions[c.Faction].Ruler == c.Id) return 0;
        if (OfficeOf(c) is Office.Chancellor or Office.Warden) return 0;
        if (c.Traits.Contains("Reckless") || c.Traits.Contains("Cruel") || c.Want is "glory" or "revenge" or "marshal") return 1;
        if (c.Traits.Contains("Greedy") || c.Traits.Contains("Ambitious") || c.Want is "wealth" or "seat" or "fief") return 2;
        if (HouseOf(c) is House h && h.Seat >= 0 && !HoldsSeat(h)) return 2;
        if (c.Traits.Contains("Honourable") || c.Traits.Contains("Pious") || c.Traits.Contains("Cautious")) return 0;
        return Math.Abs((c.House >= 0 ? c.House : c.Id) * 7 + 1) % 3;
    }

    public CourtPartyDef? CourtPartyDefOf(Character c)
    {
        int idx = CourtPartyOf(c);
        int f = c == Me ? Captain.Contract : c.Faction;
        return idx < 0 || f < 0 || f >= S.Factions.Count ? null : CourtPartiesOf(f)[idx];
    }

    /// Lords of realm `f` who belong to court party `party` (0..2).
    public List<Character> PartyMembers(int f, int party) => S.Characters
        .Where(c => c.Kind == "lord" && !c.Dead && c.Faction == f && CourtPartyOf(c) == party).ToList();

    /// Align yourself with one of your realm's court parties (0..2), or -1 to stand apart.
    public string? JoinCourtParty(int party)
    {
        int f = Captain.Contract;
        if (!Captain.Fealty || f < 0) return "SWEAR FEALTY FIRST";
        if (party < -1 || party > 2) return "NO SUCH PARTY";
        if (Captain.CourtParty == party) return null;
        Captain.CourtParty = party;
        if (party < 0) LogYours("You step back from court factions and stand on your own name.");
        else LogYours($"You align with {CourtPartiesOf(f)[party].Name} at court.");
        return null;
    }

    /// Standing regard shift from court party alignment (read in `OpinionOf`).
    float PartyRegard(Character a) => !Captain.Fealty || Captain.CourtParty < 0 || a.Kind != "lord" || a.Faction != Captain.Contract ? 0
        : CourtPartyOf(a) == Captain.CourtParty ? PartySameRegard : PartyRivalRegard;

    // ---------- secrets ----------

    /// Seed 0-2 secrets for each living lord who has none yet (own `IntrigueRng` stream; safe on old saves).
    internal void EnsureSecrets()
    {
        var has = S.Secrets.Select(s => s.Lord).ToHashSet();
        foreach (var l in S.Characters.Where(c => c.Kind == "lord" && !c.Dead && c.Faction >= 0).OrderBy(c => c.Id).ToList())
        {
            if (has.Contains(l.Id)) continue;
            float roll = IRng.Float();
            int count = roll < 0.08f ? 0 : roll < 0.72f ? 1 : 2;
            var used = new HashSet<SecretKind>();
            for (int i = 0; i < count; i++)
            {
                var kind = PickSecretKind(l, used);
                used.Add(kind);
                var (text, target) = BuildSecretText(l, kind);
                S.Secrets.Add(new Secret { Id = S.Secrets.Count + 1, Lord = l.Id, Target = target, Kind = kind, Text = text });
            }
        }
    }

    SecretKind PickSecretKind(Character l, HashSet<SecretKind> used)
    {
        var pool = new List<SecretKind>();
        if (l.Traits.Contains("Greedy")) pool.AddRange(new[] { SecretKind.Embezzled, SecretKind.Debt });
        if (l.Traits.Contains("Cruel")) pool.AddRange(new[] { SecretKind.Murder, SecretKind.Treason });
        if (l.Traits.Contains("Ambitious")) pool.AddRange(new[] { SecretKind.Treason, SecretKind.Embezzled });
        if (l.Traits.Contains("Pious")) pool.Add(SecretKind.Heresy);
        if (l.Spouse >= 0) pool.Add(SecretKind.Loveless);
        pool.AddRange(new[] { SecretKind.Debt, SecretKind.Bastard, SecretKind.Heresy, SecretKind.Murder, SecretKind.Treason, SecretKind.Embezzled, SecretKind.Loveless });
        var avail = pool.Where(k => !used.Contains(k)).ToList();
        return avail.Count > 0 ? IRng.Pick(avail) : SecretKind.Debt;
    }

    (string Text, int Target) BuildSecretText(Character l, SecretKind kind)
    {
        var rival = S.Characters.Where(c => c.Kind == "lord" && !c.Dead && c != l && c.Faction == l.Faction).OrderBy(c => OpinionOf(l, c)).FirstOrDefault();
        int otherFaction = Enumerable.Range(0, S.Factions.Count).Where(x => x != l.Faction && Alive(x)).OrderBy(x => FactionsAtWar(l.Faction, x) ? 0 : 1).FirstOrDefault(-1);
        string seat = HouseOf(l) is House h && SeatPlace(h) is Settlement st ? st.Name : "his lands";
        return kind switch
        {
            SecretKind.Debt => ($"Owes 600 crowns to Brinemere factors, pledged against {seat}.", -1),
            SecretKind.Bastard => ($"Keeps an unacknowledged child hidden in a village beyond {seat}.", -1),
            SecretKind.Heresy => ("Treats with hedge-seers and keeps forbidden verses locked in a chest.", -1),
            SecretKind.Murder => (rival != null && HouseOf(rival) is House rh ? $"Had a kinsman of {rh.Name} poisoned at a winter feast." : "Paid a hired blade to silence a rival's messenger.", rival?.Id ?? -1),
            SecretKind.Treason => (otherFaction >= 0 ? $"Sent sealed letters to {(FactionNames[otherFaction].StartsWith("The ") ? "" : "the ")}{FactionNames[otherFaction]} before the last campaign." : "Sent sealed letters to a foreign court behind his liege's back.", -1),
            SecretKind.Embezzled => ($"Skimmed coin from the realm's levies and falsified the tallies at {seat}.", -1),
            _ => ("Marriage is a hollow bargain; kin whisper of an annulment.", -1),
        };
    }

    public static string SecretKindWord(SecretKind k) => k switch
    {
        SecretKind.Debt => "SECRET DEBT", SecretKind.Bastard => "BASTARD HEIR", SecretKind.Heresy => "HERESY",
        SecretKind.Murder => "SECRET MURDER", SecretKind.Treason => "TREASON", SecretKind.Embezzled => "EMBEZZLEMENT",
        _ => "LOVELESS MATCH",
    };

    public static bool SevereSecret(SecretKind k) => k is SecretKind.Treason or SecretKind.Murder or SecretKind.Embezzled;

    public IEnumerable<Secret> SecretsOf(Character lord) => S.Secrets.Where(s => s.Lord == lord.Id);
    public IEnumerable<Secret> KnownSecretsOf(Character lord) => S.Secrets.Where(s => s.Lord == lord.Id && s.Known && !s.Exposed);
    public IEnumerable<Secret> KnownSecrets(int faction = -1) => S.Secrets.Where(s => s.Known && !s.Exposed
        && CharacterById(s.Lord) is { Dead: false } c && (faction < 0 || c.Faction == faction));

    /// Uncover one unknown secret (about a specific lord, or in a realm, or anywhere). Returns the secret learned, or null if none left.
    public Secret? UncoverSecret(int faction = -1, Character? about = null)
    {
        EnsureSecrets();
        var pool = S.Secrets.Where(s => !s.Known && !s.Exposed && CharacterById(s.Lord) is { Dead: false } c
            && (about == null || c == about) && (faction < 0 || c.Faction == faction)).ToList();
        if (pool.Count == 0 && faction >= 0 && about == null)
            pool = S.Secrets.Where(s => !s.Known && !s.Exposed && CharacterById(s.Lord) is { Dead: false }).ToList();
        if (pool.Count == 0) return null;
        var pick = IRng.Pick(pool);
        pick.Known = true;
        pick.FoundDay = Day;
        if (CharacterById(pick.Lord) is Character who)
            LogYours($"You learn a secret about {who.Name}: {pick.Text}");
        return pick;
    }

    /// Weekly: seed secrets for new lords; if you are Spymaster, your agents uncover a secret in your realm.
    internal void IntrigueWeekly()
    {
        EnsureSecrets();
        if (MyOffice == Office.Spymaster && Captain.Contract >= 0 && KnownSecrets(Captain.Contract).Count() < 5)
            UncoverSecret(Captain.Contract);
    }

    // ---------- tavern whisper ----------

    public string? CannotBuyWhisper(Settlement s)
    {
        if (s.Kind != SettlementKind.Town) return "ONLY TOWNS HAVE COURT WHISPERS";
        if (Day - S.LastWhisperDay < WhisperDays) return $"COME BACK IN {WhisperDays - (Day - S.LastWhisperDay)} DAYS";
        if (S.Gold < WhisperCost) return $"NEEDS {WhisperCost} CROWNS";
        EnsureSecrets();
        if (!S.Secrets.Any(x => !x.Known && !x.Exposed && CharacterById(x.Lord) is { Dead: false } c && c.Faction == s.Faction))
            return "NO FRESH WHISPERS ABOUT THIS REALM'S LORDS";
        return null;
    }

    public string? BuyWhisper(Settlement s)
    {
        if (CannotBuyWhisper(s) is string why) return why;
        S.Gold -= WhisperCost;
        S.LastWhisperDay = Day;
        var sec = UncoverSecret(s.Faction);
        return sec == null ? "THE TAVERN HAD NOTHING NEW" : null;
    }

    // ---------- leverage: blackmail, expose, trade ----------

    public string? CannotUseSecret(Secret s)
    {
        if (!s.Known) return "YOU DO NOT KNOW THIS SECRET";
        if (s.Exposed) return "ALREADY EXPOSED";
        if (s.Spent) return "LEVERAGE ALREADY SPENT";
        if (CharacterById(s.Lord) is not { Dead: false }) return "THE LORD IS DEAD";
        return null;
    }

    /// Blackmail: force the lord to owe you a favour. Costs opinion; marks the secret spent.
    public string? BlackmailFavour(Secret s)
    {
        if (CannotUseSecret(s) is string why) return why;
        var lord = CharacterById(s.Lord)!;
        s.Spent = true;
        Owe(lord, 1);
        Remember(lord, Me, "held my secret over me", -14);
        LogYours($"You hold {lord.Name}'s secret over {His(lord)} head. {lord.Name} owes you a favour.");
        return null;
    }

    /// Blackmail: force the lord to pledge his next council vote to you.
    public string? CannotBlackmailVote(Secret s)
    {
        if (CannotUseSecret(s) is string why) return why;
        var lord = CharacterById(s.Lord)!;
        if (!Captain.Fealty || lord.Faction != Captain.Contract) return "ONLY A LORD OF YOUR OWN REALM VOTES IN YOUR COUNCIL";
        if (lord.Pledge >= 0) return "HIS VOTE IS ALREADY PLEDGED";
        return null;
    }

    public string? BlackmailVote(Secret s)
    {
        if (CannotBlackmailVote(s) is string why) return why;
        var lord = CharacterById(s.Lord)!;
        s.Spent = true;
        lord.Pledge = S.CaptainChar;
        Remember(lord, Me, "forced my council vote", -12);
        LogYours($"Under threat of exposure, {lord.Name} pledges {His(lord)} vote to you at the next council.");
        return null;
    }

    /// Expose at court: scandal hits the lord's standing, strips severe offenders of office, and sparks a feud with you.
    public string? ExposeSecret(Secret s)
    {
        if (CannotUseSecret(s) is string why) return why;
        var lord = CharacterById(s.Lord)!;
        s.Exposed = true;
        s.Spent = true;
        int f = lord.Faction;
        if (RulerOf(f) is Character ruler && ruler != lord && ruler != Me)
            Remember(ruler, lord, $"exposed for {SecretKindWord(s.Kind).ToLowerInvariant()}", SevereSecret(s.Kind) ? -25 : -15);
        foreach (var other in S.Characters.Where(c => c.Kind == "lord" && !c.Dead && c.Faction == f && c != lord))
        {
            float hit = other.Traits.Contains("Honourable") || other.Traits.Contains("Pious") ? -16 : -8;
            Remember(other, lord, $"scandal: {SecretKindWord(s.Kind).ToLowerInvariant()}", hit);
        }
        if (SevereSecret(s.Kind) && OfficeOf(lord) is Office off)
        {
            S.Factions[f].Offices.Remove(off.ToString());
            LogAll($"{lord.Name} is stripped of the office of {OfficeWord(f, off)} after {His(lord)} {SecretKindWord(s.Kind).ToLowerInvariant()} is laid bare.");
        }
        else LogAll($"You expose {lord.Name}'s secret at court: {s.Text}");
        Remember(lord, Me, "exposed my secret at court", -35);
        StartFeud(lord, Me);
        return null;
    }

    /// Find the best buyer for a lord's secret: his bitterest rival in the realm, else his ruler.
    public Character? SecretBuyer(Secret s)
    {
        if (CharacterById(s.Lord) is not { Dead: false } lord) return null;
        return S.Characters.Where(c => c.Kind == "lord" && !c.Dead && c.Faction == lord.Faction && c != lord && c != Me)
            .OrderBy(c => OpinionOf(c, lord)).ThenBy(c => c.Id).FirstOrDefault();
    }

    /// Trade the secret to a rival lord for crowns and goodwill.
    public string? TradeSecret(Secret s)
    {
        if (CannotUseSecret(s) is string why) return why;
        var lord = CharacterById(s.Lord)!;
        var buyer = SecretBuyer(s);
        if (buyer == null) return "NO RIVAL AT COURT TO BUY IT";
        int coin = SevereSecret(s.Kind) ? 300 : 180;
        s.Spent = true;
        S.Gold += coin;
        Remember(buyer, Me, $"brought me dirt on {lord.Name}", 15);
        Remember(buyer, lord, $"learned of {His(lord)} {SecretKindWord(s.Kind).ToLowerInvariant()}", -15);
        LogYours($"You sell {lord.Name}'s secret to {buyer.Name} for {coin} crowns.");
        return null;
    }

    internal void EnsureSecretsForTest() => EnsureSecrets();
    internal void IntrigueWeeklyForTest() => IntrigueWeekly();
}
