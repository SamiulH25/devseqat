using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ironfield;

/// A line of event text (docs/pre-demo/EVENTS.md): a plain string, or one version a realm, as its speaker's people say it.
[JsonConverter(typeof(WordsConverter))]
public sealed class Words
{
    /// The seven voices, in the order the data writes them.
    public static readonly string[] Realms = { "brevon", "vespra", "skar", "qadir", "naryn", "brinemere", "tarn" };
    /// The realm culture ids (Data/factions.json) each voice belongs to.
    static readonly Dictionary<string, string> ByCulture = new()
    { ["azure"] = "brevon", ["crimson"] = "vespra", ["northern"] = "skar", ["southern"] = "qadir", ["steppe"] = "naryn", ["league"] = "brinemere", ["order"] = "tarn" };

    public readonly Dictionary<string, string> Voices = new();
    public string Plain = "";
    public static implicit operator Words(string plain) => new() { Plain = plain };

    /// Seven versions written in code, in `Realms` order.
    public static Words Of(params string[] lines)
    {
        var w = new Words();
        for (int i = 0; i < Realms.Length; i++) w.Voices[Realms[i]] = lines[i];
        return w;
    }

    public bool Empty => Plain == "" && Voices.Count == 0;
    public IEnumerable<string> All => Voices.Count > 0 ? Voices.Values : new[] { Plain };

    /// As a people would say it (a culture or subculture id); the plain line, or Brevon's, when it has no version.
    public string In(string culture) => Voices.Count == 0 ? Plain
        : ByCulture.TryGetValue(Factions.PeopleOf(culture), out var r) && Voices.TryGetValue(r, out var line) ? line : Voices.Values.First();
}

sealed class WordsConverter : JsonConverter<Words>
{
    public override Words Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String) return reader.GetString()!;
        var w = new Words();
        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            string key = reader.GetString()!;
            reader.Read();
            w.Voices[key] = reader.GetString()!;
        }
        return w;
    }

    public override void Write(Utf8JsonWriter writer, Words value, JsonSerializerOptions options) => throw new NotSupportedException();
}
