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
        float u = p.X * c + p.Y * s + 22 * Terrain.Noise(p.Y * 0.016f, p.X * 0.016f, t.Seed + 81), v = p.Y * c - p.X * s + 17 * Terrain.Noise(p.X * 0.014f, p.Y * 0.014f, t.Seed + 89);
        int row = (int)MathF.Floor(v / 34);
        float wide = 38 + (uint)Rng.Mix(t.Seed, row) % 34; // every strip its own width
        float along = (u + row * 23) / wide;
        int col = (int)MathF.Floor(along);
        float edge = MathF.Min(MathF.Min(v - row * 34, (row + 1) * 34 - v), MathF.Min(along - col, col + 1 - along) * wide);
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
            if (kind < 3) crop *= 1 + 0.09f * MathF.Sin((kind == 1 ? p.X : p.Y) * 2.4f); // furrows
            c = Vector3.Lerp(c, crop * (1 + 0.1f * n), 0.8f * Smooth(0.4f, 2.2f, edge));
        }
        else if (t.Params.Name == "Marsh" && Pool(p) is > 0 and var wet) c = Vector3.Lerp(c, new Vector3(0.2f, 0.33f, 0.4f), 0.8f * wet); // standing water
        else if (t.Params.Name == "Forest") c = Vector3.Lerp(c, new Vector3(0.3f, 0.27f, 0.15f), 0.35f * Smooth(-0.1f, 0.35f, Terrain.Noise(p.X * 0.06f, p.Y * 0.06f, t.Seed + 82))); // leaf litter
        else if (t.Params.Name == "Steppe") c = Vector3.Lerp(c, new Vector3(0.68f, 0.6f, 0.32f), 0.65f + 0.08f * n); // sun-cured grass
        var grad = t.Gradient(p);
        if (t.Params.Name is "Meadow" or "Hills" or "Highlands" or "Steppe" or "Tundra" or "Forest" or "Taiga" or "Coast")
        {
            // drifts of longer, darker grass, dry straw and bare earth, each with a ragged edge
            float ragged = 0.35f * Terrain.Noise(p.X * 0.21f, p.Y * 0.21f, t.Seed + 93);
            c = Vector3.Lerp(c, c * new Vector3(0.84f, 0.91f, 0.8f), Smooth(0.06f, 0.34f, Terrain.Noise(p.X * 0.047f, p.Y * 0.047f, t.Seed + 92) + ragged));
            c = Vector3.Lerp(c, new Vector3(0.66f, 0.6f, 0.34f), 0.35f * Smooth(0.12f, 0.4f, Terrain.Noise(p.X * 0.039f, p.Y * 0.039f, t.Seed + 94) + ragged));
            c = Vector3.Lerp(c, new Vector3(0.5f, 0.4f, 0.28f), 0.35f * Smooth(0.24f, 0.5f, Terrain.Noise(p.X * 0.071f, p.Y * 0.071f, t.Seed + 95) + ragged));
        }
        if (t.Layout is FieldLayout.Ridge or FieldLayout.TwoHills or FieldLayout.Pass && t.Params.Name is not ("Desert" or "Badlands"))
        {
            // the landform that names the field: stony brown flanks and a pale crest
            c = Vector3.Lerp(c, new Vector3(0.45f, 0.38f, 0.28f), 0.7f * Smooth(0.1f, 0.28f, grad.Length()));
            c = Vector3.Lerp(c, new Vector3(0.74f, 0.7f, 0.44f), 0.55f * Smooth(4, 8, t.Height(p)) * (1 - Smooth(0.08f, 0.18f, grad.Length())));
        }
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

    Color RockColour() => t.Params.Name is "Desert" or "Oasis" ? new Color(186, 148, 104) : t.Params.Name == "Badlands" ? new Color(164, 104, 76) : new Color(150, 146, 132);

    /// One thing in a yard.
    void Yard(Mesh m, Vector2 p, Random r)
    {
        var b = new Vector3(p.X, t.Height(p), p.Y);
        float yaw = r.NextSingle() * MathF.Tau;
        var ax = new Vector3(MathF.Cos(yaw), 0, MathF.Sin(yaw));
        var az = new Vector3(-ax.Z, 0, ax.X);
        var wood = new Color(116, 84, 54);
        m.Tag = Vector2.Zero;
        switch (r.Next(4))
        {
            case 0: // a vegetable bed: ridges of earth with greens
                for (int row = -2; row <= 2; row++)
                {
                    var c = b + az * (row * 0.55f);
                    m.Box(c - Vector3.Up * 0.15f, 2.6f, 0.34f, 0.27f, yaw, new Color(94, 66, 44));
                    for (int i = -3; i <= 3; i++) m.Blob(c + ax * (i * 0.36f) + Vector3.Up * 0.18f, new Vector3(0.14f, 0.14f, 0.14f), Jitter(new Color(86, 132, 54), r, 0.2f), r, 0.3f);
                }
                break;
            case 1: // a woodpile
                for (int row = 0; row < 3; row++)
                    for (int i = row; i < 5 - row; i++)
                        m.Box(b + ax * ((i - 2) * 0.3f + row * 0.02f) + Vector3.Up * (row * 0.24f), 0.26f, 1.2f, 0.25f, yaw, Jitter(wood, r, 0.2f));
                break;
            case 2: // a haystack
                m.Frustum(b, b + Vector3.Up * 0.9f, 1.15f, 0.95f, 8, Jitter(new Color(196, 164, 82), r, 0.1f), r, false);
                m.Frustum(b + Vector3.Up * 0.9f, b + Vector3.Up * 2.1f, 0.98f, 0.06f, 8, Jitter(new Color(176, 144, 70), r, 0.1f), r, false);
                break;
            default: // barrels
                for (int i = 0, n = 2 + r.Next(2); i < n; i++)
                {
                    var c = b + ax * (i * 0.65f) + az * (r.NextSingle() * 0.3f);
                    m.Frustum(c, c + Vector3.Up * 0.8f, 0.3f, 0.26f, 8, Jitter(wood, r, 0.15f), r, true);
                }
                break;
        }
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
        if (name == "Farmland") Scatter(9000, 170, (mm, p) => { if (PlotAt(p).Edge < 1.1f && Terrain.Noise(p.X * 0.04f, p.Y * 0.04f, t.Seed + 90) > 0) Shrub(mm, On(p), 0.45f + r.NextSingle() * 0.3f, 0.2f, r); }); // hedge banks between plots
        if (name == "Marsh") Scatter(9000, 140, (mm, p) => { if (Pool(p) > 0.02f && Pool(p) < 0.6f) ReedClump(mm, On(p), 0.7f + r.NextSingle() * 0.5f, r); });
        else if (name == "Steppe") Scatter(3200, 160, (mm, p) => { if (Terrain.Noise(p.X * 0.045f, p.Y * 0.045f, t.Seed + 84) > 0.05f) DryGrass(mm, On(p), 0.6f + r.NextSingle() * 0.6f, r); });
        else if (name == "Highlands") Scatter(2600, 160, (mm, p) => { if (Terrain.Noise(p.X * 0.05f, p.Y * 0.05f, t.Seed + 88) > 0) Heath(mm, On(p), 0.7f + r.NextSingle() * 0.5f, r); });
        else if (name == "Forest") Scatter(1400, 160, (mm, p) => { if (r.Next(3) == 0) Bush(mm, On(p), 0.4f + r.NextSingle() * 0.4f, r); else { mm.Tag = new Vector2(0.15f, 1); Blades(mm, On(p), 1, 6, 0.6f, 0.12f, 0.55f, new Color(52, 84, 40), new Color(104, 134, 62), r); } });
        else if (name == "Meadow") Scatter(900, 150, (mm, p) => { if (Terrain.Noise(p.X * 0.05f, p.Y * 0.05f, t.Seed + 85) > 0.15f) Flowers(mm, p, 0.9f, r); });
        // Rock breaks out where the ground is steep, so crests, banks and gully sides can be seen from the line.
        float steep = name is "Badlands" or "Highlands" or "Hills" or "Desert" or "Tundra" ? 0.2f : 0.32f;
        Scatter(3200, 160, (mm, p) =>
        {
            if (t.Layout is FieldLayout.Pass or FieldLayout.TwoHills or FieldLayout.Ridge && t.Height(p) > 5 && t.Gradient(p).Length() > 0.2f && r.Next(9) == 0) // crags on the flanks that make the layout
            {
                var downhill = t.Gradient(p);
                FieldProps3D.Emit(mm, "crag", On(p), MathF.Atan2(downhill.X, -downhill.Y), new Vector3(1.3f + r.NextSingle() * 0.9f, 0.9f + r.NextSingle() * 0.7f, 1 + r.NextSingle() * 0.6f), Jitter(RockColour(), r, 0.1f), new Color(184, 180, 166), new Color(126, 120, 106));
            }
            if (t.Gradient(p).Length() < steep) return;
            var stone = name is "Badlands" or "Desert" ? new Color(172, 128, 88) : new Color(150, 146, 132);
            mm.Tag = Vector2.Zero;
            mm.Blob(On(p), new Vector3(0.6f + r.NextSingle() * 0.7f, 0.45f + r.NextSingle() * 0.5f, 0.6f + r.NextSingle() * 0.5f), Jitter(stone, r, 0.15f), r, 0.4f);
        });
        Mesh mm_;
        if (name is "Meadow" or "Farmland" or "Hills" or "Highlands" or "Tundra" or "Steppe" or "Desert" or "Badlands")
            for (int i = 0; i < 14; i++) // outcrops: a few big stones heaped where the rock shows through
            {
                var c = new Vector2(r.NextSingle() * 2 - 1, r.NextSingle() * 2 - 1) * 150;
                if (!Free(c) || MathF.Abs(c.X) < 100) continue; // out on the flanks: nothing here stops a man
                mm_ = At(c); mm_.Tag = Vector2.Zero;
                FieldProps3D.Emit(mm_, "outcrop", On(c), r.NextSingle() * 6.28f, Vector3.One * (0.8f + r.NextSingle() * 0.8f), Jitter(RockColour(), r, 0.1f));
            }
        Landmarks();
        // Features the size of a company in the open countries, so the middle distance is not one flat sheet.
        if (name is "Desert" or "Steppe" or "Tundra" or "Coast" or "Badlands" or "Hills")
            for (int i = 0; i < 70; i++)
            {
                var c = new Vector2(r.NextSingle() * 2 - 1, r.NextSingle() * 2 - 1) * 165;
                if (!Free(c)) continue;
                int what = r.Next(4);
                var along = Vector2.Normalize(new Vector2(r.NextSingle() - 0.5f, r.NextSingle() - 0.5f));
                for (int k = 10 + r.Next(18); k > 0; k--)
                {
                    var q = c + along * (r.NextSingle() - 0.5f) * 20 + new Vector2(r.NextSingle() - 0.5f, r.NextSingle() - 0.5f) * 6;
                    if (!Free(q)) continue;
                    var mm = At(q);
                    var b = On(q);
                    float s = 0.7f + r.NextSingle() * 0.8f;
                    if (name == "Desert") { if (what == 0) Rock(mm, b, s * 1.1f, r); else if (what == 1) Shrub(mm, b, s, 1, r); else DryGrass(mm, b, s * 1.4f, r); }
                    else if (name == "Badlands") { if (what < 2) Shrub(mm, b, s, 1, r); else if (r.Next(14) == 0) DeadTree(mm, b, s, r); else DryGrass(mm, b, s * 0.8f, r); }
                    else if (name == "Steppe") { if (what == 0 && r.Next(4) == 0) Rock(mm, b, s * 0.8f, r); else DryGrass(mm, b, s * 1.7f, r); }
                    else if (name == "Coast") { if (what == 0) Rock(mm, b, s * 0.8f, r); else Marram(mm, b, s * 1.3f, 0.3f, r); }
                    else if (name == "Tundra")
                    {
                        mm.Tag = Vector2.Zero;
                        if (what < 2) { if (r.Next(5) == 0) FieldProps3D.Emit(mm, "drift", b, 0.5f + r.NextSingle() * 0.5f, new Vector3(1, 0.9f, 1) * s * 0.8f, new Color(214, 224, 234), new Color(238, 243, 248)); }
                        else Rock(mm, b, s, r);
                    }
                    else if (what == 0) Rock(mm, b, s, r);
                    else if (what == 1) DryGrass(mm, b, s, r); else Shrub(mm, b, s * 0.8f, 0.5f, r);
                }
            }
        // What a player remembers a field by: a few large things to a country, out on the flanks where no line forms.
        void Landmarks()
        {
            void Put(string prop, int count, float min, float max, Color main, Color? top = null, Color? shade = null, bool flat = false)
            {
                for (int n = 0, tries = 0; n < count && tries < 200; tries++)
                {
                    var p = new Vector2((r.Next(2) * 2 - 1) * (62 + r.NextSingle() * 55), (r.NextSingle() * 2 - 1) * 90);
                    if (!Free(p) || t.Gradient(p).Length() > (flat ? 0.1f : 0.25f)) continue;
                    n++;
                    var mm = At(p);
                    mm.Tag = Vector2.Zero;
                    FieldProps3D.Emit(mm, prop, On(p), r.NextSingle() * 6.28f, Vector3.One * (min + r.NextSingle() * (max - min)) * (prop is "pool" or "drift" or "bones" ? 1 : 1.7f), main, top, shade);
                }
            }
            var stone = RockColour();
            var bank = new Color(92, 78, 52);
            switch (name)
            {
                case "Desert": Put("ruin", 2, 1, 1.5f, new Color(196, 160, 112)); Put("bones", 3, 1.2f, 2.2f, stone); Put("crag", 3, 0.8f, 1.3f, stone); break;
                case "Badlands": Put("crag", 6, 0.8f, 1.5f, stone); Put("bones", 2, 1, 1.8f, stone); break;
                case "Steppe": Put("kurgan", 3, 0.8f, 1.2f, new Color(142, 140, 128), new Color(150, 140, 74), new Color(136, 130, 66)); Put("cairn", 2, 1, 1.5f, stone); break;
                case "Tundra": Put("pool", 7, 0.9f, 2, stone, null, new Color(226, 232, 238), true); Put("cairn", 3, 1, 1.4f, stone); Put("drift", 14, 1, 2, new Color(214, 224, 234), new Color(238, 243, 248)); break;
                case "Marsh": Put("pool", 26, 0.7f, 2.2f, stone, null, bank, true); break;
                case "Highlands": Put("cairn", 3, 1.1f, 1.6f, stone); Put("crag", 4, 0.8f, 1.4f, stone); Put("ruin", 1, 1, 1.3f, stone); break;
                case "Hills": Put("cairn", 2, 1, 1.4f, stone); Put("crag", 3, 0.7f, 1.2f, stone); break;
                case "Meadow": if (r.Next(2) == 0) Put("ruin", 1, 0.9f, 1.2f, new Color(150, 144, 130)); break;
                case "Coast": Put("crag", 4, 0.6f, 1.1f, stone); break;
            }
        }

        // Yards round the houses: a vegetable bed, a woodpile, a haystack, barrels, so a village is lived in.
        if (t.Wall == null)
            foreach (var h in t.Foliage)
            {
                if (h.Kind != FoliageKind.House) continue;
                for (int k = 2 + r.Next(3); k > 0; k--)
                {
                    float a = r.NextSingle() * MathF.Tau;
                    var q = h.Pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (4.2f + r.NextSingle() * 2.5f) * MathF.Max(1, h.Scale);
                    if (Free(q) && !t.Foliage.Any(o => o.Kind == FoliageKind.House && Vector2.Distance(o.Pos, q) < 3.8f)) Yard(At(q), q, r);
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
