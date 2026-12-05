using Microsoft.Xna.Framework;

namespace Ironfield;

/// The land's own shape under a layout (docs/pre-demo/BATTLEFIELDS.md BF3), lying at any angle.
public enum Landform { Rolling, Slope, Valley, Spur, Gully, Terraces, Dunes, Plateau, Saddle }

/// Terrain: landforms, the grain of the rolling ground and the horizon. Their own random stream, so layouts are untouched by them.
public sealed partial class Terrain
{
    /// This field's landform.
    public Landform Form { get; private set; }
    Vector2 formAxis = Vector2.UnitX, grain = Vector2.UnitX;
    float formAt, formHeight, formWidth, grainStretch = 1, rimOpen;

    /// The landforms each kind of ground takes (repeats weigh the draw).
    static Landform[] FormsOf(string ground) => ground switch
    {
        "Meadow" => new[] { Landform.Rolling, Landform.Rolling, Landform.Slope, Landform.Valley, Landform.Spur },
        "Farmland" => new[] { Landform.Rolling, Landform.Slope, Landform.Valley },
        "Forest" => new[] { Landform.Rolling, Landform.Slope, Landform.Valley, Landform.Gully, Landform.Spur },
        "Hills" => new[] { Landform.Spur, Landform.Saddle, Landform.Valley, Landform.Slope, Landform.Plateau },
        "Marsh" => new[] { Landform.Rolling, Landform.Valley },
        "Steppe" => new[] { Landform.Rolling, Landform.Rolling, Landform.Slope, Landform.Valley, Landform.Plateau },
        "Badlands" => new[] { Landform.Gully, Landform.Plateau, Landform.Terraces, Landform.Saddle },
        "Coast" => new[] { Landform.Rolling, Landform.Dunes, Landform.Slope },
        "Taiga" => new[] { Landform.Rolling, Landform.Gully, Landform.Spur, Landform.Valley },
        "Highlands" => new[] { Landform.Spur, Landform.Saddle, Landform.Plateau, Landform.Terraces, Landform.Gully },
        "Tundra" => new[] { Landform.Rolling, Landform.Slope, Landform.Gully, Landform.Plateau },
        "Desert" => new[] { Landform.Dunes, Landform.Dunes, Landform.Plateau, Landform.Rolling },
        "Oasis" => new[] { Landform.Rolling, Landform.Dunes, Landform.Valley },
        _ => new[] { Landform.Rolling },
    };

    void ShapeForm(Random rng)
    {
        float a = rng.NextSingle() * MathF.Tau;
        grain = new Vector2(MathF.Cos(a), MathF.Sin(a));
        grainStretch = 1 + rng.NextSingle() * 1.2f;
        rimOpen = rng.NextSingle() * MathF.Tau;
        // A layout with a shape of its own keeps the ground under it plain.
        var forms = FormsOf(Params.Name);
        Form = Layout is FieldLayout.Ridge or FieldLayout.Pass or FieldLayout.TwoHills or FieldLayout.Fen or FieldLayout.Shore || Wall != null || Params.HillsMax == 0
            ? Landform.Rolling : forms[rng.Next(forms.Length)];
        // Axis: the way the form falls or the line it runs along; mostly slanted or front to back, so neither side is handed it.
        float turn = rng.NextSingle() * 1.4f - 0.7f + (rng.Next(2) == 0 ? 0 : MathF.PI);
        formAxis = new Vector2(MathF.Cos(turn), MathF.Sin(turn));
        formAt = (rng.NextSingle() * 50 - 25) * Params.Scale;
        if (Params.Uphill is { } up && Layout is FieldLayout.Open or FieldLayout.Village or FieldLayout.WoodedFlank or FieldLayout.Hedgerows or FieldLayout.ForestClearing)
        {
            Form = Landform.Slope; // the map's own slope
            formAxis = new Vector2(MathF.Cos(up), MathF.Sin(up));
        }
        formHeight = Form switch
        {
            Landform.Slope => 7 + rng.NextSingle() * 5, Landform.Valley => 7 + rng.NextSingle() * 5, Landform.Spur => 8 + rng.NextSingle() * 4,
            Landform.Gully => 2.5f + rng.NextSingle() * 1.5f, Landform.Terraces => 2.5f + rng.NextSingle(), Landform.Dunes => 3 + rng.NextSingle() * 2.5f,
            Landform.Plateau => 6 + rng.NextSingle() * 4, Landform.Saddle => 7 + rng.NextSingle() * 3, _ => 0,
        };
        if (Layout is FieldLayout.Hedgerows) formHeight *= 0.55f;
        formWidth = Form switch
        {
            Landform.Gully => 8 + rng.NextSingle() * 5, Landform.Dunes => 9 + rng.NextSingle() * 6, Landform.Terraces => 22 + rng.NextSingle() * 12,
            _ => 30 + rng.NextSingle() * 20,
        };
    }

    /// Height the landform adds. `across` runs along the axis, `along` square to it.
    float FormHeight(float x, float z)
    {
        if (Form == Landform.Rolling) return 0;
        float across = x * formAxis.X + z * formAxis.Y - formAt, along = z * formAxis.X - x * formAxis.Y;
        float wander = 9 * Noise(along * 0.012f, 3, Seed + 71);
        if (Form is Landform.Gully or Landform.Terraces or Landform.Dunes) wander += 22 * Noise(along * 0.022f, x * 0.006f, Seed + 77) + 7 * Noise(x * 0.04f, z * 0.04f, Seed + 78); // never ruled lines
        float u = across + wander, s = Params.Scale;
        switch (Form)
        {
            case Landform.Slope: return formHeight * SmoothStep(-formWidth, formWidth, u);
            case Landform.Valley: return formHeight * SmoothStep(8, 8 + formWidth * 1.6f, MathF.Abs(u));
            case Landform.Spur: // a tongue of high ground reaching into the field and dying away
                return formHeight * MathF.Exp(-Sq(u / (formWidth * 0.6f))) * (1 - SmoothStep(-25 * s, 35 * s, along));
            case Landform.Gully: // a dry cut across the field, crossable where its sides slump
                float slump = SmoothStep(0.25f, 0.55f, Noise(along * 0.035f, 7, Seed + 72));
                return -formHeight * (1 - SmoothStep(2, formWidth, MathF.Abs(u))) * (1 - 0.8f * slump) * (1 - SmoothStep(60 * s, 120 * s, MathF.Abs(along))); // it peters out
            case Landform.Terraces:
                float step = u / formWidth;
                // steps on one stretch of hillside, melting into a plain slope elsewhere
                float stepped = Math.Clamp(MathF.Floor(step) + SmoothStep(0.7f, 1, step - MathF.Floor(step)), -2, 2), plain = Math.Clamp(step - 0.5f, -2, 2);
                return MathHelper.Lerp(plain, stepped, SmoothStep(-0.15f, 0.35f, Noise(x * 0.017f, z * 0.017f, Seed + 79))) * formHeight;
            case Landform.Dunes:
                float wave = MathF.Sin(u / formWidth * 2 + 2.5f * Noise(along * 0.02f, 5, Seed + 73));
                return formHeight * (wave * 0.5f + 0.5f) * Math.Clamp(0.55f + Noise(x * 0.022f, z * 0.022f, Seed + 74) * 1.3f, 0, 1.4f); // heaps, not corrugation
            case Landform.Plateau: return formHeight * SmoothStep(18 * s, 18 * s + formHeight * 3.5f, u + 6 * Noise(along * 0.05f, 9, Seed + 75));
            case Landform.Saddle: // high at both ends of a line, low in the middle
                return formHeight * SmoothStep(15 * s, 80 * s, MathF.Abs(along - formAt)) * MathF.Exp(-Sq(u / formWidth));
        }
        return 0;
    }

    /// The rolling ground: noise drawn out along this field's grain.
    float Roll(float x, float z)
    {
        if (Wall != null) return Noise(x * 0.011f, z * 0.011f, Seed) * 3.5f + Noise(x * 0.027f, z * 0.027f, Seed + 1) * 1.3f + Noise(x * 0.07f, z * 0.07f, Seed + 2) * 0.35f; // assaults keep their ground (SIEGES)
        float u = (x * grain.X + z * grain.Y) / grainStretch, v = z * grain.X - x * grain.Y;
        return Noise(u * 0.011f, v * 0.011f, Seed) * 3.5f + Noise(u * 0.027f, v * 0.027f, Seed + 1) * 1.3f
             + Noise(x * 0.07f, z * 0.07f, Seed + 2) * 0.35f;
    }

    /// The high ground round the field: tall in places, open in others, never the same ring twice.
    float Rim(float x, float z, float r)
    {
        float a = MathF.Atan2(z, x);
        float open = 0.55f + 0.45f * MathF.Cos(a - rimOpen) + 0.7f * Noise(MathF.Cos(a) * 1.8f, MathF.Sin(a) * 1.8f, Seed + 76);
        float tall = Wall != null ? 1 : Math.Clamp(open, 0.08f, 1.15f);
        return SmoothStep(120, 240, r) * (14 + 10 * Noise(x * 0.008f, z * 0.008f, Seed + 3)) * tall;
    }
}

public sealed partial class Terrain
{
    /// The steepest and the most uneven the deployments are left (inside `TerrainChecks`' limits).
    const float EasedSlope = 0.3f, EasedGap = 5;

    /// Every field can be drawn up on (BF3): where no side chose the ground the two halves are tilted back toward each other,
    /// and steep ground where either side deploys is worn down until a line can stand on it.
    void EaseDeployments()
    {
        if (Wall != null) return;
        float s = Params.Scale;
        float MeanAt(int side)
        {
            float sum = 0; int n = 0;
            for (float z = TerrainChecks.DeployNear; z <= TerrainChecks.DeployFar; z += 3)
                for (float x = -TerrainChecks.DeployHalf; x <= TerrainChecks.DeployHalf; x += 3) { sum += BaseHeight(new Vector2(x, side * z) * s); n++; }
            return sum / n;
        }
        float gap = MeanAt(1) - MeanAt(-1), over = MathF.Abs(gap) - EasedGap;
        if (Params.Favour < 0 && over > 0)
        {
            float half = MathF.Sign(gap) * over / 2, reach = TerrainChecks.DeployNear * s;
            for (int z = 0; z < N; z++)
            {
                float lift = -half * Math.Clamp((-Half + z * Step) / reach, -1, 1);
                for (int x = 0; x < N; x++) grid[z * N + x] += lift;
            }
        }
        int x0 = (int)((-(TerrainChecks.DeployHalf + 8) * s + Half) / Step), x1 = (int)(((TerrainChecks.DeployHalf + 8) * s + Half) / Step);
        float most = EasedSlope * Step;
        for (int side = -1; side <= 1; side += 2)
        {
            float a = side * (TerrainChecks.DeployNear - 7) * s, b = side * (TerrainChecks.DeployFar + 7) * s;
            int z0 = (int)((MathF.Min(a, b) + Half) / Step), z1 = (int)((MathF.Max(a, b) + Half) / Step);
            for (int pass = 0; pass < 200; pass++)
            {
                bool moved = false;
                for (int z = z0; z <= z1; z++)
                    for (int x = x0; x <= x1; x++)
                        foreach (int j in new[] { z * N + x + 1, (z + 1) * N + x })
                        {
                            int i = z * N + x;
                            float d = grid[j] - grid[i], extra = MathF.Abs(d) - most;
                            if (extra <= 0.01f) continue;
                            float shift = MathF.Sign(d) * extra / 2; // the high one comes down as the low one fills
                            grid[i] += shift; grid[j] -= shift;
                            moved = true;
                        }
                if (!moved) break;
            }
        }
    }
}
