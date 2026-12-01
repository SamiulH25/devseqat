namespace Ironfield;

/// `--sounds dir [filter]`: writes synthesised cues, ambient beds and stereo music scores as 44.1 kHz WAV files.
static class SoundDump
{
    public static void Run(string dir, string? filter = null)
    {
        Directory.CreateDirectory(dir);
        bool Match(string name) => string.IsNullOrEmpty(filter) || name.Contains(filter, StringComparison.OrdinalIgnoreCase);
        var gap = Synth.Buf(0.35f);
        int wrote = 0;

        foreach (Cue c in Enum.GetValues<Cue>())
        {
            string tag = $"cue-{c.ToString().ToLowerInvariant()}";
            if (!Match(tag)) continue;
            var v = AudioAssets.LoadCue(c) ?? Synth.Cues(c);
            var parts = v.SelectMany(b => new[] { b, gap }).ToList();
            if (Synth.InWorld(c)) parts.AddRange(v.Select(Synth.Far).SelectMany(b => new[] { b, gap }));
            WriteMono(Path.Combine(dir, $"{tag}.wav"), parts.SelectMany(b => b).ToArray());
            wrote++;
        }

        foreach (Bed bed in Enum.GetValues<Bed>())
        {
            string tag = $"bed-{bed.ToString().ToLowerInvariant()}";
            if (!Match(tag)) continue;
            var b = AudioAssets.LoadBed(bed) ?? Synth.MakeBed(bed);
            WriteMono(Path.Combine(dir, $"{tag}.wav"), b.Concat(b).ToArray());
            wrote++;
        }

        var bank = AudioBank.Shared;
        ReadOnlySpan<float> fullStems = stackalloc float[] { 1f, 1f, 1f, 1f };
        foreach (var score in MusicLibrary.All.Values.OrderBy(s => s.Id, StringComparer.Ordinal))
        {
            string tag = $"score-{score.Id}";
            if (!Match(tag) && !Match(score.Id)) continue;
            WriteStereo(Path.Combine(dir, $"{tag}.wav"), score.RenderFullStereo(bank, Synth.Rate, fullStems));
            wrote++;
        }

        foreach (var id in Synth.Pieces)
        {
            if (MusicLibrary.Has(id)) continue;
            string tag = $"music-{id}";
            if (!Match(tag)) continue;
            WriteMono(Path.Combine(dir, $"{tag}.wav"), Synth.Piece(id));
            wrote++;
        }

        foreach (var (culture, sample) in new[] {
            ("northern", "No ransom today—only blood and iron!"),
            ("azure",    "Shields tight! Hold the ridge, boys!"),
            ("crimson",  "Shall we discuss coin, or must we draw steel?"),
            ("southern", "Well met, friend! Sit by the fire."),
            ("steppe",   "Step forward! Let both hosts watch!"),
            ("league",   "Fair coin for fair steel, captain."),
            ("order",    "Three days without bread... still, we hold."),
            ("bandit",   "Your purse or your throat, captain. Choose quick!"),
        })
        {
            foreach (var (kind, noble, woman) in new[] { ("noble", true, false), ("lady", true, true), ("man", false, false), ("woman", false, true) })
            {
                string tag = $"speech-{culture}-{kind}";
                if (!Match(tag)) continue;
                WriteMono(Path.Combine(dir, $"{tag}.wav"), VoiceSpeech.Render(VoiceProfile.ForRegion(culture, noble, woman), sample), VoiceSpeech.DefaultRate);
                wrote++;
            }
        }

        foreach (var mood in Enum.GetValues<VoiceMood>()) // one man, one line, every mood: it must stay one man
        {
            string tag = $"speech-mood-{mood.ToString().ToLowerInvariant()}";
            if (!Match(tag)) continue;
            WriteMono(Path.Combine(dir, $"{tag}.wav"), VoiceSpeech.Render(VoiceProfile.Alden, "All morning they killed us. Hold the line, captain!", mood), VoiceSpeech.DefaultRate);
            wrote++;
        }

        int said = 0;
        foreach (var line in AldenLines.Opening.Concat(AldenLines.FirstFight))
        {
            string tag = $"speech-alden-{++said:00}";
            if (!Match(tag)) continue;
            var pcm = VoiceSpeech.Render(VoiceProfile.Alden, line);
            WriteMono(Path.Combine(dir, $"{tag}.wav"), pcm, VoiceSpeech.DefaultRate);
            Console.WriteLine($"{tag} {pcm.Length / (float)VoiceSpeech.DefaultRate:0.0} s {line.Mood}>{line.Then} {line.Text}");
            wrote++;
        }

        Console.WriteLine($"wrote {wrote} sound files to {dir}");
    }

    static void WriteMono(string path, float[] s, int rate = Synth.Rate)
    {
        using var w = new BinaryWriter(File.Create(path));
        int bytes = s.Length * 2;
        w.Write("RIFF"u8); w.Write(36 + bytes); w.Write("WAVE"u8);
        w.Write("fmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1);
        w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
        w.Write("data"u8); w.Write(bytes);
        foreach (var v in s) w.Write((short)(Math.Clamp(v, -1, 1) * 32000));
    }

    static void WriteStereo(string path, float[] interleavedStereo)
    {
        using var w = new BinaryWriter(File.Create(path));
        int bytes = interleavedStereo.Length * 2;
        w.Write("RIFF"u8); w.Write(36 + bytes); w.Write("WAVE"u8);
        w.Write("fmt "u8); w.Write(16); w.Write((short)1); w.Write((short)2);
        w.Write(Synth.Rate); w.Write(Synth.Rate * 4); w.Write((short)4); w.Write((short)16);
        w.Write("data"u8); w.Write(bytes);
        foreach (var v in interleavedStereo) w.Write((short)(Math.Clamp(v, -1, 1) * 32000));
    }
}
