using System.Text.Json;

namespace Ironfield;

/// The ways a sea fight is won (docs/post-demo/NAVAL.md NV2).
public enum SeaWay { Board, Ram, Shoot, Burn, Lash, Outsail }

public sealed class HullDef
{
    public string Id = "", Name = "", People = "";
    public float Length, Beam, Deck, Oars, Sail, Turn, Draft, Hp, Ram;
    public int Crew, Hold, Pots, Engines;
    /// The height of the fighting castles over bow and stern above the waist (0: none).
    public float ForeCastle, AftCastle;
    public string[] Ways = Array.Empty<string>();
    public bool GoodAt(SeaWay w) => Array.IndexOf(Ways, w.ToString()) >= 0;
}

/// The hull registry, loaded once from Data/ships.json (as `Engines`).
public static class Hulls
{
    public const string FileName = "Data/ships.json";
    static Dictionary<string, HullDef>? all;

    public static IReadOnlyCollection<HullDef> All => Load().Values;
    public static HullDef Get(string id) => Load().TryGetValue(id, out var h) ? h : throw new KeyNotFoundException("no hull " + id);

    sealed class FileDto { public List<HullDef> Hulls = new(); }

    static Dictionary<string, HullDef> Load()
    {
        if (all != null) return all;
        string path = new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() }.Select(d => Path.Combine(d, FileName)).FirstOrDefault(File.Exists)
            ?? throw new FileNotFoundException("hull data not found", FileName);
        var opts = new JsonSerializerOptions
        {
            IncludeFields = true, PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true,
            UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow,
        };
        var loaded = JsonSerializer.Deserialize<FileDto>(File.ReadAllText(path), opts)!.Hulls.ToDictionary(h => h.Id);
        var problems = Validate(loaded.Values).ToList();
        if (problems.Count > 0) throw new InvalidDataException("ships.json: " + string.Join("; ", problems));
        return all = loaded;
    }

    static IEnumerable<string> Validate(IEnumerable<HullDef> hulls)
    {
        foreach (var h in hulls)
        {
            if (h.Length < 8 || h.Beam < 3 || h.Beam > h.Length || h.Deck <= 0) yield return h.Id + ": bad size";
            if (h.Hp <= 0 || h.Crew <= 0 || h.Hold <= 0 || h.Hold > 65) yield return h.Id + ": bad hp, crew or hold (1-65 men)";
            if (h.Oars <= 0 && h.Sail <= 0 || h.Turn <= 0 || h.Draft <= 0) yield return h.Id + ": cannot move";
            if (h.Ways.Length != 2 || h.Ways.Any(w => !Enum.TryParse<SeaWay>(w, out _))) yield return h.Id + ": needs two known ways";
        }
    }
}
