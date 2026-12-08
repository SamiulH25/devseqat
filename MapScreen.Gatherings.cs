using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Ironfield;

/// Living World map badges, Realm Map World Calendar, Fief Hosting, Feast Hall actions, and Site Vigil/Delve modal (LW1, LW6, LW8, LW9).
partial class MapScreen
{
    /// Draw crisp gilt gathering badges above host settlements on the campaign map (called inside Flags()).
    void DrawGatheringBadges(List<Label> all, float cullR2)
    {
        foreach (var g in C.ActiveGatherings)
        {
            var s = C.SettlementById(g.SettlementId);
            if (s == null) continue;
            if (Vector2.DistanceSquared(s.Pos, focus) > cullR2 * 2.2f && zoom < 360) continue;
            if (Screen(G(s.Pos, s.Kind == SettlementKind.Village ? 10 : 17)) is not Vector2 sp) continue;
            if (sp.X < -220 || sp.X > ui.W + 220 || sp.Y < -40 || sp.Y > ui.H + 40) continue;

            bool open = g.Phase == GatheringPhase.Open;
            string word = g.Kind switch
            {
                GatheringKind.Tournament => "TOURNEY",
                GatheringKind.Hunt => "ROYAL HUNT",
                GatheringKind.Feast => "FEAST",
                GatheringKind.Fair => "GREAT FAIR",
                _ => "RELIC",
            };
            string text = open ? word : $"{word} {Math.Max(1, (int)MathF.Ceiling((g.OpensAt - (float)C.S.Hours) / 24f))}D";
            int w = ui.TW(text, 1) + ui.U(26);
            var r = new Rectangle((int)sp.X - w / 2, (int)sp.Y - ui.U(36), w, ui.U(16));
            Color col = open ? Kit.Gilt : new Color(196, 178, 138);
            all.Add(new Label
            {
                Pri = open ? 0 : 1, R = r, TownRef = s,
                Draw = l =>
                {
                    ui.VGrad(l.R, new Color(46, 36, 24) * 0.94f, new Color(20, 16, 12) * 0.94f, 1);
                    ui.Frame(l.R, col, ui.U(1));
                    ui.Icon(Campaign.GatheringIcon(g.Kind), l.R.X + ui.U(5), l.R.Y + ui.U(4), col, 1);
                    ui.Text(text, l.R.X + ui.U(17), l.R.Y + ui.U(4), col, 1);
                },
            });
        }
    }

    /// World Calendar strip drawn inside the Realm Map (AtlasPanel): shows active & upcoming gatherings across Roven with click-to-ride.
    void DrawAtlasGatherings(Rectangle r)
    {
        int y = r.Y;
        ui.Text("WORLD CALENDAR (GATHERINGS)", r.X, y, Kit.Gilt, 1);
        y += ui.U(15);
        var list = C.ActiveGatherings.OrderBy(g => g.Phase == GatheringPhase.Open ? 0 : 1).ThenBy(g => g.OpensAt).Take(4).ToList();
        if (list.Count == 0)
        {
            ui.Text("NO GATHERINGS ANNOUNCED YET.", r.X, y, Style.Dim, 1);
            return;
        }
        int rh = ui.U(32);
        foreach (var g in list)
        {
            if (y + rh > r.Bottom) break;
            var s = C.SettlementById(g.SettlementId);
            if (s == null) continue;
            var row = new Rectangle(r.X, y, r.Width, rh - ui.U(4));
            bool open = g.Phase == GatheringPhase.Open;
            Card(row, open ? Kit.Gilt : SideColor(s.Faction), true);
            ui.Icon(Campaign.GatheringIcon(g.Kind), row.X + ui.U(6), row.Y + ui.U(7), open ? Kit.Gilt : Style.Text, 1);
            ui.TextFit(g.Title.ToUpperInvariant(), row.X + ui.U(18), row.Y + ui.U(3), row.Width - ui.U(82), open ? Kit.Gilt : Style.Text, 1);
            ui.TextFit($"{s.Name.ToUpperInvariant()} . {g.AttendingLords.Count} LORDS", row.X + ui.U(18), row.Y + ui.U(15), row.Width - ui.U(82), Style.Dim, 1);
            ui.TextR(C.GatheringStatusLine(g), row.Right - ui.U(6), row.Y + ui.U(9), open ? Style.Ok : Style.Dim, 1);
            if (ui.Clicked(row))
            {
                C.GoTo(s);
                focus = s.Pos;
                follow = false;
                panel = PanelKind.None;
            }
            y += rh;
        }
    }

    /// Draw Feast Hall actions when an Open Grand Feast / Ting / Council is underway in `HallView`.
    void DrawFeastHallBar(Settlement s, ref int bx, int by)
    {
        var g = C.OpenGatheringAt(s, GatheringKind.Feast);
        if (g == null) return;
        int w1 = ui.U(142), w2 = ui.U(154);
        if (ui.Button(new Rectangle(bx, by, w1, ui.U(30)), "RECITE DEEDS", !g.FeastDeedsDone, g.FeastDeedsDone ? "DONE" : "+RENOWN", !g.FeastDeedsDone))
            note = C.ReciteFeastDeeds(g) ?? "THE HALL CHEERS YOUR DEEDS";
        bx += w1 + ui.U(8);
        if (ui.Button(new Rectangle(bx, by, w2, ui.U(30)), "PRESENT GIFTS", !g.FeastGiftDone && C.S.Gold >= Campaign.FeastGiftCost, g.FeastGiftDone ? "DONE" : $"{Campaign.FeastGiftCost}C"))
            note = C.GiftAtFeast(g) ?? "THE COURT ACCEPTS YOUR GIFTS";
        bx += w2 + ui.U(8);
    }

    /// Compact Fief Hosting buttons drawn at the bottom of FiefTab for your own towns/castles.
    void DrawFiefHosting(Settlement s, int x, int y, int w)
    {
        if (s.Owner != C.Player.Id || s.Kind == SettlementKind.Village) return;
        int bw = (w - ui.U(16)) / 3;
        bool busy = C.GatheringAt(s) != null || s.Besieged;
        if (ui.Button(new Rectangle(x, y, bw, ui.U(26)), "HOST TOURNEY", !busy && C.S.Gold >= Campaign.HostTournamentCost, $"{Campaign.HostTournamentCost}C"))
            note = C.HostTournament(s) ?? "HERALDS PROCLAIM YOUR TOURNAMENT!";
        if (ui.Button(new Rectangle(x + bw + ui.U(8), y, bw, ui.U(26)), "HOST FEAST", !busy && C.S.Gold >= Campaign.HostFeastCost, $"{Campaign.HostFeastCost}C"))
            note = C.HostFeast(s) ?? "HERALDS SUMMON LORDS TO YOUR FEAST!";
        if (ui.Button(new Rectangle(x + (bw + ui.U(8)) * 2, y, w - (bw + ui.U(8)) * 2, ui.U(26)), "CALL HUNT", !busy && C.S.Gold >= Campaign.HostHuntCost, $"{Campaign.HostHuntCost}C"))
            note = C.HostHunt(s) ?? "THE HUNTING HORNS SOUND!";
    }

    /// Playable Site Activity modal (LW8 Night Vigil / LW9 Ruin Delve) when arriving at a ready shrine, ruin, or battlefield.
    void SiteActivityPanel()
    {
        var site = C.ActiveSiteActivity;
        if (site == null) { panel = PanelKind.None; return; }
        bool isVigil = C.SiteActivityKind == "vigil";
        var r = Modal(620, 340, site.Name.ToUpperInvariant());
        int x = r.X + ui.U(20), w = r.Width - ui.U(40), y = r.Y + ui.U(22);

        if (isVigil)
        {
            ui.TextFit("KEEP THE NIGHT VIGIL", x, y, w, Kit.Gilt, 2);
            y += ui.U(24);
            foreach (var ln in ui.Wrap("Darkness gathers around the stones. Hold the shrine through 3 waves of Risen and Draugs until the Grey Light of dawn scatters them. Standing the watch alone can break an Valour Wall.", w).Take(3))
            { ui.Text(ln, x, y, Style.Text, 1); y += ui.U(14); }
            y += ui.U(16);

            string? cant = C.CannotKeepNightVigil(site);
            int half = (w - ui.U(10)) / 2;
            if (ui.Button(new Rectangle(x, y, half, ui.U(34)), cant ?? "HOLD WITH A BAND (6 MEN)", cant == null, "FIGHT", cant == null))
            {
                C.ActiveSiteActivity = null; panel = PanelKind.None; speed = 0;
                OnBattle?.Invoke(C.PrepareNightVigil(site, solo: false));
                return;
            }
            if (ui.Button(new Rectangle(x + half + ui.U(10), y, w - half - ui.U(10), ui.U(34)), cant ?? "SOLO VIGIL (VALOUR TRIAL)", cant == null, "SOLO"))
            {
                C.ActiveSiteActivity = null; panel = PanelKind.None; speed = 0;
                OnBattle?.Invoke(C.PrepareNightVigil(site, solo: true));
                return;
            }
            y += ui.U(46);
            if (ui.Button(new Rectangle(x, y, half, ui.U(28)), "QUICK PRAYER & LEAVE"))
            {
                var st = site; C.ActiveSiteActivity = null; panel = PanelKind.None;
                C.TriggerClassicSiteEvent(st);
                return;
            }
            if (ui.Button(new Rectangle(x + half + ui.U(10), y, w - half - ui.U(10), ui.U(28)), "AUTO-RESOLVE VIGIL", cant == null))
            {
                C.ActiveSiteActivity = null; panel = PanelKind.None;
                C.AutoResolveVigil(site, solo: false);
                ShowResults();
                return;
            }
        }
        else
        {
            string kind = C.DelveKindFor(site);
            string foeDesc = kind switch
            {
                "hollow" => "Black-armoured Hollow Crown knights lurk inside the fallen masonry. High risk — masterwork steel and Valour Wall breakthrough.",
                "draugs" => "Risen bone-men and Barrow Draugs stir beneath the vault. Rich grave-dust and Older-World heirlooms.",
                _ => "Kobs and iron-toothed Hobs have turned the ruin into a warren. Clear them with a picked band for their hoard.",
            };
            ui.TextFit("DELVE WITH A PICKED BAND (6 MEN)", x, y, w, Kit.Gilt, 2);
            y += ui.U(24);
            foreach (var ln in ui.Wrap(foeDesc, w).Take(3))
            { ui.Text(ln, x, y, Style.Text, 1); y += ui.U(14); }
            y += ui.U(16);

            string? cant = C.CannotDelveSite(site);
            int half = (w - ui.U(10)) / 2;
            if (ui.Button(new Rectangle(x, y, half, ui.U(34)), cant ?? "ENTER THE RUIN", cant == null, "FIGHT", cant == null))
            {
                C.ActiveSiteActivity = null; panel = PanelKind.None; speed = 0;
                OnBattle?.Invoke(C.PrepareRuinDelve(site));
                return;
            }
            if (ui.Button(new Rectangle(x + half + ui.U(10), y, w - half - ui.U(10), ui.U(34)), "AUTO-RESOLVE DELVE", cant == null))
            {
                C.ActiveSiteActivity = null; panel = PanelKind.None;
                C.AutoResolveDelve(site);
                ShowResults();
                return;
            }
            y += ui.U(46);
            if (ui.Button(new Rectangle(x, y, w, ui.U(28)), "QUICK SEARCH INSTEAD"))
            {
                var st = site; C.ActiveSiteActivity = null; panel = PanelKind.None;
                C.TriggerClassicSiteEvent(st);
                return;
            }
        }
        if (Pressed(Keys.Escape)) { C.ActiveSiteActivity = null; panel = PanelKind.None; }
    }
}
