namespace Ironfield;

/// Battle: knights of Valour (troop traits "valour1" to "valour3", docs/pre-demo/TROOP_DESIGN.md). Brevon's noble horse
/// grows into it: Gilded Squires a first kindling (I), Sunsteel Knights the lit blade (II), Oriflamme Knights the whole of
/// it (III). Each man carries a Valour of his own, the captain's power (BattleValour.cs) in a smaller measure: while it
/// holds it takes a share of what was meant for his flesh and blunts spells; from II his blade is lit (harder blows,
/// through armour); at III nothing throws him. Spent, he is a knight in plate until he has had a breath out of the blows.
public partial class Battle
{
    public const float KnightRest = 6, KnightRegen = 4;
    // By rank, 0 (none) to III.
    static readonly float[] KnightPools = { 0, 60, 80, 100 };
    /// The share of the captain's aura armour (ArmourSoak, ArrowSoak) a knight's Valour gives.
    static readonly float[] KnightWards = { 0, 0.35f, 0.65f, 1 };
    static readonly float[] KnightBites = { 1, 1, 1.1f, 1.2f }, KnightPierces = { 0, 0, 0.15f, 0.3f }, KnightDefies = { 0, 0.2f, 0.35f, 0.5f };
    readonly List<Unit> valourKnights = new();

    /// The ranks as a troop card tells them.
    public static readonly (string Trait, string Name, string Line)[] ValourTraits =
    {
        ("valour1", "VALOUR I", "A first kindling: their Valour takes a little of each blow until it is spent."),
        ("valour2", "VALOUR II", "Lit blades, and their Valour takes more of each blow until it is spent."),
        ("valour3", "VALOUR III", "Blades that bite through armour, Valour that eats blows, and nothing throws them."),
    };
    /// Every trait a troop card spells out.
    public static IEnumerable<(string Trait, string Name, string Line)> ShownTraits => HomeTraits.Concat(SkarTraits).Concat(EyrieTraits).Concat(ValourTraits).Concat(HollowTraits);

    /// A troop's rank of Valour, 0 to 3.
    public static int ValourRankOf(UnitType t) => t.Has("valour3") ? 3 : t.Has("valour2") ? 2 : t.Has("valour1") ? 1 : 0;

    void KindleKnight(Unit u)
    {
        u.ValourRank = ValourRankOf(u.Type);
        if (u.ValourRank == 0) return;
        u.Valour = KnightPools[u.ValourRank];
        valourKnights.Add(u);
    }

    /// His Valour is not spent.
    public static bool KnightLit(Unit u) => u.ValourRank > 0 && u.Valour >= AuraLow;
    static float KnightBite(Unit a) => KnightLit(a) ? KnightBites[a.ValourRank] : 1;
    static float KnightPierce(Unit a) => KnightLit(a) ? KnightPierces[a.ValourRank] : 0;

    void UpdateKnights(float dt)
    {
        foreach (var u in valourKnights)
            if (u.Active && Time - u.HurtAt > KnightRest) u.Valour = MathF.Min(KnightPools[u.ValourRank], u.Valour + KnightRegen * dt);
    }

    /// His Valour takes a share of a blow, paid from his own pool point for point.
    float KnightSoak(Unit t, float real, bool ranged)
    {
        if (!KnightLit(t)) return real;
        float soaked = real * (ranged ? ArrowSoak : ArmourSoak) * KnightWards[t.ValourRank];
        t.Valour = MathF.Max(0, t.Valour - soaked);
        return real - soaked;
    }

    /// And blunts a spell.
    float KnightDefy(Unit t, float damage)
    {
        float soaked = damage * KnightDefies[t.ValourRank];
        t.Valour = MathF.Max(0, t.Valour - soaked * 0.5f);
        Flash("defy", t.Pos, 1, t.Team);
        return damage - soaked;
    }
}
