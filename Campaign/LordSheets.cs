using Microsoft.Xna.Framework;

namespace Ironfield;

/// What a lord is, set down: the kit he wears and carries, the heirloom his house hands down, the household that rides with him,
/// the arms he bears and the man built from them (docs/pre-demo/NOBLE_HOUSES.md NH0). Derived, never saved.
public sealed record LordSheet(int CharId, string Weapon, string Shield, string Body, string Helm, string Horse, string Heirloom,
    bool HoldsHeirloom, string Household, int HouseholdMen, Heraldry Arms, UnitType Fighter)
{
    /// Gear ids worn, for comparing two lords' looks.
    public string Kit => $"{Weapon}/{Shield}/{Body}/{Helm}/{Horse}";
}

/// Campaign: every lord a different man (NH0). His kit comes from his people's armouries and tastes, his title and his purse; his
/// weapon and manner from his temper; his heirloom from his house (so an heir carries what his father did); his household from
/// his people's noble line. All of it is a pure function of the character and his house: no dice are thrown, so a battle fought
/// a day later puts the same man on the field.
public sealed partial class Campaign
{
    /// What each people's lords reach for, cheapest first. Ids are `Data/gear.json`; a piece with a rank asks a title (rank 1 a baron,
    /// 2 a count, 3 a duke). `SelfTest.LordSheets` checks every id exists.
    sealed record LordTaste(string[] Weapons, string[] TwoHanded, string[] Blunt, string[] Shields, string[] Bodies, string[] Helms, string[] Horses);

    static readonly Dictionary<string, LordTaste> LordTastes = new()
    {
        ["azure"] = new LordTaste(new[] { "arming_sword", "knightly_sword", "longsword", "war_axe", "estoc" }, new[] { "halberd", "poleaxe", "claymore", "war_hammer" },
            new[] { "mace", "war_hammer", "poleaxe" }, new[] { "heater_shield", "kite_shield", "quartered_heater" },
            new[] { "gambeson", "mail", "reinforced_mail", "plate", "knight_surcoat", "lily_harness", "lords_harness" },
            new[] { "chapel_kettle", "kettle_hat", "sallet", "great_helm", "visored_sallet", "heraldic_great_helm", "lily_armet" },
            new[] { "courser", "warhorse", "destrier", "barded_destrier" }),
        ["crimson"] = new LordTaste(new[] { "schiavona", "arming_sword", "longsword", "estoc" }, new[] { "lucerne_hammer", "partisan", "halberd" },
            new[] { "mace", "lucerne_hammer" }, new[] { "rotella", "heater_shield", "quartered_heater" },
            new[] { "slashed_doublet", "mail", "reinforced_mail", "plate", "vespran_harness", "lords_harness" },
            new[] { "cabasset", "sallet", "visored_sallet", "rose_sallet" },
            new[] { "courser", "warhorse", "destrier" }),
        ["northern"] = new LordTaste(new[] { "norse_axe", "viking_sword", "war_axe", "knightly_sword" }, new[] { "varangian_axe", "atgeir", "dane_axe" },
            new[] { "mace", "great_maul" }, new[] { "round_shield", "iron_round", "heater_shield" },
            new[] { "raider_hide", "wolf_hide", "bear_pelt", "mail", "jarl_harness", "lords_harness" },
            new[] { "spangenhelm", "kettle_hat", "vendel_helm", "wolfsworn_helm" },
            new[] { "courser", "warhorse" }),
        ["southern"] = new LordTaste(new[] { "scimitar", "tabarzin", "arming_sword", "knightly_sword" }, new[] { "halberd", "war_hammer" },
            new[] { "mace", "tabarzin" }, new[] { "dhal", "kalkan", "sun_kalkan" },
            new[] { "qadiri_jubbah", "kazaghand", "brigandine", "qadir_mirror", "lords_harness" },
            new[] { "litham", "morion", "bucket", "falcon_kulah" },
            new[] { "courser", "steppe_horse", "warhorse", "destrier" }),
        ["steppe"] = new LordTaste(new[] { "steppe_sabre", "scimitar", "tabarzin", "hooked_lance" }, new[] { "kriegsmesser", "halberd" },
            new[] { "shestoper", "mace" }, new[] { "kalkan", "dhal" },
            new[] { "kaftan", "fur_gambeson", "brigandine", "lacquered_lamellar", "naryn_lamellar", "lords_harness" },
            new[] { "steppe_helm", "morion", "steppe_plumed_helm", "sky_mask" },
            new[] { "steppe_horse", "steppe_horse", "warhorse", "destrier" }),
        ["league"] = new LordTaste(new[] { "boarding_axe", "arming_sword", "schiavona", "longsword" }, new[] { "goedendag", "marsh_fork", "halberd" },
            new[] { "mace", "goedendag" }, new[] { "round_shield", "pavise", "lantern_pavise" },
            new[] { "arsenal_buffcoat", "oilskin_coat", "brigandine", "reinforced_mail", "lantern_harness", "lords_harness" },
            new[] { "sea_cap", "arsenal_pot", "cabasset", "kettle_bevor", "lantern_burgonet" },
            new[] { "courser", "warhorse" }),
        ["order"] = new LordTaste(new[] { "arming_sword", "longsword", "knightly_sword" }, new[] { "poleaxe", "great_maul", "war_hammer" },
            new[] { "mace", "war_hammer", "great_maul" }, new[] { "tarn_kite", "kite_shield", "heater_shield" },
            new[] { "tarn_habit", "mail", "reinforced_mail", "tarn_harness", "grey_plate_surcoat", "lords_harness" },
            new[] { "kettle_hat", "sallet", "tarn_cowl", "austere_greathelm" },
            new[] { "warhorse", "destrier", "barded_destrier" }),
    };

    /// What outlaw chiefs and hired captains carry: whatever they have taken.
    static readonly LordTaste Rough = new(new[] { "falchion", "war_axe", "mace", "arming_sword" }, new[] { "billhook", "glaive", "dane_axe" },
        new[] { "mace" }, new[] { "round_shield", "heater_shield", "kite_shield" }, new[] { "gambeson", "mail", "brigandine", "reinforced_mail" },
        new[] { "kettle_hat", "spangenhelm", "sallet" }, new[] { "courser" });

    /// The names a house gives the blade (or helm, or shield) it hands down.
    static readonly string[] HeirloomNames =
    {
        "Oathkeeper", "the Grey Widow", "Dawnbreaker", "Mercy", "the Long Patience", "Ironwake", "Hearthsong", "the Quiet Debt", "Wolfbane",
        "Kingsmend", "the Last Word", "Saint's Tooth", "Redtide", "the Pale Lady", "Truesilver", "Windcutter", "Harrowgate", "the Old Grudge",
    };

    readonly Dictionary<(int, int, int), LordSheet> sheets = new();

    /// Pure hash in 0..1 of a lord and a salt.
    static float Dice(int id, int salt) => Ease.Hash(Rng.Mix(id, salt, 0x1d0f));

    /// A piece off a taste's list: the dearer the lord's standing, the further along it, nudged by his own dice; pieces that ask a rank
    /// he does not have are not offered.
    static string Pick(string[] list, float reach, float dice, int rank)
    {
        var ok = list.Where(id => Gear.Find(id) is GearDef g && g.Rank <= rank).ToArray();
        if (ok.Length == 0) ok = list.Where(id => Gear.Find(id) != null).ToArray();
        int i = (int)MathF.Round(Math.Clamp(reach + (dice - 0.5f) * 0.6f, 0, 1) * (ok.Length - 1));
        return ok[Math.Clamp(i, 0, ok.Length - 1)];
    }

    /// The title's weight in his reach: a knight low, a duke high.
    static float Standing(Peer p) => p switch { Peer.Knight => 0.15f, Peer.Baron => 0.4f, Peer.Count => 0.65f, Peer.Duke => 0.9f, Peer.Crown => 1f, _ => 0.1f };

    /// The lord set down (NH0): same man for the same character, house, title and age band.
    public LordSheet SheetOf(Character c)
    {
        var peer = PeerOf(c);
        var key = (c.Id, (int)peer, c.Age / 12);
        if (sheets.TryGetValue(key, out var have)) return have;
        return sheets[key] = BuildSheet(c, peer);
    }

    /// The people whose armouries a lord uses: his house's, else his realm's.
    string PeopleOfLord(Character c) => LordTastes.ContainsKey(Factions.PeopleOf(c.Culture)) ? Factions.PeopleOf(c.Culture)
        : c.Faction >= 0 && c.Faction < S.Factions.Count && LordTastes.ContainsKey(Factions.PeopleOf(Factions.CultureOf(c.Faction))) ? Factions.PeopleOf(Factions.CultureOf(c.Faction)) : "azure";

    LordSheet BuildSheet(Character c, Peer peer)
    {
        var taste = LordTastes[PeopleOfLord(c)];
        var house = HouseOf(c);
        int rank = peer switch { Peer.Baron => 1, Peer.Count => 2, Peer.Duke or Peer.Crown => 3, _ => 0 };
        // A rich house arms its sons better: prestige adds up to a fifth of the reach.
        float reach = Math.Clamp(Standing(peer) + Math.Clamp((house?.Prestige ?? 0) / 500f, 0, 0.2f) - 0.1f, 0, 1);
        bool Has(string t) => c.Traits.Contains(t);

        // The weapon follows his temper: the reckless a two-hander and no shield, the cruel and pious a blunt one, the honourable and the
        // cautious a sword (or spear) and a shield; the rest what his people favour.
        string[] arms = Has("Reckless") ? taste.TwoHanded : Has("Cruel") || Has("Pious") ? taste.Blunt : taste.Weapons;
        string weapon = Pick(arms, reach, Dice(c.Id, 1), rank);
        bool twoHanded = Gear.Get(weapon).TwoHanded;
        string shield = twoHanded ? "no_shield" : Pick(taste.Shields, Has("Cautious") ? reach + 0.3f : reach, Dice(c.Id, 2), rank);
        string body = Pick(taste.Bodies, reach + (Has("Greedy") ? 0.2f : Has("Generous") ? -0.1f : 0), Dice(c.Id, 3), rank);
        string helm = Pick(taste.Helms, reach + (Has("Ambitious") ? 0.25f : Has("Cautious") ? 0.15f : 0), Dice(c.Id, 4), rank);
        string horse = Pick(taste.Horses, reach, Dice(c.Id, 5), rank);

        // The heirloom is the house's, drawn from the house and not the man, so a son carries his father's. Only a baron and above is
        // trusted with it; it is his weapon made Named, and it has a name.
        int hid = house?.Id ?? 100000 + c.Id;
        string heirloom = HeirloomNames[(int)(Dice(hid, 6) * HeirloomNames.Length) % HeirloomNames.Length];
        bool holds = peer >= Peer.Baron;

        // The household: his people's noble line, by title; horse for the bold and for riding peoples.
        string people = PeopleOfLord(c);
        bool mounted = people is "steppe" or "southern" || Has("Reckless") || Has("Ambitious") && Dice(c.Id, 7) < 0.6f;
        string household = NobleTroop(Factions.CultureOf(Math.Max(0, c.Faction)), mounted);
        int tier = peer switch { Peer.Baron => 4, Peer.Count => 5, Peer.Duke or Peer.Crown => 6, _ => 3 };
        if (Weapons.Of(Troops.Get(household).Look.Weapon).Has("powder")) household = UpNobleLine(household, tier);
        else if (tier > 3 && Armies.LineTroop(mounted ? "horse" : "infantry", tier, Math.Max(0, c.Faction)) is string line && Troops.Has(line) && Troops.Get(line).Noble) household = line;
        int men = Scaled(3 * Math.Max(1, (int)peer));

        return new LordSheet(c.Id, weapon, shield, body, helm, horse, heirloom, holds, household, men, ArmsOf(c), BuildFighter(c, peer, weapon, shield, body, helm, holds));
    }

    /// The man himself: the captain troop built as every man is (base + skills + kit), with his face and his arms. His Arms by title and
    /// years; his weapon Named if it is the house's heirloom, his pieces Fine from a count up.
    UnitType BuildFighter(Character c, Peer peer, string weapon, string shield, string body, string helm, bool heirloom)
    {
        var w = Gear.Get(weapon);
        var sh = Gear.Get(shield);
        GearDef bd = Gear.Get(body), hm = Gear.Get(helm);
        var t = Troops.Get("captain").Clone();
        t.Name = c.Name;
        var face = PortraitPainter.Of(this, c);
        t.Look = t.Look with
        {
            Weapon = w.Look, Shield = sh.Look, Body = bd.Look, Legs = bd.Legs, Feet = bd.Feet, Head = hm.Look, BodyPiece = bd.Id, HelmPiece = hm.Id, ShieldPiece = sh.Id,
            Visage = Variety.Visage(c.Culture, c.Id * 7919 + 13), Features = Variety.PackFeatures(face),
            Build = Physique.Born(c.Culture, c.Id * 7919 + 29, face.Female).Pack(), // his own body, by his people
            Tabard = peer >= Peer.Knight && bd.Kind is "mail" or "plate" or "scale", Cape = peer >= Peer.Count,
            Plume = c.Traits.Contains("Ambitious") || c.Traits.Contains("Reckless"),
        };
        float arms = 15 + 8 * (int)peer + Math.Min(15, Math.Max(0, c.Age - 25) / 2f) + (Dice(c.Id, 8) - 0.5f) * 14;
        t.Skills = new FighterSkills(arms, 10 + 8 * (int)peer + (Dice(c.Id, 9) - 0.5f) * 14, 0); // each man has his own strengths
        var kit = new FighterKit(w, sh, bd, hm, Gear.Piece("legs", bd.Legs), Gear.Piece("feet", bd.Feet), Gear.Piece("hands", t.Look.Hands));
        float Q(GearDef g) => QualityScale(g.Slot == "weapon" && heirloom ? ItemQuality.Named : peer >= Peer.Count ? ItemQuality.Fine : ItemQuality.Plain);
        Fighter.Build(t, Gear.Base("captain"), t.Skills, kit, Q);
        t.Damage *= TierDamage(w, heirloom ? (peer >= Peer.Duke ? 5 : 4) : peer >= Peer.Duke ? 4 : peer >= Peer.Count ? 3 : 2);
        t.ThrustOnly = w.Thrust;
        return t;
    }

    readonly Dictionary<(int, int), UnitType> persons = new();

    /// Anyone who leads and has no lord's sheet (a companion, a brigand king, a pretender, a captain of a garrison or a band):
    /// his own weapon, armour, skills, body and face, from who he is. A pure function of the character, as a lord is.
    internal UnitType PersonFighter(Character c, Peer standing, bool rough = false)
    {
        if (persons.TryGetValue((c.Id, (int)standing), out var have)) return have;
        var taste = rough ? Rough : LordTastes[PeopleOfLord(c)];
        float reach = Standing(standing);
        string weapon = Pick(Dice(c.Id, 10) < 0.3f ? taste.TwoHanded : taste.Weapons, reach, Dice(c.Id, 1), 0);
        string shield = Gear.Get(weapon).TwoHanded ? "no_shield" : Pick(taste.Shields, reach, Dice(c.Id, 2), 0);
        var t = BuildFighter(c, standing, weapon, shield, Pick(taste.Bodies, reach, Dice(c.Id, 3), 0), Pick(taste.Helms, reach, Dice(c.Id, 4), 0), false);
        // An outlaw chief wears the band's spoils: the numbers are his pieces', the look a scavenger's.
        if (rough) t.Look = t.Look with { Kit = "bandit_spoils", BodyPiece = "", HelmPiece = "", ShieldPiece = "", Tabard = false, Cape = false };
        return persons[(c.Id, (int)standing)] = t;
    }

    /// Whoever takes the field at the head of a party that is neither a lord's nor a monster's; null where nobody does.
    UnitType? CaptainOf(Party p)
    {
        if (p.Kind == PartyKind.Lord || RegularBand(p) || SideOf(p) == -3) return null;
        var c = CharacterOf(p);
        if (c != null) return PersonFighter(c, c.Kind == "brigand" ? Peer.Count : Peer.Knight, c.Kind == "brigand");
        // Nobody on the rolls: a man of that place, the same one each time you meet the party.
        var province = Map.ProvinceAt(p.Pos);
        var stranger = new Character
        {
            Id = 1_000_000 + p.Id, Kind = "captain", Name = p.Name, Faction = SideOf(p),
            Culture = province.Faction >= 0 && province.Faction < S.Factions.Count ? Factions.CultureOf(province.Faction) : Factions.Common,
            Age = 22 + (int)(Dice(p.Id, 11) * 30),
        };
        if (stranger.Id == S.CaptainChar) return null;
        return PersonFighter(stranger, Peer.Knight, p.Kind == PartyKind.Bandit);
    }

    /// The man a lord is on the field, if the party is a lord's (null for anyone else).
    public UnitType? LordFighter(Party p) => p.Kind == PartyKind.Lord && CharacterOf(p) is { Dead: false } c ? SheetOf(c).Fighter : null;

    /// The piece his house hands you when you cut him down: the heirloom (his weapon, Named, with its name) if he held it, else his
    /// dearest piece. ("" when he has nothing to leave.)
    internal (string Id, ItemQuality Make, string Name) LordSpoil(Party p)
    {
        if (p.Kind != PartyKind.Lord || CharacterOf(p) is not { Dead: false } c) return ("", ItemQuality.Plain, "");
        var s = SheetOf(c);
        if (s.HoldsHeirloom) return (s.Weapon, ItemQuality.Named, s.Heirloom);
        var best = new[] { s.Body, s.Helm, s.Weapon, s.Shield }.Select(Gear.Find).OfType<GearDef>().Where(g => !g.Free).OrderByDescending(g => g.Cost).FirstOrDefault();
        return best == null ? ("", ItemQuality.Plain, "") : (best.Id, ItemQuality.Fine, "");
    }

    /// What he is known by on the plate: his weapon (or the heirloom's name) and his armour.
    public string KitLine(Character c)
    {
        var s = SheetOf(c);
        return $"{(s.HoldsHeirloom ? s.Heirloom : Gear.Get(s.Weapon).Name)}, {Gear.Get(s.Body).Name}".ToUpperInvariant();
    }

    /// The horse he rides to the field, if his people keep one for lords: from his sheet's horse piece.
    public Mount? LordMount(Character c) => Gear.Get(SheetOf(c).Horse) is { Mount: not "" } g ? Troops.Mount(g.Mount) : null;
}
