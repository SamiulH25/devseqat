using Microsoft.Xna.Framework;

namespace Ironfield;

/// Interactive first-campaign tutorial ("The First March"; docs/pre-demo/FIRST_HOUR.md), after the first fight (BattleFirstFight.cs): five short, playable steps led by Sergeant Alden that teach
/// marching, recruiting/provisions, fighting a hand-placed brigand band, promoting troops, and taking a contract.
/// Only runs on a player's first campaign (`!Settings.Current.TutorialDone`), saved per-campaign in `CampaignState.TutorialStep`,
/// and can be skipped at any moment (setting `Settings.Current.TutorialDone = true` so subsequent campaigns never show it).
public sealed partial class Campaign
{
    public const int TutorialSteps = 5;
    public bool TutorialActive => S.TutorialStep >= 0 && S.TutorialStep < TutorialSteps;

    /// Start the interactive tutorial on a new first-time campaign.
    public void BeginTutorial()
    {
        S.TutorialStep = 0;
        S.TutorialBanditId = -1;
        S.TutorialStartMen = Player.Men;
        S.TutorialStartFood = Player.Food;
        S.TutorialWins = 0;
        S.TutorialUpgrades = 0;
        LogYours("Sergeant Alden: \"Our stores are low, Captain. Click the town on the map and we will march there.\"");
    }

    /// Skip the tutorial immediately and remember not to show it on future campaigns.
    public void SkipTutorial(bool persist = true)
    {
        S.TutorialStep = -1;
        S.TutorialBanditId = -1;
        if (persist) { Settings.Current.TutorialDone = true; Settings.Current.Save(); }
    }

    /// Finish the final tutorial step (called automatically on taking a contract, or when the player clicks FINISH).
    public void CompleteTutorial(bool persist = true)
    {
        if (!TutorialActive) return;
        S.TutorialStep = -1;
        S.TutorialBanditId = -1;
        S.Gold += 100;
        Captain.Renown += 15;
        LogYours("Sergeant Alden: \"You've got the measure of it, Captain! +100 crowns and +15 renown. The road is yours.\"");
        AudioEngine.Current?.Play(Cue.Horn);
        if (persist) { Settings.Current.TutorialDone = true; Settings.Current.Save(); }
    }

    /// Current tutorial prompt, hint, reward summary, and optional map beacon position.
    public (int Step, string Title, string Body, string Hint, string Reward, Vector2? Beacon, string BeaconLabel) TutorialPrompt()
    {
        var cap = NearestTown(Player.Pos);
        var raiders = S.TutorialBanditId >= 0 ? PartyById(S.TutorialBanditId) : null;
        string town = (cap?.Name ?? "the town").ToUpperInvariant();
        return S.TutorialStep switch
        {
            0 => (0, "THE MARCH", $"OUR STORES ARE LOW. MARCH TO THE TOWN OF {town}: CLICK IT ON THE MAP AND THE COMPANY WALKS THERE.",
                $"CLICK {town} ON THE MAP", "+60 CROWNS", cap?.Pos, "CLICK HERE"),
            1 => (1, "FILL THE RANKS", "TOWNS ARE WHERE YOU HIRE MEN AND BUY FOOD. THE COMPANY EATS EVERY DAY, SO DO ONE OR THE OTHER NOW.",
                "HIRE A MAN OR BUY FOOD", "+10 RENOWN, +3 FOOD", cap?.Pos, "CLICK HERE"),
            2 => (2, "THE RED-CAPS", "THE RED-CAPS HAVE GATHERED AGAIN OUTSIDE TOWN. CLICK THEIR BANNER TO CATCH THEM, THEN CHOOSE ATTACK.",
                "CLICK THE RED-CAPS, THEN [ATTACK]", "+150 CROWNS, +15 RENOWN", raiders is { Down: false } ? raiders.Pos : cap?.Pos, "RED-CAPS"),
            3 => (3, "PROMOTE", "MEN WHO FIGHT GAIN EXPERIENCE. A FULL GOLD BAR MEANS THEY CAN BE PROMOTED TO BETTER TROOPS.",
                "OPEN YOUR PARTY, PICK A GOLD BAR, PROMOTE", "+80 CROWNS, +10 RENOWN", null, ""),
            4 => (4, "WORK", "THE MEN ARE PAID EVERY WEEK, SO WE NEED WORK. A TOWN'S STEWARD, IN THE TAVERN, HANDS OUT JOBS.",
                "TAKE A JOB IN A TOWN", "+100 CROWNS, +15 RENOWN", cap?.Pos, "CLICK HERE"),
            _ => (-1, "", "", "", "", null, ""),
        };
    }

    Settlement? NearestTown(Vector2 p) =>
        S.Settlements.Where(s => s.Kind == SettlementKind.Town && !Refuses(s))
            .OrderBy(s => Vector2.DistanceSquared(s.Pos, p)).FirstOrDefault();

    /// Advance the interactive tutorial whenever the player completes the current step's objective.
    public void UpdateTutorial(bool persist = true)
    {
        if (!TutorialActive) return;
        switch (S.TutorialStep)
        {
            case 0: // Walked into a place (any: a village will do)
                if (Arrived != null)
                {
                    S.Gold += 60;
                    S.TutorialStartMen = Player.Men;
                    S.TutorialStartFood = Player.Food;
                    S.TutorialStep = 1;
                    LogYours("Sergeant Alden: \"Good march! +60 crowns. Now hire a few blades or lay in provisions before we take the road.\"");
                }
                break;

            case 1: // Hired/recruited men or bought food; what is eaten or lost meanwhile does not count against it
                S.TutorialStartMen = Math.Min(S.TutorialStartMen, Player.Men);
                S.TutorialStartFood = MathF.Min(S.TutorialStartFood, Player.Food);
                if (Player.Men > S.TutorialStartMen || Player.Food > S.TutorialStartFood + 0.5f)
                {
                    Captain.Renown += 10;
                    Player.Food += 3;
                    S.TutorialStep = 2;
                    SpawnTutorialRaiders();
                    LogYours("Sergeant Alden: \"Scouts report Red-Cap Raiders just outside town! Click them on the map to give battle.\"");
                }
                break;

            case 2: // Won first battle (or raiders eliminated)
                var raiders = S.TutorialBanditId >= 0 ? PartyById(S.TutorialBanditId) : null;
                if (S.TutorialWins > 0 || (S.TutorialBanditId >= 0 && (raiders == null || raiders.Down)))
                {
                    S.Gold += 150;
                    Captain.Renown += 15;
                    S.TutorialBanditId = -1;
                    // Ensure the player's first upgradable stack has enough XP so they can try promotion right away.
                    var ready = Player.Companies.SelectMany(c => c.Stacks).FirstOrDefault(st => st.Type.UpgradesTo.Length > 0 && st.Type.UpgradeXp > 0);
                    if (ready != null && ready.Ready == 0) ready.AddXp(ready.Type.UpgradeXp * Math.Min(ready.Men, 5));
                    S.TutorialStep = 3;
                    LogYours("Sergeant Alden: \"Well fought, Captain! +150 crowns. Press P to open your Party and promote your seasoned men.\"");
                }
                break;

            case 3: // Promoted at least one man
                if (S.TutorialUpgrades > 0)
                {
                    S.Gold += 80;
                    Captain.Renown += 10;
                    S.TutorialStep = 4;
                    LogYours("Sergeant Alden: \"Fine steel now! +80 crowns. Visit a town steward for a contract — or strike out on your own.\"");
                }
                break;

            case 4: // Took a contract -> graduate!
                if (S.Contracts.Count > 0)
                    CompleteTutorial(persist);
                break;
        }
    }

    /// Spawn a small, winnable tutorial brigand band ("Red-Cap Raiders") near the player on dry ground.
    void SpawnTutorialRaiders()
    {
        Vector2 at = Player.Pos + new Vector2(10, 4);
        for (int k = 0; k < 12; k++)
        {
            float a = k * MathF.Tau / 12f;
            var cand = Player.Pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 10f;
            if (!Map.Designed || Map.Landness(cand) >= 0.6f) { at = cand; break; }
        }
        var p = new Party
        {
            Id = S.NextId++,
            Kind = PartyKind.Bandit,
            Faction = -1,
            Name = "Red-Cap Raiders",
            Pos = at,
            Goal = at,
            Tier = 1,
            Gold = 80,
        };
        p.Companies.Add(NewCompany("brevon_fyrd", "infantry", Math.Max(10, Scaled(6)), 0));
        p.Companies.Add(NewCompany("brevon_fyrd", "archers", Math.Max(6, Scaled(3)), 0));
        S.Parties.Add(p);
        S.TutorialBanditId = p.Id;
    }
}
