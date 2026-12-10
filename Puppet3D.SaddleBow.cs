using Microsoft.Xna.Framework;

namespace Ironfield;

/// <summary>
/// Shooting a bow from the saddle (drawing only). The rider stands a little in his stirrups and turns at the waist to the
/// mark; the arrow lies on a line from the jaw along that aim, with the bow arm straight at one end of it and the string
/// elbow behind the other. Between shots the string hand goes down to the quiver at his hip for the next shaft.
/// </summary>
sealed partial class Puppet3D
{
    /// Where a rider's quiver hangs (torso space): at the right hip, under the string hand.
    static readonly Vector3 HipQuiver = new(0.21f, 1.00f, -0.10f);

    /// Which way he shoots, in degrees off the horse's nose (negative is to the left, his easy side). A mark behind the
    /// right quarter is taken over the horse's tail from the left.
    static float SaddleAim(Unit u)
    {
        float rel = MathHelper.ToDegrees(MathHelper.WrapAngle((u.IsPlayer ? u.ViewFacing : u.AimYaw) - u.ViewHeading));
        return rel > 140f ? -150f : Math.Clamp(rel, -150f, 100f);
    }

    /// How far the chest is turned past the aim, bow shoulder leading.
    static float SideOn(float draw) => 30f + 30f * draw;

    readonly record struct BowHands(Vector3 Bow, Vector3 Draw, Vector3 Up, Vector3 Right, Vector3 Fwd, Vector3 BowPole, Vector3 DrawPole, bool Arrow, bool OnString);

    static BowHands SaddleBowHands(Unit u, float aimDeg, float draw, Vector3 shoulder, Vector3 head, Vector3 quiver)
    {
        var level = RotY(Vector3.UnitZ, aimDeg);
        var side = RotY(Vector3.UnitX, aimDeg);
        var aim = Vector3.Normalize(level + Vector3.UnitY * 0.07f);
        var jaw = head + side * 0.10f + level * 0.05f;

        // Full draw: the bow hand is where the arrow's line leaves the reach of a straight arm.
        var w = jaw - shoulder;
        float reach = (UpperArm + Forearm) * 0.97f, along = Vector3.Dot(w, aim);
        float full = MathF.Sqrt(MathF.Max(0, along * along - w.LengthSquared() + reach * reach)) - along;
        var held = jaw + aim * full;
        var ready = shoulder + Vector3.Normalize(level * 0.85f - Vector3.UnitY * 0.45f + side * 0.22f) * reach * 0.82f;

        bool loosed = u.Action == UnitAction.Recover;
        bool nocking = !loosed && !u.Charging && u.Pull <= 0;
        float raise = loosed ? 1f : MathHelper.SmoothStep(0f, 1f, Math.Clamp(draw / 0.4f, 0f, 1f));
        var bow = Vector3.Lerp(ready, held, raise);
        var line = Vector3.Normalize(Vector3.Lerp(level - Vector3.UnitY * 0.12f, aim, raise));
        var brace = bow - line * 0.17f;
        var flown = jaw - aim * 0.13f + side * 0.09f + Vector3.UnitY * 0.02f;

        Vector3 hand;
        bool arrow = true, onString = true;
        if (loosed) { hand = flown; arrow = onString = false; }
        else if (nocking)
        {
            // Down to the quiver, then up with the shaft and onto the string.
            float n = Math.Clamp(1f - u.Cooldown / Puppet.NockReach, 0f, 1f);
            hand = n < 0.45f ? Vector3.Lerp(flown, quiver + Vector3.UnitY * 0.08f, MathHelper.SmoothStep(0f, 1f, n / 0.45f))
                : Vector3.Lerp(quiver + Vector3.UnitY * 0.08f, brace, MathHelper.SmoothStep(0f, 1f, (n - 0.45f) / 0.55f));
            arrow = n >= 0.45f;
            onString = n > 0.95f;
        }
        else hand = Vector3.Lerp(brace, jaw, draw);

        // The bow is canted outward while low, near upright at the draw, and rolls forward in the hand after the loose.
        float cant = MathHelper.ToRadians(MathHelper.Lerp(34f, 10f, raise));
        var up = Vector3.UnitY * MathF.Cos(cant) + side * MathF.Sin(cant);
        if (loosed) up = Vector3.Normalize(up + level * 0.55f * Math.Clamp(1f - u.ActionTimer / 0.25f, 0f, 1f));
        var right = Vector3.Normalize(Vector3.Cross(up, line));
        up = Vector3.Cross(line, right);
        return new(bow, hand, up, right, line,
            -side - Vector3.UnitY * 0.35f,
            Vector3.Normalize(-level * 0.7f + side * 0.7f + Vector3.UnitY * (0.25f * raise - (nocking ? 0.5f : 0f))),
            arrow, onString);
    }
}
