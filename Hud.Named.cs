using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ironfield;

/// Hud: marks on the field over your named men, your banner and their standard.
sealed partial class Hud
{
    /// Your named men (docs/archive/LEGACY.md L2): a small gold mark over each within 25 m of you (any distance in command view), and
    /// his name when he is close (10 m) or under the cursor.
    void NamedMarks()
    {
        var vp = new Viewport(0, 0, W, H);
        var tags = new List<Rectangle>(); // names already written this frame: a name that would cross one is left off
        foreach (var u in B.Units.Where(u => u.SoldierId != 0).OrderBy(u => Vector2.DistanceSquared(u.Pos, B.Player.Pos)))
        {
            if (u.SoldierId == 0 || u.Team != 0 || !u.Active) continue;
            float d = Vector2.Distance(u.Pos, B.Player.Pos);
            if (!Command && d > 25) continue;
            var v = vp.Project(new Vector3(u.Pos.X, B.Terrain.Height(u.Pos) + (u.Mounted ? 3.2f : 2.2f), u.Pos.Y), Proj, View, Matrix.Identity);
            if (v.Z is <= 0 or >= 1) continue;
            int x = (int)v.X, y = (int)v.Y, s = Command ? U(1) : Math.Clamp((int)(U(1) * 20 / MathF.Max(6, d)), 1, U(2));
            Rect(new Rectangle(x - s, y - 3 * s, 2 * s, 2 * s), Color.Black * 0.6f);
            // Gold; red-orange while he is out for vengeance; green for a lad under his master (C6).
            var named = Battle.NamedOf(u);
            var markCol = u.Avenging ? Orange : named?.Lad == true ? Ok : Gold;
            Rect(new Rectangle(x - s, y - 4 * s, 2 * s, 2 * s), markCol);
            bool hover = Command && Math.Abs(Mouse.X - x) < U(8) && Math.Abs(Mouse.Y - y) < U(12);
            if ((!Command && d < 10 || hover) && named is NamedSpec m)
            {
                string tag = m.Name.ToUpperInvariant() + (u.Avenging ? ": AVENGING" : m.Lad ? ": A LAD" : "");
                int ty = y - 4 * s - U(30); // high enough to clear his company's fight mark and the target chevron
                var tr = new Rectangle(x - TW(tag, 1) / 2 - U(20), ty, TW(tag, 1) + U(24), U(18));
                if (!hover && tags.Any(t => t.Intersects(tr))) continue;
                tags.Add(tr);
                Rect(new Rectangle(tr.X, ty, tr.Width, U(18)), Color.Black * 0.6f); // a dark strip, so the tag reads over banners and sky
                TextC(tag, x, ty + U(6), u.Routing ? Dim : markCol, 1);
                // His small face beside his name (C1), the same face the roll shows.
                var face = PortraitPainter.OfMan(m.Id, u.Type, m.Wounds, m.Age > 0 ? m.Age : 25, false, 0, u.Routing ? 2 : 1);
                int fw = U(12), fh = U(15), fx = x - TW(tag, 1) / 2 - fw - U(4), fy = ty + U(2);
                Rect(new Rectangle(fx - 1, fy - 1, fw + 2, fh + 2), Color.Black * 0.7f);
                sb.Draw(Portraits.Sized(sb.GraphicsDevice, face, fw, fh), new Rectangle(fx, fy, fw, fh), u.Routing ? new Color(130, 128, 120) : Color.White);
            }
        }
        // Fallen named men you can still get out (L8): a red mark, and close by, what to do and how far along you are.
        foreach (var u in B.Downed)
        {
            if (!B.Rescuable(u)) continue;
            float d = Vector2.Distance(u.Pos, B.Player.Pos);
            if (!Command && d > 25) continue;
            var v = vp.Project(new Vector3(u.Pos.X, B.Terrain.Height(u.Pos) + 0.8f, u.Pos.Y), Proj, View, Matrix.Identity);
            if (v.Z is <= 0 or >= 1) continue;
            int x = (int)v.X, y = (int)v.Y, s = Command ? U(1) : Math.Clamp((int)(U(1) * 20 / MathF.Max(6, d)), 1, U(2));
            Rect(new Rectangle(x - s, y - 4 * s, 2 * s, 2 * s), Foe);
            if (d < 8 && !Command)
            {
                string down = $"{Battle.NameOf(u).ToUpperInvariant()} IS DOWN: STAND OVER HIM";
                Rect(new Rectangle(x - TW(down, 1) / 2 - U(4), y - 4 * s - U(16), TW(down, 1) + U(8), U(18)), Color.Black * 0.6f);
                TextC(down, x, y - 4 * s - U(10), Foe, 1);
                if (u.Rescue > 0) Bar(new Rectangle(x - U(20), y - 4 * s - U(18), U(40), U(3)), u.Rescue / Battle.RescueTime, Gold);
            }
        }
    }

    /// Your banner (P6): a tall gold pennant over its bearer, or a fallen grey one on the ground where it lies.
    void BannerMark()
    {
        FoeStandardMark();
        if (!B.Options.Banner || B.BannerTaken) return;
        var vp = new Viewport(0, 0, W, H);
        var at = B.BannerDown ? B.BannerPos : B.Bearer is { Active: true } b ? b.Pos : (Vector2?)null;
        if (at is not Vector2 p) return;
        float lift = B.BannerDown ? 0.3f : B.Bearer!.Mounted ? 4.6f : 3.6f;
        var v = vp.Project(new Vector3(p.X, B.Terrain.Height(p) + lift, p.Y), Proj, View, Matrix.Identity);
        if (v.Z is <= 0 or >= 1) return;
        int x = (int)v.X, y = (int)v.Y, s = Command ? U(1) : Math.Clamp((int)(U(2) * 30 / MathF.Max(8, Vector2.Distance(p, B.Player.Pos))), U(2), U(3));
        if (B.BannerDown)
        {
            Rect(new Rectangle(x - 8 * s, y, 16 * s, Math.Max(1, s)), Color.Black * 0.7f); // the staff in the mud
            Rect(new Rectangle(x - 2 * s, y - 4 * s, 7 * s, 4 * s), Dim);
            TextC("YOUR BANNER", x, y + 3 * s, Dim, 1);
            return;
        }
        Rect(new Rectangle(x, y - 16 * s, Math.Max(1, s), 16 * s), Color.Black * 0.7f);
        Rect(new Rectangle(x + s, y - 16 * s, 9 * s, 6 * s), Gold);
        Rect(new Rectangle(x + s, y - 10 * s, 5 * s, 2 * s), Gold);
    }

    /// Their standard while it can be taken (BN7): red where it lies, a small pennant over it while it stands.
    void FoeStandardMark()
    {
        var f = B.FoeStandard;
        if (!f.Down && !f.Up || f.Up && (f.Bearer?.Squad is not { } sq || !B.Shown(sq))) return;
        var vp = new Viewport(0, 0, W, H);
        float lift = f.Down ? 0.3f : f.Bearer!.Mounted ? 4.6f : 3.6f;
        var v = vp.Project(new Vector3(f.Pos.X, B.Terrain.Height(f.Pos) + lift, f.Pos.Y), Proj, View, Matrix.Identity);
        if (v.Z is <= 0 or >= 1) return;
        int x = (int)v.X, y = (int)v.Y, s = Command ? U(1) : Math.Clamp((int)(U(2) * 30 / MathF.Max(8, Vector2.Distance(f.Pos, B.Player.Pos))), U(1), U(3));
        if (f.Down) { Rect(new Rectangle(x - 8 * s, y, 16 * s, Math.Max(1, s)), Color.Black * 0.7f); Rect(new Rectangle(x - 2 * s, y - 4 * s, 7 * s, 4 * s), Foe); TextC("TAKE THEIR STANDARD", x, y + 3 * s, Foe, 1); return; }
        Rect(new Rectangle(x, y - 14 * s, Math.Max(1, s), 14 * s), Color.Black * 0.7f);
        Rect(new Rectangle(x + s, y - 14 * s, 8 * s, 5 * s), Foe);
    }
}
