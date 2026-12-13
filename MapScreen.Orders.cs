using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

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

    Texture2D? warMap;
    Texture2D? warMapOf;

    /// The world inked on parchment for the war table: the minimap smoothed, the sea washed dark, the coast drawn.
    Texture2D WarMap()
    {
        var tex = world!.Minimap;
        if (warMap != null && warMapOf == tex) return warMap;
        int w = tex.Width, h = tex.Height;
        var src = new Color[w * h];
        tex.GetData(src);
        var lum = new float[w * h];
        var sea = new bool[w * h];
        for (int i = 0; i < src.Length; i++)
        {
            var c = src[i];
            sea[i] = c.B > c.R * 1.3f && c.B > c.G;
            lum[i] = (c.R * 0.3f + c.G * 0.59f + c.B * 0.11f) / 255f;
        }
        var dst = new Color[w * h];
        const int R = 3;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x, n = 0;
                float sum = 0;
                bool coast = false;
                for (int dy = -R; dy <= R; dy++)
                    for (int dx = -R; dx <= R; dx++)
                    {
                        int j = Math.Clamp(y + dy, 0, h - 1) * w + Math.Clamp(x + dx, 0, w - 1);
                        if (!sea[j]) { sum += lum[j]; n++; }
                        if (sea[j] != sea[i] && Math.Abs(dx) <= 1 && Math.Abs(dy) <= 1) coast = true;
                    }
                float grain = ((x * 73 + y * 151) & 15) / 15f * 0.05f;
                dst[i] = sea[i]
                    ? Color.Lerp(coast ? new Color(126, 116, 92) : new Color(70, 76, 74), Color.Black, grain)
                    : coast ? new Color(72, 52, 34) : Color.Lerp(new Color(160, 128, 86), new Color(224, 204, 160), Math.Clamp((n > 0 ? sum / n : 0.5f) * 1.3f - grain, 0, 1));
            }
        warMap?.Dispose();
        warMap = new Texture2D(gd, w, h);
        warMap.SetData(dst);
        warMapOf = tex;
        return warMap;
    }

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
        ui.VGrad(new Rectangle(a.X, floor, a.Width, a.Bottom - floor), new Color(62, 44, 30), new Color(28, 20, 16), 3);
        for (int x = a.X; x < a.Right; x += ui.U(90)) ui.Rect(new Rectangle(x, floor, ui.U(1), a.Bottom - floor), Color.Black * 0.4f);
        ui.Rect(new Rectangle(a.X, floor, a.Width, ui.U(2)), Color.Black * 0.5f);
        ui.VGrad(new Rectangle(a.X, a.Y, a.Width, ui.U(110)), Color.Black * 0.55f, Color.Transparent, 4);
        foreach (int x in new[] { a.X + ui.U(242), a.Right - ui.U(272) }) Torch(x, a.Y + ui.U(200), cloth);
        ui.Vignette(0.45f);
    }

    void Torch(int x, int y, Color cloth)
    {
        float t = (Ui.Instant ? 0 : Ui.Now * 9) + x;
        float f = 1 + 0.12f * MathF.Sin(t) + 0.08f * MathF.Sin(t * 2.3f);
        for (int i = 4; i > 0; i--) ui.Disc(new Vector2(x, y), ui.U(24 * i) * f, Color.Lerp(Kit.Ember, cloth, 0.15f) * 0.03f);
        ui.Rect(new Rectangle(x - ui.U(3), y + ui.U(8), ui.U(6), ui.U(30)), new Color(70, 48, 30));
        ui.Rect(new Rectangle(x - ui.U(7), y + ui.U(6), ui.U(14), ui.U(6)), Kit.Rivet);
        int h = (int)(ui.U(22) * f);
        ui.Rect(new Rectangle(x - ui.U(6), y + ui.U(6) - h / 2, ui.U(12), h / 2), Kit.Ember);
        ui.Rect(new Rectangle(x - ui.U(4), y + ui.U(6) - h * 4 / 5, ui.U(8), h * 3 / 5), Kit.Gilt);
        ui.Rect(new Rectangle(x - ui.U(2), y + ui.U(6) - h, ui.U(4), h / 2), new Color(255, 236, 170));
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
        ui.Frame(map, Kit.IronDark, ui.U(2));
        var job = C.JobFor(o.Id);
        var board = job != null ? new List<Contract> { job } : C.OrderBoard(o.Id);
        missionPick = Math.Clamp(missionPick, 0, Math.Max(0, board.Count - 1));
        var places = board.Select(c => C.PlaceOf(c).Place ?? s.Pos).ToList();

        // Crop the world to the chapter and its missions, at the table's own shape.
        var uv = places.Append(s.Pos).Select(p => World.WorldToMinimap(p, terrain.MinimapRange)).ToList();
        var lo = new Vector2(uv.Min(p => p.X), uv.Min(p => p.Y));
        var hi = new Vector2(uv.Max(p => p.X), uv.Max(p => p.Y));
        var tex = WarMap();
        float aspect = map.Width / (float)map.Height;
        float h = MathF.Max(MathF.Max(hi.Y - lo.Y, (hi.X - lo.X) / aspect) * 1.35f, 0.22f);
        h = MathF.Min(h, MathF.Min(1, 1 / aspect));
        float w = h * aspect;
        var mid = (lo + hi) / 2;
        float u0 = Math.Clamp(mid.X - w / 2, 0, 1 - w), v0 = Math.Clamp(mid.Y - h / 2, 0, 1 - h);
        var src = new Rectangle((int)(u0 * tex.Width), (int)(v0 * tex.Height), (int)(w * tex.Width), (int)(h * tex.Height));
        ui.Sb.Draw(tex, map, src, Color.White);
        Point At(Vector2 world)
        {
            var m = World.WorldToMinimap(world, terrain.MinimapRange);
            return new Point(map.X + (int)((m.X - u0) / w * map.Width), map.Y + (int)((m.Y - v0) / h * map.Height));
        }

        // Names only where there is room: the nearest towns first, clear of the pins and of each other.
        var taken = places.Append(s.Pos).Select(At).Select(p => new Rectangle(p.X - ui.U(22), p.Y - ui.U(56), ui.U(44), ui.U(64))).ToList();
        foreach (var town in C.S.Settlements.Where(t => t.Kind != SettlementKind.Village && t != s).OrderBy(t => Vector2.Distance(t.Pos, s.Pos)))
        {
            var p = At(town.Pos);
            string label = town.Name.ToUpperInvariant();
            int lw = ui.TW(label, 1);
            if (p.X - lw / 2 < map.X || p.X + lw / 2 > map.Right || p.Y < map.Y + ui.U(4) || p.Y > map.Bottom - ui.U(16)) continue;
            var room = new Rectangle(p.X - lw / 2 - ui.U(6), p.Y - ui.U(6), lw + ui.U(12), ui.U(24));
            if (taken.Any(room.Intersects)) continue;
            taken.Add(room);
            ui.Rect(new Rectangle(p.X - ui.U(3), p.Y - ui.U(3), ui.U(6), ui.U(6)), Kit.InkDeep);
            ui.Ink(label, p.X, p.Y + ui.U(6), Kit.InkDeep, 1, true);
        }

        var home = At(s.Pos);
        ui.Shield(new Rectangle(home.X - ui.U(11), home.Y - ui.U(13), ui.U(22), ui.U(27)), C.ArmsOf(o));

        if (C.Suspended(o))
        {
            ui.Rect(map, new Color(90, 16, 16) * 0.55f);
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
            Figure(t, stand, pal, yours ? Color.White : new Color(44, 40, 54));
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

    /// A troop's full figure standing on the foot of `box`.
    void Figure(UnitType t, Rectangle box, int pal, Color tint)
    {
        int k = Math.Max(1, (int)(box.Height * Art.Px / 2.3f));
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
            var row = new Rectangle(col.X + ui.U(4), y + ui.U(14), col.Width - ui.U(8), col.Bottom - ui.U(50) - y - ui.U(14));
            for (int i = 0; i < 3; i++)
            {
                var box = new Rectangle(row.X + i * row.Width / 3, row.Y, row.Width / 3, Math.Min(row.Height, ui.U(190)));
                Figure(Troops.Get(def.Troops[i]), box, pal, C.Privilege(o) > i ? Color.White : new Color(44, 40, 54));
            }
            if (C.SettlementById(o.Chapter) is Settlement hall
                && ui.Button(new Rectangle(col.X + ui.U(10), col.Bottom - ui.U(38), col.Width - ui.U(20), ui.U(28)), hall.Name.ToUpperInvariant()))
            { focus = hall.Pos; follow = false; panel = PanelKind.None; }
        }
    }
}
