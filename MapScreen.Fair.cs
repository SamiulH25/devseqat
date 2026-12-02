using Microsoft.Xna.Framework;

namespace Ironfield;

/// Great Trade Fair Live Auctions, Royal Hunts & Wartime Smuggling tabs (docs/pre-demo/LIVING_WORLD.md LW5 & LW7).
partial class MapScreen
{
    void FairTab(Settlement s, Rectangle body)
    {
        var g = C.GatheringAt(s);
        if (g == null || g.Kind != GatheringKind.Fair)
        {
            int y0 = Heading(body.X, body.Y, body.Width, "THE GREAT FAIR", "CLOSED");
            ui.TextFit("NO GREAT FAIR IS OPEN HERE NOW. CHECK THE REALM MAP (M) FOR UPCOMING FAIRS.", body.X, y0 + ui.U(8), body.Width, Style.Dim, 1);
            return;
        }
        int y = Heading(body.X, body.Y, body.Width, g.Title.ToUpperInvariant(), C.GatheringStatusLine(g));
        var info = new Rectangle(body.X, y, body.Width, ui.U(46));
        Card(info, Kit.GiltDark);
        ui.TextFit("MARKET SURGE: EXOTIC GOODS FETCH +35% IN THE MARKET  ·  FAIR CONVOYS BRING EXTRA STOCK.", info.X + ui.U(10), info.Y + ui.U(7), info.Width - ui.U(20), Kit.Gilt, 1);
        ui.TextFit("LIVE AUCTION: BID AGAINST ATTENDING LORDS FOR RARE GEAR, HORSES, SPOILS & RELICS. CLOSE LOT TO WIN.", info.X + ui.U(10), info.Y + ui.U(24), info.Width - ui.U(20), Style.Text, 1);
        y = info.Bottom + ui.U(8);
        if (g.Phase != GatheringPhase.Open)
        {
            ui.TextFit("THE AUCTION STALLS ARE STILL BEING RAISED. COME BACK WHEN THE FAIR OPENS.", body.X, y + ui.U(6), body.Width, Style.Dim, 1);
            return;
        }
        if (g.Lots.Count == 0) C.BuildFairLots(g);
        int rh = ui.U(66), bw = ui.U(124), bh = ui.U(26);
        foreach (var lot in g.Lots)
        {
            if (y + rh > body.Bottom) break;
            var r = new Rectangle(body.X, y, body.Width, rh - ui.U(6));
            bool mine = lot.HighBidderCharId == -2;
            Card(r, lot.Sold ? Style.Dim : mine ? Style.Ok : Kit.Gilt, !lot.Sold);
            int tw = r.Width - bw - ui.U(24);
            ui.TextFit(lot.Title.ToUpperInvariant(), r.X + ui.U(10), r.Y + ui.U(6), tw, lot.Sold ? Style.Dim : Kit.Gilt, 2);
            ui.TextFit(lot.Detail.ToUpperInvariant(), r.X + ui.U(10), r.Y + ui.U(26), tw, Style.Dim, 1);
            string bidLine = lot.Sold
                ? (mine ? $"WON BY YOU FOR {lot.CurrentBid}C" : lot.HighBidderName != "" ? $"SOLD TO {lot.HighBidderName.ToUpperInvariant()} ({lot.CurrentBid}C)" : "PASSED")
                : lot.HighBidderName != "" ? $"HIGH BID: {lot.CurrentBid}C BY {lot.HighBidderName.ToUpperInvariant()}" : $"OPENING BID: {lot.BasePrice}C";
            ui.TextFit(bidLine, r.X + ui.U(10), r.Y + ui.U(44), tw, mine ? Style.Ok : Style.Text, 1);

            if (!lot.Sold)
            {
                int step = Math.Max(25, lot.BasePrice / 8);
                int nextBid = lot.HighBidderCharId == -1 ? lot.BasePrice : lot.CurrentBid + step;
                if (mine)
                {
                    if (ui.Button(new Rectangle(r.Right - bw - ui.U(8), r.Center.Y - bh / 2, bw, bh), "CLOSE LOT", true, $"{lot.CurrentBid}C", true))
                        note = C.CloseAuctionLot(g, lot) ?? $"WON {lot.Title.ToUpperInvariant()}";
                }
                else
                {
                    if (ui.Button(new Rectangle(r.Right - bw - ui.U(8), r.Center.Y - bh / 2, bw, bh), "BID", C.S.Gold >= nextBid, $"{nextBid}C"))
                        note = C.PlaceAuctionBid(g, lot) ?? "";
                }
            }
            y += rh;
        }
    }

    void HuntTab(Settlement s, Rectangle body)
    {
        var g = C.OpenGatheringAt(s, GatheringKind.Hunt);
        if (g == null)
        {
            int y0 = Heading(body.X, body.Y, body.Width, "THE ROYAL HUNT", "QUIET");
            ui.TextFit("NO GREAT HUNT IS STAGING HERE RIGHT NOW.", body.X, y0 + ui.U(8), body.Width, Style.Dim, 1);
            return;
        }
        var quarry = C.PartyById(g.TargetId);
        int y = Heading(body.X, body.Y, body.Width, g.Title.ToUpperInvariant(), $"TROPHY PURSE {g.Purse}C . {C.GatheringStatusLine(g)}");

        var info = new Rectangle(body.X, y, body.Width, ui.U(74));
        Card(info, Style.Warn);
        ui.TextFit($"QUARRY: {(quarry?.Name ?? "GREAT BEAST").ToUpperInvariant()}", info.X + ui.U(10), info.Y + ui.U(8), info.Width - ui.U(20), Kit.Gilt, 2);
        string hint = quarry != null ? Campaign.QuarryHint(quarry) : "Track the beast to its lair and bring it down.";
        ui.TextFit(hint.ToUpperInvariant(), info.X + ui.U(10), info.Y + ui.U(30), info.Width - ui.U(20), Style.Text, 1);
        var lords = g.ArrivedLords.Concat(g.AttendingLords).Distinct().Select(C.PartyById).Where(p => p != null).Select(p => p!.Name).Take(4);
        ui.TextFit($"HUNTING PARTY: {string.Join(", ", lords).ToUpperInvariant()}", info.X + ui.U(10), info.Y + ui.U(48), info.Width - ui.U(20), Style.Dim, 1);
        y = info.Bottom + ui.U(12);

        ui.Text("CHOOSE YOUR TRACKING APPROACH:", body.X, y, Kit.Gilt, 1);
        y += ui.U(16);
        var approaches = new[]
        {
            ("dawn", "DAWN AMBUSH", "STRIKE AT FIRST LIGHT . WEAKENS NIGHT BEASTS"),
            ("smoke", "SMOKE THE DEN", "DRIVE IT OUT PANICKED (-18 ENEMY MORALE)"),
            ("ride", "RIDE IT DOWN", "OPEN CLEARING . MOUNTED HUNTERS & LANCES"),
        };
        int cw = (body.Width - ui.U(16)) / 3;
        for (int i = 0; i < 3; i++)
        {
            var (id, lbl, desc) = approaches[i];
            bool sel = g.HuntApproach == id || (g.HuntApproach == "" && i == 0);
            var r = new Rectangle(body.X + i * (cw + ui.U(8)), y, cw, ui.U(68));
            Card(r, sel ? Kit.Gilt : Style.Dim, true);
            ui.TextFit(lbl, r.X + ui.U(8), r.Y + ui.U(8), r.Width - ui.U(16), sel ? Kit.Gilt : Style.Text, 1);
            foreach (var (ln, li) in ui.Wrap(desc, r.Width - ui.U(16)).Take(2).Select((l, idx) => (l, idx)))
                ui.Text(ln, r.X + ui.U(8), r.Y + ui.U(26) + li * ui.U(12), Style.Dim, 1);
            if (ui.Clicked(r)) C.ChooseHuntApproach(g, id);
        }
        y += ui.U(80);

        string? cant = C.CannotJoinHunt(g);
        int half = (body.Width - ui.U(10)) / 2;
        if (ui.Button(new Rectangle(body.X, y, half, ui.U(34)), cant ?? "RIDE TO THE HUNT", cant == null, "", cant == null))
        {
            if (g.HuntApproach == "") C.ChooseHuntApproach(g, "dawn");
            panel = PanelKind.None; speed = 0;
            OnBattle?.Invoke(C.PrepareHuntBattle(g));
            return;
        }
        if (ui.Button(new Rectangle(body.X + half + ui.U(10), y, body.Width - half - ui.U(10), ui.U(34)), "AUTO-RESOLVE HUNT", cant == null))
        {
            if (g.HuntApproach == "") C.ChooseHuntApproach(g, "dawn");
            C.AutoResolveHunt(g);
            ShowResults();
        }
    }

    void SmuggleTab(Settlement s, Rectangle body)
    {
        int y = Heading(body.X, body.Y, body.Width, "RUN THE BLOCKADE", s.Besieged ? "UNDER SIEGE" : "HIGH UNREST");
        var r = new Rectangle(body.X, y, body.Width, ui.U(104));
        Card(r, Style.Warn);
        int estPay = (int)(260 + s.Prosperity * 2.5f + (s.Besieged ? 140 : 0));
        ui.TextFit($"SLIP {Campaign.SmuggleFoodReq} DAYS OF SUPPLIES PAST THE LINES INTO {s.Name.ToUpperInvariant()}", r.X + ui.U(10), r.Y + ui.U(10), r.Width - ui.U(20), Kit.Gilt, 2);
        ui.TextFit($"REWARD: ~{estPay} CROWNS, +12 HOLDER OPINION, +SCOUTING XP.", r.X + ui.U(10), r.Y + ui.U(36), r.Width - ui.U(20), Style.Ok, 1);
        ui.TextFit("IF SPOTTED BY NIGHT PICKETS, YOU MUST FIGHT THROUGH WITH 6 PICKED MEN.", r.X + ui.U(10), r.Y + ui.U(54), r.Width - ui.U(20), Style.Warn, 1);
        ui.TextFit($"YOUR FOOD: {C.Player.Food:0} DAYS . NIGHT & SCOUT COMPANION IMPROVE STEALTH.", r.X + ui.U(10), r.Y + ui.U(74), r.Width - ui.U(20), Style.Dim, 1);

        string? cant = C.CannotSmuggle(s);
        if (ui.Button(new Rectangle(body.X, r.Bottom + ui.U(12), ui.U(260), ui.U(34)), cant ?? "RUN THE BLOCKADE", cant == null, $"{Campaign.SmuggleFoodReq}D FOOD", cant == null))
        {
            var (err, battle) = C.AttemptBlockadeRun(s);
            if (err != null) note = err;
            else if (battle != null) { panel = PanelKind.None; speed = 0; OnBattle?.Invoke(battle); }
            else note = "SUPPLIES DELIVERED PAST THE BLOCKADE!";
        }
    }
}
