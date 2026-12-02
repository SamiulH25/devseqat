using Microsoft.Xna.Framework;

namespace Ironfield;

/// Redesigned Tavern screen: 2-column hearth-and-timber layout with Taproom actions (Buy a Round, Tip Innkeeper, Feast,
/// Wanderer) on the left and categorized Rumours & Hidden Leads with concrete gameplay effects on the right.
sealed partial class MapScreen
{
    void TavernTab(Settlement s, Rectangle body)
    {
        bool warm = C.IsTavernWarm(s);
        bool feasted = C.HasBuff("feasted");

        // Top tavern header banner: procedural inn name + active buffs.
        var head = new Rectangle(body.X, body.Y, body.Width, ui.U(34));
        ui.VGrad(head, new Color(76, 48, 28) * 0.85f, new Color(34, 22, 14) * 0.92f, 1);
        ui.Frame(head, Kit.GiltDark, ui.U(1));
        ui.Rect(new Rectangle(head.X, head.Bottom - ui.U(1), head.Width, ui.U(1)), Kit.Gilt * 0.55f);
        ui.Icon("mug", head.X + ui.U(10), head.Y + ui.U(9), Kit.Gilt, 2);
        string title = $"{C.TavernName(s).ToUpperInvariant()}  .  {s.Name.ToUpperInvariant()}";
        ui.TextFit(title, head.X + ui.U(32), head.Y + ui.U(9), head.Width - ui.U(260), Kit.Gilt, 2);

        int cx = head.Right - ui.U(8);
        if (feasted)
        {
            string fl = $"FEASTED {C.BuffDays("feasted"):0.0}D";
            int cw = ui.TW(fl, 1) + ui.U(14);
            cx -= cw;
            ui.Chip(cx, head.Y + ui.U(10), fl, Style.Ok);
            cx -= ui.U(6);
        }
        if (warm)
        {
            string wl = $"WARM ROOM {C.TavernWarmHours(s):0}H (+15% HAGGLE)";
            int cw = ui.TW(wl, 1) + ui.U(14);
            cx -= cw;
            ui.Chip(cx, head.Y + ui.U(10), wl, Kit.Gilt);
        }
        else
        {
            string ql = (C.S.Hours % 24) is >= 20 or < 5 ? "EVENING CROWD" : "MIDDAY TAPROOM";
            ui.TextR(ql, cx, head.Y + ui.U(12), Style.Dim, 1);
        }

        int top = head.Bottom + ui.U(10);
        int colH = body.Bottom - top;
        int leftW = (int)(body.Width * 0.43f);
        int rightW = body.Width - leftW - ui.U(12);
        var left = new Rectangle(body.X, top, leftW, colH);
        var right = new Rectangle(left.Right + ui.U(12), top, rightW, colH);

        DrawTaproomColumn(s, left, warm, feasted);
        if (C.ActiveDice != null && C.ActiveDice.SettlementId == s.Id) DrawTavernDicePanel(s, right);
        else DrawRumoursColumn(s, right);
    }

    void DrawTaproomColumn(Settlement s, Rectangle col, bool warm, bool feasted)
    {
        int y = Heading(col.X, col.Y, col.Width, "THE TAPROOM");
        int bw = ui.U(118), bh = ui.U(22), gap = ui.U(5);

        // 1. Buy a Round
        int rh = ui.U(44);
        var r1 = new Rectangle(col.X, y, col.Width, rh);
        TavernCard(r1, warm ? Kit.Gilt : Kit.GiltDark);
        ui.Icon("mug", r1.X + ui.U(10), r1.Y + ui.U(10), Kit.Gilt, 2);
        int tx = r1.X + ui.U(34), tw = r1.Width - bw - ui.U(46);
        ui.TextFit("BUY A ROUND FOR THE ROOM", tx, r1.Y + ui.U(6), tw, Kit.Parchment, 1);
        ui.TextFit(warm ? "ROOM WARMED: +15% HAGGLE & EXTRA RUMOUR" : "+4 COHESION . +15% HAGGLE . +1 RUMOUR", tx, r1.Y + ui.U(22), tw, warm ? Kit.Gilt : Style.Dim, 1);
        if (ui.Button(new Rectangle(r1.Right - bw - ui.U(8), r1.Center.Y - bh / 2, bw, bh), warm ? "WARMED" : "BUY ROUND", !warm && C.S.Gold >= C.BuyRoundPrice, warm ? "" : $"{C.BuyRoundPrice}"))
            note = C.BuyRound(s) ?? "THE ROOM WARMS TO YOU";
        y = r1.Bottom + gap;

        // 2. Tip the Innkeeper
        bool canTip = C.CanTipInnkeeper(s);
        var r2 = new Rectangle(col.X, y, col.Width, rh);
        TavernCard(r2, canTip ? Style.Ok : Style.Dim);
        ui.Icon("coin", r2.X + ui.U(10), r2.Y + ui.U(10), Kit.Gilt, 2);
        ui.TextFit("TIP THE INNKEEPER", tx, r2.Y + ui.U(6), tw, Kit.Parchment, 1);
        ui.TextFit(canTip ? "UNCOVERS A HIDDEN STASH OR SECRET BOUNTY" : "NO NEW WHISPERS FOR A FEW DAYS", tx, r2.Y + ui.U(22), tw, Style.Dim, 1);
        if (ui.Button(new Rectangle(r2.Right - bw - ui.U(8), r2.Center.Y - bh / 2, bw, bh), canTip ? "TIP HIM" : "ASK LATER", canTip && C.S.Gold >= Campaign.TipInnkeeperPrice, canTip ? $"{Campaign.TipInnkeeperPrice}" : ""))
        {
            var (err, lead) = C.TipInnkeeper(s);
            note = err ?? (lead != null ? $"LEAD UNCOVERED: {lead.Title.ToUpperInvariant()}" : "DONE");
        }
        y = r2.Bottom + gap;

        // 3. Hold a Feast
        var r3 = new Rectangle(col.X, y, col.Width, rh);
        TavernCard(r3, feasted ? Style.Ok : Kit.GiltDark);
        Goblet(r3.X + ui.U(10), r3.Y + ui.U(12));
        ui.TextFit("FEAST THE COMPANY", tx, r3.Y + ui.U(6), tw, Kit.Parchment, 1);
        ui.TextFit(feasted ? $"FEASTED: {C.BuffDays("feasted"):0.0} DAYS LEFT" : "3 DAYS STRONGER & STEADIER IN BATTLE", tx, r3.Y + ui.U(22), tw, feasted ? Style.Ok : Style.Dim, 1);
        if (ui.Button(new Rectangle(r3.Right - bw - ui.U(8), r3.Center.Y - bh / 2, bw, bh), feasted ? "FEASTED" : "HOLD FEAST", !feasted && C.S.Gold >= C.FeastPrice, feasted ? "" : $"{C.FeastPrice}"))
            note = C.Feast(s) ?? "THE COMPANY FEASTS";
        y = r3.Bottom + gap;

        // 4. Crowns & Bones (Tavern Dice)
        var visitingLord = C.HallFolk(s).FirstOrDefault(c => c.Kind == "lord" && !c.Dead);
        var rDice = new Rectangle(col.X, y, col.Width, rh);
        TavernCard(rDice, Kit.Gilt);
        ui.Icon("crown", rDice.X + ui.U(10), rDice.Y + ui.U(10), Kit.Gilt, 2);
        ui.TextFit("CROWNS & BONES (DICE)", tx, rDice.Y + ui.U(6), tw, Kit.Gilt, 1);
        ui.TextFit(visitingLord != null ? $"PLAY {visitingLord.Name.ToUpperInvariant()} (120C + FAVOUR) OR REGULARS" : "CAST 3 BONES . WAGER COIN BY LOCAL RULES", tx, rDice.Y + ui.U(22), tw, Style.Dim, 1);
        int dbw = ui.U(56);
        if (ui.Button(new Rectangle(rDice.Right - dbw * 2 - ui.U(12), rDice.Center.Y - bh / 2, dbw, bh), "40C", C.S.Gold >= 40))
            note = C.StartDiceGame(s, "regular", 40) ?? "";
        if (ui.Button(new Rectangle(rDice.Right - dbw - ui.U(8), rDice.Center.Y - bh / 2, dbw, bh), visitingLord != null ? "LORD" : "120C", C.S.Gold >= 120))
            note = C.StartDiceGame(s, visitingLord != null ? "lord" : "merchant", 120, visitingLord) ?? "";
        y = rDice.Bottom + ui.U(8);

        // 4. At the Corner Table (Wanderer / Companion)
        if (y + ui.U(64) <= col.Bottom)
        {
            y = Heading(col.X, y, col.Width, "AT THE CORNER TABLE");
            var r4 = new Rectangle(col.X, y, col.Width, Math.Min(ui.U(84), col.Bottom - y));
            TavernCard(r4, Kit.Gilt);
            if (C.WandererAt(s) is Character w)
            {
                int ps = Math.Min(ui.U(52), r4.Height - ui.U(12));
                var port = new Rectangle(r4.X + ui.U(8), r4.Center.Y - ps / 2, ps, ps);
                PortraitWell(UnitType.Captain, port, 2);
                ui.Frame(port, Kit.GiltDark, ui.U(1));
                int wx = port.Right + ui.U(8), ww = r4.Right - bw - ui.U(16) - wx;
                ui.TextFit(w.Name.ToUpperInvariant(), wx, r4.Y + ui.U(8), ww, Kit.Gilt, 2);
                string traits = w.Traits.Count > 0 ? string.Join(", ", w.Traits).ToUpperInvariant() : "FREE SWORD";
                ui.TextFit($"{w.Role.ToUpperInvariant()} . {traits}", wx, r4.Y + ui.U(28), ww, Kit.Parchment, 1);
                ui.TextFit(RoleTextOf(w.Role).ToUpperInvariant(), wx, r4.Y + ui.U(42), ww, Style.Dim, 1);
                int wp = C.WandererPrice(w);
                if (ui.Button(new Rectangle(r4.Right - bw - ui.U(8), r4.Center.Y - bh / 2, bw, bh), "HIRE HERO", C.S.Gold >= wp, $"{wp}"))
                    note = C.HireWanderer(s) ?? "HE JOINS YOUR HOUSEHOLD";
            }
            else
            {
                ui.TextFit("NO WANDERER IS DRINKING HERE TONIGHT.", r4.X + ui.U(12), r4.Y + ui.U(14), r4.Width - ui.U(24), Style.Dim, 1);
                ui.TextFit("HEROES TRAVEL BETWEEN TOWNS SEEKING A CAPTAIN.", r4.X + ui.U(12), r4.Y + ui.U(30), r4.Width - ui.U(24), Style.Dim * 0.8f, 1);
            }
        }
    }

    void DrawRumoursColumn(Settlement s, Rectangle col)
    {
        var leads = C.LeadsAt(s);
        var talks = C.Rumours(s);
        int y = Heading(col.X, col.Y, col.Width, "WHISPERS & LEADS", $"{leads.Count} LEADS . {talks.Count} RUMOURS");
        int bw = ui.U(136), bh = ui.U(24), gap = ui.U(6);

        // Bard / Legend callout
        if (C.TavernLegendLine(s) is { Length: > 0 } bard && y + ui.U(30) <= col.Bottom)
        {
            var brow = new Rectangle(col.X, y, col.Width, ui.U(28));
            TavernCard(brow, Kit.Gilt);
            ui.Icon("crown", brow.X + ui.U(8), brow.Y + ui.U(6), Kit.Gilt, 2);
            ui.TextFit(bard, brow.X + ui.U(28), brow.Y + ui.U(10), brow.Width - ui.U(36), Kit.Gilt, 1);
            y = brow.Bottom + gap;
        }

        // Hidden Leads (Secret Bounties & Stashes)
        foreach (var lead in leads)
        {
            int rh = ui.U(56);
            if (y + rh > col.Bottom) break;
            bool isBounty = lead.Kind == "bounty";
            var row = new Rectangle(col.X, y, col.Width, rh);
            TavernCard(row, isBounty ? Style.Warn : Style.Ok);
            int tx = row.X + ui.U(10), tw = row.Width - bw - ui.U(24);
            int cx = tx;
            cx += ui.Chip(cx, row.Y + ui.U(6), isBounty ? "SECRET BOUNTY" : "HIDDEN STASH", isBounty ? Style.Warn : Style.Ok) + ui.U(6);
            ui.TextFit(lead.Title.ToUpperInvariant(), cx, row.Y + ui.U(8), row.Right - bw - ui.U(16) - cx, Kit.Gilt, 1);
            int ly = row.Y + ui.U(24);
            foreach (var line in ui.Wrap(lead.Detail.ToUpperInvariant(), tw).Take(2))
            {
                ui.Text(line, tx, ly, Kit.Parchment, 1);
                ly += ui.U(11);
            }
            var btn = new Rectangle(row.Right - bw - ui.U(8), row.Center.Y - bh / 2, bw, bh);
            if (isBounty)
            {
                bool full = C.S.Contracts.Count >= 3;
                if (ui.Button(btn, full ? "3 JOBS HELD" : "TAKE BOUNTY", !full, full ? "" : $"{lead.Reward:0}"))
                    note = C.AcceptLeadBounty(s, lead) ?? "SECRET BOUNTY ACCEPTED";
            }
            else
            {
                if (ui.Button(btn, "RIDE THERE", true, ShortBearing(Campaign.Bearing(s.Pos, lead.Pos))))
                {
                    C.MoveTo(lead.Pos);
                    questMark = lead.Pos;
                    panel = PanelKind.None;
                    at = null;
                }
            }
            y = row.Bottom + gap;
        }

        // Tavern Rumours with explicit gameplay impact chips
        foreach (var talk in talks)
        {
            int rh = ui.U(52);
            if (y + rh > col.Bottom) break;
            var row = new Rectangle(col.X, y, col.Width, rh);
            Color edge = talk.Kind switch { "threat" => Style.Bad, "intel" => Kit.Gilt, "site" => Style.Ok, _ => Kit.GiltDark };
            TavernCard(row, edge);
            int tx = row.X + ui.U(10), tw = row.Width - bw - ui.U(24);
            int cx = tx;
            if (talk.Kind != "rumour")
                cx += ui.Chip(cx, row.Y + ui.U(6), talk.Kind.ToUpperInvariant(), edge) + ui.U(6);
            if (talk.Impact != "")
                ui.TextFit(talk.Impact, cx, row.Y + ui.U(8), row.Right - bw - ui.U(16) - cx, talk.TargetId >= 0 ? Style.Ok : Style.Dim, 1);
            int ly = row.Y + ui.U(23);
            foreach (var line in ui.Wrap("\"" + talk.Text.ToUpperInvariant() + "\"", tw).Take(2))
            {
                ui.Text(line, tx, ly, Kit.Parchment, 1);
                ly += ui.U(11);
            }
            if (talk.At != s.Pos)
            {
                string lbl = talk.TargetId >= 0 ? "TRACK INTEL" : "RIDE THERE";
                if (ui.Button(new Rectangle(row.Right - bw - ui.U(8), row.Center.Y - bh / 2, bw, bh), lbl, true, ShortBearing(Campaign.Bearing(s.Pos, talk.At))))
                {
                    C.Follow(talk);
                    questMark = talk.At;
                    panel = PanelKind.None;
                    at = null;
                }
            }
            y = row.Bottom + gap;
        }
    }

    static string ShortBearing(string b) => b.ToLowerInvariant() switch
    {
        "north" => "N", "north-east" => "NE", "east" => "E", "south-east" => "SE",
        "south" => "S", "south-west" => "SW", "west" => "W", "north-west" => "NW",
        _ => b.ToUpperInvariant(),
    };

    void TavernCard(Rectangle r, Color edge)
    {
        Overflow.Box(r);
        ui.VGrad(r, new Color(96, 62, 36) * (ui.Hover(r) ? 0.34f : 0.24f), new Color(46, 30, 18) * 0.30f, 1);
        ui.Frame(r, Color.White * 0.08f, ui.U(1));
        ui.Rect(new Rectangle(r.X, r.Y, ui.U(3), r.Height), edge);
    }

    /// A gilt goblet, drawn for the feast row (the icon set has none).
    void Goblet(int x, int y)
    {
        var gold = new Color(255, 214, 120);
        for (int pass = 0; pass < 2; pass++)
        {
            var c = pass == 0 ? Color.Black * 0.8f : gold;
            int o = pass == 0 ? ui.U(1) : 0;
            ui.Rect(new Rectangle(x + o, y + o, ui.U(14), ui.U(2)), c);
            ui.Rect(new Rectangle(x + ui.U(1) + o, y + ui.U(2) + o, ui.U(12), ui.U(5)), c);
            ui.Rect(new Rectangle(x + ui.U(3) + o, y + ui.U(7) + o, ui.U(8), ui.U(2)), c);
            ui.Rect(new Rectangle(x + ui.U(6) + o, y + ui.U(9) + o, ui.U(2), ui.U(8)), c);
            ui.Rect(new Rectangle(x + ui.U(3) + o, y + ui.U(17) + o, ui.U(8), ui.U(3)), c);
        }
        ui.Rect(new Rectangle(x + ui.U(2), y + ui.U(2), ui.U(10), ui.U(2)), new Color(150, 40, 50));
        ui.Rect(new Rectangle(x + ui.U(2), y + ui.U(4), ui.U(2), ui.U(3)), Color.White * 0.6f);
    }
}
