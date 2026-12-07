namespace Ironfield;

/// What a subculture's own troops can do that the realm's line cannot (docs/pre-demo/TROOP_CUT.md): a trait each.
public sealed partial class Battle
{
    /// The trait, its name and the one line the screens show.
    public static readonly (string Trait, string Name, string Line)[] HomeTraits =
    {
        ("outrider", "OUTRIDERS", "Scrub, stones and crops neither slow nor trip them."),
        ("hillborn", "HILLBORN", "Climbing and stony ground do not slow or tire them."),
        ("woodwise", "WOODWISE", "At home in woods: full pace, ranks kept, and seen only close."),
        ("sandborn", "SANDBORN", "Sand does not slow or tire them."),
        ("fenborn", "FENBORN", "Mud and fords do not slow, tire or break them."),
        ("ironclad", "IRONCLAD", "Man and horse in iron: arrows and bolts do less."),
        ("holdfast", "HOLDFAST", "Gate-keepers: hard to shake and braced the harder."),
    };

    static bool AtHome(UnitType t, GroundKind g) => t.Traits.Length > 0 && g switch
    {
        GroundKind.Scrub => t.Has("outrider") || t.Has("woodwise"),
        GroundKind.Stony => t.Has("outrider") || t.Has("hillborn"),
        GroundKind.Crops => t.Has("outrider"),
        GroundKind.Wood or GroundKind.DenseWood => t.Has("woodwise"),
        GroundKind.Sand => t.Has("sandborn"),
        GroundKind.Mud or GroundKind.Ford => t.Has("fenborn"),
        _ => false,
    };

    bool AtHome(Unit u) => AtHome(u.Type, Terrain.GroundAt(u.Pos));

    /// Woodwise men in cover are seen no further than half the usual wood sight.
    bool HiddenInWoods(Squad s, float distance, float far) =>
        s.Units.Count > 0 && s.Units[0].Type.Has("woodwise") && Terrain.CoverAt(s.Center) >= 0.3f && distance > WoodSight * 0.5f * far;
}
