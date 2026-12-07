using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Ironfield;

/// The settings overlay, opened from the title, map or battle menus: pages down the left, the page's rows under headings on the
/// right (wheel to scroll), a line along the foot saying what the row under the mouse does. The rows themselves are in
/// SettingsScreen.Rows.cs.
sealed partial class SettingsScreen
{
    readonly ScreenHost host;
    Ui? uiMade;
    /// Made on first use: the screen is built in the host's constructor, before the sprite batch, art and font exist.
    Ui ui => uiMade ??= new Ui(host.Sb, host.Art, host.Font);
    Page tab = Page.Video;
    Act? listening;
    MouseState ms, pms;
    bool click;
    int scroll;
    /// The slider being dragged (its label), and the row the mouse is over.
    string? dragging;
    string hint = "";
    public bool Open;

    public SettingsScreen(ScreenHost host) => this.host = host;

    public void Update()
    {
        pms = ms;
        ms = Inp.Mouse();
        if (ms.LeftButton != ButtonState.Pressed) dragging = null;
        if (listening is Act a)
        {
            // Waiting for a key: the first key or mouse button pressed becomes the binding (Escape cancels).
            if (host.Ctl.AnyPressed() is Bind b)
            {
                if (b.Key != Keys.Escape) { host.Ctl.Binds[a] = new List<Bind> { b }; host.Ctl.SaveUser(); }
                listening = null;
            }
            return;
        }
        if (ms.LeftButton == ButtonState.Pressed && pms.LeftButton == ButtonState.Released) click = true;
        scroll -= Math.Sign(ms.ScrollWheelValue - pms.ScrollWheelValue) * 2;
        if (host.Ctl.Pressed(Act.Menu)) Close();
    }

    void Close()
    {
        Open = false;
        Settings.Current.Quality = host.Quality.ToString();
        Settings.Current.Save();
        host.Ctl.SaveUser();
    }

    void Show(Page p) { tab = p; scroll = 0; listening = null; dragging = null; }

    public void Draw()
    {
        var gd = host.GraphicsDevice;
        ui.Begin(gd.Viewport, ms.Position, click);
        click = false;
        ui.Dim(0.72f);
        int rw = Math.Min(ui.U(960), ui.W - ui.U(24)), rh = Math.Min(ui.U(620), ui.H - ui.U(24));
        var r = new Rectangle((ui.W - rw) / 2, (ui.H - rh) / 2, rw, rh);
        ui.PlateBody(r, Kit.Rivet, 1, 0.97f);

        // The pages down the left.
        var side = new Rectangle(r.X + ui.U(10), r.Y + ui.U(10), ui.U(184), r.Height - ui.U(20));
        ui.Rect(side, Color.Black * 0.38f);
        ui.Text("SETTINGS", side.X + ui.U(16), side.Y + ui.U(16), Style.Accent, 3);
        ui.Rect(new Rectangle(side.X + ui.U(16), side.Y + ui.U(44), side.Width - ui.U(32), ui.U(1)), Kit.Rivet * 0.6f);
        int y = side.Y + ui.U(58);
        foreach (var (page, name, icon, _) in Pages)
        {
            var b = new Rectangle(side.X, y, side.Width, ui.U(36));
            bool on = tab == page, hover = ui.Hover(b);
            if (hover) Ui.Hovered(b);
            if (on) ui.HGrad(b, Kit.Gilt * 0.34f, Kit.Gilt * 0.04f);
            else if (hover) ui.Rect(b, Color.White * 0.06f);
            if (on) ui.Rect(new Rectangle(b.X, b.Y, ui.U(3), b.Height), Kit.Gilt);
            var c = on ? Kit.Gilt : hover ? Style.Text : Style.Dim;
            ui.Icon(icon, b.X + ui.U(16), b.Y + ui.U(11), c);
            ui.Text(name, b.X + ui.U(42), b.Y + ui.U(11), c);
            if (ui.Clicked(b) && !on) { Ui.OnClick?.Invoke(); Show(page); }
            y += ui.U(40);
        }

        // The page.
        var main = new Rectangle(side.Right + ui.U(20), r.Y + ui.U(10), r.Right - side.Right - ui.U(32), r.Height - ui.U(20));
        var info = Pages.First(p => p.Page == tab);
        ui.Text(info.Name, main.X, main.Y + ui.U(14), Style.Text, 3);
        ui.TextFit(info.About, main.X, main.Y + ui.U(42), main.Width, Style.Dim, 1);
        var list = new Rectangle(main.X, main.Y + ui.U(60), main.Width, main.Height - ui.U(142));
        DrawRows(list, Rows(tab));

        var foot = new Rectangle(main.X, list.Bottom + ui.U(8), main.Width, ui.U(30));
        ui.Rect(foot, Color.Black * 0.38f);
        ui.TextFit(hint == "" ? "POINT AT A SETTING TO SEE WHAT IT DOES." : hint, foot.X + ui.U(10), foot.Y + ui.U(11), foot.Width - ui.U(20), hint == "" ? Style.Dim * 0.7f : Style.Text, 1);
        int by = main.Bottom - ui.U(32);
        if (ui.Button(new Rectangle(main.X, by, ui.U(230), ui.U(30)), tab == Page.Controls ? "DEFAULT KEYS AND MOUSE" : "DEFAULTS FOR THIS PAGE")) Defaults();
        if (ui.Button(new Rectangle(main.Right - ui.U(150), by, ui.U(150), ui.U(30)), "DONE")) Close();
        ui.End();
    }

    /// Draw as many rows as fit from the scrolled one; only whole rows, so nothing unseen can be clicked.
    void DrawRows(Rectangle list, List<Row> rows)
    {
        hint = "";
        int Height(Row row) => ui.U(row.Kind == Kind.Heading ? 28 : 32);
        // The furthest the page scrolls: where the rows from there to the end just fit.
        int last = rows.Count, room = list.Height;
        while (last > 0 && Height(rows[last - 1]) <= room) room -= Height(rows[--last]);
        scroll = Math.Clamp(scroll, 0, last);
        int w = list.Width - (last > 0 ? ui.U(14) : 0), y = list.Y;
        for (int i = scroll; i < rows.Count && y + Height(rows[i]) <= list.Bottom; i++)
        {
            var row = rows[i];
            // A heading with none of its rows under it waits for the next page.
            if (row.Kind == Kind.Heading && i + 1 < rows.Count && y + Height(row) + Height(rows[i + 1]) > list.Bottom) break;
            var box = new Rectangle(list.X, y, w, Height(row));
            y += box.Height;
            if (row.Kind == Kind.Heading)
            {
                ui.Text(row.Label, box.X, box.Y + ui.U(13), Kit.Gilt, 1);
                int lx = box.X + ui.TW(row.Label, 1) + ui.U(10);
                ui.Rect(new Rectangle(lx, box.Y + ui.U(16), box.Right - lx, ui.U(1)), Kit.Rivet * 0.45f);
                continue;
            }
            bool over = ui.Hover(box) || dragging == row.Label;
            ui.Rect(new Rectangle(box.X, box.Y + ui.U(1), box.Width, box.Height - ui.U(2)), over ? Color.White * 0.07f : Color.White * 0.025f);
            if (over) hint = row.Help;
            bool enabled = row.Enabled?.Invoke() ?? true;
            ui.Text(row.Label, box.X + ui.U(10), box.Y + ui.U(12), enabled ? Style.Text : Style.Dim * 0.6f, 1);
            var at = new Rectangle(box.Right - ui.U(372), box.Y + ui.U(5), ui.U(364), ui.U(22));
            switch (row.Kind)
            {
                case Kind.Switch: Switch(at, row, enabled); break;
                case Kind.Choice: Choices(at, row, enabled); break;
                case Kind.Slider: Slider(at, row, enabled); break;
                case Kind.Button: if (ui.Button(new Rectangle(at.Right - ui.U(220), at.Y, ui.U(220), at.Height), row.Text!(), enabled, "", row.Act == listening && listening != null)) row.Press!(); break;
            }
        }
        if (last > 0)
        {
            var track = new Rectangle(list.Right - ui.U(6), list.Y, ui.U(4), list.Height);
            ui.Rect(track, Color.Black * 0.5f);
            int th = Math.Max(ui.U(24), track.Height * (rows.Count - last) / rows.Count);
            ui.Rect(new Rectangle(track.X, track.Y + (track.Height - th) * scroll / last, track.Width, th), Kit.Rivet);
        }
    }

    void Switch(Rectangle at, Row row, bool enabled)
    {
        bool on = enabled && row.Get!() > 0.5f;
        var s = new Rectangle(at.Right - ui.U(52), at.Y + ui.U(2), ui.U(52), ui.U(18));
        bool hover = enabled && ui.Hover(s);
        if (hover) Ui.Hovered(s);
        float k = Ui.Anim(Ui.Key(s, 0x5e7), on ? 1 : 0, 20);
        ui.Rect(s, Kit.IronDark);
        ui.Rect(Kit.Inset(s, ui.U(2)), Color.Lerp(new Color(44, 40, 44), new Color(118, 92, 42), k));
        ui.Frame(s, on || hover ? Kit.Gilt : Kit.Rivet * 0.7f, ui.U(1));
        int knob = ui.U(14), x = s.X + ui.U(2) + (int)((s.Width - knob - ui.U(4)) * k);
        ui.Rect(new Rectangle(x, s.Y + ui.U(2), knob, s.Height - ui.U(4)), enabled ? on ? Kit.Gilt : Style.Dim : Style.Dim * 0.4f);
        ui.TextR(on ? "ON" : "OFF", s.X - ui.U(8), at.Y + ui.U(7), on ? Style.Text : Style.Dim, 1);
        if (enabled && ui.Clicked(s)) { Ui.OnClick?.Invoke(); row.Set!(on ? 0 : 1); }
    }

    /// One of a few, as a strip of joined plates.
    void Choices(Rectangle at, Row row, bool enabled)
    {
        var options = row.Options!;
        int w = at.Width / options.Length, x = at.Right - w * options.Length;
        float now = row.Get!();
        foreach (var (v, name) in options)
        {
            if (ui.Button(new Rectangle(x, at.Y, w - ui.U(2), at.Height), name, enabled, "", enabled && MathF.Abs(now - v) < 0.01f)) row.Set!(v);
            x += w;
        }
    }

    void Slider(Rectangle at, Row row, bool enabled)
    {
        var bar = new Rectangle(at.X + ui.U(70), at.Y + ui.U(8), at.Width - ui.U(134), ui.U(6));
        var grab = new Rectangle(bar.X - ui.U(6), at.Y, bar.Width + ui.U(12), at.Height);
        if (enabled && ui.Clicked(grab)) dragging = row.Label;
        float v = row.Get!();
        if (dragging == row.Label)
        {
            float t = Math.Clamp((ms.X - bar.X) / (float)bar.Width, 0, 1);
            v = row.Min + MathF.Round(t * (row.Max - row.Min) / row.Step) * row.Step;
            row.Set!(v);
        }
        float f = Math.Clamp((v - row.Min) / (row.Max - row.Min), 0, 1);
        ui.Rect(bar, Kit.IronDark);
        ui.Rect(new Rectangle(bar.X, bar.Y, (int)(bar.Width * f), bar.Height), enabled ? Kit.Gilt : Style.Dim * 0.4f);
        ui.Frame(bar, Kit.Rivet * 0.6f, ui.U(1));
        var handle = new Rectangle(bar.X + (int)(bar.Width * f) - ui.U(4), at.Y + ui.U(3), ui.U(8), ui.U(16));
        ui.Rect(handle, enabled && (dragging == row.Label || ui.Hover(grab)) ? new Color(255, 246, 222) : Style.Text);
        ui.Frame(handle, Kit.IronDark, ui.U(1));
        ui.TextR(row.Show!(v), at.Right, at.Y + ui.U(7), enabled ? Style.Text : Style.Dim, 1);
    }
}
