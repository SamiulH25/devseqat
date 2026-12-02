using Microsoft.Xna.Framework;

namespace Ironfield;

/// MapScreen: the stone in the camp (docs/COMPANIONS.md; what it knows is in Campaign/Memorial.cs). It stands at the edge of the fires with a
/// candle for each companion lost; click it to read the names, cut words for one, or pour a drink.
partial class MapScreen
{
    bool memorialOpen;
    int memorialPick;
    static readonly Vector3 StoneAt = new(5.1f, 0, 7.6f);

    Rectangle StoneBox()
    {
        var p = campStage!.Project(StoneAt);
        float pm = campStage.PerMetre(StoneAt.Z);
        return new Rectangle((int)(p.X - pm * 0.62f), (int)(p.Y - pm * 1.6f), (int)(pm * 1.24f), (int)(pm * 1.75f));
    }

    /// The stone, drawn in the camp's art pixels over the field: a rough slab on a heap of field stones, names cut in lines, candles.
    void CampStone(TownLook l, float t)
    {
        var p = campStage!.Project(StoneAt);
        float pm = campStage.PerMetre(StoneAt.Z);
        int s = Math.Max(1, CampPixel), x0 = (int)p.X / s * s, y0 = (int)p.Y / s * s;
        int h = Math.Max(14, (int)(1.45f * pm / s)), hw = Math.Max(5, (int)(0.42f * pm / s));
        float k = CampLight(l);
        Color Lit(int r, int g, int b) => new((int)(r * k), (int)(g * k), (int)(Math.Min(255, b * (k < 0.8f ? k * 1.12f : k))));
        Color face = Lit(142, 140, 134), light = Lit(176, 174, 164), dark = Lit(98, 96, 98), ink = Lit(40, 36, 38), cut = Lit(84, 82, 86), moss = Lit(94, 112, 70);
        void Px(int x, int y, int w, int hh, Color c) => ui.Rect(new Rectangle(x0 + x * s, y0 - (y + hh) * s, w * s, hh * s), c);
        Px(-hw - 5, -2, hw * 2 + 10, 3, Color.Black * 0.22f);
        for (int y = 0; y < h; y++) // the slab, leaning to a rounded head
        {
            float q = (y - (h - hw)) / (float)hw;
            int half = q <= 0 ? hw - (y * 2 / h == 0 ? 0 : (y - h / 2) / Math.Max(1, h / 2)) : Math.Max(1, (int)(hw * MathF.Sqrt(Math.Max(0, 1 - q * q))));
            Px(-half - 1, y, half * 2 + 2, 1, ink);
            Px(-half, y, half * 2, 1, face);
            Px(-half, y, Math.Max(1, hw / 4), 1, light);
            Px(half - Math.Max(1, hw / 3), y, Math.Max(1, hw / 3), 1, dark);
        }
        Px(-1, h, 2, 1, ink);
        // A sword cut in the head of it, then a line for each name.
        int sy = h - 4;
        Px(0, sy - 5, 1, 6, cut); Px(-2, sy - 1, 5, 1, cut);
        int names = Math.Min(Math.Max(1, C.OnTheStone.Count), (sy - 9) / 2);
        for (int i = 0; i < names; i++) { int nw = Math.Max(3, hw - 1 - (int)(Ease.Hash(i * 7 + 3) * 3)); Px(-nw / 2 - 1, sy - 8 - i * 2, nw + 1, 1, cut); }
        for (int i = 0; i < 5; i++) Px(-hw + (int)(Ease.Hash(i + 20) * hw * 1.6f), (int)(Ease.Hash(i + 40) * 4), 2, 1, moss);
        for (int i = 0; i < 7; i++) // the field stones round its foot
        {
            int sx = -hw - 4 + i * (hw * 2 + 7) / 6, sw = 3 + (int)(Ease.Hash(i + 60) * 3), sh = 2 + (int)(Ease.Hash(i + 70) * 2);
            Px(sx - 1, -2, sw + 2, sh + 1, ink); Px(sx, -1, sw, sh, dark); Px(sx, sh - 2, sw - 1, 1, face);
        }
        int candles = Math.Min(5, C.OnTheStone.Count(d => d.Dead));
        for (int i = 0; i < candles; i++)
        {
            int cx = (int)((i - (candles - 1) / 2f) * 5), ch = 3 + i % 2;
            ui.Disc(new Vector2(x0 + cx * s, y0 - (ch + 1) * s), pm * 0.35f, new Color(255, 180, 90) * (l.Night ? 0.16f : 0.06f));
            Px(cx, -2, 2, ch, Lit(226, 214, 184));
            Px(cx, ch - 2, 1 + (int)(MathF.Sin(t * 6 + i * 2) > 0 ? 1 : 0), 2, new Color(255, 214, 120));
        }
    }

    void StoneMark()
    {
        var b = StoneBox();
        if (campMan != null || campChar != null || campBannerOpen || memorialOpen || !b.Contains(ui.Mouse)) return;
        Ui.Hovered(b);
        int n = C.OnTheStone.Count;
        string line = n == 0 ? "THE STONE: NO NAMES YET" : $"THE STONE: {Campaign.N(n, "NAME")}";
        int w = ui.TW(line, 1) + ui.U(12);
        var tag = new Rectangle(Math.Clamp(b.Center.X - w / 2, ui.U(4), ui.W - w - ui.U(4)), b.Y - ui.U(20), w, ui.U(16));
        ui.Rect(tag, Color.Black * 0.8f);
        ui.Frame(tag, Kit.Gilt * 0.7f, ui.U(1));
        ui.TextC(line, tag.Center.X, tag.Y + ui.U(5), Kit.Gilt, 1);
        if (ui.Clicked(b)) { memorialOpen = true; memorialPick = 0; note = ""; }
    }

    void MemorialPage()
    {
        var r = Modal(940, 540, "THE STONE");
        var lost = C.OnTheStone;
        var men = C.OnTheStoneMen;
        int x = r.X + ui.U(24), y = r.Y + ui.U(34), w = r.Width - ui.U(48);
        if (lost.Count == 0)
        {
            ui.TextC("NO COMPANION OF YOURS IS LOST. MAY THE STONE STAY BARE.", r.Center.X, r.Y + ui.U(130), Style.Text, 2);
        }
        else
        {
            memorialPick = Math.Clamp(memorialPick, 0, lost.Count - 1);
            // The names down the left.
            int lw = ui.U(250), rows = Math.Min(7, lost.Count), first = Math.Clamp(memorialPick - 6, 0, Math.Max(0, lost.Count - 7));
            for (int i = 0; i < rows; i++)
            {
                var d = lost[first + i];
                var row = new Rectangle(x, y + i * ui.U(44), lw, ui.U(40));
                bool on = first + i == memorialPick;
                ui.Rect(row, on ? Kit.Gilt * 0.16f : Color.White * 0.04f);
                ui.Frame(row, on || ui.Hover(row) ? Kit.Gilt : Kit.IronDark, ui.U(1));
                ui.FaceHead(PortraitPainter.Of(C, d), new Rectangle(row.X + ui.U(4), row.Y + ui.U(4), ui.U(32), ui.U(32)), d.Dead ? new Color(120, 122, 128) : Color.White);
                ui.TextFit(d.Name.ToUpperInvariant(), row.X + ui.U(44), row.Y + ui.U(9), lw - ui.U(50), Style.Text, 1);
                ui.TextFit(d.Dead ? $"FELL, DAY {d.DiedDay}" : $"WENT HOME, DAY {d.DiedDay}", row.X + ui.U(44), row.Y + ui.U(23), lw - ui.U(50), d.Dead ? Style.Dim : Style.Friendly, 1);
                if (ui.Clicked(row)) { memorialPick = first + i; note = ""; }
            }
            if (lost.Count > 7)
            {
                if (ui.Button(new Rectangle(x, y + 7 * ui.U(44), ui.U(60), ui.U(20)), "<", memorialPick > 0)) memorialPick--;
                if (ui.Button(new Rectangle(x + lw - ui.U(60), y + 7 * ui.U(44), ui.U(60), ui.U(20)), ">", memorialPick < lost.Count - 1)) memorialPick++;
            }
            OneOnTheStone(lost[memorialPick], new Rectangle(x + lw + ui.U(24), y, w - lw - ui.U(24), r.Height - ui.U(150)));
        }
        if (men.Count > 0)
            ui.TextFit("SERGEANTS AND MEN OF THE BANNER: " + string.Join(", ", men.Select(m => m.Name.ToUpperInvariant())), x, r.Bottom - ui.U(76), w, Kit.Mul(Kit.Parchment, 0.85f), 1);
        Note(r);
        if (ui.Button(new Rectangle(r.Center.X - ui.U(190), r.Bottom - ui.U(40), ui.U(180), ui.U(28)), "THE BOOK OF THE FALLEN")) { memorialOpen = false; OpenBook(PanelKind.Camp); return; }
        if (ui.Button(new Rectangle(r.Center.X + ui.U(10), r.Bottom - ui.U(40), ui.U(180), ui.U(28)), "BACK TO THE FIRES", note: ctl.Name(Act.Menu))) { memorialOpen = false; note = ""; }
    }

    /// One of them: the face in grey, who, when, where and against whom; the words on the stone; who is left that knew him.
    void OneOnTheStone(Character d, Rectangle b)
    {
        var fb = new Rectangle(b.X, b.Y, ui.U(192), ui.U(240));
        ui.Rect(new Rectangle(fb.X - ui.U(2), fb.Y - ui.U(2), fb.Width + ui.U(4), fb.Height + ui.U(4)), Kit.GiltDark);
        ui.Rect(fb, Kit.IronDark);
        ui.Face(PortraitPainter.Of(C, d), fb, d.Dead ? new Color(132, 134, 140) : Color.White);
        int x = fb.Right + ui.U(18), w = b.Right - x, y = b.Y;
        string him = d.Female ? "HER" : "HIM";
        ui.TextFit(d.Name.ToUpperInvariant(), x, y, w, Kit.Gilt, 2); y += ui.U(22);
        ui.TextFit(string.Join(". ", new[] { d.Calling.ToUpperInvariant(), $"LEVEL {d.Level}", d.Role.ToUpperInvariant() }.Where(s => s != "")), x, y, w, Style.Text, 1); y += ui.U(14);
        string how = d.Dead
            ? "FELL" + (d.DiedAt != "" ? $" AT {d.DiedAt.ToUpperInvariant()}" : "") + (d.DiedFoe != "" ? $", AGAINST {d.DiedFoe.ToUpperInvariant()}" : "") + $", DAY {d.DiedDay}."
            : $"WENT HOME TO {d.DiedAt.ToUpperInvariant()} WITH HONOUR, DAY {d.DiedDay}.";
        foreach (var l in ui.Wrap(how, w).Take(2)) { ui.Text(l, x, y, Style.Text, 1); y += ui.U(13); }
        if (C.RoseFrom(d) is var rose and not "") { ui.TextFit(rose, x, y, w, Style.Dim, 1); y += ui.U(13); }
        if (d.Chapter > 0 || d.Story == 2) { ui.TextFit(d.Story == 2 ? "SETTLED WHAT WAS OWED BEFORE THE END." : $"TOLD YOU {d.Chapter} OF 3 CHAPTERS OF A LIFE.", x, y, w, Style.Dim, 1); y += ui.U(13); }
        var knew = C.WhoKnew(d).ToList();
        if (knew.Count > 0)
        {
            y += ui.U(6);
            ui.Text(d.Dead ? $"WHO MOURN {him}" : $"WHO MISS {him}", x, y, Kit.Gilt, 1); y += ui.U(13);
            int fx = x;
            foreach (var o in knew.Take(6))
            {
                var ob = new Rectangle(fx, y, ui.U(30), ui.U(30));
                ui.FaceHead(PortraitPainter.Of(C, o), ob);
                if (ui.Hover(ob)) note = o.Name.ToUpperInvariant() + (d.Sworn == o.Id ? ", SWORN TO " + him : "");
                fx += ui.U(36);
            }
        }
        // The words on the stone, or the choice of them.
        y = fb.Bottom + ui.U(16);
        if (d.Epitaph != "")
        {
            var slab = new Rectangle(b.X, y, b.Width, ui.U(52));
            ui.Rect(slab, new Color(124, 122, 118)); ui.Frame(slab, new Color(70, 68, 70), ui.U(2));
            ui.InkProse(d.Epitaph, slab.Center.X - ui.TW(d.Epitaph, 2) / 2f, slab.Y + ui.U(16), new Color(44, 40, 42), 2);
            y = slab.Bottom + ui.U(12);
        }
        else
        {
            ui.Text("CUT WORDS ON THE STONE", b.X, y, Kit.Gilt, 1); y += ui.U(14);
            foreach (var e in C.Epitaphs(d))
            {
                if (ui.Button(new Rectangle(b.X, y, b.Width, ui.U(22)), e.ToUpperInvariant())) { C.Carve(d, e); note = ""; return; }
                y += ui.U(26);
            }
            y += ui.U(4);
        }
        string? no = C.CannotDrink(d);
        if (ui.Button(new Rectangle(b.X, y, ui.U(230), ui.U(26)), d.Dead ? "POUR A DRINK" : "DRINK A HEALTH", no == null, $"{Campaign.DrinkCost} CROWNS")) note = C.DrinkTo(d) ?? "";
        int dy = y + ui.U(2);
        foreach (var dl in ui.Wrap(no ?? "THE FIRES DRAW CLOSER, AND THOSE WHO REMEMBER ARE THE BETTER FOR IT.", b.Width - ui.U(242)).Take(2))
        { ui.Text(dl, b.X + ui.U(242), dy, no == null ? Style.Dim : Style.Warn, 1); dy += ui.U(12); }
    }
}
