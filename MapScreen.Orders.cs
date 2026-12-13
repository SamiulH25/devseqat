using Microsoft.Xna.Framework;

namespace Ironfield;

/// MapScreen: the knight orders (Licences.cs, OrderJobs.cs). An order's chapter town opens its hall, painted full screen:
/// the banner and grand master, the three ranks, a war table with the missions pinned on the map, the brothers standing
/// ready, and the trial, army and services along the foot. THE ORDERS on the realm screen hangs every order's banner.
partial class MapScreen
{
    static string VowWord(string vow) => vow switch
    {
        "no_rob" => "NEVER ROB THE ROAD",
        "no_slaves" => "NEVER SELL PRISONERS",
        "no_auto" => "MEET EVERY FOE IN PERSON",
        "no_desert" => "NEVER FLEE A BATTLE",
        "contract" => "NEVER FAIL A CONTRACT",
        "no_craft" => "NO CRAFT",
        _ => vow.ToUpperInvariant(),
    };

    int missionPick;
    string missionOf = "";

    /// An order's chapter hall, over everything above the errand bar.
    void ChapterHall(Settlement s, Rectangle a)
    {
        var o = C.ChapterAt(s)!;
        var def = KnightOrders.Get(o.Id);
        if (missionOf != o.Id) { missionOf = o.Id; missionPick = 0; }
        modalRect = a;
        int pal = Style.PaletteOf(o.Patron);
        var arms = C.ArmsOf(o);
        HallRoom(a, Style.Sides[pal].Cloth);

        int left = a.X + ui.U(20), side = ui.U(230);
        ui.Text(def.Name.ToUpperInvariant(), left, a.Y + ui.U(16), Kit.Gilt, ui.FitScale(def.Name.ToUpperInvariant(), a.Width - ui.U(520), 4));
        ui.TextFit(def.Creed.ToUpperInvariant(), left, a.Y + ui.U(52), a.Width - ui.U(520), Kit.Parchment, 1);
        if (ui.Button(new Rectangle(a.Right - ui.U(44), a.Y + ui.U(12), ui.U(30), ui.U(28)), "X")) { tab = ""; note = ""; return; }

        // The banner and the grand master.
        int bx = left + side / 2 - ui.U(10);
        ui.Banner(bx, a.Y + ui.U(80), ui.U(140), ui.U(240), arms, Ui.Instant ? 0 : Ui.Now * 1.3f);
        if (C.CharacterById(o.GrandMaster) is { Dead: false } gm)
        {
            int fh = ui.U(140), fw = fh * PortraitPainter.W / PortraitPainter.H;
            var face = new Rectangle(bx - fw / 2, a.Y + ui.U(346), fw, fh);
            ui.Rect(Kit.Inset(face, -ui.U(5)), Kit.Mul(Kit.GiltDark, 0.9f));
            ui.Rect(Kit.Inset(face, -ui.U(2)), Kit.IronDark);
            ui.Face(PortraitPainter.Of(C, gm), face);
            ui.TextC(ui.Fit(gm.Name.Replace("Grand Master ", "").ToUpperInvariant(), side), bx, face.Bottom + ui.U(12), Style.Text, 1);
        }

        Trophy(new Vector2(bx, a.Y + ui.U(548)), arms);
        var right = new Rectangle(a.Right - side - ui.U(16), a.Y + ui.U(96), side, a.Height - ui.U(166));
        var table = new Rectangle(left + side + ui.U(16), a.Y + ui.U(96), right.X - ui.U(52) - left - side, a.Height - ui.U(256));
        RankMedals(o, def, arms, new Rectangle(a.Right - ui.U(490), a.Y + ui.U(10), ui.U(430), ui.U(76)));
        WarTable(s, o, table, new Rectangle(table.X, table.Bottom + ui.U(14), table.Width, ui.U(70)));
        Brothers(s, o, def, pal, right);
        HallActions(s, o, new Rectangle(table.X, a.Bottom - ui.U(58), table.Width, ui.U(44)));
        if (note != "") ui.TextC(note, table.Center.X, table.Y + ui.U(12), Kit.Parchment, 1);
    }

    /// The stone room: coursed wall, a floor, two torches and the order's colour in the light.
    void HallRoom(Rectangle a, Color cloth)
    {
        ui.VGrad(a, new Color(26, 24, 30), new Color(52, 45, 44), 4);
        int bw = ui.U(64), bh = ui.U(30), floor = a.Bottom - ui.U(72);
        for (int row = 0, y = a.Y; y < floor; row++, y += bh)
            for (int x = a.X - (row % 2) * bw / 2; x < a.Right; x += bw)
            {
                int n = (x * 31 + row * 977) & 255;
                ui.Rect(new Rectangle(x + ui.U(1), y + ui.U(1), bw - ui.U(2), Math.Min(bh, floor - y) - ui.U(2)), Color.White * (0.012f + n % 5 * 0.008f));
                ui.Rect(new Rectangle(x, y, bw, ui.U(1)), Color.Black * 0.35f);
                ui.Rect(new Rectangle(x, y, ui.U(1), Math.Min(bh, floor - y)), Color.Black * 0.35f);
            }
        ui.VGrad(new Rectangle(a.X, floor, a.Width, a.Bottom - floor), new Color(70, 62, 58), new Color(30, 26, 26), 3);
        // Flagstones running back to the wall, and a runner in the order's colour with a gilt hem.
        for (int i = -9; i <= 9; i++) ui.Line(new Vector2(a.Center.X + ui.U(62) * i, floor), new Vector2(a.Center.X + ui.U(92) * i, a.Bottom), Color.Black * 0.45f, ui.U(2));
        foreach (int dy in new[] { 0, 16, 42 }) ui.Rect(new Rectangle(a.X, floor + ui.U(dy), a.Width, ui.U(2)), Color.Black * 0.45f);
        var rug = new Rectangle(a.Center.X - ui.U(330), floor + ui.U(6), ui.U(660), a.Bottom - floor - ui.U(6));
        ui.VGrad(rug, Kit.Mul(cloth, 0.62f), Kit.Mul(cloth, 0.3f), 3);
        foreach (int dy in new[] { 4, 9 }) ui.Rect(new Rectangle(rug.X, rug.Y + ui.U(dy), rug.Width, ui.U(2)), Kit.GiltDark);
        for (int x = rug.X + ui.U(6); x < rug.Right; x += ui.U(14)) ui.Rect(new Rectangle(x, rug.Y - ui.U(3), ui.U(3), ui.U(3)), Kit.GiltDark);
        ui.VGrad(new Rectangle(a.X, a.Y, a.Width, ui.U(110)), Color.Black * 0.55f, Color.Transparent, 4);
        // A roof beam on iron straps, and a stone pillar down each side.
        foreach (int x in new[] { a.X, a.Right - ui.U(14) })
        {
            ui.HGrad(new Rectangle(x, a.Y, ui.U(14), floor - a.Y), new Color(96, 88, 84), new Color(40, 36, 40), 2);
            for (int y = a.Y + ui.U(40); y < floor; y += ui.U(64)) ui.Rect(new Rectangle(x, y, ui.U(14), ui.U(2)), Color.Black * 0.5f);
            ui.Rect(new Rectangle(x - ui.U(4), floor - ui.U(10), ui.U(22), ui.U(10)), new Color(78, 70, 68));
        }
        int beam = a.Y;
        ui.VGrad(new Rectangle(a.X, beam, a.Width, ui.U(8)), new Color(104, 70, 42), new Color(48, 30, 20), 2);
        ui.Rect(new Rectangle(a.X, beam + ui.U(8), a.Width, ui.U(4)), Color.Black * 0.4f);
        for (int x = a.X + ui.U(40); x < a.Right; x += ui.U(150))
        {
            ui.Rect(new Rectangle(x, beam, ui.U(10), ui.U(11)), Kit.Iron);
            ui.Rect(new Rectangle(x + ui.U(3), beam + ui.U(3), ui.U(4), ui.U(4)), Kit.Rivet);
        }
        foreach (int x in new[] { a.X + ui.U(240), a.Right - ui.U(274) }) Torch(x, a.Y + ui.U(190), cloth);
        ui.Vignette(0.45f);
    }

    void Torch(int x, int y, Color cloth)
    {
        float t = (Ui.Instant ? 0 : Ui.Now * 9) + x;
        float f = 1 + 0.12f * MathF.Sin(t) + 0.08f * MathF.Sin(t * 2.3f);
        for (int i = 5; i > 0; i--) ui.Disc(new Vector2(x, y), ui.U(28 * i) * f, Color.Lerp(Kit.Ember, cloth, 0.15f) * 0.035f);
        ui.Rect(new Rectangle(x - ui.U(4), y + ui.U(10), ui.U(8), ui.U(52)), new Color(92, 62, 38));
        ui.Rect(new Rectangle(x - ui.U(8), y + ui.U(44), ui.U(16), ui.U(5)), Kit.Rivet);
        ui.Rect(new Rectangle(x - ui.U(10), y + ui.U(6), ui.U(20), ui.U(8)), Kit.Rivet);
        int h = (int)(ui.U(38) * f), top = y + ui.U(6);
        ui.Rect(new Rectangle(x - ui.U(9), top - h / 2, ui.U(18), h / 2), Kit.Ember);
        ui.Rect(new Rectangle(x - ui.U(6), top - h * 4 / 5, ui.U(12), h * 3 / 5), Kit.Gilt);
        ui.Rect(new Rectangle(x - ui.U(3), top - h, ui.U(6), h / 2), new Color(255, 236, 170));
    }

    /// Two swords crossed behind the order's shield, hung on the wall.
    void Trophy(Vector2 at, Heraldry arms)
    {
        foreach (int s in new[] { -1, 1 })
        {
            var tip = at + new Vector2(s * ui.U(52), -ui.U(34));
            var hilt = at + new Vector2(-s * ui.U(44), ui.U(29));
            ui.Line(tip, hilt, new Color(172, 176, 188), ui.U(4));
            var cross = Vector2.Lerp(hilt, tip, 0.14f);
            ui.Line(cross + new Vector2(s * ui.U(7), ui.U(11)), cross - new Vector2(s * ui.U(7), ui.U(11)), Kit.Gilt, ui.U(4));
        }
        ui.Shield(new Rectangle((int)at.X - ui.U(24), (int)at.Y - ui.U(29), ui.U(48), ui.U(58)), arms);
    }

    /// The three ranks as shields; the next one fills a pip a mission, then shows what stands in the way.
    void RankMedals(OrderState o, OrderDef def, Heraldry arms, Rectangle r)
    {
        int cw = r.Width / 3;
        string? tip = null;
        string[] lines = Array.Empty<string>();
        for (int i = 1; i <= 3; i++)
        {
            var cell = new Rectangle(r.X + (i - 1) * cw, r.Y, cw, r.Height);
            bool held = o.Licence >= i, next = o.Licence == i - 1;
            var sh = new Rectangle(cell.Center.X - ui.U(18), cell.Y, ui.U(36), ui.U(44));
            ui.Shield(sh, arms);
            if (!held) ui.Rect(sh, Kit.IronDark * (next ? 0.55f : 0.82f));
            ui.TextC(Campaign.LicenceRanks[i].ToUpperInvariant(), cell.Center.X, sh.Bottom + ui.U(5), held ? Kit.Gilt : next ? Style.Text : Style.Dim, 1);
            if (next)
            {
                int from = Campaign.LicenceJobs[i - 1], need = Campaign.LicenceJobs[i] - from, done = Math.Clamp(o.Jobs - from, 0, need);
                int y = sh.Bottom + ui.U(20), pw = ui.U(10), x = cell.Center.X - need * pw / 2;
                if (done < need)
                    for (int p = 0; p < need; p++) ui.Rect(new Rectangle(x + p * pw, y, pw - ui.U(3), ui.U(7)), p < done ? Kit.Gilt : Color.White * 0.18f);
                else ui.Icon(i == 1 ? "sword" : "star", cell.Center.X - ui.U(7), y - ui.U(3), Kit.Gilt, 2);
            }
            if (!held) // the renown that locks it
            {
                string need = $"{Campaign.LicenceRenown[i]}";
                int ry = sh.Bottom + ui.U(33), rx = cell.Center.X - (ui.U(12) + ui.TW(need, 1)) / 2;
                var col = C.Captain.Renown >= Campaign.LicenceRenown[i] ? Style.Ok : Style.Bad;
                ui.Icon("crown", rx, ry, col, 1);
                ui.Text(need, rx + ui.U(12), ry, col, 1);
            }
            if (!ui.Hover(cell)) continue;
            tip = Campaign.LicenceRanks[i].ToUpperInvariant();
            lines = new[] { Troops.Get(def.Troops[i - 1]).Name.ToUpperInvariant(), $"{Campaign.LicenceRenown[i]} RENOWN (YOU HAVE {C.Captain.Renown:0})" }.Concat(i == 3 ? new[] { "AN ARMY AT YOUR CALL" } : Array.Empty<string>()).ToArray();
        }
        if (tip != null) ui.Tooltip(ui.Mouse.X, r.Bottom + ui.U(8), tip, lines);
    }

    /// The map on the table with a pin for every mission, and the picked one's terms beneath.
    void WarTable(Settlement s, OrderState o, Rectangle table, Rectangle card)
    {
        ui.Rect(Kit.Inset(table, -ui.U(2)), Color.Black * 0.5f);
        ui.Rect(table, new Color(92, 62, 38));
        var map = Kit.Inset(table, ui.U(10));
                var job = C.JobFor(o.Id);
        var board = job != null ? new List<Contract> { job } : C.OrderBoard(o.Id);
        missionPick = Math.Clamp(missionPick, 0, Math.Max(0, board.Count - 1));
        var places = board.Select(c => C.PlaceOf(c).Place ?? s.Pos).ToList();

        // Crop the world to the chapter and its missions, at the table's own shape.
        var uv = places.Append(s.Pos).Select(p => World.WorldToMinimap(p, terrain.MinimapRange)).ToList();
        var lo = new Vector2(uv.Min(p => p.X), uv.Min(p => p.Y));
        var hi = new Vector2(uv.Max(p => p.X), uv.Max(p => p.Y));
        float aspect = map.Width / (float)map.Height;
        float h = MathF.Max(MathF.Max(hi.Y - lo.Y, (hi.X - lo.X) / aspect) * 1.35f, 0.22f);
        h = MathF.Min(h, MathF.Min(1, 1 / aspect));
        float w = h * aspect;
        var mid = (lo + hi) / 2;
        float u0 = Math.Clamp(mid.X - w / 2, 0, 1 - w), v0 = Math.Clamp(mid.Y - h / 2, 0, 1 - h);
        ui.Sb.Draw(WarMap(map.Width / ui.U(2), map.Height / ui.U(2), u0, v0, w, h), map, Color.White);
        Point At(Vector2 world)
        {
            var m = World.WorldToMinimap(world, terrain.MinimapRange);
            return new Point(map.X + (int)((m.X - u0) / w * map.Width), map.Y + (int)((m.Y - v0) / h * map.Height));
        }

        ui.Frame(map, Kit.IronDark, ui.U(2));
        // Names only where there is room: the nearest towns first, clear of the pins and of each other.
        var taken = places.Append(s.Pos).Select(At).Select(p => new Rectangle(p.X - ui.U(22), p.Y - ui.U(56), ui.U(44), ui.U(64))).ToList();
        foreach (var town in C.S.Settlements.Where(t => !C.Suspended(o) && t.Kind != SettlementKind.Village && t != s).OrderBy(t => Vector2.Distance(t.Pos, s.Pos)))
        {
            var p = At(town.Pos);
            string label = town.Name.ToUpperInvariant();
            int lw = ui.TW(label, 1);
            if (p.X - lw / 2 < map.X || p.X + lw / 2 > map.Right || p.Y < map.Y + ui.U(4) || p.Y > map.Bottom - ui.U(16)) continue;
            var room = new Rectangle(p.X - lw / 2 - ui.U(6), p.Y - ui.U(6), lw + ui.U(12), ui.U(24));
            if (taken.Any(room.Intersects)) continue;
            taken.Add(room);
            TownMark(p);
            ui.Rect(new Rectangle(p.X - lw / 2 - ui.U(3), p.Y + ui.U(5), lw + ui.U(6), ui.U(11)), new Color(226, 206, 160) * 0.82f);
            ui.Ink(label, p.X, p.Y + ui.U(7), Kit.InkDeep, 1, true);
        }

        var home = At(s.Pos);
        ui.Shield(new Rectangle(home.X - ui.U(11), home.Y - ui.U(13), ui.U(22), ui.U(27)), C.ArmsOf(o));

        if (C.Suspended(o))
        {
            ui.Rect(map, new Color(90, 16, 16) * 0.55f);
            var plate = new Rectangle(map.Center.X - ui.U(120), map.Center.Y - ui.U(84), ui.U(240), ui.U(140));
            ui.Rect(plate, Kit.IronDark * 0.94f);
            ui.Frame(plate, Style.Bad, ui.U(2));
            ui.Icon("chain", map.Center.X - ui.U(28), map.Center.Y - ui.U(64), Kit.Parchment, 8);
            ui.TextC("AT WAR", map.Center.X, map.Center.Y + ui.U(8), Kit.Parchment, 4);
            return;
        }
        if (job is { Ready: true } && C.CanTurnInAt(job, s))
        {
            ui.Rect(map, Color.Black * 0.55f);
            if (ui.Gilded(new Rectangle(map.Center.X - ui.U(130), map.Center.Y - ui.U(22), ui.U(260), ui.U(44)), $"CLAIM {job.Reward:0} CROWNS"))
                note = C.TurnIn(job, "coin", s) != null ? "DONE, AND PAID" : "";
            return;
        }

        float pulse = Ui.Instant ? 1 : 0.5f + 0.5f * MathF.Sin(Ui.Now * 4);
        for (int i = 0; i < board.Count; i++)
        {
            var c = board[i];
            var p = At(places[i]);
            int lift = ui.U(34);
            // Two missions in one spot stand side by side.
            for (int j = 0; j < i; j++) if (Vector2.Distance(places[j], places[i]) < 4) p.X += ui.U(40);
            var head = new Rectangle(p.X - ui.U(18), p.Y - lift - ui.U(18), ui.U(36), ui.U(36));
            bool on = i == missionPick;
            var line = Kit.Mul(c.Hard ? Kit.Gilt : Kit.Parchment, on ? 1 : 0.7f);
            ui.Line(new Vector2(p.X, p.Y), new Vector2(p.X, head.Bottom), Kit.IronDark, ui.U(3));
            ui.Disc(new Vector2(p.X, p.Y), ui.U(on ? 5 + 3 * pulse : 4), line);
            if (on) ui.Rect(Kit.Inset(head, -ui.U(2 + 2 * pulse)), Kit.Gilt * 0.5f);
            ui.Rect(head, c.Hard ? new Color(110, 30, 26) : on ? new Color(58, 46, 34) : Kit.IronDark);
            ui.Frame(head, line, ui.U(2));
            ui.Icon(MissionIcon(o, c), head.X + ui.U(7), head.Y + ui.U(7), line, 3);
            if (ui.Clicked(head)) { missionPick = i; note = ""; }
        }
        if (board.Count == 0) { ui.TextC("NOTHING TODAY", card.Center.X, card.Y + ui.U(26), Style.Dim, 2); return; }
        MissionCard(o, board[missionPick], job != null, card);
    }

    static string MissionIcon(OrderState o, Contract c)
    {
        if (c.Hard) return "star";
        return Campaign.Missions(o.Id).FirstOrDefault(m => m.Title == c.Title)?.Icon ?? "flag";
    }

    /// Name, place, pay, days, danger, and the one button.
    void MissionCard(OrderState o, Contract c, bool taken, Rectangle r)
    {
        ui.Rect(r, Kit.IronDark * 0.92f);
        ui.Frame(r, c.Hard ? Kit.Gilt : Kit.Mul(Kit.GiltDark, 0.9f), ui.U(c.Hard ? 2 : 1));
        ui.Icon(MissionIcon(o, c), r.X + ui.U(14), r.Y + ui.U(17), Kit.Gilt, 5);
        int x = r.X + ui.U(62), bw = ui.U(170), tw = r.Right - bw - ui.U(20) - x;
        string title = c.Title.ToUpperInvariant();
        ui.Text(title, x, r.Y + ui.U(12), c.Hard ? Kit.Gilt : Style.Text, ui.FitScale(title, tw, 2));
        int cx = x, y = r.Y + ui.U(42);
        void Fact(string icon, string text, Color col)
        {
            ui.Icon(icon, cx, y, col, 1);
            ui.Text(text, cx + ui.U(12), y, col, 1);
            cx += ui.TW(text, 1) + ui.U(30);
        }
        var (_, where) = C.PlaceOf(c);
        if (where != "") Fact("flag", ui.Fit(where.ToUpperInvariant(), tw / 2), Style.Text);
        Fact("coin", $"{c.Reward:0}", Kit.Gilt);
        float days = taken ? MathF.Max(0, (c.Deadline - (float)C.S.Hours) / 24) : Campaign.JobDays;
        Fact("clock", $"{days:0} DAYS", Style.Text);
        for (int i = 0; i < 3; i++) ui.Icon("skull", cx + i * ui.U(12), y, i < C.MissionDanger(c) ? Style.Bad : Color.White * 0.16f, 1);

        var button = new Rectangle(r.Right - bw - ui.U(12), r.Y + ui.U(16), bw, ui.U(38));
        if (!taken)
        {
            if (ui.Gilded(button, "ACCEPT")) { note = C.TakeJob(o.Id, missionPick) ?? ""; missionPick = 0; }
        }
        else if (ui.Button(button, "SHOW ME") && C.PlaceOf(c).Place is Vector2 at) { C.S.PinnedQuest = c.Id; focus = at; follow = false; panel = PanelKind.None; }
    }

    /// The order's three troops standing by rank: lit once yours to train, the rank you hold ready to ride out with you.
    void Brothers(Settlement s, OrderState o, OrderDef def, int pal, Rectangle r)
    {
        int rh = r.Height / 3;
        for (int i = 2; i >= 0; i--) // the front rank drawn last, over the plumes and pikes behind
        {
            var t = Troops.Get(def.Troops[i]);
            var cell = new Rectangle(r.X, r.Y + (2 - i) * rh, r.Width, rh - ui.U(6));
            bool yours = C.Privilege(o) > i, takes = C.Privilege(o) == i + 1;
            bool hot = takes && ui.Hover(cell);
            ui.Rect(cell, Color.Black * (hot ? 0.15f : 0.35f));
            ui.Frame(cell, takes ? Kit.Gilt : Color.White * 0.08f, ui.U(takes ? 2 : 1));
            var stand = new Rectangle(cell.X + ui.U(2), cell.Y + ui.U(2), ui.U(108), cell.Height - ui.U(4));
            if (!yours) Backlight(new Vector2(stand.Center.X, stand.Center.Y), stand.Height);
            Figure(t, stand, pal, yours ? Color.White : LockedTint);
            int x = stand.Right + ui.U(6), y = cell.Y + ui.U(12);
            foreach (var line in ui.Wrap(t.Name.ToUpperInvariant(), cell.Right - x - ui.U(4)).Take(2)) { ui.Text(line, x, y, yours ? Style.Text : Style.Dim, 1); y += ui.U(12); }
            y += ui.U(6);
            if (yours) TroopStats(t, x, y);
            else ui.Icon("chain", x, y, Style.Dim, 2);
            if (!takes) continue;
            string? why = s.Id != o.Chapter ? "NOT HERE" : C.S.Hours < o.NextLevy ? $"{(o.NextLevy - C.S.Hours) / 24:0} DAYS" : null;
            ui.Text(why ?? $"+{C.BrotherMen}", x, cell.Bottom - ui.U(20), why == null ? Style.Ok : Style.Dim, 1);
            if (why == null)
            {
                int tx = x + ui.TW($"+{C.BrotherMen}", 1) + ui.U(8);
                ui.Icon("coin", tx, cell.Bottom - ui.U(20), Kit.Gilt, 1);
                ui.Text($"{C.BrothersPrice(o)}", tx + ui.U(11), cell.Bottom - ui.U(20), Kit.Gilt, 1);
            }
            if (ui.Clicked(cell)) note = C.RecruitBrothers(s) ?? "THEY RIDE WITH YOU";
        }
    }

    static readonly Color LockedTint = new(70, 64, 88);

    /// A cold light behind a troop not yet yours, so the shape reads.
    void Backlight(Vector2 at, int h)
    {
        for (int i = 12; i > 0; i--) ui.Disc(at, h * 0.037f * i, new Color(150, 160, 200) * 0.014f);
    }

    /// A troop's full figure standing on the foot of `box`.
    void Figure(UnitType t, Rectangle box, int pal, Color tint, int scale = 0)
    {
        int k = scale > 0 ? scale : Math.Max(1, (int)(box.Height * Art.Px / 2.3f));
        if (Portrait3D.Now is not { On: true } pics) { ui.Portrait(t, box, k, 2.3f, pal); return; }
        if (pics.Get(t, pal) is not { } tex) return;
        var dest = new Rectangle(box.Center.X - tex.Width * k / 2, box.Bottom - (int)(Portrait3D.Top / Art.Px * k), tex.Width * k, tex.Height * k);
        var d = Rectangle.Intersect(dest, box);
        if (!d.IsEmpty) ui.Sb.Draw(tex, d, new Rectangle((d.X - dest.X) / k, (d.Y - dest.Y) / k, d.Width / k, d.Height / k), tint);
    }

    /// Along the foot: the trial until you hold the licence, then the army; and what the order does for any traveller.
    void HallActions(Settlement s, OrderState o, Rectangle r)
    {
        int n = o.Id is "lantern" or "sky" ? 2 : 1;
        int bw = Math.Min(ui.U(250), (r.Width - ui.U(14)) / 2), x = r.Center.X - (n * bw + (n - 1) * ui.U(14)) / 2;
        bool Act(string label, int price, string? why)
        {
            var box = new Rectangle(x, r.Y, bw, r.Height);
            x += bw + ui.U(14);
            bool hit = ui.Gilded(box, price > 0 ? $"{label}  {price}C" : label, enabled: why == null);
            if (why != null && ui.Hover(box)) ui.Tooltip(ui.Mouse.X, box.Y - ui.U(40), why);
            return hit;
        }
        if (o.Licence == 0)
        {
            if (Act("THE TRIAL", Campaign.LicenceFee, C.CannotSeekTrial(o.Id))) { C.TrialPending = o.Id; panel = PanelKind.None; }
        }
        else if (Act("CALL THE ARMY", 0, C.CannotRequestAid(o.Id))) note = C.RequestAid(o.Id) ?? "AN ARMY IS ON ITS WAY";
        if (o.Id == "lantern" && Act("HIRE SPEARS", Campaign.HireFee, C.CannotHireLanterns())) note = C.HireLanterns() ?? "AN ARMY IS ON ITS WAY";
        if (o.Id == "sky" && Act("BUY THEIR WORD", Campaign.WordFee, C.CannotBuyWord())) note = C.BuyWord() ?? "THEIR RIDERS WILL SEND WORD";
    }

    /// Every order, its banner hung: whose it is, your rank, its brothers, and where its hall stands.
    void OrdersTab(Rectangle a)
    {
        var orders = C.S.Orders.Where(o => !KnightOrders.Get(o.Id).Hidden).ToList();
        if (orders.Count == 0) return;
        int cw = a.Width / Math.Max(4, orders.Count), x = a.X;
        foreach (var o in orders)
        {
            var def = KnightOrders.Get(o.Id);
            var col = new Rectangle(x + ui.U(5), a.Y, cw - ui.U(10), a.Height);
            x += cw;
            int pal = Style.PaletteOf(o.Patron), mid = col.Center.X;
            var arms = C.ArmsOf(o);
            ui.VGrad(col, Kit.Mul(Style.Sides[pal].Cloth, ui.Hover(col) ? 0.42f : 0.28f), Kit.IronDark, 3);
            ui.Frame(col, o.Licence > 0 ? Kit.Gilt : Color.White * 0.1f, ui.U(o.Licence > 0 ? 2 : 1));
            int bh = Math.Min(ui.U(200), a.Height / 3);
            ui.Banner(mid, col.Y + ui.U(10), ui.U(110), bh, arms, Ui.Instant ? 0 : Ui.Now * 1.2f + x);
            int y = col.Y + ui.U(22) + bh;
            string name = def.Name.ToUpperInvariant();
            ui.TextC(ui.Fit(name, col.Width - ui.U(8), ui.FitScale(name, col.Width - ui.U(8), 2)), mid, y, Style.Text, ui.FitScale(name, col.Width - ui.U(8), 2));
            y += ui.U(22);
            ui.TextC(o.Gone ? "GONE" : ui.Fit(C.FactionNames[o.Patron].ToUpperInvariant(), col.Width - ui.U(8)), mid, y, SideColor(o.Patron), 1);
            y += ui.U(18);
            for (int i = 1; i <= 3; i++)
            {
                var sh = new Rectangle(mid - ui.U(46) + (i - 1) * ui.U(32), y, ui.U(24), ui.U(30));
                ui.Shield(sh, arms);
                if (o.Licence < i) ui.Rect(sh, Kit.IronDark * 0.8f);
            }
            y += ui.U(38);
            if (C.Suspended(o)) ui.TextC("AT WAR", mid, y, Style.Bad, 1);
            int foot = col.Bottom - ui.U(48), fw = col.Width / 2, fh = ui.U(150);
            foreach (var (i, dx, up) in new[] { (2, 0f, 56), (0, -0.25f, 0), (1, 0.25f, 0) })
            {
                var box = new Rectangle(mid + (int)(dx * col.Width) - fw / 2, foot - ui.U(up) - fh, fw, fh);
                if (C.Privilege(o) <= i) Backlight(new Vector2(box.Center.X, box.Center.Y + ui.U(20)), box.Height * 2 / 3);
                Figure(Troops.Get(def.Troops[i]), box, pal, C.Privilege(o) > i ? Color.White : LockedTint, 2 * ui.S >= 2 ? (int)(2 * ui.S) : 1);
            }
            if (C.SettlementById(o.Chapter) is Settlement hall
                && ui.Button(new Rectangle(col.X + ui.U(10), col.Bottom - ui.U(38), col.Width - ui.U(20), ui.U(28)), hall.Name.ToUpperInvariant()))
            { focus = hall.Pos; follow = false; panel = PanelKind.None; }
        }
    }
}
