using Microsoft.Xna.Framework;

namespace Ironfield;

/// The oars of a rowed hull (docs/post-demo/NAVAL.md): they pull while she has way on, trail aft at rest, are run in when
/// she is hooked or has struck, and those a ram or a sweep took are left as splintered stubs.
sealed partial class BattleScreen
{
    static readonly Color LoomCol = new(176, 140, 94, 0), BladeCol = new(196, 164, 112, 0), StubCol = new(214, 188, 138, 0);

    void Oars3D(Vessel v, Sea sea)
    {
        if (v.Def.Oars < 3 || v.Def.Id == "reed_skiff") return;
        if (battle.Linked(v) || v.Struck || battle.Grapplings.Any(g => g.A == v || g.B == v)) return; // run in
        float way = MathHelper.Clamp(MathF.Abs(v.Speed) / 2, 0, 1), beat = battle.Time * 3.1f + v.Id;
        int n = 0;
        for (float x = -v.HalfLength * 0.64f; x <= v.HalfLength * 0.64f; x += 1.55f)
        {
            if (MathF.Abs(x) < 1.8f) continue;
            foreach (int k in new[] { -1, 1 })
            {
                n++;
                float half = MathF.Abs(v.Local(v.Clamp(v.World(new(x, k * v.HalfBeam * 2)))).Y);
                Vector2 port = v.World(new(x, k * half));
                var from = new Vector3(port.X, v.DeckHeight(port) - v.Def.Deck * 0.3f, port.Y);
                if ((n * 37 % 101) / 101f > v.Oars) // gone: a stub with a pale broken end
                {
                    var end = v.World(new(x - 0.2f, k * (half + 0.8f)));
                    var stub = new Vector3(end.X, from.Y - 0.2f, end.Y);
                    Beam3D(from, stub, 0.06f, LoomCol);
                    Beam3D(stub, stub + (stub - from) * 0.22f, 0.025f, StubCol);
                    continue;
                }
                float swing = MathF.Sin(beat) * 1.1f * way, lift = MathF.Max(0, MathF.Cos(beat)) * 0.55f * way;
                var at = v.World(new(x - 1.5f * (1 - way) + swing, k * (half + 4.2f)));
                var tip = new Vector3(at.X, sea.Height(at, battle.Time) - 0.12f + lift, at.Y);
                var neck = Vector3.Lerp(from, tip, 0.78f);
                var inboard = from - (neck - from) * 0.12f;
                Beam3D(inboard, neck, 0.055f, LoomCol);
                // the blade: broad, set on edge, in the water on the pull
                Beam3D(neck, tip, 0.05f, BladeCol);
                Beam3D(Vector3.Lerp(neck, tip, 0.25f) + new Vector3(0, 0.09f, 0), tip + new Vector3(0, 0.09f, 0), 0.07f, BladeCol);
                Beam3D(Vector3.Lerp(neck, tip, 0.25f) - new Vector3(0, 0.07f, 0), tip - new Vector3(0, 0.07f, 0), 0.07f, BladeCol);
            }
        }
    }
}
