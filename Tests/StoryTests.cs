namespace Ironfield;

/// The storyline (docs/STORY.md): its data, the steps and branches, and the sandbox without it.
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

        var c = Campaign.New(5);
        c.S.Story = true;
        c.StoryTick();
        Check(c.S.StoryStep == Campaign.Story.Start && c.StoryPlace() != null, "the story starts, with a place to go");
        c.Player.Pos = c.StoryPlace()!.Pos;
        c.StoryTick();
        c.StoryTick();
        Check(c.S.Event?.Id == "story_offer", "reaching the town raises the scene");
        c.Choose(0);
        Check(c.S.Event?.Id == "story_offer_terms", "the conversation goes on at once");
        c.EventOutcome = null;
        c.StoryTick();
        Check(c.S.StoryStep == "offer", "the step waits for your answer");
        c.Choose(1);
        c.EventOutcome = null;
        c.StoryTick();
        Check(c.S.StoryStep == "trade", "the answer picks the branch");
        c.Signal("won");
        c.StoryTick();
        Check(c.S.StoryStep == "trade", "only what the step asks for counts");
        float gold = c.S.Gold;
        c.Signal("promoted");
        c.StoryTick();
        Check(c.S.StoryStep == "" && c.S.Gold == gold + 100 && c.S.StoryDone.Count == 3, "the last step pays and the story ends");
        c.StoryTick();
        Check(c.S.StoryStep == "", "an ended story does not start again");
    }
}
