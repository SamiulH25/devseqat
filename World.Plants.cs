using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ironfield;

/// On a big map (docs/pre-demo/WORLD_SCALE.md WS4) the plants and rocks are not built at load: their items are laid into
/// tiles of their own, and a tile's mesh is built on a worker when the camera first sees it, sent to its own buffer, and
/// let go again when the buffers run past `PlantBudget` and it has not been seen for a while. The 4x draft has 41M
/// vertices of plants (1.5 GB); the drawn world (under `StreamFrom` items) is built at load as it always was.
/// Shots (`Ui.Instant`) build what they see at once. Drawing only.
sealed partial class World
{
    /// Foliage items past which a map's plants are streamed.
    public const int StreamFrom = 40000;
    const float PlantTileSize = 96;
    /// Vertices of plants kept on the GPU at once (about 290 MB), and sent up in one frame while playing (~9 MB cap
    /// avoids single-frame VBO upload stalls on Windows OpenGL).
    const int PlantBudget = 8_000_000, PlantUploadPerFrame = 250_000, PlantEvictPerFrame = 8;
    /// Tiles a worker builds in one go, nearest the camera first.
    const int PlantBatch = 48;
    static readonly ParallelOptions PlantParallel = new() { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) };

    sealed class PlantTile
    {
        public Foliage[] Items = Array.Empty<Foliage>();
        public BoundingBox Box;
        public VertexPNCT[]? Fresh;
        public VertexBuffer? Vb;
        public int Tris, Used;
        public bool Queued;
    }

    readonly List<PlantTile> plantTiles = new();
    readonly List<PlantTile> evictBuf = new();
    readonly List<(int Start, int End, BoundingBox Box)> plantChunks = new();
    const int PlantChunkSize = 16;
    Task? plantTask;
    int plantFrame, plantResident;
    internal Vector3 plantEye;
    /// Active map focus and prefetch radius for streamed plants (set by MapScreen so tiles build under the edge fog before panning in).
    public Vector2 PlantFocus;
    public float PlantPrefetchRadius;

    static bool Plant(FoliageKind k) => k is FoliageKind.Broadleaf or FoliageKind.Pine or FoliageKind.Bush or FoliageKind.Birch
        or FoliageKind.Shrub or FoliageKind.Tussock or FoliageKind.Heather or FoliageKind.Reed or FoliageKind.DeadTree
        or FoliageKind.Palm or FoliageKind.Flowers or FoliageKind.Marram or FoliageKind.Driftwood or FoliageKind.Rock;

    /// The foliage built at load. On a big map the plants are laid into streamed tiles instead and left out.
    IEnumerable<Foliage> LayPlants()
    {
        plantTiles.Clear();
        plantResident = 0;
        if (t.Foliage.Count < StreamFrom) return t.Foliage;
        foreach (var g in t.Foliage.Where(f => Plant(f.Kind))
                     .GroupBy(f => ((int)MathF.Floor(f.Pos.X / PlantTileSize), (int)MathF.Floor(f.Pos.Y / PlantTileSize))).OrderBy(g => g.Key))
        {
            var tile = new PlantTile { Items = g.ToArray() };
            // A box sure to hold what the items will build (the tallest tree is under 12 of its scale), before they are built.
            var min = new Vector3(float.MaxValue); var max = new Vector3(float.MinValue);
            foreach (var f in tile.Items)
            {
                float s = MathF.Max(1, f.Scale) * treeScale, y = t.Height(f.Pos);
                min = Vector3.Min(min, new Vector3(f.Pos.X - 3 * s, y - 1, f.Pos.Y - 3 * s));
                max = Vector3.Max(max, new Vector3(f.Pos.X + 3 * s, y + 12 * s, f.Pos.Y + 3 * s));
            }
            tile.Box = new BoundingBox(min - new Vector3(1.5f), max + new Vector3(1.5f));
            plantTiles.Add(tile);
        }
        return t.Foliage.Where(f => !Plant(f.Kind));
    }

    void BuildPlantTile(PlantTile tile)
    {
        var m = new Mesh();
        foreach (var f in tile.Items) Item(m, f);
        tile.Fresh = m.V.ToArray();
    }

    /// Send built tiles to the GPU (main thread), a frame's share at a time unless a shot waits.
    void FlushPlants(bool all)
    {
        if (plantTask is { IsCompleted: false }) return;
        int sent = 0;
        foreach (var tile in plantTiles)
        {
            if (tile.Fresh is not { } v || (!all && sent > PlantUploadPerFrame)) continue;
            tile.Vb?.Dispose();
            tile.Vb = v.Length > 0 ? new VertexBuffer(gd, VertexPNCT.Decl, v.Length, BufferUsage.WriteOnly) : null;
            if (v.Length > 0) tile.Vb!.SetData(v);
            tile.Tris = v.Length / 3;
            tile.Fresh = null;
            tile.Queued = false;
            tile.Used = plantFrame;
            sent += v.Length;
            plantResident += v.Length;
        }
        if (plantResident > PlantBudget) Evict();
    }

    /// Build coarse bounding chunks over contiguous plant tiles (spatial order) to reject 16 tiles at once.
    void BuildPlantChunks()
    {
        plantChunks.Clear();
        for (int i = 0; i < plantTiles.Count; i += PlantChunkSize)
        {
            int end = Math.Min(plantTiles.Count, i + PlantChunkSize);
            var box = plantTiles[i].Box;
            for (int j = i + 1; j < end; j++) box = BoundingBox.CreateMerged(box, plantTiles[j].Box);
            plantChunks.Add((i, end, box));
        }
    }

    /// Let go of the tiles seen longest ago until the plants are back under budget (capped per frame to avoid VBO dispose bursts).
    void Evict()
    {
        evictBuf.Clear();
        int staleCut = plantFrame - 60;
        for (int i = 0; i < plantTiles.Count; i++)
        {
            var x = plantTiles[i];
            if (x.Vb != null && x.Used < staleCut) evictBuf.Add(x);
        }
        if (evictBuf.Count == 0) return;
        evictBuf.Sort((a, b) => a.Used.CompareTo(b.Used));
        int dropped = 0;
        for (int i = 0; i < evictBuf.Count; i++)
        {
            if (plantResident <= PlantBudget * 3 / 4 || dropped >= PlantEvictPerFrame) break;
            var tile = evictBuf[i];
            plantResident -= tile.Tris * 3;
            tile.Vb!.Dispose();
            tile.Vb = null;
            tile.Tris = 0;
            dropped++;
        }
    }

    /// Draw the streamed tiles inside `view` and `cullDist2` (0 = unlimited) and ask for those not yet built.
    /// Shadow and depth-only passes only draw already-resident tiles without touching frame age, uploads or prefetch.
    (int Tris, int Calls, int Tiles) DrawPlants(BoundingFrustum view, bool shadow, bool depthOnly, float cullDist2)
    {
        int drawn = 0, calls = 0, seen = 0;
        if (plantTiles.Count == 0 || gd == null) return default;
        bool primary = !shadow && !depthOnly;
        if (primary)
        {
            plantFrame++;
            FlushPlants(Ui.Instant);
        }
        if (plantChunks.Count == 0 && plantTiles.Count > 0) BuildPlantChunks();
        List<PlantTile>? want = null;
        for (int ci = 0; ci < plantChunks.Count; ci++)
        {
            var (start, end, cbox) = plantChunks[ci];
            if (cullDist2 > 0 && BoxDistSq(cbox, plantEye) > cullDist2) continue;
            if (!view.Intersects(cbox)) continue;
            for (int ti = start; ti < end; ti++)
            {
                var tile = plantTiles[ti];
                if (cullDist2 > 0 && BoxDistSq(tile.Box, plantEye) > cullDist2) continue;
                if (!view.Intersects(tile.Box)) continue;
                if (tile.Vb == null)
                {
                    if (!tile.Queued && tile.Fresh == null && (primary || Ui.Instant)) (want ??= new()).Add(tile);
                    continue;
                }
                Send(tile);
            }
        }
        if (!primary && !Ui.Instant) return (drawn, calls, seen);
        var focusPt = PlantPrefetchRadius > 0 ? PlantFocus : new Vector2(plantEye.X, plantEye.Z);
        if (want == null)
        {
            // Idle prefetch: quietly build tiles in the fogged ring just outside the view so panning never reveals bare ground.
            // Stop prefetching once resident geometry reaches 75% of budget so prefetch never fights Evict() in a thrash loop.
            if (primary && !Ui.Instant && PlantPrefetchRadius > 0 && plantResident < PlantBudget * 3 / 4 && (plantTask == null || plantTask.IsCompleted))
            {
                float r2 = PlantPrefetchRadius * PlantPrefetchRadius;
                List<PlantTile>? pre = null;
                for (int i = 0; i < plantTiles.Count; i++)
                {
                    var tile = plantTiles[i];
                    if (tile.Vb != null || tile.Queued || tile.Fresh != null) continue;
                    if (cullDist2 > 0 && BoxDistSq(tile.Box, plantEye) > cullDist2) continue;
                    var mid = new Vector2((tile.Box.Min.X + tile.Box.Max.X) * 0.5f, (tile.Box.Min.Z + tile.Box.Max.Z) * 0.5f);
                    if (Vector2.DistanceSquared(focusPt, mid) <= r2) (pre ??= new()).Add(tile);
                }
                if (pre != null)
                {
                    var preBatch = pre.OrderBy(x => Vector2.DistanceSquared(focusPt, new Vector2((x.Box.Min.X + x.Box.Max.X) * 0.5f, (x.Box.Min.Z + x.Box.Max.Z) * 0.5f)))
                        .Take(PlantBatch / 2).ToList();
                    foreach (var tile in preBatch) tile.Queued = true;
                    plantTask = Task.Run(() => Parallel.ForEach(preBatch, PlantParallel, BuildPlantTile));
                }
            }
            return (drawn, calls, seen);
        }
        if (Ui.Instant)
        {
            // A shot: build what it sees here and now.
            try { plantTask?.Wait(); } catch (AggregateException) { }
            Parallel.ForEach(want, BuildPlantTile);
            FlushPlants(true);
            foreach (var tile in want) if (tile.Vb != null) Send(tile);
            return (drawn, calls, seen);
        }
        if (plantTask is { IsCompleted: false }) return (drawn, calls, seen);
        var batch = want.OrderBy(x => Vector2.DistanceSquared(focusPt, new Vector2((x.Box.Min.X + x.Box.Max.X) * 0.5f, (x.Box.Min.Z + x.Box.Max.Z) * 0.5f)))
            .Take(PlantBatch).ToList();
        foreach (var tile in batch) tile.Queued = true;
        plantTask = Task.Run(() => Parallel.ForEach(batch, PlantParallel, BuildPlantTile));
        return (drawn, calls, seen);

        void Send(PlantTile tile)
        {
            if (primary) tile.Used = plantFrame;
            if (tile.Tris == 0) return;
            gd.SetVertexBuffer(tile.Vb);
            for (int s = 0; s < tile.Tris; s += Chunk, calls++) gd.DrawPrimitives(PrimitiveType.TriangleList, s * 3, Math.Min(Chunk, tile.Tris - s));
            drawn += tile.Tris;
            seen++;
        }
    }

    /// Streamed plant tiles and their items (`--world-bench`).
    public (int Tiles, int Items) Streamed => (plantTiles.Count, plantTiles.Sum(x => x.Items.Length));
}
