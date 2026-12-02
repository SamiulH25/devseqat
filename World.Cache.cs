using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ironfield;

/// On-disk binary cache for a designed campaign map's static heightfield and baked World meshes.
/// Keyed on layout, season, treeScale, grid size, foliage count, and a hash of the source world JSON,
/// so any edit to Data/world*.json or mesh format automatically invalidates it.
/// Disabled when IRONFIELD_NO_CACHE=1.
sealed partial class World
{
    const uint CacheMagic = 0x49465743; // "IFWC"
    static Task? lastCacheWrite;
    internal static void FlushCacheWrites() { try { lastCacheWrite?.Wait(); } catch { } }
    const int CacheVersion = 1;

    static bool CacheEnabled => Environment.GetEnvironmentVariable("IRONFIELD_NO_CACHE") != "1";

    internal static string CacheDir()
    {
        var saves = CampaignState.SaveDir;
        var parent = Path.GetDirectoryName(saves.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        return Path.Combine(string.IsNullOrEmpty(parent) ? saves : parent, "cache");
    }

    static string MeshCachePath(string key, float treeScale, int n, int foliageCount)
        => Path.Combine(CacheDir(), $"world-v{CacheVersion}-{key}-{n}-{foliageCount}-{(int)MathF.Round(treeScale * 1000)}.bin");

    bool TryLoadBakedCache(string key)
    {
        if (!CacheEnabled) return false;
        var path = MeshCachePath(key, treeScale, t.N, t.Foliage.Count);
        if (!File.Exists(path)) return false;
        try
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16);
            using var br = new BinaryReader(fs);
            if (br.ReadUInt32() != CacheMagic || br.ReadInt32() != CacheVersion) return false;
            if (br.ReadInt32() != t.N || br.ReadInt32() != t.Foliage.Count) return false;

            var terrainV = ReadArray<VertexPNCT>(br);
            var indices = ReadArray<int>(br);
            var foliageV = ReadArray<VertexPNCT>(br);
            var skyV = ReadArray<VertexPositionColor>(br);
            int miniSize = br.ReadInt32();
            var mini = ReadArray<Color>(br);
            int groundSize = br.ReadInt32();
            var ground = ReadArray<Color>(br);

            ReadBlocks(br, terrainBlocks);
            ReadBlocks(br, tiles);
            ReadBlocks(br, grassTiles);
            alwaysStart = br.ReadInt32();
            alwaysTris = br.ReadInt32();
            var ch = ReadArray<Vector3>(br);
            Chimneys.Clear();
            Chimneys.AddRange(ch);

            // Lay out streamed plant tile descriptors (fast, ~15 ms) so DrawPlants streams on demand as usual.
            LayPlants();
            baked = new Baked(terrainV, indices, foliageV, skyV, mini, miniSize, ground, groundSize);
            return true;
        }
        catch
        {
            return false;
        }
    }

    void SaveBakedCacheAsync(string key, Baked b)
    {
        if (!CacheEnabled) return;
        var path = MeshCachePath(key, treeScale, t.N, t.Foliage.Count);
        if (File.Exists(path)) return;
        // Snapshot immutable arrays + tile lists for background write so the main thread / loading screen never waits.
        var tBlocks = terrainBlocks.ToArray();
        var fTiles = tiles.ToArray();
        var gTiles = grassTiles.ToArray();
        var baseCh = Chimneys.Take(baseChimneys).ToArray();
        int aStart = alwaysStart, aTris = alwaysTris, n = t.N, fCount = t.Foliage.Count;
        lastCacheWrite = Task.Run(() =>
        {
            try
            {
                Directory.CreateDirectory(CacheDir());
                var tmp = path + "." + Environment.ProcessId + ".tmp";
                using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16))
                using (var bw = new BinaryWriter(fs))
                {
                    bw.Write(CacheMagic);
                    bw.Write(CacheVersion);
                    bw.Write(n);
                    bw.Write(fCount);
                    WriteArray(bw, b.Terrain);
                    WriteArray(bw, b.Indices);
                    WriteArray(bw, b.Foliage);
                    WriteArray(bw, b.Sky);
                    bw.Write(b.MinimapSize);
                    WriteArray(bw, b.Minimap);
                    bw.Write(b.GroundSize);
                    WriteArray(bw, b.Ground);
                    WriteBlocks(bw, tBlocks);
                    WriteBlocks(bw, fTiles);
                    WriteBlocks(bw, gTiles);
                    bw.Write(aStart);
                    bw.Write(aTris);
                    WriteArray(bw, baseCh);
                }
                File.Move(tmp, path, overwrite: true);
            }
            catch { }
        });
    }

    static void WriteArray<T>(BinaryWriter bw, T[] data) where T : unmanaged
    {
        bw.Write(data.Length);
        if (data.Length > 0) bw.Write(MemoryMarshal.AsBytes(data.AsSpan()));
    }

    static T[] ReadArray<T>(BinaryReader br) where T : unmanaged
    {
        int len = br.ReadInt32();
        var arr = new T[len];
        if (len > 0)
        {
            var bytes = MemoryMarshal.AsBytes(arr.AsSpan());
            int off = 0;
            while (off < bytes.Length)
            {
                int r = br.BaseStream.Read(bytes[off..]);
                if (r <= 0) throw new EndOfStreamException();
                off += r;
            }
        }
        return arr;
    }

    static void WriteBlocks(BinaryWriter bw, (int Start, int Tris, BoundingBox Box)[] list)
    {
        bw.Write(list.Length);
        for (int i = 0; i < list.Length; i++)
        {
            var (s, tr, box) = list[i];
            bw.Write(s); bw.Write(tr);
            bw.Write(box.Min.X); bw.Write(box.Min.Y); bw.Write(box.Min.Z);
            bw.Write(box.Max.X); bw.Write(box.Max.Y); bw.Write(box.Max.Z);
        }
    }

    static void ReadBlocks(BinaryReader br, List<(int Start, int Tris, BoundingBox Box)> list)
    {
        list.Clear();
        int len = br.ReadInt32();
        list.Capacity = Math.Max(list.Capacity, len);
        for (int i = 0; i < len; i++)
        {
            int s = br.ReadInt32(), tr = br.ReadInt32();
            var min = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
            var max = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
            list.Add((s, tr, new BoundingBox(min, max)));
        }
    }
}
