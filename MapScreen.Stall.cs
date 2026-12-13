using Microsoft.Xna.Framework;

namespace Ironfield;

/// MapScreen: the trader's stall the MARKET and ARMOURER screens share. The goods stand as pictures on wooden shelves with a
/// price tag under each; one is picked, and the counter below shows it with the one button that trades it.
partial class MapScreen
{
    /// One thing on a shelf. `Count` is shown when above one, `Price` when above zero; `Badge` is one short word.
    sealed record Ware(string Key, string Name, int Count, int Price, bool Can, Color Tone, Action<Rectangle> Draw, string[] Tip, string Badge = "");

    int stallScroll;
    string stallPick = "";

    /// The stall itself. Returns the picked ware (the first when the pick is gone), or null with bare shelves.
    Ware? Stall(Rectangle r, IReadOnlyList<Ware> wares, int cols, int rows, string bare)
    {
        Overflow.Box(r);
        ui.VGrad(r, Kit.Mul(Kit.Stall, 0.72f), Kit.Stall, ui.U(4));
        // Boards, each a shade of its own, with grain and a nail at each end.
        for (int x = r.X, i = 0; x < r.Right; x += ui.U(48), i++)
        {
            ui.Rect(new Rectangle(x, r.Y, Math.Min(ui.U(48), r.Right - x), r.Height), (i % 3 == 0 ? Color.White * 0.03f : i % 3 == 1 ? Color.Black * 0.08f : Color.Transparent));
            ui.Rect(new Rectangle(x, r.Y, ui.U(4), r.Height), Kit.StallDark * 0.7f);
            ui.Rect(new Rectangle(x + ui.U(4), r.Y, ui.U(1), r.Height), Color.White * 0.05f);
            for (int k = 0; k < 5; k++)
            {
                int gx = x + ui.U(12 + (int)(Ease.Hash(i * 17 + k) * 28)), gy = r.Y + (int)(Ease.Hash(i * 31 + k + 5) * r.Height);
                ui.Rect(new Rectangle(gx, gy, ui.U(1), Math.Min(ui.U(12 + k * 8), r.Bottom - gy)), Color.Black * 0.18f);
            }
        }
        // The awning, striped in the colours of the place.
        var cloth = Style.Sides[at is Settlement here ? Style.PaletteOf(here.Faction) : C.PlayerPalette].Cloth;
        int stripe = ui.U(32), drop = ui.U(12);
        for (int x = r.X, i = 0; x < r.Right; x += stripe, i++)
        {
            int w = Math.Min(stripe, r.Right - x);
            var col = i % 2 == 0 ? cloth : Kit.Parchment;
            ui.VGrad(new Rectangle(x, r.Y, w, drop), Kit.Mul(col, 0.65f), col, ui.U(2));
            for (int k = 0; k < 3; k++) // the scalloped hem
                ui.Rect(new Rectangle(x + ui.U(4 * k), r.Y + drop + ui.U(4 * k), Math.Max(0, w - ui.U(8 * k)), ui.U(4)), Kit.Mul(col, 1 - k * 0.08f));
        }

        ui.Rect(new Rectangle(r.X, r.Y + drop + ui.U(12), r.Width, ui.U(8)), Color.Black * 0.18f); // the awning's shade
        var area = new Rectangle(r.X + ui.U(8), r.Y + ui.U(24), r.Width - ui.U(24), r.Height - ui.U(32));
        int tileW = area.Width / cols, tileH = area.Height / rows;
        int maxScroll = Math.Max(0, (wares.Count + cols - 1) / cols - rows);
        int wheel = ms.ScrollWheelValue - pms.ScrollWheelValue;
        if (wheel != 0 && ui.Hover(r)) stallScroll -= Math.Sign(wheel);
        stallScroll = Math.Clamp(stallScroll, 0, maxScroll);
        var picked = wares.FirstOrDefault(w => w.Key == stallPick) ?? wares.FirstOrDefault();
        if (picked == null) ui.TextC(bare, r.Center.X, r.Center.Y, Style.Text, 2);

        for (int row = 0; row < rows; row++)
        {
            int y = area.Y + row * tileH, plank = y + tileH - ui.U(28);
            ui.VGrad(new Rectangle(r.X, plank, r.Width - ui.U(16), ui.U(8)), Kit.Mul(Kit.StallPlank, 1.2f), Kit.Mul(Kit.StallPlank, 0.75f), ui.U(1));
            ui.Rect(new Rectangle(r.X, plank, r.Width - ui.U(16), ui.U(1)), Color.White * 0.25f);
            ui.Rect(new Rectangle(r.X, plank + ui.U(8), r.Width - ui.U(16), ui.U(4)), Color.Black * 0.4f);
            for (int col = 0; col < cols; col++)
            {
                int i = (stallScroll + row) * cols + col;
                if (i >= wares.Count) break;
                StallTile(wares[i], new Rectangle(area.X + col * tileW, y, tileW, tileH), plank, wares[i] == picked);
            }
        }
        if (maxScroll > 0)
        {
            var track = new Rectangle(r.Right - ui.U(12), area.Y, ui.U(8), area.Height);
            int thumb = Math.Max(ui.U(24), track.Height * rows / (maxScroll + rows));
            ui.Rect(track, Color.Black * 0.5f);
            ui.Rect(new Rectangle(track.X, track.Y + (track.Height - thumb) * stallScroll / maxScroll, track.Width, thumb), Kit.Rivet);
            if (ui.Clicked(track)) stallScroll = Math.Clamp((ui.Mouse.Y - track.Y) * (maxScroll + 1) / track.Height, 0, maxScroll);
        }
        ui.Frame(r, Kit.StallDark, ui.U(4));
        return picked;
    }

    void StallTile(Ware w, Rectangle t, int plank, bool picked)
    {
        bool hover = ui.Hover(t);
        var box = new Rectangle(t.X + ui.U(8), t.Y + ui.U(4), t.Width - ui.U(16), plank - t.Y - ui.U(4));
        if (picked || hover) // a lantern's light on what you are looking at
            for (int k = 0; k < 5; k++)
                ui.Disc(new Vector2(box.Center.X, box.Bottom - box.Height * 0.4f), box.Height * (0.5f - k * 0.08f), Kit.Gilt * (picked ? 0.07f : 0.03f));
        // Its name over it (two lines at most), then the piece itself standing on the plank.
        var name = ui.Wrap(w.Name, box.Width - ui.U(8));
        for (int i = 0; i < Math.Min(2, name.Count); i++) ui.TextC(name[i], box.Center.X, box.Y + ui.U(8 + 12 * i), w.Tone, 1);
        int side = Math.Min(box.Width, box.Height - ui.U(20));
        var pic = new Rectangle(box.Center.X - side / 2, box.Bottom - side, side, side);
        for (int k = 0; k < 3; k++) // its shadow on the shelf
            ui.Rect(new Rectangle(pic.X + ui.U(8 + 8 * k), pic.Bottom - ui.U(4 + k), Math.Max(0, pic.Width - ui.U(16 + 16 * k)), ui.U(4 + k)), Color.Black * 0.16f);
        w.Draw(pic);
        if (w.Count > 1) ui.TextR($"X{w.Count}", box.Right - ui.U(8), box.Bottom - ui.U(12), Style.Text, 1);
        if (w.Badge != "") ui.Chip(box.X + ui.U(4), box.Bottom - ui.U(16), w.Badge, Kit.Gilt);
        if (w.Price > 0) CoinTag(t.Center.X, plank + ui.U(12), w.Price, w.Can);
        if (ui.Clicked(t)) stallPick = w.Key;
        if (hover) ui.Tooltip(t.Center.X, t.Y + ui.U(8), w.Name, w.Tip);
    }

    /// A price on a hanging tag; one you cannot pay is struck through.
    void CoinTag(int cx, int y, int price, bool can)
    {
        string text = price.ToString();
        int w = ui.TW(text, 1) + ui.U(24);
        var tag = new Rectangle(cx - w / 2, y, w, ui.U(16));
        ui.Rect(new Rectangle(cx - ui.U(1), y - ui.U(4), ui.U(1), ui.U(4)), Kit.Parchment * 0.6f); // its string
        ui.Rect(tag, Kit.IronDark);
        ui.Frame(tag, Kit.Rivet * 0.6f, ui.U(1));
        ui.Icon("coin", tag.X + ui.U(4), tag.Y + ui.U(4), can ? Kit.Gilt : Style.Warn, 1);
        ui.Text(text, tag.X + ui.U(16), tag.Y + ui.U(4), can ? Kit.Gilt : Style.Warn, 1);
        if (!can) ui.Rect(new Rectangle(tag.X + ui.U(2), tag.Center.Y, tag.Width - ui.U(4), ui.U(1)), Style.Warn);
    }

    /// The load of the baggage train against its room.
    void BaggageGauge(Rectangle r)
    {
        int load = C.BaggageLoad(), room = C.BaggageRoom();
        var col = load > room ? Style.Bad : Style.Text;
        string text = $"{load}/{room}";
        ui.Icon("horse", r.X, r.Y, col, 1);
        ui.TextR(load > room ? $"SLOWED {text}" : text, r.Right, r.Y, col, 1);
        ui.Gauge(new Rectangle(r.X, r.Y + ui.U(12), r.Width, ui.U(8)), Math.Min(1, load / (float)Math.Max(1, room)), load > room ? Style.Bad : Kit.Rivet);
        if (ui.Hover(r)) ui.Tooltip(r.Center.X, r.Y, "BAGGAGE", load > room ? new[] { $"THE MARCH IS {(1 - C.BaggageDrag()) * 100:0}% SLOWER." } : new[] { "WAGONS AND HORSES ADD ROOM." });
    }
}
