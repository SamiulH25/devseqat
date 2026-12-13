using Microsoft.Xna.Framework;

namespace Ironfield;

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

    public static readonly TownKit Skar = new(
        "house", "longhall", "barracks", "greathall", "palisade", "watchtower", "gate", "well", "runestone", "planks",
        "", "turfhouse", "turfhall", "barn", "crops", "dryrack", "pine", "pine",
        "clansmen", "raiders", "hearthguard", "frost_hunters", "taiga_trappers", "gambeson_fur", "furboots", new(206, 190, 160), new(96, 66, 46), new(60, 94, 52));

    public static readonly TownKit Brevon = new(
        "az_house", "az_tavern", "az_barracks", "az_keep", "az_wall", "az_tower", "az_gate", "az_well", "az_cross", "az_paving",
        "az_church", "az_cottage", "az_moot", "az_barn", "crops", "az_vines", "oak", "pine",
        "brevon_fyrd", "manor_foot", "men_at_arms", "crossbowmen", "town_crossbows", "linen_doublet", "ridingboots", new(226, 214, 190), new(72, 108, 170), new(78, 118, 52));

    public static readonly TownKit Vespra = new(
        "vp_house", "vp_tavern", "vp_barracks", "vp_keep", "vp_wall", "vp_tower", "vp_gate", "vp_fountain", "vp_column", "vp_paving",
        "vp_campanile", "vp_cottage", "vp_loggia", "vp_barn", "crops", "az_vines", "oak", "vp_cypress",
        "civic_militia", "ward_swordsmen", "vespra_billmen", "longbowmen", "commons_bowmen", "linen_doublet", "ridingboots", new(232, 188, 122), new(184, 92, 58), new(82, 112, 50));

    public static readonly TownKit Qadir = new(
        "qd_house", "qd_inn", "qd_arsenal", "qd_collegium", "qd_wall", "qd_tower", "qd_gate", "qd_noria", "qd_astrolabe", "qd_paving",
        "qd_observatory", "qd_cottage", "qd_lyceum", "qd_store", "crops", "qd_dyes", "qd_palm", "vp_cypress",
        "oasis_levy", "qadir_foot", "ghazis", "slingers", "sand_archers", "jubbah", "boots", new(248, 228, 188), new(70, 130, 168), new(96, 132, 52))
    {
        Shade = "qd_palm", Land = (new(190, 162, 108), new(164, 128, 84), new(176, 138, 100)),
    };

    public static readonly TownKit Naryn = new(
        "nm_ger", "nm_feast", "nm_warcamp", "nm_ordu", "nm_laager", "nm_tower", "nm_gate", "nm_wellsweep", "nm_wolfstone", "nm_path",
        "nm_ovoo", "nm_smallger", "nm_elders", "nm_shelter", "nm_grass", "nm_meatrack", "nm_farger", "nm_farger",
        "steppe_herdsmen", "yurt_foot", "yurt_guards", "steppe_bows", "herd_riders", "deel", "furboots", new(236, 224, 196), new(182, 72, 46), new(112, 122, 62))
    {
        Shade = "nm_picket", Land = (new(150, 136, 78), new(128, 100, 68), new(142, 134, 90)), Woods = 30, Crops = false, Riders = "steppe_bows",
    };

    public static readonly TownKit Brinemere = new(
        "br_house", "br_brewhouse", "br_arsenal", "br_burg", "br_wall", "br_tower", "br_watergate", "br_cistern", "br_column", "br_quay",
        "br_harbour", "br_stilthouse", "br_reevehall", "br_boatshed", "crops", "br_nets", "oak", "br_mast",
        "charter_watch", "canal_foot", "patrician_guard", "league_crossbows", "militia_crossbows", "linen_doublet", "boots", new(222, 208, 184), new(78, 146, 128), new(84, 112, 66))
    {
        Land = (new(92, 106, 68), new(112, 98, 76), new(88, 108, 86)), Woods = 75,
    };

    public static readonly TownKit Tarn = new(
        "tn_house", "tn_hospice", "tn_chapterhall", "tn_commandery", "tn_wall", "tn_tower", "tn_passgate", "tn_well", "tn_sunpillar", "tn_flags",
        "tn_chapterhouse", "tn_croft", "tn_priory", "tn_stonebarn", "crops", "tn_hives", "pine", "pine",
        "lay_brothers", "chapter_foot", "hammer_brothers", "order_crossbows", "order_riders", "gambeson", "boots", new(214, 212, 204), new(70, 78, 94), new(66, 90, 68))
    {
        Shade = "pine", Land = (new(100, 106, 80), new(112, 100, 86), new(108, 112, 116)),
    };

    /// The 3D kit for a way of building (`Architecture`) and a people; null where the painted street still serves.
    public static TownKit? Of(string build, string people) => build switch { "log" => Skar, "timber" when people == "azure" => Brevon, "timber" when people == "crimson" => Vespra, "timber" when people == "league" => Brinemere, "timber" when people == "order" => Tarn, "white" => Qadir, "tent" => Naryn, _ => null };
}
