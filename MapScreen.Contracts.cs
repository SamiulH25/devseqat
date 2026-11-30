using Microsoft.Xna.Framework;

namespace Ironfield;

/// Redesigned Contract & Elders Desk: faction-unlocked peacetime jobs, 2-pane job board + live Negotiation Desk,
/// and Turn-In Debrief with completion choices.
sealed partial class MapScreen
{
    int selectedOfferId = -1;
    Contract? turningIn;
    TurnInResult? lastTurnIn;
    string haggleMsg = "";
    bool haggleGood;

    static string RealmTitle(string name) =>
        name.StartsWith("The ", StringComparison.OrdinalIgnoreCase) ? name.ToUpperInvariant() : "THE " + name.ToUpperInvariant();

    /// Contract tab (Towns & Castles): allegiance bar + ready turn-ins + 2-pane board & negotiation desk.
    void ContractTab(Settlement s, Rectangle body)
    {
        if (turningIn != null || lastTurnIn != null)
        {
            DrawTurnInView(s, body);
            return;
        }

        int cur = C.Captain.Contract;
        bool town = s.Kind == SettlementKind.Town;

        // Compact allegiance & service strip along the top.
        var bar = new Rectangle(body.X, body.Y, body.Width, ui.U(42));
        ui.VGrad(bar, new Color(40, 44, 54) * 0.9f, Kit.IronDark * 0.92f, 1);
        ui.Frame(bar, cur >= 0 ? SideColor(cur) * 0.65f : Color.White * 0.12f, ui.U(1));
        if (cur >= 0) ui.Shield(new Rectangle(bar.X + ui.U(8), bar.Y + ui.U(5), ui.U(26), ui.U(32)), Style.Sides[Style.PaletteOf(cur)]);
        else ui.Icon("flag", bar.X + ui.U(10), bar.Y + ui.U(11), Style.Dim, 2);

        int ax = bar.X + ui.U(42);
        string who = cur >= 0 ? $"SERVING {RealmTitle(C.FactionNames[cur])}" : "FREE CAPTAIN (UNALIGNED)";
        ui.TextFit(who, ax, bar.Y + ui.U(7), bar.Width - ui.U(320), cur >= 0 ? SideColor(cur) : Style.Text, 2);
        string sub = cur >= 0 ? "35% UPKEEP (85% SWORN) . WAR CONTRACTS UNLOCKED" : "OPEN JOBS AVAILABLE . SIGN WITH A REALM FOR WAR CONTRACTS";
        ui.TextFit(sub, ax, bar.Y + ui.U(25), bar.Width - ui.U(320), Style.Dim, 1);

        int bx = bar.Right - ui.U(8);
        if (cur >= 0)
        {
            int ew = ui.U(124);
            bx -= ew;
            if (ui.Button(new Rectangle(bx, bar.Y + ui.U(9), ew, ui.U(24)), C.Captain.Fealty ? "RENOUNCE" : "END SERVICE"))
                note = C.SignContract(-1) ?? "CONTRACT ENDED";
            bx -= ui.U(6);
        }
        if (cur != s.Faction && !C.Refuses(s))
        {
            int sw = ui.U(164);
            bx -= sw;
            if (ui.Button(new Rectangle(bx, bar.Y + ui.U(9), sw, ui.U(24)), $"SIGN WITH {C.FactionNames[s.Faction].ToUpperInvariant()}"))
                note = C.SignContract(s.Faction) ?? "SIGNED WITH REALM";
        }

        int y = bar.Bottom + ui.U(8);

        // Ready-to-turn-in banner (if any completed jobs can be handed in here).
        var ready = C.ReadyToTurnInAt(s);
        if (ready.Count > 0)
        {
            y = DrawTurnInBanner(s, new Rectangle(body.X, y, body.Width, ui.U(42)), ready) + ui.U(8);
        }

        if (!town)
        {
            // Castle: show service terms card.
            var info = Card(new Rectangle(body.X, y, body.Width, body.Bottom - y), cur >= 0 ? SideColor(cur) : Style.Dim);
            int iy = Heading(info.X, info.Y, info.Width, "REALM SERVICE");
            iy = Outcome(info.X, iy, info.Width, "coin", "PAYS 35% OF UPKEEP (85% AS SWORN SWORD)", 1);
            iy = Outcome(info.X, iy, info.Width, "skull", "BOUNTIES FOR BRIGANDS AND ENEMY LORDS", 1);
            iy = Outcome(info.X, iy, info.Width, "sword", "YOUR EMPLOYER'S ENEMIES BECOME YOURS", -1);
            iy += ui.U(8);
            ui.TextFit("VISIT A TOWN STEWARD OR VILLAGE ELDERS FOR INDIVIDUAL CONTRACTS AND NEGOTIATIONS.", info.X, iy, info.Width, Style.Dim, 1);
            return;
        }

        var offers = C.Offers(s).ToList();
        DrawContractDesk(s, new Rectangle(body.X, y, body.Width, body.Bottom - y), offers, "THE STEWARD'S BOARD", "NO WORK ON THE BOARD TODAY.");
    }

    /// Elders tab (Villages): ready turn-ins + 2-pane elders' board & negotiation desk.
    void EldersTab(Settlement s, Rectangle body)
    {
        if (turningIn != null || lastTurnIn != null)
        {
            DrawTurnInView(s, body);
            return;
        }
        int y = body.Y;
        var ready = C.ReadyToTurnInAt(s);
        if (ready.Count > 0)
            y = DrawTurnInBanner(s, new Rectangle(body.X, y, body.Width, ui.U(42)), ready) + ui.U(8);

        var offers = C.ElderOffers(s).ToList();
        DrawContractDesk(s, new Rectangle(body.X, y, body.Width, body.Bottom - y), offers, $"ELDERS OF {s.Name.ToUpperInvariant()}", "NOTHING TODAY. COME BACK IN A FEW DAYS.");
    }

    int DrawTurnInBanner(Settlement s, Rectangle r, List<Contract> ready)
    {
        ui.VGrad(r, Style.Ok * 0.24f, Style.Ok * 0.08f, 1);
        ui.Frame(r, Style.Ok, ui.U(1));
        ui.Rect(new Rectangle(r.X, r.Y, ui.U(4), r.Height), Style.Ok);
        var first = ready[0];
        int tx = r.X + ui.U(12);
        int cx = tx + ui.Chip(tx, r.Y + ui.U(6), $"READY TO TURN IN ({ready.Count})", Style.Ok) + ui.U(8);
        ui.TextFit(first.Text.ToUpperInvariant(), cx, r.Y + ui.U(8), r.Right - ui.U(170) - cx, Style.Text, 1);
        float bal = MathF.Max(0, first.Reward - first.AdvancePaid);
        ui.TextFit($"BALANCE DUE: {bal:0} CROWNS" + (first.AdvancePaid > 0 ? $" ({first.AdvancePaid:0} ALREADY PAID)" : ""), tx, r.Y + ui.U(24), r.Width - ui.U(180), Kit.Gilt, 1);
        if (ui.Gilded(new Rectangle(r.Right - ui.U(156), r.Y + ui.U(8), ui.U(148), ui.U(26)), "TURN IN JOB"))
        {
            turningIn = first;
            lastTurnIn = null;
            note = "";
        }
        return r.Bottom;
    }

    void DrawContractDesk(Settlement s, Rectangle area, List<Contract> offers, string boardTitle, string emptyMsg)
    {
        int leftW = (int)(area.Width * 0.53f);
        int rightW = area.Width - leftW - ui.U(12);
        var left = new Rectangle(area.X, area.Y, leftW, area.Height);
        var right = new Rectangle(left.Right + ui.U(12), area.Y, rightW, area.Height);

        // Sort open jobs before realm-locked war jobs.
        var sorted = offers.OrderBy(o => Campaign.IsWarContract(o) && o.Faction >= 0 && C.Captain.Contract != o.Faction ? 1 : 0).ToList();
        var selected = sorted.FirstOrDefault(o => o.Id == selectedOfferId) ?? sorted.FirstOrDefault();
        if (selected != null && selected.Id != selectedOfferId) { selectedOfferId = selected.Id; haggleMsg = ""; }

        // Left pane: Job Board
        int y = Heading(left.X, left.Y, left.Width, boardTitle, $"{C.S.Contracts.Count}/3 HELD");
        if (sorted.Count == 0)
        {
            var empty = Card(new Rectangle(left.X, y, left.Width, ui.U(48)));
            ui.Icon("clock", empty.X, empty.Y + ui.U(4), Style.Dim, 2);
            ui.TextFit(emptyMsg, empty.X + ui.U(26), empty.Y + ui.U(9), empty.Width - ui.U(26), Style.Dim, 1);
        }
        else
        {
            int rh = ui.U(50), gap = ui.U(5);
            foreach (var o in sorted)
            {
                if (y + rh > left.Bottom) break;
                bool isSel = selected == o;
                bool war = Campaign.IsWarContract(o);
                bool locked = war && o.Faction >= 0 && C.Captain.Contract != o.Faction;
                var row = new Rectangle(left.X, y, left.Width, rh);
                ui.VGrad(row, isSel ? Kit.Mul(Kit.Gilt, 0.26f) : Color.White * (ui.Hover(row) ? 0.08f : 0.04f), isSel ? Kit.Mul(Kit.Gilt, 0.08f) : Color.White * 0.015f, 1);
                ui.Frame(row, isSel ? Kit.Gilt : Color.White * 0.08f, ui.U(1));
                ui.Rect(new Rectangle(row.X, row.Y, ui.U(3), row.Height), locked ? Style.Warn : isSel ? Kit.Gilt : Style.Ok);

                var tile = new Rectangle(row.X + ui.U(8), row.Y + ui.U(9), ui.U(30), ui.U(30));
                ui.Rect(tile, Kit.Mul(Kit.Gilt, 0.14f));
                ui.Frame(tile, Kit.GiltDark, ui.U(1));
                ui.Icon(JobIcon(o), tile.X + ui.U(5), tile.Y + ui.U(5), locked ? Style.Dim : Kit.Gilt, 2);

                int tx = tile.Right + ui.U(8), tw = row.Right - ui.U(10) - tx;
                ui.TextFit(o.Text.ToUpperInvariant(), tx, row.Y + ui.U(8), tw, locked ? Style.Dim : Style.Text, 1);

                // Bottom metadata strip
                int fx = tx, fy = row.Bottom - ui.U(16);
                fx += ui.Chip(fx, fy - ui.U(2), war ? (locked ? "SIGNED ONLY" : "WAR JOB") : "OPEN", war ? Style.Warn : Style.Ok) + ui.U(6);
                float pay = o.Reward + (o.Then?.Reward ?? 0);
                if (pay > 0) { Price(fx, fy, pay); fx += ui.U(20) + ui.TW($"{pay:0}", 1); }
                else { ui.Text("ON ARRIVAL", fx, fy, Kit.Gilt, 1); fx += ui.TW("ON ARRIVAL", 1) + ui.U(8); }
                float days = MathF.Max(1, (o.Deadline - (float)C.S.Hours) / 24);
                ui.Icon("clock", fx, fy, Style.Dim, 1);
                ui.Text($"{days:0}D", fx + ui.U(11), fy, Style.Dim, 1);

                int threat = C.ContractThreat(o);
                string tLbl = threat == 3 ? "HIGH" : threat == 2 ? "MED" : "LOW";
                ui.TextR(tLbl, row.Right - ui.U(8), fy, threat == 3 ? Style.Bad : threat == 2 ? Style.Warn : Style.Ok, 1);

                if (ui.Clicked(row)) { selectedOfferId = o.Id; haggleMsg = ""; }
                y = row.Bottom + gap;
            }
        }

        // Right pane: Contract Dossier & Negotiation Desk
        int ry = Heading(right.X, right.Y, right.Width, "NEGOTIATION DESK", C.IsTavernWarm(s) ? "WARM ROOM +15%" : "");
        var desk = new Rectangle(right.X, ry, right.Width, right.Bottom - ry);
        var inner = Card(desk, selected != null ? Kit.Gilt : Style.Dim);
        if (selected == null)
        {
            ui.TextFit("SELECT A CONTRACT ON THE LEFT TO INSPECT TERMS AND NEGOTIATE.", inner.X, inner.Y + ui.U(12), inner.Width, Style.Dim, 1);
            return;
        }

        int dy = inner.Y;
        foreach (var line in ui.Wrap(selected.Text.ToUpperInvariant(), inner.Width).Take(2))
        {
            ui.Text(line, inner.X, dy, Style.Text, 1);
            dy += ui.U(12);
        }
        dy += ui.U(4);

        // Terms summary box
        var terms = new Rectangle(inner.X, dy, inner.Width, ui.U(52));
        ui.Rect(terms, Color.Black * 0.28f);
        ui.Frame(terms, Kit.GiltDark * 0.7f, ui.U(1));
        int tCol = terms.Width / 3;
        float totalPay = selected.Reward + (selected.Then?.Reward ?? 0);
        ui.Text("PAY", terms.X + ui.U(8), terms.Y + ui.U(6), Style.Dim, 1);
        if (totalPay > 0) { ui.Icon("coin", terms.X + ui.U(8), terms.Y + ui.U(22), Kit.Gilt, 1); ui.Text($"{totalPay:0}", terms.X + ui.U(20), terms.Y + ui.U(20), Kit.Gilt, 2); }
        else ui.Text("ARRIVAL", terms.X + ui.U(8), terms.Y + ui.U(20), Kit.Gilt, 2);
        if (selected.PayBumps > 0) ui.Text($"+{selected.PayBumps * 15}%", terms.X + ui.U(8), terms.Y + ui.U(39), Style.Ok, 1);

        ui.Text("ADVANCE", terms.X + tCol + ui.U(4), terms.Y + ui.U(6), Style.Dim, 1);
        float adv = selected.AdvanceAsked && selected.Reward > 0 ? MathF.Round(selected.Reward * 0.25f) : 0;
        if (adv > 0) { ui.Icon("coin", terms.X + tCol + ui.U(4), terms.Y + ui.U(22), Style.Ok, 1); ui.Text($"{adv:0}", terms.X + tCol + ui.U(16), terms.Y + ui.U(20), Style.Ok, 2); }
        else ui.Text("NONE", terms.X + tCol + ui.U(4), terms.Y + ui.U(20), Style.Dim, 2);
        if (adv > 0) ui.Text("UPFRONT", terms.X + tCol + ui.U(4), terms.Y + ui.U(39), Style.Ok, 1);

        float dLeft = MathF.Max(1, (selected.Deadline - (float)C.S.Hours) / 24);
        ui.Text("DEADLINE", terms.X + tCol * 2 + ui.U(4), terms.Y + ui.U(6), Style.Dim, 1);
        ui.Text($"{dLeft:0} DAYS", terms.X + tCol * 2 + ui.U(4), terms.Y + ui.U(20), Style.Text, 2);
        if (selected.TimeBumps > 0) ui.Text($"+{selected.TimeBumps * 3}D", terms.X + tCol * 2 + ui.U(4), terms.Y + ui.U(39), Style.Ok, 1);
        dy = terms.Bottom + ui.U(10);

        string? blocked = C.CannotAccept(s, selected);
        bool realmLocked = blocked == "SIGN WITH THIS FACTION FOR WAR CONTRACTS";

        if (!realmLocked)
        {
            // Patience bar
            int maxP = C.IsTavernWarm(s) ? 4 : 3;
            ui.Text("EMPLOYER PATIENCE", inner.X, dy + ui.U(2), Style.Dim, 1);
            int px = inner.Right - maxP * ui.U(16);
            for (int i = 0; i < maxP; i++)
            {
                var pip = new Rectangle(px + i * ui.U(16), dy, ui.U(12), ui.U(10));
                ui.Rect(pip, i < selected.Patience ? (selected.Patience == 1 ? Style.Warn : Kit.Gilt) : Color.White * 0.10f);
                ui.Frame(pip, Color.Black * 0.6f, ui.U(1));
            }
            dy += ui.U(18);

            // Three negotiation buttons
            int nbw = (inner.Width - ui.U(8)) / 3, nbh = ui.U(34);
            bool canPay = selected.PayBumps < 3 && selected.Patience > 0;
            bool canAdv = !selected.AdvanceAsked && selected.Reward > 0 && selected.Patience > 0;
            bool canTime = selected.TimeBumps < 2 && selected.Patience > 0;

            void RunHaggle(string ask)
            {
                var (ok, walked, msg) = C.Negotiate(s, selected, ask);
                haggleMsg = msg;
                haggleGood = ok;
                if (walked) { selectedOfferId = -1; note = msg; }
            }

            if (ui.Button(new Rectangle(inner.X, dy, nbw, nbh), "MORE PAY", canPay, canPay ? $"{C.HaggleChance(s, selected, "pay") * 100:0}%" : "MAX"))
                RunHaggle("pay");
            if (ui.Button(new Rectangle(inner.X + nbw + ui.U(4), dy, nbw, nbh), "ADVANCE", canAdv, canAdv ? $"{C.HaggleChance(s, selected, "advance") * 100:0}%" : (selected.AdvanceAsked ? "SET" : "-")))
                RunHaggle("advance");
            if (ui.Button(new Rectangle(inner.X + (nbw + ui.U(4)) * 2, dy, nbw, nbh), "+3 DAYS", canTime, canTime ? $"{C.HaggleChance(s, selected, "time") * 100:0}%" : "MAX"))
                RunHaggle("time");
            dy += nbh + ui.U(8);

            if (haggleMsg != "")
            {
                ui.TextFit(haggleMsg, inner.X, dy, inner.Width, haggleGood ? Style.Ok : Style.Warn, 1);
                dy += ui.U(14);
            }
            else
            {
                ui.TextFit("CHARM, RENOWN & A WARM TAVERN IMPROVE YOUR ODDS.", inner.X, dy, inner.Width, Style.Dim, 1);
                dy += ui.U(14);
            }
        }
        else
        {
            ui.TextFit("WAR CONTRACT: SIGN WITH THIS REALM ABOVE TO NEGOTIATE OR ACCEPT.", inner.X, dy + ui.U(8), inner.Width, Style.Warn, 1);
        }

        // Accept button pinned to bottom of desk
        var accRect = new Rectangle(inner.X, inner.Bottom - ui.U(32), inner.Width, ui.U(32));
        bool canAccept = blocked == null;
        string accLabel = canAccept ? "ACCEPT TERMS" : (blocked ?? "UNAVAILABLE");
        string accSide = canAccept ? (adv > 0 ? $"+{adv:0} NOW" : totalPay > 0 ? $"{totalPay:0} CROWNS" : "ON ARRIVAL") : "";
        if (ui.Gilded(accRect, accLabel, accSide, canAccept))
        {
            var err = C.Accept(s, selected);
            note = err ?? "CONTRACT ACCEPTED";
            if (err == null) { selectedOfferId = -1; haggleMsg = ""; }
        }
    }

    void DrawTurnInView(Settlement s, Rectangle body)
    {
        var card = Card(body, Style.Ok);
        if (lastTurnIn is TurnInResult res)
        {
            int y = Heading(card.X, card.Y, card.Width, "CONTRACT SETTLED");
            ui.TextFit(res.Title.ToUpperInvariant(), card.X, y + ui.U(4), card.Width, Style.Text, 2);
            y += ui.U(28);
            ui.TextFit($"ISSUED BY: {res.Giver.ToUpperInvariant()}", card.X, y, card.Width, Style.Dim, 1);
            y += ui.U(22);
            y = Outcome(card.X, y, card.Width, "coin", $"BALANCE PAID: +{res.BalancePaid:0} CROWNS" + (res.AdvancePaid > 0 ? $" (OF {res.TotalReward:0}C TOTAL, {res.AdvancePaid:0}C PAID UPFRONT)" : ""), 1);
            y = Outcome(card.X, y, card.Width, "crown", $"RENOWN GAINED: +{res.RenownGained:0}", 1);
            if (res.ExtraEffect != "") y = Outcome(card.X, y, card.Width, "flag", res.ExtraEffect.ToUpperInvariant(), 1);
            if (ui.Gilded(new Rectangle(card.Center.X - ui.U(100), card.Bottom - ui.U(34), ui.U(200), ui.U(32)), "CONTINUE"))
            {
                lastTurnIn = null;
                turningIn = null;
            }
            return;
        }

        var c = turningIn!;
        int cy = Heading(card.X, card.Y, card.Width, "TURN IN COMPLETED JOB");
        ui.TextFit(c.Text.ToUpperInvariant(), card.X, cy + ui.U(4), card.Width, Kit.Gilt, 2);
        cy += ui.U(28);

        float balance = MathF.Max(0, c.Reward - c.AdvancePaid);
        ui.TextFit($"NEGOTIATED PAY: {c.Reward:0}C   .   ADVANCE PAID: {c.AdvancePaid:0}C   .   BALANCE DUE: {balance:0}C", card.X, cy, card.Width, Kit.Parchment, 1);
        cy += ui.U(26);

        // 3 completion choice cards side by side
        int cw = (card.Width - ui.U(20)) / 3;
        int ch = Math.Min(ui.U(140), card.Bottom - cy - ui.U(44));
        bool canHazard = C.CanDemandHazardBonus(c, s);
        float halfPay = MathF.Round(balance * 0.5f);
        float hazardPay = balance + MathF.Round(c.Reward * 0.2f);

        void ChoiceCard(int idx, string title, string line1, string line2, string btnText, bool enabled, Color edge, string choice)
        {
            var r = new Rectangle(card.X + idx * (cw + ui.U(10)), cy, cw, ch);
            var inn = Card(r, enabled ? edge : Style.Dim, enabled);
            ui.TextFit(title, inn.X, inn.Y, inn.Width, enabled ? edge : Style.Dim, 1);
            ui.TextFit(line1, inn.X, inn.Y + ui.U(20), inn.Width, Style.Text, 1);
            ui.TextFit(line2, inn.X, inn.Y + ui.U(36), inn.Width, Style.Dim, 1);
            if (ui.Button(new Rectangle(inn.X, inn.Bottom - ui.U(28), inn.Width, ui.U(28)), btnText, enabled))
            {
                lastTurnIn = C.TurnIn(c, choice, s);
                turningIn = null;
            }
        }

        ChoiceCard(0, "COLLECT COIN", $"+{balance:0} CROWNS", "+5 RENOWN . STANDARD TERMS", "TAKE FULL PAY", true, Kit.Gilt, "coin");
        ChoiceCard(1, "TAKE HALF FOR GOODWILL", $"+{halfPay:0} CROWNS", "+12 RENOWN . PROSPERITY & FAVOUR", "BUILD GOODWILL", true, Style.Ok, "goodwill");
        ChoiceCard(2, "DEMAND HAZARD BONUS", $"+{hazardPay:0} CROWNS (+20%)", canHazard ? "+3 RENOWN . CHARM/FAME LEVERAGE" : "NEEDS CHARM 30, RENOWN 120 OR WARM ROOM", "DEMAND BONUS", canHazard, Style.Warn, "hazard");

        if (ui.Button(new Rectangle(card.X, card.Bottom - ui.U(30), ui.U(120), ui.U(28)), "BACK"))
            turningIn = null;
    }
}
