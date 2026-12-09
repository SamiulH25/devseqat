using Microsoft.Xna.Framework;

namespace Ironfield;

/// MapScreen: the realm screen's COURT tab (docs/pre-demo/NOBLE_HOUSES.md NH4/NH5, Campaign/Offices.cs, Campaign/Intrigue.cs):
/// sub-view 0 = the 2x3 council chamber of offices; sub-view 1 = court parties and your Spymaster's ledger of known secrets.
partial class MapScreen
{
    static readonly string[] OfficeIcons = { "coin", "scroll", "eye", "horse", "tower" };
    int courtSub; // 0 = Offices, 1 = Parties & Secrets
    (Rectangle Box, string Title, string[] Lines)? hoverCourt;

    void CourtTab(Rectangle a)
    {
        int f = C.Captain.Contract;
        if (C.Realm == null || f < 0) { ui.Text("YOU SERVE NO REALM.", a.X, a.Y, Style.Text); return; }
        hoverCourt = null;
        bool king = C.RulerOf(f) == C.Me;
        var realmHd = Style.Sides[Style.PaletteOf(f)];
        int secCount = C.KnownSecrets().Count();

        // ---- Header strip ----
        ui.Shield(new Rectangle(a.X, a.Y, ui.U(26), ui.U(32)), realmHd);
        ui.TextFit($"THE COURT OF THE {C.FactionNames[f].ToUpperInvariant()}", a.X + ui.U(34), a.Y + ui.U(1), a.Width - ui.U(420), Kit.Gilt, 2);
        string sub = courtSub == 1
            ? "Align with a party (+8 regard from its lords, -6 from rivals) or stand apart. Spend uncovered secrets for favours, votes, coin or scandal."
            : king ? "The chairs are yours to fill: click a lord's portrait to grant one. Passed-over seekers remember."
            : C.MyOffice is Office mine ? $"You sit as {C.OfficeWord(f, mine)}. The ruler grants each chair again every {Campaign.OfficeTerm} councils."
            : $"The ruler grants each chair at the council every {Campaign.OfficeTerm} councils. A {C.PeerWord(f, Peer.Count)} or higher may ask for one.";
        ui.TextFit(sub, a.X + ui.U(34), a.Y + ui.U(21), a.Width - ui.U(220), Style.Dim, 1);

        // Sub-view toggle on the top right (and Lay Down Office when on Offices).
        var subLabels = new[] { "OFFICES", secCount > 0 ? $"PARTIES & SECRETS ({secCount})" : "PARTIES & SECRETS" };
        int sw = ui.TW(subLabels[0], 1) + ui.TW(subLabels[1], 1) + ui.U(48);
        int tabRight = courtSub == 0 && C.MyOffice != null ? a.Right - ui.U(204) : a.Right - ui.U(4);
        if (ui.WordTabs(tabRight - sw, a.Y + ui.U(2), subLabels, courtSub) is int pick and >= 0) courtSub = pick;
        if (courtSub == 0 && C.MyOffice != null && ui.Button(new Rectangle(a.Right - ui.U(190), a.Y + ui.U(2), ui.U(190), ui.U(22)), "LAY DOWN YOUR OFFICE"))
            note = C.ResignOffice() ?? "";

        var body = new Rectangle(a.X, a.Y + ui.U(42), a.Width, a.Height - ui.U(42));
        if (courtSub == 0) CourtOfficesGrid(body, f, king, realmHd.Ui);
        else CourtPartiesAndSecrets(body, f, realmHd.Ui);

        if (hoverCourt is var (hb, ht, hl)) ui.Tooltip(hb.Center.X, hb.Y - ui.U(4), ht, hl);
    }

    void CourtOfficesGrid(Rectangle body, int f, bool king, Color realmCol)
    {
        int gap = ui.U(10);
        int cw = (body.Width - gap) / 2, ch = (body.Height - gap * 2) / 3;
        var chairs = new Office?[] { null, Office.Steward, Office.Chancellor, Office.Spymaster, Office.MasterOfHorse, Office.Warden };
        for (int i = 0; i < chairs.Length; i++)
        {
            var r = new Rectangle(body.X + (i % 2) * (cw + gap), body.Y + (i / 2) * (ch + gap), cw, ch);
            if (chairs[i] is Office o) OfficeChair(r, f, o, king, realmCol);
            else MarshalChair(r, f, realmCol);
        }
    }

    /// NH5: the realm's three court parties above, and your Spymaster's ledger of uncovered secrets below.
    void CourtPartiesAndSecrets(Rectangle body, int f, Color realmCol)
    {
        int gap = ui.U(10);
        int topH = (int)(body.Height * 0.44f);
        var parties = C.CourtPartiesOf(f);
        int pw = (body.Width - gap * 2) / 3;
        for (int i = 0; i < parties.Length; i++)
        {
            var p = parties[i];
            var r = new Rectangle(body.X + i * (pw + gap), body.Y, pw, topH);
            bool mine = C.Captain.CourtParty == p.Index;
            var pCol = i == 0 ? realmCol : i == 1 ? Style.Foe : Kit.Gilt;
            ChairFrame(r, mine, true, pCol);
            int x = r.X + ui.U(10), w = r.Width - ui.U(20), y = r.Y + ui.U(8);
            int lw = ui.TW(p.Leaning, 1) + ui.U(12);
            ui.TextFit(p.Name.ToUpperInvariant(), x, y, w - lw - ui.U(6), mine ? Kit.Gilt : Style.Text, 1);
            ui.Chip(r.Right - ui.U(10) - lw, y - ui.U(1), p.Leaning, pCol);
            y += ui.U(16);
            foreach (var l in ui.Wrap(p.Line, w, 1).Take(2)) { ui.Text(l, x, y, Style.Dim, 1); y += ui.U(11); }
            y += ui.U(4);
            var members = C.PartyMembers(f, p.Index);
            int men = members.Sum(m => m.PartyId >= 0 && C.PartyById(m.PartyId) is Party mp ? mp.Men : 0);
            ui.TextFit($"{members.Count} LORDS · {men} MEN", x, y, w, Style.Text * 0.9f, 1);
            y += ui.U(14);
            int fs = ui.U(34), maxShow = Math.Max(1, (w + ui.U(4)) / (fs + ui.U(4)));
            int show = members.Count > maxShow ? maxShow - 1 : members.Count;
            for (int k = 0; k < show; k++)
            {
                var m = members[k];
                var q = new Rectangle(x + k * (fs + ui.U(4)), y, fs, fs);
                ui.FaceHead(PortraitPainter.Of(C, m), q);
                ui.Frame(q, ui.Hover(q) ? Color.White : Color.White * 0.18f, ui.U(1));
                if (ui.Hover(q)) hoverCourt = (q, m.Name.ToUpperInvariant(), new[] { C.TitleOf(m).ToUpperInvariant(), $"{Regard(C.OpinionOfYou(m))} ({C.OpinionOfYou(m):+0;-0;0})", "CLICK TO SPEAK" });
                if (ui.Clicked(q)) { if (C.CannotTalk(m) is string cant) note = cant; else OpenTalk(m, PanelKind.Realm); }
            }
            if (members.Count > maxShow) ui.Text($"+{members.Count - show}", x + show * (fs + ui.U(4)) + ui.U(2), y + fs / 2 - ui.U(4), Style.Dim, 1);
            var btn = new Rectangle(x, r.Bottom - ui.U(28), w, ui.U(22));
            if (mine)
            {
                if (ui.Button(btn, "YOUR PARTY (STEP BACK)", true, "", true)) note = C.JoinCourtParty(-1) ?? "";
            }
            else if (ui.Button(btn, $"ALIGN WITH {p.Name.ToUpperInvariant()}")) note = C.JoinCourtParty(p.Index) ?? "";
        }

        // ---- Bottom half: Spymaster's Ledger (Known Secrets) ----
        var ledBox = new Rectangle(body.X, body.Y + topH + gap, body.Width, body.Height - topH - gap);
        var inner = Well(ledBox, "SPYMASTER'S LEDGER — UNCOVERED SECRETS", Kit.Gilt);
        var secrets = C.KnownSecrets().OrderBy(s => s.Spent ? 1 : 0).ThenByDescending(s => s.FoundDay).ToList();
        if (secrets.Count == 0)
        {
            ui.TextFit("NO SECRETS UNCOVERED YET.", inner.X, inner.Y + ui.U(8), inner.Width, Style.Text, 1);
            ui.TextFit("Hold the Spymaster's chair, send a companion to Listen at Court, or buy court whispers in a town's tavern.", inner.X, inner.Y + ui.U(24), inner.Width, Style.Dim, 1);
            return;
        }
        int rh = ui.U(50), sg = ui.U(6), sy = inner.Y;
        foreach (var sec in secrets)
        {
            if (sy + rh > inner.Bottom) break;
            var lord = C.CharacterById(sec.Lord);
            if (lord == null) continue;
            var row = new Rectangle(inner.X, sy, inner.Width, rh);
            bool severe = Campaign.SevereSecret(sec.Kind);
            ui.Rect(row, sec.Spent ? Color.White * 0.02f : Color.White * 0.045f);
            ui.Frame(row, sec.Spent ? Color.White * 0.06f : severe ? Style.Bad * 0.55f : Kit.Gilt * 0.45f, ui.U(1));
            int fs = rh - ui.U(8);
            var fq = new Rectangle(row.X + ui.U(4), row.Y + ui.U(4), fs, fs);
            ui.FaceHead(PortraitPainter.Of(C, lord), fq);
            int tx = fq.Right + ui.U(8);
            string kindWord = Campaign.SecretKindWord(sec.Kind);
            int kw = ui.Chip(tx, row.Y + ui.U(5), kindWord, severe ? Style.Bad : Style.Warn);
            ui.TextFit($"{lord.Name.ToUpperInvariant()} · {C.TitleOf(lord).ToUpperInvariant()}", tx + kw + ui.U(8), row.Y + ui.U(7), row.Width - ui.U(380) - kw, sec.Spent ? Style.Dim : Style.Text, 1);
            ui.TextFit(sec.Text, tx, row.Y + ui.U(26), row.Width - ui.U(340), sec.Spent ? Style.Dim * 0.7f : Style.Dim, 1);

            if (sec.Spent)
            {
                ui.TextR("LEVERAGE SPENT", row.Right - ui.U(10), row.Center.Y - ui.U(4), Style.Dim, 1);
            }
            else
            {
                int bx = row.Right - ui.U(8), by = row.Y + (row.Height - ui.U(22)) / 2;
                void ActBtn(string lbl, int w2, bool ok, string tip, Func<string?> fn)
                {
                    bx -= w2;
                    var b = new Rectangle(bx, by, w2, ui.U(22));
                    if (ui.Button(b, lbl, ok)) note = fn() ?? "";
                    if (ui.Hover(b)) note = tip;
                    bx -= ui.U(5);
                }
                ActBtn("EXPOSE", ui.U(68), true, "EXPOSE AT COURT: SCANDAL, STRIPS SEVERE OFFENDERS OF OFFICE, SPARKS A FEUD.", () => C.ExposeSecret(sec));
                var buyer = C.SecretBuyer(sec);
                int coin = severe ? 300 : 180;
                ActBtn($"TRADE {coin}C", ui.U(82), buyer != null, buyer != null ? $"SELL TO {buyer.Name.ToUpperInvariant()} FOR {coin} CROWNS AND +15 REGARD." : "NO RIVAL AT COURT TO BUY IT.", () => C.TradeSecret(sec));
                string? noVote = C.CannotBlackmailVote(sec);
                ActBtn("VOTE", ui.U(56), noVote == null, noVote ?? "BLACKMAIL FOR HIS NEXT COUNCIL VOTE (-12 REGARD).", () => C.BlackmailVote(sec));
                ActBtn("FAVOUR", ui.U(68), true, "BLACKMAIL FOR +1 FAVOUR OWED TO YOU (-14 REGARD).", () => C.BlackmailFavour(sec));
            }
            sy += rh + sg;
        }
    }

    void MarshalChair(Rectangle r, int f, Color realmCol)
    {
        var m = C.MarshalOf(f);
        bool yours = m == C.Me;
        ChairFrame(r, yours, m != null, realmCol);
        int x = r.X + ui.U(10), w = r.Width - ui.U(20), y = r.Y + ui.U(8);
        ui.Icon("sword", x, y + ui.U(2), yours ? Kit.Gilt : realmCol, 1);
        ui.Text("MARSHAL", x + ui.U(12), y, yours ? Kit.Gilt : Style.Text, 2);
        ui.Chip(r.Right - ui.U(90), y + ui.U(1), "COUNCIL VOTE", Style.Dim);
        y += ui.U(22);
        int fs = ui.U(48);
        var fq = new Rectangle(x, y, fs, fs);
        ChairPortrait(fq, m);
        int tx = fq.Right + ui.U(10), tw = r.Right - tx - ui.U(10);
        ui.TextFit(m == null ? "THE STAFF IS EMPTY" : yours ? "YOU" : m.Name.ToUpperInvariant(), tx, y + ui.U(2), tw, yours ? Kit.Gilt : m == null ? Style.Warn : Style.Text, 1);
        if (m != null)
        {
            ui.TextFit((yours ? C.MyStyle : C.TitleOf(m)).ToUpperInvariant(), tx, y + ui.U(16), tw, Style.Dim, 1);
            if (!yours) ui.Chip(tx, y + ui.U(31), Regard(C.OpinionOfYou(m)), OpinionColor(C.OpinionOfYou(m)));
        }
        y = fq.Bottom + ui.U(8);
        ui.Divider(x, y, w, Color.White * 0.1f); y += ui.U(6);
        foreach (var l in ui.Wrap("Leads the realm's hosts and names their war objective. Elected by the council.", w, 1).Take(2))
        { ui.Text(l, x, y, Style.Dim, 1); y += ui.U(12); }
    }

    void OfficeChair(Rectangle r, int f, Office o, bool king, Color realmCol)
    {
        var def = Campaign.Offices[(int)o];
        var who = C.HolderOf(f, o);
        bool yours = who == C.Me;
        ChairFrame(r, yours, who != null, realmCol);

        int x = r.X + ui.U(10), w = r.Width - ui.U(20), y = r.Y + ui.U(8);
        ui.Icon(OfficeIcons[(int)o], x, y + ui.U(2), yours ? Kit.Gilt : realmCol, 1);
        string title = C.OfficeWord(f, o).ToUpperInvariant();
        string badge = $"+{def.Stipend}C/WK";
        int bw = ui.TW(badge, 1) + ui.U(12);
        int ns = ui.FitScale(title, w - bw - ui.U(18));
        ui.TextFit(title, x + ui.U(12), y + (ns == 2 ? 0 : ui.U(2)), w - bw - ui.U(18), yours ? Kit.Gilt : Style.Text, ns);
        ui.Chip(r.Right - ui.U(10) - bw, y + ui.U(1), badge, Kit.Gilt * 0.85f);
        y += ui.U(22);

        int fs = ui.U(48);
        var fq = new Rectangle(x, y, fs, fs);
        ChairPortrait(fq, who);
        int tx = fq.Right + ui.U(10), tw = r.Right - tx - ui.U(10);
        ui.TextFit(who == null ? "VACANT CHAIR" : yours ? "YOU" : who.Name.ToUpperInvariant(), tx, y + ui.U(2), tw, yours ? Kit.Gilt : who == null ? Style.Warn : Style.Text, 1);
        if (who != null)
        {
            ui.TextFit((yours ? C.MyStyle : C.TitleOf(who)).ToUpperInvariant(), tx, y + ui.U(15), tw, Style.Dim, 1);
            if (!yours)
            {
                int cw2 = ui.Chip(tx, y + ui.U(30), Regard(C.OpinionOfYou(who)), OpinionColor(C.OpinionOfYou(who)));
                if (who.WantKnown && who.Want == "office" && tx + cw2 + ui.U(74) < r.Right - ui.U(8))
                    ui.Chip(tx + cw2 + ui.U(6), y + ui.U(30), "SEEKS COURT", Kit.Gilt);
            }
            else ui.Chip(tx, y + ui.U(30), "YOUR CHAIR", Kit.Gilt);
        }
        else ui.TextFit($"FAVOURS {def.Fits.ToUpperInvariant()} LORDS", tx, y + ui.U(16), tw, Style.Dim, 1);

        y = fq.Bottom + ui.U(7);
        ui.Divider(x, y, w, Color.White * 0.1f); y += ui.U(5);
        ui.TextFit($"REALM: {Casing.Sentence(def.Perk + ".")}", x, y, w, Style.Text * 0.9f, 1); y += ui.U(12);
        ui.TextFit($"HOLDER: {Casing.Sentence(def.Yours + ".")}", x, y, w, Kit.Gilt * 0.9f, 1);

        // ---- Action footer ----
        int fy = r.Bottom - ui.U(28);
        if (king)
        {
            var cands = C.S.Characters.Where(c => C.CannotGrantOffice(o, c) == null)
                .OrderByDescending(c => c.Want == "office").ThenByDescending(c => c.Traits.Contains(def.Fits)).ThenByDescending(c => C.OpinionOfYou(c)).Take(4).ToList();
            ui.Text(cands.Count == 0 ? "NO ELIGIBLE LORDS" : "GRANT TO:", x, fy + ui.U(8), Style.Dim, 1);
            int cfs = ui.U(24), cx = r.Right - ui.U(10);
            for (int i = cands.Count - 1; i >= 0; i--)
            {
                var c = cands[i];
                cx -= cfs;
                var q = new Rectangle(cx, fy, cfs, cfs);
                ui.FaceHead(PortraitPainter.Of(C, c), q);
                bool wants = c.Want == "office" && c.WantKnown;
                bool fits = c.Traits.Contains(def.Fits);
                ui.Frame(q, wants ? Kit.Gilt : fits ? Style.Ok : Color.White * 0.25f, ui.U(1));
                if (ui.Hover(q))
                {
                    var lines = new List<string> { $"{C.TitleOf(c).ToUpperInvariant()} · {Regard(C.OpinionOfYou(c))}" };
                    if (fits) lines.Add($"FITS OFFICE ({def.Fits.ToUpperInvariant()})");
                    if (wants) lines.Add("WANTS A PLACE AT COURT");
                    lines.Add("CLICK TO GRANT");
                    hoverCourt = (q, c.Name.ToUpperInvariant(), lines.ToArray());
                    note = $"GRANT {title} TO {c.Name.ToUpperInvariant()}";
                }
                if (ui.Clicked(q)) note = C.GrantOffice(o, c) ?? $"{c.Name.ToUpperInvariant()} IS YOUR {title}";
                cx -= ui.U(5);
            }
        }
        else if (!yours && C.MyOffice == null)
        {
            string? no = C.CannotSeekOffice(o);
            if (no == Campaign.AskedOffice)
            {
                string tag = "ASKED · NEXT COUNCIL";
                ui.Chip(r.Right - ui.U(10) - ui.TW(tag, 1) - ui.U(10), fy + ui.U(5), tag, Kit.Gilt);
            }
            else if (no != null) ui.TextFit(no, x, fy + ui.U(8), w, Style.Dim, 1);
            else if (ui.Button(new Rectangle(r.Right - ui.U(160), fy + ui.U(2), ui.U(150), ui.U(22)), "ASK FOR OFFICE"))
                note = C.SeekOffice(o) ?? "YOU WILL STAND FOR IT AT THE NEXT COUNCIL";
        }
    }

    void ChairFrame(Rectangle r, bool yours, bool filled, Color realmCol)
    {
        ui.Rect(r, yours ? Kit.Gilt * 0.13f : Color.Black * 0.24f);
        ui.Frame(r, yours ? Kit.Gilt * 0.85f : !filled ? Style.Warn * 0.45f : Color.White * 0.09f, ui.U(1));
        ui.Rect(new Rectangle(r.X, r.Y, r.Width, ui.U(3)), yours ? Kit.Gilt : !filled ? Style.Warn * 0.6f : realmCol * 0.65f);
    }

    void ChairPortrait(Rectangle q, Character? who)
    {
        if (who == null) { ui.Rect(q, Color.Black * 0.35f); ui.Frame(q, Style.Dim * 0.4f, ui.U(1)); ui.Icon("helm", q.Center.X - ui.U(7), q.Center.Y - ui.U(7), Style.Dim * 0.45f, 2); return; }
        ui.FaceHead(PortraitPainter.Of(C, who), q);
        bool hover = who != C.Me && ui.Hover(q);
        ui.Frame(q, who == C.Me ? Kit.Gilt : hover ? Color.White : Color.White * 0.2f, ui.U(who == C.Me || hover ? 2 : 1));
        if (hover) note = $"CLICK TO SPEAK WITH {who.Name.ToUpperInvariant()}";
        if (who != C.Me && ui.Clicked(q))
        {
            if (C.CannotTalk(who) is string cant) note = cant;
            else OpenTalk(who, PanelKind.Realm);
        }
    }
}
