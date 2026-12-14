using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ironfield;

/// The menus' soldier pictures from the 3D models, one small texture a look and palette, at the sprites' art-pixel size
/// so `Hud.Portrait` lays them out as it laid the 2D parts. A picture cannot be rendered in the middle of the UI's
/// drawing, so a new one is asked for (the box stays empty for that frame) and made by `Flush` before the next.
sealed class Portrait3D(GraphicsDevice gd, Shading sh, MeshKit3D kit, Func<bool> on)
{
    public static Portrait3D? Now;

    /// The picture covers this much ground, metres: across, and from just under the feet to over a plumed helm.
    const float Wide = 2.6f, Bottom = -0.1f;
    public const float Top = 2.9f;

    readonly Dictionary<(Look, Heraldry), Texture2D> done = new();
    readonly Dictionary<(Look, Heraldry), (UnitType Type, int Palette)> asked = new();
    readonly Verts<VertexPNCT> verts = new();
    RenderTarget2D? scratchCol, scratchNd;
    Puppet3D? puppet;

    public bool On => on();
    /// Pictures asked for and not yet made: a screenshot waits a frame for them.
    public bool Pending => asked.Count > 0 || askedItems.Count > 0;

    readonly Dictionary<(string, int), Texture2D> items = new();
    readonly HashSet<(string, int)> askedItems = new();

    /// A gear piece's own 3D model in three-quarter view (the hover preview of its icon), or null the first frame it is wanted.
    public Texture2D? Item(GearDef g, int palette)
    {
        if (items.TryGetValue((g.Id, palette), out var tex)) return tex;
        askedItems.Add((g.Id, palette));
        return null;
    }

    /// The picture, or null the first frame it is wanted.
    public Texture2D? Get(UnitType t, int palette)
    {
        var key = (t.Look, Style.Sides[palette]);
        if (done.TryGetValue(key, out var tex)) return tex;
        asked[key] = (t, palette);
        return null;
    }

    /// Make the pictures asked for since the last frame. Call with no sprite batch open: it changes render targets.
    public void Flush()
    {
        if (!Pending) return;
        var keep = gd.GetRenderTargets();
        Sky.Set(new Weather(13, 0, 0));
        foreach (var (key, (type, palette)) in asked) done[key] = Render(type, palette);
        asked.Clear();
        foreach (var (id, palette) in askedItems) items[(id, palette)] = RenderItem(Gear.Get(id), palette);
        askedItems.Clear();
        gd.SetRenderTargets(keep);
    }

    Texture2D Render(UnitType t, int palette)
    {
        puppet ??= new Puppet3D(kit, verts) { ExactLook = true };
        int w = (int)MathF.Ceiling(Wide / Art.Px), h = (int)MathF.Ceiling((Top - Bottom) / Art.Px);
        const float Facing = MathHelper.PiOver2;
        // On foot: the portrait is the man (his horse's head is drawn behind it by the caller).
        var u = new Unit { Index = 3, Palette = palette, Coat = 1, Type = t, Facing = Facing, ViewFacing = Facing, Heading = Facing, ViewHeading = Facing, EnemyDist = 2 };
        float a = Facing + 0.4f;
        var dir = new Vector3(MathF.Cos(a), 0, MathF.Sin(a));
        var view = Matrix.CreateLookAt(dir * 8, Vector3.Zero, Vector3.Up);
        var proj = Matrix.CreateOrthographicOffCenter(-w * Art.Px / 2, w * Art.Px / 2, Top - h * Art.Px, Top, 0.1f, 20);

        verts.N = 0;
        puppet.Now = 1;
        puppet.Detail = 0;
        puppet.BeginCamera(view);
        puppet.TryDraw(u, 0);
        return Shoot(w, h, view, proj, dir);
    }

    /// Light and draw what the puppet laid into `verts`, then the pixel pass (outline) into a new texture.
    Texture2D Shoot(int w, int h, Matrix view, Matrix proj, Vector3 dir)
    {
        if (scratchCol == null || scratchNd == null || scratchCol.Width != w || scratchCol.Height != h)
        {
            scratchCol?.Dispose(); scratchNd?.Dispose();
            scratchCol = new RenderTarget2D(gd, w, h, false, SurfaceFormat.Color, DepthFormat.Depth24, 0, RenderTargetUsage.PreserveContents);
            scratchNd = new RenderTarget2D(gd, w, h, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        }
        var col = scratchCol;
        var nd = scratchNd;
        var rt = new RenderTarget2D(gd, w, h, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        gd.SetRenderTarget(nd); gd.Clear(Color.Transparent);
        gd.SetRenderTarget(col); gd.Clear(Color.Transparent);
        if (verts.N > 0)
        {
            gd.SetRenderTargets(col, nd);
            gd.BlendState = BlendState.Opaque;
            gd.DepthStencilState = DepthStencilState.Default;
            gd.RasterizerState = RasterizerState.CullNone;
            sh.Setup(sh.Unit3D, view * proj, dir * 8, 1f, false, 0.45f);
            var right = Vector3.Normalize(Vector3.Cross(Vector3.Up, dir));
            sh.Unit3D.Parameters["SunDir"].SetValue(-Vector3.Normalize(dir * 0.8f - right * 0.4f + Vector3.Up * 0.5f));
            sh.Unit3D.Parameters["View"].SetValue(view);
            sh.Unit3D.CurrentTechnique = sh.Unit3D.Techniques["Unit3D"];
            sh.Unit3D.CurrentTechnique.Passes[0].Apply();
            verts.Draw(gd, PrimitiveType.TriangleList, verts.N / 3);
        }
        sh.PixelPostTo(rt, col, nd, 1, Vector3.One, outlineCfg: new Vector4(0.95f, 0.85f, 0.90f, 1f));
        return rt;
    }

    /// Texels across an item picture: fitted to the piece, so a dagger is drawn as large as a pike.
    const int ItemPx = 64;

    /// A piece alone (weapon, shield, helm) or on a bare man (body armour, a mount under its rider), lit from the upper
    /// left and seen from the right and a little above.
    Texture2D RenderItem(GearDef g, int palette)
    {
        puppet ??= new Puppet3D(kit, verts) { ExactLook = true };
        var bare = new Look("none", "tunic", "cloth", "boots", "skin", "none", "none", false, false, false);
        var dir = Vector3.Normalize(new Vector3(0.55f, 0.35f, 1f));
        var view = Matrix.CreateLookAt(dir * 8, Vector3.Zero, Vector3.Up);
        verts.N = 0;
        puppet.Now = 1;
        puppet.Detail = 0;
        puppet.BeginCamera(view);
        switch (g.Slot)
        {
            case "weapon":
                var lw = kit.Resolve(bare with { Weapon = g.Look });
                // Laid corner to corner, point up and right, the flat of the blade (the axe's face, the bow's curve) to the eye.
                var turn = (lw.WeaponEdgeZ || Look.Ranged(g.Look) ? Matrix.CreateRotationY(MathHelper.PiOver2) : Matrix.Identity) * Matrix.CreateRotationZ(-MathHelper.PiOver4);
                puppet.DrawItem(lw.Weapon, turn, palette);
                break;
            case "shield":
                puppet.DrawItem(kit.Resolve(bare with { Shield = g.Look, ShieldPiece = g.Id }).Shield, Matrix.Identity, palette);
                break;
            case "helm":
                puppet.DrawItem(kit.Resolve(bare with { Head = g.Look, HelmPiece = g.Id }).Helm, Matrix.Identity, palette);
                break;
            default:
                var t = Troops.All.First(x => x.Mount == null && x.Culture != "wild").Clone();
                t.Look = g.Slot == "body" ? bare with { Body = g.Look, Legs = g.Legs, Feet = g.Feet, BodyPiece = g.Id } : bare;
                const float Facing = MathHelper.PiOver2;
                var u = new Unit { Index = 3, Palette = palette, Coat = 1, Type = t, Facing = Facing, ViewFacing = Facing, Heading = Facing, ViewHeading = Facing, EnemyDist = 20 };
                if (g.Slot == "horse" && g.Mount != "") u.Horse = Troops.Mount(g.Mount);
                puppet.TryDraw(u, 0);
                break;
        }
        // Fit the picture to what was drawn, seen down the view: a square with a little room.
        var lo = new Vector3(float.MaxValue); var hi = new Vector3(float.MinValue);
        // A banner on a coat's back runs off the top, so every man in every coat stands the same size.
        float top = g.Slot == "body" ? 2f : float.MaxValue;
        for (int i = 0; i < verts.N; i++)
        {
            if (verts.A[i].Position.Y > top) continue;
            var p = Vector3.Transform(verts.A[i].Position, view); lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p);
        }
        var mid = (lo + hi) / 2;
        float half = MathF.Max(hi.X - lo.X, hi.Y - lo.Y) * 0.55f + 0.01f;
        var proj = Matrix.CreateOrthographicOffCenter(mid.X - half, mid.X + half, mid.Y - half, mid.Y + half, -hi.Z - 1, -lo.Z + 1);
        return Shoot(ItemPx, ItemPx, view, proj, dir);
    }
}
