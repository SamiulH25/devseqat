using Microsoft.Xna.Framework;

namespace Ironfield;

/// MapScreen: the realm screen's PEERAGE tab (docs/PEERAGE.md): the realm as a pyramid of faces, crown at the top, and beside it
/// your title, the next one, and what yours lets you do.
partial class MapScreen
{
    void PeerageTab(Rectangle a)
    {
        int f = C.Captain.Contract;
        if (C.Realm == null) { ui.Text("YOU SERVE NO REALM.", a.X, a.Y, Style.Text); return; }
        int rw = ui.U(400);
        Pyramid(new Rectangle(a.X, a.Y, a.Width - rw - ui.U(20), a.Height), f);
        TitlePowers(new Rectangle(a.Right - rw, a.Y, rw, a.Height));
    }

    /// Five steps, the crown first: each lord's face on the step of his title, you among them.
    void Pyramid(Rectangle a, int f)
    {
        var folk = C.S.Characters.Where(c => c.Kind == "lord" && !c.Dead && c.Faction == f && c.PartyId >= 0).ToList();
        if (C.MyPeer != Peer.None) folk.Add(C.Me);
        int step = a.Height / 5, i = 0;
        for (var p = Peer.Crown; p >= Peer.Knight; p--, i++)
        {
            var box = new Rectangle(a.X, a.Y + i * step, a.Width, step - ui.U(6));
            bool mine = C.MyPeer == p;
            ui.Rect(box, mine ? Style.Accent * 0.18f : Color.White * 0.04f);
            var here = folk.Where(c => C.PeerOf(c) == p).OrderBy(c => c == C.Me ? 0 : 1).ThenBy(c => c.Id).ToList();
            ui.Text(C.PeerWord(f, p, p == Peer.Crown && here.Count > 0 && (here[0] == C.Me ? C.Captain.Female : here[0].Female)).ToUpperInvariant(), box.X + ui.U(10), box.Y + ui.U(8), mine ? Style.Accent : Style.Text, 2);
            if (p == Peer.Knight && C.GrantsStations(f)) // the landless honours that wait below a seat (Stations.cs)
                ui.Text($"WITHOUT LAND: {C.StationWord(f, Landless.Banneret).ToUpperInvariant()}, {C.StationWord(f, Landless.Baronet).ToUpperInvariant()}", box.X + ui.U(10), box.Y + ui.U(22), Style.Dim, 1);
            int fs = ui.U(48), x = box.X + ui.U(10), y = box.Bottom - fs - ui.U(8);
            int room = (box.Width - ui.U(20)) / (fs + ui.U(6));
            ui.TextR(here.Count == 0 ? "NONE" : $"{here.Count}", box.Right - ui.U(10), box.Y + ui.U(10), Style.Dim, 1);
            foreach (var c in here.Take(here.Count > room ? room - 1 : room))
            {
                var q = new Rectangle(x, y, fs, fs);
                ui.FaceHead(PortraitPainter.Of(C, c), q);
                if (c == C.Me) ui.Frame(q, Kit.Gilt, ui.U(2));
                if (ui.Hover(q))
                    note = c == C.Me ? $"YOU, {C.MyStyle.ToUpperInvariant()}" : $"{c.Name.ToUpperInvariant()}, {C.StyleOf(c).ToUpperInvariant()}. {C.SeatsHeld(c)} SEATS. THINKS {OpinionWord(C.OpinionOfYou(c))} OF YOU";
                if (c != C.Me && ui.Clicked(q))
                {
                    if (C.CannotTalk(c) is string cant) note = cant;
                    else { OpenTalk(c, PanelKind.Realm); return; }
                }
                x += fs + ui.U(6);
            }
            if (here.Count > room) ui.Text($"+{here.Count - room + 1}", x + ui.U(4), y + fs / 2 - ui.U(4), Style.Dim, 1);
        }
    }

    void TitlePowers(Rectangle a)
    {
        int y = a.Y;
        ui.TextFit(C.MyPeer == Peer.None ? "YOU HAVE NO TITLE" : $"YOUR TITLE: {C.MyStyle.ToUpperInvariant()}", a.X, y, a.Width, Kit.Gilt, 2);
        y += ui.U(24);
        if (C.NextPatent is PatentDef next)
        {
            string name = C.PeerWord(C.Captain.Contract, next.Title, C.Captain.Female).ToUpperInvariant();
            string? no = C.CannotSeekTitle();
            foreach (var l in ui.Wrap($"{name}: {next.Opens}", a.Width, 1)) { ui.Text(l, a.X, y, Style.Dim, 1); y += ui.U(12); }
            if (ui.Button(new Rectangle(a.X, y + ui.U(2), a.Width, ui.U(28)), $"ASK TO BE MADE {name}", no == null, $"{next.Fee} CROWNS")) note = C.SeekTitle() ?? "";
            y += ui.U(34);
            if (no != null) foreach (var l in ui.Wrap(no, a.Width, 1)) { ui.Text(l, a.X, y, Style.Warn, 1); y += ui.U(12); }
        }
        else if (C.MyPeer != Peer.None) { ui.Text(C.CannotSeekTitle() ?? "", a.X, y, Style.Dim, 1); y += ui.U(14); }
        // A landless honour on the way: banneret, then baronet (Stations.cs); a baron with a seat has outgrown them.
        if (C.NextStation is StationDef st)
        {
            y += ui.U(4);
            string word = C.StationWord(C.Captain.Contract, st.Rank, C.Captain.Female).ToUpperInvariant();
            string? noLand = C.CannotSeekStation();
            foreach (var l in ui.Wrap($"WITHOUT LAND, {word}: {st.Opens}", a.Width, 1)) { ui.Text(l, a.X, y, Style.Dim, 1); y += ui.U(12); }
            if (ui.Button(new Rectangle(a.X, y + ui.U(2), a.Width, ui.U(28)), $"ASK TO BE MADE {word}", noLand == null, $"{st.Fee} CROWNS")) note = C.SeekStation() ?? "";
            y += ui.U(34);
            if (noLand != null) foreach (var l in ui.Wrap(noLand, a.Width, 1)) { ui.Text(l, a.X, y, Style.Warn, 1); y += ui.U(12); }
        }
        y += ui.U(8);
        ui.Text("YOUR POWERS", a.X, y, Kit.Gilt, 1);
        y += ui.U(14);
        Power(a, ref y, "CALL THE LEVY", "YOUR VILLAGES SEND MEN, UNPAID. THEIR SEATS GROW RESTLESS.", C.CannotLevy(), C.CallLevy);
        Power(a, ref y, "HOLD COURT", "AT A SEAT YOU HOLD: UNREST -25, PROSPERITY +5.", C.CannotHoldCourt(), C.HoldCourt);
        Power(a, ref y, "CALL BANNERS", "THE NEAREST LORDS BENEATH YOU RIDE TO YOUR PROVINCE.", C.CannotCallBanners(), C.CallBanners);
        y += ui.U(6);
        var vassals = C.Vassals.Select(C.CharacterOf).OfType<Character>().Take(5).ToList();
        if (vassals.Count > 0) { ui.Text("YOUR VASSALS", a.X, y, Kit.Gilt, 1); y += ui.U(14); }
        foreach (var v in vassals)
        {
            if (y + ui.U(24) > a.Bottom) break;
            string? no = C.CannotRaise(v);
            ui.TextFit($"{v.Name.ToUpperInvariant()}, {C.StyleOf(v).ToUpperInvariant()}", a.X, y + ui.U(7), ui.U(220), Style.Text, 1);
            if (no == null) { if (ui.Button(new Rectangle(a.Right - ui.U(170), y, ui.U(170), ui.U(22)), $"RAISE ({Campaign.MakeCountCost})")) note = C.RaiseTitle(v) ?? ""; }
            else ui.TextR(ui.Fit(no, ui.U(174)), a.Right, y + ui.U(7), Style.Dim, 1);
            y += ui.U(25);
        }
        HouseBlock(a, ref y);
    }

    /// Your house: wife or husband, children, and who is heir (NH8, YourHouse.cs); a button names the heir.
    void HouseBlock(Rectangle a, ref int y)
    {
        var kids = C.Me.Children.Select(C.CharacterById).OfType<Character>().Where(k => !k.Dead).ToList();
        var mate = C.CharacterById(C.Me.Spouse);
        if (C.MyHouse == null && mate == null && kids.Count == 0) return;
        y += ui.U(6);
        ui.TextFit((C.MyHouse?.Name ?? "YOUR HOUSE").ToUpperInvariant() + (mate is { Dead: false } ? $", WED TO {mate.Name.ToUpperInvariant()}" : ""), a.X, y, a.Width, Kit.Gilt, 1);
        y += ui.U(14);
        var heir = C.HeirApparent();
        if (kids.Count == 0) { ui.Text("NO CHILDREN YET.", a.X, y, Style.Dim, 1); y += ui.U(14); return; }
        foreach (var k in kids.OrderByDescending(k => k.Age))
        {
            if (y + ui.U(22) > a.Bottom) break;
            bool isHeir = heir == k;
            ui.TextFit($"{k.Name.ToUpperInvariant()}, {k.Age}{(k.Age < Campaign.ComeOfAge ? ", A CHILD" : "")}", a.X, y + ui.U(6), ui.U(230), isHeir ? Kit.Gilt : Style.Text, 1);
            if (isHeir) ui.TextR("HEIR", a.Right, y + ui.U(6), Kit.Gilt, 1);
            else if (ui.Button(new Rectangle(a.Right - ui.U(110), y, ui.U(110), ui.U(20)), "NAME HEIR")) note = C.NameHeir(k) ?? "";
            y += ui.U(23);
        }
    }

    /// One power as a pictured line: its name, what it does, and why not now.
    void Power(Rectangle a, ref int y, string label, string line, string? no, Func<string?> act)
    {
        var row = new Rectangle(a.X, y, a.Width, ui.U(40));
        if (ui.Button(row, "", no == null)) note = act() ?? "";
        ui.Text(label, row.X + ui.U(10), row.Y + ui.U(8), no == null ? Style.Text : Style.Dim, 1);
        if (no != null) ui.TextR(no, row.Right - ui.U(10), row.Y + ui.U(8), Style.Warn, 1);
        ui.TextFit(line, row.X + ui.U(10), row.Y + ui.U(24), row.Width - ui.U(20), Style.Dim, 1);
        y += ui.U(45);
    }
}
