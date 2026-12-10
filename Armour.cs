namespace Ironfield;

/// What a blow does to a man (gear.json weapon `hits`): a blade cuts, a point pierces, a mace or hammer bruises through.
public enum BlowKind { Cut, Pierce, Blunt }

/// What a man's body armour is made of (gear.json body `kind`); creatures and men without kit wear None (flat armour only).
public enum CoatKind { None, Cloth, Leather, Padded, Mail, Scale, Plate } // lightest to heaviest (Troops.WorseUpgrade reads the order)

/// What covers one part of a man.
public readonly record struct Cover(CoatKind Coat, float Armor);

/// Armour by kind against blows by kind: the share of a blow a coat stops before its flat armour counts (Battle.Damage).
/// Plate turns edges and most points but rings under a mace; mail stops a cut, less a thrust, little of a blow; a padded
/// coat softens a blunt blow best of all.
public static class Armour
{
    /// What each part of a man wears, from his pieces (docs/pre-demo/CONTACT_COMBAT.md CC2). A region's flat armour is his
    /// whole kit's, leaned towards where the pieces are, so the average blow meets about what it did before.
    public static void Dress(UnitType t, FighterKit k, Func<GearDef, float> quality, float share)
    {
        CoatKind Coat(GearDef g) => TryCoat(g.Kind, out var c) ? c : CoatKind.None;
        float A(GearDef g) => g.Armor * quality(g) * share;
        float head = A(k.Helm), torso = A(k.Body), arm = A(k.Body) * 0.6f + A(k.Hands), leg = A(k.Legs) + A(k.Feet) + A(k.Body) * 0.3f;
        float mean = head * Share(HitRegion.Head) + torso * Share(HitRegion.Torso) + arm * Share(HitRegion.Arm) + leg * Share(HitRegion.Leg);
        Cover At(CoatKind c, float raw) => c == CoatKind.None ? new(c, 0) : new(c, mean <= 0 ? t.Armor : t.Armor * (0.4f + 0.6f * MathF.Min(2.5f, raw / mean)));
        t.Head = At(Coat(k.Helm), head);
        t.Torso = At(t.Coat, torso);
        t.Arm = At(t.Coat, arm); // the body's sleeves
        var skirt = t.Coat < CoatKind.Mail ? t.Coat : CoatKind.Mail; // a long coat hangs over the thighs
        var legs = Coat(k.Legs);
        t.Leg = At(legs > skirt ? legs : skirt, leg);
        t.Regional = true;
    }

    /// Share stopped, by coat (rows, CoatKind order) and blow (columns: cut, pierce, blunt).
    static readonly float[,] Stops =
    {
        { 0, 0, 0 },          // None
        { 0.05f, 0, 0.15f },  // Cloth: a shirt takes an edge, but folds soften a blow
        { 0.15f, 0.05f, 0.25f }, // Leather, furs: warm, and not much against an edge
        { 0.25f, 0.15f, 0.4f }, // Padded: gambeson, kaftan, quilted coats (made to take a blow)
        { 0.48f, 0.25f, 0.12f }, // Mail
        { 0.6f, 0.4f, 0.2f }, // Scale: lamellar, brigandine, coat of plates (near plate against an edge or a point)
        { 0.65f, 0.45f, 0.22f }, // Plate (over its padding, which takes part of a blow)
    };

    /// Armour as the screens give it: five times what the sim counts, so the kinds of armour read far apart.
    public static float Shown(float armour) => armour * 5;

    /// One piece's part of the captain's shown armour: his pieces add up to the total on the doll.
    public static float ShownPiece(GearDef g) => Shown(g.Armor * Gear.Base("captain").ArmourShare);

    public static float Stop(CoatKind coat, BlowKind blow) => Stops[(int)coat, (int)blow];

    /// Share of a shaft's force a horse's barding stops (Data/troops.json mount `barding`): cloth drags at it, mail and
    /// lames turn much of it, scale half. Beasts' hides and bare saddles stop nothing.
    public static float BardingStop(string barding) => barding switch
    {
        "scalebarding" or "gildedcaparison" => 0.5f,
        "mailbarding" or "lamellarbarding" => 0.35f,
        "caparison" or "halfbarding" or "furbarding" or "partibarding" or "crossbarding" or "chequybarding" => 0.2f,
        _ => 0,
    };

    /// How much of a man each region is (head, torso, arms, legs), and what a wound there is worth beside one to the body.
    public static float Share(HitRegion r) => r switch { HitRegion.Head => 0.2f, HitRegion.Arm => 0.2f, HitRegion.Leg => 0.15f, _ => 0.45f };
    public static float Wound(HitRegion r) => r switch { HitRegion.Head => 1.3f, HitRegion.Arm => 0.75f, HitRegion.Leg => 0.8f, _ => 1 };

    /// Mean share stopped over the three kinds of blow (troop comparisons: `Troops.Toughness`).
    public static float MeanStop(CoatKind coat) => (Stops[(int)coat, 0] + Stops[(int)coat, 1] + Stops[(int)coat, 2]) / 3;

    /// Whether a blow that took this share of its force past the coat opened the man: through cloth and leather it always
    /// does, a quilted coat soaks up a bruise, and mail or plate must be mostly beaten for blood to come.
    public static bool Bleeds(CoatKind coat, BlowKind blow, float share) => coat switch
    {
        CoatKind.Padded => blow != BlowKind.Blunt && share >= 0.4f,
        CoatKind.Mail or CoatKind.Scale => blow != BlowKind.Blunt && share >= 0.6f,
        CoatKind.Plate => blow == BlowKind.Pierce && share >= 0.6f,
        _ => true,
    };

    public static bool TryCoat(string s, out CoatKind k) => Enum.TryParse(s, true, out k) && k != CoatKind.None;
    public static bool TryBlow(string s, out BlowKind k) => Enum.TryParse(s, true, out k);
}
