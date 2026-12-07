using System.Security.Cryptography;

namespace Ironfield;

/// Where the campaign map's baked files live (World.Cache.cs, Terrain's height grid) and what keeps them from piling up:
/// a map file has one live copy per map and season, and the folder is held under `Cap`.
static class DiskCache
{
    /// Room for a 4x map in all four seasons (about 140 MB a file, packed), and another most of the way, and the small files beside them.
    const long Cap = 1L << 30;

    public static string Dir()
    {
        var saves = CampaignState.SaveDir;
        var parent = Path.GetDirectoryName(saves.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        return Path.Combine(string.IsNullOrEmpty(parent) ? saves : parent, "cache");
    }

    /// What a baked file was made from: the data file's bytes (not its date: a checkout changes that) and this build of
    /// the game (a change to the code that bakes must not load what the old code baked).
    public static string Stamp(byte[] data) =>
        $"{Convert.ToHexString(SHA256.HashData(data), 0, 8)}{typeof(DiskCache).Assembly.ManifestModule.ModuleVersionId.ToString("N")[..8]}".ToLowerInvariant();

    /// Mark a file as just used, so the cap drops it last.
    public static void Used(string path) { try { File.SetLastWriteTimeUtc(path, DateTime.UtcNow); } catch { } }

    /// After writing `path`: drop the older copies of the same map (names equal up to `stamp`), writes that died halfway,
    /// and then the longest unused files until the folder is under `cap`.
    public static void Prune(string path, string stamp, long cap = Cap)
    {
        try
        {
            var name = Path.GetFileName(path);
            int at = name.IndexOf(stamp, StringComparison.Ordinal);
            var files = new DirectoryInfo(Path.GetDirectoryName(path)!).GetFiles().OrderByDescending(f => f.LastWriteTimeUtc).ToList();
            long kept = files.Where(f => f.Name == name).Sum(f => f.Length);
            foreach (var f in files)
            {
                if (f.Name == name) continue;
                bool drop;
                if (f.Extension == ".tmp") drop = DateTime.UtcNow - f.LastWriteTimeUtc > TimeSpan.FromHours(1); // else another game is writing it
                else if (f.Extension != ".bin") continue;
                else if (f.Name.StartsWith("world-v1-", StringComparison.Ordinal)) drop = true; // the unpacked files of before
                else if (at > 0 && f.Name.StartsWith(name[..at], StringComparison.Ordinal) && !f.Name.Contains(stamp)) drop = true;
                else drop = (kept += f.Length) > cap;
                if (drop) try { f.Delete(); } catch { }
            }
        }
        catch { } // a cache that cannot be tidied is still a cache
    }
}
