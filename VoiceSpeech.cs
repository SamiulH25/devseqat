namespace Ironfield;

/// The one renderer of speech (docs/VOICE.md): films, talk and battle barks. A line is spoken on one instrument, a note a syllable, as
/// a run of short bent notes off one recorded sample, so a speaker sounds like one throat from the first word to the last.
/// What he feels moves his pace, stress, loudness, melody and breath, as it does a voice. Headless and deterministic.
public static class VoiceSpeech
{
    public const int DefaultRate = 22050;

    /// A mood as delivery. Pace multiplies speed; Lift is semitones (never more than 2); Span widens the melody; Fall is how far it sinks
    /// through a sentence (scale degrees; below 0 it climbs); Land bends the last note (semitones); Loud and Stress are levels; Hold is how
    /// much of a syllable sounds (short = clipped); Breath is the pause between sentences; Shake is vibrato (semitones); Edge is brightness 0-1.
    readonly record struct Delivery(float Pace, float Lift, float Span, float Fall, float Land, float Loud, float Stress, float Hold, float Breath, float Shake, float Edge);

    static Delivery Of(VoiceMood m) => m switch
    {
        VoiceMood.Warm    => new(1.10f,  0.6f, 1.15f,  1.0f,  0.5f, 0.66f, 1.35f, 0.82f, 0.27f, 0.10f, 0.62f),
        VoiceMood.Hostile => new(0.96f, -0.8f, 0.70f,  1.2f, -1.0f, 0.74f, 1.45f, 0.74f, 0.30f, 0.00f, 0.85f),
        VoiceMood.Command => new(1.12f,  1.0f, 0.90f,  0.4f, -0.8f, 0.86f, 1.40f, 0.72f, 0.20f, 0.00f, 0.90f),
        VoiceMood.Weary   => new(0.82f, -1.2f, 0.65f,  2.0f, -0.9f, 0.46f, 1.15f, 0.92f, 0.42f, 0.08f, 0.35f),
        VoiceMood.Grudge  => new(0.94f, -0.8f, 0.60f,  0.8f, -0.9f, 0.66f, 1.55f, 0.80f, 0.34f, 0.00f, 0.75f),
        VoiceMood.Grief   => new(0.74f, -1.0f, 0.80f,  3.0f, -1.5f, 0.42f, 1.15f, 0.96f, 0.45f, 0.22f, 0.30f),
        VoiceMood.Rage    => new(1.18f,  2.0f, 1.25f, -1.0f, -1.6f, 1.00f, 1.50f, 0.70f, 0.17f, 0.00f, 1.00f),
        _                 => new(1.00f,  0.0f, 0.95f,  1.4f, -0.5f, 0.58f, 1.30f, 0.80f, 0.32f, 0.05f, 0.55f),
    };

    readonly record struct Note(double At, double Dur, double From, double To, double Land, float Vel, bool Final);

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
        string low = word.ToLowerInvariant().Trim('.', ',', '!', '?', ';', ':', '"', '\'', '—', '-');
        if (!low.Any(char.IsLetterOrDigit)) return 0;
        int n = 0;
        bool was = false;
        foreach (char c in low)
        {
            bool v = "aeiouy".Contains(c);
            if (v && !was) n++;
            was = v;
        }
        if (n > 1 && (low.EndsWith('e') && !low.EndsWith("le") || low.EndsWith("ed") && !low.EndsWith("ted") && !low.EndsWith("ded"))) n--;
        return Math.Max(1, n);
    }

    /// What is said aloud of a long line: whole sentences up to about `maxWords` words, or the first one up to a comma near there.
    public static string Opening(string text, int maxWords)
    {
        static int Count(string s) => s.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
        text = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (Count(text) <= maxWords) return text;
        string said = "";
        foreach (var s in Sentences(text))
        {
            if (said != "" && Count(said) + Count(s) > maxWords) break;
            said += (said == "" ? "" : " ") + s;
        }
        var words = said.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length <= maxWords) return said;
        int cut = maxWords;
        for (int i = maxWords; i >= Math.Max(3, maxWords / 2); i--)
            if (words[i - 1][^1] is ',' or ';' or ':') { cut = i; break; }
        return string.Join(' ', words.Take(cut)).TrimEnd(',', ';', ':') + ".";
    }

    /// A line in one mood, the opening of it if it is long.
    public static float[] Render(VoiceProfile who, string text, VoiceMood mood = VoiceMood.Even, int maxWords = 18, int rate = DefaultRate) =>
        string.IsNullOrWhiteSpace(text) ? Array.Empty<float>() : Render(who, Opening(text, maxWords), mood, mood, rate);

    /// A film's line, whole.
    public static float[] Render(VoiceProfile who, FilmLine line) => Render(who, line.Text, line.Mood, line.Then, DefaultRate);

    static float[] Render(VoiceProfile who, string text, VoiceMood first, VoiceMood then, int rate)
    {
        var bank = AudioBank.Shared;
        var voice = bank.Get(who.Instrument) ?? bank.Get("lute")!;
        // Angry, he plays the same instrument harder (buzz, tremolo, full blow), where it has such a recording.
        var hot = bank.Get(who.Instrument + "_hot") ?? voice;
        if (Math.Abs(ZoneFor(hot, who.Root).RootMidi - (who.Root + 4)) > 10) hot = voice; // out of its range it squeaks (a high voice on the buzzing trombone)
        var throats = new List<Throat>();
        var said = Sentences(text).Where(s => s.Split(' ').Any(w => Syllables(w) > 0)).ToList();
        if (said.Count == 0) return Array.Empty<float>();
        var notes = new List<(Note N, Delivery D)>();
        double t = 0.02;
        for (int i = 0; i < said.Count; i++)
        {
            var d = Of(i == 0 ? first : then);
            t = Plan(who, said[i], d, i, t, notes);
            var throat = ThroatOf((i == 0 ? first : then) is VoiceMood.Rage or VoiceMood.Hostile or VoiceMood.Grudge ? hot : voice, who.Root);
            while (throats.Count < notes.Count) throats.Add(throat);
            if (i < said.Count - 1) t += d.Breath / who.Tempo;
        }
        var pcm = new float[(int)((t + 0.35) * rate)];
        for (int i = 0; i < notes.Count; i++) Sound(pcm, rate, throats[i], notes[i].N, notes[i].D);
        float peak = pcm.Max(MathF.Abs);
        if (peak > 0.95f) for (int i = 0; i < pcm.Length; i++) pcm[i] *= 0.95f / peak;
        return pcm;
    }

    /// Lay a sentence's syllables out from `t`; returns when it ends.
    static double Plan(VoiceProfile who, string text, Delivery d, int index, double t, List<(Note, Delivery)> notes)
    {
        var scale = VoiceProfile.ScaleOf(who.Culture);
        double Pitch(double deg)
        {
            int k = (int)Math.Round(deg), oct = (int)Math.Floor(k / (double)scale.Length);
            return who.Root + d.Lift + 12 * oct + scale[k - oct * scale.Length];
        }
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(w => Syllables(w) > 0).ToList();
        int total = words.Sum(Syllables), n = 0;
        bool asks = text.EndsWith('?'), shouts = text.EndsWith('!'), trails = text.EndsWith("...");
        float pace = who.Tempo * d.Pace, span = who.Span * d.Span;
        double top = scale.Length * 0.5, last = Pitch(2); // he speaks around the middle of his scale, and comes home at the end
        foreach (string w in words)
        {
            int count = Syllables(w);
            int letters = w.Count(char.IsLetter);
            bool comma = w[^1] is ',' or ';' or ':' or '—' || w.Contains('—');
            for (int k = 0; k < count; k++, n++)
            {
                float x = total <= 1 ? 1 : n / (float)(total - 1);
                bool final = n == total - 1, stress = k == 0 && letters >= 4 || final;
                int h = (int)((uint)Rng.Mix(who.Seed, Rng.Of(w.ToLowerInvariant()), index * 31 + k) % 3) - 1;
                double deg = top * 0.5 + (stress ? 1.5 : 0.3) * span + h * 0.7 * span - d.Fall * (x - 0.35);
                double dur = (stress ? 0.198 : 0.140) * (1 + 0.1 * h * (stress ? 0.5 : 1)) / pace;
                double land = stress ? -0.35 : 0;
                if (final)
                {
                    deg = asks ? top + 1.5 : trails ? 1 : shouts && d.Fall < 0.6f ? top * 0.75 : 0;
                    land = asks ? 1.8 : d.Land;
                    dur *= trails ? 1.9 : d.Pace < 0.9f ? 1.8 : 1.45;
                }
                else if (comma && k == count - 1) { deg = 2; land = 0.6; dur *= 1.25; }
                deg = Math.Clamp(deg, -1, scale.Length);
                double to = Pitch(deg), from = k > 0 ? last + (to - last) * 0.6 : to + Math.Clamp(last - to, -1.5, 1.5) * 0.35; // a word is one gesture
                float vel = d.Loud * (stress ? 1 : 1 / d.Stress) * (1.04f - 0.16f * x);
                notes.Add((new Note(t, dur, from, to, land, vel, final), d));
                last = to + land;
                t += dur;
            }
            t += n == total ? 0 : (comma ? 0.14 : 0.018) / pace;
        }
        return t;
    }

    // ---------- the throat ----------

    /// The one recorded sample a person speaks from, where its sound really begins and how loud it is.
    sealed record Throat(AudioBank.Zone Zone, bool Plucked, double Onset, float Gain, float Release);

    static readonly System.Collections.Concurrent.ConcurrentDictionary<(AudioBank.Voice, int), Throat> throats = new();

    /// The zone nearest the middle of his range: he never leaves it, since each zone is another recording and sounds like another man.
    static AudioBank.Zone ZoneFor(AudioBank.Voice v, int root) => v.Zones.MinBy(z => Math.Abs(z.RootMidi - (root + 4)))!;

    static Throat ThroatOf(AudioBank.Voice v, int root) => throats.GetOrAdd((v, root), _ =>
    {
        var z = ZoneFor(v, root);
        float peak = z.Samples.Max(MathF.Abs);
        int at = Array.FindIndex(z.Samples, s => MathF.Abs(s) > peak * 0.4f); // a slow bow or choir is joined once it speaks
        int onset = Math.Max(0, at - (int)(z.SampleRate * 0.012)), until = Math.Min(z.Samples.Length, onset + z.SampleRate / 5);
        double sq = 0;
        for (int i = onset; i < until; i++) sq += z.Samples[i] * z.Samples[i];
        float rms = MathF.Max(0.02f, MathF.Sqrt((float)(sq / Math.Max(1, until - onset))));
        return new Throat(z, v.Zones[0].LoopEnd == 0, onset, 0.43f / rms, Math.Clamp(v.Release * 0.4f, 0.045f, 0.09f));
    });

    static void Sound(float[] dst, int rate, Throat who, Note n, Delivery d)
    {
        var z = who.Zone;
        double hold = n.Final ? n.Dur : n.Dur * d.Hold, rel = who.Plucked ? 0.11 : who.Release;
        float atk = 0.016f - 0.010f * d.Edge;
        int from = (int)(n.At * rate), len = Math.Min(dst.Length - from, (int)((hold + rel) * rate));
        double pos = who.Onset, tune = z.SampleRate / (double)rate;
        bool looped = z.LoopEnd > z.LoopStart + 8;
        // Softer is darker, as a throat is: a gentle low pass opens with the effort.
        float open = Math.Clamp(0.22f + 0.55f * d.Edge + 0.2f * (n.Vel - 0.6f), 0.15f, 0.95f), low = 0;
        for (int i = 0; i < len; i++)
        {
            double s = i / (double)rate, x = Math.Min(1, s / hold);
            double glide = Math.Min(1, s / 0.055);
            double midi = n.From + (n.To - n.From) * glide * (2 - glide) + n.Land * x * x + d.Shake * Math.Sin(Math.Tau * 5.2 * (n.At + s)) * Math.Min(1, s * 8);
            float env = MathF.Min(1, (float)(s / atk));
            if (!who.Plucked) env *= 1 - 0.28f * (float)x; // a syllable opens and closes
            if (s > hold) { float r = 1 - (float)((s - hold) / rel); env *= r * r; }
            float v = AudioBank.Sample(z, looped, pos);
            low += (v - low) * open;
            dst[from + i] += low * env * n.Vel * who.Gain;
            pos += tune * Math.Pow(2, (midi - z.RootMidi) / 12);
            if (!looped && pos >= z.Samples.Length - 3) break;
        }
    }
}
