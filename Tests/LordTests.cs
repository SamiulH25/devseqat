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
}
