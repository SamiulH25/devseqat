using Microsoft.Xna.Framework;

namespace Ironfield;

/// The quests screen (J, docs/archive/PLAYTEST.md PT3): what you hold, what is offered on the boards you have seen, and what you
/// finished or failed. SHOW ME looks at the place on the map; PIN puts one quest on the HUD.
sealed partial class MapScreen
{
    int questTab;
    /// The quest SHOW ME marked on the map; its mark goes when the quest does.
    QuestView? questMark;

    /// A rumour's or a lord's spot marked on the map, until you get there.
    Vector2? spotMark;

    /// Where the marked quest points now (a finished job points to where it is turned in); forgets one that is over.
    Vector2? ShownQuest()
    {
        if (questMark is not { } q) return null;
        if (q.Id >= 0)
        {
            if (C.S.Contracts.FirstOrDefault(c => c.Id == q.Id) is Contract held) return C.PlaceOf(held).Place;
            if (q.State == "AVAILABLE" && C.S.Settlements.Any(s => s.Offers.Any(o => o.Id == q.Id))) return q.Place;
        }
        else if (C.QuestList().Any(o => o.Id == q.Id && o.State == q.State && o.Title == q.Title)) return q.Place; // promises and loans
        questMark = null;
        return null;
    }

    void QuestsPanel()
    {
        var all = C.QuestList();
        var groups = new[] { all.Where(q => q.State == "ACTIVE").ToList(), all.Where(q => q.State == "AVAILABLE").ToList(), all.Where(q => q.State is "DONE" or "FAILED").ToList() };
        // As tall as the open tab needs, within the screen.
        var r = Modal(900, Math.Clamp(58 + Math.Max(1, groups[questTab].Count) * 52 + 96, 220, 640), "QUESTS");
        var tabs = new[] { $"YOURS ({groups[0].Count})", $"ON OFFER ({groups[1].Count})", "DONE AND FAILED" };
        int pick = ui.Tabs(new Rectangle(r.X + ui.U(20), r.Y + ui.U(24), r.Width - ui.U(40), ui.U(22)), tabs, questTab);
        if (pick >= 0) { questTab = pick; note = ""; }
        var list = groups[questTab];
        int x = r.X + ui.U(20), y = r.Y + ui.U(58), w = r.Width - ui.U(40), rh = ui.U(62);
        if (list.Count == 0)
            ui.Text(questTab switch
            {
                0 => "YOU HOLD NO QUESTS. A TOWN'S STEWARD, A VILLAGE'S ELDERS AND THE LORDS YOU TALK TO HAVE WORK.",
                1 => "NO OFFERS YET. VISIT A TOWN'S STEWARD OR A VILLAGE'S ELDERS TO SEE THEIR WORK.",
                _ => "NOTHING FINISHED YET.",
            }, x, y + ui.U(4), Style.Dim, 1);
        foreach (var q in list)
        {
            if (y + rh > r.Bottom - ui.U(64)) { ui.Text($"+{list.Count - list.IndexOf(q)} MORE", x, y, Style.Dim, 1); break; }
            QuestRow(q, new Rectangle(x, y, w, rh));
            y += rh + ui.U(6);
        }
        Note(r);
        if (ui.Button(new Rectangle(r.X + r.Width / 2 - ui.U(90), r.Bottom - ui.U(40), ui.U(180), ui.U(30)), "CLOSE", note: ctl.Name(Act.QuestsScreen))) panel = CameFrom(PanelKind.Quests);
    }

    /// One quest: what to do and who asked on the left; reward, time left and the buttons on the right.
    void QuestRow(QuestView q, Rectangle box)
    {
        bool pinned = q.State == "ACTIVE" && q.Id >= 0 && C.S.PinnedQuest == q.Id;
        ui.Rect(box, q.Ready ? Style.Ok * 0.10f : pinned ? Kit.Gilt * 0.10f : Color.White * 0.04f);
        ui.Frame(box, q.Ready ? Style.Ok : pinned ? Kit.Gilt : Color.White * 0.10f, ui.U(1));
        int bx = box.Right - ui.U(8), by = box.Y + ui.U(20);
        // The buttons, right to left.
        if (q.State == "ACTIVE" && q.Id >= 0)
        {
            if (!q.Ready && C.S.Contracts.FirstOrDefault(c => c.Id == q.Id) is Contract active)
            {
                var ab = new Rectangle(bx - ui.U(74), by, ui.U(74), ui.U(22));
                if (ui.Button(ab, "ABANDON")) note = C.AbandonContract(active) ?? "CONTRACT ABANDONED";
                if (ui.Hover(ab)) note = "WALK AWAY FROM THIS JOB (-4 RENOWN; ANY ADVANCE RETURNED).";
                bx = ab.X - ui.U(6);
            }
            var pb = new Rectangle(bx - ui.U(66), by, ui.U(66), ui.U(22));
            if (ui.Button(pb, pinned ? "PINNED" : "PIN", true, "", pinned)) C.S.PinnedQuest = pinned ? -1 : q.Id;
            if (ui.Hover(pb)) note = pinned ? "ON THE MAP'S CORNER. CLICK TO TAKE IT OFF." : "PUT THIS QUEST IN THE MAP'S CORNER.";
            bx = pb.X - ui.U(6);
        }
        if (q.Place is Vector2 at)
        {
            var sb = new Rectangle(bx - ui.U(90), by, ui.U(90), ui.U(22));
            if (ui.Button(sb, "SHOW ME")) { questMark = q; spotMark = null; focus = at; follow = false; panel = PanelKind.None; }
            if (ui.Hover(sb)) note = $"LOOK AT {q.Where.ToUpperInvariant()} ON THE MAP.";
            bx = sb.X - ui.U(6);
        }
        // Reward and time, before the buttons.
        int ix = bx - ui.U(150);
        if (q.State is "DONE" or "FAILED")
        {
            ui.Chip(ix, by + ui.U(4), q.State, q.State == "DONE" ? Style.Ok : Style.Bad);
            ui.TextR($"DAY {(int)(q.Deadline / 24) + 1}", bx, by + ui.U(7), Style.Dim, 1);
        }
        else
        {
            if (q.Reward > 0) { ui.Icon("coin", ix, by + ui.U(1), Kit.Gilt, 1); ui.Text($"{q.Reward:0}", ix + ui.U(12), by + ui.U(1), Kit.Gilt, 1); }
            float days = (q.Deadline - (float)C.S.Hours) / 24;
            ui.Icon("clock", ix, by + ui.U(13), !q.Ready && days < 2 ? Style.Warn : Style.Dim, 1);
            ui.Text(q.Ready ? "NO LIMIT" : days < 2 ? $"{days:0.0} DAYS" : $"{days:0} DAYS", ix + ui.U(12), by + ui.U(13), !q.Ready && days < 2 ? Style.Warn : Style.Text, 1);
        }
        // What to do, and who asked and where.
        int tx = box.X + ui.U(10), tw = ix - tx - ui.U(10);
        int titleX = tx;
        if (q.Ready) titleX += ui.Chip(tx, box.Y + ui.U(12), "TURN IN", Style.Ok) + ui.U(6);
        ui.TextFit(q.Title.ToUpperInvariant(), titleX, box.Y + ui.U(11), ix - titleX - ui.U(10), Style.Text, 2);
        // Who asked, and where (left out when the task already names the place).
        bool named = q.Where != "" && q.Title.Contains(q.Where, StringComparison.OrdinalIgnoreCase);
        string whereTxt = q.Ready ? (q.Where != "" ? " . RETURN TO " + q.Where.ToUpperInvariant() : " . RETURN TO ANY TOWN")
            : (q.Where != "" && !named ? " . AT " + q.Where.ToUpperInvariant() : "");
        string advTxt = q.AdvancePaid > 0 ? $" . {q.AdvancePaid:0}C ADVANCE PAID" : "";
        string sub = q.Giver.ToUpperInvariant() + whereTxt + advTxt + (q.MoreSteps ? " . MORE TO DO AFTER" : "");
        ui.TextFit(sub, tx, box.Y + ui.U(40), tw, q.Ready ? Style.Ok : Color.Lerp(Style.Dim, Style.Text, 0.45f), 1);
    }

    /// The pinned quest's place (or the last one SHOW ME marked, or the first-campaign tutorial beacon) as a gold marker on the map.
    void QuestMark()
    {
        if (spotMark is { } spot && Vector2.Distance(spot, C.Player.Pos) < 3) spotMark = null;
        Vector2? at = spotMark ?? ShownQuest();
        string tag = "QUEST";
        bool tutBeacon = false;
        if (C.S.Contracts.FirstOrDefault(c => c.Id == C.S.PinnedQuest) is Contract pin && C.PlaceOf(pin).Place is Vector2 p) at ??= p;
        if (at == null && C.TutorialActive)
        {
            var tp = C.TutorialPrompt();
            if (tp.Beacon is Vector2 tb) { at = tb; tag = tp.BeaconLabel != "" ? tp.BeaconLabel : "TUTORIAL"; tutBeacon = true; }
        }
        if (at is not Vector2 w) return;
        if (!OnScreen(w, out var sp, out _))
        {
            if (!tutBeacon) return;
            // Off-screen tutorial beacon: pin a pulsing gilt pointer at the screen edge toward the target.
            var dir = sp - new Vector2(ui.W * 0.5f, ui.H * 0.5f);
            if (dir.LengthSquared() < 1) dir = Vector2.UnitX;
            dir.Normalize();
            float pad = ui.U(52);
            var edge = new Vector2(
                Math.Clamp(ui.W * 0.5f + dir.X * (ui.W * 0.45f), pad, ui.W - pad),
                Math.Clamp(ui.H * 0.5f + dir.Y * (ui.H * 0.45f), ui.U(120), ui.H - pad));
            float pulse = Ui.Instant ? 1f : 0.65f + 0.35f * MathF.Sin(Ui.Now * 5f);
            int ew = ui.TW(tag, 1) + ui.U(22), eh = ui.U(18);
            var er = new Rectangle((int)edge.X - ew / 2, (int)edge.Y - eh / 2, ew, eh);
            ui.Rect(er, Kit.IronDark * 0.94f);
            ui.Frame(er, Kit.Gilt * pulse, ui.U(2));
            ui.TextC($"> {tag} <", edge.X, er.Y + ui.U(5), Kit.Gilt, 1);
            return;
        }
        // A gold ring on the ground round the place, breathing, with a gold plate under it.
        float k = 1 + 0.14f * MathF.Sin(Ui.Now * 3.5f);
        float rx = ui.U(18) * k, ry = ui.U(8) * k;
        for (int i = 0; i < 32; i++)
        {
            float a2 = i / 32f * MathF.Tau;
            int px = (int)(sp.X + MathF.Cos(a2) * rx), py = (int)(sp.Y + MathF.Sin(a2) * ry);
            ui.Rect(new Rectangle(px - ui.U(2), py - ui.U(2), ui.U(5), ui.U(5)), Color.Black * 0.7f);
            ui.Rect(new Rectangle(px - ui.U(1), py - ui.U(1), ui.U(3), ui.U(3)), Kit.Gilt);
        }
        if (tutBeacon)
        {
            // Expanding outer ripple ring + bobbing pointer arrow above the tutorial target.
            float rip = Ui.Instant ? 0.5f : (Ui.Now * 0.85f) % 1f;
            float rrx = ui.U(18 + 26 * rip), rry = ui.U(8 + 12 * rip);
            float ra = (1f - rip) * 0.85f;
            for (int i = 0; i < 32; i++)
            {
                float a2 = i / 32f * MathF.Tau;
                int px = (int)(sp.X + MathF.Cos(a2) * rrx), py = (int)(sp.Y + MathF.Sin(a2) * rry);
                ui.Rect(new Rectangle(px - ui.U(1), py - ui.U(1), ui.U(3), ui.U(3)), Kit.Gilt * ra);
            }
            float bob = Ui.Instant ? 0f : MathF.Sin(Ui.Now * 5.5f) * ui.U(4);
            int ay = (int)(sp.Y - ry - ui.U(26) + bob);
            for (int row = 0; row < 6; row++)
            {
                int hw = ui.U(6 - row);
                ui.Rect(new Rectangle((int)sp.X - hw, ay + row * ui.U(2), hw * 2 + ui.U(1), ui.U(2)), Kit.Gilt);
            }
        }
        var lr = new Rectangle((int)sp.X - ui.TW(tag, 1) / 2 - ui.U(6), (int)(sp.Y + ry + ui.U(4)), ui.TW(tag, 1) + ui.U(12), ui.U(14));
        ui.Rect(new Rectangle(lr.X - ui.U(1), lr.Y - ui.U(1), lr.Width + ui.U(2), lr.Height + ui.U(2)), Color.Black * 0.85f);
        ui.Rect(lr, Kit.Gilt); // a gold plate, unlike the map's party tags
        ui.TextC(tag, sp.X, lr.Y + ui.U(3), Kit.IronDark, 1);
    }
}
