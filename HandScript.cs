using Microsoft.Xna.Framework;

namespace Ironfield;

/// Hand lettering, stroke by stroke: Alden's notes in the opening film and the names of the title's vigil. Drawing only.
static class HandScript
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
        "Z 4 .1,.2 3.3,0 0,5.9 3.5,5.8", "' 1.4 .7,-.2 .4,1.4", ". 1.8 .4,5.7 .7,6", ", 1.8 .7,5.4 .2,7", "- 3 .3,3.2 2.2,3", "! 1.8 .7,0 .5,4.2|.4,5.7 .6,6",
        "0 4.2 1.8,0 .2,1.8 .2,4.4 1.7,6 3.2,4.4 3.2,1.6 1.8,0", "1 2.6 .2,1.4 1.5,0 1.4,6", "2 4 .2,1.2 1.6,0 3,.8 2.9,2.4 .1,5.9 3.3,5.7", "3 3.9 .2,.6 2,0 3,1.4 1.3,2.9 3.1,4.2 2,6 .1,5.4",
        "4 4.2 2.6,6.1 2.7,0 0,4.1 3.6,3.9", "5 3.9 3,0 .5,.2 .3,2.8 2.2,2.4 3.2,4 2.2,5.9 .1,5.4", "6 4 3,.2 1,1.6 .2,4.2 1.4,6 3,5 2.8,3.4 .5,3.6", "7 3.8 .1,.2 3.3,0 1.2,6.1",
        "8 4 1.7,0 .4,1.4 3,4.4 1.7,6 .3,4.6 2.9,1.4 1.7,0", "9 4 3,2.2 1.3,3 .3,1.6 1.7,0 3,1 2.9,4 1.8,6.1");

    static Dictionary<char, (float, Vector2[][])> Hands(params string[] glyphs) => glyphs.ToDictionary(g => g[0], g =>
    {
        int at = g.IndexOf(' ', 2);
        float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
        return (F(g[2..at]), g[(at + 1)..].Split('|').Select(s => s.Split(' ').Select(p => p.Split(',')).Select(p => new Vector2(F(p[0]), F(p[1]))).ToArray()).ToArray());
    });

    public static float HandWidth(string s, float u) => s.Sum(c => Hand.TryGetValue(c, out var g) ? g.Wide : 2.6f) * u;

    /// The same stroke never comes out of a hand the same way twice; `boil` redraws it a few times a second, as drawn pictures do.
    static Vector2 Waver(int i, int k, int boil) => new(MathF.Sin(i * 7.3f + k * 3.1f + boil * 2.2f), MathF.Sin(i * 4.7f + k * 5.9f + boil * 1.7f));

    /// A brush stroke through the points, as square dabs of one art pixel, up to `part` of its way.
    public static void Brush(Ui ui, Vector2[] pts, float part, float thick, Color c, Vector2 off = default)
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
    public static int Write(Ui ui, string s, Vector2 at, float u, float done, float thick, Color c, int boil)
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
}
