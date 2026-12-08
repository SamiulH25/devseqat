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
        var yard = ArenaDef.Of(Factions.PeopleOf(s.Culture));
        int y = Heading(left.X, left.Y, left.Width, yard.Name, paidReady ? "PURSES OPEN TODAY" : "PAID BOUTS TOMORROW");
        int bw = ui.U(76), bh = ui.U(24), ch = ui.U(66);

        void BoutCard(string title, string desc, string mode, string icon, bool paid, Color edge)
        {
            if (y + ch > left.Bottom) return;
            string? cant = C.CannotEnterArena(s, paid);
            bool ok = cant == null;
            var r = new Rectangle(left.X, y, left.Width, ch - ui.U(6));
            Card(r, ok ? edge : Style.Dim * 0.6f, ok);
            ui.Icon(icon, r.X + ui.U(10), r.Y + ui.U(12), ok ? edge : Style.Dim, 2);
            int tx = r.X + ui.U(34), tw = r.Width - bw * 2 - ui.U(56);
            ui.TextFit(title, tx, r.Y + ui.U(8), tw - ui.U(54), ok ? Kit.Parchment : Style.Dim, 2);
            string tag = !paid ? "FREE" : ok ? "OPEN" : "TOMORROW";
            ui.Chip(r.X + tx - r.X + tw - ui.U(52), r.Y + ui.U(9), tag, !paid ? Style.Ok : ok ? Kit.Gilt : Style.Dim);
            ui.TextFit(desc, tx, r.Y + ui.U(32), tw, ok ? Style.Text * 0.85f : Style.Dim * 0.75f, 1);

            var fightBtn = new Rectangle(r.Right - bw * 2 - ui.U(12), r.Center.Y - bh / 2, bw, bh);
            var autoBtn = new Rectangle(r.Right - bw - ui.U(6), r.Center.Y - bh / 2, bw, bh);
            if (ui.Button(fightBtn, "FIGHT", ok, "", ok))
            {
                panel = PanelKind.None; speed = 0;
                OnBattle?.Invoke(C.PrepareArenaBout(s, mode));
            }
            if (ui.Button(autoBtn, "AUTO", ok))
            {
                C.AutoResolveArena(s, mode);
                ShowResults();
            }
            if (!ok && (ui.Hover(fightBtn) || ui.Hover(autoBtn))) note = cant!;
            y += ch;
        }

        int pitPurse = (int)MathF.Round(Campaign.PitBrawlPurseBase + s.Prosperity * 0.75f);
        BoutCard("YARD PIT BRAWL (1v3)", $"BLUNTED STEEL  ·  WIN {pitPurse}C, +3 RENOWN & ARMS XP", "brawl", "sword", true, Kit.Gilt);
        BoutCard(yard.Bout, $"{yard.Rules}  ·  WIN 35C & {yard.Skill.ToUpperInvariant()} XP", "signature", yard.Mounted ? "horse" : "shield", true, Style.Friendly);
        BoutCard("ARCHERY BOUT", "BLUNTED ARROWS  ·  WIN BOWCRAFT XP", "archery", "arrow", true, Style.Ok);
        BoutCard("SPAR THE YARD MASTER", "FREE 1v1 PRACTICE  ·  TEST KIT, VALOUR & ARMS XP", "spar", "shield", false, Kit.Parchment);

        // Right column: Captain's Yard Form + Spar Your Household
        int ry = Heading(right.X, right.Y, right.Width, "YOUR FORM IN THE YARD", Campaign.AuraName(C.Captain.AuraTier).ToUpperInvariant());
        var capCard = new Rectangle(right.X, ry, right.Width, ui.U(74));
        Card(capCard, Kit.GiltDark);
        var face = new Rectangle(capCard.X + ui.U(8), capCard.Y + ui.U(8), ui.U(48), ui.U(56));
        ui.Rect(face, Color.Black * 0.4f);
        ui.Face(PortraitPainter.Of(C, C.Me), face);
        int cx = face.Right + ui.U(10), cw = capCard.Right - cx - ui.U(8);
        ui.TextFit($"{C.Me.Name.ToUpperInvariant()}  ·  {C.Stage}", cx, capCard.Y + ui.U(8), cw, Kit.Gilt, 1);
        ui.TextFit($"ARMS {C.Skill("Arms"):0}  ·  RIDING {C.Skill("Riding"):0}  ·  BOWCRAFT {C.Skill("Bowcraft"):0}", cx, capCard.Y + ui.U(26), cw, Style.Text, 1);
        ui.TextFit($"RENOWN {C.Captain.Renown:0}  ·  BLUNT WEAPONS: NO DEATHS IN THE YARD", cx, capCard.Y + ui.U(44), cw, Style.Dim, 1);
        ry = capCard.Bottom + ui.U(12);

        ry = Heading(right.X, ry, right.Width, "SPAR YOUR HOUSEHOLD", "+ARMS & +2 BOND");
        var comps = C.Companions.Where(C.Fit).ToList();
        if (comps.Count == 0)
        {
            var empty = new Rectangle(right.X, ry, right.Width, ui.U(58));
            Card(empty, Style.Dim * 0.7f);
            ui.TextFit("NO FIT COMPANIONS IN YOUR HOUSEHOLD YET.", empty.X + ui.U(10), empty.Y + ui.U(12), empty.Width - ui.U(20), Style.Text, 1);
            ui.TextFit("HIRE WANDERERS IN TOWN TAVERNS TO SPAR & BUILD BOND.", empty.X + ui.U(10), empty.Y + ui.U(32), empty.Width - ui.U(20), Style.Dim, 1);
            return;
        }
        int rh = ui.U(52);
        foreach (var comp in comps)
        {
            if (ry + rh > right.Bottom) break;
            var r = new Rectangle(right.X, ry, right.Width, rh - ui.U(6));
            Card(r, Kit.GiltDark, true);
            var cf = new Rectangle(r.X + ui.U(6), r.Y + ui.U(5), ui.U(32), ui.U(36));
            ui.Rect(cf, Color.Black * 0.4f);
            ui.Face(PortraitPainter.Of(C, comp), cf);
            int tx = cf.Right + ui.U(8);
            ui.TextFit(comp.Name.ToUpperInvariant(), tx, r.Y + ui.U(7), r.Width - bw - ui.U(52), Kit.Gilt, 1);
            ui.TextFit($"{comp.Role.ToUpperInvariant()}  ·  LVL {comp.Level}  ·  BOND {comp.Bond:0}", tx, r.Y + ui.U(22), r.Width - bw - ui.U(52), Style.Dim, 1);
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
