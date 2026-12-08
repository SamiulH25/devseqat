using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ironfield;

/// The shape a piece of an effect takes; the numbers are vfx.glsl's.
enum FxKind : byte { Glow, Spark, Flame, Smoke, Ring, Rune, Shaft, Bolt, Shard, Wisp, Dome, Crack, Mote, Pool, Fog, Ray }

/// How a piece lies in the world: facing the camera, stretched along its flight, or flat on the ground following its shape.
enum FxShape : byte { Face, Streak, Ground }

/// A flying piece. Size and colour run from the first to the second over its life.
struct FxPart
{
    public FxKind Kind;
    public FxShape Shape;
    public Vector3 Pos, Vel;
    public float Age, Life, Size, Grow, Gravity, Drag, Spin, Rot, Bright, Stretch, Seed;
    /// The cast it belongs to, so a broken one can be taken back (0 = none).
    public int Group;
    /// Turns round this axis as it flies (radians a second), for whirls.
    public Vector2 Pivot;
    public float Swirl;
    public Color From, To;
    /// Set by the engine from `Vfx.Deep`.
    public bool Deep;
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
struct FxVertex : IVertexType
{
    public Vector3 Pos; public Color Col; public Vector2 UV; public Vector4 Data;
    public static readonly VertexDeclaration Declaration = new(
        new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
        new VertexElement(12, VertexElementFormat.Color, VertexElementUsage.Color, 0),
        new VertexElement(16, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0),
        new VertexElement(24, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 1));
    readonly VertexDeclaration IVertexType.VertexDeclaration => Declaration;
}

/// The spell effects engine. A spell is a "play": a function called each step for as long as it lasts, which throws
/// particles (they fly on by themselves) and draws shapes for that frame only (bolts, runes, domes). Pure drawing.
sealed class Vfx
{
    const int MaxParts = 7000;
    const float DeepKind = 32; // vfx.glsl reads kinds from here up as deep

    struct Prim { public FxKind Kind; public FxShape Shape; public Vector3 A, B; public float Size, Rot, Age, Bright, Seed; public Color Col; public bool Deep; }

    readonly FxPart[] parts = new FxPart[MaxParts];
    int count;
    readonly List<Prim> prims = new();
    readonly List<(Vector2 At, float Radius, float Rise, Color Col, float Alpha, float Bright, float Seed, bool Deep)> domes = new();
    readonly List<(float Born, float Life, Action<float, float, float> Frame, int Group, bool Deep)> plays = new();
    FxVertex[] verts = new FxVertex[4096];
    int n;
    float clock;
    public readonly Random Rng = new(11);
    public Func<Vector2, float> Ground = _ => 0;
    /// Share of the particles asked for that are thrown (quality).
    public float Density = 1;
    /// Lights this step's effects cast, for the screen to hand to the shaders.
    public readonly List<(Vector2 At, float Height, Color Col, float Strength, float Reach)> Lights = new();
    /// A ripple of bent air: where, how far it has run (0..1) and how strong.
    public (Vector3 At, float K, float Strength) Shock;

    public bool Busy => count > 0 || plays.Count > 0;
    public int Parts => count;

    public void Clear() { count = 0; plays.Clear(); prims.Clear(); domes.Clear(); Lights.Clear(); Shock = default; clock = 0; }

    /// Run `frame(t, k, dt)` every step for `life` seconds: t = seconds in, k = 0..1 of the way through.
    public void Play(float life, Action<float, float, float> frame, float delay = 0) => plays.Add((clock + delay, life, frame, Group, Deep));

    /// What is played and thrown now belongs to this cast.
    public int Group;
    /// What is played and thrown now keeps its colour: little white in its core and no overdriving (Valour).
    public bool Deep;

    /// A cast came to nothing: take back what it had not yet shown.
    public void Drop(int group)
    {
        plays.RemoveAll(p => p.Group == group);
        for (int i = 0; i < count; i++) if (parts[i].Group == group) parts[i--] = parts[--count];
    }

    public void Step(float dt)
    {
        clock += dt;
        prims.Clear(); domes.Clear(); Lights.Clear();
        Shock.K += dt * 1.8f;
        if (Shock.K >= 1) Shock = default;
        for (int i = plays.Count - 1; i >= 0; i--)
        {
            var (born, life, frame, group, deep) = plays[i];
            float t = clock - born;
            if (t < 0) continue;
            if (t >= life) { plays.RemoveAt(i); continue; }
            Group = group; // what a frame throws stays with its cast
            Deep = deep;
            frame(t, t / life, dt);
        }
        Group = 0;
        Deep = false;
        for (int i = 0; i < count; i++)
        {
            ref var p = ref parts[i];
            p.Age += dt;
            if (p.Age >= p.Life) { parts[i--] = parts[--count]; continue; }
            if (p.Age < 0) continue;
            p.Vel.Y -= p.Gravity * dt;
            if (p.Drag > 0) p.Vel *= MathF.Max(0, 1 - p.Drag * dt);
            p.Pos += p.Vel * dt;
            if (p.Swirl != 0)
            {
                float s = MathF.Sin(p.Swirl * dt), c = MathF.Cos(p.Swirl * dt);
                var d = new Vector2(p.Pos.X, p.Pos.Z) - p.Pivot;
                p.Pos.X = p.Pivot.X + d.X * c - d.Y * s;
                p.Pos.Z = p.Pivot.Y + d.X * s + d.Y * c;
                p.Vel = new Vector3(p.Vel.X * c - p.Vel.Z * s, p.Vel.Y, p.Vel.X * s + p.Vel.Z * c);
            }
            p.Rot += p.Spin * dt;
            if (p.Gravity > 0) // what falls stays on the ground it lands on
            {
                float g = Ground(new Vector2(p.Pos.X, p.Pos.Z));
                if (p.Pos.Y < g + 0.05f) { p.Pos.Y = g + 0.05f; p.Vel *= 0.3f; p.Vel.Y = MathF.Abs(p.Vel.Y); p.Spin *= 0.3f; }
            }
        }
    }

    public void Add(in FxPart p)
    {
        if (count >= MaxParts) return;
        parts[count] = p;
        parts[count].Deep = Deep;
        parts[count++].Group = Group;
    }

    /// How many to throw for `perSecond` over this step (fractions kept by chance).
    public int Rate(float perSecond, float dt)
    {
        float want = perSecond * dt * Density;
        return (int)want + (Rng.NextSingle() < want % 1 ? 1 : 0);
    }

    public int Many(int count) => Math.Max(1, (int)(count * Density));
    public float R() => Rng.NextSingle();
    public float R(float a, float b) => a + Rng.NextSingle() * (b - a);
    public Vector2 Disc(float radius)
    {
        float a = R() * MathF.Tau, d = MathF.Sqrt(R()) * radius;
        return new Vector2(MathF.Cos(a), MathF.Sin(a)) * d;
    }
    public Vector3 At(Vector2 p, float height = 0) => new(p.X, Ground(p) + height, p.Y);

    // ---------- shapes drawn for this frame only ----------

    void Put(FxKind kind, FxShape shape, Vector3 a, Vector3 b, float size, float rot, float age, Color col, float bright, float seed) =>
        prims.Add(new Prim { Kind = kind, Shape = shape, A = a, B = b, Size = size, Rot = rot, Age = age, Col = col, Bright = bright, Seed = seed, Deep = Deep });

    public void Sprite(FxKind kind, Vector3 at, float size, Color col, float bright = 1, float age = 0, float rot = 0, float seed = 0.5f) =>
        Put(kind, FxShape.Face, at, at, size, rot, age, col, bright, seed);

    /// A shape flat on the ground, `radius` across from the middle.
    public void Decal(FxKind kind, Vector2 at, float radius, Color col, float bright = 1, float age = 0.5f, float rot = 0, float seed = 0.5f, float lift = 0.12f) =>
        Put(kind, FxShape.Ground, new Vector3(at.X, lift, at.Y), default, radius, rot, age, col, bright, seed);

    /// A strip from a to b, `width` half-wide, turned toward the camera. u runs from a (-1) to b (+1).
    public void Strip(FxKind kind, Vector3 a, Vector3 b, float width, Color col, float bright = 1, float age = 0, float seed = 0.5f) =>
        Put(kind, FxShape.Streak, a, b, width, 0, age, col, bright, seed);

    /// A shaft standing on the ground.
    public void Shaft(Vector2 at, float height, float width, Color col, float bright = 1, float seed = 0.5f) =>
        Put(FxKind.Shaft, FxShape.Streak, At(at, height), At(at), width, 0, 0, col, bright, seed);

    public void Dome(Vector2 at, float radius, float rise, Color col, float alpha, float bright, float seed = 0.3f) =>
        domes.Add((at, radius, rise, col, alpha, bright, seed, Deep));

    /// A jagged bolt from a to b with forks, shaped by `seed` (change it and the bolt jumps).
    public void Bolt(Vector3 a, Vector3 b, float width, Color col, float bright, int seed, int forks = 3)
    {
        var rng = new Random(seed);
        Vector3 Shake(float s) => new(rng.NextSingle() * 2 * s - s, rng.NextSingle() * s - s * 0.5f, rng.NextSingle() * 2 * s - s);
        const int steps = 12;
        float len = Vector3.Distance(a, b);
        var prev = a;
        for (int i = 1; i <= steps; i++)
        {
            var next = i == steps ? b : Vector3.Lerp(a, b, i / (float)steps) + Shake(len * 0.045f);
            Strip(FxKind.Bolt, prev, next, width, col, bright);
            if (forks > 0 && i < steps - 1 && rng.NextSingle() < forks / (float)steps)
            {
                var end = next + Shake(len * 0.2f) - Vector3.Up * len * 0.12f * rng.NextSingle();
                var mid = Vector3.Lerp(next, end, 0.5f) + Shake(len * 0.05f);
                Strip(FxKind.Bolt, next, mid, width * 0.5f, col, bright * 0.7f);
                Strip(FxKind.Bolt, mid, end, width * 0.25f, col, bright * 0.5f);
            }
            prev = next;
        }
    }

    public void Light(Vector2 at, float height, Color col, float strength, float reach) => Lights.Add((at, height, col, strength, reach));

    public void Ripple(Vector3 at, float strength) { if (strength >= Shock.Strength * (1 - Shock.K)) Shock = (at, 0, strength); }

    // ---------- building and drawing ----------

    void Vert(Vector3 p, Color c, float u, float v, Vector4 data)
    {
        if (n == verts.Length) Array.Resize(ref verts, n * 2);
        verts[n++] = new FxVertex { Pos = p, Col = c, UV = new Vector2(u, v), Data = data };
    }

    void Quad(Vector3 bl, Vector3 br, Vector3 tr, Vector3 tl, Color c, Vector4 d)
    {
        Vert(bl, c, -1, -1, d); Vert(br, c, 1, -1, d); Vert(tr, c, 1, 1, d);
        Vert(bl, c, -1, -1, d); Vert(tr, c, 1, 1, d); Vert(tl, c, -1, 1, d);
    }

    void Build(in Prim p, Vector3 eye, Vector3 right, Vector3 up)
    {
        var data = new Vector4(p.Age, p.Seed, p.Bright, (float)p.Kind + (p.Deep ? DeepKind : 0));
        switch (p.Shape)
        {
            case FxShape.Face:
            {
                float s = MathF.Sin(p.Rot), c = MathF.Cos(p.Rot);
                var x = (right * c + up * s) * p.Size;
                var y = (up * c - right * s) * p.Size;
                Quad(p.A - x - y, p.A + x - y, p.A + x + y, p.A - x + y, p.Col, data);
                break;
            }
            case FxShape.Streak:
            {
                var along = p.B - p.A;
                var side = Vector3.Cross(along, eye - (p.A + p.B) * 0.5f);
                if (side.LengthSquared() < 1e-6f) return;
                side = Vector3.Normalize(side) * p.Size;
                if (p.Kind == FxKind.Shaft) // a shaft's u runs across, v up from the ground
                    Quad(p.B - side, p.B + side, p.A + side, p.A - side, p.Col, data);
                else
                    Quad(p.A - side, p.B - side, p.B + side, p.A + side, p.Col, data);
                break;
            }
            case FxShape.Ground:
            {
                var at = new Vector2(p.A.X, p.A.Z);
                float lift = p.A.Y, s = MathF.Sin(p.Rot), c = MathF.Cos(p.Rot);
                int cells = Math.Clamp((int)(p.Size * 0.9f), 1, 14); // fine enough to follow the ground under it
                float size = p.Size;
                Vector3 At(float u, float v) => this.At(at + new Vector2(u * c - v * s, u * s + v * c) * size, lift);
                for (int i = 0; i < cells; i++)
                    for (int j = 0; j < cells; j++)
                    {
                        float u0 = i * 2f / cells - 1, u1 = (i + 1) * 2f / cells - 1, v0 = j * 2f / cells - 1, v1 = (j + 1) * 2f / cells - 1;
                        var a = At(u0, v0); var b = At(u1, v0); var d = At(u1, v1); var e = At(u0, v1);
                        Vert(a, p.Col, u0, v0, data); Vert(b, p.Col, u1, v0, data); Vert(d, p.Col, u1, v1, data);
                        Vert(a, p.Col, u0, v0, data); Vert(d, p.Col, u1, v1, data); Vert(e, p.Col, u0, v1, data);
                    }
                break;
            }
        }
    }

    void BuildDome((Vector2 At, float Radius, float Rise, Color Col, float Alpha, float Bright, float Seed, bool Deep) d, Vector3 eye)
    {
        const int round = 36, high = 9;
        var centre = At(d.At);
        var col = d.Col * 1f; col.A = (byte)(Math.Clamp(d.Alpha, 0, 1) * 255);
        (Vector3 P, float Facing) Point(float a, float t)
        {
            float th = t * MathHelper.PiOver2;
            var nrm = new Vector3(MathF.Cos(a) * MathF.Cos(th), MathF.Sin(th), MathF.Sin(a) * MathF.Cos(th));
            var p = centre + new Vector3(nrm.X * d.Radius, nrm.Y * d.Radius * 0.65f * d.Rise, nrm.Z * d.Radius);
            return (p, 1 - MathF.Abs(Vector3.Dot(nrm, Vector3.Normalize(eye - p))));
        }
        void V(float a, float t, float u)
        {
            var (p, f) = Point(a, t);
            Vert(p, col, u, t * 2 - 1, new Vector4(f, d.Seed, d.Bright, (float)FxKind.Dome + (d.Deep ? DeepKind : 0)));
        }
        for (int i = 0; i < round; i++)
            for (int j = 0; j < high; j++)
            {
                float a0 = i * MathF.Tau / round, a1 = (i + 1) * MathF.Tau / round, t0 = j / (float)high, t1 = (j + 1) / (float)high;
                float u0 = i * 2f / round - 1, u1 = (i + 1) * 2f / round - 1;
                V(a0, t0, u0); V(a1, t0, u1); V(a1, t1, u1);
                V(a0, t0, u0); V(a1, t1, u1); V(a0, t1, u0);
            }
    }

    public void Draw(GraphicsDevice gd, Effect fx, Matrix view, Matrix proj, Vector3 eye, float time, float pixel)
    {
        n = 0;
        var right = new Vector3(view.M11, view.M21, view.M31);
        var up = new Vector3(view.M12, view.M22, view.M32);
        // Ground shapes first, then what stands on them.
        foreach (var p in prims) if (p.Shape == FxShape.Ground) Build(p, eye, right, up);
        for (int i = 0; i < count; i++)
        {
            ref var p = ref parts[i];
            if (p.Age < 0) continue;
            float k = p.Age / p.Life;
            var col = Color.Lerp(p.From, p.To, k) * 1f;
            col.A = (byte)(255 * Math.Clamp(MathF.Min(p.Age / MathF.Min(0.15f, p.Life * 0.25f), (1 - k) * 2.2f), 0, 1));
            float size = MathF.Max(0, p.Size + p.Grow * p.Age);
            Vector3 b = p.Pos;
            if (p.Shape == FxShape.Streak)
            {
                var vel = p.Vel;
                if (p.Swirl != 0) vel += new Vector3(-(p.Pos.Z - p.Pivot.Y), 0, p.Pos.X - p.Pivot.X) * p.Swirl;
                float speed = vel.Length();
                b = p.Pos - (speed > 0.01f ? vel / speed : Vector3.Up) * MathF.Max(size, speed * p.Stretch);
            }
            Build(new Prim { Kind = p.Kind, Shape = p.Shape, A = p.Shape == FxShape.Streak ? b : p.Pos, B = p.Pos, Size = size, Rot = p.Rot, Age = k, Col = col, Bright = p.Bright, Seed = p.Seed, Deep = p.Deep }, eye, right, up);
        }
        foreach (var p in prims) if (p.Shape != FxShape.Ground) Build(p, eye, right, up);
        foreach (var d in domes) BuildDome(d, eye);
        if (n == 0) return;
        gd.BlendState = BlendState.AlphaBlend;
        gd.DepthStencilState = DepthStencilState.DepthRead;
        gd.RasterizerState = RasterizerState.CullNone;
        fx.Parameters["ViewProj"].SetValue(view * proj);
        fx.Parameters["Time"].SetValue(time % 1000);
        fx.Parameters["Pixel"].SetValue(pixel);
        fx.CurrentTechnique.Passes[0].Apply();
        for (int at = 0; at < n; at += 30000)
            gd.DrawUserPrimitives(PrimitiveType.TriangleList, verts, at, Math.Min(30000, n - at) / 3, FxVertex.Declaration);
        gd.BlendState = BlendState.Opaque;
        gd.DepthStencilState = DepthStencilState.Default;
    }
}
