namespace Ironfield;

/// A people's yard (docs/pre-demo/LIVING_WORLD.md LW4): its name, its ground, and the one bout fought nowhere else.
public sealed record ArenaDef(string Name, string Bout, string Rules, string Skill, GroundLook Look)
{
    public int Allies = 0, Foes = 1;
    public bool Mounted, Archery, NoShield;
    /// The bout's own rules (BattleBout.cs): a ring that puts a man out, first blood, the sun.
    public float Ring, YieldBelow, SunSap;
    public bool SquareRing;

    public static ArenaDef Of(string people) => people switch
    {
        "azure" => new("THE TOURNEY LISTS", "LANCE TILT", "A MOUNTED PASS ALONG THE BARRIER", "Riding", GroundLook.Green) { Mounted = true },
        "crimson" => new("THE ROSE COURT", "FIRST BLOOD", "NO SHIELDS. THE FIRST TO LOSE A THIRD OF HIS STRENGTH YIELDS", "Arms", GroundLook.Dry) { NoShield = true, YieldBelow = 0.67f },
        "northern" => new("THE HOLMGANG RING", "HOLMGANG", "DRIVEN PAST THE HIDES, YOU HAVE LOST", "Arms", GroundLook.Moor) { Ring = 7 },
        "southern" => new("THE SAND COURT", "NOON SUN BOUT", "THE SUN SAPS BOTH FIGHTERS' STAMINA THE LONGER IT LASTS", "Arms", GroundLook.Sand) { SunSap = 1.5f },
        "steppe" => new("THE RIDING GROUND", "HORSE-BOW CHASE", "BOWS FROM THE SADDLE", "Bowcraft", GroundLook.Dry) { Mounted = true, Archery = true, NoShield = true },
        "league" => new("THE RAFT YARD", "RAFT BOUT", "3 AGAINST 3. OFF THE RAFT IS OUT", "Arms", GroundLook.Green) { Allies = 2, Foes = 3, Ring = 8, SquareRing = true },
        "order" => new("THE CLOISTER YARD", "TRIAL OF TWO BLADES", "ONE AGAINST TWO", "Arms", GroundLook.Frost) { Foes = 2 },
        _ => new("THE PRACTICE YARD", "CHAMPION'S BOUT", "ONE AGAINST ONE", "Arms", GroundLook.Green),
    };
}
