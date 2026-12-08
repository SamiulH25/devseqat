using Microsoft.Xna.Framework;

namespace Ironfield;

/// MapScreen: what stands where in the 3D settlement scenes (MapScreen.Town3D.cs): the town, the castle, the village.
partial class MapScreen
{
    /// A people's models and men: one layout serves all, each building the same footprint (tools/blender/town_models.py).
    sealed record TownKit(
        string House, string Tavern, string Barracks, string Keep, string Wall, string Tower, string Gate, string Well, string Monument, string Paving,
        string Landmark, string Cottage, string Hall, string Barn, string Field, string Rack, string Tree, string Tree2,
        string Levy, string Foot, string Guard, string Bow, string Hunter, string Body, string Boots, Color Canvas, Color Roof, Color Leaf)
    {
        public string Shade { get; init; } = "oak";                          // the village's own trees
        public (Color Grass, Color Earth, Color Hill)? Land { get; init; }   // dry country; null: green
        public int Woods { get; init; } = 110;                                // trees (or far tents) to the skyline
        public bool Crops { get; init; } = true;                              // a farming village
        public string Riders { get; init; } = "";                             // a mounted troop about the place
    }

    static readonly TownKit Skar = new(
        "house", "longhall", "barracks", "greathall", "palisade", "watchtower", "gate", "well", "runestone", "planks",
        "", "turfhouse", "turfhall", "barn", "crops", "dryrack", "pine", "pine",
        "clansmen", "raiders", "jarl_guard", "rangers", "hunters", "gambeson_fur", "furboots", new(206, 190, 160), new(96, 66, 46), new(60, 94, 52));

    static readonly TownKit Brevon = new(
        "az_house", "az_tavern", "az_barracks", "az_keep", "az_wall", "az_tower", "az_gate", "az_well", "az_cross", "az_paving",
        "az_church", "az_cottage", "az_moot", "az_barn", "crops", "az_vines", "oak", "pine",
        "brevon_fyrd", "manor_foot", "aegis_wardens", "crossbowmen", "town_crossbows", "linen_doublet", "ridingboots", new(226, 214, 190), new(72, 108, 170), new(78, 118, 52));

    static readonly TownKit Vespra = new(
        "vp_house", "vp_tavern", "vp_barracks", "vp_keep", "vp_wall", "vp_tower", "vp_gate", "vp_fountain", "vp_column", "vp_paving",
        "vp_campanile", "vp_cottage", "vp_loggia", "vp_barn", "crops", "az_vines", "oak", "vp_cypress",
        "civic_militia", "ward_swordsmen", "halberdiers", "longbowmen", "commons_bowmen", "linen_doublet", "ridingboots", new(232, 188, 122), new(184, 92, 58), new(82, 112, 50));

    static readonly TownKit Qadir = new(
        "qd_house", "qd_inn", "qd_arsenal", "qd_collegium", "qd_wall", "qd_tower", "qd_gate", "qd_noria", "qd_astrolabe", "qd_paving",
        "qd_observatory", "qd_cottage", "qd_lyceum", "qd_store", "crops", "qd_dyes", "qd_palm", "vp_cypress",
        "oasis_levy", "qadir_foot", "faris_foot", "oasis_bows", "sand_archers", "jubbah", "boots", new(248, 228, 188), new(70, 130, 168), new(96, 132, 52))
    {
        Shade = "qd_palm", Land = (new(190, 162, 108), new(164, 128, 84), new(176, 138, 100)),
    };

    static readonly TownKit Naryn = new(
        "nm_ger", "nm_feast", "nm_warcamp", "nm_ordu", "nm_laager", "nm_tower", "nm_gate", "nm_wellsweep", "nm_wolfstone", "nm_path",
        "nm_ovoo", "nm_smallger", "nm_elders", "nm_shelter", "nm_grass", "nm_meatrack", "nm_farger", "nm_farger",
        "steppe_herdsmen", "yurt_foot", "torguud", "steppe_bows", "herd_boys", "deel", "furboots", new(236, 224, 196), new(182, 72, 46), new(112, 122, 62))
    {
        Shade = "nm_picket", Land = (new(150, 136, 78), new(128, 100, 68), new(142, 134, 90)), Woods = 30, Crops = false, Riders = "steppe_bows",
    };

    static readonly TownKit Brinemere = new(
        "br_house", "br_brewhouse", "br_arsenal", "br_burg", "br_wall", "br_tower", "br_watergate", "br_cistern", "br_column", "br_quay",
        "br_harbour", "br_stilthouse", "br_reevehall", "br_boatshed", "crops", "br_nets", "oak", "br_mast",
        "charter_watch", "canal_foot", "patrician_guard", "league_crossbows", "militia_crossbows", "linen_doublet", "boots", new(222, 208, 184), new(78, 146, 128), new(84, 112, 66))
    {
        Land = (new(92, 106, 68), new(112, 98, 76), new(88, 108, 86)), Woods = 75,
    };

    static readonly TownKit Tarn = new(
        "tn_house", "tn_hospice", "tn_chapterhall", "tn_commandery", "tn_wall", "tn_tower", "tn_passgate", "tn_well", "tn_sunpillar", "tn_flags",
        "tn_chapterhouse", "tn_croft", "tn_priory", "tn_stonebarn", "crops", "tn_hives", "pine", "pine",
        "lay_brothers", "chapter_foot", "knight_brothers", "order_crossbows", "turcopoles", "gambeson", "boots", new(214, 212, 204), new(70, 78, 94), new(66, 90, 68))
    {
        Shade = "pine", Land = (new(100, 106, 80), new(112, 100, 86), new(108, 112, 116)),
    };

    /// The 3D kit for a place's way of building; null where the painted street still serves.
    static TownKit? KitOf(TownLook l) => l.Build switch { "log" => Skar, "timber" when l.Culture == "azure" => Brevon, "timber" when l.Culture == "crimson" => Vespra, "timber" when l.Culture == "league" => Brinemere, "timber" when l.Culture == "order" => Tarn, "white" => Qadir, "tent" => Naryn, _ => null };

    TownKit townKit = Skar;
    const float toYou = MathHelper.PiOver2, away = -MathHelper.PiOver2, toRight = 0, toLeft = MathHelper.Pi;

    // What the helpers below build with, set by `LayTown3D`.
    Settlement townSite = null!;
    Random townRng = new(1);
    Color townCloth, townLeaf;
    int townPal, townIndex;
    bool townDark;

    void LayTown3D(Settlement s, TownLook l, float hour, string key)
    {
        bool snow = l.Snow, castle = s.Kind == SettlementKind.Castle, village = s.Kind == SettlementKind.Village;
        townWorld = new CampWorld
        {
            Key = key, Seed = s.Id, Hour = hour, Flat = 34, Roll = 0, Shade = 60, Reach = 3.2f, Moon = 1.45f,
            Mound = village ? default : new Vector4(0, castle ? -17 : -27, 9, castle ? 1.6f : 2.8f),
            Grass = snow ? new Color(206, 214, 226) : new Color(88, 108, 58),
            Earth = snow ? new Color(150, 138, 130) : new Color(118, 92, 66),
            Hill = snow ? new Color(188, 200, 220) : new Color(60, 88, 58),
        };
        if (!snow && KitOf(l)?.Land is { } land) (townWorld.Grass, townWorld.Earth, townWorld.Hill) = land;
        townMen.Clear(); townSigns.Clear(); townChimneys.Clear(); townWalkers.Clear(); townDrill.Clear(); townBeasts.Clear();
        townSite = s; townIndex = 0; townDark = CampStage.DarkAt(hour) > 0.5f;
        townRng = new Random(s.Id * 41 + 3);
        townPal = Style.PaletteOf(s.Faction);
        townCloth = Style.Sides[townPal].Cloth;
        townKit = KitOf(l) ?? Skar;
        townLeaf = snow ? new Color(120, 148, 140) : townKit.Leaf;
        LayCountry(castle ? 8 : 3.5f);
        if (village) LayVillage(snow);
        else if (castle) LayCastle();
        else LayStreet();
        StandOnGround();
    }

    /// The pines behind and the tufts of grass either side of the middle `clear` metres.
    void LayCountry(float clear)
    {
        var rng = townRng;
        for (int i = 0; i < townKit.Woods; i++)
        {
            float x = rng.NextSingle() * 116 - 58, z = -36 - rng.NextSingle() * 22;
            if (MathF.Abs(x) < 8 && z > -42) continue;
            Put(i % 3 == 0 ? townKit.Tree2 : townKit.Tree, x, z, rng.NextSingle() * 6, 1.1f + rng.NextSingle() * 0.7f);
        }
        for (int i = 0; i < 110; i++)
        {
            float x = rng.NextSingle() * 30 - 15, z = rng.NextSingle() * 24 - 10;
            if (MathF.Abs(x) < clear) continue;
            Put("tuft", x, z, rng.NextSingle() * 6, 0.6f + rng.NextSingle() * 0.5f);
        }
    }

    /// The knoll lifts men, fires, lamps and standards, as `BuildStill` lifts the models.
    void StandOnGround()
    {
        var w = townWorld;
        float Up(Vector3 v) => v.Y + CampStage.Height(v.X, v.Z, w);
        foreach (var u in townMen) u.Altitude += CampStage.Height(u.Pos.X, u.Pos.Y, w);
        for (int i = 0; i < w.Fires.Count; i++) w.Fires[i] = w.Fires[i] with { Pos = w.Fires[i].Pos with { Y = Up(w.Fires[i].Pos) } };
        for (int i = 0; i < w.Lanterns.Count; i++) w.Lanterns[i] = w.Lanterns[i] with { Y = Up(w.Lanterns[i]) };
        for (int i = 0; i < w.Banners.Count; i++) w.Banners[i] = w.Banners[i] with { Foot = w.Banners[i].Foot with { Y = Up(w.Banners[i].Foot) } };
    }

    void Standard(float x, float z) => townWorld.Banners.Add((new Vector3(x, 0, z), C.ArmsOver(townSite), x));

    /// The hall's own light, so it is not lost in the night (first in the list: only so many lamps are lit).
    void HallLamps(float z)
    {
        if (townDark)
            foreach (float x in new[] { -2.4f, 2.4f }) townWorld.Lanterns.Insert(0, new Vector3(x, 2.6f, z));
    }

    void LayCastle()
    {
        // The yard seen from inside the gate: the jarl's hall on its knoll, the palisade round, towers in the corners.
        House(townKit.Keep, 0, -17, 0, 1.0f, 3.6f);
        townChimneys.Add(new Vector3(-1.8f, 8.2f, -17));
        for (float x = -14; x <= 14.1f; x += 4) Put(townKit.Wall, x, -26);
        for (float z = -24; z <= 10; z += 4) { Put(townKit.Wall, -16, z, MathHelper.PiOver2); if (z is < -6 or > -1) Put(townKit.Wall, 16, z, -MathHelper.PiOver2); }
        Put(townKit.Gate, 16, -3.5f, -MathHelper.PiOver2);
        Put(townKit.Tower, -14.5f, -22, 0.4f); Put(townKit.Tower, 14.5f, -22, -0.4f);
        House(townKit.Barracks, -11, -8, 0.85f, 1, 2.6f);
        House(townKit.House, 11.5f, -11, -0.8f, 1, 2.5f);
        Put("rack", -7.6f, -4.5f, 0.7f); Put("rack", -9.4f, -1, 1.1f);
        Put("anvil", 8.6f, -7.5f, -0.4f); Brazier(9.6f, -8.2f, 0.55f);
        Put("stores", 10.5f, -0.5f, -0.9f); Put("woodpile", -11, 2, 1.2f); Put("wagon", 11, 3.5f, -1.1f);
        Put("dummy", -6.2f, 0.5f, 0.3f); Put("dummy", -7.2f, 3.2f, 0.5f);
        Put("butt", 6.8f, -2.5f, -0.9f); Put("butt", 8.2f, 0.2f, -1.0f);
        Put(townKit.Monument, -4.6f, -9.5f, 0.3f);
        Brazier(-2.9f, -11.2f); Brazier(2.9f, -11.2f); Brazier(6.5f, 5, 0.5f);
        Trod(0, 0, 9); Trod(0, -9, 5); Trod(8, -6, 4); Trod(-8, -4, 4); Trod(11, -3.5f, 4); Trod(0, 9, 7);
        // Drill: two files facing each other, a master over them; archers at the butts; guards and sentries.
        for (int i = 0; i < 4; i++)
        {
            Spar(Man(i % 2 == 0 ? townKit.Levy : townKit.Foot, -2.6f, -4.2f + i * 1.7f, toRight),
                Man(i % 2 == 0 ? townKit.Foot : townKit.Levy, -1.0f, -4.2f + i * 1.7f, toLeft), i * 0.9f);
        }
        Man(townKit.Guard, 0.9f, -1.6f, toLeft);
        Practise(Man(townKit.Guard, -5.1f, 0.6f, toLeft), 0.3f); Practise(Man(townKit.Guard, -6.2f, 3.1f, toLeft), 1.5f);
        Practise(Man(townKit.Hunter, 3.6f, -2.2f, toRight - 0.05f), 0); Practise(Man(townKit.Bow, 4.3f, 0.4f, toRight), 1.3f);
        Practise(Man(townKit.Levy, 7.6f, -7.2f, toRight, bare: true), 0.7f); // at the anvil
        Walk(-6, -12, 6, -12.5f, 0); Walk(12, 1.5f, 6, 7, 4);
        Man(townKit.Guard, -1.9f, -11.6f, toYou); Man(townKit.Guard, 1.9f, -11.6f, toYou);
        Man(townKit.Guard, 14.2f, -1.4f, toLeft); Man(townKit.Guard, 14.2f, -5.6f, toLeft);
        Man(townKit.Bow, -14.5f, -22, toYou, up: 5.1f); Man(townKit.Bow, 14.5f, -22, toYou, up: 5.1f);
        townSigns.Add(("YARD", new Vector3(-11, 0, -7), 3, 3.4f));
        townSigns.Add(("KEEP", new Vector3(0, 1.6f, -14.4f), 4.5f, 7.6f));
        Standard(-4.2f, -12.5f); Standard(4.2f, -12.5f);
        Rider(-4.6f, 5.5f, toRight + 0.2f); Rider(7.5f, 4.5f, toLeft - 0.3f);
        HallLamps(-12.8f);
    }

    void LayStreet()
    {
        var rng = townRng;
        // A street of boards running up to the hall: the barracks to the toLeft, the mead hall to the toRight, the market between.
        for (float z = 18; z > -19; z -= 4) Put(townKit.Paving, 0, z);
        House(townKit.Barracks, -11, -4.5f, 0.7f, 1.05f);
        House(townKit.Tavern, 10.2f, -4.8f, -0.62f, 1.0f, 3);
        townChimneys.Add(new Vector3(9, 4.8f, -5.6f));
        House(townKit.Keep, 0, -27, 0, 1.05f, 3.8f);
        townChimneys.Add(new Vector3(-1.8f, 9.6f, -27));
        foreach (var (x, z, yaw, k) in new[] { (-7.2f, -14f, 0.45f, 1f), (-13.5f, -12f, 0.6f, 0.92f), (7f, -15f, -0.45f, 0.95f), (13.8f, -13.5f, -0.6f, 1f), (-5.4f, -20f, 0.3f, 0.9f), (5.8f, -21f, -0.3f, 0.92f), (-12f, -21f, 0.35f, 1f), (12.4f, -22f, -0.35f, 0.95f) })
        {
            House(townKit.House, x, z, yaw, k, 2.4f);
            if (rng.Next(2) == 0) townChimneys.Add(new Vector3(x, 3.6f * k, z));
        }
        for (float x = -26; x <= 26.1f; x += 4) if (MathF.Abs(x) > 8) Put(townKit.Wall, x, -29, 0, 1.15f);
        Put(townKit.Tower, -17.5f, -18, 0.4f); Put(townKit.Tower, 18, -19, -0.4f);
        Put("stall_fish", -3.9f, -2.6f, 0.42f); Put("stall_furs", -3.4f, -9.2f, 0.28f); Put("stall_iron", 3.8f, -7.4f, -0.36f);
        Put(townKit.Well, 3.4f, -0.2f, 0.5f);
        Put(townKit.Monument, -9.2f, 3.8f, 0.5f, 0.85f);
        Put("rack", -7.4f, -0.6f, 0.9f); Put("dummy", -8.6f, 2.4f, 0.6f); Put("anvil", 5.6f, -9.8f, -0.4f);
        Put("table", 7.4f, 1.0f, -0.6f); Put("logseat", 7.0f, 2.3f, -0.6f); Put("stores", 12.4f, 1.2f, -0.8f);
        Put("woodpile", -12.8f, 1.2f, 1.1f); Put("wagon", -11.5f, 5.5f, 0.9f); Put("sacks", 4.9f, -5.6f, 0.4f);
        Brazier(-2.1f, 3.4f); Brazier(5.2f, -2.4f); Brazier(-2.2f, -15.5f); Brazier(2.2f, -15.5f);
        Trod(0, 0, 6); Trod(0, -10, 6); Trod(0, -18, 5); Trod(-8, -1, 4); Trod(8, 0, 5); Trod(0, 8, 6);

        // The market: sellers behind their boards, buyers before them.
        Folk(-4.2f, -3.3f, toYou - 0.4f); Folk(-3.0f, -0.9f, away - 0.3f); Folk(-4.6f, -0.7f, away + 0.2f);
        Folk(-3.6f, -9.9f, toYou - 0.3f); Folk(-2.2f, -7.7f, away - 0.5f);
        Folk(4.1f, -8.1f, toYou + 0.4f); Folk(3.0f, -5.7f, away + 0.4f); Practise(Man(townKit.Levy, 5.6f, -9f, toYou, bare: true), 0.7f);
        // At the well, on the street, outside the mead hall.
        Folk(2.4f, 0.7f, toRight - 0.4f); Folk(4.3f, 0.9f, toLeft + 0.6f);
        // Coming and going on the boards, and across between the houses.
        Walk(-0.5f, 7, -0.5f, -11, 0); Walk(0.6f, -17, 0.6f, 3, 6); Walk(-4, -13, 4.5f, -12.5f, 3);
        Walk(1.8f, 4.2f, 8.5f, 5, 9); Walk(-1.6f, -5.8f, 1.9f, -4.6f, 1);
        Folk(8.0f, 1.9f, toLeft + 0.3f); Man(townKit.Levy, 6.3f, 0.8f, toRight + 0.4f, bare: true); Man(townKit.Foot, 6.9f, -0.4f, toYou, bare: true);
        // The barracks and the watch.
        Man(townKit.Guard, -8.2f, -1.6f, toYou - 0.5f); Practise(Man(townKit.Levy, -7.7f, 2.6f, toLeft), 0.4f); Man(townKit.Guard, -2.0f, -20.5f, toYou); Man(townKit.Guard, 2.0f, -20.5f, toYou);
        Man(townKit.Bow, -17.5f, -18, toYou, up: 5.1f); Man(townKit.Bow, 18, -19, toYou, up: 5.1f);

        townSigns.Add(("BARRACKS", new Vector3(-11, 0, -2.8f), 2.8f, 4.5f));
        townSigns.Add(("MARKET", new Vector3(-3.9f, 0, -2.6f), 1.8f, 2.8f));
        townSigns.Add(("TAVERN", new Vector3(9.4f, 0, -2.6f), 4, 4.8f));
        townSigns.Add(("KEEP", new Vector3(0, 2.8f, -24), 3.5f, 7.5f));
        if (townKit.Landmark != "") Put(townKit.Landmark, -15.5f, -34, 0.25f, 1.15f);
        Standard(-3.2f, -18); Standard(3.2f, -18);
        Rider(-5.8f, 6.5f, toYou - 0.9f); Rider(6.8f, -11, toLeft + 0.4f);
        HallLamps(-22.4f);
    }

    /// Turf roofs round a green: the elders' house up the lane, the recruits' ground to the toLeft, barn and sheep pen to the right.
    void LayVillage(bool snow)
    {
        var rng = townRng;
        House(townKit.Hall, 4.6f, -9.5f, -0.28f, 1.05f, 3.4f);
        if (townKit.Landmark != "") Put(townKit.Landmark, -22, -40, 0.35f, 0.8f); // a church spire over the fields
        townChimneys.Add(new Vector3(3.4f, 4.2f, -9.3f));
        foreach (var (x, z, yaw, k) in new[] { (-11.8f, -11f, 0.5f, 1f), (-3.6f, -17f, 0.12f, 0.95f), (13f, -12.5f, -0.55f, 0.95f), (7.6f, -21f, -0.22f, 1f), (-13.5f, -22f, 0.3f, 0.95f), (17f, -23f, -0.4f, 1f) })
        {
            House(townKit.Cottage, x, z, yaw, k, 2.4f);
            if (rng.Next(3) > 0) townChimneys.Add(new Vector3(x - 0.8f, 3.2f * k, z));
        }
        House(townKit.Barn, 11.4f, -3.4f, -0.72f, 1, 2);
        Put("haystack", 13.4f, 1.2f); Put("haystack", 14.8f, -0.8f, 1, 0.85f); Put("haystack", 11.2f, -17.5f, 2, 0.9f);
        // Barley beyond the houses and a strip by the green; stubble under snow.
        if (!snow && townKit.Crops)
        {
            for (float x = -26; x <= 26; x += 4.4f)
                for (float z = -26; z >= -31; z -= 2.4f) Put("crops", x, z);
            Put(townKit.Field, -16, -14, 0.5f); Put(townKit.Field, -17.2f, -11.8f, 0.5f);
        }
        foreach (var (x, z, k) in new[] { (-9.8f, -6.5f, 1.05f), (-18f, -18f, 1.2f), (15f, -18f, 1.1f), (0.5f, -23f, 0.9f), (21f, -9f, 1f) })
            Put(townKit.Shade, x, z, rng.NextSingle() * 6, k);
        // The green: the old stone, the well, a bench, the posts the lads hit.
        Put(townKit.Monument, -9, -3.2f, 0.4f); Put(townKit.Well, -3.6f, -5.4f, 0.4f);
        Put("logseat", -7.2f, -4.6f, 0.2f); Put("dummy", -9.4f, 1.2f, 0.5f); Put("butt", -11.4f, 3.2f, 0.9f);
        Put("rack", -11.6f, -1.8f, 0.9f);
        Standard(-6.2f, -4.4f);
        // The pen.
        foreach (float x in new[] { 7f, 10 }) { Put("wattle", x, 1.4f); Put("wattle", x, 6.4f); }
        foreach (float x in new[] { 5.5f, 11.5f }) { Put("wattle", x, 2.9f, MathHelper.PiOver2); Put("wattle", x, 4.9f, MathHelper.PiOver2); }
        for (int i = 0; i < 6; i++) townBeasts.Add(("sheep", new Vector2(6.6f + i % 3 * 1.9f, 2.8f + i / 3 * 2.2f), 0.7f, townSite.Id * 7 + i * 101));
        for (int i = 0; i < 6; i++) townBeasts.Add(("hen", new Vector2(i < 4 ? -2.8f - i % 2 : 2.8f, i < 4 ? 4.2f + i / 2 * 1.2f : -4.6f - (i - 4)), 0.9f, townSite.Id * 11 + i * 77));
        // Work and weather: the pot on its fire, fish on the racks, wood, the cart.
        Put("campfire", 1.6f, -2.4f); Put("cauldron", 1.6f, -2.4f);
        townWorld.Fires.Add(new CampBlaze(new Vector3(1.6f, 0, -2.4f), 0.55f, true));
        Brazier(2.2f, -6.2f); Brazier(6.4f, -6.9f);
        Put(townKit.Rack, -12.8f, 5, 0.8f); Put(townKit.Rack, -7.4f, -11.5f, 0.3f);
        Put("woodpile", 8.8f, -8, -0.6f); Put("wagon", -13.5f, 1.2f, 0.8f); Put("sacks", 8.4f, -2.2f, -0.5f);
        Put("table", -2.6f, -10, 0.2f);
        Trod(0, 8, 3); Trod(0.5f, 3, 3); Trod(1.6f, -2.5f, 3.5f); Trod(3.6f, -6, 3.5f); Trod(8.5f, 4, 3.5f); Trod(-7, -1, 4.5f); Trod(10, -2, 3);

        Folk(0.6f, -2.2f, toRight); Folk(2.5f, -1.6f, toLeft + 0.5f);          // at the pot
        Folk(-3.4f, -4.2f, away + 0.3f); Folk(-7.6f, -10.4f, away);           // at the well and the rack
        Folk(3.6f, -6.4f, toYou + 0.2f); Folk(5.2f, -6.5f, toYou - 0.4f);     // the elders before their door
        Folk(5, 4, toRight);                                                  // minding the pen
        Practise(Man(townKit.Levy, 8, -6.6f, away - 0.4f, bare: true), 0.2f);     // splitting wood
        Spar(Man(townKit.Levy, -6.8f, 0.2f, toRight, bare: true), Man(townKit.Levy, -5.2f, 0.2f, toLeft, bare: true), 0.4f);
        Practise(Man(townKit.Levy, -8.4f, 1.3f, toLeft, bare: true), 1.1f);
        Practise(Man(townKit.Hunter, -7.6f, 3.4f, toLeft + 0.05f), 0.6f);
        Man(townKit.Guard, -4.6f, -1.8f, toLeft + 0.9f);                       // who drills them
        Walk(-0.4f, 9, 1, -0.8f, 0); Walk(-12, -8, -1, -12, 4); Walk(1, -13.5f, 11, -9.8f, 7); Walk(-2.2f, 2, 3.6f, 1, 2);
        Rider(-2.6f, -13, toLeft + 0.6f); Rider(12.5f, 8, toLeft);
        townSigns.Add(("GREEN", new Vector3(-6.4f, 0, -2), 3.5f, 3.2f));
        townSigns.Add(("ELDERS", new Vector3(4.6f, 0, -7), 3.8f, 4.4f));
    }

    void Put(string part, float x, float z, float yaw = 0, float scale = 1) =>
        townWorld.Pieces.Add(new CampPiece(part, new Vector3(x, 0, z), yaw, scale, townKit.Canvas, townCloth, townLeaf, townKit.Roof));

    /// A building, with its lit windows after dark and the lamp light they throw out `front` metres before it.
    void House(string part, float x, float z, float yaw, float scale = 1, float front = 2.6f)
    {
        Put(part, x, z, yaw, scale);
        if (!townDark || part == townKit.Barn) return;
        Put(part + "_lit", x, z, yaw, scale);
        townWorld.Lanterns.Add(new Vector3(x + MathF.Sin(yaw) * front * scale, 1.4f, z + MathF.Cos(yaw) * front * scale));
    }

    void Brazier(float x, float z, float size = 0.42f)
    {
        Put("brazier", x, z);
        townWorld.Fires.Add(new CampBlaze(new Vector3(x, 1.02f, z), size, true));
    }

    void Trod(float x, float z, float r) => townWorld.Trodden.Add((new Vector2(x, z), r));

    /// A horseman sitting his horse, for a people that lives in the saddle.
    void Rider(float x, float z, float face)
    {
        if (townKit.Riders != "") Man(townKit.Riders, x, z, face, mounted: true);
    }

    Unit Man(string troop, float x, float z, float face, bool bare = false, float up = 0, bool mounted = false)
    {
        var type = Troops.Get(troop).Clone();
        if (!mounted) type.Mount = null;
        if (bare) type.Look = type.Look with { Head = "none", Shield = "none" };
        var u = Standing(type, townPal, new Vector2(x, z), face, townIndex++, townSite.Id * 31 + townIndex * 7);
        u.BareHanded = bare; u.Altitude = up; u.SoldierId = townSite.Id * 97 + townIndex;
        if (mounted) { u.Horse = type.Mount; u.HorseHp = type.Mount?.Hp ?? 0; u.EnemyDist = float.MaxValue; }
        townMen.Add(u);
        return u;
    }
    Unit Folk(float x, float z, float face)
    {
        bool woman = townRng.Next(2) == 0;
        var type = Troops.Get(townKit.Levy).Clone();
        type.Mount = null;
        int seed = townSite.Id * 53 + townIndex * 11, visage = Variety.Visage(townSite.Culture, seed);
        var feat = Variety.DeriveFeatures(seed, Variety.Parts(visage).Item3, woman, 20 + townRng.Next(30));
        type.Look = new Look("none", townRng.Next(3) == 0 ? townKit.Body : "tunic", "cloth", townKit.Boots, "skin", "none", "none", false, false, false,
            Visage: visage, Features: Variety.PackFeatures(woman ? 1 + townRng.Next(2) : feat.Cut, woman ? 0 : feat.Beard, feat.Eye, feat.Brow, feat.Nose, feat.Jaw, 0, woman), Gown: woman);
        var u = Standing(type, townRng.Next(3) == 0 ? townPal : 3, new Vector2(x, z), face, townIndex++, seed);
        u.BareHanded = true; u.SoldierId = townSite.Id * 89 + townIndex; u.RenderLook = type.Look; u.RenderLookFor = type;
        townMen.Add(u);
        return u;
    }
    void Walk(float x0, float z0, float x1, float z1, float offset)
    {
        var (a, b) = (new Vector2(x0, z0), new Vector2(x1, z1));
        townWalkers.Add((Folk(x0, z0, MathF.Atan2(z1 - z0, x1 - x0)), a, b, offset));
    }
    void Spar(Unit a, Unit b, float offset) { a.EnemyDist = b.EnemyDist = 1.6f; townDrill.Add((a, b, offset)); }
    void Practise(Unit u, float offset) { u.EnemyDist = u.Type.Ammo > 0 ? 10 : 1.6f; townDrill.Add((u, null, offset)); }
}
