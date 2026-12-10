using Microsoft.Xna.Framework;

namespace Ironfield;

/// MeshKit3D: people. The heads and hair of men and women, and what women wear: the men's armour and clothes cut to a woman's
/// figure when first worn (narrower shoulders, waist, bust, hips), and gowns, which are parts of their own.
sealed partial class MeshKit3D
{
    /// One sex's face parts: heads by jaw, noses, brows, eyelids (half down, shut), hair by cut, what of each cut shows under a helm, a ruler's circlet.
    public sealed record FaceSet(Vert[][] Head, Vert[][] Nose, Vert[][] Brow, Vert[][] Lid, Vert[][] Hair, Vert[][] Under, Vert[] Crown);

    static readonly FaceSet NoFaces = new(new Vert[3][], new Vert[3][], new Vert[3][], new[] { Array.Empty<Vert>(), Array.Empty<Vert>() }, new Vert[Variety.Cuts][], new Vert[Variety.Cuts][], Array.Empty<Vert>());
    public FaceSet Men = NoFaces, Women = NoFaces;
    public Vert[][] BeardStyle = Array.Empty<Vert[]>(), ScarStyle = Array.Empty<Vert[]>();
    /// Whether the pack has the modular heads (else each man draws his plain whole one).
    public bool HasFaces => Men.Head[1] is { Length: > 0 };

    void LoadPeople()
    {
        var None = Array.Empty<Vert>();
        FaceSet Set(string s)
        {
            Vert[] P(string kind, string name) => Get($"{kind}_{s}{name}") is { Length: > 0 } v ? v : Get($"{kind}_{name}");
            return new FaceSet(new[] { P("head", "broad"), P("head", "plain"), P("head", "narrow") }, new[] { P("nose", "short"), P("nose", "plain"), P("nose", "long") },
                new[] { P("brow", "fine"), P("brow", "plain"), P("brow", "heavy") }, new[] { P("lid", "half"), P("lid", "shut") },
                new[] { P("hair", "short"), P("hair", "long"), P("hair", "tied"), P("hair", "cropped"), P("hair", "bald_fringe"), P("hair", "mane"), P("hair", "braids") },
                new[] { None, P("hair", "long_under"), None, None, None, P("hair", "mane_under"), P("hair", "braids_under") }, s == "" ? Get("crown") : Get("crown_f"));
        }
        Men = Set("");
        Women = Set("f_");
        BeardStyle = new[] { Array.Empty<Vert>(), Get("beard_full"), Get("beard_moustache"), Get("beard_forked"), Get("beard_braided") };
        ScarStyle = new[] { Array.Empty<Vert>(), Get("scar_brow"), Get("scar_cheek") };
        // Cut now, so they are in the GPU atlas with the rest.
        foreach (var name in Parts.Keys.Where(k => k.StartsWith("chest_") || k.StartsWith("shld_") || k.StartsWith("belt_") || k.StartsWith("skirt_")).ToList())
            if (name is not ("chest_gown" or "skirt_gown" or "belt_girdle" or "chest_bones")) Parts["w:" + name] = Cut(Parts[name]);
    }

    /// A body part as a man or a woman wears it.
    Vert[] Worn(string key, bool woman) => key.Length == 0 ? Array.Empty<Vert>() : woman && Parts.TryGetValue("w:" + key, out var v) ? v : Get(key);

    /// What a gown changes of an outfit: a fitted bodice for the north and west, the people's own coat kept in the south and on the
    /// steppe, the skirt to the ground either way; only fur stays on the shoulders.
    static (string Chest, string Shld, string Belt, string Skirt, bool Tabard) GownLayers(string body, string chest, string shld, string belt) => body switch
    {
        "jubbah" => (chest, shld, "belt_girdle", "skirt_gown", false),
        "deel" or "deel_fur" => (chest, "shld_fur_collar", "belt_girdle", "skirt_gown", false),
        _ => ("chest_gown", shld is "shld_fur_mantle" or "shld_fur_collar" ? "shld_fur_mantle" : "", "belt_girdle", "skirt_gown", false),
    };

    static float Bump(float d, float s) => MathF.Exp(-d * d / (2 * s * s));

    /// A point of a man's garment on a woman's body (body space, before the torso's scale).
    static Vector3 Figure(Vector3 p)
    {
        float y = p.Y, shoulder = Math.Clamp((y - 1.10f) / 0.2f, 0, 1), hip = Math.Clamp((0.90f - y) / 0.12f, 0, 1);
        float kx = MathHelper.Lerp(0.96f, 0.885f, shoulder) - 0.20f * Bump(y - 0.955f, 0.085f) * (1 - hip * 0.6f) + 0.04f * hip;
        float kz = 0.95f - 0.13f * Bump(y - 0.955f, 0.08f) - 0.06f * shoulder + 0.05f * hip;
        float bust = p.Z > 0.02f ? 0.040f * Bump(MathF.Abs(p.X) - 0.082f, 0.055f) * Bump(y - 1.13f, 0.06f) * Math.Clamp((p.Z - 0.02f) / 0.06f, 0, 1) : 0;
        return new Vector3(p.X * kx, y, p.Z * kz + bust);
    }

    static Vert[] Cut(Vert[] src)
    {
        var dst = new Vert[src.Length];
        for (int i = 0; i + 2 < src.Length; i += 3)
        {
            Vector3 a = src[i].Pos, b = src[i + 1].Pos, c = src[i + 2].Pos, fa = Figure(a), fb = Figure(b), fc = Figure(c);
            Vector3 was = Vector3.Cross(b - a, c - a), now = Vector3.Cross(fb - fa, fc - fa);
            // Each normal leans as its face did: flat faces stay flat, rounded ones round.
            var lean = was.LengthSquared() > 1e-14f && now.LengthSquared() > 1e-14f ? Vector3.Normalize(now) - Vector3.Normalize(was) : Vector3.Zero;
            for (int k = 0; k < 3; k++)
            {
                ref readonly var v = ref src[i + k];
                var n = v.Norm + lean;
                dst[i + k] = new Vert(k == 0 ? fa : k == 1 ? fb : fc, n.LengthSquared() > 1e-6f ? Vector3.Normalize(n) : v.Norm, v.U, v.V, v.R, v.G, v.B, v.MatId);
            }
        }
        return dst;
    }
}
