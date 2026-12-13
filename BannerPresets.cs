namespace Ironfield;

/// Ready-made banners (docs/pre-demo/BANNERS.md): the workshop's presets and the arms of the realms, orders and bands.
public static class BannerPresets
{
    public static BannerLayer L(string shape, int c1, int c2 = BannerDesign.RealmDark, float x = 0.5f, float y = 0.5f, float w = 0.75f, float h = 0, float turn = 0,
        BannerRepeat rep = BannerRepeat.None, int n = 3, bool clip = false, int solid = 4, bool flip = false)
    {
        bool field = BannerShapes.Get(shape)?.Field == true;
        if (field && w == 0.75f && h == 0) w = h = 1;
        return new BannerLayer { Shape = shape, C1 = c1, C2 = c2, X = x, Y = y, W = w, H = h == 0 ? w : h, Turn = turn, Repeat = rep, Count = n, Clip = clip, Solid = solid, FlipX = flip };
    }

    static BannerDesign D(int ground, string cloth, string finial, params BannerLayer[] layers) => new() { Base = ground, Cloth = cloth, Finial = finial, Layers = layers.ToList() };

    // Tinctures by name, for the lists below.
    const int Azure = 0, Crimson = 1, Sable = 2, Forest = 3, Gold = 4, Royal = 5, Iron = 6, Teal = 7, Ochre = 8, Argent = 9, Burgundy = 10, Slate = 11, Cream = 12, Scarlet = 13,
        Plum = 15, Lilac = 16, Navy = 17, Sky = 18, Ice = 19, Sea = 20, Jade = 21, Moss = 22, Pine = 24, Straw = 25, Umber = 26, Rust = 27, Tan = 28, Copper = 29, Silver = 30, Blood = 31;
    const int Cloth = BannerDesign.RealmCloth, Dark = BannerDesign.RealmDark, Trim = BannerDesign.RealmTrim;

    static BannerDesign With(this BannerDesign d, Action<BannerDesign> set) { set(d); return d; }

    static (string, BannerDesign)[]? all;
    public static (string Name, BannerDesign Design)[] All => all ??= new (string, BannerDesign)[]
    {
        ("RED LION", D(Gold, "great", "cross_flared", L("chief_toothed", Crimson), L("lion", Crimson, Azure, y: 0.6f, w: 0.78f), L("star6", Gold, y: 0.15f, w: 0.2f, rep: BannerRepeat.Row)).With(d => { d.Hem = "plain"; d.HemColor = Crimson; d.Cords = "tassels"; d.CordColor = Gold; })),
        ("DEAD MAN'S LAUGH", D(Sable, "ragged", "horns", L("rays", Blood), L("skull", Argent, Scarlet, w: 0.78f), L("bones_crossed", Cream, y: 0.86f, w: 0.5f, h: 0.3f)).With(d => { d.Wear = 2; d.Tails = "horse_tail"; d.Bells = "bones"; })),
        ("KHAN'S EYE", D(Teal, "flame", "tamga", L("sun_wavy", Gold, Teal, x: 0.38f, w: 0.98f), L("eye", Cream, Scarlet, x: 0.38f, w: 0.44f, h: 0.3f), L("steppe_hook", Gold, x: 0.8f, w: 0.34f, turn: 90)).With(d => { d.Tails = "two_tails"; d.Pole = "painted"; })),
        ("BLACK SUN RISING", D(Crimson, "gonfalon", "sun", L("rays_low", Scarlet), L("sun_rising", Sable, Gold, y: 0.5f, w: 0.95f), L("base_wavy", Sable), L("star4", Gold, y: 0.14f, w: 0.16f, rep: BannerRepeat.Row)).With(d => { d.Hem = "gilt"; d.HemColor = Gold; })),
        ("THE DROWNED KING", D(Sea, "gonfalon_point", "trident", L("barry_wavy", Navy, solid: 2), L("kraken", Jade, Gold, y: 0.52f, w: 0.95f), L("crown", Gold, Scarlet, y: 0.14f, w: 0.4f, h: 0.28f)).With(d => { d.Hem = "toothed"; d.HemColor = Jade; d.Cords = "chains"; })),
        ("RAVENFEAST", D(Argent, "pennon", "raven", L("splatter", Scarlet, x: 0.3f, w: 0.9f, h: 1), L("raven", Sable, Iron, x: 0.36f, w: 0.85f)).With(d => { d.Hem = "barred"; d.HemColor = Sable; d.Tails = "feathers"; d.TailColor = Sable; })),
        ("WHEEL OF SWORDS", D(Plum, "vexillum", "star_long", L("gyronny12", Royal), L("sword", Silver, Gold, w: 0.26f, h: 0.42f, rep: BannerRepeat.Ring, n: 8), L("eye_rays", Gold, Plum, w: 0.3f)).With(d => { d.Hem = "beaded"; d.HemColor = Gold; })),
        ("THE OLD OAK", D(Forest, "shield_cloth", "oak_leaf", L("per_chevron", Pine), L("tree_roots", Gold, Scarlet, w: 0.9f)).With(d => { d.Hem = "double"; d.HemColor = Gold; d.Tails = "leaves"; d.TailColor = Moss; })),
        ("WYRMBANE", D(Pine, "great", "fish", L("per_bend", Forest), L("circle", Gold, w: 0.92f), L("circle", Pine, w: 0.8f), L("wyvern", Gold, Scarlet, w: 0.68f)).With(d => { d.Hem = "toothed"; d.HemColor = Gold; d.Tails = "feathers"; })),
        ("BLOODY HAND", D(Argent, "square", "fist", L("dripping", Scarlet), L("hand_red", Scarlet, Blood, y: 0.6f, w: 0.78f)).With(d => d.Wear = 1)),
        ("TWIN MOONS", D(Navy, "swallowtail", "crescent_up", L("stars_seven", Ice, x: 0.36f, w: 0.95f), L("crescent", Silver, x: 0.3f, w: 0.62f), L("crescent", Gold, x: 0.52f, w: 0.62f, flip: true)).With(d => { d.Hem = "stitched"; d.HemColor = Silver; })),
        ("PLAGUE SAINT", D(Moss, "tall", "lantern", L("lattice", Pine, solid: 3), L("skull_side", Cream, Scarlet, y: 0.22f, w: 0.8f), L("candle", Cream, Gold, y: 0.5f, w: 0.6f), L("hourglass", Gold, Cream, y: 0.78f, w: 0.6f)).With(d => { d.Cords = "beads"; d.Bells = "bells"; })),
        ("THE CHEQUER", D(Argent, "great", "circle", L("checky", Sable), L("bend", Scarlet), L("horse_head", Gold, Sable, w: 0.6f)).With(d => { d.Finial = "horse_head"; d.Hem = "plain"; d.HemColor = Scarlet; })),
        ("WIDOW'S WEB", D(Sable, "curtain", "star_long", L("web", Iron, w: 1, h: 1), L("spider", Scarlet, Gold, w: 0.6f)).With(d => d.Wear = 1)),
        ("STORM CROW", D(Slate, "great", "star4", L("storm", Ice, Sky, x: 0.2f, w: 0.8f), L("lightning", Gold, x: 0.62f, y: 0.24f, w: 0.4f, turn: -80), L("lightning", Gold, x: 0.62f, y: 0.76f, w: 0.4f, turn: -80)).With(d => d.Finial = "raven")),
        ("GILDED COG", D(Royal, "great", "wheel", L("waves", Azure, Navy), L("cog", Gold, Cream, y: 0.46f, w: 0.85f)).With(d => { d.Hem = "gilt"; d.HemColor = Gold; d.Cords = "tassels"; })),
        ("BOAR AND FLAME", D(Ochre, "axe_blade", "boar", L("flames_low", Scarlet, Gold), L("boar", Umber, Cream, x: 0.5f, y: 0.48f, w: 0.8f)).With(d => { d.Pole = "bound"; d.Tails = "fur"; })),
        ("QADIR STAR", D(Ochre, "gonfalon_swallow", "sun_wavy", L("tile_star", Cream, Ochre, w: 0.34f, rep: BannerRepeat.Grid, n: 3, solid: 2), L("tile_star", Cream, Teal, y: 0.42f, w: 0.86f), L("key_band", Teal, y: 0.92f, w: 1, h: 0.8f)).With(d => { d.Hem = "plain"; d.HemColor = Teal; d.Cords = "tassels"; d.CordColor = Teal; })),
        ("ANTLER HALL", D(Forest, "wing", "antlers", L("per_bend", Pine), L("stag_head", Argent, Gold, x: 0.36f, y: 0.46f, w: 0.78f)).With(d => { d.Hem = "stitched"; d.HemColor = Argent; d.Tails = "foxes"; d.TailColor = Rust; })),
        ("THREE SKULLS ROAD", D(Crimson, "fork", "skull_beast", L("pall", Sable), L("skull", Cream, Sable, x: 0.34f, w: 0.5f), L("stitch", Cream, x: 0.34f, w: 0.95f)).With(d => d.Finial = "horns")),
        ("ROSE AND BLADE", D(Burgundy, "gonfalon_point", "lily", L("half_down", Plum), L("swords_crossed", Silver, Iron, y: 0.44f, w: 0.92f), L("rose", Scarlet, Cream, y: 0.44f, w: 0.5f)).With(d => { d.Hem = "wide"; d.HemColor = Gold; })),
        ("PRAYER WIND", D(Sky, "strips", "bell", L("paly", Scarlet), L("barry", Gold, solid: 2), L("eye_rays", Cream, Azure, y: 0.4f, w: 0.7f)).With(d => { d.Bells = "bells"; d.Cords = "ribbons"; })),
        ("LONG SERPENT", D(Cream, "streamer", "sword", L("barry", Scarlet), L("serpent", Forest, Gold, x: 0.16f, w: 1), L("serpent", Forest, Gold, x: 0.42f, w: 0.8f)).With(d => d.Pole = "striped")),
        ("THE HANGED KING", D(Sable, "tall_tongue", "horns", L("fade_down", Blood), L("crown", Gold, Scarlet, y: 0.12f, w: 0.8f, h: 0.6f), L("bone_hand_missing", Cream)).With(d => { d.Layers.RemoveAll(l => !BannerShapes.Has(l.Shape)); d.Layers.Add(L("hand_eye", Cream, Scarlet, y: 0.36f, w: 0.9f)); d.Wear = 2; d.Cords = "chains"; })),
    };

    static readonly Dictionary<string, BannerDesign> orders = new();
    /// The knight orders' own banners, the same in every campaign: flame, white wolf, spread wings, pearl in its shell.
    /// Null for an order without one.
    public static BannerDesign? OfOrder(string id)
    {
        lock (orders)
        {
            if (orders.TryGetValue(id, out var had)) return had;
            var d = id switch
            {
                "lily" => D(Sable, "gonfalon", "sun_wavy", L("chief_toothed", Blood), L("flame", Scarlet, Gold, y: 0.53f, w: 0.92f)).With(d => { d.Hem = "gilt"; d.HemColor = Scarlet; d.Pole = "bound"; }),
                "wolf" => D(Forest, "swallowtail", "wolf_head", L("per_bend", Pine), L("wolf_head", Argent, Scarlet, x: 0.44f, w: 0.94f)).With(d => { d.Hem = "barred"; d.HemColor = Argent; d.Tails = "fur"; }),
                "sky" => D(Teal, "square", "eagle", L("wings", Argent, Gold, y: 0.46f, w: 0.98f), L("star6", Gold, y: 0.83f, w: 0.2f)).With(d => { d.Hem = "gilt"; d.HemColor = Gold; d.Tails = "feathers"; }),
                "lantern" => D(Argent, "great", "circle", L("base_wavy", Plum), L("pearl_shell", Plum, Cream, y: 0.44f, w: 0.86f)).With(d => { d.Hem = "double"; d.HemColor = Plum; d.Cords = "tassels"; }),
                _ => null,
            };
            if (d != null) orders[id] = d;
            return d;
        }
    }

    static BannerDesign[]? realms;
    /// The arms of a side (a palette of `Style.Sides`), painted in its own colours.
    public static BannerDesign OfPalette(int p)
    {
        realms ??= new[]
        {
            // Brevon: the white hart's head over a gold chevron, a crown between its antlers
            D(Cloth, "gonfalon", "antlers", L("chevron", Gold, y: 0.7f, w: 1, h: 0.66f), L("stag_head", Trim, Gold, y: 0.39f, w: 0.94f), L("crown", Gold, Scarlet, y: 0.14f, w: 0.34f, h: 0.24f)).With(d => { d.Hem = "gilt"; d.Cords = "tassels"; }),
            // Vespra: the eagle displayed
            D(Cloth, "swallowtail", "eagle", L("per_pale", Dark), L("eagle", Gold, Scarlet, x: 0.45f, w: 0.92f)).With(d => { d.Hem = "double"; d.HemColor = Gold; }),
            // Gold (you): a black lion rampant
            D(Cloth, "gonfalon_swallow", "spear", L("chief", Sable), L("star6", Gold, y: 0.13f, w: 0.2f, rep: BannerRepeat.Row), L("lion", Sable, Scarlet, y: 0.52f, w: 0.86f)).With(d => { d.Hem = "gilt"; d.HemColor = Sable; d.Cords = "tassels"; }),
            // Brigands
            D(Cloth, "ragged", "none", L("bones_crossed", Cream, y: 0.5f, w: 0.95f), L("skull", Cream, Scarlet, y: 0.46f, w: 0.66f)).With(d => { d.Wear = 2; d.Pole = "birch"; }),
            // Skar: the black raven on a pale moon
            D(Cloth, "scalloped", "raven", L("circle", Cream, x: 0.44f, w: 0.84f), L("raven_flying", Sable, Scarlet, x: 0.44f, y: 0.5f, w: 0.8f)).With(d => { d.Hem = "barred"; d.Tails = "fur"; }),
            // Qadir (a star in each upper corner and one in the point, all whole)
            D(Cloth, "gonfalon_point", "sun_wavy", L("tile_star", Trim, Dark, x: 0.2f, y: 0.13f, w: 0.26f), L("tile_star", Trim, Dark, x: 0.8f, y: 0.13f, w: 0.26f), L("tile_star", Trim, Dark, y: 0.84f, w: 0.26f), L("sun_face", Trim, Dark, y: 0.47f, w: 0.9f)).With(d => { d.Hem = "gilt"; d.Cords = "tassels"; }),
            // Naryn: the horse in its ring
            D(Cloth, "flame", "tamga", L("circle", Trim, x: 0.4f, w: 0.88f), L("circle", Dark, x: 0.4f, w: 0.76f), L("horse_head", Cream, Scarlet, x: 0.4f, w: 0.66f)).With(d => d.Tails = "two_tails"),
            // Brinemere: the gilded cog on the sea
            D(Cloth, "great", "wheel", L("base_wavy", Dark), L("cog", Gold, Cream, y: 0.44f, w: 0.88f)).With(d => { d.Hem = "gilt"; d.HemColor = Gold; }),
            // Tarn (the wheel sun in its own white roundel)
            D(Cloth, "gonfalon", "sun", L("circle", Trim, y: 0.45f, w: 0.88f), L("circle", Cloth, y: 0.45f, w: 0.76f), L("ashen_sun", Trim, Cloth, y: 0.45f, w: 0.74f)).With(d => d.Hem = "plain"),
        };
        return realms[Math.Clamp(p, 0, realms.Length - 1)];
    }

    /// The charges drawn well enough to stand alone on a house's cloth.
    static readonly string[] Beasts = { "lion", "lion_passant", "wolf", "wolf_head", "fox", "boar", "bear", "bear_head", "stag", "stag_head", "horse_head", "hound", "ram_head", "bull_head", "eagle", "eagle_double", "raven", "owl", "rooster", "swan", "serpent", "wyvern", "griffin", "fish", "bee", "hare" };
    static readonly string[] Things = { "sword", "axe_double", "swords_crossed", "tower", "castle", "crown", "chalice", "key", "keys_crossed", "bell", "helm", "wheel", "anchor", "sun", "crescent", "star8", "comet", "rose", "lily", "oak", "pine", "thistle", "sheaf", "gauntlet", "heart", "wings", "longship", "flame", "horn" };
    /// Grounds calm enough to leave the charge clear.
    static readonly string[] Grounds = { "", "", "per_pale", "per_bend", "per_chevron", "flaunches", "chief_toothed", "chief_wavy", "base_wavy", "base_stepped", "pale", "per_saltire", "bordure_toothed", "pile" };
    /// Colours chosen to sit together: the cloth, its shade, the metal of the charge and the colour that picks it out.
    static readonly (int Field, int Shade, int Metal, int Accent)[] Schemes =
    {
        (Crimson, Burgundy, Gold, Sable), (Azure, Navy, Argent, Gold), (Forest, Pine, Argent, Scarlet), (Sable, Slate, Gold, Scarlet),
        (Navy, Royal, Gold, Cream), (Burgundy, Blood, Cream, Gold), (Teal, Sea, Cream, Gold), (Plum, Royal, Argent, Gold),
        (Blood, Sable, Argent, Gold), (Gold, Ochre, Sable, Scarlet), (Argent, Silver, Crimson, Sable), (Cream, Straw, Navy, Crimson),
        (Rust, Umber, Cream, Sable), (Sable, Blood, Argent, Scarlet), (Slate, Navy, Ice, Gold), (Ochre, Rust, Cream, Sable),
    };

    /// Arms drawn by lot from a number (a house, a lord, RANDOMISE): colours that sit together, a calm ground, and one bold
    /// charge in a set composition. `realmColours` keeps it in a side's colours.
    public static BannerDesign Draw(int seed, bool realmColours, string culture = "")
    {
        int at = 0;
        int R(int n) => (int)((uint)Rng.Mix(seed, ++at, 0x6a2e) % (uint)n);
        var (field, shade, metal, accent) = Schemes[R(Schemes.Length)];
        if (realmColours) (field, shade, metal, accent) = (Cloth, Dark, Trim, Dark);
        var d = new BannerDesign { Base = field };
        string[] flown = culture switch
        {
            "steppe" => new[] { "flame", "swallowtail", "fork" },
            "southern" => new[] { "gonfalon_point", "vexillum", "gonfalon" },
            "northern" => new[] { "ragged", "swallowtail", "scalloped" },
            "order" => new[] { "gonfalon", "gonfalon_swallow", "shield_cloth", "vexillum" },
            _ => new[] { "square", "great", "swallowtail", "scalloped", "gonfalon", "gonfalon_point", "gonfalon_swallow", "shield_cloth" },
        };
        d.Cloth = flown[R(flown.Length)];
        var c = BannerParts.Cloth(d.Cloth);
        float x = c.Bar || d.Cloth is "square" or "great" or "scalloped" ? 0.5f : 0.43f, y = c.Bar ? 0.46f : 0.5f;
        string g = Grounds[R(Grounds.Length)];
        string thing = R(5) < 3 ? Beasts[R(Beasts.Length)] : Things[R(Things.Length)];
        int form = R(6);
        // A roundel or three stars need a plain field round them.
        if (form <= 1 && g is "chief_toothed" or "chief_wavy" or "base_wavy" or "base_stepped" or "pile") g = "";
        if (g != "" && BannerShapes.Has(g)) d.Layers.Add(L(g, shade));
        switch (form)
        {
            case 0: // in a roundel
                d.Layers.Add(L("circle", metal, x: x, y: y, w: 0.9f));
                d.Layers.Add(L("circle", field, x: x, y: y, w: 0.78f));
                d.Layers.Add(L(thing, metal, accent, x, y, 0.64f));
                break;
            case 1: // three stars over it
                d.Layers.Add(L(thing, metal, accent, x, y + 0.05f, 0.8f));
                d.Layers.Add(L("star6", metal, x: x, y: c.Bar ? 0.11f : 0.14f, w: 0.19f, rep: BannerRepeat.Row));
                break;
            default: d.Layers.Add(L(thing, metal, accent, x, y, 0.9f)); break;
        }
        d.Hem = new[] { "plain", "double", "gilt", "stitched", "barred" }[R(5)];
        d.HemColor = metal;
        var free = BannerParts.Finials.Where(p => p.Earn == "" && p.Id != "none").ToArray();
        d.Finial = free[R(free.Length)].Id;
        d.Cords = new[] { "none", "none", "cord", "tassels", "ribbons" }[R(5)];
        d.Tails = culture == "steppe" ? new[] { "horse_tail", "two_tails" }[R(2)] : culture == "northern" ? new[] { "none", "fur", "feathers" }[R(3)] : "none";
        d.CordColor = metal;
        return d;
    }

    /// The drawn shape that stands for a plain heraldry's charge; null where there is none.
    public static string? ShapeOf(Emblem e) => e switch
    {
        Emblem.Chevron => "piece_chevron", Emblem.Saltire => "axes_crossed", Emblem.Lozenge => "lozenge", Emblem.Cross => "cross_greek", Emblem.Sun => "sun", Emblem.Star => "star5",
        Emblem.Sword => "sword", Emblem.Axe => "axe_double", Emblem.Tower => "tower", Emblem.Crescent => "crescent", Emblem.Crown => "crown", Emblem.Rose => "rose", Emblem.Chalice => "chalice", _ => null,
    };

    static readonly string[] Marks = { "star6", "crescent", "lozenge", "cross_greek", "sword", "tower", "rose", "axe_double", "crown", "sun", "heart", "ring" };
    static readonly Dictionary<(int, int, string, int), BannerDesign> variants = new();
    /// A company's own banner out of its captain's: the same arms, with a bar that bears the company's mark, and a cloth by its arm.
    public static BannerDesign Variant(BannerDesign main, int companyId, string role, int charge, bool flagship)
    {
        if (flagship) return main;
        var k = (main.Number, companyId, role, charge);
        lock (variants)
        {
            if (variants.TryGetValue(k, out var had)) return had;
            var d = main.Copy();
            uint n = (uint)Rng.Mix(companyId, 17);
            var bar = BannerParts.Cloth(main.Cloth).Bar;
            d.Cloth = role switch { "cavalry" or "horse" => bar ? "gonfalon_swallow" : "pennon", "archers" or "skirmishers" => bar ? "gonfalon" : "fork", _ => main.Cloth };
            while (d.Layers.Count > BannerDesign.MaxLayers - 2) d.Layers.RemoveAt(0);
            int back = main.Base == RealmTrimOr(main) ? Sable : RealmTrimOr(main);
            string mark = (charge >= 0 && charge < Style.EmblemCount ? ShapeOf((Emblem)charge) : null) ?? Marks[(int)(n % (uint)Marks.Length)];
            bool low = (n >> 8 & 1) != 0 && !bar && role is not "cavalry" and not "horse";
            float y = low ? 0.92f : 0.09f;
            d.Layers.Add(L("bar", back, x: 0.5f, y: y, w: 4, h: 0.8f));
            d.Layers.Add(L(mark, main.Base, Dark, x: bar ? 0.5f : 0.16f, y: y, w: 0.18f, rep: (n >> 10) % 3 == 0 && bar ? BannerRepeat.Row : BannerRepeat.None, n: 3));
            return variants[k] = d;
        }
    }
    /// The colour a company's bar is laid in: the colour of the design's last plain layer, else the realm's trim.
    static int RealmTrimOr(BannerDesign d) => d.Layers.LastOrDefault(l => !l.Hidden && l.C1 != d.Base)?.C1 ?? Trim;

    static BannerDesign Band(string kind)
    {
        uint n = (uint)Rng.Of(kind);
        // A rebel king's rag keeps his own colour; a band's is whatever it stole.
        int rag = kind.StartsWith("king") ? Cloth : new[] { Cloth, Blood, Sable, Umber, Pine, Slate, Burgundy }[n % 7];
        string device = new[] { "skull", "hand_red", "axes_crossed", "wolf_head", "shackles", "skull_bones", "raven", "boar", "swords_crossed" }[(n >> 8) % 9];
        string ground = new[] { "per_bend", "chief_toothed", "base_stepped", "per_pale" }[(n >> 16) % 4];
        return D(rag, "ragged", "none", L(ground, Sable), L(device, Cream, Scarlet, y: 0.52f, w: 0.86f)).With(d => { d.Wear = 1; d.Pole = "birch"; });
    }

    static readonly Dictionary<string, BannerDesign> outlaws = new();
    /// The rags of bands and beasts by their kind.
    public static BannerDesign Outlaw(string kind)
    {
        lock (outlaws)
        {
            if (outlaws.TryGetValue(kind, out var had)) return had;
            return outlaws[kind] = kind switch
            {
                "goblin" => D(Moss, "ragged", "horns", L("jaw", Argent, Blood, y: 0.55f, w: 0.85f), L("eye", Gold, Scarlet, y: 0.2f, w: 0.3f, h: 0.2f, rep: BannerRepeat.Row, n: 2)).With(d => { d.Wear = 2; d.Pole = "bone"; d.Bells = "bones"; }),
                "undead" => D(Sable, "curtain", "skull_side", L("ribcage", Iron, solid: 3, w: 1.1f), L("skull", Argent, Jade, y: 0.34f, w: 0.7f)).With(d => { d.Finial = "sword"; d.Wear = 3; d.Pole = "bone"; d.Cords = "chains"; }),
                _ => Band(kind),
            };
        }
    }
}
