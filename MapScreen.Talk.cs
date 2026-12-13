using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Ironfield;

/// The audience (docs/pre-demo/AUDIENCE.md): every talk, with lords, kin, knights, prisoners and the parties you parley with. The
/// place is painted full screen with the speaker standing in it (MapScreen.Audience.Hall.cs); on the right who they are, what is
/// between you, what they say and what you might answer, as spoken lines. The rules are Campaign/Audience.cs, Talk.cs, Favours.cs.
sealed partial class MapScreen
{
    Character? talkWith;
    Party? talkParty;
    string talkMenu = "", talkSaid = "", talkYou = "";
    PanelKind talkBack = PanelKind.None;
    DialogueRun? talkScene;
    Campaign.Answer? talkAnswer;
    /// When the line now on screen began (it is written out as it is spoken), and when the last answer came.
    float talkAt;
    /// The talk was opened from the hall's own view, to which it returns.
    bool talkFromHall;

    void BeginTalk(Character ch, PanelKind back, Party? party)
    {
        talkWith = ch; talkParty = party; talkBack = back;
        talkMenu = talkYou = ""; talkAnswer = null; note = "";
        panel = PanelKind.Talk;
        C.TalkMark = null;
        if (back != PanelKind.Talk) { talkFromHall = false; hallAt = party == null && C.PartyById(ch.PartyId) is not { Captive: true } ? C.InHall(ch) : null; }
    }

    /// Open the audience with a character; `back` is the panel LEAVE returns to.
    void OpenTalk(Character ch, PanelKind back)
    {
        BeginTalk(ch, back, back == PanelKind.Encounter ? C.Encounter : null);
        talkScene = talkParty is Party enc && !C.Meeting(enc) ? C.StartDialogue(ch, "parley", enc) : C.CourtScene(ch);
        SayLine(talkScene?.Current is DialogueNode n ? C.FormatDialogueText(n.Text.In(C.CultureOfCharacter(ch)), ch, talkScene.Encounter) : C.Greeting(ch), talkScene?.Current?.Mood);
    }

    /// Open a multi-turn parley with any encountered party (lord, bandit, caravan, monster).
    void OpenParley(Party enc)
    {
        if (C.StartPartyParley(enc) is not DialogueRun run) return;
        BeginTalk(run.Speaker, PanelKind.Encounter, enc);
        talkScene = run;
        SayLine(run.Current is DialogueNode n ? C.FormatDialogueText(n.Text.In(C.CultureOfCharacter(run.Speaker)), run.Speaker, enc) : "", run.Current?.Mood);
    }

    /// Step into a place's hall to see who is there.
    void OpenHall(Settlement s)
    {
        hallAt = s; talkWith = null; talkParty = null; talkScene = null; talkFromHall = false; talkBack = PanelKind.Settlement; panel = PanelKind.Talk; note = "";
    }

    bool Someone(Character ch) => C.CharacterById(ch.Id) == ch;

    void SayLine(string line, string? mood)
    {
        talkSaid = line; talkAt = Ui.Now;
        if (line != "" && talkWith is Character ch && Someone(ch)) SpeakCharacterVoice(ch, line, mood);
    }

    void SpeakCharacterVoice(Character ch, string line, string? moodHint = null)
    {
        var profile = VoiceProfile.ForCharacter(ch);
        AudioEngine.Current?.Speak(profile, line, C.VoiceMoodOf(ch, moodHint), pan: 0, volume: 0.95f, priority: true, maxWords: 18);
    }

    void LeaveTalk()
    {
        AudioEngine.Current?.StopVoices();
        talkWith = null; talkParty = null; talkScene = null; talkAnswer = null; note = "";
        if (talkFromHall && hallAt != null) { talkFromHall = false; talkBack = PanelKind.Settlement; return; }
        hallAt = null;
        if (talkBack == PanelKind.Encounter && C.Encounter is Party e)
        {
            if (C.Meeting(e)) { C.Part(); panel = PanelKind.None; }
            else panel = PanelKind.Encounter;
        }
        else panel = talkBack == PanelKind.Encounter ? PanelKind.None : talkBack;
        if (panel == PanelKind.Settlement) tab = "";
    }

    void TalkPanel()
    {
        modalIn = 1;
        ui.Block(new Rectangle(0, 0, ui.W, ui.H));
        float t = Ui.Instant ? 3.2f : Environment.TickCount64 / 1000f;
        if (talkWith == null && hallAt != null) { HallScene(t); HallView(hallAt, t); return; }
        if (talkWith is not Character ch || ch.Dead) { LeaveTalk(); return; }
        if (hallAt != null) HallScene(t);
        else if (TalkGround is Party ground) FieldTalkScene(ground, t);
        else ui.Rect(new Rectangle(0, 0, ui.W, ui.H), Kit.IronDark);
        Audience(ch);
    }

    static Color StanceColor(string stance) => stance.ToUpperInvariant() switch
    {
        "BOLD" => Style.Foe, "HONOURABLE" => Kit.Gilt, "SLY" => new Color(110, 165, 220), "BLUNT" => new Color(165, 170, 180), _ => Style.Dim,
    };

    /// One answer on the screen, whatever it came from (a scene's choice or a reply).
    sealed record Line(string Words, string Tag, Color TagColor, string Hint, string Why, float Odds, Action Do);

    List<Line> TalkLinesNow(Character ch)
    {
        var list = new List<Line>();
        if (talkScene?.Current is DialogueNode node)
        {
            var enc = talkScene.Encounter ?? C.Encounter;
            foreach (var c in node.Choices)
            {
                int cost = C.DialogueGoldCost(c, enc);
                string tag = c.RequiresTrait != "" ? c.RequiresTrait : c.SpeakerTrait != "" ? c.SpeakerTrait : cost > 0 ? $"{cost} crowns" : c.Action switch { "start_duel" => "duel", "resolve_peace" => "peace", "back_to_encounter" => "fight", _ => c.RequiresDuel ? "duel" : c.Stance };
                var col = c.Action switch { "resolve_peace" => Style.Ok, "back_to_encounter" or "start_duel" => Style.Foe, _ => cost > 0 ? Kit.Gilt : StanceColor(c.Stance) };
                list.Add(new(C.FormatDialogueText(c.Label.In(C.CaptainPeople), ch, talkScene.Encounter), tag.ToUpperInvariant(), col, c.SkillCheck != "" ? $"TESTS YOUR {c.SkillCheck.ToUpperInvariant()}." : "",
                    C.CannotChooseDialogue(c, enc, ch) ?? "", c.SkillCheck != "" ? C.DialogueSkillOdds(c) : -1, () => Choose(ch, c)));
            }
            return list;
        }
        foreach (var r in C.Replies(ch, talkMenu))
        {
            var col = r.Why != "" ? Style.Dim : r.Topic is "insult" or "demand" ? Style.Foe : r.Id is "favour" || Campaign.FavourTopics.Contains(r.Topic) || r.Topic is "deal" or "free" ? Kit.Gilt : new Color(150, 176, 196);
            list.Add(new(r.Words, r.Tag, col, r.Brings.ToUpperInvariant(), r.Why, r.Odds, () => Reply(ch, r)));
        }
        if (talkMenu == "" && ch.Kind == "lord" && C.KnownSecretsOf(ch).FirstOrDefault(s => !s.Spent) is Secret sec)
        {
            list.Add(new($"I know of your {Campaign.SecretKindWord(sec.Kind).ToLowerInvariant()}. Keep it quiet by owing me a favour.", "BLACKMAIL", Style.Bad,
                "SPEND SECRET: +1 FAVOUR OWED TO YOU, -14 REGARD.", "", -1, () =>
                {
                    talkYou = $"I know of your {Campaign.SecretKindWord(sec.Kind).ToLowerInvariant()}. You owe me a favour.";
                    string? err = C.BlackmailFavour(sec);
                    talkAnswer = new(err == null, err ?? "HE OWES YOU A FAVOUR", "LEVERAGE", new() { ("REGARD -14", -14) });
                    SayLine(err ?? "Keep your voice down. You have your favour — now let it lie.", "cold");
                }));
        }
        if (talkMenu == "" && hallAt != null && C.OpenGatheringAt(hallAt, GatheringKind.Feast) is WorldGathering fg && ch.Kind == "lord")
        {
            string? cantDuel = C.CannotChallengeFeastDuel(fg, ch);
            list.Add(new("I throw down my glove. Meet me outside the walls at dawn.", "DAWN DUEL", cantDuel == null ? Style.Foe : Style.Dim, "FORMAL DUEL FOR A FAVOUR & RENOWN", cantDuel ?? "", -1, () =>
            {
                talkScene = null; talkWith = null; talkParty = null; hallAt = null; panel = PanelKind.None; speed = 0;
                OnBattle?.Invoke(C.PrepareDawnDuel(fg, ch));
            }));
        }
        return list;
    }

    void Choose(Character ch, DialogueChoice choice)
    {
        talkYou = C.FormatDialogueText(choice.Label.In(C.CaptainPeople), ch, talkScene!.Encounter);
        float op = Someone(ch) ? C.OpinionOfYou(ch) : 0;
        string act = C.ChooseDialogue(talkScene, choice);
        var changes = new List<(string, int)>();
        int d = Someone(ch) ? (int)MathF.Round(C.OpinionOfYou(ch) - op) : 0;
        if (d != 0) changes.Add(($"REGARD {d:+0;-0}", d));
        talkAnswer = new(talkScene.LastCheckPassed, "", talkScene.LastCheckSkill == "" ? "" : $"{talkScene.LastCheckSkill.ToUpperInvariant()}: {(talkScene.LastCheckPassed ? "PASSED" : "FAILED")}", changes);
        if (act == "start_duel" && (talkScene.Encounter ?? C.Encounter) is Party foe && C.CannotChallenge(foe) == null)
        {
            talkScene = null; talkWith = null; talkParty = null; hallAt = null; panel = PanelKind.None; speed = 0;
            OnBattle?.Invoke(C.PrepareDuel(foe));
            return;
        }
        if (act == "resolve_peace") { C.Part(); LeaveTalk(); return; }
        if (act == "back_to_encounter") { LeaveTalk(); return; }
        if (act == "to_topics") { talkScene = null; talkMenu = ""; return; }
        if (talkScene.Current is DialogueNode next) SayLine(C.FormatDialogueText(next.Text.In(C.CultureOfCharacter(ch)), ch, talkScene.Encounter), next.Mood);
    }

    void Reply(Character ch, Reply r)
    {
        note = "";
        if (r.Menu != "") { talkMenu = r.Menu; talkAnswer = null; return; }
        talkYou = r.Words;
        bool captive = C.PartyById(ch.PartyId) is { Captive: true };
        talkAnswer = C.Speak(ch, r);
        talkMenu = talkMenu is "ask" && talkAnswer.Ok ? "ask" : "";
        SayLine(talkAnswer.Line, talkAnswer.Ok ? null : "hostile");
        AudioEngine.Current?.Play(talkAnswer.Changes.Any(c => c.Text.Contains("FAVOUR") && c.Sign > 0) ? Cue.ScrollUnroll : talkAnswer.Changes.Any(c => c.Text.Contains("CROWNS")) ? Cue.Coin : Cue.ScrollUnroll, 0.4f);
        // A threat that worked, or peace made, ends the meeting.
        if (C.Encounter == null && talkBack == PanelKind.Encounter) talkBack = PanelKind.None;
        else if (C.Encounter is Party e && !C.Hostile(C.Player, e) && !C.Meeting(e)) { C.Part(); talkBack = PanelKind.None; }
        if (captive && C.PartyById(ch.PartyId) is { Captive: false }) talkMenu = "gone"; // freed: he has his farewell, and goes
    }

    // ---------- the panel ----------

    /// Words wrapped as prose (mixed case).
    /// Replies at single scale are drawn a little larger than plain prose, so they hold their own against the speech.
    const float ReplyGrow = 1.2f;

    List<string> Prose(string s, int w, int scale, float grow = 1)
    {
        var lines = new List<string>(); string line = "";
        foreach (var word in s.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            string next = line == "" ? word : line + " " + word;
            if (line != "" && ui.ProseW(next, scale, grow) > w) { lines.Add(line); line = word; } else line = next;
        }
        if (line != "") lines.Add(line);
        return lines;
    }

    int ChoiceTagW(Line l)
    {
        string tag = l.Odds >= 0 ? Campaign.OddsWord(l.Odds) : l.Tag;
        return tag == "" ? 0 : ui.TW(tag, 1) + ui.U(16);
    }

    int ChoiceTextW(Line l, int cellW) => Math.Max(ui.U(80), cellW - ui.U(42) - ChoiceTagW(l) - ui.U(12));

    void Audience(Character ch)
    {
        bool known = Someone(ch);
        int padX = ui.U(28), maxW = Math.Min(ui.W - padX * 2, ui.U(1240)), cx = (ui.W - maxW) / 2;
        int leftW = known ? ui.U(375) : ui.U(280), colGap = ui.U(24);
        int rightX = cx + leftW + colGap, rightW = cx + maxW - rightX;

        // Pre-measure the speech and choices so the bottom stage band hugs its content cleanly.
        var said = Prose(talkSaid, rightW - ui.U(20), 2);
        int speechScale = said.Count > 3 ? 1 : 2, speechLh = ui.U(speechScale == 2 ? 22 : 14);
        if (speechScale == 1) said = Prose(talkSaid, rightW - ui.U(20), 1);
        List<string>? ijLines = talkScene?.Current?.Interject is DialogueInterject ij
            ? Prose($"Your sergeant, low: {C.FormatDialogueText(ij.Text.In(C.CaptainPeople), ch, talkScene.Encounter)}", rightW - ui.U(20), 1)
            : null;
        var lines = talkMenu == "gone" ? new List<Line>() : TalkLinesNow(ch);
        int cols = lines.Count >= 5 ? 2 : 1, cellGapX = ui.U(10);
        int cellW = cols == 1 ? rightW : (rightW - cellGapX) / 2;
        int rowCount = lines.Count == 0 ? 0 : (lines.Count + cols - 1) / cols;

        // Uniform choice scale across every row in the list (never mix 1x and 2x between siblings).
        int ws = cols == 1 && lines.Count is > 0 and <= 4 && lines.All(l => Prose(l.Words, ChoiceTextW(l, cellW), 2).Count == 1) ? 2 : 1;
        bool anyWrap = lines.Any(l => Prose(l.Words, ChoiceTextW(l, cellW), ws, ws == 1 ? ReplyGrow : 1).Count > 1);
        int rowH = ws == 2 ? ui.U(36) : anyWrap ? ui.U(40) : ui.U(32);
        int rowGap = ui.U(6);
        int choicesH = rowCount == 0 ? 0 : rowCount * rowH + (rowCount - 1) * rowGap;

        int padTop = ui.U(18), padBot = ui.U(14), footH = ui.U(32);
        int youH = talkYou != "" ? ui.U(16) : 0;
        int speechH = said.Count * speechLh + ui.U(6);
        int ijH = ijLines != null ? ijLines.Count * ui.U(14) + ui.U(4) : 0;
        int changesH = talkAnswer is { } ans && (ans.Result != "" || ans.Changes.Count > 0) ? ui.U(26) : 0;
        int rightNeed = padTop + youH + speechH + ijH + changesH + (lines.Count > 0 ? ui.U(10) + choicesH : 0) + ui.U(12) + footH + padBot;
        int leftNeed = padTop + (known ? ui.U(206) : ui.U(118)) + padBot;
        int bandH = Math.Clamp(Math.Max(rightNeed, leftNeed), ui.U(216), ui.H * 47 / 100);
        int bandY = ui.H - bandH;

        // The full-width scene breathes above; the bottom band holds identity, speech and replies.
        ui.VGrad(new Rectangle(0, bandY - ui.U(64), ui.W, ui.U(64)), new Color(10, 9, 13) * 0f, new Color(10, 9, 13) * 0.90f, 2);
        ui.Rect(new Rectangle(0, bandY, ui.W, bandH), new Color(10, 9, 13) * 0.92f);
        ui.Rect(new Rectangle(0, bandY, ui.W, ui.U(2)), Kit.GiltDark * 0.8f);
        ui.Rect(new Rectangle(cx, bandY, maxW, ui.U(2)), Kit.Gilt * 0.7f);
        ui.Rect(new Rectangle(cx + leftW + colGap / 2, bandY + ui.U(18), ui.U(1), bandH - ui.U(36)), Kit.GiltDark * 0.65f);

        AudienceHead(ch, known, cx, bandY + padTop, leftW);

        int y = bandY + padTop;
        if (talkYou != "")
        {
            foreach (var l in Prose($"You: {talkYou}", rightW - ui.U(16), 1).Take(1)) ui.InkProse(l, rightX + ui.U(12), y, new Color(150, 140, 122));
            y += ui.U(16);
        }
        int shown = Ui.Instant ? 9999 : (int)((Ui.Now - talkAt) * 62);
        bool done = shown >= said.Sum(l => l.Length);
        ui.Rect(new Rectangle(rightX, y, ui.U(3), Math.Max(speechLh, said.Count * speechLh)), PartyTone(ch));
        foreach (var l in said)
        {
            ui.InkProse(shown >= l.Length ? l : l[..Math.Max(0, shown)], rightX + ui.U(14), y, new Color(240, 228, 204), speechScale);
            shown -= l.Length; y += speechLh;
        }
        y += ui.U(6);
        if (ijLines != null)
        {
            foreach (var l in ijLines) { ui.InkProse(l, rightX + ui.U(14), y, new Color(136, 176, 214)); y += ui.U(14); }
            y += ui.U(4);
        }
        y = AudienceChanges(rightX + ui.U(12), y, rightW - ui.U(12));

        int foot = ui.H - padBot - footH;
        int avail = foot - ui.U(10) - (y + ui.U(8));
        if (rowCount > 0 && choicesH > avail)
        {
            rowGap = ui.U(4);
            rowH = Math.Max(ui.U(24), (avail - (rowCount - 1) * rowGap) / rowCount);
        }
        int ry = y + ui.U(8);
        string hint = note;
        for (int i = 0; i < lines.Count; i++)
        {
            var l = lines[i];
            int col = cols == 1 ? 0 : i % cols, rIdx = cols == 1 ? i : i / cols;
            var row = new Rectangle(rightX + col * (cellW + cellGapX), ry + rIdx * (rowH + rowGap), cellW, rowH);
            if (AudienceRow(l, i, row, ws)) { l.Do(); return; }
            if (ui.Hover(row)) hint = l.Why != "" ? l.Why + (l.Hint != "" ? ": " + l.Hint : "") : l.Hint;
            else if (l.Why == "" && done && i < 9 && Pressed(Keys.D1 + i)) { l.Do(); return; }
        }

        // Footer: hint on the left, actions neatly aligned on the right.
        bool back = talkMenu is not ("" or "gone") && talkScene == null;
        int bw = ui.U(104), btnRight = cx + maxW, btnY = foot + ui.U(2);
        if (ui.Button(new Rectangle(btnRight - bw, btnY, bw, ui.U(28)), "LEAVE") || !back && Pressed(Keys.Escape)) { LeaveTalk(); return; }
        btnRight -= bw + ui.U(8);
        if (back)
        {
            if (ui.Button(new Rectangle(btnRight - bw, btnY, bw, ui.U(28)), "BACK") || Pressed(Keys.Escape)) { talkMenu = talkMenu.StartsWith("case:loan") ? "money" : ""; return; }
            btnRight -= bw + ui.U(8);
        }
        if (C.TalkMark is { } mark)
        {
            int mw = ui.U(166);
            if (ui.Button(new Rectangle(btnRight - mw, btnY, mw, ui.U(28)), "SHOW ME ON THE MAP"))
            {
                if (C.Encounter is Party m && C.Meeting(m)) C.Part();
                spotMark = mark.Pos; questMark = null; focus = mark.Pos; follow = false; talkFromHall = false; talkBack = PanelKind.None; LeaveTalk(); panel = PanelKind.None;
                return;
            }
            btnRight -= mw + ui.U(8);
        }
        if (hint != "") ui.TextFit(hint, rightX + ui.U(2), btnY + ui.U(9), Math.Max(ui.U(80), btnRight - rightX - ui.U(12)), note != "" ? Style.Warn : new Color(196, 182, 150), 1);
    }

    Color PartyTone(Character ch) => talkParty is Party p && C.Hostile(C.Player, p) ? Style.Foe : ch.Faction >= 0 ? Style.Sides[Style.PaletteOf(ch.Faction)].Ui : Kit.Gilt;

    /// Who they are: compact portrait in a gilt frame, crest, name and house, regard, favours, and what they want.
    int AudienceHead(Character ch, bool known, int px, int y, int pw)
    {
        int fk = Math.Max(1, ui.U(96) / PortraitPainter.W), fw = PortraitPainter.W * fk, fh = PortraitPainter.H * fk * 84 / 100;
        var f = new Rectangle(px, y, fw, fh);
        ui.Rect(Kit.Inset(f, -ui.U(3)), Kit.GiltDark); ui.Rect(Kit.Inset(f, -ui.U(2)), Kit.Gilt); ui.Rect(Kit.Inset(f, -ui.U(1)), Kit.IronDark);
        if (known) ui.Clip(f, () => ui.Face(PortraitPainter.Of(C, ch), new Rectangle(f.X, f.Y, fw, PortraitPainter.H * fk)));
        else if (talkParty?.Companies.FirstOrDefault(c => c.Men > 0)?.Type is UnitType ut)
        {
            ui.VGrad(f, new Color(36, 30, 36), new Color(16, 14, 18), 2);
            float pk = MathF.Max(2f, f.Width / 30f);
            ui.Clip(f, () => ui.Portrait(ut, f, k: pk, top: 1.88f, palette: Style.PaletteOf(C.SideOf(talkParty))));
        }
        foreach (var (cx, cy) in new[] { (f.X, f.Y), (f.Right, f.Y), (f.X, f.Bottom), (f.Right, f.Bottom) })
            ui.Rect(new Rectangle(cx - ui.U(3), cy - ui.U(3), ui.U(6), ui.U(6)), Kit.Gilt * 0.9f);
        int x = f.Right + ui.U(14), w = px + pw - x, shield = ui.U(34);
        var arms = known ? C.ArmsOf(ch) : talkParty != null ? C.ArmsOf(talkParty) : null;
        if (arms != null) ui.Shield(new Rectangle(px + pw - shield, y, shield, shield * 19 / 16), arms);
        string name = (known ? ch.Name : talkParty?.Name ?? ch.Name).ToUpperInvariant();
        int nr = w - (arms != null ? shield + ui.U(8) : 0), ns = ui.TW(name, 2) <= nr ? 2 : 1;
        ui.TextFit(name, x, y + ui.U(ns == 2 ? 2 : 5), nr, Kit.Gilt, ns);
        int ly = y + ui.U(ns == 2 ? 24 : 18);
        string realm = ch.Faction >= 0 && ch.Faction < C.FactionNames.Length ? C.FactionNames[ch.Faction] : "";
        string of = known ? string.Join(", ", new[] { known && ch.Kind == "knight" ? "Knight" : "", C.HouseOf(ch)?.Name ?? "", realm }.Where(s => s != "")) : talkParty != null ? Allegiance(talkParty) : "";
        ui.TextFit(of.ToUpperInvariant(), x, ly, nr, Style.Text * 0.9f, 1); ly += ui.U(14);
        string sub = known ? $"{ch.Age} YEARS" + (ch.Traits.Count > 0 ? "  ·  " + string.Join(", ", ch.Traits).ToUpperInvariant() : "") : $"{talkParty?.Men ?? 0} MEN";
        if (known && C.PartyById(ch.PartyId) is { Captive: true }) sub = "YOUR PRISONER  ·  " + sub;
        else if (known && C.PartyById(ch.PartyId) is { Down: false } lp) sub += $"  ·  {lp.Men} MEN";
        ui.TextFit(sub, x, ly, nr, Style.Dim, 1);
        if (!known) return f.Bottom;

        // Below the portrait: regard bar, wax favour seals, and what they want.
        ly = f.Bottom + ui.U(12);
        float op = C.OpinionOfYou(ch), at = Ui.Anim(0x7a1c + ch.Id, op, 5);
        var bar = new Rectangle(px, ly + ui.U(2), pw - ui.U(118), ui.U(8));
        ui.Rect(Kit.Inset(bar, -ui.U(1)), Kit.GiltDark); ui.Rect(bar, new Color(24, 20, 24));
        int mid = bar.Center.X, tip = mid + (int)(at / 100f * bar.Width / 2);
        ui.Rect(new Rectangle(Math.Min(mid, tip), bar.Y, Math.Abs(tip - mid), bar.Height), op >= 0 ? Style.Ok : Style.Bad);
        ui.Rect(new Rectangle(mid, bar.Y - ui.U(2), ui.U(1), bar.Height + ui.U(4)), Kit.Parchment * 0.8f);
        ui.TextFit($"{Regard(op)} {op:+0;-0;0}", bar.Right + ui.U(8), ly + ui.U(1), px + pw - (bar.Right + ui.U(8)), OpinionColor(op), 1);
        if (ui.Hover(new Rectangle(px, ly - ui.U(2), pw, ui.U(14))))
        {
            var why = C.MemoriesOf(ch, C.Me).Take(3).Select(m => $"{m.What.ToUpperInvariant()} ({m.Weight:+0;-0})").ToList();
            note = why.Count > 0 ? string.Join(". ", why) + "." : "NOTHING YOU DID IS REMEMBERED YET.";
        }
        else if (note.EndsWith(".") && note == note.ToUpperInvariant()) note = "";
        ly += ui.U(18);
        if (ch.Kind == "lord") { Seals(ch, px, ly, pw); ly += ui.U(22); }
        string kin = C.FamilyLine(ch), want = ch.Kind != "lord" ? kin == "" ? "" : char.ToUpperInvariant(kin[0]) + kin[1..] : !ch.WantKnown ? "You do not know what " + (ch.Female ? "she" : "he") + " wants." : ch.Promise != "" ? $"You promised: {C.WantTask(ch).Task}. {Math.Max(0, Campaign.PromiseDays - (C.Day - ch.PromiseDay))} days." : C.WantText(ch);
        foreach (var l in Prose(want, pw, 1).Take(2)) { ui.InkProse(l, px, ly, ch.Promise != "" ? Kit.Gilt : new Color(196, 182, 150)); ly += ui.U(13); }
        return ly;
    }

    /// The favours between you as wax seals: gold are owed to you, red are owed by you.
    void Seals(Character ch, int x, int y, int w)
    {
        for (int i = 0; i < Campaign.FavourMax; i++)
        {
            bool on = i < Math.Abs(ch.Favour);
            var c = new Vector2(x + ui.U(8) + i * ui.U(21), y + ui.U(7));
            var col = !on ? new Color(46, 40, 44) : ch.Favour > 0 ? new Color(206, 160, 70) : new Color(168, 44, 40);
            for (int k = 0; k < 6 && on; k++) ui.Disc(c + new Vector2(MathF.Cos(k * 1.05f), MathF.Sin(k * 1.05f)) * ui.U(5), ui.U(3), Kit.Mul(col, 0.75f));
            ui.Disc(c, ui.U(7), Kit.Mul(col, 0.75f)); ui.Disc(c - new Vector2(ui.U(1)), ui.U(5), col);
            if (on) ui.Icon("crown", (int)c.X - ui.U(3), (int)c.Y - ui.U(4), Kit.Mul(col, ch.Favour > 0 ? 1.35f : 1.5f), 1);
        }
        int tx = x + ui.U(21) * Campaign.FavourMax + ui.U(10);
        string who = ch.Female ? "SHE OWES" : "HE OWES";
        string text = ch.Favour > 0 ? $"{who} YOU {(ch.Favour == 1 ? "A FAVOUR" : ch.Favour + " FAVOURS")}" : ch.Favour < 0 ? $"YOU OWE {(ch.Female ? "HER" : "HIM")} {(ch.Favour == -1 ? "A FAVOUR" : -ch.Favour + " FAVOURS")}" : "NOTHING OWED";
        ui.TextFit(text, tx, y + ui.U(3), w - (tx - x), ch.Favour > 0 ? Kit.Gilt : ch.Favour < 0 ? Style.Bad : Style.Dim, 1);
    }

    /// What the last answer changed, as chips that arrive one after another.
    int AudienceChanges(int x, int y, int w)
    {
        if (talkAnswer is not { } a || a.Result == "" && a.Changes.Count == 0) return y;
        var chips = new List<(string Text, Color Col)>();
        if (a.Result != "") chips.Add((a.Result, a.Ok ? Style.Ok : Style.Bad));
        chips.AddRange(a.Changes.Select(c => (c.Text, c.Sign > 0 ? Style.Ok : c.Sign < 0 ? Style.Bad : Kit.Gilt)));
        int cx = x;
        for (int i = 0; i < chips.Count; i++)
        {
            int cw = ui.TW(chips[i].Text, 1) + ui.U(14);
            if (cx + cw > x + w) { cx = x; y += ui.U(20); }
            float age = Ui.Instant ? 9 : Ui.Now - talkAt - 0.25f - i * 0.15f;
            if (age > 0)
            {
                float flash = MathF.Max(0, 1 - age * 2.2f); var r = new Rectangle(cx, y + (int)(flash * ui.U(4)), cw, ui.U(16));
                ui.Rect(r, Color.Lerp(new Color(20, 18, 22), chips[i].Col, 0.18f + flash * 0.5f)); ui.Frame(r, chips[i].Col, ui.U(1));
                ui.TextC(chips[i].Text, r.Center.X, r.Y + ui.U(3), Color.Lerp(chips[i].Col, Color.White, 0.25f), 1);
            }
            cx += cw + ui.U(6);
        }
        return y + ui.U(24);
    }

    bool AudienceRow(Line l, int i, Rectangle row, int ws)
    {
        bool able = l.Why == "", hover = able && ui.Hover(row);
        float lift = Ui.Anim(Ui.Key(row, 0x7a2), hover ? 1 : 0, 16);
        ui.HGrad(row, Color.Lerp(new Color(38, 32, 35), new Color(108, 78, 40), lift) * (able ? 0.88f : 0.42f), new Color(22, 19, 24) * (able ? 0.72f : 0.25f), 2);
        ui.Rect(new Rectangle(row.X, row.Y, ui.U(2) + (int)(lift * ui.U(2)), row.Height), able ? Color.Lerp(Kit.GiltDark, Kit.Gilt, lift) : Style.Dim * 0.4f);
        int cy = row.Center.Y;
        var keyBox = new Rectangle(row.X + ui.U(10), cy - ui.U(9), ui.U(18), ui.U(18));
        ui.Rect(keyBox, Color.Lerp(new Color(24, 20, 24), new Color(64, 48, 28), lift) * (able ? 0.9f : 0.5f));
        ui.Frame(keyBox, able ? Color.Lerp(Kit.GiltDark, Kit.Gilt, lift) : Style.Dim * 0.35f, ui.U(1));
        ui.TextC($"{i + 1}", keyBox.Center.X, cy - ui.U(4), able ? Color.Lerp(Kit.Gilt, Color.White, lift * 0.4f) : Style.Dim * 0.7f, 1);
        int right = row.Right - ui.U(12);
        if (l.Odds >= 0)
        {
            string word = Campaign.OddsWord(l.Odds); var oc = !able ? Style.Dim : l.Odds >= 0.65f ? Style.Ok : l.Odds >= 0.4f ? Style.Warn : Style.Bad;
            ui.TextR(word, right, cy - ui.U(4), oc, 1); right -= ui.TW(word, 1) + ui.U(14);
        }
        else if (l.Tag != "") { ui.TextR(l.Tag, right, cy - ui.U(4), able ? l.TagColor : Style.Dim * 0.8f, 1); right -= ui.TW(l.Tag, 1) + ui.U(14); }
        int x = row.X + ui.U(38), w = Math.Max(ui.U(60), right - x);
        float grow = ws == 1 ? ReplyGrow : 1;
        var words = Prose(l.Words, w, ws, grow);
        if (words.Count > 2) words = words.Take(2).ToList();
        int lh = ui.U(ws == 2 ? 20 : 16), y = cy - words.Count * lh / 2;
        foreach (var s in words) { ui.InkProse(s, x, y, able ? Color.Lerp(new Color(228, 214, 188), Color.White, lift) : new Color(128, 118, 108), ws, grow); y += lh; }
        if (hover) Ui.Hovered(row);
        bool click = able && ui.Clicked(row);
        if (click) Ui.OnClick?.Invoke();
        return click;
    }

    // ---------- the hall's own view ----------

    /// Everyone in the hall, a name over each; click one to speak. The doors along the bottom lead to the keep's other business.
    void HallView(Settlement s, float t)
    {
        ui.VGrad(new Rectangle(0, 0, ui.W, ui.U(96)), Color.Black * 0.7f, Color.Black * 0f, 2);
        ui.VGrad(new Rectangle(0, ui.H - ui.U(120), ui.W, ui.U(120)), Color.Black * 0f, Color.Black * 0.85f, 2);
        string title = s.Owner == C.Player.Id ? "YOUR HALL" : C.HolderOf(s) is Character h ? $"THE HALL OF {h.Name.ToUpperInvariant()}" : $"THE HALL OF {s.Name.ToUpperInvariant()}";
        TextOnDark(title, ui.W / 2, ui.U(18), Kit.Gilt, 3);
        TextOnDark($"{s.Name}, {C.FactionNames[Math.Clamp(s.Faction, 0, C.FactionNames.Length - 1)]}".ToUpperInvariant(), ui.W / 2, ui.U(48), Style.Text * 0.8f, 1);
        Character? pick = null;
        var st = hallWide!;
        foreach (var (u, ch) in hallWho.OrderBy(w => w.U.Pos.Y))
        {
            var head = st.Project(new Vector3(u.Pos.X, 2.0f * Physique.DrawnSize(u, u.Type.Look), u.Pos.Y)); var feet = st.Project(new Vector3(u.Pos.X, 0, u.Pos.Y));
            int bw = (int)(st.PerMetre(u.Pos.Y) * 0.9f);
            var box = new Rectangle((int)head.X - bw / 2, (int)head.Y, bw, (int)(feet.Y - head.Y));
            bool able = C.CannotTalk(ch) == null;
            int tagW = ui.TW(ch.Name.ToUpperInvariant(), 1) + ui.U(8), raise = (hallWho.FindIndex(h => h.Ch == ch) + 1) / 2 % 2 * ui.U(50);
            var tag = new Rectangle((int)head.X - tagW / 2, (int)head.Y - ui.U(48) - raise, tagW, ui.U(48));
            bool on = able && (ui.Hover(box) || ui.Hover(tag));
            int fs = ui.U(on ? 40 : 34); var face = new Rectangle((int)head.X - fs / 2, (int)head.Y - fs - ui.U(14) - raise, fs, fs);
            float op = C.OpinionOfYou(ch);
            ui.Rect(Kit.Inset(face, -ui.U(2)), on ? Kit.Gilt : ch.Kind == "lord" ? OpinionColor(op) : Kit.GiltDark);
            ui.Rect(face, Kit.IronDark); ui.FaceHead(PortraitPainter.Of(C, ch), face);
            if (ch.Favour != 0) { ui.Disc(new Vector2(face.Right, face.Y), ui.U(6), ch.Favour > 0 ? Kit.Gilt : new Color(168, 44, 40)); ui.Icon("crown", face.Right - ui.U(3), face.Y - ui.U(4), Kit.IronDark, 1); }
            string name = ch.Name.ToUpperInvariant(); int nw = ui.TW(name, 1) + ui.U(8);
            ui.Rect(new Rectangle((int)head.X - nw / 2, face.Bottom + ui.U(2), nw, ui.U(12)), Color.Black * 0.6f);
            ui.TextC(name, head.X, face.Bottom + ui.U(4), on ? Kit.Gilt : Style.Text, 1);
            if (!on) continue;
            Ui.Hovered(box);
            note = (ch.Kind == "lord" ? $"{Regard(op)}. " : "") + (ch.Favour > 0 ? "OWES YOU A FAVOUR. " : ch.Favour < 0 ? "YOU OWE A FAVOUR. " : "") + C.FamilyLine(ch).ToUpperInvariant() + (C.Suitor(ch) ? (C.FamilyLine(ch) != "" ? ". " : "") + "UNWED" : "");
            if (ui.Clicked(box) || ui.Clicked(tag)) pick = ch;
        }
        if (hallWho.Count == 0) TextOnDark("THE HALL IS EMPTY. ITS LORDS ARE IN THE FIELD.", ui.W / 2, ui.H / 2, Style.Text, 2);
        int by = ui.H - ui.U(44), bx = ui.U(16), bw2 = ui.U(130);
        string hint = note; note = "";
        TextOnDark(hint != "" ? hint : hallWho.Count > 0 ? "CLICK SOMEONE TO SPEAK WITH THEM" : "", ui.W / 2, by - ui.U(24), Style.Text, 1);
        foreach (var door in new[] { "CHAPTER", "FIEF", "GARRISON", "CONTRACT" }.Where(d => PlaceOfTab(s, "HALL") is string keep && PlaceOfTab(s, d) == keep && TownTabs(s, s.Owner == C.Player.Id && s.Kind != SettlementKind.Village).Contains(d)))
        {
            if (ui.Button(new Rectangle(bx, by, bw2, ui.U(30)), door)) { hallAt = null; panel = PanelKind.Settlement; tab = door; return; }
            bx += bw2 + ui.U(8);
        }
        if (s.Owner == C.Player.Id)
        {
            string? cant = C.CannotHoldFeast(s); var fb = new Rectangle(bx, by, ui.U(220), ui.U(30));
            if (ui.Button(fb, "FEAST THE LORDS", cant == null, $"{C.HallFeastPrice(s)} CROWNS")) note = C.HoldFeast(s) ?? "THE LORDS FEAST IN YOUR HALL";
            else if (ui.Hover(fb)) note = cant ?? $"{C.FeastGuests(s).Count} LORDS WOULD COME. RIVALS AT ONE TABLE MAY QUARREL.";
            bx += ui.U(228);
        }
        DrawFeastHallBar(s, ref bx, by);
        if (ui.Button(new Rectangle(ui.W - ui.U(16) - bw2, by, bw2, ui.U(30)), "LEAVE", note: "ESC") || Pressed(Keys.Escape)) { hallAt = null; panel = PanelKind.Settlement; tab = ""; return; }
        if (pick != null) { var keep = s; OpenTalk(pick, PanelKind.Settlement); hallAt = keep; talkFromHall = true; }
    }

    /// The HALL business of a keep: the hall itself.
    void HallTab(Settlement s, Rectangle body) => OpenHall(s);

    /// The shots' stages (IRONFIELD_TALK_ONLY): a talk in a hall of a people, its hall, the road, a prisoner, the menus.
    public void StageTalk(string what, string build)
    {
        C.Encounter = null; talkFromHall = false; talkParty = null; hallAt = null; talkWith = null; hallKey = "";
        var s = C.S.Settlements.Where(x => x.Kind != SettlementKind.Village && C.HolderOf(x) is { Kind: "lord" } && Factions.PeopleOf(x.Culture) == build)
            .OrderByDescending(x => C.Members(C.HouseOf(C.HolderOf(x)!)!).Count()).FirstOrDefault() ?? C.S.Settlements.First(x => x.Kind != SettlementKind.Village && C.HolderOf(x) is { Kind: "lord" });
        var lord = C.HolderOf(s)!; var p = C.PartyById(lord.PartyId)!;
        C.Player.Pos = s.Pos; C.Player.Moving = false; p.Pos = s.Pos; p.Captive = false; p.Down = false; at = s;
        lord.Asked.Clear(); lord.Opinion[C.S.CaptainChar] = 32; lord.Favour = what == "debt" ? -1 : 2; lord.WantKnown = what is not "talk"; lord.Promise = "";
        if (lord.Want == "") lord.Want = "glory";
        C.S.Gold = Math.Max(C.S.Gold, 900);
        if (what == "hall") { OpenHall(s); return; }
        if (what is "field" or "captive") { p.Pos = C.Player.Pos = s.Pos + new Vector2(14, 10); p.Captive = what == "captive"; }
        OpenTalk(lord, PanelKind.None);
        if (what == "scene") return;
        talkScene = null; SayLine(C.Greeting(lord), null);
        if (what == "favour") talkMenu = "favour";
        if (what == "ask") talkMenu = "ask";
        if (what == "case") talkMenu = "case:loan";
        if (what == "answer") Reply(lord, C.Replies(lord, "favour").First(r => r.Topic == "men"));
        if (what == "deal") Reply(lord, C.Replies(lord, "").First(r => r.Topic is "deal" or "coffers"));
    }
}
