using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Ironfield;

/// BattleScreen: a new player's first fight (docs/pre-demo/FIRST_HOUR.md). It opens with a short film over the field, then gives the
/// lessons of `FirstFight` one at a time: Alden's card, a gold ring or an arrow on what it is about, a tick when it is done.
/// Holding Backspace for a second leaves it.
partial class BattleScreen
{
    FirstFight? firstFight;
    Action<bool>? firstFightDone;
    FirstFight.Step heardStep;
    bool heardDone, lessonView;
    float leaveHeld, wonFor;
    const float LeaveHold = 1f, WonBeat = 4.2f;
    public bool InFirstFight => firstFight != null;
    public bool Teaching => battleTutStep >= 0;

    /// `done` gets whether the fight was won (false: skipped).
    public void BeginFirstFight(Campaign c, Action<bool> done)
    {
        var (s, warband) = c.PrepareFirstFight();
        campaignBattle = null; memory = null; battleTutStep = -1; lastQuickConfig = null; filmPlace = Place.None;
        battle = new Battle(s.Seed, s.Player, s.Enemy, s.Options);
        firstFight = new FirstFight(battle, Campaign.FirstFightFoe, warband);
        firstFightDone = done;
        heardStep = FirstFight.Step.Walk; heardDone = false; leaveHeld = wonFor = 0;
        groups.Clear();
        SetWorld();
        replaySaved = true; // a lesson is not kept as the last battle
        speed = 2;
        yaw = MathHelper.PiOver2; pitch = 0.2f;
        var at = FirstFight.Start;
        string place = c.Map.ProvinceAt(c.Player.Pos).Name.ToUpperInvariant();
        Film(new List<FilmShot>
        {
            new(4.6f, () => Aim(new Vector2(0, -10), 2.4f, 0.30f, 95, 40), "RED-CAP BANDITS BURNED A MILL HERE LAST NIGHT. WE'RE PAID TO DRIVE THEM OFF.", Turn: -0.10f, Push: -0.10f, Speaker: "SERGEANT ALDEN", Card: place, Under: "EARLY MORNING"),
            new(4.4f, () => Aim(new Vector2(0, -60), -1.0f, 0.10f, 24, 34), "THE MEN ARE READY, CAPTAIN. THIS IS THEIR FIRST FIGHT UNDER YOU.", Turn: 0.10f, Push: -0.05f, Speaker: "SERGEANT ALDEN"),
            new(4.2f, () => Aim(at, -1.9f, 0.08f, 11, 34), "I'LL STAY BESIDE YOU AND TELL YOU WHAT TO DO.", Turn: 0.12f, Push: -0.06f, Speaker: "SERGEANT ALDEN"),
        }, () =>
        {
            SetCommand(false);
            yaw = MathHelper.PiOver2; pitch = 0.2f; blend = 1; dropIn = 0;
        });
    }

    /// After the battle's own frame: the lessons, the sounds of them, leaving, and the end.
    void FirstFightFrame(float dt)
    {
        var f = firstFight;
        if (f == null) return;
        if (f.At != heardStep) { heardStep = f.At; heardDone = false; if (f.At == FirstFight.Step.Charge) host.Audio?.Play(Cue.Horn, 0.8f); }
        if (command != lessonView) // stepping back, the field and the ring are both in sight
        {
            lessonView = command;
            if (command) { camYaw = MathHelper.PiOver2; camPitch = 0.85f; zoom = 95; var us = battle.Centroid(0); camFocus = f.Mark is Vector2 m ? (us + m) / 2 : f.Foe != null && f.At >= FirstFight.Step.Charge ? (us + f.Foe.Centroid()) / 2 : us; }
        }
        if (f.DoneAt >= 0 && !heardDone) { heardDone = true; host.Audio?.Play(Cue.AnvilRing, 0.6f); }
        // A lesson of the fight view is not met from the command view: the card says which view it wants.
        leaveHeld = !Overlay && kb.IsKeyDown(Keys.Back) ? leaveHeld + dt : 0;
        if (leaveHeld >= LeaveHold) { LeaveFirstFight(false); return; }
        if (battle.Winner == 1) { LeaveFirstFight(false); return; } // it should not happen: Alden pulls you up
        if (f.At == FirstFight.Step.Done || battle.Winner >= 0)
        {
            if (wonFor == 0) { host.Audio?.Play(Cue.Cheer, 0.9f); host.Audio?.PlayStinger("sting_rank"); }
            wonFor += dt;
            if (wonFor >= WonBeat || wonFor > 1.2f && Pressed(Keys.Enter)) LeaveFirstFight(true);
        }
    }

    void LeaveFirstFight(bool won)
    {
        var done = firstFightDone;
        firstFight = null; firstFightDone = null;
        menuOpen = helpOpen = false;
        hudHidden = false;
        done?.Invoke(won);
    }

    (string Line, string Task) LessonText(FirstFight f)
    {
        string K(Act a) => $"[{ctl.First(a)}]";
        bool far = f.At == FirstFight.Step.Win && f.Foe is { } foe && Vector2.Distance(foe.Centroid(), battle.Player.Pos) > 25;
        return f.At switch
        {
            FirstFight.Step.Walk => ("ONE OF THEIR SCOUTS IS HIDING AHEAD OF US. WALK OUT TO THE GOLD RING AND HE'LL SHOW HIMSELF.",
                $"{K(Act.Forward)}{K(Act.Left)}{K(Act.Back)}{K(Act.Right)} WALK TO THE RING"),
            FirstFight.Step.Strike => ("THERE HE IS. MOVE THE MOUSE LEFT, RIGHT OR UP TO CHOOSE YOUR SWING, THEN CLICK. HOLD THE CLICK FOR A HARDER BLOW.",
                $"{K(Act.Attack)} CUT THE SCOUT DOWN"),
            FirstFight.Step.Block => ("A SECOND SCOUT. DON'T ATTACK HIM YET. FACE HIM, HOLD YOUR GUARD UP, AND LET HIM HIT IT TWICE.",
                $"HOLD {K(Act.Block)} AND STOP HIS BLOWS"),
            FirstFight.Step.Follow => ("WELL BLOCKED. NOW YOUR MEN. THEY'RE WAITING BEHIND YOU, SO ORDER THEM ALL TO FOLLOW YOU.",
                $"{K(Act.SelectAll)} PICK EVERYONE   {K(Act.Follow)} FOLLOW ME"),
            FirstFight.Step.Hold => ("YOU CAN ALSO SEND THEM TO A SPOT. LOOK AT THE GOLD RING WHILE YOU HOLD THE KEY, THEN LET GO. THEY'LL FORM UP THERE.",
                $"HOLD {K(Act.HoldPosition)}, LOOK AT THE RING, LET GO"),
            FirstFight.Step.Command when !command => ("THERE'S ANOTHER WAY TO GIVE ORDERS. OPEN THE COMMAND VIEW TO SEE THE WHOLE FIELD FROM ABOVE.",
                $"{K(Act.CommandView)} COMMAND VIEW"),
            FirstFight.Step.Command => ("THIS IS THE COMMAND VIEW. CLICK ONE OF YOUR COMPANIES, THEN RIGHT-CLICK THE GOLD RING TO SEND IT THERE.",
                "[LMB] A COMPANY   [RMB] THE RING"),
            FirstFight.Step.Charge => ("HERE COME THE REST OF THE RED-CAPS. SEND EVERYONE AT THEM.",
                $"{K(Act.SelectAll)} EVERYONE   {K(Act.Charge)} ENGAGE"),
            FirstFight.Step.Win when battle.Winner < 0 && far && command => ("YOU CAN FIGHT BESIDE YOUR MEN TOO. LEAVE THE COMMAND VIEW AND JOIN THEM.", $"{K(Act.CommandView)} BACK TO YOUR OWN EYES"),
            FirstFight.Step.Win when battle.Winner < 0 => ("KILL ENOUGH OF THEM AND THE REST WILL RUN. KEEP YOUR GUARD UP.", "BREAK THE RED-CAPS"),
            _ => ("THEY'RE RUNNING. WELL FOUGHT, CAPTAIN.", "THE FIELD IS YOURS"),
        };
    }

    /// The lesson's card, the arrow on what it is about, and how to leave.
    void DrawFirstFight(Ui ui)
    {
        if (firstFight is not { } f || film != null) return;
        bool over = f.At == FirstFight.Step.Done || battle.Winner >= 0;
        if (over)
        {
            float a = Ease.InOut(wonFor / 0.5f);
            int bar = (int)(ui.H * FilmBars * a), cy = ui.H / 2 - ui.U(40);
            ui.Rect(new Rectangle(0, 0, ui.W, bar), Color.Black); ui.Rect(new Rectangle(0, ui.H - bar, ui.W, bar), Color.Black);
            ui.HGrad(new Rectangle(ui.W / 4, cy - ui.U(14), ui.W / 4, ui.U(72)), Color.Black * 0, Color.Black * (0.6f * a), 4);
            ui.HGrad(new Rectangle(ui.W / 2, cy - ui.U(14), ui.W / 4, ui.U(72)), Color.Black * (0.6f * a), Color.Black * 0, 4);
            ui.TextC("FIRST BLOOD", ui.W / 2f, cy, Kit.Gilt * a, 4);
            ui.TextC($"+{Campaign.FirstFightGold} CROWNS   +{Campaign.FirstFightRenown} RENOWN", ui.W / 2f, cy + ui.U(40), Kit.Parchment * Ease.InOut((wonFor - 0.5f) / 0.5f), 1);
            return;
        }
        var (line, task) = LessonText(f);
        if (battle.Time - f.RaisedAt < 3.5f) line = "YOU WENT DOWN, BUT I'VE GOT YOU. KEEP YOUR GUARD UP AND TRY AGAIN.";
        var (got, of) = f.Progress;
        Coach.Draw(ui, ui.W / 2, ui.U(command ? 72 : 52), new Coach.Lesson(line, task, (int)f.At, FirstFight.Lessons, got, of, f.DoneAt >= 0));
        if (f.Mark is Vector2 m) Pointer(ui, m, 0.4f);
        else if (f.DoneAt < 0 && f.Foe is { Alive: > 0 } foe && f.At != FirstFight.Step.Win) Pointer(ui, foe.Centroid(), 2.3f);
        string leave = "HOLD [BACKSPACE] TO SKIP THE LESSON";
        int ly = command ? ui.H - ui.U(14) : ui.H - ui.U(16), lw = ui.TW(leave, 1);
        int lx = (ui.W - lw) / 2;
        if (!command) Coach.Task(ui, leave, lx, ly, Style.Dim);
        if (leaveHeld > 0) ui.Rect(new Rectangle((ui.W - ui.U(160)) / 2, ui.H - ui.U(26), (int)(ui.U(160) * leaveHeld / LeaveHold), ui.U(4)), Kit.Gilt);
    }

    /// A bobbing gold arrow over a place on the ground, with its distance; at the screen's edge when the place is out of view.
    void Pointer(Ui ui, Vector2 at, float height)
    {
        var p = GraphicsDevice.Viewport.Project(G(at, height), proj, view, Matrix.Identity);
        bool behind = p.Z is <= 0 or >= 1;
        float pad = ui.U(40), x = behind ? ui.W - p.X : p.X, y = p.Y;
        bool outside = behind || x < pad || x > ui.W - pad || y < pad || y > ui.H - pad;
        int bob = Ui.Instant ? 0 : (int)(MathF.Sin(Ui.Now * 5) * ui.U(4));
        if (outside)
        {
            bool right = x > ui.W / 2f;
            int ex = right ? ui.W - ui.U(30) : ui.U(30), ey = ui.H / 2;
            for (int i = 0; i < 8; i++) ui.Rect(new Rectangle(ex + (right ? i : -i) * ui.U(2) + (right ? bob : -bob), ey - ui.U(16 - 2 * i), ui.U(2), ui.U(32 - 4 * i)), Kit.Gilt);
            return;
        }
        int top = (int)y - ui.U(30) + bob;
        for (int i = 0; i < 7; i++)
        {
            ui.Rect(new Rectangle((int)x - ui.U(8 - i), top + i * ui.U(2), ui.U(16 - 2 * i), ui.U(2) + 1), Color.Black * 0.6f);
            ui.Rect(new Rectangle((int)x - ui.U(7 - i), top + i * ui.U(2), ui.U(14 - 2 * i), ui.U(2)), Kit.Gilt);
        }
        float d = Vector2.Distance(at, battle.Player.Pos);
        if (!command && d > 6) { ui.TextC($"{d:0} M", x + 1, top - ui.U(11) + 1, Color.Black * 0.8f, 1); ui.TextC($"{d:0} M", x, top - ui.U(11), Kit.Gilt, 1); }
    }

    /// The gold ring on the ground, breathing, and a ripple going out from it.
    void LessonMarks()
    {
        if (firstFight is not { } f || film != null || f.Mark is not Vector2 m) return;
        float k = Ui.Instant ? 0.5f : 0.5f + 0.5f * MathF.Sin(Ui.Now * 3.2f), rip = Ui.Instant ? 0.4f : Ui.Now * 0.6f % 1, r = f.MarkRadius * 0.75f;
        Ring(m, r, Gold * (0.75f + 0.25f * k), 32, 3.2f);
        Ring(m, r * 0.82f, Gold * 0.4f, 32, 1.2f);
        Ring(m, r * (1 + 0.5f * rip), Gold * (0.6f * (1 - rip)), 32, 1.6f);
        if (f.At == FirstFight.Step.Walk)
            for (int i = 0; i < 5; i++) Ring(m, r * 0.5f * (1 - i * 0.1f), Gold * (0.28f - 0.05f * i), 16, 1);
    }
}

/// The staged player of a first fight (`IRONFIELD_OPENING_ONLY`): does what each lesson asks, so every card can be seen.
partial class BattleScreen
{
    public FirstFight? Lesson => firstFight;

    public void PlayLesson()
    {
        if (firstFight is not { } f) return;
        var b = battle;
        SetCommandIf(f.At is FirstFight.Step.Command or FirstFight.Step.Charge);
        switch (f.At)
        {
            case FirstFight.Step.Walk when f.Mark is Vector2 m: b.Player.Pos += Vector2.Normalize(m - b.Player.Pos) * 0.06f; break;
            case FirstFight.Step.Strike when f.Foe != null: foreach (var u in f.Foe.Units) u.Fled = true; break;
            case FirstFight.Step.Block: b.Blocks = 99; break;
            case FirstFight.Step.Follow: foreach (var s in b.Commanded) s.Order = Order.Follow; break;
            case FirstFight.Step.Hold or FirstFight.Step.Command when f.Mark is Vector2 m: foreach (var s in b.Commanded.Take(1)) { s.Order = Order.Hold; s.Anchor = m; } break;
            case FirstFight.Step.Charge or FirstFight.Step.Win: foreach (var s in b.Commanded) s.Order = Order.Charge; break;
        }
    }

    public void StandForLesson() { if (firstFight is { } f) SetCommandIf(f.At is FirstFight.Step.Command or FirstFight.Step.Charge); }

    void SetCommandIf(bool on) { if (command != on) SetCommand(on); }
}
