using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ironfield;

/// What one weapon is and does (Data/weapons.json; docs/archive/WEAPON_PARTS.md). The rules ask this, never the weapon's name.
public sealed class WeaponDef
{
    public string Id = "", Kin = "";
    public Grip Grip = Grip.One;
    public AttackStyle Style = AttackStyle.None;
    public AttackStyle? StyleShield, StyleMounted;
    public string[]? Passives, MountedPassives;
    public bool PassivesUnshielded;
    public float Active;
    public string[] Tags = Array.Empty<string>();
    /// The parts it is made of, "id" or "id*1.1" (scaled in length and mass). Empty: drawn from its one old model.
    public string[] Recipe = Array.Empty<string>();
    /// A variant: the weapon it is a make of. It acts as that one does; its numbers and looks come from its own parts.
    public string Base = "";
    /// The peoples (troops.json cultures, subcultures included) whose men carry this in place of its base.
    public string[] People = Array.Empty<string>();
    /// A make that looks its own but keeps the plain damage, speed and reach (its pierce still differs).
    public bool Even;
    /// The recipe is only how it looks: it weighs and strikes as its base does (with no base, as a thing with no parts).
    public bool LooksOnly;
    /// The id sprites and the old models know it by.
    public string Art => Base != "" ? Base : Id;
    public bool Has(string tag) => Array.IndexOf(Tags, tag) >= 0;
}

/// One part of a weapon. The core (a grip or haft) is where the hand is; the rest stack on it.
public sealed class WeaponPart
{
    public string Id = "", Slot = "";
    /// Metres along the weapon, and kilograms.
    public float Length, Mass;
    /// Where its weight sits (0 its lower end, 1 its upper); a core's Hand, where the hand holds it.
    public float Com = 0.5f, Hand = 0.5f;
    /// A head: how far below the top of the haft it starts, metres.
    public float Seat;
    /// A striking part: damage factor, share of armour it pierces, and its blow kind if not the weapon's.
    public float Damage = 1, Pierce;
    public string Hits = "";
}

/// A recipe put together: each part, where its lower end lies from the hand, and its scale.
public readonly record struct PlacedPart(WeaponPart Part, float Y, float Scale, bool Down = false);

/// What a recipe's parts add up to.
public readonly record struct WeaponShape(float Tip, float Mass, float Inertia, float Damage, float Pierce, string Hits);

/// The weapon table, loaded once.
public static class Weapons
{
    public static readonly string[] KnownTags = { "crushes", "longblade", "shieldsword", "cleaves", "blunt", "severs", "thuds", "heavyslash", "takes_pavise", "longbow", "swung", "burns", "snares", "hooks", "knife", "paired", "powder" };
    static readonly WeaponDef none = new();
    sealed class FileDto { public List<WeaponDef> Weapons = new(); public List<WeaponPart> Parts = new(); }
    public static readonly string[] Slots = { "grip", "haft", "stock", "guard", "blade", "head", "limb", "string", "pommel", "butt" };
    static bool Core(string slot) => slot is "grip" or "haft" or "stock";
    static readonly Dictionary<string, WeaponPart> parts = new();
    static readonly List<WeaponDef> all = Load();
    static readonly Dictionary<string, WeaponDef> byId = all.ToDictionary(w => w.Id);

    public static IReadOnlyList<WeaponDef> All => all;
    /// An unknown id (no weapon, a creature's claws) is a plain one-handed thing with no style and no tags.
    public static WeaponDef Of(string id) => byId.GetValueOrDefault(id, none);

    /// The make a man of this people carries where his troop is written with the plain weapon.
    public static string For(string weapon, string culture) =>
        all.FirstOrDefault(w => w.Base == weapon && w.People.Any(p => culture == p || culture.StartsWith(p + "_")))?.Id ?? weapon;

    /// The recipe laid along the weapon from the hand: butt or pommel, grip, haft or stock, guard, blade or head. A bow's limb
    /// goes both ways from the grip, its string is centred on the hand.
    public static List<PlacedPart> Place(WeaponDef w)
    {
        var picked = w.Recipe.Select(r => r.Split('*')).Select(s => (P: parts[s[0]], S: s.Length > 1 ? float.Parse(s[1], System.Globalization.CultureInfo.InvariantCulture) : 1f)).ToList();
        var placed = new List<PlacedPart>();
        if (picked.Count == 0) return placed;
        var core = picked.First(p => Core(p.P.Slot));
        float bottom = -core.P.Length * core.S * core.P.Hand, top = bottom + core.P.Length * core.S, guard = 0;
        foreach (var (p, s) in picked.Where(p => p.P.Slot == "guard")) guard = p.Length * s;
        foreach (var (p, s) in picked)
        {
            placed.Add(new(p, p.Slot switch { "pommel" or "butt" => bottom - p.Length * s, "guard" or "limb" => top, "blade" => top + guard, "head" => top - p.Seat * s, "string" => -p.Length * s / 2, _ => bottom }, s));
            if (p.Slot == "limb") placed.Add(new(p, bottom, s, Down: true));
        }
        return placed;
    }

    /// Length, mass and inertia about the hand, and what the striking part does.
    public static WeaponShape Shape(WeaponDef w)
    {
        if (w.LooksOnly) return w.Base != "" ? Shape(Of(w.Base)) : new(0, 0, 0, 1, 0, "");
        float tip = 0, mass = 0, inertia = 0, damage = 1, pierce = 0;
        string hits = "";
        foreach (var (p, y, s, down) in Place(w))
        {
            float len = p.Length * s, m = p.Mass * s, d = y + (down ? -len : len) * p.Com;
            tip = MathF.Max(tip, down ? y : y + len);
            mass += m;
            inertia += m * (d * d + len * len / 12);
            if (p.Slot is "blade" or "head" or "limb") (damage, pierce, hits) = (p.Damage, p.Pierce, p.Hits);
        }
        return new(tip, mass, inertia, damage, pierce, hits);
    }

    static List<WeaponDef> Load()
    {
        string path = new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() }.Select(d => Path.Combine(d, "Data", "weapons.json")).FirstOrDefault(File.Exists)
            ?? throw new FileNotFoundException("weapon data not found", "Data/weapons.json");
        var opts = new JsonSerializerOptions { IncludeFields = true, PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, Converters = { new JsonStringEnumConverter() } };
        var file = JsonSerializer.Deserialize<FileDto>(File.ReadAllText(path), opts)!;
        var list = file.Weapons;
        foreach (var p in file.Parts) parts[p.Id] = p;
        var bad = list.SelectMany(w => w.Tags.Except(KnownTags).Select(t => $"{w.Id}: unknown tag {t}")).ToList();
        bad.AddRange(file.Parts.Where(p => !Slots.Contains(p.Slot) || p.Length <= 0 || p.Mass <= 0).Select(p => $"part {p.Id}: bad slot, length or mass"));
        foreach (var w in list)
        {
            bad.AddRange(w.Recipe.Where(r => !parts.ContainsKey(r.Split('*')[0])).Select(r => $"{w.Id}: unknown part {r}"));
            if (w.Recipe.Length > 0 && !w.Recipe.Any(r => parts.GetValueOrDefault(r.Split('*')[0]) is { } p && Core(p.Slot))) bad.Add($"{w.Id}: no grip or haft");
            if (w.Base == "") continue;
            var b = list.FirstOrDefault(x => x.Id == w.Base && x.Base == "");
            if (b == null || b.Recipe.Length == 0 || w.Recipe.Length == 0) { bad.Add($"{w.Id}: a variant needs a recipe and a base with one"); continue; }
            (w.Grip, w.Style, w.StyleShield, w.StyleMounted, w.Passives, w.MountedPassives, w.PassivesUnshielded, w.Active, w.Tags)
                = (b.Grip, b.Style, b.StyleShield, b.StyleMounted, b.Passives, b.MountedPassives, b.PassivesUnshielded, b.Active, b.Tags);
        }
        if (bad.Count > 0) throw new InvalidDataException("weapons.json: " + string.Join("; ", bad));
        return list;
    }
}
