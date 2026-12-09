namespace Ironfield;

/// A man's body: how tall he stands and how he is built. Drawing only: the sim keeps the troop's numbers (a Skar's
/// bulk is still his troop's), so replays are untouched. Every man has his own, rolled from the people he was born among
/// and his seed (`Born`); the captain's comes from the creator's sliders read against his people's norm (`FromSliders`);
/// a lord's is rolled once from his house and kept. Carried packed in `Look.Build` (-1: roll it from the man's seed).
public readonly record struct Physique(float Height, float Breadth, float Heft)
{
    /// The plain man every mesh is made for: 1 in each.
    public static readonly Physique Plain = new(1, 1, 1);

    /// A people's norm: mean height (1 = a man of the common sort), how far one man strays from it (one sigma),
    /// and how broad in the shoulder and how heavy in the trunk and limbs they run.
    public readonly record struct Norm(float Height, float Spread, float Breadth, float Heft);

    /// The Skar stand a head over other men and are built to match; the steppe breeds compact riders, the south rangy men.
    public static Norm NormOf(string culture) => BaseOf(culture) switch
    {
        "northern" => new(1.21f, 0.075f, 1.10f, 1.10f),
        "steppe" => new(0.97f, 0.055f, 1.03f, 0.98f),
        "southern" => new(1.00f, 0.065f, 0.96f, 0.94f),
        "azure" => new(1.02f, 0.065f, 1.02f, 1.03f),
        "crimson" => new(0.99f, 0.065f, 0.99f, 0.98f),
        "league" => new(1.00f, 0.065f, 1.00f, 1.02f),
        "order" => new(1.01f, 0.065f, 1.01f, 1.00f),
        _ => new(1.00f, 0.070f, 1.00f, 1.00f),
    };

    /// "northern_taiga" -> "northern".
    static string BaseOf(string culture) => culture.Contains('_') ? culture[..culture.IndexOf('_')] : culture;

    /// The people a troop's men are born among: an outlaw band's home, else its culture.
    public static string PeopleOf(UnitType t) => t.Culture == "bandit" ? Campaign.OutlawHome(t.Id) ?? "common" : t.Culture;

    /// About one standard normal draw (the sum of three hashes, within +-3).
    static float Normal(int seed, int salt)
    {
        float s = 0;
        for (int i = 0; i < 3; i++) s += Ease.Hash(seed * (131 + salt * 17) + i * 7919 + salt * 104729);
        return (s - 1.5f) * 2f;
    }

    /// One man of this people, rolled from his seed: tall or short about his people's norm, broad and heavy apart from it
    /// (a broad man tends to be a heavy one). A woman stands a little shorter.
    public static Physique Born(string culture, int seed, bool woman = false)
    {
        var n = NormOf(culture);
        float heft = n.Heft + 0.10f * Normal(seed, 2);
        float breadth = n.Breadth + 0.065f * (0.6f * Normal(seed, 2) + 0.8f * Normal(seed, 3));
        float height = (n.Height + n.Spread * Math.Clamp(Normal(seed, 1), -2.5f, 2.5f)) * (woman ? 0.955f : 1f);
        return Clamp(new(height, breadth, heft));
    }

    /// The creator's sliders (0..1 each, 0.5 = the people's average) read against the people you were born among.
    public static Physique FromSliders(string culture, float height, float breadth, float heft, bool woman = false)
    {
        var n = NormOf(culture);
        return Clamp(new((n.Height + (height - 0.5f) * 2f * 2.4f * n.Spread) * (woman ? 0.955f : 1f), n.Breadth + (breadth - 0.5f) * 2f * 0.12f, n.Heft + (heft - 0.5f) * 2f * 0.2f));
    }

    public static Physique FromSliders(string culture, CaptainLook l, bool woman = false) => FromSliders(culture, l.Height, l.Breadth, l.Heft, woman);

    // Packing: ten bits each over these ranges.
    const float HMin = 0.70f, HMax = 1.50f, BMin = 0.70f, BMax = 1.40f, WMin = 0.60f, WMax = 1.50f;

    static Physique Clamp(Physique p) => new(Math.Clamp(p.Height, HMin, HMax), Math.Clamp(p.Breadth, BMin, BMax), Math.Clamp(p.Heft, WMin, WMax));

    static int Q(float v, float min, float max) => (int)MathF.Round(Math.Clamp((v - min) / (max - min), 0, 1) * 1023);
    static float D(int q, float min, float max) => min + (q & 1023) / 1023f * (max - min);

    public int Pack() => Q(Height, HMin, HMax) | Q(Breadth, BMin, BMax) << 10 | Q(Heft, WMin, WMax) << 20;
    public static Physique Unpack(int code) => code < 0 ? Plain : new(D(code, HMin, HMax), D(code >> 10, BMin, BMax), D(code >> 20, WMin, WMax));

    /// The body a look carries (its own, else the plain one).
    public static Physique Of(Look look) => look.Face == "man" && look.Build >= 0 ? Unpack(look.Build) : Plain;

    /// The body of one man in battle: his look's if it carries one (the captain, a lord), else rolled from his people and
    /// his seed (kept on the unit, so a named man is the same man every battle). Creatures are plain.
    public static Physique Of(Unit u, Look look)
    {
        if (look.Face != "man") return Plain;
        if (look.Build >= 0) return Unpack(look.Build);
        int code = u.RenderBuild;
        if (code < 0) u.RenderBuild = code = Born(PeopleOf(u.Type), Variety.Seed(u) * 31 + 5, look.Woman).Pack(); // one int: safe from several drawing threads
        return Unpack(code);
    }

    /// How tall a unit is drawn beside a plain man (times the puppet's Scale): a man by his body (his troop's own size, less
    /// what a Skar's bulk adds to it for the sim: his people's height already draws him big); a creature by its kind, a
    /// little more or less from one to the next.
    public static float DrawnSize(Unit u, Look look)
    {
        var t = u.Type;
        if (look.Face == "man") return t.Size / (1 + (t.Bulk - 1) * 0.35f) * Of(u, look).Height;
        return t.Size * (u.IsPlayer ? 1 : 0.95f + 0.1f * Ease.Hash(Variety.Seed(u) * 31 + 5));
    }

    /// The height in metres a plain man of 1 stands (for the creator's readout).
    public const float Metres = 1.78f;
}
