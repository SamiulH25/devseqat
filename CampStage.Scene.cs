using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ironfield;

/// One of the camp's models (tools/blender/camp_models.py) standing in the scene: `Canvas` colours the tent cloth, `Cloth`
/// the banner-coloured parts, `Leaf` the trees and grass.
sealed record CampPiece(string Part, Vector3 Pos, float Yaw, float Scale, Color Canvas, Color Cloth, Color Leaf, Color Roof = default);

/// A fire: its place on the ground, how big (1 = a company's), whether it burns or is only embers.
sealed record CampBlaze(Vector3 Pos, float Size, bool Lit);

/// The whole camp as 3D: the country's ground, what stands on it, what burns and what flies. `Key` names the still part; the
/// stage rebuilds its triangles only when it changes.
sealed class CampWorld
{
    public string Key = "";
    public readonly List<CampPiece> Pieces = new();
    /// Pieces moved by the caller from frame to frame (a village's beasts): laid at their own height, drawn each time.
    public readonly List<CampPiece> Moving = new();
    public readonly List<CampBlaze> Fires = new();
    public readonly List<(Vector3 Foot, Heraldry Arms, float Wave)> Banners = new();
    public readonly List<Vector3> Candles = new();
    public readonly List<Vector3> Lanterns = new();
    /// Places trodden to bare earth: centre and radius.
    public readonly List<(Vector2 At, float R)> Trodden = new();
    public Color Grass, Earth, Hill;
    public float Hour = 13, Roll = 1;
    /// How far back the ground stays flat, and a knoll on it: centre (X, Z), radius, height.
    public float Flat = 17;
    public Vector4 Mound;
    /// Radius the sun's shadows cover; how far a fire's light reaches, times a camp fire's; the night's moon and sky, times the camp's.
    public float Shade = 34, Reach = 1, Moon = 1;
    public int Seed;
}

partial class CampStage
{
    static readonly Lazy<MeshKit3D?> CampKit = new(() =>
    {
        foreach (var dir in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
        {
            var path = Path.Combine(dir, "Data", "meshes", "camp.bin");
            if (!File.Exists(path)) continue;
            return MeshKit3D.LoadPack(path, "town.bin"); // camp + settlement scenes' models (no unit extras or LOD ladders)
        }
        return null;
    });

    /// Warm up the camp & town mesh pack on a background thread during boot so the title vista opens without stalling.
    public static void Preload() => _ = Task.Run(() => CampKit.Value);

    VertexBuffer? still, stillNoShadow;
    string stillKey = "", shadowStillKey = "";
    int shadowVer = -1, shadowMenCount = -1;
    float shadowAt = -999f, shadowHour = -999f;
    readonly BoundingFrustum campFrustum = new(Matrix.Identity);
    readonly Vector4[] savedGlow = new Vector4[4], savedGlowCol = new Vector4[4], savedLamps = new Vector4[8];

    /// How the hour lights the camp: 0 by day, 1 in the dead of night.
    public static float DarkAt(float hour) => hour is >= 20.5f or < 4.5f ? 1 : hour >= 17 ? (hour - 17) / 3.5f : hour < 7 ? (7 - hour) / 2.5f : 0;

    /// The slot colours and surfaces, in the order of tools/blender/camp_models.py.
    static (Color Col, int Pattern, int Metal) SlotLook(int slot, CampPiece p) => slot switch
    {
        0 => (p.Canvas, MeshKit3D.PatClothHerring, 0),
        1 => (new Color(82, 64, 52), 0, 0),
        2 => (new Color(134, 92, 56), MeshKit3D.PatBrushed, 0),
        3 => (new Color(92, 62, 40), MeshKit3D.PatBrushed, 0),
        4 => (new Color(184, 142, 92), MeshKit3D.PatBrushed, 0),
        5 => (new Color(92, 96, 108), MeshKit3D.PatPlateWorn, 9),
        6 => (new Color(196, 204, 216), MeshKit3D.PatBrushed, 14),
        7 => (new Color(134, 130, 124), MeshKit3D.PatPlateWorn, 0),
        8 => (new Color(130, 74, 44), MeshKit3D.PatLeatherTooled, 1),
        9 => (new Color(188, 166, 122), MeshKit3D.PatClothPadded, 0),
        10 => (p.Cloth, MeshKit3D.PatClothHerring, 0),
        11 => (p.Leaf, 0, 0),
        12 => (new Color(92, 68, 48), MeshKit3D.PatBrushed, 0),
        13 => (new Color(46, 38, 36), 0, 0),
        14 => (new Color(255, 168, 56), 0, 0),
        16 => (p.Roof, MeshKit3D.PatBrushed, 0), // a town's slate or tile
        _ => (new Color(176, 42, 34), 0, 0),
    };

    static Vector2 Glowing(float strength) => new(-45, strength);

    void Piece(CampPiece p, Matrix? squash = null)
    {
        if (CampKit.Value is not { } kit || !kit.Parts.TryGetValue(p.Part, out var verts)) return;
        var world = (squash ?? Matrix.Identity) * Matrix.CreateScale(p.Scale) * Matrix.CreateRotationY(p.Yaw) * Matrix.CreateTranslation(p.Pos);
        units3D.Reserve(verts.Length);
        foreach (ref readonly var v in verts.AsSpan())
        {
            var (col, pat, metal) = SlotLook(v.MatId, p);
            float k = v.R / 200f;
            var c = new Color(Math.Min(255, (int)(col.R * k)), Math.Min(255, (int)(col.G * k)), Math.Min(255, (int)(col.B * k)), (pat << 4) | metal);
            // Grass is lit as the ground under it: its blades' own faces would flash in a back light.
            var n = p.Part == "tuft" ? Vector3.Up : Vector3.Normalize(Vector3.TransformNormal(v.Norm, world));
            units3D.Add(new(Vector3.Transform(v.Pos, world), n, c, v.MatId == 14 ? Glowing(1) : new Vector2(v.U, v.V)));
        }
    }

    /// A flame tongue of the kit, coloured and lit by itself.
    void Tongue(Vector3 at, float wide, float high, float lean, float turn, Color col)
    {
        if (CampKit.Value is not { } kit || !kit.Parts.TryGetValue("flame", out var verts)) return;
        var world = Matrix.CreateRotationY(turn) * Matrix.CreateScale(wide, high, wide) * Matrix.CreateTranslation(at);
        units3D.Reserve(verts.Length);
        var c = new Color(col.R, col.G, col.B, (byte)0);
        foreach (ref readonly var v in verts.AsSpan())
        {
            var p = Vector3.Transform(v.Pos, world);
            p.X += lean * v.Pos.Y * v.Pos.Y * high;
            units3D.Add(new(p, Vector3.UnitZ, c, Glowing(1)));
        }
    }

    static float Wave(float x, float z, int seed) =>
        MathF.Sin(x * 0.11f + seed) * MathF.Cos(z * 0.083f + seed * 0.7f) + 0.5f * MathF.Sin(x * 0.047f - z * 0.061f + seed * 1.9f);

    /// The ground's height: flat where the camp stands, rising into the country behind.
    internal static float Height(float x, float z, CampWorld w)
    {
        float back = Math.Clamp((-z - w.Flat) / 38f, 0, 1), side = Math.Clamp((MathF.Abs(x) - 24) / 30f, 0, 1);
        float up = Math.Max(back * back, side * side * 0.6f);
        float h = up * w.Roll * (6.5f + 3.2f * Wave(x, z, w.Seed));
        if (w.Mound.W <= 0) return h;
        float k = Math.Clamp((w.Mound.Z * 1.6f - Vector2.Distance(new Vector2(x, z), new Vector2(w.Mound.X, w.Mound.Y))) / (w.Mound.Z * 0.6f), 0, 1);
        return h + w.Mound.W * k * k * (3 - 2 * k);
    }

    static float Noise(int x, int z, int seed) => Ease.Hash(x * 73856 + z * 19349 + seed * 83492);

    void Ground(CampWorld w)
    {
        // Rows packed near the camp, wider apart toward the hills: a strip of the screen gets about the same number of faces.
        var rows = new List<float> { 24 };
        for (float z = 24; z > -90;) { z -= z > -14 ? 0.7f : z > -30 ? 1.6f : 4f; rows.Add(z); }
        const float half = 62, step = 0.9f;
        int cols = (int)(half * 2 / step);
        var pos = new Vector3[rows.Count, cols + 1];
        for (int j = 0; j < rows.Count; j++)
            for (int i = 0; i <= cols; i++)
            {
                float x = -half + i * step + (Noise(i, j, w.Seed) - 0.5f) * 0.5f, z = rows[j] + (Noise(j, i, w.Seed + 1) - 0.5f) * 0.35f;
                pos[j, i] = new Vector3(x, Height(x, z, w) + (Noise(i, j, w.Seed + 2) - 0.5f) * 0.03f, z);
            }
        Color Paint(Vector3 c, int i, int j)
        {
            float patch = Wave(c.X * 5.3f, c.Z * 6.1f, w.Seed + 3) * 0.075f + (Noise(i, j, w.Seed + 4) - 0.5f) * 0.09f;
            var col = Color.Lerp(w.Grass, w.Hill, Math.Clamp((-c.Z - w.Flat - 1) / 22f, 0, 1));
            float worn = 0;
            foreach (var (at, r) in w.Trodden)
            {
                float d = Vector2.Distance(new Vector2(c.X, c.Z), at) / r + (Noise(i, j, 11) - 0.5f) * 0.5f;
                worn = Math.Max(worn, Math.Clamp((1.25f - d) / 0.5f, 0, 1));
            }
            col = Color.Lerp(col, w.Earth, worn * 0.85f);
            return new Color(Kit.Mul(col, 1 + patch).ToVector3()) { A = 0 };
        }
        for (int j = 0; j + 1 < rows.Count; j++)
            for (int i = 0; i < cols; i++)
            {
                Vector3 a = pos[j, i], b = pos[j, i + 1], c = pos[j + 1, i + 1], d = pos[j + 1, i];
                Face(a, b, c); Face(a, c, d);
                void Face(Vector3 p, Vector3 q, Vector3 r)
                {
                    var n = Vector3.Normalize(Vector3.Cross(q - p, r - p));
                    if (n.Y < 0) n = -n;
                    var mid = (p + q + r) / 3;
                    var col = Paint(mid, (int)(mid.X * 3), (int)(mid.Z * 3));
                    units3D.Add(new(p, n, col, new(p.X, p.Z))); units3D.Add(new(q, n, col, new(q.X, q.Z))); units3D.Add(new(r, n, col, new(r.X, r.Z)));
                }
            }
    }

    static bool NoShadowPiece(string part) => part == "tuft" || part.EndsWith("_lit", StringComparison.Ordinal);

    void BuildStill(CampWorld w)
    {
        units3D.N = 0;
        Ground(w);
        foreach (var p in w.Pieces)
        {
            if (NoShadowPiece(p.Part)) continue;
            var at = p.Pos;
            at.Y += Height(at.X, at.Z, w);
            Piece(p with { Pos = at });
        }
        still?.Dispose();
        still = new VertexBuffer(gd, VertexPNCT.Decl, Math.Max(3, units3D.N), BufferUsage.WriteOnly);
        if (units3D.N > 0) still.SetData(units3D.A, 0, units3D.N);

        units3D.N = 0;
        foreach (var p in w.Pieces)
        {
            if (!NoShadowPiece(p.Part)) continue;
            var at = p.Pos;
            at.Y += Height(at.X, at.Z, w);
            Piece(p with { Pos = at });
        }
        stillNoShadow?.Dispose();
        stillNoShadow = units3D.N > 0 ? new VertexBuffer(gd, VertexPNCT.Decl, units3D.N, BufferUsage.WriteOnly) : null;
        if (stillNoShadow != null) stillNoShadow.SetData(units3D.A, 0, units3D.N);
        stillKey = w.Key;
        shadowVer = -1;
    }

    void Blazes(CampWorld w)
    {
        for (int i = 0; i < w.Fires.Count; i++)
        {
            var f = w.Fires[i];
            if (!f.Lit) continue;
            for (int j = 0; j < 6; j++)
            {
                float a = j * 2.4f + i, beat = 0.72f + 0.28f * MathF.Sin(clock * (6.1f + j * 1.3f) + j * 2.1f + i * 4);
                var off = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * (j == 0 ? 0 : 0.2f) * f.Size;
                float tall = (j == 0 ? 1.15f : 0.68f) * beat * f.Size;
                var at = f.Pos + off + new Vector3(0, 0.1f, 0);
                float lean = 0.12f * MathF.Sin(clock * 3.3f + j + i);
                Tongue(at, 0.9f * f.Size, tall, lean, a + clock * 0.7f, j == 0 ? new Color(255, 134, 30) : j % 2 == 0 ? new Color(230, 82, 22) : new Color(255, 164, 40));
                if (j < 2) Tongue(at + new Vector3(0, 0, 0.17f * f.Size), 0.55f * f.Size, tall * 0.62f, lean, -a - clock, new Color(255, 226, 138));
            }
            for (int s = 0; s < 14; s++) // sparks going up
            {
                float k = (clock * (0.35f + Ease.Hash(s) * 0.3f) + Ease.Hash(s + i * 31)) % 1f;
                var at = f.Pos + new Vector3(MathF.Sin(k * 7 + s) * 0.28f * f.Size, 0.5f + k * 2.1f * f.Size, MathF.Cos(k * 5 + s * 2) * 0.22f * f.Size);
                Tongue(at, 0.1f * (1 - k), 0.07f * (1 - k) + 0.02f, 0, s, Color.Lerp(new Color(255, 220, 120), new Color(200, 70, 20), k));
            }
        }
        for (int i = 0; i < w.Candles.Count; i++)
            Tongue(w.Candles[i], 0.14f, 0.09f + 0.015f * MathF.Sin(clock * 7 + i * 2), 0.05f * MathF.Sin(clock * 3 + i), 0, new Color(255, 206, 108));
    }

    void DrawCamp(bool shadow = false)
    {
        gd.SetVertexBuffer(still);
        gd.DrawPrimitives(PrimitiveType.TriangleList, 0, still!.VertexCount / 3);
        if (!shadow && stillNoShadow != null)
        {
            gd.SetVertexBuffer(stillNoShadow);
            gd.DrawPrimitives(PrimitiveType.TriangleList, 0, stillNoShadow.VertexCount / 3);
        }
        if (units3D.N > 0) units3D.Draw(gd, PrimitiveType.TriangleList, units3D.N / 3);
    }

    /// Set the fires' and lanterns' light on the shading; the strongest by night.
    void Lights(Shading sh, CampWorld w, float dark)
    {
        Array.Clear(sh.Glow); Array.Clear(sh.GlowCol); Array.Clear(sh.Lamps);
        float night = 0.3f + 2.4f * dark;
        for (int i = 0; i < Math.Min(sh.Glow.Length, w.Fires.Count); i++)
        {
            var f = w.Fires[i];
            float flick = 0.9f + 0.1f * MathF.Sin(clock * 11 + i * 3) * MathF.Sin(clock * 6.3f + i);
            var at = f.Pos + new Vector3(0, 0.85f, 0);
            sh.Glow[i] = new Vector4(at, night * flick * (f.Lit ? 1 : 0.2f));
            sh.GlowCol[i] = new Vector4(1.15f, 0.55f, 0.18f, 2.8f * f.Size * w.Reach);
        }
        if (dark > 0.05f)
            for (int i = 0; i < Math.Min(sh.Lamps.Length, w.Lanterns.Count); i++)
                sh.Lamps[i] = new Vector4(w.Lanterns[i], 0.22f * dark);
    }

    /// Draw the camp and its people into a `width` x `height` texture, clear where the sky shows. One sun or moon with its
    /// shadows, the fires' light over it, and the country fading into the haze with distance.
    public void RenderCamp(int width, int height, CampWorld w, IReadOnlyList<Unit> men, int pixel, bool cheer, float dt, bool shadows)
    {
        if (width < 16 || height < 16 || shading == null || puppet3D == null) return;
        var sh = shading;
        if (rt == null || rt.Width != width || rt.Height != height)
        {
            rt?.Dispose();
            rt = new RenderTarget2D(gd, width, height, false, SurfaceFormat.Color, DepthFormat.Depth24);
        }
        Frame(width, height);
        clock = Ui.Instant ? 3.2f : clock + dt;
        int hw = Math.Max(8, width / pixel), hh = Math.Max(8, height / pixel);
        if (rtCol == null || rtNd == null || rtCol.Width != hw || rtCol.Height != hh)
        {
            rtCol?.Dispose(); rtNd?.Dispose();
            rtCol = new RenderTarget2D(gd, hw, hh, false, SurfaceFormat.Color, DepthFormat.Depth24, 0, RenderTargetUsage.PreserveContents);
            rtNd = new RenderTarget2D(gd, hw, hh, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        }
        if (stillKey != w.Key) BuildStill(w);
        Sky.Set(new Weather(w.Hour, 0, 0));
        float dark = DarkAt(w.Hour);
        // The way the light travels: by day from over your left shoulder, lower toward evening; the moon from behind on the right.
        var from = dark > 0.7f ? new Vector3(0.55f, 0.62f, -0.5f) : new Vector3(-0.62f, 0.75f - 0.45f * dark, 0.5f);
        var light = -Vector3.Normalize(from);

        units3D.N = 0;
        puppet3D.Now = clock;
        puppet3D.Winner = cheer ? 0 : -1;
        puppet3D.BeginCamera(view);
        campFrustum.Matrix = view * proj;
        Heraldry? lastArms = null;
        BannerAtlas.Cell? lastBanner = null;
        bool hasLastArms = false;
        const float NearLod2 = 24f * 24f, MidLod2 = 40f * 40f;
        for (int mi = 0; mi < men.Count; mi++)
        {
            var u = men[mi];
            var center = new Vector3(u.Pos.X, u.Altitude + 1.4f, u.Pos.Y);
            // Skip units waiting behind the camera or well off-screen (e.g. title marchers inside the gate at z=80).
            if (campFrustum.Contains(new BoundingSphere(center, 6f)) == ContainmentType.Disjoint) continue;
            float d2 = Vector3.DistanceSquared(center, Eye);
            puppet3D.Detail = d2 < NearLod2 ? 0 : d2 < MidLod2 ? 1 : 2;
            var arms = ArmsOf?.Invoke(u);
            puppet3D.Colours = arms;
            if (!hasLastArms || !Equals(arms, lastArms))
            {
                lastArms = arms;
                lastBanner = arms is { } a ? BannerAtlas.Now?.Get(a) : null;
                hasLastArms = true;
            }
            puppet3D.Arms = lastBanner;
            puppet3D.TryDraw(u, u.Altitude); // Altitude: a sentry up on a tower
        }
        puppet3D.Detail = 0;
        foreach (var (foot, arms, wave) in w.Banners) puppet3D.Banner(new Vector2(foot.X, foot.Z), foot.Y, arms, clock * 1.3f + wave, scale: 0.62f);
        foreach (var p in w.Moving) Piece(p);
        Blazes(w);

        var keep = gd.RenderTargetCount > 0 ? gd.GetRenderTargets() : null;
        var (fog, mapFog, cut, cutEye, torch, groundMap, hearth) = (sh.Fog, sh.MapFog, sh.Cut, sh.CutEye, sh.Torch, sh.GroundMap, sh.Hearth);
        Array.Copy(sh.Glow, savedGlow, savedGlow.Length);
        Array.Copy(sh.GlowCol, savedGlowCol, savedGlowCol.Length);
        Array.Copy(sh.Lamps, savedLamps, savedLamps.Length);
        sh.Fog = new Vector2(30, 105); sh.MapFog = default; sh.Cut = 0; sh.CutEye = default; sh.Torch = default; sh.GroundMap = null; sh.Hearth = 1;
        Lights(sh, w, dark);
        gd.BlendState = BlendState.Opaque;
        gd.DepthStencilState = DepthStencilState.Default;
        gd.RasterizerState = RasterizerState.CullNone;
        if (shadows)
        {
            bool shadowFresh = !Ui.Instant
                && shadowVer == sh.ShadowVersion
                && shadowStillKey == stillKey
                && shadowMenCount == men.Count
                && MathF.Abs(shadowHour - w.Hour) < 0.01f
                && clock >= shadowAt && clock - shadowAt < 0.04f;
            if (!shadowFresh)
            {
                // Cascade 0 + Cascade 1 at Shade*1.08 already cover the entire ±62 m camp/title scene; Cascade 2 is empty void.
                sh.AimSun(new Vector3(0, 0, -2), w.Shade * 1.08f, light);
                gd.Textures[1] = null;
                gd.SetRenderTarget(sh.ShadowMap);
                gd.Clear(Color.White);
                sh.ForEachCascade(() =>
                {
                    gd.DepthStencilState = DepthStencilState.Default;
                    gd.RasterizerState = RasterizerState.CullNone;
                    gd.BlendState = BlendState.Opaque;
                    sh.Setup(sh.Unit3D, Matrix.Identity, sh.LightEye, clock, false, 0);
                    sh.Unit3D.Parameters["ShadowMap"].SetValue((Texture2D?)null);
                    sh.Unit3D.Parameters["View"].SetValue(sh.LightView);
                    sh.Unit3D.CurrentTechnique = sh.Unit3D.Techniques["Unit3DShadow"];
                    sh.Unit3D.CurrentTechnique.Passes[0].Apply();
                    DrawCamp(shadow: true);
                }, maxCascades: 2);
                shadowVer = sh.ShadowVersion;
                shadowStillKey = stillKey;
                shadowMenCount = men.Count;
                shadowHour = w.Hour;
                shadowAt = clock;
            }
        }
        gd.SetRenderTarget(rtNd);
        gd.Clear(Color.Transparent);
        gd.SetRenderTarget(rtCol);
        gd.Clear(Color.Transparent);
        gd.SetRenderTargets(rtCol, rtNd);
        gd.BlendState = BlendState.Opaque;
        gd.DepthStencilState = DepthStencilState.Default;
        gd.RasterizerState = RasterizerState.CullNone;
        sh.Setup(sh.Unit3D, view * proj, Eye, clock, shadows, 0.12f);
        sh.Unit3D.Parameters["SunDir"].SetValue(light);
        // The night is held darker than the field's, so the fires are what you see by.
        sh.Unit3D.Parameters["SunColor"].SetValue(Sky.SunColor * MathHelper.Lerp(1, 0.5f * w.Moon, dark));
        sh.Unit3D.Parameters["SkyColor"].SetValue(Sky.SkyColor * MathHelper.Lerp(1, 0.68f * w.Moon, dark));
        sh.Unit3D.Parameters["View"].SetValue(view);
        sh.Unit3D.CurrentTechnique = sh.Unit3D.Techniques["Unit3D"];
        sh.Unit3D.CurrentTechnique.Passes[0].Apply();
        DrawCamp();
        sh.PixelPostTo(rt, rtCol, rtNd, pixel, Vector3.One, outlineCfg: new Vector4(0.55f, 0.45f, 0.6f, 1f));

        (sh.Fog, sh.MapFog, sh.Cut, sh.CutEye, sh.Torch, sh.GroundMap, sh.Hearth) = (fog, mapFog, cut, cutEye, torch, groundMap, hearth);
        Array.Copy(savedGlow, sh.Glow, savedGlow.Length);
        Array.Copy(savedGlowCol, sh.GlowCol, savedGlowCol.Length);
        Array.Copy(savedLamps, sh.Lamps, savedLamps.Length);
        if (keep != null) gd.SetRenderTargets(keep); else gd.SetRenderTarget(null);
    }
}
