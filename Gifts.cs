namespace Ironfield;

/// One choice on a path (docs/pre-demo/PATHS.md): at each tier of Blade or Banner the captain takes one of two.
public sealed record Gift(string Id, string Path, int Tier, string Name, string Line);

/// The two paths' trees. Blade gifts change the captain's own aura and blows; Banner gifts change the companies near them
/// and their circle. The numbers live where they are read (BattlePaths.cs).
public static class Gifts
{
    public const string Blade = "blade", Banner = "banner";
    public const int Top = 5;
    public static readonly Gift[] All =
    {
        new("second_wind", Blade, 1, "Second Wind", "Your valour comes back half again as fast."),
        new("hard_edge", Blade, 1, "Hard Edge", "Your blows strike a tenth harder."),
        new("long_burn", Blade, 2, "Long Burn", "The valour blade drinks a third less."),
        new("keen_aura", Blade, 2, "Keen Valour", "The valour blade cuts harder still."),
        new("thick_aura", Blade, 3, "Thick Valour", "Valour armour takes more of every blow."),
        new("arrow_ward", Blade, 3, "Arrow Ward", "Valour armour turns far more of an arrow."),
        new("reaver", Blade, 4, "Reaver", "Each foe you fell gives valour back."),
        new("unbroken_core", Blade, 4, "Unbroken", "Spent, you neither weaken nor lose your breath."),
        new("storm_blade", Blade, 5, "Storm Steel", "A blow of the valour blade carries into a second man."),
        new("last_breath", Blade, 5, "Last Breath", "Once a battle a mortal blow leaves you standing."),
        new("marching_drum", Banner, 1, "Drum Beat", "Companies near you move faster."),
        new("steady_voice", Banner, 1, "Calm Voice", "Companies near you win back their nerve."),
        new("wide_banner", Banner, 2, "Wide Banner", "Your presence reaches far further."),
        new("rally_cry", Banner, 2, "Rally Cry", "Men running near you turn back."),
        new("shield_line", Banner, 3, "Shield Line", "Companies near you are harder to hurt."),
        new("spear_line", Banner, 3, "Spear Line", "Companies near you strike harder."),
        new("hearth", Banner, 4, "Hearth", "Your circle near you draws half as much from the Tide."),
        new("deep_circle", Banner, 4, "Deep Circle", "Your circle holds a quarter more Will."),
        new("tireless", Banner, 5, "Tireless", "Companies near you tire far more slowly."),
        new("iron_banner", Banner, 5, "Iron Banner", "Companies near you shrug off fear."),
    };
    public static Gift? Find(string id) => All.FirstOrDefault(g => g.Id == id);
    /// The two choices at a tier of a path.
    public static Gift[] At(string path, int tier) => All.Where(g => g.Path == path && g.Tier == tier).ToArray();
    /// What an enemy of this standing has taken: the first choice of every tier.
    public static IEnumerable<string> Usual(string path, int tier) => Enumerable.Range(1, Math.Clamp(tier, 0, Top)).Select(t => At(path, t)[0].Id);
}
