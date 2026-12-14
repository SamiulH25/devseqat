using System.Text.Json;
using Microsoft.Xna.Framework;

namespace Ironfield;

/// The storyline (docs/STORY.md): acts and steps read from Data/quests/story.json. One step is active at a time; it is done
/// when all its conditions hold, pays its effects, and the first branch whose conditions hold is the next step.
public sealed class StoryDef
{
    public string Start = "";
    public List<ActDef> Acts = new();
    /// Who speaks in story scenes (EventDef.Speaker).
    public Dictionary<string, StoryPerson> People = new();
    public List<StoryStep> Steps = new();
}

public sealed class ActDef { public string Id = "", Title = ""; }

public sealed class StoryPerson
{
    public string Name = "", Culture = "";
    /// "relative", "mother" or "father": the captain's own, whoever they are this campaign (the fields above are unused).
    public string Family = "";
    public bool Female;
    public int Age = 40;
}

public sealed class StoryStep
{
    public string Id = "", Act = "", Title = "", Task = "";
    /// The map marker: the nearest "town", "castle" or "village"; empty = none.
    public string At = "";
    /// The event raised as a scene when the step begins.
    public string Scene = "";
    /// A story fight (Data/setpieces) played as soon as the step begins (Campaign/Opening.cs).
    public string SetPiece = "";
    /// Conditions (Campaign/EventConditions.cs) that must all hold.
    public List<string> Done = new();
    /// Effects (Campaign/EventVerbs.cs) paid when it is done.
    public List<string> Do = new();
    /// Where it leads; none = the story ends here.
    public List<StoryBranch> Next = new();
}

public sealed class StoryBranch
{
    public string To = "";
    public List<string> When = new();
}

public sealed partial class Campaign
{
    public const string StoryFile = "Data/quests/story.json";
    /// What the story can count: `did:<signal>` is how often since the step began.
    public static readonly string[] Signals = { "won", "lost", "recruited", "promoted", "quest", "talked" };

    static StoryDef? story;
    public static StoryDef Story => story ??= LoadStory();

    static StoryDef LoadStory()
    {
        foreach (var root in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
        {
            var path = Path.Combine(root, StoryFile);
            if (!File.Exists(path)) continue;
            var opts = new JsonSerializerOptions { IncludeFields = true, PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
            return JsonSerializer.Deserialize<StoryDef>(File.ReadAllText(path), opts)!;
        }
        return new();
    }

    public static StoryStep? StepOf(string id) => Story.Steps.FirstOrDefault(s => s.Id == id);

    /// The step you are on (null in the sandbox, and once the story has ended).
    public StoryStep? CurrentStep => S.Story ? StepOf(S.StoryStep) : null;

    /// A thing done that a story step may be waiting for.
    public void Signal(string name, int n = 1)
    {
        if (S.Story && n > 0) S.StoryCounts[name] = S.StoryCounts.GetValueOrDefault(name) + n;
    }

    /// After each tick, and each frame on the map: begin the story, raise a waiting scene, finish the step when it holds.
    public void StoryTick()
    {
        if (!S.Story || TutorialActive || S.GameOver || EventOutcome != null) return;
        if (S.StoryStep == "") { if (S.StoryDone.Count == 0) Enter(Story.Start); return; }
        if (CurrentStep is not StoryStep step) return;
        if (!S.StorySceneShown && step.Scene != "")
        {
            if (S.Event != null) return;
            var pe = new PendingEvent();
            var seed = pe.Copy(step.Scene);
            if (EventOf(step.Scene) is EventDef e && BindCast(e, seed)) Raise(seed, e);
            S.StorySceneShown = true;
            return;
        }
        if (S.Event != null || !HoldsAll(step.Done, new PendingEvent())) return;
        // A branch may wait on a choice not yet made: the step is done only when one is open.
        var next = step.Next.FirstOrDefault(b => HoldsAll(b.When, new PendingEvent()));
        if (step.Next.Count > 0 && next == null) return;
        foreach (var fx in step.Do) ApplyEffect(fx, new PendingEvent());
        S.StoryDone.Add(step.Id);
        LogYours($"Story: {step.Title} is done.");
        Enter(next?.To ?? "");
    }

    void Enter(string id)
    {
        S.StoryStep = id;
        S.StorySceneShown = false;
        S.StoryCounts.Clear();
        if (StepOf(id) is StoryStep s) LogYours($"Story: {s.Task}");
    }

    /// Where the step points on the map.
    public Settlement? StoryPlace() => CurrentStep is { At.Length: > 0 } s
        ? S.Settlements.Where(x => x.Kind.ToString().Equals(s.At, StringComparison.OrdinalIgnoreCase) && !Refuses(x))
            .OrderBy(x => Vector2.DistanceSquared(x.Pos, Player.Pos)).FirstOrDefault()
        : null;

    /// A story scene's speaker, as a character the portrait painter can draw.
    public Character? Speaker(string id) => !Story.People.TryGetValue(id, out var p) ? null
        : p.Family != "" ? CharacterById(p.Family switch { "mother" => Me.Mother, "father" => Me.Father, _ => Captain.Relative })
        : new Character { Id = 90000 + Story.People.Keys.ToList().IndexOf(id), Kind = "kin", Name = p.Name, Culture = p.Culture, Female = p.Female, Age = p.Age, Faction = -1 };

    /// Data checks for the storyline.
    public static IEnumerable<string> ValidateStory()
    {
        var st = Story;
        if (StepOf(st.Start) == null) yield return $"the story starts at {st.Start}, which is not a step";
        foreach (var e in Events)
            if (e.Speaker != "" && !st.People.ContainsKey(e.Speaker)) yield return $"{e.Id}: no story person {e.Speaker}";
        foreach (var s in st.Steps)
        {
            if (st.Steps.Count(x => x.Id == s.Id) > 1) yield return $"{s.Id}: duplicate step";
            if (s.Title == "" || s.Task == "") yield return $"{s.Id}: needs a title and a task";
            if (st.Acts.All(a => a.Id != s.Act)) yield return $"{s.Id}: unknown act {s.Act}";
            if (s.At != "" && !Enum.GetNames<SettlementKind>().Any(k => k.Equals(s.At, StringComparison.OrdinalIgnoreCase))) yield return $"{s.Id}: unknown place {s.At}";
            if (s.Scene != "" && EventOf(s.Scene) == null) yield return $"{s.Id}: no scene {s.Scene}";
            if (s.SetPiece != "" && !File.Exists(Path.Combine(AppContext.BaseDirectory, "Data", "setpieces", s.SetPiece + ".json"))
                && !File.Exists(Path.Combine("Data", "setpieces", s.SetPiece + ".json"))) yield return $"{s.Id}: no set piece {s.SetPiece}";
            if (s.Scene == "" && s.Done.Count == 0) yield return $"{s.Id}: nothing to do";
            foreach (var w in s.Done.Concat(s.Next.SelectMany(b => b.When))) if (CondProblem(w, null) is string p) yield return $"{s.Id}: {p}";
            foreach (var fx in s.Do) if (VerbProblem(fx, new EventDef()) is string p) yield return $"{s.Id}: {p}";
            foreach (var b in s.Next) if (StepOf(b.To) == null) yield return $"{s.Id}: leads to {b.To}, not a step";
        }
    }
}
