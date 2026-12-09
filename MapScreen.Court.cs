using Microsoft.Xna.Framework;

namespace Ironfield;

/// MapScreen: the realm screen's COURT tab (docs/pre-demo/NOBLE_HOUSES.md NH4, Campaign/Offices.cs): a chair an office, the face of
/// the man in it, what it gives the realm and what it would give you; seek one, or as king grant it with a click on a lord's face.
partial class MapScreen
{
    void CourtTab(Rectangle a)
    {
        int f = C.Captain.Contract;
        if (C.Realm == null || f < 0) { ui.Text("YOU SERVE NO REALM.", a.X, a.Y, Style.Text); return; }
        bool king = C.RulerOf(f) == C.Me;
        ui.TextFit($"THE COURT OF THE {C.FactionNames[f].ToUpperInvariant()}", a.X, a.Y, a.Width, Kit.Gilt, 2);
        string sub = king ? "THE CHAIRS ARE YOURS TO FILL: CLICK A LORD'S FACE TO GRANT ONE. THOSE WHO WANTED IT AND DID NOT GET IT REMEMBER."
            : C.MyOffice is Office mine ? $"YOU SIT AS {C.OfficeWord(f, mine).ToUpperInvariant()}. THE RULER GRANTS EACH CHAIR AGAIN EVERY {Campaign.OfficeTerm} COUNCILS."
            : $"THE RULER GRANTS EACH CHAIR AT THE COUNCIL, AGAIN EVERY {Campaign.OfficeTerm} COUNCILS. A {C.PeerWord(f, Peer.Count).ToUpperInvariant()} OR HIGHER MAY ASK FOR ONE.";
        ui.TextFit(sub, a.X, a.Y + ui.U(22), a.Width, Style.Dim, 1);
        int top = a.Y + ui.U(40), gap = ui.U(6);
        // The marshal's staff first, as it is: the council votes it (Career.cs).
        var rows = Enum.GetValues<Office>();
        int h = (a.Bottom - top - ui.U(30) - gap * rows.Length) / (rows.Length + 1);
        MarshalChair(new Rectangle(a.X, top, a.Width, h), f);
        int y = top + h + gap;
        foreach (var o in rows) { OfficeChair(new Rectangle(a.X, y, a.Width, h), f, o, king); y += h + gap; }
        if (C.MyOffice != null && ui.Button(new Rectangle(a.Right - ui.U(200), a.Bottom - ui.U(24), ui.U(200), ui.U(22)), "LAY DOWN YOUR OFFICE")) note = C.ResignOffice() ?? "";
    }

    void MarshalChair(Rectangle r, int f)
    {
        ui.Rect(r, Color.White * 0.04f);
        var m = C.MarshalOf(f);
        ChairFace(r, m);
        int x = r.X + r.Height + ui.U(10);
        ui.Text("MARSHAL", x, r.Y + ui.U(6), Style.Text, 2);
        ui.TextFit(m == null ? "THE STAFF IS EMPTY" : m == C.Me ? "YOU" : m.Name.ToUpperInvariant(), x + ui.U(340), r.Y + ui.U(8), ui.U(400), m == C.Me ? Kit.Gilt : Style.Text, 1);
        ui.TextFit("LEADS THE REALM'S HOSTS AND NAMES THEIR OBJECTIVE. THE COUNCIL VOTES IT.", x, r.Y + ui.U(26), r.Right - x - ui.U(10), Style.Dim, 1);
    }

    /// One chair: the holder's face, the office in this people's words, its perk, and your hand on it.
    void OfficeChair(Rectangle r, int f, Office o, bool king)
    {
        var def = Campaign.Offices[(int)o];
        var who = C.HolderOf(f, o);
        bool yours = who == C.Me;
        ui.Rect(r, yours ? Style.Accent * 0.18f : Color.White * 0.04f);
        ChairFace(r, who);
        int x = r.X + r.Height + ui.U(10), right = r.Right - ui.U(8), nameW = ui.U(330);
        ui.TextFit(C.OfficeWord(f, o).ToUpperInvariant(), x, r.Y + ui.U(6), nameW, yours ? Kit.Gilt : Style.Text, 2);
        ui.TextFit(who == null ? "EMPTY" : yours ? "YOU" : who.Name.ToUpperInvariant(), x + nameW + ui.U(10), r.Y + ui.U(8), right - ui.U(170) - x - nameW, yours ? Kit.Gilt : who == null ? Style.Warn : Style.Text, 1);
        ui.TextFit($"THE REALM: {def.Perk}. YOU: {def.Yours}.", x, r.Y + ui.U(26), r.Right - x - ui.U(10), Style.Dim, 1);
        if (who != null && !yours) ui.TextFit($"THINKS {OpinionWord(C.OpinionOfYou(who))} OF YOU" + (who.WantKnown && who.Want == "office" ? ". WANTS A PLACE AT COURT." : "."), x, r.Y + ui.U(40), r.Right - x - ui.U(10), Style.Dim, 1);
        if (king)
        {
            // Up to four lords who could take it, those who want a place at court first: a click grants it.
            var cands = C.S.Characters.Where(c => C.CannotGrantOffice(o, c) == null).OrderByDescending(c => c.Want == "office").ThenByDescending(c => C.OpinionOfYou(c)).Take(4).ToList();
            int fs = r.Height - ui.U(16);
            for (int i = 0; i < cands.Count; i++)
            {
                var c = cands[i];
                var q = new Rectangle(right - (i + 1) * (fs + ui.U(6)), r.Y + ui.U(8), fs, fs);
                ui.FaceHead(PortraitPainter.Of(C, c), q);
                if (c.Want == "office" && c.WantKnown) ui.Frame(q, Kit.Gilt, ui.U(1));
                if (ui.Hover(q)) note = $"GRANT {C.OfficeWord(f, o).ToUpperInvariant()} TO {c.Name.ToUpperInvariant()}" + (c.Want == "office" && c.WantKnown ? ": HE WANTS A PLACE AT COURT" : "");
                if (ui.Clicked(q)) note = C.GrantOffice(o, c) ?? $"{c.Name.ToUpperInvariant()} IS YOUR {C.OfficeWord(f, o).ToUpperInvariant()}";
            }
        }
        else if (!yours && C.MyOffice == null)
        {
            // Your hand on it: ask, asked, or why not (a count's chair), never a greyed button.
            string? no = C.CannotSeekOffice(o);
            if (no == Campaign.AskedOffice) ui.TextR("ASKED FOR", right, r.Y + ui.U(10), Kit.Gilt, 1);
            else if (no != null) ui.TextR(ui.Fit(no, ui.U(240)), right, r.Y + ui.U(10), Style.Dim, 1);
            else if (ui.Button(new Rectangle(right - ui.U(150), r.Y + ui.U(6), ui.U(150), ui.U(20)), "ASK FOR IT")) note = C.SeekOffice(o) ?? "YOU WILL STAND FOR IT AT THE NEXT COUNCIL";
        }
    }

    void ChairFace(Rectangle r, Character? who)
    {
        var q = new Rectangle(r.X + ui.U(6), r.Y + ui.U(4), r.Height - ui.U(8), r.Height - ui.U(8));
        if (who == null) { ui.Rect(q, Color.Black * 0.3f); ui.Frame(q, Style.Dim * 0.5f, ui.U(1)); return; }
        ui.FaceHead(PortraitPainter.Of(C, who), q);
        if (who == C.Me) ui.Frame(q, Kit.Gilt, ui.U(2));
    }
}
