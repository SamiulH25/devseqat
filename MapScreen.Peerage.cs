using Microsoft.Xna.Framework;

namespace Ironfield;

/// MapScreen: the realm screen's PEERAGE tab (docs/PEERAGE.md, NOBLE_HOUSES.md NH2/NH3/NH8): the realm as a structured pyramid of
/// titled lords with their seats, stations and offices; beside it your standing, landed & landless patents, powers, and your house.
partial class MapScreen
{
    int peerageBottomTab; // 0 = Your House, 1 = Your Vassals (when both exist)
    (Rectangle Box, string Title, string[] Lines)? hoverPeer;

    static readonly string[] PeerIcons = { "sword", "helm", "shield", "star", "crown" };

    void PeerageTab(Rectangle a)
    {
        int f = C.Captain.Contract;
        if (C.Realm == null) { ui.Text("YOU SERVE NO REALM.", a.X, a.Y, Style.Text); return; }
        hoverPeer = null;
        int rw = Math.Min(ui.U(430), (int)(a.Width * 0.42f));
        Pyramid(new Rectangle(a.X, a.Y, a.Width - rw - ui.U(16), a.Height), f);
        TitlePowers(new Rectangle(a.Right - rw, a.Y, rw, a.Height));
        if (hoverPeer is var (hb, ht, hl)) ui.Tooltip(hb.Center.X, hb.Y - ui.U(4), ht, hl);
    }

    /// Five forged-iron rank bands, crown at the top: wide cards for small tiers, compact medallions for crowded ones.
    void Pyramid(Rectangle a, int f)
    {
        var folk = C.S.Characters.Where(c => c.Kind == "lord" && !c.Dead && c.Faction == f && c.PartyId >= 0).ToList();
        if (C.MyPeer != Peer.None) folk.Add(C.Me);
        var realmCol = Style.Sides[Style.PaletteOf(f)].Ui;
        int gap = ui.U(6), step = (a.Height - gap * 4) / 5, i = 0;
        for (var p = Peer.Crown; p >= Peer.Knight; p--, i++)
        {
            var box = new Rectangle(a.X, a.Y + i * (step + gap), a.Width, step);
            bool mine = C.MyPeer == p;
            ui.Rect(box, mine ? Kit.Gilt * 0.12f : Color.Black * 0.24f);
            ui.Frame(box, mine ? Kit.Gilt * 0.7f : Color.White * 0.08f, ui.U(1));
            ui.Rect(new Rectangle(box.X, box.Y, ui.U(3), box.Height), mine ? Kit.Gilt : realmCol * 0.7f);

            var here = folk.Where(c => C.PeerOf(c) == p).OrderBy(c => c == C.Me ? 0 : 1).ThenBy(c => c.Id).ToList();
            int headW = ui.U(136);
            var hbox = new Rectangle(box.X + ui.U(8), box.Y + ui.U(6), headW, box.Height - ui.U(12));
            string rankName = C.PeerWord(f, p, p == Peer.Crown && here.Count > 0 && (here[0] == C.Me ? C.Captain.Female : here[0].Female)).ToUpperInvariant();
            ui.Icon(PeerIcons[(int)p - 1], hbox.X, hbox.Y + ui.U(2), mine ? Kit.Gilt : realmCol, 1);
            int ns = ui.FitScale(rankName, hbox.Width - ui.U(14));
            ui.TextFit(rankName, hbox.X + ui.U(12), hbox.Y + (ns == 2 ? 0 : ui.U(2)), hbox.Width - ui.U(14), mine ? Kit.Gilt : Style.Text, ns);
            ui.Text(here.Count == 0 ? "NONE" : Campaign.N(here.Count, "PEER").ToUpperInvariant(), hbox.X + ui.U(12), hbox.Y + ui.U(19), Style.Dim, 1);
            if (p == Peer.Knight && C.GrantsStations(f))
            {
                string landless = $"{C.StationWord(f, Landless.Banneret)}, {C.StationWord(f, Landless.Baronet)}".ToUpperInvariant();
                foreach (var (line, li) in ui.Wrap(landless, hbox.Width - ui.U(4), 1).Take(2).Select((l, idx) => (l, idx)))
                    ui.Text(line, hbox.X + ui.U(2), hbox.Y + ui.U(34 + li * 11), Kit.Gilt * 0.7f, 1);
            }
            ui.Rect(new Rectangle(hbox.Right + ui.U(4), box.Y + ui.U(8), ui.U(1), box.Height - ui.U(16)), Color.White * 0.08f);

            var area = new Rectangle(hbox.Right + ui.U(12), box.Y + ui.U(6), box.Right - hbox.Right - ui.U(18), box.Height - ui.U(12));
            if (here.Count == 0) { ui.Text("NO LORD HOLDS THIS RANK.", area.X, area.Center.Y - ui.U(4), Style.Dim * 0.7f, 1); continue; }
            if (here.Count <= 3)
            {
                // Wide peer cards showing portrait, name, seat/station and office.
                int cw = Math.Min(ui.U(320), (area.Width - ui.U(6) * (here.Count - 1)) / here.Count);
                for (int k = 0; k < here.Count; k++)
                    PeerCard(here[k], new Rectangle(area.X + k * (cw + ui.U(6)), area.Y, cw, area.Height), f);
            }
            else
            {
                // Crowded tier: compact portrait medallions with name & status rim.
                int fs = Math.Min(ui.U(48), area.Height - ui.U(14));
                int tw = fs + ui.U(8), room = Math.Max(1, area.Width / (tw + ui.U(4)));
                int show = here.Count > room ? room - 1 : here.Count;
                for (int k = 0; k < show; k++)
                    PeerTile(here[k], new Rectangle(area.X + k * (tw + ui.U(4)), area.Y, tw, area.Height), fs, f);
                if (here.Count > room) ui.Text($"+{here.Count - show}", area.X + show * (tw + ui.U(4)) + ui.U(4), area.Center.Y - ui.U(4), Style.Dim, 1);
            }
        }
    }

    void PeerCard(Character c, Rectangle r, int f)
    {
        bool me = c == C.Me, hover = ui.Hover(r);
        var h = C.HouseOf(c);
        bool exiled = h is { Seat: >= 0 } && !C.HoldsSeat(h);
        var st = me ? C.MyStation : C.StationOf(c);
        var off = me ? C.MyOffice : C.OfficeOf(c);
        ui.Rect(r, me ? Kit.Gilt * 0.14f : Color.White * (hover ? 0.08f : 0.04f));
        ui.Frame(r, me ? Kit.Gilt : hover ? Kit.Rivet : exiled ? Style.Bad * 0.55f : Color.White * 0.09f, ui.U(1));
        int fs = Math.Min(r.Height - ui.U(8), ui.U(52));
        var fq = new Rectangle(r.X + ui.U(4), r.Y + (r.Height - fs) / 2, fs, fs);
        ui.FaceHead(PortraitPainter.Of(C, c), fq);
        if (me) ui.Frame(fq, Kit.Gilt, ui.U(1));
        int tx = fq.Right + ui.U(7), tw = r.Right - tx - ui.U(6), y = r.Y + ui.U(5);
        ui.TextFit(me ? "YOU" : c.Name.ToUpperInvariant(), tx, y, tw, me ? Kit.Gilt : Style.Text, 1);
        y += ui.U(13);
        string sub = off is Office o ? C.OfficeWord(f, o).ToUpperInvariant()
            : st != Landless.None ? C.StationWord(f, st, me ? C.Captain.Female : c.Female).ToUpperInvariant()
            : h != null ? h.Name.ToUpperInvariant() : "";
        if (sub != "") { ui.TextFit(sub, tx, y, tw, off != null ? Kit.Gilt * 0.9f : st != Landless.None ? Style.Warn : Style.Dim, 1); y += ui.U(12); }
        string seat = C.SeatLine(c);
        if (seat != "" && y + ui.U(10) <= r.Bottom - ui.U(2))
            ui.TextFit(seat, tx, y, tw, exiled ? Style.Bad : Style.Dim, 1);
        else if (!me && y + ui.U(10) <= r.Bottom - ui.U(2))
            ui.TextFit(Regard(C.OpinionOfYou(c)), tx, y, tw, OpinionColor(C.OpinionOfYou(c)), 1);
        PeerInteract(c, r, f);
    }

    void PeerTile(Character c, Rectangle r, int fs, int f)
    {
        bool me = c == C.Me, hover = ui.Hover(r);
        var h = C.HouseOf(c);
        bool exiled = h is { Seat: >= 0 } && !C.HoldsSeat(h);
        var st = me ? C.MyStation : C.StationOf(c);
        var off = me ? C.MyOffice : C.OfficeOf(c);
        var fq = new Rectangle(r.X + (r.Width - fs) / 2, r.Y + ui.U(2), fs, fs);
        ui.FaceHead(PortraitPainter.Of(C, c), fq);
        Color rim = me ? Kit.Gilt : hover ? Color.White : off != null ? Kit.Gilt * 0.7f : exiled ? Style.Bad : st != Landless.None ? Style.Warn * 0.8f : Color.White * 0.14f;
        ui.Frame(fq, rim, ui.U(me || hover ? 2 : 1));
        if (exiled) ui.Rect(new Rectangle(fq.Right - ui.U(6), fq.Y + ui.U(1), ui.U(5), ui.U(5)), Style.Bad);
        else if (off != null) ui.Rect(new Rectangle(fq.Right - ui.U(6), fq.Y + ui.U(1), ui.U(5), ui.U(5)), Kit.Gilt);
        string shortName = me ? "YOU" : (c.First != "" ? c.First : c.Name.Split(' ')[0]).ToUpperInvariant();
        ui.TextFitC(shortName, r.Center.X, fq.Bottom + ui.U(2), r.Width, me ? Kit.Gilt : Style.Text, 1);
        PeerInteract(c, r, f);
    }

    void PeerInteract(Character c, Rectangle r, int f)
    {
        bool me = c == C.Me;
        if (ui.Hover(r))
        {
            var lines = new List<string> { (me ? C.MyStyle : C.TitleOf(c)).ToUpperInvariant() };
            if (C.HouseOf(c) is House hs) lines.Add(hs.Name.ToUpperInvariant());
            if (C.SeatLine(c) is var sl && sl != "") lines.Add(sl);
            if ((me ? C.MyOffice : C.OfficeOf(c)) is Office off) lines.Add($"OFFICE: {C.OfficeWord(f, off).ToUpperInvariant()}");
            if (!me)
            {
                lines.Add($"{C.SeatsHeld(c)} SEATS · {Regard(C.OpinionOfYou(c))} ({C.OpinionOfYou(c):+0;-0;0})");
                lines.Add("CLICK TO SPEAK");
            }
            hoverPeer = (r, me ? "YOU" : c.Name.ToUpperInvariant(), lines.ToArray());
            note = me ? $"YOU, {C.MyStyle.ToUpperInvariant()}" : $"{c.Name.ToUpperInvariant()}, {C.TitleOf(c).ToUpperInvariant()}. CLICK TO SPEAK.";
        }
        if (!me && ui.Clicked(r))
        {
            if (C.CannotTalk(c) is string cant) note = cant;
            else OpenTalk(c, PanelKind.Realm);
        }
    }

    void TitlePowers(Rectangle a)
    {
        int y = a.Y, gap = ui.U(8);
        // ---- Card 1: Your Standing & Patents ----
        int patH = ui.U(46) + (C.NextPatent != null ? ui.U(80) : C.MyPeer != Peer.None ? ui.U(18) : 0) + (C.NextStation != null ? ui.U(74) : 0);
        patH = Math.Min(patH, a.Height / 2);
        var patBox = new Rectangle(a.X, y, a.Width, patH);
        ui.Rect(patBox, Color.Black * 0.24f);
        ui.Frame(patBox, Kit.Gilt * 0.45f, ui.U(1));
        int px = patBox.X + ui.U(10), pw = patBox.Width - ui.U(20), py = patBox.Y + ui.U(8);
        ui.Shield(new Rectangle(px, py, ui.U(26), ui.U(30)), C.PlayerBanner());
        ui.TextFit(C.MyPeer == Peer.None ? "NO TITLE" : C.MyStyle.ToUpperInvariant(), px + ui.U(34), py + ui.U(2), pw - ui.U(34), Kit.Gilt, 2);
        string standSub = C.MyHouse != null && C.SeatPlace(C.MyHouse) is Settlement ms ? $"{C.MyHouse.Name.ToUpperInvariant()} · SEAT OF {ms.Name.ToUpperInvariant()}"
            : C.MyStation != Landless.None ? $"LANDLESS HONOUR · +{Campaign.Stations[(int)C.MyStation - 1].Men} MEN · +{Campaign.Stations[(int)C.MyStation - 1].Pension}C/WK"
            : $"{C.FiefSeats} SEATS HELD · {C.Captain.Renown:0} RENOWN";
        ui.TextFit(standSub, px + ui.U(34), py + ui.U(20), pw - ui.U(34), Style.Dim, 1);
        py += ui.U(38);

        if (C.NextPatent is PatentDef next)
        {
            string name = C.PeerWord(C.Captain.Contract, next.Title, C.Captain.Female).ToUpperInvariant();
            string? no = C.CannotSeekTitle();
            foreach (var l in ui.Wrap($"NEXT RANK ({name}): {next.Opens}", pw, 1).Take(2)) { ui.Text(l, px, py, Style.Dim, 1); py += ui.U(12); }
            py += ui.U(2);
            if (ui.Button(new Rectangle(px, py, pw, ui.U(26)), $"ASK TO BE MADE {name}", no == null, $"{next.Fee}C")) note = C.SeekTitle() ?? "";
            py += ui.U(30);
            if (no != null) { ui.TextFit(no, px, py, pw, Style.Warn, 1); py += ui.U(13); }
        }
        else if (C.MyPeer != Peer.None) { ui.TextFit(C.CannotSeekTitle() ?? "", px, py, pw, Style.Dim, 1); py += ui.U(14); }

        if (C.NextStation is StationDef st && py + ui.U(56) <= patBox.Bottom)
        {
            ui.Divider(px, py + ui.U(2), pw, Kit.Gilt * 0.35f); py += ui.U(8);
            string word = C.StationWord(C.Captain.Contract, st.Rank, C.Captain.Female).ToUpperInvariant();
            string? noLand = C.CannotSeekStation();
            ui.TextFit($"LANDLESS ({word}): +{st.Men} MEN, +{st.Pension}C/WK" + (st.Rank == Landless.Baronet ? ", HEREDITARY" : ""), px, py, pw, Kit.Gilt * 0.85f, 1); py += ui.U(13);
            if (ui.Button(new Rectangle(px, py, pw, ui.U(24)), $"PATENT OF {word}", noLand == null, $"{st.Fee}C")) note = C.SeekStation() ?? "";
            py += ui.U(28);
            if (noLand != null && py + ui.U(10) <= patBox.Bottom) ui.TextFit(noLand, px, py, pw, Style.Warn, 1);
        }
        y = patBox.Bottom + gap;

        // ---- Card 2: Your Powers ----
        int powH = ui.U(146);
        var powC = Well(new Rectangle(a.X, y, a.Width, powH), "NOBLE POWERS", Kit.Gilt);
        int wy = powC.Y;
        Power(powC, ref wy, "flag", "CALL THE LEVY", "Villages send unpaid men; seats grow restless.", C.CannotLevy(), C.CallLevy);
        Power(powC, ref wy, "scales", "HOLD COURT", "At a seat you hold: unrest -25, prosperity +5.", C.CannotHoldCourt(), C.HoldCourt);
        Power(powC, ref wy, "star", "CALL BANNERS", "Nearest lords beneath you ride to your province.", C.CannotCallBanners(), C.CallBanners);
        y += powH + gap;

        // ---- Card 3: Your House & Vassals ----
        int remH = a.Bottom - y;
        if (remH < ui.U(60)) return;
        var vassals = C.Vassals.Select(C.CharacterOf).OfType<Character>().Take(5).ToList();
        var kids = C.Me.Children.Select(C.CharacterById).OfType<Character>().Where(k => !k.Dead).ToList();
        var mate = C.CharacterById(C.Me.Spouse);
        bool hasHouse = C.MyHouse != null || mate != null || kids.Count > 0;
        bool hasVassals = vassals.Count > 0;
        if (!hasHouse && !hasVassals)
        {
            var emptyC = Well(new Rectangle(a.X, y, a.Width, remH), "YOUR HOUSE", Kit.Gilt);
            ui.TextFit("WED OR HOLD A BARONY TO FOUND YOUR HOUSE.", emptyC.X, emptyC.Y + ui.U(4), emptyC.Width, Style.Dim, 1);
            return;
        }
        if (!hasVassals) peerageBottomTab = 0;
        else if (!hasHouse) peerageBottomTab = 1;

        var botBox = new Rectangle(a.X, y, a.Width, remH);
        ui.Rect(botBox, Color.Black * 0.22f);
        ui.Frame(botBox, Color.White * 0.08f, ui.U(1));
        int bx = botBox.X + ui.U(10), bw = botBox.Width - ui.U(20), by = botBox.Y + ui.U(6);
        if (hasHouse && hasVassals)
        {
            if (ui.WordTabs(bx + ui.U(4), by - ui.U(2), new[] { "YOUR HOUSE", $"VASSALS ({vassals.Count})" }, peerageBottomTab) is int bt and >= 0) peerageBottomTab = bt;
            by += ui.U(22);
        }
        else
        {
            ui.Text(peerageBottomTab == 0 ? (C.MyHouse?.Name ?? "YOUR HOUSE").ToUpperInvariant() : "YOUR VASSALS", bx, by, Kit.Gilt, 1);
            by += ui.U(16);
        }
        var inner = new Rectangle(bx, by, bw, botBox.Bottom - by - ui.U(6));
        if (peerageBottomTab == 0) HouseBlock(inner, mate, kids);
        else VassalsBlock(inner, vassals);
    }

    /// Your house (NH8): spouse, seat, ward status, and children with portraits and heir selection.
    void HouseBlock(Rectangle a, Character? mate, List<Character> kids)
    {
        int y = a.Y;
        if (mate is { Dead: false })
        {
            var mq = new Rectangle(a.X, y, ui.U(22), ui.U(22));
            ui.FaceHead(PortraitPainter.Of(C, mate), mq);
            ui.TextFit($"WED TO {mate.Name.ToUpperInvariant()}, AGE {mate.Age}", mq.Right + ui.U(6), y + ui.U(6), a.Width - ui.U(30), Style.Text, 1);
            y += ui.U(26);
        }
        if (C.CharacterById(C.Captain.Ward) is { Dead: false } ward)
        {
            ui.TextFit($"REGENT FOR {ward.Name.ToUpperInvariant()} (COMES OF AGE AT {Campaign.ComeOfAge})", a.X, y, a.Width, Style.Warn, 1);
            y += ui.U(14);
        }
        var heir = C.HeirApparent();
        if (kids.Count == 0) { ui.Text("NO CHILDREN YET.", a.X, y + ui.U(2), Style.Dim, 1); return; }
        foreach (var k in kids.OrderByDescending(k => k.Age))
        {
            if (y + ui.U(24) > a.Bottom) break;
            bool isHeir = heir == k;
            var row = new Rectangle(a.X, y, a.Width, ui.U(24));
            ui.Rect(row, isHeir ? Kit.Gilt * 0.12f : Color.White * 0.03f);
            var fq = new Rectangle(row.X + ui.U(2), row.Y + ui.U(1), ui.U(22), ui.U(22));
            ui.FaceHead(PortraitPainter.Of(C, k), fq);
            if (isHeir) ui.Frame(fq, Kit.Gilt, ui.U(1));
            string tag = k.Age < Campaign.ComeOfAge ? $", {k.Age} (CHILD)" : $", {k.Age}";
            ui.TextFit($"{k.Name.ToUpperInvariant()}{tag}", fq.Right + ui.U(6), row.Y + ui.U(7), row.Width - ui.U(124), isHeir ? Kit.Gilt : Style.Text, 1);
            if (isHeir) ui.Chip(row.Right - ui.U(44), row.Y + ui.U(5), "HEIR", Kit.Gilt);
            else if (ui.Button(new Rectangle(row.Right - ui.U(96), row.Y + ui.U(2), ui.U(94), ui.U(20)), "NAME HEIR")) note = C.NameHeir(k) ?? "";
            y += ui.U(26);
        }
    }

    void VassalsBlock(Rectangle a, List<Character> vassals)
    {
        int y = a.Y;
        foreach (var v in vassals)
        {
            if (y + ui.U(24) > a.Bottom) break;
            string? no = C.CannotRaise(v);
            var fq = new Rectangle(a.X, y + ui.U(1), ui.U(22), ui.U(22));
            ui.FaceHead(PortraitPainter.Of(C, v), fq);
            ui.TextFit($"{v.Name.ToUpperInvariant()}, {C.StyleOf(v).ToUpperInvariant()}", fq.Right + ui.U(6), y + ui.U(7), a.Width - ui.U(165), Style.Text, 1);
            if (no == null) { if (ui.Button(new Rectangle(a.Right - ui.U(130), y + ui.U(1), ui.U(130), ui.U(22)), $"RAISE ({Campaign.MakeCountCost}C)")) note = C.RaiseTitle(v) ?? ""; }
            else ui.TextR(ui.Fit(no, ui.U(134)), a.Right, y + ui.U(7), Style.Dim, 1);
            y += ui.U(26);
        }
    }

    /// One noble power as a sleek action row: icon, title, clean description, and status.
    void Power(Rectangle a, ref int y, string icon, string label, string line, string? no, Func<string?> act)
    {
        var row = new Rectangle(a.X, y, a.Width, ui.U(36));
        if (ui.Button(row, "", no == null)) note = act() ?? "";
        ui.Icon(icon, row.X + ui.U(8), row.Y + ui.U(7), no == null ? Kit.Gilt : Style.Dim, 1);
        ui.Text(label, row.X + ui.U(20), row.Y + ui.U(6), no == null ? Style.Text : Style.Dim, 1);
        if (no != null) ui.TextR(ui.Fit(no, row.Width / 2), row.Right - ui.U(8), row.Y + ui.U(6), Style.Warn, 1);
        else ui.TextR("READY", row.Right - ui.U(8), row.Y + ui.U(6), Style.Ok, 1);
        ui.TextFit(line, row.X + ui.U(20), row.Y + ui.U(21), row.Width - ui.U(28), Style.Dim, 1);
        y += ui.U(40);
    }
}
