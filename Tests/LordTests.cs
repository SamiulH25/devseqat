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
}
