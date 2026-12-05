using Microsoft.Xna.Framework;

namespace Ironfield;

/// What each kind of country grows and shows on a battlefield (docs/pre-demo/BATTLEFIELDS.md): standing crops, reeds, tall
/// grass, heather, dry scrub, ferns and outcrops of rock. Drawing only: nothing here is solid and the sim never reads it.
sealed partial class World
{
    bool FieldCountry => t.Grass && t.Wall == null && t.Params.Name != "Lists";

    /// A farm plot at p: which strip of the patchwork it lies in (0 wheat, 1 green corn, 2 ploughed, 3 pasture) and how near its edge.
    (int Kind, float Edge) PlotAt(Vector2 p)
    {
        float a = (t.Seed % 7) * 0.45f, c = MathF.Cos(a), s = MathF.Sin(a);
        float u = p.X * c + p.Y * s + 4 * Terrain.Noise(p.Y * 0.02f, p.X * 0.02f, t.Seed + 81), v = p.Y * c - p.X * s;
        int row = (int)MathF.Floor(v / 34);
        float along = (u + row * 23) / 52;
        int col = (int)MathF.Floor(along);
        float edge = MathF.Min(MathF.Min(v - row * 34, (row + 1) * 34 - v), MathF.Min(along - col, col + 1 - along) * 52);
        return ((int)((uint)Rng.Mix(t.Seed, row, col) % 4), edge);
    }

    /// The ground colour a country adds over its look: fields, pools, hill shade.
    Vector3 CountryColour(Vector3 c, Vector2 p, float n)
    {
        if (!FieldCountry) return c;
        var g = t.GroundAt(p);
        if (g is GroundKind.Water or GroundKind.Ford or GroundKind.Road or GroundKind.Bridge or GroundKind.Street) return c;
        if (t.Params.Name == "Farmland")
        {
            var (kind, edge) = PlotAt(p);
            var crop = kind switch { 0 => new Vector3(0.76f, 0.63f, 0.27f), 1 => new Vector3(0.34f, 0.55f, 0.2f), 2 => new Vector3(0.43f, 0.31f, 0.21f), _ => c };
            c = Vector3.Lerp(c, crop * (1 + 0.1f * n), edge > 1.2f ? 0.85f : 0.1f);
        }
        else if (t.Params.Name == "Marsh" && Pool(p) is > 0 and var wet) c = Vector3.Lerp(c, new Vector3(0.2f, 0.33f, 0.4f), 0.8f * wet); // standing water
        else if (t.Params.Name == "Forest") c = Vector3.Lerp(c, new Vector3(0.3f, 0.27f, 0.15f), 0.35f * Smooth(-0.1f, 0.35f, Terrain.Noise(p.X * 0.06f, p.Y * 0.06f, t.Seed + 82))); // leaf litter
        else if (t.Params.Name == "Steppe") c = Vector3.Lerp(c, new Vector3(0.68f, 0.6f, 0.32f), 0.65f + 0.08f * n); // sun-cured grass
        var grad = t.Gradient(p);
        if (t.Params.Name is "Desert") c = Vector3.Lerp(c, new Vector3(0.8f, 0.66f, 0.45f), 0.6f);
        else if (t.Params.Name is "Badlands") c = Vector3.Lerp(c, Vector3.Lerp(new Vector3(0.68f, 0.45f, 0.3f), new Vector3(0.74f, 0.6f, 0.42f), Smooth(-0.3f, 0.3f, n)), 0.75f); // red and ochre earth
        else if (t.Params.Name is "Oasis") c = Vector3.Lerp(c, new Vector3(0.8f, 0.68f, 0.46f), Smooth(14, 40, t.Rivers.Count > 0 ? t.Rivers.Min(v => v.Dist(p)) : 99)); // green by the water only
        return c * Math.Clamp(1 + (grad.X * 0.35f + grad.Y * 0.22f), 0.82f, 1.18f); // one flank of a rise lit, the other shaded
    }

    float Pool(Vector2 p) => Smooth(0.3f, 0.5f, Terrain.Noise(p.X * 0.085f, p.Y * 0.085f, t.Seed + 83) + 0.2f * Terrain.Noise(p.X * 0.3f, p.Y * 0.3f, t.Seed + 87));

    /// A bush as this country grows it.
    void FieldBush(Mesh m, Vector3 b, float s, Random r)
    {
        switch (t.Params.Name)
        {
            case "Desert" or "Badlands": if (r.Next(6) == 0) DeadTree(m, b, s * 0.6f, r); else Shrub(m, b, s * 0.8f, 1, r); break;
            case "Highlands": Heath(m, b, s, r); break;
            case "Tundra": if (r.Next(3) == 0) DryGrass(m, b, s, r); else Rock(m, b, s * 0.45f, r); break;
            case "Steppe": DryGrass(m, b, s * 1.3f, r); break;
            case "Marsh": ReedClump(m, b, s, r); break;
            case "Oasis": Shrub(m, b, s, 0.4f, r); break;
            default: if (r.Next(3) == 0) Shrub(m, b, s, 0, r); else Bush(m, b, s * (0.7f + r.NextSingle() * 0.5f), r); break;
        }
    }

    /// Sun-cured grass standing in a clump (blades only: a lump at its foot reads as a flat disc on a field).
    static void DryGrass(Mesh m, Vector3 b, float s, Random r)
    {
        m.Tag = new Vector2(0.15f, 1);
        Blades(m, b, s, 10, 0.7f, 0.06f, 0.6f, new Color(140, 124, 64), new Color(208, 188, 108), r);
    }

    static void Heath(Mesh m, Vector3 b, float s, Random r)
    {
        m.Tag = new Vector2(0.15f, 1);
        Blades(m, b, s, 11, 0.8f, 0.12f, 0.45f, new Color(72, 66, 52), r.Next(3) == 0 ? new Color(120, 130, 70) : new Color(156, 90, 140), r);
    }

    void FieldDress(Mesh m)
    {
        if (!FieldCountry) return;
        var r = new Random(t.Seed + 91);
        var tiles48 = new Dictionary<(int, int), Mesh>();
        Mesh At(Vector2 p)
        {
            var key = ((int)MathF.Floor(p.X / 48), (int)MathF.Floor(p.Y / 48));
            if (!tiles48.TryGetValue(key, out var mm)) tiles48[key] = mm = new Mesh();
            return mm;
        }
        Vector3 On(Vector2 p) => new(p.X, t.Height(p) - 0.02f, p.Y);
        bool Free(Vector2 p) => t.RoadDist(p) > 3 && t.WaterDepth(p) == 0 && t.GroundAt(p) is not (GroundKind.Street or GroundKind.Bridge) && !t.Rivers.Any(v => v.Dist(p) < v.Width / 2 + 2);
        void Scatter(int count, float reach, Action<Mesh, Vector2> lay)
        {
            for (int i = 0; i < count; i++)
            {
                var p = new Vector2(r.NextSingle() * 2 - 1, r.NextSingle() * 2 - 1) * reach;
                if (Free(p)) lay(At(p), p);
            }
        }
        var name = t.Params.Name;
        if (name == "Farmland")
            Scatter(26000, 170, (mm, p) =>
            {
                var (kind, edge) = PlotAt(p);
                if (kind > 1 || edge < 1.5f) return;
                mm.Tag = new Vector2(0.2f, 1);
                Blades(mm, On(p), 1, 7, 0.7f, 0.06f, kind == 0 ? 0.45f : 0.32f, kind == 0 ? new Color(150, 122, 50) : new Color(60, 100, 40), kind == 0 ? new Color(200, 170, 84) : new Color(112, 150, 62), r);
            });
        else if (name == "Marsh") Scatter(9000, 140, (mm, p) => { if (Pool(p) > 0.02f && Pool(p) < 0.6f) ReedClump(mm, On(p), 0.7f + r.NextSingle() * 0.5f, r); });
        else if (name == "Steppe") Scatter(3200, 160, (mm, p) => { if (Terrain.Noise(p.X * 0.045f, p.Y * 0.045f, t.Seed + 84) > 0.05f) DryGrass(mm, On(p), 0.6f + r.NextSingle() * 0.6f, r); });
        else if (name == "Highlands") Scatter(2600, 160, (mm, p) => { if (Terrain.Noise(p.X * 0.05f, p.Y * 0.05f, t.Seed + 88) > 0) Heath(mm, On(p), 0.7f + r.NextSingle() * 0.5f, r); });
        else if (name == "Forest") Scatter(1400, 160, (mm, p) => { if (r.Next(3) == 0) Bush(mm, On(p), 0.4f + r.NextSingle() * 0.4f, r); else { mm.Tag = new Vector2(0.15f, 1); Blades(mm, On(p), 1, 6, 0.6f, 0.12f, 0.55f, new Color(52, 84, 40), new Color(104, 134, 62), r); } });
        else if (name == "Meadow") Scatter(900, 150, (mm, p) => { if (Terrain.Noise(p.X * 0.05f, p.Y * 0.05f, t.Seed + 85) > 0.15f) Flowers(mm, p, 0.9f, r); });
        // Rock breaks out where the ground is steep, so crests, banks and gully sides can be seen from the line.
        float steep = name is "Badlands" or "Highlands" or "Hills" or "Desert" or "Tundra" ? 0.2f : 0.32f;
        Scatter(3200, 160, (mm, p) =>
        {
            if (t.Gradient(p).Length() < steep) return;
            var stone = name is "Badlands" or "Desert" ? new Color(172, 128, 88) : new Color(132, 128, 118);
            mm.Tag = Vector2.Zero;
            mm.Blob(On(p), new Vector3(0.6f + r.NextSingle() * 0.7f, 0.45f + r.NextSingle() * 0.5f, 0.6f + r.NextSingle() * 0.5f), Jitter(stone, r, 0.15f), r, 0.4f);
        });
        if (name is "Meadow" or "Farmland" or "Hills" or "Highlands" or "Tundra" or "Steppe")
            for (int i = 0; i < 14; i++) // outcrops: a few big stones heaped where the rock shows through
            {
                var c = new Vector2(r.NextSingle() * 2 - 1, r.NextSingle() * 2 - 1) * 150;
                if (!Free(c) || MathF.Abs(c.X) < 100 && MathF.Abs(c.Y) < 100) continue;
                for (int k = 3 + r.Next(5); k > 0; k--)
                {
                    var q = c + new Vector2(r.NextSingle() - 0.5f, r.NextSingle() - 0.5f) * 9;
                    At(q).Tag = Vector2.Zero;
                    At(q).Blob(On(q), new Vector3(1.2f + r.NextSingle() * 1.8f, 0.9f + r.NextSingle() * 1.6f, 1.2f + r.NextSingle() * 1.4f), Jitter(new Color(128, 126, 116), r, 0.14f), r, 0.4f);
                }
            }
        foreach (var part in tiles48.Values)
        {
            int start = m.V.Count;
            m.Append(part);
            if (m.V.Count > start) AddTile(m, start);
        }
    }
}
