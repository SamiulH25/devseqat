using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ironfield;

/// Drawing a sea battle (docs/post-demo/NAVAL.md): the swell through the world's water shader, and plain decks, rebuilt each frame.
sealed partial class BattleScreen
{
    // Alpha 0 on the timber: the men's shader reads a colour's alpha as its surface pattern and metal, not as see-through.
    static readonly Color SeaCol = new(52, 88, 112), SeaCrestCol = new(78, 128, 146, 0), DeckCol = new(176, 141, 92, 0), DeckAltCol = new(154, 122, 78, 0),
        HullCol = new(84, 56, 36, 0), RailCol = new(59, 40, 25, 0), PlankCol = new(133, 96, 60, 0);

    readonly Verts<VertexPNCT> seaWater = new();

    /// The swell as a mesh for the world's water shader: tagged as still water with x = 4.9, which marks open sea
    /// (world.glsl); alpha under 1 is foam on the crest.
    void BuildSeaWater()
    {
        if (battle.Sea is not { } sea) return;
        const float step = 3, half = 96, far = 288, big = 24, horizon = 900;
        var mid = command ? camFocus : battle.Player.Pos;
        var o = new Vector2(MathF.Round(mid.X / big) * big, MathF.Round(mid.Y / big) * big); // the fine water follows you
        var uv = new Vector2(4.9f, -10);
        float amp = MathF.Max(0.15f, sea.State * Sea.Swell);
        seaWater.N = 0;
        VertexPNCT At(float x, float z)
        {
            var p = new Vector2(x, z);
            float h = sea.Height(p, battle.Time);
            var n = new Vector3(h - sea.Height(p + new Vector2(0.5f, 0), battle.Time), 0.5f, h - sea.Height(p + new Vector2(0, 0.5f), battle.Time));
            var col = SeaCol;
            col.A = (byte)(255 * (1 - MathHelper.Clamp((h / amp - 0.9f) * 0.9f, 0, 0.6f))); // the crests break white
            return new(new Vector3(x, h, z), Vector3.Normalize(n), col, uv);
        }
        void Tri(VertexPNCT a, VertexPNCT b, VertexPNCT c) { seaWater.Add(a); seaWater.Add(b); seaWater.Add(c); }
        void Quad(VertexPNCT a, VertexPNCT b, VertexPNCT c, VertexPNCT d) { Tri(a, b, c); Tri(a, c, d); }
        void Water(float x, float z, float step) => Quad(At(x, z), At(x + step, z), At(x + step, z + step), At(x, z + step));
        for (float x = o.X - half; x < o.X + half; x += step)
            for (float z = o.Y - half; z < o.Y + half; z += step) Water(x, z, step);
        for (float x = o.X - far; x < o.X + far; x += big)
            for (float z = o.Y - far; z < o.Y + far; z += big)
                if (x < o.X - half || x >= o.X + half || z < o.Y - half || z >= o.Y + half) Water(x, z, big);
        // Skirts close the cracks between the fine water and the coarse.
        for (float s = -half; s < half; s += step)
            foreach (var (p, q) in new[] { (new Vector2(s, -half), new Vector2(s + step, -half)), (new Vector2(s, half), new Vector2(s + step, half)),
                (new Vector2(-half, s), new Vector2(-half, s + step)), (new Vector2(half, s), new Vector2(half, s + step)) })
            {
                VertexPNCT a = At(o.X + p.X, o.Y + p.Y), b = At(o.X + q.X, o.Y + q.Y), c = b, d = a;
                c.Position.Y -= 3; d.Position.Y -= 3;
                Quad(a, b, c, d);
            }
        // One flat sheet under the deepest trough carries the water on to the horizon.
        VertexPNCT Flat(float x, float z) => new(new Vector3(o.X + x, -1.6f * amp, o.Y + z), Vector3.Up, SeaCol, uv);
        Quad(Flat(-horizon, -horizon), Flat(horizon, -horizon), Flat(horizon, horizon), Flat(-horizon, horizon));
    }

    void DrawSeaWater(Shading sh, bool shadows, bool depthOnly)
    {
        var gd = GraphicsDevice;
        gd.RasterizerState = RasterizerState.CullNone;
        gd.BlendState = depthOnly ? Shading.DepthOnlyBlend : BlendState.Opaque;
        gd.DepthStencilState = DepthStencilState.Default;
        sh.Setup(sh.World, view * proj, eye, realTime, shadows, 0.15f + sh.ShadowTexelMetres);
        sh.World.CurrentTechnique = sh.World.Techniques["Foliage"]; // the water branch lives there
        sh.World.CurrentTechnique.Passes[0].Apply();
        seaWater.Draw(gd, PrimitiveType.TriangleList, seaWater.N / 3);
    }

    /// The ships and what is on the sea, solid and lit, in the men's own pass.
    /// shortcut: plain hulls, not the cog and longship meshes; those come with NV5.
    void DrawSea3D()
    {
        if (battle.Sea is not { } sea) return;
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
    void SeaScene()
    {
        var cfg = QuickBattleConfig.FromPreset("SEA FIGHT", 3);
        if (float.TryParse((Environment.GetEnvironmentVariable("IRONFIELD_WEATHER") ?? "").Split(',')[0], System.Globalization.CultureInfo.InvariantCulture, out var hour)) cfg.Hour = hour;
        BeginQuickBattle(cfg);
    }
}
