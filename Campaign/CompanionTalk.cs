using System.Text.Json;

namespace Ironfield;

/// One thing a companion may say: a topic, his manner ("" = anyone's), and what must be true (`Campaign.CompanionWhens`).
public sealed class CompanionLine
{
    public string Topic = "", Manner = "", When = "", Text = "";
}

/// Data/dialogue/companions.json: the lines companions say, beside the scenes `DialogueLibrary` loads from it.
public static class CompanionLines
{
    sealed class FileDto { public List<CompanionLine> Lines = new(); }
    static List<CompanionLine>? all;
    public static IReadOnlyList<CompanionLine> All => all ??= Load();

    static List<CompanionLine> Load()
    {
        string path = new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() }.Select(d => Path.Combine(d, "Data", "dialogue", "companions.json")).FirstOrDefault(File.Exists)
            ?? throw new FileNotFoundException("companion lines not found");
        var opts = new JsonSerializerOptions { IncludeFields = true, PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        return JsonSerializer.Deserialize<FileDto>(File.ReadAllText(path), opts)!.Lines;
    }
}

/// Talking with your companions in the camp (docs/COMPANIONS.md): what you may ask, what each answers in his own manner, the
/// scenes he comes to you with (a word), the three chapters of his past, his ambition, and what your answers do.
public sealed partial class Campaign
{
    static Dictionary<string, string[]>? whens; // made when first asked for: Tastes and Ambitions are another file's statics
    public static Dictionary<string, string[]> CompanionWhens => whens ??= new()
    {
        ["greet"] = new[] { "", "high", "low", "friend" },
        ["fare"] = new[] { "", "hurt", "high", "low" },
        ["men"] = new[] { "", "hungry", "unpaid", "won", "lost" },
        ["other"] = new[] { "", "sworn", "clash" },
        ["dead"] = new[] { "" },
        ["loves"] = Tastes, ["loathes"] = Tastes, ["hope"] = Ambitions,
    };

    /// What sends a companion to you, besides a chapter of his past ("chapter").
    public static readonly string[] WordTriggers = { "first", "won", "lost", "wounded", "brother_fell", "fell", "quarrel", "hungry", "unpaid", "low", "fraying", "leaving", "student", "named", "friend", "rob", "sell_prisoners", "flame", "want", "ready" };

    /// Player-initiated campfire conversations available anytime with a companion in camp.
    public static readonly string[] ChatTriggers = { "chat_drink", "chat_past", "chat_road", "chat_spar", "chat_comrades", "chat_counsel" };

    /// What an answer may do: bond, opinion (of you), spirits, other_spirits, cohesion (his company's, or all), xp, food, command,
    /// vow:word, mention (the man the word is about), peace / side_him / side_other (a quarrel), stay (he will not leave yet),
    /// told (his ambition), fulfil (give it him), tie (friends swear sooner), leave (home for six days).
    public static readonly string[] TalkVerbs = { "bond", "opinion", "spirits", "other_spirits", "cohesion", "cohesion_all", "xp", "food", "command", "vow", "mention", "peace", "side_him", "side_other", "stay", "told", "fulfil", "tie", "leave" };

    static string Nl(int n, string one, string? many = null) => $"{n} {(n == 1 ? one : many ?? one + "s")}";

    /// The other he would speak of: a sworn brother, else whom he has fought beside most, else whom he quarrels with.
    Character? OtherOf(Character k) =>
        Companions.FirstOrDefault(o => o.Id == k.Sworn) ?? Companions.Where(o => o != k).OrderByDescending(o => Clash(o, k)).ThenByDescending(o => k.Together.GetValueOrDefault(o.Id)).ThenBy(o => o.Id).FirstOrDefault();

    /// What you may ask him now. Closer companions answer more.
    public IEnumerable<(string Id, string Label)> TopicsForCompanion(Character k)
    {
        yield return ("fare", "HOW DO YOU FARE?");
        yield return ("counsel", "YOUR COUNSEL?");
        yield return ("men", "HOW ARE THE MEN?");
        if (OtherOf(k) is Character o) yield return ("other", "WHAT OF " + o.Name.Split(' ')[^1].ToUpperInvariant() + "?");
        if (BondLevel(k) >= 1) { yield return ("loves", "WHAT GLADDENS YOU?"); yield return ("loathes", "WHAT WEARS ON YOU?"); }
        if (k.AmbitionTold > 0) yield return ("hope", "AND YOUR HOPES?");
        if (S.Characters.Any(d => d.Kind == "companion" && d.Dead && (d.Together.ContainsKey(k.Id) || k.Together.ContainsKey(d.Id)))) yield return ("dead", "WHOM DO YOU MISS?");
    }

    string CompanionWhen(Character k, string topic) => topic switch
    {
        "greet" => k.Spirits >= 5 ? "high" : k.Spirits <= -4 ? "low" : BondLevel(k) >= 3 ? "friend" : "",
        "fare" => S.Hours < k.WoundedUntil ? "hurt" : k.Spirits >= 4 ? "high" : k.Spirits <= -3 ? "low" : "",
        "men" => LedBy(k) is CompanyRecord co && CampState(co) is var st && CompanionWhens["men"].Contains(st) ? st : "",
        "other" => OtherOf(k) is Character o ? (o.Id == k.Sworn ? "sworn" : Clash(o, k) ? "clash" : "") : "",
        "loves" => k.Loves, "loathes" => k.Loathes, "hope" => k.Ambition,
        _ => "",
    };

    /// What he says on a topic: his own manner's line for what is true now, the same all day.
    public string CompanionSays(Character k, string topic)
    {
        if (topic == "counsel") return Counsel(k);
        string when = CompanionWhen(k, topic);
        var fits = CompanionLines.All.Where(l => l.Topic == topic && (l.Manner == "" || l.Manner == k.Manner) && (l.When == "" || l.When == when)).ToList();
        if (fits.Count == 0) return "";
        int Score(CompanionLine l) => (l.When != "" ? 2 : 0) + (l.Manner != "" ? 1 : 0);
        int best = fits.Max(Score);
        var top = fits.Where(l => Score(l) == best).ToList();
        return CompanionFill(top[(int)((uint)Rng.Mix(k.Id, Day) % (uint)top.Count)].Text, k);
    }

    /// Counsel by his role: what is true, and what he would do about it.
    string Counsel(Character k)
    {
        float days = Player.Food;
        switch (k.Role)
        {
            case "Quartermaster":
                return days < 4 ? $"{days:0} days of food left. Buy before you march, captain." : S.Gold < 200 ? $"Food for {days:0} days, and {S.Gold:0} crowns to buy more. Find us a paying quarrel." : $"Food for {days:0} days. We can go where you like.";
            case "Surgeon":
                return Player.Wounded == 0 ? "Nobody on the pallets. Enjoy it." : $"{Nl(Player.Wounded, "man", "men")} on the pallets. {(HasBuff("poultices") ? "The poultices are working." : "A few days in a town would mend half of them.")}";
            case "Scout":
                var foe = S.Parties.Where(p => !p.Down && p != Player && Hostile(Player, p)).OrderBy(p => Microsoft.Xna.Framework.Vector2.Distance(p.Pos, Player.Pos)).FirstOrDefault();
                return foe == null ? "Not a hostile track for days around." : $"{foe.Name}, {Nl(foe.Men, "man", "men")}, to the {Bearing(Player.Pos, foe.Pos)}. {(Rules.Strength(foe) > Rules.Strength(Player) ? "I would not meet them in the open." : "We could take them.")}";
            case "Drillmaster":
                var ready = Player.Companies.Select(c => (c, n: c.Ready)).OrderByDescending(x => x.n).FirstOrDefault();
                var raw = Player.Companies.OrderBy(c => c.Cohesion).FirstOrDefault();
                return ready.n > 0 ? $"{Nl(ready.n, "man", "men")} of {ready.c.Name} {(ready.n == 1 ? "is" : "are")} ready for better arms. Do not make them wait." : raw != null ? $"{raw.Name} is the loosest company we have. Rest them, or win something small." : "Give me men and I will give you counsel.";
            case "Steward":
                var sour = Fiefs.OrderByDescending(s => s.Unrest).FirstOrDefault();
                return sour != null ? (sour.Unrest >= 40 ? $"{sour.Name} is restless. Lower its taxes, or leave someone there to keep it." : $"Your lands are quiet. {S.Gold:0} crowns in the chest.") : S.UnpaidWeeks > 0 ? "The men are owed wages. Nothing else I could say matters more." : $"{S.Gold:0} crowns in the chest, and no land to fill it. Think on land, captain.";
            default:
                return MoodOfCamp() == CampMood.Lost ? "Rest them. Beaten men need a day." : "Keep the men fed and close together. The rest is luck.";
        }
    }

    /// The holes in companion lines and scenes: the dialogue's own, then {other} {company} {story} {man} {fallen} {role}.
    public string CompanionFill(string text, Character k)
    {
        var on = k.Word != "" && k.WordOn >= 0 ? CharacterById(k.WordOn) : null;
        string s = FormatDialogueText(text.Replace("{other}", (on ?? OtherOf(k))?.Name ?? "the others"), k);
        if (!s.Contains('{')) return s;
        return s.Replace("{company}", LedBy(k)?.Name ?? "the company").Replace("{story}", StoryOf(k)).Replace("{role}", k.Role.ToLowerInvariant())
            .Replace("{man}", LivingMan(k.WordOn)?.Name ?? (k.Student != 0 ? LivingMan(k.Student)?.Name : null) ?? "the lad")
            .Replace("{fallen}", on?.Name ?? S.Characters.Where(d => d.Kind == "companion" && d.Dead).OrderByDescending(d => d.DiedDay).FirstOrDefault()?.Name ?? "the dead")
            .Replace("{home}", k.Ranks?.Home is { Length: > 0 } h ? h : "home").Replace("{captain}", Me.Name.Split(' ')[0]);
    }

    /// You asked him something: the first time in a few days brings you a little closer (more so if you asked of himself).
    public string AskCompanion(Character k, string topic)
    {
        string said = CompanionSays(k, topic);
        if (Day - k.Asked.GetValueOrDefault("ask:" + topic, -1000) >= 4)
        {
            k.Asked["ask:" + topic] = Day;
            Closer(k, topic is "fare" or "loves" or "loathes" or "hope" or "dead" ? 1.5f : 0.75f);
            Stir(k, 0.3f);
        }
        return said;
    }

    // ---------- scenes ----------

    /// The chapter of his past he is ready to tell (1-3; 0: none): known, trusted, and when his story is settled.
    public static int ChapterOpen(Character k) => k.Chapter switch
    {
        0 when BondLevel(k) >= 1 => 1,
        1 when BondLevel(k) >= 2 => 2,
        2 when k.Story == 2 => 3,
        _ => 0,
    };
    int ChapterReady(Character k) => ChapterOpen(k) is int n and > 0 && Day - k.Asked.GetValueOrDefault("word:chapter", -1000) >= 3 ? n : 0;

    /// The scene that answers what he wants a word about (null: none).
    public DialogueScene? SceneFor(Character k) => k.Word == "" ? null
        : DialogueLibrary.All.Where(s => s.Context == "companion" && s.Trigger == k.Word
            && (s.Calling == "" || s.Calling == k.Calling) && (s.Ambition == "" || s.Ambition == k.Ambition) && (s.Chapter == 0 || s.Chapter == ChapterOpen(k)))
        .OrderByDescending(s => (s.Calling != "" ? 2 : 0) + (s.Ambition != "" ? 1 : 0)).FirstOrDefault();

    /// The multi-turn campfire conversations you can start with a companion anytime.
    public IEnumerable<(string Trigger, string Label, string Sub, bool Recent)> CompanionChats(Character k)
    {
        bool Recent(string t) => Day - k.Asked.GetValueOrDefault("chat:" + t, -1000) < 3;
        yield return ("chat_drink", "SHARE A DRINK", "PASS A CUP BY THE FIRE", Recent("chat_drink"));
        yield return ("chat_past", "ASK OF THEIR PAST", "WHERE THEY CAME FROM", Recent("chat_past"));
        yield return ("chat_road", "TALK OF THE ROAD", "PURPOSE & THE WAR", Recent("chat_road"));
        yield return ("chat_spar", "SPAR IN THE YARD", "CROSS STAVES & DRILL", Recent("chat_spar"));
        if (OtherOf(k) is Character o)
            yield return ("chat_comrades", "ABOUT " + o.Name.Split(' ')[^1].ToUpperInvariant() + " & THE CAMP", "CAMP TALK & TIES", Recent("chat_comrades"));
        yield return ("chat_counsel", "SIT FOR COUNCIL", k.Role != "" ? $"THEIR WORD AS {k.Role.ToUpperInvariant()}" : "HONEST CAMP COUNSEL", Recent("chat_counsel"));
    }

    /// Start a player-initiated multi-turn campfire conversation with a companion.
    public DialogueRun? StartCompanionChat(Character k, string trigger)
    {
        if (DialogueLibrary.All.FirstOrDefault(s => s.Context == "companion" && s.Trigger == trigger) is not DialogueScene s) return null;
        return new DialogueRun { Scene = s, NodeId = s.Entry, Speaker = k };
    }

    /// Sit down with him over what is on his mind.
    public DialogueRun? HearCompanion(Character k)
    {
        if (SceneFor(k) is not DialogueScene s) { k.Word = ""; return null; }
        string entry = s.Nodes.ContainsKey("open_" + k.Vow) ? "open_" + k.Vow : s.Entry;
        return new DialogueRun { Scene = s, NodeId = entry, Speaker = k };
    }

    /// A turn's words, in his own manner when the scene has them.
    public string CompanionTurn(DialogueRun run) => run.Current is not DialogueNode n ? ""
        : CompanionFill(n.Voices.GetValueOrDefault(run.Speaker.Manner, n.Text.Plain), run.Speaker);

    /// Why an answer is barred (null: it is open).
    public string? CannotAnswer(DialogueRun run, DialogueChoice c) =>
        CannotChooseDialogue(c, null, run.Speaker) is string no ? no
        : c.Do.Contains("fulfil") ? CannotFulfil(run.Speaker)
        : c.Do.Contains("leave") ? CannotSend(run.Speaker, ErrandList.First(e => e.Id == "leave")) : null;

    /// Give an answer: it does what it does, and the talk moves on (false: the talk is over).
    public bool AnswerCompanion(DialogueRun run, DialogueChoice c)
    {
        if (CannotAnswer(run, c) != null) return true;
        var k = run.Speaker;
        bool passed = true;
        if (c.SkillCheck != "")
        {
            run.LastCheckOdds = DialogueSkillOdds(c);
            passed = Ease.Hash(k.Id * 37 + Day * 13 + run.NodeId.Length + c.Label.All.First().Length) < run.LastCheckOdds;
            if (passed) Practise(c.SkillCheck, 1);
        }
        run.LastCheckSkill = c.SkillCheck; run.LastCheckPassed = passed;
        if (passed) S.Gold -= c.GoldCost;
        bool repeatChat = run.Scene.Trigger.StartsWith("chat_") && Day - k.Asked.GetValueOrDefault("chat:" + run.Scene.Trigger, -1000) < 3;
        if (passed) { if (!repeatChat) foreach (var v in c.Do) TalkVerb(k, v); } else { if (!repeatChat) { Stir(k, -1); Closer(k, 0.5f); } }
        string next = passed ? c.Next : c.FailNext;
        if (next != "" && run.Scene.Nodes.ContainsKey(next)) { run.NodeId = next; return true; }
        EndWord(run);
        return false;
    }

    /// The talk is over (also when you walk away before the last answer): it is off his mind, and a chapter told is told.
    public void EndWord(DialogueRun run)
    {
        var k = run.Speaker;
        if (run.Scene.Trigger.StartsWith("chat_")) k.Asked["chat:" + run.Scene.Trigger] = Day;
        else k.Asked["word:" + run.Scene.Trigger] = Day;
        if (run.Scene.Trigger == "chapter" && run.Scene.Chapter == k.Chapter + 1) { k.Chapter++; Closer(k, 4); }
        if (run.Scene.Trigger == "want" && k.AmbitionTold == 0) k.AmbitionTold = 1;
        if (k.Word == run.Scene.Trigger) { k.Word = ""; k.WordOn = -1; }
    }

    void TalkVerb(Character k, string verb)
    {
        var (id, arg) = verb.Split(':', 2) is { Length: 2 } p ? (p[0], p[1]) : (verb, "");
        float x = float.TryParse(arg, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float f) ? f : 0;
        var other = k.WordOn >= 0 ? CharacterById(k.WordOn) : null;
        switch (id)
        {
            case "bond": Closer(k, x); break;
            case "opinion": Remember(k, Me, x >= 0 ? "you heard me out" : "you had no time for what I said", x); break;
            case "spirits": Stir(k, x); break;
            case "other_spirits": if (other is { Dead: false }) Stir(other, x); break;
            case "cohesion": if (LedBy(k) is CompanyRecord co) co.Cohesion = Math.Clamp(co.Cohesion + x, 0, 30); break;
            case "cohesion_all": foreach (var c in Player.Companies) c.Cohesion = Math.Clamp(c.Cohesion + x, 0, 30); break;
            case "xp": GainXp(k, (int)x); break;
            case "food": Player.Food += x; break;
            case "command": k.Command = Math.Min(10, k.Command + (int)x); break;
            case "vow": k.Vow = arg; break;
            case "mention": if (LivingMan(k.WordOn) is Soldier m && m.Mentions < BannerMentions) { m.Mentions++; m.Deed($"Put forward by {k.Name}."); } break;
            case "peace": if (other is { Dead: false }) { Remember(k, other, "the captain made peace between us", 8); Remember(other, k, "the captain made peace between us", 8); Stir(k, 1); Stir(other, 1); } break;
            case "side_him": Remember(k, Me, "you took my part", 5); if (other is { Dead: false }) Remember(other, Me, $"you took {k.Name}'s part against me", -5); break;
            case "side_other": Remember(k, Me, "you took the other's part", -5); if (other is { Dead: false }) Remember(other, Me, "you took my part", 5); break;
            case "stay": k.Warned = false; Remember(k, Me, "you asked me to stay", 12); break;
            case "told": if (k.AmbitionTold == 0) k.AmbitionTold = 1; break;
            case "fulfil": Fulfil(k); break;
            case "tie": if (other is { Dead: false }) { k.Together[other.Id] = k.Together.GetValueOrDefault(other.Id) + 1; other.Together[k.Id] = other.Together.GetValueOrDefault(k.Id) + 1; } break;
            case "leave": Send(k, ErrandList.First(e => e.Id == "leave")); break;
        }
    }

    /// What the data gets wrong: unknown topics, manners, conditions, verbs, dead ends, missing scenes and lines (SelfTest.CompanionsTalk).
    public static IEnumerable<string> ValidateCompanionTalk()
    {
        foreach (var l in CompanionLines.All)
        {
            if (!CompanionWhens.TryGetValue(l.Topic, out var whens)) { yield return $"no topic {l.Topic}"; continue; }
            if (l.When != "" && !whens.Contains(l.When)) yield return $"{l.Topic}: no when {l.When}";
            if (l.Manner != "" && !Manners.Contains(l.Manner)) yield return $"{l.Topic}: no manner {l.Manner}";
            if (l.Text.Length is 0 or > 230) yield return $"{l.Topic}/{l.Manner}: {l.Text.Length} letters";
        }
        foreach (var topic in new[] { "greet", "fare", "men", "other", "dead" })
            foreach (var m in Manners)
                if (!CompanionLines.All.Any(l => l.Topic == topic && l.Manner == m && l.When == "")) yield return $"{m} has nothing to say for {topic}";
        foreach (var topic in new[] { "loves", "loathes", "hope" })
            foreach (var w in CompanionWhens[topic])
                if (!CompanionLines.All.Any(l => l.Topic == topic && l.When == w)) yield return $"{topic}: nothing for {w}";
        var scenes = DialogueLibrary.All.Where(s => s.Context == "companion").ToList();
        foreach (var t in WordTriggers.Where(t => t is not "want" and not "ready"))
            if (!scenes.Any(s => s.Trigger == t)) yield return $"no scene for {t}";
        foreach (var a in Ambitions)
            foreach (var t in new[] { "want", "ready" })
                if (!scenes.Any(s => s.Trigger == t && s.Ambition == a)) yield return $"no {t} scene for {a}";
        foreach (var c in Callings.All)
            for (int n = 1; n <= 3; n++)
                if (!scenes.Any(s => s.Trigger == "chapter" && s.Calling == c.Id && s.Chapter == n)) yield return $"{c.Id}: no chapter {n}";
        foreach (var s in scenes)
        {
            if (s.Trigger != "chapter" && !WordTriggers.Contains(s.Trigger) && !ChatTriggers.Contains(s.Trigger)) yield return $"{s.Id}: no trigger {s.Trigger}";
            if (!s.Nodes.ContainsKey(s.Entry)) yield return $"{s.Id}: no way in";
            foreach (var (id, n) in s.Nodes)
            {
                if (n.Choices.Count is 0 or > 4) yield return $"{s.Id}/{id}: {n.Choices.Count} answers";
                foreach (var text in n.Voices.Values.Append(n.Text.Plain)) if (text.Length is 0 or > 330) yield return $"{s.Id}/{id}: {text.Length} letters";
                foreach (var v in n.Voices.Keys) if (!Manners.Contains(v)) yield return $"{s.Id}/{id}: no manner {v}";
                if (n.Choices.All(c => c.GoldCost > 0 || c.Do.Contains("fulfil") || c.Do.Contains("leave"))) yield return $"{s.Id}/{id}: every answer may be barred";
                foreach (var c in n.Choices)
                {
                    foreach (var label in c.Label.All) if (label.Length is 0 or > 90) yield return $"{s.Id}/{id}: answer of {label.Length} letters";
                    if (c.Next != "" && !s.Nodes.ContainsKey(c.Next) || c.FailNext != "" && !s.Nodes.ContainsKey(c.FailNext)) yield return $"{s.Id}/{id}: leads nowhere";
                    foreach (var d in c.Do) if (!TalkVerbs.Contains(d.Split(':')[0])) yield return $"{s.Id}/{id}: no verb {d}";
                }
            }
        }
    }
}
