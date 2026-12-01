using Microsoft.Xna.Framework;

namespace Ironfield;

/// The workshop's drawers: layers, shapes, paint, the standard's parts, presets.
sealed partial class BannerWorkshop
{
    /// Every tincture and the three realm colours; returns the one clicked, or null.
    int? Swatches(int x, ref int y, int w, int on, bool realm = true)
    {
        int from = realm ? BannerDesign.RealmTrim : 0, n = BannerDesign.Tinctures.Length - from, cols = realm ? 18 : 16, g = U(3), s = Math.Min((w - g * (cols - 1)) / cols, U(26));
        int? got = null;
        string name = BannerDesign.ColorName(on);
        for (int i = 0; i < n; i++)
        {
            // The realm's three lead, then the tinctures.
            int c = realm ? i < 3 ? -1 - i : i - 3 : i;
            var b = new Rectangle(x + i % cols * (s + g), y + i / cols * (s + g), s, s);
            ui.Rect(b, BannerDesign.ColorOf(c, Base));
            bool hov = ui.Hover(b);
            ui.Frame(b, c == on ? Kit.Gilt : hov ? Style.Text : Color.Black * 0.7f, U(c == on ? 2 : 1));
            if (hov) name = BannerDesign.ColorName(c);
            if (ui.Clicked(b)) { got = c; Ui.OnClick?.Invoke(); }
        }
        y += (n + cols - 1) / cols * (s + g);
        ui.Text(name, x, y + U(1), Style.Dim, 1);
        y += U(13);
        return got;
    }

    /// A label with a value between two arrows; returns -1, 0 or 1.
    int Step(Rectangle b, string label, string value)
    {
        ui.TextFit(label, b.X, b.Y + U(5), U(44), Kit.Gilt, 1);
        int x = b.X + U(46), a = U(16);
        int got = 0;
        if (Tile(new Rectangle(x, b.Y, a, b.Height), false, "<")) got = -1;
        if (Tile(new Rectangle(b.Right - a, b.Y, a, b.Height), false, ">")) got = 1;
        ui.TextFitC(value, (x + a + b.Right - a) / 2, b.Y + U(5), b.Right - x - 2 * a - U(4), Style.Text, 1);
        return got;
    }

    void LayersTab(Rectangle r)
    {
        int y = r.Y, w = r.Width;
        ui.Text($"LAYERS {Design.Layers.Count}/{BannerDesign.MaxLayers}", r.X, y, Kit.Gilt, 1);
        ui.TextR("FIRST LIES LOWEST", r.Right, y, Style.Dim, 1);
        y += U(12);
        int cols = 9, g = U(3), s = Math.Min((w - g * (cols - 1)) / cols, U(38));
        for (int i = -1; i < Design.Layers.Count; i++)
        {
            int k = i + 1;
            var b = new Rectangle(r.X + k % cols * (s + g), y + k / cols * (s + g), s, s);
            if (i < 0)
            {
                if (Tile(b, layer < 0, "")) layer = -1;
                ui.Rect(Kit.Inset(b, U(4)), BannerDesign.ColorOf(Design.Base, Base));
                continue;
            }
            var l = Design.Layers[i];
            if (Tile(b, layer == i, "")) { layer = i; colourSlot = 0; }
            int p = s - U(6);
            ui.Sb.Draw(BannerPix.Shape(ui, l.Shape, p, p, BannerDesign.ColorOf(l.C1, Base), BannerDesign.ColorOf(l.C2, Base)), new Rectangle(b.X + U(3), b.Y + U(3), p, p), l.Hidden ? Color.White * 0.25f : Color.White);
            if (l.Locked) ui.Text("L", b.Right - U(8), b.Bottom - U(10), Style.Warn, 1);
            if (l.Clip) ui.Rect(new Rectangle(b.X + U(2), b.Y + U(2), U(4), U(4)), Kit.Gilt);
        }
        y += (Design.Layers.Count / cols + 1) * (s + g) + U(6);
        if (layer < 0 || L is not { } c)
        {
            ui.Text("CLOTH COLOUR", r.X, y, Kit.Gilt, 1); y += U(12);
            if (Swatches(r.X, ref y, w, Design.Base) is int nb) Edit(d => d.Base = nb);
            y += U(6);
            if (ui.Button(new Rectangle(r.X, y, U(150), U(24)), "ADD A SHAPE", Design.Layers.Count < BannerDesign.MaxLayers)) { tab = 1; scroll = 0; }
            return;
        }
        ui.Text(BannerShapes.Get(c.Shape)?.Name ?? c.Shape, r.X, y, Style.Text, 1);
        y += U(13);
        int bw = (w - U(3) * 5) / 6, bh = U(18);
        Rectangle B(int col, int row) => new(r.X + col * (bw + U(3)), y + row * (bh + U(3)), bw, bh);
        if (Tile(B(0, 0), false, "LOWER", layer > 0)) { int at = layer; layer--; Edit(d => (d.Layers[at], d.Layers[at - 1]) = (d.Layers[at - 1], d.Layers[at])); }
        if (Tile(B(1, 0), false, "RAISE", layer < Design.Layers.Count - 1)) { int at = layer; layer++; Edit(d => (d.Layers[at], d.Layers[at + 1]) = (d.Layers[at + 1], d.Layers[at])); }
        if (Tile(B(2, 0), false, "COPY", Design.Layers.Count < BannerDesign.MaxLayers)) { int at = layer; Edit(d => { var n = d.Layers[at].Copy(); n.Locked = false; d.Layers.Insert(at + 1, n); }); layer = at + 1; }
        if (Tile(B(3, 0), false, "DROP")) Edit(d => d.Layers.RemoveAt(layer));
        if (Tile(B(4, 0), c.Hidden, "HIDE")) Edit(d => d.Layers[layer].Hidden ^= true);
        if (Tile(B(5, 0), c.Locked, "LOCK")) Edit(d => d.Layers[layer].Locked ^= true);
        if (L is not { } c2) return;
        c = c2;
        if (Tile(B(0, 1), c.FlipX, "FLIP X")) EditLayer(l => l.FlipX ^= true);
        if (Tile(B(1, 1), c.FlipY, "FLIP Y")) EditLayer(l => l.FlipY ^= true);
        if (Tile(B(2, 1), c.Clip, "CLIP")) EditLayer(l => l.Clip ^= true);
        if (Tile(B(3, 1), false, "MIDDLE")) EditLayer(l => l.X = l.Y = 0.5f);
        if (Tile(B(4, 1), false, "FILL")) EditLayer(l => { l.X = l.Y = 0.5f; l.Turn = 0; l.W = l.H = 1; });
        if (Tile(B(5, 1), swap, "SWAP")) { swap = true; tab = 1; scroll = 0; }
        y += 2 * (bh + U(3)) + U(4);
        int half = (w - U(8)) / 2;
        if (Step(new Rectangle(r.X, y, half, bh), "REPEAT", c.Repeat.ToString().ToUpperInvariant()) is var rp && rp != 0) EditLayer(l => l.Repeat = (BannerRepeat)(((int)l.Repeat + rp + 6) % 6));
        if (Step(new Rectangle(r.X + half + U(8), y, half, bh), "COUNT", c.Repeat == BannerRepeat.None ? "-" : $"{c.Count}") is var cn && cn != 0) EditLayer(l => l.Count = Math.Clamp(l.Count + cn, 2, 12));
        y += bh + U(4);
        if (Step(new Rectangle(r.X, y, half, bh), "SOLID", $"{c.Solid * 25}%") is var so && so != 0) EditLayer(l => l.Solid = Math.Clamp(l.Solid + so, 1, 4));
        if (Step(new Rectangle(r.X + half + U(8), y, half, bh), "TURN", $"{c.Turn:0}") is var tu && tu != 0) EditLayer(l => l.Turn = (l.Turn + tu * 5 + 360) % 360);
        y += bh + U(8);
        if (Tile(new Rectangle(r.X, y, half, bh), colourSlot == 0, "MAIN COLOUR")) colourSlot = 0;
        if (Tile(new Rectangle(r.X + half + U(8), y, half, bh), colourSlot == 1, "DETAIL COLOUR")) colourSlot = 1;
        y += bh + U(4);
        if (Swatches(r.X, ref y, w, colourSlot == 0 ? c.C1 : c.C2) is int nc) EditLayer(l => { if (colourSlot == 0) l.C1 = nc; else l.C2 = nc; });
    }

    /// A grid of square tiles that scrolls with the wheel; `draw` gets each tile in view.
    void Grid(Rectangle r, int count, int cols, int tileH, Action<int, Rectangle> draw)
    {
        int g = U(4), bar = U(6), tw = (r.Width - bar - g * cols) / cols, rows = (count + cols - 1) / cols, shown = Math.Max(1, (r.Height + g) / (tileH + g));
        int wheel = ms.ScrollWheelValue - pms.ScrollWheelValue;
        if (wheel != 0 && r.Contains(ui.Mouse)) scroll -= Math.Sign(wheel);
        scroll = Math.Clamp(scroll, 0, Math.Max(0, rows - shown));
        for (int i = scroll * cols; i < Math.Min(count, (scroll + shown) * cols); i++)
            draw(i, new Rectangle(r.X + i % cols * (tw + g), r.Y + (i / cols - scroll) * (tileH + g), tw, tileH));
        if (rows <= shown) return;
        var track = new Rectangle(r.Right - bar, r.Y, bar, r.Height);
        ui.Rect(track, Color.Black * 0.4f);
        ui.Rect(new Rectangle(track.X, track.Y + track.Height * scroll / rows, bar, Math.Max(U(8), track.Height * shown / rows)), Kit.Gilt * 0.7f);
        if (track.Contains(ui.Mouse) && Down) scroll = Math.Clamp((ui.Mouse.Y - track.Y) * rows / track.Height - shown / 2, 0, rows - shown);
    }

    void ShapesTab(Rectangle r)
    {
        var fam = BannerShapes.Families;
        int cols = 5, fw = (r.Width - U(3) * (cols - 1)) / cols, y = r.Y;
        for (int i = 0; i < fam.Length; i++)
            if (Tile(new Rectangle(r.X + i % cols * (fw + U(3)), y + i / cols * U(21), fw, U(18)), family == i, fam[i].Name)) { family = i; scroll = 0; }
        y += (fam.Length + cols - 1) / cols * U(21) + U(2);
        var list = BannerShapes.All.Where(s => s.Family == fam[family].Id).ToList();
        string name = swap && L != null ? "CLICK ONE TO SWAP IT IN" : $"{list.Count} SHAPES, CLICK ONE TO ADD IT";
        int labelY = y;
        y += U(13);
        int n = 7, th = (r.Width - U(6) - U(4) * n) / n;
        Grid(new Rectangle(r.X, y, r.Width, r.Bottom - y), list.Count, n, th, (i, b) =>
        {
            var s = list[i];
            if (ui.Hover(b)) name = s.Name;
            bool hit = Tile(b, swap && L?.Shape == s.Id, "", swap && L != null || Design.Layers.Count < BannerDesign.MaxLayers);
            int p = b.Width - U(8);
            ui.Sb.Draw(BannerPix.Shape(ui, s.Id, p, p, new Color(230, 214, 170), new Color(178, 52, 44)), new Rectangle(b.X + U(4), b.Y + U(4), p, p), Color.White);
            if (!hit) return;
            if (swap && L != null) { EditLayer(l => l.Shape = s.Id); swap = false; tab = 0; return; }
            var from = L;
            Edit(d => d.Layers.Add(s.Field
                ? new BannerLayer { Shape = s.Id, W = 1, H = 1, C1 = BannerDesign.RealmDark, C2 = BannerDesign.RealmTrim }
                : new BannerLayer { Shape = s.Id, W = 0.7f, H = 0.7f, C1 = from?.C1 == Design.Base ? BannerDesign.RealmTrim : Design.Base == 4 ? 2 : 4, C2 = 1 }));
            layer = Design.Layers.Count - 1;
            tab = 0;
        });
        ui.TextFit(name, r.X, labelY, r.Width, Style.Dim, 1);
    }

    void PaintTab(Rectangle r)
    {
        int y = r.Y;
        string[] tools = { "BRUSH", "ERASE", "FILL", "LINE", "BOX", "PICK" };
        int bw = (r.Width - U(3) * 5) / 6;
        for (int i = 0; i < tools.Length; i++)
            if (Tile(new Rectangle(r.X + i * (bw + U(3)), y, bw, U(22)), paintTool == tools[i], tools[i])) paintTool = tools[i];
        y += U(28);
        if (Step(new Rectangle(r.X, y, r.Width / 2 - U(4), U(18)), "SIZE", $"{brush}") is var b && b != 0) brush = Math.Clamp(brush + b, 1, 6);
        if (Tile(new Rectangle(r.X + r.Width / 2 + U(4), y, r.Width / 4 - U(6), U(18)), mirror, "MIRROR")) mirror = !mirror;
        if (Tile(new Rectangle(r.X + r.Width * 3 / 4 + U(2), y, r.Width / 4 - U(2), U(18)), false, "WIPE", Design.Paint != "")) Edit(d => d.SetPixels(new byte[BannerDesign.PaintW * BannerDesign.PaintH]));
        y += U(28);
        ui.Text("PAINT", r.X, y, Kit.Gilt, 1);
        y += U(12);
        int rows = 4, cols = 8, g = U(4), s = Math.Min((r.Width - g * (cols - 1)) / cols, U(30));
        string name = colour >= 0 ? BannerDesign.ColorName(colour) : "";
        for (int i = 0; i < rows * cols; i++)
        {
            var box = new Rectangle(r.X + i % cols * (s + g), y + i / cols * (s + g), s, s);
            ui.Rect(box, BannerDesign.Tinctures[i].C);
            bool hov = ui.Hover(box);
            ui.Frame(box, colour == i ? Kit.Gilt : hov ? Style.Text : Color.Black * 0.7f, U(colour == i ? 2 : 1));
            if (hov) name = BannerDesign.ColorName(i);
            if (ui.Clicked(box)) { colour = i; Ui.OnClick?.Invoke(); if (paintTool is "ERASE" or "PICK") paintTool = "BRUSH"; }
        }
        y += rows * (s + g) + U(2);
        ui.Text(name, r.X, y, Style.Dim, 1);
        ui.TextFit("PAINT LIES OVER EVERY LAYER AND GOES WHERE THE CLOTH GOES.", r.X, y + U(18), r.Width, Style.Dim, 1);
    }

    static readonly (string Name, BannerPart[] Parts)[] Drawers =
    {
        ("CLOTH", BannerParts.Cloths), ("HEM", BannerParts.Hems), ("POLE", BannerParts.Poles), ("FINIAL", BannerParts.Finials), ("CORDS", BannerParts.CordKinds),
        ("TAILS", BannerParts.TailKinds), ("BELLS", BannerParts.BellKinds), ("TROPHIES", BannerParts.Trophies),
    };

    void StandardTab(Rectangle r)
    {
        int y = r.Y, cols = 4, bw = (r.Width - U(3) * (cols - 1)) / cols;
        for (int i = 0; i < Drawers.Length; i++)
            if (Tile(new Rectangle(r.X + i % cols * (bw + U(3)), y + i / cols * U(21), bw, U(18)), partTab == i, Drawers[i].Name)) { partTab = i; scroll = 0; }
        y += U(44);
        string what = Drawers[partTab].Name;
        int? col = what switch { "HEM" => Design.HemColor, "FINIAL" or "BELLS" => Design.Metal, "CORDS" or "POLE" => Design.CordColor, "TAILS" => Design.TailColor, "CLOTH" => Design.Base, _ => null };
        if (col is int on && Swatches(r.X, ref y, r.Width, on) is int nc)
            Edit(d => { switch (what) { case "HEM": d.HemColor = nc; break; case "FINIAL": case "BELLS": d.Metal = nc; break; case "CORDS": case "POLE": d.CordColor = nc; break; case "TAILS": d.TailColor = nc; break; default: d.Base = nc; break; } });
        if (what == "CLOTH")
        {
            int half = (r.Width - U(8)) / 2;
            if (Step(new Rectangle(r.X, y, half, U(18)), "WEAR", new[] { "NEW", "WORN", "TORN", "RUINED" }[Design.Wear]) is var w && w != 0) Edit(d => d.Wear = Math.Clamp(d.Wear + w, 0, 3));
            if (Step(new Rectangle(r.X + half + U(8), y, half, U(18)), "SIZE", $"{Design.Size * 100:0}%") is var sz && sz != 0) Edit(d => d.Size = Math.Clamp(MathF.Round((d.Size + sz * 0.05f) * 20) / 20, 0.8f, 1.25f));
            y += U(24);
        }
        var parts = Drawers[partTab].Parts;
        string line = "";
        int labelY = r.Bottom - U(12), n = what is "FINIAL" or "CLOTH" ? 6 : 3;
        int th = what == "FINIAL" ? U(46) : what == "CLOTH" ? U(58) : what == "HEM" ? U(52) : U(24);
        Grid(new Rectangle(r.X, y, r.Width, labelY - y - U(4)), parts.Length, n, th, (i, b) =>
        {
            var p = parts[i];
            bool have = p.Earn == "" || Earned(p.Earn), sel = IsOn(what, p.Id);
            if (ui.Hover(b)) line = have ? p.Name : $"{p.Name}: {p.How}";
            bool hit = Tile(b, sel, what is "FINIAL" && p.Id != "none" || what is "CLOTH" or "HEM" ? "" : p.Name, have);
            if (what == "FINIAL" && p.Id != "none") { int s = b.Height - U(8); ui.Sb.Draw(BannerPix.Shape(ui, p.Id, s, s, BannerDesign.ColorOf(Design.Metal, Base), Kit.Mul(BannerDesign.ColorOf(Design.Metal, Base), 0.5f), true), new Rectangle(b.Center.X - s / 2, b.Y + U(4), s, s), have ? Color.White : Color.Black * 0.55f); }
            if (what is "CLOTH" or "HEM")
            {
                var small = new BannerDesign { Base = Design.Base, Cloth = what == "CLOTH" ? p.Id : "square", Hem = what == "HEM" ? p.Id : Design.Hem, HemColor = Design.HemColor };
                var tex = BannerPix.Flag(ui, Base with { Design = small });
                float k = MathF.Min((b.Width - U(8)) / (float)tex.Width, (b.Height - U(what == "HEM" ? 18 : 8)) / (float)tex.Height);
                int w = (int)(tex.Width * k), h = (int)(tex.Height * k);
                ui.Sb.Draw(tex, new Rectangle(b.Center.X - w / 2, b.Y + (b.Height - h) / 2 - U(what == "HEM" ? 5 : 0), w, h), have ? Color.White : Color.White * 0.3f);
                if (what == "HEM") ui.TextFitC(p.Name, b.Center.X, b.Bottom - U(12), b.Width - U(4), have ? Style.Text : Style.Dim * 0.6f, 1);
            }
            if (!hit) return;
            if (what == "TROPHIES" && !sel && Design.Hung.Count >= 3) { note = "THREE TROPHIES AT MOST"; return; }
            note = "";
            Edit(d =>
            {
                switch (what)
                {
                    case "CLOTH": d.Cloth = p.Id; break;
                    case "HEM": d.Hem = p.Id; break;
                    case "POLE": d.Pole = p.Id; break;
                    case "FINIAL": d.Finial = p.Id; break;
                    case "CORDS": d.Cords = p.Id; break;
                    case "TAILS": d.Tails = p.Id; break;
                    case "BELLS": d.Bells = p.Id; break;
                    default: if (!d.Hung.Remove(p.Id)) d.Hung.Add(p.Id); break;
                }
            });
        });
        ui.TextFit(line, r.X, labelY, r.Width, Style.Dim, 1);
    }

    bool IsOn(string what, string id) => what switch
    {
        "CLOTH" => Design.Cloth == id, "HEM" => Design.Hem == id, "POLE" => Design.Pole == id, "FINIAL" => Design.Finial == id, "CORDS" => Design.Cords == id, "TAILS" => Design.Tails == id, "BELLS" => Design.Bells == id,
        _ => Design.Hung.Contains(id),
    };

    void PresetsTab(Rectangle r)
    {
        int y = r.Y, bw = (r.Width - U(9)) / 4;
        if (Tile(new Rectangle(r.X, y, bw, U(20)), false, "KEEP THIS ONE", Book.Count < 24)) { Book.Add(Design.Copy()); BannerBook.Write(); note = "KEPT"; }
        if (Tile(new Rectangle(r.X + bw + U(3), y, bw, U(20)), false, "COPY CODE")) note = Clipboard.Set(Design.Code()) ? "CODE COPIED: PASTE IT ANYWHERE" : "NO CLIPBOARD HERE";
        if (Tile(new Rectangle(r.X + 2 * (bw + U(3)), y, bw, U(20)), false, "PASTE CODE"))
        {
            if (BannerDesign.FromCode(Clipboard.Get()) is { } got) { Edit(d => Take(d, got)); note = ""; }
            else note = "NO BANNER CODE ON THE CLIPBOARD";
        }
        if (Tile(new Rectangle(r.X + 3 * (bw + U(3)), y, bw, U(20)), false, "REALM'S OWN")) Edit(d => Take(d, Style.Sides[Array.FindIndex(Style.Sides, s => s.Cloth == Base.Cloth) is var i && i >= 0 ? i : 0].Design!));
        y += U(26);
        int kept = Book.Count, total = kept + BannerPresets.All.Length;
        string name = $"{kept} KEPT (RIGHT CLICK THROWS ONE AWAY), {BannerPresets.All.Length} READY MADE";
        int labelY = r.Bottom - U(12);
        Grid(new Rectangle(r.X, y, r.Width, labelY - y - U(4)), total, 5, U(84), (i, b) =>
        {
            var d = i < kept ? Book[i] : BannerPresets.All[i - kept].Design;
            if (ui.Hover(b)) name = i < kept ? "KEPT" : BannerPresets.All[i - kept].Name;
            bool hit = Tile(b, false, "");
            var tex = BannerPix.Flag(ui, Base with { Design = d });
            float k = MathF.Min((b.Width - U(8)) / (float)tex.Width, (b.Height - U(8)) / (float)tex.Height);
            int w = (int)(tex.Width * k), h = (int)(tex.Height * k);
            ui.Sb.Draw(tex, new Rectangle(b.Center.X - w / 2, b.Center.Y - h / 2, w, h), Color.White);
            if (i < kept && ui.Hover(b) && ms.RightButton == Microsoft.Xna.Framework.Input.ButtonState.Pressed && pms.RightButton == Microsoft.Xna.Framework.Input.ButtonState.Released) { Book.RemoveAt(i); BannerBook.Write(); return; }
            if (hit) { Edit(x => Take(x, d)); layer = Design.Layers.Count - 1; }
        });
        ui.TextFit(name, r.X, labelY, r.Width, Style.Dim, 1);
    }
}
