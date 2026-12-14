using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Ironfield;

/// BattleScreen: a story set piece (docs/SETPIECES.md): no deployment, the relative's lines, gold marks on the goal, fire
/// on the roofs. Enter leaves a won fight or tries a lost one again; holding Backspace leaves.
partial class BattleScreen
{
    SetPiece? setPiece;
    Action<SetPiece>? setPieceDone;
    Action? setPieceAgain;
    Face? kinFace;
    int heardBeat, firesLit;
    float setPieceOver;
    public bool InSetPiece => setPiece != null;
    public SetPiece? Piece => setPiece;

    /// `done` gets the fight as it was left: won, or walked away from.
    public void BeginSetPiece(Campaign c, string id, Action<SetPiece> done)
    {
        var def = SetPieceDef.Load(id);
        var rel = c.Relative;
        var options = new BattleOptions { Palette = new[] { c.PlayerPalette, 3 }, PlayerArms = c.PlayerBanner(), EnemyArms = Style.Sides[3] with { Design = BannerPresets.Outlaw("band") } };
        options = SetPiece.Prepare(def, options.WithCaptain(c.Captain));
        campaignBattle = null; memory = null; battleTutStep = -1; lastQuickConfig = null; firstFight = null; filmPlace = Place.None;
        deploying = paused = menuOpen = helpOpen = wheelOpen = fieldCommand = infoMode = false;
        selected.Clear();
        battle = Battle.Empty(def.Seed, options);
        kinFace = rel != null ? PortraitPainter.Of(c, rel) : null;
        setPiece = new SetPiece(battle, def, rel?.First ?? "THEM", rel != null ? c.KinWord(rel, c.Me) : "FRIEND");
        setPieceDone = done;
        setPieceAgain = () => BeginSetPiece(c, id, done);
        groups.Clear();
        hud.Quiet = true;
        SetWorld(); // also clears the old fires
        heardBeat = -1; firesLit = 0; leaveHeld = setPieceOver = 0;
        askText = ""; askT = 0; asked.Clear();
        replaySaved = true;
        speed = 1;
        SetCommand(false);
        yaw = MathF.Atan2(setPiece.Toward.Y, setPiece.Toward.X); pitch = 0.2f; blend = 1; dropIn = 0;
    }

    /// After the battle's own frame: the beats, the fires, leaving, and the end.
    void SetPieceFrame(float dt)
    {
        if (setPiece is not { } f) return;
        if (!Overlay)
        {
            if (f.Shot != null)
            {
                if (Pressed(Keys.Enter)) f.SkipCut();
                else f.CutFrame(MathF.Min(dt, 0.1f));
            }
            f.Update();
            Prompt(f, dt);
        }
        if (f.At != heardBeat) { heardBeat = f.At; if (f.At < f.Def.Beats.Count) host.Audio?.Play(Cue.Horn, f.At == 0 ? 0.4f : 0.8f); }
        if (f.Shot == null && f.News.Count > 0) hud.Proclaim(f.News.Dequeue(), "", great: false, bad: true);
        while (firesLit < f.Fires.Count) { HouseFire(f.Fires[firesLit++]); host.Audio?.Play(Cue.Flame, 0.9f); }
        leaveHeld = !Overlay && kb.IsKeyDown(Keys.Back) ? leaveHeld + dt : 0;
        if (leaveHeld >= LeaveHold) { LeaveSetPiece(); return; }
        if (!f.Over) return;
        if (setPieceOver == 0) { host.Audio?.Play(f.Won ? Cue.Cheer : Cue.Horn, 0.9f); if (f.Won) host.Audio?.PlayStinger("sting_rank"); }
        setPieceOver += dt;
        if (setPieceOver > 1.5f && Pressed(Keys.Enter)) { if (f.Won) LeaveSetPiece(); else setPieceAgain?.Invoke(); }
    }

    // ---------- the prompt: the world slows, the edges darken and one order is put in front of you ----------

    const float AskTime = 2.6f, AskSlow = 0.15f, CutSlow = 0.3f;
    string askText = "";
    float askT;
    readonly HashSet<string> asked = new();
    public bool SetPieceCutting => !menuOpen && !helpOpen && setPiece is { Over: false, Shot: not null };
    float SetPieceSlow => setPiece is null || setPiece.Over ? 1
        : setPiece.Shot != null ? CutSlow
        : askText == "" ? 1 : MathHelper.Lerp(AskSlow, 1, Ease.InOut((askT - (AskTime - 0.5f)) / 0.5f));

    /// Each new thing the fight wants of you is asked once.
    void Prompt(SetPiece f, float dt)
    {
        if (f.Shot != null || f.Over) { askText = ""; return; }
        if (askText != "")
        {
            askT += dt;
            bool done = askT > 0.8f && new[] { ("{block}", Act.Block), ("{charge}", Act.Charge), ("{hold}", Act.HoldPosition), ("{move}", Act.Forward) }
                .Any(k => askText.Contains(k.Item1) && ctl.Down(k.Item2));
            if (askT >= AskTime || done) askText = "";
        }
        var (close, idle) = Pressing(f);
        if (close) Ask("block", "HOLD {block} TO BLOCK. {attack} TO STRIKE");
        else if (askText == "") // one at a time: the next waits for this one
        {
            if (f.Beat.Tip != "" && asked.Add($"beat{f.At}")) Show(f.Beat.Tip);
            else if (idle) Ask("send", "SEND YOUR PEOPLE IN: {all} THEN {charge}");
        }
        void Ask(string key, string text) { if (asked.Add(key)) Show(text); }
        void Show(string text) { askText = text; askT = 0; host.Audio?.Play(Cue.Horn, 0.25f); }
    }

    (bool Close, bool Idle) Pressing(SetPiece f)
    {
        var foes = battle.Units.Where(u => u.Team == 1 && u.Active && !u.Routing).Select(u => u.Pos).ToList();
        return (foes.Any(x => Vector2.Distance(x, battle.Player.Pos) < 5),
            f.Waiting <= 0 && battle.Commanded.Any(s => s.Alive > 1 && s.Order != Order.Charge && foes.Any(x => Vector2.Distance(x, s.Centroid()) < 18)));
    }

    /// The key names of this player in place of {move}, {block} and the rest.
    string Keyed(string tip)
    {
        foreach (var (word, act) in new[] { ("{block}", Act.Block), ("{attack}", Act.Attack), ("{all}", Act.SelectAll), ("{charge}", Act.Charge), ("{hold}", Act.HoldPosition) })
            tip = tip.Replace(word, $"[{ctl.First(act)}]");
        return tip.Replace("{move}", $"[{ctl.First(Act.Forward)}][{ctl.First(Act.Left)}][{ctl.First(Act.Back)}][{ctl.First(Act.Right)}]");
    }

    static int KeyedWidth(Ui ui, string text, int size) =>
        text.Split('[', ']').Select((s, i) => i % 2 == 0 ? ui.TW(s, size) : ui.TW(s, size) + ui.U(13)).Sum();

    void DrawAsk(Ui ui)
    {
        float a = Ease.InOut(askT / 0.25f) * (1 - Ease.InOut((askT - (AskTime - 0.3f)) / 0.3f));
        ui.Vignette(2.6f * a);
        // One sentence a line, so the words stay large.
        var lines = Keyed(askText).Split(". ");
        int w = lines.Max(l => KeyedWidth(ui, l, 2)) + ui.U(48), h = ui.U(24) + lines.Length * ui.U(32);
        var r = new Rectangle((ui.W - w) / 2, (int)(ui.H * 0.34f) - (int)((1 - Ease.OutBack(askT / 0.35f)) * ui.U(16)), w, h);
        ui.Rect(r, Kit.IronDark * (0.92f * a));
        ui.Frame(r, Kit.Gilt * a, ui.U(2));
        for (int i = 0; i < lines.Length; i++)
            Coach.Task(ui, lines[i], (ui.W - KeyedWidth(ui, lines[i], 2)) / 2, r.Y + ui.U(20) + i * ui.U(32), Color.White * a, 2);
    }

    // ---------- the cutscene ----------

    /// Orbit the thing the shot is about, from whichever side no house is in the way.
    void SetPieceCamera()
    {
        if (!SetPieceCutting || setPiece is not { Shot: { } shot } f) return;
        var at = f.Spot(shot.At);
        float best = 0;
        int bestClear = -1;
        for (int i = 0; i < 12; i++)
        {
            float a = MathF.Atan2(f.Toward.Y, f.Toward.X) + 0.7f + i * MathF.Tau / 12;
            var from = new Vector2(MathF.Cos(a), MathF.Sin(a));
            int open = new[] { 4f, 7, 10, 13 }.Count(d => !battle.Terrain.Blocked(at + from * d, 1.5f));
            if (open > bestClear) (best, bestClear) = (a, open);
        }
        bool man = shot.At == "kin" || f.Def.Groups.ContainsKey(shot.At); // whoever is speaking is shown close
        float t = f.ShotTime / shot.Seconds, yawNow = best + (t - 0.5f) * 0.25f, dist = (man ? 7.5f : 15) - (man ? 1.5f : 3) * Ease.InOut(t);
        var focus = G(at, man ? 1.1f : 1.4f);
        var eyeAt = focus + new Vector3(MathF.Cos(yawNow), 0.55f, MathF.Sin(yawNow)) * dist;
        eye = eyeAt; focusPoint = focus;
        view = Matrix.CreateLookAt(eyeAt, focus, Vector3.Up);
    }

    void DrawSetPieceCut(Ui ui)
    {
        if (setPiece is not { Shot: { } shot } f) return;
        ui.Vignette(0.7f);
        int bar = (int)(ui.H * FilmBars);
        ui.Rect(new Rectangle(0, 0, ui.W, bar), Color.Black);
        ui.Rect(new Rectangle(0, ui.H - bar, ui.W, bar), Color.Black);
        float a = MathF.Min(Ease.InOut(f.ShotTime / 0.3f), Ease.InOut((shot.Seconds - f.ShotTime) / 0.3f));
        var lines = ui.Wrap(f.Fill(shot.Text), (int)(ui.W * 0.8f), 2);
        int top = ui.H - bar - lines.Count * ui.U(20) - ui.U(16);
        ui.Rect(new Rectangle(0, top - ui.U(24), ui.W, ui.H - bar - top + ui.U(24)), Color.Black * (0.55f * a));
        if (shot.Who != "") ui.TextC(f.Fill(shot.Who), ui.W / 2f, top - ui.U(16), Kit.Gilt * a, 1);
        for (int i = 0; i < lines.Count; i++) ui.TextC(lines[i], ui.W / 2f, top + i * ui.U(20), Kit.Parchment * a, 2);
        ui.TextR("[ENTER] SKIP", ui.W - ui.U(20), bar / 2f - ui.U(4), Style.Dim, 1);
    }

    // ---------- the cart ----------

    readonly World.Mesh cartMesh = new();

    void DrawStoryCart()
    {
        if (setPiece is not { CartShown: true } f) return;
        var at = f.CartPos;
        float yawNow = f.CartHeading, ground = battle.Terrain.Height(at), walk = f.CartAlong * 90;
        var ahead = new Vector2(MathF.Cos(yawNow), MathF.Sin(yawNow));
        var side = new Vector2(-ahead.Y, ahead.X);
        Vector3 At(float fwd, float off, float up) { var p = at + ahead * fwd + side * off; return new Vector3(p.X, ground + up, p.Y); }
        cartMesh.V.Clear();
        MapProps3D.EmitCart(cartMesh, new Vector3(at.X, ground, at.Y), yawNow, 1.5f);
        // The sacks of grain heaped on it, and the ox that draws it.
        var sack = new Color(188, 160, 104);
        foreach (var (fwd, off, up) in new[] { (-0.5f, -0.25f, 1.15f), (-0.5f, 0.3f, 1.15f), (-0.05f, 0, 1.2f), (-0.3f, 0, 1.5f) })
            cartMesh.Box(At(fwd, off, up), 0.45f, 0.42f, 0.36f, yawNow, sack);
        var hide = new Color(128, 100, 72);
        foreach (var (lf, ls, ph) in new[] { (0.45f, 0.2f, 0f), (0.45f, -0.2f, MathF.PI), (-0.45f, 0.2f, MathF.PI), (-0.45f, -0.2f, 0f) })
            cartMesh.Box(At(2.2f + lf + MathF.Sin(walk + ph) * 0.09f, ls, 0), 0.18f, 0.18f, 0.6f, yawNow, new Color(90, 70, 52));
        cartMesh.Box(At(2.2f, 0, 0.6f), 1.5f, 0.7f, 0.7f, yawNow, hide);
        cartMesh.Box(At(3.1f, 0, 0.9f), 0.48f, 0.42f, 0.4f, yawNow, new Color(118, 92, 66));
        cartMesh.Box(At(1.2f, 0, 0.62f), 1.2f, 0.09f, 0.09f, yawNow, new Color(70, 56, 42));
        foreach (var v in cartMesh.V) units3D.Add(v);
    }

    /// A house alight: the roof blazing and smoking, and flames licking up its walls all round.
    void HouseFire(Vector2 at)
    {
        var house = battle.Terrain.Foliage.FirstOrDefault(h => h.Kind == FoliageKind.House && h.Pos == at);
        float s = MathF.Max(1, house.Scale), r = MathF.Max(2.6f, house.Radius) + 0.3f;
        AddBurn(at, 4.4f * s, 900, 2 * s, house: true);
        for (int i = 0; i < 8; i++)
        {
            var side = new Vector2(MathF.Cos(i * MathF.Tau / 8), MathF.Sin(i * MathF.Tau / 8));
            AddBurn(at + side * r, 0.4f + i % 3 * 1.1f * s, 900, 0.9f);
        }
    }

    /// Tongues of flame round each set piece's burning house and along its roof.
    void HouseFlames()
    {
        if (setPiece is not { } f) return;
        var side = new Vector3(view.M11, view.M21, view.M31);
        foreach (var at in f.Fires)
        {
            var house = battle.Terrain.Foliage.FirstOrDefault(h => h.Kind == FoliageKind.House && h.Pos == at);
            float s = MathF.Max(1, house.Scale), r = MathF.Max(2.6f, house.Radius), ground = battle.Terrain.Height(at);
            int seed = (int)(at.X * 131 + at.Y * 977);
            for (int i = 0; i < 30; i++)
            {
                float h1 = Ease.Hash(seed + i * 7), h2 = Ease.Hash(seed + i * 7 + 3), a = i * 2.4f;
                bool roof = i % 3 == 0;
                var p = at + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r * (roof ? 0.5f * h2 : 1.05f);
                var foot = new Vector3(p.X, ground + (roof ? (2.8f + h1) * s : 0.1f), p.Y);
                FlameTongues(foot, side, (roof ? 2.6f : 1.6f) * (0.7f + h1 * 0.6f) * s, 0.5f + h2 * 0.35f, h1, h2);
            }
        }
    }

    /// Shots: turn the captain's eyes on a place.
    public void LookToward(Vector2 at) { var d = at - battle.Player.Pos; yaw = MathF.Atan2(d.Y, d.X); pitch = 0.22f; }

    void LeaveSetPiece()
    {
        var done = setPieceDone;
        var left = setPiece!;
        setPiece = null; setPieceDone = null; setPieceAgain = null;
        menuOpen = helpOpen = hudHidden = hud.Quiet = false;
        done?.Invoke(left);
    }

    void DrawSetPiece(Ui ui)
    {
        if (setPiece is not { } f) return;
        if (f.Over)
        {
            float a = Ease.InOut(setPieceOver / 0.5f);
            int bar = (int)(ui.H * FilmBars * a), cy = ui.H / 2 - ui.U(48);
            ui.Rect(new Rectangle(0, 0, ui.W, bar), Color.Black); ui.Rect(new Rectangle(0, ui.H - bar, ui.W, bar), Color.Black);
            ui.HGrad(new Rectangle(ui.W / 4, cy - ui.U(16), ui.W / 4, ui.U(128)), Color.Black * 0, Color.Black * (0.65f * a), 4);
            ui.HGrad(new Rectangle(ui.W / 2, cy - ui.U(16), ui.W / 4, ui.U(128)), Color.Black * (0.65f * a), Color.Black * 0, 4);
            ui.TextC(f.Won ? f.Def.Won : "YOU FELL", ui.W / 2f, cy, (f.Won ? Kit.Gilt : Style.Bad) * a, 4);
            if (f.Won)
            {
                var ends = f.Def.Ends.Where(e => (e.If == "" || f.Flags.Contains(e.If)) && (e.Unless == "" || !f.Flags.Contains(e.Unless))).Select(e => f.Fill(e.Text))
                    .Append(f.Fallen == 0 ? "NO NEIGHBOURS LOST" : $"{f.Fallen} NEIGHBOUR{(f.Fallen > 1 ? "S" : "")} LOST");
                int y = cy + ui.U(40);
                foreach (var text in ends) { ui.TextC(text, ui.W / 2f, y, Kit.Parchment * a, 1); y += ui.U(12); }
            }
            if (setPieceOver > 1.5f) ui.TextC(f.Won ? "[ENTER] GO ON" : "[ENTER] TRY AGAIN", ui.W / 2f, cy + ui.U(100), Style.Dim, 1);
            return;
        }
        var (got, of) = f.Progress;
        var card = Coach.Draw(ui, ui.W / 2, ui.U(command ? 72 : 52), new Coach.Lesson(f.Fill(f.Beat.Line), f.Fill(f.Beat.Task), f.Step, f.Steps, got, of), kinFace, f.Fill("{name}"));
        DrawTip(ui, f, card.Bottom + ui.U(14));
        if (askText != "") DrawAsk(ui);
        foreach (var (at, label) in f.Marks)
        {
            Pointer(ui, at, f.Beat.Target != "" ? 2.6f : 0.4f);
            if (label == "") continue;
            var p = GraphicsDevice.Viewport.Project(G(at, 0.4f), proj, view, Matrix.Identity);
            if (p.Z is > 0 and < 1) ui.TextC(label, p.X, p.Y + ui.U(6), Kit.Gilt, 1);
        }
        if (f.Kin is { Active: true } k && Vector2.Distance(k.Pos, battle.Player.Pos) > 3)
        {
            var p = GraphicsDevice.Viewport.Project(G(k.Pos, 2.5f), proj, view, Matrix.Identity);
            if (p.Z is > 0 and < 1) ui.TextC(f.Fill("{name}"), p.X, p.Y, Kit.Parchment, 1);
        }
    }

    /// What to do now, keys and all: the fight at hand first, then the beat's own advice; and how long is left.
    void DrawTip(Ui ui, SetPiece f, int y)
    {
        var (close, idle) = Pressing(f);
        string tip = Keyed(close ? "HOLD {block} TO BLOCK. {attack} TO STRIKE" : idle ? "SEND YOUR PEOPLE IN: {all} THEN {charge}" : f.Beat.Tip);
        if (tip != "" && askText == "") Strip(tip, y, Color.White);
        if (f.Left > 0) Strip($"THE CART AND THE FIRE WON'T WAIT: {MathF.Ceiling(f.Left):0}", y + ui.U(24), f.Left < 8 ? Style.Bad : Kit.Gilt);
        else if (f.Waiting > 0 && !close) Strip($"THEY CHARGE IN {MathF.Ceiling(f.Waiting):0}", y + ui.U(24), Kit.Gilt);

        void Strip(string text, int at, Color c)
        {
            int w = KeyedWidth(ui, text, 1);
            ui.Rect(new Rectangle((ui.W - w) / 2 - ui.U(10), at - ui.U(8), w + ui.U(20), ui.U(22)), Color.Black * 0.6f);
            Coach.Task(ui, text, (ui.W - w) / 2, at, c);
        }
    }

    /// The gold rings on the ground under the goal.
    void SetPieceMarks()
    {
        if (setPiece is not { } f) return;
        float k = Ui.Instant ? 0.5f : 0.5f + 0.5f * MathF.Sin(Ui.Now * 3.2f);
        foreach (var (at, _) in f.Marks) Ring(at, SetPiece.Reach * 0.6f, Gold * (0.6f + 0.35f * k), 32, 3);
    }
}
