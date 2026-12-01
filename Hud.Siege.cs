using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ironfield;

/// The assault as you read it (docs/pre-demo/SIEGES.md "As rebuilt"): the chain of what must fall (wall, gate, heart) with what to do now under
/// it, marks over every way in, and the great moments proclaimed across the field. The same in both views.
sealed partial class Hud
{
    string proclaimed = "", proclaimedLine = "";
    float proclaimedAt = -100;
    bool proclaimedGreat, proclaimedBad;

    /// A moment of the assault in letters across the field; a small one does not talk over a great one.
    public void Proclaim(string head, string line, bool great, bool bad)
    {
        if (!great && proclaimedGreat && Ironfield.Ui.Now - proclaimedAt < 2.5f) return;
        (proclaimed, proclaimedLine, proclaimedGreat, proclaimedBad, proclaimedAt) = (head, line, great, bad, Ironfield.Ui.Now);
    }

    /// How tall the siege's strip is under the top bar, so what hangs below makes room.
    int SiegeDrop => B.Wall != null && !Deploying && !B.Options.Duel ? U(44) : 0;

    void SiegeHud(int top)
    {
        if (B.Wall is not Fortress w || B.Options.Duel || ShowResult || MenuOpen || HelpOpen) return;
        SiegeMarks(w);
        if (!Deploying) { SiegeChain(w, top); Proclamation(); }
    }

    /// What the attackers should be about now, in a few words.
    string SiegeTask(Fortress w)
    {
        if (w.HeartOwner == 0) return $"HOLD THE HEART {Math.Max(0, (int)MathF.Ceiling(60 - w.HeartHoldTimer))} S";
        bool gate = w.AnyGateOpen;
        int within = 0;
        foreach (var u in B.Units) if (u.Team == 0 && u.Active && !u.Routing && w.Inside(u.Pos)) within++;
        if (w.HeartCapture < 0.99f && within > 2) return "THE HEART IS WAVERING: PRESS ON";
        if (gate || w.AnyBreach) return within > 12 ? "FIGHT THROUGH TO THE HEART" : gate ? "THE GATE STANDS OPEN: IN, AND TO THE HEART" : "THE WALL IS BREACHED: IN, AND TO THE HEART";
        if (within >= 3) return "YOU ARE OVER THE WALL: TAKE THE GATEHOUSE";
        if (w.Ladders.Any(l => l.Up) || w.Ramps.Count > 0) return "A WAY UP STANDS: STORM THE WALL";
        if (w.Ladders.Any(l => l.Planted && l.Down <= 0)) return "GUARD THE LADDERS WHILE THEY GO UP";
        if (w.Ladders.Any(l => l.Carrier is { Alive: > 0 })) return "BRING THE LADDERS TO THE WALL";
        return "BREAK THE GATE";
    }

    void SiegeChain(Fortress w, int top)
    {
        int cx = W / 2, y = top + U(4), gap = U(82);
        Rect(new Rectangle(cx - U(150), y, U(300), U(38)), new Color(10, 12, 16) * 0.62f);
        Rect(new Rectangle(cx - U(150), y + U(38), U(300), U(1)), Kit.GiltDark * 0.8f);
        int ways = w.Ladders.Count(l => l.Up) + w.Ramps.Count + w.Segments.Count(s => s.Ring == 0 && s.Breached);
        var inner = w.Gates.FirstOrDefault(g => g.Ring == 1);
        var mg = w.Gates.FirstOrDefault(g => g.Ring == 0 && g.Open) ?? w.MainGate;
        var links = new List<(string Icon, string Name, float Done, bool Won)>
        {
            ("tower", ways > 0 ? ways == 1 ? "1 WAY UP" : $"{ways} WAYS UP" : "WALL", ways > 0 ? 1 : w.Ladders.Count > 0 ? w.Ladders.Max(l => l.Planted ? Math.Clamp(l.RaiseProgress, 0, 1) : 0) : 0, ways > 0),
            ("hammer", mg.Open ? "GATE OPEN" : "GATE", mg.Open ? 1 : MathF.Max(1 - mg.Hp / MathF.Max(1, mg.MaxHp), 1 - mg.Capture), mg.Open),
        };
        if (inner != null) links.Add(("tower", inner.Open ? "INNER OPEN" : "INNER GATE", inner.Open ? 1 : MathF.Max(1 - inner.Hp / MathF.Max(1, inner.MaxHp), 1 - inner.Capture), inner.Open));
        links.Add(("crown", w.HeartOwner == 0 ? "HOLDING" : "HEART", w.HeartOwner == 0 ? w.HeartHoldTimer / 60f : 1 - w.HeartCapture, w.HeartOwner == 0));
        if (links.Count > 3) gap = U(66);
        int x0 = cx - gap * (links.Count - 1) / 2;
        for (int i = 0; i < links.Count; i++)
        {
            var (icon, name, done, won) = links[i];
            int x = x0 + i * gap;
            if (i > 0) Rect(new Rectangle(x - gap + U(13), y + U(9), gap - U(26), U(1)), links[i - 1].Won ? Gold : Dim * 0.6f);
            var c = won ? Gold : done > 0.02f ? Warn : Style.Text;
            kit.Icon(icon, x - U(7), y + U(2), c, 2);
            var bar = new Rectangle(x - U(22), y + U(18), U(44), U(2));
            Rect(bar, Color.Black * 0.7f);
            Rect(new Rectangle(bar.X, bar.Y, (int)(bar.Width * Math.Clamp(done, 0, 1)), bar.Height), c);
        }
        TextC(SiegeTask(w), cx, y + U(24), w.HeartOwner == 0 ? Gold : Color.White, 1);
        int left = (int)B.SiegeTimeLeft;
        TextR($"{left / 60}:{left % 60:00}", cx + U(146), y + U(3), left < 180 ? Warn : Dim, 1);
        kit.Icon("clock", cx + U(146) - TW("00:00", 1) - U(12), y + U(2), left < 180 ? Warn : Dim, 1);
        int within = 0;
        foreach (var u in B.Units) if (u.Team == 0 && u.Active && w.Inside(u.Pos)) within++;
        if (within > 0) Text($"{within} WITHIN", cx - U(146), y + U(3), Gold, 1);
    }

    /// Marks in the world over every way in and what must be taken.
    void SiegeMarks(Fortress w)
    {
        bool full = Command || FieldCommand || InfoMode;
        foreach (var g in w.Gates)
        {
            if (!SiegeSpot(g.Pos, w.Segments[0].Height + 3.4f, out int x, out int y)) continue;
            bool taking = !g.Open && g.Capture < 0.99f;
            Mark(x, y, "hammer", g.Open ? "OPEN" : "GATE", g.Open ? Gold : taking ? Warn : Style.Text, g.Open ? -1 : taking ? 1 - g.Capture : g.Hp / MathF.Max(1, g.MaxHp), taking ? Gold : Style.HorseBar);
        }
        foreach (var l in w.Ladders)
        {
            if (!l.Planted) continue; // borne: its company's badge shows it (LadderTag)
            var seg = w.Segments[l.SegmentId];
            if (seg.Breached || !SiegeSpot(l.Pos, seg.Height + 1.8f, out int x, out int y)) continue;
            var c = l.Down > 0 ? Bad : !l.Up ? Warn : l.Push > 0.1f ? Orange : Gold;
            LadderGlyph(x - U(3), y - U(16), c);
            if (!l.Up || l.Push > 0.05f)
            {
                var bar = new Rectangle(x - U(13), y - U(3), U(26), U(3));
                Rect(bar, Color.Black * 0.75f);
                float f = l.Down > 0 ? 1 - l.Down / 9 : l.Up ? 1 - l.Push : l.RaiseProgress;
                Rect(new Rectangle(bar.X + 1, bar.Y + 1, (int)((bar.Width - 2) * Math.Clamp(f, 0, 1)), bar.Height - 2), c);
            }
            if (full) TextC(l.Down > 0 ? "DOWN" : !l.Up ? "RAISING" : l.Push > 0.1f ? "SHAKEN" : "UP", x, y + U(1), c, 1);
        }
        foreach (var r in w.Ramps)
            if (SiegeSpot(r.Pos, w.Segments[r.SegmentId].Height + 4.5f, out int x, out int y)) Mark(x, y, "tower", full ? "BRIDGE" : "", Gold, -1, Gold);
        foreach (var s in w.Segments)
            if (s.Breached && SiegeSpot(s.Mid, 5, out int x, out int y)) Mark(x, y, "sword", full ? "BREACH" : "", Gold, -1, Gold);
        foreach (var t in w.Towers)
        {
            if (t.Silenced || t.Owner == 1 && t.Capture > 0.97f || !SiegeSpot(t.Pos, Battle.TowerTop(w) + 5, out int x, out int y)) continue;
            Mark(x, y, "flag", "", t.Owner == 0 ? Gold : Warn, t.Owner == 0 && t.Capture < 0.03f ? -1 : 1 - t.Capture, Gold);
        }
        if (SiegeSpot(w.Heart, 11, out int hx, out int hy))
            Mark(hx, hy, "crown", w.HeartOwner == 0 ? $"{(int)w.HeartHoldTimer} / 60" : "HEART", w.HeartOwner == 0 ? Gold : w.HeartCapture < 0.99f ? Warn : Style.Text,
                w.HeartOwner == 0 ? w.HeartHoldTimer / 60 : w.HeartCapture < 0.99f ? 1 - w.HeartCapture : -1, Gold);
    }

    bool SiegeSpot(Vector2 p, float lift, out int x, out int y)
    {
        var v = new Viewport(0, 0, W, H).Project(new Vector3(p.X, B.Terrain.BaseHeight(p) + lift, p.Y), Proj, View, Matrix.Identity);
        (x, y) = ((int)v.X, (int)v.Y);
        return v.Z is > 0 and < 1 && x > U(20) && x < W - U(20) && y > U(Command ? 92 : 80) && y < H - U(60);
    }

    /// One mark: its picture on a dark roundel with a point down to its place, a word, a bar.
    void Mark(int x, int y, string icon, string word, Color c, float bar, Color fill)
    {
        for (int i = 0; i < U(5); i++) Rect(new Rectangle(x - (U(5) - i), y - U(5) + i, 2 * (U(5) - i), 1), new Color(12, 13, 17) * 0.85f);
        var r = new Rectangle(x - U(10), y - U(24), U(20), U(19));
        Rect(r, new Color(12, 13, 17) * 0.8f);
        Frame(r, c * 0.85f, U(1));
        kit.Icon(icon, r.X + U(3), r.Y + U(3), c, 2);
        int ty = r.Y - U(9);
        if (bar >= 0)
        {
            var b = new Rectangle(x - U(16), r.Y - U(5), U(32), U(4));
            Rect(b, Color.Black * 0.8f);
            Rect(new Rectangle(b.X + 1, b.Y + 1, (int)((b.Width - 2) * Math.Clamp(bar, 0, 1)), b.Height - 2), fill);
            ty -= U(6);
        }
        if (word != "") { TextC(word, x + 1, ty + 1, Color.Black * 0.8f, 1); TextC(word, x, ty, c, 1); }
    }

    /// A little ladder, drawn.
    void LadderGlyph(int x, int y, Color c)
    {
        int w = U(7), h = U(12), t = Math.Max(1, U(1));
        Rect(new Rectangle(x - t, y - t, w + 2 * t, h + 2 * t), new Color(12, 13, 17) * 0.8f);
        Rect(new Rectangle(x, y, t, h), c);
        Rect(new Rectangle(x + w - t, y, t, h), c);
        for (int i = 1; i < 5; i++) Rect(new Rectangle(x, y + h * i / 5, w, t), c);
    }

    /// The badge of a company with a ladder to set shows it.
    void LadderTag(Squad s, Rectangle badge)
    {
        if (s.Team == 0 && B.Wall != null && B.LadderOf(s) != null) LadderGlyph(badge.X - U(11), badge.Y + U(2), Gold);
    }

    void Proclamation()
    {
        float t = Ironfield.Ui.Now - proclaimedAt, life = proclaimedGreat ? 3.6f : 2.2f;
        if (proclaimed == "" || t < 0 || t > life) return;
        float a = Ease.OutCubic(Math.Min(1, t / 0.25f)) * Math.Clamp((life - t) / 0.6f, 0, 1);
        var c = proclaimedBad ? Bad : proclaimedGreat ? Kit.Gilt : Style.Text;
        int y = (int)(H * 0.24f), scale = proclaimedGreat ? 3 : 2, tw = TW(proclaimed, scale);
        if (proclaimedGreat)
        {
            int w = (int)((tw / 2 + U(50)) * Ease.OutCubic(Math.Min(1, t / 0.5f)));
            foreach (int ly in new[] { y - U(8), y + U(proclaimedLine != "" ? 38 : 26) })
                for (int i = 0; i < 8; i++) Rect(new Rectangle(W / 2 - w + w * i / 8, ly, 2 * (w - w * i / 8), U(1)), c * (a * 0.16f));
        }
        TextC(proclaimed, W / 2f + U(1), y + U(1), Color.Black * (0.8f * a), scale);
        TextC(proclaimed, W / 2f, y, c * a, scale);
        if (proclaimedLine == "") return;
        TextC(proclaimedLine, W / 2f + 1, y + U(26) + 1, Color.Black * (0.8f * a), 1);
        TextC(proclaimedLine, W / 2f, y + U(26), Style.Text * a, 1);
    }
}
