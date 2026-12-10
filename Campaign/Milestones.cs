namespace Ironfield;

/// The big steps of a company's rise: each happens once, pays a lot of renown and says what it opens next.
public sealed partial class Campaign
{
    /// Take a milestone if it is still ahead of you; returns the renown it paid.
    float Milestone(string key, float renown, string title, string line)
    {
        if (S.Flags.ContainsKey("mile_" + key)) return 0;
        S.Flags["mile_" + key] = (float)S.Hours;
        Captain.Renown += renown;
        LogYours($"{title}: {line} +{renown:0} renown.");
        Beat = (title.ToUpperInvariant(), new[] { line.ToUpperInvariant(), $"+{renown:0} RENOWN" });
        return renown;
    }

    /// The milestones a won battle can reach, by whom you beat and at what odds.
    internal float VictoryMilestones(IReadOnlyList<Party> losers, float odds)
    {
        float wins = S.Flags["wins"] = S.Flags.GetValueOrDefault("wins") + 1;
        float got = Milestone("first_blood", 10, "First blood", "Your company has won its first field.");
        if (losers.Any(e => e.Kind == PartyKind.Lord)) got += Milestone("first_lord", 30, "A lord beaten", "Lords will know your banner now, and some will come for it.");
        if (losers.Any(e => e.Kind == PartyKind.Monster || e.Lair)) got += Milestone("first_beast", 20, "Beast-slayer", "Villages will ask for you by name.");
        if (odds >= 1.3f) got += Milestone("long_odds", 25, "Against the odds", "You beat a stronger host. The taverns are singing it.");
        if (wins >= 10) got += Milestone("wins10", 20, "Ten fields", "A company that wins ten times is no band of drifters.");
        if (wins >= 30) got += Milestone("wins30", 30, "Thirty fields", "Rulers speak of your company in council.");
        return got;
    }
}
