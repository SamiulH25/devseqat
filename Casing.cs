using System.Text;

namespace Ironfield;

/// Sentences read in mixed case (docs/UI_REDESIGN.md): the interface's strings are written in capitals, which suits headings
/// and buttons; a sentence is turned into sentence case as it is drawn, with the world's names and the keys kept.
static class Casing
{
    static readonly Dictionary<string, string> cache = new();
    static List<string> names = new();

    /// Words that stay as keys or numerals.
    static readonly HashSet<string> Keep = new()
    {
        "I", "II", "III", "IV", "V", "VI", "VII", "LMB", "RMB", "MMB", "WASD", "ENTER", "ESC", "TAB", "SHIFT", "CTRL", "ALT",
        "W/S", "A/D", "Q/E", "RMB-DRAG", "LMB-DRAG", "F1", "F2", "F5", "F8", "F9", "XP", "HP", "FPS",
    };

    /// The names to keep capitalised: realms, places, people and companies of the campaign now open.
    public static void Learn(IEnumerable<string> found)
    {
        var next = found.Where(n => !string.IsNullOrWhiteSpace(n) && !n.Equals("you", StringComparison.OrdinalIgnoreCase)).Distinct().OrderByDescending(n => n.Length).ToList();
        if (next.SequenceEqual(names)) return;
        names = next;
        cache.Clear();
    }

    /// A line the font should draw: sentences (four words or more ending in a stop) in sentence case, the rest as written.
    public static string Line(string s) => IsSentence(s) ? Sentence(s) : s.Contains(" . ") ? s.Replace(" . ", "  ·  ") : s;

    static bool IsSentence(string s)
    {
        var end = s.TrimEnd('"');
        if (s.Length < 12 || end.Length == 0 || end[^1] is not ('.' or '!' or '?') || s.EndsWith("..", StringComparison.Ordinal)) return false;
        int spaces = 0;
        foreach (char c in s) { if (char.IsLower(c)) return false; if (c == ' ') spaces++; }
        return spaces >= 3;
    }

    /// Capitals to sentence case. Text that already has small letters is left alone.
    public static string Sentence(string s)
    {
        if (cache.TryGetValue(s, out var done)) return done;
        if (s.Any(char.IsLower)) return s;
        var b = new StringBuilder(s.Length);
        bool start = true;
        foreach (var word in s.Replace(" . ", "  ·  ").Split(' '))
        {
            if (b.Length > 0) b.Append(' ');
            var bare = word.Trim('.', ',', ':', ';', '!', '?', '(', ')', '"', '\'');
            if (Keep.Contains(bare) || bare.Length == 1 && bare != "A") b.Append(word);
            else
            {
                var low = word.ToLowerInvariant();
                int i = 0;
                while (i < low.Length && !char.IsLetter(low[i])) i++;
                if (start && i < low.Length) low = low[..i] + char.ToUpperInvariant(low[i]) + low[(i + 1)..];
                b.Append(low);
            }
            if (bare.Length > 0) start = word[^1] is '.' or '!' or '?';
        }
        foreach (var n in names)
            for (int at = 0; at < b.Length; )
            {
                int i = b.ToString().IndexOf(n, at, StringComparison.OrdinalIgnoreCase);
                if (i < 0) break;
                bool whole = (i == 0 || !char.IsLetter(b[i - 1])) && (i + n.Length >= b.Length || !char.IsLetter(b[i + n.Length]));
                if (whole) for (int k = 0; k < n.Length; k++) if (char.IsUpper(n[k])) b[i + k] = char.ToUpperInvariant(b[i + k]);
                at = i + n.Length;
            }
        if (cache.Count > 4000) cache.Clear();
        return cache[s] = b.ToString();
    }
}
