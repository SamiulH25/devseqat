using Microsoft.Xna.Framework;

namespace Ironfield;

/// MapScreen: your companions in the camp (docs/COMPANIONS.md). They stand together before the fires and appear in a clean
/// roster strip above the camp bar; one who wants a word has a gilt mark. Click one for his full NPC page: personality dossier,
/// camp activity, ties, a live back-and-forth conversation log with campfire talks and branching replies, and his duties.
partial class MapScreen
{
    CampStage? folkStage;
    readonly List<(Unit U, Character Ch)> campFolk = new();
    /// The companion whose page is open (null: none), the page shown (0 converse, 1 duties), what he last said, and the scene being played.
    Character? campChar;
    int campCharTab;
    string campSaid = "", campAsked = "";
    DialogueRun? campScene;
    /// Whether an answer was given in the scene: until one is, you may put it off.
    bool campAnswered;
    /// The live back-and-forth conversation transcript for the current sitting.
    readonly List<(string Who, string Text, bool Player)> campLog = new();

    void LayCampFolk(int pal)
    {
        C.EnsurePersonalities();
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
            bool on = campMan == null && campChar == null && !memorialOpen && box.Contains(ui.Mouse) && ui.Mouse.Y < ui.H - ui.U(108);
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
            string name = ch.Name.ToUpperInvariant();
            string sub = ch.Word != ""
                ? "WANTS A WORD WITH YOU"
                : string.Join(" . ", new[] { ch.Manner.ToUpperInvariant(), Campaign.SpiritsWord(ch).ToUpperInvariant(), Campaign.BondWord(ch) }.Where(s => s != ""));
            int w = Math.Max(ui.TW(name, 1), ui.TW(sub, 1)) + ui.U(16);
            var tag = new Rectangle(Math.Clamp((int)head.X - w / 2, ui.U(4), ui.W - w - ui.U(4)), (int)head.Y - ui.U(84), w, ui.U(26));
            ui.Rect(tag, Color.Black * 0.84f);
            ui.Frame(tag, Kit.Gilt * 0.75f, ui.U(1));
            ui.TextC(name, tag.Center.X, tag.Y + ui.U(4), Kit.Gilt, 1);
            ui.TextC(sub, tag.Center.X, tag.Y + ui.U(15), ch.Word != "" ? Kit.Gilt : Style.Dim, 1);
        }
        return over;
    }

    /// Clean docked companion roster strip above the camp bar: click any companion (in camp or away) without hunting through floating heads.
    void CampCompanionStrip(Rectangle bar)
    {
        var list = C.Companions.ToList();
        if (list.Count == 0) return;
        int cardH = ui.U(48), gap = ui.U(6), padX = ui.U(10);
        int maxW = ui.W - padX * 2;
        int shown = Math.Min(list.Count, 7);
        int cardW = Math.Min(ui.U(174), (maxW - gap * Math.Max(0, shown - 1)) / Math.Max(1, shown));
        int y = bar.Y - cardH - ui.U(8);
        for (int i = 0; i < shown; i++)
        {
            var ch = list[i];
            var card = new Rectangle(padX + i * (cardW + gap), y, cardW, cardH);
            bool inCamp = C.InCamp(ch);
            bool word = inCamp && ch.Word != "";
            bool hover = card.Contains(ui.Mouse);
            ui.Rect(card, (hover ? new Color(36, 38, 48) : Kit.IronDark) * 0.90f);
            ui.Frame(card, word ? Kit.Gilt : hover ? Kit.Mul(Kit.Gilt, 0.8f) : Kit.GiltDark * 0.85f, word ? ui.U(2) : ui.U(1));
            int ps = ui.U(34);
            var fb = new Rectangle(card.X + ui.U(7), card.Y + (cardH - ps) / 2, ps, ps);
            ui.Rect(new Rectangle(fb.X - ui.U(1), fb.Y - ui.U(1), ps + ui.U(2), ps + ui.U(2)), word ? Kit.Gilt : Kit.GiltDark);
            ui.FaceHead(PortraitPainter.Of(C, ch), fb);
            if (word)
            {
                var mk = new Rectangle(fb.Right - ui.U(6), fb.Y - ui.U(5), ui.U(12), ui.U(12));
                ui.Rect(mk, Kit.Gilt); ui.Frame(mk, Kit.IronDark, ui.U(1));
                ui.TextPlainC("!", mk.Center.X, mk.Y + ui.U(2), Kit.IronDark, 1);
            }
            int tx = fb.Right + ui.U(8), tw = card.Right - tx - ui.U(6);
            ui.TextFit(ch.Name.ToUpperInvariant(), tx, card.Y + ui.U(7), tw, word ? Kit.Gilt : Style.Text, 1);
            string role = !inCamp ? "AWAY" : ch.Role != "" ? ch.Role.ToUpperInvariant() : ch.Manner.ToUpperInvariant();
            ui.TextFit(role, tx, card.Y + ui.U(19), tw, !inCamp ? Style.Warn : Style.Dim, 1);
            ui.Gauge(new Rectangle(tx, card.Y + ui.U(33), tw, ui.U(5)), (ch.Spirits + 10) / 20f, ch.Spirits <= -4 ? Style.Bad : ch.Spirits >= 1.5f ? Style.Ok : Kit.Gilt);
            if (hover) Ui.Hovered(card);
            if (ui.Clicked(card)) OpenCompanion(ch);
        }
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
        C.EnsurePersonalities();
        campChar = ch; campCharTab = 0; campAsked = ""; campScene = null; campAnswered = false; note = "";
        campLog.Clear();
        if (C.InCamp(ch) && ch.Word != "") campScene = C.HearCompanion(ch);
        campSaid = !C.InCamp(ch) ? "" : campScene != null ? C.CompanionTurn(campScene) : C.CompanionSays(ch, "greet");
        if (campSaid != "")
        {
            campLog.Add((ch.Name.ToUpperInvariant(), campSaid, false));
            SpeakCharacterVoice(ch, campSaid);
        }
    }

    void CloseCompanion()
    {
        if (campScene != null && campAnswered) C.EndWord(campScene);
        campScene = null; campChar = null; campLog.Clear(); note = "";
        AudioEngine.Current?.StopVoices();
    }

    void CompanionPage()
    {
        var ch = campChar!;
        if (ch.Kind != "companion" || ch.Dead) { campScene = null; campChar = null; campLog.Clear(); return; } // raised, gone home
        var r = Modal(980, 596, ch.Name.ToUpperInvariant());
        var left = new Rectangle(r.X + ui.U(20), r.Y + ui.U(28), ui.U(260), r.Height - ui.U(78));
        CompanionSelf(ch, left);
        var body = new Rectangle(left.Right + ui.U(18), r.Y + ui.U(28), r.Right - ui.U(20) - (left.Right + ui.U(18)), r.Height - ui.U(80));
        if (campScene == null && C.InCamp(ch))
        {
            if (ui.Button(new Rectangle(body.X, body.Y, ui.U(148), ui.U(24)), ch.Word != "" ? "CONVERSE (!)" : "CONVERSE", true, "", campCharTab == 0)) { campCharTab = 0; note = ""; }
            if (ui.Button(new Rectangle(body.X + ui.U(156), body.Y, ui.U(148), ui.U(24)), "DUTIES & WORK", true, "", campCharTab == 1)) { campCharTab = 1; note = ""; }
            body.Y += ui.U(32); body.Height -= ui.U(32);
        }
        if (!C.InCamp(ch)) CompanionAway(ch, body);
        else if (campScene == null && campCharTab == 1) CompanionWork(ch, body);
        else CompanionTalk(ch, body);
        Note(r);
        bool later = campScene != null && !campAnswered;
        string closeLabel = campScene != null && campScene.Scene.Trigger.StartsWith("chat_")
            ? "STEP AWAY"
            : later ? "ANOTHER TIME" : panel == PanelKind.Camp ? "BACK TO THE FIRES" : "BACK";
        if (campChar != null && ui.Button(new Rectangle(r.Center.X - ui.U(96), r.Bottom - ui.U(38), ui.U(192), ui.U(28)), closeLabel, note: ctl.Name(Act.Menu))) CloseCompanion();
    }

    /// Full NPC personality dossier: portrait, role/manner/traits, what they're doing in camp, bond & spirits, tastes, ambition, opinion, and camp ties.
    void CompanionSelf(Character ch, Rectangle b)
    {
        ui.Rect(b, Color.Black * 0.24f);
        ui.Frame(b, Kit.GiltDark * 0.6f, ui.U(1));
        int pad = ui.U(10), x = b.X + pad, w = b.Width - pad * 2, y = b.Y + pad;
        int pw = ui.U(PortraitPainter.W * 2), ph = ui.U(PortraitPainter.H * 2);
        var fb = new Rectangle(b.Center.X - pw / 2, y, pw, ph);
        ui.Rect(new Rectangle(fb.X - ui.U(2), fb.Y - ui.U(2), fb.Width + ui.U(4), fb.Height + ui.U(4)), Kit.GiltDark);
        ui.Rect(fb, Kit.IronDark);
        ui.Face(PortraitPainter.Of(C, ch), fb);
        y = fb.Bottom + ui.U(8);
        int lvl = Campaign.BondLevel(ch);
        void Line(string s, Color c) { if (y + ui.U(11) <= b.Bottom - ui.U(4)) { ui.TextFit(s, x, y, w, c, 1); y += ui.U(12); } }
        string role = ch.Role != "" ? $"{ch.Calling.ToUpperInvariant()} . {ch.Role.ToUpperInvariant()}" : ch.Calling.ToUpperInvariant();
        Line($"{role} . LVL {ch.Level} . AGE {ch.Age}", Kit.Gilt);
        string traits = string.Join(", ", ch.Traits).ToUpperInvariant();
        Line(traits != "" ? $"{ch.Manner.ToUpperInvariant()} . {traits}" : ch.Manner.ToUpperInvariant(), Style.Text);
        if (C.RoseFrom(ch) is var rose and not "") Line(rose, Kit.Mul(Kit.Parchment, 0.85f));
        // Current camp activity
        y += ui.U(2);
        foreach (var dl in ui.Wrap(C.CompanionDoing(ch).ToUpperInvariant(), w).Take(2)) Line(dl, Style.Dim);
        y += ui.U(4);
        ui.Text("BOND", x, y, Kit.Gilt, 1); ui.TextR(Campaign.BondWord(ch), x + w, y, lvl >= 2 ? Style.Ok : Style.Text, 1); y += ui.U(11);
        ui.Gauge(new Rectangle(x, y, w, ui.U(6)), ch.Bond / 100f, Kit.Gilt); y += ui.U(10);
        ui.Text("SPIRITS", x, y, Kit.Gilt, 1); ui.TextR(Campaign.SpiritsWord(ch).ToUpperInvariant(), x + w, y, ch.Spirits <= -4 ? Style.Bad : ch.Spirits >= 1.5f ? Style.Ok : Style.Text, 1); y += ui.U(11);
        ui.Gauge(new Rectangle(x, y, w, ui.U(6)), (ch.Spirits + 10) / 20f, ch.Spirits <= -4 ? Style.Bad : Style.Ok); y += ui.U(11);
        Line($"LOVES: {(lvl >= 1 ? ch.Loves.ToUpperInvariant() : "UNKNOWN")}", lvl >= 1 ? Style.Friendly : Style.Dim);
        Line($"LOATHES: {(lvl >= 1 ? ch.Loathes.ToUpperInvariant() : "UNKNOWN")}", lvl >= 1 ? Style.Warn : Style.Dim);
        string hope = ch.AmbitionTold == 0 ? "HOPES: NOT TOLD YET" : (ch.AmbitionTold == 2 ? "HAS " : "WANTS ") + Campaign.AmbitionText(ch.Ambition).ToUpperInvariant();
        foreach (var l in ui.Wrap(hope, w).Take(2)) Line(l, ch.AmbitionTold == 0 ? Style.Dim : Kit.Gilt);
        if (ch.Chapter > 0) Line($"{(ch.Female ? "HER" : "HIS")} PAST: {ch.Chapter} OF 3 TOLD", Style.Dim);
        if (ch.Vow != "") Line($"VOW: {ch.Vow.ToUpperInvariant()}", Kit.Mul(Kit.Parchment, 0.9f));
        y += ui.U(4);
        float op = C.OpinionOfYou(ch);
        if (y + ui.U(16) <= b.Bottom - ui.U(4))
        {
            var oc = new Rectangle(x, y, ui.Chip(x, y, $"{Regard(op)} ({op:+0;-0;0})", OpinionColor(op), "heart"), ui.U(13));
            if (ch.Warned) ui.TextR("MAY LEAVE", x + w, y + ui.U(3), Style.Bad, 1);
            if (ui.Hover(oc))
            {
                var why = C.MemoriesOf(ch, C.Me).Take(3).Select(m => $"{m.What.ToUpperInvariant()} ({m.Weight:+0;-0})").ToList();
                note = why.Count > 0 ? ui.Fit(string.Join(". ", why), ui.U(880)) : "";
            }
            y += ui.U(19);
        }
        // Clickable camp ties (sworn brother, comrades, rivals)
        var ties = C.Companions.Where(o => o != ch).OrderByDescending(o => o.Id == ch.Sworn ? 100 : ch.Together.GetValueOrDefault(o.Id)).Take(4).ToList();
        if (ties.Count > 0 && y + ui.U(38) <= b.Bottom - ui.U(4))
        {
            ui.Text("AT THE FIRES WITH", x, y, Kit.Gilt, 1); y += ui.U(12);
            int tx = x;
            foreach (var o in ties)
            {
                var ob = new Rectangle(tx, y, ui.U(26), ui.U(26));
                bool sworn = o.Id == ch.Sworn;
                bool clash = Campaign.Clash(o, ch);
                ui.Rect(new Rectangle(ob.X - ui.U(1), ob.Y - ui.U(1), ob.Width + ui.U(2), ob.Height + ui.U(2)), sworn ? Kit.Gilt : clash ? Style.Warn : Kit.GiltDark);
                ui.FaceHead(PortraitPainter.Of(C, o), ob);
                if (ui.Hover(ob))
                {
                    Ui.Hovered(ob);
                    string rel = sworn ? "SWORN BROTHER" : clash ? "OFTEN CLASHES WITH" : ch.Together.GetValueOrDefault(o.Id) > 0 ? $"FOUGHT BESIDE {ch.Together[o.Id]}X" : "FELLOW OFFICER";
                    note = $"{o.Name.ToUpperInvariant()} — {rel} (CLICK TO SPEAK)";
                }
                if (ui.Clicked(ob)) { OpenCompanion(o); return; }
                tx += ui.U(32);
            }
        }
    }

    /// Live parchment conversation log + either branching dialogue choices or player-initiated campfire conversations & quick questions.
    void CompanionTalk(Character ch, Rectangle b)
    {
        bool inScene = campScene?.Current is DialogueNode;
        int logH = inScene ? ui.U(256) : ui.U(218);
        var speech = new Rectangle(b.X, b.Y, b.Width, logH);
        ui.Rect(speech, new Color(224, 209, 174));
        ui.Frame(speech, new Color(122, 96, 60), ui.U(2));
        ui.Rect(new Rectangle(speech.X + ui.U(5), speech.Y + ui.U(5), speech.Width - ui.U(10), ui.U(1)), new Color(170, 144, 100));
        ui.Rect(new Rectangle(speech.X + ui.U(5), speech.Bottom - ui.U(6), speech.Width - ui.U(10), ui.U(1)), new Color(170, 144, 100));

        // Header inside the parchment scroll
        string topicTag = campScene != null
            ? (campScene.Scene.Trigger.StartsWith("chat_") ? "BY THE FIRE" : "ON THEIR MIND")
            : ch.Manner.ToUpperInvariant();
        ui.Ink(campScene != null ? "CAMPFIRE CONVERSATION" : "BY THE FIRE", speech.X + ui.U(16), speech.Y + ui.U(11), new Color(118, 92, 60), 1);
        if (campScene is { LastCheckSkill: not "" } sc)
            ui.TextR($"{sc.LastCheckSkill.ToUpperInvariant()}: {(sc.LastCheckPassed ? "SUCCEEDED" : "FAILED")}", speech.Right - ui.U(14), speech.Y + ui.U(11), sc.LastCheckPassed ? new Color(40, 96, 40) : new Color(140, 40, 30), 1);
        else
            ui.TextR(topicTag, speech.Right - ui.U(14), speech.Y + ui.U(11), new Color(118, 92, 60), 1);

        // Render the most recent conversation turns that fit cleanly in the parchment scroll
        int innerW = (int)((speech.Width - ui.U(44)) * 0.8f);
        var blocks = new List<(string Who, List<string> Lines, bool Player)>();
        foreach (var entry in campLog)
            blocks.Add((entry.Who, ui.Wrap(entry.Text, innerW, 2).Take(6).ToList(), entry.Player));
        int availH = speech.Height - ui.U(38);
        int start = blocks.Count;
        int used = 0;
        for (int idx = blocks.Count - 1; idx >= 0; idx--)
        {
            int bh = ui.U(13) + blocks[idx].Lines.Count * ui.U(18) + ui.U(8);
            if (used + bh > availH && start < blocks.Count) break;
            used += bh;
            start = idx;
        }
        int ty = speech.Y + ui.U(28);
        for (int idx = start; idx < blocks.Count; idx++)
        {
            var (who, lines, isPlayer) = blocks[idx];
            int lx = speech.X + (isPlayer ? ui.U(30) : ui.U(16));
            if (idx > start) ui.Rect(new Rectangle(speech.X + ui.U(16), ty - ui.U(3), speech.Width - ui.U(32), ui.U(1)), new Color(184, 162, 120) * 0.5f);
            ui.Ink(isPlayer ? "YOU" : who, lx, ty, isPlayer ? new Color(64, 82, 108) : new Color(120, 44, 32), 1);
            ty += ui.U(13);
            foreach (var l in lines)
            {
                if (ty + ui.U(16) > speech.Bottom - ui.U(8)) break;
                ui.InkProse(l, lx, ty, isPlayer ? new Color(56, 54, 48) : Kit.InkDeep, 2);
                ty += ui.U(18);
            }
            ty += ui.U(6);
        }

        int y = speech.Bottom + ui.U(12);
        if (campScene?.Current is DialogueNode node)
        {
            ui.Text("YOUR REPLY", b.X, y, Kit.Gilt, 1);
            y += ui.U(14);
            int ci = 0;
            foreach (var c in node.Choices.ToList())
            {
                ci++;
                string? barred = C.CannotAnswer(campScene, c);
                string side = barred ?? (c.GoldCost > 0 ? $"{c.GoldCost} CROWNS" : c.SkillCheck != "" ? $"{c.SkillCheck.ToUpperInvariant()}: {Campaign.OddsWord(C.DialogueSkillOdds(c)).ToUpperInvariant()}" : "");
                var row = new Rectangle(b.X, y, b.Width, ui.U(34));
                if (ui.Button(row, "", barred == null))
                {
                    campLog.Add(("YOU", c.Label, true));
                    campAnswered = true;
                    bool more = C.AnswerCompanion(campScene, c);
                    if (ch.Kind != "companion") { campScene = null; campChar = null; campLog.Clear(); return; } // a lord now, or gone home
                    if (more)
                    {
                        campSaid = C.CompanionTurn(campScene);
                        campLog.Add((ch.Name.ToUpperInvariant(), campSaid, false));
                        SpeakCharacterVoice(ch, campSaid);
                    }
                    else
                    {
                        campScene = null; campAnswered = false;
                        if (!C.InCamp(ch)) return;
                        campAsked = "";
                    }
                    return;
                }
                var num = new Rectangle(row.X + ui.U(8), row.Y + ui.U(9), ui.U(16), ui.U(16));
                ui.Rect(num, barred == null ? Kit.GiltDark : Kit.IronDark);
                ui.TextPlainC($"{ci}", num.Center.X, num.Y + ui.U(4), barred == null ? Kit.Parchment : Style.Dim, 1);
                int sw = side == "" ? 0 : ui.TW(side, 1) + ui.U(18);
                int lw = row.Width - ui.U(42) - sw, ls = ui.FitScale(c.Label.ToUpperInvariant(), lw);
                ui.TextFit(c.Label.ToUpperInvariant(), row.X + ui.U(32), row.Y + ui.U(ls == 2 ? 9 : 12), lw, barred == null ? Style.Text : Style.Dim, ls);
                if (side != "") ui.TextR(side, row.Right - ui.U(12), row.Y + ui.U(12), barred != null ? Style.Warn : Kit.Gilt, 1);
                y += ui.U(40);
            }
            return;
        }

        // Player-initiated multi-turn campfire conversations (2-column cards)
        ui.Text("CONVERSE BY THE FIRE", b.X, y, Kit.Gilt, 1);
        y += ui.U(14);
        int cw = (b.Width - ui.U(10)) / 2;
        var chats = C.CompanionChats(ch).ToList();
        for (int i = 0; i < chats.Count; i++)
        {
            var (trig, label, sub, recent) = chats[i];
            var q = new Rectangle(b.X + i % 2 * (cw + ui.U(10)), y + i / 2 * ui.U(42), cw, ui.U(36));
            if (ui.Button(q, "", true))
            {
                if (C.StartCompanionChat(ch, trig) is DialogueRun run)
                {
                    campScene = run; campAnswered = false; campAsked = "";
                    campSaid = C.CompanionTurn(run);
                    campLog.Add((ch.Name.ToUpperInvariant(), campSaid, false));
                    SpeakCharacterVoice(ch, campSaid);
                    return;
                }
            }
            int tagW = recent ? ui.TW("RECENT", 1) + ui.U(14) : 0;
            ui.TextFit(label, q.X + ui.U(10), q.Y + ui.U(7), q.Width - ui.U(20) - tagW, Style.Text, 1);
            if (recent) ui.TextR("RECENT", q.Right - ui.U(10), q.Y + ui.U(7), Style.Dim, 1);
            ui.TextFit(sub, q.X + ui.U(10), q.Y + ui.U(20), q.Width - ui.U(20), Kit.Mul(Kit.Gilt, 0.85f), 1);
        }
        y += (chats.Count + 1) / 2 * ui.U(42) + ui.U(8);

        // Quick-ask pills underneath so every short topic is also one click away
        ui.Text("QUICK QUESTIONS", b.X, y, Style.Dim, 1);
        y += ui.U(13);
        int px = b.X, py = y;
        foreach (var (id, label) in C.TopicsForCompanion(ch).ToList())
        {
            int pw = Math.Min(ui.TW(label, 1) + ui.U(18), b.Width);
            if (px + pw > b.Right) { px = b.X; py += ui.U(26); }
            if (py + ui.U(22) > b.Bottom) break;
            var pill = new Rectangle(px, py, pw, ui.U(22));
            if (ui.Button(pill, ui.Fit(label, pw - ui.U(10)), true, "", campAsked == id))
            {
                campAsked = id;
                campLog.Add(("YOU", label, true));
                campSaid = C.AskCompanion(ch, id);
                campLog.Add((ch.Name.ToUpperInvariant(), campSaid, false));
                SpeakCharacterVoice(ch, campSaid);
            }
            px += pw + ui.U(6);
        }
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
        y += (shown + 3) / 4 * ui.U(26) + ui.U(10);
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
        y += ui.U(6);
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
        y += ui.U(20);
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
