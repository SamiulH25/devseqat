using Microsoft.Xna.Framework;

namespace Ironfield;

/// The oars of a rowed hull (docs/post-demo/NAVAL.md): they pull while she has way on, trail aft at rest, are run in when
/// she is hooked or has struck, and those a ram or a sweep took are left as splintered stubs.
sealed partial class BattleScreen
{
    static readonly Color LoomCol = new(112, 82, 52, 0), BladeCol = new(150, 108, 68, 0), StubCol = new(214, 188, 138, 0);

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
                var at = v.World(new(x - 1.5f * (1 - way) + swing, k * (half + 3.4f)));
                float water = sea.Height(at, battle.Time);
                var tip = new Vector3(at.X, water + 0.18f - 0.6f * way + lift, at.Y);
                var neck = Vector3.Lerp(from, tip, 0.68f);
                Beam3D(from - (neck - from) * 0.1f, neck, 0.06f, LoomCol);
                // the blade: a broad flat board set on edge, its end under the water on the pull
                var along = Vector3.Normalize(tip - neck);
                var flat = Vector3.Normalize(Vector3.Cross(Vector3.Up, along));
                var edge = Vector3.Normalize(Vector3.Cross(along, flat) + flat) * 0.28f;
                var normal = Vector3.Normalize(Vector3.Cross(along, edge));
                Quad3D(neck - edge * 0.35f, tip - edge, tip + edge, neck + edge * 0.35f, normal, BladeCol);
                Quad3D(neck + edge * 0.35f, tip + edge, tip - edge, neck - edge * 0.35f, -normal, BladeCol);
            }
        }
    }
}
