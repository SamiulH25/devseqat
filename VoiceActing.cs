namespace Ironfield;

/// One line of a film: what is said, how long its shot is, how the first sentence is spoken and how the rest are.
public sealed record FilmLine(float Seconds, string Text, VoiceMood Mood, VoiceMood Then);

/// Spoken lines that carry feeling, on the instruments of `AudioBank` (the opening film and the first fight's). `VoiceSpeech` speaks
/// small talk: even, a note or two a word. Here a man speaks a note a syllable, sentence by sentence, each with its own contour,
/// and the notes are bent as a voice is. Grief is slow and minor, falls through the sentence, sags and shakes at its end. Rage starts
/// low, beats on one note, climbs and breaks off, with a brass edge and a rasp. Warm is a man enjoying his own story: quick, in a
/// major key, bouncing on the stressed words and cocked up at the end. Headless and deterministic.
public static class VoiceActing
{
    const int Rate = VoiceSpeech.DefaultRate;
    static readonly int[] Minor = { 0, 2, 3, 5, 7, 8, 10, 12, 14, 15 };

    static readonly int[] Major = { 0, 2, 4, 5, 7, 9, 11, 12, 14, 16 };

    public static List<string> Sentences(string text)
    {
        var all = new List<string>();
        int from = 0;
        for (int i = 0; i < text.Length; i++)
            if (text[i] is '.' or '!' or '?' && (i + 1 == text.Length || text[i + 1] == ' '))
            {
                all.Add(text[from..(i + 1)].Trim());
                from = i + 1;
            }
        if (text[from..].Trim() is { Length: > 0 } rest) all.Add(rest);
        return all;
    }

    static int Syllables(string word)
    {
        int n = 0;
        bool was = false;
        foreach (char c in word.ToLowerInvariant())
        {
            bool v = "aeiouy".Contains(c);
            if (v && !was) n++;
            was = v;
        }
        string low = word.ToLowerInvariant().TrimEnd('.', ',', '!', '?');
        if (n > 1 && (low.EndsWith('e') || low.EndsWith("ed") && !low.EndsWith("ted") && !low.EndsWith("ded"))) n--;
        return Math.Max(1, n);
    }

    public static float[] Render(VoiceProfile who, FilmLine line)
    {
        var parts = new List<float[]>();
        var starts = new List<int>();
        int at = 0, end = 0;
        var said = Sentences(line.Text);
        for (int i = 0; i < said.Count; i++)
        {
            var mood = i == 0 ? line.Mood : line.Then;
            var (pcm, voiced) = Sentence(who, said[i], mood, i, i == said.Count - 1);
            parts.Add(pcm); starts.Add(at);
            end = Math.Max(end, at + pcm.Length);
            at += voiced + (int)(Rate * (mood == VoiceMood.Rage ? 0.16f : 0.34f)); // he gets his breath back
        }
        var all = new float[end];
        for (int i = 0; i < parts.Count; i++)
            for (int k = 0; k < parts[i].Length; k++) all[starts[i] + k] += parts[i][k];
        for (int k = 0; k < all.Length; k++) all[k] = MathF.Tanh(all[k] * 1.05f) * 0.95f;
        return all;
    }

    /// One sentence, and how many samples of it are voiced (the rest is ringing off).
    static (float[] Pcm, int Voiced) Sentence(VoiceProfile who, string text, VoiceMood mood, int index, bool last)
    {
        var bank = AudioBank.Shared;
        bool rage = mood == VoiceMood.Rage, grief = mood == VoiceMood.Grief, bitter = mood == VoiceMood.Grudge, jolly = mood == VoiceMood.Warm;
        int root = VoiceProfile.RegionScale(who.Culture).RootMidi + who.SemitoneOffset + (grief ? -2 : 0);
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        int total = words.Sum(Syllables), n = 0;
        var notes = new List<(int Midi, double At, double Dur, float Vel, bool Hit)>();
        double t = 0.02;
        for (int w = 0; w < words.Length; w++)
        {
            int count = Syllables(words[w]);
            for (int k = 0; k < count; k++, n++)
            {
                float x = total <= 1 ? 1 : n / (float)(total - 1);
                bool final = n == total - 1, stress = k == 0 && words[w].Length >= 4 || final;
                int h = Math.Abs(Rng.Mix(who.Seed, Rng.Of(words[w].ToLowerInvariant()), index * 31 + k)) % 3;
                int deg;
                double dur;
                float vel;
                if (rage)
                {
                    deg = final ? 4 : (int)MathF.Round(5.5f * x * x) + (stress ? 2 : 0); // hammers low, climbs, drops hard on the last
                    dur = final ? 0.42 : stress ? 0.16 : 0.105;
                    vel = (stress ? 1.12f : 0.8f) + 0.12f * x;
                }
                else if (grief)
                {
                    deg = final ? 0 : Math.Max(0, (int)MathF.Round(5 * (1 - x)) + (stress ? 1 : 0) - (h == 0 ? 1 : 0)); // falls all the way
                    dur = final ? 0.75 : stress ? 0.25 : 0.165;
                    vel = (stress ? 0.64f : 0.48f) - 0.14f * x;
                }
                else if (bitter)
                {
                    deg = final ? 0 : (stress ? 2 : 1) + (h == 0 ? -1 : 0); // flat, through the teeth, with the weight on the hard words
                    dur = final ? 0.48 : stress ? 0.2 : 0.12;
                    vel = stress ? 0.92f : 0.58f;
                }
                else if (jolly)
                {
                    deg = final ? 4 : (stress ? 3 + h : 1 + h % 2) + (n % 2 == 0 ? 0 : 1);
                    dur = final ? 0.34 : stress ? 0.155 : 0.105;
                    vel = stress ? 0.92f : 0.62f;
                }
                else
                {
                    deg = final ? 1 : 2 + (stress ? 1 : 0) + h - 1;
                    dur = final ? 0.4 : stress ? 0.19 : 0.135;
                    vel = stress ? 0.7f : 0.52f;
                }
                notes.Add((root + (jolly ? Major : Minor)[Math.Clamp(deg, 0, Minor.Length - 1)], t, dur, vel, stress));
                t += dur + (rage ? 0.022 : 0.012);
            }
            t += words[w].EndsWith(',') ? grief ? 0.26 : 0.17 : rage ? 0.026 : 0.045;
        }
        double voiced = t;
        int frames = (int)((t + 0.7) * Rate);
        var stereo = new float[frames * 2];
        string body = bank.HasVoice(who.Instrument) ? who.Instrument : "bassoon";
        foreach (var e in notes)
        {
            bank.RenderNoteSlice(stereo, frames, Rate, 0, body, e.Midi, e.At, e.Dur, MathF.Min(1.2f, e.Vel), rage ? 0.8f : 0.7f, 0, null);
            if (grief) bank.RenderNoteSlice(stereo, frames, Rate, 0, "cello_solo", e.Midi, e.At, e.Dur + 0.05, e.Vel, 0.75f, 0, null);
            if (rage || bitter) bank.RenderNoteSlice(stereo, frames, Rate, 0, "trombone_muted", e.Midi - (rage ? 0 : 12), e.At, e.Dur, MathF.Min(1.2f, e.Vel), rage ? 0.75f : 0.4f, 0, null);
            if (rage && e.Hit) bank.RenderNoteSlice(stereo, frames, Rate, 0, "low_brass", e.Midi - 12, e.At, e.Dur * 0.8, 1, 0.45f, 0, null);
        }
        var mono = new float[frames];
        for (int i = 0; i < frames; i++) mono[i] = 0.5f * (stereo[i * 2] + stereo[i * 2 + 1]);

        // Bend it as a throat does: a sag and a shake as grief gets the better of him, a shout that overshoots and cracks.
        var bent = new float[frames];
        double pos = 0;
        var (_, lastAt, lastDur, _, _) = notes[^1];
        float peak = 0.001f;
        for (int i = 0; i < frames; i++)
        {
            double s = i / (double)Rate;
            float through = (float)Math.Clamp(s / voiced, 0, 1), held = (float)Math.Clamp((s - lastAt) / lastDur, 0, 1.3);
            double semis;
            float amp = 1;
            if (grief)
            {
                float shake = 0.15f + 0.85f * through;
                semis = -1.7 * held * held + 0.24 * shake * Math.Sin(Math.Tau * 5.3 * s);
                amp = 1 - 0.34f * shake * (0.5f + 0.5f * MathF.Sin((float)(Math.Tau * 5.3 * s) + 0.8f));
            }
            else if (rage)
            {
                semis = held > 0 ? 1.1 * Math.Exp(-held * 7) - 2.4 * held * held : 0.12 * Math.Sin(Math.Tau * 7.1 * s);
                amp = 0.82f + 0.18f * MathF.Sin((float)(Math.Tau * 31 * s)); // the rasp
            }
            else semis = bitter ? -0.9 * held : jolly ? 0.7 * held + 0.10 * Math.Sin(Math.Tau * 5.6 * s) : -0.4 * held;
            int p = (int)pos;
            float v = p + 1 < frames ? mono[p] + (mono[p + 1] - mono[p]) * (float)(pos - p) : 0;
            pos += Math.Pow(2, semis / 12);
            bent[i] = v * amp;
            peak = MathF.Max(peak, MathF.Abs(bent[i]));
        }
        // How loud he is belongs to the feeling: it is not levelled out between sentences.
        float loud = (rage ? 0.95f : bitter ? 0.62f : grief ? 0.5f : jolly ? 0.72f : 0.55f) / peak, drive = rage ? 2.6f : bitter ? 1.5f : 1;
        for (int i = 0; i < frames; i++)
        {
            float v = bent[i] * loud;
            bent[i] = drive > 1 ? MathF.Tanh(v * drive) / MathF.Tanh(drive) * (rage ? 0.9f : 0.62f) : v;
            int left = frames - i;
            if (left < 400) bent[i] *= left / 400f;
        }
        return (bent, (int)(voiced * Rate));
    }
}

/// What Sergeant Alden says in the films (docs/pre-demo/FIRST_HOUR.md): an old soldier who has seen everything in the country that
/// bites, enjoys telling it, and shouts when it matters. Plain sentences; Orrin's pronouns are never given.
public static class AldenLines
{
    const VoiceMood Warm = VoiceMood.Warm, Rage = VoiceMood.Rage, Dry = VoiceMood.Even, Bitter = VoiceMood.Grudge, Grief = VoiceMood.Grief;

    public static readonly FilmLine[] Opening =
    {
        new(3.44f, "RULE ONE OF SOLDIERING, CAPTAIN.", Warm, Warm),
        new(4.92f, "DON'T STAND IN FRONT OF THE STONEBACK!", Rage, Rage),
        new(4.4f, "SIT DOWN. THERE ARE MORE RULES, AND THERE'S SOUP.", Dry, Warm),
        new(3.93f, "SEVEN REALMS, AND NO TWO OF THEM CAN SHARE A FENCE.", Warm, Warm),
        new(7.87f, "THEY QUARREL, THEY PAY US, AND WE RIDE!", Rage, Rage),
        new(3.93f, "IF THEY HIDE BEHIND A WALL, WE CHARGE EXTRA.", Warm, Warm),
        new(4.43f, "THEN THE SUN GOES DOWN, AND THE ODD JOBS COME IN.", Dry, Dry),
        new(3.93f, "KOBS STEAL YOUR CHICKENS.", Warm, Warm),
        new(4.43f, "CRAG-WYRMS STEAL YOUR COWS.", Warm, Warm),
        new(4.43f, "A BROOD-WIDOW STEALS THE WHOLE VILLAGE.", Warm, Warm),
        new(5.9f, "THE DEAD DON'T STEAL A THING. THEY ONLY WANT COMPANY.", Dry, Dry),
        new(3.93f, "SO WE HIRE SINGERS WHO CALL DOWN THE LIGHTNING!", Warm, Warm),
        new(4.43f, "AND KNIGHTS WHOSE SWORDS CATCH FIRE!", Rage, Rage),
        new(4.92f, "AND IF A THING IS TOO BIG FOR ONE MAN TO HIT...", Dry, Dry),
        new(7.87f, "WE ALL HIT IT AT ONCE!", Rage, Rage),
        new(5.0f, "OLD CAPTAIN ORRIN GOT RICH AND BOUGHT A VINEYARD.", Warm, Warm),
        new(4.7f, "SO THERE'S A SWORD GOING SPARE, AND SIXTY FOOLS WITH IT.", Warm, Warm),
        new(4.9f, "IT'S YOURS. NOW, WHAT WAS RULE ONE?", Dry, Warm),
    };

    public static readonly FilmLine[] FirstFight =
    {
        new(6.3f, "RED-CAP BANDITS BURNED A MILL HERE LAST NIGHT. THE MILLER WAS STILL INSIDE!", Bitter, Rage),
        new(6.5f, "LOOK AT THEM, CAPTAIN. HALF HAVE NEVER SEEN A MAN KILLED.", Bitter, Grief),
        new(7.6f, "I LOST ONE CAPTAIN TO A VINEYARD. I WON'T LOSE ONE TO BANDITS! STAY BY ME.", Dry, Rage),
    };
}
