using System.IO.Compression;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ironfield;

/// On-disk binary cache for a designed campaign map's static heightfield and baked World meshes.
/// Keyed on layout, season, treeScale, grid size, foliage count, and `DiskCache.Stamp` (the world JSON's bytes and this
/// build), so an edit to Data/world*.json or to the code invalidates it. `DiskCache.Prune` removes what that leaves behind.
/// Disabled when IRONFIELD_NO_CACHE=1.
sealed partial class World
{
    const uint CacheMagic = 0x49465743; // "IFWC"
    static Task? lastCacheWrite;
    internal static void FlushCacheWrites() { try { lastCacheWrite?.Wait(); } catch { } }
    const int CacheVersion = 2; // 2: arrays zlib-packed in chunks

    static bool CacheEnabled => Environment.GetEnvironmentVariable("IRONFIELD_NO_CACHE") != "1";

    static string MeshCachePath(string key, float treeScale, int n, int foliageCount)
        => Path.Combine(DiskCache.Dir(), $"world-v{CacheVersion}-{key}-{n}-{foliageCount}-{(int)MathF.Round(treeScale * 1000)}.bin");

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
            DiskCache.Used(path);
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
                Directory.CreateDirectory(DiskCache.Dir());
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
                DiskCache.Prune(path, key[(key.LastIndexOf('-') + 1)..]);
            }
            catch { }
        });
    }

    /// Arrays are packed in pieces of this many bytes, a core a piece, so unpacking a 4x map costs a fraction of a second.
    const int PackChunk = 4 << 20;

    internal static void WriteArray<T>(BinaryWriter bw, T[] data) where T : unmanaged
    {
        bw.Write(data.Length);
        long bytes = (long)data.Length * Marshal.SizeOf<T>();
        int chunks = (int)((bytes + PackChunk - 1) / PackChunk), batch = Environment.ProcessorCount;
        for (int first = 0; first < chunks; first += batch)
        {
            var raw = new byte[Math.Min(batch, chunks - first)][];
            for (int i = 0; i < raw.Length; i++)
            {
                long at = (long)(first + i) * PackChunk;
                raw[i] = MemoryMarshal.AsBytes(data.AsSpan()).Slice((int)at, (int)Math.Min(PackChunk, bytes - at)).ToArray();
            }
            var packed = new byte[raw.Length][];
            Parallel.For(0, raw.Length, i =>
            {
                var to = new MemoryStream();
                using (var z = new ZLibStream(to, CompressionLevel.Fastest)) z.Write(raw[i]);
                packed[i] = to.ToArray();
            });
            foreach (var p in packed) { bw.Write(p.Length); bw.Write(p); }
        }
    }

    internal static T[] ReadArray<T>(BinaryReader br) where T : unmanaged
    {
        int len = br.ReadInt32();
        var arr = new T[len];
        long bytes = (long)len * Marshal.SizeOf<T>();
        int chunks = (int)((bytes + PackChunk - 1) / PackChunk), batch = Environment.ProcessorCount;
        for (int first = 0; first < chunks; first += batch)
        {
            var packed = new byte[Math.Min(batch, chunks - first)][];
            for (int i = 0; i < packed.Length; i++)
            {
                int n = br.ReadInt32();
                packed[i] = br.ReadBytes(n);
                if (packed[i].Length != n) throw new EndOfStreamException();
            }
            var raw = new byte[packed.Length][];
            Parallel.For(0, packed.Length, i =>
            {
                raw[i] = new byte[Math.Min(PackChunk, bytes - (long)(first + i) * PackChunk)];
                using var z = new ZLibStream(new MemoryStream(packed[i]), CompressionMode.Decompress);
                z.ReadExactly(raw[i]);
            });
            for (int i = 0; i < raw.Length; i++) raw[i].CopyTo(MemoryMarshal.AsBytes(arr.AsSpan())[(int)((long)(first + i) * PackChunk)..]);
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
