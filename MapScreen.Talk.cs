using Microsoft.Xna.Framework;

namespace Ironfield;

/// The talk screen (docs/archive/LORDS.md LD3): his face large, what you know of him, what he says, and the topics you can raise,
/// each with its odds; checked topics take up to three arguments before you make your case.
sealed partial class MapScreen
{
    Character? talkWith;
    Party? talkParty;
    string talkTopic = "", talkSaid = "";
    readonly List<string> talkArgs = new();
    readonly List<(string Who, string Text, bool IsYou)> talkLog = new();
    PanelKind talkBack = PanelKind.None;
    DialogueRun? talkScene;

    /// Open the talk screen with a character; `back` is the panel LEAVE returns to.
    void OpenTalk(Character ch, PanelKind back)
    {
        talkWith = ch;
        talkParty = back == PanelKind.Encounter ? C.Encounter : null;
        talkTopic = "";
        talkArgs.Clear();
        talkLog.Clear();
        talkBack = back;
        talkScene = back == PanelKind.Encounter && C.Encounter is Party enc && !C.Meeting(enc)
            ? C.StartDialogue(ch, "parley", enc)
            : null;
        talkSaid = talkScene?.Current is DialogueNode dn
            ? C.FormatDialogueText(dn.Text, ch, talkScene.Encounter)
            : C.Greeting(ch);
        talkLog.Add((ch.Name, talkSaid, false));
        panel = PanelKind.Talk;
        note = "";
        SpeakCharacterVoice(ch, talkSaid, talkScene?.Current?.Mood);
    }

    /// Open a multi-turn parley with any encountered party (lord, bandit, caravan, monster).
    void OpenParley(Party enc)
    {
        var run = C.StartPartyParley(enc);
        if (run == null) return;
        talkWith = run.Speaker;
        talkParty = enc;
        talkTopic = "";
        talkArgs.Clear();
        talkLog.Clear();
        talkBack = PanelKind.Encounter;
        talkScene = run;
        talkSaid = run.Current is DialogueNode dn
            ? C.FormatDialogueText(dn.Text, run.Speaker, enc)
            : "";
        talkLog.Add((run.Speaker.Name, talkSaid, false));
        panel = PanelKind.Talk;
        note = "";
        if (run.Speaker.Id > 0) SpeakCharacterVoice(run.Speaker, talkSaid, run.Current?.Mood);
    }

    void SpeakCharacterVoice(Character ch, string line, string? moodHint = null)
    {
        var profile = VoiceProfile.ForCharacter(ch, C.CultureOfCharacter(ch));
        AudioEngine.Current?.Speak(profile, line, C.VoiceMoodOf(ch, moodHint), pan: 0, volume: 0.95f, priority: true, maxWords: 12);
    }

    void LeaveTalk()
    {
        talkWith = null;
        talkParty = null;
        talkScene = null;
        talkLog.Clear();
        AudioEngine.Current?.StopVoices();
        if (talkBack == PanelKind.Encounter && C.Encounter is Party e)
        {
            if (C.Meeting(e)) { C.Part(); panel = PanelKind.None; }
            else panel = PanelKind.Encounter;
        }
        else panel = talkBack == PanelKind.Encounter ? PanelKind.None : talkBack;
        note = "";
    }

    static Color StanceColor(string stance) => stance.ToUpperInvariant() switch
    {
        "BOLD" => Style.Foe,
        "HONOURABLE" => Kit.Gilt,
        "SLY" => new Color(110, 165, 220),
        "BLUNT" => new Color(165, 170, 180),
        _ => Style.Dim,
    };

    void TalkPanel()
    {
        if (talkWith is not Character ch || ch.Dead) { LeaveTalk(); return; }
        if (talkScene?.Scene.Context == "parley" && talkParty is Party pe && talkScene.Current is DialogueNode pnode)
        {
            ParleyOnField(ch, pe, pnode);
            return;
        }
        var r = Modal(920, 540, "TALK", Kit.Gilt);
        int lx = r.X + ui.U(24), ly = r.Y + ui.U(46), lw = ui.U(220);
        // Left: speaker card.
        lx += (lw - ui.U(192)) / 2; lw = ui.U(192);
        int y = ly + ui.U(248);
        ui.Face(PortraitPainter.Of(C, ch), new Rectangle(lx, ly, ui.U(192), ui.U(240)));
        ui.Text(ui.Fit(ch.Name.ToUpperInvariant(), lw), lx, y, Style.Text, 1); y += ui.U(13);
        string house = C.HouseOf(ch) is House h ? h.Name.ToUpperInvariant() : "";
        string realm = ch.Faction >= 0 && ch.Faction < C.FactionNames.Length ? C.FactionNames[ch.Faction].ToUpperInvariant() : "";
        ui.Text(ui.Fit((house != "" ? house + ", " : "") + realm, lw), lx, y, Style.Dim, 1); y += ui.U(13);
        ui.Text(ui.Fit(string.Join(", ", ch.Traits).ToUpperInvariant() + $"  AGE {ch.Age}", lw), lx, y, Style.Dim, 1); y += ui.U(15);
        float op = C.OpinionOfYou(ch);
        y += ui.U(2);
        var oc = new Rectangle(lx, y, ui.Chip(lx, y, $"{Regard(op)} ({op:+0;-0;0})", OpinionColor(op), "heart"), ui.U(13));
        if (ui.Hover(oc))
        {
            var why = C.MemoriesOf(ch, C.Me).Take(4).Select(m => $"{m.What.ToUpperInvariant()} ({m.Weight:+0;-0})").ToList();
            foreach (var extra in new[] { C.FamilyLine(ch), C.BondsLine(ch) }.Where(l => l != "")) why.Add(extra.ToUpperInvariant());
            note = $"THINKS {OpinionWord(op)} OF YOU" + (why.Count > 0 ? ": " + string.Join(". ", why) : ".");
        }
        y += ui.U(21);
        foreach (var line in new[] { ch.WantKnown && ch.Want != "" ? "WANTS: " + C.WantText(ch) : "" }.Where(l => l != ""))
            foreach (var w in ui.Wrap(line.ToUpperInvariant(), lw).Take(2)) { if (y > r.Bottom - ui.U(70)) break; ui.Text(w, lx, y, Kit.Gilt, 1); y += ui.U(12); }

        // Right: what he says, and either a hall dialogue scene or council topics.
        int rx = lx + lw + ui.U(24), rw = r.Right - ui.U(24) - rx, ry = ly;
        if (talkScene?.Current is DialogueNode dnode)
        {
            var curLines = ui.Wrap(talkSaid, rw - ui.U(26), 2).Take(3).ToList();
            int cardH = Math.Max(ui.U(58), curLines.Count * ui.U(19) + ui.U(18));
            ui.Rect(new Rectangle(rx, ry, rw, cardH), Color.White * 0.05f);
            ui.Rect(new Rectangle(rx, ry, ui.U(3), cardH), Kit.Gilt);
            int ty = ry + ui.U(10);
            foreach (var w in curLines) { ui.Text(w, rx + ui.U(14), ty, Style.Text, 2); ty += ui.U(19); }
            ry += cardH + ui.U(12);
            ry = DrawParleyChoices(ch, null, dnode, rx, ry, rw);
            Note(r);
            if (ui.Button(new Rectangle(r.Right - ui.U(110), r.Bottom - ui.U(40), ui.U(90), ui.U(28)), "LEAVE")) LeaveTalk();
            return;
        }

    /// Parley on the Field: looking across at the enemy army on the live 2.5D field, with a grounded bottom band.
    void ParleyOnField(Character ch, Party pe, DialogueNode dnode)
    {
        modalIn = 1;
        ui.Block(new Rectangle(0, 0, ui.W, ui.H));
        if (encStage == null || encMen.Count == 0)
        {
            ui.Rect(new Rectangle(0, 0, ui.W, ui.H), Kit.IronDark);
        }
        else
        {
            var l = CampLook();
            var c = ColoursOf(l);
            float t = Ui.Instant ? 3.2f : Environment.TickCount64 / 1000f;
            var (ground, layout) = C.FieldOf(pe);
            var weather = C.WeatherFor(pe);
            float s0 = ui.S;
            try { FieldScene(pe, l, c, ground, layout, t); }
            finally { ui.S = s0; }
            if (encStage.Texture != null) ui.Sb.Draw(encStage.Texture, new Rectangle(0, 0, ui.W, ui.H), Color.White);
            ui.S = EncPixel;
            try { FieldWeather(l, c, weather, t); }
            finally { ui.S = s0; }
            ui.Vignette(0.32f);
            ui.VGrad(new Rectangle(0, 0, ui.W, ui.U(120)), Color.Black * 0.68f, Color.Black * 0f, 2);
        }

        Color accent = !C.Meeting(pe) ? Style.Foe : Kit.Gilt;

        // Top-left: compact speaker / enemy force plate.
        int cardW = Math.Min(ui.U(320), ui.W / 3);
        var sc = new Rectangle(ui.U(14), ui.U(12), cardW, ui.U(86));
        ui.PlateBody(sc, accent, 1, 0.90f);
        var face = new Rectangle(sc.X + ui.U(8), sc.Y + ui.U(7), ui.U(62), ui.U(72));
        ui.Rect(face, Color.Black * 0.45f);
        if (ch.Id > 0) ui.Face(PortraitPainter.Of(C, ch), face);
        else if (pe.Companies.FirstOrDefault()?.Type is UnitType ut) ui.Portrait(ut, face, palette: Style.PaletteOf(C.SideOf(pe)));
        int tx = face.Right + ui.U(10), tw = sc.Right - tx - ui.U(10);
        string whoName = ch.Id > 0 ? ch.Name.ToUpperInvariant() : pe.Name.ToUpperInvariant();
        int ns = ui.FitScale(whoName, tw);
        ui.TextFit(whoName, tx, sc.Y + ui.U(ns == 2 ? 7 : 10), tw, PartyColor(pe), ns);
        string sub = ch.Id > 0 && C.HouseOf(ch) is House hh
            ? $"{hh.Name}, {(ch.Faction >= 0 && ch.Faction < C.FactionNames.Length ? C.FactionNames[ch.Faction] : "")}".ToUpperInvariant()
            : Allegiance(pe);
        ui.TextFit(sub, tx, sc.Y + ui.U(26), tw, Style.Dim, 1);
        ui.TextFit($"{pe.Men} MEN" + (ch.Id > 0 && ch.Traits.Count > 0 ? "  ·  " + string.Join(", ", ch.Traits).ToUpperInvariant() : ""), tx, sc.Y + ui.U(40), tw, Style.Text, 1);
        if (ch.Id > 0)
        {
            float op = C.OpinionOfYou(ch);
            var oc = new Rectangle(tx, sc.Y + ui.U(56), ui.Chip(tx, sc.Y + ui.U(56), $"{Regard(op)} ({op:+0;-0;0})", OpinionColor(op), "heart"), ui.U(13));
            if (ui.Hover(oc))
            {
                var why = C.MemoriesOf(ch, C.Me).Take(3).Select(m => $"{m.What.ToUpperInvariant()} ({m.Weight:+0;-0})").ToList();
                note = $"THINKS {OpinionWord(op)} OF YOU" + (why.Count > 0 ? ": " + string.Join(". ", why) : ".");
            }
        }

        // Top-right: compact player purse & standing pill for visual balance.
        int rwPill = ui.U(220);
        var pr = new Rectangle(ui.W - ui.U(14) - rwPill, ui.U(12), rwPill, ui.U(54));
        ui.PlateBody(pr, Style.Friendly, 1, 0.86f);
        ui.TextFit("YOUR COMPANY", pr.X + ui.U(10), pr.Y + ui.U(8), rwPill - ui.U(20), Style.Friendly, 1);
        ui.TextFit($"{C.S.Gold:0} CROWNS  ·  {C.Player.Men} MEN", pr.X + ui.U(10), pr.Y + ui.U(22), rwPill - ui.U(20), Kit.Gilt, 1);
        ui.TextFit($"CHARM {C.Skill("Charm"):0}  ·  LEAD {C.Skill("Leadership"):0}", pr.X + ui.U(10), pr.Y + ui.U(36), rwPill - ui.U(20), Style.Dim, 1);

        // Top-center: slim Parley header + skill-check outcome pill if one just rolled.
        ui.Ribbon(ui.W / 2, ui.U(10), "PARLEY", Kit.Mul(accent, 0.72f));
        var look = CampLook();
        string hour = look.Night ? "NIGHT" : look.Dusk ? "DUSK" : "DAY";
        TextOnDark($"{C.BattleName(C.Player.Pos).ToUpperInvariant()}  ·  {hour}", ui.W / 2, ui.U(36), Style.Text * 0.85f, 1);
        if (talkScene!.LastCheckSkill != "")
        {
            bool ok = talkScene.LastCheckPassed;
            string pillText = $"{talkScene.LastCheckSkill.ToUpperInvariant()} {(ok ? "SUCCESS" : "FAILED")} ({Campaign.OddsWord(talkScene.LastCheckOdds)})";
            int pw = ui.TW(pillText, 1) + ui.U(18);
            var pill = new Rectangle(ui.W / 2 - pw / 2, ui.U(52), pw, ui.U(16));
            Color pc = ok ? Style.Ok : Style.Bad;
            ui.Rect(pill, pc * 0.24f);
            ui.Frame(pill, pc * 0.78f, ui.U(1));
            ui.TextC(pillText, pill.Center.X, pill.Y + ui.U(3), pc, 1);
        }

        // Bottom: grounded parley band (VGrad scrim + Divider, 820px readable measure).
        int trayW = Math.Min(ui.U(820), ui.W - ui.U(64));
        int rx = (ui.W - trayW) / 2, pad = ui.U(12), innerW = trayW - 2 * pad;
        var hist = talkLog.Count > 1
            ? talkLog.Skip(Math.Max(0, talkLog.Count - 2)).Take(talkLog.Count - 1).ToList()
            : new List<(string Who, string Text, bool IsYou)>();
        int histH = hist.Sum(x => ui.Wrap(x.Text, innerW - ui.U(96), 1).Take(2).Count() * ui.U(12) + ui.U(8) + ui.U(4));
        var curLines = ui.Wrap(talkSaid, innerW - ui.U(24), 2).Take(3).ToList();
        int cardH = ui.U(16) + curLines.Count * ui.U(18) + ui.U(12);
        List<string>? ijLines = null;
        int ijH = 0;
        if (dnode.Interject is DialogueInterject ij)
        {
            string ijText = C.FormatDialogueText(ij.Text, ch, pe);
            ijLines = ui.Wrap(ijText, innerW - ui.U(86), 1).Take(2).ToList();
            ijH = ijLines.Count * ui.U(13) + ui.U(12) + ui.U(6);
        }
        int choicesH = dnode.Choices.Count * ui.U(37);
        int trayH = pad + histH + cardH + ui.U(6) + ijH + choicesH + ui.U(32);
        int trayY = ui.H - trayH - ui.U(8);

        // Grounded dark gradient scrim + subtle top divider (matches ChoiceBar in Encounter.cs).
        ui.VGrad(new Rectangle(0, trayY - ui.U(44), ui.W, ui.H - trayY + ui.U(44)), Color.Black * 0f, Color.Black * 0.90f, 2);
        ui.Rect(new Rectangle(rx, trayY, trayW, trayH), new Color(12, 14, 20) * 0.78f);
        ui.Divider(ui.W / 2 - ui.U(320), trayY, ui.U(640), Kit.Mul(accent, 0.75f));

        int cx = rx + pad, cy = trayY + pad;
        foreach (var (who, line, isYou) in hist)
        {
            var wrapped = ui.Wrap(line, innerW - ui.U(96), 1).Take(2).ToList();
            int lh = wrapped.Count * ui.U(12) + ui.U(8);
            ui.Rect(new Rectangle(cx, cy, innerW, lh), (isYou ? Kit.Gilt : Color.White) * 0.03f);
            ui.Rect(new Rectangle(cx, cy, ui.U(2), lh), isYou ? Kit.Gilt * 0.55f : Style.Dim * 0.45f);
            ui.Text(who.ToUpperInvariant(), cx + ui.U(8), cy + ui.U(4), isYou ? Kit.Gilt * 0.85f : Style.Dim, 1);
            int wy = cy + ui.U(4);
            foreach (var w in wrapped) { ui.Text(w, cx + ui.U(86), wy, Style.Dim, 1); wy += ui.U(12); }
            cy += lh + ui.U(4);
        }

        // Speaker-attributed quote card.
        ui.Rect(new Rectangle(cx, cy, innerW, cardH), Color.White * 0.05f);
        ui.Rect(new Rectangle(cx, cy, ui.U(3), cardH), accent);
        ui.Text(whoName, cx + ui.U(12), cy + ui.U(5), PartyColor(pe), 1);
        int ty = cy + ui.U(18);
        foreach (var w in curLines) { ui.Text(w, cx + ui.U(12), ty, Style.Text, 2); ty += ui.U(18); }
        cy += cardH + ui.U(6);

        if (ijLines != null)
        {
            int ih = ijLines.Count * ui.U(13) + ui.U(12);
            ui.Rect(new Rectangle(cx, cy, innerW, ih), new Color(36, 52, 70) * 0.55f);
            ui.Rect(new Rectangle(cx, cy, ui.U(3), ih), new Color(110, 165, 220));
            ui.Text("SERGEANT", cx + ui.U(12), cy + ui.U(6), new Color(130, 185, 240), 1);
            int iy = cy + ui.U(6);
            foreach (var w in ijLines) { ui.Text(w, cx + ui.U(82), iy, new Color(200, 222, 245), 1); iy += ui.U(13); }
            cy += ih + ui.U(6);
        }

        DrawParleyChoices(ch, pe, dnode, cx, cy, innerW);
        string footerHint = note != "" ? note : "[1-" + dnode.Choices.Count + "] CHOOSE  ·  [ESC] LEAVE";
        ui.TextFit(footerHint, cx, trayY + trayH - ui.U(22), innerW - ui.U(110), note != "" ? Style.Warn : Style.Dim, 1);
        if (ui.Button(new Rectangle(rx + trayW - pad - ui.U(90), trayY + trayH - ui.U(28), ui.U(90), ui.U(24)), "LEAVE")
            || Pressed(Microsoft.Xna.Framework.Input.Keys.Escape))
            LeaveTalk();
    }

    int DrawParleyChoices(Character ch, Party? pe, DialogueNode dnode, int rx, int ry, int rw)
    {
        for (int n = 0; n < dnode.Choices.Count; n++)
        {
            var choice = dnode.Choices[n];
            string? cant = C.CannotChooseDialogue(choice, talkScene!.Encounter ?? C.Encounter, ch);
            string label = C.FormatDialogueText(choice.Label, ch, talkScene.Encounter);
            int cost = C.DialogueGoldCost(choice, talkScene.Encounter ?? C.Encounter);
            float odds = choice.SkillCheck != "" ? C.DialogueSkillOdds(choice) : 0f;

            var cb = new Rectangle(rx, ry, rw, ui.U(32));
            bool pressed = ui.Button(cb, "", cant == null) || (cant == null && n < 9 && Pressed(Microsoft.Xna.Framework.Input.Keys.D1 + n));
            if (pressed)
            {
                talkLog.Add(("YOU", label, true));
                string act = C.ChooseDialogue(talkScene, choice);
                if (act == "start_duel" && (talkScene.Encounter ?? C.Encounter) is Party foe && C.CannotChallenge(foe) == null)
                {
                    talkScene = null; talkWith = null; talkParty = null; panel = PanelKind.None; speed = 0;
                    OnBattle?.Invoke(C.PrepareDuel(foe));
                    return ry;
                }
                if (act == "resolve_peace") { C.Part(); LeaveTalk(); return ry; }
                if (act == "back_to_encounter") { LeaveTalk(); return ry; }
                if (act == "to_topics") { talkScene = null; return ry; }
                if (talkScene.Current is DialogueNode nextNode)
                {
                    talkSaid = C.FormatDialogueText(nextNode.Text, ch, talkScene.Encounter);
                    talkLog.Add((ch.Id > 0 ? ch.Name : pe?.Name ?? ch.Name, talkSaid, false));
                    if (ch.Id > 0) SpeakCharacterVoice(ch, talkSaid, nextNode.Mood);
                }
                return ry;
            }

            int cx = cb.X + ui.U(8);
            // Keycap numeral [1]..[4]
            var cap = new Rectangle(cx, cb.Y + ui.U(8), ui.U(16), ui.U(16));
            ui.Rect(cap, cant == null ? Kit.Gilt * 0.25f : Color.White * 0.05f);
            ui.Frame(cap, cant == null ? Kit.Gilt * 0.65f : Style.Dim * 0.35f, ui.U(1));
            ui.TextC($"{n + 1}", cap.Center.X, cap.Y + ui.U(3), cant == null ? Kit.Gilt : Style.Dim, 1);
            cx += ui.U(22);

            if (choice.Stance != "")
            {
                Color sc = StanceColor(choice.Stance);
                int sw = ui.Chip(cx, cb.Y + ui.U(9), choice.Stance.ToUpperInvariant(), cant == null ? sc : Style.Dim);
                cx += sw + ui.U(8);
            }

            // Right-aligned visual odds bar or action/trait/cost badge
            int rightUsed = ui.U(10);
            if (choice.SkillCheck != "")
            {
                string word = Campaign.OddsWord(odds);
                string test = $"TESTS {choice.SkillCheck.ToUpperInvariant()}";
                int barW = ui.U(46), wordW = ui.TW(word, 1), testW = ui.TW(test, 1);
                int totalW = testW + ui.U(8) + barW + ui.U(8) + wordW;
                int bx = cb.Right - totalW - ui.U(10), by = cb.Y + ui.U(10);
                Color oc = odds >= 0.65f ? Style.Ok : odds >= 0.4f ? Style.Warn : Style.Bad;
                ui.Text(test, bx, by, Style.Dim, 1);
                var bar = new Rectangle(bx + testW + ui.U(8), by + ui.U(2), barW, ui.U(7));
                ui.Rect(bar, Color.White * 0.12f);
                ui.Rect(new Rectangle(bar.X, bar.Y, Math.Max(ui.U(3), (int)(barW * odds)), bar.Height), oc);
                ui.Frame(bar, Color.White * 0.3f, ui.U(1));
                ui.Text(word, bar.Right + ui.U(8), by, oc, 1);
                rightUsed = totalW + ui.U(18);
            }
            else
            {
                string badge = choice.RequiresTrait != "" ? choice.RequiresTrait.ToUpperInvariant()
                    : choice.SpeakerTrait != "" ? choice.SpeakerTrait.ToUpperInvariant()
                    : cost > 0 ? $"{cost} CROWNS"
                    : choice.RequiresDuel || choice.Action == "start_duel" ? "DUEL"
                    : choice.Action == "resolve_peace" ? "PEACE"
                    : choice.Action == "back_to_encounter" ? "FIGHT" : "";
                if (badge != "")
                {
                    Color bc = choice.RequiresTrait != "" || choice.SpeakerTrait != "" ? (cant == null ? Kit.Gilt : Style.Dim)
                        : cost > 0 ? (cant == null ? Kit.Gilt : Style.Bad)
                        : choice.Action == "resolve_peace" ? Style.Ok : Style.Foe;
                    int bw = ui.TW(badge, 1);
                    ui.Text(badge, cb.Right - bw - ui.U(10), cb.Y + ui.U(10), bc, 1);
                    rightUsed = bw + ui.U(18);
                }
            }

            int avail = cb.Right - cx - rightUsed;
            ui.Text(ui.Fit(label, avail, 1), cx, cb.Y + ui.U(10), cant == null ? Style.Text : Style.Dim, 1);
            if (ui.Hover(cb) && cant != null) note = cant;
            ry += ui.U(38);
        }
        return ry;
    }

        ui.Rect(new Rectangle(rx, ry, rw, ui.U(64)), Color.White * 0.04f);
        int tty = ry + ui.U(8);
        ui.Rect(new Rectangle(rx, ry, ui.U(3), ui.U(64)), Kit.Gilt);
        foreach (var w in ui.Wrap(talkSaid, rw - ui.U(24), 2).Take(3)) { ui.Text(w, rx + ui.U(14), tty, Style.Text, 2); tty += ui.U(18); }
        ry += ui.U(76);
        string group = "";
        int bx = rx, bw = (rw - ui.U(16)) / 3, bh = ui.U(24);
        foreach (var t in C.TopicsFor(ch))
        {
            if (t.Group != group)
            {
                if (group != "") { ry += bh + ui.U(6); bx = rx; }
                group = t.Group;
                ui.Text(group, rx, ry, Style.Dim, 1);
                ry += ui.U(12);
            }
            if (bx + bw > rx + rw + 1) { bx = rx; ry += bh + ui.U(4); }
            var b = new Rectangle(bx, ry, bw, bh);
            string? why = C.CannotAsk(ch, t.Id);
            if (ui.Button(b, t.Label, why == null, "", talkTopic == t.Id))
            {
                if (C.Odds(ch, t.Id) < 1) { talkTopic = t.Id; talkArgs.Clear(); }
                else Speak(ch, t.Id);
            }
            if (ui.Hover(b)) note = (why ?? t.Text).ToUpperInvariant();
            bx += bw + ui.U(8);
        }
        ry += bh + ui.U(12);
        var barred = C.TopicsFor(ch).Select(t => C.CannotAsk(ch, t.Id)).ToList();
        if (barred.Count > 0 && barred.All(w => w != null))
        {
            string why = barred.GroupBy(w => w).OrderByDescending(g => g.Count()).First().Key!;
            string pron = ch.Female ? "SHE" : "HE";
            foreach (var w in ui.Wrap($"{pron} WILL NOT HEAR YOU: " + why.ToUpperInvariant(), rw)) { ui.Text(w, rx, ry, Style.Warn, 1); ry += ui.U(12); }
        }
        if (talkTopic != "" && C.CannotAsk(ch, talkTopic) == null) Arguments(ch, rx, ry, rw);
        Note(r);
        if (ui.Button(new Rectangle(r.X + r.Width / 2 - ui.U(90), r.Bottom - ui.U(40), ui.U(180), ui.U(30)), "LEAVE")) LeaveTalk();
    }

    /// The case for a checked topic: argument chips (each shows what it adds), the odds, and MAKE YOUR CASE.
    void Arguments(Character ch, int x, int y, int w)
    {
        ui.Text($"{Campaign.TopicOf(talkTopic).Label}: BRING UP TO THREE ARGUMENTS", x, y, Kit.Gilt, 1);
        y += ui.U(14);
        int cw = (w - ui.U(5 * 6)) / 6;
        for (int i = 0; i < Campaign.Arguments.Length; i++)
        {
            string a = Campaign.Arguments[i];
            float add = C.ArgumentWeight(ch, talkTopic, a);
            bool on = talkArgs.Contains(a), can = on || talkArgs.Count < 3;
            if (a == "promise" && !(ch.WantKnown && ch.Want != "" && ch.Promise == "")) can = false;
            if (a == "gold" && C.S.Gold < 100) can = false;
            var b = new Rectangle(x + i * (cw + ui.U(6)), y, cw, ui.U(22));
            if (ui.Button(b, a.ToUpperInvariant(), can, "", on)) { if (on) talkArgs.Remove(a); else talkArgs.Add(a); }
            if (ui.Hover(b)) note = a switch
            {
                "gold" => "OFFER 100 CROWNS. SPENT WHATEVER HE SAYS.",
                "promise" => "PROMISE TO HELP WHAT HE WANTS. BREAK IT AND HE WILL KNOW.",
                "fear" => "REMIND HIM HOW STRONG YOU ARE.",
                _ => $"APPEAL TO HIS {a.ToUpperInvariant()}.",
            } + $" ({add * 100:+0;-0;0}%)";
        }
        y += ui.U(30);
        float odds = C.Odds(ch, talkTopic, talkArgs);
        ui.Text($"CHANCE: {odds * 100:0}%", x, y + ui.U(6), odds >= 0.6f ? Style.Ok : odds >= 0.3f ? Style.Warn : Style.Bad, 2);
        if (ui.Button(new Rectangle(x + w - ui.U(180), y, ui.U(180), ui.U(28)), "MAKE YOUR CASE")) Speak(ch, talkTopic);
    }

    void Speak(Character ch, string topic)
    {
        var (ok, line) = C.Say(ch, topic, talkArgs.ToList());
        talkSaid = line == "" ? (ok ? "Very well." : "No.") : line;
        SpeakCharacterVoice(ch, talkSaid, ok ? "warm" : "hostile");
        talkTopic = "";
        talkArgs.Clear();
        note = ok ? "" : "HE REFUSES.";
        // A threat that worked, or peace made, ends the meeting.
        if (C.Encounter == null && talkBack == PanelKind.Encounter) { talkBack = PanelKind.None; }
        else if (C.Encounter is Party e && !C.Hostile(C.Player, e) && !C.Meeting(e)) { C.Part(); talkBack = PanelKind.None; }
    }

    /// A town's or castle's HALL (LD5): who is there in a row of portraits, the holder first, each with TALK; in your own
    /// hall, a feast for the lords around.
    void HallTab(Settlement s, Rectangle body)
    {
        var folk = C.HallFolk(s);
        int x = body.X, y = body.Y, cw = ui.U(112), ch = ui.U(196);
        string holder = s.Owner == C.Player.Id ? "YOUR HALL" : C.HolderOf(s) is Character h ? $"THE HALL OF {h.Name.ToUpperInvariant()}" : "THE REALM'S HALL";
        ui.Text(holder, x, y, Kit.Gilt, 1);
        y += ui.U(16);
        if (folk.Count == 0) { ui.Text("THE HALL IS EMPTY: ITS LORDS ARE IN THE FIELD.", x, y + ui.U(4), Style.Dim, 1); y += ui.U(24); }
        foreach (var p in folk)
        {
            if (x + cw > body.Right) break;
            var card = new Rectangle(x, y, cw - ui.U(8), ch);
            TownRow(card);
            ui.Face(PortraitPainter.Of(C, p), new Rectangle(card.X + ui.U(4), card.Y + ui.U(4), card.Width - ui.U(8), ui.U(120)));
            ui.Text(ui.Fit(p.Name.ToUpperInvariant(), card.Width - ui.U(8)), card.X + ui.U(4), card.Y + ui.U(130), Style.Text, 1);
            float op = C.OpinionOfYou(p);
            ui.Text(p.Kind == "kin" ? ui.Fit(C.HouseOf(p)?.Name.ToUpperInvariant() ?? "", card.Width - ui.U(8)) : $"{p.Age}  {OpinionWord(op)}", card.X + ui.U(4), card.Y + ui.U(143), p.Kind == "kin" ? Style.Dim : OpinionColor(op), 1);
            var tb = new Rectangle(card.X + ui.U(4), card.Bottom - ui.U(28), card.Width - ui.U(8), ui.U(24));
            string? why = C.CannotTalk(p);
            if (ui.Button(tb, "TALK", why == null)) { OpenTalk(p, PanelKind.Settlement); return; }
            if (ui.Hover(card)) note = (C.FamilyLine(p) is { Length: > 0 } f ? f + ". " : "").ToUpperInvariant() + (C.Suitor(p) ? "UNWED: YOU MAY COURT HER." : "");
            x += cw;
        }
        if (s.Owner != C.Player.Id) return;
        // A feast for the lords around (LD5).
        var row = new Rectangle(body.X, body.Bottom - ui.U(38), body.Width, ui.U(34));
        TownRow(row);
        var guests = C.FeastGuests(s);
        ui.Text(ui.Fit($"FEAST THE LORDS: {guests.Count} WOULD COME. THEY THINK BETTER OF YOU; RIVALS AT ONE TABLE MAY QUARREL.", row.Width - ui.U(220)), row.X + ui.U(8), row.Y + ui.U(12), Kit.Parchment, 1);
        string? cant = C.CannotHoldFeast(s);
        var fb = new Rectangle(row.Right - ui.U(200), row.Y + ui.U(5), ui.U(194), ui.U(24));
        if (ui.Button(fb, "HOLD A FEAST", cant == null, $"{C.HallFeastPrice(s)} CROWNS")) note = C.HoldFeast(s) ?? "THE LORDS FEAST IN YOUR HALL";
        if (cant != null && ui.Hover(fb)) note = cant;
    }
}
