using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Ironfield;

/// BattleScreen: films (docs/pre-demo/FIRST_HOUR.md). A run of shots over real battles, bars top and bottom: moving cameras, hard
/// cuts, slow motion, cues on the clock, and Alden's notes, which stop the picture on a monster and write its name across it.
/// Drawing only: the sim runs on as it would. A button held for a second skips.
partial class BattleScreen
{
    /// One shot: how long, where the camera starts (false: skip the shot), the line under it, and how the camera moves a second (turn
    /// in radians, push as a share of the distance, tilt in radians, rise in metres).
    sealed record FilmShot(float Length, Func<bool> Setup, string Line = "", float Turn = 0, float Push = 0, float Tilt = 0, float Rise = 0)
    {
        public string Speaker = "", Card = "", Under = "";
        public FilmLine? Said;
        /// A line carried over several cuts: how much of it went by before this shot, and how long the whole line is (0: this shot's).
        public float From, Whole;
        /// Joined to the shot before by a straight cut, not a dip to black.
        public bool Cut;
        /// How fast the battle runs, by seconds into the shot.
        public Func<float, float> Run = _ => 1;
        /// What the camera keeps up with, and how tightly.
        public Func<Vector2?>? Track;
        public float Grip = 6;
        /// The camera swings in from this far round (radians), and leans this far over.
        public float Whip, Roll;
        /// How unsteady the hand that holds it is.
        public float Hand;
        /// Things that happen at their second: a roar, a blow, a flash.
        public (float At, Action Do)[] Cues = Array.Empty<(float, Action)>();
        /// Alden's note on a monster: what it is called, what he wrote, when the picture stops for it, and the beast itself.
        public (string Name, string Text, float At, Func<Unit?> On, float Up)? Note;
        /// The music from here on (null: goes on as it was) and its four stems.
        public string? Music;
        public Vector4? Stems;
        public bool NoteOn(float t) => Note is { } n && t >= n.At;
    }

    List<FilmShot>? film;
    Action? filmDone;
    int filmAt;
    /// The caption now being played has been started.
    bool filmSpoke;
    const float SpeakAt = 0.45f;
    float filmT, filmRun, filmClock;
    /// How long a key or mouse button must be held to skip a film, and how long one has been.
    const float SkipHold = 1f;
    float filmHeld;
    bool filmSkipReady; // everything has been let go since the film began, so the press that brought us here does not skip it
    Vector2 filmWas;
    (float Yaw, float Pitch, float Zoom, Vector2 Focus) filmHome;
    int filmCue;
    string filmMusic = "";
    Vector4 filmStems;
    float filmRoll, filmHand, filmShift;
    /// What Alden says, rendered ahead of time off the main thread.
    Dictionary<FilmLine, Task<float[]>> filmVoices = new();
    /// How far over the ground the close shots look.
    float filmLift;
    const float FilmCut = 0.35f, FilmBars = 0.115f;
    public bool Filming => film != null;
    /// The shot now showing and seconds into it (staged captures).
    public (int Shot, float T) FilmPlace => (filmAt, filmT);
    /// How long the shot on screen lasts (the opening shots tool takes its pictures inside it).
    public float FilmLength => film != null && filmAt < film.Count ? film[filmAt].Length : 0;

    void Film(List<FilmShot> shots, Action done)
    {
        film = shots; filmDone = done; filmAt = -1; filmClock = 0; filmHeld = 0; filmSkipReady = false; filmRun = 0; contactAt = -1;
        filmMusic = ""; filmRoll = filmHand = 0;
        filmVoices = shots.Where(x => x.Said != null).Select(x => x.Said!).Distinct().ToDictionary(l => l, l => Task.Run(() => VoiceSpeech.Render(VoiceProfile.Alden, l)));
        deploying = false; intro = -1; dropIn = -1; deployFade = 0;
        paused = menuOpen = helpOpen = wheelOpen = fieldCommand = infoMode = false;
        hudHidden = true;
        filmHome = (camYaw, camPitch, zoom, camFocus);
        selected.Clear();
        kb = pkb = Inp.Keys(); ms = pms = Inp.Mouse();
        NextShot();
    }

    void NextShot()
    {
        float over = filmAt >= 0 ? Math.Clamp(filmT - film![filmAt].Length, 0, 0.1f) : 0; // what a frame ran past the cut belongs to the next shot: the cuts keep the beat
        do { filmAt++; filmLift = 0; } while (filmAt < film!.Count && !film[filmAt].Setup());
        filmT = over; filmCue = 0;
        if (filmAt >= film.Count) { EndFilm(); return; }
        var shot = film[filmAt];
        if (shot.From <= 0) filmSpoke = false;
        if (shot.Music != null) filmMusic = shot.Music;
        if (shot.Stems is Vector4 stems) filmStems = stems;
        SetCommandFilm();
        filmShift = 0; filmRoll = shot.Roll;
        if (shot.Track?.Invoke() is Vector2 at) camFocus = at;
        camYaw -= shot.Whip;
    }

    void SetCommandFilm() { command = true; blend = 1; }

    void EndFilm()
    {
        var done = filmDone;
        host.Audio?.StopVoices();
        film = null; filmDone = null; filmLift = filmRoll = filmHand = filmShift = 0; filmMusic = ""; filmVoices = new();
        hudHidden = false; pressFov = null;
        (camYaw, camPitch, zoom, camFocus) = filmHome; // the command view is where it was
        skipMouse = true;
        done?.Invoke();
    }

    bool AnyHeld => kb.GetPressedKeyCount() > 0 || ms.LeftButton == ButtonState.Pressed || ms.RightButton == ButtonState.Pressed || ms.MiddleButton == ButtonState.Pressed;

    /// Any key or mouse button held down for a moment skips a film; a tap never does.
    bool SkipHeld(float dt)
    {
        bool down = host.IsActive && AnyHeld;
        if (!down) filmSkipReady = true;
        filmHeld = down && filmSkipReady ? filmHeld + MathF.Min(dt, 0.1f) : 0;
        return filmHeld >= SkipHold;
    }

    /// One frame of a film: the battle runs on, the camera keeps moving.
    void FilmUpdate(float dt)
    {
        IsMouseVisible = false;
        filmClock += dt;
        if (SkipHeld(dt)) { EndFilm(); return; }
        var shot = film![filmAt];
        filmT += dt;
        FilmVoice(shot);
        while (filmCue < shot.Cues.Length && filmT >= shot.Cues[filmCue].At) shot.Cues[filmCue++].Do();
        bool noted = shot.NoteOn(filmT);
        float run = noted ? 0.03f : shot.Run(filmT);
        filmRun += dt;
        for (int i = 0; filmRun >= 1 / 60f; filmRun -= 1 / 60f)
        {
            if (i++ >= 4) { filmRun = 0; break; }
            if (FilmPosed) { battle.Time += 1 / 60f; FilmFlames(); continue; }
            // Slow motion steps the battle finer, so every frame is a true one.
            int steps = Math.Max(1, (int)MathF.Ceiling(run - 0.01f));
            for (int k = 0; k < steps; k++)
            {
                battle.Update(run / steps / 60f);
                if (battle.Sounds.Count > 0) { PlaySounds(); LeaveMarks(); }
            }
        }
        if ((noted || filmPlace == Place.Giant) && filmStars.TryGetValue(filmPlace, out var lead)) lead.HitFlash = 0; // nor held red by the blow it was stopped on, or by a hundred a second
        if (noted && shot.Note?.On() is { } beast) Drain(1, beast.Pos, 0.42f);
        Effects(dt * Math.Clamp(run, 0.03f, 1)); TrackArrows(); Trample(); SpectacleFrame(dt); FieldLife(dt);
        soundscapeAcc += dt;
        if (soundscapeAcc >= 0.1f) { soundscapeAcc = 0; Soundscape(); }
        float live = noted ? 0.15f : 1;
        camYaw += shot.Turn * dt * live;
        if (shot.Whip != 0) camYaw += shot.Whip * (Whipped(filmT) - Whipped(filmT - dt));
        camPitch += shot.Tilt * dt * live;
        filmLift += shot.Rise * dt * live;
        zoom *= MathF.Exp(shot.Push * dt * live);
        if (noted && filmT < shot.Note!.Value.At + 0.22f) zoom *= MathF.Exp(-dt * 1.1f); // the picture stops with a jolt toward it
        if (!noted && shot.Track?.Invoke() is Vector2 c) camFocus += (c - camFocus) * MathF.Min(1, dt * shot.Grip);
        filmRoll = shot.Roll; filmHand = shot.Hand * live;
        filmShift = noted ? (NoteLeft ? -0.34f : 0.34f) * Ease.OutCubic((filmT - shot.Note!.Value.At) / 0.22f) : 0; // the beast makes room for what is written of it
        blend = 1; frameDt = dt;
        UpdateCamera();
        if (filmT < shot.Length) return;
        NextShot();
        if (film != null) UpdateCamera(); // the first frame of a shot is already through its own lens
    }

    static float Whipped(float t) => Ease.OutCubic(Math.Max(0, t) / 0.42f);

    /// The film camera's shake: a hand that is never quite still, and the jolts of what lands near it. It grows with how far the lens stands off.
    Vector3 FilmShake()
    {
        trauma = MathF.Max(0, trauma - frameDt * 1.6f);
        float t = filmClock, hand = filmHand * zoom * 0.004f, jolt = trauma * trauma * zoom * 0.035f * Settings.Current.CameraShake;
        var sway = new Vector3(MathF.Sin(t * 2.1f) + 0.5f * MathF.Sin(t * 4.7f), 0.8f * MathF.Sin(t * 2.9f + 1), MathF.Cos(t * 1.7f) + 0.4f * MathF.Sin(t * 5.3f));
        var kick = new Vector3(MathF.Sin(t * 43), MathF.Sin(t * 57 + 1), MathF.Cos(t * 49));
        return sway * hand + kick * jolt;
    }

    /// Which way is up for the camera (a film may lean it).
    Vector3 FilmUp(Vector3 look)
    {
        if (film == null || filmRoll == 0) return Vector3.Up;
        return Vector3.Transform(Vector3.Up, Matrix.CreateFromAxisAngle(Vector3.Normalize(look), filmRoll));
    }

    /// A shot that shows (and speaks) one of Alden's lines, as long as the line needs.
    static FilmShot Say(FilmLine l, Func<bool> setup, float turn = 0, float push = 0, float tilt = 0, float rise = 0, string card = "", string under = "") =>
        new(l.Seconds, setup, l.Text, turn, push, tilt, rise) { Speaker = "SERGEANT ALDEN", Card = card, Under = under, Said = l };

    /// One line over several shots cut together: their lengths are shares of the line's.
    static IEnumerable<FilmShot> Span(FilmLine l, params FilmShot[] shots)
    {
        float all = shots.Sum(x => x.Length), from = 0;
        foreach (var x in shots)
        {
            float len = x.Length / all * l.Seconds;
            yield return x with { Length = len, Line = l.Text, Speaker = "SERGEANT ALDEN", Said = l, From = from, Whole = l.Seconds, Cut = from > 0 || x.Cut };
            from += len;
        }
    }

    /// A caption is spoken as everyone speaks here: on its speaker's instrument, a note a syllable and with what Alden feels, the whole
    /// line, done before the shot is (VoiceSpeech.cs).
    void FilmVoice(FilmShot shot)
    {
        if (filmSpoke || shot.From + filmT < (shot.Cut ? 0.15f : SpeakAt) || shot.Said == null) return;
        filmSpoke = true;
        if (host.Audio is not { } audio || Settings.Current.VoiceVolume <= 0.01f) return;
        audio.Duck(0.55f, shot.Said.Seconds * 0.7f); // the score gives way to him
        audio.SpeakPcm(filmVoices.TryGetValue(shot.Said, out var made) ? made.Result : VoiceSpeech.Render(VoiceProfile.Alden, shot.Said), priority: true);
    }

    /// The bars, the line, the dip to black between shots, and how to skip.
    void DrawFilm(Ui ui)
    {
        if (film == null || filmAt >= film.Count || Clip.NoCaptions) return;
        var shot = film[filmAt];
        bool last = filmAt == film.Count - 1;
        bool first = filmAt == 0;
        float black = shot.Cut || first ? 0 : 1 - Ease.InOut(filmT / FilmCut);
        if (filmT > shot.Length - FilmCut && !last && !film[filmAt + 1].Cut || last && filmT > shot.Length - 0.08f) black = MathF.Max(black, Ease.InOut((filmT - shot.Length + FilmCut) / FilmCut));
        if (first) black = 1 - Ease.InOut(filmT / (shot.Cut ? 0.5f : 1.4f));
        var all = new Rectangle(0, 0, ui.W, ui.H);
        ui.Vignette(0.5f);
        ui.Rect(all, Color.Black * black);
        int bar = (int)(ui.H * FilmBars);
        ui.Rect(new Rectangle(0, 0, ui.W, bar), Color.Black);
        ui.Rect(new Rectangle(0, ui.H - bar, ui.W, bar), Color.Black);
        DrawNote(ui, shot, bar);
        float into = shot.From + filmT, whole = shot.Whole > 0 ? shot.Whole : shot.Length;
        float a = MathF.Min(Ease.InOut((into - (shot.Cut ? 0.05f : 0.35f)) / 0.25f), Ease.InOut((whole - 0.1f - into) / 0.25f));
        int fs = ui.TW(shot.Line, 3) < ui.W * 0.9f ? 3 : 2;
        var lines = ui.Wrap(shot.Line, (int)(ui.W * 0.9f), fs);
        int lh = ui.U(fs == 3 ? 22 : lines.Count > 1 ? 14 : 18), label = shot.Speaker != "" ? ui.U(11) : 0, top = ui.H - bar / 2 - (lines.Count * lh + label) / 2 + label;
        if (shot.Line != "" && shot.Speaker != "") ui.TextC(shot.Speaker, ui.W / 2f, top - label, Kit.Gilt * a, 1);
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
        float hint = filmHeld > 0 || filmSkipReady && AnyHeld ? 1 : MathF.Max(Math.Clamp(1 - (filmClock - 5) / 1.5f, 0, 1) * Ease.InOut(filmClock - 1), 0);
        if (hint <= 0) return;
        ui.TextR("HOLD ANY BUTTON TO SKIP", ui.W - ui.U(18), bar / 2f - ui.U(8), (filmHeld > 0 ? Kit.Parchment : Style.Dim) * hint, 1);
        if (filmHeld <= 0) return;
        var track = new Rectangle(ui.W - ui.U(18) - ui.U(138), (int)(bar / 2f) + ui.U(4), ui.U(138), ui.U(4));
        ui.Rect(track, Kit.GiltDark * 0.4f);
        ui.Rect(new Rectangle(track.X, track.Y, (int)(track.Width * Math.Min(1, filmHeld / SkipHold)), track.Height), Kit.Gilt);
    }
}
