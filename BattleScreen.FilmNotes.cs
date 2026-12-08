using Microsoft.Xna.Framework;

using static Ironfield.HandScript;

namespace Ironfield;

/// Alden's notes on the beasts: he scrawls on the stopped picture itself, stroke by stroke, with an arrow to the part that matters.
/// Drawing only.
sealed partial class BattleScreen
{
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
