using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ironfield;

/// What one weapon is and does (Data/weapons.json; docs/pre-demo/WEAPON_PARTS.md). The rules ask this, never the weapon's name.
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
    public bool Has(string tag) => Array.IndexOf(Tags, tag) >= 0;
}

/// The weapon table, loaded once.
public static class Weapons
{
    public static readonly string[] KnownTags = { "crushes", "longblade", "shieldsword", "cleaves", "blunt", "severs", "thuds", "heavyslash", "takes_pavise", "longbow", "swung" };
    static readonly WeaponDef none = new();
    sealed class FileDto { public List<WeaponDef> Weapons = new(); }
    static readonly List<WeaponDef> all = Load();
    static readonly Dictionary<string, WeaponDef> byId = all.ToDictionary(w => w.Id);

    public static IReadOnlyList<WeaponDef> All => all;
    /// An unknown id (no weapon, a creature's claws) is a plain one-handed thing with no style and no tags.
    public static WeaponDef Of(string id) => byId.GetValueOrDefault(id, none);

    static List<WeaponDef> Load()
    {
        string path = new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() }.Select(d => Path.Combine(d, "Data", "weapons.json")).FirstOrDefault(File.Exists)
            ?? throw new FileNotFoundException("weapon data not found", "Data/weapons.json");
        var opts = new JsonSerializerOptions { IncludeFields = true, PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, Converters = { new JsonStringEnumConverter() } };
        var list = JsonSerializer.Deserialize<FileDto>(File.ReadAllText(path), opts)!.Weapons;
        var bad = list.SelectMany(w => w.Tags.Except(KnownTags).Select(t => $"{w.Id}: unknown tag {t}")).ToList();
        if (bad.Count > 0) throw new InvalidDataException("weapons.json: " + string.Join("; ", bad));
        return list;
    }
}
