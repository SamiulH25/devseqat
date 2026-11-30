using Microsoft.Xna.Framework;

namespace Ironfield;

/// Flying & settled 3D battlefield debris (shields, weapons, helms knocked loose on kills) and expanding blood pools.
/// Purely visual (BattleScreen only — never touches sim state or replays).
partial class BattleScreen
{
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

    void ResetDebris() { debrisNext = debrisCount = poolNext = poolCount = 0; }

    /// Spawn 1-2 tumbling 3D gear pieces (weapon, shield, or helm) + an expanding ground blood pool when a unit falls.
    void SpawnKillDebris(Unit u, Vector2 from, bool heavy, bool isPlayerKill)
    {
        if (quality == Quality.Low || puppet3D == null) return;
        float distSq = Vector2.DistanceSquared(u.Pos, new Vector2(eye.X, eye.Z));
        if (!isPlayerKill && distSq > 55f * 55f) return;

        // Expanding blood pool under the fallen unit.
        bloodPools[poolNext] = new BloodPool
        {
            Pos = u.Pos + new Vector2(fx.NextSingle() - 0.5f, fx.NextSingle() - 0.5f) * 0.35f,
            Age = 0f,
            MaxSize = (heavy ? 1.15f : 0.85f) + fx.NextSingle() * 0.45f,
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

        // Always toss weapon or shield on a player kill; 45% chance on nearby AI kills.
        if (isPlayerKill || fx.NextSingle() < 0.45f)
        {
            if (lm.Shield.Length > 0 && (heavy || fx.NextSingle() < 0.55f))
                Toss(lm.Shield, 1.05f, 1.05f, 1.0f);
            if (lm.Weapon.Length > 0 && (isPlayerKill || lm.Shield.Length == 0))
                Toss(lm.Weapon, 1.15f, 1.15f, 1.0f);
            // Heavy overhead / lance / high-damage player kills can knock the enemy's helm flying!
            if (isPlayerKill && heavy && lm.Helm.Length > 0 && fx.NextSingle() < 0.5f)
                Toss(lm.Helm, 1.55f, 1.35f, 0.96f);
        }
    }

    void UpdateDebris(float dt)
    {
        if (dt <= 0) return;
        var t = battle.Terrain;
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
