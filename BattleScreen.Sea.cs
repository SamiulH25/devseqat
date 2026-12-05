using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ironfield;

/// Drawing a sea battle (docs/post-demo/NAVAL.md): the swell through the world's water shader, the hull models, and sails.
sealed partial class BattleScreen
{
    // Alpha 0 on the timber: the men's shader reads a colour's alpha as its surface pattern and metal, not as see-through.
    static readonly Color SeaCol = new(52, 88, 112), SeaCrestCol = new(78, 128, 146, 0),         RailCol = new(59, 40, 25, 0), PlankCol = new(150, 110, 70, 0);

    readonly Verts<VertexPNCT> seaWater = new();

    /// The swell as a mesh for the world's water shader: tagged as still water with x = 4.9, which marks open sea
    /// (world.glsl); alpha under 1 is foam on the crest.
    void BuildSeaWater()
    {
        if (battle.Sea is not { } sea) return;
        const float step = 3, half = 96, far = 288, big = 24, horizon = 3200;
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
            float foam = MathHelper.Clamp((h / amp - 0.9f) * 0.9f, 0, 0.6f); // the crests break white
            if (shoreLand != null && MathF.Abs(x) < 260 && MathF.Abs(z) < 260 && shoreLand.Height(p) is var land && land > -2.4f)
                foam = MathF.Max(foam, MathHelper.Clamp((land + 2.4f) * 0.45f, 0, 0.9f) * (0.8f + 0.2f * MathF.Sin(battle.Time * 1.3f + x * 0.21f + z * 0.17f))); // surf, breathing
            col.A = (byte)(255 * (1 - foam));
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

    /// Sea air is clearer than a valley's: the water runs on to the sky and a shore keeps its colour.
    static readonly Vector2 SeaFog = new(260, 1900);

    void DrawSeaWater(Shading sh, bool shadows, bool depthOnly)
    {
        var gd = GraphicsDevice;
        sh.Fog = SeaFog;
        gd.RasterizerState = RasterizerState.CullNone;
        gd.BlendState = depthOnly ? Shading.DepthOnlyBlend : BlendState.Opaque;
        gd.DepthStencilState = DepthStencilState.Default;
        sh.Setup(sh.World, view * proj, eye, realTime, shadows, 0.15f + sh.ShadowTexelMetres);
        sh.World.CurrentTechnique = sh.World.Techniques["Foliage"]; // the water branch lives there
        sh.World.CurrentTechnique.Passes[0].Apply();
        seaWater.Draw(gd, PrimitiveType.TriangleList, seaWater.N / 3);
    }

    /// The ships and what is on the sea, solid and lit, in the men's own pass.
    void DrawSea3D()
    {
        if (battle.Sea is not { } sea) return;
        seen = new BoundingFrustum(view * proj);
        Hulls3D();
        foreach (var v in battle.Vessels)
            if (v.Afloat && InView(v)) { Stairs3D(v); Oars3D(v, sea); Scars3D(v); Rig3D(v); Lantern(v); }
        DrawBoarding(sea);
        Overboards(sea);
        DrawMounts();
        DrawCoast();
        DrawSeaFx(sea);
    }

    /// Her model (Data/meshes/ships.bin, tools/gltf/blockbench/gen_ships.js), laid on the deck the sim walks: it heaves,
    /// pitches and rolls with it. Parts marked as the side's (material 1) take her
    /// colours; material 2 is metal. Their U and V point at the ships' painted textures (ships_tex.png).
    /// A margin round her, so a ship just out of sight still throws her shadow into it.
    bool InView(Vessel v) => seen!.Intersects(new BoundingSphere(new Vector3(v.Pos.X, 8, v.Pos.Y), v.HalfLength + 14));

    BoundingFrustum? seen;
    readonly List<(Vessel V, MeshKit3D.Vert[] Verts, int At)> hullJobs = new();

    /// The models are the bulk of a fleet's vertices: their places are set out first, then each is laid on its own core.
    void Hulls3D()
    {
        if (host.MeshKit == null) return;
        hullJobs.Clear();
        int total = 0;
        foreach (var v in battle.Vessels)
            if (v.Afloat && InView(v) && host.MeshKit.Parts.TryGetValue("ship_" + v.Def.Id, out var mesh))
            {
                hullJobs.Add((v, mesh, units3D.N + total));
                total += mesh.Length;
            }
        units3D.Reserve(total);
        var into = units3D.A;
        Parallel.For(0, hullJobs.Count, i => Hull3D(hullJobs[i].V, hullJobs[i].Verts, into, hullJobs[i].At));
        units3D.N += total;
    }

    void Hull3D(Vessel v, MeshKit3D.Vert[] verts, VertexPNCT[] into, int at)
    {
        var side = Style.Sides[battle.Options.Palette[v.Team]].Ui;
        Vector2 ahead = v.Forward, across = v.World(new(0, 1)) - v.Pos;
        float level = v.Heave, pitch = (v.DeckHeight(v.World(new(1, 0))) - v.DeckHeight(v.Pos)), roll = v.DeckHeight(v.World(new(0, 1))) - v.DeckHeight(v.Pos);
        float moon = 1 + Sky.Night * 0.5f; // tarred timber catches the moon, or a hull is lost in the water
        foreach (ref readonly var m in verts.AsSpan())
        {
            // model: x across, y up from the water, z toward the bow
            var p = v.Pos + ahead * m.Pos.Z + across * m.Pos.X;
            var n = new Vector3(ahead.X * m.Norm.Z + across.X * m.Norm.X, m.Norm.Y, ahead.Y * m.Norm.Z + across.Y * m.Norm.X);
            var col = m.MatId == 1 ? new Color(side.R * m.R / 255, side.G * m.G / 255, side.B * m.B / 255) : new Color(m.R, m.G, m.B);
            if (moon > 1) col = new Color(MathF.Min(1, col.R / 255f * moon), MathF.Min(1, col.G / 255f * moon), MathF.Min(1, col.B / 255f * moon));
            col.A = (byte)(m.MatId == 2 ? 9 : 0); // the shader's pattern (none) and how metal
            into[at++] = new VertexPNCT(new(p.X, m.Pos.Y + level + pitch * m.Pos.Z + roll * m.Pos.X, p.Y), n, col, new Vector2(m.U, m.V));
        }
    }

    /// Her hurts, worn on her sides in place of a health bar: a patch of stove-in planking for each share of hull lost.
    void Scars3D(Vessel v)
    {
        int holes = Math.Min((int)((1 - v.Hp / v.Def.Hp) * 18), 14);
        var torn = breaches.Where(b => b.On == v).ToList();
        if (holes <= 0 && torn.Count == 0) return;
        holes = Math.Max(0, holes);
        int ship = battle.Vessels.IndexOf(v);
        Vector2 ahead = v.Forward, across = v.World(new(0, 1)) - v.Pos;
        float pitch = v.DeckHeight(v.World(new(1, 0))) - v.DeckHeight(v.Pos), roll = v.DeckHeight(v.World(new(0, 1))) - v.DeckHeight(v.Pos);
        Color hollow = new(16, 10, 6, 0), shade = new(38, 24, 14, 0), split = new(204, 162, 106, 0), plank = new(92, 62, 38, 0);
        for (int i = 0; i < holes + torn.Count * 3; i++)
        {
            bool breach = i >= holes; // where a stem went in: three great ones close together, high up her side
            var hit = breach ? torn[(i - holes) / 3] : default;
            float big = breach ? 2.2f + hit.Hard - (i - holes) % 3 * 0.4f : 1.45f;
            float Roll01(int k) => (uint)Rng.Mix(ship * 131 + i, k) % 1000 / 1000f; // fixed places: a scar stays where it was struck
            float side = breach ? MathF.Sign(hit.At.Y) : i % 2 == 0 ? 1 : -1, up = v.DeckY * (breach ? 0.5f + 0.2f * ((i - holes) % 3) : 0.52f + 0.24f * Roll01(2));
            float along = breach ? Math.Clamp(hit.At.X + ((i - holes) % 3 - 1) * 1.1f, -v.HalfLength * 0.6f, v.HalfLength * 0.6f) : (Roll01(1) - 0.5f) * v.HalfLength * 1.2f;
            VertexPNCT At(Vector2 q, float outward, Color col) // q: along the hull, up it
            {
                q *= big;
                float z = along + q.X, x = side * (v.HalfBeam + outward);
                var p = v.Pos + ahead * z + across * x;
                var n = Vector2.Normalize(across * side);
                return new(new Vector3(p.X, v.Heave + pitch * z + roll * x + up + q.Y, p.Y), new Vector3(n.X, 0.2f, n.Y), col, new Vector2(SparU + q.X / 2, q.Y));
            }
            void Tri(Vector2 a, Vector2 b, Vector2 c, float outward, Color col)
            {
                units3D.Add(At(a, outward, col)); units3D.Add(At(b, outward, col)); units3D.Add(At(c, outward, col));
                units3D.Add(At(a, outward, col)); units3D.Add(At(c, outward, col)); units3D.Add(At(b, outward, col));
            }
            // a ragged mouth: its edge torn point by point, dark within, pale where the timber broke
            const int Points = 14;
            Span<Vector2> rim = stackalloc Vector2[Points];
            for (int p = 0; p < Points; p++)
            {
                float turn = p * MathF.Tau / Points, jag = (p % 2 == 0 ? 0.62f : 1.15f) + 0.35f * Roll01(50 + p);
                rim[p] = new(MathF.Cos(turn) * 0.55f * jag, MathF.Sin(turn) * 0.3f * jag);
            }
            for (int p = 0; p < Points; p++)
            {
                Vector2 a = rim[p], b = rim[(p + 1) % Points];
                Tri(Vector2.Zero, a * 0.82f, b * 0.82f, 0.05f, hollow);
                Tri(a * 0.82f, a * 1.12f, b * 0.82f, 0.06f, p % 2 == 0 || breach ? split : plank);
                Tri(b * 0.82f, a * 1.12f, b * 1.12f, 0.06f, shade);
                if (p % 3 == 1) Tri(a * 0.8f, a * 1.6f + new Vector2(0.05f, -0.04f), b * 0.9f, 0.1f, split); // a splinter standing proud
            }
            for (int rib = -1; rib <= 1; rib++) // her frames showing, one of them snapped
            {
                float x = rib * 0.24f, top = rib == 0 ? 0.02f : 0.24f;
                Tri(new(x - 0.04f, -0.24f), new(x + 0.04f, -0.24f), new(x + 0.04f, top), 0.08f, plank);
                Tri(new(x - 0.04f, -0.24f), new(x + 0.04f, top), new(x - 0.04f, top - 0.08f), 0.08f, plank);
            }
            // a strake sprung loose, hanging by one end
            Vector2 root = new(-0.55f, 0.18f), tip = root + new Vector2(0.9f + 0.5f * Roll01(41), -0.3f - 0.5f * Roll01(42)), thick = new(0.03f, 0.13f);
            Tri(root, tip, tip + thick, 0.18f, plank);
            Tri(root, tip + thick, root + thick, 0.18f, plank);
            Tri(tip, tip + thick, tip + new Vector2(0.22f, 0.02f), 0.18f, split);
        }
    }

    float boardsSeenAt, oarAt;

    /// The broad stairs up to her castles, tread by tread, as the men walk them (Vessel.Rise).
    void Stairs3D(Vessel v)
    {
        if (v.Def.AftCastle > 0) Flight(v, -Vessel.AftEdge * v.HalfLength + Vessel.Stair, -1, v.Def.AftCastle);
        if (v.Def.ForeCastle > 0) Flight(v, Vessel.ForeEdge * v.HalfLength - Vessel.Stair, 1, v.Def.ForeCastle);
    }

    void Flight(Vessel v, float foot, int way, float height)
    {
        var timber = new Color(70, 46, 28, 0);
        foreach (float lane in new[] { -0.94f, 0.94f })
        {
            float top = foot + way * Vessel.Stair;
            Vector2 a = v.World(new(foot, lane * v.HalfBeam * 0.8f)), b = v.World(new(top, lane * v.HalfBeam * 0.8f));
            var from = new Vector3(a.X, v.DeckHeight(a) + 0.95f, a.Y);
            var to = new Vector3(b.X, v.DeckHeight(b) + 0.95f, b.Y);
            Beam3D(from, to, 0.075f, timber);
            for (float t = 0; t <= 1; t += 0.5f) { var p = Vector3.Lerp(from, to, t); Beam3D(p, p - new Vector3(0, 0.95f, 0), 0.06f, timber); }
        }
        int steps = (int)MathF.Ceiling(height / 0.5f);
        float run = Vessel.Stair / steps, rise = height / steps;
        Color tread = new(142, 102, 64, 0), riser = new(114, 80, 50, 0), nose = new(86, 58, 38, 0);
        Vector3 At(float x, float z, float up)
        {
            var p = v.World(new(x, z));
            return new(p.X, v.DeckHeight(p) - v.Rise(x) + up, p.Y);
        }
        void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col)
        {
            var n = Vector3.Normalize(Vector3.Cross(c - a, d - b));
            if (Vector3.Dot(n, eye - a) < 0) n = -n;
            VertexPNCT P(Vector3 q, float u, float w) => new(q, n, col, new Vector2(SparU + u, w));
            units3D.Add(P(a, 0, 0)); units3D.Add(P(b, 1, 0)); units3D.Add(P(c, 1, 0.4f));
            units3D.Add(P(a, 0, 0)); units3D.Add(P(c, 1, 0.4f)); units3D.Add(P(d, 0, 0.4f));
        }
        for (int i = 0; i < steps; i++)
        {
            float x0 = foot + way * i * run, x1 = foot + way * (i + 1) * run, low = i * rise, high = (i + 1) * rise;
            // as wide as the deck there
            float w0 = v.Local(v.Clamp(v.World(new(x0, 99)))).Y - 0.15f, w1 = v.Local(v.Clamp(v.World(new(x1, 99)))).Y - 0.15f;
            Face(At(x0, -w0, low), At(x0, w0, low), At(x0, w0, high), At(x0, -w0, high), riser);
            Face(At(x0, -w0, high), At(x0, w0, high), At(x1, w1, high), At(x1, -w1, high), tread);
            Face(At(x0, -w0, high), At(x0, w0, high), At(x0, w0, high + 0.05f), At(x0, -w0, high + 0.05f), nose);
            foreach (int s in new[] { -1, 1 }) Face(At(x0, s * w0, 0), At(x1, s * w1, 0), At(x1, s * w1, high), At(x0, s * w0, high), nose);
        }
    }
    Engine? mountLook; // one stand-in engine, laid at each mount in turn for the land engines' model

    /// Her engines behind their mantlets, and the bolts in flight.
    void DrawMounts()
    {
        mountLook ??= new Engine { Def = Engines.Get("scorpion") };
        foreach (var v in battle.Vessels)
        {
            if (!v.Afloat || v.Def.Engines == 0) continue;
            var h = Style.Sides[battle.Options.Palette[v.Team]];
            for (int i = 0; i < v.Def.Engines; i++)
            {
                var at = Battle.MountSpot(v, i);
                var outward = i == 0 ? v.Forward : Vector2.Normalize(v.World(new(0, MathF.Sign(Battle.MountLocal(v, i).Y))) - v.Pos);
                (mountLook.Pos, mountLook.Reload) = (at, MathF.Max(0, v.MountReady[i]) * mountLook.Def.Reload / Battle.MountReload);
                var fr = new EFrame(G(at, 0.35f), outward);
                Box3D(fr, -0.85f, -1, -0.8f, 0.85f, 0.03f, 0.8f, OakDark); // its level bed, bedded into stair or deck
                Bolter3D(mountLook, fr, h.Cloth, OakDark, 0.85f); // timber, not the side's pale trim
                foreach (int side in new[] { -1, 1 }) // the mantlet: planked screens either side of the throwing arm, banded in her colour
                {
                    for (int k = 0; k < 3; k++)
                        Box3D(fr, side * (1.25f + k * 0.34f) - 0.15f, 0, 0.7f - k * 0.16f, side * (1.25f + k * 0.34f) + 0.15f, 1.45f - 0.07f * (k % 2), 0.86f - k * 0.16f, k % 2 == 0 ? OakMid : OakDark);
                    Box3D(fr, side * 1.6f - 0.52f, 0.95f, 0.56f, side * 1.6f + 0.52f, 1.12f, 0.9f, h.Cloth);
                }
            }
        }
        foreach (var shot in battle.SeaShots)
        {
            float far = Vector2.Distance(shot.From, shot.To), t = (battle.Time - shot.At) / (far / 60);
            if (t is < 0 or > 1) continue;
            Vector3 Along(float k)
            {
                var p = Vector2.Lerp(shot.From, shot.To, k);
                return G(p, 0) + new Vector3(0, 1.3f + MathF.Sin(MathF.PI * k) * far * 0.04f - (shot.Hit ? 0 : k * 1.3f), 0);
            }
            var head = Along(t);
            var tail = Along(MathF.Max(0, t - 2.2f / far));
            Beam3D(tail, head, 0.07f, OakLight);
            Beam3D(Vector3.Lerp(tail, head, 0.82f), head, 0.11f, IronDark);
        }
    }

    /// The drum of the nearest ship under oars, quicker the faster she goes.
    void OarBeat(Vector2 ear)
    {
        if (realTime < oarAt) return;
        var rowing = battle.Vessels.Where(v => v.Afloat && v.Def.Oars > 0 && v.Sinking <= 0 && !v.Struck && MathF.Abs(v.Speed) > 0.8f && !battle.Linked(v))
            .MinBy(v => Vector2.DistanceSquared(v.Pos, ear));
        if (rowing == null) return;
        float far = Vector2.Distance(rowing.Pos, ear);
        host.Audio?.Play(Cue.OarStroke, Math.Clamp(1.1f - far / 120, 0, 0.7f), distant: far > 55);
        oarAt = realTime + MathHelper.Clamp(2.4f - MathF.Abs(rowing.Speed) * 0.3f, 1.1f, 2.2f);
    }
    bool shotInfo; // the shots hold INFO MODE

    /// A near look at the first grapple or gangboard, for the shots.
    void SeaClose(float distance, bool hooks = false)
    {
        var mid = !hooks && battle.Planks.FirstOrDefault(p => !p.Broken) is { } plank ? (plank.EndA + plank.EndB) / 2
            : battle.Grapplings.Select(g => (g.A.Clamp(g.B.Pos) + g.B.Clamp(g.A.Pos)) / 2).FirstOrDefault(battle.Flagship!.Pos);
        camFocus = mid; camPitch = 0.8f; zoom = distance * 1.7f;
        if (battle.Grapplings.Select(g => g.A).Concat(battle.Planks.Select(p => p.A)).FirstOrDefault() is { } a) camYaw = a.Yaw + 0.25f;
    }

    /// IRONFIELD_SHOTS_FROM=sea: the quick battle's sea fight.
    void SeaScene()
    {
        var cfg = QuickBattleConfig.FromPreset("SEA FIGHT", 3);
        if (float.TryParse((Environment.GetEnvironmentVariable("IRONFIELD_WEATHER") ?? "").Split(',')[0], System.Globalization.CultureInfo.InvariantCulture, out var hour)) cfg.Hour = hour;
        if (Environment.GetEnvironmentVariable("IRONFIELD_FLEETS")?.Split(',') is { Length: 2 } two)
            (cfg.Player.Fleet, cfg.Enemy.Fleet) = (int.Parse(two[0]), int.Parse(two[1]));
        if (Environment.GetEnvironmentVariable("IRONFIELD_WEATHER")?.Split(',') is { Length: > 1 } sky && sky[1] != "0") cfg.WeatherKind = 2; // rain: the storm
        if (Enum.TryParse<SeaField>(Environment.GetEnvironmentVariable("IRONFIELD_WATER"), out var water)) cfg.Water = water;
        BeginQuickBattle(cfg);
    }
}
