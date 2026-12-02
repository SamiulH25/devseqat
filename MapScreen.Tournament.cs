using Microsoft.Xna.Framework;

namespace Ironfield;

/// Tournament tab & bracket screen (docs/pre-demo/LIVING_WORLD.md LW2 & LW3).
partial class MapScreen
{
    readonly HashSet<int> tourneySponsors = new();

    void TournamentTab(Settlement s, Rectangle body)
    {
        var g = C.OpenGatheringAt(s, GatheringKind.Tournament);
        if (g == null)
        {
            var upcoming = C.GatheringAt(s);
            int y0 = Heading(body.X, body.Y, body.Width, "THE LISTS", upcoming != null ? C.GatheringStatusLine(upcoming) : "QUIET");
            ui.TextFit(upcoming != null && upcoming.Kind == GatheringKind.Tournament
                ? $"{upcoming.Title.ToUpperInvariant()} OPENS HERE SOON. LORDS ARE ALREADY ON THE ROAD."
                : "NO TOURNAMENT IS UNDERWAY HERE RIGHT NOW. CHECK THE REALM MAP (M) FOR OPEN LISTS.",
                body.X, y0 + ui.U(8), body.Width, Style.Dim, 1);
            return;
        }
        if (g.Tourney == null) C.BuildTournamentRoster(g);
        var ts = g.Tourney!;
        var rounds = Campaign.TournamentRounds(g.Culture);
        string champ = C.RealmChampionName(g.Culture);

        // Header bar
        var head = new Rectangle(body.X, body.Y, body.Width, ui.U(34));
        ui.VGrad(head, Kit.Mul(Kit.Gilt, 0.28f), Kit.IronDark, 1);
        ui.Frame(head, Kit.Gilt, ui.U(1));
        ui.Icon("sword", head.X + ui.U(10), head.Y + ui.U(9), Kit.Gilt, 2);
        ui.TextFit(g.Title.ToUpperInvariant(), head.X + ui.U(32), head.Y + ui.U(5), head.Width - ui.U(260), Kit.Gilt, 2);
        ui.TextFit(Campaign.TournamentSignatureText(g.Culture).ToUpperInvariant(), head.X + ui.U(32), head.Y + ui.U(21), head.Width - ui.U(260), Style.Dim, 1);
        ui.TextR($"PURSE: {g.Purse}C  .  {C.GatheringStatusLine(g)}", head.Right - ui.U(10), head.Y + ui.U(11), Kit.Parchment, 1);

        int top = head.Bottom + ui.U(8);
        int leftW = (int)(body.Width * 0.50f);
        var left = new Rectangle(body.X, top, leftW, body.Bottom - top);
        var right = new Rectangle(left.Right + ui.U(12), top, body.Width - leftW - ui.U(12), body.Bottom - top);

        // Left: 8-entrant bracket roster
        int ly = Heading(left.X, left.Y, left.Width, "ENTRANT ROSTER", champ != "" ? $"CHAMPION: {champ.ToUpperInvariant()}" : $"{g.ArrivedLords.Count} LORDS PRESENT");
        int rowH = Math.Min(ui.U(34), Math.Max(ui.U(26), (left.Bottom - ly - ui.U(4)) / Math.Max(1, ts.Entrants.Count)));
        var nextFoe = C.NextTournamentOpponent(g);
        foreach (var e in ts.Entrants)
        {
            if (ly + rowH > left.Bottom) break;
            var row = new Rectangle(left.X, ly, left.Width, rowH - ui.U(3));
            bool isMe = e.CharId == -2;
            bool isNext = nextFoe != null && e.Id == nextFoe.Id;
            Color edge = e.Eliminated ? Style.Dim * 0.4f : isMe ? Kit.Gilt : isNext ? Style.Foe : e.Sponsored ? Style.Ok : SideColor(Math.Max(0, e.Faction));
            Card(row, edge, !e.Eliminated);
            string tag = isMe ? "YOU" : isNext ? "NEXT FOE" : e.Sponsored ? "COMPANION" : e.Eliminated ? "OUT" : e.Title.ToUpperInvariant();
            Color nc = e.Eliminated ? Style.Dim : isMe ? Kit.Gilt : isNext ? Style.Foe : Style.Text;
            ui.TextFit(e.Name.ToUpperInvariant(), row.X + ui.U(10), row.Y + ui.U(4), row.Width - ui.U(120), nc, 1);
            ui.TextFit($"TIER {Style.Numerals[Math.Clamp(e.Tier, 1, 6)]}{(e.Aura > 0 ? $" . AURA {e.Aura}" : "")}", row.X + ui.U(10), row.Y + ui.U(17), row.Width - ui.U(120), Style.Dim, 1);
            ui.TextR(tag, row.Right - ui.U(8), row.Y + ui.U(10), isNext ? Style.Foe : isMe ? Kit.Gilt : Style.Dim, 1);
            ly += rowH;
        }

        // Right: Entry / Active Round / Post-Win Bonus
        int ry = Heading(right.X, right.Y, right.Width, ts.Entered ? $"ROUND {Math.Min(3, ts.Round + 1)} OF 3" : "ENTER THE LISTS",
            ts.Entered && !ts.Finished ? rounds[Math.Clamp(ts.Round, 0, rounds.Length - 1)].Name : "");

        if (!ts.Entered)
        {
            // Format preview
            for (int i = 0; i < rounds.Length; i++)
            {
                ui.TextFit($"R{i + 1}: {rounds[i].Name}", right.X + ui.U(4), ry, right.Width - ui.U(8), Style.Text, 1);
                ry += ui.U(15);
            }
            ry += ui.U(6);
            // Companion sponsorship toggles
            var fitComps = C.Companions.Where(C.Fit).Take(4).ToList();
            if (fitComps.Count > 0)
            {
                ui.TextFit($"SPONSOR COMPANIONS ({Campaign.SponsorEntryCost}C EACH, MAX 2):", right.X, ry, right.Width, Kit.Gilt, 1);
                ry += ui.U(16);
                foreach (var comp in fitComps)
                {
                    bool sel = tourneySponsors.Contains(comp.Id);
                    var cb = new Rectangle(right.X, ry, right.Width, ui.U(24));
                    if (ui.Button(cb, $"{comp.Name.ToUpperInvariant()} ({comp.Role.ToUpperInvariant()})", sel || tourneySponsors.Count < 2, sel ? "SPONSORED" : $"{Campaign.SponsorEntryCost}C", sel))
                    {
                        if (sel) tourneySponsors.Remove(comp.Id);
                        else if (tourneySponsors.Count < 2) tourneySponsors.Add(comp.Id);
                    }
                    ry += ui.U(28);
                }
            }
            string? cant = C.CannotEnterTournament(g);
            int fee = tourneySponsors.Count * Campaign.SponsorEntryCost;
            var enterBtn = new Rectangle(right.X, Math.Min(ry + ui.U(8), right.Bottom - ui.U(34)), right.Width, ui.U(32));
            if (ui.Button(enterBtn, cant ?? "ENTER THE LISTS", cant == null, fee > 0 ? $"{fee}C" : "FREE", cant == null))
            {
                note = C.EnterTournament(g, tourneySponsors) ?? "YOU TAKE YOUR PLACE IN THE LISTS";
                tourneySponsors.Clear();
            }
        }
        else if (!ts.Finished)
        {
            var rd = rounds[Math.Clamp(ts.Round, 0, rounds.Length - 1)];
            var foeCard = new Rectangle(right.X, ry, right.Width, ui.U(68));
            Card(foeCard, Style.Foe);
            ui.TextFit($"NEXT BOUT: {rd.Name}", foeCard.X + ui.U(10), foeCard.Y + ui.U(6), foeCard.Width - ui.U(20), Kit.Gilt, 1);
            ui.TextFit(nextFoe != null ? $"OPPONENT: {nextFoe.Name.ToUpperInvariant()} ({nextFoe.Title.ToUpperInvariant()})" : "OPPONENT READY", foeCard.X + ui.U(10), foeCard.Y + ui.U(24), foeCard.Width - ui.U(20), Style.Text, 1);
            string rulesNote = (rd.Mounted ? "MOUNTED  " : "ON FOOT  ") + (rd.NoShield ? "NO SHIELDS  " : "") + (rd.Archery ? "BOWS  " : "") + (rd.TeamSize > 1 ? $"{rd.TeamSize}v{rd.TeamSize}" : "SINGLE COMBAT");
            ui.TextFit(rulesNote, foeCard.X + ui.U(10), foeCard.Y + ui.U(42), foeCard.Width - ui.U(20), Style.Dim, 1);
            ry = foeCard.Bottom + ui.U(8);

            // Skar Blood-Ring optional Beast-Ring toggle in Final
            if (g.Culture == "northern" && ts.Round >= 2)
            {
                var bb = new Rectangle(right.X, ry, right.Width, ui.U(26));
                if (ui.Button(bb, ts.BeastFinal ? "BEAST-RING ACTIVE: CAPTURED CRAG-BEAR (1.5X)" : "CHALLENGE THE CAPTURED CRAG-BEAR (DOUBLE RENOWN)", true, ts.BeastFinal ? "ON" : "OFF", ts.BeastFinal))
                    ts.BeastFinal = !ts.BeastFinal;
                ry += ui.U(32);
            }

            // Wagering strip
            float odds = C.TournamentWagerOdds(g);
            ui.TextFit($"WAGER ON YOURSELF (ODDS {odds:0.0}X):", right.X, ry, right.Width, Kit.Gilt, 1);
            ry += ui.U(15);
            int[] stakes = g.Culture == "southern" ? new[] { 100, 250, 500 } : new[] { 50, 150, 300 };
            int sw = (right.Width - ui.U(8)) / 3;
            bool betDone = ts.WagerRound == ts.Round;
            for (int i = 0; i < 3; i++)
            {
                int amt = stakes[i];
                var wb = new Rectangle(right.X + i * (sw + ui.U(4)), ry, sw, ui.U(24));
                if (ui.Button(wb, betDone && ts.Wager == amt ? $"BET {amt}C" : $"{amt}C", !betDone && C.S.Gold >= amt, "", betDone && ts.Wager == amt))
                    note = C.PlaceTournamentWager(g, amt) ?? $"WAGERED {amt} CROWNS AT {odds:0.0}X";
            }
            ry += ui.U(32);

            // Fight & Quick Resolve buttons
            int half = (right.Width - ui.U(8)) / 2;
            if (ui.Button(new Rectangle(right.X, ry, half, ui.U(32)), "FIGHT BOUT", true, "", true))
            {
                panel = PanelKind.None; speed = 0;
                OnBattle?.Invoke(C.PrepareTournamentRound(g));
                return;
            }
            if (ui.Button(new Rectangle(right.X + half + ui.U(8), ry, right.Width - half - ui.U(8), ui.U(32)), "QUICK RESOLVE"))
            {
                C.AutoResolveTournamentRound(g);
                ShowResults();
                return;
            }
            ry += ui.U(40);
            foreach (var line in ts.RoundLog.TakeLast(3))
            {
                if (ry + ui.U(14) > right.Bottom) break;
                ui.TextFit(line.ToUpperInvariant(), right.X, ry, right.Width, Style.Dim, 1);
                ry += ui.U(14);
            }
        }
        else
        {
            ui.TextFit(ts.Won ? "YOU ARE THE CHAMPION OF THE LISTS!" : "YOUR RUN IN THE LISTS HAS ENDED.", right.X, ry, right.Width, ts.Won ? Kit.Gilt : Style.Bad, 2);
            ry += ui.U(28);
            // Cultural post-victory bonuses (Brevon Patron / Vespra Favour)
            if (ts.Won && g.Culture == "azure" && ts.PatronCharId < 0)
            {
                ui.TextFit("CROWN A PATRON OF THE LISTS (+20 OPINION & COURTSHIP):", right.X, ry, right.Width, Kit.Gilt, 1);
                ry += ui.U(16);
                var patrons = C.HallFolk(s).Take(4).ToList();
                if (patrons.Count == 0) patrons = C.S.Characters.Where(c => !c.Dead && c.Faction == s.Faction && c.Kind is "lord" or "kin").Take(4).ToList();
                foreach (var p in patrons)
                {
                    if (ry + ui.U(28) > right.Bottom) break;
                    if (ui.Button(new Rectangle(right.X, ry, right.Width, ui.U(24)), $"CROWN {p.Name.ToUpperInvariant()}", true, "+20"))
                        note = C.CrownTournamentPatron(g, p) ?? $"{p.Name.ToUpperInvariant()} CROWNED PATRON!";
                    ry += ui.U(28);
                }
            }
            else if (ts.Won && g.Culture == "crimson" && !ts.FavourClaimed)
            {
                if (ui.Button(new Rectangle(right.X, ry, right.Width, ui.U(30)), "CLAIM ROSE COURT FAVOUR", true, "+1 FAVOUR", true))
                    note = C.ClaimRoseCourtFavour(g) ?? "FAVOUR CLAIMED IN THE ROSE COURT";
                ry += ui.U(36);
            }
            foreach (var line in ts.RoundLog.TakeLast(5))
            {
                if (ry + ui.U(15) > right.Bottom) break;
                ui.TextFit(line.ToUpperInvariant(), right.X, ry, right.Width, Style.Dim, 1);
                ry += ui.U(15);
            }
        }
    }
}
