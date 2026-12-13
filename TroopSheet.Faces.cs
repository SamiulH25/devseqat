using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ironfield;

/// `IRONFIELD_FACES=/dir`: painted portraits beside the figures made from them: head from the front, three quarters, the side and
/// behind, and the whole body from two sides (`faces-men.png`, `faces-women.png`). `IRONFIELD_FACES_SEED` picks the campaign.
sealed partial class TroopSheet
{
    public static void Faces(GraphicsDevice gd, Art art, Shading? sh, MeshKit3D? kit, string dir)
    {
        if (sh == null || kit == null) return;
        Directory.CreateDirectory(dir);
        Sky.Set(new Weather(13, 0, 0));
        var sheet = new TroopSheet(gd, art, sh, kit);
        var c = Campaign.New(int.TryParse(Environment.GetEnvironmentVariable("IRONFIELD_FACES_SEED"), out int seed) ? seed : 5);
        var all = c.S.Characters.Where(x => !x.Dead && x.Age >= 16 && x.Kind is "lord" or "kin" or "knight").ToList();
        foreach (bool women in new[] { false, true })
        {
            // As many kinds of face as there are: one of each cut, beard and jaw first.
            var who = all.Where(x => x.Female == women).Select(x => (Ch: x, F: PortraitPainter.Of(c, x)))
                .GroupBy(p => (p.F.Cut, p.F.Beard, p.F.Jaw, Factions.PeopleOf(p.Ch.Culture) is "southern" or "steppe")).Select(g => g.First()).Take(16).ToList();
            const int Cols = 2, Gap = 4, Views = 4;
            int pw = PortraitPainter.W * 2, cw = pw + Views * W + 2 * W + Gap * 2, ch = PortraitPainter.H * 2 + Gap, rows = (who.Count + Cols - 1) / Cols;
            var px = Enumerable.Repeat(new Color(96, 98, 104), cw * Cols * ch * rows).ToArray();
            for (int i = 0; i < who.Count; i++)
            {
                var (chr, f) = who[i];
                int ox = i % Cols * cw, oy = i / Cols * ch;
                void Blit(Color[] src, int sw, int sh2, int at, int k)
                {
                    for (int y = 0; y < sh2 * k; y++)
                        for (int x = 0; x < sw * k; x++)
                            if (src[y / k * sw + x / k] is { A: > 0 } col) px[(oy + y) * cw * Cols + ox + at + x] = col;
                }
                Blit(PortraitPainter.Paint(f), PortraitPainter.W, PortraitPainter.H, 0, 2);
                var t = Troops.Get(Factions.NobleFoot(chr.Culture)).Clone();
                t.Mount = null;
                t.Look = MapScreen.HallLook(f, Factions.PeopleOf(chr.Culture), chr.Kind == "kin");
                float[] turn = { 0f, 0.65f, MathHelper.PiOver2, MathHelper.Pi };
                for (int v = 0; v < Views; v++) Blit(sheet.Person(t, f.Palette, turn[v], true), W, H, pw + Gap + v * W, 1);
                Blit(sheet.Person(t, f.Palette, 0.35f, false), W, H, pw + Gap + Views * W, 1);
                Blit(sheet.Person(t, f.Palette, 1.9f, false), W, H, pw + Gap + (Views + 1) * W, 1);
            }
            File.WriteAllBytes(Path.Combine(dir, women ? "faces-women.png" : "faces-men.png"), SpriteDump.Png(px, cw * Cols, ch * rows));
        }
    }

    /// One man of a kind, standing, as a picture for a menu.
    static TroopSheet? figures; // one for the game: its GPU things are not to be made again and dropped
    public static Texture2D Figure(GraphicsDevice gd, Art art, Shading sh, MeshKit3D kit, UnitType t, int palette)
    {
        var sheet = figures ??= new TroopSheet(gd, art, sh, kit);
        Sky.Set(new Weather(13, 0, 0)); // noon, as the troop sheets are lit; the screens set their own sky as they draw
        var t2 = t.Clone();
        t2.Mount = null;
        var tex = new Texture2D(gd, W, H);
        tex.SetData(sheet.Person(t2, palette, 0.35f, false));
        return tex;
    }

    Color[] Person(UnitType t, int palette, float turn, bool head)
    {
        var u = new Unit { Index = 3, Palette = palette, Type = t, Facing = MathHelper.PiOver2, ViewFacing = MathHelper.PiOver2, Heading = MathHelper.PiOver2, ViewHeading = MathHelper.PiOver2, EnemyDist = float.MaxValue, BareHanded = true, Hero = true };
        u.RenderLook = t.Look; u.RenderLookFor = t;
        float a = MathHelper.PiOver2 + turn, dist = head ? 1.75f : 4.1f;
        var target = new Vector3(0, head ? 1.55f : 0.93f, 0);
        return Shoot(u, target, target + new Vector3(MathF.Cos(a) * dist, head ? 0.06f : 0.45f, MathF.Sin(a) * dist));
    }

    Color[] Shoot(Unit u, Vector3 target, Vector3 eye)
    {
        var view = Matrix.CreateLookAt(eye, target, Vector3.Up);
        var proj = Matrix.CreatePerspectiveFieldOfView(0.55f, W / (float)H, 0.1f, 100);
        using var rtCol = new RenderTarget2D(gd, HalfW, HalfH, false, SurfaceFormat.Color, DepthFormat.Depth24, 0, RenderTargetUsage.PreserveContents);
        using var rtNd = new RenderTarget2D(gd, HalfW, HalfH, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        using var rtOut = new RenderTarget2D(gd, W, H, false, SurfaceFormat.Color, DepthFormat.None);
        gd.SetRenderTarget(rtNd); gd.Clear(Color.Transparent);
        gd.SetRenderTarget(rtCol); gd.Clear(Color.Transparent);
        units3D.N = 0;
        puppet3D!.Now = 1f; puppet3D.Detail = 0;
        puppet3D.BeginCamera(view);
        puppet3D.TryDraw(u, 0);
        gd.SetRenderTargets(rtCol, rtNd);
        gd.BlendState = BlendState.Opaque; gd.DepthStencilState = DepthStencilState.Default; gd.RasterizerState = RasterizerState.CullNone;
        var toCam = Vector3.Normalize(eye - target);
        var camRight = Vector3.Normalize(Vector3.Cross(Vector3.Up, toCam));
        sh!.Setup(sh.Unit3D, view * proj, eye, 1f, false, 0.45f);
        sh.Unit3D.Parameters["SunDir"].SetValue(-Vector3.Normalize(toCam * 0.78f - camRight * 0.42f + Vector3.Up * 0.52f));
        sh.Unit3D.Parameters["View"].SetValue(view);
        sh.Unit3D.CurrentTechnique = sh.Unit3D.Techniques["Unit3D"];
        sh.Unit3D.CurrentTechnique.Passes[0].Apply();
        units3D.Draw(gd, PrimitiveType.TriangleList, units3D.N / 3);
        sh.PixelPostTo(rtOut, rtCol, rtNd, PixelScale, Vector3.One, outlineCfg: new Vector4(0.95f, 0.85f, 0.90f, 1f));
        gd.SetRenderTarget(null);
        var px = new Color[W * H];
        rtOut.GetData(px);
        return px;
    }
}
