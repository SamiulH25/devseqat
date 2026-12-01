using System.Text.Json;

namespace Ironfield;

/// The designs you kept, shared by every campaign: `banners.json` beside the settings. A damaged file is an empty book.
static class BannerBook
{
    static string FilePath => Path.Combine(Settings.Folder, "banners.json");
    static readonly JsonSerializerOptions Json = new() { IncludeFields = true };
    static List<BannerDesign>? all;

    public static List<BannerDesign> All
    {
        get
        {
            if (all != null) return all;
            try { if (File.Exists(FilePath)) all = JsonSerializer.Deserialize<List<BannerDesign>>(File.ReadAllText(FilePath), Json)?.Where(d => d != null).Take(24).Select(d => d.Clamped()).ToList(); }
            catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { }
            return all ??= new();
        }
    }

    public static void Write()
    {
        try { Directory.CreateDirectory(Settings.Folder); File.WriteAllText(FilePath, JsonSerializer.Serialize(All, Json)); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
