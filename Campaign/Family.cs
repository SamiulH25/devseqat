namespace Ironfield;

/// The captain's family (docs/FAMILY.md): made with a new captain from their birth (Data/origins.json `kin`, `noble`). Grandparents,
/// parents, an uncle's household and a brother or sister at home; one relative of the captain's own age walks out with them as
/// their first companion and first heir. A common family is a `House` without a title until the captain earns one.
/// Own dice: none (every draw is mixed from the seed and the birth, so no campaign stream moves).
public sealed partial class Campaign
{
    /// The relative who left home with the captain (null: none, fallen or gone).
    public Character? Relative => CharacterById(Captain.Relative) is { Dead: false, Kind: "companion" } k ? k : null;

    /// Whether `c` is one of the captain's own house.
    public bool IsFamily(Character c) => Me.House >= 0 && c.House == Me.House && c.Id != S.CaptainChar;

    internal void FoundFamily(OriginDef birth, Settlement near)
    {
        if (Me.House >= 0 || birth.Kin == "") return;
        int draws = 0;
        int Roll(int n) => (int)((uint)Rng.Mix(S.Seed, Rng.Of(birth.Id), ++draws) % (uint)n);
        var home = S.Settlements.Where(t => t.Kind == SettlementKind.Village && t.Faction == near.Faction)
            .OrderBy(t => Microsoft.Xna.Framework.Vector2.DistanceSquared(t.Pos, near.Pos)).FirstOrDefault() ?? near;
        var names = Names.Get();
        string culture = Me.Culture;
        var epithets = names.Epithets;
        var h = new House
        {
            Id = S.NextId++, Culture = culture, Founded = -365 * (20 + Roll(60)), Charge = Roll(8), Field = Roll(4),
            Epithet = epithets[Roll(epithets.Count)], Common = !birth.Noble, Home = home.Id, Seated = true, Prestige = birth.Noble ? 10 : 0,
        };
        h.Name = h.Common ? "Your family" : FreeHouseName(culture) ?? "House " + home.Name;
        S.Houses.Add(h);
        Me.House = h.Id;
        Me.First = Me.Name.Split(' ')[0];

        Character Kin(bool female, int age, Character? father = null, Character? mother = null, bool dead = false)
        {
            var list = female ? names.LadiesOf(culture) : names.LordsOf(culture).Where(x => !names.LadiesOf(culture).Contains(x)).ToList();
            if (list.Count == 0) list = names.LordsOf(culture);
            var taken = S.Characters.Where(x => x.House == h.Id).Select(x => x.First).ToHashSet();
            int at = Roll(list.Count);
            for (int i = 0; i < list.Count && taken.Contains(list[at]); i++) at = (at + 1) % list.Count;
            var k = new Character { Id = S.NextId++, Kind = "kin", Culture = culture, House = h.Id, Female = female, Age = age, First = list[at], Dead = dead };
            var traits = LordTraits.ToList();
            k.Traits.Add(traits[Roll(traits.Count)]);
            S.Characters.Add(k);
            Retitle(k);
            Parent(k, father, mother);
            return k;
        }

        int me = Me.Age;
        var grandfather = Kin(false, me + 50 + Roll(8), dead: true);
        var grandmother = Kin(true, me + 46 + Roll(8), dead: true);
        Wed(grandfather, grandmother);
        var father = Kin(false, me + 22 + Roll(6), grandfather, grandmother);
        var mother = Kin(true, me + 19 + Roll(5));
        Wed(father, mother);
        Parent(Me, father, mother);
        var uncle = Kin(false, father.Age - 4 + Roll(9), grandfather, grandmother);
        var aunt = Kin(true, uncle.Age - Roll(5));
        Wed(uncle, aunt);

        bool sister = Roll(2) == 0;
        Character relative = birth.Kin switch
        {
            "younger" => Kin(sister, Math.Max(17, me - 2 - Roll(3)), father, mother),
            "older" => Kin(sister, me + 2 + Roll(4), father, mother),
            "cousin" => Kin(sister, Math.Max(17, me - 2 + Roll(5)), uncle, aunt),
            _ => Kin(sister, Math.Max(17, me - 2 + Roll(5))), // foster: raised beside you, no blood of yours
        };
        if (birth.Kin == "foster") relative.Fostered = Me.Id;
        Kin(!sister, Math.Max(6, me - 7 - Roll(4)), father, mother); // the one who stayed at home
        if (birth.Kin != "cousin") Kin(Roll(2) == 0, Math.Max(8, me - 3 - Roll(6)), uncle, aunt);

        relative.Kind = "companion";
        relative.Faction = Captain.Contract;
        relative.PartyId = Player.Id;
        relative.CompanyId = Player.Companies.FirstOrDefault(c => !Companions.Any(k => k.CompanyId == c.Id))?.Id ?? -1;
        relative.Role = CompanionRoles[Roll(CompanionRoles.Length)];
        relative.Name = relative.First + " " + h.Epithet;
        Captain.Relative = relative.Id;
        RefreshHeroes();
        relative.Opinion[S.CaptainChar] = 50;
        relative.Bond = Math.Max(relative.Bond, 60);
        LogYours($"Your {KinWord(relative, Me)} {relative.First} left {home.Name} with you.");
    }

    /// A title lifts a common family into a named house, and the captain's first seat becomes its seat.
    bool RaiseFamily()
    {
        if (MyHouse is not House h || MyPeer < Peer.Baron) return false;
        var seat = S.Settlements.Where(t => t.Owner == Player.Id && t.Kind != SettlementKind.Village).OrderBy(t => t.Id).FirstOrDefault();
        if (h.Seat < 0 && seat != null) { h.Seat = seat.Id; h.SeatSince = Day; h.Faction = Captain.Contract; }
        if (!h.Common) return false;
        h.Common = false;
        h.Faction = Captain.Contract;
        h.Name = seat != null && !S.Houses.Any(x => !x.Extinct && x.Name == "House " + seat.Name) ? "House " + seat.Name : FreeHouseName(h.Culture) ?? "House of " + Me.Name;
        h.Prestige += 10;
        foreach (var k in Members(h).Where(k => k.Kind == "kin")) Retitle(k);
        Deed($"{Me.Name}'s family is raised: {h.Name}.");
        return true;
    }

    /// Yearly: the grown and unwed of your own family at home find a husband or wife from outside it (no realm's house is drawn on).
    void FamilyMarries()
    {
        if (MyHouse is not House h) return;
        foreach (var c in Members(h).Where(c => c.Kind == "kin" && c.Spouse < 0 && c.Age is >= 18 and <= 35 && c.Id != S.CaptainChar).ToList())
            if (KRng.Chance(0.15f)) Wed(c, NewKin(h, !c.Female, Math.Max(18, c.Age + KRng.Next(-4, 5))));
    }

    /// What `who` is to `to` in words.
    public string KinWord(Character who, Character to)
    {
        string W(string man, string woman) => who.Female ? woman : man;
        static int[] ParentsOf(Character c) => new[] { c.Father, c.Mother }.Where(i => i >= 0).ToArray();
        static bool Siblings(Character a, Character b) => a.Id != b.Id && ParentsOf(a).Intersect(ParentsOf(b)).Any();
        var mine = ParentsOf(to).Select(CharacterById).OfType<Character>().ToList();
        var theirs = ParentsOf(who).Select(CharacterById).OfType<Character>().ToList();
        if (to.Spouse == who.Id) return W("husband", "wife");
        if (who.Fostered == to.Id || to.Fostered == who.Id) return W("foster-brother", "foster-sister");
        if (ParentsOf(to).Contains(who.Id)) return W("father", "mother");
        if (ParentsOf(who).Contains(to.Id)) return W("son", "daughter");
        if (Siblings(who, to)) return W("brother", "sister");
        if (mine.Any(p => ParentsOf(p).Contains(who.Id))) return W("grandfather", "grandmother");
        if (theirs.Any(p => ParentsOf(p).Contains(to.Id))) return W("grandson", "granddaughter");
        var spouse = CharacterById(who.Spouse);
        if (mine.Any(p => Siblings(p, who) || spouse != null && Siblings(p, spouse))) return W("uncle", "aunt");
        if (theirs.Any(p => Siblings(p, to))) return W("nephew", "niece");
        if (mine.Any(p => theirs.Any(q => Siblings(p, q)))) return "cousin";
        return W("kinsman", "kinswoman");
    }
}
