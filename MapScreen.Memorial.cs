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

    void StoneMark()
    {
        var b = StoneBox();
        if (campMan != null || campChar != null || campBannerOpen || memorialOpen || !b.Contains(ui.Mouse)) return;
        Ui.Hovered(b);
        int n = Stoned().Count;
        string line = n == 0 ? "THE STONE: NO NAMES YET" : $"THE STONE: {Campaign.N(n, "NAME")}";
        int w = ui.TW(line, 1) + ui.U(12);
        var tag = new Rectangle(Math.Clamp(b.Center.X - w / 2, ui.U(4), ui.W - w - ui.U(4)), b.Y - ui.U(20), w, ui.U(16));
        ui.Rect(tag, Color.Black * 0.8f);
        ui.Frame(tag, Kit.Gilt * 0.7f, ui.U(1));
        ui.TextC(line, tag.Center.X, tag.Y + ui.U(5), Kit.Gilt, 1);
        if (ui.Clicked(b)) { memorialOpen = true; memorialPick = 0; note = ""; }
    }

    /// A name on the stone: a companion, or one of your named men.
    sealed record Stone(Character? Companion, Soldier? Man)
    {
        public string Name => Companion?.Name ?? Man!.Name;
        public int Day => Companion?.DiedDay ?? Man!.DiedDay;
        public bool Dead => Companion?.Dead ?? true;
    }

    /// Everyone on the stone: your dead (companions and named men) newest first, then those who went home.
    List<Stone> Stoned() => C.OnTheStone.Select(k => new Stone(k, null)).Concat(C.OnTheStoneMen.Select(m => new Stone(null, m)))
        .OrderByDescending(s => s.Dead).ThenByDescending(s => s.Day).ToList();

    void MemorialPage()
    {
        var r = Modal(940, 540, "THE STONE");
        var lost = Stoned();
        int x = r.X + ui.U(24), y = r.Y + ui.U(34), w = r.Width - ui.U(48);
        if (lost.Count == 0)
        {
            ui.TextC("NONE OF YOURS IS LOST. MAY THE STONE STAY BARE.", r.Center.X, r.Y + ui.U(130), Style.Text, 2);
        }
        else
        {
            memorialPick = Math.Clamp(memorialPick, 0, lost.Count - 1);
            // The names down the left.
            int lw = ui.U(250), rows = Math.Min(8, lost.Count), first = Math.Clamp(memorialPick - 7, 0, Math.Max(0, lost.Count - 8));
            for (int i = 0; i < rows; i++)
            {
                var d = lost[first + i];
                var row = new Rectangle(x, y + i * ui.U(44), lw, ui.U(40));
                bool on = first + i == memorialPick;
                ui.Rect(row, on ? Kit.Gilt * 0.16f : Color.White * 0.04f);
                ui.Frame(row, on || ui.Hover(row) ? Kit.Gilt : Kit.IronDark, ui.U(1));
                ui.FaceHead(StoneFace(d), new Rectangle(row.X + ui.U(4), row.Y + ui.U(4), ui.U(32), ui.U(32)), d.Dead ? new Color(120, 122, 128) : Color.White);
                ui.TextFit(d.Name.ToUpperInvariant(), row.X + ui.U(44), row.Y + ui.U(9), lw - ui.U(50), Style.Text, 1);
                ui.TextFit(d.Dead ? $"{(d.Man?.Fate == "missing" ? "LOST" : "FELL")}, DAY {d.Day}" : $"WENT HOME, DAY {d.Day}", row.X + ui.U(44), row.Y + ui.U(23), lw - ui.U(50), d.Dead ? Style.Dim : Style.Friendly, 1);
                if (ui.Clicked(row)) { memorialPick = first + i; note = ""; }
            }
            if (lost.Count > 8)
            {
                if (ui.Button(new Rectangle(x, y + 8 * ui.U(44), ui.U(60), ui.U(20)), "<", memorialPick > 0)) memorialPick--;
                ui.TextC($"{memorialPick + 1} OF {lost.Count}", x + lw / 2, y + 8 * ui.U(44) + ui.U(7), Style.Dim, 1);
                if (ui.Button(new Rectangle(x + lw - ui.U(60), y + 8 * ui.U(44), ui.U(60), ui.U(20)), ">", memorialPick < lost.Count - 1)) memorialPick++;
            }
            var at = new Rectangle(x + lw + ui.U(24), y, w - lw - ui.U(24), r.Height - ui.U(150));
            var pick = lost[memorialPick];
            if (pick.Companion != null) OneOnTheStone(pick.Companion, at); else ManOnTheStone(pick.Man!, at);
        }
        Note(r);
        if (ui.Button(new Rectangle(r.Center.X - ui.U(190), r.Bottom - ui.U(40), ui.U(180), ui.U(28)), "THE BOOK OF THE FALLEN")) { memorialOpen = false; OpenBook(PanelKind.Camp); return; }
        if (ui.Button(new Rectangle(r.Center.X + ui.U(10), r.Bottom - ui.U(40), ui.U(180), ui.U(28)), "BACK TO THE FIRES", note: ctl.Name(Act.Menu))) { memorialOpen = false; note = ""; }
    }

    Face StoneFace(Stone d) => d.Companion != null ? PortraitPainter.Of(C, d.Companion)
        : PortraitPainter.Of(d.Man!, C.Player.Companies.FirstOrDefault(c => c.Id == d.Man!.Company)) with { Mood = 1 };

    /// A named man on the stone: the face in grey, what he was, where he fell, and what he was known for.
    void ManOnTheStone(Soldier m, Rectangle b)
    {
        var fb = new Rectangle(b.X, b.Y, ui.U(192), ui.U(240));
        ui.Rect(new Rectangle(fb.X - ui.U(2), fb.Y - ui.U(2), fb.Width + ui.U(4), fb.Height + ui.U(4)), Kit.GiltDark);
        ui.Rect(fb, Kit.IronDark);
        ui.Face(StoneFace(new Stone(null, m)), fb, new Color(132, 134, 140));
        int x = fb.Right + ui.U(18), w = b.Right - x, y = b.Y;
        ui.TextFit(m.Name.ToUpperInvariant(), x, y, w, Kit.Gilt, 2); y += ui.U(22);
        string troop = Troops.Has(m.Troop) ? Troops.Get(m.Troop).Name.ToUpperInvariant() : "";
        ui.TextFit(string.Join(". ", new[] { troop, m.CompanyName.ToUpperInvariant() }.Where(s => s != "")), x, y, w, Style.Text, 1); y += ui.U(14);
        ui.TextFit($"{Campaign.N(m.Battles, "BATTLE")}, {Campaign.N(m.Kills, "KILL")}".ToUpperInvariant(), x, y, w, Style.Text, 1); y += ui.U(14);
        string where = m.Field != "" ? $" AT {m.Field.ToUpperInvariant()}" : "";
        string how = (m.Fate == "missing" ? "LOST" : "FELL") + where + (m.DiedAt != "" ? $", AGAINST {m.DiedAt.ToUpperInvariant()}" : "") + $", DAY {m.DiedDay}.";
        foreach (var l in ui.Wrap(how, w).Take(3)) { ui.Text(l, x, y, Style.Text, 1); y += ui.U(13); }
        y = fb.Bottom + ui.U(14);
        if (m.Deeds.Count > 0) { ui.Text("REMEMBERED FOR", b.X, y, Kit.Gilt, 1); y += ui.U(14); }
        foreach (var deed in m.Deeds.TakeLast(5))
            foreach (var l in ui.Wrap(deed.ToUpperInvariant(), b.Width).Take(2)) { ui.Text(l, b.X, y, Kit.Mul(Kit.Parchment, 0.85f), 1); y += ui.U(13); }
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
