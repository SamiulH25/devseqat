using Microsoft.Xna.Framework;

namespace Ironfield;

/// What the sea adds to both views (docs/post-demo/NAVAL.md NV4): a plate over each ship, the wind, the ship orders and
/// the ring over a foe.
sealed partial class Hud
{
    public int SeaShips;
    /// The ship the order bar speaks for (the first of those it goes to), for the card and the lit button.
    public Vessel? SeaLead;
    readonly List<(Rectangle R, SeaOrder O)> seaButtons = new();
    readonly List<(Rectangle R, Vessel V)> seaPlates = new();
    public SeaOrder? SeaButtonAt(Point p) => seaButtons.Where(b => b.R.Contains(p)).Select(b => (SeaOrder?)b.O).FirstOrDefault();
    public Vessel? SeaPlateAt(Point p) => Command ? seaPlates.Where(b => b.R.Contains(p)).Select(b => b.V).FirstOrDefault() : null;

    static readonly SeaOrder[] SeaBar = { SeaOrder.Board, SeaOrder.Ram, SeaOrder.Shoot, SeaOrder.Burn, SeaOrder.Pass, SeaOrder.Hold, SeaOrder.Flee };

    void LayoutSea()
    {
        seaButtons.Clear();
        if (!B.AtSea || !Command || Deploying || ShowResult || SeaShips == 0) return;
        int bw = U(80), bh = U(28), gap = U(4);
        int x = (W - SeaBar.Length * (bw + gap)) / 2, y = H - U(142);
        for (int i = 0; i < SeaBar.Length; i++) seaButtons.Add((new Rectangle(x + i * (bw + gap) + (i >= 5 ? U(12) : 0), y, bw, bh), SeaBar[i]));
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
        seaPlates.Clear();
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
                seaPlates.Add((new Rectangle(x, y, w, U(36)), v));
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
            bool lit = SeaLead?.Order == o, over = r.Contains(Mouse);
            Panel(r, over || lit ? Gold : Edge, lit ? 2 : 1);
            TextC(SeaWord(o), r.Center.X, r.Y + (r.Height - U(8)) / 2f, over || lit ? Gold : Color.White, 1);
        }
        if (seaButtons.Count == 0) return;
        Panel(new Rectangle(W / 2 - U(240), seaButtons[0].R.Y - U(32), U(480), U(30)));
        string foe = SeaLead?.Target is { } t && t.Team != 0 ? "  AGAINST " + t.Name.ToUpperInvariant() : "";
        TextC((SeaShips == 1 && SeaLead != null ? SeaLead.Name.ToUpperInvariant() : $"{SeaShips} SHIPS") + foe, W / 2f, seaButtons[0].R.Y - U(26), Gold, 1);
        TextC("RIGHT-CLICK AN ENEMY SHIP TO BOARD HER, OR WATER TO SAIL THERE", W / 2f, seaButtons[0].R.Y - U(13), Dim, 1);
        if (SeaLead is not { Squad: { } crew } v1 || !Command) return;
        var kinds = crew.Units.Where(u => u.Active).GroupBy(u => u.Type).OrderByDescending(g => g.Count()).Take(6).ToList();
        int ch = U(80) + kinds.Count * U(12);
        var card = new Rectangle(U(10), H - ch - U(104), U(230), ch); // above the captain plate, clear of the order bar
        Panel(card, Gold);
        Text(v1.Name.ToUpperInvariant(), card.X + U(8), card.Y + U(7), Color.White, 1);
        Text($"HULL {v1.Hp / v1.Def.Hp * 100:0}%", card.X + U(8), card.Y + U(22), Dim, 1);
        Bar(new Rectangle(card.X + U(90), card.Y + U(23), U(130), U(5)), v1.Hp / v1.Def.Hp, Ok);
        Text($"SAILORS {v1.Crew:0}", card.X + U(8), card.Y + U(36), Dim, 1);
        Bar(new Rectangle(card.X + U(90), card.Y + U(37), U(130), U(5)), v1.CrewShare, HorseCol);
        Text($"FIGHTING MEN {crew.Alive}/{crew.StartCount}", card.X + U(8), card.Y + U(50), Dim, 1);
        Text(SeaWord(v1.Order), card.X + U(8), card.Y + U(63), Gold, 1);
        for (int i = 0; i < kinds.Count; i++)
            Text($"{kinds[i].Count()} {kinds[i].Key.Name.ToUpperInvariant()}{(kinds[i].Key.Ammo > 0 ? " (SHOOTS)" : "")}", card.X + U(8), card.Y + U(78) + i * U(12), Color.White, 1);
    }
}
