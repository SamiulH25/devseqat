using Microsoft.Xna.Framework;

namespace Ironfield;

/// The unit sprite atlas. The code below is the pipeline that paints every part; `--bake-sprites` writes them out as PNGs
/// in Data/sprites (SpriteBake), and those PNGs are the product: the game loads them and only paints from code when
/// none are baked. Edit a PNG to change how a part looks; change the code and re-bake (`--force`) to repaint. Headless.
///
/// Keys are "part.variant.view/palette": e.g. "torso.mail.f/1" is a crimson mail torso seen from the front.
/// Views: f (front), s (side, facing right; mirrored for left), b (back). Palettes: 0 azure, 1 crimson, 2 gold (you),
/// n = neutral horse coat (tinted per horse at draw time). Axial parts (limbs, weapons, horse legs, tail) have their
/// top row at the far end (hand, foot, tip, hoof). Long horse parts run rear (left) to front (right), top edge up.
/// Sizes in pixels times Style.Px give the part's size in metres; the puppet skeleton in Puppet.cs relies on them.
public sealed partial class SpriteSheet
{
    public const int W = 2048, H = 2048;
    public readonly Color[] Pixels = new Color[W * H];
    public readonly Dictionary<string, Rectangle> Rects = new();
    readonly List<Part> pending = new();

    /// One finished part: its key and its pixels, (W x H) with the 1 px outline border already in.
    public readonly record struct Part(string Key, Color[] Px, int W, int H);

    public static readonly Dictionary<string, float> Grip = new()
    {
        ["sword"] = 0.20f, ["sword_viking"] = 0.20f, ["sword_knightly"] = 0.20f, ["schiavona"] = 0.20f, ["longsword"] = 0.19f, ["longsword_estoc"] = 0.19f, ["longsword_gilded"] = 0.19f, ["axe"] = 0.2f, ["axe_bearded"] = 0.2f, ["spear"] = 0.3f, ["spear_winged"] = 0.3f, ["marsh_fork"] = 0.32f, ["pike"] = 0.3f, ["lance"] = 0.3f, ["pennonlance"] = 0.3f, ["stradiot_lance"] = 0.3f,
        ["bow"] = 0.5f, ["bow_horn"] = 0.5f, ["longbow"] = 0.5f, ["recurve"] = 0.5f, ["gonne"] = 0.55f, ["crossbow"] = 0.55f, ["crossbow_heavy"] = 0.55f, ["arbalest"] = 0.55f, ["greatsword"] = 0.22f, ["greatsword_claymore"] = 0.22f, ["flamberge"] = 0.22f, ["kriegsmesser"] = 0.22f,
        ["daneaxe"] = 0.3f, ["daneaxe_bearded"] = 0.3f, ["bardiche"] = 0.3f, ["club"] = 0.22f, ["staff"] = 0.55f, ["mace"] = 0.2f, ["morningstar"] = 0.2f,
        ["halberd"] = 0.35f, ["billhook"] = 0.35f, ["glaive"] = 0.35f, ["atgeir"] = 0.35f, ["boar_spear"] = 0.32f, ["poleaxe"] = 0.35f, ["lucerne_hammer"] = 0.35f, ["goedendag"] = 0.32f, ["partisan"] = 0.35f, ["boarding_axe"] = 0.2f, ["throwing_axe"] = 0.25f, ["tabarzin"] = 0.2f, ["cane_lance"] = 0.3f, ["hooked_lance"] = 0.3f, ["shestoper"] = 0.2f, ["javelin"] = 0.45f, ["jarid"] = 0.45f, ["firepot"] = 0.3f, ["net"] = 0.2f, ["harpoon"] = 0.45f, ["sling"] = 0.1f, ["scimitar"] = 0.19f, ["knife"] = 0.25f, ["knife_pair"] = 0.25f, ["steppe_sabre"] = 0.19f, ["falchion"] = 0.19f, ["warhammer"] = 0.3f, ["great_maul"] = 0.32f,
    };

    static readonly string[] Views = { "f", "s", "b" };

    /// The game's sheet: the baked PNGs (SpriteBake.Load), or the parts painted from code when Data/sprites has none.
    public SpriteSheet()
    {
        pending.AddRange(SpriteBake.Load(Settings.Current.ColorBlind) ?? Paint(Style.Sides));
        Pack();
    }

    SpriteSheet(bool _) { }

    /// The pipeline: every part painted from code for these sides, in paint order, not packed.
    public static List<Part> Paint(Heraldry[] sides)
    {
        var s = new SpriteSheet(false);
        for (int p = 0; p < sides.Length; p++) s.Side(sides[p], p);
        s.Horse();
        s.Wolf();
        s.Spider();
        s.Bear();
        s.Wyvern();
        s.Visages();
        s.ItemSprites();
        s.IconSprites();
        return s.pending;
    }

    void Add(string key, Canvas c) => pending.Add(new(key, c.Render(), c.W + 2, c.H + 2));

    /// How many rows of the atlas the packed sprites use (of H): each palette paints a full set of parts.
    public int Filled { get; private set; }

    void Pack()
    {
        int x = 0, y = 0, rowH = 0;
        foreach (var (key, px, w, h) in pending.OrderByDescending(p => p.H).ThenByDescending(p => p.W))
        {
            if (x + w > W) { x = 0; y += rowH; rowH = 0; }
            if (y + h > H) throw new InvalidOperationException("sprite atlas full");
            for (int j = 0; j < h; j++) Array.Copy(px, j * w, Pixels, (y + j) * W + x, w);
            Rects[key] = new Rectangle(x, y, w, h);
            x += w;
            rowH = Math.Max(rowH, h);
        }
        Filled = y + rowH;
        pending.Clear();
    }

    // ---------- materials for one side ----------

    Mat cloth = null!, clothDk = null!, trim = null!, quilt = null!, linen = null!, skin = null!, hair = null!, leather = null!,
        wood = null!, steel = null!, plate = null!, iron = null!, mail = null!, brass = null!, ink = null!, blood = null!, mark = null!, fur = null!,
        gskin = null!, rag = null!, glow = null!, bone = null!, pale = null!, shroud = null!, robe = null!, wisp = null!, felt = null!, plumeCloth = null!, hose = null!;
    Emblem charge;

    void Side(Heraldry h, int p)
    {
        cloth = new(h.Cloth, Pattern.Cloth); clothDk = new(h.ClothDark, Pattern.Cloth); trim = new(h.Trim);
        quilt = new(Color.Lerp(h.Cloth, Style.Linen, 0.2f), Pattern.Quilt); linen = new(Style.Linen, Pattern.Cloth);
        skin = new(Style.Skin); hair = new(Style.Hair, Pattern.Hair); leather = new(Style.Leather); wood = new(Style.Wood, Pattern.Wood);
        steel = new(Style.Steel); plate = new(Color.Lerp(Style.Steel, Style.Iron, 0.5f), Pattern.Plate); iron = new(Style.Iron);
        mail = new(Color.Lerp(Style.Steel, Style.Iron, 0.35f), Pattern.Mail);
        brass = new(Style.Brass); fur = new(new Color(122, 98, 72), Pattern.Hair); ink = Mat.Flat(new Color(32, 24, 30)); blood = new(Style.Blood); mark = Mat.Flat(h.Trim);
        gskin = new(Style.GoblinSkin); rag = new(new Color(110, 92, 70), Pattern.Cloth); glow = Mat.Flat(new Color(236, 206, 70));
        bone = new(Style.Bone); pale = new(new Color(146, 152, 136)); shroud = new(new Color(128, 122, 106), Pattern.Cloth);
        robe = new(Color.Lerp(new Color(46, 36, 54), h.ClothDark, 0.15f), Pattern.Cloth); wisp = Mat.Flat(new Color(150, 236, 170));
        // A levy's cap is wool dyed in the side's colour, not bare linen: from above, a crowd of white caps hid the two sides.
        felt = new(Color.Lerp(h.Cloth, h.ClothDark, 0.45f), Pattern.Cloth);
        // A plume in the side's own cloth (it was the trim, gold on most sides), so a knight's crest tells you whose he is.
        plumeCloth = new(Color.Lerp(h.Cloth, Color.White, 0.12f), Pattern.Hair);
        hose = new(Color.Lerp(Style.Leather, Style.Linen, 0.35f), Pattern.Cloth);
        charge = h.Charge;
        string s = "/" + p;

        foreach (var v in Views)
        {
            Add($"head.{v}{s}", Head(v));
            Add($"head.goblin.{v}{s}", GoblinHead(v));
            Add($"head.troll.{v}{s}", TrollHead(v));
            Add($"head.skull.{v}{s}", SkullHead(v));
            Add($"head.ghoul.{v}{s}", GhoulHead(v));
            foreach (var helm in Look.Heads.Skip(1)) Add($"helm.{helm}.{v}{s}", Helm(helm, v));
            foreach (var body in Look.Bodies) Add($"torso.{body}.{v}{s}", Torso(body, v));
            Add($"tabard.{v}{s}", Tabard(v));
            foreach (var feet in Look.FeetKinds) Add($"boot.{feet}.{v}{s}", Boot(feet, v));
        }
        foreach (var body in Look.Bodies) Add($"sleeve.{body}{s}", Sleeve(body));
        foreach (var legs in Look.LegsKinds) Add($"leg.{legs}{s}", Leg(legs));
        foreach (var hands in Look.HandsKinds) Add($"hand.{hands}{s}", Hand(hands));
        foreach (var shield in Look.Shields.Skip(1)) Add($"shield.{shield}{s}", Shield(shield));
        foreach (var weapon in Look.Weapons.Where(w => Weapons.Of(w).Base == "")) Add($"{weapon}{s}", Weapon(weapon));
        Add($"arrow{s}", Arrow());
        Add($"quiver{s}", Quiver());
        Add($"plume{s}", Plume());
        Add($"cape{s}", Cape());
        Add($"blood{s}", Blood());
        Add($"splat{s}", Splat());
        Add($"flag{s}", Flag());
        // Company banners (F1): the side's field with each company's own charge.
        foreach (var e in Enum.GetValues<Emblem>()) { var keep = charge; charge = e; Add($"flag.{(int)e}{s}", Flag()); charge = keep; }
        var white = new Canvas(4, 4);
        white.Area((_, _) => true, Mat.Flat(Color.White));
        Add($"white{s}", white);
        // A round puff for dust, smoke and mist motes (docs/archive/MAGIC_AURA.md 6): squares read as boxes when they are large.
        var puff = new Canvas(16, 16);
        puff.Area((x, y) => (x - 8) * (x - 8) + (y - 8) * (y - 8) <= 56, Mat.Flat(Color.White));
        Add($"puff{s}", puff);
        HorseGear(s);
    }

    // ---------- people ----------

    static bool InEl(float x, float y, float cx, float cy, float rx, float ry) => (x - cx) * (x - cx) / (rx * rx) + (y - cy) * (y - cy) / (ry * ry) <= 1;

    Canvas Head(string v) => Head(v, skin, hair, 0);

    /// Every man's face (Variety): each skin with each hair colour and each beard, painted once in the neutral palette.
    void Visages()
    {
        var keep = (skin, hair);
        for (int i = 0; i < Variety.Visages; i++)
        {
            var (sk, hr, style) = Variety.Parts(i);
            skin = new(Variety.Skins[sk]);
            hair = new(Variety.Hairs[hr], Pattern.Hair);
            foreach (var v in Views) Add($"head.v{i}.{v}/n", Head(v, skin, hair, style));
        }
        (skin, hair) = keep;
    }

    /// A man's head. `style`: 0 clean-shaven, 1 full beard, 2 moustache, 3 bald and bearded.
    Canvas Head(string v, Mat sk, Mat hr, int style)
    {
        var c = new Canvas(15, 15);
        bool bald = style == 3, beard = style is 1 or 3;
        bool Skull(float x, float y) => InEl(x, y, 7.5f, 7.5f, 7f, 7.3f);
        c.Ellipse(7.5f, 7.5f, 7f, 7.3f, sk);
        switch (v)
        {
            case "f":
                if (!bald) c.Area((x, y) => Skull(x, y) && y < 4.2f, hr);
                else c.Area((x, y) => Skull(x, y) && y > 3.5f && y < 7 && (x < 1.6f || x > 13.4f), hr); // a fringe over the ears
                foreach (int ex in new[] { 4, 10 })
                {
                    for (int bx = ex - 1; bx <= ex + 1; bx++) c.Shade(bx, 6, -0.28f); // the brow's shadow over the eye
                    c.Set(ex, 7, ink); c.Set(ex, 8, ink);
                }
                c.Shade(7, 9, -0.35f); c.Shade(7, 10, -0.45f);
                // The face rounds away from the light (upper left): the far cheek and the jaw in shade, a lit cheek on the near side.
                for (int y = 5; y < 15; y++) for (int x = 0; x < 15; x++)
                    if (x > 11 || y > 12) c.Shade(x, y, -0.14f); else if (x < 2) c.Shade(x, y, -0.07f);
                c.Shade(3, 9, 0.1f); c.Shade(4, 9, 0.07f);
                if (beard)
                {
                    c.Area((x, y) => Skull(x, y) && y > 9.8f && !(y < 12 && x > 5.6f && x < 9.4f), hr);
                    c.Area((x, y) => Skull(x, y) && y > 7.5f && y <= 9.8f && (x < 2.4f || x > 12.6f), hr);
                    for (int x = 6; x <= 8; x++) c.Set(x, 11, hr, 0.2f);
                    c.Set(7, 12, ink, 0.3f);
                }
                else if (style == 2) { for (int x = 5; x <= 9; x++) c.Set(x, 11, hr); c.Set(4, 12, hr); c.Set(10, 12, hr); }
                else for (int x = 6; x <= 8; x++) c.Shade(x, 12, -0.35f);
                break;
            case "s":
                if (!bald) c.Area((x, y) => Skull(x, y) && (x < 6.5f || y < 4.2f), hr);
                else c.Area((x, y) => Skull(x, y) && x < 6.5f && y > 5, hr);
                c.Ellipse(6.5f, 8.5f, 1.6f, 2.2f, sk, -0.15f);
                c.Set(11, 7, ink); c.Set(11, 8, ink);
                c.Set(14, 9, sk, 0.5f);
                if (beard) c.Area((x, y) => Skull(x, y) && (y > 10.5f || (x > 5 && x < 9 && y > 8.5f)) && !(x > 12 && y < 12), hr);
                else if (style == 2) { c.Set(13, 11, hr); c.Set(12, 11, hr); c.Set(12, 12, hr); }
                else { c.Shade(12, 12, -0.3f); c.Shade(13, 12, -0.3f); }
                break;
            default:
                if (!bald) c.Area((x, y) => Skull(x, y) && y < 12.5f, hr);
                else c.Area((x, y) => Skull(x, y) && y > 6 && y < 12.5f, hr);
                if (beard) { c.Set(1, 11, hr); c.Set(13, 11, hr); c.Set(1, 12, hr); c.Set(13, 12, hr); }
                break;
        }
        return c;
    }

    /// A goblin's head: green, with long ears sticking out to the sides, yellow eyes and a wide mouth of teeth.
    Canvas GoblinHead(string v)
    {
        var c = new Canvas(21, 15);
        c.Ellipse(10.5f, 8f, 6.2f, 6.4f, gskin);
        switch (v)
        {
            case "f":
                c.Body(5, 8, y => (0.5f + (y - 5) * 1.2f, 5.5f), gskin, -0.1f);    // left ear
                c.Body(5, 8, y => (15.5f, 20.5f - (y - 5) * 1.2f), gskin, -0.1f);  // right ear
                foreach (int ex in new[] { 8, 13 }) { c.Set(ex, 7, glow); c.Set(ex, 8, ink); }
                c.Shade(10, 9, -0.35f); c.Shade(11, 9, -0.35f);                     // nose
                for (int x = 7; x <= 14; x++) c.Set(x, 11, ink);                    // grin
                foreach (int tx in new[] { 8, 10, 12 }) c.Set(tx, 11, Mat.Flat(Style.Linen));
                break;
            case "s":
                c.Body(4, 7, y => (1.5f + (y - 4) * 1.4f, 7f), gskin, -0.15f);     // ear swept back
                c.Set(14, 7, glow); c.Set(14, 8, ink);
                c.Body(8.5f, 10.5f, y => (15, 18.5f), gskin);                       // long nose
                for (int x = 12; x <= 16; x++) c.Set(x, 11, ink);
                break;
            default:
                c.Body(5, 8, y => (0.5f + (y - 5) * 1.2f, 5.5f), gskin, -0.2f);
                c.Body(5, 8, y => (15.5f, 20.5f - (y - 5) * 1.2f), gskin, -0.2f);
                for (int x = 6; x <= 15; x++) c.Shade(x, 13, -0.3f);
                break;
        }
        return c;
    }

    /// A troll's head: low and heavy, a jutting jaw with tusks, small eyes under a brow ridge, moss in the hair.
    Canvas TrollHead(string v)
    {
        var c = new Canvas(19, 17);
        c.Ellipse(9.5f, 8.5f, 7.6f, 7.8f, gskin, -0.15f);
        c.Ellipse(9.5f, 3.5f, 7f, 3.2f, fur, -0.1f); // a mat of hair and moss
        switch (v)
        {
            case "f":
                for (int x = 4; x <= 15; x++) c.Shade(x, 6, -0.35f); // brow ridge
                foreach (int ex in new[] { 7, 12 }) c.Set(ex, 7, glow);
                c.Ellipse(9.5f, 9.5f, 1.8f, 1.2f, gskin, -0.3f);    // broad nose
                c.Body(11, 16, y => (3.5f, 15.5f), gskin, 0.05f);   // jutting jaw
                for (int x = 5; x <= 14; x++) c.Set(x, 12, ink);
                foreach (int tx in new[] { 5, 14 }) { c.Set(tx, 11, Mat.Flat(Style.Linen)); c.Set(tx, 10, Mat.Flat(Style.Linen)); } // tusks
                break;
            case "s":
                c.Set(13, 7, glow); for (int x = 10; x <= 16; x++) c.Shade(x, 6, -0.35f);
                c.Body(8, 11, y => (14, 18.5f), gskin, -0.1f);      // nose
                c.Body(11, 16, y => (7, 17f), gskin, 0.05f);        // jaw
                for (int x = 12; x <= 17; x++) c.Set(x, 12, ink);
                c.Set(16, 11, Mat.Flat(Style.Linen)); c.Set(16, 10, Mat.Flat(Style.Linen));
                break;
            default:
                c.Ellipse(9.5f, 8, 7f, 6f, fur, -0.15f);
                break;
        }
        return c;
    }

    /// A skull: bare bone, dark sockets with a cold green light in them, a row of teeth and no lower lip.
    Canvas SkullHead(string v)
    {
        var c = new Canvas(15, 15);
        c.Ellipse(7.5f, 6.5f, 6.4f, 6.3f, bone);
        c.Body(10, 15, y => (3.5f, 11.5f - (y - 10) * 0.3f), bone, -0.1f); // the jaw
        switch (v)
        {
            case "f":
                foreach (int ex in new[] { 5, 10 }) { c.Ellipse(ex, 7, 1.6f, 1.5f, ink); c.Set(ex, 7, wisp); }
                c.Set(7, 10, ink); c.Set(8, 10, ink);                                // nose hole
                for (int x = 4; x <= 11; x++) c.Set(x, 12, x % 2 == 0 ? ink : bone); // teeth
                break;
            case "s":
                c.Ellipse(10, 7, 1.5f, 1.5f, ink); c.Set(10, 7, wisp);
                c.Set(13, 10, ink);
                for (int x = 9; x <= 12; x++) c.Set(x, 12, x % 2 == 0 ? ink : bone);
                c.Shade(4, 9, -0.3f); c.Shade(5, 9, -0.3f);                          // the cheekbone's hollow
                break;
            default:
                for (int x = 3; x <= 12; x++) c.Shade(x, 11, -0.3f);
                break;
        }
        return c;
    }

    /// A ghoul's head: grey, bald and gaunt, pale lights for eyes in deep sockets, a long jaw of yellow teeth.
    Canvas GhoulHead(string v)
    {
        var c = new Canvas(15, 17);
        c.Ellipse(7.5f, 7f, 6.2f, 6.6f, pale);
        c.Body(10, 17, y => (4f + (y - 10) * 0.25f, 11f - (y - 10) * 0.25f), pale, -0.1f); // a long jaw
        switch (v)
        {
            case "f":
                foreach (int ex in new[] { 5, 10 }) { c.Shade(ex - 1, 7, -0.4f); c.Shade(ex + 1, 7, -0.4f); c.Set(ex, 7, wisp); }
                c.Shade(7, 10, -0.4f); c.Shade(8, 10, -0.4f);
                for (int x = 5; x <= 10; x++) c.Set(x, 13, ink);
                foreach (int tx in new[] { 5, 7, 9 }) c.Set(tx, 13, Mat.Flat(new Color(214, 200, 140)));
                break;
            case "s":
                c.Set(10, 7, wisp); c.Shade(9, 7, -0.4f);
                c.Body(8, 11, y => (12, 14.5f), pale, -0.1f);
                for (int x = 9; x <= 12; x++) c.Set(x, 13, ink);
                break;
            default:
                for (int x = 3; x <= 12; x++) c.Shade(x, 3, 0.15f); // a bare scalp
                break;
        }
        return c;
    }

    /// shortcut: the Blender kit paints as the piece it is made from, until the 2D look (Low quality) matters.
    static string Sound2D(string k) => k switch
    {
        "patched_gambeson" => "gambeson", "patched_leather" => "leather", "rusty_mail" => "mail", "torn_tabard" => "brigandine",
        "odd_plate" => "coatofplates", "sack_hood" => "hood", "dented_pot" => "kettle", "half_visor" => "spangen",
        "plank" => "round", "cracked_kite" => "heater", "war_paint" => "fur",
        "war_mane" => "hood", "boar_helm" => "spangen", "antler_helm" => "spangen", "war_round" => "round_iron",
        "glass_lamellar" => "lamellar", "fire_coat" => "gambeson", "siphon_coat" => "lamellar", "lens_helm" => "spike",
        "glass_visor" => "turban", "mirror_shield" => "dhal",
        "quartered_surcoat" => "mail_hauberk", "half_plate" => "brigandine", "silk_lamellar" => "lamellar", "tug_lamellar" => "lamellar_gilded", "boarding_jack" => "buffcoat", "scapular_plate" => "plate_tarn", "lily_great" => "greathelm", "burgonet" => "sallet", "feather_cap" => "sallet_visored", "wolf_fur" => "steppe", "veil_pot" => "kettle", "sun_slit" => "greathelm", "notched_heater" => "heater_quartered", "engraved_rotella" => "rotella", "ship_pavise" => "pavise", "sun_kite" => "tarn_kite", _ => k,
    };

    Canvas Helm(string kind, string v)
    {
        kind = Sound2D(kind);
        if (LoreHelm(kind, v) is { } loreH) return loreH;
        if (PeopleHelm(kind, v) is { } own) return own;
        switch (kind)
        {
            case "cap":
            {
                var c = new Canvas(18, 10);
                c.Ellipse(9, 10, 8.2f, 9.6f, felt);
                if (v == "s") c.Rect(1, 5, 5, 10, felt, -0.1f);
                for (int x = 0; x < 18; x++) c.Shade(x, 8, -0.35f);
                return c;
            }
            case "hood":
            {
                var c = new Canvas(18, 14);
                c.Ellipse(9, 7.5f, 8.5f, 7.5f, clothDk);
                c.Rect(0.5f, 7, 17.5f, 14, clothDk, -0.05f);
                if (v == "f") for (int y = 4; y < 14; y++) for (int x = 0; x < 18; x++) { if (InEl(x + 0.5f, y + 0.5f, 9, 9.8f, 5.2f, 5.6f)) c.Clear(x, y); }
                if (v == "s") for (int y = 4; y < 14; y++) for (int x = 9; x < 18; x++) { if (InEl(x + 0.5f, y + 0.5f, 15.5f, 10f, 4.6f, 5.6f)) c.Clear(x, y); }
                return c;
            }
            case "kettle": case "kettle_brimmed": case "kettle_bevor":
            {
                var c = new Canvas(18, kind == "kettle_bevor" ? 16 : 12);
                c.Fill((x, y) => InEl(x, y, 9, 7.5f, 6.2f, 7f) && y < 7.6f, (x, y) => new Vector3((x - 9) / 7, (y - 7.5f) / 8, 0.6f), plate);
                c.Rect(0.5f, 7.6f, 17.5f, 9.6f, plate, -0.05f);
                for (int x = 2; x < 16; x++) c.Set(x, 10, iron, 0.0f);
                for (int x = 4; x < 14; x += 3) c.Set(x, 6, brass, 0.6f);
                if (kind == "kettle_bevor")
                {
                    if (v == "f") { c.Rect(4, 11.5f, 14, 15.5f, plate, -0.05f); c.Rect(5, 11, 13, 12, iron); }
                    else if (v == "s") { c.Rect(10, 11.5f, 17, 15.5f, plate, -0.05f); c.Rect(11, 11, 16.5f, 12, iron); }
                    else { c.Rect(3, 11, 15, 15, mail); }
                }
                return c;
            }
            case "austere_greathelm":
            {
                // Unpainted dark-iron flat-top Tarn greathelm with recessed visor slit.
                var c = new Canvas(18, 17);
                c.Rect(2, 1, 16, 16, iron);
                c.Rect(2, 1, 16, 3, steel, -0.1f);
                if (v == "f") { c.Rect(4, 7, 14, 9, Mat.Flat(Color.Black)); }
                else if (v == "s") { c.Rect(10, 7, 16, 9, Mat.Flat(Color.Black)); }
                return c;
            }
            case "arsenal_pot":
            {
                // Light open-faced iron pot helm with a modest brim.
                var c = new Canvas(18, 12);
                c.Fill((x, y) => InEl(x, y, 9, 8f, 6.4f, 6.2f) && y < 8.5f, (x, y) => new Vector3((x - 9) / 7, (y - 7.5f) / 7, 0.6f), iron);
                c.Rect(2, 8f, 16, 9.8f, iron, -0.05f);
                return c;
            }
            case "cervelliere":
            {
                // Close-fitting hammered iron skullcap.
                var c = new Canvas(18, 11);
                c.Fill((x, y) => InEl(x, y, 9, 8.5f, 7.2f, 6.8f) && y < 9f, (x, y) => new Vector3((x - 9) / 8, (y - 8) / 7, 0.6f), iron);
                c.Rect(2, 8.2f, 16, 9.4f, steel, -0.1f);
                return c;
            }
            case "wool_coif":
            {
                var c = new Canvas(18, 13);
                c.Ellipse(9, 7.2f, 7.6f, 6.6f, cloth);
                c.Rect(2, 7.5f, 16, 12, clothDk, -0.05f);
                if (v == "f") for (int y = 5; y < 13; y++) for (int x = 3; x < 15; x++) if (InEl(x + 0.5f, y + 0.5f, 9, 9.5f, 4.8f, 4.8f)) c.Clear(x, y);
                if (v == "s") for (int y = 5; y < 13; y++) for (int x = 9; x < 18; x++) if (InEl(x + 0.5f, y + 0.5f, 14.5f, 9.5f, 4.5f, 4.8f)) c.Clear(x, y);
                return c;
            }
            case "felt_bonnet":
            {
                var c = new Canvas(18, 11);
                c.Ellipse(9, 6.2f, 7.8f, 5.2f, cloth);
                c.Rect(1, 7.5f, 17, 9.8f, clothDk, -0.05f);
                if (v != "b") c.Rect(13, 3, 15, 7, trim, 0.25f);
                return c;
            }
            case "sea_cap":
            {
                var c = new Canvas(18, 11);
                c.Ellipse(9, 6.8f, 7.6f, 5.4f, leather);
                c.Rect(1.5f, 7.8f, 16.5f, 9.6f, clothDk, -0.05f);
                return c;
            }
            case "cabasset":
            {
                // Pear-stalk Renaissance steel helm with upturned brim.
                var c = new Canvas(18, 13);
                c.Fill((x, y) => InEl(x, y, 9, 8.5f, 6.4f, 6.8f) && y < 9f, (x, y) => new Vector3((x - 9) / 7, (y - 8) / 8, 0.6f), plate);
                c.Rect(8, 0, 10, 3, plate, 0.2f); // pear stalk
                c.Rect(1, 8.5f, 17, 10.5f, plate, -0.05f);
                c.Rect(2, 10, 16, 11, brass);
                return c;
            }
            case "steppe_plumed_helm":
            {
                // Conical steppe steel helm with fur brim and tall horsetail crest.
                var c = new Canvas(18, 17);
                c.Body(4, 13, y => (9 - (y - 3) * 0.78f, 9 + (y - 3) * 0.78f), iron);
                c.Rect(8, 0, 10, 5, cloth); // horsetail plume
                c.Rect(1.5f, 12.5f, 16.5f, 15, fur);
                if (v != "f") c.Rect(2.5f, 14.5f, 15.5f, 17, mail);
                return c;
            }
            case "vendel_helm":
            {
                // Crested Nordic Vendel spectacle helm with brass brow-band and nasal-mask.
                var c = new Canvas(18, 15);
                c.Fill((x, y) => InEl(x, y, 9, 9.5f, 7.6f, 7.5f) && y < 10.5f, (x, y) => new Vector3((x - 9) / 8, (y - 9) / 8, 0.6f), iron);
                c.Rect(8, 1, 10, 9, brass, 0.3f); // sagittal crest
                c.Rect(1.5f, 8.5f, 16.5f, 10.5f, brass, 0.2f); // brow band
                if (v == "f") { c.Rect(4, 10.5f, 14, 13.5f, iron); c.Clear(6, 11); c.Clear(7, 11); c.Clear(10, 11); c.Clear(11, 11); }
                else if (v == "s") { c.Rect(11, 10.5f, 16.5f, 13.5f, iron); c.Rect(2, 10.5f, 10, 14.5f, mail); }
                else { c.Rect(2, 10.5f, 16, 14.5f, mail); }
                return c;
            }
            case "nasal":
            {
                var c = new Canvas(18, 13);
                c.Body(0.3f, 9, y => (9 - 1 - y * 0.85f, 9 + 1 + y * 0.85f), plate);
                c.Rect(1, 8, 17, 10.5f, iron);
                if (v == "f") c.Rect(8, 8, 10, 13, iron, 0.1f);
                if (v == "s") c.Rect(15, 8, 17, 13, iron, 0.1f);
                if (v != "f") c.Rect(2, 10.5f, v == "s" ? 11 : 16, 13, mail);
                return c;
            }
            case "brigand_hat":
            {
                var c = new Canvas(22, 12);
                c.Ellipse(11, 7, 6.2f, 5.5f, leather);
                c.Rect(1, 8.5f, 21, 10.2f, leather, -0.12f);
                c.Rect(5, 7, 17, 8.5f, trim, 0.1f);
                return c;
            }
            case "sallet": case "sallet_visored":
            case "sallet_crest":
            case "sallet_bevor":
            {
                int top = kind == "sallet_crest" ? 3 : 0;
                var c = new Canvas(18, 13 + top + (kind == "sallet_bevor" ? 4 : 0));
                c.Fill((x, y) => InEl(x, y, 9, top + 8.2f, 8, 7.7f) && y < top + 9.3f, (x, y) => new Vector3((x - 9) / 9, (y - top - 8) / 9, 0.6f), plate);
                if (v == "s") c.Body(top + 7.5f, top + 12.8f, y => (0.3f, 9 - (y - top - 7.5f) * 0.6f), plate, -0.1f);
                else if (v == "b") c.Body(top + 8.5f, top + 12.8f, y => (1 + (y - top - 8.5f) * 0.4f, 17 - (y - top - 8.5f) * 0.4f), plate, -0.1f);
                else for (int x = 1; x < 17; x++) c.Set(x, top + 9, iron, 0.2f);
                if (kind == "sallet_crest") c.Rect(8, 0.5f, 10, top + 6, brass, 0.3f);
                if (kind == "sallet_bevor") c.Rect(3, top + 10.5f, 15, top + 16.5f, plate, -0.08f);
                return c;
            }
            case "spangen": case "spangen_spectacle":
            case "spangen_horns":
            case "spangen_wolf":
            {
                // The northern clans' helm: plain riveted cone, tall horns, or wolf-fur crest.
                var c = new Canvas(24, 15);
                c.Body(2.3f, 11, y => (12 - 1 - (y - 2.3f) * 0.82f, 12 + 1 + (y - 2.3f) * 0.82f), plate);
                c.Rect(4.5f, 9.5f, 19.5f, 11.5f, brass);
                for (int y = 3; y < 10; y++) c.Set(12, y, brass, 0.4f);
                if (v == "f") c.Rect(11, 10, 13, 15, iron, 0.1f);
                if (v == "s") c.Rect(18, 10, 20, 15, iron, 0.1f);
                if (kind == "spangen_wolf") c.Rect(6, 1, 18, 4.5f, fur);
                if (kind != "spangen_wolf")
                {
                    int hLen = kind == "spangen_horns" ? 8 : 6;
                    if (v != "s")
                        for (int i = 0; i < hLen; i++) { c.Set(Math.Max(0, 4 - i / 2), Math.Max(0, 8 - i), linen, 0.3f); c.Set(Math.Min(23, 20 + i / 2), Math.Max(0, 8 - i), linen, 0.3f); c.Set(Math.Max(0, 5 - i / 2), Math.Max(0, 8 - i), linen); c.Set(Math.Min(23, 19 + i / 2), Math.Max(0, 8 - i), linen); }
                    else for (int i = 0; i < hLen; i++) { c.Set(Math.Max(0, 11 - i / 2), Math.Max(0, 7 - i), linen, 0.3f); c.Set(Math.Max(0, 12 - i / 2), Math.Max(0, 7 - i), linen); }
                }
                return c;
            }
            case "turban":
            {
                // Linen wound in bands over a small spiked steel cap (the south).
                var c = new Canvas(20, 14);
                c.Fill((x, y) => InEl(x, y, 10, 10, 9.4f, 7.6f) && y < 12.5f && y > 3, (x, y) => new Vector3((x - 10) / 10, (y - 9) / 9, 0.6f), linen);
                for (int x = 0; x < 20; x++) for (int y = 4; y < 13; y++) if ((y + x / 3) % 3 == 0) c.Shade(x, y, -0.22f);
                c.Body(0.3f, 4.5f, y => (10 - 0.4f - y * 0.55f, 10 + 0.4f + y * 0.55f), steel);
                if (v != "b") c.Set(v == "s" ? 15 : 10, 8, brass, 0.7f);
                return c;
            }
            case "coif":
            {
                // A mail hood: rings over the crown and down to the shoulders, open for the face.
                var c = new Canvas(18, 15);
                c.Ellipse(9, 7.5f, 8.4f, 7.4f, mail);
                c.Rect(0.6f, 7, 17.4f, 15, mail, -0.05f);
                if (v == "f") for (int y = 4; y < 14; y++) for (int x = 0; x < 18; x++) { if (InEl(x + 0.5f, y + 0.5f, 9, 9.6f, 5.4f, 5.4f)) c.Clear(x, y); }
                if (v == "s") for (int y = 4; y < 14; y++) for (int x = 9; x < 18; x++) { if (InEl(x + 0.5f, y + 0.5f, 15.6f, 9.8f, 4.4f, 5.4f)) c.Clear(x, y); }
                for (int x = 1; x < 17; x++) c.Shade(x, 14, -0.3f);
                if (v != "b") for (int x = 3; x < 15; x++) c.Set(x, 3, leather, 0.35f); // the band that ties it at the brow
                return c;
            }
            case "steppe":
            case "steppe_mask":
            case "steppe_horns":
            {
                // A tall steel cone with a fur brim (plus iron war-mask or side horns).
                var c = new Canvas(20, 17);
                c.Body(2, 13, y => (10 - 0.8f - (y - 2) * 0.68f, 10 + 0.8f + (y - 2) * 0.68f), plate);
                c.Rect(1.5f, 11.5f, 18.5f, 15.5f, fur);
                for (int x = 1; x < 19; x += 2) c.Shade(x, 15, -0.3f);
                c.Body(0, 2.5f, y => (9.2f - y * 0.2f, 10.8f + y * 0.2f), trim);
                for (int y = 4; y < 11; y++) c.Set(10, y, brass, 0.4f);
                if (kind == "steppe_mask" && v != "b") { c.Rect(v == "s" ? 13 : 6, 13.5f, v == "s" ? 18 : 14, 17, iron, 0.1f); }
                if (kind == "steppe_horns" && v != "s")
                    for (int i = 0; i < 5; i++) { c.Set(3 - i / 2, 10 - i, linen, 0.3f); c.Set(17 + i / 2, 10 - i, linen, 0.3f); }
                return c;
            }
            case "spike":
            {
                // A tall onion-pointed steel helm with a mail veil over the neck and cheeks (the south).
                var c = new Canvas(18, 18);
                c.Fill((x, y) => InEl(x, y, 9, 10, 7.4f, 6.6f) && y < 10.5f && y > 3.5f, (x, y) => new Vector3((x - 9) / 8, (y - 9) / 8, 0.6f), plate);
                c.Body(0.3f, 4.5f, y => (9 - 0.3f - y * 0.4f, 9 + 0.3f + y * 0.4f), steel);
                c.Rect(1.4f, 10, 16.6f, 11.5f, brass);
                if (v == "f") { c.Rect(1.6f, 11.5f, 4.5f, 18, mail); c.Rect(13.5f, 11.5f, 16.4f, 18, mail); }
                else c.Rect(v == "s" ? 1.6f : 1.6f, 11.5f, v == "s" ? 12 : 16.4f, 18, mail);
                return c;
            }
            case "barbute":
            case "barbute_crest":
            {
                // A close steel helm down to the jaw with a T-shaped opening for the eyes and mouth (plus optional brass crest).
                int top = kind == "barbute_crest" ? 3 : 0;
                var c = new Canvas(18, 19 + top);
                c.Fill((x, y) => InEl(x, y, 9, top + 9.5f, 8.2f, 9.2f) && y > top + 0.3f, (x, y) => new Vector3((x - 9) / 9, (y - top - 8) / 10, 0.6f), plate);
                if (v == "f") { for (int x = 4; x < 14; x++) c.Set(x, top + 8, ink); for (int y = top + 8; y < top + 17; y++) { c.Set(8, y, ink); c.Set(9, y, ink); } }
                else if (v == "s") for (int y = top + 8; y < top + 17; y++) c.Set(16, y, ink);
                for (int y = top + 1; y < top + 8; y++) c.Set(9, y, iron, 0.3f); // the ridge
                if (kind == "barbute_crest") c.Rect(8, 0.5f, 10, top + 5, brass, 0.35f);
                return c;
            }
            case "furcap":
            {
                // A round fur cap with flaps over the ears, a small steel crown on top (the steppe's poor riders).
                var c = new Canvas(20, 15);
                c.Ellipse(10, 8, 9.2f, 7, fur);
                c.Rect(0.8f, 7, 19.2f, 11, fur);
                if (v == "f") { c.Rect(0.8f, 11, 4, 15, fur, -0.1f); c.Rect(16, 11, 19.2f, 15, fur, -0.1f); }
                else if (v == "s") c.Rect(5, 11, 9, 15, fur, -0.1f);
                c.Ellipse(10, 4, 4.2f, 3.4f, plate);
                for (int x = 1; x < 19; x += 2) c.Shade(x, 10, -0.3f);
                return c;
            }
            case "bucket":
            {
                // A flat-topped helm with a cross of brass over the eye slit (the Order).
                var c = new Canvas(18, 20);
                c.Rect(1.6f, 0.3f, 16.4f, 20, plate);
                for (int x = 0; x < 18; x++) c.Shade(x, 1, -0.4f);
                if (v == "f")
                {
                    for (int x = 3; x < 15; x++) if (x is not (8 or 9)) c.Set(x, 8, ink);
                    c.Rect(8, 3, 10, 18, brass, 0.1f);
                    c.Rect(3, 10, 15, 11.6f, brass, 0.1f);
                }
                else if (v == "s") for (int x = 10; x < 17; x++) c.Set(x, 8, ink);
                else c.Rect(8, 3, 10, 18, brass, 0.3f);
                return c;
            }
            case "armet":
            {
                // Closed visored armet: rounded skull, pointed snout visor, tight neck bevor.
                var c = new Canvas(19, 20);
                c.Fill((x, y) => InEl(x, y, 9.5f, 8.5f, 7.8f, 8.2f) && y > 0.3f, (x, y) => new Vector3((x - 9.5f) / 8, (y - 7.5f) / 9, 0.6f), plate);
                c.Body(10.5f, 19.8f, y => (3.5f + (y - 10.5f) * 0.25f, 15.5f - (y - 10.5f) * 0.25f), plate, -0.05f);
                if (v == "f")
                {
                    for (int x = 4; x < 15; x++) if (x is not 9) c.Set(x, 8, ink);
                    for (int y = 9; y < 14; y++) c.Set(9, y, steel, 0.5f);
                    foreach (var (bx, by) in new[] { (6, 11), (12, 11), (7, 13), (11, 13) }) c.Set(bx, by, ink);
                }
                else if (v == "s")
                {
                    c.Body(6f, 14f, y => (12f, 18.2f - MathF.Abs(y - 9.5f) * 0.7f), plate, 0.1f);
                    for (int x = 12; x < 18; x++) c.Set(x, 8, ink);
                }
                else
                {
                    for (int y = 2; y < 18; y++) c.Shade(9, y, -0.25f);
                    for (int x = 3; x < 16; x++) c.Shade(x, 12, -0.25f);
                }
                return c;
            }
            case "bascinet":
            {
                // Pointed houndskull bascinet with a mail aventail over the shoulders.
                var c = new Canvas(19, 20);
                c.Body(0.5f, 12.5f, y => (9.5f - 1.5f - y * 0.65f, 9.5f + 1.5f + y * 0.65f), plate);
                c.Rect(2, 12, 17, 19.8f, mail);
                if (v == "f")
                {
                    for (int x = 4; x < 15; x++) if (x is not 9) c.Set(x, 7, ink);
                    c.Body(7f, 13.5f, y => (7.5f, 11.5f), steel, 0.2f);
                    foreach (var (bx, by) in new[] { (6, 10), (12, 10) }) c.Set(bx, by, ink);
                }
                else if (v == "s")
                {
                    c.Body(6f, 12.5f, y => (12f, 18.6f - MathF.Abs(y - 9f) * 0.75f), plate, 0.12f);
                    for (int x = 12; x < 18; x++) c.Set(x, 7, ink);
                }
                return c;
            }
            case "gjermundbu":
            {
                // Norse spectacle helm: riveted dome, iron brow-goggles, nasal and mail aventail.
                var c = new Canvas(20, 16);
                c.Fill((x, y) => InEl(x, y, 10, 9.5f, 8.2f, 8.2f) && y < 10.5f, (x, y) => new Vector3((x - 10) / 8, (y - 8) / 8, 0.6f), plate);
                for (int y = 2; y < 10; y++) c.Set(10, y, brass, 0.4f);
                c.Rect(2, 9.5f, 18, 11.2f, iron, 0.05f);
                if (v == "f")
                {
                    c.Rect(9, 10, 11, 15.5f, iron, 0.1f);
                    for (int x = 4; x < 8; x++) c.Set(x, 12, iron);
                    for (int x = 12; x < 16; x++) c.Set(x, 12, iron);
                }
                else if (v == "s") c.Rect(16, 10, 18, 15.5f, iron, 0.1f);
                if (v != "f") c.Rect(2, 11, v == "s" ? 12 : 18, 15.8f, mail);
                return c;
            }
            case "morion":
            {
                // Swept-brim combed morion (League & marine infantry).
                var c = new Canvas(22, 16);
                c.Fill((x, y) => InEl(x, y, 11, 11, 7.6f, 8.5f) && y < 12f, (x, y) => new Vector3((x - 11) / 8, (y - 10) / 8, 0.6f), plate);
                c.Body(0.5f, 5f, y => (10f, 12f), steel, 0.15f); // tall comb
                for (int x = 1; x < 21; x++)
                {
                    float lift = MathF.Abs(x - 11) * 0.22f;
                    c.Set(x, (int)(12.5f - lift), plate, 0.1f);
                    c.Set(x, (int)(13.5f - lift), iron, -0.05f);
                }
                return c;
            }
            case "kulah":
            {
                // Domed Kulah-Khud with nasal bar, twin brow-plumes and mail aventail.
                var c = new Canvas(20, 19);
                c.Fill((x, y) => InEl(x, y, 10, 11, 7.6f, 8.2f) && y < 12f, (x, y) => new Vector3((x - 10) / 8, (y - 10) / 8, 0.6f), plate);
                for (int y = 0; y < 4; y++) c.Set(10, y, brass, 0.5f); // top spike
                c.Rect(2.5f, 10.5f, 17.5f, 12.2f, brass);
                if (v == "f")
                {
                    c.Rect(9, 10, 11, 16, steel, 0.2f);
                    for (int i = 0; i < 4; i++) { c.Set(6 - i / 2, 7 - i, cloth, 0.3f); c.Set(14 + i / 2, 7 - i, cloth, 0.3f); }
                }
                else if (v == "s")
                {
                    c.Rect(15.5f, 10, 17.5f, 16, steel, 0.2f);
                    for (int i = 0; i < 4; i++) c.Set(13 - i / 2, 7 - i, cloth, 0.3f);
                }
                c.Rect(2.5f, 12, v == "s" ? 13 : 17.5f, 18.8f, mail);
                return c;
            }
            case "greathelm_horns":
            case "greathelm_wings":
            case "greathelm_crown":
            case "greathelm_sun":
            {
                // Ornamented greathelms (7px headroom above the 18x21 barrel): Teutonic horns, swept wings, or royal crown.
                var c = new Canvas(28, 28);
                int ox = 5, oy = 7;
                c.Rect(ox + 1.3f, oy + 0.3f, ox + 16.7f, oy + 21, plate);
                foreach (var (cx, cy) in new[] { (1, 0), (2, 0), (1, 1), (16, 0), (15, 0), (16, 1) }) c.Clear(ox + cx, oy + cy);
                for (int x = 0; x < 18; x++) { c.Shade(ox + x, oy, -0.5f); c.Shade(ox + x, oy + 1, -0.3f); }
                if (v != "b")
                    for (int y = 0; y < 21; y++) for (int x = 0; x < 18; x++)
                        if (c.Has(ox + x, oy + y)) c.Set(ox + x, oy + y, plate, (x is 4 or 5 ? 0.78f : 0.62f) - MathF.Max(0, x - 5) * 0.022f - (x < 2 ? 0.1f : 0) - (y < 2 ? 0.2f : 0));
                if (v == "f")
                {
                    for (int x = 3; x < 15; x++) if (x is not (8 or 9)) { c.Set(ox + x, oy + 8, ink); c.Set(ox + x, oy + 9, ink); }
                    c.Rect(ox + 8, oy + 10, ox + 10, oy + 20, brass, 0.1f);
                }
                else if (v == "s") { for (int x = 10; x < 17; x++) { c.Set(ox + x, oy + 8, ink); c.Set(ox + x, oy + 9, ink); } }
                else
                {
                    for (int y = 0; y < 21; y++) for (int x = 0; x < 18; x++)
                        if (c.Has(ox + x, oy + y)) c.Set(ox + x, oy + y, plate, 0.6f - MathF.Abs(x - 8.5f) * 0.018f - (y > 12 ? (y - 12) * 0.02f : 0));
                    for (int y = 2; y < 18; y++) { c.Shade(ox + 8, oy + y, -0.3f); c.Shade(ox + 9, oy + y, 0.2f); }
                }
                if (kind == "greathelm_horns")
                {
                    if (v != "s")
                        for (int i = 0; i < 9; i++)
                        {
                            int lx = ox + 1 - i / 2 + (i > 5 ? (i - 5) : 0), rx = ox + 16 + i / 2 - (i > 5 ? (i - 5) : 0), hy = oy + 3 - i;
                            c.Set(lx, hy, linen, 0.25f); c.Set(lx + 1, hy, linen, -0.05f);
                            c.Set(rx, hy, linen, 0.25f); c.Set(rx - 1, hy, linen, -0.05f);
                        }
                    else
                        for (int i = 0; i < 9; i++) { int hx = ox + 8 - i / 2 + (i > 5 ? (i - 5) : 0), hy = oy + 2 - i; c.Set(hx, hy, linen, 0.25f); c.Set(hx + 1, hy, linen); }
                }
                else if (kind == "greathelm_wings")
                {
                    if (v != "s")
                        for (int i = 0; i < 9; i++)
                        {
                            int lx = ox + 1 - i / 2, rx = ox + 16 + i / 2, wy = oy + 4 - i;
                            for (int k = 0; k < 3; k++) { c.Set(lx - k, wy, linen, 0.72f - k * 0.12f); c.Set(rx + k, wy, linen, 0.72f - k * 0.12f); }
                        }
                    else
                        for (int i = 0; i < 9; i++)
                        {
                            int wx = ox + 7 - i / 2, wy = oy + 4 - i;
                            for (int k = 0; k < 4; k++) c.Set(wx - k, wy, linen, 0.72f - k * 0.1f);
                        }
                }
                else if (kind == "greathelm_sun") SunCrest(c, ox, oy, v);
                else // greathelm_crown
                {
                    c.Rect(ox + 2, oy - 1, ox + 16, oy + 1, brass, 0.25f);
                    foreach (int px in new[] { ox + 3, ox + 7, ox + 10, ox + 14 }) { c.Set(px, oy - 3, brass, 0.5f); c.Set(px, oy - 2, brass, 0.35f); }
                }
                return c;
            }
            default: // greathelm
            {
                var c = new Canvas(18, 21);
                c.Rect(1.3f, 0.3f, 16.7f, 21, plate);
                foreach (var (cx, cy) in new[] { (1, 0), (2, 0), (1, 1), (16, 0), (15, 0), (16, 1) }) c.Clear(cx, cy); // the crown's corners rounded off
                for (int x = 0; x < 18; x++) { c.Shade(x, 0, -0.5f); c.Shade(x, 1, -0.3f); }
                if (v != "b") // a barrel lit from the upper left: a gleam left of centre, easing into shade on the right, not split in two
                    for (int y = 0; y < 21; y++) for (int x = 0; x < 18; x++)
                        if (c.Has(x, y)) c.Set(x, y, plate, (x is 4 or 5 ? 0.78f : 0.62f) - MathF.Max(0, x - 5) * 0.022f - (x < 2 ? 0.1f : 0) - (y < 2 ? 0.2f : 0)); // a barrel, not a slab
                if (v == "f")
                {
                    for (int x = 3; x < 15; x++) if (x is not (8 or 9)) { c.Set(x, 8, ink); c.Set(x, 9, ink); }
                    c.Rect(8, 10, 10, 20, brass, 0.1f);
                    foreach (var (bx, by) in new[] { (12, 13), (14, 13), (12, 15), (14, 15), (12, 17), (14, 17) }) c.Set(bx, by, ink);
                }
                else if (v == "s") { for (int x = 10; x < 17; x++) { c.Set(x, 8, ink); c.Set(x, 9, ink); } }
                else
                {
                    // The back: rounded plates meeting at a riveted seam down the middle, a band round the crown and a
                    // dark lip over the neck, so a rank seen from behind reads as helms, not as one pale slab.
                    for (int y = 0; y < 21; y++)
                        for (int x = 0; x < 18; x++) if (c.Has(x, y)) c.Set(x, y, plate, 0.6f - MathF.Abs(x - 8.5f) * 0.018f - (y > 12 ? (y - 12) * 0.02f : 0)); // even steel (the barrel shading split it in two)
                    for (int y = 2; y < 18; y++) { c.Shade(8, y, -0.3f); c.Shade(9, y, 0.2f); }
                    for (int x = 2; x < 17; x++) { c.Shade(x, 6, -0.28f); c.Shade(x, 7, 0.15f); }
                    for (int x = 2; x < 17; x++) { c.Shade(x, 18, -0.3f); c.Shade(x, 19, -0.2f); c.Shade(x, 20, -0.2f); }
                    foreach (var (bx, by) in new[] { (4, 6), (13, 6), (4, 15), (13, 15) }) c.Set(bx, by, brass, 0.6f);
                }
                return c;
            }
        }
    }

    static (float, float) TorsoSpan(float y)
    {
        float half = y < 3 ? 6.5f + y * 1.0f : y < 14 ? 9.5f - (y - 3) * 0.08f : 8.6f + (y - 14) * 0.15f;
        return (10 - half, 10 + half);
    }

    static (float, float) SideSpan(float y)
    {
        float half = y < 3 ? 3.5f + y * 0.9f : 6.2f;
        return (6.5f - half, 6.5f + half + (y > 3 && y < 12 ? 0.6f : 0));
    }

    Canvas Torso(string body, string v)
    {
        body = Sound2D(body);
        bool side = v == "s";
        var c = new Canvas(side ? 13 : 20, 23);
        Func<float, (float, float)> span = side ? SideSpan : TorsoSpan;
        var m = body switch { "gambeson" or "gambeson_fur" => quilt, "mail" or "mail_hauberk" or "mail_fur" => mail, "plate" or "plate_fluted" or "plate_surcoat" or "plate_gilded" or "plate_fur" or "breastplate" => plate, "fur" => clothDk, "rags" => rag, "shroud" => shroud, "robe" => robe,
            "lamellar" or "lamellar_gilded" or "scale" or "scale_iron" => plate, "deel" or "deel_fur" => cloth, "brigandine" or "brigandine_gilded" or "coatofplates" => felt, "leather" or "oilskin_coat" => leather, _ => cloth };
        if (body == "bones") return Ribs(c, span, side);
        if (LoreTorso(body, v) is { } loreT) return loreT;
        if (PeopleTorso(body, v) is { } own) return own;
        if (body is "plate" or "plate_fluted" or "plate_surcoat" or "plate_gilded" or "plate_fur")
        {
            PlateTorso(c, v);
            if (body == "plate_gilded")
            {
                c.Body(1.5f, 3.2f, span, brass, 0.4f);
                c.Body(13.5f, 15.6f, span, brass, 0.35f);
                if (v == "f") for (int y = 4; y < 13; y++) c.Set(10, y, brass, 0.5f);
            }
            else if (body == "plate_fur")
            {
                c.Body(0, 4.2f, span, fur);
                for (int x = 1; x < c.W - 1; x += 2) c.Shade(x, 4, -0.35f);
            }
        }
        else if (body == "breastplate")
        {
            c.Body(0, 23, span, cloth);
            c.Body(1.5f, 13.5f, span, plate);
            c.Body(13.5f, 15.6f, span, leather);
            if (v == "f") { c.Set(9, 14, brass, 0.6f); c.Set(10, 14, brass, 0.6f); }
        }
        else if (body == "coatofplates")
        {
            c.Body(0, 23, span, felt);
            for (int y = 3; y < 14; y += 3) for (int x = 2; x < c.W - 2; x += 3) if (c.Has(x, y)) c.Set(x, y, steel, 0.55f);
            c.Body(13.5f, 15.6f, span, leather);
        }
        else if (body is "scale" or "scale_iron")
        {
            c.Body(0, 23, span, body == "scale" ? brass : iron, 0.1f);
            for (int y = 2; y < 16; y++) for (int x = 0; x < c.W; x++)
                if (c.Has(x, y) && (y % 2 == 0) && ((x + y) % 3 == 0)) c.Shade(x, y, -0.35f);
            c.Body(13.5f, 15.6f, span, leather);
            c.Body(15.6f, 23, span, clothDk);
        }
        else
        {
            c.Body(0, 23, span, m);
            if (body == "tunic") c.Body(20.5f, 23, span, clothDk);
            if (body == "fyrd_smock") { c.Body(0, 23, span, cloth); c.Body(0, 2.5f, span, clothDk); c.Body(19.5f, 23, span, trim, -0.1f); }
            if (body == "linen_doublet") { c.Body(0, 14, span, cloth); if (v == "f") for (int x = 6; x < 15; x += 4) for (int y = 4; y < 12; y += 3) c.Set(x, y, trim, 0.35f); c.Body(15.5f, 23, span, clothDk); }
            if (body == "sailor_vest") { c.Body(0, 23, span, cloth); if (v == "f") c.Rect(8, 1, 12, 14, trim); c.Body(13.5f, 16, span, clothDk); }
            if (body == "marsh_smock") { c.Body(0, 23, span, clothDk); for (int y = 3; y < 22; y += 4) for (int x = 3; x < c.W - 3; x += 3) if (c.Has(x, y)) c.Set(x, y, cloth, 0.15f); }
            if (body == "novice_habit") { c.Body(0, 23, span, clothDk); if (v != "s") c.Rect(6.5f, 1, 13.5f, 23, cloth); }
            if (body == "padded_habit") { c.Body(0, 23, span, quilt); if (v != "s") c.Rect(6.5f, 1, 13.5f, 23, clothDk); for (int y = 4; y < 22; y += 4) c.Shade(c.W / 2, y, -0.25f); }
            if (body == "crag_tunic") { c.Body(0, 4, span, clothDk); c.Body(4, 23, span, leather); for (int y = 5; y < 21; y += 4) for (int x = 3; x < c.W - 3; x += 4) if (c.Has(x, y)) c.Set(x, y, cloth, 0.2f); }
            if (body == "mariner_jerkin") { c.Body(0, 23, span, leather); c.Body(0, 3.5f, span, clothDk); if (v == "f") for (int y = 4; y < 14; y += 3) c.Set(10, y, brass, 0.35f); }
            if (body == "wolf_hide") { c.Body(0, 8, span, fur); c.Body(8, 23, span, leather); }
            if (body == "raider_hide") { c.Body(0, 5, span, fur); c.Body(5, 23, span, leather); }
            if (body == "oilskin_coat") { c.Body(0, 4.5f, span, clothDk); if (v == "f") for (int y = 4; y < 22; y += 3) c.Set(10, y, brass, 0.55f); }
            if (body == "slashed_doublet") { c.Body(0, 14, span, cloth); if (v == "f") for (int x = 5; x < 16; x += 3) for (int y = 3; y < 13; y += 2) c.Set(x, y, trim, 0.5f); c.Body(15.5f, 23, span, clothDk); }
            if (body == "crag_plaid") { c.Body(0, 5, span, fur); for (int y = 5; y < 22; y += 3) for (int x = 2; x < c.W - 2; x += 3) if (c.Has(x, y)) c.Set(x, y, clothDk, 0.2f); }
            if (body == "bear_pelt") { c.Body(0, 12, span, fur); c.Body(12, 23, span, leather); if (v == "f") { c.Rect(4, 3, 6, 13, leather); c.Rect(14, 3, 16, 13, leather); } }
            if (body == "kazaghand") { c.Body(0, 23, span, cloth); c.Body(13.5f, 16, span, trim); c.Body(20, 23, span, brass, 0.2f); if (v == "f") for (int y = 2; y < 13; y += 3) c.Set(10, y, brass, 0.55f); }
            if (body == "corsair_vest") { c.Body(0, 23, span, clothDk); if (v == "f") c.Rect(7.5f, 1, 12.5f, 14, trim); c.Body(13.5f, 16.5f, span, cloth); }
            if (body == "lacquered_lamellar") { c.Body(0, 23, span, clothDk); for (int y = 3; y < 14; y += 3) c.Body(y, y + 1.5f, span, brass, 0.25f); c.Body(13.5f, 16, span, leather); }
            if (body == "reed_cloak") { c.Body(0, 23, span, leather); for (int y = 2; y < 22; y += 3) for (int x = 2; x < c.W - 2; x += 2) if (c.Has(x, y)) c.Set(x, y, clothDk, 0.25f); }
            if (body == "grey_plate_surcoat") { c.Body(0, 23, span, iron); if (v != "s") c.Rect(6, 1, 14, 23, clothDk); c.Body(13.5f, 15.8f, span, leather); }
            if (body == "leather") { for (int x = 3; x < c.W - 3; x += 3) for (int y = 4; y < 13; y += 3) if (c.Has(x, y)) c.Set(x, y, brass, 0.35f); }
        }
        // Belt with a buckle.
        if (body is not ("plate" or "plate_gilded" or "plate_fur" or "breastplate" or "coatofplates" or "scale")) c.Body(13.5f, 15.6f, span, leather); // (the plate map has its own)
        if (v == "f" && body is not ("plate" or "plate_gilded" or "plate_fur")) { c.Set(9, 14, brass, 0.7f); c.Set(10, 14, brass, 0.7f); c.Set(9, 15, brass, 0.4f); c.Set(10, 15, brass, 0.4f); }
        if (v == "f" && body is "tunic" or "gambeson")
            foreach (var (x, y) in new[] { (9, 0), (10, 0), (9, 1), (10, 1), (10, 2) }) c.Set(x, y, skin, 0.4f);
        if (body is "gambeson" or "gambeson_fur") // a thick quilted coat with a standing collar
        {
            for (int x = 0; x < c.W; x++) { c.Shade(x, 0, 0.15f); c.Shade(x, 1, 0.1f); c.Shade(x, 2, -0.35f); }
            if (body == "gambeson_fur") c.Body(0, 3.5f, span, fur);
            if (v == "f") for (int y = 3; y < 23; y++) if (y < 13 || y > 15) c.Shade(10, y, -0.3f); // laced down the front
        }
        if (body == "rags") // bare green shoulders and a torn hem, patched with the side's cloth
        {
            c.Area((x, y) => y < 3.5f && x >= span(y).Item1 && x <= span(y).Item2, gskin);
            for (int x = 1; x < c.W; x += 3) { c.Clear(x, 22); c.Clear(x + 1, 22); c.Clear(x, 21); }
            c.Rect(c.W * 0.55f, 8, c.W * 0.55f + 3.5f, 11.5f, cloth);
        }
        if (body == "shroud") // grey shoulders through a torn grave cloth
        {
            c.Area((x, y) => y < 3.5f && x >= span(y).Item1 && x <= span(y).Item2, pale);
            for (int x = 0; x < c.W; x += 2) { c.Clear(x, 22); if (x % 4 == 0) c.Clear(x, 21); }
        }
        if (body == "robe") // a dark robe to the ground, a pale cord and a hem of the side's colour
        {
            c.Body(13.5f, 15.6f, span, linen, -0.2f);
            for (int x = 0; x < c.W; x++) c.Shade(x, 22, -0.3f);
        }
        if (body is "lamellar" or "lamellar_gilded") // rows of small laced plates, a cloth skirt below the belt
        {
            for (int y = 1; y < 14; y++) for (int x = 0; x < c.W; x++)
            {
                int row = y % 3;
                if (row == 0) c.Shade(x, y, -0.4f);                                  // the gap under each row
                else if (row == 1) c.Shade(x, y, 0.18f);                             // the lit top edge of the plates
                if (row != 0 && (x + (y / 3 % 2) * 2) % 4 == 0) c.Shade(x, y, -0.3f); // the joins, staggered row on row
            }
            for (int y = 3; y < 14; y += 3) for (int x = 2 + y / 3 % 2 * 2; x < c.W - 1; x += 4) if (c.Has(x, y)) c.Set(x, y, body == "lamellar_gilded" ? brass : trim, 0.45f); // the lacing
            if (body == "lamellar_gilded") c.Body(1.5f, 3.2f, span, brass, 0.4f);
            c.Body(15.6f, 23, span, clothDk);
            for (int x = 0; x < c.W; x++) c.Shade(x, 22, -0.25f);
        }
        if (body is "mail" or "mail_fur") // a hauberk: a padded collar showing at the neck, rings to the thighs, a ragged hem
        {
            c.Body(0, 2.2f, span, body == "mail_fur" ? fur : quilt, 0.05f);
            if (body == "mail_fur") c.Body(2.2f, 4.2f, span, fur);
            for (int x = 0; x < c.W; x += 2) if (c.Has(x, 22)) c.Clear(x, 22);
            if (v == "f") for (int y = 16; y < 23; y++) c.Shade(10, y, -0.35f); // the split skirt for walking and riding
        }
        if (body is "deel" or "deel_fur") // a long coat wrapped left over right, a trim down the overlap and a wide sash
        {
            if (v == "f") for (int y = 0; y < 23; y++) { int x = (int)(6 + y * 0.35f); c.Set(x, y, trim, 0.5f); c.Set(x + 1, y, trim, 0.35f); }
            c.Body(13, 16, span, trim, -0.1f);
            c.Area((x, y) => y < (body == "deel_fur" ? 5 : 3) && x >= span(y).Item1 && x <= span(y).Item2, fur);
        }
        if (body is "brigandine" or "brigandine_gilded") // the side's cloth over riveted plates: each band of plates lit on top, shadowed under, studs in rows
        {
            for (int y = 1; y < 13; y++) for (int x = 0; x < c.W; x++)
            {
                int row = y % 3;
                c.Shade(x, y, row == 0 ? -0.22f : row == 1 ? 0.12f : 0);
                c.Shade(x, y, -MathF.Abs(x - (c.W - 1) / 2f) * 0.025f); // rounds over the chest
            }
            if (!side) for (int y = 1; y < 13; y++) c.Shade(c.W / 2, y, -0.18f); // the front (or back) seam
            for (int y = 2; y < 13; y += 3) for (int x = 2 + y % 2; x < c.W - 1; x += 3) if (c.Has(x, y)) c.Set(x, y, brass, 0.6f);
            c.Body(15.6f, 23, span, clothDk);
        }
        if (body == "fur") // a shaggy mantle over the shoulders
            c.Area((x, y) => y < 6.5f + 1.2f * MathF.Sin(x * 1.7f) && x >= span(y).Item1 - 0.6f && x <= span(y).Item2 + 0.6f, fur);
        return c;
    }

    /// A plate harness, pixelled by hand (the light from the upper left): a gorget at the neck, domed pauldrons with a lame
    /// below each, a breastplate with a ridge and a gleam, the belt, two lames of faulds and a mail hem.
    /// Digits are tones of the steel (0 deep shadow .. 4 highlight); l/k leather lit/dark, b brass, m mail, '.' bare.
    static readonly string[] PlateFront =
    {
        "......23333221......",
        ".233..01111110..221.",
        "23b43.23333221.23b21",
        "34443211111111232210",
        "34433234342221232210",
        "23322134342221122110",
        "01111033342221011110",
        "23322333342221122110",
        "21110333342211201110",
        "..2334333422221110..",
        "..2334333422221110..",
        "..1233333422211100..",
        "..0111111111111110..",
        "..llllllllllllllll..",
        "..lllllllbblllllll..",
        "..kkkkkkkkkkkkkkkk..",
        ".233b333333222b2110.",
        ".011111111111111110.",
        "23333333332222221110",
        "01111111111111111110",
        "mmmmmmmmmmmmmmmmmmmm",
        "mmmmmmmmmmmmmmmmmmmm",
        "m.m.m.m.m.m.m.m.m.m.",
    };
    static readonly string[] PlateBack =
    {
        "......23333221......",
        ".233..23333221..221.",
        "23443.23333221.23321",
        "34443211111111232210",
        "34433233332221232210",
        "23322133332221122110",
        "01111033332221011110",
        "23322333332221122110",
        "21110333332211201110",
        "..2333333322221110..",
        "..2333333322221110..",
        "..1233333322211100..",
        "..0111111111111110..",
        "..llllllllllllllll..",
        "..llllllllllllllll..",
        "..kkkkkkkkkkkkkkkk..",
        ".233333333332222110.",
        ".011111111111111110.",
        "23333333332222221110",
        "01111111111111111110",
        "mmmmmmmmmmmmmmmmmmmm",
        "mmmmmmmmmmmmmmmmmmmm",
        "m.m.m.m.m.m.m.m.m.m.",
    };
    static readonly string[] PlateSide =
    {
        "....23332....",
        "...0111110...",
        "..233b43321..",
        ".23444433210.",
        ".34444333210.",
        ".23333322110.",
        ".01111111100.",
        "122333334321.",
        "1223333344321",
        "1223333344321",
        "1223333334321",
        "1122333333210",
        "0111111111110",
        "lllllllllllll",
        "llllllllllbll",
        "kkkkkkkkkkkkk",
        "2333333332210",
        "0111111111110",
        "2333333332210",
        "0111111111110",
        "mmmmmmmmmmmmm",
        "mmmmmmmmmmmmm",
        "m.m.m.m.m.m.m",
    };

    void PlateTorso(Canvas c, string v) => PixelMap(c, v == "s" ? PlateSide : v == "b" ? PlateBack : PlateFront, new Mat(plate.Ramp[2]));

    /// Paint a hand-made pixel map: tone digits in `metal`, and the letters l, k (leather), b (brass), m (mail).
    void PixelMap(Canvas c, string[] rows, Mat metal)
    {
        static float L(int tone) => 0.45f + (tone - 2) / 4f;
        for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < rows[y].Length; x++)
            {
                char ch = rows[y][x];
                if (ch >= '0' && ch <= '4') c.Set(x, y, metal, L(ch - '0'));
                else if (ch == 'l') c.Set(x, y, leather, L(2));
                else if (ch == 'k') c.Set(x, y, leather, L(1));
                else if (ch == 'b') c.Set(x, y, brass, L(3));
                else if (ch == 'm') c.Set(x, y, mail, L(y == rows.Length - 1 ? 1 : 2));
            }
    }

    /// A skeleton's chest: a spine, the ribs round it and the hip bones, with nothing between.
    Canvas Ribs(Canvas c, Func<float, (float, float)> span, bool side)
    {
        float mid = c.W / 2f;
        c.Rect(mid - 1, 0, mid + 1, 23, bone, -0.05f);                                   // spine
        c.Area((x, y) => y < 2.5f && x >= span(y).Item1 + 1 && x <= span(y).Item2 - 1, bone); // collar bones
        for (int y = 4; y < 14; y += 2)
        {
            var (l, r) = span(y);
            if (side) c.Line(mid, y, r - 1, y + 1, bone, 0.5f);
            else { c.Line(l + 1.5f, y + 1, mid, y, bone, 0.5f); c.Line(mid, y, r - 1.5f, y + 1, bone, 0.5f); }
        }
        c.Body(17, 21, y => (mid - 4.5f + (y - 17) * 0.6f, mid + 4.5f - (y - 17) * 0.6f), bone, -0.1f); // pelvis
        return c;
    }

    Canvas Tabard(string v)
    {
        bool side = v == "s";
        var c = new Canvas(side ? 13 : 20, 23);
        // It hangs from below the collar and inside the shoulders, so the armour shows at the neck and on the shoulders.
        if (side) c.Body(3.5f, 23, y => (3.6f, 10f), cloth);
        else c.Body(3.5f, 23, y => (5.1f - y * 0.04f, 14.9f + y * 0.04f), cloth);
        c.Border(trim);
        if (!side)
        {
            Emblem(c, 10, 9.5f, 4f);
            for (int y = 18; y < 23; y++) c.Clear(10, y);
        }
        c.Body(13.5f, 15.6f, side ? _ => (3.2f, 10.2f) : _ => (4.2f, 15.8f), leather);
        return c;
    }

    void Emblem(Canvas c, float cx, float cy, float s)
    {
        switch (charge)
        {
            case Ironfield.Emblem.Chevron:
                c.Line(cx - s, cy + s * 0.6f, cx, cy - s * 0.5f, mark, 0.45f, 3);
                c.Line(cx, cy - s * 0.5f, cx + s, cy + s * 0.6f, mark, 0.45f, 3);
                break;
            case Ironfield.Emblem.Saltire:
                c.Line(cx - s, cy - s, cx + s, cy + s, mark, 0.45f, 3);
                c.Line(cx + s, cy - s, cx - s, cy + s, mark, 0.45f, 3);
                break;
            case Ironfield.Emblem.Lozenge:
                c.Area((x, y) => MathF.Abs(x - cx) + MathF.Abs(y - cy) * 0.8f <= s, mark);
                break;
            case Ironfield.Emblem.Bend:
                c.Line(cx - s, cy - s, cx + s, cy + s, mark, 0.7f, 3);
                break;
            case Ironfield.Emblem.Cross:
                c.Line(cx, cy - s, cx, cy + s, mark, 0.5f, 3);
                c.Line(cx - s, cy - s * 0.2f, cx + s, cy - s * 0.2f, mark, 0.5f, 3);
                break;
            case Ironfield.Emblem.Pale:
                c.Line(cx, cy - s, cx, cy + s, mark, 0.8f, 3);
                break;
            case Ironfield.Emblem.Fess:
                c.Line(cx - s, cy, cx + s, cy, mark, 0.8f, 3);
                break;
            case Ironfield.Emblem.Sun:
            case Ironfield.Emblem.Star:
                c.Area((x, y) => (x - cx) * (x - cx) + (y - cy) * (y - cy) <= s * s * 0.36f, mark);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * MathF.PI / 4;
                    c.Line(cx + MathF.Cos(a) * s * 0.7f, cy + MathF.Sin(a) * s * 0.7f, cx + MathF.Cos(a) * s, cy + MathF.Sin(a) * s, mark, 0.35f, 3);
                }
                break;
            default: break; // no charge (brigands)
        }
    }

    Canvas Cape()
    {
        var c = new Canvas(22, 30);
        c.Body(0, 30, y =>
        {
            float w = y < 4 ? 5.0f + y * 0.65f : 7.6f + (y - 4) * 0.12f;
            return (11f - w, 11f + w);
        }, clothDk);
        c.Rect(6.5f, 0, 15.5f, 2.2f, trim); // collar border
        c.Set(7, 1, steel); c.Set(14, 1, steel); // shoulder clasps
        for (int y = 4; y < 29; y++) { c.Shade(7, y, -0.35f); c.Shade(11, y, 0.25f); c.Shade(15, y, -0.35f); }
        for (int x = 2; x < 20; x += 4) { c.Clear(x, 29); if (x % 8 == 2) c.Clear(x, 28); }
        c.Soft = true; // cloth over the back, not a cut-out board
        return c;
    }

    Canvas Sleeve(string body)
    {
        body = Sound2D(body);
        if (LoreSleeve(body) is { } loreS) return loreS;
        if (PeopleSleeve(body) is { } own) return own;
        var c = new Canvas(8, 20);
        switch (body)
        {
            case "gambeson": case "gambeson_fur":
                c.Rect(1, 0, 7, 20, quilt); c.Rect(1, 0, 7, 2.5f, body == "gambeson_fur" ? fur : leather);
                for (int y = 5; y < 20; y += 3) for (int x = 0; x < 8; x++) c.Shade(x, y, -0.3f); // quilted round the arm
                break;
            case "fur": case "bear_pelt": case "wolf_hide": case "raider_hide": c.Rect(1.5f, 0, 6.5f, 20, leather); c.Rect(1, 0, 7, 5, fur); break;
            case "padded_habit": c.Rect(1, 0, 7, 20, quilt); c.Rect(1, 0, 7, 2.5f, clothDk); break;
            case "crag_tunic": case "mariner_jerkin": c.Rect(1.5f, 0, 6.5f, 20, leather); c.Rect(1, 0, 7, 3.5f, clothDk); break;
            case "linen_doublet": c.Rect(1, 0, 7, 20, cloth); c.Rect(2, 5, 6, 7, trim); break;
            case "sailor_vest": c.Rect(1.5f, 0, 6.5f, 20, trim); c.Rect(1, 0, 7, 2.5f, cloth); break;
            case "marsh_smock": case "novice_habit": case "fyrd_smock": c.Rect(1.5f, 0, 6.5f, 20, cloth); c.Rect(1.5f, 0, 6.5f, 2.5f, clothDk); break;
            case "rags": c.Rect(2, 0, 6, 20, gskin); c.Rect(1.5f, 0, 6.5f, 3, rag); break; // a thin bare arm
            case "bones": c.Rect(3, 0, 5, 20, bone); c.Ellipse(4, 10, 1.6f, 1.4f, bone, 0.1f); break; // a bare arm bone and its elbow
            case "shroud": c.Rect(2.2f, 0, 5.8f, 20, pale); c.Rect(1.5f, 0, 6.5f, 5, shroud); break;
            case "robe": c.Rect(1, 0, 7, 20, robe); c.Rect(0.5f, 16, 7.5f, 20, robe, -0.15f); break; // wide sleeves
            case "mail": case "mail_hauberk": case "mail_fur":
                c.Rect(1.5f, 0, 6.5f, 20, mail);
                c.Rect(1.5f, 0, 6.5f, 1.6f, leather); // a leather cuff at the wrist
                if (body == "mail_fur") c.Rect(1, 0, 7, 4, fur);
                break;
            case "lamellar": case "lamellar_gilded": case "lacquered_lamellar": case "scale": case "scale_iron": c.Rect(1.5f, 0, 6.5f, 20, mail); c.Rect(1, 0, 7, 6, body is "scale" or "lacquered_lamellar" ? brass : plate); for (int x = 0; x < 8; x++) c.Shade(x, 3, -0.3f); break;
            case "leather": case "coatofplates": case "oilskin_coat": case "crag_plaid": case "reed_cloak": c.Rect(1.5f, 0, 6.5f, 20, leather); c.Rect(1, 0, 7, 4, body == "coatofplates" ? plate : body is "oilskin_coat" or "reed_cloak" ? clothDk : body == "crag_plaid" ? fur : leather); break;
            case "kazaghand": c.Rect(1.5f, 0, 6.5f, 20, cloth); c.Rect(1, 16, 7, 20, brass); break;
            case "corsair_vest": c.Rect(1.5f, 0, 6.5f, 20, trim); c.Rect(1, 0, 7, 3, clothDk); break;
            case "slashed_doublet": c.Rect(1, 0, 7, 20, cloth); for (int y = 3; y < 17; y += 4) c.Rect(2, y, 6, y + 1.5f, trim); break;
            case "deel": case "deel_fur": c.Rect(1, 0, 7, 20, cloth); c.Rect(1, 16.5f, 7, 20, trim); if (body == "deel_fur") c.Rect(1, 0, 7, 3, fur); break;
            case "brigandine": case "brigandine_gilded": c.Rect(1.5f, 0, 6.5f, 20, mail); c.Rect(1, 0, 7, 7, clothDk); c.Set(3, 3, brass, 0.65f); c.Set(5, 5, brass, 0.65f); break;
            case "plate": case "plate_fluted": case "plate_surcoat": case "plate_gilded": case "plate_fur": case "breastplate": case "grey_plate_surcoat":
                // Vambrace (forearm), the elbow cop with its wing, lames and the upper cannon to the shoulder.
                c.Rect(1.5f, 0, 6.5f, 20, body == "breastplate" ? cloth : plate);
                if (body == "breastplate") c.Rect(1, 0, 7, 6, plate);
                if (body == "plate_fur") c.Rect(1, 0, 7, 4, fur);
                if (body == "plate_gilded") c.Rect(1, 5, 7, 6.5f, brass);
                c.Rect(1, 0, 7, 1.6f, plate, 0.1f);                                // the flared cuff
                c.Ellipse(4, 10, 3.6f, 2.6f, plate, 0.15f);
                c.Ellipse(1.6f, 10, 1.5f, 2f, plate, 0.25f);                      // the couter's wing
                for (int x = 0; x < 8; x++) { c.Shade(x, 2, -0.45f); c.Shade(x, 8, -0.35f); c.Shade(x, 12, -0.45f); c.Shade(x, 15, -0.4f); c.Shade(x, 17, -0.4f); }
                for (int y = 0; y < 20; y++) if (y < 8 || y > 12) c.Shade(3, y, 0.35f); // a gleam along the arm
                c.Set(4, 10, brass, 0.6f);
                break;
            default: c.Rect(1.5f, 0, 6.5f, 20, cloth); c.Rect(1.5f, 0, 6.5f, 2.5f, clothDk); break;
        }
        return c;
    }

    Canvas Leg(string legs)
    {
        var c = new Canvas(8, 20);
        switch (legs)
        {
            case "mail":
                c.Rect(1.5f, 0, 6.5f, 20, mail);
                c.Rect(1.3f, 11, 6.7f, 12.4f, leather, -0.05f); // a garter tying the chausses under the knee
                break;
            case "plate":
                // Greave (shin), the knee cop with its wing, then the cuisse up the thigh; a gleam down the lit side.
                c.Rect(1.5f, 0, 6.5f, 20, plate);
                c.Ellipse(4, 10, 3.6f, 2.6f, plate, 0.15f);
                c.Ellipse(6.4f, 10, 1.5f, 2.1f, plate, 0.25f);
                for (int x = 0; x < 8; x++) { c.Shade(x, 7, -0.45f); c.Shade(x, 13, -0.45f); c.Shade(x, 14, 0.1f); c.Shade(x, 19, -0.3f); }
                for (int y = 0; y < 20; y++) if (y < 7 || y > 13) c.Shade(3, y, 0.35f);
                c.Set(4, 10, brass, 0.6f);
                for (int y = 15; y < 19; y++) c.Set(6, y, leather, 0.3f); // the strap round the thigh
                break;
            case "splint":
                c.Rect(1.5f, 0, 6.5f, 20, leather);
                c.Rect(2, 1, 6, 18, plate, 0.05f);
                c.Rect(1.3f, 11, 6.7f, 12.4f, leather, -0.05f);
                break;
            case "furlegs":
                c.Rect(1.5f, 0, 6.5f, 20, hose);
                c.Rect(1.2f, 0, 6.8f, 9, fur);
                break;
            case "bones": c.Rect(3, 0, 5, 20, bone); c.Ellipse(4, 10, 1.7f, 1.5f, bone, 0.1f); break;
            case "shroud": c.Rect(2.2f, 0, 5.8f, 20, pale); c.Rect(1.5f, 0, 6.5f, 7, shroud); break;
            case "hide": c.Rect(2, 0, 6, 20, gskin); c.Rect(1.5f, 0, 6.5f, 4, rag); for (int y = 9; y < 12; y++) c.Shade(4, y, -0.3f); break;
            default:
                // Undyed hose, wound with linen wraps from the ankle to under the knee: the side shows in the coat, not the legs.
                c.Rect(1.5f, 0, 6.5f, 20, hose);
                for (int y = 1; y < 9; y++) for (int x = 1; x < 7; x++) if (c.Has(x, y)) c.Set(x, y, hose, ((2 * y + x) / 3) % 2 == 0 ? 0.62f : 0.42f); // the wraps wound on a slant
                for (int x = 1; x < 7; x++) c.Shade(x, 9, -0.25f);
                break;
        }
        return c;
    }

    Canvas Boot(string kind, string v)
    {
        var m = kind == "sabatons" ? plate : kind == "bare" ? gskin : kind == "bone" ? bone : leather;
        if (v == "s")
        {
            var c = new Canvas(10, 8);
            c.Rect(2, 0, 7, 5, m);
            c.Body(4, 8, y => (1, 9.6f - MathF.Max(0, 5.2f - y) * 0.8f), m, -0.05f);
            if (kind == "sabatons") for (int x = 0; x < 10; x++) c.Shade(x, 5, -0.4f);
            if (kind == "furboots") c.Rect(2, 0, 7, 2.5f, fur);
            if (kind == "ridingboots") c.Rect(2, 0, 7, 2, leather, 0.2f);
            return c;
        }
        var f = new Canvas(8, 8);
        f.Body(0, 8, y => y < 5 ? (1, 7) : (0.5f, 7.5f), m);
        if (kind == "sabatons") for (int x = 0; x < 8; x++) f.Shade(x, 4, -0.4f);
        if (kind == "furboots") f.Rect(1, 0, 7, 2.5f, fur);
        if (kind == "ridingboots") f.Rect(1, 0, 7, 2, leather, 0.2f);
        if (v == "f") for (int x = 1; x < 7; x++) f.Shade(x, 7, -0.25f);
        return f;
    }

    Canvas Hand(string kind)
    {
        var c = new Canvas(5, 5);
        c.Ellipse(2.5f, 2.5f, kind == "bone" ? 1.8f : 2.4f, 2.4f, kind == "gauntlets" ? plate : kind == "claw" ? gskin : kind == "bone" ? bone : skin);
        if (kind is "claw" or "bone") { c.Set(0, 4, ink); c.Set(2, 4, ink); c.Set(4, 4, ink); }
        return c;
    }

    Canvas Shield(string kind)
    {
        kind = Sound2D(kind);
        if (LoreShield(kind) is { } loreSh) return loreSh;
        if (kind == "pavise")
        {
            // A tall board a crossbowman stands behind: the side's cloth, a raised spine and the charge high on it.
            var pv = new Canvas(20, 34);
            pv.Fill((x, y) => y > 0.3f && x > 0.5f && x < 19.5f && (y > 2 || MathF.Abs(x - 10) < 7 + y), (x, y) => new Vector3((x - 10) / 18, 0, 1), cloth);
            pv.Rect(8.6f, 1, 11.4f, 33.7f, wood, 0.1f);
            pv.Border(iron);
            Emblem(pv, 10, 11, 5.5f);
            return pv;
        }
        var c = new Canvas(20, 25);
        switch (kind)
        {
            case "round": case "round_iron":
            {
                c.Fill((x, y) => InEl(x, y, 10, 12.5f, 9.6f, 9.6f), (x, y) => new Vector3((x - 10) / 14, (y - 12.5f) / 14, 1), wood);
                for (int y = 0; y < 25; y++) for (int x = 0; x < 20; x++)
                    if (c.Has(x, y) && (x < 10) != (y < 12)) c.Set(x, y, cloth, Vector3.Dot(Vector3.Normalize(new Vector3((x - 10) / 14f, (y - 12.5f) / 14f, 1)), Style.SpriteLight));
                c.Border(iron);
                c.Ellipse(10, 12.5f, 2.8f, 2.8f, steel, 0.15f);
                return c;
            }
            case "buckler":
            {
                // A small steel fist-shield with a boss.
                var b = new Canvas(11, 11);
                b.Fill((x, y) => InEl(x, y, 5.5f, 5.5f, 5.2f, 5.2f), (x, y) => new Vector3((x - 5.5f) / 7, (y - 5.5f) / 7, 1), plate);
                b.Border(iron);
                b.Ellipse(5.5f, 5.5f, 1.8f, 1.8f, steel, 0.25f);
                return b;
            }
            case "rotella":
            {
                // Domed circular Vespran steel shield with gilt boss and rim.
                var r = new Canvas(17, 17);
                r.Fill((x, y) => InEl(x, y, 8.5f, 8.5f, 8.2f, 8.2f), (x, y) => new Vector3((x - 8.5f) / 10, (y - 8.5f) / 10, 1), plate);
                r.Border(brass);
                r.Ellipse(8.5f, 8.5f, 2.5f, 2.5f, brass, 0.35f);
                return r;
            }
            case "targe":
            {
                // A round hide-covered board with studs in rings and a steel boss.
                var t = new Canvas(17, 17);
                t.Fill((x, y) => InEl(x, y, 8.5f, 8.5f, 8.2f, 8.2f), (x, y) => new Vector3((x - 8.5f) / 12, (y - 8.5f) / 12, 1), leather);
                for (int i = 0; i < 12; i++) { float a = i * MathF.Tau / 12; t.Set((int)(8.5f + MathF.Cos(a) * 5.6f), (int)(8.5f + MathF.Sin(a) * 5.6f), brass, 0.3f); }
                t.Ellipse(8.5f, 8.5f, 2.4f, 2.4f, steel, 0.2f);
                t.Border(trim);
                return t;
            }
            case "dhal":
            {
                // A small round domed shield in the side's cloth, four brass bosses round the centre (the south).
                var d = new Canvas(15, 15);
                d.Fill((x, y) => InEl(x, y, 7.5f, 7.5f, 7.2f, 7.2f), (x, y) => new Vector3((x - 7.5f) / 8, (y - 7.5f) / 8, 1), cloth);
                d.Border(brass);
                foreach (var (bx, by) in new[] { (6, 6), (9, 6), (6, 9), (9, 9) }) d.Set(bx, by, brass, 0.4f);
                return d;
            }
            case "kite":
            {
                float Half(float y) => y < 7 ? 9.6f - (7 - y) * (7 - y) * 0.06f : 9.6f * MathF.Pow(MathF.Max(0, 1 - (y - 7) / 18f), 0.85f);
                c.Fill((x, y) => y > 0.3f && MathF.Abs(x - 10) <= Half(y), (x, y) => new Vector3((x - 10) / 16, (y - 10) / 30, 1), cloth);
                c.Border(trim);
                Emblem(c, 10, 9.5f, 5);
                return c;
            }
            case "round_bossed":
            {
                c.Fill((x, y) => InEl(x, y, 10, 12.5f, 9.6f, 9.6f), (x, y) => new Vector3((x - 10) / 14, (y - 12.5f) / 14, 1), cloth);
                c.Border(iron);
                c.Ellipse(10, 12.5f, 3.2f, 3.2f, brass, 0.2f);
                return c;
            }
            case "kalkan":
            {
                // Domed wicker/iron Steppe & Sunward shield with brass boss and radiating spokes.
                var k = new Canvas(18, 18);
                k.Fill((x, y) => InEl(x, y, 9, 9, 8.5f, 8.5f), (x, y) => new Vector3((x - 9) / 10, (y - 9) / 10, 1), wood);
                k.Border(iron);
                k.Ellipse(9, 9, 2.8f, 2.8f, brass, 0.3f);
                return k;
            }
            case "tower":
            {
                float Half(float y) => y < 8 ? 9.8f - (8 - y) * (8 - y) * 0.04f : 9.8f * MathF.Pow(MathF.Max(0, 1 - (y - 8) / 19f), 0.7f);
                c.Fill((x, y) => y > 0.3f && MathF.Abs(x - 10) <= Half(y), (x, y) => new Vector3((x - 10) / 16, (y - 10) / 30, 1), cloth);
                c.Border(brass);
                Emblem(c, 10, 9.5f, 5.2f);
                return c;
            }
            case "heater_gilded":
            {
                float Half(float y) => y < 10 ? 9.6f : 9.6f * MathF.Sqrt(MathF.Max(0, 1 - (y - 10) * (y - 10) / (14.6f * 14.6f)));
                c.Fill((x, y) => y > 0.3f && MathF.Abs(x - 10) <= Half(y), (x, y) => new Vector3((x - 10) / 16, (y - 10) / 30, 1), cloth);
                c.Border(brass);
                Emblem(c, 10, 10, 5);
                return c;
            }
            default: // heater
            {
                float Half(float y) => y < 10 ? 9.6f : 9.6f * MathF.Sqrt(MathF.Max(0, 1 - (y - 10) * (y - 10) / (14.6f * 14.6f)));
                c.Fill((x, y) => y > 0.3f && MathF.Abs(x - 10) <= Half(y), (x, y) => new Vector3((x - 10) / 16, (y - 10) / 30, 1), cloth);
                c.Border(iron);
                Emblem(c, 10, 10, 5);
                return c;
            }
        }
    }

    Canvas Weapon(string kind)
    {
        switch (kind)
        {
            case "sword": case "sword_viking": case "sword_knightly": return ArmingSword();
            case "longsword": case "longsword_estoc": return Longsword();
            case "longsword_gilded":
            {
                var c = Longsword();
                for (int y = 0; y < c.H; y++) for (int x = 0; x < c.W; x++)
                    if (y >= c.H - 11 && c.Has(x, y) && (x == 0 || x == c.W - 1 || y >= c.H - 4)) c.Set(x, y, brass, 0.55f);
                return c;
            }
            case "axe": case "axe_bearded":
            {
                var c = new Canvas(8, 30);
                c.Rect(3, 2, 5, 30, wood);
                c.Body(2, 11, y => (0.3f, 4.2f - MathF.Abs(y - 6.5f) * 0.15f), steel);
                for (int y = 2; y < 11; y++) c.Shade(0, y, 0.5f);
                c.Rect(2.5f, 0, 5.5f, 2.5f, iron);
                return c;
            }
            case "spear": case "spear_winged": return Polearm(65, 9, 2.9f, false);
            case "pike": return Polearm(90, 7, 2.2f, false);
            case "lance": return Polearm(93, 7, 1.8f, true);
            case "pennonlance":
            {
                var c = Polearm(95, 7, 1.8f, true);
                // Fluttering team-coloured pennant behind the lance head
                for (int y = 10; y < 24; y++)
                {
                    int w0 = 3 - Math.Max(0, (y - 16) / 3);
                    for (int x = 0; x < w0; x++) if (x < c.W) c.Set(x, y, cloth, 0.5f);
                }
                return c;
            }
            case "bow": case "bow_horn": return Bow(33);
            case "recurve":
            {
                // Composite horn recurve bow with swept tips
                var c = new Canvas(11, 31);
                for (int y = 2; y < 29; y++)
                {
                    float t = (y - 15f) / 13f;
                    float bx = 3 + t * t * 5.2f - (MathF.Abs(t) > 0.78f ? (MathF.Abs(t) - 0.78f) * 9f : 0);
                    c.Set((int)bx, y, linen, 0.45f); c.Set((int)bx + 1, y, wood, 0.35f);
                    c.Set(2, y, linen, 0.2f);
                }
                return c;
            }
            case "greatsword": case "greatsword_claymore": return Greatsword();
            case "flamberge":
            {
                var c = Greatsword();
                // Wavy flame-edge notches along the blade
                for (int y = 6; y < 44; y += 4) { c.Clear(2, y); c.Clear(5, y + 2); }
                return c;
            }
            case "bardiche":
            {
                var c = new Canvas(13, 64);
                c.Rect(5.5f, 4, 7.5f, 64, wood);
                c.Body(0, 22, y => (0.5f + MathF.Abs(y - 10) * 0.25f, 5.5f), steel);
                for (int y = 1; y < 20; y++) c.Shade(1, y, 0.45f);
                c.Rect(5, 42, 8, 48, leather);
                return c;
            }
            case "daneaxe": case "daneaxe_bearded":
            {
                var c = new Canvas(12, 62);
                c.Rect(5, 2, 7, 62, wood);
                c.Body(1, 16, y => (0.3f, 6 - MathF.Abs(y - 8.5f) * 0.2f), steel); // a broad bearded head
                c.Area((x, y) => y >= 12 && y < 20 && x >= 3 && x < 6 && y - 12 < (6 - x) * 2.5f, steel);
                for (int y = 1; y < 16; y++) c.Shade(0, y, 0.5f);
                c.Rect(4.5f, 0, 7.5f, 2.5f, iron);
                c.Rect(4.6f, 40, 7.4f, 46, leather);
                return c;
            }
            case "club":
            {
                // A tree limb, thick and knotted at the striking end.
                var c = new Canvas(14, 50);
                c.Body(0, 50, y => (7 - (y < 22 ? 6.5f - y * 0.05f : 2.2f), 7 + (y < 22 ? 6.5f - y * 0.05f : 2.2f)), wood);
                foreach (var (kx, ky) in new[] { (2, 5), (11, 9), (3, 15), (10, 19) }) { c.Ellipse(kx, ky, 1.6f, 1.6f, wood, -0.25f); c.Shade(kx, ky, -0.4f); }
                for (int y = 0; y < 22; y++) c.Shade(1, y, 0.35f);
                c.Rect(4.6f, 36, 9.4f, 44, leather);
                return c;
            }
            case "billhook":
            {
                var c = new Canvas(12, 70);
                c.Rect(5, 4, 7, 70, wood);
                c.Body(0, 15, y => (4.5f, 7.5f), steel);
                c.Rect(7, 3, 11, 6, steel); // curved hook
                c.Rect(1, 9, 5, 11, iron);  // back spike
                c.Rect(4.6f, 48, 7.4f, 54, leather);
                return c;
            }
            case "lucerne_hammer":
            {
                // Austere Tarn polehammer: pronged hammer face, long rear beak, and diamond top spike.
                var c = new Canvas(14, 72);
                c.Rect(6, 5, 8, 72, wood);
                c.Body(0, 8, y => (7 - 0.3f - y * 0.16f, 7 + 0.3f + y * 0.16f), steel);
                c.Rect(8, 9, 13, 13.5f, iron); // pronged hammer
                c.Area((x, y) => y >= 9 && y < 13 && x >= 1 + (y - 9) * 0.6f && x < 6, steel); // rear beak
                c.Rect(5.5f, 13.5f, 8.5f, 20, iron);
                c.Rect(5.6f, 50, 8.4f, 56, leather);
                return c;
            }
            case "great_maul":
            {
                // Heavy two-handed iron crushing maul.
                var c = new Canvas(16, 56);
                c.Rect(7, 4, 9, 56, wood);
                c.Rect(2, 6, 14, 15, iron);
                c.Rect(3, 7, 13, 9, steel, -0.1f);
                c.Rect(6.5f, 36, 9.5f, 48, leather);
                return c;
            }
            case "schiavona":
            {
                // Venetian basket-hilt broadsword with ornate brass basket guard.
                var c = new Canvas(10, 40);
                c.Body(0, 28, y => (3.8f, 6.2f), steel);
                c.Ellipse(5, 30, 3.6f, 2.8f, brass, 0.2f); // basket hilt
                c.Rect(4, 32, 6, 38, leather);
                c.Rect(3.5f, 37.5f, 6.5f, 40, brass);
                return c;
            }
            case "marsh_fork":
            {
                // Three-pronged iron Fenmen marsh trident/fauchard.
                var c = new Canvas(12, 68);
                c.Rect(5, 13, 7, 68, wood);
                c.Rect(2, 11, 10, 13.5f, iron);
                c.Rect(2, 2, 3.6f, 12, steel);
                c.Rect(5.2f, 0, 6.8f, 12, steel);
                c.Rect(8.4f, 2, 10, 12, steel);
                c.Rect(4.6f, 46, 7.4f, 52, leather);
                return c;
            }
            case "stradiot_lance":
            {
                // Double-ended Stradiot light cavalry lance.
                var c = new Canvas(10, 76);
                c.Rect(4, 9, 6, 68, wood);
                c.Body(0, 9, y => (5 - MathF.Min(1.8f, 0.3f + y * 0.2f), 5 + MathF.Min(1.8f, 0.3f + y * 0.2f)), steel);
                c.Body(68, 76, y => (5 - MathF.Min(1.6f, 0.3f + (76 - y) * 0.2f), 5 + MathF.Min(1.6f, 0.3f + (76 - y) * 0.2f)), iron);
                c.Rect(3.6f, 42, 6.4f, 48, leather);
                return c;
            }
            case "steppe_sabre":
            {
                // Swept steppe horseman sabre with brass guard and canted grip.
                var c = new Canvas(10, 40);
                c.Body(0, 29, y => (4.5f + (y < 10 ? (10 - y) * 0.25f : 0), 6.8f + (y < 10 ? (10 - y) * 0.16f : 0)), steel);
                c.Rect(2.5f, 28.5f, 8.5f, 30.5f, brass);
                c.Rect(4.5f, 30.5f, 6.5f, 39, leather);
                return c;
            }
            case "hooked_lance":
            {
                // Steppe kontos with curved saddle-hook beneath the spearhead.
                var c = new Canvas(12, 76);
                c.Rect(5, 11, 7, 76, wood);
                c.Body(0, 11, y => (6 - MathF.Min(1.6f, 0.25f + y * 0.2f), 6 + MathF.Min(1.6f, 0.25f + y * 0.2f)), steel);
                c.Rect(7, 11, 11, 13.5f, iron); // saddle-hook
                c.Rect(4.6f, 52, 7.4f, 58, leather);
                return c;
            }
            case "shestoper":
            {
                // Six-flanged brass-and-steel steppe horseman mace.
                var c = new Canvas(12, 34);
                c.Rect(5, 10, 7, 34, wood);
                c.Ellipse(6, 7.5f, 4.2f, 4.8f, brass);
                c.Rect(5, 2, 7, 11, steel);
                c.Rect(4.6f, 23, 7.4f, 31, leather);
                return c;
            }
            case "tabarzin":
            {
                // Qadiri crescent-blade saddle axe with brass haft-collar and top spike.
                var c = new Canvas(14, 34);
                c.Rect(6, 5, 8, 34, wood);
                c.Body(1, 6, y => (7 - (y - 1) * 0.25f, 7 + (y - 1) * 0.25f), brass);
                c.Area((x, y) => y >= 5 && y < 16 && x >= 8 && x < 13.8f - MathF.Abs(y - 10.5f) * 0.28f, steel);
                c.Rect(5.5f, 15, 8.5f, 17, brass);
                c.Rect(5.6f, 23, 8.4f, 31, leather);
                return c;
            }
            case "cane_lance":
            {
                // Light desert bamboo/cane lance with brass ferrule and crimson tassel.
                var c = new Canvas(10, 76);
                c.Rect(4.2f, 10, 5.8f, 76, wood);
                c.Body(0, 10, y => (5 - MathF.Min(1.6f, 0.25f + y * 0.2f), 5 + MathF.Min(1.6f, 0.25f + y * 0.2f)), steel);
                c.Rect(3.2f, 10, 6.8f, 13, cloth); // horsehair tassel
                c.Rect(3.8f, 52, 6.2f, 58, leather);
                return c;
            }
            case "jarid":
            {
                // Slender Qadiri throwing dart with brass collar.
                var c = new Canvas(6, 38);
                c.Rect(2.5f, 8, 3.5f, 38, wood);
                c.Body(0, 8, y => (3 - MathF.Min(1.1f, 0.25f + y * 0.3f), 3 + MathF.Min(1.1f, 0.25f + y * 0.3f)), steel);
                c.Rect(2, 8, 4, 10, brass);
                return c;
            }
            case "firepot":
            {
                var c = new Canvas(10, 16);
                c.Area((x, y) => (x - 5) * (x - 5) + (y - 10) * (y - 10) < 20, leather);
                c.Rect(3.5f, 4, 6.5f, 7, leather);
                c.Rect(4, 1, 6, 4, brass);
                return c;
            }
            case "net":
            {
                var c = new Canvas(12, 20);
                c.Area((x, y) => y >= 2 && MathF.Abs(x - 6) <= y * 0.28f && ((int)(x + y) % 4 == 0 || (int)(x - y + 40) % 4 == 0), leather);
                c.Rect(1, 17, 3, 19, iron); c.Rect(5, 18, 7, 20, iron); c.Rect(9, 17, 11, 19, iron);
                return c;
            }
            case "harpoon":
            {
                var c = new Canvas(8, 46);
                c.Rect(3.4f, 11, 4.6f, 46, wood);
                c.Area((x, y) => y < 11 && MathF.Abs(x - 4) < (y < 8 ? y * 0.45f : 0.9f), steel);
                c.Rect(2.5f, 34, 5.5f, 40, leather);
                return c;
            }
            case "throwing_axe":
            {
                // Nordic francisca throwing axe: short curved haft and swept wedge head.
                var c = new Canvas(12, 26);
                c.Rect(5, 5, 7, 26, wood);
                c.Area((x, y) => y >= 2 && y < 10 && x >= 7 && x < 12 - MathF.Abs(y - 5.5f) * 0.35f, steel);
                c.Rect(4.5f, 18, 7.5f, 24, leather);
                return c;
            }
            case "atgeir":
            {
                // Long Nordic hewing spear: tall heavy curved blade on an ash shaft.
                var c = new Canvas(12, 70);
                c.Rect(5, 20, 7, 70, wood);
                c.Body(0, 20, y => (4.5f, 7.5f + MathF.Min(3.2f, y * 0.25f) - (y > 16 ? (y - 16) * 0.7f : 0)), steel);
                c.Rect(4.5f, 20, 7.5f, 23, brass);
                c.Rect(4.6f, 48, 7.4f, 54, leather);
                return c;
            }
            case "boar_spear":
            {
                // Winged Holtmen hunting spear with broad leaf blade and cross-lugs.
                var c = new Canvas(12, 68);
                c.Rect(5, 14, 7, 68, wood);
                c.Body(0, 14, y => (6 - MathF.Min(2.4f, 0.3f + y * 0.25f), 6 + MathF.Min(2.4f, 0.3f + y * 0.25f)), steel);
                c.Rect(2, 13, 10, 15.5f, iron); // stop-lugs
                c.Rect(4.6f, 46, 7.4f, 52, leather);
                return c;
            }
            case "partisan":
            {
                // Broad symmetric winged Vespran civic polearm.
                var c = new Canvas(14, 72);
                c.Rect(6, 16, 8, 72, wood);
                c.Body(0, 16, y => (7 - MathF.Min(2.4f, 0.3f + y * 0.25f), 7 + MathF.Min(2.4f, 0.3f + y * 0.25f)), steel);
                c.Area((x, y) => y >= 11 && y < 16 && (x < 5 || x >= 9) && y - 11 >= MathF.Abs(x - 7) - 3, steel); // twin wings
                c.Rect(5.5f, 16, 8.5f, 19, brass);
                c.Rect(5.6f, 50, 8.4f, 55, leather);
                return c;
            }
            case "kriegsmesser":
            {
                // Heavy two-handed curved Vespran war-knife with brass nagel.
                var c = new Canvas(12, 54);
                c.Body(0, 38, y => (5.2f + (y < 10 ? (10 - y) * 0.22f : 0), 8.2f + (y < 10 ? (10 - y) * 0.14f : 0)), steel);
                for (int y = 2; y < 37; y++) c.Shade(5, y, 0.45f);
                c.Rect(2, 37, 10, 39.5f, brass);
                c.Rect(5.2f, 39.5f, 7.6f, 52, leather);
                c.Rect(4.8f, 51, 8, 54, brass);
                return c;
            }
            case "poleaxe":
            {
                // Knightly foot poleaxe: steel hammer face, curved axe bit, and long diamond top spike.
                var c = new Canvas(14, 70);
                c.Rect(6, 4, 8, 70, wood);
                c.Body(0, 7, y => (7 - 0.3f - y * 0.16f, 7 + 0.3f + y * 0.16f), steel);
                c.Area((x, y) => y >= 8 && y < 16 && x >= 8 && x < 13.5f - MathF.Abs(y - 12f) * 0.25f, steel);
                c.Rect(2.5f, 10, 6, 14, iron); // hammer head
                c.Rect(5.5f, 16, 8.5f, 21, iron); // langets
                c.Rect(5.6f, 48, 8.4f, 54, leather);
                return c;
            }
            case "goedendag":
            {
                // Heavy iron-banded militia club-spear with a stout iron top spike.
                var c = new Canvas(10, 62);
                c.Body(8, 62, y => (5 - (y < 24 ? 2.6f - (y - 8) * 0.05f : 1.4f), 5 + (y < 24 ? 2.6f - (y - 8) * 0.05f : 1.4f)), wood);
                c.Rect(2.2f, 8, 7.8f, 11.5f, iron);
                c.Body(0, 8, y => (5 - 0.25f - y * 0.16f, 5 + 0.25f + y * 0.16f), steel);
                c.Rect(3.2f, 44, 6.8f, 50, leather);
                return c;
            }
            case "boarding_axe":
            {
                // Naval boarding axe: curved bearded blade and rear grappling hook.
                var c = new Canvas(14, 34);
                c.Rect(6, 4, 8, 34, wood);
                c.Area((x, y) => y >= 3 && y < 13 && x >= 8 && x < 13.5f - MathF.Abs(y - 7.5f) * 0.22f, steel);
                c.Area((x, y) => y >= 6 && y < 9 && x >= 2 && x < 6, iron); // grappling hook
                c.Rect(5.6f, 22, 8.4f, 30, leather);
                return c;
            }
            case "halberd":
            {
                // An axe blade, a back spike and a point on a shaft a man's height and a half (docs/archive/ANIMATION_ROSTER.md R1).
                var c = new Canvas(14, 72);
                c.Rect(6, 4, 8, 72, wood);
                c.Body(0, 6, y => (7 - 0.3f - y * 0.18f, 7 + 0.3f + y * 0.18f), steel); // the point
                c.Area((x, y) => y >= 7 && y < 17 && x >= 8 && x < 8 + 5.6f - MathF.Abs(y - 11.5f) * 0.25f + (y > 11 ? (y - 11) * 0.12f : 0), steel); // the blade, bearded below
                for (int y = 7; y < 17; y++) c.Shade(13, y, 0.45f);
                c.Area((x, y) => y >= 10 && y < 13 && x >= 7 - (13 - y) * 1.3f && x < 6, iron); // the back spike
                c.Rect(5.5f, 17, 8.5f, 19, iron);
                c.Rect(5.6f, 50, 8.4f, 55, leather);
                return c;
            }
            case "glaive":
            {
                // A long single-edged blade, curved at the tip, with a lug on the back, on a long shaft.
                var c = new Canvas(10, 68);
                c.Rect(4, 18, 6, 68, wood);
                c.Body(0, 18, y => (4 - (y < 4 ? y * 0.3f : 1.2f), 6 + MathF.Min(2.6f, 0.3f + y * 0.25f) - (y > 14 ? (y - 14) * 0.5f : 0)), steel);
                for (int y = 2; y < 17; y++) c.Shade(4, y, 0.4f);
                c.Rect(1.5f, 12, 4, 14, iron); // the lug that catches a blade
                c.Rect(3.6f, 18, 6.4f, 20, iron);
                c.Rect(3.6f, 48, 6.4f, 53, leather);
                return c;
            }
            case "javelin":
            {
                // A light throwing spear: a long thin iron head on a short shaft, a cord loop for the fingers.
                var c = new Canvas(6, 44);
                c.Rect(2.5f, 9, 3.5f, 44, wood);
                c.Body(0, 9, y => (3 - MathF.Min(1.1f, 0.3f + y * 0.3f), 3 + MathF.Min(1.1f, 0.3f + y * 0.3f)), iron);
                c.Rect(1.8f, 24, 4.2f, 26, leather);
                return c;
            }
            case "sling":
            {
                // Two cords and a leather pouch, hanging from the hand with a stone in it.
                var c = new Canvas(6, 20);
                for (int y = 4; y < 20; y++) { c.Set(2 - (19 - y) / 8, y, leather, 0.2f); c.Set(3 + (19 - y) / 8, y, leather, 0.4f); }
                c.Ellipse(3, 2.6f, 2.4f, 2.2f, leather);
                c.Set(3, 3, Mat.Flat(new Color(150, 146, 136)));
                return c;
            }
            case "knife": case "knife_pair":
            {
                var c = new Canvas(8, 20);
                c.Rect(3, 1, 5, 12, steel);
                c.Rect(1, 12, 7, 14, brass);
                c.Rect(3, 14, 5, 19, wood);
                return c;
            }
            case "scimitar": return Scimitar();
            case "falchion": return Falchion();
            case "warhammer":
            {
                // A long-hafted hammer: a squared face one side, a curved beak the other, a spike on top.
                var c = new Canvas(14, 52);
                c.Rect(6, 3, 8, 52, wood);
                c.Body(0, 4, y => (6.4f - y * 0.1f, 7.6f + y * 0.1f), iron);
                c.Rect(2, 5, 12, 10, steel);
                c.Area((x, y) => y >= 5 && y < 13 && x >= 12 && x < 14 - (y - 5) * 0.2f, steel); // the beak
                c.Rect(0.5f, 5.5f, 2.5f, 9.5f, plate); // the face
                for (int x = 2; x < 12; x++) c.Shade(x, 9, -0.3f);
                c.Rect(5.6f, 10, 8.4f, 12, iron);
                c.Rect(5.6f, 38, 8.4f, 44, leather);
                return c;
            }
            case "morningstar":
            {
                var c = new Canvas(11, 32);
                c.Rect(4.5f, 8, 6.5f, 32, wood);
                c.Ellipse(5.5f, 5.5f, 3.4f, 3.6f, iron);
                foreach (var (sx, sy) in new[] { (1, 5), (9, 5), (5, 0), (2, 2), (8, 2), (2, 8), (8, 8) }) c.Set(sx, sy, steel, 0.7f);
                c.Rect(4.2f, 22, 6.8f, 29, leather);
                return c;
            }
            case "mace":
            {
                // A flanged mace: a steel head of fins on a short haft, an iron spike on top.
                var c = new Canvas(9, 30);
                c.Rect(3.5f, 8, 5.5f, 30, wood);
                c.Ellipse(4.5f, 5, 3.0f, 3.6f, steel);
                for (int y = 2; y < 9; y += 2) { c.Set(0, y, plate, 0.6f); c.Set(8, y, plate, 0.3f); }
                for (int y = 2; y < 8; y++) c.Shade(4, y, 0.4f);
                c.Rect(3.5f, 0, 5.5f, 1.8f, iron);
                c.Rect(3.2f, 9, 5.8f, 10.5f, iron);
                c.Rect(3.3f, 22, 5.7f, 28, leather);
                return c;
            }
            case "staff":
            {
                // A crooked staff topped with a skull-white knob and a green light.
                var c = new Canvas(10, 54);
                c.Body(6, 54, y => (4 - MathF.Sin(y * 0.3f) * 0.6f, 6 - MathF.Sin(y * 0.3f) * 0.6f), wood);
                c.Ellipse(5, 4, 4, 4, bone);
                c.Set(4, 4, wisp); c.Set(6, 4, wisp);
                c.Rect(3.6f, 30, 6.4f, 36, leather);
                return c;
            }
            case "arbalest":
            {
                var c = new Canvas(26, 28);
                c.Rect(11.5f, 4, 14.5f, 28, wood);
                c.Body(3, 6.5f, y => (0.5f, 25.5f), steel);
                c.Rect(11, 0.5f, 15, 3, brass, 0.4f); // stirrup
                for (int x = 1; x < 25; x++) c.Set(x, 10, linen, 0.3f);
                return c;
            }
            case "gonne":
            {
                var c = new Canvas(10, 28);
                c.Rect(3, 11, 7, 28, wood);
                c.Rect(2, 0, 8, 18, iron);
                c.Rect(1, 0, 9, 3, brass);
                c.Rect(1, 12, 9, 14, brass);
                c.Rect(3, 3, 4, 12, steel);
                c.Rect(0, 16, 4, 20, brass);
                c.Rect(1, 17, 3, 19, iron);
                return c;
            }
            case "crossbow": case "crossbow_heavy":
            {
                // Seen from above along the bolt: the stock, the steel prod across it, the string.
                var c = new Canvas(24, 26);
                c.Rect(10.5f, 3, 13.5f, 26, wood);
                c.Body(2, 5, y => (0.5f, 23.5f), steel);
                for (int x = 1; x < 23; x++) c.Set(x, 6 + (int)(MathF.Abs(x - 11.5f) * 0.15f), Mat.Flat(Style.Linen));
                c.Rect(10, 0, 14, 3, iron);
                c.Rect(9.5f, 14, 14.5f, 16, iron);
                return c;
            }
            default: return Bow(45); // longbow
        }
    }

    Canvas PaintGrid(params string[] rows)
    {
        var c = new Canvas(rows[0].Length, rows.Length);
        for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < rows[y].Length; x++)
                switch (rows[y][x])
                {
                    case 'S': c.Set(x, y, steel, 0.95f); break;
                    case 's': c.Set(x, y, steel, 0.70f); break;
                    case 'f': c.Set(x, y, steel, 0.45f); break;
                    case 'd': c.Set(x, y, steel, 0.20f); break;
                    case 'I': c.Set(x, y, iron, 0.70f); break;
                    case 'i': c.Set(x, y, iron, 0.45f); break;
                    case 'k': c.Set(x, y, iron, 0.20f); break;
                    case 'B': c.Set(x, y, brass, 0.95f); break;
                    case 'b': c.Set(x, y, brass, 0.70f); break;
                    case 'g': c.Set(x, y, brass, 0.45f); break;
                    case 'r': c.Set(x, y, brass, 0.20f); break;
                    case 'L': c.Set(x, y, leather, 0.70f); break;
                    case 'l': c.Set(x, y, leather, 0.20f); break;
                }
        return c;
    }

    Canvas ArmingSword() => PaintGrid(
        "....S....",
        "....S....",
        "...Ss....",
        "...Ssf...",
        "...Sdf...",
        "...Sdf...",
        "...Sdf...",
        "...Sdf...",
        "...Sdf...",
        "...Sdf...",
        "...Sdf...",
        "...Sdf...",
        "...Sdf...",
        "...Sdf...",
        "...Sdf...",
        "...Sdf...",
        "...Sdf...",
        "...Sdf...",
        "...Sdf...",
        "...Sdf...",
        "...Sdf...",
        "...sfd...",
        "...sfd...",
        "bBbBbggrr",
        "r..bgg..r",
        "....L....",
        "....l....",
        "....L....",
        "....l....",
        "....L....",
        "...bBg...",
        "...bgg...",
        "....g...."
    );

    Canvas Longsword() => PaintGrid(
        ".....S.....",
        ".....S.....",
        "....Ss.....",
        "....Ssf....",
        "....Sdf....",
        "....Sdf....",
        "....Sdf....",
        "....Sdf....",
        "....Sdf....",
        "....Sdf....",
        "....Sdf....",
        "....Sdf....",
        "....Sdf....",
        "....Sdf....",
        "....Sdf....",
        "....Sdf....",
        "....Sdf....",
        "....Sdf....",
        "....Sdf....",
        "....Sdf....",
        "....Sdf....",
        "....Sdf....",
        "....Sdf....",
        "....Sdf....",
        "....Sdf....",
        "....Sdf....",
        "....Sdf....",
        "....Sdf....",
        "....sfd....",
        "....sfd....",
        "b...bBg...r",
        "bBbbBbggrrr",
        "....bgg....",
        ".....L.....",
        ".....l.....",
        ".....L.....",
        ".....b.....",
        ".....L.....",
        ".....l.....",
        "....bBg....",
        "....ggr....",
        ".....r....."
    );

    Canvas Greatsword() => PaintGrid(
        "......S......",
        "......S......",
        ".....Ss......",
        ".....Ssf.....",
        ".....Sdf.....",
        ".....Sdf.....",
        ".....Sdf.....",
        "....Ssdff....",
        "....Ssdfd....",
        "....Ssdfd....",
        "....Ssdfd....",
        "....Ssdfd....",
        "....Ssdfd....",
        "....Ssdfd....",
        "....Ssdfd....",
        "....Ssdfd....",
        "....Ssdfd....",
        "....Ssdfd....",
        "....Ssdfd....",
        "....Ssdfd....",
        "....Ssdfd....",
        "....Ssdfd....",
        "....Ssdfd....",
        "....Ssdfd....",
        "....Ssdfd....",
        "....Ssdfd....",
        "....Ssdfd....",
        "....Ssdfd....",
        "....Ssdfd....",
        "....Ssdfd....",
        "....Ssdfd....",
        "....Ssdfd....",
        "....Ssdfd....",
        "....Ssdfd....",
        "....Ssdfd....",
        "...ISdfdki...",
        "....Ssdfd....",
        ".....ILk.....",
        ".....lLl.....",
        ".....ILk.....",
        ".....lLl.....",
        ".....ILk.....",
        ".....lLl.....",
        "b....bBg....r",
        "bBbbbBbggrrrr",
        ".g...bgg...r.",
        ".....Lll.....",
        ".....lLl.....",
        ".....Lll.....",
        ".....lLl.....",
        ".....bBg.....",
        ".....Lll.....",
        ".....lLl.....",
        ".....Lll.....",
        ".....lLl.....",
        "....bBbg.....",
        "...bBgggr....",
        "....ggrr....."
    );

    Canvas Scimitar() => PaintGrid(
        ".........S.",
        "........Ss.",
        ".......Ssf.",
        "......Ssf..",
        "......Ssd..",
        ".....Ssd...",
        ".....Ssd...",
        ".....Ssd...",
        "....Ssd....",
        "....Ssd....",
        "....Ssd....",
        "...Ssd.....",
        "...Ssd.....",
        "...Ssd.....",
        "...Ssd.....",
        "...Ssd.....",
        "..Ssd......",
        "..Ssd......",
        "..Ssd......",
        "..Ssd......",
        "..Ssd......",
        "..Ssd......",
        "...b.......",
        "bBbBbggr...",
        "..bgggr....",
        "...L.......",
        "...l.......",
        "...L.......",
        "..Ll.......",
        "..bBg......",
        ".bBgr......",
        ".gr........"
    );

    Canvas Falchion() => PaintGrid( // the back curves in to a point, the edge swells below it, a brass guard
        "......S...",
        "......Sf..",
        ".....Ssf..",
        ".....Ssf..",
        "....Sssf..",
        "....Ssssf.",
        "...Sssssf.",
        "...Sssssf.",
        "...Ssssf..",
        "...Ssssf..",
        "...Sssf...",
        "...Sssf...",
        "...Sssf...",
        "...Ssf....",
        "...Ssf....",
        "...Ssf....",
        "...Ssf....",
        "...Ssf....",
        "...Ssf....",
        "...Ssf....",
        "...Ssd....",
        "...Ssd....",
        ".bBBbBgr..",
        "..bggr....",
        "....L.....",
        "....l.....",
        "....L.....",
        "....l.....",
        "....L.....",
        "...bBg....",
        "...ggr...."
    );

    Canvas Polearm(int h, int head, float width, bool lance)
    {
        var c = new Canvas(8, h);
        c.Rect(3, head, 5, h, wood);
        c.Body(0, head, y => { float half = MathF.Min(width / 2 + 0.3f, 0.4f + y * 0.45f) * (lance ? 1 : 1 - MathF.Max(0, y - head * 0.6f) / head); return (4 - half, 4 + half); }, steel);
        c.Rect(2.6f, head - 0.5f, 5.4f, head + 1.5f, iron);
        if (lance)
        {
            c.Area((x, y) => y > head + 1 && y < head + 11 && x >= 5 && x < 5 + (head + 11 - y) * 0.32f, cloth); // pennant
            c.Body(h * 0.66f, h * 0.66f + 7, y => { float half = 1 + (y - h * 0.66f) * 0.38f; return (4 - half, 4 + half); }, steel);
            c.Rect(3, h * 0.66f + 7, 5, h * 0.66f + 13, leather);
        }
        return c;
    }

    Canvas Bow(int h)
    {
        var c = new Canvas(10, h);
        for (int y = 0; y < h; y++)
        {
            float x = 1.5f + 6.2f * MathF.Sin(MathF.PI * (y + 0.5f) / h);
            c.Set((int)x, y, wood, 0.55f);
            c.Set((int)x + 1, y, wood, 0.25f);
            c.Set(1, y, Mat.Flat(Style.Linen));
        }
        for (int y = h / 2 - 3; y < h / 2 + 3; y++) { int x = (int)(1.5f + 6.2f); c.Set(x, y, leather); c.Set(x + 1, y, leather, 0.2f); }
        return c;
    }

    Canvas Arrow()
    {
        var c = new Canvas(6, 21);
        c.Rect(2.6f, 4, 3.4f, 21, wood);
        c.Body(0, 4, y => (2.5f - y * 0.45f, 3.5f + y * 0.45f), steel);
        for (int y = 16; y < 20; y++) { c.Set(1, y, trim); c.Set(4, y, trim); }
        return c;
    }

    Canvas Quiver()
    {
        var c = new Canvas(8, 18);
        c.Rect(1, 3, 7, 18, leather);
        c.Rect(1, 3, 7, 5, clothDk);
        foreach (var (x, y) in new[] { (2, 1), (4, 0), (6, 2), (3, 2), (5, 1) }) c.Set(x, y, trim, 0.5f);
        return c;
    }

    Canvas Plume()
    {
        var c = new Canvas(8, 14);
        c.Fill((x, y) => InEl(x, y, 4.2f + (y - 7) * 0.12f, 7, 3.2f, 6.8f), (x, y) => new Vector3((x - 4) / 5, (y - 7) / 9, 0.8f), plumeCloth);
        return c;
    }

    /// A company's banner: the side's cloth with its trim and charge, swallow-tailed.
    Canvas Flag()
    {
        var c = new Canvas(24, 16);
        c.Area((x, y) => x < 23 - (MathF.Abs(y - 7.5f) < 3 ? 4 - MathF.Abs(y - 7.5f) : 0), cloth);
        c.Border(trim);
        Emblem(c, 10, 8, 4.5f);
        return c;
    }

    Canvas Blood()
    {
        var c = new Canvas(15, 8);
        c.Ellipse(7.5f, 4, 7, 3.4f, blood, -0.2f);
        c.Ellipse(12, 6, 2.5f, 1.6f, blood, -0.2f);
        return c;
    }

    /// A pale ragged patch for marks on the ground (churned earth, trampled grass), tinted when drawn.
    Canvas Splat()
    {
        var c = new Canvas(16, 12);
        var m = new Mat(new Color(230, 226, 220));
        c.Ellipse(8, 6, 6.5f, 4.2f, m, -0.1f);
        c.Ellipse(3.5f, 4, 2.6f, 2f, m, -0.1f);
        c.Ellipse(12.5f, 8.5f, 2.8f, 2.2f, m, -0.1f);
        return c;
    }

    // ---------- horses ----------

    /// Neutral coat parts ("/n"), tinted per horse when drawn.
    void Horse()
    {
        var coat = new Mat(Style.Coat);
        var mane = new Mat(Style.Mane, Pattern.Hair);
        var hoof = new Mat(Style.Hoof);
        var eye = Mat.Flat(new Color(26, 22, 22));
        var innerEar = Mat.Flat(new Color(148, 128, 124));

        var body = new Canvas(55, 23);
        BodyShape(body, coat);
        // Subtle equine musculature: shoulder slope, flank tuck, and croup curve.
        for (int i = 0; i < 9; i++) body.Shade(39 - i / 2, 7 + i, -0.22f);
        for (int i = 0; i < 6; i++) body.Shade(16 + i, 14 - i / 2, -0.18f);
        for (int i = 0; i < 6; i++) body.Shade(13 - i / 2, 5 + i, -0.16f);
        Add("hbody/n", body);

        // The neck arches proudly at the crest, narrows to the throatlatch, and carries a flowing mane.
        var neck = new Canvas(23, 13);
        neck.Columns(0, 23, x => (HorseNeckTop(x), HorseNeckBottom(x)), coat);
        neck.Area((x, y) => y >= HorseNeckTop(x) && y < HorseNeckTop(x) + 2.5f + ((int)x * 7 % 3) * 0.75f, mane);
        for (int x = 3; x < 20; x++) neck.Shade(x, (int)HorseNeckBottom(x) - 1, -0.2f);
        neck.Soft = true;
        Add("hneck/n", neck);

        // Sculpted warhorse head: alert ears, thick forelock, muscular jowl, strong bridge, leather bridle & steel bit.
        var head = new Canvas(22, 12);
        head.Columns(1, 22, x =>
        {
            float top = x < 5 ? 3.0f - (x - 1) * 0.1f : 2.6f + (x - 5) * 0.15f;
            float bot = x < 6 ? 11.4f - (6 - x) * 0.32f : 11.4f - (x - 6) * 0.21f;
            return (top, bot);
        }, coat);
        // Upright twin pointed ears at the poll.
        head.Body(0, 3.2f, y => (1.3f + (3.2f - y) * 0.32f, 4.3f - (3.2f - y) * 0.32f), coat);
        head.Body(0.5f, 3.2f, y => (3.8f + (3.2f - y) * 0.3f, 5.8f - (3.2f - y) * 0.3f), coat);
        head.Set(2, 1, innerEar); head.Set(2, 2, innerEar);
        head.Area((x, y) => x >= 3 && x < 7.5f && y >= 2 && y < 3.8f, mane); // full forelock
        head.Shade(5, 7, 0.16f); head.Shade(6, 8, 0.18f); head.Shade(7, 7, 0.12f); // muscular jowl highlight
        for (int x = 7; x < 18; x++) head.Shade(x, (int)(3.0f + (x - 5) * 0.15f), 0.22f); // nasal bridge highlight
        head.Set(8, 4, eye); head.Set(9, 4, eye);
        head.Shade(8, 3, 0.24f); head.Shade(9, 3, 0.18f); // proud brow ridge
        for (int x = 5; x < 17; x++) head.Shade(x, (int)(10.9f - (x - 6) * 0.20f), -0.26f); // jawline shadow
        for (int y = 5; y < 9; y++) for (int x = 18; x < 22; x++) if (head.Has(x, y)) head.Shade(x, y, -0.30f); // dark muzzle
        head.Set(19, 6, eye); // nostril
        // Leather war-bridle (crownpiece, cheek-strap, noseband) and steel bit ring.
        var bridle = Mat.Flat(new Color(74, 48, 30));
        var bit = Mat.Flat(new Color(215, 222, 232));
        for (int y = 3; y <= 9; y++) if (head.Has(5, y)) head.Set(5, y, bridle);
        for (int x = 6; x <= 17; x++) { int y = (int)(5.5f + (x - 6) * 0.24f); if (head.Has(x, y)) head.Set(x, y, bridle); }
        for (int y = 4; y <= 9; y++) if (head.Has(16, y)) head.Set(16, y, bridle);
        head.Set(17, 8, bit); head.Set(16, 8, bit);
        Add("hhead/n", head);

        // Front view chest: narrower at the withers, broad muscular shoulders, tapering between the forelegs at the brisket.
        var chest = new Canvas(24, 21);
        chest.Body(1, 20.5f, y =>
        {
            float half = y < 9 ? 5.8f + (y - 1) * 0.68f : 11.2f - (y - 9) * 0.42f;
            return (12 - half, 12 + half);
        }, coat);
        for (int y = 9; y < 19; y++) chest.Shade(12, y, -0.32f); // pectoral cleft
        chest.Soft = true;
        Add("hchest/n", chest);

        // Rear view croup: rounded hindquarters tapering cleanly toward the gaskins, with the tail dock at the top-center.
        var rump = new Canvas(24, 21);
        rump.Body(1, 20.5f, y =>
        {
            float half = y < 8 ? 5.5f + (y - 1) * 0.8f : 11.1f - (y - 8) * 0.32f;
            return (12 - half, 12 + half);
        }, coat);
        rump.Rect(10.8f, 2, 13.2f, 21, mane);
        rump.Soft = true;
        Add("hrump/n", rump);

        // Front-view horse face: pointed ears, forelock, wide forehead, tapered nasal bridge, blaze and nostrils.
        var face = new Canvas(12, 16);
        face.Body(3, 16, y =>
        {
            float half = y < 7 ? 3.8f + (y - 3) * 0.25f : y < 13 ? 4.8f - (y - 7) * 0.36f : 2.6f + (y - 13) * 0.1f;
            return (6 - half, 6 + half);
        }, coat);
        face.Body(0, 3.5f, y => (1.0f + (3.5f - y) * 0.35f, 3.6f - (3.5f - y) * 0.25f), coat);
        face.Body(0, 3.5f, y => (8.4f + (3.5f - y) * 0.25f, 11.0f - (3.5f - y) * 0.35f), coat);
        face.Rect(4.5f, 2, 7.5f, 4, mane); // forelock
        face.Set(1, 6, eye); face.Set(10, 6, eye);
        face.Body(4, 13.5f, y => { float w = 0.9f - (y - 4) * 0.04f; return (6 - w, 6 + w); }, Mat.Flat(Style.Linen)); // tapered blaze
        // Browband and noseband of the war-bridle.
        for (int x = 2; x <= 9; x++) if (face.Has(x, 4)) face.Set(x, 4, bridle);
        for (int x = 3; x <= 8; x++) if (face.Has(x, 11)) face.Set(x, 11, bridle);
        face.Set(3, 12, bit); face.Set(8, 12, bit);
        face.Set(4, 13, eye); face.Set(7, 13, eye); // nostrils
        Add("hface/n", face);

        var leg = new Canvas(7, 30);
        leg.Body(0, 2.8f, y => (0.7f + y * 0.35f, 6.3f - y * 0.35f), hoof);
        leg.Body(2.8f, 5.4f, y => (1.8f - (y - 2.8f) * 0.15f, 5.2f + (y - 2.8f) * 0.15f), mane); // pastern & fetlock
        leg.Rect(2.3f, 5.4f, 4.7f, 14.5f, coat);
        for (int y = 6; y < 14; y++) leg.Shade(4, y, -0.22f); // flexor tendon
        leg.Ellipse(3.5f, 15.5f, 2.3f, 2.1f, coat, 0.05f);
        leg.Body(17, 30, y => (1.7f - (y - 17) * 0.11f, 5.3f + (y - 17) * 0.11f), coat);
        Add("hleg/n", leg);
        // The same leg in two pieces jointed at the knee (hock behind), so a standing or striding horse is not on four posts:
        // the cannon from hoof to knee, and the forearm (gaskin) from knee to body. The fallen horse still uses the whole leg.
        var low = new Canvas(7, 17);
        low.Body(0, 2.8f, y => (0.7f + y * 0.35f, 6.3f - y * 0.35f), hoof);
        low.Body(2.8f, 5.4f, y => (1.8f - (y - 2.8f) * 0.15f, 5.2f + (y - 2.8f) * 0.15f), mane);
        low.Rect(2.3f, 5.4f, 4.7f, 14.5f, coat);
        for (int y = 6; y < 14; y++) low.Shade(4, y, -0.22f);
        low.Ellipse(3.5f, 15.2f, 2.3f, 1.9f, coat, 0.05f);
        low.Soft = true; low.OpenBottom = true; // the knee end runs into the forearm
        Add("hleg.low/n", low);
        var up = new Canvas(7, 15);
        up.Ellipse(3.5f, 1.2f, 2.2f, 1.5f, coat, 0.05f);
        up.Body(1.5f, 15, y => (1.7f - (y - 2) * 0.11f, 5.3f + (y - 2) * 0.11f), coat);
        for (int y = 3; y < 15; y++) up.Shade(1, y, -0.18f); // the muscle's shadow down the back
        up.Soft = true; up.OpenTop = up.OpenBottom = true; // the knee and the body hide its ends
        Add("hleg.up/n", up);

        // A full flowing tail: narrow at the dock (top), full through the middle, tapering into windswept locks at the tip.
        var tail = new Canvas(9, 26);
        tail.Body(0, 26, y =>
        {
            float t = y / 25f;
            float half = t > 0.8f ? 1.4f + (1 - t) * 4f : 0.9f + MathF.Sin(MathF.Pow(t, 0.75f) * MathF.PI) * 3.1f;
            float c = 4.5f + MathF.Sin(y * 0.32f) * 0.65f;
            return (c - half, c + half);
        }, mane);
        for (int x = 2; x < 7; x += 2) tail.Clear(x, 0); // windswept tip
        tail.Clear(3, 1); tail.Clear(5, 1);
        Add("htail/n", tail);

        // A camel (docs/archive/WORLD.md W4) is the horse rig in a sand coat with a hump over the back.
        var hump = new Canvas(24, 12);
        hump.Fill((x, y) => InEl(x, y, 12, 12, 11.5f, 11.5f), (x, y) => new Vector3((x - 12) / 12, (y - 12) / 12, 0.7f), new Mat(Style.Coat, Pattern.Hair));
        Add("hhump/n", hump);
    }

    // ---------- beasts (docs/archive/CREATURES.md) ----------

    /// A wolf's parts in grey fur ("/n"); the puppet tints a dire wolf darker. Long parts run tail to nose.
    void Wolf()
    {
        var fur = new Mat(new Color(150, 148, 142), Pattern.Hair);
        var pale = new Mat(new Color(198, 192, 180), Pattern.Hair);
        var dark = new Mat(new Color(78, 76, 74), Pattern.Hair);
        var eye = Mat.Flat(new Color(232, 196, 60));
        var nose = Mat.Flat(new Color(28, 24, 24));

        var body = new Canvas(30, 12);
        body.Columns(0, 30, x => { float u = (x - 15) / 15f; float top = 2.2f + 1.2f * u * u - (x > 18 ? 1.0f : 0), bot = 10.5f - 1.5f * u * u - (x < 10 ? 1.2f : 0); return (top, bot); }, fur);
        body.Area((x, y) => y > 8 && x > 6 && x < 26, pale);              // pale belly
        body.Area((x, y) => y < 4.2f && x > 16 && x < 29, dark);          // dark ruff over the shoulders
        Add("wbody/n", body);

        var head = new Canvas(16, 9);
        head.Columns(0, 16, x => { float h = x < 8 ? 4 : 4 - (x - 8) * 0.32f; float cy = x < 8 ? 4.4f : 4.4f + (x - 8) * 0.18f; return (cy - h, cy + h); }, fur);
        head.Body(0, 3, y => (1.5f + y * 0.4f, 5 - y * 0.4f), dark);       // pricked ear
        head.Set(7, 3, eye);
        head.Set(15, 5, nose); head.Set(14, 5, nose);
        for (int x = 9; x < 15; x++) head.Set(x, 7, ink);                  // the jaw line
        head.Set(11, 7, Mat.Flat(Style.Linen)); head.Set(13, 7, Mat.Flat(Style.Linen));
        Add("whead/n", head);

        var leg = new Canvas(4, 16);
        leg.Rect(0.5f, 0, 3.5f, 2, dark);
        leg.Rect(0.8f, 2, 3.2f, 11, fur);
        leg.Body(11, 16, y => (0.2f, 3.8f), fur);
        Add("wleg/n", leg);

        var tail = new Canvas(6, 15);
        tail.Body(0, 15, y => { float half = 1.2f + MathF.Sin(y / 15 * MathF.PI) * 1.6f; return (3 - half, 3 + half); }, fur);
        tail.Area((x, y) => y > 12, dark);
        Add("wtail/n", tail);
    }

    // ---------- the beasts of docs/archive/MONSTERS.md (neutral palette; the puppet tints kin apart) ----------

    /// A giant spider: a bulbous banded abdomen ("sabdomen"), the head-and-body with its eyes and fangs ("shead"), a
    /// jointed hairy leg ("sleg"), and the web that pins men ("web"). Long parts run tail to nose.
    void Spider()
    {
        var hide = new Mat(new Color(52, 42, 46), Pattern.Hair);
        var dark = new Mat(new Color(30, 24, 28), Pattern.Hair);
        var band = new Mat(new Color(150, 44, 36), Pattern.Hair);
        var pale = new Mat(new Color(176, 158, 130), Pattern.Hair);
        var eye = Mat.Flat(new Color(255, 70, 50));
        var fang = Mat.Flat(new Color(220, 210, 180));

        var abdomen = new Canvas(24, 18);
        abdomen.Ellipse(11.5f, 9.5f, 11.2f, 8.2f, hide);
        abdomen.Area((x, y) => y > 13 && (x - 11.5f) * (x - 11.5f) / 110 + (y - 9.5f) * (y - 9.5f) / 64 <= 1, dark); // the dark underside
        for (int k = 0; k < 3; k++)                                                                                    // red chevrons down the back
        {
            float cx = 6 + k * 5.2f;
            abdomen.Area((x, y) => y > 2.2f && y < 6.5f && MathF.Abs(x - cx) < 1.6f - (y - 2.2f) * 0.15f, band);
        }
        abdomen.Area((x, y) => y > 8.5f && y < 10 && x > 3 && x < 20, pale, 0.3f);                                    // a pale girdle
        abdomen.Set(0, 9, dark); abdomen.Set(0, 10, dark);                                                            // spinnerets
        Add("sabdomen/n", abdomen);

        var head = new Canvas(16, 11);
        head.Columns(0, 13, x => { float h = 3.6f + MathF.Sin(x / 13 * MathF.PI) * 1.2f; return (5 - h, 5.5f + h * 0.7f); }, hide);
        foreach (var (ex, ey) in new[] { (11, 2), (12, 3), (10, 2), (12, 1), (9, 3) }) head.Set(ex, ey, eye, 0.9f);       // a cluster of red eyes
        head.Body(6, 11, y => (12 - (y - 6) * 0.2f, 15 - (y - 6) * 0.5f), dark);                                       // the jaws
        head.Line(14, 7, 13.5f, 10.5f, fang, 0.8f);                                                                   // and the fangs
        head.Line(12.5f, 7.5f, 12.2f, 10.5f, fang, 0.6f);
        Add("shead/n", head);

        var leg = new Canvas(2, 20);
        leg.Rect(0, 0, 2, 20, hide);
        leg.Area((x, y) => y is > 6 and < 7.5f or > 13 and < 14.5f, pale, 0.4f); // pale joints
        leg.Area((x, y) => y > 18, dark);
        Add("sleg/n", leg);

        var web = new Canvas(22, 22);
        var silk = Mat.Flat(new Color(236, 236, 242));
        for (int k = 0; k < 8; k++)
        {
            float a = k * MathF.Tau / 8 + 0.2f;
            web.Line(11, 11, 11 + MathF.Cos(a) * 10.5f, 11 + MathF.Sin(a) * 10.5f, silk, 0.6f);
        }
        foreach (float r in new[] { 4f, 7f, 10f })
            for (int k = 0; k < 8; k++) // each ring sags between the spokes
            {
                float a0 = k * MathF.Tau / 8 + 0.2f, a1 = a0 + MathF.Tau / 8, rm = r * 0.86f, am = (a0 + a1) / 2;
                web.Line(11 + MathF.Cos(a0) * r, 11 + MathF.Sin(a0) * r, 11 + MathF.Cos(am) * rm, 11 + MathF.Sin(am) * rm, silk, 0.5f);
                web.Line(11 + MathF.Cos(am) * rm, 11 + MathF.Sin(am) * rm, 11 + MathF.Cos(a1) * r, 11 + MathF.Sin(a1) * r, silk, 0.5f);
            }
        Add("web/n", web);
    }

    /// A cave bear: a heavy humped body ("bbody"), a broad head with small ears and a pale snout ("bhead"), a thick leg
    /// with claws ("bleg"). Long parts run tail to nose.
    void Bear()
    {
        var fur = new Mat(new Color(104, 72, 48), Pattern.Hair);
        var dark = new Mat(new Color(62, 44, 32), Pattern.Hair);
        var snout = new Mat(new Color(150, 118, 88), Pattern.Hair);
        var claw = Mat.Flat(new Color(222, 214, 196));
        var nose = Mat.Flat(new Color(24, 20, 20));

        var body = new Canvas(32, 18);
        body.Columns(0, 32, x => { float u = (x - 16) / 16f; float top = 3.2f + 2.4f * u * u - (x > 17 && x < 27 ? 1.8f * MathF.Sin((x - 17) / 10 * MathF.PI) : 0), bot = 16.5f - 2.5f * u * u; return (top, bot); }, fur);
        body.Area((x, y) => y > 13 && x > 5 && x < 28, dark); // the darker belly
        Add("bbody/n", body);

        var head = new Canvas(20, 16);
        head.Columns(0, 20, x => { float h = x < 11 ? 6.4f : 6.4f - (x - 11) * 0.5f; float cy = x < 11 ? 8.5f : 8.5f + (x - 11) * 0.3f; return (cy - h, cy + h); }, fur);
        head.Area((x, y) => x > 12 && y > 8, snout);
        head.Ellipse(4, 2.4f, 2.4f, 2.2f, fur);                   // a round ear
        head.Ellipse(4, 2.6f, 1.2f, 1.1f, dark);
        head.Set(19, 10, nose); head.Set(18, 10, nose); head.Set(19, 11, nose); head.Set(18, 9, nose);
        head.Set(10, 6, Mat.Flat(new Color(30, 20, 16)), 0.3f);  // a small dark eye
        head.Set(11, 6, Mat.Flat(new Color(30, 20, 16)), 0.3f);
        for (int x = 12; x < 19; x++) head.Set(x, 13, ink);       // the jaw line
        head.Set(14, 14, Mat.Flat(Style.Linen)); head.Set(17, 14, Mat.Flat(Style.Linen)); // fangs
        Add("bhead/n", head);

        var leg = new Canvas(7, 16);
        leg.Body(0, 13, y => (0.2f + y * 0.03f, 6.8f - y * 0.05f), fur);
        leg.Rect(0, 13, 7, 16, dark);
        foreach (int cx in new[] { 1, 3, 5 }) leg.Set(cx, 15, claw, 0.7f);
        Add("bleg/n", leg);
    }

    /// A wyvern: a scaled body ("ybody"), a long neck ("yneck"), a horned head with a toothed jaw ("yhead"), a wing of
    /// membrane between finger bones ("ywing", leading edge along the top, root at the left), a tail joint ("ytail")
    /// ending in a sting ("ysting"), and a taloned hind leg ("yleg").
    void Wyvern()
    {
        var scale = new Mat(new Color(70, 96, 58), Pattern.Mail);
        var dark = new Mat(new Color(40, 54, 36), Pattern.Mail);
        var belly = new Mat(new Color(196, 170, 104), Pattern.Quilt);
        var web = new Mat(new Color(122, 58, 46), Pattern.Cloth);
        var webDk = new Mat(new Color(80, 36, 32), Pattern.Cloth);
        var bone = new Mat(new Color(206, 196, 168));
        var eye = Mat.Flat(new Color(255, 196, 40));

        var body = new Canvas(28, 13);
        body.Columns(0, 28, x => { float u = (x - 15) / 14f; return (2.5f + 2.6f * u * u, 11.5f - 2.8f * u * u); }, scale);
        body.Area((x, y) => y > 8.5f && x > 4 && x < 25, belly);
        for (int x = 3; x < 26; x += 3) body.Set(x, (int)(2.5f + 2.6f * ((x - 15) / 14f) * ((x - 15) / 14f)) - 1 + 1, dark, 0.7f); // a ridge of spines
        Add("ybody/n", body);

        var neck = new Canvas(16, 8);
        neck.Columns(0, 16, x => { float h = 3.4f - x * 0.1f; return (4 - h, 4 + h); }, scale);
        neck.Area((x, y) => y > 4.6f, belly);
        Add("yneck/n", neck);

        var head = new Canvas(18, 10);
        head.Columns(0, 17, x => { float h = x < 6 ? 3.6f : 3.6f - (x - 6) * 0.22f; return (4.2f - h, 4.6f + h * 0.8f); }, scale);
        head.Line(1, 2, -1, -1, bone, 0.7f); head.Line(3, 1.5f, 2, -1, bone, 0.6f);  // swept horns
        head.Body(5.5f, 10, y => (6, 17 - (y - 5.5f) * 0.6f), dark);                // the lower jaw
        for (int x = 7; x < 16; x += 2) head.Set(x, 6, bone, 0.8f);                 // teeth
        head.Set(5, 3, eye, 0.9f);
        Add("yhead/n", head);

        var wing = new Canvas(34, 22);
        // The membrane: full at the root, cut into scallops between the finger bones along the trailing edge.
        wing.Fill((x, y) =>
        {
            float u = x / 34f, edge = 2 + 18 * (1 - u * 0.75f) - 3.5f * MathF.Abs(MathF.Sin(u * MathF.PI * 3.5f));
            return y > 1.5f && y < edge;
        }, (x, y) => new Vector3(0, -0.2f, 1), web);
        wing.Area((x, y) => y > 1.5f && y < 4 && x < 33, webDk);                    // shade under the arm
        wing.Line(0, 1.5f, 33.5f, 1, bone, 0.7f, 2);                                 // the arm
        foreach (float fx in new[] { 10f, 19f, 27f }) wing.Line(fx, 2, fx * 0.55f + 2, 2 + 18 * (1 - fx / 34 * 0.75f) - 1, bone, 0.5f); // the fingers
        wing.Line(33, 0, 34, 0, bone, 0.9f);                                         // the claw on the wrist
        Add("ywing/n", wing);

        var tail = new Canvas(4, 16);
        tail.Body(0, 16, y => (0.3f + y * 0.03f, 3.7f - y * 0.03f), scale);
        Add("ytail/n", tail);

        var sting = new Canvas(8, 10);
        sting.Body(0, 10, y => { float h = 3.6f * MathF.Sin(MathF.Min(1, y / 6) * MathF.PI * 0.5f) * (y > 6 ? (10 - y) / 4 : 1); return (4 - h, 4 + h); }, dark);
        sting.Line(4, 6, 4, 10, bone, 0.8f);
        Add("ysting/n", sting);

        var leg = new Canvas(5, 14);
        leg.Body(0, 11, y => (0.4f, 4.6f - y * 0.1f), scale);
        leg.Rect(0, 11, 5, 14, dark);
        foreach (int cx in new[] { 0, 2, 4 }) leg.Set(cx, 13, bone, 0.8f);
        Add("yleg/n", leg);
    }

    /// Equine torso span (x = 0 croup/tail to x = 54 shoulder/chest): croup peak, saddle sway, proud withers, tucked flank, deep brisket.
    static (float, float) HorseSpan(float x)
    {
        float u = (x - 27.5f) / 27f;
        float ends = 6f * u * u * u * u;
        float croup = MathF.Exp(-MathF.Pow((x - 13f) / 7f, 2)) * 1.1f;
        float withers = MathF.Exp(-MathF.Pow((x - 41f) / 6f, 2)) * 1.6f;
        float sway = MathF.Exp(-MathF.Pow((x - 27f) / 8f, 2)) * 1.2f;
        float top = 2.6f + ends - croup - withers + sway;
        float flankTuck = MathF.Exp(-MathF.Pow((x - 17f) / 6.5f, 2)) * 2.6f;
        float brisket = MathF.Exp(-MathF.Pow((x - 39f) / 9f, 2)) * 1.5f;
        float bot = 20.5f - ends - flankTuck + brisket;
        return (top, bot);
    }

    static float HorseNeckTop(float x) => 6.4f + x * 0.02f - (6.0f - x * 0.13f) - MathF.Sin(x / 22f * MathF.PI) * 1.45f;
    static float HorseNeckBottom(float x) => 6.4f + x * 0.02f + 6.4f - x * 0.21f - MathF.Sin(Math.Clamp((x - 6f) / 16f, 0, 1) * MathF.PI) * 0.65f;

    static void BodyShape(Canvas c, Mat m) => c.Columns(0.5f, 54.5f, HorseSpan, m);

    /// Saddle and barding over the coat, in the side's colours.
    void HorseGear(string s)
    {
        var saddle = new Canvas(55, 23);
        Saddle(saddle, true);
        Add($"hbody.saddle{s}", saddle);

        var stack = new Canvas(55, 23);
        stack.Columns(15, 42, x => { var (t, _) = HorseSpan(x); return (t + 2f, 19.5f + ((int)x % 4 < 2 ? 1.5f : 0)); }, clothDk);
        stack.Border(trim);
        Saddle(stack, false);
        stack.Soft = true;
        Add($"hbody.steppetack{s}", stack);

        void CaparisonSet(string tag, Mat bodyMat, Mat edgeMat, bool scaled)
        {
            var steelMat = scaled ? brass : plate;
            var cap = new Canvas(55, 23);
            cap.Columns(1.5f, 53.5f, x => { var (t, _) = HorseSpan(x); return (t + 1.5f, 22.4f - ((int)x % 6 < 3 ? 1.6f : 0)); }, bodyMat);
            if (scaled)
            {
                // Staggered riveted lamellar/scale rows catching top light.
                for (int y = 4; y < 21; y += 2)
                    for (int x = 3 + (y / 2 % 2); x < 52; x += 3)
                        if (cap.Has(x, y)) { cap.Shade(x, y, -0.36f); if (cap.Has(x + 1, y - 1)) cap.Shade(x + 1, y - 1, 0.22f); }
            }
            else
            {
                // Draped vertical cloth pleats + riveted steel peytral & crupper plates on gilded/heavy barding.
                for (int x = 6; x < 50; x += 5)
                    for (int y = 6; y < 21; y++)
                        if (cap.Has(x, y)) { cap.Shade(x, y, -0.24f); if (cap.Has(x + 1, y)) cap.Shade(x + 1, y, 0.14f); }
                if (tag == "gildedcaparison")
                {
                    cap.Columns(43, 53, x => { var (t, _) = HorseSpan(x); return (t + 2.0f, 15.5f); }, plate);
                    cap.Columns(2, 12, x => { var (t, _) = HorseSpan(x); return (t + 2.0f, 15.0f); }, plate);
                    for (int x = 44; x < 52; x += 2) if (cap.Has(x, 14)) cap.Set(x, 14, brass);
                    for (int x = 3; x < 11; x += 2) if (cap.Has(x, 13)) cap.Set(x, 13, brass);
                }
            }
            cap.Border(edgeMat);
            if (!scaled) Emblem(cap, 27.5f, 13, 4.5f);
            Saddle(cap, false);
            cap.Soft = true;
            Add($"hbody.{tag}{s}", cap);

            // Articulated crinet: overlapping armored neck lames along the crest over the cloth/scale drape.
            var neck = new Canvas(23, 13);
            neck.Columns(0, 23, x => (HorseNeckTop(x) + 1.8f, HorseNeckBottom(x)), bodyMat);
            neck.Columns(1, 22, x => (HorseNeckTop(x) + 1.6f, HorseNeckTop(x) + 5.0f), steelMat);
            for (int x = 3; x < 21; x += 3)
                for (int y = 1; y < 11; y++)
                    if (neck.Has(x, y)) { neck.Shade(x, y, -0.34f); if (neck.Has(x + 1, y)) neck.Shade(x + 1, y, 0.22f); }
            neck.Border(edgeMat);
            neck.Soft = true;
            Add($"hneck.{tag}{s}", neck);

            // Sculpted medieval steel/brass chanfron: brow plate, central nasal ridge, eye-guards, cheek-flange & trim.
            var head = new Canvas(22, 12);
            head.Columns(4.5f, 20.5f, x => (2.6f + (x - 5) * 0.15f, 9.6f - (x - 5) * 0.16f), steelMat);
            head.Clear(8, 4); head.Clear(9, 4); // eye opening matching new head
            head.Set(7, 4, edgeMat); head.Set(10, 4, edgeMat); head.Set(8, 3, edgeMat); head.Set(9, 3, edgeMat); // brow eye-guard
            for (int x = 6; x < 20; x++)
            {
                int ridge = (int)(3.4f + (x - 5) * 0.15f);
                if (head.Has(x, ridge)) head.Shade(x, ridge, 0.34f); // gleaming nasal ridge
                if (head.Has(x, ridge + 2)) head.Shade(x, ridge + 2, -0.24f); // cheek bevel
            }
            head.Set(6, 5, edgeMat); head.Set(6, 6, edgeMat); // brow rondel / rivet
            for (int y = 4; y <= 8; y++) if (head.Has(5, y)) head.Set(5, y, edgeMat); // poll trim
            Add($"hhead.{tag}{s}", head);

            foreach (var part in new[] { "hchest", "hrump" })
            {
                var c = new Canvas(24, 21);
                c.Ellipse(12, 10.8f, 11.4f, 9.6f, bodyMat);
                if (part == "hchest")
                {
                    // Armored peytral breastplate across the upper chest with central keel and rivets.
                    c.Body(2, 10.5f, y => { float hw = 5.5f + (y - 2) * 0.65f; return (12 - hw, 12 + hw); }, steelMat);
                    for (int y = 3; y < 10; y++) { c.Shade(12, y, 0.30f); c.Shade(11, y, -0.18f); }
                    for (int x = 5; x <= 19; x += 3) if (c.Has(x, 10)) c.Set(x, 10, edgeMat);
                    if (!scaled) Emblem(c, 12, 14.2f, 3.6f);
                }
                else
                {
                    // Vertical draped folds on crupper + dark tail dock.
                    for (int x = 5; x <= 19; x += 4) for (int y = 5; y < 19; y++) if (c.Has(x, y)) c.Shade(x, y, -0.22f);
                    c.Rect(10.8f, 1, 13.2f, 7, Mat.Flat(Style.Mane));
                }
                c.Border(edgeMat);
                c.Soft = true;
                Add($"{part}.{tag}{s}", c);
            }
        }
        CaparisonSet("caparison", cloth, trim, false);
        CaparisonSet("gildedcaparison", cloth, brass, false);
        CaparisonSet("scalebarding", brass, iron, true);
        PeopleBarding(s);
    }

    void Saddle(Canvas c, bool cloth)
    {
        if (cloth)
        {
            c.Rect(19, 4, 37, 15.5f, this.cloth);
            c.Border(trim);
            c.Rect(28, 14, 30, 22, leather);
        }
        c.Body(0.8f, 6.5f, y => (22, 35), leather);
        c.Body(0, 5.5f, y => (20.5f, 23.5f), leather, 0.1f);
        c.Body(0, 4.5f, y => (33.5f, 36), leather, 0.1f);
    }
}
