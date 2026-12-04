using Microsoft.Xna.Framework;

namespace Ironfield;

/// Drawing a sea battle (docs/post-demo/NAVAL.md NV0): the swell and plain decks, rebuilt each frame into the men's own pass.
/// shortcut: a lit placeholder, not the ships; the cog's mesh and a water shader come with NV5.
sealed partial class BattleScreen
{
    // Alpha 0: the men's shader reads a colour's alpha as its surface pattern and metal, not as see-through.
    static readonly Color SeaDeepCol = new(36, 78, 104, 0), SeaCrestCol = new(78, 128, 146, 0), DeckCol = new(176, 141, 92, 0), DeckAltCol = new(154, 122, 78, 0),
        HullCol = new(84, 56, 36, 0), RailCol = new(59, 40, 25, 0), PlankCol = new(133, 96, 60, 0);

    void DrawSea3D()
    {
        if (battle.Sea is not { } sea) return;
        const float step = 3, half = 96;
        Vector3 W(float x, float z) => new(x, sea.Height(new(x, z), battle.Time), z);
        for (float x = -half; x < half; x += step)
            for (float z = -half; z < half; z += step)
            {
                Vector3 a = W(x, z), b = W(x + step, z), c = W(x + step, z + step), d = W(x, z + step);
                var n = Vector3.Normalize(Vector3.Cross(c - a, b - d));
                if (n.Y < 0) n = -n;
                Quad3D(a, b, c, d, n, Color.Lerp(SeaDeepCol, SeaCrestCol, MathHelper.Clamp(0.5f + (a.Y + c.Y) * 0.3f, 0, 1)));
            }
        foreach (var v in battle.Vessels) Hull3D(v);
        foreach (var p in battle.Planks)
        {
            if (p.Broken) continue;
            var along = Vector2.Normalize(p.EndB - p.EndA);
            var side = new Vector2(-along.Y, along.X) * Plank.Width / 2;
            Vector3 At(Vector2 q, Vessel on, Vector2 off) => new(q.X + off.X, on.DeckHeight(q) + 0.05f, q.Y + off.Y);
            Quad3D(At(p.EndA, p.A, -side), At(p.EndB, p.B, -side), At(p.EndB, p.B, side), At(p.EndA, p.A, side), Vector3.UnitY, PlankCol);
        }
    }

    void Hull3D(Vessel v)
    {
        // the same outline as Vessel.Contains, walked from stern to bow along each side
        float[] xs = { -1, -0.8f, -0.6f, -0.3f, -Vessel.Gate / v.HalfLength, Vessel.Gate / v.HalfLength, 0.3f, 0.6f, 0.8f, 1 };
        Vector2 Edge(float fx, float side) => v.World(v.Local(v.Clamp(v.World(new(fx * v.HalfLength, side * v.HalfBeam * 2)))));
        Vector3 Deck(Vector2 p, float up = 0) => new(p.X, v.DeckHeight(p) + up, p.Y);
        for (int i = 0; i + 1 < xs.Length; i++)
        {
            Vector2 a = Edge(xs[i], -1), b = Edge(xs[i + 1], -1), c = Edge(xs[i + 1], 1), d = Edge(xs[i], 1);
            Quad3D(Deck(a), Deck(b), Deck(c), Deck(d), Vector3.UnitY, i % 2 == 0 ? DeckCol : DeckAltCol);
            bool gate = MathF.Abs(xs[i] + xs[i + 1]) < 0.01f;
            foreach (var (p, q) in new[] { (a, b), (c, d) })
            {
                var along = q - p;
                var n = Vector3.Normalize(new Vector3(along.Y, 0, -along.X));
                Quad3D(new(p.X, v.Heave - 0.6f, p.Y), new(q.X, v.Heave - 0.6f, q.Y), Deck(q), Deck(p), n, HullCol);
                if (!gate) Beam3D(Deck(p, 0.8f), Deck(q, 0.8f), 0.14f, RailCol);
                Beam3D(Deck(p), Deck(p, 0.8f), 0.12f, RailCol);
            }
        }
        foreach (float end in new[] { -1f, 1f })
        {
            Vector2 p = Edge(end, -1), q = Edge(end, 1);
            var f = v.World(new(end, 0)) - v.Pos;
            Quad3D(new(p.X, v.Heave - 0.6f, p.Y), new(q.X, v.Heave - 0.6f, q.Y), Deck(q), Deck(p), new(f.X, 0, f.Y), HullCol);
            Beam3D(Deck(p, 0.8f), Deck(q, 0.8f), 0.14f, RailCol);
        }
    }

    /// IRONFIELD_SHOTS_FROM=sea: the spike's two hulls, formed up and then fighting.
    void SeaScene()
    {
        battle = Battle.SeaSpike(3, 1, true);
        SetWorld();
        selected.Clear();
        SetCommand(true);
        blend = 1;
        camFocus = Vector2.Zero;
    }
}
