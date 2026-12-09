using Microsoft.Xna.Framework;

namespace Ironfield;

/// The tavern: on the left the common room painted, what can be done there as tiles and who sits in the corner; on the
/// right the rumours and hidden leads.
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

    EventArt? taproomArt;
    Microsoft.Xna.Framework.Graphics.Texture2D? taproomTex;
    int taproomFor = -1;

    /// The common room painted, its fire moving, with the innkeeper's word along the foot.
    void TaproomPicture(Settlement s, Rectangle r, string word)
    {
        if (taproomArt == null || taproomFor != s.Id)
        {
            taproomFor = s.Id;
            taproomArt = new EventArt("taproom" + s.Id, "taproom", EventSky.Night, C.Winter, Style.Sides[Style.PaletteOf(s.Faction)]);
            taproomTex ??= new Microsoft.Xna.Framework.Graphics.Texture2D(ui.Sb.GraphicsDevice, EventArt.W, EventArt.H);
            taproomTex.SetData(taproomArt.Px);
        }
        float kx = r.Width / (float)EventArt.W, ky = r.Height / (float)EventArt.H;
        ui.Sb.Draw(taproomTex!, r, Color.White);
        taproomArt.Animate(Environment.TickCount64 / 1000f, (x, y, w, h, c) =>
            ui.Rect(new Rectangle(r.X + (int)(x * kx), r.Y + (int)(y * ky), Math.Max(1, (int)(w * kx)), Math.Max(1, (int)(h * ky))), c));
        ui.Frame(r, Kit.GiltDark, ui.U(2));
        var foot = new Rectangle(r.X + ui.U(2), r.Bottom - ui.U(18), r.Width - ui.U(4), ui.U(16));
        ui.Rect(foot, Color.Black * 0.68f);
        ui.TextFit(word, foot.X + ui.U(8), foot.Y + ui.U(5), foot.Width - ui.U(16), Kit.Parchment, 1);
    }

    /// One thing to do in the taproom, as a tile: its picture, its name, what it gets you and its price.
    bool Tile(Rectangle r, string icon, string name, string gets, string price, bool enabled, bool done = false)
    {
        Overflow.Box(r);
        bool hover = enabled && ui.Hover(r);
        if (hover) Ui.Hovered(r);
        int lift = (int)MathF.Round(Ui.Anim(Ui.Key(r, 0x7a7), hover ? 2 : 0, 18)) * Math.Max(1, ui.U(1));
        r.Offset(0, -lift);
        ui.VGrad(r, new Color(110, 72, 40) * (hover ? 0.75f : 0.45f), new Color(52, 32, 18) * 0.8f, 2);
        ui.Frame(r, done ? Style.Ok * 0.8f : hover ? Kit.Gilt : Kit.GiltDark * 0.8f, ui.U(1));
        if (icon == "goblet") Goblet(r.X + ui.U(9), r.Y + ui.U(10));
        else ui.Icon(icon, r.X + ui.U(9), r.Y + ui.U(11), enabled || done ? Kit.Gilt : Style.Dim, 2);
        int tx = r.X + ui.U(32), tw = r.Right - ui.U(6) - tx;
        ui.TextFit(name, tx, r.Y + ui.U(7), tw, enabled || done ? Kit.Parchment : Style.Dim, 1);
        int ly = r.Y + ui.U(20);
        foreach (var line in ui.Wrap(gets, tw).Take(2)) { ui.Text(line, tx, ly, done ? Style.Ok : Style.Dim, 1); ly += ui.U(10); }
        if (price != "") { ui.Icon("coin", tx, r.Bottom - ui.U(13), enabled ? Kit.Gilt : Style.Dim, 1); ui.Text(price, tx + ui.U(11), r.Bottom - ui.U(13), enabled ? Kit.Gilt : Style.Dim, 1); }
        return enabled && ui.Clicked(r);
    }

    void DrawTaproomColumn(Settlement s, Rectangle col, bool warm, bool feasted)
    {
        var wanderer = C.WandererAt(s);
        int gap = ui.U(6), th = ui.U(54), wh = ui.U(58);
        int picH = Math.Clamp(col.Height - 2 * th - wh - 3 * gap, ui.U(60), col.Width * EventArt.H / EventArt.W);
        string word = wanderer != null ? $"\"SEE THE ONE IN THE CORNER? LOOKING FOR WORK.\""
            : feasted ? "\"YOUR LADS ARE STILL SINGING ABOUT THAT FEAST.\""
            : warm ? "\"A ROUND FROM THE CAPTAIN! ASK ME ANYTHING.\""
            : "\"DRY THROATS TELL NO TALES, CAPTAIN.\"";
        TaproomPicture(s, new Rectangle(col.X, col.Y, col.Width, picH), word);
        int y = col.Y + picH + gap, tw = (col.Width - gap) / 2;
        Rectangle At(int i) => new(col.X + (i % 2) * (tw + gap), y + (i / 2) * (th + gap), tw, th);

        if (Tile(At(0), "mug", warm ? "ROOM IS WARM" : "BUY A ROUND", warm ? "BETTER HAGGLING TODAY" : "COHESION, HAGGLING, A RUMOUR", warm ? "" : $"{C.BuyRoundPrice}", !warm && C.S.Gold >= C.BuyRoundPrice, warm))
        {
            note = C.BuyRound(s) ?? "THE ROOM WARMS TO YOU";
        }
        bool canTip = C.CanTipInnkeeper(s);
        if (Tile(At(1), "coin", "TIP THE KEEPER", canTip ? "A HIDDEN STASH OR BOUNTY" : "NO NEW WHISPERS YET", canTip ? $"{Campaign.TipInnkeeperPrice}" : "", canTip && C.S.Gold >= Campaign.TipInnkeeperPrice))
        {
            var (err, lead) = C.TipInnkeeper(s);
            note = err ?? (lead != null ? $"LEAD UNCOVERED: {lead.Title.ToUpperInvariant()}" : "DONE");
        }
        if (Tile(At(2), "goblet", feasted ? "FEASTED" : "HOLD A FEAST", feasted ? $"{C.BuffDays("feasted"):0.0} DAYS LEFT" : "STRONGER IN BATTLE 3 DAYS", feasted ? "" : $"{C.FeastPrice}", !feasted && C.S.Gold >= C.FeastPrice, feasted))
            note = C.Feast(s) ?? "THE COMPANY FEASTS";

        // Dice: the tile itself carries its two stakes.
        var lord = C.HallFolk(s).FirstOrDefault(c => c.Kind == "lord" && !c.Dead);
        var dice = At(3);
        Tile(dice, "crown", "CROWNS & BONES", "", "", false);
        int bw = (dice.Width - ui.U(18)) / 2;
        if (ui.Button(new Rectangle(dice.X + ui.U(6), dice.Bottom - ui.U(26), bw, ui.U(20)), "40C", C.S.Gold >= 40)) note = C.StartDiceGame(s, "regular", 40) ?? "";
        if (ui.Button(new Rectangle(dice.X + ui.U(12) + bw, dice.Bottom - ui.U(26), bw, ui.U(20)), lord != null ? "LORD 120" : "120C", C.S.Gold >= 120))
            note = C.StartDiceGame(s, lord != null ? "lord" : "merchant", 120, lord) ?? "";

        y += 2 * (th + gap);
        if (y + ui.U(44) > col.Bottom) return;
        var r4 = new Rectangle(col.X, y, col.Width, Math.Min(wh, col.Bottom - y));
        TavernCard(r4, Kit.Gilt);
        if (wanderer is Character w)
        {
            int ps = r4.Height - ui.U(10), hw = ui.U(104);
            var port = new Rectangle(r4.X + ui.U(7), r4.Y + ui.U(5), ps, ps);
            PortraitWell(UnitType.Captain, port, 2);
            ui.Frame(port, Kit.GiltDark, ui.U(1));
            int wx = port.Right + ui.U(8), ww = r4.Right - hw - ui.U(14) - wx;
            ui.TextFit(w.Name.ToUpperInvariant(), wx, r4.Y + ui.U(9), ww, Kit.Gilt, 1);
            ui.TextFit($"{w.Role.ToUpperInvariant()} . {(w.Traits.Count > 0 ? string.Join(", ", w.Traits).ToUpperInvariant() : "FREE SWORD")}", wx, r4.Y + ui.U(23), ww, Kit.Parchment, 1);
            ui.TextFit(RoleTextOf(w.Role).ToUpperInvariant(), wx, r4.Y + ui.U(37), ww, Style.Dim, 1);
            int wp = C.WandererPrice(w);
            if (ui.Button(new Rectangle(r4.Right - hw - ui.U(7), r4.Center.Y - ui.U(12), hw, ui.U(24)), "HIRE", C.S.Gold >= wp, $"{wp}"))
                note = C.HireWanderer(s) ?? "HE JOINS YOUR HOUSEHOLD";
        }
        else
        {
            ui.TextFit("THE CORNER TABLE IS EMPTY TONIGHT.", r4.X + ui.U(12), r4.Y + ui.U(12), r4.Width - ui.U(24), Style.Dim, 1);
            ui.TextFit("WANDERING HEROES COME AND GO.", r4.X + ui.U(12), r4.Y + ui.U(27), r4.Width - ui.U(24), Style.Dim * 0.8f, 1);
        }
    }

    void DrawRumoursColumn(Settlement s, Rectangle col)
    {
        var leads = C.LeadsAt(s);
        var talks = C.Rumours(s);
        int y = Heading(col.X, col.Y, col.Width, "WHISPERS & LEADS", $"{leads.Count} LEADS . {talks.Count} RUMOURS");
        int bw = ui.U(116), bh = ui.U(24), gap = ui.U(6);

        // Court whispers (NH5): pay for a secret about a lord of this realm.
        if (s.Kind == SettlementKind.Town && y + ui.U(32) <= col.Bottom)
        {
            var wrow = new Rectangle(col.X, y, col.Width, ui.U(30));
            TavernCard(wrow, Color.White * 0.25f);
            ui.Icon("eye", wrow.X + ui.U(8), wrow.Y + ui.U(8), Kit.Gilt, 2);
            string? whyW = C.CannotBuyWhisper(s);
            ui.TextFit("COURT WHISPERS", wrow.X + ui.U(28), wrow.Y + ui.U(4), wrow.Width - bw - ui.U(40), Kit.Parchment, 1);
            ui.TextFit(whyW ?? "BUY A LORD'S SECRET FOR LEVERAGE.", wrow.X + ui.U(28), wrow.Y + ui.U(16), wrow.Width - bw - ui.U(40), whyW == null ? Style.Dim : Style.Warn, 1);
            if (ui.Button(new Rectangle(wrow.Right - bw - ui.U(6), wrow.Y + ui.U(3), bw, bh), "WHISPER", whyW == null, $"{Campaign.WhisperCost}C"))
                note = C.BuyWhisper(s) ?? "A SECRET WAS ADDED TO YOUR LEDGER (COURT)";
            y = wrow.Bottom + gap;
        }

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
            var detail = ui.Wrap(lead.Detail.ToUpperInvariant(), col.Width - bw - ui.U(24));
            int rh = ui.U(34) + detail.Count * ui.U(11);
            if (y + rh > col.Bottom) break;
            bool isBounty = lead.Kind == "bounty";
            var row = new Rectangle(col.X, y, col.Width, rh);
            TavernCard(row, isBounty ? Style.Warn : Style.Ok);
            int tx = row.X + ui.U(10), tw = row.Width - bw - ui.U(24);
            int cx = tx;
            cx += ui.Chip(cx, row.Y + ui.U(6), isBounty ? "SECRET BOUNTY" : "HIDDEN STASH", isBounty ? Style.Warn : Style.Ok) + ui.U(6);
            ui.TextFit(lead.Title.ToUpperInvariant(), cx, row.Y + ui.U(8), row.Right - bw - ui.U(16) - cx, Kit.Gilt, 1);
            int ly = row.Y + ui.U(24);
            foreach (var line in detail)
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
                    spotMark = lead.Pos; questMark = null;
                    panel = PanelKind.None;
                    at = null;
                }
            }
            y = row.Bottom + gap;
        }

        // Tavern Rumours with explicit gameplay impact chips
        foreach (var talk in talks)
        {
            var words = ui.Wrap("\"" + talk.Text.ToUpperInvariant() + "\"", col.Width - bw - ui.U(24));
            int rh = ui.U(30) + words.Count * ui.U(11);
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
            foreach (var line in words)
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
                    spotMark = talk.At; questMark = null;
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
