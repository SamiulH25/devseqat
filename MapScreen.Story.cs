using Microsoft.Xna.Framework;

namespace Ironfield;

/// The storyline on screen (docs/STORY.md): the STORY page of the quests screen (the acts, what is done, the step you are
/// on) and the card in the map's corner.
sealed partial class MapScreen
{
    void StoryPage(Rectangle b)
    {
        var story = Campaign.Story;
        var now = C.CurrentStep;
        int act = now == null ? story.Acts.Count : story.Acts.FindIndex(a => a.Id == now.Act);
        // The acts across the top: done, here, to come.
        int gap = ui.U(8), aw = (b.Width - gap * (story.Acts.Count - 1)) / Math.Max(1, story.Acts.Count);
        for (int i = 0; i < story.Acts.Count; i++)
        {
            var a = new Rectangle(b.X + i * (aw + gap), b.Y, aw, ui.U(28));
            ui.Rect(a, i == act ? Kit.Gilt * 0.14f : Color.White * 0.04f);
            ui.Frame(a, i == act ? Kit.Gilt : i < act ? Style.Ok : Color.White * 0.10f, ui.U(1));
            ui.TextC($"{i + 1}. {story.Acts[i].Title}{(i < act ? "  -  DONE" : "")}", a.Center.X, a.Y + ui.U(10), i <= act ? Style.Text : Style.Dim, 1);
        }
        int y = b.Y + ui.U(48);
        // The step's painting is the page's subject, on the right.
        int pw = b.Width - ui.U(376), ph = Math.Min(pw * EventArt.H / EventArt.W, b.Bottom - y);
        pw = ph * EventArt.W / EventArt.H;
        var pic = new Rectangle(b.Right - pw, y, pw, ph);
        ui.Clip(pic, () => EventScene(pic, now?.Scene ?? ""));
        ui.Frame(pic, Kit.GiltDark, ui.U(1));
        if (now == null) ui.Text("THE STORY IS TOLD", b.X, y, Kit.Gilt, 2);
        else
        {
            ui.Text(now.Title.ToUpperInvariant(), b.X, y, Kit.Gilt, 2);
            int ty = y + ui.U(28);
            foreach (var line in ui.Wrap(now.Task.ToUpperInvariant(), ui.U(360)).Take(3)) { ui.Text(line, b.X, ty, Style.Text, 1); ty += ui.U(14); }
            if (C.StoryPlace() is { } place && ui.Button(new Rectangle(b.X, ty + ui.U(8), ui.U(130), ui.U(24)), "SHOW ME")) { focus = place.Pos; follow = false; panel = PanelKind.None; }
        }
        y += ui.U(120);
        // What is behind you, newest first.
        foreach (var id in C.S.StoryDone.AsEnumerable().Reverse().Take(6))
        {
            if (Campaign.StepOf(id) is not { } done || y + ui.U(16) > b.Bottom) continue;
            ui.Text($"DONE   {done.Title.ToUpperInvariant()}", b.X, y, Style.Dim, 1);
            y += ui.U(16);
        }
    }

    /// The step you are on, in the map's corner above the quest card. Returns the card's top.
    int StoryCard(int bottom)
    {
        if (C.CurrentStep is not { } step || C.TutorialActive) return bottom;
        int w = ui.U(270), h = ui.U(38), y = bottom - h;
        var r = new Rectangle(ui.U(10), y, w, h);
        ui.Panel(r, Kit.Gilt);
        ui.Block(r);
        ui.Text("STORY", r.X + ui.U(8), y + ui.U(6), Style.Accent, 1);
        ui.TextFit(step.Task.ToUpperInvariant(), r.X + ui.U(8), y + ui.U(21), w - ui.U(16), Style.Text, 1);
        if (ui.Clicked(r)) { questTab = 3; OpenScreen(PanelKind.Quests); }
        return y - ui.U(6);
    }
}
