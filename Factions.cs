using System.Text.Json;

namespace Ironfield;

/// A culture (CAMPAIGN_OVERHAUL.md 4.1): what its villages raise, and the lines only its men may enter.
public sealed class CultureDef
{
    public string Id = "", Name = "", Root = "brevon_fyrd", Text = "";
    /// Per-culture noble castle roots and T2 mage initiate (docs/pre-demo/FACTION_TREES.md FT0); empty falls back to parent people.
    public string NobleFoot = "", NobleHorse = "", MageRoot = "";
    /// One line on what its towns look like (the town screen's flavour line).
    public string Flavour = "Thatch and mud lanes";
    /// Cultures whose troops this culture's lines may borrow and its men may train as (docs/archive/WORLD.md W3).
    public string[] Kin = { };
    /// Foreign troops its realm keeps on pay, so its lines may hold them (Skar has no bows of its own).
    public string[] Hires = { };
    /// Not in the world yet: a subculture from the world book (Data/world.json) whose troops are kept in the data but no
    /// realm, settlement or band fields until that world is brought into the game. Its trees need not reach tier VII yet.
    public bool Waiting;
}

/// How two realms stand when a new campaign opens: at war, or at peace with a truce for some days (Data/factions.json).
public sealed class RelationDef
{
    public string A = "", B = "";
    public bool War;
    public float TruceDays;
}

/// A realm as Data/factions.json describes it: its name, heraldry palette, culture and the troop each role fields per tier.
public sealed class FactionDef
{
    public string Name = "", Culture = "common";
    public int Palette;
    public Dictionary<string, string[]> Lines = new();
    /// Where the realm's land grows from on a new map ([x, z], each -1 to 1) and how much further it reaches (docs/archive/WORLD.md W1).
    public float[] Home = { 0, 0 };
    public float Reach;
    /// The realm's temper (docs/archive/WORLD.md W5), each a multiplier on the shared rule (1 = as before): how readily it goes to war
    /// and marches for the front, how full it keeps its garrisons, how readily its lords lay siege, how soon it takes terms.
    public float Aggression = 1, Garrison = 1, Siege = 1, Tribute = 1;
    /// Never declares war (Tarn): it hunts monsters and only answers those who attack it.
    public bool Peaceable;
    /// What its lords hunt first: "" (whatever is hostile in reach) or "monsters" (goblins, beasts and the dead before men).
    public string Hunts = "";
    /// How much it leans on sorcery (docs/archive/ARCANA.md AR5), 0-3: of its great lords, this many in four raise a circle (1 = as
    /// the other realms of old, roughly).
    public int Arcana = 1;
}

/// Realms and cultures, loaded once from Data/factions.json (copied next to the game).
public static class Factions
{
    public const string FileName = "Data/factions.json";
    public const string Common = "common";
    static List<FactionDef>? factions;
    static List<CultureDef>? cultures;
    static List<RelationDef>? relations;
    static Dictionary<string, CultureDef>? cultureById;
    static Dictionary<string, string>? peopleByCulture;
    static readonly object loadLock = new();

    sealed class FileDto
    {
        public List<CultureDef> Cultures = new();
        public List<FactionDef> Factions = new();
        public List<RelationDef> Relations = new();
    }

    public static IReadOnlyList<FactionDef> All { get { Load(); return factions!; } }
    public static IReadOnlyList<CultureDef> Cultures { get { Load(); return cultures!; } }
    public static IReadOnlyList<RelationDef> Relations { get { Load(); return relations!; } }
    /// A data realm's index by name (-1 = none).
    public static int IndexOf(string name) { Load(); return factions!.FindIndex(f => f.Name == name); }
    public static FactionDef Get(int faction)
    {
        Load();
        // A realm founded in play is known by its flag, not by its id: an old save's founded realm keeps its look when
        // factions.json gains realms at the same id (docs/archive/WORLD.md 6).
        if (bound != null && faction >= 0 && faction < bound.Count && bound[faction].Founded)
        {
            founded ??= new Dictionary<int, FactionDef>();
            if (!founded.TryGetValue(faction, out var d))
            {
                var st = bound[faction];
                founded[faction] = d = new FactionDef { Name = st.Name, Culture = st.Culture, Palette = st.Palette, Lines = factions[Math.Clamp(st.Template, 0, factions.Count - 1)].Lines };
            }
            return d;
        }
        return factions[Math.Clamp(faction, 0, factions.Count - 1)];
    }

    // Realms founded in play (F5) live in the save, not in factions.json: the running campaign binds its list here so
    // the static look-ups (lines, culture, heraldry) see them. Thread-local so headless lab workers can run in parallel.
    [ThreadStatic] static IReadOnlyList<FactionState>? bound;
    [ThreadStatic] static Dictionary<int, FactionDef>? founded;

    /// Make a campaign's realms the ones Get answers for (called when a campaign is built or a realm is founded).
    public static void Bind(IReadOnlyList<FactionState> states) { bound = states; founded?.Clear(); }
    public static CultureDef? Culture(string id) { Load(); return cultureById!.TryGetValue(id, out var c) ? c : null; }
    public static string CultureOf(int faction) => faction < 0 ? Common : Get(faction).Culture;

    /// The realm culture a people belongs to (docs/archive/WORLDMAP.md WM5): a culture a realm holds is its own; a subculture (no realm
    /// holds it) belongs to the first of its kin a realm holds (the Bayfolk to the Azure). A realm culture's kin are only the
    /// lines it may borrow (the League's include the Azure), never its people.
    public static string PeopleOf(string culture)
    {
        Load();
        return peopleByCulture!.TryGetValue(culture, out var people) ? people : culture;
    }

    /// May men of `culture` serve as troops of `troop`'s culture? Their own, common troops, and their kin's.
    public static bool Open(string culture, string troop) => troop == Common || troop == culture || (Culture(culture)?.Kin is { } kin && (kin.Contains(troop) || kin.Contains(PeopleOf(troop))));

    /// The T1 troop a culture's villages raise ("common" and unknown cultures raise levies).
    public static string Root(string culture) => Culture(culture)?.Root ?? "brevon_fyrd";

    /// The castle noble foot root for a culture (or its parent realm culture).
    public static string NobleFoot(string culture)
    {
        var c = Culture(culture);
        if (c != null && c.NobleFoot.Length > 0) return c.NobleFoot;
        var p = Culture(PeopleOf(culture));
        if (p != null && p.NobleFoot.Length > 0) return p.NobleFoot;
        return "tourney_squires";
    }

    /// The castle noble horse root for a culture (or its parent realm culture).
    public static string NobleHorse(string culture)
    {
        var c = Culture(culture);
        if (c != null && c.NobleHorse.Length > 0) return c.NobleHorse;
        var p = Culture(PeopleOf(culture));
        if (p != null && p.NobleHorse.Length > 0) return p.NobleHorse;
        return "tourney_squires";
    }

    /// The T2 mage initiate for a culture (or its parent realm culture).
    public static string MageRoot(string culture)
    {
        var c = Culture(culture);
        if (c != null && c.MageRoot.Length > 0) return c.MageRoot;
        var p = Culture(PeopleOf(culture));
        if (p != null && p.MageRoot.Length > 0) return p.MageRoot;
        return "vigil_novices";
    }

    /// The troop a realm's line fields at a tier (1-7).
    public static string Line(int faction, string role, int tier) =>
        Get(Math.Max(0, faction)).Lines.TryGetValue(role, out var l) ? l[Math.Clamp(tier, 1, Troops.MaxTier) - 1] : Get(Math.Max(0, faction)).Lines["infantry"][Math.Clamp(tier, 1, Troops.MaxTier) - 1];

    static string Path()
    {
        foreach (var dir in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
        {
            var p = System.IO.Path.Combine(dir, FileName);
            if (File.Exists(p)) return p;
        }
        throw new FileNotFoundException("faction data not found", FileName);
    }

    static void Load()
    {
        if (factions != null) return;
        lock (loadLock)
        {
            if (factions != null) return;
            var opts = new JsonSerializerOptions { IncludeFields = true, PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
            var file = JsonSerializer.Deserialize<FileDto>(File.ReadAllText(Path()), opts)!;
            var cById = new Dictionary<string, CultureDef>(file.Cultures.Count);
            foreach (var c in file.Cultures) cById.TryAdd(c.Id, c);
            var realmCultures = new HashSet<string>(file.Factions.Select(f => f.Culture));
            var pByC = new Dictionary<string, string>(file.Cultures.Count);
            foreach (var c in file.Cultures)
                pByC[c.Id] = realmCultures.Contains(c.Id) ? c.Id : c.Kin.FirstOrDefault(realmCultures.Contains) ?? c.Id;
            cultures = file.Cultures;
            relations = file.Relations;
            cultureById = cById;
            peopleByCulture = pByC;
            factions = file.Factions;
            var problems = Validate().ToList();
            if (problems.Count > 0) throw new InvalidDataException("factions.json: " + string.Join("; ", problems));
        }
    }

    static readonly string[] Roles = { "infantry", "archers", "spears", "horse" };

    /// Data checks: cultures and roots exist; every line has seven troops of the realm's culture (or common), each one an
    /// upgrade of the one before it.
    public static IEnumerable<string> Validate()
    {
        if (factions == null) Load();
        if (factions.Count < 3) yield return "the campaign needs three realms";
        foreach (var r in relations!)
            if (factions.All(f => f.Name != r.A) || factions.All(f => f.Name != r.B) || r.A == r.B) yield return $"relation {r.A} - {r.B}: unknown realm";
        foreach (var f in factions)
        {
            if (f.Home.Length != 2 || f.Home.Any(v => v is < -1 or > 1)) yield return $"{f.Name}: home must be [x, z] within -1..1";
            if (new[] { f.Aggression, f.Garrison, f.Siege, f.Tribute }.Any(v => v is < 0.3f or > 3)) yield return $"{f.Name}: temper values must be 0.3-3";
            if (f.Hunts is not ("" or "monsters")) yield return $"{f.Name}: hunts must be \"\" or \"monsters\"";
            if (f.Arcana is < 0 or > 3) yield return $"{f.Name}: arcana must be 0-3";
        }
        foreach (var c in cultures!)
        {
            if (!Troops.All.Any(t => t.Id == c.Root)) yield return $"culture {c.Id}: unknown root {c.Root}";
            foreach (var k in c.Kin) if (cultures.All(o => o.Id != k) || k == c.Id) yield return $"culture {c.Id}: unknown kin {k}";
            if (!Open(c.Id, Troops.Get(c.Root).Culture)) yield return $"culture {c.Id}: its root {c.Root} is not of its culture or kin";
            if (c.NobleFoot.Length > 0 && (!Troops.Has(c.NobleFoot) || !Troops.Get(c.NobleFoot).Noble)) yield return $"culture {c.Id}: invalid nobleFoot {c.NobleFoot}";
            if (c.NobleHorse.Length > 0 && (!Troops.Has(c.NobleHorse) || !Troops.Get(c.NobleHorse).Noble)) yield return $"culture {c.Id}: invalid nobleHorse {c.NobleHorse}";
            if (c.MageRoot.Length > 0 && (!Troops.Has(c.MageRoot) || Troops.Get(c.MageRoot).Class != UnitClass.Caster)) yield return $"culture {c.Id}: invalid mageRoot {c.MageRoot}";
            if (c.Waiting && factions.Any(f => f.Culture == c.Id)) yield return $"culture {c.Id}: a realm holds it, so it is no longer waiting";
        }
        foreach (var f in factions)
        {
            if (cultures.All(c => c.Id != f.Culture)) yield return $"{f.Name}: unknown culture {f.Culture}";
            foreach (var role in Roles)
            {
                if (!f.Lines.TryGetValue(role, out var line) || line.Length != Troops.MaxTier) { yield return $"{f.Name}: the {role} line needs six troops"; continue; }
                for (int i = 0; i < Troops.MaxTier; i++)
                {
                    if (!Troops.All.Any(t => t.Id == line[i])) { yield return $"{f.Name} {role}: unknown troop {line[i]}"; continue; }
                    var t = Troops.Get(line[i]);
                    if (!Open(f.Culture, t.Culture) && cultures.FirstOrDefault(c => c.Id == f.Culture)?.Hires.Contains(t.Id) != true) yield return $"{f.Name} {role}: {t.Id} is {t.Culture}, not {f.Culture} or its kin";
                    if (i > 0 && line[i] != line[i - 1] && !Troops.Get(line[i - 1]).UpgradesTo.Contains(line[i])) yield return $"{f.Name} {role}: {line[i - 1]} does not upgrade to {line[i]}";
                }
            }
        }
    }
}
