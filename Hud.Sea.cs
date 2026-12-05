using Microsoft.Xna.Framework;

namespace Ironfield;

/// What the sea adds to both views (docs/post-demo/NAVAL.md NV4): a plate over each ship, the wind, the ship orders and
/// the ring over a foe.
sealed partial class Hud
{
    public bool Sailing;
    string shout = "";
    float shoutAt = -10;
    bool shoutGood;
    public void SeaShout(string words, bool good) => (shout, shoutAt, shoutGood) = (words, Ironfield.Ui.Now, good);
    public int SeaShips;
    /// The ship the order bar speaks for (the first of those it goes to), for the card and the lit button.
    public Vessel? SeaLead;
    readonly List<(Rectangle R, SeaOrder O)> seaButtons = new();
    readonly List<(Rectangle R, Vessel V)> seaPlates = new();
    readonly List<(Rectangle R, SeaPost P)> seaPosts = new();
    public SeaPost? SeaPostAt(Point p) => seaPosts.Where(b => b.R.Contains(p)).Select(b => (SeaPost?)b.P).FirstOrDefault();
    static readonly (SeaPost Post, string Word)[] PostBar = { (SeaPost.Van, "VAN"), (SeaPost.LeftWing, "LEFT WING"), (SeaPost.RightWing, "RIGHT WING"), (SeaPost.Reserve, "RESERVE") };
    public SeaOrder? SeaButtonAt(Point p) => seaButtons.Where(b => b.R.Contains(p)).Select(b => (SeaOrder?)b.O).FirstOrDefault();
    public Vessel? SeaPlateAt(Point p) => Command ? seaPlates.Where(b => b.R.Contains(p)).Select(b => b.V).FirstOrDefault() : null;

    static readonly SeaOrder[] SeaBar = { SeaOrder.Board, SeaOrder.Ram, SeaOrder.Shoot, SeaOrder.Burn, SeaOrder.Pass, SeaOrder.Hold, SeaOrder.Flee };

    /// At sea the screen is bare: the ships, the water and the men say how it goes. Hold INFO MODE (Alt) for the numbers.
    public bool Clean => B.AtSea && !InfoMode && !FieldCommand && !Deploying && !ShowResult && !MenuOpen && !HelpOpen;

    void HideLayout()
    {
        cards.Clear(); buttons.Clear(); speedBtns.Clear(); armChips.Clear(); mapBtns.Clear(); alertRows.Clear();
        minimap = player = pauseBtn = modeBtn = captainBtn = topBar = deck = selectedCard = compactBar = Rectangle.Empty;
    }

    /// What stays on a bare screen: orders for a chosen ship, what your hand can do now, your aim, and wounds at the edges.
    void DrawClean()
    {
        if (Command) { DragGhost(); return; }
        HurtEdges();
        if (Sailing)
        {
            if (B.Player.Vessel is { } v && HelmPrompt(v) is { Length: > 0 } now) TextC(now, W / 2f, H - U(26), Gold, 2);
            return;
        }
        OpponentMark();
        MarkedMarks();
        Crosshair();
        DrawInteractPrompt();
        OrderToast();
        WoundMarks();
        DrawSkillToasts();
    }

    /// Blood at the edges of sight once you are under half health, in place of the health bar.
    void HurtEdges()
    {
        float hurt = 1 - B.Player.Hp / B.Player.Type.MaxHp;
        if (hurt <= 0.5f) return;
        int t = U(2);
        for (int i = 0; i < 36; i++) // many thin rings, fading by the square: a wash, not stripes
            Frame(new Rectangle(i * t, i * t, W - 2 * i * t, H - 2 * i * t), new Color(120, 8, 8) * ((hurt - 0.4f) * (1 - i / 36f) * (1 - i / 36f)), t);
    }

    /// What the hooks and the board key would do now.
    string HelmPrompt(Vessel v) => B.BoardMark(v) is { } held ? $"[{Ctl.Name(Act.Follow)}] BOARD THE {held.Name.ToUpperInvariant()}"
        : B.Held(v) ? "HOOKED: HAULING HER IN"
        : B.HookMark(v) is { } mark ? $"[{Ctl.Name(Act.Dodge)}] HOOK THE {mark.Name.ToUpperInvariant()}" : "";

    void LayoutSea()
    {
        seaButtons.Clear(); seaPosts.Clear();
        if (!B.AtSea || !Command || Deploying || ShowResult || SeaShips == 0 || Clean && Selected.Count == 0) return;
        int bw = U(80), bh = U(28), gap = U(4);
        int x = (W - SeaBar.Length * (bw + gap)) / 2, y = H - U(Clean ? 62 : 142); // low on a bare screen, off the fleet
        for (int i = 0; i < SeaBar.Length; i++) seaButtons.Add((new Rectangle(x + i * (bw + gap) + (i >= 5 ? U(12) : 0), y, bw, bh), SeaBar[i]));
        int pw = U(100), px = (W - PostBar.Length * (pw + gap)) / 2;
        for (int i = 0; i < PostBar.Length; i++) seaPosts.Add((new Rectangle(px + i * (pw + gap), y + bh + gap, pw, U(22)), PostBar[i].Post));
    }

    /// The helm's HUD: your ship, what each key does now, and the aim.
    void DrawSailing()
    {
        if (B.Player.Vessel is not { } v) return;
        var card = new Rectangle(U(10), H - U(78), U(230), U(68));
        Panel(card, Gold);
        Text(v.Name.ToUpperInvariant(), card.X + U(8), card.Y + U(7), Color.White, 1);
        Text($"HULL {v.Hp / v.Def.Hp * 100:0}%", card.X + U(8), card.Y + U(22), Dim, 1);
        Bar(new Rectangle(card.X + U(90), card.Y + U(23), U(130), U(5)), v.Hp / v.Def.Hp, Ok);
        Text($"SAILORS {v.Crew:0}", card.X + U(8), card.Y + U(36), Dim, 1);
        Bar(new Rectangle(card.X + U(90), card.Y + U(37), U(130), U(5)), v.CrewShare, HorseCol);
        Text($"{B.HelmWord}  {MathF.Abs(v.Speed):0.0}   MEN {v.Squad?.Alive ?? 0}", card.X + U(8), card.Y + U(51), Gold, 1);
        for (int i = 0; i < Battle.Notches.Length; i++) // the helm's notches, lit up to the one set
            Rect(new Rectangle(card.X + U(160) + i * U(13), card.Y + U(51), U(10), U(9)), i == B.HelmNotch ? Gold : i < B.HelmNotch && i > 0 ? Edge : new Color(40, 40, 40));

        // what the hooks and the board key would do now, large, over the keys
        string now = HelmPrompt(v);
        if (now.Length > 0)
        {
            int w = TW(now, 2) + U(24);
            Panel(new Rectangle((W - w) / 2, H - U(86), w, U(30)), Gold, 2);
            TextC(now, W / 2f, H - U(78), Gold, 2);
        }
        string keys = $"{Ctl.First(Act.Forward)}/{Ctl.First(Act.Back)} SPEED   {Ctl.First(Act.Left)}/{Ctl.First(Act.Right)} TURN   {Ctl.First(Act.Attack)} LOOSE   "
            + $"{Ctl.Name(Act.Dodge)} {(B.Held(v) ? "CUT LOOSE" : "HOOK")}   {Ctl.Name(Act.Follow)} {(B.BoardMark(v) != null ? "BOARD" : "ON DECK")}   1 FOLLOW  2 ATTACK  3 HOLD   {Ctl.Name(Act.CommandView)} MAP";
        int kw = TW(keys, 1) + U(20), kx = Math.Max(card.Right + U(8), (W - kw) / 2);
        Panel(new Rectangle(kx, H - U(34), kw, U(24)));
        Text(keys, kx + U(10), H - U(26), Color.White, 1);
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
        if (Ironfield.Ui.Now - shoutAt < 2.6f && shout.Length > 0)
        {
            TextC(shout, W / 2f + U(2), U(106), Color.Black * 0.8f, 3); // a cry over the field, no plate
            TextC(shout, W / 2f, U(104), shoutGood ? Gold : Foe, 3);
        }
        seaPlates.Clear();
        if (!B.AtSea || ShowResult) return;
        if (Command || FieldCommand || InfoMode || Sailing && !Clean)
        {
            var vp = new Microsoft.Xna.Framework.Graphics.Viewport(0, 0, W, H);
            foreach (var v in B.Vessels)
            {
                if (!v.Afloat) continue;
                var sp = vp.Project(new Vector3(v.Pos.X, v.DeckHeight(v.Pos) + 12, v.Pos.Y), Proj, View, Matrix.Identity);
                if (sp.Z is < 0 or > 1) continue;
                int w = U(112), x = (int)sp.X - w / 2, y = (int)sp.Y - U(40);
                // bare screen: only the ship under the mouse gives her name
                if (Clean && (!Command || Vector2.DistanceSquared(new Vector2(sp.X, y + U(30)), Mouse.ToVector2()) > U(60) * U(60))) continue;
                bool mine = v.Team == 0;
                var plate = new Rectangle(x, y, w, U(36));
                // never over a panel: the roster, top bar, planning header, map and captain keep their ground
                if (plate.Intersects(topBar) || plate.Intersects(planHeader) || plate.Intersects(minimap) || plate.Intersects(player)
                    || cards.Any(c => c.R.Intersects(plate))) continue;
                seaPlates.Add((plate, v));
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
        if (!Clean)
        {
            int top = Deploying ? planHeader.Bottom + U(2) : U(Command ? 50 : 32);
            Panel(new Rectangle(W / 2 - U(46), top, U(92), U(14)));
            TextC(wind, W / 2f, top + U(3), Color.White, 1);
        }
        foreach (var (r, o) in seaButtons)
        {
            bool lit = SeaLead?.Order == o, over = r.Contains(Mouse);
            Panel(r, over || lit ? Gold : Edge, lit ? 2 : 1);
            TextC(SeaWord(o), r.Center.X, r.Y + (r.Height - U(8)) / 2f, over || lit ? Gold : Color.White, 1);
        }
        foreach (var (r, post) in seaPosts)
        {
            bool lit = SeaLead?.Post == post, over = r.Contains(Mouse);
            Panel(r, over || lit ? Gold : Edge, lit ? 2 : 1);
            TextC(PostBar.First(b => b.Post == post).Word, r.Center.X, r.Y + (r.Height - U(8)) / 2f, over || lit ? Gold : Color.White, 1);
        }
        if (seaButtons.Count == 0 || Clean) return;
        Panel(new Rectangle(W / 2 - U(240), seaButtons[0].R.Y - U(32), U(480), U(30)));
        string foe = SeaLead?.Target is { } t && t.Team != 0 ? "  AGAINST " + t.Name.ToUpperInvariant() : "";
        TextC((SeaShips == 1 && SeaLead != null ? SeaLead.Name.ToUpperInvariant() : $"{SeaShips} SHIPS") + foe, W / 2f, seaButtons[0].R.Y - U(26), Gold, 1);
        TextC("RIGHT-CLICK AN ENEMY SHIP TO BOARD HER, OR WATER TO SAIL THERE", W / 2f, seaButtons[0].R.Y - U(13), Dim, 1);
        if (SeaLead is not { Squad: { } crew } v1 || !Command) return;
        var kinds = crew.Units.Where(u => u.Active).GroupBy(u => u.Type).OrderByDescending(g => g.Count()).Take(6).ToList();
        int ch = U(80) + kinds.Count * U(12);
        var card = new Rectangle(U(10), (player.IsEmpty ? H - U(98) : player.Top) - ch - U(6), U(230), ch); // above the captain plate, however tall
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
