using Microsoft.Xna.Framework;

namespace Ironfield;

/// BattleScreen: what Valour looks like (docs/pre-demo/SUPERNATURAL.md), all of it on the spell effects engine (Vfx.cs):
/// the bearer's standing fire by tier, the lit blade and the crescent of each swing, the deeds, and the moments.
/// The captain and an enemy champion share it; only the colour differs, each leader's own hidden one. Drawing only.
partial class BattleScreen
{
    sealed class Bearer { public bool Lit, Holds; public UnitAction Was; public Vector2 Step; public float Pulse, Spark, Defy; public bool Left; }
    Bearer mineFx = new(), foeFx = new();
    float valourClock;

    Color FoeValour => Valours[foeHue];
    static Color Pale(Color c, float k = 0.25f) => Color.Lerp(c, Color.White, k);
    Vector3 Along(Vector2 from, Vector2 dir, float ahead, float height) => vfx.At(from, height) + new Vector3(dir.X, 0, dir.Y) * ahead;

    void ResetValourFx()
    {
        mineFx = new(); foeFx = new(); valourClock = 0;
        int Pick(int hue) => (hue < 0 ? fx.Next(Valours.Length) : hue) % Valours.Length;
        mineHue = Pick(battle.Options.Hue);
        foeHue = Pick(battle.Options.FoeHue);
    }

    void ValourFx(float dt)
    {
        valourClock += dt;
        vfx.Deep = true;
        var p = battle.Player;
        var e = battle.EnemyCaptain;
        if (battle.AuraTier > 0 && p.Active) Burns(p, mineFx, battle.AuraTier, !battle.Spent, battle.AuraBlade, AuraColour, dt);
        if (battle.FoeTier > 0 && e.Active)
            Burns(e, foeFx, battle.FoeTier, battle.FoeAura >= Battle.AuraLow, battle.FoeTier >= 2 && battle.FoeAura >= Battle.AuraLow && e.EnemyDist < 4, FoeValour, dt);
        KnightsBurn(dt);
        vfx.Deep = false;
    }

    static readonly Color Oriflamme = new(255, 150, 30);

    /// Knights of Valour (BattleValourKnights.cs), in the oriflamme's own flame-gold, smaller than a leader's fire for
    /// there may be a whole company of them. It grows with the rank: I a faint ring underfoot and a few motes; II a bright
    /// ring, a glow on the man, low flames and a lit weapon; III a tall fire, two rings and a shaft of light seen across the field.
    void KnightsBurn(float dt)
    {
        foreach (var u in battle.Units)
        {
            if (!u.Active || !Battle.KnightLit(u) || u.IsPlayer) continue;
            int rank = u.ValourRank;
            float lift = u.Mounted ? 1.1f : 0, breath = 0.85f + 0.15f * MathF.Sin(valourClock * 3.1f + u.Index);
            vfx.Decal(FxKind.Glow, u.Pos, 1.1f + 0.35f * rank, Oriflamme * ((0.1f + 0.17f * rank) * breath), 1.3f, 0);
            vfx.Decal(FxKind.Rune, u.Pos, 0.95f + 0.1f * rank, Oriflamme * (0.38f * rank), 1.4f, 1, valourClock * 0.5f + u.Index, 0.2f);
            // The light on the man himself, which reads in broad day where the ground ring does not.
            if (rank >= 2 && !(u.IsPlayer && IsFirstPerson))
                vfx.Sprite(FxKind.Glow, vfx.At(u.Pos, 1.25f + lift), rank >= 3 ? 1.8f : 1.2f, Oriflamme * ((rank >= 3 ? 0.6f : 0.35f) * breath), rank >= 3 ? 2f : 1.6f);
            if (rank >= 3)
            {
                vfx.Decal(FxKind.Rune, u.Pos, 2.1f, Oriflamme * 0.8f, 1.2f, 1, -valourClock * 0.3f + u.Index, 0.7f);
                vfx.Shaft(u.Pos, 7.5f, 0.45f * breath, Oriflamme * 0.55f, 1.3f, u.Index * 0.13f % 1);
                if (u.Index % 3 == 0) vfx.Light(u.Pos, 1.6f + lift, Oriflamme, 0.7f * breath, 5.5f);
            }
            if (quality == Quality.Low) continue;
            for (int i = vfx.Rate(rank == 1 ? 0 : rank == 2 ? 11 : 30, dt); i > 0; i--)
                vfx.Add(new FxPart
                {
                    Kind = FxKind.Flame, Pos = vfx.At(u.Pos + vfx.Disc(rank >= 3 ? 0.65f : 0.45f), vfx.R(0.2f, 1.4f) + lift), Vel = new Vector3(0, vfx.R(0.9f, 2f) * (rank >= 3 ? 1.25f : 0.8f), 0),
                    Life = vfx.R(0.35f, 0.7f), Size = vfx.R(0.2f, 0.4f) * (rank >= 3 ? 1.3f : 0.75f), Grow = -0.25f, From = Oriflamme, To = Oriflamme, Bright = 1.3f, Seed = vfx.R(),
                });
            for (int i = vfx.Rate(rank == 1 ? 5 : rank == 2 ? 8 : 14, dt); i > 0; i--)
                vfx.Add(new FxPart
                {
                    Kind = FxKind.Mote, Pos = vfx.At(u.Pos + vfx.Disc(0.9f), vfx.R(0.2f, 1.6f) + lift), Vel = new Vector3(0, vfx.R(0.5f, 1.6f), 0),
                    Life = vfx.R(0.8f, 1.5f), Size = vfx.R(0.05f, 0.09f), From = Pale(Oriflamme), To = Oriflamme, Bright = 2.6f, Seed = vfx.R(), Pivot = u.Pos, Swirl = 2f,
                });
            if (rank >= 2 && u.EnemyDist < 5 && u.Action != UnitAction.Active)
            {
                var root = Along(u.Pos, u.Dir, 0.35f, 1.25f + lift);
                var tip = Along(u.Pos, u.Dir, u.Type.Reach + 0.35f, 1.05f + lift);
                vfx.Strip(FxKind.Bolt, root, tip, 0.05f * rank, Oriflamme * (0.7f * breath), 1.15f);
                vfx.Strip(FxKind.Bolt, root, tip, 0.018f * rank, Pale(Oriflamme, 0.35f), 2.2f * breath);
            }
        }
    }

    /// One bearer, this frame.
    void Burns(Unit u, Bearer b, int tier, bool holds, bool lit, Color col, float dt)
    {
        float t = valourClock, lift = u.Mounted ? 1.1f : 0;
        bool inEyes = u.IsPlayer && IsFirstPerson; // nothing wraps the eye itself
        if (b.Holds && !holds) Guttering(u.Pos, col);
        b.Holds = holds;
        if (lit && !b.Lit) Ignite(u.Pos, col, tier);
        b.Lit = lit;
        if (u.Action == UnitAction.Active && b.Was != UnitAction.Active && lit) Crescent(u, col, tier);
        b.Was = u.Action;
        if (!holds) return;

        float breath = 0.85f + 0.15f * MathF.Sin(t * 3.1f);
        float power = (0.45f + 0.11f * tier) * (lit ? 1.35f : 1);
        vfx.Decal(FxKind.Glow, u.Pos, 1.3f + tier * 0.18f, col * (0.45f * power * breath), 1.2f, 0);
        if (tier >= 2) vfx.Decal(FxKind.Rune, u.Pos, 1.1f + tier * 0.12f, col * (0.9f * power), 1.3f, 1, t * 0.5f, 0.2f);
        if (tier >= 3) vfx.Decal(FxKind.Rune, u.Pos, 1.9f + tier * 0.1f, col * (0.55f * power), 1.1f, 1, -t * 0.3f, 0.7f);
        vfx.Light(u.Pos, 1.6f + lift, col, 0.5f * power * breath, 3.5f + tier);

        // Fire that climbs the body, and motes wound round it.
        if (!inEyes)
        {
            for (int i = vfx.Rate(8 + tier * 6 + (lit ? 18 : 0), dt); i > 0; i--)
                vfx.Add(new FxPart
                {
                    Kind = FxKind.Flame, Pos = vfx.At(u.Pos + vfx.Disc(0.42f), vfx.R(0.2f, 1.2f) + lift), Vel = new Vector3(0, vfx.R(0.9f, 2.2f), 0),
                    Life = vfx.R(0.35f, 0.7f), Size = vfx.R(0.26f, 0.5f), Grow = -0.25f, From = col, To = col, Bright = 1.25f, Seed = vfx.R(),
                });
            for (int i = vfx.Rate(8 + tier * 6, dt); i > 0; i--)
                vfx.Add(new FxPart
                {
                    Kind = FxKind.Mote, Pos = vfx.At(u.Pos + vfx.Disc(0.9f), vfx.R(0.1f, 1.4f) + lift), Vel = new Vector3(0, vfx.R(0.5f, 1.8f), 0),
                    Life = vfx.R(0.8f, 1.6f), Size = vfx.R(0.04f, 0.09f), From = Pale(col), To = col, Bright = 2.6f, Seed = vfx.R(), Pivot = u.Pos, Swirl = 2.4f,
                });
        }

        // Footfalls of light.
        if (tier >= 2 && Vector2.Distance(u.Pos, b.Step) > (u.Mounted ? 1.7f : 0.85f))
        {
            var d = u.Pos - b.Step;
            if (d.LengthSquared() > 0) d.Normalize();
            b.Step = u.Pos;
            b.Left = !b.Left;
            var foot = u.Pos + new Vector2(-d.Y, d.X) * (b.Left ? 0.16f : -0.16f);
            vfx.Play(1.6f, (_, k, _) => vfx.Decal(FxKind.Glow, foot, 0.28f, col * (1 - k), 2.2f, 0));
        }

        // A Master's presence: its edge on the ground, and a beat that runs out to it.
        if (tier >= 4)
        {
            float reach = tier >= 5 ? Battle.LightRadius : Battle.PresenceRadius;
            vfx.Decal(FxKind.Ring, u.Pos, reach, col * 0.22f, 1.2f, 0.5f, 0, 0.5f, 0.2f);
            if ((b.Pulse -= dt) <= 0)
            {
                b.Pulse = 2;
                var at = u.Pos;
                vfx.Play(1.3f, (_, k, _) => vfx.Decal(FxKind.Ring, at, 1 + (reach - 1) * Ease.Out(k), col * ((1 - k) * 0.8f), 2.2f, k, 0, 0.3f, 0.25f));
                for (int i = 0; i < 16; i++) { float a = i * MathF.Tau / 16; Stamp(at + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 3.2f, 40); } // the grass pressed flat (S4)
                AddAwe(at, 8, 1.1f, 1 - u.Team);
            }
        }
        // Transcendent: a pillar that is seen across the field.
        if (tier >= 5)
        {
            if (!inEyes)
            {
                vfx.Shaft(u.Pos, 30, 0.7f * breath, col * 0.5f, 1.1f, 0.3f);
                vfx.Shaft(u.Pos, 20, 0.25f, col * 0.7f, 1.4f, 0.8f);
            }
            for (int i = 0; i < 6; i++)
            {
                float a = i * MathF.Tau / 6 + t * 0.8f;
                vfx.Shaft(u.Pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 1.5f, 3.5f + MathF.Sin(t * 3 + i), 0.12f, col * 0.7f, 1.2f, i / 6f);
            }
        }

        if (lit && !inEyes) LitBlade(u, b, tier, col, lift, dt);
        // Breakthrough: the rush leaves its own wake.
        if (lit && tier >= 3 && u.Vel.Length() > (u.Mounted ? u.Horse!.Gallop : u.Type.Speed) * Battle.BreakThroughSpeed)
        {
            var back = -Vector2.Normalize(u.Vel);
            for (int i = vfx.Rate(60, dt); i > 0; i--)
            {
                var from = vfx.At(u.Pos + vfx.Disc(0.5f), vfx.R(0.3f, 1.8f) + lift);
                vfx.Add(new FxPart { Kind = FxKind.Spark, Shape = FxShape.Streak, Pos = from, Vel = new Vector3(back.X, 0, back.Y) * vfx.R(5, 11), Drag = 3, Life = vfx.R(0.2f, 0.45f), Size = 0.07f, Stretch = 0.16f, From = Pale(col), To = col, Bright = 2.4f });
            }
        }
    }

    /// The edge alight: a white core in a sleeve of colour, tongues off it and sparks.
    void LitBlade(Unit u, Bearer b, int tier, Color col, float lift, float dt)
    {
        if (u.Action == UnitAction.Active) return; // the crescent is the blade while it swings
        var root = Along(u.Pos, u.Dir, 0.35f, 1.25f + lift);
        var tip = Along(u.Pos, u.Dir, u.Type.Reach + 0.35f, 1.05f + lift);
        float flick = 0.85f + 0.15f * MathF.Sin(valourClock * 23) * MathF.Sin(valourClock * 7);
        vfx.Strip(FxKind.Bolt, root, tip, 0.2f + 0.02f * tier, col * (0.8f * flick), 1.15f);
        vfx.Strip(FxKind.Bolt, root, tip, 0.07f, Pale(col, 0.35f), 2.6f * flick);
        vfx.Sprite(FxKind.Glow, tip, 0.35f * flick, Pale(col), 2.4f);
        for (int i = vfx.Rate(18 + 6 * tier, dt); i > 0; i--)
            vfx.Add(new FxPart { Kind = FxKind.Flame, Pos = Vector3.Lerp(root, tip, vfx.R()), Vel = new Vector3(0, vfx.R(0.3f, 1.1f), 0), Life = vfx.R(0.18f, 0.4f), Size = vfx.R(0.07f, 0.15f), Grow = -0.1f, From = col, To = col, Bright = 2.2f, Seed = vfx.R() });
        if (tier >= 3 && (b.Spark -= dt) <= 0)
        {
            b.Spark = vfx.R(0.15f, 0.5f);
            int seed = (int)(vfx.R() * 100000);
            vfx.Play(0.09f, (_, _, _) => vfx.Bolt(root, tip, 0.03f, Pale(col), 3f, seed, 2));
        }
    }

    /// A swing of the lit blade: the arc it cuts hangs in the air, longer at a high tier.
    void Crescent(Unit u, Color col, int tier)
    {
        var at = u.Pos;
        float face = MathF.Atan2(u.Dir.Y, u.Dir.X), reach = u.Type.Reach + 0.55f, lift = u.Mounted ? 1.1f : 0;
        var swing = u.Swing;
        float sweep = MathF.Max(0.1f, u.ActiveDuration), life = sweep + 0.22f + 0.07f * tier;
        Vector3 Point(float s, float r)
        {
            // s: 0 at the start of the stroke, 1 at its end.
            if (swing == AttackDir.Overhead)
            {
                float up = MathHelper.Lerp(1.9f, -0.5f, s);
                return Along(at, new Vector2(MathF.Cos(face), MathF.Sin(face)), MathF.Cos(up) * r, 1.4f + lift + MathF.Sin(up) * r);
            }
            if (swing == AttackDir.Thrust) return Along(at, new Vector2(MathF.Cos(face), MathF.Sin(face)), 0.3f + (r + 1.2f) * s, 1.2f + lift);
            float a = face + (swing == AttackDir.Left ? -1 : 1) * MathHelper.Lerp(1.7f, -1.3f, s);
            return Along(at, new Vector2(MathF.Cos(a), MathF.Sin(a)), r, MathHelper.Lerp(2.3f, 0.45f, s) + lift); // a falling diagonal reads as a crescent
        }
        vfx.Play(life, (t, k, _) =>
        {
            float head = Ease.Out(MathF.Min(1, t / sweep)), fade = 1 - MathF.Max(0, (t - sweep) / (life - sweep));
            const int n = 18;
            for (int i = 0; i < n; i++)
            {
                float s0 = head * i / n, s1 = head * (i + 1) / n, thick = MathF.Sin((i + 0.5f) / n * 2.6f) * fade;
                float swell = 1 + 0.12f * k;
                vfx.Strip(FxKind.Bolt, Point(s0, reach * swell), Point(s1, reach * swell), 0.75f * thick, col * (0.9f * fade), 1.2f);
                vfx.Strip(FxKind.Bolt, Point(s0, reach * swell * 1.04f), Point(s1, reach * swell * 1.04f), 0.17f * thick, Pale(col, 0.35f) * fade, 2.8f);
                if (swing != AttackDir.Thrust) // the wash behind the edge: spokes fill the arc into a sheet of light, brightest at the head
                    for (int w = 0; w < 2; w++)
                    {
                        float sw = MathHelper.Lerp(s0, s1, w / 2f), near = (i + w / 2f) / n;
                        vfx.Strip(FxKind.Bolt, Point(sw, reach * (1 - 0.6f * near)), Point(sw, reach), 0.13f, col * (fade * near * 0.7f), 1.1f);
                    }
            }
            if (t < sweep) vfx.Sprite(FxKind.Glow, Point(head, reach), 0.55f, Pale(col), 3f);
        });
        for (int i = vfx.Many(14 + 3 * tier); i > 0; i--)
        {
            float s = vfx.R();
            var q = Point(s, reach);
            vfx.Add(new FxPart { Kind = FxKind.Spark, Shape = FxShape.Streak, Pos = q, Vel = (q - Point(s, reach * 0.4f)) * vfx.R(1.5f, 4), Gravity = 6, Drag = 2, Life = vfx.R(0.2f, 0.55f), Size = 0.05f, Stretch = 0.08f, From = Pale(col), To = col, Bright = 2.6f });
        }
    }

    /// Sparks flung out of a point.
    void Burst(Vector2 at, float height, Color col, int n, float speed, float up = 0.6f)
    {
        for (int i = vfx.Many(n); i > 0; i--)
        {
            var d = new Vector3(vfx.R(-1, 1), vfx.R(-0.2f, up * 2), vfx.R(-1, 1));
            d.Normalize();
            vfx.Add(new FxPart { Kind = FxKind.Spark, Shape = FxShape.Streak, Pos = vfx.At(at, height), Vel = d * speed * vfx.R(0.35f, 1), Gravity = 7, Drag = 1.8f, Life = vfx.R(0.25f, 0.8f), Size = 0.06f, Stretch = 0.07f, From = Pale(col), To = col, Bright = 2.8f });
        }
    }

    /// The blade takes light.
    void Ignite(Vector2 at, Color col, int tier)
    {
        vfx.Play(0.7f, (_, k, _) =>
        {
            float f = 1 - k;
            vfx.Shaft(at, 3 + 5 * Ease.Out(k), 0.9f * f, col * f, 2.4f, 0.4f);
            vfx.Sprite(FxKind.Glow, vfx.At(at, 1.3f), 1.2f + k, Pale(col) * (f * f), 2.2f);
            vfx.Light(at, 2, col, 2 * f, 10);
        });
        Blow(at, 1.8f + tier * 0.3f, col, Dust, 0.4f);
        Burst(at, 1.2f, col, 28, 7, 1);
    }

    /// Spent: the light gutters and falls from him.
    void Guttering(Vector2 at, Color col)
    {
        for (int i = vfx.Many(30); i > 0; i--)
            vfx.Add(new FxPart { Kind = FxKind.Shard, Pos = vfx.At(at + vfx.Disc(0.5f), vfx.R(0.5f, 1.9f)), Vel = new Vector3(vfx.R(-1, 1), vfx.R(0, 1.5f), vfx.R(-1, 1)), Gravity = 5, Life = vfx.R(0.8f, 1.6f), Size = vfx.R(0.04f, 0.09f), Spin = vfx.R(-8, 8), From = col, To = Color.Gray, Bright = 1.6f, Seed = vfx.R() });
        for (int i = vfx.Many(8); i > 0; i--) Puff(at + vfx.Disc(0.4f), vfx.R(0.5f, 1.6f), new Vector3(0, 0.6f, 0), new Color(90, 90, 100), 0.4f, 1.4f);
    }

    /// Cleave: the blow carries through them.
    void CleaveFx(Vector2 at, Vector2 from, Color col, float radius)
    {
        var d = at - from;
        float face = MathF.Atan2(d.Y, d.X);
        vfx.Play(0.45f, (_, k, _) =>
        {
            float r = radius * (0.5f + 1.2f * Ease.Out(k)), f = 1 - k;
            const int n = 14;
            Vector3 P(float s, float back = 0) { float a = face + (s - 0.5f) * 2.8f; return vfx.At(from + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (r + 1 - back), 0.4f + 1.4f * MathF.Sin(s * MathF.PI)); }
            for (int i = 0; i < n; i++)
            {
                float thick = MathF.Sin((i + 0.5f) / n * MathF.PI) * f;
                vfx.Strip(FxKind.Bolt, P(i / (float)n), P((i + 1f) / n), 1.0f * thick, col * f, 1.2f);
                vfx.Strip(FxKind.Bolt, P(i / (float)n), P((i + 1f) / n), 0.22f * thick, Pale(col) * f, 2.8f);
                vfx.Strip(FxKind.Bolt, P(i / (float)n, 0.5f), P((i + 1f) / n, 0.5f), 0.7f * thick, col * (0.55f * f), 1.1f);
            }
            vfx.Light(at, 1.5f, col, 1.6f * f, 8);
        });
        for (int i = 0; i < 7; i++) // blades of light thrown up where the force goes through
        {
            var q = at + vfx.Disc(radius);
            float tall = vfx.R(1.5f, 3.5f), seed = vfx.R();
            vfx.Play(0.5f, (_, k, _) => vfx.Shaft(q, tall * Ease.Out(MathF.Min(1, k * 3)), 0.22f * (1 - k), col * (1 - k), 1.4f, seed), seed * 0.1f);
        }
        vfx.Play(2.5f, (_, k, _) => vfx.Decal(FxKind.Crack, at, radius * 0.9f, col * (1 - k), 2f, 1, face, 0.4f));
        Burst(at, 1.1f, col, 22, 8);
        Debris(at, radius * 0.5f, 10, new Color(96, 78, 58), 4, 0.09f);
        for (int i = vfx.Many(7); i > 0; i--) Puff(at + vfx.Disc(radius * 0.6f), 0.4f, new Vector3(0, 0.8f, 0), Dust, 0.5f, 1.1f);
    }

    /// Roar: the shout is seen going out of him.
    void RoarFx(Vector2 at, Color col, float radius)
    {
        vfx.Play(0.9f, (_, k, _) =>
        {
            float f = 1 - k, r = radius * Ease.Out(k);
            vfx.Dome(at, 0.5f + r, 0.35f + 0.4f * f, col, 0.55f * f, 2f, 0.6f);
            for (int w = 0; w < 3; w++)
            {
                float u = k * 1.4f - w * 0.18f;
                if (u is > 0 and < 1) vfx.Decal(FxKind.Ring, at, radius * 1.3f * Ease.Out(u), col * (1 - u), 2.8f, u, 0, w * 0.3f, 0.25f);
            }
            for (int i = 0; i < 20; i++) // streaks of breath and force over the ground
            {
                float a = i * MathF.Tau / 20 + Hash(5, i, 1) * 0.3f;
                var dir = new Vector2(MathF.Cos(a), MathF.Sin(a));
                vfx.Strip(FxKind.Bolt, Along(at, dir, r * 0.5f + 0.6f, 1.3f), Along(at, dir, r * (1 + 0.3f * Hash(5, i, 2)) + 0.8f, 1.1f), 0.2f * f, col * f, 1.6f);
            }
            vfx.Light(at, 2.5f, col, 2 * f, radius + 6);
        });
        vfx.Ripple(vfx.At(at, 1.4f), 1.3f);
        Blow(at, radius, col, Dust, 0.9f);
    }

    /// Defy: a spell breaks against him.
    void DefyFx(Vector2 at, Color col, Bearer b)
    {
        if (valourClock < b.Defy) return;
        b.Defy = valourClock + 0.3f;
        vfx.Play(0.5f, (_, k, _) =>
        {
            float f = 1 - k;
            vfx.Dome(at, 1.35f + 0.25f * k, 1.6f, col, 0.75f * f, 2.2f, 0.9f);
            vfx.Decal(FxKind.Ring, at, 1.4f + k, col * f, 2.4f, k, 0, 0.2f);
            vfx.Light(at, 1.6f, col, 1.4f * f, 6);
        });
        Burst(at, 1.5f, col, 16, 6);
    }

    /// His Valour takes a blow meant for flesh.
    void SoakFx(Vector2 at, Color col)
    {
        vfx.Play(0.22f, (_, k, _) =>
        {
            vfx.Dome(at, 0.8f + 0.25f * k, 1.7f, col, 0.45f * (1 - k), 2f, 0.2f);
            vfx.Sprite(FxKind.Glow, vfx.At(at, 1.3f), 0.5f + k * 0.4f, Pale(col) * (1 - k), 2.6f);
        });
        Burst(at, 1.25f, col, 9, 4.5f);
    }

    /// The wall breaks in the field (MA7): the sky answers.
    void BreakthroughFx(Vector2 at, Color col, float radius)
    {
        vfx.Play(3.2f, (t, k, dt) =>
        {
            float f = Hold(t, 3.2f, 0.15f, 1.4f), out1 = Ease.Out(MathF.Min(1, t * 0.9f));
            vfx.Shaft(at, 40, 2.4f * f * (1 - 0.5f * k), col * (0.8f * f), 1.2f, 0.1f);
            vfx.Shaft(at, 32, 0.8f * f, Pale(col) * f, 1.8f, 0.7f);
            for (int i = 0; i < 8; i++)
            {
                float a = i * MathF.Tau / 8 + t * 1.3f, r = 1.2f + 2.8f * out1;
                vfx.Shaft(at + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r, 7 * f, 0.3f, col * f, 1.2f, i / 8f);
            }
            vfx.Decal(FxKind.Rune, at, 5 * out1, col * f, 2.4f, MathF.Min(1, t), t * 0.7f, 0.3f);
            vfx.Decal(FxKind.Crack, at, 5.5f * out1, col * f, 2f, MathF.Min(1, t * 2), 0, 0.8f);
            if (t < 1.2f && (int)(t * 12) % 2 == 0)
                for (int i = 0; i < 3; i++)
                {
                    var to = at + new Vector2(MathF.Cos(i * 2.1f + (int)(t * 12)), MathF.Sin(i * 2.1f + (int)(t * 12))) * 4.5f;
                    vfx.Bolt(vfx.At(at, 9), vfx.At(to, 0.2f), 0.09f, Pale(col), 3f, (int)(t * 12) * 7 + i);
                }
            Motes(at, 4, vfx.Rate(120 * f, dt), Pale(col), col, 4f, 0.13f);
            vfx.Light(at, 5, col, 3 * f, 22);
        });
        for (int w = 0; w < 3; w++)
        {
            float delay = w * 0.25f;
            vfx.Play(1.1f, (_, k, _) => vfx.Decal(FxKind.Ring, at, radius * Ease.Out(k), col * (1 - k), 3f, k, 0, delay, 0.3f), delay);
        }
        vfx.Ripple(vfx.At(at, 1.5f), 2f);
        Blow(at, 7, col, Dust, 1.4f);
        Burst(at, 1.5f, col, 80, 14, 1.4f);
        Debris(at, 3, 24, new Color(96, 78, 58), 8, 0.12f);
    }

    /// Champions meet: the ring the men give them burns in both colours.
    void ClashRingFx(float life)
    {
        var at = battle.ClashAt;
        vfx.Play(life, (t, _, _) =>
        {
            if (!battle.ClashOn) return;
            var d = battle.Player.Pos - at;
            float face = MathF.Atan2(d.Y, d.X), f = Hold(t, life);
            for (int i = 0; i < 28; i++)
            {
                float a = i * MathF.Tau / 28 + t * 0.25f;
                var col = MathF.Cos(a - face) > 0 ? AuraColour : FoeValour;
                vfx.Shaft(at + new Vector2(MathF.Cos(a), MathF.Sin(a)) * Battle.ClashRadius, 1.2f + 0.6f * MathF.Sin(t * 7 + i * 2.1f), 0.12f, col * f, 2.4f, i / 28f);
            }
            vfx.Decal(FxKind.Ring, at, Battle.ClashRadius, Pale(AuraColour) * (0.7f * f), 2f, 0.5f);
        });
    }

    void ClashSparkFx(Vector2 at)
    {
        int seed = (int)(vfx.R() * 100000);
        vfx.Play(0.18f, (_, k, _) =>
        {
            vfx.Sprite(FxKind.Glow, vfx.At(at, 1.35f), 0.9f * (1 - k) + 0.2f, Pale(AuraColour) * (1 - k), 3f);
            vfx.Bolt(vfx.At(at, 1.35f), vfx.At(at + new Vector2(0.9f, 0.6f), 0.3f), 0.04f, Pale(AuraColour), 3f, seed, 1);
            vfx.Bolt(vfx.At(at, 1.35f), vfx.At(at - new Vector2(0.8f, 0.7f), 0.4f), 0.04f, Pale(FoeValour), 3f, seed + 1, 1);
            vfx.Light(at, 1.5f, AuraColour, 1.5f * (1 - k), 6);
        });
        Burst(at, 1.35f, new Color(255, 225, 160), 20, 8);
    }

    /// An order's Valour leaves its own mark where a lit blade lands.
    void Motif(string order, Vector2 at, bool big)
    {
        var (from, to, rise, size) = order switch
        {
            "lily" => (new Color(250, 250, 255), new Color(210, 215, 245), -0.5f, 0.08f),
            "rose" => (new Color(255, 80, 100), new Color(150, 20, 45), -0.5f, 0.08f),
            "wolf" => (new Color(230, 245, 255), new Color(140, 200, 255), -0.2f, 0.07f),
            "falcon" => (new Color(255, 200, 120), new Color(150, 96, 52), -0.8f, 0.1f),
            "sky" => (new Color(220, 250, 255), new Color(120, 210, 255), 2f, 0.06f),
            "lantern" => (new Color(255, 240, 180), new Color(255, 190, 80), 1.4f, 0.07f),
            "ashen" => (new Color(255, 150, 60), new Color(90, 86, 80), 0.8f, 0.07f),
            "hollow" => (new Color(160, 80, 200), new Color(30, 8, 40), 1.6f, 0.13f),
            _ => (Color.Transparent, Color.Transparent, 0f, 0f),
        };
        if (size == 0) return;
        for (int i = vfx.Many(big ? 24 : 7); i > 0; i--)
            vfx.Add(new FxPart { Kind = FxKind.Mote, Pos = vfx.At(at + vfx.Disc(0.7f), vfx.R(0.8f, 2f)), Vel = new Vector3(vfx.R(-1, 1), rise * vfx.R(0.3f, 1.2f), vfx.R(-1, 1)), Drag = 0.8f, Life = vfx.R(1, 2.2f), Size = size * vfx.R(0.7f, 1.4f), Spin = vfx.R(-4, 4), From = from, To = to, Bright = 2f, Seed = vfx.R() });
        if (order == "wolf" && big) AddScar(at, 1.6f, ScarKind.Frost);
    }
}
