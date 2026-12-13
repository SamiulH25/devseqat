using Microsoft.Xna.Framework;

namespace Ironfield;

/// MapScreen: the first march's steps (Campaign/Tutorial.cs) as Alden's card on the map, a one-line reminder over an open panel,
/// and the buildings a step is about lit on the street.
partial class MapScreen
{
    const float StepTick = 2.2f;
    Coach.Lesson tutDone;
    float tutDoneAt = -99;

    /// Move the steps on; the one just finished is kept a moment to show its tick.
    bool TutorialFrame()
    {
        C.StoryTick();
        if (!C.TutorialActive) return false;
        int was = C.S.TutorialStep;
        var lesson = TutorialLesson();
        C.UpdateTutorial();
        if (C.S.TutorialStep != was)
        {
            tutDone = lesson with { Done = true };
            tutDoneAt = Ui.Now;
            AudioEngine.Current?.Play(Cue.AnvilRing, 0.5f);
        }
        return C.TutorialActive;
    }

    Coach.Lesson TutorialLesson()
    {
        var (step, _, line, task, reward, _, _) = C.TutorialPrompt();
        return new Coach.Lesson(line, TutorialTask(step, task), step, Campaign.TutorialSteps, Reward: reward);
    }

    /// What to press right here: the same step reads differently on the map, in the street and in a building.
    string TutorialTask(int step, string task)
    {
        bool street = panel == PanelKind.Settlement && tab == "";
        string place = string.Join(" OR ", at == null ? Array.Empty<string>() : LitPlaces(at).Select(p => $"[{p}]"));
        return step switch
        {
            1 when street && place != "" => $"OPEN {place}, OR BUY FOOD BELOW",
            1 when panel == PanelKind.None => "CLICK THE TOWN TO GO IN",
            2 when panel == PanelKind.Settlement => "[ESC] LEAVE, THEN CLICK THE RED-CAPS",
            2 when panel == PanelKind.Encounter => "[ATTACK] TO FIGHT IT YOURSELF",
            3 when panel == PanelKind.None => $"[{ctl.First(Act.PartyScreen)}] OPEN YOUR PARTY",
            3 when panel == PanelKind.Settlement => $"[ESC] LEAVE, THEN [{ctl.First(Act.PartyScreen)}] PARTY",
            3 when panel == PanelKind.Party => "CLICK A COMPANY WITH A GOLD BAR, THEN [PROMOTE]",
            3 when panel == PanelKind.Upgrade => "CHOOSE WHAT THEY BECOME AND PROMOTE",
            4 when street && place != "" => $"OPEN {place} AND TAKE A JOB",
            4 when panel == PanelKind.None => "CLICK A TOWN TO GO IN",
            _ => task,
        };
    }

    /// The buildings of a place the step now asked is about.
    string[] LitPlaces(Settlement s) => !C.TutorialActive ? Array.Empty<string>() : (C.S.TutorialStep, s.Kind) switch
    {
        (1, SettlementKind.Village) => new[] { "GREEN" },
        (1, SettlementKind.Castle) => new[] { "YARD" },
        (1, _) => new[] { "BARRACKS" },
        (4, SettlementKind.Village) => new[] { "ELDERS" },
        (4, SettlementKind.Castle) => new[] { "KEEP" },
        (4, _) => new[] { "TAVERN" },
        _ => Array.Empty<string>(),
    };

    /// A lit building's sign: a breathing gold frame and an arrow bobbing over it.
    void LitSign(Rectangle plate)
    {
        float k = Ui.Instant ? 1 : 0.5f + 0.5f * MathF.Sin(Ui.Now * 5);
        int o = ui.U(2 + 2 * k);
        ui.Frame(new Rectangle(plate.X - o, plate.Y - o, plate.Width + 2 * o, plate.Height + 2 * o), Kit.Gilt * (0.6f + 0.4f * k), ui.U(2));
        int top = plate.Y - ui.U(22) + (int)(k * ui.U(4));
        for (int i = 0; i < 6; i++) ui.Rect(new Rectangle(plate.Center.X - ui.U(7 - i), top + i * ui.U(2), ui.U(14 - 2 * i), ui.U(2)), Kit.Gilt);
    }

    /// The card under the clock while the map has the screen.
    void TutorialCard()
    {
        bool active = TutorialFrame();
        bool ticked = Ui.Now - tutDoneAt < StepTick;
        if (!active && !ticked) return;
        var r = Coach.Draw(ui, ui.W / 2, ui.U(74), ticked ? tutDone : TutorialLesson());
        ui.Block(r);
        if (ticked) return;
        int bw = ui.U(96), y = r.Bottom + ui.U(4);
        if (ui.Button(new Rectangle(r.Right - bw, y, bw, ui.U(18)), "SKIP LESSONS")) C.SkipTutorial();
        else if (C.S.TutorialStep == Campaign.TutorialSteps - 1 && ui.Button(new Rectangle(r.Right - 2 * bw - ui.U(4), y, bw, ui.U(18)), "I'LL MANAGE", true)) C.CompleteTutorial();
    }

    /// One line at the top over an open panel: the thing to do here, or the tick of what was just done.
    void TutorialStrip()
    {
        bool active = TutorialFrame();
        bool ticked = Ui.Now - tutDoneAt < StepTick;
        if (!active && !ticked) return;
        var l = ticked ? tutDone : TutorialLesson();
        string msg = ticked ? "DONE. " + l.Reward : l.Task;
        int w = ui.TW(msg.Replace("[", "").Replace("]", ""), 1) + ui.U(20) + msg.Count(c => c == '[') * ui.U(13) + ui.U(14), h = ui.U(24);
        var edge = ticked ? Style.Ok : Kit.Gilt;
        float pulse = Ui.Instant ? 0.85f : 0.65f + 0.35f * MathF.Sin(Ui.Now * 4.2f);
        var r = new Rectangle((ui.W - w) / 2, ui.U(5), w, h);
        ui.Rect(r, Kit.IronDark);
        ui.Frame(r, edge * pulse, ui.U(1));
        ui.Rect(new Rectangle(r.X, r.Y, ui.U(3), h), edge);
        Coach.Task(ui, msg, r.X + ui.U(14), r.Y + ui.U(8), ticked ? Style.Ok : Color.White);
    }
}
