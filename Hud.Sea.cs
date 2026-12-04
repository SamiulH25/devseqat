using Microsoft.Xna.Framework;

namespace Ironfield;

/// What the sea adds to both views (docs/post-demo/NAVAL.md NV4): a plate over each ship, the wind, the ship orders and
/// the ring over a foe.
sealed partial class Hud
{
    public Vessel? SeaRing;
    public Point SeaRingAt;
    public int SeaShips;
    readonly List<(Rectangle R, SeaOrder O)> seaButtons = new();
    public SeaOrder? SeaButtonAt(Point p) => seaButtons.Where(b => b.R.Contains(p)).Select(b => (SeaOrder?)b.O).FirstOrDefault();

    void LayoutSea()
    {
        seaButtons.Clear();
        if (!B.AtSea || !Command || Deploying || ShowResult) return;
        int bw = U(84), bh = U(24), gap = U(4);
        if (SeaRing != null)
        {
            (SeaOrder O, int X, int Y)[] ring = { (SeaOrder.Board, 0, -2), (SeaOrder.Ram, -1, -1), (SeaOrder.Shoot, 1, -1), (SeaOrder.Burn, -1, 1), (SeaOrder.Pass, 1, 1) };
            int cx = Math.Clamp(SeaRingAt.X, bw + U(40), W - bw - U(40)), cy = Math.Clamp(SeaRingAt.Y, U(80), H - U(80));
            foreach (var (o, x, y) in ring) seaButtons.Add((new Rectangle(cx + x * (bw / 2 + U(8)) - bw / 2, cy + y * (bh / 2 + U(8)) - bh / 2, bw, bh), o));
        }
        if (SeaShips > 0)
        {
            int x = W / 2 - bw - gap / 2, y = H - U(150) - bh;
            seaButtons.Add((new Rectangle(x, y, bw, bh), SeaOrder.Hold));
            seaButtons.Add((new Rectangle(x + bw + gap, y, bw, bh), SeaOrder.Flee));
        }
    }

    static string SeaWord(SeaOrder o) => o switch { SeaOrder.Flee => "FLEE", SeaOrder.Pass => "PASS CLOSE", SeaOrder.Move => "SAILING", _ => o.ToString().ToUpperInvariant() };

    void SeaMinimap(Rectangle r)
    {
        Rect(r, new Color(36, 78, 104));
        foreach (var v in B.Vessels)
        {
            if (!v.Afloat) continue;
            Vector2 M(Vector2 w) { var m = World.WorldToMinimap(w); return new Vector2(r.X + m.X * r.Width, r.Y + m.Y * r.Height); }
            Vector2 a = M(v.Pos - v.Forward * v.HalfLength * 1.5f), b = M(v.Pos + v.Forward * v.HalfLength * 1.5f);
            if (r.Contains(a) && r.Contains(b)) Line(a, b, v.Struck ? Color.White : v.Team == 0 ? Friendly : Foe, U(4));
        }
    }

    void DrawSea()
    {
        if (!B.AtSea || ShowResult) return;
        if (Command || FieldCommand || InfoMode)
        {
            var vp = new Microsoft.Xna.Framework.Graphics.Viewport(0, 0, W, H);
            foreach (var v in B.Vessels)
            {
                if (!v.Afloat) continue;
                var sp = vp.Project(new Vector3(v.Pos.X, v.DeckHeight(v.Pos) + 12, v.Pos.Y), Proj, View, Matrix.Identity);
                if (sp.Z is < 0 or > 1) continue;
                int w = U(112), x = (int)sp.X - w / 2, y = (int)sp.Y - U(40);
                bool mine = v.Team == 0;
                Panel(new Rectangle(x, y, w, U(36)), v.Squad != null && Selected.Contains(v.Squad) ? Gold : mine ? Friendly : Foe);
                TextC(v.Name.ToUpperInvariant(), x + w / 2f, y + U(3), mine ? Color.White : Foe, 1);
                Bar(new Rectangle(x + U(4), y + U(14), w - U(8), U(4)), v.Hp / v.Def.Hp, Ok);
                Bar(new Rectangle(x + U(4), y + U(20), w - U(8), U(3)), v.CrewShare, HorseCol);
                string state = v.Struck ? "STRUCK" : v.Sinking > 0 ? "SINKING" : v.Fire > 0.05f ? "ON FIRE" : v.Aground ? "AGROUND" : SeaWord(v.Order);
                TextC(state, x + w / 2f, y + U(25), v.Fire > 0.05f || v.Sinking > 0 ? Orange : Dim, 1);
            }
        }
        string[] strength = { "CALM", "LIGHT WIND", "FRESH WIND", "STRONG WIND" };
        string wind = strength[Math.Clamp((int)MathF.Ceiling(B.Wind.Length() * 3), 0, 3)];
        TextC(wind, W / 2f, U(Command ? 52 : 34), Dim, 1);
        foreach (var (r, o) in seaButtons)
        {
            Panel(r, r.Contains(Mouse) ? Gold : Edge);
            TextC(SeaWord(o), r.Center.X, r.Y + (r.Height - U(8)) / 2f, r.Contains(Mouse) ? Gold : Color.White, 1);
        }
        if (SeaRing != null && seaButtons.Count > 0)
            TextC(SeaRing.Name.ToUpperInvariant(), seaButtons[0].R.Center.X, seaButtons[0].R.Y - U(14), Foe, 1);
    }
}
