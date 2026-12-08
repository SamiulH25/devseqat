using Microsoft.Xna.Framework;

namespace Ironfield;

/// BattleScreen: what each of the eighteen spells looks like (docs/pre-demo/SUPERNATURAL.md), on the effects engine
/// (Vfx.cs). White magic is gold and clean light, wild magic is the element itself, black magic is violet, sick green and
/// shadow. Every spell gathers at its caster, lands, and lingers for as long as it holds. Drawing only.
partial class BattleScreen
{
    readonly Vfx vfx = new();

    static readonly Color Holy = new(255, 176, 40), HolyPale = new(255, 230, 140), HolyGreen = new(70, 232, 96),
        Black = new(150, 70, 220), BlackDeep = new(40, 14, 62), Sick = new(150, 210, 70), Grave = new(90, 240, 170),
        Blood = new(220, 20, 40), Storm = new(70, 130, 255), Ember = new(255, 110, 20), Earth = new(112, 88, 62),
        Dust = new(168, 146, 112), Soot = new(86, 74, 70), Ice = new(190, 226, 255), Wind = new(206, 232, 236), Mud = new(74, 54, 34);

    public static readonly string[] SpellIds =
    {
        "mend", "ward", "unweave", "rouse", "sunburst", "hallow", "fire", "lightning", "gale", "heave", "fog", "hail",
        "dread", "mire", "frenzy", "rot", "leech", "raise",
    };

    /// How long the gathering takes before a spell lands.
    public const float SpellGather = 1f;

    static Color SpellKind(string id) => id switch
    {
        "mend" or "ward" or "unweave" or "rouse" or "sunburst" or "hallow" => Holy,
        "fire" => Ember, "lightning" => Storm, "gale" => Wind, "heave" => Dust, "fog" => Wind, "hail" => Ice,
        "frenzy" or "leech" => Blood, "rot" => Sick, "raise" => Grave, _ => Black,
    };

    void ResetSpellFx()
    {
        vfx.Clear();
        vfx.Ground = p => battle.Terrain.Height(p);
        vfx.Density = Settings.Current.EffectsLevel(quality) switch { 0 => 0.25f, 1 => 0.55f, _ => 1 };
    }

    /// The engine's bent air, placed on screen for the post pass.
    Vector4 ShockOnScreen()
    {
        var (at, k, strength) = vfx.Shock;
        if (strength <= 0 || quality == Quality.Low) return Vector4.Zero;
        var vp = GraphicsDevice.Viewport;
        var p = vp.Project(at, proj, view, Matrix.Identity);
        if (p.Z is <= 0 or >= 1) return Vector4.Zero;
        float far = MathF.Max(8, Vector3.Distance(eye, at));
        return new Vector4(p.X / vp.Width, p.Y / vp.Height, k * 22 / far, strength * (1 - k) * MathF.Min(1, 30 / far));
    }

    /// Cast `id` from the caster at `from` onto `at`.
    static float Hash(int seed, int i, int salt) => (uint)HashCode.Combine(seed, i, salt) / (float)uint.MaxValue; // drawing only

    Vector2 Jitter(float r)
    {
        float a = fx.NextSingle() * MathF.Tau, d = MathF.Sqrt(fx.NextSingle()) * r;
        return new Vector2(MathF.Cos(a), MathF.Sin(a)) * d;
    }

    /// One number for a cast, from where it is aimed: what "fizzle" takes back.
    static int CastKey(Vector2 at) => Rng.Mix((int)(at.X * 100), (int)(at.Y * 100), 77) | 1;

    void PlaySpell(string id, Vector2 at, Vector2 from, float radius, float lasts = 0)
    {
        vfx.Group = CastKey(at);
        var col = SpellKind(id);
        Gathering(from, col);
        switch (id)
        {
            case "mend": MendFx(at, radius, lasts); break;
            case "ward": WardFx(at, radius, lasts > 0 ? lasts : 6); break;
            case "unweave": UnweaveFx(at, radius); break;
            case "rouse": RouseFx(at, radius); break;
            case "sunburst": SunburstFx(at, radius); break;
            case "hallow": HallowFx(at, radius, lasts > 0 ? lasts : 8); break;
            case "fire": FireFx(at, from, radius, lasts > 0 ? lasts : 7); break;
            case "lightning": LightningFx(at, radius); break;
            case "gale": GaleFx(at, from, radius); break;
            case "heave": HeaveFx(at, from, radius, lasts > 0 ? lasts : 8); break;
            case "fog": FogFx(at, radius, lasts > 0 ? lasts : 12); break;
            case "hail": HailFx(at, radius, lasts > 0 ? lasts : 7); break;
            case "dread": DreadFx(at, radius, lasts > 0 ? lasts : 6); break;
            case "mire": MireFx(at, radius, lasts > 0 ? lasts : 9); break;
            case "frenzy": FrenzyFx(at, radius, lasts > 0 ? lasts : 6); break;
            case "rot": RotFx(at, radius, lasts > 0 ? lasts : 6); break;
            case "leech": LeechFx(at, from, radius, lasts > 0 ? lasts : 5); break;
            case "raise": RaiseFx(at, radius); break;
        }
        vfx.Group = 0;
    }

    // ---------- pieces many spells share ----------

    /// The caster gathers: a rune wheels under their feet and the light is drawn in to their hands.
    void Gathering(Vector2 from, Color col) => vfx.Play(SpellGather + 0.35f, (t, k, dt) =>
    {
        float fade = MathF.Min(1, (1 - k) * 5);
        vfx.Decal(FxKind.Rune, from, 1.4f + Ease.Out(MathF.Min(1, t * 2)) * 0.8f, col * fade, 2.2f, MathF.Min(0.9f, t), t * 0.6f, 0.2f);
        var hands = vfx.At(from, 1.7f);
        if (t < SpellGather)
            for (int i = vfx.Rate(90, dt); i > 0; i--)
            {
                var d = new Vector3(vfx.R(-1, 1), vfx.R(-0.5f, 1), vfx.R(-1, 1));
                d.Normalize();
                float life = vfx.R(0.25f, 0.45f);
                var start = hands + d * vfx.R(1.4f, 2.6f);
                vfx.Add(new FxPart { Kind = FxKind.Spark, Shape = FxShape.Streak, Pos = start, Vel = (hands - start) / life, Life = life, Size = 0.06f, Stretch = 0.07f, From = col, To = Color.White, Bright = 2.4f });
            }
        vfx.Sprite(FxKind.Glow, hands, 0.3f + k * 0.9f, col * fade, 2.2f);
        vfx.Light(from, 1.6f, col, 1.2f * fade * k, 7);
    });

    /// Light or grit rising from a disc.
    void Motes(Vector2 at, float radius, int n, Color from, Color to, float rise = 1.6f, float size = 0.12f, float life = 1.6f, float bright = 2.2f)
    {
        for (int i = 0; i < n; i++)
            vfx.Add(new FxPart
            {
                Kind = FxKind.Mote, Pos = vfx.At(at + vfx.Disc(radius), vfx.R(0.1f, 0.8f)), Vel = new Vector3(vfx.R(-0.3f, 0.3f), rise * vfx.R(0.4f, 1.3f), vfx.R(-0.3f, 0.3f)),
                Life = life * vfx.R(0.6f, 1.3f), Size = size * vfx.R(0.6f, 1.4f), From = from, To = to, Bright = bright, Spin = vfx.R(-3, 3), Seed = vfx.R(),
                Pivot = at, Swirl = vfx.R(0.2f, 0.9f),
            });
    }

    /// A ring of force running out along the ground, with the dust it lifts and the air bending behind it.
    void Blow(Vector2 at, float radius, Color col, Color dust, float strength = 1)
    {
        vfx.Play(0.6f, (t, k, dt) =>
        {
            float r = radius * (0.2f + 1.15f * Ease.Out(k));
            vfx.Decal(FxKind.Ring, at, r, col * (1 - k), 3f * strength, k, 0, 0.4f, 0.3f);
        });
        for (int i = vfx.Many((int)(radius * 5)); i > 0; i--)
        {
            float a = vfx.R() * MathF.Tau;
            var d = new Vector3(MathF.Cos(a), 0, MathF.Sin(a));
            vfx.Add(new FxPart
            {
                Kind = FxKind.Smoke, Pos = vfx.At(at, 0.7f) + d * vfx.R(0, radius * 0.4f), Vel = d * radius * vfx.R(1, 2.4f) + Vector3.Up * vfx.R(0.2f, 1.4f),
                Drag = 3, Life = vfx.R(0.7f, 1.4f), Size = vfx.R(0.35f, 0.8f), Grow = 0.6f, From = dust, To = dust, Bright = 0.75f, Seed = vfx.R(),
            });
        }
        vfx.Ripple(vfx.At(at, 0.5f), 0.7f * strength);
        float near = Vector2.Distance(at, new Vector2(eye.X, eye.Z));
        if (near < 90) Kick(0.2f * strength);
    }

    void Debris(Vector2 at, float radius, int n, Color col, float up, float size)
    {
        for (int i = vfx.Many(n); i > 0; i--)
        {
            var o = vfx.Disc(radius);
            vfx.Add(new FxPart
            {
                Kind = FxKind.Shard, Pos = vfx.At(at + o, 0.2f), Vel = new Vector3(o.X * vfx.R(0, 1.2f), up * vfx.R(0.35f, 1), o.Y * vfx.R(0, 1.2f)),
                Gravity = 14, Life = vfx.R(1.4f, 3), Size = size * vfx.R(0.4f, 1.5f), Rot = vfx.R(0, 6), Spin = vfx.R(-9, 9), From = col, To = col, Bright = 0.7f, Seed = vfx.R(),
            });
        }
    }

    void Puff(Vector2 at, float height, Vector3 vel, Color col, float size, float life, float grow = 0.7f, float bright = 0.7f, FxKind kind = FxKind.Smoke, float drag = 0.6f) =>
        vfx.Add(new FxPart { Kind = kind, Pos = vfx.At(at, height), Vel = vel, Life = life, Size = size, Grow = grow, Drag = drag, From = col, To = col, Bright = bright, Seed = vfx.R(), Rot = vfx.R(-0.4f, 0.4f), Spin = vfx.R(-0.15f, 0.15f) });

    void Flames(Vector2 at, float spread, Color col, float size, float rise = 2.2f) => vfx.Add(new FxPart
    {
        Kind = FxKind.Flame, Pos = vfx.At(at + vfx.Disc(spread), size * 0.65f), Vel = new Vector3(vfx.R(-0.2f, 0.2f), rise * vfx.R(0.4f, 1), vfx.R(-0.2f, 0.2f)),
        Life = vfx.R(0.45f, 0.95f), Size = size * vfx.R(0.7f, 1.35f), Grow = -size * 0.35f, From = col, To = col, Bright = 2.1f, Seed = vfx.R(),
    });

    /// Eased in at the start and out at the end of a lingering spell.
    static float Hold(float t, float lasts, float inFor = 0.4f, float outFor = 1.2f) => Math.Clamp(MathF.Min(t / inFor, (lasts - t) / outFor), 0, 1);

    // ---------- white ----------

    void MendFx(Vector2 at, float radius, float lasts)
    {
        float life = MathF.Max(3.2f, lasts);
        vfx.Play(life, (t, k, dt) =>
        {
            float f = Hold(t, life);
            vfx.Decal(FxKind.Rune, at, radius, HolyGreen * (f * 0.85f), 1.6f, MathF.Min(1, t * 0.7f), -t * 0.15f, 0.6f);
            for (int i = 0; i < 7; i++) // thin columns of light that wander over the wounded
            {
                float a = i * 2.4f + t * 0.35f, r = radius * (0.2f + 0.7f * Hash(7, i, 1));
                var p = at + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r;
                float pulse = 0.5f + 0.5f * MathF.Sin(t * 4 + i * 1.7f);
                vfx.Shaft(p, 4f + pulse * 2f, 0.65f, Color.Lerp(HolyGreen, HolyPale, pulse * 0.4f) * (f * (0.45f + pulse * 0.45f)), 1.8f, Hash(7, i, 2));
                vfx.Sprite(FxKind.Glow, vfx.At(p, 1f), 0.8f, HolyGreen * (f * pulse * 0.7f), 1.6f);
            }
            Motes(at, radius, vfx.Rate(110, dt), HolyPale, HolyGreen, 2f, 0.17f);
            vfx.Decal(FxKind.Glow, at, radius, HolyGreen * (f * 0.45f), 1f, 0);
            for (int w = 0; w < 3; w++)
            {
                float u = (t * 0.7f + w / 3f) % 1;
                vfx.Decal(FxKind.Ring, at, radius * (0.15f + u), HolyGreen * (f * (1 - u) * 0.7f), 1.6f, u, 0, 0.2f);
            }
            vfx.Light(at, 2f, HolyGreen, 1.2f * f, radius + 4);
        }, SpellGather);
    }

    void WardFx(Vector2 at, float radius, float lasts)
    {
        float next = 0.7f, hit = -9;
        var spot = Vector3.Zero;
        vfx.Play(lasts, (t, k, dt) =>
        {
            float f = Hold(t, lasts, 0.2f, 0.8f), rise = Ease.OutCubic(MathF.Min(1, t / 0.6f));
            float flare = MathF.Max(0, 1 - (t - hit) * 4);
            vfx.Dome(at, radius, rise, Holy, f * (0.75f + flare * 0.25f), 1.2f + flare * 0.9f + MathF.Max(0, 1 - t * 1.5f) * 2);
            vfx.Decal(FxKind.Rune, at, radius * 1.06f, Holy * f, 1.7f, MathF.Min(1, t), t * 0.1f, 0.35f);
            if (t > next) // something strikes it: a blot of light and a ring where it hit
            {
                next = t + vfx.R(0.25f, 0.7f);
                hit = t;
                float a = vfx.R() * MathF.Tau, up = vfx.R(0.15f, 1.2f);
                spot = vfx.At(at) + new Vector3(MathF.Cos(a) * MathF.Cos(up) * radius, MathF.Sin(up) * radius * 0.65f, MathF.Sin(a) * MathF.Cos(up) * radius);
                for (int i = 0; i < 10; i++)
                    vfx.Add(new FxPart { Kind = FxKind.Spark, Shape = FxShape.Streak, Pos = spot, Vel = new Vector3(vfx.R(-4, 4), vfx.R(-1, 5), vfx.R(-4, 4)), Gravity = 9, Life = 0.5f, Size = 0.07f, Stretch = 0.07f, From = Color.White, To = Holy, Bright = 2.8f });
            }
            if (flare > 0) vfx.Sprite(FxKind.Glow, spot, 0.5f + (1 - flare) * 1.6f, HolyPale * flare, 2.5f);
            Motes(at, radius, vfx.Rate(14, dt), HolyPale, Holy, 1f, 0.08f);
            vfx.Light(at, radius * 0.7f, Holy, (0.9f + flare) * f, radius + 5);
        }, SpellGather);
        vfx.Play(0.1f, (t, k, dt) => { if (t <= dt) Blow(at, radius, HolyPale, Dust, 0.6f); }, SpellGather);
    }

    void UnweaveFx(Vector2 at, float radius)
    {
        const float Draw = 0.55f;
        vfx.Play(Draw, (t, k, dt) => // the enemy's circle is shown up, drawn tight, and cracked
        {
            float r = radius * (1 - 0.55f * Ease.In(k));
            vfx.Decal(FxKind.Rune, at, r, Color.Lerp(Black, HolyPale, k), 2.4f, 1, -t * 7 * k, 0.8f);
            vfx.Sprite(FxKind.Glow, vfx.At(at, 2), 0.4f + k * 1.6f, HolyPale, 2f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * MathF.Tau / 6 + t * 3;
                var p = at + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r;
                vfx.Strip(FxKind.Wisp, vfx.At(p, 3.2f * k), vfx.At(at, 2), 0.35f, HolyPale * k, 2f, 0, i / 6f);
            }
        }, SpellGather);
        vfx.Play(0.5f, (t, k, dt) =>
        {
            if (t <= dt) // it shatters
            {
                Flash(0.2f);
                Blow(at, radius * 1.3f, Color.White, Dust);
                for (int i = vfx.Many(90); i > 0; i--)
                {
                    var d = new Vector3(vfx.R(-1, 1), vfx.R(-0.4f, 1), vfx.R(-1, 1));
                    d.Normalize();
                    var c = vfx.R() < 0.5f ? Black : HolyPale;
                    vfx.Add(new FxPart { Kind = FxKind.Shard, Pos = vfx.At(at, 2) + d * 0.5f, Vel = d * vfx.R(5, 13), Drag = 1.8f, Gravity = 6, Life = vfx.R(0.6f, 1.5f), Size = vfx.R(0.08f, 0.24f), Spin = vfx.R(-12, 12), From = c, To = c, Bright = 2.6f, Seed = vfx.R() });
                }
            }
            for (int i = 0; i < 14; i++)
            {
                float a = i * MathF.Tau / 14;
                var mid = vfx.At(at, 2);
                var d = new Vector3(MathF.Cos(a), (i % 3 - 1) * 0.45f, MathF.Sin(a));
                vfx.Strip(FxKind.Ray, mid, mid + d * radius * (0.6f + Ease.Out(k)), 0.45f, HolyPale * (1 - k), 2.6f, 0, i / 14f);
            }
            vfx.Light(at, 2.5f, HolyPale, 3 * (1 - k), radius + 8);
        }, SpellGather + Draw);
        vfx.Play(2.2f, (t, k, dt) =>
        {
            vfx.Decal(FxKind.Crack, at, radius, Color.Lerp(HolyPale, Black, k) * (1 - k), 2.4f, 0.2f, 0, 0.6f, 0.14f);
            Motes(at, radius, vfx.Rate(70 * (1 - k), dt), HolyPale, Black, 1.4f, 0.12f, 1.2f);
        }, SpellGather + Draw);
    }

    void RouseFx(Vector2 at, float radius)
    {
        const float Life = 4f;
        vfx.Play(Life, (t, k, dt) =>
        {
            float f = Hold(t, Life, 0.15f, 1.4f);
            float drop = MathF.Min(1, t / 0.2f);
            vfx.Shaft(at, 40 * drop, 1.6f * (1 - k * 0.6f), Holy * f, 2.2f, 0.2f);
            vfx.Shaft(at, 40 * drop, 0.5f, HolyPale * f, 3f, 0.7f);
            vfx.Decal(FxKind.Rune, at, 3f, Holy * f, 2f, MathF.Min(1, t * 1.5f), t * 0.5f, 0.9f);
            for (int w = 0; w < 3; w++) // three great pulses, like a bell
            {
                float u = (t - w * 0.55f) / 1.3f;
                if (u is > 0 and < 1) vfx.Decal(FxKind.Ring, at, radius * Ease.Out(u), Holy * (1 - u), 2.6f, u, w, 0.3f, 0.25f);
            }
            Motes(at, radius * 0.8f, vfx.Rate(110, dt), HolyPale, Ember, 3.2f, 0.11f, 1.3f);
            vfx.Light(at, 4, Holy, 2.2f * f, radius);
        }, SpellGather);
        vfx.Play(0.1f, (t, k, dt) => { if (t <= dt) Blow(at, 4, HolyPale, Dust, 0.8f); }, SpellGather + 0.2f);
    }

    void SunburstFx(Vector2 at, float radius)
    {
        const float Rise = 0.7f;
        var high = vfx.At(at, 5.5f);
        vfx.Play(Rise, (t, k, dt) => // a second sun is born over them
        {
            var p = vfx.At(at, 1 + 4.5f * Ease.Out(k));
            vfx.Sprite(FxKind.Glow, p, 0.5f + 1.5f * k, Holy, 3f);
            vfx.Sprite(FxKind.Glow, p, 0.2f + 0.7f * k, Color.White, 4f);
            for (int i = 0; i < 10; i++)
            {
                float a = i * MathF.Tau / 10 + t * 2;
                vfx.Strip(FxKind.Ray, p, p + new Vector3(MathF.Cos(a), MathF.Sin(a) * 0.7f, MathF.Sin(a) * 0.7f) * (2.5f * k), 0.18f, Holy * k, 2f, 0, i / 10f);
            }
            vfx.Light(at, 5, Holy, 2 * k, radius + 6);
        }, SpellGather);
        vfx.Play(2.4f, (t, k, dt) =>
        {
            float f = (1 - k) * (1 - k);
            if (t <= dt)
            {
                Flash(0.75f);
                Blow(at, radius * 1.4f, HolyPale, Dust, 1.1f);
                AddAwe(at, radius * 2, 1.8f);
                Motes(at, radius, vfx.Many(160), Color.White, Holy, 0.5f, 0.14f, 2.4f, 2.8f);
            }
            Brighten(0.7f * f, new Vector3(1.25f, 1.05f, 0.7f));
            vfx.Sprite(FxKind.Glow, high, 2 + radius * Ease.Out(MathF.Min(1, k * 4)), Color.Lerp(HolyPale, Holy, k) * f, 2.6f);
            for (int i = 0; i < 24; i++)
            {
                float a = i * MathF.Tau / 24 + t * 0.4f, tilt = -0.65f + 0.8f * Hash(3, i, 1);
                var d = new Vector3(MathF.Cos(a), tilt, MathF.Sin(a));
                d.Normalize();
                vfx.Strip(FxKind.Ray, high, high + d * radius * (0.7f + 0.8f * Hash(3, i, 2)) * Ease.Out(MathF.Min(1, k * 6)), 0.55f, Color.Lerp(HolyPale, Holy, Hash(3, i, 3)) * f, 2.4f, 0, Hash(3, i, 4));
            }
            vfx.Decal(FxKind.Glow, at, radius * 1.2f, Holy * (f * 0.8f), 1.4f, 0);
            vfx.Light(at, 5, HolyPale, 4 * f, radius + 12);
        }, SpellGather + Rise);
    }

    void HallowFx(Vector2 at, float radius, float lasts)
    {
        vfx.Play(lasts, (t, k, dt) =>
        {
            float f = Hold(t, lasts);
            vfx.Decal(FxKind.Glow, at, radius * 1.15f, Holy * (f * 0.35f), 1f, 0);
            vfx.Decal(FxKind.Rune, at, radius, Holy * f, 1.9f, MathF.Min(1, t * 0.5f), t * 0.08f, 0.35f);
            vfx.Decal(FxKind.Rune, at, radius * 0.55f, HolyPale * (f * 0.8f), 1.6f, MathF.Min(1, t * 0.5f), -t * 0.16f, 0.1f, 0.14f);
            for (int i = 0; i < 6; i++) // six candles of light stand round the rim
            {
                float a = i * MathF.Tau / 6 + t * 0.08f;
                var p = at + new Vector2(MathF.Cos(a), MathF.Sin(a)) * radius * 0.96f;
                vfx.Shaft(p, 4.5f * Ease.Out(MathF.Min(1, t - i * 0.1f)), 0.45f, Holy * f, 2.1f, i / 6f);
                if (vfx.Rate(9, dt) > 0) Flames(p, 0.2f, Holy, 0.35f, 1.2f);
            }
            for (int i = vfx.Rate(radius * 3.5f, dt); i > 0; i--) Flames(at, radius * 0.92f, new Color(255, 226, 150), 0.22f, 0.8f);
            Motes(at, radius, vfx.Rate(radius * 3, dt), HolyPale, Holy, 1.2f, 0.09f);
            vfx.Light(at, 1.5f, Holy, 1.4f * f, radius + 4);
        }, SpellGather);
        vfx.Play(0.1f, (t, k, dt) => { if (t <= dt) Blow(at, radius, HolyPale, Dust, 0.7f); }, SpellGather);
    }

    // ---------- wild ----------

    /// A front of fire that runs on away from the caster and leaves the ground burning behind it.
    void FireFx(Vector2 at, Vector2 from, float radius, float lasts)
    {
        var dir = at - from;
        dir = dir.LengthSquared() > 0.1f ? Vector2.Normalize(dir) : Vector2.UnitY;
        var side = new Vector2(-dir.Y, dir.X);
        float scorched = -1;
        var start = at;
        vfx.Play(lasts, (t, k, dt) =>
        {
            at = start + battle.WindDir * Battle.FireCreep * t; // as the fire itself creeps
            float f = Hold(t, lasts, 0.1f, 2f), run = Ease.Out(MathF.Min(1, t / (lasts * 0.65f)));
            float front = -radius + 2 * radius * run;
            float Width(float along) => MathF.Sqrt(MathF.Max(0, radius * radius - along * along)) + radius * 0.25f;
            float w = Width(front);
            for (int i = vfx.Rate(w * 26 * f, dt); i > 0; i--) // the front: tall and thick
                Flames(at + dir * (front + vfx.R(-0.5f, 0.3f)) + side * vfx.R(-w, w), 0.2f, Ember, 1.3f, 3.4f);
            for (int i = vfx.Rate(radius * 14 * f * run, dt); i > 0; i--) // behind it: low fire, thinning
            {
                float along = vfx.R(-radius, front);
                Flames(at + dir * along + side * vfx.R(-1, 1) * Width(along), 0.2f, new Color(255, 100, 24), 0.5f, 1.4f);
            }
            for (int i = vfx.Rate(w * 8 * f, dt); i > 0; i--)
                vfx.Add(new FxPart { Kind = FxKind.Mote, Pos = vfx.At(at + dir * front + side * vfx.R(-w, w), vfx.R(0.3f, 1.5f)), Vel = new Vector3(dir.X * 3 + vfx.R(-2, 2), vfx.R(2, 6), dir.Y * 3 + vfx.R(-2, 2)), Drag = 0.6f, Life = vfx.R(0.8f, 2), Size = vfx.R(0.05f, 0.11f), From = new Color(255, 226, 120), To = Blood, Bright = 3.2f, Spin = 6 });
            for (int i = vfx.Rate(radius * 1.4f * f, dt); i > 0; i--)
                Puff(at + dir * vfx.R(-radius, front - 1) + side * vfx.R(-w, w) * 0.7f, vfx.R(2.8f, 4f), new Vector3(dir.X * 2, vfx.R(2, 3.2f), dir.Y * 2), Soot, vfx.R(0.6f, 1.2f), vfx.R(2, 3.5f), 1.1f, 1f);
            if (front > scorched + 1.6f)
            {
                scorched = front;
                for (float s = -w; s <= w; s += 2.4f) AddScar(at + dir * front + side * (s + vfx.R(-0.8f, 0.8f)), vfx.R(1.4f, 2.4f), ScarKind.Scorch);
            }
            vfx.Decal(FxKind.Crack, at + dir * ((front - radius) * 0.5f), radius * (0.35f + 0.65f * run), Ember * f, 2.2f, MathF.Min(0.4f, t), 0, 0.4f, 0.1f);
            for (int i = -1; i <= 1; i++) vfx.Light(at + dir * front + side * (w * 0.7f * i), 1.2f, Ember, (1.6f + 0.3f * MathF.Sin(t * 23 + i)) * f, 8);
            vfx.Decal(FxKind.Glow, at + dir * front, w, Ember * (f * 0.55f), 1.3f, 0);
            if (Vector2.Distance(at, new Vector2(eye.X, eye.Z)) < 80) Shimmer(0.8f * f);
        }, SpellGather);
        vfx.Play(0.1f, (t, k, dt) => { if (t <= dt) Blow(at - dir * radius, 4, Ember, Soot, 0.9f); }, SpellGather);
    }

    void LightningFx(Vector2 at, float radius)
    {
        const float Charge = 0.7f;
        vfx.Play(Charge, (t, k, dt) => // the ground crawls and the air stands on end
        {
            Omen(0.8f * k);
            for (int i = vfx.Rate(80 * k, dt); i > 0; i--)
                vfx.Add(new FxPart { Kind = FxKind.Spark, Shape = FxShape.Streak, Pos = vfx.At(at + vfx.Disc(radius), 0.1f), Vel = new Vector3(0, vfx.R(3, 8), 0), Life = vfx.R(0.2f, 0.45f), Size = 0.05f, Stretch = 0.08f, From = Storm, To = Color.White, Bright = 3 });
            for (int i = 0; i < 4; i++)
                if (vfx.R() < k)
                {
                    var a = at + vfx.Disc(radius);
                    vfx.Bolt(vfx.At(a, 0.15f), vfx.At(a + vfx.Disc(2.2f), 0.15f), 0.13f, Storm, 2.5f, vfx.Rng.Next(), 1);
                }
            vfx.Decal(FxKind.Ring, at, radius * (1.1f - 0.7f * k), Storm * k, 2f, k);
        }, SpellGather);
        // A great strike, then three smaller round it, each a hammer blow.
        for (int s = 0; s < 4; s++)
        {
            bool first = s == 0;
            var spot = first ? at : at + new Vector2(MathF.Cos(s * 2.2f), MathF.Sin(s * 2.2f)) * radius * 0.65f;
            float size = first ? 1 : 0.55f;
            int seed = 100 + s * 31;
            vfx.Play(first ? 0.75f : 0.45f, (t, k, dt) =>
            {
                var ground = vfx.At(spot, 0.1f);
                var sky = ground + new Vector3(MathF.Sin(seed) * 6, 34, MathF.Cos(seed) * 6);
                float f = (1 - k) * (((int)(t * 22) % 3 == 1) ? 0.45f : 1); // it stutters as it dies
                vfx.Bolt(sky, ground, 1.5f * size, Storm * f, 3f, seed + (int)(t * 14), 7);
                vfx.Bolt(sky, ground, 0.3f * size, Color.White * f, 4f, seed + (int)(t * 14), 7);
                vfx.Shaft(spot, 30, 3.2f * size, Storm * (f * 0.55f), 1.5f);
                vfx.Decal(FxKind.Glow, spot, radius * size, Storm * f, 1.6f, 0);
                vfx.Sprite(FxKind.Glow, ground + Vector3.Up, 4.5f * size * (1 - k * 0.5f), Storm * f, 2.6f);
                vfx.Light(spot, 3, Storm, 4.5f * f * size, 20);
                if (t <= dt)
                {
                    Flash(first ? 0.45f : 0.2f);
                    Blow(spot, radius * 0.8f * size, Color.White, Dust, 1.2f * size);
                    Debris(spot, radius * 0.3f * size, (int)(40 * size), Earth, 10 * size, 0.16f);
                    for (int i = vfx.Many((int)(60 * size)); i > 0; i--)
                        vfx.Add(new FxPart { Kind = FxKind.Spark, Shape = FxShape.Streak, Pos = ground, Vel = new Vector3(vfx.R(-9, 9), vfx.R(2, 12), vfx.R(-9, 9)), Gravity = 16, Life = vfx.R(0.4f, 1.1f), Size = 0.06f, Stretch = 0.05f, From = Color.White, To = Storm, Bright = 3.2f });
                    AddScar(spot, 2.6f * size, ScarKind.Scorch);
                    if (Vector2.Distance(spot, new Vector2(eye.X, eye.Z)) < 110) Kick(0.5f * size);
                    PlayCue(Cue.Thunder, spot, 500);
                }
            }, SpellGather + Charge + s * 0.17f);
        }
        vfx.Play(3f, (t, k, dt) => // what is left crackles over the scorched ground
        {
            Omen(0.8f * (1 - k));
            vfx.Decal(FxKind.Crack, at, radius * 0.8f, Storm * (1 - k * 0.5f), 2.6f, k, 0, 0.15f, 0.14f);
            for (int i = 0; i < 3; i++)
                if (vfx.R() < (1 - k) * 0.7f)
                {
                    var a = at + vfx.Disc(radius);
                    vfx.Bolt(vfx.At(a, 0.2f), vfx.At(a + vfx.Disc(2.5f), vfx.R(0.2f, 1.4f)), 0.14f, Storm, 2.8f, vfx.Rng.Next(), 1);
                }
            if (vfx.Rate(14, dt) > 0) Puff(at + vfx.Disc(radius * 0.6f), 0.4f, new Vector3(0, 1.2f, 0), Soot, 0.4f, 2.2f);
        }, SpellGather + Charge);
    }

    /// A wind that tears across the ground from the caster's side of the target.
    void GaleFx(Vector2 at, Vector2 from, float radius)
    {
        var dir = at - from;
        dir = dir.LengthSquared() > 0.1f ? Vector2.Normalize(dir) : Vector2.UnitY;
        var side = new Vector2(-dir.Y, dir.X);
        var d3 = new Vector3(dir.X, 0, dir.Y);
        const float Life = 3.2f;
        vfx.Play(Life, (t, k, dt) =>
        {
            float f = Hold(t, Life, 0.15f, 1f);
            float front = -radius * 1.6f + radius * 3.6f * MathF.Min(1, t / 1.1f);
            for (int i = vfx.Rate(260 * f, dt); i > 0; i--) // long streaks of driven air
                vfx.Add(new FxPart { Kind = FxKind.Spark, Shape = FxShape.Streak, Pos = vfx.At(at + dir * vfx.R(-radius * 1.5f, front) + side * vfx.R(-radius, radius), vfx.R(0.2f, 3.5f)), Vel = d3 * vfx.R(20, 32) + Vector3.Up * vfx.R(-0.5f, 1), Life = vfx.R(0.25f, 0.5f), Size = vfx.R(0.04f, 0.09f), Stretch = 0.09f, From = Wind, To = Wind, Bright = 1.5f });
            for (int i = vfx.Rate(70 * f, dt); i > 0; i--)
                Puff(at + dir * (front + vfx.R(-3, 0)) + side * vfx.R(-radius, radius), vfx.R(0.3f, 1.4f), d3 * vfx.R(9, 16) + Vector3.Up * vfx.R(0.5f, 3), Color.Lerp(Dust, Wind, vfx.R()), vfx.R(0.6f, 1.4f), vfx.R(0.7f, 1.4f), 1.5f, 0.85f, FxKind.Smoke, 1f);
            for (int i = vfx.Rate(60 * f, dt); i > 0; i--) // leaves, turf and grit tumbling
            {
                var c = vfx.R() < 0.5f ? new Color(110, 130, 50) : Earth;
                vfx.Add(new FxPart { Kind = FxKind.Shard, Pos = vfx.At(at + dir * (front - vfx.R(0, 5)) + side * vfx.R(-radius, radius), vfx.R(0.2f, 1)), Vel = d3 * vfx.R(10, 18) + Vector3.Up * vfx.R(2, 7), Gravity = 8, Drag = 0.5f, Life = vfx.R(0.8f, 1.8f), Size = vfx.R(0.07f, 0.17f), Spin = vfx.R(-18, 18), From = c, To = c, Bright = 0.9f, Seed = vfx.R() });
            }
            var eyeAt = at + dir * (front - 1.5f); // a whirlwind rides at the head of it
            for (int i = vfx.Rate(150 * f, dt); i > 0; i--)
            {
                float h = vfx.R(0, 1), a = vfx.R() * MathF.Tau, r = 0.5f + h * 2.8f;
                var o = new Vector2(MathF.Cos(a), MathF.Sin(a)) * r;
                var col = Color.Lerp(Dust, Color.White, h);
                vfx.Add(new FxPart { Kind = h < 0.4f ? FxKind.Smoke : FxKind.Fog, Pos = vfx.At(eyeAt + o, 0.5f + h * 7), Vel = d3 * 8 + Vector3.Up * 1.5f, Life = vfx.R(0.35f, 0.6f), Size = 0.4f + h * 0.8f, From = col, To = col, Bright = 0.95f, Seed = vfx.R(), Pivot = eyeAt, Swirl = vfx.R(7, 10) });
            }
            for (int j = 0; j < 24; j++)
            {
                Vector3 P(int i) { float h = i / 24f, a = h * 22 - t * 14; return vfx.At(eyeAt + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (0.6f + h * 3f), 0.3f + h * 7.5f); }
                vfx.Strip(FxKind.Bolt, P(j), P(j + 1), 0.09f, Wind * f, 1.6f);
            }
            for (int w = 0; w < 5; w++) // curling bands riding the front
            {
                float s = radius * (-0.8f + 0.4f * w), along = front - Hash(5, w, 1) * 3;
                for (int j = 0; j < 8; j++)
                {
                    Vector3 P(float u) => vfx.At(at + dir * (along - (8 - u) * 0.9f) + side * (s + MathF.Sin(u * 0.8f + t * 9 + w) * 0.9f), 1.1f + MathF.Cos(u * 0.8f + t * 9 + w) * 0.8f + w % 2 * 0.8f);
                    vfx.Strip(FxKind.Bolt, P(j), P(j + 1), 0.04f + 0.012f * j, Wind * (f * j / 8f), 1.4f);
                }
            }
            vfx.Decal(FxKind.Ring, at + dir * (front - radius), radius, Wind * (f * 0.35f), 1.4f, k);
        }, SpellGather);
        vfx.Play(0.1f, (t, k, dt) => { if (t <= dt) { Blow(at - dir * radius, radius, Wind, Dust); Kick(0.25f); } }, SpellGather);
    }

    /// The ground splits along a line, hurls itself up, and stays broken.
    void HeaveFx(Vector2 at, Vector2 from, float radius, float lasts)
    {
        var dir = at - from;
        dir = dir.LengthSquared() > 0.1f ? Vector2.Normalize(dir) : Vector2.UnitY;
        var side = new Vector2(-dir.Y, dir.X);
        vfx.Play(0.5f, (t, k, dt) =>
        {
            for (int i = vfx.Rate(60, dt); i > 0; i--) Puff(at + side * vfx.R(-radius, radius) + dir * vfx.R(-0.6f, 0.6f), 0.2f, new Vector3(0, vfx.R(0.5f, 2), 0), Dust, 0.4f, 0.9f);
            vfx.Decal(FxKind.Crack, at, radius * 0.6f * k, Dust * k, 1.2f, k, 0, 0.77f);
            if (Vector2.Distance(at, new Vector2(eye.X, eye.Z)) < 90) Kick(0.05f);
        }, SpellGather);
        for (int s = 0; s < 7; s++) // the split runs from the middle out to both ends
        {
            int off = (s + 1) / 2 * (s % 2 == 0 ? 1 : -1);
            var spot = at + side * (off * radius * 0.32f) + dir * MathF.Sin(off * 2.3f) * 0.8f;
            vfx.Play(lasts, (t, k, dt) =>
            {
                float f = Hold(t, lasts, 0.05f, 1.5f);
                if (t <= dt)
                {
                    if (s == 0) Blow(spot, 5f, Dust, Dust, 1.2f);
                    Debris(spot, 1.2f, 70, Earth, 15, 0.3f);
                    Debris(spot, 1f, 18, new Color(136, 130, 120), 12, 0.6f);
                    for (int i = vfx.Many(4); i > 0; i--) Puff(spot + vfx.Disc(1.2f), 0.8f, new Vector3(vfx.R(-1.5f, 1.5f), vfx.R(3, 7), vfx.R(-1.5f, 1.5f)), Dust, vfx.R(0.5f, 1f), vfx.R(1f, 1.8f), 0.9f, 0.85f, FxKind.Smoke, 1.8f);
                    for (int i = -1; i <= 1; i++) vfx.Add(new FxPart { Kind = FxKind.Shaft, Shape = FxShape.Face, Pos = vfx.At(spot + side * (i * 0.7f), 1.5f), Vel = new Vector3(0, 3, 0), Life = 0.45f, Size = 1.6f, From = Ember, To = Blood, Bright = 2.4f, Seed = vfx.R() });
                    AddScar(spot, 2.4f, ScarKind.Crack);
                    AddScar(spot + side * 1.1f, 1.8f, ScarKind.Crack);
                    if (Vector2.Distance(spot, new Vector2(eye.X, eye.Z)) < 100) Kick(s == 0 ? 0.55f : 0.18f);
                }
                vfx.Decal(FxKind.Crack, spot, 3.4f, new Color(255, 150, 60) * f, 2.6f, MathF.Min(0.45f, 0.2f + k * 1.6f), s * 1.9f, s * 0.13f, 0.1f);
                if (t < 1.2f) vfx.Light(spot, 1, Ember, 1.2f * (1 - t / 1.2f), 6);
                if (t < 2f && vfx.Rate(5, dt) > 0) Puff(spot + vfx.Disc(1.5f), 0.3f, new Vector3(0, 0.8f, 0), Dust, 0.8f, 2.2f);
            }, SpellGather + 0.5f + Math.Abs(off) * 0.12f);
        }
    }

    void FogFx(Vector2 at, float radius, float lasts)
    {
        var pale = new Color(196, 206, 212);
        vfx.Play(lasts, (t, k, dt) =>
        {
            float f = Hold(t, lasts, 1f, 3f), spread = radius * (0.25f + 0.75f * Ease.Out(MathF.Min(1, t / 2.5f)));
            for (int i = vfx.Rate((t < 2 ? 55 : radius * 2.4f) * f, dt); i > 0; i--)
            {
                var o = vfx.Disc(spread);
                float shade = vfx.R(0.72f, 1.1f);
                var c = new Color((int)Math.Min(255, pale.R * shade), (int)Math.Min(255, pale.G * shade), (int)Math.Min(255, pale.B * shade));
                vfx.Add(new FxPart { Kind = FxKind.Fog, Pos = vfx.At(at + o, vfx.R(1.4f, 2.8f)), Vel = new Vector3(vfx.R(-0.4f, 0.4f), vfx.R(-0.05f, 0.15f), vfx.R(-0.4f, 0.4f)), Life = vfx.R(3, 5), Size = vfx.R(1.5f, 2.9f), Grow = 0.2f, From = c, To = c, Bright = 0.95f, Seed = vfx.R(), Pivot = at, Swirl = 0.07f });
            }
            for (int i = vfx.Rate(8 * f, dt); i > 0; i--) // tongues creeping out at the foot
            {
                var o = vfx.Disc(1);
                o = o.LengthSquared() > 0.01f ? Vector2.Normalize(o) : Vector2.UnitX;
                Puff(at + o * spread, 0.9f, new Vector3(o.X, 0, o.Y) * 0.8f, pale, 1.3f, 3f, 0.4f, 0.9f, FxKind.Fog);
            }
            for (int i = 0; i < 4; i++) // faint lights moving inside it
            {
                var p = at + new Vector2(MathF.Cos(t * 0.5f + i * 1.9f), MathF.Sin(t * 0.37f + i * 2.3f)) * spread * 0.6f;
                vfx.Sprite(FxKind.Glow, vfx.At(p, 1.4f), 0.7f, Wind * (f * 0.35f), 1.5f);
            }
        }, SpellGather);
    }

    void HailFx(Vector2 at, float radius, float lasts)
    {
        var cloud = new Color(70, 80, 100);
        vfx.Play(lasts, (t, k, dt) =>
        {
            float f = Hold(t, lasts, 1f, 1.5f);
            Omen(0.4f * f);
            for (int i = vfx.Rate((t < 1 ? 50 : 14) * f, dt); i > 0; i--)
                vfx.Add(new FxPart { Kind = FxKind.Smoke, Pos = vfx.At(at + vfx.Disc(radius), vfx.R(7.5f, 9f)), Vel = new Vector3(vfx.R(-0.5f, 0.5f), 0, vfx.R(-0.5f, 0.5f)), Life = vfx.R(1.6f, 3), Size = vfx.R(2, 3.6f), Grow = 0.4f, From = cloud, To = cloud, Bright = 0.9f, Seed = vfx.R(), Pivot = at, Swirl = 0.35f });
            if (t < 0.7f) return;
            for (int i = vfx.Rate(radius * 55 * f, dt); i > 0; i--)
            {
                var p = at + vfx.Disc(radius);
                float h = vfx.R(5.5f, 8), speed = vfx.R(20, 28);
                vfx.Add(new FxPart { Kind = FxKind.Spark, Shape = FxShape.Streak, Pos = vfx.At(p, h), Vel = new Vector3(2, -speed, 1), Life = h / speed, Size = vfx.R(0.05f, 0.1f), Stretch = 0.045f, From = Ice, To = Color.White, Bright = 1.7f });
            }
            for (int i = vfx.Rate(radius * 22 * f, dt); i > 0; i--) // stones bouncing and bursting
                vfx.Add(new FxPart { Kind = FxKind.Shard, Pos = vfx.At(at + vfx.Disc(radius), 0.15f), Vel = new Vector3(vfx.R(-2, 2), vfx.R(2, 5), vfx.R(-2, 2)), Gravity = 14, Life = vfx.R(0.5f, 1.1f), Size = vfx.R(0.1f, 0.24f), Spin = 9, From = Ice, To = Color.White, Bright = 1.3f, Seed = vfx.R() });
            for (int i = vfx.Rate(radius * 2 * f, dt); i > 0; i--)
            {
                var p = at + vfx.Disc(radius);
                vfx.Add(new FxPart { Kind = FxKind.Ring, Shape = FxShape.Face, Pos = vfx.At(p, 0.2f), Life = 0.2f, Size = 0.1f, Grow = 3, From = Ice, To = Ice, Bright = 1.6f, Seed = vfx.R() });
            }
            if (t < 1.2f && t - dt < 0.7f) AddAwe(at, radius * 1.3f, lasts - 1);
            if (vfx.Rate(5, dt) > 0) AddScar(at + vfx.Disc(radius), vfx.R(0.8f, 1.8f), ScarKind.Frost);
            vfx.Decal(FxKind.Glow, at, radius * 1.1f, Ice * (f * 0.5f), 1.1f, 0);
            for (int i = vfx.Rate(radius * 2.5f * f, dt); i > 0; i--) Puff(at + vfx.Disc(radius), 0.5f, new Vector3(vfx.R(-1, 1), 0.2f, vfx.R(-1, 1)), Ice, vfx.R(0.5f, 1f), vfx.R(0.8f, 1.6f), 0.5f, 0.95f, FxKind.Fog);
            vfx.Light(at, 2, Ice, 0.7f * f, radius + 4);
        }, SpellGather);
    }

    // ---------- black ----------

    /// A tendril rising out of the ground, writhing.
    void Tendril(Vector2 root, float height, float phase, float t, float width, Color col, float bright)
    {
        const int joints = 7;
        var prev = vfx.At(root);
        for (int j = 1; j <= joints; j++)
        {
            float u = j / (float)joints;
            var sway = new Vector2(MathF.Sin(t * 3 + phase + u * 4), MathF.Cos(t * 2.3f + phase * 1.7f + u * 3)) * u * height * 0.28f;
            var next = vfx.At(root + sway, height * u);
            vfx.Strip(FxKind.Bolt, prev, next, width * (1.15f - u), col, bright);
            prev = next;
        }
    }

    void DreadFx(Vector2 at, float radius, float lasts)
    {
        vfx.Play(lasts, (t, k, dt) =>
        {
            float f = Hold(t, lasts), grow = Ease.Out(MathF.Min(1, t / 0.8f));
            vfx.Decal(FxKind.Pool, at, radius * grow, BlackDeep * f, 1f, MathF.Min(0.7f, 0.1f + k), 0, 0.4f);
            vfx.Decal(FxKind.Rune, at, radius * grow, Black * f, 1.8f, MathF.Min(1, t * 0.6f), -t * 0.2f, 0.55f, 0.16f);
            for (int i = 0; i < 16; i++)
            {
                var root = at + new Vector2(MathF.Cos(i * 2.399f), MathF.Sin(i * 2.399f)) * radius * 0.92f * MathF.Sqrt((i + 0.5f) / 16) * grow;
                float h = (2.4f + 2.8f * Hash(9, i, 1)) * grow * f * (0.75f + 0.25f * MathF.Sin(t * 2 + i));
                Tendril(root, h, i, t, 0.26f, BlackDeep, 1f);
                Tendril(root, h, i, t, 0.07f, Black * f, 2.4f);
            }
            for (int i = vfx.Rate(radius * 2.4f * f, dt); i > 0; i--)
                Puff(at + vfx.Disc(radius), vfx.R(0.2f, 0.8f), new Vector3(0, vfx.R(0.4f, 1.4f), 0), BlackDeep, vfx.R(0.5f, 1), vfx.R(1.2f, 2.4f), 0.6f, 1f);
            for (int i = 0; i < 3; i++) // faces of smoke swoop over the men
            {
                float a = t * (1.5f + i * 0.2f) + i * 2.1f;
                Vector3 P(float lag) => vfx.At(at + new Vector2(MathF.Cos(a - lag), MathF.Sin(a - lag)) * radius * 0.7f, 2.6f + MathF.Sin((a - lag) * 2.3f) * 1.1f);
                for (int j = 0; j < 6; j++) vfx.Strip(FxKind.Bolt, P((j + 1) * 0.13f), P(j * 0.13f), 0.28f * (1 - j / 7f), Black * (f * (1 - j / 7f)), 1.8f);
                vfx.Sprite(FxKind.Glow, P(0), 0.55f, Black * f, 2.4f);
                var eyes = P(-0.02f);
                var across = new Vector3(view.M11, view.M21, view.M31) * 0.12f;
                vfx.Sprite(FxKind.Mote, eyes - across, 0.1f, Color.White * f, 3);
                vfx.Sprite(FxKind.Mote, eyes + across, 0.1f, Color.White * f, 3);
            }
            Drain(0.7f * f, at, -0.16f);
            vfx.Light(at, 1.5f, Black, -0.9f * f, radius + 3);
        }, SpellGather);
        vfx.Play(0.1f, (t, k, dt) => { if (t <= dt) { Blow(at, radius, Black, BlackDeep); AddAwe(at, radius + 6, 2.5f); } }, SpellGather);
    }

    void MireFx(Vector2 at, float radius, float lasts)
    {
        vfx.Play(lasts, (t, k, dt) =>
        {
            float f = Hold(t, lasts), grow = Ease.Out(MathF.Min(1, t / 1.1f));
            vfx.Decal(FxKind.Pool, at, radius * 1.1f * grow, Mud * f, 1f, MathF.Min(0.7f, 0.2f + k), 0, 0.15f);
            vfx.Decal(FxKind.Ring, at, radius * grow, Sick * (f * 0.35f), 1.2f, k);
            for (int i = 0; i < 11; i++) // hands of root and mud grope up for ankles
            {
                var root = at + new Vector2(MathF.Cos(i * 2.399f + 1), MathF.Sin(i * 2.399f + 1)) * radius * 0.9f * MathF.Sqrt((i + 0.5f) / 11) * grow;
                float rise = MathF.Max(0, MathF.Sin(t * 1.6f + i * 1.3f)) * f * grow;
                if (rise < 0.05f) continue;
                for (int finger = -1; finger <= 1; finger++) Tendril(root + new Vector2(finger * 0.35f, finger * finger * 0.15f), 2.5f * rise, i + finger, t * 0.7f, 0.36f, new Color(116, 92, 58), 1f);
            }
            for (int i = vfx.Rate(radius * 6 * f * grow, dt); i > 0; i--) // gouts of mud
                vfx.Add(new FxPart { Kind = FxKind.Shard, Pos = vfx.At(at + vfx.Disc(radius * grow), 0.1f), Vel = new Vector3(vfx.R(-1, 1), vfx.R(1.5f, 4.5f), vfx.R(-1, 1)), Gravity = 12, Life = vfx.R(0.4f, 0.9f), Size = vfx.R(0.06f, 0.18f), Spin = 5, From = Mud, To = Mud, Bright = 1f, Seed = vfx.R() });
            for (int i = vfx.Rate(radius * 0.9f * f, dt); i > 0; i--)
                Puff(at + vfx.Disc(radius), 0.3f, new Vector3(0, 0.5f, 0), new Color(110, 130, 66), vfx.R(0.5f, 0.9f), vfx.R(1.5f, 2.5f), 0.5f, 0.75f);
        }, SpellGather);
        vfx.Play(0.1f, (t, k, dt) => { if (t <= dt) { Blow(at, radius * 0.8f, Sick, Mud, 0.7f); Debris(at, radius * 0.7f, 50, Mud, 7, 0.2f); } }, SpellGather);
    }

    void FrenzyFx(Vector2 at, float radius, float lasts)
    {
        float beat = 0;
        vfx.Play(lasts, (t, k, dt) =>
        {
            float f = Hold(t, lasts, 0.2f, 1f), period = 0.85f - 0.4f * k; // the heart beats faster
            beat += dt / period;
            float u = beat % 1, thud = MathF.Max(0, 1 - u * 3) + MathF.Max(0, 1 - MathF.Abs(u - 0.36f) * 7) * 0.7f;
            vfx.Decal(FxKind.Glow, at, radius * 1.1f, Blood * (f * (0.25f + thud * 0.55f)), 1.6f, 0);
            vfx.Decal(FxKind.Ring, at, radius * (0.2f + u), Blood * (f * (1 - u)), 2.4f, u, 0, 0.6f, 0.2f);
            vfx.Decal(FxKind.Crack, at, radius * 0.9f, Blood * (f * (0.4f + thud * 0.6f)), 2f, MathF.Min(0.35f, t), 0, 0.9f, 0.1f);
            for (int i = 0; i < 9; i++) // red coils whirl about their heads
            {
                float a = t * (3.4f + i % 3) + i * 0.8f, r = radius * (0.25f + 0.65f * Hash(13, i, 1));
                Vector3 P(float lag) => vfx.At(at + new Vector2(MathF.Cos(a - lag), MathF.Sin(a - lag)) * r, 1.2f + Hash(13, i, 2) * 1.6f + MathF.Sin((a - lag) * 3) * 0.35f);
                for (int j = 0; j < 5; j++) vfx.Strip(FxKind.Bolt, P((j + 1) * 0.16f), P(j * 0.16f), 0.22f * (1 - j / 6f), Blood * f, 2.4f);
            }
            for (int i = vfx.Rate(radius * 18 * f, dt); i > 0; i--) Flames(at, radius * 0.9f, Blood, 0.5f, 3.2f);
            for (int i = 0; i < 8; i++) // each thud throws up a spike of red light
            {
                var p = at + new Vector2(MathF.Cos(i * 2.399f), MathF.Sin(i * 2.399f)) * radius * 0.85f * MathF.Sqrt((i + 0.5f) / 8);
                vfx.Shaft(p, 2 + 4 * thud, 0.4f, Blood * (f * thud), 2.4f, i / 8f);
            }
            vfx.Light(at, 1.5f, Blood, (0.5f + thud) * f, radius + 3);
        }, SpellGather);
        vfx.Play(0.1f, (t, k, dt) => { if (t <= dt) { Blow(at, radius, Blood, Dust, 0.8f); AddAwe(at, radius + 4, 1.5f); } }, SpellGather);
    }

    void RotFx(Vector2 at, float radius, float lasts)
    {
        var bile = new Color(112, 128, 44);
        var rust = new Color(142, 78, 34);
        vfx.Play(lasts, (t, k, dt) =>
        {
            float f = Hold(t, lasts, 0.5f, 1.5f), grow = Ease.Out(MathF.Min(1, t / 0.9f));
            vfx.Decal(FxKind.Pool, at, radius * grow, new Color(56, 60, 20) * (f * 0.8f), 1f, MathF.Min(0.7f, 0.2f + k), 0, 0.85f);
            for (int i = vfx.Rate(radius * 4.5f * f, dt); i > 0; i--)
                vfx.Add(new FxPart { Kind = FxKind.Smoke, Pos = vfx.At(at + vfx.Disc(radius * grow), vfx.R(0.3f, 2.2f)), Vel = new Vector3(0, vfx.R(-0.2f, 0.4f), 0), Life = vfx.R(1.2f, 2.4f), Size = vfx.R(0.6f, 1.2f), Grow = 0.4f, From = bile, To = new Color(94, 70, 40), Bright = 0.95f, Seed = vfx.R(), Pivot = at, Swirl = vfx.R(0.2f, 0.7f) });
            for (int i = vfx.Rate(radius * 14 * f, dt); i > 0; i--) // iron flaking off, wood falling to pieces
                vfx.Add(new FxPart { Kind = FxKind.Shard, Pos = vfx.At(at + vfx.Disc(radius * 0.9f), vfx.R(0.7f, 1.8f)), Vel = new Vector3(vfx.R(-0.8f, 0.8f), vfx.R(0, 1.5f), vfx.R(-0.8f, 0.8f)), Gravity = 7, Life = vfx.R(0.7f, 1.4f), Size = vfx.R(0.05f, 0.12f), Spin = vfx.R(-10, 10), From = rust, To = new Color(60, 40, 24), Bright = 1f, Seed = vfx.R() });
            for (int i = vfx.Rate(radius * 5 * f, dt); i > 0; i--)
                vfx.Add(new FxPart { Kind = FxKind.Mote, Pos = vfx.At(at + vfx.Disc(radius), vfx.R(0.5f, 2.5f)), Vel = new Vector3(vfx.R(-2, 2), vfx.R(-1, 1), vfx.R(-2, 2)), Life = vfx.R(0.5f, 1.2f), Size = 0.08f, From = Sick, To = new Color(220, 240, 90), Bright = 2.6f, Pivot = at, Swirl = vfx.R(-2.5f, 2.5f) });
            vfx.Decal(FxKind.Rune, at, radius * grow, Sick * (f * 0.8f), 1.5f, MathF.Min(1, t * 0.8f), t * 0.25f, 0.45f, 0.18f);
            vfx.Light(at, 1, Sick, 0.8f * f, radius + 3);
        }, SpellGather);
        vfx.Play(0.1f, (t, k, dt) => { if (t <= dt) Blow(at, radius, Sick, bile, 0.6f); }, SpellGather);
    }

    /// Life is dragged out of the men at `at` and poured into those at `from`.
    void LeechFx(Vector2 at, Vector2 from, float radius, float lasts)
    {
        vfx.Play(lasts, (t, k, dt) =>
        {
            float f = Hold(t, lasts, 0.4f, 1f);
            vfx.Decal(FxKind.Pool, at, radius * 0.9f, new Color(66, 6, 18) * (f * 0.8f), 1f, MathF.Min(0.7f, 0.2f + k), 0, 0.3f);
            vfx.Decal(FxKind.Rune, at, radius, Blood * f, 1.8f, MathF.Min(1, t), -t * 0.5f, 0.65f, 0.16f);
            vfx.Decal(FxKind.Rune, from, 3.2f, new Color(255, 90, 120) * f, 1.8f, MathF.Min(1, t), t * 0.5f, 0.25f, 0.16f);
            const int streams = 11, joints = 14;
            for (int i = 0; i < streams; i++)
            {
                var src = at + new Vector2(MathF.Cos(i * 2.399f), MathF.Sin(i * 2.399f)) * radius * 0.8f * MathF.Sqrt((i + 0.5f) / streams);
                var dst = from + new Vector2(MathF.Cos(i * 1.7f), MathF.Sin(i * 1.7f)) * 1.2f;
                var a = vfx.At(src, 1.2f);
                var b = vfx.At(dst, 1.4f);
                var mid = Vector3.Lerp(a, b, 0.5f) + new Vector3(MathF.Sin(i * 3.1f) * 3, 3 + 3.5f * Hash(17, i, 1), MathF.Cos(i * 2.7f) * 3);
                Vector3 P(float u) => Vector3.Lerp(Vector3.Lerp(a, mid, u), Vector3.Lerp(mid, b, u), u) + Vector3.Up * MathF.Sin(u * 14 - t * 9 + i) * 0.25f * MathF.Sin(u * MathF.PI);
                float head = Math.Min(1, t * 0.9f);
                for (int j = 0; j < joints; j++)
                {
                    float u = j / (float)joints;
                    if (u > head) break;
                    float pulse = MathF.Pow(0.5f + 0.5f * MathF.Sin(u * 17 - t * 11 + i * 2), 4);
                    vfx.Strip(FxKind.Bolt, P(u), P(MathF.Min(head, u + 1f / joints)), 0.05f + pulse * 0.13f, Color.Lerp(Blood, new Color(255, 130, 170), pulse) * f, 1.8f + pulse * 1.6f);
                }
                float travel = (t * 0.8f + i * 0.17f) % 1;
                if (travel <= head) vfx.Sprite(FxKind.Glow, P(travel), 0.45f, new Color(255, 110, 130) * f, 2.6f);
            }
            for (int i = vfx.Rate(18 * f, dt); i > 0; i--) Puff(at + vfx.Disc(radius * 0.8f), vfx.R(0.4f, 1.4f), new Vector3(0, 0.6f, 0), new Color(60, 10, 22), 0.6f, 1.4f);
            Motes(from, 2f, vfx.Rate(26 * f, dt), new Color(255, 170, 180), Blood, 1.6f, 0.09f, 1.1f);
            vfx.Light(at, 1.5f, Blood, 1.0f * f, radius + 3);
            vfx.Light(from, 1.8f, new Color(255, 100, 140), 1.2f * f, 7);
        }, SpellGather);
    }

    void RaiseFx(Vector2 at, float radius)
    {
        const float Life = 4.5f;
        int n = Math.Max(5, (int)(radius * 1.4f));
        var graves = new Vector2[n];
        for (int i = 0; i < n; i++) graves[i] = at + new Vector2(MathF.Cos(i * 2.399f), MathF.Sin(i * 2.399f)) * radius * 0.9f * MathF.Sqrt((i + 0.5f) / n);
        vfx.Play(Life, (t, k, dt) =>
        {
            float f = Hold(t, Life);
            vfx.Decal(FxKind.Pool, at, radius * Ease.Out(MathF.Min(1, t)), new Color(10, 30, 24) * (f * 0.75f), 1f, MathF.Min(0.7f, 0.2f + k), 0, 0.5f);
            vfx.Decal(FxKind.Rune, at, radius, Grave * f, 1.9f, MathF.Min(1, t * 0.9f), -t * 0.3f, 0.75f, 0.18f);
            for (int i = 0; i < n; i++)
            {
                float u = t - 0.4f - i * 0.12f;
                if (u < 0) continue;
                var g = graves[i];
                if (u - dt < 0) { Debris(g, 0.5f, 22, Earth, 6, 0.17f); Blow(g, 1.6f, Grave, Earth, 0.25f); AddScar(g, 1.6f, ScarKind.Crack); }
                vfx.Decal(FxKind.Crack, g, 1.5f, Grave * f, 2.6f, MathF.Min(0.4f, u), i * 1.3f, Hash(19, i, 1), 0.14f);
                if (u < 1.4f) vfx.Shaft(g, 4.5f * Ease.Out(MathF.Min(1, u * 3)), 0.5f * (1 - u / 1.4f), Grave, 2.2f, Hash(19, i, 2));
                for (int j = vfx.Rate(14 * f, dt); j > 0; j--) Flames(g, 0.5f, Grave, 0.3f, 2f);
                if (u < 2f) // a soul comes up out of the earth, turning
                {
                    Vector3 P(float lag) => vfx.At(g + new Vector2(MathF.Cos((u - lag) * 6), MathF.Sin((u - lag) * 6)) * 0.55f, MathF.Max(0, u - lag) * 2.2f);
                    for (int j = 0; j < 6; j++) vfx.Strip(FxKind.Bolt, P((j + 1) * 0.07f), P(j * 0.07f), 0.16f * (1 - j / 7f), Grave * (1 - u / 2), 2.2f);
                    vfx.Sprite(FxKind.Glow, P(0), 0.5f, Color.Lerp(Grave, Color.White, 0.4f) * (1 - u / 2), 2.4f);
                }
            }
            for (int i = vfx.Rate(radius * 1.6f * f, dt); i > 0; i--) Puff(at + vfx.Disc(radius), 0.3f, new Vector3(0, 0.3f, 0), new Color(40, 78, 64), 1.2f, 2.5f, 0.3f, 0.9f, FxKind.Fog);
            Drain(0.45f * f, at, -0.2f);
            vfx.Light(at, 1.2f, Grave, 1.4f * f, radius + 4);
        }, SpellGather);
    }
}
