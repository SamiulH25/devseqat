using Microsoft.Xna.Framework;

namespace Ironfield;

public static partial class SelfTest
{
    /// The view rotates the light in screen space. A coastal river must clear its bed without lying on the sea plane.
    static void RenderMath()
    {
        var sun = Vector3.Normalize(new Vector3(-1, -1, 0));
        var front = Sky.ScreenLight(Matrix.Identity, sun);
        var back = Sky.ScreenLight(Matrix.CreateRotationY(MathF.PI), sun);
        Check(front.X > 0 && front.Y < 0 && MathF.Abs(front.X + back.X) < 0.001f && back.Y < 0, "orbit reverses horizontal contact light only");
        Check(Sky.ScreenLight(Matrix.Identity, Vector3.UnitZ) == Vector2.Zero, "no ray looking into light");
        Check(World.ChannelLevel(3, 2, 0) == 3, "preserve clear channel");
        Check(World.ChannelLevel(-1, 1, 0) > 1, "raised river bed stays covered");
        float mouth = World.ChannelLevel(-2, -3, 0);
        Check(mouth < 0 && mouth > -0.1f, "river meets sea just below its surface");
    }
}
