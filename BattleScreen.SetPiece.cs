using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Ironfield;

/// BattleScreen: a story set piece (docs/SETPIECES.md): no deployment, the relative's lines, gold marks on the goal, fire
/// on the roofs. Enter leaves a won fight or tries a lost one again; holding Backspace leaves.
partial class BattleScreen
{
    SetPiece? setPiece;
    Action? setPieceDone, setPieceAgain;
    Face? kinFace;
    int heardBeat, firesLit;
    float setPieceOver;
    public bool InSetPiece => setPiece != null;
    public SetPiece? Piece => setPiece;

    public void BeginSetPiece(Campaign c, string id, Action done)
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
        replaySaved = true;
        speed = 1;
        SetCommand(false);
        yaw = MathF.Atan2(setPiece.Toward.Y, setPiece.Toward.X); pitch = 0.2f; blend = 1; dropIn = 0;
    }

    /// After the battle's own frame: the beats, the fires, leaving, and the end.
    void SetPieceFrame(float dt)
    {
        if (setPiece is not { } f) return;
        if (!Overlay) f.Update();
        if (f.At != heardBeat) { heardBeat = f.At; if (f.At < f.Def.Beats.Count) host.Audio?.Play(Cue.Horn, f.At == 0 ? 0.4f : 0.8f); }
        if (f.News.Count > 0) hud.Proclaim(f.News.Dequeue(), "", great: false, bad: true);
        while (firesLit < f.Fires.Count) { HouseFire(f.Fires[firesLit++]); host.Audio?.Play(Cue.Flame, 0.9f); }
        leaveHeld = !Overlay && kb.IsKeyDown(Keys.Back) ? leaveHeld + dt : 0;
        if (leaveHeld >= LeaveHold) { LeaveSetPiece(); return; }
        if (!f.Over) return;
        if (setPieceOver == 0) { host.Audio?.Play(f.Won ? Cue.Cheer : Cue.Horn, 0.9f); if (f.Won) host.Audio?.PlayStinger("sting_rank"); }
        setPieceOver += dt;
        if (setPieceOver > 1.5f && Pressed(Keys.Enter)) { if (f.Won) LeaveSetPiece(); else setPieceAgain?.Invoke(); }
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
        setPiece = null; setPieceDone = setPieceAgain = null;
        menuOpen = helpOpen = hudHidden = hud.Quiet = false;
        done?.Invoke();
    }

    void DrawSetPiece(Ui ui)
    {
        if (setPiece is not { } f) return;
        if (f.Over)
        {
            float a = Ease.InOut(setPieceOver / 0.5f);
            int bar = (int)(ui.H * FilmBars * a), cy = ui.H / 2 - ui.U(48);
            ui.Rect(new Rectangle(0, 0, ui.W, bar), Color.Black); ui.Rect(new Rectangle(0, ui.H - bar, ui.W, bar), Color.Black);
            ui.HGrad(new Rectangle(ui.W / 4, cy - ui.U(16), ui.W / 4, ui.U(112)), Color.Black * 0, Color.Black * (0.65f * a), 4);
            ui.HGrad(new Rectangle(ui.W / 2, cy - ui.U(16), ui.W / 4, ui.U(112)), Color.Black * (0.65f * a), Color.Black * 0, 4);
            ui.TextC(f.Won ? f.Def.Won : "YOU FELL", ui.W / 2f, cy, (f.Won ? Kit.Gilt : Style.Bad) * a, 4);
            if (f.Won)
            {
                ui.TextC("BARN BURNED", ui.W / 2f, cy + ui.U(40), Kit.Parchment * a, 1);
                ui.TextC(f.Flags.Contains("grain") ? $"GRAIN SAVED. {f.Fill("{name}")} WOUNDED" : $"GRAIN LOST. {f.Fill("{name}")} SAFE", ui.W / 2f, cy + ui.U(52), Kit.Parchment * a, 1);
                ui.TextC(f.Fallen == 0 ? "NO NEIGHBOURS LOST" : $"{f.Fallen} NEIGHBOUR{(f.Fallen > 1 ? "S" : "")} LOST", ui.W / 2f, cy + ui.U(64), Kit.Parchment * a, 1);
            }
            if (setPieceOver > 1.5f) ui.TextC(f.Won ? "[ENTER] GO ON" : "[ENTER] TRY AGAIN", ui.W / 2f, cy + ui.U(84), Style.Dim, 1);
            return;
        }
        var (got, of) = f.Progress;
        var card = Coach.Draw(ui, ui.W / 2, ui.U(command ? 72 : 52), new Coach.Lesson(f.Beat.Line, f.Fill(f.Beat.Task), f.At, f.Def.Beats.Count, got, of), kinFace, f.Fill("{name}"));
        DrawTip(ui, f, card.Bottom + ui.U(14));
        foreach (var (at, label) in f.Marks)
        {
            Pointer(ui, at, 0.4f);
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

    /// What to do now, keys and all: the fight at hand first, then the beat's own advice; and how long the breather lasts.
    void DrawTip(Ui ui, SetPiece f, int y)
    {
        var p = battle.Player;
        var foes = battle.Units.Where(u => u.Team == 1 && u.Active && !u.Routing).Select(u => u.Pos).ToList();
        bool close = foes.Any(x => Vector2.Distance(x, p.Pos) < 5);
        bool idle = f.Waiting <= 0 && battle.Commanded.Any(s => s.Alive > 1 && s.Order != Order.Charge && foes.Any(x => Vector2.Distance(x, s.Centroid()) < 18));
        string tip = close ? "HOLD {block} TO BLOCK. {attack} TO STRIKE" : idle ? "SEND YOUR PEOPLE IN: {all} THEN {charge}" : f.Beat.Tip;
        foreach (var (word, act) in new[] { ("{block}", Act.Block), ("{attack}", Act.Attack), ("{all}", Act.SelectAll), ("{charge}", Act.Charge), ("{hold}", Act.HoldPosition) })
            tip = tip.Replace(word, $"[{ctl.First(act)}]");
        tip = tip.Replace("{move}", $"[{ctl.First(Act.Forward)}][{ctl.First(Act.Left)}][{ctl.First(Act.Back)}][{ctl.First(Act.Right)}]");
        if (tip != "") Strip(tip, y, Color.White);
        if (f.Waiting > 0 && !close) Strip($"THEY CHARGE IN {MathF.Ceiling(f.Waiting):0}", y + ui.U(24), Kit.Gilt);

        void Strip(string text, int at, Color c)
        {
            // Width as `Coach.Task` draws it: a key's cap is wider than its word.
            int w = 0;
            foreach (var (part, i) in text.Split('[', ']').Select((s, i) => (s, i))) w += i % 2 == 0 ? ui.TW(part, 1) : ui.TW(part, 1) + ui.U(13);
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
