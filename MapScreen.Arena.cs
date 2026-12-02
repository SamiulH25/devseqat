using Microsoft.Xna.Framework;

namespace Ironfield;

/// Always-available town life: Practice Yard / Arena tab & Crowns & Bones Tavern Dice (docs/pre-demo/LIVING_WORLD.md LW4).
partial class MapScreen
{
    void ArenaTab(Settlement s, Rectangle body)
    {
        int leftW = (int)(body.Width * 0.54f);
        var left = new Rectangle(body.X, body.Y, leftW, body.Height);
        var right = new Rectangle(left.Right + ui.U(12), body.Y, body.Width - leftW - ui.U(12), body.Height);

        bool paidReady = C.ArenaPaidReady(s);
        int y = Heading(left.X, left.Y, left.Width, "THE PRACTICE YARD", paidReady ? "PURSES OPEN TODAY" : "PAID BOUTS TOMORROW");
        int bw = ui.U(82), bh = ui.U(24), ch = ui.U(62);

        void BoutCard(string title, string desc, string mode, bool paid, Color edge)
        {
            if (y + ch > left.Bottom) return;
            var r = new Rectangle(left.X, y, left.Width, ch - ui.U(6));
            Card(r, edge, true);
            int tw = r.Width - bw * 2 - ui.U(28);
            ui.TextFit(title, r.X + ui.U(10), r.Y + ui.U(8), tw, Kit.Parchment, 2);
            ui.TextFit(desc, r.X + ui.U(10), r.Y + ui.U(30), tw, Style.Dim, 1);
            string? cant = C.CannotEnterArena(s, paid);
            if (ui.Button(new Rectangle(r.Right - bw * 2 - ui.U(12), r.Center.Y - bh / 2, bw, bh), "FIGHT", cant == null, "", cant == null))
            {
                panel = PanelKind.None; speed = 0;
                OnBattle?.Invoke(C.PrepareArenaBout(s, mode));
            }
            if (ui.Button(new Rectangle(r.Right - bw - ui.U(6), r.Center.Y - bh / 2, bw, bh), "AUTO", cant == null))
            {
                C.AutoResolveArena(s, mode);
                ShowResults();
            }
            y += ch;
        }

        int pitPurse = (int)MathF.Round(Campaign.PitBrawlPurseBase + s.Prosperity * 0.75f);
        BoutCard("YARD PIT BRAWL (1v3)", $"BLUNTED STEEL . WIN {pitPurse}C + ARMS XP", "brawl", true, Kit.Gilt);
        BoutCard("MOUNTED TILT DRILL", "LANCE PASS ON HORSEBACK . +RIDING XP & 35C", "tilt", true, Style.Friendly);
        BoutCard("ARCHERY BOUT", "BLUNTED ARROWS ACROSS THE YARD . +BOWCRAFT XP", "archery", true, Style.Ok);
        BoutCard("SPAR THE YARD MASTER", "FREE 1v1 PRACTICE . TEST KIT & AURA FORMS", "spar", false, Style.Dim);

        // Right column: Spar your companions
        int ry = Heading(right.X, right.Y, right.Width, "SPAR YOUR HOUSEHOLD", "+ARMS . +BOND");
        var comps = C.Companions.Where(C.Fit).ToList();
        if (comps.Count == 0)
        {
            ui.TextFit("NO FIT COMPANIONS IN YOUR HOUSEHOLD YET.", right.X, ry + ui.U(6), right.Width, Style.Dim, 1);
            ui.TextFit("HIRE WANDERERS IN TOWN TAVERNS TO SPAR TOGETHER.", right.X, ry + ui.U(22), right.Width, Style.Dim * 0.8f, 1);
            return;
        }
        int rh = ui.U(50);
        foreach (var comp in comps)
        {
            if (ry + rh > right.Bottom) break;
            var r = new Rectangle(right.X, ry, right.Width, rh - ui.U(6));
            Card(r, Kit.GiltDark, true);
            ui.TextFit(comp.Name.ToUpperInvariant(), r.X + ui.U(10), r.Y + ui.U(7), r.Width - bw - ui.U(20), Kit.Gilt, 1);
            ui.TextFit($"{comp.Role.ToUpperInvariant()} . LVL {comp.Level} . BOND {comp.Bond:0}", r.X + ui.U(10), r.Y + ui.U(22), r.Width - bw - ui.U(20), Style.Dim, 1);
            string? cant = C.CannotEnterArena(s, false);
            if (ui.Button(new Rectangle(r.Right - bw - ui.U(8), r.Center.Y - bh / 2, bw, bh), "SPAR", cant == null))
            {
                panel = PanelKind.None; speed = 0;
                OnBattle?.Invoke(C.PrepareArenaBout(s, "spar", comp.Id));
            }
            ry += rh;
        }
    }

    // ---------- Crowns & Bones Tavern Dice ----------

    void DrawTavernDicePanel(Settlement s, Rectangle col)
    {
        var d = C.ActiveDice!;
        int y = Heading(col.X, col.Y, col.Width, "CROWNS & BONES", $"POT: {d.Pot}C . R{Math.Min(3, d.Round + 1)}/3");
        ui.TextFit($"VS {d.Opponent.ToUpperInvariant()}  ({d.MyWins}-{d.OppWins})", col.X, y, col.Width, Kit.Gilt, 1);
        y += ui.U(15);
        ui.TextFit(d.HouseRule.ToUpperInvariant(), col.X, y, col.Width, Style.Dim, 1);
        y += ui.U(18);

        // Draw player's 3 bone dice (click to hold before reroll)
        int ds = ui.U(42), gap = ui.U(10);
        ui.Text("YOUR BONES (CLICK TO HOLD):", col.X, y, Style.Text, 1);
        y += ui.U(14);
        for (int i = 0; i < 3; i++)
        {
            var dr = new Rectangle(col.X + i * (ds + gap), y, ds, ds);
            bool held = d.Hold[i];
            ui.VGrad(dr, held ? Kit.Mul(Kit.Gilt, 0.45f) : new Color(56, 48, 38), Kit.IronDark, 1);
            ui.Frame(dr, held ? Kit.Gilt : Kit.GiltDark, ui.U(held ? 2 : 1));
            ui.TextC(d.Rolled ? d.MyDice[i].ToString() : "?", dr.Center.X, dr.Y + ui.U(10), held ? Kit.Gilt : Kit.Parchment, 3);
            if (d.Rolled && !d.RerollUsed && !d.Done && ui.Clicked(dr)) d.Hold[i] = !d.Hold[i];
        }
        // Show opponent's dice when done or standing
        if (d.Done || (!d.Rolled && d.Round > 0))
        {
            int ox = col.X + 3 * (ds + gap) + ui.U(14);
            ui.Text("THEIRS:", ox, y - ui.U(14), Style.Dim, 1);
            for (int i = 0; i < 3; i++)
            {
                var or = new Rectangle(ox + i * ui.U(30), y + ui.U(6), ui.U(26), ui.U(26));
                ui.Rect(or, Color.Black * 0.45f);
                ui.Frame(or, Style.Dim, ui.U(1));
                ui.TextC(d.OppDice[i] > 0 ? d.OppDice[i].ToString() : "?", or.Center.X, or.Y + ui.U(6), Style.Text, 2);
            }
        }
        y += ds + ui.U(10);

        // Status line
        foreach (var ln in ui.Wrap(d.LastLine.ToUpperInvariant(), col.Width).Take(2))
        {
            ui.Text(ln, col.X, y, d.Done ? (d.Won ? Style.Ok : Style.Warn) : Kit.Parchment, 1);
            y += ui.U(13);
        }
        y += ui.U(8);

        // Action buttons
        int bw = (col.Width - ui.U(12)) / 3;
        if (!d.Done)
        {
            if (ui.Button(new Rectangle(col.X, y, bw, ui.U(26)), !d.Rolled ? "ROLL" : "REROLL", !d.Rolled || !d.RerollUsed, "", !d.Rolled))
                C.DiceRoll();
            if (ui.Button(new Rectangle(col.X + bw + ui.U(6), y, bw, ui.U(26)), "RAISE", d.Rolled && !d.Raised && C.S.Gold >= d.Stake / 2, $"+{d.Stake / 2}C"))
                note = C.DiceRaise() ?? "";
            if (ui.Button(new Rectangle(col.X + (bw + ui.U(6)) * 2, y, bw, ui.U(26)), "STAND", d.Rolled, "", d.Rolled))
                C.DiceStand();
        }
        else
        {
            if (ui.Button(new Rectangle(col.X, y, col.Width / 2 - ui.U(4), ui.U(26)), "PLAY AGAIN", C.S.Gold >= d.Stake, $"{d.Stake}C"))
                note = C.StartDiceGame(s, d.OpponentKind, d.Stake, d.OpponentCharId >= 0 ? C.CharacterById(d.OpponentCharId) : null) ?? "";
            if (ui.Button(new Rectangle(col.X + col.Width / 2 + ui.U(4), y, col.Width / 2 - ui.U(4), ui.U(26)), "LEAVE TABLE"))
                C.ActiveDice = null;
        }
    }
}
