using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ironfield;

/// Graphics quality: High = shaders, sun shadows and post; Medium = shaders and post, no shadows;
/// Low = the original fixed-function effects (also the fallback if the GLSL shaders fail on a driver).
public enum Quality { High, Medium, Low }

/// The shader pipeline: GLSL effects from Shaders/ (see GlslEffect), the sun's shadow map, the off-screen scene target
/// and the post pass. Light and fog values come from the design tokens so the shaded and plain paths match.
sealed class Shading : IDisposable
{
    /// One cascade's side in texels. The shadow map holds `Cascades` of them in a row: near, middle, far.
    public const int Cascades = 3;
    public int ShadowSize { get; private set; } = 2048;
    static readonly float[] CascadeScale = { 0.4f, 1f, 2.8f }; // each cascade's width as a share of the size asked of AimSun
    public static Vector3 SunColor => Ironfield.Sky.SunColor;
    public static Vector3 SkyColor => Ironfield.Sky.SkyColor;
    public static Vector3 GroundColor => Ironfield.Sky.GroundColor;
    public static readonly Vector2 SpriteLight = new(1.05f, 0.62f); // sprite brightness: sky part, sun part (lit ~1.0, shade ~0.5)
    public static readonly Vector4 Wind = new(0.8f, 0.6f, 0.12f, 0.25f); // direction xz, strength, steady lean

    public readonly Effect Vfx, World, Sprite, Sky, Post, Bloom, Unit3D, InstancedUnit3D, SkinnedUnit3D, PixelPost;
    public readonly Texture2D WhiteTex, HumanTex;
    /// The monsters' painted textures (docs/BLOCKBENCH_REMAKE_PLAN.md), a multiply over the palette: mid grey = unchanged.
    public readonly Texture2D PaintedTex;
    /// The banners' pictures (BannerAtlas.cs).
    public readonly BannerAtlas Cloths;
    public RenderTarget2D ShadowMap { get; private set; } = null!;
    public Matrix LightView, LightViewProj;
    public Vector3 LightEye;
    RenderTarget2D? scene, pixelScene, pixelNormDepth;
    int pixelTargetW, pixelTargetH;
    readonly GraphicsDevice gd;
    readonly VertexBuffer quadVb;
    static readonly VertexPositionTexture[] QuadVerts =
    {
        new(new Vector3(-1, 1, 0), new Vector2(0, 0)), new(new Vector3(1, 1, 0), new Vector2(1, 0)), new(new Vector3(-1, -1, 0), new Vector2(0, 1)),
        new(new Vector3(1, 1, 0), new Vector2(1, 0)), new(new Vector3(1, -1, 0), new Vector2(1, 1)), new(new Vector3(-1, -1, 0), new Vector2(0, 1)),
    };

    void DrawQuad() { gd.SetVertexBuffer(quadVb); gd.DrawPrimitives(PrimitiveType.TriangleList, 0, 2); }

    static readonly DepthStencilState DepthWrite = new() { DepthBufferEnable = true, DepthBufferWriteEnable = true, DepthBufferFunction = CompareFunction.Always };
    static readonly SamplerState ShadowSampler = new() { Filter = TextureFilter.Point, AddressU = TextureAddressMode.Clamp, AddressV = TextureAddressMode.Clamp };
    static readonly SamplerState GroundSampler = new() { Filter = TextureFilter.Linear, AddressU = TextureAddressMode.Clamp, AddressV = TextureAddressMode.Clamp };
    static readonly SamplerState DetailSampler = new() { Filter = TextureFilter.LinearMipPoint, AddressU = TextureAddressMode.Wrap, AddressV = TextureAddressMode.Wrap };

    static string Source(string file)
    {
        foreach (var dir in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
        {
            var p = Path.Combine(dir, "Shaders", file);
            if (File.Exists(p)) return File.ReadAllText(p);
        }
        throw new FileNotFoundException("shader not found", file);
    }

    /// The painted atlas at its full 8x16 cells: packs from before 2026-11-30 carry only the top half.
    static Texture2D FullAtlas(GraphicsDevice gd, Texture2D tex)
    {
        if (tex.Height >= tex.Width * 2) return tex;
        var px = new Color[tex.Width * tex.Height];
        tex.GetData(px);
        var full = new Texture2D(gd, tex.Width, tex.Width * 2);
        full.SetData(0, new Rectangle(0, 0, tex.Width, tex.Height), px, 0, px.Length);
        tex.Dispose();
        return full;
    }

    public Shading(GraphicsDevice gd)
    {
        this.gd = gd;
        string common = Source("common.glsl");
        var lit = new[]
        {
            Uniform.Mat4("ViewProj"), Uniform.Mat4("LightViewProj"), Uniform.Vec3("CameraPos"), Uniform.Vec3("SunDir"), Uniform.Vec3("SunColor"),
            Uniform.Vec3("SkyColor"), Uniform.Vec3("Zenith"), Uniform.Vec3("GroundColor"), Uniform.Vec3("FogColor"), Uniform.Vec4("FogParams"), Uniform.Vec4("MapFog"), Uniform.Vec4("War"), Uniform.Vec4("ShadowParams"),
            Uniform.Mat4("Cascade0"), Uniform.Mat4("Cascade1"), Uniform.Mat4("Cascade2"), Uniform.Vec4("ShadowBias"),
            Uniform.Float("Time"), Uniform.Vec4("Wind"), Uniform.Vec2("SpriteLight"), Uniform.Vec4("Field"), Uniform.Vec4("Look"), Uniform.Vec4("Torch"), Uniform.Float("Cut"), Uniform.Vec4("CutEye"), Uniform.Vec4("Palette"),
            Uniform.Vec4("Reveal0"), Uniform.Vec4("Reveal1"), Uniform.Vec4("Reveal2"), Uniform.Vec4("Reveal3"),
            Uniform.Vec4("Reveal4"), Uniform.Vec4("Reveal5"), Uniform.Vec4("Reveal6"), Uniform.Vec4("Reveal7"),
            Uniform.Vec4("Glow0"), Uniform.Vec4("Glow1"), Uniform.Vec4("Glow2"), Uniform.Vec4("Glow3"),
            Uniform.Vec4("GlowCol0"), Uniform.Vec4("GlowCol1"), Uniform.Vec4("GlowCol2"), Uniform.Vec4("GlowCol3"),
            Uniform.Vec4("Lamp0"), Uniform.Vec4("Lamp1"), Uniform.Vec4("Lamp2"), Uniform.Vec4("Lamp3"), Uniform.Vec4("Lamp4"), Uniform.Vec4("Lamp5"), Uniform.Vec4("Lamp6"), Uniform.Vec4("Lamp7"),
            Uniform.Vec4("Fly0"), Uniform.Vec4("Fly1"), Uniform.Vec4("Fly2"), Uniform.Vec4("Fly3"), Uniform.Vec4("Fly4"), Uniform.Vec4("Fly5"), Uniform.Vec4("Fly6"), Uniform.Vec4("Fly7"), Uniform.Vec4("Fly8"), Uniform.Vec4("Fly9"), Uniform.Vec4("Fly10"), Uniform.Vec4("Fly11"), Uniform.Float("FlyReach"),
        };
        var shadowTex = new TextureSlot("ShadowMap", 1, ShadowSampler);

        World = GlslEffect.Create(gd, "world", common + Source("world.glsl"), lit,
            new[] { new TextureSlot("Detail", 0, DetailSampler), shadowTex, new TextureSlot("GroundMap", 2, GroundSampler), new TextureSlot("WarMap", 3, SamplerState.LinearClamp) },
            new[] { new Attribute("aPos", VertexElementUsage.Position), new Attribute("aNormal", VertexElementUsage.Normal),
                    new Attribute("aColor", VertexElementUsage.Color), new Attribute("aUV", VertexElementUsage.TextureCoordinate) },
            new GlslEffect.Technique("Terrain", "TERRAIN"), new GlslEffect.Technique("Foliage", "FOLIAGE"),
            new GlslEffect.Technique("TerrainShadow", "TERRAIN", "SHADOW"), new GlslEffect.Technique("FoliageShadow", "FOLIAGE", "SHADOW"),
            new GlslEffect.Technique("TerrainDepth", "TERRAIN", "DEPTH_ONLY"), new GlslEffect.Technique("FoliageDepth", "FOLIAGE", "DEPTH_ONLY"));

        Sprite = GlslEffect.Create(gd, "sprite", common + Source("sprite.glsl"), lit,
            new[] { new TextureSlot("Atlas", 0, SamplerState.PointClamp), shadowTex },
            new[] { new Attribute("aPos", VertexElementUsage.Position), new Attribute("aColor", VertexElementUsage.Color),
                    new Attribute("aUV", VertexElementUsage.TextureCoordinate) },
            new GlslEffect.Technique("Sprite"), new GlslEffect.Technique("SpriteShadow", "SHADOW"), new GlslEffect.Technique("SpriteSoft", "SOFT"));

        Sky = GlslEffect.Create(gd, "sky", Source("sky.glsl"),
            new[] { Uniform.Mat4("ViewProj"), Uniform.Vec3("SunDir"), Uniform.Vec3("SunColor"), Uniform.Vec3("Horizon"), Uniform.Vec3("Zenith"), Uniform.Float("Time"), Uniform.Vec2("Swirl"), Uniform.Float("Moon") },
            Array.Empty<TextureSlot>(), new[] { new Attribute("aPos", VertexElementUsage.Position) },
            new GlslEffect.Technique("Sky"));

        Vfx = GlslEffect.Create(gd, "vfx", Source("vfx.glsl"), // spell effects (Vfx.cs)
            new[] { Uniform.Mat4("ViewProj"), Uniform.Float("Time"), Uniform.Float("Pixel") },
            Array.Empty<TextureSlot>(),
            new[] { new Attribute("aPos", VertexElementUsage.Position), new Attribute("aColor", VertexElementUsage.Color),
                    new Attribute("aUV", VertexElementUsage.TextureCoordinate), new Attribute("aData", VertexElementUsage.TextureCoordinate, 1) },
            new GlslEffect.Technique("Vfx"));

        Post = GlslEffect.Create(gd, "post", Source("post.glsl"),
            new[] { Uniform.Vec2("Texel"), Uniform.Vec4("Grade"), Uniform.Vec4("Tint"), Uniform.Vec4("Awe"), Uniform.Vec4("Moment"), Uniform.Float("Time"), Uniform.Float("Warp"), Uniform.Vec2("MenTexel"), Uniform.Vec2("Smear"), Uniform.Vec4("Shock"), Uniform.Float("Bright"), Uniform.Vec4("Glare"), Uniform.Vec3("SunColor"), Uniform.Vec4("Immersion") },
            new[] { new TextureSlot("Scene", 0, SamplerState.LinearClamp), new TextureSlot("Men", 1, SamplerState.PointClamp),
                    new TextureSlot("BloomTex", 2, SamplerState.LinearClamp), new TextureSlot("ShaftTex", 3, SamplerState.LinearClamp) },
            new[] { new Attribute("aPos", VertexElementUsage.Position), new Attribute("aUV", VertexElementUsage.TextureCoordinate) },
            new GlslEffect.Technique("Post"));

        Bloom = GlslEffect.Create(gd, "bloom", Source("bloom.glsl"),
            new[] { Uniform.Vec2("Texel"), Uniform.Vec4("Param") },
            new[] { new TextureSlot("Source", 0, SamplerState.LinearClamp) },
            new[] { new Attribute("aPos", VertexElementUsage.Position), new Attribute("aUV", VertexElementUsage.TextureCoordinate) },
            new GlslEffect.Technique("Bright", "BRIGHT"), new GlslEffect.Technique("Down"), new GlslEffect.Technique("Up", "UP"),
            new GlslEffect.Technique("Shafts", "SHAFTS"));

        WhiteTex = new Texture2D(gd, 1, 1);
        WhiteTex.SetData(new[] { Color.White });
        HumanTex = WhiteTex;
        foreach (var dir in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
        {
            var hp = Path.Combine(dir, "Data", "meshes", "human_tex.png");
            if (File.Exists(hp)) { using var hfs = File.OpenRead(hp); HumanTex = Texture2D.FromStream(gd, hfs); break; }
        }

        if (MeshKit3D.PaintedTexPath() is { } painted) { using var pfs = File.OpenRead(painted); PaintedTex = FullAtlas(gd, Texture2D.FromStream(gd, pfs)); }
        else { PaintedTex = new Texture2D(gd, 1, 1); PaintedTex.SetData(new[] { new Color(128, 128, 128) }); }
        if (PaintedTex.Width > 1)
            foreach (var (kitTex, cells) in MeshKit3D.KitTextures()) // the kits' textures: the atlas's last rows
            {
                using var kfs = File.OpenRead(kitTex);
                using var strip = Texture2D.FromStream(gd, kfs);
                var texels = new Color[strip.Width * strip.Height];
                strip.GetData(texels);
                int size = strip.Width / 8;
                var tile = new Color[size * size];
                for (int k = 0; k < cells.Length && (k / 8 + 1) * size <= strip.Height; k++)
                {
                    for (int y = 0; y < size; y++) Array.Copy(texels, (k / 8 * size + y) * strip.Width + k % 8 * size, tile, y * size, size);
                    PaintedTex.SetData(0, new Rectangle(cells[k] % 8 * size, cells[k] / 8 * size, size, size), tile, 0, tile.Length);
                }
            }
        var paintedSlot = new TextureSlot("PaintedTex", 4, SamplerState.PointClamp);

        Cloths = new BannerAtlas(gd);
        var clothSlot = new TextureSlot("ClothTex", 5, SamplerState.PointClamp);
        var unitTexSlot = new TextureSlot("UnitTex", 2, SamplerState.PointClamp);
        var lit3D = lit.Concat(new[] { Uniform.Mat4("View"), Uniform.Float("HasUnitTex"), Uniform.Float("Hearth") }).ToArray();
        Unit3D = GlslEffect.Create(gd, "unit3d", common + Source("unit3d.glsl"), lit3D,
            new[] { shadowTex, unitTexSlot, paintedSlot, clothSlot },
            new[] { new Attribute("aPos", VertexElementUsage.Position), new Attribute("aNormal", VertexElementUsage.Normal),
                    new Attribute("aColor", VertexElementUsage.Color), new Attribute("aUV", VertexElementUsage.TextureCoordinate) },
            new GlslEffect.Technique("Unit3D", "CLOTH"), new GlslEffect.Technique("Unit3DShadow", "SHADOW", "CLOTH"));

        var palTexSlot = new TextureSlot("PalTex", 3, SamplerState.PointClamp);
        InstancedUnit3D = GlslEffect.Create(gd, "instanced_unit3d", common + Source("unit3d.glsl"), lit3D,
            new[] { shadowTex, unitTexSlot, palTexSlot, paintedSlot },
            new[] { new Attribute("aPos", VertexElementUsage.Position), new Attribute("aNormal", VertexElementUsage.Normal),
                    new Attribute("aColor", VertexElementUsage.Color), new Attribute("aUV", VertexElementUsage.TextureCoordinate),
                    new Attribute("iRow0", VertexElementUsage.TextureCoordinate, 1), new Attribute("iRow1", VertexElementUsage.TextureCoordinate, 2),
                    new Attribute("iRow2", VertexElementUsage.TextureCoordinate, 3), new Attribute("iMeta", VertexElementUsage.TextureCoordinate, 4) },
            new GlslEffect.Technique("Unit3D", "INSTANCED"), new GlslEffect.Technique("Unit3DShadow", "INSTANCED", "SHADOW"));

        var skinnedLit = lit3D.Concat(new[]
        {
            Uniform.Mat4("World"), Uniform.Vec3("CoatShift"),
            Uniform.Mat4("Bone0"), Uniform.Mat4("Bone1"), Uniform.Mat4("Bone2"), Uniform.Mat4("Bone3"),
            Uniform.Mat4("Bone4"), Uniform.Mat4("Bone5"), Uniform.Mat4("Bone6"), Uniform.Mat4("Bone7"),
        }).ToArray();
        SkinnedUnit3D = GlslEffect.Create(gd, "skinned_unit3d", common + Source("unit3d.glsl"), skinnedLit,
            new[] { shadowTex, unitTexSlot },
            new[] { new Attribute("aPos", VertexElementUsage.Position), new Attribute("aNormal", VertexElementUsage.Normal),
                    new Attribute("aColor", VertexElementUsage.Color), new Attribute("aUV", VertexElementUsage.TextureCoordinate),
                    new Attribute("aBones", VertexElementUsage.TextureCoordinate, 1), new Attribute("aWeights", VertexElementUsage.TextureCoordinate, 2) },
            new GlslEffect.Technique("Unit3D", "SKINNED"), new GlslEffect.Technique("Unit3DShadow", "SKINNED", "SHADOW"));

        PixelPost = GlslEffect.Create(gd, "pixel_post", Source("pixel_post.glsl"),
            new[] { Uniform.Vec2("Texel"), Uniform.Vec4("Grade"), Uniform.Vec4("Tint"), Uniform.Vec4("Awe"), Uniform.Vec4("Moment"), Uniform.Float("Time"), Uniform.Float("Warp"), Uniform.Vec4("OutlineCfg"), Uniform.Vec2("SunScreen"), Uniform.Vec2("DepthAB") },
            new[] { new TextureSlot("Scene", 0, SamplerState.PointClamp), new TextureSlot("NormDepth", 1, SamplerState.PointClamp) },
            new[] { new Attribute("aPos", VertexElementUsage.Position), new Attribute("aUV", VertexElementUsage.TextureCoordinate) },
            new GlslEffect.Technique("PixelPost"));

        ShadowMap = NewShadowMap();
        quadVb = new VertexBuffer(gd, VertexPositionTexture.VertexDeclaration, QuadVerts.Length, BufferUsage.WriteOnly);
        quadVb.SetData(QuadVerts);
    }

    /// Pre-compile and link every GLSL shader + FBO format combination once at startup so NVIDIA Windows OpenGL
    /// does not freeze for 0.3-1.8 s on the first frames of a battle or map.
    public void WarmUp()
    {
        using var pnctVb = new VertexBuffer(gd, VertexPNCT.Decl, 3, BufferUsage.WriteOnly);
        pnctVb.SetData(new VertexPNCT[3]);
        using var idxBuf = new IndexBuffer(gd, IndexElementSize.ThirtyTwoBits, 3, BufferUsage.WriteOnly);
        idxBuf.SetData(new[] { 0, 1, 2 });
        using var instVb = new VertexBuffer(gd, Instance3D.Decl, 1, BufferUsage.WriteOnly);
        instVb.SetData(new[] { new Instance3D { Row0 = new(1, 0, 0, 0), Row1 = new(0, 1, 0, 0), Row2 = new(0, 0, 1, 0), Meta = Vector4.Zero } });
        using var skinVb = new VertexBuffer(gd, VertexPNCTBW.Decl, 3, BufferUsage.WriteOnly);
        skinVb.SetData(new[] { new VertexPNCTBW { Weights = Vector4.UnitX }, new VertexPNCTBW { Weights = Vector4.UnitX }, new VertexPNCTBW { Weights = Vector4.UnitX } });
        using var sprVb = new VertexBuffer(gd, VertexPositionColorTexture.VertexDeclaration, 3, BufferUsage.WriteOnly);
        sprVb.SetData(new VertexPositionColorTexture[3]);
        using var skyVb = new VertexBuffer(gd, VertexPositionColor.VertexDeclaration, 3, BufferUsage.WriteOnly);
        skyVb.SetData(new VertexPositionColor[3]);
        using var fxVb = new VertexBuffer(gd, FxVertex.Declaration, 3, BufferUsage.WriteOnly);
        fxVb.SetData(new FxVertex[3]);

        var vp = gd.Viewport;
        var tiny = new Viewport(0, 0, 1, 1);
        gd.BlendState = BlendState.Opaque;
        gd.DepthStencilState = DepthStencilState.None;
        gd.RasterizerState = RasterizerState.CullNone;

        void DrawTri(Effect fx, string tech, VertexBuffer vb)
        {
            fx.CurrentTechnique = fx.Techniques[tech];
            fx.CurrentTechnique.Passes[0].Apply();
            gd.SetVertexBuffer(vb);
            gd.DrawPrimitives(PrimitiveType.TriangleList, 0, 1);
        }

        void DrawInst(string tech)
        {
            InstancedUnit3D.CurrentTechnique = InstancedUnit3D.Techniques[tech];
            InstancedUnit3D.CurrentTechnique.Passes[0].Apply();
            gd.Indices = idxBuf;
            gd.SetVertexBuffers(new VertexBufferBinding(pnctVb, 0, 0), new VertexBufferBinding(instVb, 0, 1));
            gd.DrawInstancedPrimitives(PrimitiveType.TriangleList, 0, 0, 1, 1);
            gd.SetVertexBuffer(null);
            gd.Indices = null;
        }

        // 1. Shadow map (Single + Depth24)
        gd.Textures[1] = null;
        gd.SetRenderTarget(ShadowMap);
        gd.Viewport = tiny;
        Setup(World, Matrix.Identity, Vector3.Zero, 0, false, 0);
        World.Parameters["Detail"].SetValue(WhiteTex);
        World.Parameters["ShadowMap"].SetValue((Texture2D?)null);
        DrawTri(World, "TerrainShadow", pnctVb);
        DrawTri(World, "FoliageShadow", pnctVb);
        Setup(Sprite, Matrix.Identity, Vector3.Zero, 0, false, 0);
        Sprite.Parameters["Atlas"].SetValue(WhiteTex);
        Sprite.Parameters["ShadowMap"].SetValue((Texture2D?)null);
        DrawTri(Sprite, "SpriteShadow", sprVb);
        Setup(Unit3D, Matrix.Identity, Vector3.Zero, 0, false, 0);
        Unit3D.Parameters["ShadowMap"].SetValue((Texture2D?)null);
        Unit3D.Parameters["View"].SetValue(Matrix.Identity);
        DrawTri(Unit3D, "Unit3DShadow", pnctVb);
        Setup(InstancedUnit3D, Matrix.Identity, Vector3.Zero, 0, false, 0);
        InstancedUnit3D.Parameters["ShadowMap"].SetValue((Texture2D?)null);
        InstancedUnit3D.Parameters["PalTex"].SetValue(WhiteTex);
        InstancedUnit3D.Parameters["View"].SetValue(Matrix.Identity);
        DrawInst("Unit3DShadow");
        Setup(SkinnedUnit3D, Matrix.Identity, Vector3.Zero, 0, false, 0);
        SkinnedUnit3D.Parameters["ShadowMap"].SetValue((Texture2D?)null);
        SkinnedUnit3D.Parameters["View"].SetValue(Matrix.Identity);
        SkinnedUnit3D.Parameters["World"].SetValue(Matrix.Identity);
        for (int i = 0; i < 8; i++) SkinnedUnit3D.Parameters["Bone" + i].SetValue(Matrix.Identity);
        DrawTri(SkinnedUnit3D, "Unit3DShadow", skinVb);

        // 2. Scene target (HalfVector4 + Depth24): Sky, World (shaded + depth-only), Sprite, Vfx
        var sc = Scene();
        gd.SetRenderTarget(sc);
        gd.Viewport = tiny;
        Sky.Parameters["ViewProj"].SetValue(Matrix.Identity);
        DrawTri(Sky, "Sky", skyVb);
        Setup(World, Matrix.Identity, Vector3.Zero, 0, true, 0.15f);
        World.Parameters["Detail"].SetValue(WhiteTex);
        DrawTri(World, "Terrain", pnctVb);
        DrawTri(World, "Foliage", pnctVb);
        gd.BlendState = DepthOnlyBlend;
        DrawTri(World, "TerrainDepth", pnctVb);
        DrawTri(World, "FoliageDepth", pnctVb);
        gd.BlendState = BlendState.Opaque;
        Setup(Sprite, Matrix.Identity, Vector3.Zero, 0, true, 0.45f);
        Sprite.Parameters["Atlas"].SetValue(WhiteTex);
        DrawTri(Sprite, "Sprite", sprVb);
        gd.BlendState = BlendState.AlphaBlend;
        DrawTri(Sprite, "SpriteSoft", sprVb);
        Vfx.Parameters["ViewProj"].SetValue(Matrix.Identity);
        Vfx.Parameters["Pixel"].SetValue(1f);
        DrawTri(Vfx, "Vfx", fxVb);
        gd.BlendState = BlendState.Opaque;

        // 3. MRT PixelTargets (HalfVector4 x 2): Unit3D, InstancedUnit3D, SkinnedUnit3D
        var (pCol, pNd) = PixelTargets(1);
        gd.SetRenderTargets(pCol, pNd);
        gd.Viewport = tiny;
        Setup(Unit3D, Matrix.Identity, Vector3.Zero, 0, true, 0.45f);
        Unit3D.Parameters["View"].SetValue(Matrix.Identity);
        DrawTri(Unit3D, "Unit3D", pnctVb);
        Setup(InstancedUnit3D, Matrix.Identity, Vector3.Zero, 0, true, 0.45f);
        InstancedUnit3D.Parameters["PalTex"].SetValue(WhiteTex);
        InstancedUnit3D.Parameters["View"].SetValue(Matrix.Identity);
        DrawInst("Unit3D");
        Setup(SkinnedUnit3D, Matrix.Identity, Vector3.Zero, 0, true, 0.45f);
        SkinnedUnit3D.Parameters["View"].SetValue(Matrix.Identity);
        DrawTri(SkinnedUnit3D, "Unit3D", skinVb);

        // 4. PixelPost (composite into Scene + backbuffer), Bloom (all techniques), Post (backbuffer)
        PixelCompositeTo(sc, pCol, pNd, 1, Matrix.Identity);
        SunGlare = 0.5f;
        BuildGlow(sc);
        MenDrawn = true;
        PostToScreen(true);
        PixelPostTo(null, pCol, pNd, 1);

        gd.SetRenderTarget(null);
        gd.Clear(Color.Black);
        gd.Viewport = vp;
        gd.BlendState = BlendState.Opaque;
        gd.DepthStencilState = DepthStencilState.Default;
        gd.RasterizerState = RasterizerState.CullCounterClockwise;
    }

    RenderTarget2D NewShadowMap() => new(gd, ShadowSize * Cascades, ShadowSize, false, SurfaceFormat.Single, DepthFormat.Depth24);

    /// Remake the shadow map when the SHADOWS setting asks for another size. Every caster pass starts at AimSun.
    void SizeShadows()
    {
        int size = Settings.Current.Shadows switch { 1 => 1024, 3 => 3072, _ => 2048 };
        if (size == ShadowSize) return;
        ShadowSize = size;
        gd.Textures[1] = null;
        ShadowMap.Dispose();
        ShadowMap = NewShadowMap();
    }

    /// Aim the sun's orthographic shadow cameras at `focus`: the middle cascade covers `size` metres, the others
    /// CascadeScale times that; each snapped to its whole texels so shadows do not shimmer as the camera moves.
    /// Leaves LightView, LightViewProj and LightEye on the far (widest) cascade, which callers cull casters against.
    public void AimSun(Vector3 focus, float size, Vector3? from = null)
    {
        SizeShadows();
        var dir = from ?? Ironfield.World.SunDir; // the way the light travels
        var up = MathF.Abs(dir.Y) > 0.99f ? Vector3.UnitZ : Vector3.Up;
        var view = Matrix.CreateLookAt(Vector3.Zero, dir, up);
        var back = Matrix.Invert(view);
        for (int i = 0; i < Cascades; i++)
        {
            float width = size * CascadeScale[i], texel = width / ShadowSize;
            var f = Vector3.Transform(focus, view);
            f.X = MathF.Floor(f.X / texel) * texel;
            f.Y = MathF.Floor(f.Y / texel) * texel;
            var snapped = Vector3.Transform(f, back);
            LightEye = snapped - dir * 250;
            LightView = Matrix.CreateLookAt(LightEye, snapped, up);
            CascadeMatrix[i] = LightView * Matrix.CreateOrthographic(width, width, 1, 500);
            // Depth is normalised over the 499 m depth range; the bias (in metres) grows with the texel size.
            cascadeBias[i] = (0.12f + texel * 1.5f) / 499f;
            if (i == 1) ShadowTexelMetres = texel;
        }
        LightViewProj = CascadeMatrix[Cascades - 1];
        ShadowVersion++;
    }

    /// Bumped every time AimSun prepares the shared shadow map, so callers can safely reuse cached shadows.
    public int ShadowVersion { get; private set; }

    /// Draw the casters once into each cascade's part of the shadow map (already set and cleared). `draw` must take
    /// its matrix from LightViewProj, which Setup passes to the shadow techniques.
    public void ForEachCascade(Action draw, int maxCascades = Cascades)
    {
        int n = Math.Clamp(maxCascades, 1, Cascades);
        for (int i = 0; i < n; i++)
        {
            LightViewProj = CascadeMatrix[i];
            gd.Viewport = new Viewport(i * ShadowSize, 0, ShadowSize, ShadowSize);
            draw();
        }
    }

    public readonly Matrix[] CascadeMatrix = new Matrix[Cascades];
    readonly float[] cascadeBias = new float[Cascades];
    public float ShadowTexelMetres;
    /// The ground map (trampled grass, red channel) and its size in metres, or null; set by the battle screen.
    public Texture2D? GroundMap;
    public float GroundSize = 1;
    /// Close-up ground detail (the battle's field camera; off on the campaign map's far view).
    public bool NearDetail;
    /// A besieged town's torch row (docs/archive/VISUALS.md): x = its z, y = its height, z = strength (0 = none), w = spacing.
    /// Set by the battle screen while it draws a siege at night; zero everywhere else.
    public Vector4 Torch;
    /// How still the air is (0 = the usual breeze, 1 = dead calm): a great working gathering holds its breath.
    public float Calm;
    /// Moving lights (docs/archive/SPECTACLE.md S1): xyz place, w strength (negative takes light); colours rgb + reach in w.
    /// Set by the battle screen each frame; all zero elsewhere.
    public readonly Vector4[] Glow = new Vector4[4], GlowCol = new Vector4[4];
    /// Torches carried in a night battle: xyz = flame, w = strength (0 = none).
    public readonly Vector4[] Lamps = new Vector4[8];
    /// 1 while the camp is drawn: its fires light only the sides turned to them (`HearthOne`, unit3d.glsl).
    public float Hearth;
    static readonly string[] LampNames = { "Lamp0", "Lamp1", "Lamp2", "Lamp3", "Lamp4", "Lamp5", "Lamp6", "Lamp7" };
    /// Firefly swarms (Fireflies.cs): xyz = swarm, w = strength (0 = none); FlyReach scales their pools to the screen's metres.
    public readonly Vector4[] Flies = new Vector4[12];
    public float FlyReach = 1;
    static readonly string[] FlyNames = Enumerable.Range(0, 12).Select(i => "Fly" + i).ToArray();
    static readonly string[] GlowNames = { "Glow0", "Glow1", "Glow2", "Glow3", "GlowCol0", "GlowCol1", "GlowCol2", "GlowCol3" };
    /// How far leaves over men are cut away (the command view's blend, 0 = none); reads the ground map's green channel.
    public float Cut;
    /// Command view: the camera (xyz) and its distance across the ground to what it looks at (w; 0 = off). Trees much nearer are thinned away.
    public Vector4 CutEye;
    /// Campaign map: spots (xyz on the ground, w = radius) that foliage is thinned from in front of; zeros elsewhere.
    public readonly Vector4[] Reveal = new Vector4[8];
    static readonly string[] RevealNames = { "Reveal0", "Reveal1", "Reveal2", "Reveal3", "Reveal4", "Reveal5", "Reveal6", "Reveal7" };
    /// Fog start and end (the campaign map pushes them out for its far camera).
    public Vector2 Fog = new(Ironfield.World.FogStart, Ironfield.World.FogEnd);
    /// Active campaign-map focus mist: xy = focus on ground, z = clear inner radius, w = full-mist outer radius (0 = off).
    public Vector4 MapFog;
    /// Campaign fog of war: x = 1 / width of the land, y = on, z = how ragged its edges are in metres. Zeros elsewhere.
    public Vector4 War;
    /// Red = explored, green = in sight (MapScreen.Fog.cs).
    public Texture2D? WarMap;
    /// Metres the fog keeps clear in front of the eye before its start (the battle: the camera's distance to what it looks
    /// at, so thick fog at night closes round the field in view instead of greying out the whole screen; 0 elsewhere).
    public float FogFrom;

    /// Set the shared lighting parameters on a lit effect.
    public void Setup(Effect fx, Matrix viewProj, Vector3 camPos, float time, bool shadows, float normalOffset)
    {
        var p = fx.Parameters;
        p["ViewProj"]?.SetValue(viewProj);
        p["LightViewProj"]?.SetValue(LightViewProj);
        p["CameraPos"]?.SetValue(camPos);
        p["SunDir"]?.SetValue(Ironfield.World.SunDir);
        p["SunColor"]?.SetValue(SunColor);
        p["SkyColor"]?.SetValue(SkyColor);
        p["Zenith"]?.SetValue(Ironfield.World.Zenith.ToVector3());
        p["GroundColor"]?.SetValue(GroundColor);
        p["FogColor"]?.SetValue(Ironfield.World.Horizon.ToVector3());
        p["FogParams"]?.SetValue(new Vector4(FogFrom + Fog.X * Ironfield.Sky.FogScale, FogFrom + Fog.Y * Ironfield.Sky.FogScale, 0.55f, 0));
        p["MapFog"]?.SetValue(MapFog);
        p["War"]?.SetValue(War);
        p["WarMap"]?.SetValue(War.Y > 0 && WarMap != null ? WarMap : Blank(gd));
        p["ShadowParams"]?.SetValue(new Vector4(1f / ShadowSize, 0, shadows ? 1 : 0, normalOffset));
        p["Cascade0"]?.SetValue(CascadeMatrix[0]); p["Cascade1"]?.SetValue(CascadeMatrix[1]); p["Cascade2"]?.SetValue(CascadeMatrix[2]);
        p["ShadowBias"]?.SetValue(new Vector4(cascadeBias[0], cascadeBias[1], cascadeBias[2], 0));
        p["Time"]?.SetValue(time);
        p["Wind"]?.SetValue(new Vector4(Wind.X, Wind.Y, Wind.Z * (1 - Calm * 0.9f), Wind.W * (1 - Calm * 0.6f)));
        p["SpriteLight"]?.SetValue(SpriteLight);
        p["ShadowMap"]?.SetValue(ShadowMap);
        p["Field"]?.SetValue(new Vector4(1f / GroundSize, GroundMap != null ? 1 : 0, Ironfield.Sky.Clouds, Ironfield.Sky.Wet));
        p["Torch"]?.SetValue(Torch);
        p["Hearth"]?.SetValue(Hearth);
        p["Cut"]?.SetValue(Cut);
        p["CutEye"]?.SetValue(CutEye);
        for (int i = 0; i < 8; i++) p[RevealNames[i]]?.SetValue(Reveal[i]);
        for (int i = 0; i < 4; i++) { p[GlowNames[i]]?.SetValue(Glow[i]); p[GlowNames[i + 4]]?.SetValue(GlowCol[i]); }
        for (int i = 0; i < Lamps.Length; i++) p[LampNames[i]]?.SetValue(Lamps[i]);
        for (int i = 0; i < Flies.Length; i++) p[FlyNames[i]]?.SetValue(Flies[i]);
        p["FlyReach"]?.SetValue(FlyReach);
        p["Palette"]?.SetValue(Looks.Palette);
        p["Look"]?.SetValue(new Vector4(Ironfield.Sky.Snow, NearDetail ? 1 : 0, Ironfield.Sky.Night, Ironfield.Sky.Rain));
        if (p["GroundMap"] is { } gm) gm.SetValue(GroundMap ?? Blank(gd));
        bool useHuman = (fx == Unit3D || fx == InstancedUnit3D) && HumanTex != WhiteTex;
        p["PaintedTex"]?.SetValue(PaintedTex);
        p["ClothTex"]?.SetValue(Cloths.Tex);
        p["UnitTex"]?.SetValue(useHuman ? HumanTex : WhiteTex);
        p["HasUnitTex"]?.SetValue(useHuman ? 1f : 0f);
    }

    static Texture2D? blank;
    /// A 1x1 black texture: a ground map with nothing on it.
    static Texture2D Blank(GraphicsDevice gd)
    {
        if (blank == null) { blank = new Texture2D(gd, 1, 1); blank.SetData(new[] { Color.Black }); }
        return blank;
    }

    /// The off-screen colour target the scene is drawn into before the post pass (recreated on resize).
    public RenderTarget2D Scene()
    {
        var pp = gd.PresentationParameters;
        float k = Math.Clamp(Settings.Current.RenderScale, 1, 2); // supersampling: the post pass shrinks it onto the screen
        int w = (int)(pp.BackBufferWidth * k), h = (int)(pp.BackBufferHeight * k);
        if (scene == null || scene.Width != w || scene.Height != h)
        {
            scene?.Dispose();
            scene = new RenderTarget2D(gd, w, h, false, SurfaceFormat.HalfVector4, // HDR: highlights over 1 reach the post pass
                 DepthFormat.Depth24, 0, RenderTargetUsage.PreserveContents);
        }
        return scene;
    }

    /// The men were composited into this frame's scene (so the post pass keeps FXAA off them).
    public bool MenDrawn;

    /// Where the sun stands on screen (uv, y down) and how much of its glare the view takes (0 when it is behind).
    /// Set by World.DrawShaded; PostToScreen draws the shafts from it.
    public Vector2 SunUv;
    public float SunGlare;

    public void AimGlare(Matrix view, Matrix proj)
    {
        var d = Vector3.TransformNormal(-Ironfield.World.SunDir, view); // view space: the camera looks down -z
        var clip = Vector4.Transform(new Vector4(d, 0), proj);
        SunGlare = 0;
        if (d.Z >= -0.05f || clip.W <= 0) return;
        SunUv = new Vector2(clip.X / clip.W * 0.5f + 0.5f, 0.5f - clip.Y / clip.W * 0.5f);
        float off = MathF.Max(MathF.Abs(SunUv.X - 0.5f), MathF.Abs(SunUv.Y - 0.5f)); // fades as it leaves the frame
        SunGlare = Math.Clamp((1.1f - off) / 0.5f, 0, 1) * Math.Clamp(-d.Z * 2, 0, 1) * (1 - 0.35f * Ironfield.Sky.Night) * (1 - Math.Clamp(Ironfield.Sky.Rain, 0, 1) * 0.8f);
    }

    const int GlowLevels = 5;
    readonly RenderTarget2D?[] glow = new RenderTarget2D?[GlowLevels];
    RenderTarget2D? shafts;

    void Pass(RenderTarget2D target, Texture2D source, string technique, Vector4 param, BlendState blend)
    {
        gd.SetRenderTarget(target);
        gd.BlendState = blend;
        Bloom.Parameters["Source"].SetValue(source);
        Bloom.Parameters["Texel"].SetValue(new Vector2(1f / source.Width, 1f / source.Height));
        Bloom.Parameters["Param"]?.SetValue(param);
        Bloom.CurrentTechnique = Bloom.Techniques[technique];
        Bloom.CurrentTechnique.Passes[0].Apply();
        DrawQuad();
    }

    /// The bright parts of the scene, blurred wide (glow[0]) and smeared from the sun (shafts).
    void BuildGlow(RenderTarget2D s)
    {
        int w = s.Width / 2, h = s.Height / 2;
        if (glow[0] == null || glow[0]!.Width != w || glow[0]!.Height != h)
        {
            for (int i = 0; i < GlowLevels; i++)
            {
                glow[i]?.Dispose();
                glow[i] = new RenderTarget2D(gd, Math.Max(1, w >> i), Math.Max(1, h >> i), false, SurfaceFormat.HalfVector4, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            }
            shafts?.Dispose();
            shafts = new RenderTarget2D(gd, w, h, false, SurfaceFormat.HalfVector4, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        }
        gd.DepthStencilState = DepthStencilState.None;
        gd.RasterizerState = RasterizerState.CullNone;
        Pass(glow[0]!, s, "Bright", new Vector4(0, 0, MathHelper.Lerp(1.05f, 0.78f, Ironfield.Sky.Night), 0), BlendState.Opaque);
        if (SunGlare > 0) Pass(shafts!, glow[0]!, "Shafts", new Vector4(SunUv, 0, 0), BlendState.Opaque);
        for (int i = 1; i < GlowLevels; i++) Pass(glow[i]!, glow[i - 1]!, "Down", default, BlendState.Opaque);
        for (int i = GlowLevels - 2; i >= 0; i--) Pass(glow[i]!, glow[i + 1]!, "Up", default, BlendState.Additive);
    }

    /// Draw the scene target to the screen through the post shader: `tint` grades the light by hour and weather
    /// (Sky.Grade; One = none), `bloom` lets bright highlights glow (0 = off). `awe` drains colour
    /// outside a circle (xy its centre in screen uv, z its radius, w how much); `moment`: x = letterbox bars (fraction of the
    /// height each), y = heat shimmer, z = a white flash, w = the shimmer's height on screen (docs/archive/SPECTACLE.md S1).
    public void PostToScreen(bool fxaa, Vector3? tint = null, float bloom = 0, Vector4 awe = default, Vector4 moment = default, float warp = 0, Vector2 smear = default, Vector4 shock = default, Vector4 immersion = default)
    {
        var s = Scene();
        bool glowOn = Settings.Current.Bloom;
        if (glowOn) BuildGlow(s);
        gd.SetRenderTarget(null);
        Post.Parameters["BloomTex"].SetValue(glowOn ? glow[0]! : (Texture2D)WhiteTex);
        Post.Parameters["ShaftTex"].SetValue(glowOn && SunGlare > 0 ? shafts! : (Texture2D)WhiteTex);
        // x = glow strength, y = shaft strength, z = exposure.
        Post.Parameters["Glare"].SetValue(new Vector4(glowOn ? MathHelper.Lerp(0.1f, 0.18f, Ironfield.Sky.Night) : 0, glowOn ? 0.32f * SunGlare : 0,
            MathHelper.Lerp(0.74f, 0.84f, Ironfield.Sky.Night), 0));
        Post.Parameters["SunColor"].SetValue(SunColor);
        SunGlare = 0;
        gd.BlendState = BlendState.Opaque;
        gd.DepthStencilState = DepthStencilState.None;
        gd.RasterizerState = RasterizerState.CullNone;
        Post.Parameters["Scene"].SetValue(s);
        // The 3D men are drawn in art pixels: FXAA would smear their hard edges, most of all afar where a man is a few pixels.
        bool men = fxaa && MenDrawn && pixelNormDepth != null;
        MenDrawn = false;
        Post.Parameters["Men"].SetValue(men ? pixelNormDepth : (Texture2D)WhiteTex);
        Post.Parameters["MenTexel"].SetValue(men ? new Vector2(1f / pixelTargetW, 1f / pixelTargetH) : Vector2.Zero);
        Post.Parameters["Texel"].SetValue(new Vector2(1f / s.Width, 1f / s.Height));
        var g = Looks.Grade;
        Post.Parameters["Grade"].SetValue(new Vector4(g.X * (1 - 0.25f * Ironfield.Sky.NightHue), g.Y, Settings.Current.Vignette ? g.Z : 0, fxaa ? 1 : 0)); // saturation (drained at night), contrast, vignette, FXAA (Looks)
        Post.Parameters["Tint"].SetValue(new Vector4(tint ?? Vector3.One, 0));
        Post.Parameters["Smear"]?.SetValue(smear);
        Post.Parameters["Shock"]?.SetValue(shock);
        Post.Parameters["Immersion"]?.SetValue(immersion);
        Post.Parameters["Bright"]?.SetValue(Math.Clamp(Settings.Current.Brightness, 0.6f, 1.6f));
        Post.Parameters["Awe"].SetValue(awe);
        Post.Parameters["Moment"].SetValue(moment);
        Post.Parameters["Warp"]?.SetValue(warp);
        Post.Parameters["Time"].SetValue((float)(Environment.TickCount64 % 100000) / 1000f);
        Post.CurrentTechnique.Passes[0].Apply();
        DrawQuad();
    }

    /// Screen pixels per art pixel on this back buffer (Settings.PixelLines tall grid).
    public int PixelScale => Settings.PixelScaleFor(gd.PresentationParameters.BackBufferHeight);

    /// Paired low-res pixel-art render targets (Color+Depth24 and Normal+LinearDepth) for the 3D pixel-art pipeline.
    public (RenderTarget2D Color, RenderTarget2D NormDepth) PixelTargets(int scale)
    {
        var pp = gd.PresentationParameters;
        return PixelTargetsSized(
            Math.Max(1, pp.BackBufferWidth / Math.Max(1, scale)),
            Math.Max(1, pp.BackBufferHeight / Math.Max(1, scale)));
    }

    /// Paired pixel-art render targets sized to `ratio` of the back buffer (e.g. 0.8f for 80% of world resolution).
    public (RenderTarget2D Color, RenderTarget2D NormDepth) PixelTargets(float ratio)
    {
        var pp = gd.PresentationParameters;
        return PixelTargetsSized(
            Math.Max(1, (int)MathF.Round(pp.BackBufferWidth * ratio)),
            Math.Max(1, (int)MathF.Round(pp.BackBufferHeight * ratio)));
    }

    (RenderTarget2D Color, RenderTarget2D NormDepth) PixelTargetsSized(int w, int h)
    {
        if (pixelScene == null || pixelNormDepth == null || pixelTargetW != w || pixelTargetH != h)
        {
            pixelScene?.Dispose();
            pixelNormDepth?.Dispose();
            pixelScene = new RenderTarget2D(gd, w, h, false, SurfaceFormat.HalfVector4, DepthFormat.Depth24, 0, RenderTargetUsage.PreserveContents);
            pixelNormDepth = new RenderTarget2D(gd, w, h, false, SurfaceFormat.HalfVector4, // eight bits of depth cannot tell two men apart at 40 m
                DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            pixelTargetW = w; pixelTargetH = h;
        }
        return (pixelScene, pixelNormDepth);
    }

    /// Composite the pixel-art Scene + NormDepth targets to the screen with crisp PointClamp upscaling, 1px silhouette outlines & convex highlights.
    public void PixelPostToScreen(int scale, Vector3? tint = null, float bloom = 0, Vector4 awe = default, Vector4 moment = default, float warp = 0, Vector4? outlineCfg = null)
    {
        var (s, nd) = PixelTargets(scale);
        PixelPostTo(null, s, nd, scale, tint, bloom, awe, moment, warp, outlineCfg);
    }

    public static readonly BlendState DepthOnlyBlend = new() { ColorWriteChannels = ColorWriteChannels.None };

    /// Composite low-res pixel-art units/animals (with transparent background) over a high-res world target.
    public void PixelCompositeTo(RenderTarget2D dest, RenderTarget2D s, RenderTarget2D nd, int scale, Matrix proj, Vector3? tint = null, Vector4? outlineCfg = null)
    {
        var cfg = outlineCfg ?? new Vector4(0.95f, 0.85f, 0.90f, 1.0f);
        if (cfg.W <= 0.5f) cfg.W = 1.0f;
        gd.SetRenderTarget(dest);
        gd.BlendState = BlendState.NonPremultiplied;
        gd.DepthStencilState = DepthWrite; // the pass before was depth-tested against the land; here the men's own depth is kept
        gd.RasterizerState = RasterizerState.CullNone;
        PixelPost.Parameters["Scene"].SetValue(s);
        PixelPost.Parameters["NormDepth"].SetValue(nd);
        PixelPost.Parameters["Texel"].SetValue(new Vector2(1f / s.Width, 1f / s.Height));
        var g = Looks.Grade;
        PixelPost.Parameters["Grade"].SetValue(new Vector4(g.X * (1 - 0.3f * Ironfield.Sky.NightHue), g.Y, g.Z, scale));
        PixelPost.Parameters["Tint"].SetValue(new Vector4(tint ?? Vector3.One, 0));
        PixelPost.Parameters["Awe"].SetValue(Vector4.Zero);
        PixelPost.Parameters["Moment"].SetValue(Vector4.Zero);
        PixelPost.Parameters["Warp"]?.SetValue(0f);
        PixelPost.Parameters["Time"].SetValue((float)(Environment.TickCount64 % 100000) / 1000f);
        PixelPost.Parameters["OutlineCfg"].SetValue(cfg);
        PixelPost.Parameters["DepthAB"].SetValue(new Vector2(-proj.M33, proj.M43));
        PixelPost.Parameters["SunScreen"]?.SetValue(Ironfield.Sky.ScreenLight(Unit3D.Parameters["View"].GetValueMatrix(), Ironfield.World.SunDir));
        PixelPost.CurrentTechnique.Passes[0].Apply();
        DrawQuad();
    }

    /// Composite any paired Scene + NormDepth targets into `dest` (null = back buffer) through PixelPost.
    public void PixelPostTo(RenderTarget2D? dest, RenderTarget2D s, RenderTarget2D nd, int scale, Vector3? tint = null, float bloom = 0, Vector4 awe = default, Vector4 moment = default, float warp = 0, Vector4? outlineCfg = null)
    {
        gd.SetRenderTarget(dest);
        gd.BlendState = BlendState.Opaque;
        gd.DepthStencilState = DepthStencilState.None;
        gd.RasterizerState = RasterizerState.CullNone;
        PixelPost.Parameters["Scene"].SetValue(s);
        PixelPost.Parameters["NormDepth"].SetValue(nd);
        PixelPost.Parameters["Texel"].SetValue(new Vector2(1f / s.Width, 1f / s.Height));
        var g = Looks.Grade;
        PixelPost.Parameters["Grade"].SetValue(new Vector4(g.X * (1 - 0.3f * Ironfield.Sky.NightHue), g.Y, g.Z, scale));
        PixelPost.Parameters["Tint"].SetValue(new Vector4(tint ?? Vector3.One, bloom));
        PixelPost.Parameters["Awe"].SetValue(awe);
        PixelPost.Parameters["Moment"].SetValue(moment);
        PixelPost.Parameters["Warp"]?.SetValue(warp);
        PixelPost.Parameters["Time"].SetValue((float)(Environment.TickCount64 % 100000) / 1000f);
        PixelPost.Parameters["DepthAB"].SetValue(Vector2.Zero);
        PixelPost.Parameters["OutlineCfg"].SetValue(outlineCfg ?? new Vector4(0.95f, 0.85f, 0.90f, 0));
        PixelPost.Parameters["SunScreen"]?.SetValue(Ironfield.Sky.ScreenLight(Unit3D.Parameters["View"].GetValueMatrix(), Ironfield.World.SunDir));
        PixelPost.CurrentTechnique.Passes[0].Apply();
        DrawQuad();
    }

    public void Dispose()
    {
        World.Dispose(); Sprite.Dispose(); Sky.Dispose(); Post.Dispose(); Unit3D.Dispose(); InstancedUnit3D.Dispose(); SkinnedUnit3D.Dispose(); PixelPost.Dispose(); WhiteTex.Dispose(); if (HumanTex != WhiteTex) HumanTex.Dispose(); PaintedTex.Dispose(); Cloths.Tex.Dispose();
        ShadowMap.Dispose(); Bloom.Dispose(); quadVb.Dispose(); shafts?.Dispose(); foreach (var g in glow) g?.Dispose(); scene?.Dispose(); pixelScene?.Dispose(); pixelNormDepth?.Dispose();
    }
}
