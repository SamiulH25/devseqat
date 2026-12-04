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
        const float step = 3, half = 96, far = 288, big = 24;
        var mid = command ? camFocus : battle.Player.Pos;
        var o = new Vector2(MathF.Round(mid.X / big) * big, MathF.Round(mid.Y / big) * big); // the fine water follows you
        Vector3 W(float x, float z) => new(x, sea.Height(new(x, z), battle.Time), z);
        void Water(float x, float z, float step)
        {
                Vector3 a = W(x, z), b = W(x + step, z), c = W(x + step, z + step), d = W(x, z + step);
                var n = Vector3.Normalize(Vector3.Cross(c - a, b - d));
                if (n.Y < 0) n = -n;
                float up = (a.Y + c.Y) * 0.5f / MathF.Max(0.15f, sea.State * Sea.Swell); // -1.5 in a trough to 1.5 on a crest
                var col = Color.Lerp(SeaDeepCol, SeaCrestCol, MathHelper.Clamp(0.4f + up * 0.35f, 0, 1));
                if (step < 4 && up > 1.1f) col = Color.Lerp(col, FoamCol, MathHelper.Clamp((up - 1.1f) * 0.9f, 0, 0.55f)); // the crests break white
                Quad3D(a, b, c, d, n, col);
        }
        for (float x = o.X - half; x < o.X + half; x += step)
            for (float z = o.Y - half; z < o.Y + half; z += step) Water(x, z, step);
        for (float x = o.X - far; x < o.X + far; x += big)
            for (float z = o.Y - far; z < o.Y + far; z += big)
                if (x < o.X - half || x >= o.X + half || z < o.Y - half || z >= o.Y + half) Water(x, z, big);
        for (float s = -half; s < half; s += step)
            foreach (var (p, q) in new[] { (new Vector2(s, -half), new Vector2(s + step, -half)), (new Vector2(s, half), new Vector2(s + step, half)),
                (new Vector2(-half, s), new Vector2(-half, s + step)), (new Vector2(half, s), new Vector2(half, s + step)) })
            {
                Vector3 a = W(o.X + p.X, o.Y + p.Y), b = W(o.X + q.X, o.Y + q.Y), down = new(0, -3, 0);
                Quad3D(a, b, b + down, a + down, Vector3.UnitY, SeaDeepCol);
            }
        foreach (var v in battle.Vessels)
            if (v.Afloat) { Hull3D(v); Sail3D(v); }
        DrawSeaFx(sea);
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

    /// A mast and a sail in her side's cloth, set aft of the gates and across her: whose she is, at any distance.
    void Sail3D(Vessel v)
    {
        var at = v.World(new(-v.HalfLength * 0.35f, 0));
        float deck = v.DeckHeight(at), top = deck + 11;
        Beam3D(new(at.X, deck, at.Y), new(at.X, top, at.Y), 0.35f, RailCol);
        if (v.Struck || v.Sinking > 0) return;
        var cloth = Style.Sides[battle.Options.Palette[v.Team]].Ui;
        cloth.A = 0;
        var across = v.World(new(-v.HalfLength * 0.35f, v.HalfBeam * 0.8f)) - at;
        var n = new Vector3(v.Forward.X, 0, v.Forward.Y);
        Beam3D(new(at.X - across.X, top - 0.5f, at.Y - across.Y), new(at.X + across.X, top - 0.5f, at.Y + across.Y), 0.18f, RailCol);
        float foot = command || Sailing && battle.Player.Vessel == v ? top - 1.6f : deck + 5; // furled where it would hide the view
        Quad3D(new(at.X - across.X, foot, at.Y - across.Y), new(at.X + across.X, foot, at.Y + across.Y),
            new(at.X + across.X, top - 0.5f, at.Y + across.Y), new(at.X - across.X, top - 0.5f, at.Y - across.Y), n, cloth);
    }

    /// IRONFIELD_SHOTS_FROM=sea: the quick battle's sea fight.
    void SeaScene() => BeginQuickBattle(QuickBattleConfig.FromPreset("SEA FIGHT", 3));
}
