using Microsoft.Xna.Framework;

namespace Ironfield;

/// Always-available town life: Practice Yard / Arena tab & Crowns & Bones Tavern Dice (docs/pre-demo/LIVING_WORLD.md LW4).
partial class MapScreen
{
    int arenaPick, sparWith = -1;

    /// The yard: the two who will fight stand in it, the bouts are four pictured choices over them, and your household
    /// waits below to spar.
    void ArenaTab(Settlement s, Rectangle body)
    {
        var yard = ArenaDef.Of(Factions.PeopleOf(s.Culture));
        int purse = (int)MathF.Round(Campaign.PitBrawlPurseBase + s.Prosperity * 0.75f);
        var bouts = new (string Name, string Mode, string Icon, bool Paid, int Purse, string Tip)[]
        {
            ("PIT BRAWL", "brawl", "sword", true, purse, "ONE AGAINST THREE. BLUNTED STEEL."),
            (yard.Bout, "signature", yard.Mounted ? "horse" : "shield", true, 35, yard.Rules),
            ("ARCHERY", "archery", "arrow", true, 0, "BLUNTED ARROWS. TRAINS BOWCRAFT."),
            ("PRACTICE", "spar", "helm", false, 0, "FREE. ONE AGAINST ONE."),
        };
        arenaPick = Math.Clamp(arenaPick, 0, bouts.Length - 1);
        var pick = bouts[arenaPick];
        var comps = C.Companions.Where(C.Fit).Take(6).ToList();
        if (pick.Mode != "spar" || comps.All(c => c.Id != sparWith)) sparWith = -1;

        int cw = (body.Width - ui.U(8) * (bouts.Length - 1)) / bouts.Length;
        for (int i = 0; i < bouts.Length; i++)
        {
            var b = bouts[i];
            var card = new Rectangle(body.X + i * (cw + ui.U(8)), body.Y, cw, ui.U(72));
            bool sel = i == arenaPick, open = C.CannotEnterArena(s, b.Paid) == null;
            ui.VGrad(card, sel ? Kit.Mul(Kit.Gilt, 0.3f) : Color.White * (ui.Hover(card) ? 0.09f : 0.04f), sel ? Kit.Mul(Kit.Gilt, 0.08f) : Color.White * 0.015f, 1);
            ui.Frame(card, sel ? Kit.Gilt : Color.White * 0.08f, ui.U(sel ? 4 : 1));
            ui.Icon(b.Icon, card.Center.X - ui.U(12), card.Y + ui.U(8), open ? sel ? Kit.Gilt : Style.Text : Style.Dim, 3);
            ui.TextFitC(b.Name, card.Center.X, card.Y + ui.U(40), cw - ui.U(8), open ? Style.Text : Style.Dim, 1);
            if (b.Purse > 0) CoinTag(card.Center.X, card.Y + ui.U(56), b.Purse, open);
            if (ui.Clicked(card)) arenaPick = i;
            if (ui.Hover(card)) ui.Tooltip(card.Center.X, card.Bottom + ui.U(56), b.Name, b.Tip);
        }

        var strip = new Rectangle(body.X, body.Bottom - ui.U(64), body.Width, ui.U(64));
        var scene = new Rectangle(body.X, body.Y + ui.U(88), body.Width, strip.Y - ui.U(16) - body.Y - ui.U(88));
        var you = UnitType.Captain;
        var bow = Troops.Get("longbowmen");
        var foot = Troops.Get(Armies.LineTroop("infantry", Math.Clamp(2 + C.Captain.Level / 3, 2, 4), Math.Max(0, s.Faction)));
        UnitType[] men = pick.Mode switch
        {
            "brawl" => new[] { you, foot, foot, foot },
            "archery" => new[] { bow, bow },
            _ => new[] { you, foot },
        };
        YardScene(scene, s, men, Style.PaletteOf(s.Faction), 0, yard.Name, C.ArenaPaidReady(s) ? "PURSES OPEN" : "PURSES TOMORROW");

        for (int i = 0; i < comps.Count; i++)
        {
            var comp = comps[i];
            var face = new Rectangle(strip.X + i * ui.U(56), strip.Y + ui.U(8), ui.U(48), ui.U(56));
            ui.Rect(face, Color.Black * 0.4f);
            ui.Face(PortraitPainter.Of(C, comp), face);
            if (comp.Id == sparWith) ui.Frame(face, Kit.Gilt, ui.U(4));
            if (ui.Clicked(face)) { sparWith = sparWith == comp.Id ? -1 : comp.Id; arenaPick = 3; }
            if (ui.Hover(face)) ui.Tooltip(face.Center.X, face.Y, comp.Name.ToUpperInvariant(), $"SPAR: +ARMS, +2 BOND. BOND {comp.Bond:0}");
        }

        string? cant = C.CannotEnterArena(s, pick.Paid);
        var pay = new Rectangle(strip.Right - ui.U(240), strip.Bottom - ui.U(48), ui.U(232), ui.U(48));
        var auto = new Rectangle(pay.X - ui.U(128), pay.Y + ui.U(8), ui.U(112), ui.U(32));
        if (cant != null) ui.TextFitC(cant, pay.Center.X, pay.Y - ui.U(12), pay.Width, Style.Warn, 1);
        if (ui.Button(auto, "AUTO", cant == null && sparWith < 0))
        {
            C.AutoResolveArena(s, pick.Mode);
            ShowResults();
        }
        if (ui.Gilded(pay, "FIGHT", "", cant == null))
        {
            panel = PanelKind.None; speed = 0;
            OnBattle?.Invoke(sparWith >= 0 ? C.PrepareArenaBout(s, "spar", sparWith) : C.PrepareArenaBout(s, pick.Mode));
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
