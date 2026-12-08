namespace Ironfield;

/// How a line is spoken (docs/VOICE.md). It changes the delivery only: never the instrument, the scale or the sample.
public enum VoiceMood { Even, Warm, Hostile, Command, Weary, Grudge, Grief, Rage }

/// A person's voice, theirs for life (docs/VOICE.md): the instrument, the note they speak from, their pace and how lively they are.
/// It is made from who they are (people, birth, sex, id, temper) and never from what they feel, their rank or what they are saying.
/// Pure data + math (no MonoGame graphics), so headless tests and --sounds use it directly.
public readonly record struct VoiceProfile(string Culture, string Instrument, int Root, float Tempo, float Span, int Seed)
{
    /// The instruments of one people, each with the note a man speaks from on it. Nobody else has them: you hear where someone is from.
    /// A noblewoman has her people's noble instrument, higher.
    public sealed record Cast((string Id, int Root) Noble, (string Id, int Root) Man, (string Id, int Root) Woman);

    public static readonly Dictionary<string, Cast> Casts = new()
    {
        ["azure"]    = new(("say_horn", 45),      ("say_cellos", 47),     ("say_cellos", 57)),
        ["northern"] = new(("nyckelharpa", 47),   ("say_trombone", 43),   ("say_trombone", 57)),
        ["crimson"]  = new(("say_violin", 53),    ("say_violas", 48),     ("say_violas", 57)),
        ["southern"] = new(("say_oboe", 52),      ("say_clarinet", 50),   ("say_clarinet", 57)),
        ["steppe"]   = new(("morin_khuur", 44),   ("say_bass", 45),       ("say_bass", 57)),
        ["league"]   = new(("say_trumpet", 52),   ("say_recorder", 50),   ("say_recorder", 60)),
        ["order"]    = new(("say_organ", 46),     ("say_tuba", 43),       ("say_tuba", 55)),
        ["bandit"]   = new(("shawm", 50),       ("shawm", 50),          ("shawm", 57)),
    };

    /// Alden alone speaks on this (a test keeps it out of the casts).
    public const string AldenInstrument = "say_bassoon";

    /// The peoples who have a homeland (no outlaws): who a person of no stated people may belong to.
    static readonly string[] Homelands = { "azure", "northern", "crimson", "southern", "steppe", "league", "order" };

    public static string NormalizeCulture(string? culture)
    {
        if (string.IsNullOrWhiteSpace(culture)) return "azure";
        string c = culture.ToLowerInvariant();
        if (c.StartsWith("bandit")) return "bandit";
        if (c.StartsWith("northern") || c.Contains("skar") || c.Contains("fjord") || c.Contains("holt")) return "northern";
        if (c.StartsWith("crimson") || c.Contains("vespra") || c.Contains("crag")) return "crimson";
        if (c.StartsWith("southern") || c.Contains("qadir") || c.Contains("rimal") || c.Contains("maren")) return "southern";
        if (c.StartsWith("steppe") || c.Contains("naryn") || c.Contains("horde")) return "steppe";
        if (c.StartsWith("league") || c.Contains("brine")) return "league";
        if (c.StartsWith("order") || c.Contains("tarn")) return "order";
        return "azure";
    }

    /// The scale a people speaks in, whatever they feel.
    public static int[] ScaleOf(string culture) => NormalizeCulture(culture) switch
    {
        "northern" => new[] { 0, 2, 3, 5, 7, 9, 10 },   // Dorian
        "crimson"  => new[] { 0, 2, 3, 5, 7, 8, 11 },   // harmonic minor
        "southern" => new[] { 0, 1, 4, 5, 7, 8, 10 },   // Hijaz
        "steppe"   => new[] { 0, 2, 5, 7, 9 },          // pentatonic
        "league"   => new[] { 0, 2, 4, 7, 9, 11 },      // folk
        "order"    => new[] { 0, 1, 3, 5, 7, 8, 10 },   // Phrygian
        "bandit"   => new[] { 0, 3, 5, 6, 7, 10 },      // blues
        _          => new[] { 0, 2, 4, 5, 7, 9, 10 },   // Mixolydian
    };

    /// A temper (a lord's trait, a soldier's nature, a companion's manner) shows in the pace and the liveliness, all life long.
    static (float Pace, float Span) TemperOf(string temper) => temper switch
    {
        "Grim" or "Brooding" or "Cruel" => (0.94f, 0.82f),
        "Gruff" or "Steady" or "Cautious" or "Loyal" => (0.96f, 0.88f),
        "Pious" or "Devout" or "Gentle" => (0.95f, 0.94f),
        "Merry" or "Sly" or "Wry" or "Fickle" or "Greedy" => (1.06f, 1.18f),
        "Bold" or "Blunt" or "Reckless" => (1.08f, 1.06f),
        "Proud" or "Courtly" or "Ambitious" => (0.96f, 1.1f),
        _ => (1f, 1f),
    };

    static VoiceProfile Make(string culture, bool noble, bool woman, string temper, int seed)
    {
        string c = NormalizeCulture(culture);
        var cast = Casts[c];
        var (id, root) = noble ? cast.Noble : woman ? cast.Woman : cast.Man;
        if (noble && woman) root += 9;
        uint h = (uint)Rng.Mix(seed, 71, 5);
        var (pace, span) = TemperOf(temper);
        return new VoiceProfile(c, id, root + (int)(h % 7) - 3, pace * (0.96f + (h >> 4 & 15) * (0.08f / 15f)), span, seed);
    }

    /// A lord, a kinsman, a companion, anyone met face to face. One who rose from the ranks keeps the voice he had there.
    public static VoiceProfile ForCharacter(Character ch)
    {
        if (ch.Ranks is Soldier m) return ForSoldier(m.Id, m.People != "" ? m.People : ch.Culture, m.Nature);
        string c = string.IsNullOrWhiteSpace(ch.Culture) || ch.Culture == "common" ? Homelands[(int)((uint)ch.Id % (uint)Homelands.Length)] : ch.Culture;
        bool noble = ch.Calling == "" && ch.Role == "" && ch.Manner == "" && ch.Kind is not ("companion" or "wanderer" or "mage");
        return Make(c, noble, ch.Female, ch.Traits.FirstOrDefault(t => TemperOf(t) != (1f, 1f)) ?? "", Rng.Mix(ch.Id, 17, 71));
    }

    /// A named man of the ranks: private, sergeant or your companion later, always the same.
    public static VoiceProfile ForSoldier(int soldierId, string people, string nature) =>
        Make(people, false, false, nature, Rng.Mix(soldierId, 47, 131));

    /// A man in a battle, or null for one who has no speech (a beast, the dead). Named men, companions and the enemy lord bring the voice
    /// they have on the map; anyone else has one for the battle.
    public static VoiceProfile? ForUnit(Unit u, BattleOptions o)
    {
        if (u.Type.Wild || u.Type.Huge || u.Type.Look.Beast) return null;
        if (u.IsLeader && u.Team == 1 && o.EnemyVoice is VoiceProfile lord) return lord;
        var k = u.Home?.Company ?? u.Squad?.Company;
        if (u.Hero && k?.HeroVoice is VoiceProfile hero) return hero;
        string own = u.Team == 1 && o.Band != "" ? "bandit" : u.Type.Culture;
        if (u.SoldierId != 0 && k?.Named?.FirstOrDefault(m => m.Id == u.SoldierId) is NamedSpec m) return ForSoldier(m.Id, m.People != "" ? m.People : own, m.Nature);
        if (own == "common") own = CultureOfColours(o.Palette[Math.Clamp(u.Team, 0, 1)]);
        return Make(own, own != "bandit" && (u.IsLeader || u.Hero), u.Type.Look.Woman, "", Rng.Mix(u.Index, u.Team, 29));
    }

    /// A levy of no people of its own speaks as the army it stands in: its colours say whose (3 = outlaws).
    static string CultureOfColours(int palette) => palette == 3 ? "bandit" : Factions.All.FirstOrDefault(f => f.Palette == palette)?.Culture ?? "azure";

    /// Sergeant Alden, who tells the opening and teaches the first fight: an old dry bassoon.
    public static readonly VoiceProfile Alden = new("azure", AldenInstrument, 45, 1f, 1f, 4411);

    /// A typical voice of a people (`--sounds`, tests).
    public static VoiceProfile ForRegion(string culture, bool noble = true, bool woman = false, int seed = 1) => Make(culture, noble, woman, "", seed);
}
