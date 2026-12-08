using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ironfield;

/// A painted sky on screen (`SkyPainter`): textures kept until the brief changes, clouds drifting, stars twinkling, northern
/// lights, birds; and puffs of smoke. One for each screen that shows a sky.
sealed class SkyView
{
    Texture2D? skyBack, skyAurora;
    readonly Texture2D?[] skyLayers = new Texture2D?[3];
    Color[] auroraPx = Array.Empty<Color>();
    Texture2D[]? puffs;
    SkyBrief skyBrief;
    static void Fill(ref Texture2D? tex, GraphicsDevice gd, int w, int h, Color[] px)
    {
        if (tex == null || tex.Width != w || tex.Height != h) { tex?.Dispose(); tex = new Texture2D(gd, w, h); }
        tex.SetData(px);
    }

    /// The sky `b` from the top of the screen, `px` screen pixels to each of its own; the haze fills what is left below.
    public void Draw(Ui ui, SkyBrief b, int px, float t)
    {
        var haze = b.Horizon;
        var gd = ui.Sb.GraphicsDevice;
        if (b != skyBrief || skyBack == null)
        {
            skyBrief = b;
            Fill(ref skyBack, gd, b.W, b.H, SkyPainter.Backdrop(b));
            for (int i = 0; i < 3; i++) Fill(ref skyLayers[i], gd, b.W, b.H, SkyPainter.Clouds(b, i));
        }
        void Layer(Texture2D tex, float speed)
        {
            int off = (int)(t * speed * px) % (b.W * px); // by screen pixels, so the drift glides
            ui.Sb.Draw(tex, new Rectangle(off, 0, b.W * px, b.H * px), Color.White);
            ui.Sb.Draw(tex, new Rectangle(off - b.W * px, 0, b.W * px, b.H * px), Color.White);
        }
        ui.Sb.Draw(skyBack, new Rectangle(0, 0, b.W * px, b.H * px), Color.White);
        ui.Rect(new Rectangle(0, b.H * px, ui.W, Math.Max(0, ui.H - b.H * px)), haze);
        if (b.Mood == SkyMood.Night) Twinkles(ui, b, px, t);
        if (b.Aurora)
        {
            if (auroraPx.Length != b.W * b.H) auroraPx = new Color[b.W * b.H];
            SkyPainter.Aurora(auroraPx, b.W, b.H, t, b.Seed, SkyPainter.Orb(b));
            Fill(ref skyAurora, gd, b.W, b.H, auroraPx);
            ui.Sb.Draw(skyAurora, new Rectangle(0, 0, b.W * px, b.H * px), Color.White);
        }
        Layer(skyLayers[0]!, 0.5f);
        Layer(skyLayers[1]!, 1.1f);
        Layer(skyLayers[2]!, 2.4f);
        if (b.Mood != SkyMood.Night) Flock(ui, b, px, t, b.Mood);
    }

    static void Twinkles(Ui ui, SkyBrief b, int px, float t)
    {
        for (int i = 0; i < 40; i++)
        {
            float a = MathF.Max(0, MathF.Sin(t * (1.3f + Ease.Hash(i) * 2) + i * 2.1f));
            int x = (int)(Ease.Hash(i * 3 + b.Seed) * b.W), y = (int)(Ease.Hash(i * 7 + 1) * b.H * 0.6f);
            ui.Rect(new Rectangle(x * px, y * px, px, px), new Color(230, 238, 255) * (a * a * a));
        }
    }

    /// Rooks going over, wings beating out of step.
    static void Flock(Ui ui, SkyBrief b, int px, float t, SkyMood mood)
    {
        var ink = (mood == SkyMood.Day ? new Color(38, 54, 92) : new Color(48, 30, 62)) * 0.85f;
        float lead = (t * 7 + b.Seed * 53) % (b.W * 1.6f) - b.W * 0.2f;
        for (int i = 0; i < 7; i++)
        {
            int x = (int)(lead - Math.Abs(i - 3) * 7 - Ease.Hash(i) * 4), y = (int)(b.H * 0.27f + (i - 3) * 4 + MathF.Sin(t * 0.7f + i) * 2);
            int flap = ((int)(t * 5 + i * 1.7f) % 4) switch { 0 => -1, 2 => 1, _ => 0 };
            void Dot(int dx, int dy) => ui.Rect(new Rectangle((x + dx) * px, (y + dy) * px, px, px), ink);
            Dot(0, 0); Dot(-1, flap < 0 ? -1 : 0); Dot(1, flap < 0 ? -1 : 0); Dot(-2, flap); Dot(2, flap);
        }
    }

    /// One puff of smoke about `at`, `radius` screen pixels, snapped to the art's pixels.
    public void Smoke(Ui ui, Vector2 at, float radius, int which, int px, Color col)
    {
        puffs ??= Enumerable.Range(0, 3).Select(i =>
        {
            var tex = new Texture2D(ui.Sb.GraphicsDevice, 16, 16);
            tex.SetData(SkyPainter.Puff(16, i * 13 + 2));
            return tex;
        }).ToArray();
        int size = Math.Max(2, (int)(radius * 2.3f / px)) * px;
        ui.Sb.Draw(puffs[which % puffs.Length], new Rectangle(((int)at.X - size / 2) / px * px, ((int)at.Y - size / 2) / px * px, size, size), col);
    }
}
