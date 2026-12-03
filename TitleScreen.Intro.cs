using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Ironfield;

/// TitleScreen: its entrance (docs/pre-demo/FIRST_HOUR.md). The screen is black; a blade cuts it from edge to edge and the two
/// halves part on the dusk. The sword drives in, the letters drop on it one by one, the words under them are set, and the menu
/// slides out. Coming back from a campaign only the menu slides. Any key or click ends it.
sealed partial class TitleScreen
{
    // Seconds into the entrance.
    const float CutAt = 0.7f, CutFor = 0.16f, PartAt = 0.95f, PartFor = 0.85f, SwordAt = 1.45f, SwordFor = 0.24f,
        FirstDrop = 1.95f, DropEvery = 0.15f, DropFor = 0.2f, GleamAt = 3.6f, WordsAt = 3.55f, MenuAt = 3.85f, RowEvery = 0.06f, RowFor = 0.4f, IntroEnd = 5f;
    const int Letters = 9;
    /// Where the entrance is; past its end it is over.
    float introT = IntroEnd;
    bool Entering => introT < IntroEnd;
    static float Landed(int letter) => FirstDrop + letter * DropEvery + DropFor;

    /// Play the entrance: whole, or only the menu sliding in.
    public void BeginIntro(bool whole)
    {
        if (ShotsDir != null) return;
        introT = whole && Settings.Current.Cinematics ? 0 : MenuAt;
        idle = 0;
        kb = pkb = Inp.Keys(); ms = pms = Inp.Mouse(); // the key that brought us here is not a key to skip it
        click = false;
    }

    /// A step of the entrance with its sounds; true while it is playing (the menu then waits).
    bool IntroStep(float dt)
    {
        if (!Entering) return false;
        if (ShotsDir != null) return true;
        bool press = kb.GetPressedKeys().Any(k => !pkb.IsKeyDown(k)) || click;
        if (press) { introT = IntroEnd; click = false; return false; }
        float was = introT;
        introT += dt;
        bool Cross(float t) => was < t && introT >= t;
        var audio = AudioEngine.Current;
        if (Cross(CutAt)) audio?.Play(Cue.SlashHeavy, 1);
        if (Cross(SwordAt)) audio?.Play(Cue.EquipBlade, 0.9f);
        if (Cross(SwordAt + SwordFor)) audio?.Play(Cue.ParrySteel, 0.6f);
        for (int i = 0; i < Letters; i++) if (Cross(Landed(i))) audio?.Play(i == Letters - 1 ? Cue.Crash : i % 2 == 0 ? Cue.AnvilRing : Cue.Impact, i == Letters - 1 ? 0.9f : 0.6f);
        if (Cross(GleamAt)) audio?.Play(Cue.Horn, 0.5f);
        return true;
    }

    /// How the name is knocked about by what lands on it (pixels).
    Point IntroShake()
    {
        if (!Entering || Settings.Current.CameraShake <= 0) return Point.Zero;
        float amp = 0;
        for (int i = 0; i < Letters; i++)
        {
            float since = introT - Landed(i);
            if (since >= 0) amp = MathF.Max(amp, (i == Letters - 1 ? 9 : 3) * (1 - Ease.Out(since / (i == Letters - 1 ? 0.5f : 0.16f))));
        }
        float stuck = introT - SwordAt - SwordFor;
        if (stuck >= 0) amp = MathF.Max(amp, 5 * (1 - Ease.Out(stuck / 0.25f)));
        amp *= Settings.Current.CameraShake;
        return new Point((int)(MathF.Sin(introT * 71) * U(1) * amp), (int)(MathF.Cos(introT * 89) * U(1) * amp));
    }

    /// How far above its place a letter hangs (null: not seen yet).
    int? Hang(int letter, int top)
    {
        if (!Entering) return 0;
        float t = (introT - FirstDrop - letter * DropEvery) / DropFor;
        if (t <= 0) return null;
        if (t < 1) return (int)((1 - t * t) * (top + ui.H * 0.12f));
        float b = (introT - Landed(letter)) / 0.16f; // a small hop as it strikes
        return b < 1 ? (int)(4 * b * (1 - b) * U(5)) : 0;
    }

    /// How far the sword still has to come (pixels to the left of its place).
    int SwordOff(int reach) => !Entering ? 0 : (int)((1 - Ease.OutCubic((introT - SwordAt) / SwordFor)) * reach);

    /// How far a row of the menu still has to slide (pixels to the left), and how much of the furniture round it is there.
    int RowOff(int row) => !Entering ? 0 : (int)((1 - Ease.OutBack((introT - MenuAt - row * RowEvery) / RowFor, 1.1f)) * -U(380));
    float Furniture => !Entering ? 1 : Ease.InOut((introT - MenuAt) / 0.5f);

    /// Sparks and dust thrown up where a letter has just struck the blade, and where the blade was driven home.
    void IntroSparks(int x, int baseY, int k)
    {
        if (!Entering) return;
        for (int i = 0; i < Letters; i++)
        {
            float t = introT - Landed(i);
            if (t is < 0 or > 0.7f) continue;
            float cx = x + (i * 6 + 2.5f) * k;
            float glow = 1 - Ease.Out(t / 0.22f);
            if (glow > 0) { ui.Disc(new Vector2(cx, baseY), 3.2f * k * glow, Kit.Ember * (0.22f * glow)); ui.Rect(new Rectangle((int)(cx - 3 * k), baseY - U(1), 6 * k, U(2)), new Color(255, 244, 210) * glow); }
            Throw(cx, baseY, t, i, 12, 2.5f * k);
            for (int d = 0; d < 6; d++) // dust rolling out along the blade
            {
                float side = d % 2 == 0 ? 1 : -1, run = (0.4f + Ease.Hash(i * 31 + d)) * 2.6f * k * Ease.OutCubic(t / 0.7f);
                int s = (int)(U(3) + U(4) * t / 0.7f);
                ui.Rect(new Rectangle((int)(cx + side * run) - s / 2, baseY - (int)(U(8) * t * Ease.Hash(d * 7 + i)) - s / 2, s, s), new Color(196, 170, 150) * (0.28f * (1 - t / 0.7f)));
            }
        }
        float hit = introT - SwordAt - SwordFor;
        if (hit is >= 0 and < 0.7f) Throw(x + 53 * k, baseY + U(12), hit, 77, 26, 4 * k);
        float ride = (introT - SwordAt) / SwordFor;
        if (ride is > 0 and < 1) ui.HGrad(new Rectangle(0, baseY + U(10), Math.Max(1, x + 53 * k - SwordOff(x + 60 * k)), U(5)), new Color(255, 244, 220) * 0, new Color(255, 244, 220) * 0.8f, 8);
    }

    void Throw(float cx, float cy, float t, int seed, int n, float force)
    {
        for (int s = 0; s < n; s++)
        {
            float life = 0.3f + 0.4f * Ease.Hash(seed * 53 + s);
            if (t > life) continue;
            float a = -MathF.PI * (0.08f + 0.84f * Ease.Hash(seed * 17 + s * 5)), v = force * (0.8f + 2.2f * Ease.Hash(seed * 29 + s * 11));
            float px = cx + MathF.Cos(a) * v * t * 2.4f, py = cy + MathF.Sin(a) * v * t * 2.4f + U(230) * t * t;
            int sz = Ease.Hash(s * 3 + seed) < 0.4f ? U(3) : U(2);
            ui.Rect(new Rectangle((int)px, (int)py, sz, sz), Color.Lerp(new Color(255, 250, 226), Kit.Ember, t / life) * (1 - t / life * 0.6f));
        }
    }

    /// The black the entrance begins in, and the blade that cuts it: over everything else.
    void IntroCut()
    {
        if (!Entering || introT > PartAt + PartFor) return;
        float part = Ease.InOut((introT - PartAt) / PartFor), w = ui.W, h = ui.H;
        float LineY(float x) => h * 0.62f - x / w * h * 0.24f; // the cut climbs from the left edge to the right
        int gap = (int)(part * h * 0.72f), strip = Math.Max(2, U(4));
        for (int sx = 0; sx < ui.W; sx += strip)
        {
            int cy = (int)LineY(sx + strip / 2f), top = cy - gap, bottom = cy + gap;
            if (top > 0) ui.Rect(new Rectangle(sx, 0, strip, top), Color.Black);
            if (bottom < ui.H) ui.Rect(new Rectangle(sx, bottom, strip, ui.H - bottom), Color.Black);
        }
        float cut = (introT - CutAt) / CutFor;
        if (cut <= 0) return;
        float head = MathF.Min(1, cut), fade = 1 - Ease.InOut((introT - PartAt) / (PartFor * 0.6f)), tail = Math.Clamp((introT - CutAt - CutFor) / 0.35f, 0, 1);
        for (int edge = -1; edge <= 1; edge += 2)
            for (int sx = 0; sx < (int)(w * head); sx += strip)
            {
                float along = sx / (w * head), heat = MathF.Pow(along, 2) * (1 - tail) + 0.5f * (1 - tail * 0.4f);
                int cy = (int)LineY(sx) + edge * gap, th = Math.Max(1, (int)(U(1) + U(6) * MathF.Pow(along, 6) * (1 - tail)));
                ui.Rect(new Rectangle(sx, cy - th * 2, strip, th * 4), Kit.Ember * (0.30f * heat * fade));
                ui.Rect(new Rectangle(sx, cy - th / 2, strip, th), Color.Lerp(Kit.Gilt, Color.White, heat) * Math.Clamp(heat * 1.4f, 0, 1) * fade);
            }
        if (head < 1) ui.Disc(new Vector2(w * head, LineY(w * head)), U(14), new Color(255, 250, 232) * 0.9f);
        else for (int s = 0; s < 40; s++) // sparks fall along the cut
        {
            float t = introT - CutAt - CutFor * s / 40f, life = 0.35f + 0.5f * Ease.Hash(s * 7 + 3);
            if (t < 0 || t > life) continue;
            float px = w * s / 40f + (Ease.Hash(s * 19) + 0.2f) * U(90) * t, py = LineY(w * s / 40f) + (Ease.Hash(s * 41) - 0.6f) * U(110) * t + U(260) * t * t;
            ui.Rect(new Rectangle((int)px, (int)py, U(2), U(2)), Color.Lerp(Color.White, Kit.Ember, t / life) * (1 - t / life));
        }
    }

    // ---------- left alone ----------

    float idle;
    const float IdleFilm = 75;

    /// Nobody has touched anything for a while: the opening film plays again.
    void IdleStep(float dt)
    {
        bool quiet = ms == pms && kb.GetPressedKeyCount() == 0 && !creator.Open && !quickBattle.Open && !saves.Open && !legends.Open;
        idle = quiet ? idle + dt : 0;
        if (ScreenHost.OpeningFilmEnabled && idle > IdleFilm && ShotsDir == null && Settings.Current.Cinematics && host.IsActive) { idle = 0; host.PlayFilm(); }
    }

    /// Moments of the entrance as PNGs (title shots).
    static readonly float[] IntroShots = { 0.82f, 1.25f, 1.6f, 2.52f, 3.38f, 4.05f };
}
