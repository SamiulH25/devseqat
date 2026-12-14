namespace Ironfield;

/// Act 1's opening (docs/pre-demo/ACT1.md): a new story campaign starts with you and the neighbours from your village, plays
/// the raid on it first (Data/setpieces/village.json) and keeps what it cost.
public sealed partial class Campaign
{
    /// The neighbours who follow you out of the village fight; the relative comes on top (FoundFamily).
    public const int OpeningNeighbours = 12;
    const float OpeningGold = 120, KinHurtDays = 14;

    /// A new story campaign, straight after `New`: small, poor, and with no company but the neighbours.
    public void StartOpening()
    {
        S.Story = true;
        var home = MyHouse is { Home: >= 0 } h ? SettlementById(h.Home) : CapitalOf(Player.Faction)!;
        S.Parties.RemoveAll(p => p.Kind == PartyKind.Bandit && p.Breed == "highwaymen" && p.ChaseId == Player.Id); // the tutorial's warband
        Player.Companies.Clear();
        var men = NewCompany(Factions.Root(Factions.CultureOf(Player.Faction)), "infantry", OpeningNeighbours, 0, home);
        Player.Companies.Add(men);
        if (Relative is Character kin) kin.CompanyId = men.Id;
        RefreshHeroes();
        Player.Pos = Player.Goal = home.Pos + new Microsoft.Xna.Framework.Vector2(2, 0); // at your own door
        S.Gold = MathF.Min(S.Gold, OpeningGold);
        StoryTick();
    }

    /// The story fight this step waits on ("" for none).
    public string StoryFight => CurrentStep?.SetPiece ?? "";

    /// A story fight was won: keep its outcome (`flags`, the neighbours who fell) and let the story go on.
    public void FinishStoryFight(IReadOnlySet<string> flags, int fallen)
    {
        if (StoryFight == "") return;
        bool hurt = flags.Contains("kin_hurt");
        S.Flags["raid_over"] = S.Flags[hurt ? "kin_hurt" : "kin_safe"] = (float)S.Hours;
        if (Player.Companies.FirstOrDefault() is CompanyRecord men && men.Stacks.FirstOrDefault() is { } stack) stack.Men = Math.Max(1, stack.Men - fallen);
        if (hurt && Relative is Character kin) kin.WoundedUntil = (float)S.Hours + KinHurtDays * 24;
        RefreshHeroes();
        StoryTick();
    }

    /// The family's names in a story line: {kin}, {relation}, {village}, {mother}, {father}.
    string FillFamily(string text)
    {
        if (!text.Contains('{')) return text;
        var kin = CharacterById(Captain.Relative);
        return text.Replace("{kin}", kin?.First ?? "your friend")
            .Replace("{relation}", kin != null ? KinWord(kin, Me) : "friend")
            .Replace("{village}", MyHouse is { Home: >= 0 } h ? SettlementById(h.Home).Name : "home")
            .Replace("{mother}", CharacterById(Me.Mother)?.First ?? "your mother")
            .Replace("{father}", CharacterById(Me.Father)?.First ?? "your father");
    }
}
