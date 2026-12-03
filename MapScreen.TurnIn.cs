using Microsoft.Xna.Framework;

namespace Ironfield;

/// Handing a job in: the patron's thanks and how you take your pay, then the seal, the crowns raining down and counting up.
sealed partial class MapScreen
{
    Contract? turningIn;
    TurnInResult? lastTurnIn;
    long paidAt;
    int coinsHeard;

    void DrawTurnInView(Settlement s, Rectangle body)
    {
        int h = Math.Min(body.Height, ui.U(300));
        var r = new Rectangle(body.X + body.Width / 10, body.Y + (body.Height - h) / 2, body.Width * 8 / 10, h);
        if (lastTurnIn is TurnInResult res) { DrawPaid(r, res); return; }

        var c = turningIn!;
        C.WriteJob(c, s);
        if (ui.Scroll(r, Ease.Out(Seconds(unrolledAt) / 0.3f)) < r.Bottom - ui.U(30)) return;
        int x = r.X + ui.U(24), w = r.Width - ui.U(48), y = r.Y + ui.U(28);
        ui.Ink(Kit.Fit(ui, c.Title.ToUpperInvariant(), w, 2), r.Center.X, y, InkDark, 2, cx: true);
        y += ui.U(19);
        ui.Ink(Kit.Fit(ui, c.Patron.ToUpperInvariant(), w, 1), r.Center.X, y, InkSoft, 1, cx: true);
        y += ui.U(15);
        foreach (var line in ProseLines($"\"{C.Thanks(c)}\"", w).Take(3)) { ui.InkProse(line, x, y, InkDark); y += ui.U(11); }
        y += ui.U(8);
        ui.Ink("HOW WILL YOU TAKE IT?", r.Center.X, y, SealRed, 1, cx: true);
        y += ui.U(14);

        float balance = MathF.Max(0, c.Reward - c.AdvancePaid);
        bool hazard = C.CanDemandHazardBonus(c, s);
        int cw = (w - ui.U(16)) / 3, ch = Math.Min(ui.U(96), r.Bottom - ui.U(58) - y);
        void Purse(int i, string title, float crowns, string line, bool enabled, string choice)
        {
            var b = new Rectangle(x + i * (cw + ui.U(8)), y, cw, ch);
            bool hover = enabled && ui.Hover(b);
            if (hover) { Ui.Hovered(b); b.Offset(0, -ui.U(2)); }
            ui.VGrad(b, Color.Black * (hover ? 0.16f : 0.08f), Color.Black * (hover ? 0.24f : 0.14f), 2);
            ui.Frame(b, hover ? SealRed : InkSoft * 0.7f, hover ? ui.U(2) : Math.Max(1, ui.U(1)));
            var ink = enabled ? InkDark : InkSoft * 0.7f;
            ui.Ink(Kit.Fit(ui, title, cw - ui.U(8), 1), b.Center.X, b.Y + ui.U(8), ink, 1, cx: true);
            ui.Ink($"+{crowns:0}", b.Center.X, b.Y + ui.U(24), ink, 3, cx: true);
            int ly = b.Y + ui.U(54);
            foreach (var l in ui.Wrap(line, cw - ui.U(10)).Take(3)) { if (ly + ui.U(8) > b.Bottom) break; ui.Ink(l, b.Center.X, ly, enabled ? InkSoft : ink, 1, cx: true); ly += ui.U(11); }
            if (!enabled || !ui.Clicked(b)) return;
            lastTurnIn = C.TurnIn(c, choice, s);
            turningIn = null;
            paidAt = Environment.TickCount64;
            coinsHeard = 0;
            AudioEngine.Current?.Play(Cue.WaxSeal);
            AudioEngine.Current?.Play(Cue.RecruitCheer, 0.7f);
        }
        Purse(0, "TAKE THE COIN", balance, "THE PAY AS AGREED. +5 RENOWN", true, "coin");
        Purse(1, "TAKE HALF", MathF.Round(balance * 0.5f), "THEY WILL REMEMBER IT. +12 RENOWN", true, "goodwill");
        Purse(2, "ASK HAZARD PAY", balance + MathF.Round(c.Reward * 0.2f), hazard ? "A FIFTH MORE. +3 RENOWN" : "NEEDS CHARM 30, RENOWN 120 OR A WARM ROOM", hazard, "hazard");
        if (ui.Button(new Rectangle(r.Center.X - ui.U(60), r.Bottom - ui.U(52), ui.U(120), ui.U(22)), "NOT YET")) turningIn = null;
    }

    void DrawPaid(Rectangle r, TurnInResult res)
    {
        float t = Seconds(paidAt);
        ui.Scroll(r, 1);
        int cx = r.Center.X, y = r.Y + ui.U(30);
        ui.Ink("THE WORK IS DONE", cx, y, InkDark, 3, cx: true);
        y += ui.U(30);
        ui.Ink(Kit.Fit(ui, res.Title.ToUpperInvariant(), r.Width - ui.U(48), 1), cx, y, InkSoft, 1, cx: true);
        y += ui.U(22);
        float k = Ease.Out(Math.Clamp((t - 0.2f) / 1.0f, 0, 1));
        ui.Ink($"+{res.BalancePaid * k:0} CROWNS", cx, y, new Color(130, 86, 10), 4, cx: true);
        y += ui.U(40);
        ui.Ink($"+{res.RenownGained:0} RENOWN", cx, y, new Color(52, 96, 40), 2, cx: true);
        y += ui.U(22);
        if (res.ExtraEffect != "") foreach (var l in ui.Wrap(res.ExtraEffect.ToUpperInvariant(), r.Width - ui.U(60)).Take(2)) { ui.Ink(l, cx, y, InkDark, 1, cx: true); y += ui.U(11); }
        SealDrop(r.Right - ui.U(70), r.Y + ui.U(120), t, "PAID");
        // The crowns come down, bounce once and lie in a heap along the foot.
        int coins = Math.Clamp((int)(res.BalancePaid / 6), 8, 70), floor = r.Bottom - ui.U(24), p = Math.Max(1, ui.U(1));
        for (int i = 0; i < coins; i++)
        {
            float at = t - 0.2f - i * 0.018f;
            if (at < 0) continue;
            float px = cx + (Ease.Hash(i * 5 + 1) - 0.5f) * r.Width * 0.8f, rest = floor - Ease.Hash(i * 3) * ui.U(10);
            float fall = at / 0.45f, bounce = (at - 0.45f) / 0.25f;
            float py = fall < 1 ? MathHelper.Lerp(r.Y + ui.U(10), rest, fall * fall) : bounce < 1 ? rest - MathF.Sin(bounce * MathF.PI) * ui.U(14) : rest;
            int wide = fall < 1 ? Math.Max(2 * p, (int)(MathF.Abs(MathF.Cos(at * 18 + i)) * ui.U(8))) : ui.U(8);
            var coin = new Rectangle((int)px - wide / 2, (int)py, wide, ui.U(6));
            ui.Rect(coin, new Color(120, 82, 16));
            ui.Rect(Kit.Inset(coin, p), Kit.Gilt);
            ui.Rect(new Rectangle(coin.X + p, coin.Y + p, Math.Max(p, wide / 3), p), new Color(255, 244, 190));
        }
        if (coinsHeard < 5 && t > 0.35f + coinsHeard * 0.17f) { coinsHeard++; AudioEngine.Current?.Play(Cue.Coin, 0.7f); }
        if (t > 0.6f && ui.Gilded(new Rectangle(cx - ui.U(90), r.Bottom - ui.U(66), ui.U(180), ui.U(28)), "CONTINUE"))
        {
            lastTurnIn = null;
            turningIn = null;
        }
    }

    /// Shots: the seal on a fresh job, a finished job on the hand-in scroll, and the paying of it.
    public void StageJob(Campaign c, Settlement s, string what)
    {
        var job = c.Offers(s).FirstOrDefault(o => !Campaign.NeedsService(o));
        if (job == null) return;
        sealedJob = null; turningIn = null; lastTurnIn = null;
        spots.Clear(); spotsAt = s; // or arriving here would put the scrolls away again
        if (what == "SIGNED") { if (c.Accept(s, job) == null) { sealedJob = job; sealedAt = Environment.TickCount64; } return; }
        if (!c.S.Contracts.Contains(job) && c.Accept(s, job) != null) job = c.S.Contracts.FirstOrDefault();
        if (job == null) return;
        job.Ready = true; job.From = s.Id; if (job.Reward <= 0) job.Reward = 220;
        if (what == "HANDIN") { turningIn = job; return; }
        lastTurnIn = c.TurnIn(job, "goodwill", s);
        paidAt = Environment.TickCount64 - 4000;
    }

    /// Leaving a place or a tab puts the scrolls away.
    void ForgetJobScrolls() { sealedJob = null; turningIn = null; lastTurnIn = null; haggleMsg = ""; boardPage = 0; }
}
