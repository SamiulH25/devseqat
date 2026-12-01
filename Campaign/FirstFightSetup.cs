namespace Ironfield;

/// The campaign's side of a new player's first fight (BattleFirstFight.cs): your own company on a meadow, and what it wins you.
/// Nobody is lost in it: the fight is fought with copies and only the reward comes back.
public sealed partial class Campaign
{
    public const string FirstFightFoe = "brevon_fyrd";

    /// Your captain and company on a dawn meadow against the Red-Caps, and how many of them come at the end.
    public (BattleSetup Setup, int Warband) PrepareFirstFight()
    {
        var setup = new BattleSetup { EnemyName = "The Red-Caps", Field = "", Seed = 11 };
        setup.Player = Rules.Army("Your company", new[] { Player });
        setup.Enemy = new ArmySpec("The Red-Caps", 0, Array.Empty<Company>());
        var options = new BattleOptions
        {
            Ground = TerrainParams.Meadow with { Layouts = new[] { FieldLayout.Open } },
            Weather = new Weather(7.2f, 0, 0.15f), Palette = new[] { PlayerPalette, 3 }, PlayerArms = PlayerBanner(), EnemyArms = Style.Sides[3] with { Design = BannerPresets.Outlaw("band") },
            Cap = Settings.Current.BattleSize,
        };
        setup.Options = FirstFight.Prepare(options.WithCaptain(Captain));
        setup.Options.TrackSkills = false;
        return (setup, Math.Clamp((int)(Player.Men * 0.6f), 10, 60));
    }

    /// The Red-Caps ran: their purse, a little fame, and the march begins.
    public void FirstFightWon()
    {
        S.Gold += FirstFightGold;
        Captain.Renown += FirstFightRenown;
        LogYours($"Sergeant Alden: \"They dropped a purse. {FirstFightGold} crowns, Captain. It will buy bread.\"");
    }

    public const int FirstFightGold = 80, FirstFightRenown = 5;
}
