namespace Ironfield;

/// What a standard is made of besides its design (docs/pre-demo/BANNERS.md BN3): cloths, hems, poles, finials, cords, tails, bells and
/// trophies. A part with an `Earn` id is earned in play (`Campaign.BannerEarned`); `How` says by what.
public sealed record BannerPart(string Id, string Name, string Earn = "", string How = "");

/// A cloth: how it hangs, the size of its picture in art pixels, its size in the field in metres, and where there is cloth
/// (u along the fly from the pole, v across it; for one hung from a bar, u across and v down).
public sealed record BannerCloth(string Id, string Name, bool Bar, int W, int H, float Wide, float High, Func<float, float, bool> In, bool Tube = false);

public static class BannerParts
{
    static float Fr(float x) => x - MathF.Floor(x);
    static float N(float x) { x = MathF.Sin(x * 127.1f) * 437.5f; return Fr(x); }
    /// A ragged edge: how far in it is bitten at `t`.
    static float Rag(float t, float d) => d * (0.35f + 0.65f * N(MathF.Floor(t * 9))) * (0.4f + 0.6f * MathF.Abs(Fr(t * 9) - 0.5f) * 2);

    public static readonly BannerCloth[] ClothList =
    {
        new("square", "SQUARE", false, 64, 56, 1.36f, 1.19f, (u, v) => true),
        new("great", "GREAT SQUARE", false, 80, 64, 1.75f, 1.4f, (u, v) => true),
        new("swallowtail", "SWALLOWTAIL", false, 80, 52, 1.7f, 1.1f, (u, v) => u < 0.68f || MathF.Abs(v - 0.5f) > (u - 0.68f) / 0.32f * 0.42f),
        new("fork", "THREE TAILS", false, 80, 56, 1.7f, 1.19f, (u, v) => u < 0.6f || MathF.Abs(Fr(v * 3) - 0.5f) < (1 - (u - 0.6f) / 0.4f * 0.75f) * 0.5f),
        new("pennon", "PENNON", false, 80, 48, 1.7f, 1.02f, (u, v) => MathF.Abs(v - 0.5f) <= (1 - u) * 0.5f + 0.02f),
        new("long_pennon", "LONG PENNON", false, 112, 36, 2.4f, 0.77f, (u, v) => MathF.Abs(v - 0.5f) <= 0.5f - u * 0.4f),
        new("streamer", "STREAMER", false, 120, 30, 2.6f, 0.65f, (u, v) => MathF.Abs(v - 0.5f + 0.1f * MathF.Sin(u * 12) * u) <= 0.5f - u * 0.38f && (u < 0.7f || MathF.Abs(v - 0.5f) > (u - 0.7f) * 0.3f)),
        new("double_tail", "TWO LONG TAILS", false, 112, 52, 2.3f, 1.07f, (u, v) => u < 0.34f || MathF.Abs(MathF.Abs(v - 0.5f) - 0.3f) < 0.2f - (u - 0.34f) * 0.18f),
        new("flame", "FLAME EDGED", false, 96, 64, 2f, 1.33f, (u, v) => { float c = 1 - 0.12f * MathF.Abs(v - 0.5f); float k = Fr(v * 4 + (u - 0.5f) * 0.5f); return u < c - 0.46f * MathF.Pow(MathF.Abs(k - 0.5f) * 2, 1.1f); }),
        new("scalloped", "SCALLOPED", false, 72, 56, 1.5f, 1.17f, (u, v) => { float k = Fr(v * 4) * 2 - 1; return u < 0.84f + 0.15f * MathF.Sqrt(MathF.Max(0, 1 - k * k)); }),
        new("ragged", "TORN RAG", false, 72, 56, 1.5f, 1.17f, (u, v) => u < 0.98f - Rag(v, 0.45f) && v < 1 - Rag(u + 3, 0.16f)),
        new("schwenkel", "ONE LONG TAIL", false, 104, 56, 2.2f, 1.19f, (u, v) => u < 0.56f || v < 0.3f - (u - 0.56f) * 0.28f),
        new("wing", "WING", false, 88, 64, 1.85f, 1.35f, (u, v) => u < 0.24f || v < 1 - (u - 0.2f) * 0.6f - 0.16f * Fr(u * 4.5f) && v > (u - 0.2f) * 0.12f),
        new("axe_blade", "AXE BLADE", false, 72, 64, 1.5f, 1.33f, (u, v) => { float d = MathF.Abs(v - 0.5f); return d < 0.26f + u * u * 0.26f && u < 1 - (d * d) * 0.9f; }),
        new("triangle", "GUIDON", false, 72, 56, 1.5f, 1.17f, (u, v) => v <= 1 - u),
        new("gonfalon", "GONFALON", true, 64, 96, 1.2f, 1.8f, (u, v) => v < 0.74f || MathF.Abs(Fr(u * 3) - 0.5f) < (1 - (v - 0.74f) / 0.26f * 0.8f) * 0.5f),
        new("gonfalon_point", "POINTED GONFALON", true, 64, 96, 1.2f, 1.8f, (u, v) => v < 0.72f || MathF.Abs(u - 0.5f) < (1 - v) / 0.28f * 0.5f),
        new("gonfalon_swallow", "FORKED GONFALON", true, 64, 96, 1.2f, 1.8f, (u, v) => v < 0.72f || MathF.Abs(u - 0.5f) > (v - 0.72f) / 0.28f * 0.46f),
        new("vexillum", "VEXILLUM", true, 60, 60, 1.2f, 1.2f, (u, v) => true),
        new("tall", "TALL STRIP", true, 40, 120, 0.82f, 2.45f, (u, v) => true),
        new("tall_tongue", "SERPENT TONGUE", true, 44, 120, 0.88f, 2.4f, (u, v) => v < 0.5f || MathF.Abs(MathF.Abs(u - 0.5f) - 0.25f - (v - 0.5f) * 0.12f) < 0.25f - (v - 0.5f) * 0.4f),
        new("shield_cloth", "SHIELD CLOTH", true, 64, 76, 1.25f, 1.48f, (u, v) => v < 0.42f || MathF.Abs(u - 0.5f) <= 0.5f * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow((v - 0.42f) / 0.58f, 2)))),
        new("curtain", "TATTERED CURTAIN", true, 72, 96, 1.35f, 1.8f, (u, v) => v < 0.97f - Rag(u, 0.42f)),
        new("strips", "PRAYER STRIPS", true, 72, 92, 1.35f, 1.72f, (u, v) => v < 0.2f || Fr(u * 5) is > 0.07f and < 0.93f && v < 0.72f + 0.28f * N(MathF.Floor(u * 5) + 2)),
        new("windsock", "WIND DRAKE", false, 112, 44, 2.3f, 0.8f, (u, v) => u < 0.7f || MathF.Abs(Fr(v * 4) - 0.5f) < 0.5f - (u - 0.7f) * 1.5f, true),
    };
    public static readonly BannerPart[] Cloths = ClothList.Select(c => new BannerPart(c.Id, c.Name)).ToArray();
    static readonly Dictionary<string, BannerCloth> clothById = ClothList.ToDictionary(c => c.Id);
    public static BannerCloth Cloth(string id) => clothById.GetValueOrDefault(id) ?? ClothList[0];

    public static readonly BannerPart[] Hems =
    {
        new("none", "NONE"), new("plain", "PLAIN"), new("wide", "WIDE"), new("double", "DOUBLE"), new("checked", "CHECKED"), new("barred", "BARRED"),
        new("stitched", "STITCHED"), new("beaded", "BEADED"), new("toothed", "TOOTHED"), new("shadow", "SHADOWED"), new("gilt", "GILT AND DARK"),
        new("honour", "HONOUR HEM", "battles25", "25 BATTLES IN ONE COMPANY"),
        new("flame_hem", "CRUSADER'S HEM", "order", "A RANK IN A KNIGHT ORDER"),
        new("black_hem", "BLACK HEM", "flame", "THE BLACK FLAME'S PACT"),
    };
    public static readonly BannerPart[] Poles =
    {
        new("ash", "ASH"), new("dark", "BLACK OAK"), new("bound", "IRON BOUND"), new("striped", "STRIPED"), new("bone", "BONE"), new("birch", "BIRCH"),
        new("painted", "PAINTED"), new("chained", "CHAINED"),
        new("gilt", "GILT", "fame", "A COMPANY OF FAME 150"),
        new("black_iron", "BLACK IRON", "flame", "THE BLACK FLAME'S PACT"),
        new("wyrm", "WYVERN SPINE", "wyvern", "SLAY A WYVERN"),
    };
    /// Finials are shapes cut in metal: the id is a banner shape (or "none").
    public static readonly BannerPart[] Finials =
    {
        new("none", "NONE"), new("spear", "SPEAR"), new("circle", "BALL"), new("lozenge", "LOZENGE"), new("cross_greek", "CROSS"), new("cross_flared", "FLARED CROSS"),
        new("cross_double", "PILGRIM CROSS"), new("crescent_up", "CRESCENT"), new("crescent_star", "CRESCENT AND STAR"), new("sun", "SUN"), new("sun_wavy", "BURNING SUN"), new("star8", "STAR"),
        new("star_long", "LONG STAR"), new("eagle", "EAGLE"), new("raven", "RAVEN"), new("horse_head", "HORSE"), new("boar", "BOAR"), new("wolf_head", "WOLF"),
        new("ram_head", "RAM"), new("bull_head", "BULL"), new("stag_head", "STAG"), new("fish", "FISH"), new("pearl_shell", "SHELL"), new("rooster", "COCK"), new("lily", "LILY"),
        new("oak_leaf", "OAK LEAF"), new("hand", "HAND"), new("fist", "FIST"), new("axe_double", "TWIN AXE"), new("trident", "TRIDENT"), new("sword", "SWORD"),
        new("horns", "HORNS"), new("antlers", "ANTLERS"), new("wheel", "WHEEL"), new("lantern", "LANTERN"), new("bell", "BELL"), new("flame", "FLAME"), new("tamga", "CLAN MARK"), new("ashen_sun", "WHEEL SUN"),
        new("skull", "SKULL", "battles10", "10 BATTLES IN ONE COMPANY"),
        new("skull_horned", "HORNED SKULL", "troll", "SLAY A TROLL OR AN OGRE"),
        new("skull_beast", "BEAST SKULL", "bear", "CLEAR A LAIR OR KILL A GREAT BEAST"),
        new("wings", "WYVERN WINGS", "wyvern", "SLAY A WYVERN"),
        new("wyvern", "WYVERN", "legendary", "SLAY A NAMED TERROR OF THE WILD"),
        new("spider", "SPIDER", "spider", "BURN OUT A SPIDERS' NEST"),
        new("crown_mural", "MURAL CROWN", "wall", "TAKE A CASTLE OR A TOWN"),
        new("crown", "CROWN", "crown", "WEAR A CROWN"),
        new("crown_iron", "IRON CROWN", "baron", "HOLD A BARON'S TITLE"),
        new("crown_thorn", "CROWN OF THORNS", "flame", "THE BLACK FLAME'S PACT"),
        new("chalice", "RELIC CHALICE", "relic", "CARRY A RELIC"),
        new("key", "KEY OF A CITY", "wall", "TAKE A CASTLE OR A TOWN"),
        new("helm", "BEATEN LORD'S HELM", "standard", "CAPTURE A LORD'S STANDARD"),
        new("eagle_double", "TWIN EAGLE", "standards3", "CAPTURE THREE STANDARDS"),
        new("sun_face", "FACE OF THE SUN", "order", "A RANK IN A KNIGHT ORDER"),
        new("laurel", "LAUREL", "honours5", "FIVE BATTLE HONOURS ON ONE BANNER"),
        new("eye_rays", "ALL-SEEING EYE", "circle", "A CIRCLE OF MAGES IN YOUR PAY"),
        new("heart_burning", "BURNING HEART", "aura3", "THE THIRD TIER OF VALOUR"),
        new("longship", "SHIP", "sail", "SAIL BETWEEN TWO PORTS"),
        new("skulls_three", "THREE SKULLS", "undead", "BREAK A HOST OF THE DEAD"),
    };
    public static readonly BannerPart[] CordKinds =
    {
        new("none", "NONE"), new("cord", "CORD"), new("tassels", "TASSELS"), new("ribbons", "RIBBONS"), new("long_ribbons", "LONG RIBBONS"), new("chains", "CHAINS"), new("beads", "BEADS"),
        new("gold_cords", "GOLDEN CORDS", "fame", "A COMPANY OF FAME 150"),
        new("verses", "VERSES OF A LEGEND", "verses", "FIVE VERSES IN YOUR LEGEND"),
    };
    public static readonly BannerPart[] TailKinds =
    {
        new("none", "NONE"), new("horse_tail", "HORSE TAIL"), new("two_tails", "TWO HORSE TAILS"), new("feathers", "FEATHERS"), new("foxes", "FOX TAILS"), new("leaves", "GREENERY"), new("fur", "FUR COLLAR"),
        new("three_tails", "THREE TAILS OF A KHAN", "standards3", "CAPTURE THREE STANDARDS"),
        new("wolf_pelt", "WOLF PELT", "wolf", "BREAK A WOLF PACK"),
        new("scalps", "GOBLIN SCALPS", "goblin", "CLEAR A GOBLIN HOLDOUT"),
    };
    public static readonly BannerPart[] BellKinds =
    {
        new("none", "NONE"), new("bells", "BELLS"), new("coins", "COINS"), new("rings", "RINGS"), new("bones", "BONES"),
        new("fangs", "TROLL TEETH", "troll", "SLAY A TROLL OR AN OGRE"),
        new("keys", "KEYS OF TAKEN WALLS", "wall", "TAKE A CASTLE OR A TOWN"),
    };
    public static readonly BannerPart[] Trophies =
    {
        new("strip", "STRIP OF A TAKEN STANDARD", "standard", "CAPTURE A LORD'S STANDARD"),
        new("scale", "WYVERN SCALES", "wyvern", "SLAY A WYVERN"),
        new("hide", "TROLL HIDE", "troll", "SLAY A TROLL OR AN OGRE"),
        new("hand_bone", "DEAD MAN'S HAND", "undead", "BREAK A HOST OF THE DEAD"),
        new("seal", "WAX SEAL AND WRIT", "baron", "HOLD A BARON'S TITLE"),
        new("star_order", "ORDER'S STAR", "order", "A RANK IN A KNIGHT ORDER"),
        new("wreath", "VICTOR'S WREATH", "honours3", "THREE BATTLE HONOURS ON ONE BANNER"),
        new("shackle", "BROKEN SHACKLES", "battles50", "50 BATTLES IN ONE COMPANY"),
    };

    public static IEnumerable<BannerPart> Earned => Hems.Concat(Poles).Concat(Finials).Concat(CordKinds).Concat(TailKinds).Concat(BellKinds).Concat(Trophies).Where(p => p.Earn != "");
    /// What a captain with nothing earned may fly (the creator).
    public static BannerDesign PlainOnly(BannerDesign d)
    {
        static bool Bad(BannerPart[] of, string id) => of.Any(p => p.Id == id && p.Earn != "");
        if (!Bad(Hems, d.Hem) && !Bad(Poles, d.Pole) && !Bad(Finials, d.Finial) && !Bad(CordKinds, d.Cords) && !Bad(TailKinds, d.Tails) && !Bad(BellKinds, d.Bells) && d.Hung.Count == 0) return d;
        var o = d.Copy();
        if (Bad(Hems, d.Hem)) o.Hem = "plain";
        if (Bad(Poles, d.Pole)) o.Pole = "ash";
        if (Bad(Finials, d.Finial)) o.Finial = "spear";
        if (Bad(CordKinds, d.Cords)) o.Cords = "none";
        if (Bad(TailKinds, d.Tails)) o.Tails = "none";
        if (Bad(BellKinds, d.Bells)) o.Bells = "none";
        o.Hung.Clear();
        return o;
    }

    public static string Id(BannerPart[] of, string id, string fallback) => of.Any(p => p.Id == id) ? id : fallback;
}
