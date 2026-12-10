namespace Ironfield;

/// What came of a blow that touched: turned aside, held by the armour, into the man, or on into the next.
public enum BlowOutcome { Glance, Stopped, Bite, Through }

/// Battle: the weight of a blow by contact, from how fast the striking part was moving where it touched, the two men's
/// movement, how squarely it met and what the weapon weighs (docs/pre-demo/CONTACT_COMBAT.md CC6).
public partial class Battle
{
    /// A blow's weight beside the weapon's ordinary swing (it scales the damage), the jolt it carries (kg m/s, a blunt
    /// head counted harder) and whether it only grazed.
    internal readonly record struct BlowImpact(float Weight, float Jolt, bool Glance);

    /// A touch less square than this (cosine of the angle off the surface) slides off.
    const float GlanceBelow = 0.3f;
    /// A jolt past this staggers and shoves a man of ordinary bulk.
    const float JoltAt = 30;

    internal static BlowImpact Weigh(float speed, float usual, float closing, float squareness, float mass, BlowKind? kind)
    {
        // A point of the blade at the weapon's usual pace is a full blow; the haft near the hand is little over half of one.
        float weight = Math.Clamp(0.45f + 0.65f * speed / MathF.Max(1, usual) + closing * 0.05f, 0.55f, 1.35f);
        bool glance = squareness < GlanceBelow;
        if (glance) weight *= 0.45f;
        float jolt = (mass > 0 ? mass : 1.6f) * MathF.Max(0, speed + closing) * (kind == BlowKind.Blunt ? 1.6f : 1) * (glance ? 0.35f : 1);
        return new(weight, jolt, glance);
    }

    /// Whether the blow breaks what he was doing: a heavy jolt that did him some harm, or a wound that takes a third of him.
    internal static bool Jolts(BlowImpact i, UnitType t, float real)
    {
        if (t.Huge) return false;
        float share = real / MathF.Max(1, t.MaxHp);
        return share >= 0.3f || share >= 0.06f && i.Jolt / MathF.Max(0.5f, t.Bulk) >= JoltAt;
    }

    /// How far (metres) the jolt drives him back.
    internal static float ShoveOf(BlowImpact i, UnitType t) => t.Huge ? 0 : Math.Clamp((i.Jolt / MathF.Max(0.5f, t.Bulk) - JoltAt) * 0.008f, 0, 0.5f);

    /// Glanced off, stayed out, went in, or (killing, or a heavy blade still moving) carries on.
    internal static BlowOutcome OutcomeOf(BlowImpact i, bool bled, bool felled, bool heavy) =>
        i.Glance ? BlowOutcome.Glance : !bled ? BlowOutcome.Stopped : felled || heavy && i.Weight >= 0.9f ? BlowOutcome.Through : BlowOutcome.Bite;

    /// The touch weighed: the swing's usual tip speed against what was measured.
    BlowImpact Weigh(Unit a, Unit t, in Swung swing, in Touch touch)
    {
        float length = 0;
        var last = swing.At(0).Tip;
        for (int k = 1; k <= 6; k++) { var p = swing.At(k / 6f).Tip; length += Microsoft.Xna.Framework.Vector3.Distance(p, last); last = p; }
        var to = t.Pos - a.Pos;
        float closing = to.LengthSquared() > 1e-4f ? Math.Clamp(Microsoft.Xna.Framework.Vector2.Dot(a.Vel - t.Vel, Microsoft.Xna.Framework.Vector2.Normalize(to)), -2, 6) : 0;
        float squareness = MathF.Abs(Microsoft.Xna.Framework.Vector3.Dot(touch.Dir, touch.Normal));
        return Weigh(touch.Speed, length / MathF.Max(0.05f, a.ActiveDuration), closing, squareness, Weapons.Shape(Weapons.Of(WeaponLook(a))).Mass, BlowOf(a, false, false));
    }
}
