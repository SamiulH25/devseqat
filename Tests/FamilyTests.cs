namespace Ironfield;

/// The captain's family (docs/FAMILY.md): every birth makes one, the relative is who the birth says, and they are heir.
public static partial class SelfTest
{
    static void FamilyAtStart()
    {
        foreach (var birth in Origins.Births)
        {
            var c = Campaign.New(5, making: new CaptainMaking { Birth = birth.Id, Realm = Factions.All.ToList().FindIndex(f => f.Culture == birth.People) });
            var r = c.Relative;
            Check(r != null && c.MyHouse != null && r.House == c.Me.House, $"{birth.Id}: a relative walks out with you");
            if (r == null) continue;
            string word = c.KinWord(r, c.Me);
            string[] want = birth.Kin switch { "cousin" => new[] { "cousin" }, "foster" => new[] { "foster-brother", "foster-sister" }, _ => new[] { "brother", "sister" } };
            Check(want.Contains(word), $"{birth.Id}: {birth.Kin} is called {word}");
            Check(birth.Kin != "younger" || r.Age <= c.Me.Age, $"{birth.Id}: the younger one is younger ({r.Age}, {c.Me.Age})");
            Check(birth.Kin != "older" || r.Age > c.Me.Age, $"{birth.Id}: the older one is older");
            Check(c.MyHouse!.Common == !birth.Noble, $"{birth.Id}: a title only for the noble born");
            Check(c.HeirApparent() == r, $"{birth.Id}: the relative is first heir");
            Check(c.CharacterById(c.Me.Father) is { Dead: false } dad && c.KinWord(dad, c.Me) == "father", $"{birth.Id}: a living father");
        }

        var f = Campaign.New(5, making: new CaptainMaking { Birth = "yeoman" });
        var heir = f.Relative!;
        var uncle = f.CharacterById(heir.Father)!;
        Check(f.KinWord(uncle, f.Me) == "uncle" && f.KinWord(f.Me, uncle) == "nephew", "uncle and nephew");
        for (int y = 0; y < 8; y++) f.HousesYearly();
        Check(f.MyHouse!.Common && f.Members(f.MyHouse).All(m => !m.Name.StartsWith("Lord ") && !m.Name.StartsWith("Lady ")), "common folk stay untitled");
        Check(!f.S.Characters.Any(k => k.House == f.Me.House && k.Kind == "lord"), "no realm makes a lord of your family");
        f.Captain.Contract = 0; f.Captain.Fealty = true; f.Captain.Peerage = (int)Peer.Baron;
        Check(f.EnsureMyHouse() && !f.MyHouse.Common && f.MyHouse.Name.StartsWith("House "), "a barony raises the family");
        var fresh = Campaign.New(5);
        var lords = fresh.S.Characters.Where(k => k.Kind == "lord" && !k.Dead && k.House >= 0).ToList();
        Check(lords.All(l => fresh.CharacterById(l.Father) is { Dead: true }), "every lord has a late father");
    }
}
