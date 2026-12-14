using Microsoft.Xna.Framework;

namespace Ironfield;

/// The storyline (docs/STORY.md): Act 1's opening from a new campaign to the open road, by every choice.
public static partial class SelfTest
{
    static void StoryRuns()
    {
        var problems = Campaign.ValidateStory().ToList();
        Check(problems.Count == 0, "the story is valid: " + string.Join("; ", problems.Take(5)));
        var box = Campaign.New(5);
        box.StoryTick();
        box.Signal("won");
        Check(box.CurrentStep == null && box.S.StoryCounts.Count == 0, "the sandbox has no story");

        for (int choice = 0; choice < 3; choice++)
        {
            bool hurt = choice != 1;
            var born = Origins.Find("yeoman")!;
            var making = new CaptainMaking { Birth = born.Id, Realm = Math.Max(0, Factions.All.ToList().FindIndex(f => f.Culture == born.People)) };
            var c = Campaign.New(5, making.Realm, making);
            c.StartOpening();
            Check(Vector2.Distance(c.Player.Pos, c.SettlementById(c.MyHouse!.Home).Pos) < 4, "you start at home");
            var kin = c.Relative!;
            Check(c.StoryFight == "village" && c.Player.Men == Campaign.OpeningNeighbours && !c.TutorialActive,
                $"a story starts small, at the raid ({c.StoryFight}, {c.Player.Men} men)");
            c.FinishStoryFight(new HashSet<string>(hurt ? new[] { "kin_hurt" } : Array.Empty<string>()), 2);
            Check(c.Player.Men == Campaign.OpeningNeighbours - 2 && kin.WoundedUntil > c.S.Hours == hurt, "what the raid cost is kept");

            var seen = new List<string>();
            for (int i = 0; i < 12 && c.CurrentStep?.Id != "road"; i++)
            {
                c.StoryTick();
                if (c.S.Event is not PendingEvent pe) continue;
                var e = Campaign.EventOf(pe.Id)!;
                Check(c.Speaker(e.Speaker) != null && !c.Opening(e, pe).Contains('{'), $"{e.Id}: someone of yours speaks, by name");
                seen.Add(pe.Id);
                c.Choose(pe.Id == "act1_judge" ? choice : 0);
                c.EventOutcome = null;
            }
            string fate = new[] { "hang", "free", "take" }[choice];
            Check(seen.SequenceEqual(new[] { "act1_judge", "act1_quarrel_" + fate, "act1_leave_hungry" }),
                $"judgement, quarrel, goodbye ({string.Join(" ", seen)})");
            c.StoryTick();
            c.StoryTick();
            Check(c.CurrentStep?.Id == "road" && c.StoryPlace() != null && c.StoryFight == "", "then the road, with a place to go");
        }
    }
}
