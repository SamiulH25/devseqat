using Microsoft.Xna.Framework;

namespace Ironfield;

/// One-time tips for new players (A5). Each key is shown once, ever (Settings.TipsSeen); "Show tips again" in the settings resets them.
static class Tips
{
    static readonly List<(string Key, string Text, float At, bool Battle)> queue = new();

    /// Which screen is showing: a tip raised on the map waits for the map, one raised in battle waits for a battle
    /// (the welcome tip must not cover a battle). Set by `ScreenHost` each frame.
    public static bool InBattle;

    /// Alden is teaching (a first fight, the map's first steps): the tips on the same things keep quiet, and are not shown later.
    public static bool Taught;
    static readonly HashSet<string> Basics = new() { "welcome", "settlement", "encounter", "upgrade", "results", "deploy", "field", "listen", "fieldcmd", "command", "cinematic", "river", "wood", "height" };

    public static void Show(string key, string text)
    {
        if (Taught) { if (Basics.Contains(key) && !Settings.Current.TipsSeen.Contains(key)) Settings.Current.FirstTime(key); return; }
        if (Settings.Current.TipsSeen.Contains(key) || queue.Any(q => q.Key == key)) return;
        queue.Add((key, text, Ui.Now, InBattle));
    }

    /// The battle is in command view: a tip about fighting waits for the field view, and one about commanding for this one.
    public static bool InCommand;
    static readonly HashSet<string> FieldOnly = new() { "field", "listen", "fieldcmd" }, CommandOnly = new() { "command" };
    /// The step each stepped tip is on: its own, so a tip left half read in one view does not move another's.
    static readonly Dictionary<string, int> pages = new();
    static int PageOf(int i) => pages.GetValueOrDefault(queue[i].Key);

    /// The tip now showing on this screen, if any.
    static int Current => queue.FindIndex(q => q.Battle == InBattle && !(InBattle && (InCommand ? FieldOnly : CommandOnly).Contains(q.Key)));

    /// When the tip now showing was raised (interface time), or +inf with none.
    public static float Since => Current is int i and >= 0 ? queue[i].At : float.PositiveInfinity;

    public static bool Active => Current >= 0;

    /// The player did what the step shown asks for: move on without a click.
    public static void Did(string key, int step)
    {
        if (Current is int i and >= 0 && queue[i].Key == key && PageOf(i) == step) Dismiss();
    }

    /// What the tip was about is over (the battle began): it goes, seen.
    public static void Drop(string key)
    {
        int i = queue.FindIndex(q => q.Key == key);
        if (i < 0) return;
        pages.Remove(key);
        Settings.Current.FirstTime(key);
        queue.RemoveAt(i);
    }

    public static void Dismiss()
    {
        int i = Current;
        if (i < 0) return;
        if (queue[i].Battle && (pages[queue[i].Key] = PageOf(i) + 1) < queue[i].Text.Split('\n').Length) return; // a battle tip is read a step at a time
        pages.Remove(queue[i].Key);
        Settings.Current.FirstTime(queue[i].Key);
        queue.RemoveAt(i);
    }

    /// The current tip as a wide, low strip in the middle, its bottom `bottom` above the screen's (above the battle dock or
    /// the map's company cards), so it covers neither the sides of the view nor its buttons.
    public static void Draw(Ui ui, int bottom)
    {
        if (!Active) return;
        int w = Math.Min(ui.U(640), ui.W - ui.U(32));
        var lines = Lines(ui, w - ui.U(150));
        int h = Math.Max(ui.U(46), lines.Count * ui.U(13) + ui.U(16));
        var r = new Rectangle((ui.W - w) / 2, ui.H - bottom - h, w, h);
        ui.Rect(r, Kit.IronDark); // solid: nothing on the field shows through the words
        ui.Panel(r, Style.Accent);
        for (int i = 0; i < lines.Count; i++) ui.Text(lines[i], r.X + ui.U(12), r.Y + ui.U(9) + i * ui.U(13), Style.Text, 1);
        if (ui.Button(new Rectangle(r.Right - ui.U(124), r.Center.Y - ui.U(11), ui.U(112), ui.U(22)), "GOT IT", true, "ENTER")) Dismiss();
    }

    /// The tip's text re-wrapped to the card: the line breaks in the text were written for a wide box, so they become spaces.
    static List<string> Lines(Ui ui, int w) => ui.Wrap(queue[Current].Text.ToUpperInvariant().Replace('\n', ' '), w);

    static int Height(Ui ui, List<string> lines) => lines.Count * ui.U(13) + ui.U(46);

    /// The battle's tip, at the top and out of the way of the men: one step at a time.
    public static void DrawStep(Ui ui, int top, int left = 0)
    {
        if (!Active) return;
        var steps = queue[Current].Text.Split('\n');
        int w = ui.U(420), at = Math.Min(PageOf(Current), steps.Length - 1);
        var lines = ui.Wrap(steps[at].ToUpperInvariant(), w - ui.U(24));
        Card(ui, new Rectangle(Math.Max(left, (ui.W - w) / 2), top, w, Height(ui, lines)), lines, at + 1 < steps.Length ? $"NEXT {at + 1}/{steps.Length}" : "GOT IT");
    }

    /// Draw the current tip with its top at `top` (over an open panel: at the top of the screen, clear of its buttons).
    public static void DrawAt(Ui ui, int top)
    {
        if (!Active) return;
        int w = ui.U(420);
        var lines = Lines(ui, w - ui.U(24));
        Card(ui, new Rectangle((ui.W - w) / 2, top, w, Height(ui, lines)), lines);
    }

    static void Card(Ui ui, Rectangle r, List<string> lines, string button = "GOT IT")
    {
        ui.Rect(r, Kit.IronDark); // solid: nothing on the field shows through the words
        ui.Panel(r, Style.Accent);
        ui.Text("TIP", r.X + ui.U(12), r.Y + ui.U(8), Style.Accent, 1);
        for (int i = 0; i < lines.Count; i++) ui.Text(lines[i], r.X + ui.U(12), r.Y + ui.U(23) + i * ui.U(13), Style.Text, 1);
        if (ui.Button(new Rectangle(r.Right - ui.U(150), r.Bottom - ui.U(22), ui.U(140), ui.U(16)), button, true, "ENTER")) Dismiss();
    }
}
