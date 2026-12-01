using Microsoft.Xna.Framework;

namespace Ironfield;

/// Alden's notes on the beasts: he scrawls on the stopped picture itself, stroke by stroke, with an arrow to the part that matters.
/// Drawing only.
sealed partial class BattleScreen
{
    /// A hand-printed alphabet: each glyph its advance, then its strokes as points x,y (0 the top of a capital, 6 the line it stands on).
    static readonly Dictionary<char, (float Wide, Vector2[][] Strokes)> Hand = Hands(
        "A 4.6 0,6 2,0 4,6|.8,4 3.4,3.8", "B 4.2 .2,0 .1,6|.1,.2 2.6,.3 2.9,2 .4,2.9|.4,2.9 3.2,3.2 3.2,5.6 .1,6", "C 4.2 3.5,1 2,.1 .3,2 .2,4.4 1.6,6 3.5,5.2",
        "D 4.4 .3,0 .2,6|.1,.2 2.6,.6 3.7,3 2.5,5.5 .2,6", "E 3.9 .2,0 0,6|.2,.1 3,0|.1,2.9 2.5,2.8|0,6 3.1,5.8", "F 3.7 .2,0 0,6.2|.2,.1 3.1,0|.1,2.9 2.4,2.8",
        "G 4.6 3.5,1 2,0 .3,2 .2,4.4 1.6,6 3.5,5.4 3.6,3.4|2,3.5 3.9,3.3", "H 4.4 .2,0 .1,6.1|3.5,-.2 3.4,6|.1,3 3.5,2.8", "I 1.6 .6,0 .5,6", "J 3.4 2.5,0 2.5,4.8 1.4,6.2 0,5.1",
        "K 4.3 .2,0 .1,6|3.4,0 .3,3.4|1.2,2.8 3.7,6.1", "L 3.7 .3,0 .1,5.9 3,5.7", "M 5.4 0,6 .7,0 2.4,4 4.2,0 4.7,6", "N 4.6 .1,6 .3,.1 3.5,5.9 3.7,-.1",
        "O 4.7 2.2,0 .3,1.6 .2,4.4 2,6.1 3.8,4.4 3.7,1.5 2,0", "P 4.1 .3,0 .1,6.3|.1,.3 2.8,.2 3.3,1.9 2.4,3.2 .3,3.4", "Q 4.7 2.2,0 .3,1.6 .2,4.4 2,6 3.8,4.4 3.7,1.5 2,0|2.4,4.4 4,6.6",
        "R 4.3 .3,0 .1,6|.1,.3 2.8,.2 3.2,1.8 2.4,2.9 .3,3.2|1.4,3.1 3.6,6.1", "S 4 3.2,.8 1.8,0 .4,1.2 1.2,2.7 2.8,3.5 3,5 1.6,6.1 .1,5.2", "T 4.2 0,.2 3.8,0|1.9,.1 1.7,6.1",
        "U 4.5 .2,0 .2,4.4 1.6,6.1 3.3,4.6 3.6,0", "V 4.3 0,0 1.8,6 3.8,-.1", "W 5.8 0,0 1.2,6 2.6,1.8 3.9,6 5.2,-.1", "X 4.2 .1,0 3.6,6|3.5,0 0,6.1", "Y 4.2 0,0 1.8,3|3.7,-.1 1.3,6.4",
        "Z 4 .1,.2 3.3,0 0,5.9 3.5,5.8", "' 1.4 .7,-.2 .4,1.4", ". 1.8 .4,5.7 .7,6", ", 1.8 .7,5.4 .2,7", "- 3 .3,3.2 2.2,3", "! 1.8 .7,0 .5,4.2|.4,5.7 .6,6");

    static Dictionary<char, (float, Vector2[][])> Hands(params string[] glyphs) => glyphs.ToDictionary(g => g[0], g =>
    {
        int at = g.IndexOf(' ', 2);
        float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
        return (F(g[2..at]), g[(at + 1)..].Split('|').Select(s => s.Split(' ').Select(p => p.Split(',')).Select(p => new Vector2(F(p[0]), F(p[1]))).ToArray()).ToArray());
    });

    static float HandWidth(string s, float u) => s.Sum(c => Hand.TryGetValue(c, out var g) ? g.Wide : 2.6f) * u;

    /// The same stroke never comes out of a hand the same way twice; `boil` redraws it a few times a second, as drawn pictures do.
    static Vector2 Waver(int i, int k, int boil) => new(MathF.Sin(i * 7.3f + k * 3.1f + boil * 2.2f), MathF.Sin(i * 4.7f + k * 5.9f + boil * 1.7f));

    /// A brush stroke through the points, as square dabs of one art pixel, up to `part` of its way.
    void Brush(Ui ui, Vector2[] pts, float part, float thick, Color c, Vector2 off = default)
    {
        float px = MathF.Max(1, ui.U(1));
        if (part <= 0) return;
        float segs = (pts.Length - 1) * MathF.Min(1, part);
        for (int s = 0; s < segs; s++)
        {
            Vector2 a = pts[s], b = pts[s + 1], before = pts[Math.Max(0, s - 1)], after = pts[Math.Min(pts.Length - 1, s + 2)];
            int n = Math.Max(1, (int)(Vector2.Distance(a, b) / px * 1.2f));
            for (int i = 0; i <= n * MathF.Min(1, segs - s); i++)
            {
                var p = Vector2.CatmullRom(before, a, b, after, i / (float)n) + off;
                float at = (s + i / (float)n) / (pts.Length - 1);
                int w = (int)(MathF.Max(1, MathF.Round(thick * (1.1f - 0.4f * at) / px)) * px); // pressed at the start, lifted at the end
                ui.Rect(new Rectangle((int)(MathF.Round((p.X - w / 2f) / px) * px), (int)(MathF.Round((p.Y - w / 2f) / px) * px), w, w), c);
            }
        }
    }

    /// A line written by hand, `done` strokes of it so far. Returns how many strokes it has.
    int Write(Ui ui, string s, Vector2 at, float u, float done, float thick, Color c, int boil)
    {
        int k = 0;
        for (int i = 0; i < s.Length; i++)
        {
            if (!Hand.TryGetValue(s[i], out var g)) { at.X += 2.6f * u; continue; }
            float drop = Waver(i, 1, 0).Y * 0.28f;
            foreach (var stroke in g.Strokes)
            {
                if (done > k) Brush(ui, stroke.Select((p, j) => at + (new Vector2(p.X + (6 - p.Y) * 0.14f, p.Y + drop) + Waver(i * 5 + j, k, boil) * 0.1f) * u).ToArray(), done - k, thick, c);
                k++;
            }
            at.X += g.Wide * u;
            at.Y -= 0.1f * u; // his lines climb
        }
        return k;
    }

    /// Which side he writes on: the wyrm and the stoneback face left, so he writes behind them; the rest are written on the left.
    bool NoteLeft => filmPlace is not (Place.Wyrms or Place.Stoneback);

    void DrawNote(Ui ui, FilmShot shot, int bar)
    {
        if (shot.Note is not { } n || filmT < n.At) return;
        float t = filmT - n.At;
        bool left = NoteLeft;
        float shade = 0.8f * Ease.Out(t / 0.2f);
        int wide = (int)(ui.W * 0.62f);
        ui.HGrad(new Rectangle(left ? 0 : ui.W - wide, bar, wide, ui.H - bar * 2), Color.Black * (left ? shade : 0), Color.Black * (left ? 0 : shade), 1);
        float flashed = 1 - Ease.Out(t / 0.16f);
        if (flashed > 0) ui.Rect(new Rectangle(0, bar, ui.W, ui.H - bar * 2), Color.White * (0.55f * flashed));
        int boil = (int)(t * 5) % 3;
        var chalk = new Color(242, 232, 208);
        string[] rows = n.Text.Split('\n');
        float big = ui.U(5), small = ui.U(5) * 0.52f, lead = small * 9;
        float block = MathF.Max(HandWidth(n.Name, big), rows.Max(r => HandWidth(r, small)));
        float x = left ? ui.U(30) : ui.W - ui.U(26) - block, y = bar + ui.U(58);
        // The name, then a quick line under it, then the remark, then the arrow: the order a hand would go.
        int strokes = Write(ui, n.Name, new Vector2(x, y), big, 0, 0, chalk, 0);
        float nameT = t / 0.45f;
        void Lay(Vector2 off, Color c)
        {
            Write(ui, n.Name, new Vector2(x, y) + off, big, nameT * strokes, ui.U(4), c, boil);
            float w = HandWidth(n.Name, big), uy = y + big * 7.6f;
            Brush(ui, new[] { new Vector2(x - big, uy) + off, new Vector2(x + w * 0.5f, uy - big * 0.5f) + off, new Vector2(x + w, uy - big * 0.8f) + off }, (t - 0.42f) / 0.12f, ui.U(3), c);
            for (int i = 0; i < rows.Length; i++)
            {
                int s = Write(ui, rows[i], default, small, 0, 0, c, 0);
                Write(ui, rows[i], new Vector2(x + i * small * 1.5f, uy + small * 4 + i * lead) + off, small, (t - 0.55f - i * 0.3f) / 0.3f * s, ui.U(2), c, boil);
            }
            if (n.On() is not { } u) return;
            var p = GraphicsDevice.Viewport.Project(new Vector3(u.Pos.X, battle.Terrain.Height(u.Pos) + u.Altitude + n.Up, u.Pos.Y), proj, view, Matrix.Identity);
            var tip = new Vector2(Math.Clamp(p.X, ui.W * 0.2f, ui.W * 0.8f), p.Y) + off;
            var from = new Vector2(left ? x + HandWidth(n.Name, big) + ui.U(8) : x - ui.U(8), y + big * 2) + off;
            float side = left ? -1 : 1;
            tip.X += side * ui.U(26);
            if ((tip.X - from.X) * side > -ui.U(10)) return; // no room for one
            var mid = (from + tip) / 2 - new Vector2(0, ui.U(16));
            Brush(ui, new[] { from, mid, tip }, (t - 1.2f) / 0.18f, ui.U(2), c);
            var back = Vector2.Normalize(mid - tip) * ui.U(9);
            foreach (float r in new[] { 0.55f, -0.55f }) Brush(ui, new[] { tip, tip + Vector2.Transform(back, Matrix.CreateRotationZ(r)) }, (t - 1.38f) / 0.06f, ui.U(2), c);
        }
        Lay(new Vector2(ui.U(1), ui.U(1)), Color.Black * 0.7f);
        Lay(Vector2.Zero, chalk);
    }
}
