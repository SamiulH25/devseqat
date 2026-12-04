using Microsoft.Xna.Framework;

namespace Ironfield;

/// `--bake-sprites --3d`: the 2D body, helm, weapon, leg and sleeve parts rendered from the 3D meshes, so the
/// sprites show the same gear as the models. Each render is fitted into the box the code-painted part fills, so the
/// 2D rig (Puppet, Ui.Portrait) places it as before. Shields stay painted (they carry the side's charge, which the 3D draws on
/// at run time), as do heads, hands, boots, capes and beasts.
public static class SpriteBake3D
{
    const int Super = 4;
    enum View { Front, Side, Back }
    static readonly float[] TeamShades = { 0.55f, 0.72f, 0.9f, 1.06f };

    /// Replaces every part that has a mesh; returns the keys replaced.
    public static HashSet<string> Apply(List<SpriteSheet.Part> parts, Heraldry[] sides)
    {
        var kit = MeshKit3D.TryLoad() ?? throw new FileNotFoundException("no Data/meshes/units3d.bin");
        var painted = MeshKit3D.PaintedTexPath() is { } p ? Png.Decode(File.ReadAllBytes(p)) : default;
        var done = new HashSet<string>();
        for (int i = 0; i < parts.Count; i++)
        {
            var part = parts[i];
            int slash = part.Key.LastIndexOf('/');
            if (!int.TryParse(part.Key[(slash + 1)..], out int pal)) continue; // neutral parts
            var box = Bounds(part);
            if (box.Width < 3 || box.Height < 3 || Layers(kit, part.Key[..slash]) is not var (layers, view, keepShape) || layers.Length == 0) continue;
            var cols = new Vector3[UnitMatTable.Slots];
            UnitMatTable.Fill(0, -1, 0, false, Color.White, cols);
            var side = sides[pal];
            cols[1] = side.Cloth.ToVector3() * 1.16f; cols[2] = side.ClothDark.ToVector3() * 1.18f; cols[3] = side.Trim.ToVector3() * 1.24f;
            var px = new Color[part.W * part.H];
            // Two layer groups are a limb: upper piece in the top half of the box, lower piece in the bottom half.
            for (int g = 0; g < layers.Length; g++)
            {
                int h = box.Height / layers.Length;
                var at = new Rectangle(box.X, box.Y + g * h, box.Width, g == layers.Length - 1 ? box.Height - g * h : h);
                // A closed helm's slots show its dark inside; an open helm is lit all over, so no shadow lies across the face.
                bool slots = part.Key.StartsWith("helm.") && (part.Key.Contains("barbute") || part.Key.Contains("sallet")
                    || kit.Resolve(new Look(part.Key.Split('.')[1], "tunic", "cloth", "boots", "skin", "none", "none", false, false, false)).FullEnclosedHelm);
                Render(layers[g], view, at, keepShape, slots, cols, painted, px, part.W);
            }
            // A helm keeps to the painted silhouette: the face opening is where the painted helm left it.
            if (part.Key.StartsWith("helm."))
                for (int k = 0; k < px.Length; k++)
                    if (part.Px[k].A == 0) px[k] = default;
            Outline(px, part.W, part.H);
            parts[i] = part with { Px = px };
            done.Add(part.Key);
        }
        return done;
    }

    static (MeshKit3D.Vert[][][] Layers, View View, bool KeepShape)? Layers(MeshKit3D kit, string name)
    {
        var s = name.Split('.');
        Look Wear(string head = "none", string body = "tunic", string legs = "cloth", string weapon = "none") =>
            new(head, body, legs, "boots", "skin", "none", weapon, false, false, false);
        View V(string v) => v == "s" ? View.Side : v == "b" ? View.Back : View.Front;
        MeshKit3D.Vert[][][] One(params MeshKit3D.Vert[][] m) => m.All(a => a.Length == 0) ? [] : [m];
        MeshKit3D.Vert[][][] Two(MeshKit3D.Vert[] a, MeshKit3D.Vert[] b) => a.Length == 0 || b.Length == 0 ? [] : [[a], [b]];
        switch (s[0])
        {
            case "torso" when s.Length == 3:
                var t = kit.Resolve(Wear(body: s[1]));
                return (One(t.Chest, t.Shoulders, t.PauldronL, t.PauldronR, t.Belt, t.Skirt), V(s[2]), false);
            case "helm" when s.Length == 3: return (One(kit.Resolve(Wear(head: s[1])).Helm), V(s[2]), false);
            case "leg" when s.Length == 2:
                var l = kit.Resolve(Wear(legs: s[1]));
                return (Two(l.Thigh, l.Shin), View.Front, false);
            case "sleeve" when s.Length == 2:
                var a = kit.Resolve(Wear(body: s[1]));
                return (Two(a.UArm, a.FArm), View.Front, false);
            case var w when s.Length == 1 && Look.Weapons.Contains(w):
                var mesh = kit.Resolve(Wear(weapon: w)).Weapon;
                if (mesh.Length == 0) return null;
                // The broad face of a blade or bow: whichever of the two sideways axes it spreads further along.
                bool edge = mesh.Max(v => v.Pos.Z) - mesh.Min(v => v.Pos.Z) > mesh.Max(v => v.Pos.X) - mesh.Min(v => v.Pos.X);
                return (One(mesh), edge ? View.Side : View.Front, true);
            default: return null;
        }
    }

    static Rectangle Bounds(SpriteSheet.Part p)
    {
        int x0 = p.W, y0 = p.H, x1 = -1, y1 = -1;
        for (int y = 0; y < p.H; y++)
            for (int x = 0; x < p.W; x++)
                if (p.Px[y * p.W + x].A > 0) { x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
        // Inside the painted box, one pixel in: the outline goes back round it.
        return new Rectangle(x0 + 1, y0 + 1, x1 - x0 - 1, y1 - y0 - 1);
    }

    /// Orthographic, y up, supersampled; a pixel takes the commonest of its samples' flat colours, so it stays pixel art.
    static void Render(MeshKit3D.Vert[][] meshes, View view, Rectangle box, bool keepShape, bool slots, Vector3[] cols,
        (Color[] Px, int W, int H) tex, Color[] into, int stride)
    {
        Vector3 Eye(Vector3 p) => view switch { View.Side => new(p.Z, p.Y, p.X), View.Back => new(-p.X, p.Y, -p.Z), _ => p };
        var all = meshes.SelectMany(m => m).Select(v => Eye(v.Pos)).ToList();
        var min = all.Aggregate(Vector3.Min); var max = all.Aggregate(Vector3.Max);
        int w = box.Width * Super, h = box.Height * Super;
        float sy = h / Math.Max(1e-4f, max.Y - min.Y), sx = w / Math.Max(1e-4f, max.X - min.X);
        // A weapon keeps its proportions (a thin haft must not fatten to fill the box), but never under a pixel wide.
        if (keepShape) sx = Math.Clamp(sy, Math.Min(sx, Super * 1.2f / Math.Max(0.02f, max.X - min.X)), sx);
        float ox = (w - (max.X - min.X) * sx) / 2;
        var depth = new float[w * h]; Array.Fill(depth, float.MinValue);
        var col = new uint[w * h];
        var light = Vector3.Normalize(new Vector3(-0.45f, 0.55f, 0.7f));
        foreach (var mesh in meshes)
            for (int i = 0; i + 2 < mesh.Length; i += 3)
            {
                Vector3 P(int k) { var e = Eye(mesh[i + k].Pos); return new((e.X - min.X) * sx + ox, (max.Y - e.Y) * sy, e.Z); }
                Vector3 a = P(0), b = P(1), c = P(2);
                float area = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
                if (MathF.Abs(area) < 1e-6f) continue;
                var n = Eye(mesh[i].Norm + mesh[i + 1].Norm + mesh[i + 2].Norm);
                if (n.LengthSquared() > 0) n.Normalize();
                // A face turned away is the inside seen through an opening (a visor slot, a T-cut): dark.
                bool inside = slots && n.Z < -0.2f;
                float lit = Vector3.Dot(n.Z < 0 ? -n : n, light);
                float shade = inside ? 0.35f : lit > 0.82f ? 1.12f : lit > 0.45f ? 0.94f : lit > 0.15f ? 0.76f : 0.6f;
                var v0 = mesh[i];
                var own = new Vector3(v0.R, v0.G, v0.B) / 255f;
                bool team = v0.MatId is >= 1 and <= 3;
                var mat = v0.MatId < cols.Length ? cols[v0.MatId] : Vector3.One;
                for (int y = Math.Max(0, (int)Math.Min(a.Y, Math.Min(b.Y, c.Y))); y <= Math.Min(h - 1, (int)Math.Max(a.Y, Math.Max(b.Y, c.Y))); y++)
                    for (int x = Math.Max(0, (int)Math.Min(a.X, Math.Min(b.X, c.X))); x <= Math.Min(w - 1, (int)Math.Max(a.X, Math.Max(b.X, c.X))); x++)
                    {
                        float qx = x + 0.5f, qy = y + 0.5f;
                        float wa = ((b.X - qx) * (c.Y - qy) - (b.Y - qy) * (c.X - qx)) / area;
                        float wb = ((c.X - qx) * (a.Y - qy) - (c.Y - qy) * (a.X - qx)) / area;
                        float wc = 1 - wa - wb;
                        if (wa < 0 || wb < 0 || wc < 0) continue;
                        float z = wa * a.Z + wb * b.Z + wc * c.Z;
                        if (z <= depth[y * w + x]) continue;
                        var rgb = own;
                        if (v0.U >= MeshKit3D.PaintedFrom && tex.Px != null)
                        {
                            float u = wa * v0.U + wb * mesh[i + 1].U + wc * mesh[i + 2].U, tv = wa * v0.V + wb * mesh[i + 1].V + wc * mesh[i + 2].V;
                            // The painted atlas, as unit3d.glsl reads it, its lightness cut to quarters.
                            float cell = MathF.Floor(u / MeshKit3D.PaintedFrom) - 1;
                            float au = u - (cell + 1) * MeshKit3D.PaintedFrom; au -= MathF.Floor(au);
                            float av = tv - MathF.Floor(tv);
                            int tx = Math.Clamp((int)((cell % 8 + au) / 8 * tex.W), 0, tex.W - 1);
                            int ty = Math.Clamp((int)((MathF.Floor(cell / 8) + av) / 16 * tex.H), 0, tex.H - 1);
                            var t = tex.Px[ty * tex.W + tx].ToVector3() * 2;
                            rgb *= new Vector3(MathF.Round(t.X * 4), MathF.Round(t.Y * 4), MathF.Round(t.Z * 4)) / 4;
                        }
                        // Team cloth takes one of a few set lightnesses of the side's colour, so a colour swap makes every side.
                        float s = shade;
                        if (team) { s = TeamShades.MinBy(k => MathF.Abs(k - shade * (rgb.X + rgb.Y + rgb.Z) / 3)); rgb = Vector3.One; }
                        depth[y * w + x] = z;
                        col[y * w + x] = new Color(Vector3.Clamp(rgb * mat * s, Vector3.Zero, Vector3.One)).PackedValue;
                    }
            }
        var seen = new Dictionary<uint, int>();
        for (int y = 0; y < box.Height; y++)
            for (int x = 0; x < box.Width; x++)
            {
                seen.Clear();
                int hit = 0;
                for (int j = 0; j < Super; j++)
                    for (int i = 0; i < Super; i++)
                    {
                        int k = (y * Super + j) * w + x * Super + i;
                        if (col[k] == 0) continue;
                        hit++;
                        seen[col[k]] = seen.GetValueOrDefault(col[k]) + 1;
                    }
                // A weapon is thin: a quarter of a pixel is enough to draw it.
                if (hit >= (keepShape ? 4 : 7))
                    into[(box.Y + y) * stride + box.X + x] = new Color { PackedValue = seen.MaxBy(kv => kv.Value).Key };
            }
    }

    static void Outline(Color[] px, int w, int h)
    {
        var src = (Color[])px.Clone();
        var ink = new Color(32, 24, 30);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (src[y * w + x].A == 0 && (x > 0 && src[y * w + x - 1].A > 0 || x < w - 1 && src[y * w + x + 1].A > 0
                    || y > 0 && src[(y - 1) * w + x].A > 0 || y < h - 1 && src[(y + 1) * w + x].A > 0))
                    px[y * w + x] = ink;
    }
}
