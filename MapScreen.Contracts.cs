using Microsoft.Xna.Framework;

namespace Ironfield;

/// The job board in a town and the elders' house in a village: notices nailed to a board, the one you pick unrolled beside
/// it with its patron's words and the haggling, and your seal on it. Handing in is in MapScreen.TurnIn.cs.
sealed partial class MapScreen
{
    int selectedOfferId = -1;
    /// Which sheaf of notices the board shows, eight at a time.
    int boardPage;
    string haggleMsg = "";
    bool haggleGood;
    /// The job just signed, shown with the seal coming down on it, and when.
    Contract? sealedJob;
    long sealedAt;
    /// When the job on the scroll was picked, for the unrolling.
    long unrolledAt;

    static readonly Color BoardWood = new(92, 60, 36), BoardDark = new(54, 34, 22), Paper = new(222, 204, 160), PaperHi = new(241, 229, 196), InkDark = new(52, 34, 22), InkSoft = new(110, 78, 48), SealRed = new(150, 36, 34);

    static string RealmTitle(string name) =>
        name.StartsWith("The ", StringComparison.OrdinalIgnoreCase) ? name.ToUpperInvariant() : "THE " + name.ToUpperInvariant();

    static float Seconds(long since) => Ui.Instant ? 10 : (Environment.TickCount64 - since) / 1000f;

    void ContractTab(Settlement s, Rectangle body)
    {
        if (turningIn != null || lastTurnIn != null) { DrawTurnInView(s, body); return; }
        int y = ServiceStrip(s, body);
        var ready = C.ReadyToTurnInAt(s);
        if (ready.Count > 0) y = DrawTurnInBanner(s, new Rectangle(body.X, y, body.Width, ui.U(36)), ready) + ui.U(8);
        var area = new Rectangle(body.X, y, body.Width, body.Bottom - y);
        if (s.Kind != SettlementKind.Town)
        {
            var info = Card(area, C.Captain.Contract >= 0 ? SideColor(C.Captain.Contract) : Style.Dim);
            int iy = Heading(info.X, info.Y, info.Width, "REALM SERVICE");
            iy = Outcome(info.X, iy, info.Width, "coin", "PAYS 35% OF UPKEEP (85% AS SWORN SWORD)", 1);
            iy = Outcome(info.X, iy, info.Width, "skull", "BOUNTIES FOR BRIGANDS AND ENEMY LORDS", 1);
            iy = Outcome(info.X, iy, info.Width, "sword", "YOUR EMPLOYER'S ENEMIES BECOME YOURS", -1);
            ui.TextFit("FOR JOBS, SEE A TOWN'S STEWARD OR A VILLAGE'S ELDERS.", info.X, iy + ui.U(8), info.Width, Style.Dim, 1);
            return;
        }
        DrawContractDesk(s, area, C.Offers(s).ToList(), "THE STEWARD'S BOARD", "THE BOARD IS BARE TODAY.");
    }

    void EldersTab(Settlement s, Rectangle body)
    {
        if (turningIn != null || lastTurnIn != null) { DrawTurnInView(s, body); return; }
        int y = body.Y;
        var ready = C.ReadyToTurnInAt(s);
        if (ready.Count > 0) y = DrawTurnInBanner(s, new Rectangle(body.X, y, body.Width, ui.U(36)), ready) + ui.U(8);
        DrawContractDesk(s, new Rectangle(body.X, y, body.Width, body.Bottom - y), C.ElderOffers(s).ToList(), $"ELDERS OF {s.Name.ToUpperInvariant()}", "NOTHING TODAY. COME BACK IN A FEW DAYS.");
    }

    /// Whom you serve, with signing on and leaving.
    int ServiceStrip(Settlement s, Rectangle body)
    {
        int cur = C.Captain.Contract;
        var bar = new Rectangle(body.X, body.Y, body.Width, ui.U(28));
        ui.VGrad(bar, new Color(40, 44, 54) * 0.9f, Kit.IronDark * 0.92f, 1);
        ui.Frame(bar, cur >= 0 ? SideColor(cur) * 0.65f : Color.White * 0.12f, ui.U(1));
        if (cur >= 0) ui.Shield(new Rectangle(bar.X + ui.U(7), bar.Y + ui.U(3), ui.U(18), ui.U(22)), Style.Sides[Style.PaletteOf(cur)]);
        else ui.Icon("flag", bar.X + ui.U(10), bar.Y + ui.U(10), Style.Dim, 1);
        string who = cur >= 0 ? $"SERVING {RealmTitle(C.FactionNames[cur])} . ITS JOBS OPEN" : "FREE COMPANY . WAR AND RANSOM JOBS NEED A REALM";
        ui.TextFit(who, bar.X + ui.U(34), bar.Y + ui.U(10), bar.Width - ui.U(360), cur >= 0 ? SideColor(cur) : Style.Text, 1);
        int bx = bar.Right - ui.U(4);
        if (cur >= 0)
        {
            bx -= ui.U(124);
            if (ui.Button(new Rectangle(bx, bar.Y + ui.U(3), ui.U(124), ui.U(22)), C.Captain.Fealty ? "RENOUNCE" : "END SERVICE")) note = C.SignContract(-1) ?? "CONTRACT ENDED";
            bx -= ui.U(6);
        }
        if (cur != s.Faction && !C.Refuses(s))
        {
            bx -= ui.U(190);
            if (ui.Button(new Rectangle(bx, bar.Y + ui.U(3), ui.U(190), ui.U(22)), $"SIGN WITH {C.FactionNames[s.Faction].ToUpperInvariant()}")) note = C.SignContract(s.Faction) ?? "SIGNED WITH REALM";
        }
        return bar.Bottom + ui.U(8);
    }

    int DrawTurnInBanner(Settlement s, Rectangle r, List<Contract> ready)
    {
        float pulse = 0.5f + 0.5f * MathF.Sin(Seconds(0) * 4);
        ui.VGrad(r, Style.Ok * (0.2f + 0.14f * pulse), Style.Ok * 0.06f, 1);
        ui.Frame(r, Style.Ok, ui.U(1));
        var first = ready[0];
        WaxBlob(r.X + ui.U(18), r.Center.Y, ui.U(11), SealRed);
        C.WriteJob(first, s);
        ui.TextFit($"{first.Patron.ToUpperInvariant()} IS WAITING: \"{first.Title.ToUpperInvariant()}\"" + (ready.Count > 1 ? $"  (+{ready.Count - 1} MORE)" : ""), r.X + ui.U(36), r.Center.Y - ui.U(4), r.Width - ui.U(240), Style.Text, 1);
        if (ui.Gilded(new Rectangle(r.Right - ui.U(184), r.Y + ui.U(5), ui.U(178), r.Height - ui.U(10)), "CLAIM REWARD", $"{MathF.Max(0, first.Reward - first.AdvancePaid):0}"))
        {
            turningIn = first;
            lastTurnIn = null;
            unrolledAt = Environment.TickCount64;
            note = "";
            AudioEngine.Current?.Play(Cue.ScrollUnroll, 0.8f);
        }
        return r.Bottom;
    }

    void DrawContractDesk(Settlement s, Rectangle area, List<Contract> offers, string boardTitle, string emptyMsg)
    {
        foreach (var o in offers) C.WriteJob(o, s); // boards from older saves
        int leftW = (int)(area.Width * 0.50f);
        var left = new Rectangle(area.X, area.Y, leftW, area.Height);
        var right = new Rectangle(left.Right + ui.U(16), area.Y, area.Right - left.Right - ui.U(24), area.Height);
        var sorted = offers.OrderBy(o => WarLocked(o) ? 2 : Campaign.NeedsService(o) ? 0 : 1).ToList(); // the realm's own first for the sworn, last (sealed) for the free
        int pages = Math.Max(1, (sorted.Count + 7) / 8);
        boardPage %= pages;
        sorted = sorted.Skip(boardPage * 8).Take(8).ToList();
        var selected = sorted.FirstOrDefault(o => o.Id == selectedOfferId) ?? sorted.FirstOrDefault();
        if (selected != null && selected.Id != selectedOfferId) { selectedOfferId = selected.Id; haggleMsg = ""; unrolledAt = Environment.TickCount64; }
        DrawNoticeBoard(left, sorted, selected, boardTitle, emptyMsg);
        if (pages > 1 && ui.Button(new Rectangle(left.Right - ui.U(110), left.Bottom - ui.U(21), ui.U(100), ui.U(16)), $"MORE {boardPage + 1}/{pages}"))
        {
            boardPage++;
            selectedOfferId = -1;
            AudioEngine.Current?.Play(Cue.Page, 0.7f);
        }
        if (sealedJob != null && !Ui.Instant && Seconds(sealedAt) > 1.3f) sealedJob = null;
        DrawJobScroll(s, right, sealedJob ?? selected);
    }

    bool WarLocked(Contract o) => Campaign.NeedsService(o) && o.Faction >= 0 && C.Captain.Contract != o.Faction;

    /// The planks, and a notice nailed up for each job.
    void DrawNoticeBoard(Rectangle r, List<Contract> jobs, Contract? selected, string title, string emptyMsg)
    {
        Overflow.Box(r);
        int p = Math.Max(1, ui.U(1));
        ui.Rect(r, BoardDark);
        var inner = Kit.Inset(r, ui.U(5));
        for (int x = inner.X, i = 0; x < inner.Right; x += ui.U(38), i++)
        {
            int w = Math.Min(ui.U(37), inner.Right - x);
            ui.VGrad(new Rectangle(x, inner.Y, w, inner.Height), Kit.Mul(BoardWood, 0.86f + 0.2f * Ease.Hash(i * 31 + 5)), Kit.Mul(BoardWood, 0.6f), 2);
            for (int k = 0; k < 5; k++) // the grain
                ui.Rect(new Rectangle(x + (int)(Ease.Hash(i * 97 + k) * (w - p)), inner.Y + (int)(Ease.Hash(i * 13 + k * 7) * inner.Height * 0.7f), p, ui.U(14 + k * 6)), BoardDark * 0.45f);
        }
        ui.Frame(r, Kit.GiltDark, p);
        ui.Text(title, inner.X + ui.U(8), inner.Y + ui.U(6), Kit.Gilt, 1);
        ui.TextR($"{C.S.Contracts.Count}/3 HELD", inner.Right - ui.U(8), inner.Y + ui.U(6), C.S.Contracts.Count >= 3 ? Style.Warn : Kit.Parchment, 1);
        if (jobs.Count == 0)
        {
            ui.TextFit(emptyMsg, inner.X + ui.U(12), inner.Center.Y, inner.Width - ui.U(24), Kit.Parchment, 1);
            return;
        }
        int top = inner.Y + ui.U(18), rows = Math.Max(1, (jobs.Count + 1) / 2);
        int cw = (inner.Width - ui.U(24)) / 2, ch = Math.Min(ui.U(104), (inner.Bottom - top - ui.U(24)) / Math.Max(2, rows) - ui.U(6)); // the foot holds the pager and the key to the skulls
        ui.Icon("skull", inner.X + ui.U(8), inner.Bottom - ui.U(13), Kit.Parchment, 1);
        ui.Text("= DANGER", inner.X + ui.U(20), inner.Bottom - ui.U(13), Kit.Parchment, 1);
        for (int i = 0; i < jobs.Count; i++)
        {
            var o = jobs[i];
            bool sel = o == selected;
            int dx = (int)((Ease.Hash(o.Id * 7) - 0.5f) * ui.U(5)), dy = (int)((Ease.Hash(o.Id * 11) - 0.5f) * ui.U(5));
            var n = new Rectangle(inner.X + ui.U(8) + (i % 2) * (cw + ui.U(8)) + dx, top + (i / 2) * (ch + ui.U(6)) + dy, cw, ch);
            bool hover = ui.Hover(n);
            int lift = (int)MathF.Round(Ui.Anim(Ui.Key(n, o.Id), sel ? 3 : hover ? 2 : 0, 16)) * p;
            ui.Rect(new Rectangle(n.X + ui.U(2) + lift, n.Y + ui.U(3) + lift, n.Width, n.Height), Color.Black * 0.45f);
            n.Offset(0, -lift);
            bool locked = WarLocked(o);
            ui.VGrad(n, locked ? Kit.Mul(Paper, 0.62f) : sel || hover ? PaperHi : Paper, locked ? Kit.Mul(Paper, 0.5f) : Kit.Mul(Paper, 0.86f), 2);
            ui.Frame(n, sel ? Kit.Gilt : InkSoft * 0.6f, sel ? ui.U(2) : p);
            // the nail
            ui.Rect(new Rectangle(n.Center.X - ui.U(3), n.Y + ui.U(2), ui.U(6), ui.U(6)), new Color(40, 40, 46));
            ui.Rect(new Rectangle(n.Center.X - ui.U(2), n.Y + ui.U(3), ui.U(2), ui.U(2)), new Color(190, 196, 206));
            ui.Icon(JobIcon(o), n.X + ui.U(7), n.Y + ui.U(11), InkDark, 2);
            int ty = n.Y + ui.U(11);
            foreach (var line in ui.Wrap(o.Title.ToUpperInvariant(), n.Width - ui.U(32)).Take(3)) { ui.Ink(line, n.X + ui.U(26), ty, InkDark, 1); ty += ui.U(11); }
            int fy = n.Bottom - ui.U(14);
            ty += ui.U(3);
            foreach (var line in ui.Wrap(o.Text.ToUpperInvariant(), n.Width - ui.U(14))) { if (ty + ui.U(9) > fy - ui.U(3)) break; ui.Ink(line, n.X + ui.U(7), ty, InkSoft, 1); ty += ui.U(10); }
            float pay = o.Reward + (o.Then?.Reward ?? 0);
            ui.Icon("coin", n.X + ui.U(7), fy, InkSoft, 1);
            ui.Ink(pay > 0 ? $"{pay:0}" : "ON ARRIVAL", n.X + ui.U(18), fy, InkDark, 1);
            // threat, as skulls
            int threat = C.ContractThreat(o);
            for (int k = 0; k < threat; k++) ui.Icon("skull", n.Right - ui.U(13) - k * ui.U(11), fy, threat == 3 ? SealRed : InkSoft, 1);
            if (locked) { WaxBlob(n.Right - ui.U(18), n.Bottom - ui.U(28), ui.U(10), new Color(70, 60, 72)); }
            else if (o.Rush) Stamped("HASTE", n.Right - ui.U(30), n.Bottom - ui.U(30));
            if (ui.Clicked(n) && !sel) { selectedOfferId = o.Id; haggleMsg = ""; sealedJob = null; unrolledAt = Environment.TickCount64; AudioEngine.Current?.Play(Cue.Page, 0.7f); }
        }
    }

    /// Red letters in a box, as if stamped.
    void Stamped(string word, int cx, int cy, int scale = 1)
    {
        var r = new Rectangle(cx - ui.TW(word, scale) / 2 - ui.U(3), cy - ui.U(2), ui.TW(word, scale) + ui.U(6), ui.U(8 * scale + 4));
        ui.Frame(r, SealRed, ui.U(1));
        ui.Ink(word, cx, cy + ui.U(1), SealRed, scale, cx: true);
    }

    /// A blob of sealing wax with a star pressed into it.
    void WaxBlob(int cx, int cy, int rad, Color wax)
    {
        int p = Math.Max(1, ui.U(1));
        void Round(float radius, Color c, int ox, int oy)
        {
            for (int y = -(int)radius; y <= radius; y += p)
            {
                int half = (int)MathF.Sqrt(MathF.Max(0, radius * radius - y * y));
                half += (int)((Ease.Hash(y / p + 40) - 0.5f) * 3 * p); // an uneven edge
                if (half > 0) ui.Rect(new Rectangle(cx - half + ox, cy + y + oy, half * 2, p), c);
            }
        }
        Round(rad, Color.Black * 0.35f, 2 * p, 2 * p);
        Round(rad, Kit.Mul(wax, 0.75f), 0, 0);
        Round(rad * 0.7f, wax, 0, 0);
        ui.Rect(new Rectangle(cx - rad * 2 / 5, cy - p, rad * 4 / 5, 2 * p), Kit.Mul(wax, 0.55f));
        ui.Rect(new Rectangle(cx - p, cy - rad * 2 / 5, 2 * p, rad * 4 / 5), Kit.Mul(wax, 0.55f));
        ui.Rect(new Rectangle(cx - rad / 3, cy - rad / 3, 2 * p, 2 * p), Color.White * 0.35f);
    }

    /// The seal falls from large, lands with a ring, and stays.
    void SealDrop(int cx, int cy, float t, string word)
    {
        float fall = Math.Clamp(t / 0.18f, 0, 1);
        int rad = (int)(ui.U(24) * (1 + 1.6f * (1 - fall)));
        WaxBlob(cx, cy, rad, SealRed);
        if (fall < 1) return;
        float ring = (t - 0.18f) / 0.35f;
        if (ring < 1) ui.Frame(new Rectangle(cx - rad - (int)(ring * ui.U(40)), cy - rad - (int)(ring * ui.U(40)), 2 * (rad + (int)(ring * ui.U(40))), 2 * (rad + (int)(ring * ui.U(40)))), PaperHi * (1 - ring), ui.U(2));
        Stamped(word, cx, cy + rad + ui.U(6), 2);
    }

    /// Words wrapped to a width, capitals and small letters as written.
    List<string> ProseLines(string text, int w, int size = 1)
    {
        var lines = new List<string>();
        string cur = "";
        foreach (var word in text.Split(' '))
        {
            string next = cur == "" ? word : cur + " " + word;
            if (cur != "" && ui.ProseW(next, size) > w) { lines.Add(cur); cur = word; }
            else cur = next;
        }
        if (cur != "") lines.Add(cur);
        return lines;
    }

    /// The chosen job unrolled: who asks, what they say, what is to be done, the terms, the haggling and your seal.
    void DrawJobScroll(Settlement s, Rectangle r, Contract? c)
    {
        Overflow.Box(r);
        if (c == null) return;
        bool signing = c == sealedJob;
        int shown = ui.Scroll(r, Ease.Out(Seconds(unrolledAt) / 0.3f));
        if (shown < r.Bottom - ui.U(30)) return; // still unrolling
        int x = r.X + ui.U(18), w = r.Width - ui.U(36), y = r.Y + ui.U(26);
        ui.Ink(Kit.Fit(ui, c.Title.ToUpperInvariant(), w, 2), r.Center.X, y, InkDark, 2, cx: true);
        y += ui.U(19);
        ui.Ink(Kit.Fit(ui, c.Patron.ToUpperInvariant(), w, 1), r.Center.X, y, InkSoft, 1, cx: true);
        y += ui.U(13);
        // A tall scroll has room for the pitch in large writing.
        int size = r.Height > ui.U(300) ? 2 : 1;
        foreach (var line in ProseLines(c.Pitch, w, size).Take(size == 2 ? 6 : 3)) { ui.InkProse(line, x, y, InkDark, size); y += ui.U(size == 2 ? 20 : 11); }
        y += ui.U(4);
        foreach (var line in ui.Wrap(c.Text.ToUpperInvariant(), w).Take(2)) { ui.Ink(line, x, y, SealRed, 1); y += ui.U(11); }
        y += ui.U(3);
        ui.Rect(new Rectangle(x, y, w, Math.Max(1, ui.U(1))), InkSoft * 0.6f);
        y += ui.U(6);

        float pay = c.Reward + (c.Then?.Reward ?? 0), days = MathF.Max(1, (c.Deadline - (float)C.S.Hours) / 24);
        float adv = c.AdvanceAsked && c.Reward > 0 ? MathF.Round(c.Reward * 0.25f) : 0;
        void Term(int col, string head, string value, string under)
        {
            int tx = x + col * w / 3;
            ui.Ink(head, tx, y, InkSoft, 1);
            ui.Ink(Kit.Fit(ui, value, w / 3 - ui.U(4), 2), tx, y + ui.U(11), InkDark, 2);
            if (under != "") ui.Ink(under, tx, y + ui.U(29), new Color(52, 96, 40), 1);
        }
        Term(0, "REWARD", pay > 0 ? $"{pay:0}" : "ARRIVAL", c.PayBumps > 0 ? $"+{c.PayBumps * 15}%" : c.Rush ? "HASTE PAY" : "");
        Term(1, "UPFRONT", adv > 0 ? $"{adv:0}" : "NONE", "");
        Term(2, "TIME", $"{days:0} DAYS", c.TimeBumps > 0 ? $"+{c.TimeBumps * 3} DAYS" : "");
        y += ui.U(40);

        var accept = new Rectangle(x, r.Bottom - ui.U(58), w, ui.U(28));
        if (signing) { SealDrop(r.Center.X, accept.Y - ui.U(18), Seconds(sealedAt), "SIGNED"); return; }
        string? blocked = C.CannotAccept(s, c);
        if (blocked != "SIGN WITH THIS REALM FOR ITS OWN JOBS")
        {
            int bw = (w - ui.U(8)) / 3, bh = ui.U(24);
            void Ask(int col, string label, string ask, bool can, string full)
            {
                if (!ui.Button(new Rectangle(x + col * (bw + ui.U(4)), y, bw, bh), label, can, can ? $"{C.HaggleChance(s, c, ask) * 100:0}%" : full)) return;
                var (ok, walked, msg) = C.Negotiate(s, c, ask);
                haggleMsg = msg;
                haggleGood = ok;
                AudioEngine.Current?.Play(ok ? Cue.Coin : Cue.Hollow, 0.8f);
                if (walked) { selectedOfferId = -1; note = msg; }
            }
            Ask(0, "MORE PAY", "pay", c.PayBumps < 3 && c.Patience > 0, "MAX");
            Ask(1, "UPFRONT", "advance", !c.AdvanceAsked && c.Reward > 0 && c.Patience > 0, "-");
            Ask(2, "+3 DAYS", "time", c.TimeBumps < 2 && c.Patience > 0, "MAX");
            y += bh + ui.U(5);
            if (y + ui.U(10) <= accept.Y)
            {
                string mood = c.Patience >= 3 ? "THE PATRON IS AT EASE. HAGGLE IF YOU LIKE." : c.Patience == 2 ? "THE PATRON DRUMS THEIR FINGERS." : "ONE MORE ASK MAY LOSE THE JOB.";
                ui.Ink(Kit.Fit(ui, haggleMsg != "" ? haggleMsg : mood, w, 1), r.Center.X, y, haggleMsg != "" ? haggleGood ? new Color(52, 96, 40) : SealRed : InkSoft, 1, cx: true);
            }
        }
        else ui.Ink("FOR THE REALM'S OWN: SIGN WITH IT FIRST.", r.Center.X, y + ui.U(6), SealRed, 1, cx: true);

        if (ui.Gilded(accept, blocked == null ? "SET YOUR SEAL" : blocked, "", blocked == null))
        {
            var err = C.Accept(s, c);
            note = err ?? "";
            if (err != null) return;
            sealedJob = c;
            sealedAt = Environment.TickCount64;
            selectedOfferId = -1;
            haggleMsg = "";
            AudioEngine.Current?.Play(Cue.WaxSeal);
        }
    }
}
