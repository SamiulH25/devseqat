using System.Text.Json;
using Microsoft.Xna.Framework;

namespace Ironfield;

/// The buildings of the map's places, modelled in Blender (tools/blender/place_models.py -> Data/meshes/places.bin + places.json): a few
/// variants of each people's house, chimneys, tower caps ... A vertex's slot says how the game colours it: every slot but `Fix` takes the
/// colour its `Palette` gives it times the grey the model carries (baked occlusion and mottling; 200 = a tone of 1); `Fix` carries its own.
/// A house is a `body` (walls, z 0..H) and a `roof` (its foot at the eaves) so a people's own pitch and a lot's own size stretch it.
/// Drawing only.
static class PlaceKit3D
{
    public const byte Fix = 0, Wall = 1, Roof = 2, Wood = 3, Stone = 4, Door = 5, Glass = 6, Cap = 7, Mason = 8;
    public const int Slots = 9;

    /// What a slot is coloured and tagged with when a model is laid (the tag is the world shader's: windows glow at night, masonry shows courses).
    public sealed class Palette
    {
        public readonly Vector3[] C = new Vector3[Slots];
        public readonly Vector2[] Tag = new Vector2[Slots];
        public Palette Set(byte slot, Color c, Vector2? tag = null) { C[slot] = c.ToVector3(); Tag[slot] = tag ?? Vector2.Zero; return this; }
    }

    /// One house model: its size when drawn, how far its roof rises, and what it is for (`tags`).
    public sealed class House
    {
        public string Name = "", Kind = "";
        public float W, D, H, Rise;
        public string[] Tags = Array.Empty<string>();
        internal MeshKit3D.Vert[] Body = Array.Empty<MeshKit3D.Vert>(), Top = Array.Empty<MeshKit3D.Vert>();
    }

    sealed class Named { public string Name = ""; }
    sealed class TowerInfo { public float Height = 5; }
    sealed class Info { public List<House> Houses = new(); public List<Named> Chimneys = new(); public TowerInfo Tower = new(); }

    sealed record Data(Dictionary<string, House[]> Houses, MeshKit3D.Vert[][] Chimneys, Dictionary<string, MeshKit3D.Vert[]> Parts, float TowerHeight);

    static readonly Lazy<Data> Pack = new(Load);

    static Data Load()
    {
        var houses = new Dictionary<string, House[]>();
        var chimneys = Array.Empty<MeshKit3D.Vert[]>();
        var all = new Dictionary<string, MeshKit3D.Vert[]>();
        float towerH = 5;
        foreach (var dir in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
        {
            string bin = Path.Combine(dir, "Data", "meshes", "places.bin"), json = Path.Combine(dir, "Data", "meshes", "places.json");
            if (!File.Exists(bin) || !File.Exists(json)) continue;
            var parts = MeshKit3D.LoadPack(bin).Parts;
            var info = JsonSerializer.Deserialize<Info>(File.ReadAllText(json), new JsonSerializerOptions { IncludeFields = true, PropertyNameCaseInsensitive = true })!;
            foreach (var h in info.Houses)
            {
                if (!parts.TryGetValue(h.Name + "_body", out var body) || !parts.TryGetValue(h.Name + "_roof", out var top)) continue;
                h.Body = body; h.Top = top;
            }
            foreach (var g in info.Houses.Where(h => h.Body.Length > 0).GroupBy(h => h.Kind)) houses[g.Key] = g.ToArray();
            chimneys = info.Chimneys.Where(c => parts.ContainsKey(c.Name)).Select(c => parts[c.Name]).ToArray();
            all = new Dictionary<string, MeshKit3D.Vert[]>(parts);
            towerH = info.Tower.Height;
            break;
        }
        return new Data(houses, chimneys, all, towerH);
    }

    /// The model of `kind` nearest a w x d house h to the eaves (one of the near ones, by `r`), preferring those tagged `tag`; null if the pack
    /// holds none (the code-built house stands in) or none is within reach of that size.
    public static House? Pick(string kind, float w, float d, float h, Random r, string? tag = null)
    {
        if (!Pack.Value.Houses.TryGetValue(kind, out var all)) return null;
        var pool = tag != null && all.Any(v => v.Tags.Contains(tag)) ? all.Where(v => v.Tags.Contains(tag)).ToArray() : all;
        float Score(House v) => MathF.Abs(MathF.Log(w / v.W)) + MathF.Abs(MathF.Log(d / v.D)) + 0.8f * MathF.Abs(MathF.Log(h / v.H));
        float best = pool.Min(Score);
        if (best > 1.1f) return null;
        var near = pool.Where(v => Score(v) <= best + 0.12f).ToArray();
        return near[r.Next(near.Length)];
    }

    /// A named part of the pack (a tower's shaft, a wall tile ...), or null.
    public static MeshKit3D.Vert[]? Part(string name) => Pack.Value.Parts.GetValueOrDefault(name);

    /// The height a tower shaft was modelled at (the game stretches it to the tower's own).
    public static float TowerHeight => Pack.Value.TowerHeight;

    /// How many chimney models the pack holds.
    public static int Chimneys => Pack.Value.Chimneys.Length;

    /// Lay a part: its model axes (x along `ax`, y up, z along `az`) stretched by `scale` about `at`.
    /// `taper` draws a part in toward its top (a kasbah tower): the share of its width lost by `modelH`, the part's own height.
    public static void Lay(World.Mesh m, MeshKit3D.Vert[] verts, Vector3 at, Vector3 ax, Vector3 az, Vector3 scale, Palette pal, float taper = 0, float modelH = 1)
    {
        var inv = new Vector3(1 / scale.X, 1 / scale.Y, 1 / scale.Z);
        foreach (ref readonly var v in verts.AsSpan())
        {
            var l = v.Pos * scale;
            if (taper != 0) { float f = 1 - taper * Math.Clamp(v.Pos.Y / modelH, 0, 1); l.X *= f; l.Z *= f; }
            var n = Vector3.Normalize(v.Norm * inv);
            int slot = Math.Min((int)v.MatId, Slots - 1);
            var raw = new Vector3(v.R, v.G, v.B) / 200f;
            var c = slot == Fix ? raw : pal.C[slot] * raw;
            m.Raw(at + ax * l.X + Vector3.Up * l.Y + az * l.Z, ax * n.X + Vector3.Up * n.Y + az * n.Z,
                  new Color(Vector3.Clamp(c, Vector3.Zero, Vector3.One)), pal.Tag[slot]);
        }
    }

    /// Lay chimney model `pick` standing on `at`, `width` across and `height` tall (the model is about 1 x 1.05).
    public static void LayChimney(World.Mesh m, int pick, Vector3 at, Vector3 ax, Vector3 az, float width, float height, Palette pal)
    {
        var parts = Pack.Value.Chimneys;
        if (parts.Length == 0) return;
        Lay(m, parts[pick % parts.Length], at, ax, az, new Vector3(width, height / 1.05f, width), pal);
    }
}
