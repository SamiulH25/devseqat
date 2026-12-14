using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ironfield;

/// Position + normal + colour + uv: lit, vertex-coloured (optionally textured) world geometry.
public struct VertexPNCT : IVertexType
{
    public Vector3 Position, Normal;
    public Color Color;
    public Vector2 UV;

    public static readonly VertexDeclaration Decl = new(
        new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
        new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0),
        new VertexElement(24, VertexElementFormat.Color, VertexElementUsage.Color, 0),
        new VertexElement(28, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0));

    public VertexPNCT(Vector3 p, Vector3 n, Color c, Vector2 uv) { Position = p; Normal = n; Color = c; UV = uv; }
    readonly VertexDeclaration IVertexType.VertexDeclaration => Decl;
}

/// The 3D world around the 2D units: lit heightmap terrain, low-poly foliage meshes (trees, pines, bushes, rocks, grass tufts)
/// and a gradient sky dome. Everything is built once per battle into static vertex buffers.
sealed partial class World : IDisposable
{
    public const float MinimapRange = 110; // the minimap shows +-this many metres around the centre
    public const float FogStart = 110, FogEnd = 330;
    public static Color Horizon => Sky.Horizon;
    public static Color Zenith => Sky.Zenith;
    public static Vector3 SunDir => Sky.SunDir; // light travels this way
    const int Chunk = 60000; // primitives per draw call

    public Texture2D Minimap { get; private set; } = null!;
    /// The ground map (Act.GroundView, docs/archive/TERRAIN.md T6): each kind of ground in its own flat colour, height contours every
    /// 2 m, hedges, fences and houses. Same framing as the minimap.
    public Texture2D GroundMap { get; private set; } = null!;
    GraphicsDevice gd = null!;
    readonly Terrain t;
    VertexBuffer terrainVb = null!, skyVb = null!, foliageVb = null!;
    IndexBuffer terrainIb = null!;
    readonly int terrainTris, skyTris;
    /// Terrain cells per block side: the terrain's index buffer is laid out in blocks, each culled by its box.
    const int TerrainBlock = 32;
    readonly List<(int Start, int Tris, BoundingBox Box)> terrainBlocks = new();
    Texture2D detail = null!;
    BasicEffect terrainFx = null!, foliageFx = null!, skyFx = null!;
    /// The meshes and map images made by the headless constructor, held until `Upload` sends them to the GPU.
    Baked? baked;
    sealed record Baked(VertexPNCT[] Terrain, int[] Indices, VertexPNCT[] Foliage, VertexPositionColor[] Sky, Color[] Minimap, int MinimapSize, Color[] Ground, int GroundSize);
    static readonly SamplerState DetailSampler = new()
    {
        Filter = TextureFilter.LinearMipPoint, AddressU = TextureAddressMode.Wrap, AddressV = TextureAddressMode.Wrap,
    };

    /// Trees and bushes drawn at this share of their size: the campaign map shrinks them so towns stand out (docs/archive/VISUALS.md V4).
    readonly float treeScale;

    public World(GraphicsDevice gd, Terrain terrain, float treeScale = 1) : this(terrain, treeScale) => Upload(gd);

    /// The CPU half: every mesh and map image, with no GraphicsDevice, so it can run off the main thread (the campaign map's
    /// takes seconds; `MapScreen.Prepare` makes it behind the loading screen). Call `Upload` on the main thread before drawing.
    public World(Terrain terrain, float treeScale = 1, Func<int, PlaceState>? placeState = null)
    {
        t = terrain;
        this.treeScale = treeScale * terrain.ThingScale;
        mark = System.Diagnostics.Stopwatch.GetTimestamp();
        if (terrain.CacheKey is { } ck && TryLoadBakedCache(ck))
        {
            Mark("cache load", baked!.Terrain.Length + baked.Foliage.Length);
            BuildPlaces(placeState); Mark("places", markVerts + placeTiles.Sum(x => x.Tris * 3));
            terrainTris = baked.Indices.Length / 3;
            skyTris = baked.Sky.Length / 3;
        }
        else
        {
            GroundColor(Vector2.Zero); // builds the map's look-up grids once, before the parallel parts read them
            var (v, idx) = BuildTerrain(); Mark("terrain", v.Length);
            var sky = BuildSky();
            (Color[] Mini, int MiniSize) miniRes = default;
            (Color[] Ground, int GroundSize) groundRes = default;
            Parallel.Invoke(
                () => miniRes = BuildMinimap(),
                () => groundRes = BuildGroundMap());
            var (mini, miniSize) = miniRes; Mark("minimap", v.Length);
            var (ground, groundSize) = groundRes; Mark("ground map", v.Length);
            baked = new Baked(v, idx, BuildFoliage(), sky, mini, miniSize, ground, groundSize);
            BuildPlaces(placeState); Mark("places", markVerts + placeTiles.Sum(x => x.Tris * 3)); // the settlements (World.Places.cs)
            if (terrain.CacheKey is { } saveKey) SaveBakedCacheAsync(saveKey, baked);
            terrainTris = idx.Length / 3;
            skyTris = sky.Length / 3;
        }
    }

    /// A checksum of everything the CPU build made (meshes, images, culling tiles, chimneys), to show that a faster build
    /// makes the same world (`--world-bench`).
    public ulong Checksum()
    {
        var b = baked ?? throw new InvalidOperationException("only before Upload");
        ulong h = 1469598103934665603UL;
        void Bytes(ReadOnlySpan<byte> s) { foreach (var x in s) h = (h ^ x) * 1099511628211UL; }
        Bytes(System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.Terrain.AsSpan()));
        Bytes(System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.Indices.AsSpan()));
        Bytes(System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.Foliage.AsSpan()));
        Bytes(System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.Sky.AsSpan()));
        Bytes(System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.Minimap.AsSpan()));
        Bytes(System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.Ground.AsSpan()));
        foreach (var (start, tris, box) in tiles.Concat(grassTiles)) { Bytes(BitConverter.GetBytes(start)); Bytes(BitConverter.GetBytes(tris)); Bytes(BitConverter.GetBytes(box.Min.X + box.Max.Y)); }
        foreach (var c in Chimneys) Bytes(BitConverter.GetBytes(c.X + c.Y * 3 + c.Z * 7));
        foreach (var tile in placeTiles) if (tile.Fresh is { } pv) Bytes(System.Runtime.InteropServices.MemoryMarshal.AsBytes(pv.AsSpan()));
        Bytes(BitConverter.GetBytes(alwaysStart)); Bytes(BitConverter.GetBytes(alwaysTris));
        return h;
    }

    /// The size of what the build made: culled tiles, their vertices, the always-drawn vertices (water, skirt), buffer bytes.
    public (int Tiles, int TileVerts, int AlwaysVerts, long Bytes) Size()
    {
        var b = baked ?? throw new InvalidOperationException("only before Upload");
        int placeVerts = placeTiles.Sum(x => x.Tris * 3);
        int tileVerts = tiles.Sum(x => x.Tris * 3) + grassTiles.Sum(x => x.Tris * 3) + placeVerts;
        long bytes = (b.Terrain.Length + b.Foliage.Length + placeVerts) * 36L + b.Indices.Length * 4L + b.Sky.Length * 16L;
        return (tiles.Count + grassTiles.Count + placeTiles.Count + plantTiles.Count, tileVerts, alwaysTris * 3, bytes);
    }

    /// How long each part of the CPU build took and the vertices it made (`--world-bench`).
    public readonly List<(string Stage, double Ms, int Verts)> BuildTimes = new();
    long mark;
    int markVerts;
    void Mark(string stage, int verts)
    {
        long now = System.Diagnostics.Stopwatch.GetTimestamp();
        BuildTimes.Add((stage, System.Diagnostics.Stopwatch.GetElapsedTime(mark, now).TotalMilliseconds, verts - markVerts));
        mark = now;
        markVerts = verts;
    }

    /// Time spent in `Upload` sending meshes and textures to the GPU (ms).
    public double UploadMs { get; private set; }

    /// The GPU half: send the baked meshes and images to the device (main thread only).
    public void Upload(GraphicsDevice gd)
    {
        long upMark = System.Diagnostics.Stopwatch.GetTimestamp();
        var b = baked ?? throw new InvalidOperationException("the world is already on the GPU");
        baked = null;
        this.gd = gd;
        terrainVb = new VertexBuffer(gd, VertexPNCT.Decl, b.Terrain.Length, BufferUsage.WriteOnly);
        terrainVb.SetData(b.Terrain);
        // A big map needs 32-bit indices (the campaign map has far more than 65536 vertices).
        bool wide = b.Terrain.Length > ushort.MaxValue;
        terrainIb = new IndexBuffer(gd, wide ? IndexElementSize.ThirtyTwoBits : IndexElementSize.SixteenBits, b.Indices.Length, BufferUsage.WriteOnly);
        if (wide) terrainIb.SetData(b.Indices);
        else terrainIb.SetData(b.Indices.Select(i => (ushort)i).ToArray());
        foliageVb = FoliageBuffer(b.Foliage);
        FlushPlaces();
        skyVb = new VertexBuffer(gd, VertexPositionColor.VertexDeclaration, b.Sky.Length, BufferUsage.WriteOnly);
        skyVb.SetData(b.Sky);
        Minimap = Image(b.Minimap, b.MinimapSize);
        GroundMap = Image(b.Ground, b.GroundSize);
        detail = t.Grass ? BuildDetail() : BuildMaterials(); // the campaign map (no grass) gets its ground materials

        terrainFx = Lit(new BasicEffect(gd) { TextureEnabled = true, Texture = detail });
        foliageFx = Lit(new BasicEffect(gd));
        skyFx = new BasicEffect(gd) { VertexColorEnabled = true };
        BuildCoarseBounds();
        UploadMs = System.Diagnostics.Stopwatch.GetElapsedTime(upMark).TotalMilliseconds;
    }

    Texture2D Image(Color[] data, int size)
    {
        var tex = new Texture2D(gd, size, size);
        tex.SetData(data);
        return tex;
    }

    VertexBuffer FoliageBuffer(VertexPNCT[] v)
    {
        var vb = new VertexBuffer(gd, VertexPNCT.Decl, Math.Max(3, v.Length), BufferUsage.WriteOnly);
        if (v.Length > 0) vb.SetData(v);
        return vb;
    }

    /// Build the foliage meshes again (after the gate of a besieged town breaks).
    public void RebuildFoliage()
    {
        try { plantTask?.Wait(); } catch (AggregateException) { }
        foreach (var tile in plantTiles) tile.Vb?.Dispose();
        foliageVb.Dispose();
        foliageVb = FoliageBuffer(BuildFoliage());
        BuildCoarseBounds();
    }

    BasicEffect Lit(BasicEffect fx)
    {
        fx.VertexColorEnabled = true;
        fx.LightingEnabled = true;
        fx.AmbientLightColor = Sky.SkyColor * 1.1f;
        fx.DirectionalLight0.Enabled = true;
        fx.DirectionalLight0.Direction = SunDir;
        fx.DirectionalLight0.DiffuseColor = Sky.SunColor * 0.8f;
        fx.DirectionalLight0.SpecularColor = Vector3.Zero;
        fx.DirectionalLight1.Enabled = fx.DirectionalLight2.Enabled = false;
        fx.SpecularPower = 1;
        fx.FogEnabled = true;
        fx.FogColor = Horizon.ToVector3();
        fx.FogStart = FogStart;
        fx.FogEnd = FogEnd;
        return fx;
    }

    public void Draw(Matrix view, Matrix proj, Vector3 camPos)
    {
        gd.RasterizerState = RasterizerState.CullNone;
        gd.BlendState = BlendState.Opaque;

        gd.DepthStencilState = DepthStencilState.None;
        skyFx.World = Matrix.CreateTranslation(camPos);
        skyFx.View = view; skyFx.Projection = proj;
        skyFx.CurrentTechnique.Passes[0].Apply();
        gd.SetVertexBuffer(skyVb);
        gd.DrawPrimitives(PrimitiveType.TriangleList, 0, skyTris);

        gd.DepthStencilState = DepthStencilState.Default;
        gd.SamplerStates[0] = DetailSampler;
        terrainFx.View = view; terrainFx.Projection = proj;
        terrainFx.CurrentTechnique.Passes[0].Apply();
        plantEye = camPos;
        drawFrustum.Matrix = view * proj;
        float cull2 = FogCullDist > 0 ? FogCullDist * FogCullDist : 0f;
        DrawTerrain(drawFrustum, 0f);

        foliageFx.View = view; foliageFx.Projection = proj;
        foliageFx.CurrentTechnique.Passes[0].Apply();
        DrawFoliage(drawFrustum, false, false, cull2);
        DrawPlaces(drawFrustum, cull2, false);
    }

    /// Fog distances for the fixed-function path (the campaign map sees much further than a battle).
    public void SetFog(float start, float end)
    {
        terrainFx.FogStart = foliageFx.FogStart = start;
        terrainFx.FogEnd = foliageFx.FogEnd = end;
    }

    /// Shaded path: sky shader, then lit and shadowed terrain and foliage (see Shaders/world.glsl, sky.glsl).
    public void DrawShaded(Shading sh, Matrix view, Matrix proj, Vector3 camPos, float time, bool shadows)
    {
        gd.RasterizerState = RasterizerState.CullNone;
        gd.BlendState = BlendState.Opaque;

        gd.DepthStencilState = DepthStencilState.None;
        var sky = sh.Sky.Parameters;
        sky["ViewProj"].SetValue(Matrix.CreateTranslation(camPos) * view * proj);
        sky["SunDir"].SetValue(SunDir);
        sky["SunColor"].SetValue(Shading.SunColor);
        sky["Horizon"].SetValue(Horizon.ToVector3());
        sky["Zenith"].SetValue(Zenith.ToVector3());
        sky["Time"].SetValue(time);
        sky["Swirl"]?.SetValue(Sky.Swirl);
        sky["Moon"]?.SetValue(Sky.NightHue / 0.8f);
        sh.Sky.CurrentTechnique.Passes[0].Apply();
        gd.SetVertexBuffer(skyVb);
        gd.DrawPrimitives(PrimitiveType.TriangleList, 0, skyTris);

        sh.AimGlare(view, proj);

        gd.DepthStencilState = DepthStencilState.Default;
        var fx = sh.World;
        sh.Setup(fx, view * proj, camPos, time, shadows, 0.15f + sh.ShadowTexelMetres);
        fx.Parameters["Detail"].SetValue(detail);
        plantEye = camPos;
        drawFrustum.Matrix = view * proj;
        DrawGeometry(fx, "Terrain", "Foliage", drawFrustum, false, false, 0f);
    }

    /// Write world terrain & foliage depth into the current target without touching color (used to occlude low-res units).
    /// Uses dedicated depth-only shaders (skipping lighting, textures, water and fog) and optional `maxDist` culling.
    public void DrawDepthOnly(Shading sh, Matrix view, Matrix proj, Vector3 camPos, float time, float maxDist = 0f)
    {
        gd.RasterizerState = RasterizerState.CullNone;
        gd.BlendState = Shading.DepthOnlyBlend;
        gd.DepthStencilState = DepthStencilState.Default;
        var fx = sh.World;
        sh.Setup(fx, view * proj, camPos, time, false, 0.25f);
        fx.Parameters["Detail"].SetValue(detail);
        plantEye = camPos;
        drawFrustum.Matrix = view * proj;
        DrawGeometry(fx, "TerrainDepth", "FoliageDepth", drawFrustum, false, true, maxDist);
    }

    /// Terrain and foliage into the sun's shadow map (hills and trees cast shadows).
    public void DrawShadowCasters(Shading sh, float time)
    {
        var fx = sh.World;
        sh.Setup(fx, Matrix.Identity, sh.LightEye, time, false, 0);
        fx.Parameters["ShadowMap"].SetValue((Texture2D?)null);
        fx.Parameters["Detail"].SetValue(detail);
        drawFrustum.Matrix = sh.LightViewProj;
        DrawGeometry(fx, "TerrainShadow", "FoliageShadow", drawFrustum, true, false, 0f);
    }

    /// Distance from camera past which fogged foliage, plants and settlements are culled (0 = off; terrain keeps horizon).
    public float FogCullDist;

    /// Exact squared distance from point `p` to the closest point on axis-aligned box `b` (0 when inside).
    public static float BoxDistSq(in BoundingBox b, in Vector3 p)
    {
        float dx = p.X < b.Min.X ? b.Min.X - p.X : p.X > b.Max.X ? p.X - b.Max.X : 0f;
        float dy = p.Y < b.Min.Y ? b.Min.Y - p.Y : p.Y > b.Max.Y ? p.Y - b.Max.Y : 0f;
        float dz = p.Z < b.Min.Z ? b.Min.Z - p.Z : p.Z > b.Max.Z ? p.Z - b.Max.Z : 0f;
        return dx * dx + dy * dy + dz * dz;
    }

    void DrawGeometry(Effect fx, string terrain, string foliage, BoundingFrustum view, bool shadow, bool depthOnly, float maxDist)
    {
        float terrainCull2 = depthOnly && maxDist > 0 ? maxDist * maxDist : 0f;
        float dist = maxDist > 0
            ? (FogCullDist > 0 ? MathF.Min(maxDist, FogCullDist) : maxDist)
            : (shadow && FogCullDist > 0 ? FogCullDist + 60f : FogCullDist);
        float cull2 = dist > 0 ? dist * dist : 0f;
        fx.CurrentTechnique = fx.Techniques[terrain];
        fx.CurrentTechnique.Passes[0].Apply();
        DrawTerrain(view, terrainCull2);
        fx.CurrentTechnique = fx.Techniques[foliage];
        fx.CurrentTechnique.Passes[0].Apply();
        DrawFoliage(view, shadow, depthOnly, cull2);
        DrawPlaces(view, cull2, depthOnly);
        if (ExtraTris > 0)
        {
            int verts = ExtraTris * 3;
            if (extraDirty || extraVb == null || extraVb.IsDisposed || extraVb.VertexCount < verts)
            {
                int slot = extraVbIdx++ % ExtraRing;
                var vb = extraVbs[slot];
                if (vb == null || vb.IsDisposed || vb.VertexCount < verts)
                {
                    vb?.Dispose();
                    int cap = 4096;
                    while (cap < verts) cap *= 2;
                    extraVbs[slot] = vb = new DynamicVertexBuffer(gd, VertexPNCT.Decl, cap, BufferUsage.WriteOnly);
                }
                vb.SetData(Extra, 0, verts, SetDataOptions.Discard);
                extraVb = vb;
                extraDirty = false;
            }
            gd.SetVertexBuffer(extraVb);
            for (int s = 0; s < ExtraTris; s += Chunk)
                gd.DrawPrimitives(PrimitiveType.TriangleList, s * 3, Math.Min(Chunk, ExtraTris - s));
        }
    }

    /// Moving things lit like the foliage (the map's birds and beasts, MapLife.cs): rebuilt by their owner each frame,
    /// drawn in the shaded passes only (Low quality has none).
    public VertexPNCT[] Extra = Array.Empty<VertexPNCT>();
    public int ExtraTris;
    const int ExtraRing = 4;
    readonly DynamicVertexBuffer?[] extraVbs = new DynamicVertexBuffer?[ExtraRing];
    int extraVbIdx;
    DynamicVertexBuffer? extraVb;
    bool extraDirty;
    readonly BoundingFrustum drawFrustum = new(Matrix.Identity);

    public void SetExtra(VertexPNCT[] v, int tris) { Extra = v; ExtraTris = tris; extraDirty = true; }

    public void Dispose()
    {
        terrainVb?.Dispose(); terrainIb?.Dispose(); foliageVb?.Dispose(); skyVb?.Dispose();
        for (int i = 0; i < ExtraRing; i++) { extraVbs[i]?.Dispose(); extraVbs[i] = null; }
        extraVb = null;
        try { plantTask?.Wait(); } catch (AggregateException) { }
        foreach (var tile in plantTiles) tile.Vb?.Dispose();
        try { placeTask?.Wait(); } catch (AggregateException) { }
        foreach (var tile in placeTiles) tile.Vb?.Dispose();
        detail?.Dispose(); Minimap?.Dispose(); GroundMap?.Dispose();
        terrainFx?.Dispose(); foliageFx?.Dispose(); skyFx?.Dispose();
    }

    // ---------- terrain ----------

    static float Smooth(float a, float b, float x)
    {
        float k = Math.Clamp((x - a) / (b - a), 0, 1);
        return k * k * (3 - 2 * k);
    }

    /// Ground colour: meadow greens, drier on high ground, dirt on steep slopes and the road.
    public Vector3 GroundColor(Vector2 p) => GroundColorAt(p, t.BaseHeight(p), t.Gradient(p).Length());

    Vector3 GroundColorAt(Vector2 p, float baseH, float gradLen)
    {
        int s = t.Seed;
        float n = Terrain.Noise(p.X * 0.045f, p.Y * 0.045f, s + 7), n2 = Terrain.Noise(p.X * 0.19f, p.Y * 0.19f, s + 8);
        var c = Vector3.Lerp(new Vector3(0.36f, 0.52f, 0.24f), new Vector3(0.47f, 0.6f, 0.28f), 0.5f + 0.5f * n);
        c = Vector3.Lerp(c, new Vector3(0.58f, 0.6f, 0.34f), Smooth(4, 12, baseH) * 0.6f);       // dry hilltops
        c = Vector3.Lerp(c, new Vector3(0.48f, 0.42f, 0.32f), Smooth(0.35f, 0.7f, gradLen));     // bare slopes
        c = t.Params.Look switch // the drawn world's grounds (WM3)
        {
            GroundLook.Moss => Vector3.Lerp(c, new Vector3(0.17f, 0.25f, 0.2f) * (0.9f + 0.2f * n2), 0.88f), // dark blue-green moss (the light is warm: inputs run cool)
            GroundLook.Moor => Vector3.Lerp(Vector3.Lerp(c, new Vector3(0.42f, 0.37f, 0.3f), 0.78f), new Vector3(0.44f, 0.29f, 0.4f), 0.65f * Smooth(0.15f, 0.4f, 0.7f * n2 + 0.5f * n)), // brown moor, heather in drifts
            GroundLook.Frost => Vector3.Lerp(Vector3.Lerp(c, new Vector3(0.4f, 0.45f, 0.48f), 0.95f), new Vector3(0.82f, 0.88f, 1.0f),
                Smooth(0.15f, 0.7f, 0.5f * Terrain.Noise(p.X * 0.055f, p.Y * 0.055f, s + 9) + 0.5f * n)), // lichen grey, old snow lying in broad soft drifts
            GroundLook.Sand => Vector3.Lerp(c, new Vector3(0.72f, 0.63f, 0.47f) * (0.94f + 0.08f * n), 0.85f),
            GroundLook.Dry => Vector3.Lerp(c, new Vector3(0.62f, 0.56f, 0.38f), 0.7f),
            _ => c,
        };
        if (t.RoadLines.Count == 0 && t.Wall == null) // a battlefield: bare breaks and lit crests, so its shape reads from above
        {
            c = Vector3.Lerp(c, new Vector3(0.5f, 0.42f, 0.3f), 0.65f * Smooth(0.2f, 0.42f, gradLen + 0.05f * n2));
            c *= 0.9f + 0.22f * Smooth(-5, 9, baseH);
        }
        if (t.Form == Landform.Dunes && t.Params.Look == GroundLook.Green) c = Vector3.Lerp(c, new Vector3(0.7f, 0.63f, 0.45f), 0.8f * Smooth(0.5f, 2.5f, baseH + n)); // sandy crests
        float rd = t.RoadDist(p);
        if (t.RoadLines.Count > 0) c = Vector3.Lerp(c, new Vector3(0.5f, 0.47f, 0.33f), 0.45f * (1 - Smooth(2.6f, 6f + n2, rd))); // worn verges (the road itself is a ribbon)
        else c = Vector3.Lerp(c, new Vector3(0.56f, 0.47f, 0.34f), 1 - Smooth(1.8f, 3.4f + n2 * 0.6f, rd));   // road
        var gk = t.GroundAt(p);
        if (gk != GroundKind.Grass)
        {
            c = gk switch // the ground layer (TerrainGround.cs): you can see where a wood or a bog starts
            {
                GroundKind.Mud => Vector3.Lerp(c, new Vector3(0.34f, 0.29f, 0.2f), 0.7f + 0.1f * n),
                GroundKind.Stony => Vector3.Lerp(c, new Vector3(0.52f, 0.5f, 0.45f), 0.55f + 0.15f * n2),
                GroundKind.Scrub => Vector3.Lerp(c, new Vector3(0.33f, 0.37f, 0.19f), 0.5f),
                GroundKind.Wood => Vector3.Lerp(c, new Vector3(0.28f, 0.34f, 0.18f), 0.45f),
                GroundKind.DenseWood => Vector3.Lerp(c, new Vector3(0.2f, 0.26f, 0.14f), 0.65f),
                GroundKind.Sand => Vector3.Lerp(c, new Vector3(0.72f, 0.64f, 0.45f), 0.7f),
                GroundKind.Crops => Vector3.Lerp(c, new Vector3(0.64f, 0.57f, 0.3f), 0.7f),
                GroundKind.Street => Vector3.Lerp(c, new Vector3(0.5f, 0.45f, 0.38f), 0.7f),
                GroundKind.Bridge => new Vector3(0.45f, 0.33f, 0.21f), // the deck, as the minimap shows it
                _ => c,
            };
            if (t.Params.Look == GroundLook.Sand && gk == GroundKind.Stony) c = Vector3.Lerp(c, new Vector3(0.64f, 0.58f, 0.47f), 0.6f); // pale hard pans, not dark blotches
        }
        c = CountryColour(c, p, n);
        if (t.Tint != null) c = t.Tint(p, c);
        if (t.Wall is { } fort) // a besieged place (World.FortressTown.cs): packed earth within, paved streets, its ditch, the trodden ground before it
        {
            if (fort.InsideOuter(p))
            {
                c = Vector3.Lerp(c, new Vector3(0.82f, 0.56f, 0.43f), 0.86f + 0.12f * n2);
                c = Vector3.Lerp(c, new Vector3(0.6f, 0.53f, 0.47f), 0.9f * StreetAt(fort, p));
            }
            else
            {
                if (fort.InDitch(p)) c = Vector3.Lerp(c, new Vector3(0.36f, 0.24f, 0.15f), 0.95f);
                else c = Vector3.Lerp(c, new Vector3(0.74f, 0.5f, 0.35f), 0.95f * Smooth(40, 6, Fortress.PolyDist(fort.OuterRing, p)) * (0.75f + 0.5f * n2));
            }
        }
        float wet = t.WaterDepth(p);
        if (wet > 0) c = Vector3.Lerp(c, new Vector3(0.24f, 0.38f, 0.46f), wet > 0.5f ? 0.9f : 0.6f); // the minimap shows water
        return c * (1 + n2 * 0.05f);
    }

    (VertexPNCT[], int[]) BuildTerrain()
    {
        int n = t.N;
        var v = new VertexPNCT[n * n];
        Parallel.For(0, n, z => // rows are independent: each core takes some
        {
            for (int x = 0; x < n; x++)
            {
                var p = new Vector2(-t.Half + x * t.Step, -t.Half + z * t.Step);
                float hl = t.GridHeight(Math.Max(0, x - 1), z), hr = t.GridHeight(Math.Min(n - 1, x + 1), z);
                float hd = t.GridHeight(x, Math.Max(0, z - 1)), hu = t.GridHeight(x, Math.Min(n - 1, z + 1));
                var normal = Vector3.Normalize(new Vector3(hl - hr, 2 * t.Step, hd - hu));
                float gx = (hr - hl) / (2 * t.Step), gz = (hu - hd) / (2 * t.Step);
                var col = new Color(t.Wall == null ? GroundColorAt(p, t.GridHeight(x, z), MathF.Sqrt(gx * gx + gz * gz)) : GroundColor(p));
                if (!t.Grass) col.A = (byte)(255 * (1 - 0.6f * Cavity(x, z))); // the map's shade in hollows (World.Materials.cs)
                // The map marks ground that keeps its own colour (sand, frost: Terrain.Own) as UV x = 1000 + the amount; plain p / 4 never reaches it.
                var uv = !t.Grass && t.Own?.Invoke(p) is > 0 and var own ? new Vector2(1000 + own, p.Y / 4) : p / 4;
                v[z * n + x] = new VertexPNCT(new Vector3(p.X, t.GridHeight(x, z), p.Y), normal, col, uv);
            }
        });
        // Indices laid out block by block, each block with its box, so only the blocks in view are drawn (built in parallel).
        var idx = new int[(n - 1) * (n - 1) * 6];
        int bxCount = (n - 1 + TerrainBlock - 1) / TerrainBlock;
        int bzCount = (n - 1 + TerrainBlock - 1) / TerrainBlock;
        var blockList = new (int Start, int Tris, BoundingBox Box)[bxCount * bzCount];
        var blockStarts = new int[bxCount * bzCount];
        int off = 0;
        for (int bzi = 0; bzi < bzCount; bzi++)
        {
            int bz = bzi * TerrainBlock, h = Math.Min(n - 1, bz + TerrainBlock) - bz;
            for (int bxi = 0; bxi < bxCount; bxi++)
            {
                int bx = bxi * TerrainBlock, w = Math.Min(n - 1, bx + TerrainBlock) - bx;
                blockStarts[bzi * bxCount + bxi] = off;
                off += w * h * 6;
            }
        }
        Parallel.For(0, bzCount, bzi =>
        {
            int bz = bzi * TerrainBlock, zEnd = Math.Min(n - 1, bz + TerrainBlock);
            for (int bxi = 0; bxi < bxCount; bxi++)
            {
                int bx = bxi * TerrainBlock, xEnd = Math.Min(n - 1, bx + TerrainBlock);
                int bi = bzi * bxCount + bxi;
                int start = blockStarts[bi], k = start;
                var min = new Vector3(float.MaxValue); var max = new Vector3(float.MinValue);
                for (int z = bz; z < zEnd; z++)
                    for (int x = bx; x < xEnd; x++)
                    {
                        // Split along (x+1, z)-(x, z+1), matching Terrain.Height.
                        int a = z * n + x, b = a + 1, c = a + n, d = a + n + 1;
                        idx[k++] = a; idx[k++] = b; idx[k++] = c;
                        idx[k++] = d; idx[k++] = c; idx[k++] = b;
                    }
                for (int z = bz; z <= zEnd; z++)
                    for (int x = bx; x <= xEnd; x++)
                    {
                        var pos = v[z * n + x].Position;
                        min = Vector3.Min(min, pos); max = Vector3.Max(max, pos);
                    }
                blockList[bi] = (start, (k - start) / 3, new BoundingBox(min - Vector3.One, max + Vector3.One));
            }
        });
        terrainBlocks.AddRange(blockList);
        return (v, idx);
    }

    Texture2D BuildDetail()
    {
        const int S = 256;
        var rng = new Random(t.Seed + 5);
        var baseN = new float[S * S];
        for (int i = 0; i < baseN.Length; i++) baseN[i] = (float)rng.NextDouble();
        float Sample(float x, float y)
        {
            int x0 = ((int)MathF.Floor(x) % S + S) % S, y0 = ((int)MathF.Floor(y) % S + S) % S;
            int x1 = (x0 + 1) % S, y1 = (y0 + 1) % S;
            float fx = x - MathF.Floor(x), fy = y - MathF.Floor(y);
            float a = baseN[y0 * S + x0] * (1 - fx) + baseN[y0 * S + x1] * fx;
            float b = baseN[y1 * S + x0] * (1 - fx) + baseN[y1 * S + x1] * fx;
            return a * (1 - fy) + b * fy;
        }
        var data = new Color[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                // Multi-scale painterly grass & earth texture: soft clumps + fine directional grass tufts, no blocky grid.
                float broad = Sample(x * 0.0625f, y * 0.0625f);
                float mid = Sample(x * 0.25f + 11f, y * 0.25f + 7f);
                float blade = Sample(x * 0.85f, y * 0.42f + 3f);
                float speck = baseN[y * S + x];
                float v = broad * 0.34f + mid * 0.34f + blade * 0.22f + speck * 0.10f;
                // Subtle warm/cool hue variation encoded directly in the detail tile (lush green vs dry straw/earth)
                int r = Math.Clamp((int)(192 + (v - 0.5f) * 76 + (mid - 0.5f) * 24), 130, 252);
                int g = Math.Clamp((int)(202 + (v - 0.5f) * 72 + (blade - 0.5f) * 22), 140, 255);
                int b = Math.Clamp((int)(178 + (v - 0.5f) * 62 - (mid - 0.5f) * 18), 118, 240);
                data[y * S + x] = new Color(r, g, b);
            }
        return Art.Mipped(gd, data, S);
    }

    (Color[], int) BuildMinimap()
    {
        // One texel every couple of metres on a battlefield, coarser on the campaign map (it covers hundreds of metres).
        float metresPerTexel = t.MinimapRange > 256 ? 4f : Terrain.MinimapMetresPerTexel;
        int S = Math.Clamp((int)MathF.Round(2 * t.MinimapRange / metresPerTexel), 128, 512);
        var data = new Color[S * S];
        Parallel.For(0, S, y =>
        {
            for (int x = 0; x < S; x++)
            {
                var w = MinimapToWorld(new Vector2((x + 0.5f) / S, (y + 0.5f) / S), t.MinimapRange);
                if (t.SeaLevel is float sea && t.Height(w) is float h && h < sea)
                {
                    // The sea (WM6): shallows a lighter teal, deep water dark blue, a pale line of surf at the shore.
                    float depth = sea - h;
                    var water = Vector3.Lerp(new Vector3(0.25f, 0.43f, 0.48f), new Vector3(0.07f, 0.14f, 0.25f), Smooth(0.3f, 5f, depth));
                    if (depth < 0.25f) water = Vector3.Lerp(water, new Vector3(0.72f, 0.76f, 0.7f), 0.55f);
                    data[y * S + x] = new Color(water);
                    continue;
                }
                var g = t.Gradient(w);
                var nrm = Vector3.Normalize(new Vector3(-g.X, 1, -g.Y));
                float shade = 0.65f + 0.55f * MathF.Max(0, Vector3.Dot(nrm, -SunDir));
                data[y * S + x] = new Color(GroundColor(w) * shade * (Contour(w, metresPerTexel) ? 0.86f : 1));
            }
        });
        MapFeatures(data, S, new Color(40, 56, 30), new Color(70, 52, 34));
        foreach (var f in t.Foliage)
        {
            if (f.Kind is not (FoliageKind.Broadleaf or FoliageKind.Pine)) continue;
            var m = WorldToMinimap(f.Pos, t.MinimapRange) * S;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int px = (int)m.X + dx, py = (int)m.Y + dy;
                    if (px >= 0 && py >= 0 && px < S && py < S && (dx == 0 || dy == 0)) data[py * S + px] = new Color(34, 70, 36);
                }
        }
        return (data, S);
    }

    /// Minimap coordinates in 0..1 (x right, y down). It is drawn as seen from your side: enemy at the top, world -X to the right.
    public static Vector2 WorldToMinimap(Vector2 w, float range = MinimapRange) => new((-w.X + range) / (2 * range), (-w.Y + range) / (2 * range));
    public static Vector2 MinimapToWorld(Vector2 m, float range = MinimapRange) => new(range - m.X * 2 * range, range - m.Y * 2 * range);

    // ---------- sky ----------

    VertexPositionColor[] BuildSky()
    {
        const int seg = 24, rings = 8;
        const float r = 300;
        var v = new List<VertexPositionColor>();
        Vector3 P(int i, float e) => new(MathF.Cos(i * MathF.Tau / seg) * MathF.Cos(e) * r, MathF.Sin(e) * r, MathF.Sin(i * MathF.Tau / seg) * MathF.Cos(e) * r);
        Color C(float e) => e <= 0 ? Horizon : Color.Lerp(Horizon, Zenith, MathF.Pow(e / MathHelper.PiOver2, 0.55f));
        for (int k = 0; k < rings; k++)
        {
            float e0 = MathHelper.Lerp(-0.35f, MathHelper.PiOver2, k / (float)rings), e1 = MathHelper.Lerp(-0.35f, MathHelper.PiOver2, (k + 1) / (float)rings);
            for (int i = 0; i < seg; i++)
            {
                VertexPositionColor A = new(P(i, e0), C(e0)), B = new(P(i + 1, e0), C(e0)), Cc = new(P(i, e1), C(e1)), D = new(P(i + 1, e1), C(e1));
                v.Add(A); v.Add(B); v.Add(Cc);
                v.Add(B); v.Add(D); v.Add(Cc);
            }
        }
        return v.ToArray();
    }

    // ---------- foliage ----------

    VertexPNCT[] BuildFoliage()
    {
        var m = new Mesh();
        tiles.Clear();
        grassTiles.Clear();
        Chimneys.Clear();
        // Foliage is built tile by tile (roadmap E4) so each frame draws only the tiles in view.
        const float TileSize = 48;
        markVerts = 0;
        // Each tile is built on its own (in parallel), then laid into the one mesh in tile order, as it always was.
        var groups = LayPlants().GroupBy(f => ((int)MathF.Floor(f.Pos.X / TileSize), (int)MathF.Floor(f.Pos.Y / TileSize))).ToArray();
        var parts = new Mesh[groups.Length];
        Parallel.For(0, groups.Length, g =>
        {
            var part = new Mesh();
            foreach (var f in groups[g]) Item(part, f);
            parts[g] = part;
        });
        foreach (var part in parts)
        {
            int start = m.V.Count;
            m.Append(part);
            if (m.V.Count == start) continue;
            var min = new Vector3(float.MaxValue); var max = new Vector3(float.MinValue);
            for (int i = start; i < m.V.Count; i++) { min = Vector3.Min(min, m.V[i].Position); max = Vector3.Max(max, m.V[i].Position); }
            tiles.Add((start, (m.V.Count - start) / 3, new BoundingBox(min - new Vector3(1.5f), max + new Vector3(1.5f)))); // room for wind sway
        }
        Mark("foliage items", m.V.Count);
        Fields(m); // tiled too (World.Land.cs)
        Mark("fields", m.V.Count);
        Roads(m); // tiled like the foliage, so only the roads in view are drawn (World.Water.cs)
        Mark("roads", m.V.Count);
        if (t.SeaLevel is float sea) { Sea(m, sea); Mark("sea", m.V.Count); } // tiled: most of it is out of view
        alwaysStart = m.V.Count;
        Water(m);
        Mark("water", m.V.Count);
        Features(m);
        if (t.Wall != null) BuildFortress(m);
        BuildArenaProps(m);
        if (!t.Grass) Skirt(m);
        else
        {
            if (FieldCountry) BattleHorizon(m); // the country beyond (World.Horizon.cs)
            if (t.Wall == null) Outskirts(m);   // a farmstead out past the fighting (World.Land.cs, WL6)
        }
        if (m.V.Count == 0) m.Tri(Vector3.Zero, Vector3.Zero, Vector3.Zero, Color.Black, Vector3.Down); // keep the buffer valid on a bare field
        alwaysTris = (m.V.Count - alwaysStart) / 3;
        Mark("features, skirt", m.V.Count);
        Grass(m);
        Mark("grass", m.V.Count);
        FieldDress(m);
        Mark("country", m.V.Count);
        var all = m.V.ToArray();
        Chimneys.AddRange(m.Chimneys);
        Mark("to array", m.V.Count);
        return all;
    }

    /// One item of foliage (a plant, a rock, a site or a place) into m.
    void Item(Mesh m, Foliage f)
    {
        if (t.Places.Count > 0 && f.Kind is FoliageKind.Town or FoliageKind.Castle or FoliageKind.Village) return; // built as places (World.Places.cs)
        var rng = new Random(f.Seed);
        var b = new Vector3(f.Pos.X, t.Height(f.Pos), f.Pos.Y);
        if (t.ThingScale != 1) f = f with { Scale = f.Scale * (Plant(f.Kind) && f.Kind is not (FoliageKind.Rock or FoliageKind.Flowers or FoliageKind.Driftwood) ? 1 : t.ThingScale) }; // trees shrink by treeScale
        switch (f.Kind)
        {
            case FoliageKind.Broadleaf or FoliageKind.Pine when FieldCountry && t.Params.Name is "Oasis" or "Desert": Palm(m, b, f.Scale * treeScale, rng); break;
            case FoliageKind.Broadleaf: Broadleaf(m, b, f.Scale * treeScale, rng); break;
            case FoliageKind.Pine: Pine(m, b, f.Scale * treeScale, rng); break;
            case FoliageKind.Bush when FieldCountry: FieldBush(m, b, f.Scale * treeScale, rng); break;
            case FoliageKind.Bush: Bush(m, b, f.Scale * treeScale, rng); break;
            case FoliageKind.Birch: Birch(m, b, f.Scale * treeScale, rng); break;
            case FoliageKind.Shrub: Shrub(m, b, f.Scale * treeScale, f.Dry, rng); break;
            case FoliageKind.Tussock: Tussock(m, b, f.Scale * treeScale, f.Dry, rng); break;
            case FoliageKind.Heather: Heather(m, b, f.Scale * treeScale, rng); break;
            case FoliageKind.Reed: ReedClump(m, b, f.Scale * treeScale, rng); break;
            case FoliageKind.DeadTree: DeadTree(m, b, f.Scale * treeScale, rng); break;
            case FoliageKind.Palm: Palm(m, b, f.Scale * treeScale, rng); break;
            case FoliageKind.Flowers: Flowers(m, f.Pos, f.Scale, rng); break;
            case FoliageKind.Marram: Marram(m, b, f.Scale * treeScale, f.Dry, rng); break;
            case FoliageKind.Driftwood: Driftwood(m, b, f.Scale, rng); break;
            case FoliageKind.Milestone: Milestone(m, b, f.Scale, rng); break;
            case FoliageKind.Wayside: Wayside(m, b, f.Scale, rng); break;
            case FoliageKind.Well: Well(m, b, f.Scale, rng); break;
            case FoliageKind.Rowboat: Rowboat(m, f.Pos, f.Scale, rng); break;
            case FoliageKind.Village: Village(m, b, f.Scale, rng); break;
            case FoliageKind.Town: Town(m, b, f.Scale, rng); break;
            case FoliageKind.Castle when f.Dry == 1: TowerHouse(m, b, f.Scale, rng); break; // hold sizes (docs/archive/HOLDS.md HD5)
            case FoliageKind.Castle when f.Dry == 3: GreatCastle(m, b, f.Scale, rng); break;
            case FoliageKind.Castle: Castle(m, b, f.Scale, rng); break;
            case FoliageKind.House when FieldStyle is PlaceStyle fs: FieldHouse(m, fs, f, rng, t.Wall == null); break;
            case FoliageKind.House: TownHouse(m, b, f.Scale, rng, f.Dry); break;
            case FoliageKind.Keep: FieldKeep(m, FieldStyle ?? Architecture.Of("azure_heart"), f, rng); break;
            case FoliageKind.Landmark: FieldLandmark(m, FieldStyle ?? Architecture.Of("azure_heart"), f, rng); break;
            case FoliageKind.Wagon: Wagon(m, b, rng); break;
            case FoliageKind.Ruin or FoliageKind.Shrine or FoliageKind.Stones or FoliageKind.Field or FoliageKind.Mine
                or FoliageKind.Hut or FoliageKind.Watch or FoliageKind.Spring or FoliageKind.Mill
                or FoliageKind.Inn or FoliageKind.Toll: SiteModel(m, f.Kind, b, f.Scale, rng); break;
            default: Rock(m, b, f.Scale, rng, f.Dry); break;
        }
    }

    readonly List<(int Start, int Tris, BoundingBox Box)> tiles = new();
    readonly List<(int Start, int Tris, BoundingBox Box)> grassTiles = new();
    readonly List<(int Start, int End, BoundingBox Box)> terrainChunks = new();
    readonly List<(int Start, int End, BoundingBox Box)> tileChunks = new();
    readonly List<(int Start, int End, BoundingBox Box)> grassChunks = new();
    const int CoarseGroup = 32;
    int alwaysStart, alwaysTris;
    /// Foliage triangles drawn last frame (for the performance check).
    public int FoliageDrawn { get; private set; }

    static void BuildChunks(List<(int Start, int Tris, BoundingBox Box)> src, List<(int Start, int End, BoundingBox Box)> dst)
    {
        dst.Clear();
        for (int i = 0; i < src.Count; i += CoarseGroup)
        {
            int end = Math.Min(src.Count, i + CoarseGroup);
            var box = src[i].Box;
            for (int j = i + 1; j < end; j++) box = BoundingBox.CreateMerged(box, src[j].Box);
            dst.Add((i, end, box));
        }
    }

    void BuildCoarseBounds()
    {
        BuildChunks(terrainBlocks, terrainChunks);
        BuildChunks(tiles, tileChunks);
        BuildChunks(grassTiles, grassChunks);
        BuildPlantChunks();
    }

    /// The terrain blocks inside `view` (and within `cullDist2` in depth-only passes), neighbours joined into one call.
    void DrawTerrain(BoundingFrustum view, float cullDist2)
    {
        gd.SetVertexBuffer(terrainVb);
        gd.Indices = terrainIb;
        int runStart = -1, runTris = 0;
        void Flush()
        {
            for (int s = 0; s < runTris; s += Chunk) gd.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, runStart + s * 3, Math.Min(Chunk, runTris - s));
            TerrainDrawn += runTris;
            runStart = -1; runTris = 0;
        }
        TerrainDrawn = 0;
        for (int ci = 0; ci < terrainChunks.Count; ci++)
        {
            var (cStart, cEnd, cbox) = terrainChunks[ci];
            if (cullDist2 > 0 && BoxDistSq(cbox, plantEye) > cullDist2) continue;
            if (!view.Intersects(cbox)) continue;
            for (int bi = cStart; bi < cEnd; bi++)
            {
                var (start, tris, box) = terrainBlocks[bi];
                if (cullDist2 > 0 && BoxDistSq(box, plantEye) > cullDist2) continue;
                if (!view.Intersects(box)) continue;
                if (runStart >= 0 && runStart + runTris * 3 == start) { runTris += tris; continue; }
                if (runStart >= 0) Flush();
                runStart = start; runTris = tris;
            }
        }
        if (runStart >= 0) Flush();
    }

    /// Terrain triangles drawn by the last pass.
    int TerrainDrawn;

    /// Draw calls and foliage triangles of the last camera pass and the last shadow pass (render.txt in shots).
    public (int Tiles, int Calls, int Tris) CameraCost { get; private set; }
    public (int Tiles, int Calls, int Tris) ShadowCost { get; private set; }
    public (int Camera, int Shadow) TerrainCost { get; private set; }
    public string RenderCost => $"terrain {TerrainCost.Camera:N0}/{terrainTris:N0} tris, shadow {TerrainCost.Shadow:N0}; world {CameraCost.Tiles} tiles in {CameraCost.Calls} calls {CameraCost.Tris:N0} tris, shadow {ShadowCost.Tiles} tiles in {ShadowCost.Calls} calls {ShadowCost.Tris:N0} tris; places {PlaceCost.Tiles} tiles {PlaceCost.Tris:N0} tris";

    /// Draw the foliage tiles inside `view` and `cullDist2` (0 = unlimited), then the water and grass. Visible tiles
    /// that lie next to each other in the buffer go out as one draw call.
    void DrawFoliage(BoundingFrustum view, bool shadow, bool depthOnly, float cullDist2)
    {
        gd.SetVertexBuffer(foliageVb);
        int drawn = 0, calls = 0, seen = 0, runStart = -1, runTris = 0;
        void Flush()
        {
            for (int s = 0; s < runTris; s += Chunk, calls++) gd.DrawPrimitives(PrimitiveType.TriangleList, runStart + s * 3, Math.Min(Chunk, runTris - s));
            drawn += runTris;
            runStart = -1; runTris = 0;
        }
        void Range(int start, int tris)
        {
            if (tris <= 0) return;
            seen++;
            if (runStart >= 0 && runStart + runTris * 3 == start) { runTris += tris; return; }
            if (runStart >= 0) Flush();
            runStart = start; runTris = tris;
        }
        for (int ci = 0; ci < tileChunks.Count; ci++)
        {
            var (cStart, cEnd, cbox) = tileChunks[ci];
            if (cullDist2 > 0 && BoxDistSq(cbox, plantEye) > cullDist2) continue;
            if (!view.Intersects(cbox)) continue;
            for (int ti = cStart; ti < cEnd; ti++)
            {
                var (start, tris, box) = tiles[ti];
                if (cullDist2 > 0 && BoxDistSq(box, plantEye) > cullDist2) continue;
                if (view.Intersects(box)) Range(start, tris);
            }
        }
        if (!shadow && !depthOnly && Settings.Current.Grass)
        {
            for (int ci = 0; ci < grassChunks.Count; ci++)
            {
                var (cStart, cEnd, cbox) = grassChunks[ci];
                if (cullDist2 > 0 && BoxDistSq(cbox, plantEye) > cullDist2) continue;
                if (!view.Intersects(cbox)) continue;
                for (int gi = cStart; gi < cEnd; gi++)
                {
                    var (start, tris, box) = grassTiles[gi];
                    if (cullDist2 > 0 && BoxDistSq(box, plantEye) > cullDist2) continue;
                    if (view.Intersects(box)) Range(start, tris);
                }
            }
        }
        if (alwaysTris > 0) Range(alwaysStart, alwaysTris);
        if (runStart >= 0) Flush();
        var plants = DrawPlants(view, shadow, depthOnly, cullDist2);
        drawn += plants.Tris; calls += plants.Calls; seen += plants.Tiles;
        if (depthOnly) return;
        FoliageDrawn = drawn;
        if (shadow) { ShadowCost = (seen, calls, drawn); TerrainCost = (TerrainCost.Camera, TerrainDrawn); }
        else { CameraCost = (seen, calls, drawn); TerrainCost = (TerrainDrawn, TerrainCost.Shadow); }
    }

    static Color Jitter(Color c, Random r, float amount)
    {
        float k = 1 + (r.NextSingle() * 2 - 1) * amount;
        return new Color(c.ToVector3() * k);
    }

    static void Broadleaf(Mesh m, Vector3 b, float s, Random r)
    {
        if (FloraTree(m, "oak", b, s, r, Color.Lerp(new Color(58, 104, 46), new Color(92, 132, 56), r.NextSingle()), 0.35f)) return;
        float th = (2.0f + r.NextSingle() * 1.0f) * s;
        m.Tag = new Vector2(0.3f, 0.06f); // goes with the crown when the command view thins it
        m.Frustum(b - Vector3.Up * 0.4f, b + Vector3.Up * th, 0.27f * s, 0.16f * s, 6, Jitter(new Color(96, 70, 46), r, 0.1f), r);
        m.Tag = new Vector2(0.35f, 1);
        var leaf = Color.Lerp(new Color(58, 104, 46), new Color(92, 132, 56), r.NextSingle());
        m.Blob(b + new Vector3(0, th + 1.1f * s, 0), new Vector3(1.9f, 1.55f, 1.9f) * s, leaf, r, 0.18f);
        int extra = 1 + r.Next(2);
        for (int i = 0; i < extra; i++)
        {
            float a = r.NextSingle() * MathF.Tau;
            var off = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * 0.95f * s + Vector3.Up * (th + (0.5f + r.NextSingle() * 0.8f) * s);
            m.Blob(b + off, new Vector3(1.3f, 1.1f, 1.3f) * s, Jitter(leaf, r, 0.08f), r, 0.2f);
        }
    }

    static void Pine(Mesh m, Vector3 b, float s, Random r)
    {
        // most conifers are spruces, a third Scots pines
        if (FloraTree(m, r.Next(100) < 62 ? "spruce" : "pine", b, s, r, Color.Lerp(new Color(34, 78, 50), new Color(52, 98, 58), r.NextSingle()), 0.25f, 0.8f)) return;
        m.Tag = new Vector2(0.3f, 0.06f);
        m.Frustum(b - Vector3.Up * 0.4f, b + Vector3.Up * 1.8f * s, 0.22f * s, 0.12f * s, 6, Jitter(new Color(90, 64, 42), r, 0.1f), r);
        m.Tag = new Vector2(0.25f, 0.7f);
        var needles = Color.Lerp(new Color(34, 78, 50), new Color(52, 98, 58), r.NextSingle());
        int tiers = 4;
        for (int i = 0; i < tiers; i++)
        {
            float y0 = (1.1f + i * 1.3f) * s, rad = (2.1f - i * 0.42f) * s;
            m.Frustum(b + Vector3.Up * y0, b + Vector3.Up * (y0 + 2.5f * s), rad, 0, 9, Jitter(needles, r, 0.08f), r, capBottom: true);
        }
    }

    static void Bush(Mesh m, Vector3 b, float s, Random r)
    {
        var leaf = Color.Lerp(new Color(52, 98, 44), new Color(86, 122, 52), r.NextSingle());
        m.Tag = new Vector2(0.2f, 1);
        if (FloraTree(m, "bush", b, s * 1.1f, r, leaf, 0.2f)) return;
        for (int i = r.Next(2); i >= 0; i--)
        {
            var off = new Vector3(r.NextSingle() - 0.5f, 0, r.NextSingle() - 0.5f) * 1.1f * s * i;
            FieldProps3D.Emit(m, "leafclump", b + off - Vector3.Up * 0.12f * s, r.NextSingle() * 6.28f, new Vector3(1, 0.75f + r.NextSingle() * 0.45f, 1) * s * (1 - i * 0.3f), Jitter(leaf, r, 0.12f));
        }
    }

    /// `dry`: the map's dry lands have warm sandstone, not grey rock (docs/archive/WORLD_DRESS.md).
    static void Rock(Mesh m, Vector3 b, float s, Random r, float dry = 0)
    {
        if (dry == Terrain.Menhir) // a standing stone: tall, leaning a little, lichened at the head
        {
            var grey = Jitter(new Color(138, 136, 126), r, 0.1f);
            var top = b + new Vector3((r.NextSingle() - 0.5f) * 0.4f, 2.5f * s, (r.NextSingle() - 0.5f) * 0.4f);
            m.Tag = Vector2.Zero;
            m.Frustum(b - Vector3.Up * 0.2f, top, 0.55f * s, 0.34f * s, 5, grey, r);
            m.Blob(top, new Vector3(0.36f, 0.3f, 0.3f) * s, Color.Lerp(grey, new Color(150, 150, 100), 0.35f), r, 0.2f);
            return;
        }
        var stone = Jitter(Color.Lerp(new Color(128, 126, 122), new Color(182, 152, 110), dry), r, 0.12f);
        m.Tag = Vector2.Zero;
        if (FloraTree(m, "rock", b, s, r, Color.Lerp(new Color(70, 98, 50), stone, Math.Min(1, dry * 2.5f)), 0, 1, stone: stone)) return;
        m.Blob(b + Vector3.Up * 0.12f * s, new Vector3(1.0f, 0.62f, 0.85f) * s, stone, r, 0.28f);
    }

    // ---------- settlements (campaign map) ----------

    static readonly Color Stone = new(150, 146, 136), Wattle = new(196, 176, 136), Thatch = new(150, 118, 66), Tile = new(150, 66, 48), Slate = new(84, 92, 106);

    /// A cottage: stone plinth, timber-framed walls, framed door/windows and an overhanging gable roof with ridge beam.
    static void House(Mesh m, Vector3 c, float w, float d, float h, float yaw, Color wall, Color roof)
    {
        m.Tag = Vector2.Zero;
        float plinth = MathF.Min(h * 0.18f, 0.45f), post = MathF.Max(0.06f, MathF.Min(w, d) * 0.045f);
        var ax = new Vector3(MathF.Cos(yaw), 0, MathF.Sin(yaw));
        var az = new Vector3(-MathF.Sin(yaw), 0, MathF.Cos(yaw));
        var beam = new Color(Timber.ToVector3() * 0.85f);
        m.Box(c - Vector3.Up * 0.1f, w * 1.03f, d * 1.03f, plinth + 0.1f, yaw, Stone);
        m.Box(c + Vector3.Up * plinth, w, d, h - plinth, yaw, wall);
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                m.Box(c + ax * (sx * (w / 2 - post * 0.35f)) + az * (sz * (d / 2 - post * 0.35f)), post * 1.3f, post * 1.3f, h, yaw, beam);
        m.Box(c + Vector3.Up * (h - post * 0.9f), w + 0.06f, d + 0.06f, post, yaw, beam);
        if (w > 3.5f)
        {
            m.Box(c + Vector3.Up * (h * 0.52f), w + 0.04f, d + 0.04f, post * 0.85f, yaw, beam);
            foreach (float sz in new[] { -1f, 1f })
                m.Box(c + az * (sz * (d / 2 + 0.01f)), post * 0.9f, 0.05f, h - plinth, yaw, beam);
            float dw = MathF.Min(w * 0.16f, h * 0.42f), dh = h * 0.58f;
            var doorAt = c + az * (d / 2 + 0.02f);
            m.Box(doorAt, dw + post * 0.9f, 0.05f, dh + post * 0.5f, yaw, beam);
            m.Box(doorAt + az * 0.02f, dw, 0.04f, dh, yaw, new Color(Timber.ToVector3() * 0.65f));
        }
        m.Gable(c + Vector3.Up * (h - 0.04f), w * 1.14f, d * 1.22f, h * 0.72f, yaw, roof);
        m.Box(c + Vector3.Up * (h + h * 0.68f - post * 0.5f), w * 1.16f, post * 1.35f, post * 1.2f, yaw, beam);
        Windows(m, c, w, d, h, yaw);
    }

    /// Small framed windows on a house's long walls, tagged so the shader shows them dark by day and lamplit at night (WL5).
    static void Windows(Mesh m, Vector3 c, float w, float d, float h, float yaw)
    {
        var ax = new Vector3(MathF.Cos(yaw), 0, MathF.Sin(yaw));
        var az = new Vector3(-MathF.Sin(yaw), 0, MathF.Cos(yaw));
        float ww = MathF.Min(w * 0.16f, h * 0.38f), wh = h * 0.34f, y = c.Y + h * 0.42f;
        var glass = new Color(46, 40, 34);
        var frame = new Color(Timber.ToVector3() * 0.75f);
        foreach (float side in new[] { -1f, 1f })
            foreach (float along in new[] { -0.26f, 0.26f })
            {
                var n = az * side;
                var mid = new Vector3(c.X, y, c.Z) + ax * along * w + n * (d / 2 + 0.02f);
                m.Box(mid - Vector3.Up * (wh * 0.12f), ww + 0.12f, 0.05f, wh + 0.12f, yaw, frame);
                Vector3 a = mid - ax * ww / 2, b = mid + ax * ww / 2, up = Vector3.Up * wh;
                var gn = n * 0.028f;
                var tag = new Vector2(0, -3);
                m.Raw(a + gn, n, glass, tag); m.Raw(b + gn, n, glass, tag); m.Raw(b + up + gn, n, glass, tag);
                m.Raw(a + gn, n, glass, tag); m.Raw(b + up + gn, n, glass, tag); m.Raw(a + up + gn, n, glass, tag);
                if (w > 3.5f)
                {
                    m.Box(mid + gn * 1.15f, 0.06f, 0.03f, wh, yaw, frame);
                    m.Box(mid + Vector3.Up * (wh * 0.48f) + gn * 1.15f, ww, 0.03f, 0.06f, yaw, frame);
                }
            }
    }

    /// Where smoke rises from the map's chimneys (drawn by `MapLife`, WL5).
    public readonly List<Vector3> Chimneys = new();

    /// A chimney stack at the end of a cottage's ridge.
    void Chimney(Mesh m, Vector3 c, float w, float h, float yaw)
    {
        var at = c + new Vector3(MathF.Cos(yaw), 0, MathF.Sin(yaw)) * w * 0.32f + Vector3.Up * h * 1.1f;
        m.Tag = Vector2.Zero;
        m.Box(at, w * 0.12f, w * 0.12f, h * 0.75f, yaw, Stone);
        m.Chimneys.Add(at + Vector3.Up * h * 0.75f);
    }

    void Village(Mesh m, Vector3 b, float s, Random r)
    {
        // Cottages round a green, big enough to hold their own beside the fields and the beasts (WL3).
        int n = 5 + r.Next(3);
        for (int i = 0; i < n; i++)
        {
            float a = (i + r.NextSingle() * 0.6f) * MathF.Tau / n, d = (1.3f + r.NextSingle() * 1.4f) * s, yaw = a + MathF.PI / 2 + (r.NextSingle() - 0.5f) * 0.6f;
            var at = b + new Vector3(MathF.Cos(a) * d, -0.1f, MathF.Sin(a) * d);
            House(m, at, 1.35f * s, 0.9f * s, 0.75f * s, yaw, Jitter(Wattle, r, 0.08f), Jitter(Thatch, r, 0.1f));
            if (i % 2 == 0) Chimney(m, at, 1.35f * s, 0.75f * s, yaw);
        }
    }

    void Town(Mesh m, Vector3 b, float s, Random r)
    {
        m.Tag = Vector2.Zero;
        float rad = 3.6f * s, wallH = 1.0f * s;
        const int segs = 14;
        for (int i = 0; i < segs; i++)
        {
            float a0 = i * MathF.Tau / segs, a1 = (i + 1) * MathF.Tau / segs;
            var p0 = b + new Vector3(MathF.Cos(a0), 0, MathF.Sin(a0)) * rad;
            var p1 = b + new Vector3(MathF.Cos(a1), 0, MathF.Sin(a1)) * rad;
            m.Box((p0 + p1) / 2 - Vector3.Up * 0.3f * s, Vector3.Distance(p0, p1) * 1.04f, 0.35f * s, wallH + 0.3f * s, MathF.Atan2(p1.Z - p0.Z, p1.X - p0.X), Stone);
            if (i % 3 == 0)
            {
                m.Frustum(p0 - Vector3.Up * 0.3f * s, p0 + Vector3.Up * wallH * 1.5f, 0.45f * s, 0.42f * s, 8, Stone, r);
                m.Frustum(p0 + Vector3.Up * wallH * 1.5f, p0 + Vector3.Up * wallH * 2.3f, 0.55f * s, 0, 8, Tile, r, capBottom: true);
            }
        }
        for (int i = 0; i < 12; i++)
        {
            float a = r.NextSingle() * MathF.Tau, d = (0.9f + r.NextSingle() * 2.0f) * s;
            float hh = (0.6f + r.NextSingle() * 0.4f) * s, yaw = r.NextSingle() * MathF.Tau;
            var at = b + new Vector3(MathF.Cos(a) * d, -0.1f, MathF.Sin(a) * d);
            House(m, at, 0.8f * s, 0.6f * s, hh, yaw, Jitter(Wattle, r, 0.06f), Jitter(Tile, r, 0.12f));
            if (i % 4 == 0) Chimney(m, at, 0.8f * s, hh, yaw);
        }
        // Church or hall in the middle.
        House(m, b, 1.4f * s, 0.8f * s, 1.1f * s, 0.3f, Stone, Slate);
        m.Frustum(b + new Vector3(0.6f * s, 0, 0), b + new Vector3(0.6f * s, 2.2f * s, 0), 0.3f * s, 0.28f * s, 6, Stone, r);
        m.Frustum(b + new Vector3(0.6f * s, 2.2f * s, 0), b + new Vector3(0.6f * s, 3.0f * s, 0), 0.36f * s, 0, 6, Slate, r, capBottom: true);
    }

    // ---------- sites (campaign map, docs/archive/SIDE_CONTENT.md S2) ----------

    static readonly Color Moss = new(96, 110, 78), Earth = new(96, 78, 58), Iron = new(70, 72, 80);

    /// A site's model: small enough to sit between the villages, but each with a shape you can tell from the others.
    static void SiteModel(Mesh m, FoliageKind kind, Vector3 b, float s, Random r)
    {
        m.Tag = Vector2.Zero;
        switch (kind)
        {
            case FoliageKind.Ruin: // broken walls of uneven height around a fallen tower
                if (MapProps3D.Has("map_ruin")) { MapProps3D.EmitSite(m, "map_ruin", b, r.NextSingle() * MathF.Tau, s); break; }
                for (int i = 0; i < 7; i++)
                {
                    float a = i * MathF.Tau / 7, h = (0.3f + r.NextSingle() * 1.1f) * s;
                    m.Box(b + new Vector3(MathF.Cos(a), -0.1f, MathF.Sin(a)) * 2.2f * s, 1.6f * s, 0.35f * s, h, a + MathF.PI / 2, Jitter(Stone, r, 0.1f));
                }
                m.Frustum(b - Vector3.Up * 0.1f, b + Vector3.Up * 1.9f * s, 0.7f * s, 0.6f * s, 7, Jitter(Stone, r, 0.08f), r);
                for (int i = 0; i < 4; i++) m.Blob(b + new Vector3(r.NextSingle() * 3 - 1.5f, 0, r.NextSingle() * 3 - 1.5f) * s, new Vector3(0.4f, 0.25f, 0.4f) * s, Moss, r, 0.3f);
                break;
            case FoliageKind.Shrine: // a little chapel with a spire
                House(m, b, 1.0f * s, 0.7f * s, 0.8f * s, r.NextSingle() * MathF.Tau, Stone, Slate);
                m.Frustum(b + Vector3.Up * 1.1f * s, b + Vector3.Up * 2.2f * s, 0.18f * s, 0, 5, Slate, r);
                m.Box(b + new Vector3(1.3f, 0, 0.8f) * s, 0.12f * s, 0.12f * s, 0.9f * s, 0, Timber);
                m.Box(b + new Vector3(1.3f, 0.6f, 0.8f) * s, 0.5f * s, 0.12f * s, 0.12f * s, 0, Timber);
                break;
            case FoliageKind.Stones: // a ring of standing stones
                for (int i = 0; i < 9; i++)
                {
                    float a = i * MathF.Tau / 9;
                    m.Box(b + new Vector3(MathF.Cos(a), -0.1f, MathF.Sin(a)) * 2.0f * s, 0.45f * s, 0.3f * s, (1.0f + r.NextSingle() * 0.7f) * s, a, Jitter(new Color(140, 140, 136), r, 0.08f));
                }
                m.Box(b + new Vector3(0, -0.1f, 0), 1.0f * s, 0.6f * s, 0.35f * s, r.NextSingle(), new Color(120, 120, 118));
                break;
            case FoliageKind.Field: // old grave mounds, stakes and a leaning banner pole
                for (int i = 0; i < 5; i++) m.Blob(b + new Vector3(i * 0.9f - 1.8f, 0, (i % 2) * 1.2f - 0.6f) * s, new Vector3(0.5f, 0.25f, 0.9f) * s, Earth, r, 0.15f);
                for (int i = 0; i < 6; i++)
                {
                    var foot = b + new Vector3(r.NextSingle() * 4 - 2, 0, r.NextSingle() * 4 - 2) * s;
                    m.Frustum(foot, foot + new Vector3(r.NextSingle() - 0.5f, 1.1f, r.NextSingle() - 0.5f) * s, 0.06f * s, 0.02f * s, 4, Timber, r);
                }
                m.Frustum(b + new Vector3(2.2f, 0, -1.4f) * s, b + new Vector3(2.6f, 2.4f, -1.2f) * s, 0.06f * s, 0.05f * s, 4, Timber, r);
                m.Box(b + new Vector3(2.6f, 1.6f, -1.2f) * s, 0.8f * s, 0.05f * s, 0.6f * s, 0.2f, new Color(130, 40, 34));
                break;
            case FoliageKind.Mine: // a timbered adit in a spoil heap, with a cart
                m.Blob(b, new Vector3(2.4f, 1.3f, 1.8f) * s, Earth, r, 0.2f);
                m.Box(b + new Vector3(0, 0, 1.6f) * s, 1.0f * s, 0.4f * s, 0.9f * s, 0, new Color(24, 22, 22));
                m.Box(b + new Vector3(0, 0.9f, 1.7f) * s, 1.3f * s, 0.3f * s, 0.18f * s, 0, Timber);
                m.Box(b + new Vector3(1.6f, 0.15f, 2.4f) * s, 0.7f * s, 0.5f * s, 0.4f * s, 0.4f, Iron);
                break;
            case FoliageKind.Hut: // a low round hut of wattle with a turf roof, and a woodpile
                m.Frustum(b - Vector3.Up * 0.1f, b + Vector3.Up * 0.6f * s, 0.8f * s, 0.75f * s, 8, Wattle, r);
                m.Frustum(b + Vector3.Up * 0.6f * s, b + Vector3.Up * 1.4f * s, 1.0f * s, 0, 8, Moss, r, capBottom: true);
                m.Box(b + new Vector3(1.3f, 0, 0.2f) * s, 0.8f * s, 0.4f * s, 0.35f * s, 0.5f, Timber);
                break;
            case FoliageKind.Watch: // a tall square tower with merlons
                m.Box(b - Vector3.Up * 0.2f, 1.3f * s, 1.3f * s, 4.2f * s, 0.3f, Jitter(Stone, r, 0.05f));
                for (int i = 0; i < 4; i++)
                {
                    float x = (i % 2 * 2 - 1) * 0.5f, z = (i / 2 * 2 - 1) * 0.5f;
                    m.Box(b + new Vector3(x, 4.0f, z) * s, 0.35f * s, 0.35f * s, 0.35f * s, 0.3f, Stone);
                }
                break;
            case FoliageKind.Spring: // a pool ringed with stones
                m.Box(b + Vector3.Up * 0.02f, 2.0f * s, 1.6f * s, 0.06f, 0.4f, new Color(86, 124, 132));
                for (int i = 0; i < 10; i++)
                {
                    float a = i * MathF.Tau / 10;
                    m.Blob(b + new Vector3(MathF.Cos(a) * 1.3f, 0.05f, MathF.Sin(a) * 1.05f) * s, new Vector3(0.3f, 0.2f, 0.3f) * s, new Color(132, 130, 124), r, 0.25f);
                }
                break;
            case FoliageKind.Inn: // a long two-storey house, a stable lean-to, a sign on a post and a trough
            {
                s *= 1.6f; // a waypoint should read from the road, beside the beasts and boulders
                float yaw = r.NextSingle() * MathF.Tau;
                var ax = new Vector3(MathF.Cos(yaw), 0, MathF.Sin(yaw));
                House(m, b, 2.2f * s, 1.1f * s, 1.5f * s, yaw, Jitter(Wattle, r, 0.06f), Jitter(Thatch, r, 0.08f));
                House(m, b + ax * 1.7f * s, 1.1f * s, 0.9f * s, 0.8f * s, yaw, Jitter(Timber, r, 0.06f), Jitter(Thatch, r, 0.1f));
                var post = b - ax * 1.5f * s + new Vector3(-ax.Z, 0, ax.X) * 0.9f * s;
                m.Box(post, 0.1f * s, 0.1f * s, 1.3f * s, yaw, Timber);
                m.Box(post + Vector3.Up * 1.0f * s + ax * 0.25f * s, 0.45f * s, 0.06f * s, 0.32f * s, yaw, new Color(150, 40, 34));
                m.Box(b + new Vector3(ax.Z, 0, -ax.X) * 0.9f * s, 0.7f * s, 0.25f * s, 0.25f * s, yaw, Timber);
                break;
            }
            case FoliageKind.Toll: // a gate across the way: two stone piers, a bar, a toll-keeper's hut
            {
                s *= 1.6f; // a waypoint should read from the road, beside the beasts and boulders
                float yaw = r.NextSingle() * MathF.Tau;
                var ax = new Vector3(MathF.Cos(yaw), 0, MathF.Sin(yaw));
                m.Box(b + ax * 1.1f * s, 0.4f * s, 0.4f * s, 1.3f * s, yaw, Jitter(Stone, r, 0.06f));
                m.Box(b - ax * 1.1f * s, 0.4f * s, 0.4f * s, 1.3f * s, yaw, Jitter(Stone, r, 0.06f));
                m.Box(b + Vector3.Up * 0.9f * s, 2.0f * s, 0.12f * s, 0.12f * s, yaw, new Color(170, 40, 34));
                House(m, b + new Vector3(-ax.Z, 0, ax.X) * 1.4f * s, 0.9f * s, 0.8f * s, 0.9f * s, yaw, Jitter(Stone, r, 0.06f), Slate);
                break;
            }
            default: // the mill: a stone-and-timber windmill when available, else a house with a wheel
                if (MapProps3D.Has("map_mill")) { MapProps3D.EmitSite(m, "map_mill", b, r.NextSingle() * MathF.Tau, s); break; }
                House(m, b, 1.4f * s, 1.0f * s, 1.0f * s, 0, Wattle, Thatch);
                for (int i = 0; i < 12; i++) // the wheel's rim, standing against the end wall
                {
                    float a = i * MathF.Tau / 12;
                    m.Box(b + new Vector3(0.95f * s + 0.1f, 0.85f * s + MathF.Sin(a) * 0.75f * s - 0.1f * s, MathF.Cos(a) * 0.75f * s), 0.2f * s, 0.25f * s, 0.2f * s, 0, Timber);
                }
                break;
        }
    }

    // ---------- a besieged town (Fortress, World.Fortress.cs) ----------

    static readonly Color WallStone = new(150, 146, 136), Timber = new(104, 72, 44), Footing = new(112, 110, 100);
    /// Foliage UV tags the world shader reads (leafiness below zero): dressed stone (courses drawn in the shader) and
    /// flames (unlit, flickering).
    static readonly Vector2 MasonryTag = new(0, -1), FlameTag = new(0, -2);
    public const float TorchSpacing = 10;

    /// An upright spoked wooden wheel with an iron tire, centred at `c` (axle along `yaw`'s cross axis).
    internal static void Wheel(Mesh m, Vector3 c, float r, float w, float yaw, Color wood, Color iron)
    {
        var ax = new Vector3(MathF.Cos(yaw), 0, MathF.Sin(yaw));
        var az = new Vector3(-MathF.Sin(yaw), 0, MathF.Cos(yaw)) * (w / 2);
        const int Segs = 10;
        float ri = r * 0.78f;
        void Quad(Vector3 a, Vector3 b, Vector3 c2, Vector3 d, Color col, Vector3 refPt) { m.Tri(a, b, c2, col, refPt); m.Tri(a, c2, d, col, refPt); }
        for (int i = 0; i < Segs; i++)
        {
            float a0 = i * MathF.Tau / Segs, a1 = (i + 1) * MathF.Tau / Segs;
            Vector3 d0 = ax * MathF.Cos(a0) + Vector3.Up * MathF.Sin(a0);
            Vector3 d1 = ax * MathF.Cos(a1) + Vector3.Up * MathF.Sin(a1);
            Vector3 o0 = c + d0 * r, o1 = c + d1 * r, i0 = c + d0 * ri, i1 = c + d1 * ri;
            var midOut = c + (d0 + d1) * (r * 0.6f);
            Quad(o0 - az, o1 - az, o1 + az, o0 + az, iron, c);
            Quad(i0 - az, i1 - az, i1 + az, i0 + az, wood, midOut);
            Quad(i0 - az, o0 - az, o1 - az, i1 - az, wood, c + az);
            Quad(i0 + az, i1 + az, o1 + az, o0 + az, wood, c - az);
        }
        m.Box(c - Vector3.Up * (r * 0.14f), r * 0.28f, w * 1.4f, r * 0.28f, yaw, iron);
        for (int i = 0; i < 4; i++)
        {
            float a = i * MathHelper.PiOver4;
            var dir = ax * MathF.Cos(a) + Vector3.Up * MathF.Sin(a);
            var perp = (-ax * MathF.Sin(a) + Vector3.Up * MathF.Cos(a)) * (r * 0.065f);
            var sz = az * 0.52f;
            Vector3 p0 = c - dir * ri, p1 = c + dir * ri;
            Quad(p0 - perp - sz, p1 - perp - sz, p1 + perp - sz, p0 + perp - sz, wood, c + az);
            Quad(p0 - perp + sz, p0 + perp + sz, p1 + perp + sz, p1 - perp + sz, wood, c - az);
            Quad(p0 + perp - sz, p1 + perp - sz, p1 + perp + sz, p0 + perp + sz, wood, c - perp);
            Quad(p0 - perp - sz, p0 - perp + sz, p1 - perp + sz, p1 - perp - sz, wood, c + perp);
        }
    }

    /// The supply wagon: upright spoked wheels, slatted timber bed, hitch shafts, arched hoop tilt over the front, and arrow sheaves in the back.
    static void Wagon(Mesh m, Vector3 b, Random r)
    {
        m.Tag = Vector2.Zero;
        float yaw = 0.14f;
        var ax = new Vector3(MathF.Cos(yaw), 0, MathF.Sin(yaw));
        var az = new Vector3(-MathF.Sin(yaw), 0, MathF.Cos(yaw));
        Vector3 At(float x, float y, float z) => b + ax * x + Vector3.Up * y + az * z;
        var darkWood = new Color(Timber.ToVector3() * 0.72f);
        var plankWood = Jitter(Timber, r, 0.06f);
        var canvas = new Color(204, 194, 166);
        var canvasShade = new Color(184, 174, 148);
        const float wr = 0.48f;
        foreach (float x in new[] { -1.05f, 1.05f })
        {
            m.Box(At(x, wr - 0.06f, 0), 0.12f, 1.78f, 0.12f, yaw, darkWood);
            foreach (float z in new[] { -0.84f, 0.84f })
                Wheel(m, At(x, wr, z), wr, 0.11f, yaw, plankWood, Iron);
        }
        // Bed planks, corner/side stakes and slatted side rails.
        m.Box(At(0, 0.56f, 0), 3.1f, 1.48f, 0.16f, yaw, darkWood);
        foreach (float z in new[] { -0.7f, 0.7f })
        {
            foreach (float y in new[] { 0.82f, 1.06f }) m.Box(At(0, y, z), 3.05f, 0.07f, 0.12f, yaw, plankWood);
            for (int i = 0; i < 4; i++) m.Box(At(-1.42f + i * 0.95f, 0.7f, z), 0.09f, 0.09f, 0.52f, yaw, darkWood);
        }
        foreach (float y in new[] { 0.82f, 1.04f }) m.Box(At(1.48f, y, 0), 0.08f, 1.44f, 0.12f, yaw, plankWood);
        // Front shafts resting forward.
        foreach (float z in new[] { -0.42f, 0.42f })
            m.Frustum(At(1.5f, 0.62f, z), At(2.55f, 0.34f, z), 0.045f, 0.035f, 5, darkWood, r);
        m.Box(At(2.35f, 0.36f, 0), 0.07f, 0.92f, 0.07f, yaw, darkWood);
        // Open-ended arched canvas tilt over the front two-thirds (three curved hoop facets + dark hoop ribs).
        float x0 = -0.35f, x1 = 1.42f;
        float[] hoopZ = { -0.74f, -0.58f, -0.22f, 0.22f, 0.58f, 0.74f };
        float[] hoopY = { 1.12f, 1.66f, 2.02f, 2.02f, 1.66f, 1.12f };
        for (int i = 0; i < hoopZ.Length - 1; i++)
        {
            Vector3 p00 = At(x0, hoopY[i], hoopZ[i]), p01 = At(x1, hoopY[i], hoopZ[i]);
            Vector3 p10 = At(x0, hoopY[i + 1], hoopZ[i + 1]), p11 = At(x1, hoopY[i + 1], hoopZ[i + 1]);
            var mid = At((x0 + x1) / 2, 1.1f, 0);
            var col = i is 0 or 4 ? canvasShade : canvas;
            m.Tri(p00, p01, p11, col, mid); m.Tri(p00, p11, p10, col, mid);
        }
        foreach (float hx in new[] { x0, (x0 + x1) / 2, x1 })
            for (int i = 0; i < hoopZ.Length - 1; i++)
                m.Frustum(At(hx, hoopY[i], hoopZ[i]), At(hx, hoopY[i + 1], hoopZ[i + 1]), 0.04f, 0.04f, 5, darkWood, r);
        // Rear cargo: supply barrels with iron hoops + arrow bundles in a wooden chest.
        foreach (var (bx, bz) in new[] { (-1.15f, -0.36f), (-1.15f, 0.34f) })
        {
            m.Frustum(At(bx, 0.72f, bz), At(bx, 1.38f, bz), 0.26f, 0.24f, 8, plankWood, r, capBottom: true);
            m.Frustum(At(bx, 0.86f, bz), At(bx, 0.92f, bz), 0.27f, 0.27f, 8, Iron, r);
            m.Frustum(At(bx, 1.22f, bz), At(bx, 1.28f, bz), 0.26f, 0.26f, 8, Iron, r);
        }
        m.Box(At(-0.66f, 0.72f, 0), 0.56f, 1.0f, 0.38f, yaw, darkWood);
        for (int i = 0; i < 6; i++)
        {
            var foot = At(-0.66f + (i % 2 - 0.5f) * 0.22f, 0.78f, (i / 2 - 1) * 0.32f);
            var tip = foot + ax * -0.18f + Vector3.Up * 0.72f + az * ((i % 2 - 0.5f) * 0.14f);
            m.Frustum(foot, tip, 0.03f, 0.025f, 4, new Color(172, 146, 98), r);
            m.Frustum(tip - Vector3.Up * 0.08f, tip + Vector3.Up * 0.04f, 0.045f, 0.02f, 4, Style.Sides[0].Trim, r);
        }
    }

    /// A field village's house, one of several builds: thatched cottage, tiled timber frame, stone under slate, a tall house with
    /// a lean-to; the big ones (scale over 1.15) are barns. The footprint stays inside what the sim holds solid.
    void TownHouse(Mesh m, Vector3 b, float s, Random r, float facing = 0)
    {
        m.Tag = Vector2.Zero;
        float yaw = r.Next(4) * MathHelper.PiOver2;
        if (facing != 0) yaw = facing; // a field village's houses face their street
        var ax = new Vector3(MathF.Cos(yaw), 0, MathF.Sin(yaw)); var az = new Vector3(-ax.Z, 0, ax.X);
        if (FieldCountry && t.Params.Name is "Oasis" or "Desert" or "Badlands") // flat roofs of mud brick
        {
            var brick = Jitter(new Color(188, 148, 102), r, 0.1f);
            float w = 4.4f * s, d = 3.4f * s, h = (2.4f + (r.Next(3) == 0 ? 1.1f : 0)) * s;
            m.Box(b - Vector3.Up * 0.2f, w, d, h + 0.2f, yaw, brick);
            m.Box(b + Vector3.Up * h, w + 0.2f, d + 0.2f, 0.28f * s, yaw, Jitter(new Color(205, 170, 124), r, 0.08f));
            if (r.Next(2) == 0) m.Box(b - ax * (w * 0.2f) + Vector3.Up * (h + 0.28f * s), w * 0.45f, d * 0.7f, 1.2f * s, yaw, brick);
            m.Box(b + az * (d / 2 + 0.02f), 0.9f * s, 0.08f, 1.6f * s, yaw, new Color(84, 58, 40));
            var dark = new Color(66, 48, 36);
            foreach (float side in new[] { -1f, 1f })
            {
                m.Box(b + az * (d / 2 + 0.02f) + ax * (side * w * 0.3f) + Vector3.Up * (1.2f * s), 0.5f * s, 0.06f, 0.6f * s, yaw, dark);
                m.Box(b - az * (d / 2 + 0.02f) + ax * (side * w * 0.25f) + Vector3.Up * (1.2f * s), 0.5f * s, 0.06f, 0.6f * s, yaw, dark);
                m.Box(b + ax * (side * (w / 2 + 0.02f)) + Vector3.Up * (1.3f * s), 0.06f, 0.5f * s, 0.55f * s, yaw, dark);
            }
            for (int i = -3; i <= 3; i++) m.Box(b + az * (d / 2 + 0.18f) + ax * (i * w * 0.13f) + Vector3.Up * (h - 0.45f * s), 0.16f, 0.4f, 0.16f, yaw, dark); // roof beams standing out
            if (r.Next(3) == 0) m.Blob(b + ax * (w * 0.15f) + Vector3.Up * (h + 0.25f * s), new Vector3(1.2f, 1.0f, 1.2f) * s, Jitter(new Color(214, 190, 150), r, 0.06f), r, 0.04f); // a dome
            else if (r.Next(2) == 0) m.Box(b + az * (d / 2 + 0.75f) + Vector3.Up * (1.85f * s), 1.9f * s, 1.5f, 0.1f, yaw, Jitter(r.Next(2) == 0 ? new Color(160, 60, 48) : new Color(60, 92, 128), r, 0.1f)); // an awning
            return;
        }
        if (s > 1.15f) // a barn: long, low, dark boards, deep thatch and great doors
        {
            House(m, b, 4.9f * s, 3.5f * s, 2.3f * s, yaw, Jitter(new Color(118, 92, 66), r, 0.08f), Jitter(Thatch, r, 0.1f));
            m.Box(b + az * (1.77f * s), 1.9f * s, 0.12f, 2.0f * s, yaw, Jitter(new Color(70, 50, 34), r, 0.06f));
            return;
        }
        switch (r.Next(4))
        {
            case 0: House(m, b, 4.3f * s, 3.2f * s, 2.1f * s, yaw, Jitter(Wattle, r, 0.1f), Jitter(Thatch, r, 0.12f)); break;
            case 1: House(m, b, 4.5f * s, 3.4f * s, 2.8f * s, yaw, Jitter(new Color(204, 192, 166), r, 0.08f), Jitter(Tile, r, 0.12f)); break;
            case 2: House(m, b, 4.8f * s, 3.1f * s, 2.4f * s, yaw, Jitter(Stone, r, 0.1f), Jitter(Slate, r, 0.1f)); break;
            default:
                House(m, b - ax * (0.5f * s), 3.4f * s, 3.3f * s, 3.7f * s, yaw, Jitter(new Color(188, 164, 128), r, 0.1f), Jitter(new Color(112, 78, 52), r, 0.12f));
                House(m, b + ax * (1.9f * s), 1.6f * s, 2.6f * s, 1.6f * s, yaw, Jitter(Wattle, r, 0.1f), Jitter(Thatch, r, 0.1f));
                break;
        }
        if (r.Next(2) == 0) Chimney(m, b, 3.4f * s, 2.6f * s, yaw);
        if (r.Next(3) == 0) // a woodpile against the end wall
            for (int i = 0; i < 4; i++) m.Box(b - az * (1.9f * s) + ax * ((i - 1.5f) * 0.45f), 0.4f, 0.5f, 0.55f - 0.08f * (i % 2), yaw, Jitter(new Color(128, 96, 62), r, 0.12f));
    }

    /// A tower house (HD5): a tall square keep under a pitched roof, a turret on one corner, and a low walled yard (barmkin)
    /// with a byre against its wall.
    static void TowerHouse(Mesh m, Vector3 b, float s, Random r)
    {
        m.Tag = Vector2.Zero;
        float yaw = r.Next(4) * MathHelper.PiOver2, h = 2.5f * s;
        var ax = new Vector3(MathF.Cos(yaw), 0, MathF.Sin(yaw)); var az = new Vector3(-ax.Z, 0, ax.X);
        var keep = b - ax * 0.5f * s;
        m.Box(keep - Vector3.Up * 0.3f * s, 1.4f * s, 1.4f * s, h + 0.3f * s, yaw, Jitter(Stone, r, 0.05f));
        m.Gable(keep + Vector3.Up * h, 1.5f * s, 1.5f * s, 0.9f * s, yaw, Slate);
        var turret = keep + (ax + az) * 0.7f * s;
        m.Frustum(turret + Vector3.Up * h * 0.55f, turret + Vector3.Up * (h + 0.3f * s), 0.32f * s, 0.32f * s, 8, Stone, r);
        m.Frustum(turret + Vector3.Up * (h + 0.3f * s), turret + Vector3.Up * (h + 0.9f * s), 0.4f * s, 0, 8, Slate, r, capBottom: true);
        // The barmkin: a low wall round a yard beside the keep, open at the gate.
        var yard = b + ax * 0.9f * s;
        float wh = 0.55f * s, yh = 1.1f * s;
        m.Box(yard + az * yh - Vector3.Up * 0.3f * s, 2 * yh, 0.25f * s, wh + 0.3f * s, yaw, Stone);
        m.Box(yard - az * yh - Vector3.Up * 0.3f * s, 2 * yh, 0.25f * s, wh + 0.3f * s, yaw, Stone);
        m.Box(yard + ax * yh + az * 0.65f * yh - Vector3.Up * 0.3f * s, 0.25f * s, 0.7f * yh, wh + 0.3f * s, yaw, Stone);
        m.Box(yard + ax * yh - az * 0.65f * yh - Vector3.Up * 0.3f * s, 0.25f * s, 0.7f * yh, wh + 0.3f * s, yaw, Stone);
        var byre = yard + az * 0.55f * s;
        m.Box(byre - Vector3.Up * 0.2f * s, 1.3f * s, 0.7f * s, 0.6f * s, yaw, Jitter(Wattle, r, 0.08f));
        m.Gable(byre + Vector3.Up * 0.4f * s, 1.3f * s, 0.7f * s, 0.4f * s, yaw, Jitter(Thatch, r, 0.08f));
    }

    /// A great castle (HD5): a curtain wall with round towers and a gatehouse round today's castle, and a big keep with
    /// corner turrets in the middle.
    static void GreatCastle(Mesh m, Vector3 b, float s, Random r)
    {
        m.Tag = Vector2.Zero;
        float h = 1.1f * s, half = 3.4f * s, yaw = r.Next(4) * MathHelper.PiOver2;
        for (int i = 0; i < 4; i++)
        {
            float a = yaw + i * MathHelper.PiOver2;
            var dir = new Vector3(MathF.Cos(a), 0, MathF.Sin(a));
            var side = new Vector3(-dir.Z, 0, dir.X);
            if (i == 0)
            {
                // The gate side: two stretches of wall and a gatehouse between two drum towers.
                foreach (int k in new[] { -1, 1 })
                {
                    m.Box(b + dir * half + side * k * half * 0.6f - Vector3.Up * 0.3f * s, 0.8f * half, 0.4f * s, h + 0.3f * s, a + MathHelper.PiOver2, Stone);
                    var drum = b + dir * half + side * k * 0.75f * s;
                    m.Frustum(drum - Vector3.Up * 0.3f * s, drum + Vector3.Up * h * 1.7f, 0.5f * s, 0.46f * s, 8, Stone, r);
                    m.Frustum(drum + Vector3.Up * h * 1.7f, drum + Vector3.Up * h * 2.4f, 0.58f * s, 0, 8, Slate, r, capBottom: true);
                }
                m.Box(b + dir * half - Vector3.Up * 0.3f * s, 1.0f * s, 0.9f * s, h * 1.5f + 0.3f * s, a + MathHelper.PiOver2, Jitter(Stone, r, 0.04f));
            }
            else m.Box(b + dir * half - Vector3.Up * 0.3f * s, 2 * half, 0.4f * s, h + 0.3f * s, a + MathHelper.PiOver2, Stone);
            var corner = b + new Vector3(MathF.Cos(a + MathHelper.PiOver4), 0, MathF.Sin(a + MathHelper.PiOver4)) * half * 1.414f;
            m.Frustum(corner - Vector3.Up * 0.3f * s, corner + Vector3.Up * h * 1.7f, 0.6f * s, 0.55f * s, 8, Stone, r);
            m.Frustum(corner + Vector3.Up * h * 1.7f, corner + Vector3.Up * h * 2.4f, 0.7f * s, 0, 8, Slate, r, capBottom: true);
        }
        Castle(m, b, s * 0.85f, r, keep: false); // the inner ward
        m.Box(b - Vector3.Up * 0.3f * s, 2.0f * s, 2.0f * s, h * 3.0f, yaw, Jitter(Stone, r, 0.05f)); // the great keep
        m.Gable(b + Vector3.Up * (h * 3.0f - 0.3f * s), 2.1f * s, 2.1f * s, 1.0f * s, yaw, Slate);
        for (int i = 0; i < 4; i++)
        {
            float a = yaw + MathHelper.PiOver4 + i * MathHelper.PiOver2;
            var t = b + new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * 1.414f * s;
            m.Frustum(t + Vector3.Up * h * 2.2f, t + Vector3.Up * h * 3.3f, 0.26f * s, 0.26f * s, 6, Stone, r);
            m.Frustum(t + Vector3.Up * h * 3.3f, t + Vector3.Up * h * 3.8f, 0.32f * s, 0, 6, Slate, r, capBottom: true);
        }
    }

    static void Castle(Mesh m, Vector3 b, float s, Random r, bool keep = true)
    {
        m.Tag = Vector2.Zero;
        float h = 1.3f * s, half = 1.8f * s;
        for (int i = 0; i < 4; i++)
        {
            float a = i * MathHelper.PiOver2;
            var dir = new Vector3(MathF.Cos(a), 0, MathF.Sin(a));
            m.Box(b + dir * half - Vector3.Up * 0.3f * s, 2 * half, 0.4f * s, h + 0.3f * s, a + MathHelper.PiOver2, Stone);
            var corner = b + new Vector3(MathF.Cos(a + MathHelper.PiOver4), 0, MathF.Sin(a + MathHelper.PiOver4)) * half * 1.414f;
            m.Frustum(corner - Vector3.Up * 0.3f * s, corner + Vector3.Up * h * 1.6f, 0.5f * s, 0.46f * s, 8, Stone, r);
            m.Frustum(corner + Vector3.Up * h * 1.48f, corner + Vector3.Up * h * 1.64f, 0.52f * s, 0.54f * s, 8, Timber, r);
            m.Frustum(corner + Vector3.Up * h * 1.64f, corner + Vector3.Up * h * 2.35f, 0.62f * s, 0, 8, Slate, r, capBottom: true);
        }
        if (!keep) return;
        m.Box(b - Vector3.Up * 0.3f * s, 1.5f * s, 1.5f * s, h * 2.2f, 0, Jitter(Stone, r, 0.05f)); // keep
        m.Gable(b + Vector3.Up * (h * 2.2f - 0.3f * s), 1.6f * s, 1.6f * s, 0.8f * s, 0, Slate);
    }

    void Grass(Mesh m)
    {
        if (!t.Grass) return;
        var r = new Random(t.Seed + 13);
        const int count = 17000; // clumps of tufts, short and close to the ground's own colour
        var flowers = new[] { new Color(236, 214, 80), new Color(240, 240, 232), new Color(176, 120, 200) };
        var buckets = new Dictionary<(int, int), Mesh>();
        for (int i = 0; i < count; i++)
        {
            float a = r.NextSingle() * MathF.Tau, d = MathF.Sqrt(r.NextSingle()) * 150;
            var p = new Vector2(MathF.Cos(a), MathF.Sin(a)) * d;
            if (t.RoadDist(p) < 2.6f) continue;
            if (t.Wall is { } fort && (fort.InsideOuter(p) || fort.InDitch(p) || Fortress.PolyDist(fort.OuterRing, p) < 6 + r.NextSingle() * 26)) continue; // trodden bare
            if (t.Params.Look == GroundLook.Sand && r.Next(8) > 0) continue; // a rare dry tuft in the desert
            if (t.Params.Look != GroundLook.Green || t.Layout == FieldLayout.Shore) // no tufts on sand or in the sea; frost lets few through
                if (t.GroundAt(p) is GroundKind.Sand or GroundKind.Water or GroundKind.Ford || t.Params.Look == GroundLook.Frost && r.Next(3) > 0) continue;
            var key = ((int)MathF.Floor(p.X / 48), (int)MathF.Floor(p.Y / 48));
            if (!buckets.TryGetValue(key, out var gm)) buckets[key] = gm = new Mesh();
            var ground = GroundColor(p);
            var baseCol = new Color(ground * 0.9f);
            var tip = new Color(Vector3.Lerp(ground, ground.Y > ground.X ? new Vector3(0.62f, 0.72f, 0.36f) : ground * 1.25f, 0.5f));
            int tufts = 2 + r.Next(3);
            for (int c = 0; c < tufts; c++)
            {
                var q = c == 0 ? p : p + new Vector2(r.NextSingle() - 0.5f, r.NextSingle() - 0.5f) * 1.1f;
                var b = new Vector3(q.X, t.Height(q) - 0.02f, q.Y);
                for (int k = 0; k < 3; k++)
                {
                    float ang = r.NextSingle() * MathF.Tau, w = 0.02f + r.NextSingle() * 0.025f, h = 0.1f + r.NextSingle() * 0.17f;
                    var side = new Vector3(MathF.Cos(ang), 0, MathF.Sin(ang)) * w;
                    var lean = new Vector3(r.NextSingle() - 0.5f, 0, r.NextSingle() - 0.5f) * 0.25f;
                    var o = new Vector3(r.NextSingle() - 0.5f, 0, r.NextSingle() - 0.5f) * 0.25f;
                    gm.TriUp(b + o - side, b + o + side, b + o + Vector3.Up * h + lean, baseCol, baseCol, tip);
                }
            }
            var b0 = new Vector3(p.X, t.Height(p) - 0.02f, p.Y);
            if (r.Next(14) == 0)
            {
                var top = b0 + Vector3.Up * (0.3f + r.NextSingle() * 0.15f);
                var col = flowers[r.Next(flowers.Length)];
                float f = 0.035f;
                gm.TriUp(top + new Vector3(-f, 0, 0), top + new Vector3(f, 0, 0), top + new Vector3(0, f, 0), col, col, col, 0.9f);
                gm.TriUp(top + new Vector3(0, 0, -f), top + new Vector3(0, 0, f), top + new Vector3(0, f, 0), col, col, col, 0.9f);
            }
        }
        foreach (var gm in buckets.Values)
        {
            if (gm.V.Count == 0) continue;
            int start = m.V.Count;
            m.V.AddRange(gm.V);
            var min = new Vector3(float.MaxValue); var max = new Vector3(float.MinValue);
            for (int i = start; i < m.V.Count; i++) { min = Vector3.Min(min, m.V[i].Position); max = Vector3.Max(max, m.V[i].Position); }
            grassTiles.Add((start, (m.V.Count - start) / 3, new BoundingBox(min - new Vector3(1.5f), max + new Vector3(1.5f))));
        }
    }

    /// Beyond the campaign map's edge: the country goes on, rolling then rising into a far range of rock and snow that fades
    /// into the haze, so the world does not end in the sky's colour. The inner ring meets the terrain's own edge.
    void Skirt(Mesh m)
    {
        // The land runs on past the map's edge: low rolling country first, rising slowly into a far range that fades into
        // the haze, smooth-shaded so it reads as land going on rather than a wall (the grounded look, WL4b).
        const int Rings = 12, Around = 64;
        float half = t.Half - 0.5f;
        int n = Around * 4;
        var pts = new Vector3[Rings + 1, n];
        var dist = new float[Rings + 1];
        for (int i = 0; i < n; i++)
        {
            int side = i / Around;
            float u = (i % Around) / (float)Around * 2 - 1;
            var edge = side switch { 0 => new Vector2(u, -1), 1 => new Vector2(1, u), 2 => new Vector2(-u, 1), _ => new Vector2(-1, -u) } * half;
            var outward = Vector2.Normalize(edge);
            float h0 = t.Height(edge);
            pts[0, i] = new Vector3(edge.X, h0, edge.Y);
            for (int k = 1; k <= Rings; k++)
            {
                float d = k * k * 9 + k * 25;
                dist[k] = d;
                var p = edge + outward * d;
                float s = MathHelper.SmoothStep(0, 1, Math.Clamp((d - 60) / 900, 0, 1));
                float roll = (Terrain.Noise(p.X * 0.03f, p.Y * 0.03f, t.Seed + 24) - 0.5f) * 6 * MathF.Min(1, d / 120);
                float peak = Terrain.Noise(p.X * 0.008f, p.Y * 0.008f, t.Seed + 22) * 110 + Terrain.Noise(p.X * 0.03f, p.Y * 0.03f, t.Seed + 23) * 28;
                pts[k, i] = t.SeaLevel is float sea // a sea map: open sea floor out to the horizon (World.Water.cs `Sea`)
                    ? new Vector3(p.X, MathF.Min(h0, sea - 6) + roll * 0.2f, p.Y)
                    : new Vector3(p.X, MathHelper.Lerp(h0, h0 * 0.75f, MathF.Min(1, d / 200)) + roll + 0.03f * d + peak * s, p.Y);
            }
        }
        Vector3 Normal(int k, int i)
        {
            int kk = Math.Min(k + 1, Rings), kp = Math.Max(k - 1, 0);
            var across = pts[k, (i + 1) % n] - pts[k, (i + n - 1) % n];
            var outv = pts[kk, i] - pts[kp, i];
            var nn = Vector3.Normalize(Vector3.Cross(outv, across));
            return nn.Y < 0 ? -nn : nn;
        }
        var haze = new Color(150, 162, 180);
        var edgeColour = new Color[n];
        for (int i = 0; i < n; i++) edgeColour[i] = new Color(GroundColor(new Vector2(pts[0, i].X, pts[0, i].Z)));
        Color Col(int k, int i, Vector3 nn)
        {
            var q = pts[k, i];
            float rise = q.Y - pts[0, i].Y;
            var near = edgeColour[i];
            var hill = Color.Lerp(near, new Color(92, 104, 66), Math.Clamp(dist[k] / 300, 0, 1));
            var c = Color.Lerp(hill, new Color(112, 108, 100), Math.Clamp((1 - nn.Y) * 3 - 0.4f + rise / 160, 0, 1)); // rock on steep, high ground
            if (q.Y > 95 + Terrain.Noise(q.X * 0.02f, q.Z * 0.02f, t.Seed + 25) * 25) c = new Color(228, 232, 238);
            return Color.Lerp(c, haze, MathF.Min(0.82f, dist[k] / 1500));
        }
        m.Tag = Vector2.Zero;
        for (int k = 0; k < Rings; k++)
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                void V(int kk, int ii) { var nn = Normal(kk, ii); m.Raw(pts[kk, ii], nn, Col(kk, ii, nn), Vector2.Zero); }
                V(k, i); V(k, j); V(k + 1, j);
                V(k, i); V(k + 1, j); V(k + 1, i);
            }
    }

    /// Flat-shaded triangle soup with a few low-poly primitives.
    internal sealed partial class Mesh
    {
        public readonly List<VertexPNCT> V = new();
        public Vector2 Tag; // goes in the UV of foliage: (wind sway, leafiness) for the world shader
        /// Where the chimneys built into this mesh smoke (gathered into `World.Chimneys`).
        public readonly List<Vector3> Chimneys = new();
        /// Where fires built into this mesh burn (a siege camp's, a raided village's): they always smoke (`World.Fires`).
        public readonly List<Vector3> Fires = new();

        /// Lay another mesh (a tile built on its own) onto this one; its tag carries on as if built here.
        public void Append(Mesh other)
        {
            V.AddRange(other.V);
            Chimneys.AddRange(other.Chimneys);
            if (other.V.Count > 0) Tag = other.Tag;
        }

        /// One vertex with its own normal and UV (ribbons: roads, and water whose UV tells the shader where it flows).
        public void Raw(Vector3 p, Vector3 n, Color c, Vector2 uv) => V.Add(new(p, n, c, uv));
        static readonly int[] IcoFaces =
        {
            0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
            3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
        };
        static readonly (Vector3[] P, int[] F) Sphere = Icosphere();

        /// A triangle with its own face normal, flipped to point away from `center` (so closed shapes light from outside).
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color col, Vector3 center)
        {
            var n = Vector3.Cross(b - a, c - a);
            if (n.LengthSquared() < 1e-12f) n = Vector3.Up; else n.Normalize();
            if (Vector3.Dot(n, (a + b + c) / 3 - center) < 0) n = -n;
            V.Add(new(a, n, col, Tag)); V.Add(new(b, n, col, Tag)); V.Add(new(c, n, col, Tag));
        }

        /// A triangle lit as if facing up (grass blades look the same from both sides).
        /// Rooted at a and b (no sway), free at c (sways `tipSway`): grass blades and flowers.
        public void TriUp(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc, float tipSway = 1)
        {
            V.Add(new(a, Vector3.Up, ca, new Vector2(0, 1))); V.Add(new(b, Vector3.Up, cb, new Vector2(0, 1))); V.Add(new(c, Vector3.Up, cc, new Vector2(tipSway, 1)));
        }

        /// A box standing on `c` (bottom centre): w along its yaw, d across, h tall. No bottom face.
        public void Box(Vector3 c, float w, float d, float h, float yaw, Color col)
        {
            var ax = new Vector3(MathF.Cos(yaw), 0, MathF.Sin(yaw)) * w / 2;
            var az = new Vector3(-MathF.Sin(yaw), 0, MathF.Cos(yaw)) * d / 2;
            var up = Vector3.Up * h;
            Vector3 p0 = c - ax - az, p1 = c + ax - az, p2 = c + ax + az, p3 = c - ax + az, mid = c + up / 2;
            void Quad(Vector3 a, Vector3 b2, Vector3 c2, Vector3 d2) { Tri(a, b2, c2, col, mid); Tri(a, c2, d2, col, mid); }
            Quad(p0, p1, p1 + up, p0 + up); Quad(p1, p2, p2 + up, p1 + up); Quad(p2, p3, p3 + up, p2 + up); Quad(p3, p0, p0 + up, p3 + up);
            Quad(p0 + up, p1 + up, p2 + up, p3 + up);
        }

        /// A gable roof on top of a w x d footprint at `c`, ridge `h` above it, running along the yaw.
        public void Gable(Vector3 c, float w, float d, float h, float yaw, Color col)
        {
            var ax = new Vector3(MathF.Cos(yaw), 0, MathF.Sin(yaw)) * w / 2;
            var az = new Vector3(-MathF.Sin(yaw), 0, MathF.Cos(yaw)) * d / 2;
            var up = Vector3.Up * h;
            Vector3 p0 = c - ax - az, p1 = c + ax - az, p2 = c + ax + az, p3 = c - ax + az, r0 = c - ax + up, r1 = c + ax + up, mid = c + up * 0.3f;
            Tri(p0, p1, r1, col, mid); Tri(p0, r1, r0, col, mid);
            Tri(p3, p2, r1, col, mid); Tri(p3, r1, r0, col, mid);
            var gable = new Color(col.ToVector3() * 0.8f);
            Tri(p0, p3, r0, gable, mid); Tri(p1, p2, r1, gable, mid);
        }

        /// A tapered prism from a to b (r1 = 0 makes a cone).
        public void Frustum(Vector3 a, Vector3 b, float r0, float r1, int sides, Color col, Random rng, bool capBottom = false)
        {
            float rot = rng.NextSingle() * MathF.Tau;
            var center = (a + b) / 2;
            for (int i = 0; i < sides; i++)
            {
                float a0 = rot + i * MathF.Tau / sides, a1 = rot + (i + 1) * MathF.Tau / sides;
                Vector3 d0 = new(MathF.Cos(a0), 0, MathF.Sin(a0)), d1 = new(MathF.Cos(a1), 0, MathF.Sin(a1));
                var c = Jitter(col, rng, 0.06f);
                Tri(a + d0 * r0, a + d1 * r0, b + d0 * r1, c, center);
                if (r1 > 0) Tri(a + d1 * r0, b + d1 * r1, b + d0 * r1, c, center);
                if (capBottom) Tri(a, a + d1 * r0, a + d0 * r0, new Color(col.ToVector3() * 0.7f), b);
            }
        }

        /// A lumpy squashed sphere (subdivided icosahedron with jittered radius), each face shaded a little differently.
        public void Blob(Vector3 c, Vector3 size, Color col, Random rng, float lump)
        {
            var (pts, faces) = Sphere;
            var p = new Vector3[pts.Length];
            for (int i = 0; i < pts.Length; i++) p[i] = c + pts[i] * size * (1 + (rng.NextSingle() * 2 - 1) * lump);
            if (Tag.Y >= 0.5f) // leaves: normals from the crown's centre, so a canopy shades round and soft, not faceted
            {
                var inv = new Vector3(1 / (size.X * size.X), 1 / (size.Y * size.Y), 1 / (size.Z * size.Z));
                for (int f = 0; f < faces.Length; f += 3)
                {
                    var fc = Jitter(col, rng, 0.04f);
                    for (int k = 0; k < 3; k++) { var q = p[faces[f + k]]; V.Add(new(q, Vector3.Normalize((q - c) * inv), fc, Tag)); }
                }
                return;
            }
            for (int f = 0; f < faces.Length; f += 3)
                Tri(p[faces[f]], p[faces[f + 1]], p[faces[f + 2]], Jitter(col, rng, 0.07f), c);
        }

        /// A cheap `Blob`: the bare icosahedron, 20 faces (the map's small cover, World.Dress.cs). Leaves shade round, as a blob's do.
        public void Lump(Vector3 c, Vector3 size, Color col, Random rng, float lump)
        {
            Span<Vector3> p = stackalloc Vector3[12]; // the icosphere's first twelve points are the icosahedron's
            for (int i = 0; i < 12; i++) p[i] = c + Sphere.P[i] * size * (1 + (rng.NextSingle() * 2 - 1) * lump);
            var inv = new Vector3(1 / (size.X * size.X), 1 / (size.Y * size.Y), 1 / (size.Z * size.Z));
            for (int f = 0; f < IcoFaces.Length; f += 3)
            {
                var fc = Jitter(col, rng, 0.05f);
                if (Tag.Y < 0.5f) { Tri(p[IcoFaces[f]], p[IcoFaces[f + 1]], p[IcoFaces[f + 2]], fc, c); continue; }
                for (int k = 0; k < 3; k++) { var q = p[IcoFaces[f + k]]; V.Add(new(q, Vector3.Normalize((q - c) * inv), fc, Tag)); }
            }
        }

        static (Vector3[], int[]) Icosphere()
        {
            float g = (1 + MathF.Sqrt(5)) / 2;
            var pts = new List<Vector3>
            {
                new(-1, g, 0), new(1, g, 0), new(-1, -g, 0), new(1, -g, 0), new(0, -1, g), new(0, 1, g),
                new(0, -1, -g), new(0, 1, -g), new(g, 0, -1), new(g, 0, 1), new(-g, 0, -1), new(-g, 0, 1),
            };
            for (int i = 0; i < pts.Count; i++) pts[i] = Vector3.Normalize(pts[i]);
            var faces = IcoFaces;
            var mid = new Dictionary<(int, int), int>();
            int Mid(int a, int b)
            {
                var key = a < b ? (a, b) : (b, a);
                if (mid.TryGetValue(key, out int i)) return i;
                pts.Add(Vector3.Normalize(pts[a] + pts[b]));
                return mid[key] = pts.Count - 1;
            }
            var sub = new List<int>();
            for (int f = 0; f < faces.Length; f += 3)
            {
                int a = faces[f], b = faces[f + 1], c = faces[f + 2], ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                sub.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
            }
            return (pts.ToArray(), sub.ToArray());
        }
    }
}
