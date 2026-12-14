using Microsoft.Xna.Framework;

namespace Ironfield;

/// Sergeant Alden's card: the one look every lesson has, in the first fight and on the map. His face, what he says, the one
/// thing to do now with the keys drawn as caps, how far along it is, and a green tick when it is done. Drawing only.
static class Coach
{
    static Face? face;
    /// The sergeant's face (always the same man).
    static Face Alden => face ??= PortraitPainter.OfMan(4411, Troops.Get("men_at_arms"), 2, 46, false, 3, 0);

    /// One lesson: `line` is his voice, `task` the thing to do. A part of the task in [brackets] is drawn as a key cap.
    public readonly record struct Lesson(string Line, string Task, int Index, int Count, int Got = 0, int Of = 1, bool Done = false, string Reward = "");

    static string shownKey = "";
    static float shownAt, doneAt = -1;

    /// Draw the card with its top middle at (cx, top); returns where it stands. It drops in when the lesson changes.
    public static Rectangle Draw(Ui ui, int cx, int top, Lesson l, Face? speaker = null, string name = "SERGEANT ALDEN")
    {
        string key = $"{l.Index}/{l.Count}/{l.Line}";
        if (key != shownKey) { shownKey = key; shownAt = Ui.Now; doneAt = -1; }
        if (l.Done && doneAt < 0) doneAt = Ui.Now; else if (!l.Done) doneAt = -1;
        float age = Ui.Instant ? 9 : Ui.Now - shownAt, drop = Ease.OutBack(age / 0.45f);
        int w = Math.Min(ui.W - ui.U(24), ui.U(500)), fs = ui.U(58), pad = ui.U(10);
        int tx = pad + fs + ui.U(12), tw = w - tx - pad;
        // He speaks at a talking pace; the room for all he says is kept from the start.
        var lines = ui.Wrap(l.Line, tw);
        int h = Math.Max(fs + pad * 2, pad + ui.U(16) + lines.Count * ui.U(11) + ui.U(34));
        var r = new Rectangle(cx - w / 2, top - (int)((1 - drop) * ui.U(60)), w, h);
        ui.Rect(new Rectangle(r.X + ui.U(3), r.Y + ui.U(4), r.Width, r.Height), Color.Black * 0.4f);
        ui.Rect(r, Kit.IronDark);
        var edge = l.Done ? Style.Ok : Kit.Gilt;
        ui.PlateBody(r, edge, 2, 1);
        var fb = new Rectangle(r.X + pad, r.Y + pad, fs, fs);
        ui.Rect(new Rectangle(fb.X - ui.U(2), fb.Y - ui.U(2), fs + ui.U(4), fs + ui.U(4)), Kit.GiltDark);
        ui.FaceHead(speaker ?? Alden, fb);
        ui.Text(name, r.X + tx, r.Y + pad, Kit.Gilt, 1);
        int pw = ui.U(12), gap = ui.U(3), px = r.Right - pad - l.Count * (pw + gap) + gap;
        for (int i = 0; i < l.Count; i++)
            ui.Rect(new Rectangle(px + i * (pw + gap), r.Y + pad + ui.U(2), pw, ui.U(4)), i < l.Index || i == l.Index && l.Done ? Style.Ok : i == l.Index ? Kit.Gilt : Kit.Rivet * 0.4f);
        int spoken = Ui.Instant ? int.MaxValue : (int)(MathF.Max(0, age - 0.25f) * 60), y = r.Y + pad + ui.U(15);
        foreach (var line in lines)
        {
            if (spoken > 0) ui.Text(spoken >= line.Length ? line : line[..spoken], r.X + tx, y, Style.Text, 1);
            spoken -= line.Length; y += ui.U(11);
        }
        var bar = new Rectangle(r.X + tx - ui.U(4), r.Bottom - pad - ui.U(21), tw + ui.U(8), ui.U(22));
        float pulse = Ui.Instant ? 0.5f : 0.5f + 0.5f * MathF.Sin(Ui.Now * 4.2f);
        ui.Rect(bar, edge * (l.Done ? 0.28f : 0.12f + 0.07f * pulse));
        ui.Frame(bar, edge * (0.5f + 0.4f * pulse), ui.U(1));
        // The box that gets ticked.
        var box = new Rectangle(bar.X + ui.U(6), bar.Y + ui.U(6), ui.U(10), ui.U(10));
        ui.Frame(box, edge, ui.U(1));
        if (l.Done)
        {
            float t = Ui.Instant ? 1 : Ease.OutBack((Ui.Now - doneAt) / 0.25f);
            Vector2 a = new(box.X + ui.U(1), box.Center.Y), b = new(box.X + ui.U(4), box.Bottom - ui.U(1)), c = new(box.Right + ui.U(3) * t, box.Y - ui.U(3) * t);
            ui.Line(a, b, Style.Ok, ui.U(2)); ui.Line(b, c, Style.Ok, ui.U(2));
        }
        string tail = l.Done ? l.Reward != "" ? l.Reward : "" : l.Of > 1 ? $"{l.Got}/{l.Of}" : "";
        Task(ui, l.Task, box.Right + ui.U(8), bar.Y + ui.U(7), l.Done ? Style.Ok : Color.White);
        if (tail != "") ui.TextR(tail, bar.Right - ui.U(7), bar.Y + ui.U(7), edge, 1);
        return r;
    }

    /// A line of text with its [KEYS] drawn as caps.
    public static int Task(Ui ui, string s, int x, int y, Color c, int size = 1)
    {
        int i = 0;
        while (i < s.Length)
        {
            int a = s.IndexOf('[', i);
            string plain = a < 0 ? s[i..] : s[i..a];
            if (plain != "") { ui.Text(plain, x, y, c, size); x += ui.TW(plain, size); }
            if (a < 0) break;
            int b = s.IndexOf(']', a);
            string key = s[(a + 1)..b];
            int kw = ui.TW(key, size) + ui.U(9);
            var cap = new Rectangle(x + ui.U(1), y - ui.U(4), kw, ui.U(size == 1 ? 15 : 24));
            ui.Rect(cap, Kit.Parchment); ui.Rect(new Rectangle(cap.X, cap.Bottom - ui.U(2), kw, ui.U(2)), Kit.GiltDark);
            ui.TextPlain(key, cap.X + ui.U(4), y, Kit.IronDark, size);
            x += kw + ui.U(4);
            i = b + 1;
        }
        return x;
    }
}
