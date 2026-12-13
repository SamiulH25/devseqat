using System.Text.Json;

namespace Ironfield;

/// A birth, a past or a fighting road from Data/origins.json (the character creator). Each belongs to one people.
public sealed class OriginDef
{
    public string Id = "", Name = "", Icon = "", Text = "", Line = "", Perk = "";
    /// The culture (factions.json) whose captains may choose it.
    public string People = "";
    /// What the creator's living captain does while it is shown (a `CreatorStage.Act`).
    public string Act = "";
    /// A birth's family (Family.cs): who walks out with the captain ("younger", "older", "cousin", "foster") and whether it is a noble house.
    public string Kin = "";
    public bool Noble;
    /// What a lord, and a companion, say of it ("" = nothing).
    public Words Lord = "";
    public string Mate = "";
    /// A birth's or past's own rules, for the whole campaign (`Campaign.Gift`; keys in `Origins.GiftText`).
    public Dictionary<string, float> Gifts = new();
    /// A road's kit ("" = keeps the homeland's); its skills are floors in `Effects`.
    public string Weapon = "", Side = "", Shield = "", Body = "", Helm = "", Horse = "";
    /// Years this adds to the captain's age (20 + birth + past).
    public int Age;
    public List<string> Effects = new();
    /// A road's strengths and weaknesses in the field (the ARMS step).
    public List<string> Pros = new(), Cons = new();
}

/// How the creator speaks to one people (Data/origins.json `peoples`): its questions, the oath's words, the faces and
/// company names rolled for it.
public sealed class PeopleDef
{
    public string Id = "", Birth = "", Past = "", Road = "", Oath = "";
    public int[] Skins = { 0 }, Hairs = { 0 }, Cuts = { 0 }, Beards = { 0 };
    public List<string> Companies = new();
}

/// What the player chose in the character creator: who the captain is, where they come from and how they look.
public sealed class CaptainMaking
{
    public string Name = "", Company = "", Birth = "camp", Past = "sellsword", Road = "sword";
    public int Realm, Skin = 1, Hair = 2;
    /// A captain of no realm at all (a quick battle's free side): no homeland kit, the free company's gold. The creator never
    /// sets it: every captain is born in a realm (which only tells where they come from) and starts sworn to no one.
    public bool FreeStart;
    /// The painted face (CaptainLook numbers) and the charge on your banner (an `Emblem`).
    public int Cut, Beard = 1, Eye, Brow = 1, Nose = 1, Jaw = 1, Scar, Arms = (int)Emblem.Chevron, BannerField = -1, BannerTrim = -1;
    public int BannerDivision, BannerField2 = -1, BannerBorder, BannerCut;
    /// The body's sliders (0..1, 0.5 = your people's average): height, frame and weight (`Physique.FromSliders`).
    public float Height = 0.5f, Breadth = 0.5f, Heft = 0.5f;
    /// The banner designed in the workshop (null: the realm's own).
    public BannerDesign? Design;
    /// The battle head's style from the cut and beard: 0 clean, 1 full beard, 2 moustache, 3 bald and bearded.
    public int Style => Beard == 0 ? 0 : Cut == 4 ? 3 : Beard == 2 ? 2 : 1;
    /// The face as Variety numbers it (skin x hair x style), painted once in the atlas.
    public int Visage => Skin + Variety.Skins.Length * (Hair + Variety.Hairs.Length * Style);
    public CaptainLook Look => new() { Cut = Cut, Beard = Beard, Eye = Eye, Brow = Brow, Nose = Nose, Jaw = Jaw, Scar = Scar, Height = Height, Breadth = Breadth, Heft = Heft };
}

/// The captain's origins: data, checks and the parts of a making that shape the captain alone (headless).
public static class Origins
{
    public const string FileName = "Data/origins.json";
    public const int BaseAge = 20;
    /// Effect verbs: those that shape the captain (`Shape`) and those that shape the new campaign (`Campaign.ApplyMaking`).
    public static readonly string[] CaptainVerbs = { "skill", "gear", "wear" };
    public static readonly string[] WorldVerbs = { "gold", "renown", "food", "horses", "opinion_realm", "men", "free", "buff" };

    sealed class FileDto { public List<PeopleDef> Peoples = new(); public List<OriginDef> Births = new(), Pasts = new(), Roads = new(); }
    static FileDto? data;
    static Dictionary<string, OriginDef>? byId;

    static FileDto Data
    {
        get
        {
            if (data != null) return data;
            string path = new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() }.Select(d => Path.Combine(d, FileName)).FirstOrDefault(File.Exists)
                ?? throw new FileNotFoundException("origins data not found", FileName);
            var opts = new JsonSerializerOptions { IncludeFields = true, PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
            return data = JsonSerializer.Deserialize<FileDto>(File.ReadAllText(path), opts)!;
        }
    }

    public static IReadOnlyList<OriginDef> Births => Data.Births;
    public static IReadOnlyList<OriginDef> Pasts => Data.Pasts;
    public static IReadOnlyList<OriginDef> Roads => Data.Roads;
    public static List<OriginDef> BirthsOf(string people) => Births.Where(o => o.People == people).ToList();
    public static List<OriginDef> PastsOf(string people) => Pasts.Where(o => o.People == people).ToList();
    public static List<OriginDef> RoadsOf(string people) => Roads.Where(o => o.People == people).ToList();
    public static PeopleDef People(string culture) => Data.Peoples.FirstOrDefault(p => p.Id == culture) ?? Data.Peoples[0];
    public static OriginDef? Find(string id)
    {
        byId ??= Births.Concat(Pasts).Concat(Roads).GroupBy(o => o.Id).ToDictionary(g => g.Key, g => g.First());
        return byId.GetValueOrDefault(id);
    }
    static IEnumerable<OriginDef> Chosen(CaptainMaking m) => new[] { Find(m.Birth), Find(m.Past) }.OfType<OriginDef>();

    /// The captain's birth and past added together for one gift (0 = he has it not).
    public static float Gift(CaptainState c, string key) =>
        (Find(c.Birth)?.Gifts.GetValueOrDefault(key) ?? 0) + (Find(c.Origin)?.Gifts.GetValueOrDefault(key) ?? 0);

    static string Pc(float v) => $"{MathF.Abs(v) * 100:0}%";
    /// Every gift a birth or past may carry, and how the creator says it. A drawback begins with "BUT".
    public static readonly Dictionary<string, Func<float, string>> GiftText = new()
    {
        ["speed"] = v => $"MARCH {Pc(v)} FASTER",
        ["heal"] = v => $"YOUR WOUNDED HEAL {Pc(v)} FASTER",
        ["survive"] = v => $"{Pc(v)} MORE OF YOUR FALLEN LIVE",
        ["drill"] = v => $"MEN DRILL {Pc(v)} FASTER IN CAMP",
        ["veterans"] = _ => "MEN EARN NAMES AND STRIPES SOONER",
        ["forage_farms"] = _ => "FORAGE ON FARMLAND AND MEADOW",
        ["forage_woods"] = _ => "FORAGE IN FOREST AND TAIGA",
        ["forage_uplands"] = _ => "FORAGE IN HILLS AND HIGHLANDS",
        ["forage_wet"] = _ => "FORAGE IN FEN AND ON THE SHORE",
        ["forage_steppe"] = _ => "FORAGE ON THE STEPPE",
        ["forage_desert"] = _ => "FORAGE IN DESERT AND WASTE",
        ["wage"] = v => v > 0 ? $"PAY {Pc(v)} LESS IN WAGES" : $"BUT PAY {Pc(v)} MORE IN WAGES",
        ["spoils"] = v => v > 0 ? $"{Pc(v)} MORE SPOILS" : $"BUT {Pc(v)} FEWER SPOILS",
        ["bounty"] = v => $"{Pc(v)} MORE HEAD-MONEY",
        ["monster_bounty"] = v => $"{Pc(v)} MORE BOUNTY ON MONSTERS",
        ["renown_win"] = v => $"{Pc(v)} MORE RENOWN FROM VICTORIES",
        ["pay"] = v => $"CONTRACTS PAY {Pc(v)} MORE",
        ["ransom"] = v => $"RANSOMS PAY {Pc(v)} MORE",
        ["prisoners"] = v => v > 0 ? $"TAKE {Pc(v)} MORE PRISONERS" : $"BUT TAKE {Pc(v)} FEWER PRISONERS",
        ["merc_price"] = v => $"MERCENARIES {Pc(v)} CHEAPER",
        ["horse_price"] = v => $"HORSES {Pc(v)} CHEAPER",
        ["food_price"] = v => $"FOOD {Pc(v)} CHEAPER",
        ["eat"] = v => $"THE COMPANY EATS {Pc(v)} LESS",
        ["sale"] = v => $"TRADE GOODS SELL FOR {Pc(v)} MORE",
        ["spread"] = _ => "TRADE GOODS COST YOU LESS",
        ["fare"] = v => $"SHIP PASSAGE {Pc(v)} CHEAPER",
        ["smith"] = v => $"SMITH'S WORK {Pc(v)} CHEAPER",
        ["free_mend"] = _ => "MEND BATTERED GEAR FOR NOTHING",
        ["sap"] = v => $"SIEGE WORKS BUILT {Pc(v)} FASTER",
        ["build"] = v => $"FIEF BUILDINGS {Pc(v)} CHEAPER",
        ["fief"] = v => $"YOUR FIEFS PAY {Pc(v)} MORE",
        ["recruits"] = _ => "MORE VILLAGERS WILL FOLLOW YOU",
        ["men_limit"] = v => $"LEAD {v:0} MORE MEN",
        ["noble"] = _ => "ELITES JOIN YOU AT LESS RENOWN",
        ["regard"] = v => v > 0 ? $"EVERY LORD THINKS BETTER OF YOU (+{v:0})" : $"BUT EVERY LORD TRUSTS YOU LESS ({v:0})",
        ["kin_regard"] = v => $"HOMELAND LORDS FAVOUR YOU MORE (+{v:0})",
        ["homeless"] = _ => "BUT NO FAVOUR IN YOUR HOMELAND",
        ["duel_fame"] = _ => "LORDS ARE QUICKER TO TAKE YOUR CHALLENGE",
        ["stealth"] = _ => "BETTER AT PASSING UNSEEN",
        ["wildcraft"] = _ => "OFTEN CHOOSE THE GROUND, EVEN WHEN ATTACKING",
        ["scout"] = _ => "A SKILLED EYE ON THE HUNT",
        ["standing"] = v => $"STANDING WITH THE ORDERS RISES {Pc(v)} FASTER",
        ["faith"] = _ => "LEAD THE RITES OF FAITH YOURSELF",
        ["aura"] = v => $"VALOUR GROWS {Pc(v)} FASTER",
        ["winter"] = _ => "WINTER DOES NOT SLOW HEALING OR EAT YOUR STORES",
        ["sight"] = v => $"SEE {Pc(v)} FURTHER ON THE MAP",
    };

    /// One effect split into its verb and arguments ("skill:Arms:10" -> skill, [Arms, 10]).
    public static (string Verb, string[] Args) Parse(string fx) { var p = fx.Split(':'); return (p[0], p[1..]); }

    static float Num(string s) => float.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float n) ? n : 0;

    /// The sum of one numeric verb over the birth and the past ("gold" -> +350).
    public static float Sum(CaptainMaking m, string verb) =>
        Chosen(m).SelectMany(o => o.Effects).Select(Parse).Where(e => e.Verb == verb && e.Args.Length == 1).Sum(e => Num(e.Args[0]));

    /// Exact starting men the birth and the past bring.
    public static IEnumerable<(string Troop, int Men)> Men(CaptainMaking m) =>
        Chosen(m).SelectMany(o => o.Effects).Select(Parse).Where(e => e.Verb == "men").Select(e => (e.Args[0], (int)Num(e.Args[1])));

    /// The boons an origin lays on the map when the campaign begins: an effect and its days (0 = the whole campaign).
    public static IEnumerable<(EffectDef Effect, float Days)> Boons(OriginDef o) =>
        o.Effects.Select(Parse).Where(e => e.Verb == "buff" && e.Args.Length == 2 && Effects.Has(e.Args[0])).Select(e => (Effects.Get(e.Args[0]), Num(e.Args[1])));
    public static IEnumerable<(EffectDef Effect, float Days)> Boons(CaptainMaking m) => Chosen(m).SelectMany(Boons);
    /// How long a boon lasts, in the creator's words.
    public static string BoonSpan(float days) => days <= 0 ? "LASTING" : $"{days:0} DAYS";

    public static bool Free(CaptainMaking m) => m.FreeStart;
    public static int Age(CaptainMaking m) => BaseAge + Chosen(m).Sum(o => o.Age);
    public static IEnumerable<string> Perks(CaptainMaking m) => Chosen(m).Select(o => o.Perk).Where(p => p != "");

    /// Starting equipment by homeland culture: body, helm, shield, primary hand weapon and horse ("" = none). A poor man's
    /// kit in his people's cut, worth some 200 crowns: better gear is bought, won or taken. No horse: the first mount is
    /// earned in town (or brought by an origin).
    public static (string Body, string Helm, string Shield, string Weapon, string Horse) RealmKit(string culture) => culture switch
    {
        "northern" => ("furs", "fur_cap", "round_shield", "arming_sword", ""),
        "southern" => ("burnous", "turban", "round_shield", "arming_sword", ""),
        "steppe" => ("deel", "fur_cap", "round_shield", "arming_sword", ""),
        "order" => ("robe", "coif", "round_shield", "arming_sword", ""),
        "crimson" => ("leather", "coif", "round_shield", "arming_sword", ""),
        "league" => ("leather", "hood", "round_shield", "arming_sword", ""),
        _ => ("leather", "cap", "round_shield", "arming_sword", ""),
    };

    /// Shape the captain from a making: the face, the homeland kit, the road, skills, free perks and gear. The same call
    /// drives the creator's preview and the new campaign, so what the ledger shows is what you get.
    public static void Shape(CaptainState c, CaptainMaking m)
    {
        c.Birth = m.Birth;
        c.Origin = m.Past;
        c.Homeland = m.Realm; // the creator's preview shows what your people make of you
        c.Visage = m.Visage;
        c.Likeness = m.Look;
        c.Arms = m.Arms;
        c.BannerField = m.BannerField;
        c.BannerTrim = m.BannerTrim;
        c.BannerDivision = m.BannerDivision;
        c.BannerField2 = m.BannerField2;
        c.BannerBorder = m.BannerBorder;
        c.BannerCut = m.BannerCut;
        if (!m.FreeStart)
        {
            var (body, helm, shield, weapon, horse) = RealmKit(Factions.CultureOf(m.Realm));
            foreach (var id in new[] { body, helm, shield, weapon, horse }.Where(i => i != ""))
            {
                Campaign.Own(c, id);
                Wear(c.Kit, Gear.Get(id));
            }
        }
        Campaign.TakeRoad(c, m.Road);
        foreach (var o in Chosen(m))
        {
            foreach (var (verb, a) in o.Effects.Select(Parse))
                switch (verb)
                {
                    case "skill": c.Skills[a[0]] = MathF.Min(Skills.Max, Skills.Level(c, a[0]) + Num(a[1])); break;
                    case "gear": Campaign.Own(c, a[0]); break;
                    case "wear": Campaign.Own(c, a[0]); Wear(c.Kit, Gear.Get(a[0])); break;
                }
            // An origin's perk is free of its branch's marks, like a rank's (BonusPerks): forgetting it opens a free choice.
            if (o.Perk != "" && !c.Perks.Contains(o.Perk)) { c.Perks.Add(o.Perk); c.BonusPerks.Add(o.Perk); }
        }
    }

    static void Wear(CaptainKit k, GearDef g)
    {
        switch (g.Slot)
        {
            case "weapon": k.Weapon = g.Id; break;
            case "shield": k.Shield = g.Id; break;
            case "body": k.Body = g.Id; break;
            case "helm": k.Helm = g.Id; break;
            case "horse": k.Horse = g.Id; break;
        }
    }

    /// A captain shaped from the making on top of the usual starting skills: the creator's preview.
    public static CaptainState Preview(CaptainMaking m)
    {
        var c = new CaptainState();
        Campaign.StartingSkills(c);
        Shape(c, m);
        return c;
    }

    /// What an origin gives, one line each for the creator: its perk, its own rules, then what it starts you with.
    public static List<string> Describe(OriginDef o)
    {
        string Signed(float n) => (n >= 0 ? "+" : "") + n.ToString("0", System.Globalization.CultureInfo.InvariantCulture);
        if (Roads.Contains(o)) return RoadGives(o.Id);
        var lines = new List<string>();
        if (o.Perk != "" && Skills.Perk(o.Perk) is PerkDef p) lines.Add($"PERK: {p.Name.ToUpperInvariant()}, {p.Text}");
        lines.AddRange(o.Gifts.Where(g => GiftText.ContainsKey(g.Key)).Select(g => GiftText[g.Key](g.Value)));
        foreach (var (verb, a) in o.Effects.Select(Parse))
            lines.Add(verb switch
            {
                "men" => $"+{a[1]} {Troops.Get(a[0]).Name.ToUpperInvariant()} FOLLOW YOU",
                "skill" => $"{(Skills.All.FirstOrDefault(s => s.Id == a[0])?.Name ?? a[0]).ToUpperInvariant()} {Signed(Num(a[1]))}",
                "gold" => $"{Signed(Num(a[0]))} CROWNS",
                "renown" => $"{Signed(Num(a[0]))} RENOWN",
                "food" => $"{Signed(Num(a[0]))} FOOD",
                "horses" => $"{Signed(Num(a[0]))} HORSES",
                "opinion_realm" => $"YOUR HOMELAND'S LORDS {Signed(Num(a[0]))}",
                "gear" or "wear" => $"YOUR OWN {Gear.Get(a[0]).Name.ToUpperInvariant()}",
                "free" => "NO CONTRACT: A FREE COMPANY, NO UPKEEP PAID",
                "buff" => $"BOON: {(Effects.Has(a[0]) ? Effects.Get(a[0]).Name : a[0]).ToUpperInvariant()} ({BoonSpan(Num(a[1]))})",
                _ => verb.ToUpperInvariant(),
            });
        return lines.Distinct().ToList();
    }

    /// What a road gives, read off the captain it makes (roads act in code, `Campaign.TakeRoad`): skills raised and the kit carried.
    public static List<string> RoadGives(string road)
    {
        var (a, b) = (new CaptainState(), new CaptainState());
        Campaign.TakeRoad(b, road);
        var lines = Skills.All.Where(s => Skills.Level(b, s.Id) > Skills.Level(a, s.Id)).Select(s => $"{s.Name.ToUpperInvariant()} {Skills.Level(b, s.Id):0}").ToList();
        void Kit(string slot, string was, string now) { if (now != was && now != "") lines.Add($"{slot}: {Gear.Get(now).Name.ToUpperInvariant()}"); }
        Kit("IN HAND", a.Kit.Weapon, b.Kit.Weapon);
        Kit("SHIELD", a.Kit.Shield, b.Kit.Shield);
        Kit("HORSE", a.Kit.Horse, b.Kit.Horse);
        Kit("AT YOUR SIDE", a.Kit.Side, b.Kit.Side);
        Kit("ON YOUR BACK", a.Kit.Body, b.Kit.Body);
        Kit("HEAD", a.Kit.Helm, b.Kit.Helm);
        if (Gear.Get(b.Kit.Weapon) is { TwoHanded: true, Ranged: false }) lines.Add("TWO HANDS: NO SHIELD");
        return lines;
    }

    /// Data checks: ids unique, known verbs, skills, perks, gear and troops, and numbers where a verb needs them.
    public static IEnumerable<string> Validate()
    {
        var cultures = Enumerable.Range(0, Factions.All.Count).Select(Factions.CultureOf).Distinct().ToList();
        foreach (var c in cultures)
        {
            if (Data.Peoples.All(p => p.Id != c)) yield return $"{c}: no words for this people";
            if (BirthsOf(c).Count < 2 || PastsOf(c).Count < 2 || RoadsOf(c).Count < 2) yield return $"{c}: too few births, pasts or roads";
        }
        var all = Births.Concat(Pasts).Concat(Roads).ToList();
        foreach (var o in all)
        {
            if (all.Count(x => x.Id == o.Id) > 1) yield return $"{o.Id}: duplicate id";
            if (o.Name == "" || o.Text == "") yield return $"{o.Id}: needs a name and a text";
            if (!cultures.Contains(o.People)) yield return $"{o.Id}: unknown people {o.People}";
            foreach (var key in o.Gifts.Keys.Where(k => !GiftText.ContainsKey(k))) yield return $"{o.Id}: unknown gift {key}";
            foreach (var id in new[] { o.Weapon, o.Side, o.Shield, o.Body, o.Helm, o.Horse }.Where(i => i != "" && Gear.Find(i) == null)) yield return $"{o.Id}: unknown gear {id}";
            if (o.Perk != "" && Skills.Perk(o.Perk) == null) yield return $"{o.Id}: unknown perk {o.Perk}";
            if (o.Age is < 0 or > 25) yield return $"{o.Id}: age out of range";
            foreach (var fx in o.Effects)
            {
                var (verb, a) = Parse(fx);
                bool ok = verb switch
                {
                    "free" => a.Length == 0,
                    "skill" => a.Length == 2 && Skills.All.Any(s => s.Id == a[0]) && Num(a[1]) > 0,
                    "gear" or "wear" => a.Length == 1 && Gear.Find(a[0]) != null,
                    "buff" => a.Length == 2 && Effects.Has(a[0]) && Num(a[1]) >= 0 && Num(a[1]) <= 365 && !Effects.Get(a[0]).Harmful,
                    "men" => a.Length == 2 && Num(a[1]) is > 0 and <= 14 && Troops.Has(a[0]) && !Troops.Get(a[0]).Wild,
                    "gold" or "renown" or "food" or "horses" or "opinion_realm" => a.Length == 1 && float.TryParse(a[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out _),
                    _ => false,
                };
                if (!ok) yield return $"{o.Id}: bad effect {fx}";
            }
        }
        foreach (var r in Roads)
            if (r.Weapon == "") yield return $"{r.Id}: a road needs a weapon";
    }
}
