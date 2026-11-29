using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Ironfield;

/// TitleScreen: the maker's mark, the first thing a launch shows (docs/pre-demo/FIRST_HOUR.md). In the dark of a smithy a hammer
/// strikes a name into an iron plate, a letter a blow; each is white hot as it is struck and cools to gilt. Any key or click ends it.
sealed partial class TitleScreen
{
    const string Maker = "BOB2142";
    const float StrikeAt = 0.75f, StrikeEvery = 0.2f, MakerFade = 3.4f, MakerEnd = 4.1f;
    float makerT = MakerEnd;
    Action? makerDone;
    public bool MakerPlaying => makerT < MakerEnd;
    static float Struck(int letter) => StrikeAt + letter * StrikeEvery;

    public void BeginMaker(Action done)
    {
        makerT = 0; makerDone = done;
        kb = pkb = Keyboard.GetState(); ms = pms = Mouse.GetState();
        click = false;
    }

    /// A step of the mark with its blows; true while it plays.
    bool MakerStep(float dt)
    {
        if (!MakerPlaying) return false;
        if (ShotsDir != null) return true;
        float was = makerT;
        makerT += MathF.Min(dt, 0.1f); // the slow first frames of a launch do not eat it
        for (int i = 0; i < Maker.Length; i++)
            if (was < Struck(i) && makerT >= Struck(i)) AudioEngine.Current?.Play(i % 2 == 0 ? Cue.AnvilRing : Cue.BlockMetal, i == Maker.Length - 1 ? 0.9f : 0.55f);
        if (kb.GetPressedKeys().Any(k => !pkb.IsKeyDown(k)) || click) makerT = MakerEnd;
        if (MakerPlaying) return true;
        click = false;
        var done = makerDone; makerDone = null;
        done?.Invoke();
        return true;
    }

    void DrawMaker()
    {
        float t = makerT, show = Ease.InOut(t / 0.5f);
        int k = Math.Max(2, U(9)), word = (Maker.Length * 6 - 1) * k, x = (ui.W - word) / 2, y = ui.H / 2 - 3 * k;
        ui.Rect(new Rectangle(0, 0, ui.W, ui.H), new Color(8, 6, 8));

        float heat = 0.25f, jolt = 0;
        for (int i = 0; i < Maker.Length; i++)
        {
            float since = t - Struck(i);
            if (since < 0) continue;
            heat = MathF.Max(heat, 1 - Ease.Out(since / 0.6f));
            jolt = MathF.Max(jolt, (i == Maker.Length - 1 ? 2 : 1) * (1 - Ease.Out(since / 0.14f)));
        }
        y += (int)(U(3) * jolt * Settings.Current.CameraShake);
        for (int r = 5; r >= 1; r--) ui.Disc(new Vector2(ui.W / 2f, y + 3.5f * k), r * k * 9, new Color(170, 64, 24) * (0.025f * show * (0.6f + heat)));

        // The plate: an iron bar with a lit top edge, hammered faces and a rivet at each end.
        var plate = new Rectangle(x - 5 * k, y - 3 * k, word + 10 * k, 13 * k);
        int b = Math.Max(1, k / 4);
        ui.Rect(new Rectangle(plate.X + b, plate.Y + 2 * b, plate.Width, plate.Height), Color.Black * show);
        ui.Rect(plate, new Color(40, 38, 44) * show);
        for (int py = 0; py < 13; py++)
            for (int px = 0; px < plate.Width / k; px++)
            {
                float n = Ease.Hash(px * 31 + py * 197);
                if (n > 0.55f) ui.Rect(new Rectangle(plate.X + px * k, plate.Y + py * k, k, k), (n > 0.8f ? new Color(50, 47, 53) : new Color(34, 32, 38)) * show);
            }
        ui.Rect(new Rectangle(plate.X, plate.Y, plate.Width, b), new Color(120, 112, 112) * show);
        ui.Rect(new Rectangle(plate.X, plate.Bottom - b, plate.Width, b), new Color(16, 14, 18) * show);
        ui.Rect(new Rectangle(plate.X, plate.Y, b, plate.Height), new Color(84, 80, 84) * show);
        ui.Rect(new Rectangle(plate.Right - b, plate.Y, b, plate.Height), new Color(20, 18, 22) * show);
        foreach (int rx in new[] { plate.X + 2 * k, plate.Right - 2 * k })
        {
            ui.Disc(new Vector2(rx, plate.Center.Y + b), k * 0.8f, new Color(14, 12, 16) * show);
            ui.Disc(new Vector2(rx, plate.Center.Y), k * 0.7f, Kit.GiltDark * show);
            ui.Disc(new Vector2(rx - b / 2, plate.Center.Y - b / 2), k * 0.35f, Kit.Gilt * show);
        }
        ui.TextC("BY", ui.W / 2f, plate.Y - U(40), Kit.Gilt * Ease.InOut((t - Struck(Maker.Length - 1) - 0.2f) / 0.4f), 3); // when the work is done

        for (int i = 0; i < Maker.Length; i++) Letter(i, t - Struck(i), x + i * 6 * k, y, k, b);
        for (int i = 0; i < Maker.Length; i++)
        {
            float since = t - Struck(i);
            if (since is < 0 or > 0.7f) continue;
            float flare = 1 - Ease.Out(since / 0.18f), cx = x + (i * 6 + 2.5f) * k;
            if (flare > 0) ui.Disc(new Vector2(cx, y + 3.5f * k), 5f * k * flare, Kit.Ember * (0.25f * flare));
            Throw(cx, y + 3.5f * k, since, 200 + i, 16, 3 * k);
        }
        Hammer(t, x, y, k);
        float dark = Ease.InOut((t - MakerFade) / (MakerEnd - MakerFade - 0.1f));
        if (dark > 0) ui.Rect(new Rectangle(0, 0, ui.W, ui.H), Color.Black * dark);
    }

    /// A letter stamped into the plate: white hot, then ember, then gilt in a dark cut.
    void Letter(int i, float since, int x, int y, int k, int b)
    {
        if (since < 0) return;
        for (int row = 0; row < 7; row++)
            for (int col = 0; col < 5; col++)
            {
                if (!PixelFont.Lit(Maker[i], col, row)) continue;
                int px = x + col * k, py = y + row * k;
                ui.Rect(new Rectangle(px - b, py - b, k + 2 * b, k + 2 * b), new Color(18, 14, 16));
            }
        for (int row = 0; row < 7; row++)
            for (int col = 0; col < 5; col++)
            {
                if (!PixelFont.Lit(Maker[i], col, row)) continue;
                var cold = Color.Lerp(new Color(255, 232, 160), new Color(176, 120, 48), row / 6f);
                var hot = Color.Lerp(new Color(255, 250, 226), Kit.Ember, Ease.InOut(since / 0.5f));
                var c = Color.Lerp(hot, cold, Ease.InOut((since - 0.35f) / 0.9f));
                int px = x + col * k, py = y + row * k;
                ui.Rect(new Rectangle(px, py, k, k), c);
                if (!PixelFont.Lit(Maker[i], col, row - 1)) ui.Rect(new Rectangle(px, py, k, b), Kit.Mul(c, 0.6f)); // sunk: its top edge is in shade
                if (!PixelFont.Lit(Maker[i], col, row + 1)) ui.Rect(new Rectangle(px, py + k - b, k, b), Color.Lerp(c, Color.White, 0.4f));
            }
    }

    /// The hammer: lifts between blows and walks along the plate, then goes up out of the light.
    void Hammer(float t, int x, int y, int k)
    {
        float beat = (t - StrikeAt) / StrikeEvery;
        int last = Maker.Length - 1;
        float lift, at;
        if (beat <= 0) { at = 0; lift = 8 * MathF.Min(1, -beat * 0.8f) + 26 * Ease.InOut((-beat - 1.2f) / 2f); }
        else if (beat < last) { float f = beat % 1; at = (int)beat + Ease.InOut(f); lift = 22 * f * (1 - f); }
        else { float f = beat - last; at = last; lift = 40 * Ease.InOut((f - 0.25f) / 2.2f); }
        float fade = 1 - Ease.InOut((lift - 12) / 14);
        if (fade <= 0) return;
        int hx = x + (int)((at * 6 + 2.5f) * k), hy = y + (int)((5.5f - lift) * k);
        void Px(float ox, float oy, float w, float h, Color c) => ui.Rect(new Rectangle(hx + (int)(ox * k), hy + (int)(oy * k), (int)(w * k), (int)(h * k)), c * fade);
        Px(-1, -13, 2, 8, new Color(52, 32, 24));
        Px(-0.6f, -13, 0.8f, 8, new Color(112, 72, 46));
        Px(-4.5f, -6, 9, 6, new Color(22, 22, 28));
        Px(-4, -5.5f, 8, 5, new Color(92, 96, 110));
        Px(-4, -5.5f, 8, 1, new Color(168, 174, 188));
        Px(-4, -1.5f, 8, 1, new Color(56, 58, 70));
        Px(-1.4f, -5.5f, 2.8f, 5, new Color(74, 78, 92));
    }

    /// Moments of the mark as PNGs (title shots).
    static readonly float[] MakerShots = { 0.4f, 0.98f, 1.5f, 2.1f, 3.2f };
}
