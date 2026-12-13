using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Ironfield;

/// MapScreen: the event book (docs/pre-demo/EVENTS.md EV3). A parchment scroll unrolls over the dimmed map: a painted vignette
/// with the faces of the cast, the title, the prose in ink, and the choices as inked lines with their cost and, for a check,
/// what it tests and its odds. Choosing turns the page to the outcome: what happened, what changed, CONTINUE.
partial class MapScreen
{
    static readonly Color InkRed = new(138, 34, 24), InkGreen = new(28, 86, 36), InkFade = new(82, 62, 42);
    string bookKey = "";
    float bookAt;

    /// How far the scroll is open: it unrolls afresh for each new page.
    float BookOpen(string key)
    {
        if (key != bookKey) { bookKey = key; bookAt = Ui.Now; }
        return Ui.Instant ? 1 : Ease.Out(Math.Clamp((Ui.Now - bookAt) / 0.45f, 0, 1));
    }

    int BookWidth() => Math.Min(ui.U(580), ui.W - ui.U(40));
    /// The picture keeps its painting's shape across the page.
    int BookPicH() => Math.Min((BookWidth() - ui.U(48)) * EventArt.H / EventArt.W, ui.H * 2 / 7);
    int ProseH => ui.U(23);

    /// The faces of the cast, framed in the picture's corners: the man (or the lord) at the left, the other (or a companion) at the right.
    void EventFaces(Rectangle pic, PendingEvent pe)
    {
        int fs = Math.Min(pic.Height - ui.U(16), ui.U(84));
        Soldier? sa = C.LivingMan(pe.Soldier), sb = C.LivingMan(pe.Other);
        Character? cl = C.CharacterById(pe.Lord), ck = C.CharacterById(pe.Companion);
        var voice = C.Speaker(Campaign.EventOf(pe.Id)?.Speaker ?? "");
        if (voice != null) cl = voice;
        Face? left = sa != null ? PortraitPainter.Of(sa, C.Player.Companies.FirstOrDefault(z => z.Roll.Contains(sa))) : cl != null ? PortraitPainter.Of(C, cl) : null;
        Face? right = sb != null ? PortraitPainter.Of(sb, C.Player.Companies.FirstOrDefault(z => z.Roll.Contains(sb))) : ck != null ? PortraitPainter.Of(C, ck) : null;
        string leftName = sa != null ? sa.Name : cl != null ? cl.Name : "";
        string rightName = sb != null ? sb.Name : ck != null ? ck.Name : "";
        bool both = left != null && right != null;
        foreach (var (face, name, atLeft) in new[] { (left, leftName, true), (right, rightName, false) })
        {
            if (face == null) continue;
            var fb = new Rectangle(atLeft ? pic.X + ui.U(8) : pic.Right - ui.U(8) - fs, pic.Y + ui.U(8), fs, fs);
            ui.Rect(new Rectangle(fb.X - ui.U(2), fb.Y - ui.U(2), fb.Width + ui.U(4), fb.Height + ui.U(4)), Kit.GiltDark);
            ui.FaceHead(face, fb);
            if ((both || voice != null) && name != "")
            {
                string shortName = name.Split(' ')[0].ToUpperInvariant();
                var tag = new Rectangle(fb.X, fb.Bottom - ui.U(11), fb.Width, ui.U(11));
                ui.Rect(tag, Color.Black * 0.72f);
                ui.TextC(Kit.Fit(ui, shortName, fb.Width - ui.U(4), 1), tag.Center.X, tag.Y + ui.U(2), Style.Text, 1);
            }
        }
    }

    /// One choice laid out for the page: its words, the check line, the hint, why it is barred.
    sealed record ChoiceLines(int Index, ChoiceDef Choice, List<string> Label, string Cost, string Check, float Odds, List<string> Hint, string Why)
    {
        public int Height(int lh, int small) => Label.Count * lh + (Check != "" && Why == "" ? small + 4 : 0) + Hint.Count * small + (Why != "" ? small + 2 : 0) + 6;
    }

    ChoiceLines LayChoice(int i, ChoiceDef ch, PendingEvent pe, int cw)
    {
        string why = C.ChoiceBlocked(ch, pe);
        string cost = string.Join("  ", ch.Cost.Select(fx => C.CostLine(fx, pe).Text));
        int labelW = cw - ui.U(26) - (cost != "" && why == "" ? ui.TW(cost, 1) + ui.U(12) : 0);
        string check = "";
        float odds = -1;
        if (ch.Check is CheckDef k) { odds = C.Odds(k, pe); check = C.CheckText(k, pe); }
        var hint = ch.Hint != "" && why == "" ? Prose(C.Fill(ch.Hint, pe), cw - ui.U(18), 1) : new List<string>();
        return new(i, ch, Prose(C.Fill(ch.Label, pe), labelW, 2), cost, check, odds, hint, why);
    }

    void EventPanel()
    {
        if (C.EventOutcome is EventResult res) { OutcomePage(res); return; }
        if (C.S.Event is not PendingEvent pe || Campaign.EventOf(pe.Id) is not EventDef e) { panel = PanelKind.None; return; }
        int w = BookWidth(), cw = w - ui.U(48), lh = ProseH, small = ui.U(13), picH = BookPicH();
        var prose = Prose(C.Opening(e, pe), cw, 2);
        string who = C.SpeakerName(e, pe).ToUpperInvariant();
        var rows = C.OfferedChoices(pe).Select(x => LayChoice(x.Index, x.Choice, pe, cw)).ToList();
        var siteAct = pe.Site >= 0 ? C.SiteById(pe.Site) : null;
        bool hasSitePlay = siteAct != null && C.SiteReady(siteAct) && siteAct.Kind is "shrine" or "stones" or "ruin" or "battlefield";
        int h = ui.U(28) + picH + ui.U(30) + prose.Count * lh + ui.U(14) + (who != "" ? ui.U(14) : 0) + rows.Sum(c => c.Height(lh, small) + ui.U(10)) + ui.U(hasSitePlay ? 62 : 26);
        h = Math.Min(h, ui.H - ui.U(12));
        ui.Dim(0.55f);
        var r = new Rectangle((ui.W - w) / 2, (ui.H - h) / 2, w, h);
        int shown = ui.Scroll(r, BookOpen($"{pe.Id}:{pe.Soldier}:{pe.Lord}:{pe.Settlement}"));
        int x = r.X + ui.U(24), y = r.Y + ui.U(26);
        y = PageHead(r, x, y, cw, picH, shown, e.Id, C.Fill(e.Title, pe), pe);
        if (who != "") { if (y + ui.U(12) <= shown) ui.Ink(who, x, y, InkRed, 1); y += ui.U(14); }
        foreach (var line in prose) { if (y + lh <= shown) ui.InkProse(line, x, y, Kit.InkDeep, 2); y += lh; }
        y += ui.U(6);
        if (y + ui.U(4) <= shown) ui.Rect(new Rectangle(x, y, cw, ui.U(1)), Kit.Ink * 0.35f);
        y += ui.U(8);
        for (int n = 0; n < rows.Count; n++)
        {
            var c = rows[n];
            int ch = c.Height(lh, small);
            if (y + ch <= shown && ChoiceRow(c, n, x, y, cw, lh, small))
            {
                note = C.Choose(c.Index) ?? "";
                if (note == "") AudioEngine.Current?.Play(Cue.ScrollUnroll, 0.6f);
            }
            y += ch + ui.U(8);
        }
        for (int n = 0; n < rows.Count && n < 9; n++)
            if (Pressed(Keys.D1 + n) && rows[n].Why == "")
            {
                note = C.Choose(rows[n].Index) ?? "";
                if (note == "") AudioEngine.Current?.Play(Cue.ScrollUnroll, 0.6f);
                break;
            }
        if (hasSitePlay && siteAct != null && y + ui.U(30) <= shown)
        {
            bool vigil = siteAct.Kind is "shrine" or "stones";
            string btnText = vigil ? "KEEP THE NIGHT VIGIL (PLAYABLE SURVIVAL)" : "DELVE WITH A PICKED BAND (PLAYABLE SKIRMISH)";
            if (ui.Button(new Rectangle(x, y, cw, ui.U(28)), btnText, true, "FIGHT", true))
            {
                C.S.Event = null;
                C.ActiveSiteActivity = siteAct;
                C.SiteActivityKind = vigil ? "vigil" : "delve";
                panel = PanelKind.SiteActivity;
                return;
            }
        }
        if (note != "" && r.Bottom - ui.U(22) <= shown) ui.Ink(note, r.Center.X, r.Bottom - ui.U(24), InkRed, 1, cx: true);
    }

    /// The head of a page: the vignette with the cast's faces, the title, a rule. Returns where the prose starts.
    int PageHead(Rectangle r, int x, int y, int cw, int picH, int shown, string id, string title, PendingEvent pe)
    {
        var pic = new Rectangle(x, y, cw, picH);
        if (pic.Bottom <= shown)
        {
            ui.Rect(new Rectangle(pic.X - ui.U(2), pic.Y - ui.U(2), pic.Width + ui.U(4), pic.Height + ui.U(4)), Kit.InkDeep);
            ui.Clip(pic, () => EventScene(pic, id));
            EventFaces(pic, pe);
        }
        y = pic.Bottom + ui.U(10);
        title = title.ToUpperInvariant();
        int ts = ui.TW(title, 2) <= cw - ui.U(16) ? 2 : 1;
        if (y + ui.U(16) <= shown) ui.Ink(title, r.Center.X, y, Kit.InkDeep, ts, cx: true);
        return y + ui.U(ts == 2 ? 24 : 16);
    }

    /// One choice on the page: numeral, words, cost at the right; under it what it tests and its odds, the hint, or why it
    /// is barred (struck through). True on a click.
    bool ChoiceRow(ChoiceLines c, int n, int x, int y, int cw, int lh, int small)
    {
        bool able = c.Why == "";
        var hit = new Rectangle(x - ui.U(6), y - ui.U(3), cw + ui.U(12), c.Height(lh, small) + ui.U(4));
        bool hover = able && ui.Hover(hit);
        ui.Rect(hit, Kit.Ink * (hover ? 0.28f : able ? 0.14f : 0.04f));
        ui.Frame(hit, hover ? InkRed : Kit.Ink * (able ? 0.62f : 0.2f), ui.U(1));
        if (hover) ui.Rect(new Rectangle(hit.X, hit.Y, ui.U(3), hit.Height), InkRed * 0.85f);
        var ink = able ? Kit.InkDeep : InkFade;
        var cap = new Rectangle(x - ui.U(1), y + ui.U(1), ui.U(14), ui.U(12));
        ui.Rect(cap, able ? (hover ? InkRed : Kit.InkDeep * 0.82f) : Kit.Ink * 0.22f);
        ui.TextC($"{n + 1}", cap.Center.X, cap.Y + ui.U(2), able ? Kit.Parchment : InkFade, 1);
        int lx = x + ui.U(20), ly = y + ui.U(2);
        foreach (var line in c.Label) { ui.InkProse(line, lx, ly, ink, 2); ly += lh; }
        if (c.Cost != "" && able) ui.Ink(c.Cost, x + cw - ui.TW(c.Cost, 1), y + ui.U(2), InkRed, 1);
        if (!able) { ui.Ink(c.Why.ToUpperInvariant(), lx, ly + ui.U(1), InkRed, 1); return false; }
        if (c.Check != "")
        {
            ly += ui.U(2);
            string tests = $"TESTS {c.Check}";
            ui.Ink(tests, lx, ly, Kit.Ink, 1);
            int bx = lx + ui.TW(tests, 1) + ui.U(10), bw = ui.U(54), bh = ui.U(6);
            var bar = new Rectangle(bx, ly + ui.U(1), bw, bh);
            ui.Rect(bar, Kit.Ink * 0.22f);
            int fillW = Math.Max(ui.U(3), (int)(bw * c.Odds));
            ui.Rect(new Rectangle(bar.X, bar.Y, Math.Min(bw, fillW), bh), c.Odds >= 0.5f ? InkGreen : InkRed);
            ui.Frame(bar, Kit.Ink * 0.5f, ui.U(1));
            ui.Ink(Campaign.OddsWord(c.Odds), bx + bw + ui.U(8), ly, c.Odds >= 0.5f ? InkGreen : InkRed, 1);
            ly += small + ui.U(2);
        }
        foreach (var line in c.Hint) { ui.InkProse(line, lx, ly, InkFade); ly += small; }
        if (hover) Ui.Hovered(hit);
        bool click = ui.Clicked(hit);
        if (click) Ui.OnClick?.Invoke();
        return click;
    }

    /// The page after a choice: what came of it, what changed as pictured lines, and CONTINUE.
    void OutcomePage(EventResult res)
    {
        var pe = res.Event;
        int w = BookWidth(), cw = w - ui.U(48), lh = ProseH, picH = BookPicH();
        var prose = Prose(res.Text, cw, 2);
        var said = res.Say != "" ? Prose($"\"{res.Say}\"", cw, 2) : new List<string>();
        var chose = res.Say != "" ? new List<string>() : Prose(res.Choice, cw - ui.U(18), 1);
        string who = res.Who.ToUpperInvariant();
        var lines = res.Lines.Where(l => l.Text != "").ToList();
        int cols = lines.Count > 4 ? 2 : 1, lineRows = (lines.Count + cols - 1) / cols;
        int h = ui.U(28) + picH + ui.U(30) + chose.Count * ui.U(11) + ui.U(6) + (res.Odds >= 0 ? ui.U(20) : 0) + prose.Count * lh + ui.U(12)
            + (said.Count > 0 ? said.Count * lh + ui.U(22) : 0) + (who != "" ? ui.U(14) : 0)
            + lineRows * ui.U(14) + (res.More ? ui.U(16) : 0) + ui.U(52);
        h = Math.Min(h, ui.H - ui.U(12));
        ui.Dim(0.55f);
        var r = new Rectangle((ui.W - w) / 2, (ui.H - h) / 2, w, h);
        int shown = ui.Scroll(r, BookOpen("outcome:" + res.Id + res.Choice));
        int x = r.X + ui.U(24), y = r.Y + ui.U(26);
        y = PageHead(r, x, y, cw, picH, shown, res.Id, res.Title, pe);
        bool Seen(int at, int hh) => at + hh <= shown;
        foreach (var line in chose)
        {
            string quoted = $"\"{line}\"";
            if (Seen(y, ui.U(11))) ui.InkProse(quoted, r.Center.X - ui.TW(quoted, 1) / 2f, y, InkFade);
            y += ui.U(11);
        }
        y += ui.U(6);
        if (res.Odds >= 0)
        {
            var (word, col) = res.Result switch
            {
                "great" => ("A GREAT SUCCESS", InkGreen),
                "pass" => ("SUCCESS", InkGreen),
                "awful" => ("DISASTER", InkRed),
                _ => ("FAILURE", InkRed),
            };
            string tag = $"{word}  ({Campaign.OddsWord(res.Odds)})";
            int tw = ui.TW(tag, 1) + ui.U(18);
            var pill = new Rectangle(r.Center.X - tw / 2, y - ui.U(2), tw, ui.U(14));
            if (Seen(y, ui.U(14))) { ui.Rect(pill, col * 0.12f); ui.Frame(pill, col * 0.55f, ui.U(1)); ui.Ink(tag, r.Center.X, y + ui.U(1), col, 1, cx: true); }
            y += ui.U(20);
        }
        if (said.Count > 0)
        {
            if (Seen(y, ui.U(12))) ui.Ink("YOU", x, y, Kit.Ink, 1);
            y += ui.U(14);
            foreach (var line in said) { if (Seen(y, lh)) ui.InkProse(line, x, y, Kit.InkDeep, 2); y += lh; }
            y += ui.U(8);
        }
        if (who != "") { if (Seen(y, ui.U(12))) ui.Ink(who, x, y, InkRed, 1); y += ui.U(14); }
        foreach (var line in prose) { if (Seen(y, lh)) ui.InkProse(line, x, y, Kit.InkDeep, 2); y += lh; }
        y += ui.U(8);
        if (lines.Count > 0 && Seen(y, ui.U(2))) ui.Rect(new Rectangle(x, y - ui.U(4), cw, ui.U(1)), Kit.Ink * 0.3f);
        int colW = cw / cols;
        for (int i = 0; i < lines.Count; i++)
        {
            var l = lines[i];
            int lx = x + i / lineRows * colW, ly = y + ui.U(2) + i % lineRows * ui.U(14);
            if (!Seen(ly, ui.U(12))) continue;
            var col = l.Sign > 0 ? InkGreen : l.Sign < 0 ? InkRed : Kit.Ink;
            if (l.Icon != "") ui.Icon(l.Icon, lx, ly, col, 1);
            ui.Ink(Kit.Fit(ui, l.Text.TrimEnd('.').ToUpperInvariant(), colW - ui.U(16), 1), lx + ui.U(12), ly, col, 1);
        }
        y += lineRows * ui.U(14) + ui.U(2);
        if (res.More) { if (Seen(y, lh)) ui.InkProse("This is not the end of it.", r.Center.X - ui.TW("This is not the end of it.", 1) / 2f, y, InkFade); y += ui.U(16); }
        var go = new Rectangle(r.Center.X - ui.U(70), r.Bottom - ui.U(44), ui.U(140), ui.U(20));
        bool done = Seen(go.Bottom, 0) && ui.Button(go, "CONTINUE", note: "ENTER");
        if (done || Pressed(Keys.Enter) || Pressed(Keys.Space))
        {
            C.EventOutcome = null;
            panel = PanelKind.None;
            note = "";
        }
    }

    // ---------- the pictures ----------

    EventArt? eventArt;
    Texture2D? eventTex;
    string eventArtKey = "";

    /// The painted scene for an event (EventArt), kept as a texture until the page, the hour or the season changes, with
    /// what moves in it laid over each frame.
    void EventScene(Rectangle p, string id)
    {
        string scene = id == "monument_cairn" ? "site_cairn" : Campaign.EventOf(id)?.Scene ?? "";
        var sky = EventArt.SkyFor(id, scene, C.Holds("night"));
        var arms = C.PlayerBanner();
        string key = $"{id}|{scene}|{sky}|{C.Winter}|{BannerDesign.From(arms).Number}|{arms.Cloth.PackedValue}";
        if (key != eventArtKey || eventArt == null || eventTex == null)
        {
            eventArtKey = key;
            eventArt = new EventArt(id, scene, sky, C.Winter, arms);
            eventTex ??= new Texture2D(ui.Sb.GraphicsDevice, EventArt.W, EventArt.H);
            eventTex.SetData(eventArt.Px);
        }
        float kx = p.Width / (float)EventArt.W, ky = p.Height / (float)EventArt.H;
        ui.Sb.Draw(eventTex, p, Color.White);
        float t = Ui.Instant ? 3.7f : Environment.TickCount64 / 1000f;
        eventArt.Animate(t, (x, y, w, h, c) =>
        {
            int x0 = p.X + (int)(x * kx), y0 = p.Y + (int)(y * ky);
            ui.Rect(new Rectangle(x0, y0, p.X + (int)((x + w) * kx) - x0, p.Y + (int)((y + h) * ky) - y0), c);
        });
    }
}
