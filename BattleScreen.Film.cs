using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Ironfield;

/// BattleScreen: films (docs/pre-demo/FIRST_HOUR.md). A run of moving cameras over a real battle, bars top and bottom, a line of
/// text a shot: the opening film is two hosts fought by the AI; a first fight opens with a short one over its own field.
/// Drawing only: the sim runs on as it would. Enter, Space, Esc or a click skips.
partial class BattleScreen
{
    /// One shot: how long, where the camera starts (false: skip the shot), how it moves a second (turn in radians, push as a share of
    /// the distance, tilt in radians), the side it keeps up with (-1 none), and the line under it. Contact waits for the lines to meet.
    sealed record FilmShot(float Length, Func<bool> Setup, string Line, float Turn = 0, float Push = 0, float Tilt = 0, int With = -1, bool Contact = false, float Run = 1,
        bool Follow = false, string Speaker = "", string Card = "", string Under = "");

    List<FilmShot>? film;
    Action? filmDone;
    int filmAt;
    float filmT, filmRun, filmClock;
    Vector2 filmWas;
    (float Yaw, float Pitch, float Zoom, Vector2 Focus) filmHome;
    /// How far over the ground the close shots look.
    float filmLift;
    const float FilmCut = 0.35f, FilmBars = 0.115f;
    public bool Filming => film != null;
    /// The shot now showing and seconds into it (staged captures).
    public (int Shot, float T) FilmPlace => (filmAt, filmT);

    /// The camera on a side's line, `ahead` metres before its middle, turned `turn` from the way to the enemy.
    bool FilmAim(int team, float ahead, float turn, float pitch2, float dist)
    {
        var d = battle.Centroid(1 - team) - battle.Centroid(team);
        if (d.LengthSquared() < 1) return false;
        return Aim(battle.Centroid(team) + Vector2.Normalize(d) * ahead, MathF.Atan2(d.Y, d.X) + turn, pitch2, dist, 34);
    }

    void Film(List<FilmShot> shots, Action done)
    {
        film = shots; filmDone = done; filmAt = -1; filmClock = 0; filmRun = 0; contactAt = -1;
        deploying = false; intro = -1; dropIn = -1; deployFade = 0;
        paused = menuOpen = helpOpen = wheelOpen = fieldCommand = infoMode = false;
        hudHidden = true;
        filmHome = (camYaw, camPitch, zoom, camFocus);
        selected.Clear();
        kb = pkb = Keyboard.GetState(); ms = pms = Mouse.GetState();
        NextShot();
    }

    void NextShot()
    {
        do { filmAt++; filmLift = 0; } while (filmAt < film!.Count && !film[filmAt].Setup());
        filmT = 0;
        if (filmAt >= film.Count) { EndFilm(); return; }
        SetCommandFilm();
        filmWas = film[filmAt].With >= 0 ? battle.Centroid(film[filmAt].With) : Vector2.Zero;
    }

    void SetCommandFilm() { command = true; blend = 1; }

    void EndFilm()
    {
        var done = filmDone;
        film = null; filmDone = null; filmLift = 0;
        hudHidden = false; pressFov = null;
        (camYaw, camPitch, zoom, camFocus) = filmHome; // the command view is where it was
        skipMouse = true;
        done?.Invoke();
    }

    /// One frame of a film: the battle runs on, the camera keeps moving.
    void FilmUpdate(float dt)
    {
        IsMouseVisible = false;
        filmClock += dt;
        bool skip = filmClock > 0.4f && (Pressed(Keys.Enter) || Pressed(Keys.Escape) || Pressed(Keys.Space) || LmbPressed);
        if (skip) { EndFilm(); return; }
        var shot = film![filmAt];
        filmT += dt;
        if (contactAt < 0) { int near = 0; foreach (var u in battle.Units) if (!u.Dead && u.EnemyDist < 2.5f) near++; if (near >= 30) contactAt = battle.Time; }
        filmRun += dt * (shot.Contact && contactAt < 0 && filmT > shot.Length - 1 ? 3 : shot.Run);
        for (int i = 0; filmRun >= 1 / 60f; filmRun -= 1 / 60f)
        {
            if (i++ >= 4) { filmRun = 0; break; }
            if (FilmPosed) { battle.Time += 1 / 60f; FilmFlames(); continue; }
            battle.Update(1 / 60f);
            if (battle.Sounds.Count > 0) { PlaySounds(); LeaveMarks(); }
        }
        Effects(dt); TrackArrows(); Trample(); SpectacleFrame(dt); FieldLife(dt);
        soundscapeAcc += dt;
        if (soundscapeAcc >= 0.1f) { soundscapeAcc = 0; Soundscape(); }
        camYaw += shot.Turn * dt;
        camPitch += shot.Tilt * dt;
        zoom *= MathF.Exp(shot.Push * dt);
        if (shot.With >= 0) { var c = battle.Centroid(shot.With); camFocus += c - filmWas; filmWas = c; }
        if (shot.Follow) camFocus += (battle.Player.Pos - camFocus) * MathF.Min(1, dt * 6);
        blend = 1; frameDt = dt;
        UpdateCamera();
        bool wait = shot.Contact && contactAt < 0 && filmT < shot.Length + 14;
        if (filmT >= shot.Length && !wait) NextShot();
    }

    /// The bars, the line, the dip to black between shots, and how to skip.
    void DrawFilm(Ui ui)
    {
        if (film == null || filmAt >= film.Count) return;
        var shot = film[filmAt];
        bool last = filmAt == film.Count - 1;
        float black = 1 - Ease.InOut(filmT / FilmCut);
        if (filmT > shot.Length - FilmCut && !(shot.Contact && contactAt < 0)) black = MathF.Max(black, Ease.InOut((filmT - shot.Length + FilmCut) / FilmCut));
        if (filmAt == 0) black = MathF.Max(black, 1 - Ease.InOut(filmT / 1.4f));
        var all = new Rectangle(0, 0, ui.W, ui.H);
        ui.Vignette(0.5f);
        ui.Rect(all, Color.Black * black);
        int bar = (int)(ui.H * FilmBars);
        ui.Rect(new Rectangle(0, 0, ui.W, bar), Color.Black);
        ui.Rect(new Rectangle(0, ui.H - bar, ui.W, bar), Color.Black);
        float a = MathF.Min(Ease.InOut((filmT - 0.4f) / 0.5f), Ease.InOut((shot.Length - 0.2f - filmT) / 0.4f));
        if (shot.Contact && contactAt < 0) a = Ease.InOut((filmT - 0.4f) / 0.5f);
        int fs = ui.TW(shot.Line, 3) < ui.W * 0.9f ? 3 : 2;
        var lines = ui.Wrap(shot.Line, (int)(ui.W * (fs == 2 ? 0.6f : 0.9f)), fs);
        int lh = ui.U(fs == 3 ? 22 : 18), top = ui.H - bar / 2 - (lines.Count * lh - ui.U(3)) / 2 + (shot.Speaker != "" ? ui.U(6) : 0);
        if (shot.Speaker != "") ui.TextC(shot.Speaker, ui.W / 2f, top - ui.U(13), Kit.Gilt * a, 1);
        for (int i = 0; i < lines.Count; i++) ui.TextC(lines[i], ui.W / 2f, top + i * lh, (last ? Kit.Gilt : Kit.Parchment) * a, fs);
        // Where and when we are, over the first seconds of a new place.
        float card = MathF.Min(Ease.InOut((filmT - 0.3f) / 0.5f), Ease.InOut((3.6f - filmT) / 0.6f));
        if (card > 0 && (shot.Card != "" || shot.Under != ""))
        {
            int cy = bar + ui.U(26);
            ui.HGrad(new Rectangle(ui.W / 2 - ui.U(260), cy - ui.U(10), ui.U(260), ui.U(58)), Color.Black * 0, Color.Black * (0.55f * card), 5);
            ui.HGrad(new Rectangle(ui.W / 2, cy - ui.U(10), ui.U(260), ui.U(58)), Color.Black * (0.55f * card), Color.Black * 0, 5);
            if (shot.Card != "") ui.TextC(shot.Card, ui.W / 2f, cy, Kit.Parchment * card, 2);
            ui.TextC(shot.Under, ui.W / 2f, cy + (shot.Card != "" ? ui.U(20) : ui.U(8)), Kit.Gilt * card, 3);
        }
        float hint = Math.Clamp(1 - (filmClock - 4) / 1.5f, 0, 1) * Ease.InOut(filmClock - 1);
        if (hint > 0) ui.TextR("ENTER: SKIP", ui.W - ui.U(14), bar / 2f - ui.U(4), Style.Dim * hint, 1);
    }
}
