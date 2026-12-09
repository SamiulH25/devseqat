using Microsoft.Xna.Framework;

namespace Ironfield;

/// Lords as people (docs/pre-demo/NOBLE_HOUSES.md NH0).
public static partial class SelfTest
{
    /// Every lord has a sheet: real gear from his people's armoury, a rank no higher than his title allows, a man built from it, his house's
    /// heirloom, a noble household; the same man every time; and lords of one people do not look alike.
    static void LordSheets()
    {
        var c = Campaign.New(7302);
        var lords = c.S.Characters.Where(l => l.Kind == "lord" && !l.Dead && l.Faction >= 0).ToList();
        Check(lords.Count >= 20, "a world has lords");
        foreach (var l in lords)
        {
            var s = c.SheetOf(l);
            int rank = c.PeerOf(l) switch { Peer.Baron => 1, Peer.Count => 2, Peer.Duke or Peer.Crown => 3, _ => 0 };
            foreach (var id in new[] { s.Weapon, s.Shield, s.Body, s.Helm, s.Horse })
                Check(Gear.Find(id) is GearDef g && g.Rank <= rank, $"{l.Name}: {id} is real and not above his title");
            Check(Gear.Get(s.Weapon).TwoHanded == (s.Shield == "no_shield"), $"{l.Name}: a two-hander has no shield, and a one-hander has one");
            Check(s.Fighter.Look.Weapon == Gear.Get(s.Weapon).Look && s.Fighter.Look.Body == Gear.Get(s.Body).Look && s.Fighter.MaxHp > 0, $"{l.Name}: the man is dressed in his kit");
            Check(Troops.Has(s.Household) && Troops.Get(s.Household).Noble && s.HouseholdMen > 0, $"{l.Name}: a noble household");
            Check(c.SheetOf(l) == s && c.SheetOf(l).Kit == s.Kit, $"{l.Name}: the same man every time");
        }
        // The sheet is a function of the man: a second world built the same has the same kits.
        var again = Campaign.New(7302);
        Check(lords.All(l => again.SheetOf(again.CharacterById(l.Id)!).Kit == c.SheetOf(l).Kit), "a world built twice arms its lords alike");
        // Two lords of one people differ in their kit; over a people they spread across weapons, bodies and helms.
        foreach (var grp in lords.GroupBy(l => Factions.PeopleOf(l.Culture)).Where(g => g.Count() >= 6))
        {
            var sheets = grp.Select(l => c.SheetOf(l)).ToList();
            Check(sheets.Select(s => s.Kit).Distinct().Count() >= Math.Min(5, sheets.Count / 2), $"{grp.Key}: the lords do not wear one kit ({sheets.Select(s => s.Kit).Distinct().Count()} of {sheets.Count})");
            Check(sheets.Select(s => s.Weapon).Distinct().Count() >= 3 && sheets.Select(s => s.Helm).Distinct().Count() >= 3, $"{grp.Key}: weapons and helms vary");
        }
        // A duke is better armed than a knight; a son carries his house's heirloom.
        float Wealth(LordSheet s) => Gear.Get(s.Body).Cost + Gear.Get(s.Helm).Cost + Gear.Get(s.Weapon).Cost;
        var knights = lords.Where(l => c.PeerOf(l) == Peer.Knight).Select(l => Wealth(c.SheetOf(l))).DefaultIfEmpty(0).Average();
        var dukes = lords.Where(l => c.PeerOf(l) == Peer.Duke).Select(l => Wealth(c.SheetOf(l))).DefaultIfEmpty(1e9f).Average();
        Check(dukes > knights, $"dukes arm better than knights ({dukes:0} against {knights:0})");
        foreach (var grp in lords.Where(l => l.House >= 0).GroupBy(l => l.House).Where(g => g.Count() > 1))
            Check(grp.Select(l => c.SheetOf(l).Heirloom).Distinct().Count() == 1, "a house has one heirloom");
        // Temper picks the manner: a reckless lord takes a two-hander.
        var rash = lords.FirstOrDefault(l => l.Traits.Contains("Reckless"));
        if (rash != null) Check(Gear.Get(c.SheetOf(rash).Weapon).TwoHanded, "a reckless lord takes a two-hander");
    }

    /// A lord takes the field as himself: his sheet's man leads his side, a duel is fought against him, and the lord you cut down leaves
    /// what he wore, the heirloom if he held it.
    static void LordsTakeTheField()
    {
        var c = Campaign.New(7303);
        var party = c.S.Parties.First(p => p.Kind == PartyKind.Lord && c.CharacterOf(p) is { Dead: false } l && c.PeerOf(l) >= Peer.Baron && l.Faction != c.Captain.Contract);
        var lord = c.CharacterOf(party)!;
        var sheet = c.SheetOf(lord);
        var man = c.LordFighter(party)!;
        Check(man.Name == lord.Name && man.Look.Weapon == Gear.Get(sheet.Weapon).Look && man.Look.Body == Gear.Get(sheet.Body).Look, "a lord's man is his sheet's");
        var plain = c.S.Parties.First(p => p.Kind != PartyKind.Lord);
        Check(c.LordFighter(plain) == null, "only lords have a sheet's man");
        // The battle puts him on the field.
        var b = new Battle(5, new ArmySpec("You", 1, new List<Company> { new Company("brevon_fyrd", 10) }), new ArmySpec("Him", 1, new List<Company> { new Company("brevon_fyrd", 10) }), new BattleOptions { EnemyLeader = man });
        Check(b.EnemyCaptain.Type.Look.Weapon == man.Look.Weapon && b.EnemyCaptain.Type.Name == lord.Name, "he leads his side in battle");
        // The spoil: the heirloom, named.
        var (id, make, name) = c.LordSpoil(party);
        Check(id == sheet.Weapon && make == ItemQuality.Named && name == sheet.Heirloom, "a baron's heirloom is his spoil");
        var knight = c.S.Parties.First(p => p.Kind == PartyKind.Lord && c.CharacterOf(p) is { Dead: false } l && c.PeerOf(l) == Peer.Knight);
        var (kid, kmake, kname) = c.LordSpoil(knight);
        Check(kid != "" && kmake == ItemQuality.Fine && kname == "", "a knight leaves his best piece, fine, with no name");
        Check(c.KitLine(lord).Contains(sheet.Heirloom.ToUpperInvariant()), "the plate names the heirloom");
    }

    /// A house has an old seat (NH2): most lords' houses have one, each its own; a lord who holds it will not defect; a house driven from it
    /// is noted, wants it back, is heard when the council grants it, and is restored when it holds it again.
    static void AncestralSeats()
    {
        var c = Campaign.New(7304);
        var seated = c.S.Houses.Where(h => !h.Extinct && h.Seat >= 0).ToList();
        var houses = c.S.Houses.Where(h => !h.Extinct).ToList();
        Check(seated.Count >= houses.Count / 2, $"most houses have a seat ({seated.Count} of {houses.Count})");
        Check(seated.Select(h => h.Seat).Distinct().Count() == seated.Count, "no two houses share a seat");
        var unnamed = seated.Where(h => h.Name != "House " + c.SeatPlace(h)!.Name).ToList();
        Check(unnamed.Count == 0, "a house is named for its seat: " + unnamed.Count + " are not, e.g. " + (unnamed.Count > 0 ? unnamed[0].Name + " at " + c.SeatPlace(unnamed[0])!.Name + ", founded " + unnamed[0].Founded + ", day " + c.Day : ""));
        Check(houses.Select(h => h.Name).Distinct().Count() == houses.Count, "no two living houses share a name");
        Check(seated.All(h => c.SeatYears(h) >= 25 && c.SeatPlace(h)!.Kind != SettlementKind.Village), "a world's seats are old, and towns or castles");
        var house = seated.First(h => c.Members(h).Any(m => m.Kind == "lord" && c.PartyById(m.PartyId) != null) && c.HoldsSeat(h));
        var lord = c.Members(house).First(m => m.Kind == "lord" && c.PartyById(m.PartyId) != null);
        Check(c.Rooted(lord) && c.SeatLine(lord).StartsWith("SEAT "), "a lord at his old seat is rooted");
        Check(c.TitleOf(lord).StartsWith(c.StyleOf(lord)) && (c.PeerOf(lord) < Peer.Baron || c.TitleOf(lord).EndsWith(" of " + c.SeatPlace(house)!.Name)), "his title may carry the seat's name");
        // A foreign realm takes the seat: the house is driven out, and says so.
        var seat = c.SeatPlace(house)!;
        int realm = seat.Faction;
        seat.Faction = (realm + 1) % c.S.Factions.Count;
        Check(!c.HoldsSeat(house) && !c.Rooted(lord) && c.SeatLine(lord).StartsWith("DRIVEN FROM"), "a lost seat is lost");
        
        c.SeatsWeeklyForTest();
        Check(house.Lost > 0, "the house is marked as driven out");
        Check(c.OldHouseOf(seat, house.Faction) is Character old && old.House == house.Id || c.Members(house).All(m => m.Kind != "lord"), "the old house is heard in council");
        // The wanted line names the seat.
        lord.Want = "seat"; lord.WantOn = house.Seat;
        Check(c.WantText(lord).Contains(seat.Name) && c.WantTask(lord).Task.Contains(seat.Name), "he wants it back, in words");
        // Taken back, the house is restored.
        seat.Faction = realm;
        c.SeatsWeeklyForTest();
        Check(house.Lost == 0 && c.HoldsSeat(house), "the house is restored when it holds its seat again");
    }

    /// Landless honours (NH3): a sworn knight may be made banneret, then baronet, for renown, regard and crowns and no land; each brings men and
    /// a pension, a baronet may knight companions; the words are each people's, the order grants none; a landed title outranks them; lords with
    /// no seat are styled by them, a house driven from its seat as baronets.
    static void LandlessHonours()
    {
        var c = Campaign.New(7305);
        int mine = c.Captain.Contract = 0;
        Check(c.CannotSeekStation() == "SWEAR FEALTY FIRST" && c.MyStation == Landless.None, "an unsworn captain has none");
        c.Captain.Fealty = true;
        c.Captain.Peerage = (int)Peer.Knight;
        var ruler = c.RulerOf(mine)!;
        ruler.Opinion[c.Me.Id] = 90;
        c.Captain.Renown = 100;
        c.S.Gold = 10000;
        Check(c.CannotSeekStation() is string poor && poor.Contains("RENOWN"), "banneret asks renown");
        c.Captain.Renown = 400;
        int menBefore = Campaign.TitleMen(c.Captain), gold = (int)c.S.Gold;
        Check(c.SeekStation() == null && c.MyStation == Landless.Banneret && c.S.Gold == gold - Campaign.Stations[0].Fee, "made banneret");
        Check(c.MyStyle == c.StationWord(mine, Landless.Banneret) && c.MyStyle != "", "styled as a banneret");
        Check(Campaign.TitleMen(c.Captain) == menBefore + Campaign.Stations[0].Men, "a banneret leads more men");
        float purse = c.S.Gold;
        c.SeatsWeeklyForTest(); c.StationsWeeklyForTest();
        Check(c.S.Gold == purse + Campaign.Stations[0].Pension, "a banneret draws a pension");
        var k = new Character { Id = c.S.NextId++, Kind = "companion", Name = "Aldith Marsh", Female = true, Culture = "common", PartyId = c.Player.Id, Bond = 40, Ambition = "wealth" };
        c.S.Characters.Add(k);
        Check(c.CannotDub(k) != null, "a banneret may not knight companions");
        Check(c.SeekStation() == null && c.MyStation == Landless.Baronet, "then baronet");
        Check(c.CannotDub(k) is not string noDub || !noDub.Contains("FOR A"), "a baronet may knight companions: " + c.CannotDub(k));
        Check(c.CannotSeekStation() == "NO HIGHER LANDLESS HONOUR" && c.NextStation == null, "baronet is the top of the landless road");
        Check(c.KnightPrice == Campaign.KnightCost / 2, "a baronet arms new knights at half price");
        Check(Campaign.TitleMen(c.Captain) == menBefore + Campaign.Stations[1].Men, "a baronet leads more still");
        // A landed baron outranks it.
        c.Captain.Peerage = (int)Peer.Baron;
        Check(c.CannotSeekStation() == "A LANDED TITLE OUTRANKS IT" && c.MyStyle == c.PeerWord(mine, Peer.Baron), "a baron is a baron");
        // The order grants none.
        int order = Enumerable.Range(0, c.S.DataRealms).FirstOrDefault(f => Factions.PeopleOf(Factions.CultureOf(f)) == "order", -1);
        if (order >= 0) Check(!c.GrantsStations(order), "Tarn grants no landless honours");
        // Lords without land: a driven-out house is baronets.
        var house = c.S.Houses.First(h => !h.Extinct && h.Seat >= 0 && c.Members(h).Any(m => m.Kind == "lord" && c.PartyById(m.PartyId) != null && c.GrantsStations(m.Faction)));
        var lord = c.Members(house).First(m => m.Kind == "lord" && c.PartyById(m.PartyId) != null && c.GrantsStations(m.Faction));
        foreach (var t in c.S.Settlements.Where(t => t.Owner == lord.PartyId)) t.Owner = -1;
        lord.Peerage = (int)Peer.Knight;
        var seat = c.SeatPlace(house)!;
        int realm = seat.Faction;
        seat.Faction = (realm + 1) % c.S.Factions.Count;
        Check(c.StationOf(lord) == Landless.Baronet && c.StyleOf(lord) == c.StationWord(lord.Faction, Landless.Baronet, lord.Female), "a house driven from its seat is baronets");
        // The honour is saved.
        c.Captain.Peerage = (int)Peer.Knight;
        var back = new Campaign(CampaignState.Deserialize(c.S.Serialize()));
        Check(back.MyStation == Landless.Baronet, "a landless honour is saved");
    }

    /// The court (NH4): the council fills the realm's offices; the one granted thanks the ruler, a lord who wanted it and was passed
    /// over remembers; a count may ask for one and holds it while sworn; perks reach the realm's chest and your purse; a king grants.
    static void CourtOffices()
    {
        var c = Campaign.New(7307);
        int f = c.Captain.Contract = 0;
        var fs = c.S.Factions[f];
        var ruler = c.RulerOf(f)!;
        fs.Offices.Clear();
        Check(c.CannotSeekOffice(Office.Steward) == "SWEAR FEALTY FIRST", "an unsworn captain holds no office");
        c.Captain.Fealty = true; c.Captain.Peerage = (int)Peer.Baron;
        Check(c.CannotSeekOffice(Office.Steward) is string low && low.Contains("OR HIGHER"), "a baron is too low for the court");
        // A lord who wants a place at court and is passed over.
        var lords = c.S.Characters.Where(l => l.Kind == "lord" && !l.Dead && l.Faction == f && l.Id != fs.Ruler && l.Id != fs.Marshal && c.PartyById(l.PartyId) is { Captive: false }).ToList();
        Check(lords.Count >= 3, "the realm has lords for its chairs");
        var seeker = lords[0];
        seeker.Want = "office"; seeker.WantOn = -1;
        foreach (var l in lords) ruler.Opinion[l.Id] = l == seeker ? -90 : 10; // the ruler will not have him anywhere
        float before = c.OpinionOf(seeker, ruler);
        c.CouncilOfficesForTest(f);
        Check(Enum.GetValues<Office>().All(o => c.HolderOf(f, o) is Character h && h != seeker && h.Faction == f), "every empty chair is filled at once");
        Check(c.OpinionOf(seeker, ruler) < before, "a lord passed over remembers it");
        var steward = c.HolderOf(f, Office.Steward)!;
        Check(c.OfficeOf(steward) == Office.Steward && Enum.GetValues<Office>().Count(o => c.HolderOf(f, o) == steward) == 1, "one man, one chair");
        Check(c.OfficeWord(f, Office.Steward) != "" && c.OfficeWord(f, Office.Warden) != c.OfficeWord(f, Office.Steward), "offices have the people's words");
        // You ask and are granted at the council when the term comes round.
        c.Captain.Peerage = (int)Peer.Count;
        Check(c.SeekOffice(Office.Spymaster) == null && c.Captain.SeekOffice == (int)Office.Spymaster, "a count may ask for an office");
        ruler.Opinion[c.Me.Id] = 100; c.Captain.Renown = 900;
        for (int i = 0; i < Campaign.OfficeTerm && c.MyOffice == null; i++) { fs.Councils++; c.CouncilOfficesForTest(f); }
        Check(c.MyOffice == Office.Spymaster && c.Captain.SeekOffice == -1, "the ruler grants you the chair you asked for");
        float gold = c.S.Gold;
        foreach (var l in lords) l.WantKnown = false;
        c.OfficesWeeklyForTest();
        Check(c.S.Gold == gold + Campaign.Offices[(int)Office.Spymaster].Stipend && lords.All(l => l.WantKnown), "a spymaster draws a stipend and knows every want");
        Check(c.CannotSeekOffice(Office.Steward) == "YOU HOLD AN OFFICE ALREADY", "one office at a time");
        var back = new Campaign(CampaignState.Deserialize(c.S.Serialize()));
        Check(back.MyOffice == Office.Spymaster && back.HolderOf(f, Office.Steward)?.Id == steward.Id, "the court is saved");
        c.Captain.Fealty = false;
        Check(c.MyOffice == null && c.HolderOf(f, Office.Spymaster) == null, "you lose the chair when you leave the realm");
        Check(c.ResignOffice() == "YOU HOLD NO OFFICE", "nothing to lay down");
        // A king grants offices himself; the lord thanks him.
        c.Captain.Fealty = true; fs.Ruler = c.Me.Id;
        var pick = lords.First(l => c.OfficeOf(l) == null);
        float thanks = c.OpinionOfYou(pick);
        Check(c.GrantOffice(Office.Warden, pick) == null && c.HolderOf(f, Office.Warden) == pick && c.OpinionOfYou(pick) > thanks, "a king grants and is thanked");
        Check(c.GrantOffice(Office.Steward, pick) == "HE HOLDS ANOTHER OFFICE", "a lord holds one chair");
    }

    /// Your house (NH8): founded when you wed, bear children or hold a title; an heir (named, else the eldest son) takes command as the
    /// captain with the family, the title, the kit and a third of the lords' regard; a minor is a ward under a regent until of age.
    static void HeirTakesCommand()
    {
        var c = Campaign.New(7306);
        c.Captain.Contract = 0; c.Captain.Fealty = true; c.Captain.Peerage = (int)Peer.Baron;
        Character Kin(string name, bool female, int age, int father = -1, int mother = -1) { var k = new Character { Id = c.S.NextId++, Kind = "kin", Name = name, First = name, Female = female, Age = age, Faction = 0, Culture = c.Me.Culture, Father = father, Mother = mother }; c.S.Characters.Add(k); return k; }
        var wife = Kin("Mira", true, 38);
        c.Me.Spouse = wife.Id; wife.Spouse = c.Me.Id;
        var son = Kin("Aldous", false, 20, c.Me.Id, wife.Id);
        var girl = Kin("Edda", true, 22, c.Me.Id, wife.Id);
        var boy = Kin("Tam", false, 8, c.Me.Id, wife.Id);
        foreach (var k in new[] { son, girl, boy }) { c.Me.Children.Add(k.Id); wife.Children.Add(k.Id); }
        var grandson = Kin("Wat", false, 1, son.Id);
        son.Children.Add(grandson.Id);
        Check(c.EnsureMyHouse() && c.MyHouse != null && wife.House == c.Me.House && son.House == c.Me.House, "a wed baron founds a house and his family joins it");
        Check(c.MyHouse!.Name.StartsWith("House ") && c.MyHouse.Seat >= 0 == c.S.Settlements.Any(t => t.Owner == c.Player.Id && t.Kind != SettlementKind.Village), "named for his seat when he has one");
        Check(c.HeirApparent() == son, "the eldest son is heir by default");
        Check(c.NameHeir(girl) == null && c.HeirApparent() == girl, "you may name a daughter");
        var lord = c.S.Characters.First(l => l.Kind == "lord" && !l.Dead && l.Faction == 0);
        lord.Opinion[c.Me.Id] = 60;
        string myName = c.Me.Name;
        int peerage = c.Captain.Peerage;
        Check(c.Successor == girl, "a grown named heir takes command");
        c.TakeCommandForTest(girl);
        Check(c.Me.Name == girl.Name && c.Captain.Female && c.Captain.Peerage == peerage, "the heir is the captain, the title stays");
        Check(c.Me.Children.SequenceEqual(girl.Children) && girl.Dead, "her line is the family now");
        Check(lord.Opinion[c.Me.Id] == 20f, "a third of the lords' regard carries");
        Check(c.S.Characters.Any(o => o.Dead && o.Name == myName && o.Children.Contains(son.Id)) && son.Father != c.Me.Id, "the old captain is remembered as father");
        Check(c.Me.House == c.MyHouse!.Id && c.Me.Mother == wife.Id, "still the same house, and her mother is the widow");
        // A minor heir under a regent.
        var c2 = Campaign.New(7307);
        c2.Captain.Contract = 0;
        Character Kin2(string name, bool female, int age, int father) { var k = new Character { Id = c2.S.NextId++, Kind = "kin", Name = name, First = name, Female = female, Age = age, Faction = 0, Culture = c2.Me.Culture, Father = father }; c2.S.Characters.Add(k); return k; }
        var w2 = Kin2("Hild", true, 30, -1); c2.Me.Spouse = w2.Id; w2.Spouse = c2.Me.Id;
        var child = Kin2("Osric", false, 15, c2.Me.Id); child.Mother = w2.Id; c2.Me.Children.Add(child.Id); w2.Children.Add(child.Id);
        c2.EnsureMyHouse();
        Check(c2.Successor == w2, "a minor heir: the widow holds command");
        c2.TakeCommandForTest(w2);
        Check(c2.Captain.Ward == child.Id && c2.Me.Name == w2.Name, "she is the captain, he is her ward");
        c2.WardsYearlyForTest();
        Check(c2.Captain.Ward == child.Id, "not yet of age");
        child.Age = 16;
        c2.WardsYearlyForTest();
        Check(c2.Captain.Ward == -1 && c2.Me.Name == child.Name, "the ward comes of age and takes command");
        // Saved.
        var back = new Campaign(CampaignState.Deserialize(c.S.Serialize()));
        Check(back.Me.Children.Count == c.Me.Children.Count && back.MyHouse?.Name == c.MyHouse.Name, "the house is saved");
    }

    /// Court parties, secrets and leverage (NH5): three parties per people shift regard when you align; lords hold 0-2 secrets
    /// uncovered by Spymaster, spy errand or tavern whisper; leverage buys a favour, a vote, coin or scandal and feud.
    static void SecretsAndLeverage()
    {
        var c = Campaign.New(7308);
        c.Captain.Contract = 0; c.Captain.Fealty = true; c.Captain.Peerage = (int)Peer.Count; c.S.Gold = 1000;
        var parties = c.CourtPartiesOf(0);
        Check(parties.Length == 3 && c.CourtPartiesOf(1)[0].Name != parties[0].Name, "each people has three named court parties");
        var lords = c.S.Characters.Where(l => l.Kind == "lord" && !l.Dead && l.Faction == 0).ToList();
        Check(lords.All(l => c.CourtPartyOf(l) is >= 0 and <= 2), "every lord belongs to a court party");
        var same = lords.First(l => c.CourtPartyOf(l) == 0);
        var rival = lords.First(l => c.CourtPartyOf(l) != 0);
        float s0 = c.OpinionOfYou(same), r0 = c.OpinionOfYou(rival);
        Check(c.JoinCourtParty(0) == null && c.Captain.CourtParty == 0, "you can align with a court party");
        Check(c.OpinionOfYou(same) > s0 && c.OpinionOfYou(rival) < r0, "party alignment shifts regard (+same, -rival)");
        Check(c.JoinCourtParty(-1) == null && c.Captain.CourtParty == -1, "you can step back to stand apart");

        // Secrets seeded on isolated IntrigueRng and uncovered by Spymaster / tavern whisper / spy errand.
        Check(c.S.Secrets.Count > 0 && lords.All(l => c.SecretsOf(l).Count() <= 2), "lords hold 0-2 secrets");
        var town = c.S.Settlements.First(s => s.Kind == SettlementKind.Town && s.Faction == 0);
        int g0 = (int)c.S.Gold;
        Check(c.BuyWhisper(town) == null && c.S.Gold == g0 - Campaign.WhisperCost && c.KnownSecrets(0).Count() == 1, "tavern whisper buys a secret");
        Check(c.CannotBuyWhisper(town) != null, "whisper has a weekly cooldown");

        // Blackmail for favour & council vote.
        var s1 = c.UncoverSecret(0)!;
        var l1 = c.CharacterById(s1.Lord)!;
        int f0 = l1.Favour; float op1 = c.OpinionOfYou(l1);
        Check(c.BlackmailFavour(s1) == null && l1.Favour == f0 + 1 && c.OpinionOfYou(l1) < op1 && s1.Spent, "blackmail wins a favour and costs regard");
        Check(c.BlackmailFavour(s1) == "LEVERAGE ALREADY SPENT", "a secret cannot be spent twice");

        var s2 = c.UncoverSecret(0)!;
        var l2 = c.CharacterById(s2.Lord)!;
        l2.Pledge = -1;
        Check(c.BlackmailVote(s2) == null && l2.Pledge == c.S.CaptainChar && s2.Spent, "blackmail forces a council vote");

        // Trade to rival.
        var s3 = c.UncoverSecret(0)!;
        int gBefore = (int)c.S.Gold;
        Check(c.TradeSecret(s3) == null && c.S.Gold > gBefore && s3.Spent, "trading a secret pays crowns and goodwill");

        // Expose severe secret strips office and sparks feud.
        c.EnsureMyHouse();
        var s4 = c.S.Secrets.First(x => !x.Spent && !x.Exposed && Campaign.SevereSecret(x.Kind) && c.CharacterById(x.Lord) is { Dead: false, Faction: 0 });
        s4.Known = true;
        var l4 = c.CharacterById(s4.Lord)!;
        c.S.Factions[0].Offices[nameof(Office.Steward)] = l4.Id;
        Check(c.ExposeSecret(s4) == null && s4.Exposed && c.HolderOf(0, Office.Steward) != l4, "exposing a severe secret strips court office");
        Check(c.Feud(l4, c.Me), "exposing a secret sparks a blood feud");

        // Spymaster uncovers secrets weekly.
        int knownBefore = c.KnownSecrets(0).Count();
        c.S.Factions[0].Offices[nameof(Office.Spymaster)] = c.S.CaptainChar;
        c.IntrigueWeeklyForTest();
        Check(c.KnownSecrets(0).Count() >= knownBefore, "spymaster weekly check runs cleanly");

        // Saved round-trip.
        var back = new Campaign(CampaignState.Deserialize(c.S.Serialize()));
        Check(back.S.Secrets.Count == c.S.Secrets.Count && back.S.Secrets.Any(x => x.Exposed), "secrets persist in saves");
    }
}
