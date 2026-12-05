using Microsoft.Xna.Framework;

namespace Ironfield;

/// Flying & settled 3D battlefield debris (shields, weapons, helms, severed limbs), expanding blood pools,
/// arterial stump sprays, and the pooled 60 Hz Verlet ragdolls for nearby deaths.
/// Purely visual (BattleScreen only — never touches sim state or replays).
partial class BattleScreen
{
    readonly RagdollPool ragdolls = new();
    readonly HashSet<int> fallenSeen = new(); // one death, one lot of blood and gear

    struct DebrisProp
    {
        public Vector3 Pos, Vel, Axis;
        public float Angle, Spin, Age, MaxAge, Scale;
        public MeshKit3D.Vert[]? Parts;
        public int PalIdx;
        public bool Settled;
    }

    readonly DebrisProp[] debris = new DebrisProp[96];
    int debrisNext, debrisCount;

    struct BloodPool
    {
        public Vector2 Pos;
        public float Age, MaxSize, Rot;
    }

    readonly BloodPool[] bloodPools = new BloodPool[128];
    int poolNext, poolCount;

    struct ArterySpray
    {
        public Vector2 Pos;
        public Vector3 Dir;
        public float Height, Age, MaxAge, Acc;
    }

    readonly ArterySpray[] arteries = new ArterySpray[24];
    int arteryNext, arteryCount;

    /// Where and when the men going over the side strike the water.
    readonly List<(Vector2 At, float When)> overboard = new();

    /// Within a stride of her side, where a falling man goes over the rail.
    static bool AtRail(Vessel v, Vector2 p) => !v.Contains(p + Vector2.Normalize(p - v.World(new(v.Local(p).X, 0)) + new Vector2(0.001f, 0)) * 1.3f);

    /// The splash of each man who went over.
    void Overboards(Sea sea)
    {
        for (int i = overboard.Count - 1; i >= 0; i--)
        {
            var (at, when) = overboard[i];
            if (battle.Time < when) continue;
            overboard.RemoveAt(i);
            float water = sea.Height(at, battle.Time);
            Splash(at, water + 0.2f, Vector2.Zero, 30, 6, FoamCol, 0.2f);
            Mist(at, water + 0.4f, 6, 0.7f);
            rings.Add((at, battle.Time, 4));
        }
    }

    void ResetDebris()
    {
        debrisNext = debrisCount = poolNext = poolCount = arteryNext = arteryCount = 0;
        ragdolls.Clear();
        fallenSeen.Clear();
        overboard.Clear();
    }

    /// Spawn a Verlet ragdoll (when nearby/player kill) or tumbling 3D gear/severed debris + expanding blood pool.
    void SpawnKillDebris(Unit u, Vector2 from, bool heavy, bool isPlayerKill)
    {
        if (quality == Quality.Low || puppet3D == null || !fallenSeen.Add(u.Index)) return;
        float distSq = Vector2.DistanceSquared(u.Pos, new Vector2(eye.X, eye.Z));
        // at sea a man who dies at the rail goes over it, and is seen to from any height
        Vector2 over = default;
        if (battle.AtSea && u.Vessel is { } hull && AtRail(hull, u.Pos))
            over = Vector2.Normalize(u.Pos - hull.World(new(hull.Local(u.Pos).X, 0)) + new Vector2(0.001f, 0));
        if (!isPlayerKill && over == default && distSq > 55f * 55f) return;

        bool decap = (u.DiedSever & Sever.Head) != 0;
        bool armOff = (u.DiedSever & (Sever.RightArm | Sever.LeftArm)) != 0;

        if (over != default)
        {
            from = u.Pos - over * 2; // flung outboard
            heavy = true;
            overboard.Add((u.Pos + over * 2.6f, battle.Time + 0.55f));
        }

        // Expanding blood pool under the fallen unit (larger on amputations).
        bloodPools[poolNext] = new BloodPool
        {
            Pos = u.Pos + new Vector2(fx.NextSingle() - 0.5f, fx.NextSingle() - 0.5f) * 0.35f,
            Age = 0f,
            MaxSize = (decap ? 1.45f : heavy || armOff ? 1.15f : 0.85f) + fx.NextSingle() * 0.45f,
            Rot = fx.NextSingle() * MathHelper.TwoPi,
        };
        poolNext = (poolNext + 1) % bloodPools.Length;
        poolCount = Math.Min(bloodPools.Length, poolCount + 1);

        if (u.Type.Look.Beast || u.Type.Wild) return;
        var look = Variety.Of(u);
        var lm = puppet3D.LookMeshesOf(look);
        int palIdx = Math.Clamp(battle.Options.Palette[u.Team], 0, Style.Sides.Length - 1);
        float ground = battle.Terrain.Height(u.Pos);
        var away2 = u.Pos - from;
        if (away2.LengthSquared() < 1e-4f) away2 = new Vector2(MathF.Cos(u.Facing), MathF.Sin(u.Facing));
        else away2 = Vector2.Normalize(away2);

        void Toss(MeshKit3D.Vert[] parts, float yOff, float speedMul, float scale)
        {
            if (parts.Length == 0) return;
            float spread = (fx.NextSingle() - 0.5f) * 1.1f;
            float cs = MathF.Cos(spread), sn = MathF.Sin(spread);
            var dir2 = new Vector2(away2.X * cs - away2.Y * sn, away2.X * sn + away2.Y * cs);
            float spd = (heavy ? 4.4f : 2.8f) * speedMul * (0.75f + fx.NextSingle() * 0.55f);
            var ax = Vector3.Normalize(new Vector3(fx.NextSingle() - 0.5f, fx.NextSingle() - 0.5f, fx.NextSingle() - 0.5f + 0.01f));
            debris[debrisNext] = new DebrisProp
            {
                Pos = new Vector3(u.Pos.X, ground + yOff * u.Type.Size, u.Pos.Y),
                Vel = new Vector3(dir2.X * spd, (heavy ? 3.8f : 2.5f) + fx.NextSingle() * 1.6f, dir2.Y * spd),
                Axis = ax,
                Angle = fx.NextSingle() * MathHelper.TwoPi,
                Spin = (heavy ? 11f : 7f) * (fx.NextSingle() < 0.5f ? -1f : 1f) * (0.7f + fx.NextSingle() * 0.6f),
                Age = 0f,
                MaxAge = 45f,
                Scale = scale * u.Type.Size,
                Parts = parts,
                PalIdx = palIdx,
                Settled = false,
            };
            debrisNext = (debrisNext + 1) % debris.Length;
            debrisCount = Math.Min(debris.Length, debrisCount + 1);
        }

        // Nearby humanoid deaths & player kills get a live 16-joint Verlet ragdoll (with constraint-skipping severing!).
        bool useRagdoll = !u.Type.Huge && u.Type.Look.Body != "bones" && (isPlayerKill || over != default || distSq <= 28f * 28f);
        if (useRagdoll)
        {
            float size = (u.Type.Class == UnitClass.Captain ? 1.12f : 1f) * u.Type.Size * puppet3D.Scale * Variety.Stature(u) * (look.Woman ? 0.955f : 1f);
            ragdolls.Spawn(u, battle.Terrain, from, size, MathF.Max(0.65f, lm.BladeReach), lm.Weapon.Length > 0, u.HasShield && lm.Shield.Length > 0, heavy);
            // If only the helm was knocked loose (not decapitated), toss the helm as debris.
            if (!decap && (u.DiedSever & Sever.HelmLost) != 0 && lm.Helm.Length > 0)
                Toss(lm.Helm, 1.55f, 1.35f, 0.96f);
            return;
        }

        // Fallback for further deaths (DrawFallen3D): toss severed parts, knocked-off helms, and weapon/shield debris.
        if (decap)
        {
            Toss(lm.Head, 1.55f, 1.35f, 0.90f);
            if (lm.Helm.Length > 0) Toss(lm.Helm, 1.55f, 1.35f, 0.96f);
            arteries[arteryNext] = new ArterySpray { Pos = u.Pos, Dir = new Vector3(away2.X * 0.5f, 1f, away2.Y * 0.5f), Height = 0.65f, Age = 0f, MaxAge = 1.9f, Acc = 0f };
            arteryNext = (arteryNext + 1) % arteries.Length;
            arteryCount = Math.Min(arteries.Length, arteryCount + 1);
        }
        else if (armOff)
        {
            Toss(lm.UArm, 1.20f, 1.15f, 0.85f);
            Toss(lm.FArm, 1.10f, 1.25f, 0.85f);
            arteries[arteryNext] = new ArterySpray { Pos = u.Pos, Dir = new Vector3(away2.X, 0.7f, away2.Y), Height = 0.55f, Age = 0f, MaxAge = 1.5f, Acc = 0f };
            arteryNext = (arteryNext + 1) % arteries.Length;
            arteryCount = Math.Min(arteries.Length, arteryCount + 1);
        }
        else if ((u.DiedSever & Sever.HelmLost) != 0 && lm.Helm.Length > 0)
            Toss(lm.Helm, 1.55f, 1.35f, 0.96f);

        if (isPlayerKill || fx.NextSingle() < 0.45f)
        {
            if (lm.Shield.Length > 0 && (heavy || fx.NextSingle() < 0.55f))
                Toss(lm.Shield, 1.05f, 1.05f, 1.0f);
            if (lm.Weapon.Length > 0 && (isPlayerKill || lm.Shield.Length == 0))
                Toss(lm.Weapon, 1.15f, 1.15f, 1.0f);
        }
    }

    void UpdateDebris(float dt)
    {
        if (dt <= 0) return;
        var t = battle.Terrain;

        // Step pooled 60 Hz Verlet ragdolls, emitting arterial blood jets from severed stumps and chest landing splats.
        ragdolls.Update(dt, t,
            onArterySpray: (pos, dir) =>
            {
                float g = t.Height(new Vector2(pos.X, pos.Z));
                SprayCone(new Vector2(pos.X, pos.Z), MathF.Max(0.08f, pos.Y - g), dir, 2, new Color(156, 14, 14), 3.3f, 0.48f, 0.52f, 0.16f, heavy: true);
            },
            onBodyLand: (pos2, sz) =>
            {
                AddMark(pos2, sz, new Color(255, 255, 255), true);
                Spray(pos2, 0.12f, 4, new Color(165, 148, 118), 1.6f, 0.65f, 0.30f, false, 0.55f);
            });

        // Step fallback arterial sprays for non-ragdoll severed corpses.
        for (int i = 0; i < arteryCount; i++)
        {
            ref var a = ref arteries[i];
            if (a.MaxAge <= 0f) continue;
            a.Age += dt;
            if (a.Age >= a.MaxAge) { a.MaxAge = 0f; continue; }
            a.Acc += dt;
            if (a.Acc >= 0.055f)
            {
                a.Acc -= 0.055f;
                SprayCone(a.Pos, a.Height, a.Dir, 2, new Color(156, 14, 14), 2.8f, 0.5f, 0.45f, 0.15f, heavy: true);
            }
        }

        for (int i = 0; i < debrisCount; i++)
        {
            ref var d = ref debris[i];
            if (d.Parts == null) continue;
            d.Age += dt;
            if (d.Age >= d.MaxAge) { d.Parts = null; continue; }
            if (d.Settled) continue;

            d.Vel.Y -= 14.5f * dt;
            d.Pos += d.Vel * dt;
            d.Angle += d.Spin * dt;

            float g = t.Height(new Vector2(d.Pos.X, d.Pos.Z)) + 0.06f;
            if (d.Pos.Y <= g)
            {
                d.Pos.Y = g;
                if (MathF.Abs(d.Vel.Y) > 1.1f)
                {
                    d.Vel.Y = -d.Vel.Y * 0.36f;
                    d.Vel.X *= 0.58f;
                    d.Vel.Z *= 0.58f;
                    d.Spin *= 0.55f;
                }
                else
                {
                    d.Vel = Vector3.Zero;
                    d.Spin = 0;
                    d.Settled = true;
                }
            }
        }

        // Advance expanding blood pools and stamp them into the ground mark ring once settled.
        for (int i = 0; i < poolCount; i++)
        {
            ref var bp = ref bloodPools[i];
            if (bp.MaxSize <= 0) continue;
            float prev = bp.Age;
            bp.Age += dt;
            if (prev < 0.25f && bp.Age >= 0.25f)
                AddMark(bp.Pos, bp.MaxSize * 0.55f, new Color(255, 255, 255), true);
            else if (prev < 1.1f && bp.Age >= 1.1f)
            {
                AddMark(bp.Pos, bp.MaxSize, new Color(255, 255, 255), true);
                bp.MaxSize = 0;
            }
        }
    }

    void DrawDebris3D()
    {
        if (puppet3D == null || debrisCount == 0) return;
        for (int i = 0; i < debrisCount; i++)
        {
            ref var d = ref debris[i];
            if (d.Parts == null) continue;
            float sink = d.Age > d.MaxAge - 3f ? (d.Age - (d.MaxAge - 3f)) / 3f * 0.25f : 0f;
            var pos = new Vector3(d.Pos.X, d.Pos.Y - sink, d.Pos.Z);
            if (Vector3.DistanceSquared(pos, eye) > 130f * 130f) continue;
            puppet3D.DrawProp(d.Parts, pos, d.Axis, d.Angle, d.Scale, d.PalIdx);
        }
    }
}
