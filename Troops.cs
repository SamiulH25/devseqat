using System.Text.Json;

namespace Ironfield;

/// The troop registry, loaded once from Data/troops.json (copied next to the game).
/// Troops form upgrade trees (UpgradesTo, rising Tier); the campaign layer will upgrade companies along them.
public static class Troops
{
    public const string FileName = "Data/troops.json";
    public const int MaxTier = 6;
    static Dictionary<string, UnitType>? troops;
    static Dictionary<string, string> former = new();
    /// The troop that took over from one that was cut ("was" in troops.json), else the id as given.
    public static string Resolve(string id) { Load(); return troops!.ContainsKey(id) ? id : former.GetValueOrDefault(id, id); } // a live id is never an alias
    static Dictionary<string, Mount>? mounts;

    public static IReadOnlyCollection<UnitType> All { get { Load(); return troops!.Values; } }
    public static bool Has(string id) { Load(); return troops!.ContainsKey(id); }
    public static UnitType Get(string id) { Load(); return troops!.TryGetValue(id, out var t) ? t : throw new KeyNotFoundException("no troop " + id); }
    public static bool HasMount(string id) { Load(); return mounts!.ContainsKey(id); }
    public static Mount Mount(string id) { Load(); return mounts!.TryGetValue(id, out var m) ? m : throw new KeyNotFoundException("no mount " + id); }

    // Data shapes of troops.json (public fields; names match the JSON keys, case-insensitively).
    sealed class MountDto
    {
        public string Id = "", Name = "", Barding = "saddle";
        public float Hp, Trot, Gallop, Accel, TurnRate;
    }

    sealed class LookDto
    {
        public string Head = "none", Body = "tunic", Legs = "cloth", Feet = "boots", Hands = "skin", Shield = "none", Weapon = "sword", Face = "man", Kit = "";
        public bool Tabard, Plume, Cape;
        public string[] Arsenal = Array.Empty<string>();
    }

    sealed class TroopDto
    {
        public string Id = "", Name = "", Class = "Infantry", Culture = "common", Breed = "", Order = "", Stock = "common";
        public string? Mount;
        public int Tier, Cost, UpgradeXp, Ammo;
        public float Bulk = 1, Muster = 1;
        /// A second weapon, carried by a man who shoots.
        public string Blade = "";
        public string[] Was = Array.Empty<string>();
        public string[] UpgradesTo = Array.Empty<string>();
        public float Hp, Damage, Armor, Reach, Windup, Recover, Speed, Block, Range, VsMounted = 1, VsMonster = 1, Pierce, Reload = 1, Size = 1, Drill = -1;
        public string[] Traits = Array.Empty<string>();
        public string? Attack;
        public string[]? Passives;
        public string[] Spells = Array.Empty<string>();
        public bool Leader;
        public LookDto Look = new();
        /// A man's base (Data/gear.json `bases`; empty = "man", "mage" for casters, "captain") and skills (arms, riding, bowcraft;
        /// missing = `Fighter.SkillsFor`). Creatures type their numbers instead (KIT.md).
        public string Base = "";
        public Dictionary<string, float>? Skills;
    }

    sealed class FileDto
    {
        public List<MountDto> Mounts = new();
        public List<TroopDto> Troops = new();
    }

    static string Path()
    {
        foreach (var dir in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
        {
            var p = System.IO.Path.Combine(dir, FileName);
            if (File.Exists(p)) return p;
        }
        throw new FileNotFoundException("troop data not found", FileName);
    }

    /// What went wrong building men from their kit, reported by Validate.
    static readonly List<string> kitProblems = new();

    static void Load()
    {
        if (troops != null) return;
        var opts = new JsonSerializerOptions { IncludeFields = true, PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        var file = JsonSerializer.Deserialize<FileDto>(File.ReadAllText(Path()), opts)!;
        former = file.Troops.SelectMany(d => d.Was.Select(w => (w, d.Id))).ToDictionary(x => x.w, x => x.Id);
        mounts = file.Mounts.ToDictionary(m => m.Id, m => new Mount(m.Id, m.Name, m.Hp, m.Trot, m.Gallop, m.Accel, m.TurnRate, m.Barding));
        troops = new Dictionary<string, UnitType>();
        foreach (var d in file.Troops)
        {
            var l = d.Look;
            troops[d.Id] = new UnitType
            {
                Id = d.Id, Name = d.Name, Culture = d.Culture, Breed = d.Breed, Order = d.Order, Stock = d.Stock, Class = Enum.Parse<UnitClass>(d.Class, true), Tier = d.Tier, Cost = d.Cost, UpgradeXp = d.UpgradeXp,
                UpgradesTo = d.UpgradesTo, MaxHp = d.Hp, Damage = d.Damage, Armor = d.Armor, Reach = d.Reach, Windup = d.Windup,
                Recover = d.Recover, Speed = d.Speed, BlockChance = d.Block, Range = d.Range, Ammo = d.Ammo, VsMounted = d.VsMounted, VsMonster = d.VsMonster, Pierce = d.Pierce, Reload = d.Reload,
                Leader = d.Leader, Size = d.Size, Drill = d.Drill, Traits = d.Traits, Spells = d.Spells, Mount = d.Mount == null ? null : mounts[d.Mount],
                Look = new Look(l.Head, l.Body, l.Legs, l.Feet, l.Hands, l.Shield, d.Culture == "wild" ? l.Weapon : Weapons.For(l.Weapon, d.Culture == "bandit" ? Campaign.OutlawHome(d.Id) ?? d.Culture : d.Culture), l.Tabard, l.Plume, l.Cape, l.Face, Northern: d.Culture.StartsWith("northern"), Kit: l.Kit),
            };
            var t = troops[d.Id];
            t.Look = Pieces(t.Look);
            if (!t.Wild) BuildMan(t, d);
            if (t.Has("onrush")) t.Speed *= Battle.StrideSpeed; // Skar's long legs (BattleSkar.cs)
            if (!t.Wild && t.Class == UnitClass.Caster) t.MaxHp *= MageToughness; // one of a handful, and hard to kill
            t.Flying = t.Has("flying");
            t.StyleRank = t.Wild || t.Leader ? 0 : Math.Clamp(t.Tier - 3, 0, 3);
            t.Style = t.StyleRank == 0 ? AttackStyle.None : d.Attack != null ? Enum.Parse<AttackStyle>(d.Attack, true) : Battle.StyleFor(t);
            t.Doctrine = Battle.DoctrineFor(t);
            t.Passives = t.StyleRank == 0 || t.Doctrine != Doctrine.None ? Array.Empty<string>() : d.Passives ?? Battle.PassivesWithSignature(t);
            t.Muster = d.Muster;
            if (d.Blade != "") GiveBlade(t, d);
            if (d.Look.Arsenal.Length > 0) Stock(t, d);
        }
        var problems = Validate().ToList();
        if (problems.Count > 0) throw new InvalidDataException("troops.json: " + string.Join("; ", problems));
        foreach (var t in troops.Values.SelectMany(t => t.Pool.Prepend(t)).SelectMany(t => t.Blade is { } b ? new[] { t, b } : new[] { t })) { t.Mods = Battle.TroopMods(t); t.HasAura = t.Passives.Any(p => Effects.Get(p).Radius > 0); }
    }

    /// A look written with a modelled piece's id (`"body": "brevon_levy_coat"`): the art name it is drawn over, and the piece.
    static Look Pieces(Look l)
    {
        GearDef? Own(string slot, string id) => Gear.Find(id) is { Wears: not "" } g && g.Slot == slot ? g : null;
        if (Own("body", l.Body) is { } b) l = l with { Body = b.Look, BodyPiece = b.Id };
        if (Own("helm", l.Head) is { } h) l = l with { Head = h.Look, HelmPiece = h.Id };
        if (Own("shield", l.Shield) is { } s) l = l with { Shield = s.Look, ShieldPiece = s.Id };
        return l;
    }

    /// The same man with his second weapon in hand, built as any man is; hand to hand he fights with it even while he
    /// still has arrows.
    static void GiveBlade(UnitType t, TroopDto d)
    {
        var blade = t.Clone();
        blade.Look = t.Look with { Weapon = Weapons.For(d.Blade, d.Culture) };
        if (t.Wild || FighterKit.Of(blade.Look) is not { } kit) { kitProblems.Add($"{t.Id}: no gear piece for his blade {d.Blade}"); return; }
        Fighter.Build(blade, Gear.Base("man"), blade.Skills, kit);
        Grow(blade, d.Bulk);
        blade.Style = blade.StyleRank == 0 ? AttackStyle.None : Battle.StyleFor(blade);
        blade.Passives = blade.StyleRank == 0 || blade.Doctrine != Doctrine.None ? Array.Empty<string>() : d.Passives ?? Battle.PassivesWithSignature(blade);
        // The Collegium's noble foot now peaks at V: its signature belongs to the Proofmaster's melee kit.
        if (t.Tier == 5 && Weapons.Of(t.Look.Weapon).Has("powder") && Battle.SignatureOf(blade) is string sig)
            blade.Passives = blade.Passives.Prepend(sig).ToArray();
        blade.Bowed = t;
        t.Blade = blade;
        t.SidearmDamage = blade.Damage;
    }

    /// The troop's other arms (`arsenal` in troops.json, "weapon" or "weapon+shield"): for each, himself carrying it, built as
    /// any man is, so he hits, reaches, parries and moves by what is in his hands. Two hands on the weapon: no shield.
    static void Stock(UnitType t, TroopDto d)
    {
        var pool = new List<UnitType>();
        string culture = d.Culture == "bandit" ? Campaign.OutlawHome(d.Id) ?? d.Culture : d.Culture;
        foreach (var entry in d.Look.Arsenal)
        {
            var parts = entry.Split('+', 2);
            var u = t.Clone();
            var look = t.Look with { Weapon = Weapons.For(parts[0], culture) };
            if (parts.Length > 1) look = look with { Shield = parts[1], ShieldPiece = "" };
            if (FighterKit.Of(look)?.Weapon.TwoHanded == true && !FighterKit.Of(look)!.Weapon.Slings(look.Shield)) look = look with { Shield = "none", ShieldPiece = "" };
            u.Look = Pieces(look);
            if (t.Wild || FighterKit.Of(u.Look) is not { } kit) { kitProblems.Add($"{t.Id}: no gear piece for {entry} in its arsenal"); continue; }
            if (kit.Weapon.Ranged != t.Ammo > 0) { kitProblems.Add($"{t.Id}: {entry} in its arsenal does not {(t.Ammo > 0 ? "shoot" : "fight hand to hand")} as the troop does"); continue; }
            u.Blade = null; u.SidearmDamage = 0;
            Fighter.Build(u, Gear.Base(d.Base != "" ? d.Base : "man"), u.Skills, kit);
            Grow(u, d.Bulk);
            if (u.Has("onrush")) u.Speed *= Battle.StrideSpeed;
            u.Style = u.StyleRank == 0 ? AttackStyle.None : Battle.StyleFor(u);
            if (d.Blade != "") GiveBlade(u, d);
            pool.Add(u);
        }
        t.Pool = pool.ToArray();
    }

    /// The arms an `arsenal` would give a troop, for a test.
    internal static UnitType[] Arm(UnitType t, params string[] arsenal)
    {
        var u = t.Clone();
        Stock(u, new TroopDto { Culture = t.Culture, Bulk = t.Bulk, Look = new LookDto { Arsenal = arsenal } });
        return u.Pool;
    }

    /// A mage stands alone where a company would: this many times a man's health for his kit.
    public const float MageToughness = 3;

    /// A man's numbers from his base, skills and the kit he visibly wears (docs/pre-demo/KIT.md); typed numbers are for creatures.
    static void BuildMan(UnitType t, TroopDto d)
    {
        if (d.Hp != 0 || d.Damage != 0 || d.Armor != 0 || d.Reach != 0 || d.Block != 0 || d.Speed != 0 || d.Ammo != 0)
            kitProblems.Add($"{t.Id}: a man's numbers come from his kit and skills; only creatures type them");
        var l = t.Look;
        if (FighterKit.Of(l) is not { } kit)
        {
            var missing = new[] { ("weapon", l.Weapon), ("shield", l.Shield), ("body", l.Body), ("helm", l.Head), ("legs", l.Legs), ("feet", l.Feet), ("hands", l.Hands) }
                .Where(p => Gear.PieceOf(p.Item1, p.Item2) == null).Select(p => $"{p.Item1} {p.Item2}");
            kitProblems.Add($"{t.Id}: no gear piece for {string.Join(", ", missing)}");
            return;
        }
        var def = t.Class == UnitClass.Captain ? default : Fighter.SkillsFor(t.Class, t.Tier, kit.Weapon.Ammo > 0); // the captain's are his own (CaptainType)
        foreach (var k in d.Skills?.Keys ?? Enumerable.Empty<string>())
            if (k is not ("arms" or "riding" or "bowcraft")) kitProblems.Add($"{t.Id}: unknown skill {k}");
        float S(string k, float or) => d.Skills != null && d.Skills.TryGetValue(k, out var v) ? v : or;
        t.Skills = new(S("arms", def.Arms), S("riding", def.Riding), S("bowcraft", def.Bowcraft));
        string b = d.Base != "" ? d.Base : t.Class switch { UnitClass.Caster => "mage", UnitClass.Captain => "captain", _ => "man" };
        if (!Gear.HasBase(b)) { kitProblems.Add($"{t.Id}: unknown base {b}"); return; }
        Fighter.Build(t, Gear.Base(b), t.Skills, kit);
        Grow(t, d.Bulk);
    }

    /// The Skar are born big (`bulk` on their troops in troops.json, and a captain born among them).
    public const float SkarBulk = 1.5f;

    public static void Grow(UnitType t, float bulk)
    {
        t.Bulk = bulk;
        t.MaxHp *= bulk;
        t.Damage *= 1 + (bulk - 1) * 0.6f;
        t.Size *= 1 + (bulk - 1) * 0.35f;
    }

    /// A leader other than you: the captain troop built as any man is (base + skills + kit), 15 Arms a step above a new
    /// captain. From the second step he can afford plate (`plate`).
    public static UnitType Leader(int up, bool plate = false)
    {
        var t = Get("captain").Clone();
        if (plate) t.Look = t.Look with { Head = "greathelm", Body = "plate", Legs = "plate", Feet = "sabatons" };
        t.Skills = t.Skills with { Arms = t.Skills.Arms + 15 * up };
        Fighter.Build(t, Gear.Base("captain"), t.Skills, FighterKit.Of(t.Look)!);
        return t;
    }

    /// Data checks: links exist, upgrades raise the tier, every look part has sprites, cavalry has horses, every man's kit has pieces.
    public static IEnumerable<string> Validate()
    {
        if (troops == null) Load();
        foreach (var p in kitProblems) yield return p;
        foreach (var t in troops!.Values)
        {
            foreach (var u in t.UpgradesTo)
                if (!troops.TryGetValue(u, out var next)) yield return $"{t.Id} upgrades to unknown {u}";
                else if (next.Tier <= t.Tier) yield return $"{t.Id} -> {u} does not raise the tier";
                else if (WorseUpgrade(t, next) is string why) yield return $"{t.Id} -> {u} is worse: {why}";
            if ((t.Class == UnitClass.Cavalry) != (t.Mount != null)) yield return $"{t.Id}: cavalry needs a mount and only cavalry has one";
            if (t.Culture is not ("common" or "wild") && Factions.Culture(t.Culture) == null) yield return $"{t.Id}: unknown culture {t.Culture}";
            if (!t.Wild && t.Mount != null && t.Ammo > 0 && t.Blade == null) yield return $"{t.Id}: a mounted shooter needs a blade for when his shot is gone";
            if (t.Wild != (t.Breed != "")) yield return $"{t.Id}: a wild troop needs a breed, and only wild troops have one";
            if (t.Stock is not ("common" or "noble")) yield return $"{t.Id}: stock must be common or noble";
            if (t.Noble && (t.Wild || t.Class is UnitClass.Caster or UnitClass.Captain)) yield return $"{t.Id}: only fighting men of the line are noble";
            if (t.Wild && t.UpgradesTo.Length > 0) yield return $"{t.Id}: wild troops do not upgrade";
            foreach (var u in t.UpgradesTo)
                if (troops.TryGetValue(u, out var up) && up.Wild) yield return $"{t.Id}: men do not upgrade into {u}";
            if (t.Class == UnitClass.Archer && (t.Ammo <= 0 || t.Range <= 0)) yield return $"{t.Id}: archers need ammo and range";
            if (Look.Missile(t.Look.Weapon) != t.Ammo > 0) yield return $"{t.Id}: a bow, javelin or sling needs ammo, and only they have it";
            var l = t.Look;
            if (!Look.Heads.Contains(l.Head)) yield return $"{t.Id}: unknown head {l.Head}";
            if (!Look.Faces.Contains(l.Face)) yield return $"{t.Id}: unknown face {l.Face}";
            foreach (var tr in t.Traits) if (!UnitType.KnownTraits.Contains(tr)) yield return $"{t.Id}: unknown trait {tr}";
            foreach (var p in t.Passives) if (!Effects.Has(p)) yield return $"{t.Id}: unknown passive {p}";
            foreach (var sp in t.Spells) if (!Abilities.Has(sp)) yield return $"{t.Id}: unknown spell {sp}";
            if ((t.Class == UnitClass.Caster) != (t.Spells.Length > 0) && !t.Wild) yield return $"{t.Id}: a caster needs spells, and only casters have them";
            foreach (var u in t.UpgradesTo)
                if (troops.TryGetValue(u, out var nx) && nx.Class == UnitClass.Caster && t.Class == UnitClass.Caster && !t.Spells.All(nx.Spells.Contains))
                    yield return $"{t.Id} -> {u} forgets a spell";
            if (t.Tier > MaxTier) yield return $"{t.Id}: tier {t.Tier} above {MaxTier}";
            if (t.Pierce is < 0 or > 1) yield return $"{t.Id}: pierce {t.Pierce} out of 0..1";
            if (t.Drill > 1) yield return $"{t.Id}: drill {t.Drill} above 1";
            if (t.Size is < 0.5f or > 3f) yield return $"{t.Id}: size {t.Size} out of range";
            if (l.Beast && (t.Mount != null || t.Ammo > 0 || l.Shield != "none")) yield return $"{t.Id}: a beast rides nothing, shoots nothing and carries no shield";
            if (!Look.Bodies.Contains(l.Body)) yield return $"{t.Id}: unknown body {l.Body}";
            if (!Look.LegsKinds.Contains(l.Legs)) yield return $"{t.Id}: unknown legs {l.Legs}";
            if (!Look.FeetKinds.Contains(l.Feet)) yield return $"{t.Id}: unknown feet {l.Feet}";
            if (!Look.HandsKinds.Contains(l.Hands)) yield return $"{t.Id}: unknown hands {l.Hands}";
            if (!Look.Shields.Contains(l.Shield)) yield return $"{t.Id}: unknown shield {l.Shield}";
            if (!Look.Weapons.Contains(l.Weapon)) yield return $"{t.Id}: unknown weapon {l.Weapon}";
        }
        foreach (var m in mounts!.Values)
            if (!m.Beast && m.Barding is not "camel" && !m.Barding.StartsWith("eyrie_") && !m.Barding.StartsWith("order_") && !SpriteSheet.Bardings.Contains(m.Barding)) yield return $"{m.Id}: unknown barding {m.Barding}";
    }

    /// A higher tier is always better (docs/archive/COMPANIONS_MAGIC.md D0). An upgrade that keeps its class, weapon and shield
    /// must lose neither toughness nor offence (`Toughness`, `Offence`: a man's kit and skill read against a plain blow and a plain
    /// coat) and gain in one of them; a bow must also keep its range and pierce. So lighter kit is fine when more skill pays for it
    /// (KIT.md KT3). An upgrade that changes role (levies to bowmen, shieldmen to greatswords) is held to SelfTest.TroopTree's
    /// power sum and the fight in SelfTest.HigherTierWins instead. Null = fine, else what fell.
    public static string? WorseUpgrade(UnitType t, UnitType next)
    {
        if (next.Class != t.Class || next.Look.Weapon != t.Look.Weapon || next.HasShield != t.HasShield) return null;
        var stats = new List<(string name, float was, float now)> { ("toughness", Toughness(t), Toughness(next)), ("offence", Offence(t), Offence(next)) };
        int rose = stats.Count(s => s.now > s.was * 1.001f);
        if (t.Ammo > 0) stats.AddRange(new[] { ("range", t.Range, next.Range), ("pierce", t.Pierce, next.Pierce) });
        var fell = stats.Where(s => s.now < s.was * 0.999f).Select(s => s.name).ToList();
        if (next.Coat < t.Coat && next.Speed > t.Speed * 1.001f) fell.Remove("toughness"); // a lighter coat for a quicker man is a trade, not a loss (Armour.cs)
        return fell.Count > 0 ? string.Join(", ", fell) + " fall" : rose < 1 ? "neither toughness nor offence rises" : null;
    }

    /// Plain blows (30 damage, cut, pierce and blunt alike) a man takes to fall, his coat, armour and half his block counted
    /// (as `Battle.Damage` for a weapon's blow; men without kit as the flat armour alone).
    public static float Toughness(UnitType t) => t.MaxHp / (1 - 0.5f * t.BlockChance) / (t.Coat == CoatKind.None ? MathF.Max(7.5f, 30 - t.Armor)
        : (Battle.CoatSoak(t.Coat, BlowKind.Cut, 30, t.Armor, 0) + Battle.CoatSoak(t.Coat, BlowKind.Pierce, 30, t.Armor, 0) + Battle.CoatSoak(t.Coat, BlowKind.Blunt, 30, t.Armor, 0)) / 3);
    /// Damage a man deals a second against a mail coat of 8 armour (as `Battle.Damage`), from his blow and his swing.
    public static float Offence(UnitType t) => Battle.CoatSoak(CoatKind.Mail, t.Hits, t.Damage, 8, t.Pierce) / (t.Windup + t.Recover + 1.2f) * (t.Ammo > 0 ? 1 / t.Reload : 1);

    /// Every troop reachable from `id` by upgrading (including itself).
    public static IEnumerable<UnitType> Tree(string id)
    {
        var t = Get(id);
        yield return t;
        foreach (var u in t.UpgradesTo)
            foreach (var d in Tree(u)) yield return d;
    }
}

/// A company in an army: what the campaign map hands to a battle. Role ("infantry", "archers", "spears", "horse")
/// decides where it deploys and how the AI uses it; empty = from the troop class.
/// Id and Name tie it to the campaign's CompanyRecord (0 = a one-off battle); Morale is its starting morale.
/// Troop is the company's face (its largest stack) and Count its total; Mix lists every stack (troop, men) when the company
/// holds more than one troop type (CAMPAIGN_OVERHAUL.md 2.3). RoutBonus and VsMounted come from its honours.
/// A named man of a company (docs/archive/LEGACY.md L2): placed as a real unit of his troop, his fate handed back by id.
/// A named man in a battle; Wounds and Age only paint his face on the HUD (docs/archive/COMPANY.md C1).
/// A named man in a battle company: his face (id, wounds, age), and for the HUD and his lines (C6) his nature, his brothers' ids and
/// whether he is a lad under a master.
public sealed record NamedSpec(int Id, string Troop, string Name, int Wounds = 0, int Age = 0, bool Avenging = false, string Nature = "", int[]? Brothers = null, bool Lad = false, bool Armed = false, bool Banner = false, int Battles = 0, string People = "");

public sealed record Company(string Troop, int Count, string Role = "", int Id = 0, string Name = "", float Morale = 70, string[]? Traits = null, bool Allied = false,
    StackSpec[]? Mix = null, float RoutBonus = 0, float VsMounted = 1, int Banner = -1, string Hero = "", UnitType? HeroType = null, int Division = -1, NamedSpec[]? Named = null,
    int Streamers = 0, bool Fringe = false, float Cohesion = 0, string HeroCalling = "", string[]? HeroGifts = null, int HeroLevel = 0, string[]? Standing = null,
    string[]? Spells = null, int MasterRank = 0, bool Leaderless = false, string Skill = "", float SkillStrength = 1, Heraldry? Arms = null)
{
    /// The voice its companion has on the map (VoiceProfile.cs). Sound only, so replays do not keep it.
    [System.Text.Json.Serialization.JsonIgnore] public VoiceProfile? HeroVoice { get; init; }
    public bool Has(string trait) => Traits?.Contains(trait) == true;
    /// The men to spawn, largest stack first (so a squad's first man is its majority troop).
    public IEnumerable<StackSpec> Stacks => Mix is { Length: > 0 } m ? m.Where(x => x.Count > 0).OrderByDescending(x => x.Count) : new[] { new StackSpec(Troop, Count) };
}

/// One troop type's men in a battle company.
public sealed record StackSpec(string Troop, int Count);

public sealed record ArmySpec(string Name, int Level, IReadOnlyList<Company> Companies, IReadOnlyList<DivisionSpec>? Divisions = null);

/// A division (docs/archive/COMBAT_OVERHAUL.md 1): companies whose Company.Division is Id, led by a sergeant who pursues a goal.
/// Leader names the companion fighting as a company's Hero, if one leads it; Temper is "Bold", "Steady" or "Cautious";
/// Skill (0-10) is his Command skill; Goal is his post and stance at the start ("Front:Hold", read by Goal.FromName, which
/// also maps the old goal names); LeadCompany, when
/// Leader is empty, is the company his best man is picked from (a sergeant leading from his own company).
public sealed record DivisionSpec(int Id, string Name, string Temper = "Steady", int Skill = 3, string Goal = "Hold", string Leader = "", int LeadCompany = 0,
    string[]? Traits = null, bool Distinguished = false);

/// Army builder. A company belongs to a line (infantry, spears, archers, horse); its tier picks the troop on that line,
/// standing in for companies the campaign has upgraded. Elite companies are smaller.
public static class Armies
{
    /// The troop a realm's line fields at a tier (1-7), from Data/factions.json.
    public static string LineTroop(string role, int tier, int faction) => Factions.Line(faction, role, tier);

    /// A neutral ladder with a troop on every rung, for quick fights, tests and balance runs (realms field their own lines,
    /// Data/factions.json). Brevon's foot stop at tier III, so the rungs above are other peoples'. The troops are picked so
    /// auto-resolve and the fought battle still agree on this ladder (test `Calibration`).
    static readonly (string Role, string[] ByTier, int Base)[] Lines =
    {
        ("infantry", new[] { "brevon_fyrd", "manor_foot", "men_at_arms", "patrician_guard", "canal_guards", "senate_guard" }, 24),
        ("archers", new[] { "commons_bowmen", "commons_bowmen", "longbowmen", "pavisiers", "pavisiers", "pavisiers" }, 16),
        ("spears", new[] { "brevon_fyrd", "shire_billmen", "league_pikes", "league_pikes", "league_pikes", "league_pikes" }, 12),
        ("horse", new[] { "hobilars", "brevon_lancers", "brevon_lancers", "demi_lancers", "salt_lancers", "stradiots" }, 10),
    };

    static int Count(int baseCount, string troop, bool enemy)
    {
        var t = Troops.Get(troop);
        float k = t.Tier switch { 1 => 1.25f, 2 => 1f, 3 => 0.85f, 4 => 0.7f, 5 => 0.62f, _ => 0.55f };
        return Math.Max(4, (int)MathF.Round(baseCount * k * (enemy ? 1.05f : 1)));
    }

    /// The prototype's standard army (level 2: Shieldmen, Bowmen, Spearrunners, Lancers).
    public static ArmySpec Standard(int team) => Make(team == 1 ? "Crimson host" : "Azure company", 2, new[] { 2, 2, 2, 2 }, team == 1);

    /// A campaign-like army: each line's tier is the level, give or take one (companies are upgraded unevenly).
    public static ArmySpec Random(Random rng, int level, int team)
    {
        var tiers = Lines.Select(_ => Math.Clamp(level + (rng.NextSingle() < 0.35f ? (rng.Next(2) == 0 ? -1 : 1) : 0), 1, Troops.MaxTier)).ToArray();
        return Make(team == 1 ? "Crimson host" : "Azure company", level, tiers, team == 1);
    }

    /// A big campaign-like army of about `men` men: several companies per line (the bench and scale tests).
    public static ArmySpec Large(Random rng, int level, int team, int men)
    {
        var list = new List<Company>();
        int id = 1;
        while (list.Sum(c => c.Count) < men)
            foreach (var c in Random(rng, level, team).Companies) list.Add(c with { Id = team * 1000 + id++, Count = FullCount(c, rng) });
        return new ArmySpec(team == 1 ? "Crimson host" : "Azure company", level, list);
    }

    /// A full company as the campaign raises one: about 66 places (horse 48), so 60-70 men of the line and fewer of the
    /// better troops (Rules.TierWeight), give or take a few.
    static int FullCount(Company c, Random rng)
    {
        if (c.Role == "casters") return Rules.MaxMages;
        float w = Rules.Weight(c.Role, Troops.Get(c.Troop));
        return (int)MathF.Round((c.Role == "horse" ? 48 : 66) / w * (0.92f + 0.12f * rng.NextSingle()));
    }

    /// Split a big army into divisions under officers at posts (docs/archive/COMBAT_OVERHAUL.md 1.6, docs/archive/OFFICERS.md OF3): the
    /// horse rides the wings, the foot is cut into a left and a right battle on the front line, and the middle of the foot,
    /// the bows and the allies stay with the captain. Officers' skill comes from the army's quality (`OfficerSkill`).
    /// Armies under 240 men or 6 companies are left whole; an army that already has divisions is not touched.
    public static ArmySpec Divide(ArmySpec army)
    {
        if (army.Divisions is { Count: > 0 } || army.Companies.Count < 6 || army.Companies.Sum(c => c.Count) < 240) return army;
        return Split(army);
    }

    /// An army's officers' skill from its quality: the average tier of its companies and its level (2 for a band of
    /// levies, about 9 for a host of tier VI-VII troops).
    public static int OfficerSkill(ArmySpec army)
    {
        float tier = army.Companies.Count == 0 ? 1 : (float)army.Companies.Average(c => Troops.Get(c.Troop).Tier);
        return Math.Clamp((int)MathF.Round(tier * 1.1f + army.Level * 0.35f), 1, 9);
    }

    /// The most companies the captain leads himself; the rest serve under sergeants or wait in reserve.
    public const int CommandCap = 10;
    /// The most companies a sergeant leads.
    public const int DivisionCap = 8;
    /// How many Divide gives each sergeant: two short of the cap, so you can move companies about in deployment.
    public const int DivisionFill = 6;

    static ArmySpec Split(ArmySpec army)
    {
        var comps = army.Companies.ToList();
        var specs = new List<DivisionSpec>();
        var members = new List<List<int>>();
        int Make(string name, List<int> idx, string goal, string temper, string nature)
        {
            if (idx.Count == 0) return -1;
            int id = specs.Count;
            foreach (var i in idx) comps[i] = comps[i] with { Division = id };
            var lead = idx.OrderByDescending(i => Troops.Get(comps[i].Troop).Tier).ThenBy(i => i).First();
            specs.Add(new DivisionSpec(id, name, temper, OfficerSkill(army), goal, "", comps[lead].Id, new[] { nature }));
            members.Add(idx.ToList());
            return id;
        }
        var own = Enumerable.Range(0, comps.Count).Where(i => !comps[i].Allied).ToList();
        var horse = own.Where(i => RoleOf(comps[i]) == "horse").ToList();
        var foot = own.Where(i => RoleOf(comps[i]) is "infantry" or "spears").ToList();
        // The horse rides the wings: both when there is enough of it, else the right (docs/archive/OFFICERS.md OF3).
        if (horse.Count >= 2 && horse.Sum(i => comps[i].Count) >= 60)
        {
            var take = horse.Take(DivisionFill * 2).ToList();
            Make("Left horse", take.Where((_, k) => k % 2 == 1).ToList(), "LeftWing:Guard", "Steady", "Veteran");
            Make("Right horse", take.Where((_, k) => k % 2 == 0).ToList(), "RightWing:Guard", "Bold", "Hothead");
        }
        else if (horse.Sum(i => comps[i].Count) >= 30) Make("The horse", horse.Take(DivisionFill).ToList(), "RightWing:Guard", "Bold", "Hothead");
        int left = -1, right = -1;
        if (foot.Count >= 4)
        {
            int third = Math.Min(foot.Count / 3, DivisionFill);
            left = Make("Left battle", foot.Take(third).ToList(), "Front:Hold", "Steady", "Stubborn");
            right = Make("Right battle", foot.Skip(foot.Count - third).ToList(), "Front:Hold", "Steady", "Drillmaster");
        }
        // Past CommandCap companies the captain cannot lead them himself: spare foot joins the battle with most room,
        // then the bows get a sergeant of their own. What is still over the cap waits in reserve (Battle.Deploy).
        int Led() => own.Count(i => comps[i].Division < 0);
        foreach (var i in foot.Where(i => comps[i].Division < 0).ToList())
        {
            if (Led() <= CommandCap) break;
            var room = new[] { left, right }.Where(d => d >= 0 && members[d].Count < DivisionFill).OrderBy(d => members[d].Count).ToList();
            if (room.Count == 0) break;
            comps[i] = comps[i] with { Division = room[0] };
            members[room[0]].Add(i);
        }
        var bows = own.Where(i => comps[i].Division < 0 && RoleOf(comps[i]) == "archers").Take(Math.Min(DivisionFill, Led() - CommandCap)).ToList();
        if (bows.Count >= 2) Make("The bows", bows, "Skirmish:Loose", "Cautious", "Veteran");
        // Foot still over the cap waits behind the line under an officer, to plug it where it breaks.
        var spare = foot.Where(i => comps[i].Division < 0).Reverse().Take(Math.Min(DivisionFill, Led() - CommandCap)).ToList();
        if (spare.Count >= 2) Make("The reserve", spare, "Reserve:Wait", "Cautious", "Stubborn");
        return army with { Companies = comps, Divisions = specs.Count > 0 ? specs : null };
    }

    static ArmySpec Make(string name, int level, int[] tiers, bool enemy) =>
        new(name, level, Lines.Select((l, i) => new Company(l.ByTier[tiers[i] - 1], Count(l.Base, l.ByTier[tiers[i] - 1], enemy), l.Role)).ToList());

    /// A culture's mage at a tier (IV-VI, clamped; docs/archive/COMPANIONS_MAGIC.md E1); falls back to parent people then culture mage root.
    public static string MageTroop(string culture, int tier)
    {
        int t = Math.Clamp(tier, 4, 6);
        string people = Factions.PeopleOf(culture);
        return Troops.All.Where(u => u.Class == UnitClass.Caster && (u.Culture == culture || u.Culture == people) && u.Tier == t).Select(u => u.Id).FirstOrDefault()
            ?? Factions.MageRoot(culture);
    }

    /// The troop a line fields at a tier (1-7).
    public static string LineTroop(string role, int tier) => Lines.First(l => l.Role == role).ByTier[Math.Clamp(tier, 1, Troops.MaxTier) - 1];

    public static string RoleOf(Company c) => c.Role is { Length: > 0 } r ? r : Troops.Get(c.Troop).Has("raise") ? "casters" : Troops.Get(c.Troop).Class switch
    {
        UnitClass.Caster => "casters",
        UnitClass.Archer => "archers", UnitClass.Skirmisher => "spears", UnitClass.Cavalry => "horse", _ => "infantry",
    };
}
