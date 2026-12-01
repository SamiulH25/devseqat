using Microsoft.Xna.Framework;

namespace Ironfield;

/// MapScreen: your companions in the camp (docs/COMPANIONS.md). They stand together before the fires; the one who wants a word has a
/// mark over him. Click one for his page: who he is, what you may ask him, what he has come to say, and the work you may give him.
partial class MapScreen
{
    CampStage? folkStage;
    readonly List<(Unit U, Character Ch)> campFolk = new();
    /// The companion whose page is open (null: none), the page shown (0 talk, 1 work), what he last said, and the scene being played.
    Character? campChar;
    int campCharTab;
    string campSaid = "", campAsked = "";
    DialogueRun? campScene;
    /// Whether an answer was given in the scene: until one is, you may put it off.
    bool campAnswered;

    void LayCampFolk(int pal)
    {
        campFolk.Clear();
        var here = C.Companions.Where(C.InCamp).ToList();
        for (int i = 0; i < here.Count; i++)
        {
            var ch = here[i];
            var co = C.LedBy(ch);
            string id = ch.Ranks != null && Troops.Has(ch.Ranks.Troop) ? ch.Ranks.Troop : co?.Stacks.OrderByDescending(s => s.Type.Tier).FirstOrDefault()?.Troop ?? "brevon_fyrd";
            var t = Troops.Get(id).Clone();
            t.Mount = null;
            var painted = PortraitPainter.Of(C, ch); // the face on their page
            t.Look = t.Look with { Head = "none", Plume = false, Visage = painted.Skin + Variety.Skins.Length * painted.Hair, Features = Variety.PackFeatures(painted) };
            var pos = new Vector2((i - (here.Count - 1) / 2f) * 1.6f, 7.8f + (i % 2) * 0.4f);
            float face = MathHelper.PiOver2 + (i - (here.Count - 1) / 2f) * 0.12f; // toward you, turned in a little to each other
            campFolk.Add((new Unit
            {
                Index = 5000 + ch.Id, SoldierId = 0, Type = t, Palette = pal, Coat = ch.Id % Style.Coats.Length, Hp = t.MaxHp, Anim = Ease.Hash(ch.Id) * 2,
                Pos = pos, Facing = face, ViewFacing = face, Heading = face, ViewHeading = face, EnemyDist = float.MaxValue,
            }, ch));
        }
    }

    void FolkShadows()
    {
        foreach (var (u, _) in campFolk)
        {
            var p = campStage!.Project(new Vector3(u.Pos.X, 0, u.Pos.Y));
            float pm = campStage.PerMetre(u.Pos.Y);
            int s = CampPixel, w = (int)(pm * 0.9f) / s * s;
            ui.Rect(new Rectangle((int)p.X - w / 2, (int)p.Y - s, w, s * 2), Color.Black * 0.22f);
            ui.Rect(new Rectangle((int)p.X - w / 3, (int)p.Y - s * 2, w * 2 / 3, s * 4), Color.Black * 0.14f);
        }
    }

    /// Each companion's face and name over him, and the mark of one who wants a word. Returns the one under the mouse.
    Character? CampFolkMarks()
    {
        Character? over = null;
        foreach (var (u, ch) in campFolk)
        {
            var head = campStage!.Project(new Vector3(u.Pos.X, 2.05f, u.Pos.Y));
            int fs = ui.U(26);
            var fb = new Rectangle((int)head.X - fs / 2, (int)head.Y - fs - ui.U(26), fs, fs);
            var box = FolkBox(ch);
            bool on = campMan == null && campChar == null && !memorialOpen && box.Contains(ui.Mouse) && ui.Mouse.Y < ui.H - ui.U(48);
            bool word = ch.Word != "";
            ui.Rect(new Rectangle(fb.X - ui.U(2), fb.Y - ui.U(2), fs + ui.U(4), fs + ui.U(4)), on || word ? Kit.Gilt : Kit.GiltDark);
            ui.Rect(fb, Kit.IronDark);
            ui.FaceHead(PortraitPainter.Of(C, ch), fb);
            if (word)
            {
                var mk = new Rectangle(fb.Right - ui.U(7), fb.Y - ui.U(7), ui.U(13), ui.U(13));
                ui.Rect(mk, Kit.Gilt); ui.Frame(mk, Kit.IronDark, ui.U(1));
                ui.TextPlainC("!", mk.Center.X, mk.Y + ui.U(3), Kit.IronDark, 1);
            }
            if (on) { over = ch; Ui.Hovered(box); }
        }
        if (over != null)
        {
            var (u, ch) = campFolk.First(f => f.Ch == over);
            var head = campStage!.Project(new Vector3(u.Pos.X, 2.05f, u.Pos.Y));
            string name = ch.Name.ToUpperInvariant(), sub = ch.Word != "" ? "WANTS A WORD WITH YOU" : $"{ch.Manner.ToUpperInvariant()}, {Campaign.SpiritsWord(ch).ToUpperInvariant()}. {Campaign.BondWord(ch)}";
            int w = Math.Max(ui.TW(name, 1), ui.TW(sub, 1)) + ui.U(12);
            var tag = new Rectangle(Math.Clamp((int)head.X - w / 2, ui.U(4), ui.W - w - ui.U(4)), (int)head.Y - ui.U(84), w, ui.U(25));
            ui.Rect(tag, Color.Black * 0.8f);
            ui.Frame(tag, Kit.Gilt * 0.7f, ui.U(1));
            ui.TextC(name, tag.Center.X, tag.Y + ui.U(4), Kit.Gilt, 1);
            ui.TextC(sub, tag.Center.X, tag.Y + ui.U(14), ch.Word != "" ? Kit.Gilt : Style.Dim, 1);
        }
        return over;
    }

    /// Where a companion stands on the screen, his face with him.
    Rectangle FolkBox(Character ch)
    {
        var u = campFolk.First(f => f.Ch == ch).U;
        var feet = campStage!.Project(new Vector3(u.Pos.X, 0, u.Pos.Y));
        var head = campStage.Project(new Vector3(u.Pos.X, 2.05f, u.Pos.Y));
        int w = (int)(campStage.PerMetre(u.Pos.Y) * 0.8f), top = (int)head.Y - ui.U(54);
        return new Rectangle((int)feet.X - w / 2, top, w, (int)feet.Y - top);
    }

    /// Open a companion's page (from the camp, or from the household).
    void OpenCompanion(Character ch)
    {
        campChar = ch; campCharTab = 0; campAsked = ""; campScene = null; campAnswered = false; note = "";
        if (C.InCamp(ch) && ch.Word != "") campScene = C.HearCompanion(ch);
        campSaid = !C.InCamp(ch) ? "" : campScene != null ? C.CompanionTurn(campScene) : C.CompanionSays(ch, "greet");
        if (campSaid != "") SpeakCharacterVoice(ch, campSaid);
    }

    void CloseCompanion()
    {
        if (campScene != null && campAnswered) C.EndWord(campScene);
        campScene = null; campChar = null; note = "";
        AudioEngine.Current?.StopVoices();
    }

    void CompanionPage()
    {
        var ch = campChar!;
        if (ch.Kind != "companion" || ch.Dead) { campScene = null; campChar = null; return; } // raised, gone home
        var r = Modal(960, 560, ch.Name.ToUpperInvariant());
        CompanionSelf(ch, new Rectangle(r.X + ui.U(24), r.Y + ui.U(30), ui.U(228), r.Height - ui.U(84)));
        var body = new Rectangle(r.X + ui.U(276), r.Y + ui.U(30), r.Width - ui.U(300), r.Height - ui.U(92));
        if (campScene == null && C.InCamp(ch))
        {
            if (ui.Button(new Rectangle(body.X, body.Y, ui.U(120), ui.U(22)), "TALK", true, "", campCharTab == 0)) { campCharTab = 0; note = ""; }
            if (ui.Button(new Rectangle(body.X + ui.U(126), body.Y, ui.U(120), ui.U(22)), "WORK", true, "", campCharTab == 1)) { campCharTab = 1; note = ""; }
            body.Y += ui.U(32); body.Height -= ui.U(32);
        }
        if (!C.InCamp(ch)) CompanionAway(ch, body);
        else if (campScene == null && campCharTab == 1) CompanionWork(ch, body);
        else CompanionTalk(ch, body);
        Note(r);
        bool later = campScene != null && !campAnswered;
        if (campChar != null && ui.Button(new Rectangle(r.Center.X - ui.U(90), r.Bottom - ui.U(40), ui.U(180), ui.U(28)), later ? "ANOTHER TIME" : panel == PanelKind.Camp ? "BACK TO THE FIRES" : "BACK", note: ctl.Name(Act.Menu))) CloseCompanion();
    }

    /// Who he is: his face, what he is to you, his spirits, the bond, what he loves and loathes as far as you know, what he remembers.
    void CompanionSelf(Character ch, Rectangle b)
    {
        int w = b.Width, y = b.Y;
        var fb = new Rectangle(b.Center.X - ui.U(96), y, ui.U(192), ui.U(240));
        ui.Rect(new Rectangle(fb.X - ui.U(2), fb.Y - ui.U(2), fb.Width + ui.U(4), fb.Height + ui.U(4)), Kit.GiltDark);
        ui.Rect(fb, Kit.IronDark);
        ui.Face(PortraitPainter.Of(C, ch), fb);
        y = fb.Bottom + ui.U(10);
        int lvl = Campaign.BondLevel(ch);
        void Line(string s, Color c) { ui.TextFit(s, b.X, y, w, c, 1); y += ui.U(13); }
        Line($"{ch.Calling.ToUpperInvariant()}, LEVEL {ch.Level}. {ch.Role.ToUpperInvariant()}. AGE {ch.Age}", Style.Text);
        Line($"{ch.Manner.ToUpperInvariant()}. {string.Join(", ", ch.Traits).ToUpperInvariant()}", Style.Dim);
        if (C.RoseFrom(ch) is var rose and not "") Line(rose, Kit.Mul(Kit.Parchment, 0.85f));
        y += ui.U(4);
        ui.Text("BOND", b.X, y, Kit.Gilt, 1); ui.TextR(Campaign.BondWord(ch), b.Right, y, lvl >= 2 ? Style.Ok : Style.Text, 1); y += ui.U(11);
        ui.Gauge(new Rectangle(b.X, y, w, ui.U(7)), ch.Bond / 100f, Kit.Gilt); y += ui.U(12);
        ui.Text("SPIRITS", b.X, y, Kit.Gilt, 1); ui.TextR(Campaign.SpiritsWord(ch).ToUpperInvariant(), b.Right, y, ch.Spirits <= -4 ? Style.Bad : ch.Spirits >= 1.5f ? Style.Ok : Style.Text, 1); y += ui.U(11);
        ui.Gauge(new Rectangle(b.X, y, w, ui.U(7)), (ch.Spirits + 10) / 20f, ch.Spirits <= -4 ? Style.Bad : Style.Ok); y += ui.U(14);
        Line($"LOVES {(lvl >= 1 ? ch.Loves.ToUpperInvariant() : "?")}", lvl >= 1 ? Style.Friendly : Style.Dim);
        Line($"LOATHES {(lvl >= 1 ? ch.Loathes.ToUpperInvariant() : "?")}", lvl >= 1 ? Style.Warn : Style.Dim);
        string hope = ch.AmbitionTold == 0 ? "HOPES: NOT TOLD YOU YET" : (ch.AmbitionTold == 2 ? "HAS " : "WANTS ") + Campaign.AmbitionText(ch.Ambition).ToUpperInvariant();
        foreach (var l in ui.Wrap(hope, w).Take(2)) Line(l, ch.AmbitionTold == 0 ? Style.Dim : Kit.Gilt);
        if (ch.Chapter > 0) Line($"HIS PAST: {ch.Chapter} OF 3 TOLD".Replace("HIS", ch.Female ? "HER" : "HIS"), Style.Dim);
        y += ui.U(4);
        float op = C.OpinionOfYou(ch);
        if (y + ui.U(14) <= b.Bottom)
        {
            var oc = new Rectangle(b.X, y, ui.Chip(b.X, y, $"{Regard(op)} ({op:+0;-0;0})", OpinionColor(op), "heart"), ui.U(13));
            if (ch.Warned) ui.TextR("MAY LEAVE", b.Right, y + ui.U(3), Style.Bad, 1);
            if (ui.Hover(oc))
            {
                var why = C.MemoriesOf(ch, C.Me).Take(3).Select(m => $"{m.What.ToUpperInvariant()} ({m.Weight:+0;-0})").ToList();
                note = why.Count > 0 ? ui.Fit(string.Join(". ", why), ui.U(880)) : "";
            }
        }
    }

    /// What he says, and the answers or the questions under it.
    void CompanionTalk(Character ch, Rectangle b)
    {
        // The speech: in mixed case on paper, like the event book.
        var lines = ui.Wrap(campSaid, (int)((b.Width - ui.U(44)) * 0.8f), 2).Take(8).ToList();
        var speech = new Rectangle(b.X, b.Y, b.Width, Math.Max(ui.U(112), lines.Count * ui.U(20) + ui.U(46)));
        ui.Rect(speech, new Color(222, 206, 168));
        ui.Frame(speech, new Color(122, 96, 60), ui.U(2));
        ui.Rect(new Rectangle(speech.X + ui.U(5), speech.Y + ui.U(5), speech.Width - ui.U(10), ui.U(1)), new Color(170, 144, 100));
        ui.Ink(ch.Name.ToUpperInvariant(), speech.X + ui.U(18), speech.Y + ui.U(13), new Color(120, 44, 32), 1);
        int y = speech.Y + ui.U(31);
        foreach (var l in lines) { ui.InkProse(l, speech.X + ui.U(18), y, Kit.InkDeep, 2); y += ui.U(20); }
        if (campScene is { LastCheckSkill: not "" } sc)
            ui.TextR($"{sc.LastCheckSkill.ToUpperInvariant()}: {(sc.LastCheckPassed ? "IT WORKED" : "IT DID NOT")}", speech.Right - ui.U(12), speech.Y + ui.U(13), sc.LastCheckPassed ? new Color(40, 96, 40) : new Color(140, 40, 30), 1);
        y = speech.Bottom + ui.U(14);
        if (campScene?.Current is DialogueNode node)
        {
            foreach (var c in node.Choices.ToList())
            {
                string? barred = C.CannotAnswer(campScene, c);
                string side = barred ?? (c.GoldCost > 0 ? $"{c.GoldCost} CROWNS" : c.SkillCheck != "" ? $"{c.SkillCheck.ToUpperInvariant()}: {Campaign.OddsWord(C.DialogueSkillOdds(c)).ToUpperInvariant()}" : "");
                var row = new Rectangle(b.X, y, b.Width, ui.U(30));
                if (ui.Button(row, "", barred == null))
                {
                    campAnswered = true;
                    bool more = C.AnswerCompanion(campScene, c);
                    if (ch.Kind != "companion") { campScene = null; campChar = null; return; } // a lord now, or gone home
                    if (more) campSaid = C.CompanionTurn(campScene);
                    else { campScene = null; campAnswered = false; if (!C.InCamp(ch)) return; campSaid = C.CompanionSays(ch, "greet"); campAsked = ""; }
                    if (more) SpeakCharacterVoice(ch, campSaid);
                    return;
                }
                int sw = side == "" ? 0 : ui.TW(side, 1) + ui.U(18);
                int lw = row.Width - ui.U(24) - sw, ls = ui.FitScale(c.Label.ToUpperInvariant(), lw);
                ui.TextFit(c.Label.ToUpperInvariant(), row.X + ui.U(12), row.Y + ui.U(ls == 2 ? 8 : 11), lw, barred == null ? Style.Text : Style.Dim, ls);
                if (side != "") ui.TextR(side, row.Right - ui.U(12), row.Y + ui.U(11), barred != null ? Style.Warn : Kit.Gilt, 1);
                y += ui.U(35);
            }
            return;
        }
        ui.Text("ASK", b.X, y, Kit.Gilt, 1);
        y += ui.U(14);
        int cw = (b.Width - ui.U(8)) / 2, i = 0;
        foreach (var (id, label) in C.TopicsForCompanion(ch).ToList())
        {
            var q = new Rectangle(b.X + i % 2 * (cw + ui.U(8)), y + i / 2 * ui.U(34), cw, ui.U(28));
            if (ui.Button(q, ui.Fit(label, cw - ui.U(12)), true, "", campAsked == id)) { campAsked = id; campSaid = C.AskCompanion(ch, id); SpeakCharacterVoice(ch, campSaid); }
            i++;
        }
        if (Campaign.BondLevel(ch) == 0) ui.Text("TALK, FIGHT SIDE BY SIDE, AND THERE WILL BE MORE TO ASK.", b.X, y + (i + 1) / 2 * ui.U(34) + ui.U(6), Style.Dim, 1);
    }

    /// The work you may give him: the company he leads, errands, a fief to keep, and what he wants of life.
    void CompanionWork(Character ch, Rectangle b)
    {
        int y = b.Y, half = (b.Width - ui.U(16)) / 2;
        ui.Text("LEADS", b.X, y, Kit.Gilt, 1); y += ui.U(14);
        var cos = C.Player.Companies;
        int shown = Math.Min(cos.Count, 8), cw = (b.Width - ui.U(18)) / 4;
        for (int i = 0; i < shown; i++)
        {
            var co = cos[i];
            var q = new Rectangle(b.X + i % 4 * (cw + ui.U(6)), y + i / 4 * ui.U(26), cw, ui.U(22));
            if (ui.Button(q, ui.Fit(co.Name.ToUpperInvariant(), cw - ui.U(10)), true, "", ch.CompanyId == co.Id) && ch.CompanyId != co.Id) { C.AssignCompanion(ch, co); note = ""; }
        }
        y += (shown + 3) / 4 * ui.U(26) + ui.U(8);
        ui.Text("SEND AWAY", b.X, y, Kit.Gilt, 1);
        ui.TextR("THE COMPANY FIGHTS WITHOUT ITS LEADER MEANWHILE", b.Right, y, Style.Dim, 1);
        y += ui.U(14);
        foreach (var e in C.ErrandsFor(ch))
        {
            string? no = C.CannotSend(ch, e);
            var row = new Rectangle(b.X, y, b.Width, ui.U(34));
            if (ui.Button(row, "", no == null)) { note = C.Send(ch, e) ?? ""; return; }
            ui.TextFit(e.Label, row.X + ui.U(12), row.Y + ui.U(7), half, no == null ? Style.Text : Style.Dim, 1);
            ui.TextR(no ?? $"{e.Days} DAYS{(e.Cost > 0 ? $", {e.Cost} CROWNS" : "")}", row.Right - ui.U(12), row.Y + ui.U(7), no == null ? Kit.Gilt : Style.Warn, 1);
            ui.TextFit(e.Line.ToUpperInvariant(), row.X + ui.U(12), row.Y + ui.U(20), row.Width - ui.U(24), Style.Dim, 1);
            y += ui.U(38);
        }
        y += ui.U(4);
        var posts = C.KeeperPosts.Take(3).ToList();
        string? cant = C.CannotKeep(ch);
        ui.Text("KEEP A FIEF", b.X, y, Kit.Gilt, 1);
        if (cant != null) ui.TextR(cant, b.Right, y, Style.Dim, 1);
        else
        {
            y += ui.U(14);
            for (int i = 0; i < posts.Count; i++)
                if (ui.Button(new Rectangle(b.X + i * (cw + ui.U(6)), y, cw, ui.U(22)), ui.Fit(posts[i].Name.ToUpperInvariant(), cw - ui.U(10)))) { note = C.Keep(ch, posts[i]) ?? ""; return; }
            y += ui.U(10);
        }
        y += ui.U(18);
        if (!ch.Knighted && ch.Ambition != "knighthood" || !ch.Knighted && ch.AmbitionTold != 1)
        {
            string? nay = C.CannotDub(ch);
            if (ui.Button(new Rectangle(b.X, y, ui.U(200), ui.U(24)), "KNIGHT", nay == null, $"{Campaign.DubCost} CROWNS")) { note = C.Dub(ch) ?? ""; return; }
            if (nay != null) ui.TextFit(nay, b.X + ui.U(212), y + ui.U(8), b.Width - ui.U(212), Style.Dim, 1);
            y += ui.U(32);
        }
        if (ch.AmbitionTold != 1) return;
        string? bar = C.CannotFulfil(ch);
        ui.TextFit($"WANTS {Campaign.AmbitionText(ch.Ambition).ToUpperInvariant()}", b.X, y, b.Width, Kit.Gilt, 1);
        y += ui.U(14);
        if (ui.Button(new Rectangle(b.X, y, ui.U(200), ui.U(24)), "GRANT IT", bar == null)) { note = C.Fulfil(ch) ?? ""; return; }
        if (bar != null) ui.TextFit(bar, b.X + ui.U(212), y + ui.U(8), b.Width - ui.U(212), Style.Warn, 1);
    }

    void CompanionAway(Character ch, Rectangle b)
    {
        bool post = ch.PostAt >= 0;
        var s = post ? C.S.Settlements.FirstOrDefault(x => x.Id == ch.PostAt) : null;
        string what = post ? $"KEEPS {s?.Name.ToUpperInvariant()} FOR YOU" : Campaign.ErrandList.FirstOrDefault(e => e.Id == ch.Errand)?.Label is string l ? $"AWAY: {l}" : "ON THE ROAD TO YOU";
        ui.Text(what, b.X, b.Y + ui.U(10), Kit.Gilt, 2);
        if (post)
        {
            ui.TextFit($"UNREST {s?.Unrest:0}, PROSPERITY {s?.Prosperity:0}. CALMER AND RICHER EACH DAY IN THESE HANDS.", b.X, b.Y + ui.U(36), b.Width, Style.Text, 1);
            if (ui.Button(new Rectangle(b.X, b.Y + ui.U(60), ui.U(220), ui.U(28)), "CALL BACK (TWO DAYS)")) { C.Recall(ch); note = ""; }
        }
        else ui.TextFit($"BACK IN {Math.Max(1, MathF.Ceiling((ch.AwayUntil - (float)C.S.Hours) / 24)):0} DAYS.", b.X, b.Y + ui.U(36), b.Width, Style.Text, 1);
    }
}
