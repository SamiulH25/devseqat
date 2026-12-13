using System.Text.Json;

namespace Ironfield;

public sealed class DialogueInterject
{
    public string Who = "";
    public Words Text = "";
}

public sealed class DialogueChoice
{
    /// What you say.
    public Words Label = "";
    public string Stance = "", Next = "", FailNext = "", Action = "", SkillCheck = "", RequiresTrait = "", SpeakerTrait = "";
    public int OpinionDelta, GoldCost, GoldGain, SkillNeed;
    /// A companion's scene: what the answer does (`Campaign.TalkVerbs`).
    public List<string> Do = new();
    public bool RequiresDuel, UseParleyPrice, HalfParleyPrice;
}

public sealed class DialogueNode
{
    public string Mood = "even";
    public Words Text = "";
    /// A companion's scene: the same turn in another manner's words (Campaign/CompanionTalk.cs).
    public Dictionary<string, string> Voices = new();
    public DialogueInterject? Interject;
    public List<DialogueChoice> Choices = new();
}

public sealed class DialogueScene
{
    public string Id = "", Context = "lord", Entry = "open", Temper = "", Mood = "", Culture = "", PartyKind = "", Breed = "";
    /// A companion's scene: what it answers to (a word's trigger, "chapter", "want", "ready"), whose it is, and which chapter.
    public string Trigger = "", Calling = "", Ambition = "";
    public int Chapter;
    public bool RequiresHostile, RequiresGrudge;
    public Dictionary<string, DialogueNode> Nodes = new();
}

/// Active state of a multi-turn conversation or pre-battle parley.
public sealed class DialogueRun
{
    public DialogueScene Scene = new();
    public string NodeId = "open", LastCheckSkill = "";
    public bool LastCheckPassed;
    public float LastCheckOdds;
    public bool Moved;
    public Character Speaker = new();
    public Party? Encounter;
    public DialogueNode? Current => Scene.Nodes.TryGetValue(NodeId, out var n) ? n : null;
}

public static class DialogueLibrary
{
    sealed class FileDto { public List<DialogueScene> Scenes = new(); }
    static readonly JsonSerializerOptions Json = new() { IncludeFields = true, PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
    static List<DialogueScene>? all;

    public static IReadOnlyList<DialogueScene> All => all ??= Load();

    static List<DialogueScene> Load()
    {
        var list = new List<DialogueScene>();
        string dir = Path.Combine(AppContext.BaseDirectory, "Data", "dialogue");
        if (!Directory.Exists(dir)) dir = Path.Combine("Data", "dialogue");
        if (!Directory.Exists(dir)) return list;
        foreach (var file in Directory.GetFiles(dir, "*.json").OrderBy(f => f, StringComparer.Ordinal))
        {
            if (Path.GetFileName(file).Equals("barks.json", StringComparison.OrdinalIgnoreCase)) continue;
            try
            {
                var dto = JsonSerializer.Deserialize<FileDto>(File.ReadAllText(file), Json);
                if (dto?.Scenes != null) list.AddRange(dto.Scenes);
            }
            catch { }
        }
        return list;
    }
}

partial class Campaign
{
    /// Pick and start a multi-turn pre-battle parley or lord dialogue scene.
    public DialogueRun? StartDialogue(Character ch, string context, Party? encounter = null)
    {
        bool hostile = encounter != null && !Meeting(encounter);
        bool grudge = encounter != null && !string.IsNullOrEmpty(GrudgeOf(encounter));
        float op = OpinionOfYou(ch);
        string mood = op >= 20 ? "warm" : op <= -20 ? "hostile" : op < 0 ? "cold" : "even";
        string culture = CultureOfCharacter(ch);
        string pKind = encounter != null ? encounter.Kind.ToString().ToLowerInvariant() : "";
        string breed = encounter?.Breed?.ToLowerInvariant() ?? "";
        var fits = DialogueLibrary.All.Where(s =>
            s.Context == context
            && (!s.RequiresHostile || hostile)
            && (!s.RequiresGrudge || grudge)
            && (s.PartyKind == "" || s.PartyKind.Equals(pKind, StringComparison.OrdinalIgnoreCase))
            && (s.Breed == "" || s.Breed.Equals(breed, StringComparison.OrdinalIgnoreCase))
            && (s.Temper == "" || ch.Traits.Contains(s.Temper))
            && (s.Mood == "" || s.Mood == mood)
            && (s.Culture == "" || s.Culture == culture)).ToList();
        if (fits.Count == 0) return null;
        int Score(DialogueScene s) => (s.RequiresGrudge ? 16 : 0) + (s.RequiresHostile ? 8 : 0)
            + (s.Breed != "" ? 4 : 0) + (s.PartyKind != "" ? 2 : 0)
            + (s.Temper != "" ? 2 : 0) + (s.Mood != "" ? 1 : 0) + (s.Culture != "" ? 1 : 0);
        int best = fits.Max(Score);
        var top = fits.Where(s => Score(s) == best).ToList();
        int seed = ch.Id != 0 ? ch.Id : encounter?.Id ?? 1;
        var scene = top[(int)((uint)Rng.Mix(seed, Day / 3) % (uint)top.Count)];
        return new DialogueRun { Scene = scene, NodeId = scene.Entry, Speaker = ch, Encounter = encounter };
    }

    /// Pick and start a multi-turn parley for any party (lords, bandits, caravans, monsters).
    public DialogueRun? StartPartyParley(Party encounter)
    {
        var ch = CharacterOf(encounter) ?? new Character
        {
            Id = encounter.Id,
            Name = encounter.Name,
            Faction = encounter.Faction,
            Culture = encounter.Companies.FirstOrDefault()?.Type.Culture ?? "common",
        };
        return StartDialogue(ch, "parley", encounter);
    }

    /// Resolve the effective gold cost of a dialogue choice.
    public int DialogueGoldCost(DialogueChoice c, Party? encounter)
    {
        if (c.UseParleyPrice && encounter != null) return Math.Max(25, ParleyPrice(encounter));
        if (c.HalfParleyPrice && encounter != null) return Math.Max(15, ParleyPrice(encounter) / 2);
        return c.GoldCost;
    }

    /// Fill standard placeholders in a dialogue node's text (including pronouns and party/price).
    public string FormatDialogueText(string text, Character ch, Party? encounter = null)
    {
        int price = encounter != null ? Math.Max(25, ParleyPrice(encounter)) : 150;
        string s = Fill(text, ch, "");
        return s
            .Replace("{he}", ch.Female ? "she" : "he")
            .Replace("{He}", ch.Female ? "She" : "He")
            .Replace("{his}", ch.Female ? "her" : "his")
            .Replace("{His}", ch.Female ? "Her" : "His")
            .Replace("{him}", ch.Female ? "her" : "him")
            .Replace("{Him}", ch.Female ? "Her" : "Him")
            .Replace("{sir}", ch.Female ? "my lady" : "sir")
            .Replace("{lord}", ch.Female ? "my lady" : "my lord")
            .Replace("{Lord}", ch.Female ? "My lady" : "My lord")
            .Replace("{party}", encounter?.Name ?? ch.Name)
            .Replace("{price}", price.ToString())
            .Replace("{halfprice}", Math.Max(15, price / 2).ToString());
    }

    /// Probability (0..1) of passing a dialogue skill check.
    public float DialogueSkillOdds(DialogueChoice c) =>
        c.SkillCheck == "" ? 1f : Math.Clamp(0.45f + (Skill(c.SkillCheck) - c.SkillNeed) * 0.015f, 0.15f, 0.95f);

    /// Check whether a dialogue choice is currently selectable (returns null if available, else reason).
    public string? CannotChooseDialogue(DialogueChoice c, Party? encounter, Character? speaker = null)
    {
        if (c.RequiresTrait != "" && !Me.Traits.Contains(c.RequiresTrait))
            return $"REQUIRES {c.RequiresTrait.ToUpperInvariant()} TRAIT.";
        if (c.SpeakerTrait != "" && speaker != null && !speaker.Traits.Contains(c.SpeakerTrait))
            return $"ONLY WORKS ON {c.SpeakerTrait.ToUpperInvariant()} CHARACTERS.";
        int cost = DialogueGoldCost(c, encounter);
        if (cost > 0 && S.Gold < cost) return $"NEED {cost} CROWNS.";
        if (c.RequiresDuel)
        {
            if (encounter == null) return "NO ENEMY FORCE TO CHALLENGE.";
            return CannotChallenge(encounter);
        }
        return null;
    }

    /// Apply a player's choice in an active multi-turn dialogue; returns any terminal action ("start_duel", "resolve_peace", "to_topics", "back_to_encounter", or "").
    public string ChooseDialogue(DialogueRun run, DialogueChoice c)
    {
        bool passed = true;
        run.LastCheckSkill = c.SkillCheck;
        if (c.SkillCheck != "")
        {
            float odds = DialogueSkillOdds(c);
            run.LastCheckOdds = odds;
            passed = Ease.Hash(run.Speaker.Id * 37 + Day * 13 + run.NodeId.Length + c.Label.All.First().Length) < odds;
        }
        run.LastCheckPassed = passed;
        if (passed && c.OpinionDelta != 0 && S.CaptainChar >= 0 && run.Speaker.Id > 0)
            Swayed(run, c.OpinionDelta, c.OpinionDelta > 0 ? "you spoke well" : "you spoke badly");
        if (!passed && S.CaptainChar >= 0 && run.Speaker.Id > 0)
            Swayed(run, -2, "you spoke badly");
        int cost = DialogueGoldCost(c, run.Encounter);
        if (passed && cost > 0 && c.Action == "resolve_peace")
            S.Gold = Math.Max(0, S.Gold - cost);
        if (passed && c.GoldGain > 0 && c.Action == "resolve_peace")
            S.Gold += c.GoldGain;
        string nextId = passed ? c.Next : (c.FailNext != "" ? c.FailNext : c.Next);
        if (!string.IsNullOrEmpty(nextId) && run.Scene.Nodes.ContainsKey(nextId))
        {
            run.NodeId = nextId;
            return "";
        }
        return c.Action;
    }

    /// Words move a lord once in ten days (either way), so a talk reopened and replayed wins nothing more.
    void Swayed(DialogueRun run, float by, string what)
    {
        string key = by > 0 ? "words" : "words_ill";
        if (run.Speaker.PartyId >= 0 || S.Characters.Contains(run.Speaker))
        {
            if (!run.Moved && Day - run.Speaker.Asked.GetValueOrDefault(key, -99) < 10) return;
            run.Moved = true;
            run.Speaker.Asked[key] = Day;
        }
        Remember(run.Speaker, Me, what, by);
    }

    /// Resolve a character's culture.
    public string CultureOfCharacter(Character ch)
    {
        if (!string.IsNullOrWhiteSpace(ch.Culture) && ch.Culture != "common") return ch.Culture;
        if (ch.Faction >= 0 && ch.Faction < S.Factions.Count && !string.IsNullOrWhiteSpace(S.Factions[ch.Faction].Culture))
            return S.Factions[ch.Faction].Culture;
        return "azure";
    }

    /// Map a character's mood/hint to an acoustic VoiceMood.
    public VoiceMood VoiceMoodOf(Character ch, string? moodHint = null) => (moodHint ?? "").ToLowerInvariant() switch
    {
        "grudge"  => VoiceMood.Grudge,
        "hostile" => VoiceMood.Hostile,
        "command" => VoiceMood.Command,
        "warm"    => VoiceMood.Warm,
        "weary"   => VoiceMood.Weary,
        _ => OpinionOfYou(ch) switch
        {
            >= 25 => VoiceMood.Warm,
            <= -20 => VoiceMood.Hostile,
            _ => VoiceMood.Even,
        },
    };
}
