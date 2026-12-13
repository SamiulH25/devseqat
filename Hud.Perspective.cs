using Microsoft.Xna.Framework;

namespace Ironfield;

/// Hud: which view you fight in and the key that changes it (bottom centre, always there), a word on the change, and in first
/// person the side a blow on you came from. Drawing only.
sealed partial class Hud
{
    public bool FirstPersonPicked;
    public List<BattleScreen.Hurt>? Wounds;
    string perspectiveWhy = "";
    float perspectiveAt = -9;
    bool perspectiveShown;
    string hudModeText = "";
    float hudModeAt = -9;

    /// The view changed (or could not: why).
    public void PerspectiveNote(string why) { perspectiveWhy = why; perspectiveAt = Ironfield.Ui.Now; }

    /// The fight HUD mode was cycled (F6): show a clean 2-second toast.
    public void HudModeNote(string label) { hudModeText = label; hudModeAt = Ironfield.Ui.Now; }

    void HudModeChip()
    {
        if (Deploying || WheelOpen || CapWheelOpen || hudModeText == "") return;
        float age = Ironfield.Ui.Now - hudModeAt;
        if (age < 0f || age > 2.2f) return;
        float a = age < 0.12f ? age / 0.12f : age > 1.6f ? (2.2f - age) / 0.6f : 1f;
        string key = Ctl.First(Act.ToggleHud);
        string msg = $"{key}  {hudModeText}";
        int w = TW(msg, 1) + U(20), h = U(18);
        var r = new Rectangle((W - w) / 2, H - U(118), w, h);
        Rect(r, new Color(12, 14, 18) * (0.82f * a));
        Frame(r, Kit.Gilt * (0.85f * a), U(1));
        TextC(msg, W / 2f, r.Y + U(5), Kit.Parchment * a, 1);
    }

    /// Bottom centre: the key as a keycap, then both views, the one you are in lit. The first seconds of a fight, and whenever it
    /// changes, it glows and says the other way to do it.
    void PerspectiveChip()
    {
        if (Deploying || !B.Player.Active || WheelOpen || CapWheelOpen) { return; }
        if (!perspectiveShown) { perspectiveShown = true; perspectiveAt = Ironfield.Ui.Now; perspectiveWhy = ""; }
        if (Settings.Current.HideControlHints && perspectiveWhy == "") return; // only a refusal says anything with the hints off
        float age = Ironfield.Ui.Now - perspectiveAt, glow = Math.Clamp((4.5f - age) / 0.8f, 0, 1);
        if (age > 5) return; // said once; it comes back when you change the view
        string key = Ctl.First(Act.CameraView);
        const string third = "3RD PERSON", first = "1ST PERSON";
        int h = U(22), kw = Math.Max(U(24), TW(key, 2) + U(12)), seg = TW(third, 1) + U(34), w = kw + seg * 2 + U(8);
        int x = (W - w) / 2, y = H - h - U(74); // above the arm chips
        float dim = 0.86f + 0.14f * glow;
        Rect(new Rectangle(x - U(3), y - U(3), w + U(6), h + U(6)), new Color(12, 14, 18) * (0.66f * dim));
        Frame(new Rectangle(x - U(3), y - U(3), w + U(6), h + U(6)), Color.Lerp(Kit.GiltDark, Gold, glow) * (0.8f * dim), U(1));
        var cap = new Rectangle(x, y, kw, h);
        Rect(new Rectangle(cap.X, cap.Y + U(2), cap.Width, cap.Height), Kit.GiltDark * dim);
        Rect(new Rectangle(cap.X, cap.Y, cap.Width, cap.Height - U(2)), Color.Lerp(Kit.Gilt, Color.White, 0.35f * glow * (0.5f + 0.5f * MathF.Sin(Ironfield.Ui.Now * 6))) * dim);
        TextC(key, cap.Center.X, cap.Y + U(3), Kit.IronDark, 2);
        for (int i = 0; i < 2; i++)
        {
            bool on = i == 1 == FirstPersonPicked;
            var r = new Rectangle(x + kw + U(5) + i * (seg + U(3)), y, seg, h);
            Rect(r, on ? Kit.Mul(Gold, 0.34f) * 0.9f : Color.Black * 0.35f);
            if (on) Rect(new Rectangle(r.X, r.Bottom - U(2), r.Width, U(2)), Gold * dim);
            var c = on ? Color.Lerp(Gold, Color.White, 0.45f) : Style.Text * 0.75f;
            kit.Icon(i == 1 ? "eye" : "shield", r.X + U(8), r.Y + U(7), c, 1);
            Text(i == 1 ? first : third, r.X + U(23), r.Y + U(7), c, 1);
        }
        if (glow <= 0) return;
        string s = perspectiveWhy != "" ? perspectiveWhy
            : FirstPersonPicked ? $"PRESS {key} OR SCROLL OUT FOR THIRD PERSON" : $"PRESS {key} OR SCROLL ALL THE WAY IN FOR FIRST PERSON";
        int size = 1, pw = TW(s, size) + U(20), ph = U(10 + 8 * size);
        var plate = new Rectangle((W - pw) / 2, y - ph - U(9), pw, ph);
        Rect(plate, new Color(12, 14, 18) * (0.82f * glow));
        Rect(new Rectangle(plate.X, plate.Bottom - U(2), plate.Width, U(2)), Gold * glow);
        TextC(s, W / 2f, plate.Y + U(5), (perspectiveWhy != "" ? Warn : Kit.Parchment) * glow, size);
    }

    /// First person: an arc round the reticle on the side a blow came from, kept on it as you turn.
    void WoundMarks()
    {
        if (Wounds == null) return;
        var p = B.Player;
        var c = new Vector2(W / 2f, H / 2f);
        foreach (var w in Wounds)
        {
            float k = Math.Clamp(1 - (Ironfield.Ui.Now - w.At) / 1.2f, 0, 1);
            var d = w.From - p.Pos;
            if (d.LengthSquared() < 1e-4f) continue;
            float a = MathHelper.WrapAngle(MathF.Atan2(d.Y, d.X) - CamYaw) - MathHelper.PiOver2; // ahead is up
            float half = 0.20f + 0.16f * w.Hard, rad = U(66);
            Vector2 P(float t, float r) => c + new Vector2(MathF.Cos(a + t), MathF.Sin(a + t)) * r;
            const int n = 9;
            for (int i = 0; i < n; i++)
            {
                float t0 = MathHelper.Lerp(-half, half, i / (float)n), t1 = MathHelper.Lerp(-half, half, (i + 1) / (float)n);
                float thick = U(2 + 6 * w.Hard) * MathF.Cos((t0 + t1) / 2 / half * 1.3f);
                Line(P(t0, rad), P(t1, rad), Color.Black * (0.5f * k), thick + U(2));
                Line(P(t0, rad), P(t1, rad), Color.Lerp(Bad, new Color(255, 120, 90), k) * k, thick);
            }
        }
    }
}
