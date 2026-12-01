using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Ironfield;

/// The banner workshop (docs/pre-demo/BANNERS.md BN4), in the creator and the camp: the cloth large, its layers moved, turned and scaled by
/// hand or painted on pixel by pixel; the standard living beside it; drawers of shapes, parts and presets
/// (BannerWorkshop.Tabs.cs). Every change is a new `BannerDesign`; undo keeps the old ones.
sealed partial class BannerWorkshop
{
    /// What is being designed, and what it starts from. `Changed` is raised with each new design.
    public BannerDesign Design = new();
    public Heraldry Base = Style.Sides[0];
    public Func<string, bool> Earned = _ => false;
    public List<BannerDesign> Book = BannerBook.All;

    readonly List<BannerDesign> undo = new(), redo = new();
    int layer = -1, tab, family, scroll, partTab, colour = 4, colourSlot;
    string paintTool = "BRUSH";
    int brush = 1;
    bool mirror, swap;
    string note = "";
    // A drag on the cloth: what it does, where it began, the design then.
    string drag = "";
    Vector2 dragAt;
    BannerDesign? dragFrom;
    byte[]? painting;
    Point lastCell;
    MouseState ms, pms;
    KeyboardState ks, pks;
    Texture2D? canvasTex;
    BannerDesign? canvasOf;
    Heraldry? canvasBase;
    Ui ui = null!;
    int U(float v) => ui.U(v);

    static readonly string[] Tabs = { "LAYERS", "SHAPES", "PAINT", "STANDARD", "PRESETS" };

    public void Load(BannerDesign d) { Design = d; undo.Clear(); redo.Clear(); layer = d.Layers.Count - 1; drag = ""; note = ""; }
    public void Show(int which, int part = 0) { tab = which; partTab = part; scroll = 0; if (which == 0 && layer < 0) layer = Design.Layers.Count - 1; }

    /// Change the design: the old one goes on the undo list.
    void Edit(Action<BannerDesign> change)
    {
        undo.Add(Design);
        if (undo.Count > 60) undo.RemoveAt(0);
        redo.Clear();
        var d = Design.Copy();
        change(d);
        Design = d;
        layer = Math.Clamp(layer, -1, d.Layers.Count - 1);
        Ui.OnClick?.Invoke();
    }
    BannerLayer? L => layer >= 0 && layer < Design.Layers.Count ? Design.Layers[layer] : null;
    void EditLayer(Action<BannerLayer> change) { if (L is { Locked: false }) Edit(d => change(d.Layers[layer])); }

    void Undo() { if (undo.Count == 0) return; redo.Add(Design); Design = undo[^1]; undo.RemoveAt(undo.Count - 1); layer = Math.Min(layer, Design.Layers.Count - 1); }
    void Redo() { if (redo.Count == 0) return; undo.Add(Design); Design = redo[^1]; redo.RemoveAt(redo.Count - 1); layer = Math.Min(layer, Design.Layers.Count - 1); }

    bool Hit(Keys k) => ks.IsKeyDown(k) && !pks.IsKeyDown(k);
    bool Ctrl => ks.IsKeyDown(Keys.LeftControl) || ks.IsKeyDown(Keys.RightControl);
    bool Shift => ks.IsKeyDown(Keys.LeftShift) || ks.IsKeyDown(Keys.RightShift);

    /// Draw the workshop in `r` and take its input. True when the design changed.
    public bool Draw(Ui to, Rectangle r, float time)
    {
        ui = to;
        pms = ms; pks = ks;
        ms = Microsoft.Xna.Framework.Input.Mouse.GetState(); ks = Microsoft.Xna.Framework.Input.Keyboard.GetState();
        var before = Design;
        int gap = U(8), stageW = (int)(r.Width * 0.22f), canvasW = (int)(r.Width * 0.35f);
        var stage = new Rectangle(r.X, r.Y, stageW, r.Height);
        var mid = new Rectangle(stage.Right + gap, r.Y, canvasW, r.Height);
        var right = new Rectangle(mid.Right + gap, r.Y, r.Right - mid.Right - gap, r.Height);
        Stage(stage, time);
        CanvasPanel(mid);
        // The drawers.
        int tw = (right.Width - U(3) * (Tabs.Length - 1)) / Tabs.Length;
        for (int i = 0; i < Tabs.Length; i++)
            if (Tile(new Rectangle(right.X + i * (tw + U(3)), right.Y, tw, U(22)), tab == i, Tabs[i])) { tab = i; scroll = 0; note = ""; }
        var body = new Rectangle(right.X, right.Y + U(28), right.Width, right.Height - U(28));
        switch (tab)
        {
            case 0: LayersTab(body); break;
            case 1: ShapesTab(body); break;
            case 2: PaintTab(body); break;
            case 3: StandardTab(body); break;
            default: PresetsTab(body); break;
        }
        if (Ctrl && Hit(Keys.Z)) { if (Shift) Redo(); else Undo(); }
        if (Ctrl && Hit(Keys.Y)) Redo();
        return !ReferenceEquals(before, Design);
    }

    /// A small framed tile with a word in it; true when clicked.
    bool Tile(Rectangle b, bool on, string label, bool enabled = true)
    {
        bool hov = enabled && ui.Hover(b);
        ui.VGrad(b, on ? new Color(72, 62, 36) : hov ? new Color(46, 48, 56) : new Color(30, 32, 40), Kit.IronDark, 1);
        ui.Frame(b, on ? Kit.Gilt : hov ? Style.Text * 0.6f : Kit.IronDark, U(on ? 2 : 1));
        if (label != "") ui.TextFitC(label, b.Center.X, b.Center.Y - U(4), b.Width - U(4), !enabled ? Style.Dim * 0.6f : on ? Kit.Gilt : Style.Text, 1);
        ui.Block(b);
        if (!enabled || !ui.Clicked(b)) return false;
        Ui.OnClick?.Invoke();
        return true;
    }

    void Stage(Rectangle r, float time)
    {
        var arms = Base with { Design = drag != "" && dragFrom != null ? dragFrom : Design };
        ui.VGrad(r, new Color(92, 108, 118), new Color(38, 42, 40), 2);
        ui.Frame(r, Kit.Gilt * 0.7f, U(1));
        int by = r.Bottom - U(80);
        var box = new Rectangle(r.X + U(3), r.Y + U(3), r.Width - U(6), by - r.Y - U(6));
        if (BannerStage.Want(arms, box.Width, box.Height) is { } tex) ui.Sb.Draw(tex, box, Color.White);
        else ui.Banner(r.Center.X, r.Y + U(16), U(64), U(96), arms, time * 1.2f);
        // On a shield, and as your companies would bear it.
        ui.Rect(new Rectangle(r.X, by, r.Width, U(80)), Color.Black * 0.45f);
        ui.Shield(new Rectangle(r.X + U(6), by + U(8), U(44), U(52)), arms);
        int x = r.X + U(58), sw = (r.Right - x - U(4)) / 3;
        (int Id, string Role, string Tag)[] kinds = { (101, "infantry", "FOOT"), (102, "cavalry", "HORSE"), (103, "archers", "BOWS") };
        for (int i = 0; i < 3; i++)
        {
            ui.MiniBanner(new Rectangle(x + i * sw, by + U(10), Math.Min(U(28), sw - U(4)), U(48)), Style.CompanyBanner(arms, kinds[i].Id, kinds[i].Role));
            ui.TextFitC(kinds[i].Tag, x + i * sw + sw / 2 - U(2), by + U(64), sw, Style.Dim, 1);
        }
        ui.TextFitC("SHIELD", r.X + U(28), by + U(64), U(48), Style.Dim, 1);
    }

    // ---------- the cloth ----------

    void CanvasPanel(Rectangle r)
    {
        var well = new Rectangle(r.X, r.Y, r.Width, r.Height - U(54));
        ui.VGrad(well, new Color(34, 34, 40), new Color(18, 18, 22), 2);
        ui.Frame(well, Kit.IronDark, U(1));
        int y = r.Bottom - U(48), bw = (r.Width - U(12)) / 4;
        if (ui.Button(new Rectangle(r.X, y, bw, U(22)), "UNDO", undo.Count > 0)) Undo();
        if (ui.Button(new Rectangle(r.X + bw + U(4), y, bw, U(22)), "REDO", redo.Count > 0)) Redo();
        if (ui.Button(new Rectangle(r.X + 2 * (bw + U(4)), y, bw, U(22)), "RANDOM"))
            Edit(d => { var n = BannerPresets.Draw(Random.Shared.Next(), Random.Shared.Next(3) == 0); Take(d, n); layer = n.Layers.Count - 1; });
        if (ui.Button(new Rectangle(r.X + 3 * (bw + U(4)), y, bw, U(22)), "CLEAR")) { layer = -1; Edit(d => { d.Layers.Clear(); d.Paint = ""; d.SetPixels(new byte[BannerDesign.PaintW * BannerDesign.PaintH]); }); }
        string help = note != "" ? note : tab == 2 ? $"{paintTool}: DRAG ON THE CLOTH" : L is { } l ? l.Locked ? "THIS LAYER IS LOCKED" : "DRAG TO MOVE, CORNER SCALES, KNOB TURNS, WHEEL SIZES" : "PICK A SHAPE";
        ui.TextFitC(help, r.Center.X, r.Bottom - U(16), r.Width, note != "" ? Style.Warn : Style.Dim, 1);

        // Repaint the cloth when the design has changed.
        var cloth = BannerParts.Cloth(Design.Cloth);
        if (canvasTex == null || canvasTex.IsDisposed || canvasTex.Width != cloth.W || canvasTex.Height != cloth.H) { canvasTex?.Dispose(); canvasTex = new Texture2D(ui.Sb.GraphicsDevice, cloth.W, cloth.H); canvasOf = null; }
        if (!ReferenceEquals(canvasOf, Design) || canvasBase != Base)
        {
            canvasTex.SetData(BannerPainter.Flag(Base with { Design = Design }, out _, out _));
            (canvasOf, canvasBase) = (Design, Base);
        }
        float k = MathF.Min((well.Width - U(24)) / (float)cloth.W, (well.Height - U(24)) / (float)cloth.H);
        if (k >= 2) k = MathF.Floor(k);
        var c = new Rectangle(well.Center.X - (int)(cloth.W * k / 2), well.Center.Y - (int)(cloth.H * k / 2), (int)(cloth.W * k), (int)(cloth.H * k));
        for (int j = 0; j < 8; j++) for (int i = 0; i < 8; i++) if ((i + j) % 2 == 0) ui.Rect(new Rectangle(c.X + c.Width * i / 8, c.Y + c.Height * j / 8, c.Width / 8 + 1, c.Height / 8 + 1), Color.White * 0.03f);
        ui.Sb.Draw(canvasTex, c, Color.White);
        if (cloth.Bar) ui.Rect(new Rectangle(c.X - U(5), c.Y - U(4), c.Width + U(10), U(4)), Kit.Mul(Kit.Rivet, 0.8f));
        else ui.Rect(new Rectangle(c.X - U(4), well.Y + U(4), U(4), well.Height - U(8)), Kit.Mul(Kit.Rivet, 0.8f));
        ui.Block(well);
        if (tab == 2) Brush(c); else Handles(c, well, cloth);
    }

    /// Take another design's cloth, layers and standard.
    static void Take(BannerDesign d, BannerDesign n)
    {
        n = n.Copy();
        (d.Base, d.Cloth, d.Layers, d.Hem, d.HemColor, d.Pole, d.Finial) = (n.Base, n.Cloth, n.Layers, n.Hem, n.HemColor, n.Pole, n.Finial);
        (d.Cords, d.Tails, d.Bells, d.Metal, d.CordColor, d.TailColor, d.Wear) = (n.Cords, n.Tails, n.Bells, n.Metal, n.CordColor, n.TailColor, n.Wear);
        d.Size = n.Size;
        d.Hung = n.Hung;
        d.Paint = n.Paint;
        d.SetPixels(n.Pixels() ?? new byte[BannerDesign.PaintW * BannerDesign.PaintH]);
    }

    bool Down => ms.LeftButton == ButtonState.Pressed;
    bool Pressed => Down && pms.LeftButton == ButtonState.Released;

    void Handles(Rectangle c, Rectangle well, BannerCloth cloth)
    {
        Vector2 m = ui.Mouse.ToVector2();
        if (L is { } l && BannerShapes.Get(l.Shape) is { } s)
        {
            var (fw, fh) = BannerPainter.Extent(l, s.Field, cloth.W, cloth.H);
            var mid = new Vector2(c.X + l.X * c.Width, c.Y + l.Y * c.Height);
            float a = MathHelper.ToRadians(l.Turn), w = fw * c.Width / 2, h = fh * c.Height / 2;
            Vector2 ax = new(MathF.Cos(a), MathF.Sin(a)), ay = new(-ax.Y, ax.X);
            Vector2 corner = mid + ax * w + ay * h, knob = mid - ay * (h + U(12));
            var col = l.Locked ? Style.Dim : Kit.Gilt;
            ui.Clip(well, () =>
            {
                foreach (var (p, q) in new[] { (mid - ax * w - ay * h, mid + ax * w - ay * h), (mid + ax * w - ay * h, corner), (corner, mid - ax * w + ay * h), (mid - ax * w + ay * h, mid - ax * w - ay * h), (mid - ay * h, knob) })
                    Line(p, q, col * 0.8f);
            });
            corner = Vector2.Clamp(corner, new Vector2(well.X + U(5), well.Y + U(5)), new Vector2(well.Right - U(5), well.Bottom - U(5)));
            knob = Vector2.Clamp(knob, new Vector2(well.X + U(5), well.Y + U(5)), new Vector2(well.Right - U(5), well.Bottom - U(5)));
            if (!l.Locked)
            {
                Dot(corner, Kit.Gilt); Dot(knob, Style.Text);
                int wheel = ms.ScrollWheelValue - pms.ScrollWheelValue;
                if (wheel != 0 && well.Contains(ui.Mouse)) EditLayer(x => { float f = wheel > 0 ? 1.06f : 1 / 1.06f; x.W = Math.Clamp(x.W * f, 0.06f, 3); x.H = Math.Clamp(x.H * f, 0.06f, 3); });
                if (Pressed && drag == "" && well.Contains(ui.Mouse))
                {
                    drag = Vector2.Distance(m, corner) < U(8) ? "size" : Vector2.Distance(m, knob) < U(8) ? "turn" : c.Contains(ui.Mouse) || MathF.Abs(Vector2.Dot(m - mid, ax)) < w && MathF.Abs(Vector2.Dot(m - mid, ay)) < h ? Pick(c, cloth, m) : "";
                    if (drag != "") { dragAt = m; dragFrom = Design; }
                }
                if (well.Contains(ui.Mouse) && !Ctrl)
                {
                    Vector2 by = new((Hit(Keys.Right) ? 1 : 0) - (Hit(Keys.Left) ? 1 : 0), (Hit(Keys.Down) ? 1 : 0) - (Hit(Keys.Up) ? 1 : 0));
                    if (by != Vector2.Zero) EditLayer(x => { x.X += by.X / cloth.W; x.Y += by.Y / cloth.H; });
                    if (Hit(Keys.Delete)) Edit(d => d.Layers.RemoveAt(layer));
                }
            }
        }
        else if (Pressed && c.Contains(ui.Mouse)) { drag = Pick(c, cloth, m); dragAt = m; dragFrom = Design; if (layer < 0) drag = ""; }
        if (drag != "" && dragFrom != null && layer >= 0 && layer < dragFrom.Layers.Count)
        {
            var o = dragFrom.Layers[layer];
            var d = dragFrom.Copy();
            var x = d.Layers[layer];
            var mid = new Vector2(c.X + o.X * c.Width, c.Y + o.Y * c.Height);
            if (o.Locked) { }
            else if (drag == "move")
            {
                x.X = Math.Clamp(o.X + (m.X - dragAt.X) / c.Width, -0.4f, 1.4f);
                x.Y = Math.Clamp(o.Y + (m.Y - dragAt.Y) / c.Height, -0.4f, 1.4f);
                if (Shift) { x.X = MathF.Round(x.X * 12) / 12; x.Y = MathF.Round(x.Y * 12) / 12; }
                else { if (MathF.Abs(x.X - 0.5f) < 0.02f) x.X = 0.5f; if (MathF.Abs(x.Y - 0.5f) < 0.02f) x.Y = 0.5f; }
            }
            else if (drag == "size")
            {
                float a = MathHelper.ToRadians(o.Turn);
                Vector2 ax = new(MathF.Cos(a), MathF.Sin(a)), ay = new(-ax.Y, ax.X);
                float sx = MathF.Max(2, MathF.Abs(Vector2.Dot(m - mid, ax))) / MathF.Max(2, MathF.Abs(Vector2.Dot(dragAt - mid, ax)));
                float sy = MathF.Max(2, MathF.Abs(Vector2.Dot(m - mid, ay))) / MathF.Max(2, MathF.Abs(Vector2.Dot(dragAt - mid, ay)));
                if (!Shift) sx = sy = MathF.Max(sx, sy); // Shift: stretch freely
                x.W = Math.Clamp(o.W * sx, 0.06f, 3); x.H = Math.Clamp(o.H * sy, 0.06f, 3);
            }
            else
            {
                float turn = MathHelper.ToDegrees(MathF.Atan2(m.X - mid.X, mid.Y - m.Y));
                x.Turn = Shift ? MathF.Round(turn / 5) * 5 : MathF.Round(turn / 15) * 15 is var snap && MathF.Abs(turn - snap) < 3 ? snap : MathF.Round(turn);
            }
            if (Vector2.Distance(m, dragAt) > 1) Design = d;
            if (!Down)
            {
                if (!ReferenceEquals(Design, dragFrom)) { undo.Add(dragFrom); if (undo.Count > 60) undo.RemoveAt(0); redo.Clear(); }
                drag = "";
                dragFrom = null;
            }
        }
        else drag = "";
    }

    /// The top layer under the mouse becomes the picked one (the picked one first, so it can be dragged from under others).
    string Pick(Rectangle c, BannerCloth cloth, Vector2 m)
    {
        bool On(BannerLayer l)
        {
            if (l.Hidden || BannerShapes.Get(l.Shape) is not { } s) return false;
            var (fw, fh) = BannerPainter.Extent(l, s.Field, cloth.W, cloth.H);
            float a = MathHelper.ToRadians(l.Turn);
            foreach (var (fx, fy, _) in BannerPainter.Places(l, fw, fh))
            {
                Vector2 d = m - new Vector2(c.X + fx * c.Width, c.Y + fy * c.Height);
                float u = (d.X * MathF.Cos(a) + d.Y * MathF.Sin(a)) / (fw * c.Width) + 0.5f, v = (d.Y * MathF.Cos(a) - d.X * MathF.Sin(a)) / (fh * c.Height) + 0.5f;
                if (l.FlipX) u = 1 - u;
                if (l.FlipY) v = 1 - v;
                if (s.Sample(u, v) != 0) return true;
            }
            return false;
        }
        if (L is { } cur && On(cur)) return "move";
        for (int i = Design.Layers.Count - 1; i >= 0; i--)
            if (On(Design.Layers[i])) { layer = i; return "move"; }
        return L != null ? "" : "";
    }

    void Line(Vector2 a, Vector2 b, Color col)
    {
        float len = Vector2.Distance(a, b);
        int n = Math.Max(1, (int)(len / U(4)));
        for (int i = 0; i < n; i++)
        {
            var p = Vector2.Lerp(a, b, (i + 0.25f) / n);
            ui.Rect(new Rectangle((int)p.X, (int)p.Y, U(2), U(2)), col);
        }
    }
    void Dot(Vector2 p, Color col)
    {
        var b = new Rectangle((int)p.X - U(4), (int)p.Y - U(4), U(8), U(8));
        ui.Rect(b, Color.Black * 0.8f);
        ui.Rect(Kit.Inset(b, U(1)), ui.Hover(b) ? Color.White : col);
    }

    // ---------- painting ----------

    void Brush(Rectangle c)
    {
        const int W = BannerDesign.PaintW, H = BannerDesign.PaintH;
        var cell = new Point((int)MathF.Floor((ui.Mouse.X - c.X) * W / (float)c.Width), (int)MathF.Floor((ui.Mouse.Y - c.Y) * H / (float)c.Height));
        bool inside = c.Contains(ui.Mouse);
        if (inside)
        {
            var b = new Rectangle(c.X + (cell.X - (brush - 1) / 2) * c.Width / W, c.Y + (cell.Y - (brush - 1) / 2) * c.Height / H, Math.Max(2, c.Width * brush / W), Math.Max(2, c.Height * brush / H));
            ui.Frame(b, Color.White * 0.8f, 1);
            if (mirror) ui.Frame(new Rectangle(2 * c.Center.X - b.Right, b.Y, b.Width, b.Height), Color.White * 0.4f, 1);
        }
        byte ink = paintTool == "ERASE" ? (byte)0 : (byte)(Math.Max(0, colour) + 1);
        if (Pressed && inside)
        {
            if (paintTool == "PICK")
            {
                var px = Design.Pixels();
                if (px != null && px[cell.Y * W + cell.X] > 0) colour = px[cell.Y * W + cell.X] - 1;
                return;
            }
            painting = (byte[])(Design.Pixels()?.Clone() ?? new byte[W * H]);
            dragFrom = Design;
            lastCell = cell;
            drag = "paint";
            if (paintTool == "FILL") { Flood(painting, cell, ink); Publish(); }
        }
        if (drag != "paint" || painting == null || dragFrom == null) return;
        if (Down && paintTool is "BRUSH" or "ERASE")
        {
            int steps = Math.Max(1, Math.Max(Math.Abs(cell.X - lastCell.X), Math.Abs(cell.Y - lastCell.Y)));
            if (Pressed || cell != lastCell)
            {
                for (int i = 0; i <= steps; i++) Dab(painting, lastCell.X + (cell.X - lastCell.X) * i / steps, lastCell.Y + (cell.Y - lastCell.Y) * i / steps, ink);
                lastCell = cell;
                Publish();
            }
        }
        else if (Down && paintTool is "LINE" or "BOX")
        {
            var px = (byte[])(dragFrom.Pixels()?.Clone() ?? new byte[W * H]);
            int steps = Math.Max(1, Math.Max(Math.Abs(cell.X - lastCell.X), Math.Abs(cell.Y - lastCell.Y)));
            if (paintTool == "LINE") for (int i = 0; i <= steps; i++) Dab(px, lastCell.X + (cell.X - lastCell.X) * i / steps, lastCell.Y + (cell.Y - lastCell.Y) * i / steps, ink);
            else
                for (int y = Math.Max(0, Math.Min(cell.Y, lastCell.Y)); y <= Math.Min(H - 1, Math.Max(cell.Y, lastCell.Y)); y++)
                    for (int x = Math.Max(0, Math.Min(cell.X, lastCell.X)); x <= Math.Min(W - 1, Math.Max(cell.X, lastCell.X)); x++) { px[y * W + x] = ink; if (mirror) px[y * W + W - 1 - x] = ink; }
            painting = px;
            Publish();
        }
        if (!Down)
        {
            if (!ReferenceEquals(Design, dragFrom)) { undo.Add(dragFrom); if (undo.Count > 60) undo.RemoveAt(0); redo.Clear(); }
            drag = ""; dragFrom = null; painting = null;
        }
    }

    void Publish() { var d = Design.Copy(); d.SetPixels(painting!); Design = d; }

    void Dab(byte[] px, int cx, int cy, byte ink)
    {
        const int W = BannerDesign.PaintW, H = BannerDesign.PaintH;
        for (int j = 0; j < brush; j++)
            for (int i = 0; i < brush; i++)
            {
                int x = cx - (brush - 1) / 2 + i, y = cy - (brush - 1) / 2 + j;
                if (x < 0 || y < 0 || x >= W || y >= H) continue;
                px[y * W + x] = ink;
                if (mirror) px[y * W + W - 1 - x] = ink;
            }
    }

    /// Fill the patch of one colour round a cell: what is seen there, the layers under the paint and all.
    void Flood(byte[] px, Point at, byte ink)
    {
        const int W = BannerDesign.PaintW, H = BannerDesign.PaintH;
        var seen = BannerPainter.Field(Design, Base, W, H);
        var from = seen[at.Y * W + at.X];
        var todo = new Stack<int>();
        var done = new bool[W * H];
        todo.Push(at.Y * W + at.X);
        while (todo.Count > 0)
        {
            int i = todo.Pop();
            if (done[i] || seen[i] != from) continue;
            done[i] = true;
            px[i] = ink;
            int x = i % W, y = i / W;
            if (x > 0) todo.Push(i - 1);
            if (x < W - 1) todo.Push(i + 1);
            if (y > 0) todo.Push(i - W);
            if (y < H - 1) todo.Push(i + W);
        }
    }
}
