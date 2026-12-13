using Microsoft.Xna.Framework;

namespace Ironfield;

/// A kit: one troop's own set of parts, modelled together (Data/meshes/brevon.bin, skar.bin, eyrie.bin, vespra.bin, qadir.bin, brine.bin and tarn.bin, made by
/// tools/gltf/blockbench/export_brevon_kits.js, export_skar_kits.js, export_eyrie_kits.js, export_vespra_kits.js and export_qadir_kits.js and export_brinemere_kits.js and export_tarn_kits.js and export_folk_kits.js) and worn by naming it in the look (`"kit"` in Data/troops.json). Each
/// slot comes in three makes and every man gets his own mix of them. It changes only what is drawn: the look's other
/// names still decide the man's armour and weapon in the fight.
public sealed partial class MeshKit3D
{
    static readonly string[] KitSlots = { "helm", "torso", "arms", "legs", "shield", "weapon" };
    /// How many mixes a kit has: three makes of each slot.
    public const int KitMixes = 729;

    /// What a kit does that its meshes cannot say; makes are named a, b, c. OpenHelms: the man's own face shows in them.
    /// Breasts: cloth torsos the company's arms are painted on. EdgeZ: a blade, its edge on +Z. Lance: how big the
    /// company's banner flies on it (0: none). BackShield: a shield slung on his back for looks, which he never fights with.
    /// BareHeads: "helms" that are only a band or a mask strap, so his whole head of hair shows.
    /// BackStandard: the company's banner flies from a pole on his back (how big; 0: none).
    public readonly record struct KitTraits(string OpenHelms = "", string Breasts = "", float Lance = 0, bool BackShield = false, string BareHeads = "", float LanceTop = 2.38f, float BackStandard = 0);

    /// Brevon's, Skar's, the Eyries', Vespra's and Qadir's troops (docs/pre-demo/TROOP_DESIGN.md).
    public static readonly IReadOnlyDictionary<string, KitTraits> Kits = new Dictionary<string, KitTraits>
    {
        ["brevon_levy"] = new(OpenHelms: "abc"),
        ["brevon_hedge"] = new(OpenHelms: "abc", Breasts: "b"),
        ["brevon_bulwark"] = new(OpenHelms: "b", Breasts: "abc"),
        ["brevon_shire"] = new(OpenHelms: "abc", Breasts: "bc"),
        ["brevon_stonewall"] = new(OpenHelms: "b", Breasts: "abc"),
        ["brevon_belfry"] = new(OpenHelms: "abc", Breasts: "b", BackShield: true),
        ["brevon_rampart"] = new(OpenHelms: "abc", Breasts: "abc", BackShield: true),
        ["brevon_spur"] = new(OpenHelms: "abc", Breasts: "ac", Lance: 0.65f),
        ["brevon_ironspur"] = new(OpenHelms: "abc", Breasts: "abc", Lance: 0.75f),
        ["brevon_warspur"] = new(OpenHelms: "ab", Breasts: "c", Lance: 0.85f),
        ["brevon_squire"] = new(OpenHelms: "a", Breasts: "ac", Lance: 0.7f),
        ["brevon_sunsteel"] = new(Breasts: "c", Lance: 0.9f),
        ["brevon_oriflamme"] = new(Breasts: "ac", Lance: 1f),
        // the Marchers
        ["brevon_beacon"] = new(OpenHelms: "abc"),
        ["brevon_ember"] = new(OpenHelms: "abc"),
        ["brevon_wildfire"] = new(OpenHelms: "abc"),
        // Skar: their axes lead with the edge
        ["skar_kinsman"] = new(OpenHelms: "bc", BareHeads: "a"),
        ["skar_treefeller"] = new(OpenHelms: "ac", BareHeads: "b"),
        ["skar_gatesplitter"] = new(OpenHelms: "abc"),
        ["skar_reaver"] = new(OpenHelms: "abc"),
        ["skar_sleet"] = new(OpenHelms: "abc"),
        ["skar_hailbreaker"] = new(OpenHelms: "abc"),
        ["skar_hamstringer"] = new(OpenHelms: "bc", BareHeads: "a"),
        ["skar_horsereaper"] = new(OpenHelms: "abc"),
        ["skar_tusksworn"] = new(OpenHelms: "abc"),
        ["skar_ironbristle"] = new(OpenHelms: "b"),
        ["skar_winterbear"] = new(OpenHelms: "ac"),
        // the Holtmen: masked, but for the half mask
        ["skar_snare"] = new(OpenHelms: "c"),
        ["skar_deadfall"] = new(OpenHelms: "c"),
        ["skar_widowmaker"] = new(OpenHelms: "c"),
        // the Eyries: faces show in all but the Butcherbirds' masks and two of the Stormwings' helms
        ["eyrie_eyas"] = new(OpenHelms: "abc"),
        ["eyrie_kestrel"] = new(OpenHelms: "abc"),
        ["eyrie_goshawk"] = new(OpenHelms: "abc"),
        ["eyrie_peregrine"] = new(OpenHelms: "abc"),
        ["eyrie_talon"] = new(OpenHelms: "abc", Lance: 0.65f, LanceTop: 1.82f),
        ["eyrie_lancer"] = new(OpenHelms: "abc", Lance: 0.75f, LanceTop: 1.82f),
        ["eyrie_shrike"] = new(OpenHelms: "abc"),
        ["eyrie_butcher"] = new(OpenHelms: ""),
        ["eyrie_heir"] = new(OpenHelms: "abc"),
        ["eyrie_gyrfalcon"] = new(OpenHelms: "abc"),
        ["eyrie_stormwing"] = new(OpenHelms: "b"),
        // Vespra: caps, kettle hats and burgonets show a face; the Hollow's greathelms and crowned helms (and the Cadets' circlets, which
        // leave the whole head bare) do not. Blades lead with the edge; bills and partisans are thrust.
        ["vespra_militia"] = new(OpenHelms: "abc"),
        ["vespra_ward"] = new(OpenHelms: "abc"),
        ["vespra_greatsword"] = new(OpenHelms: "abc", Breasts: "ac"),
        ["vespra_roseblade"] = new(OpenHelms: "abc", Breasts: "ac"),
        ["vespra_billman"] = new(OpenHelms: "abc", Breasts: "b"),
        ["vespra_partisan"] = new(OpenHelms: "abc"),
        ["vespra_bowman"] = new(OpenHelms: "abc"),
        ["vespra_longbow"] = new(OpenHelms: "abc", Breasts: "b"),
        ["vespra_hobilar"] = new(OpenHelms: "abc", Breasts: "b"),
        ["vespra_lancer"] = new(OpenHelms: "abc", Breasts: "ab", Lance: 0.7f),
        ["vespra_cadet"] = new(BareHeads: "abc", Breasts: "a"),
        ["vespra_squire"] = new(OpenHelms: "c"),
        ["vespra_knight"] = new(OpenHelms: ""),
        // Qadir: the face under the visor or veil is the soldier's own.
        ["qadir_levy"] = new(OpenHelms: "abc"),
        ["qadir_gatefoot"] = new(OpenHelms: "abc"),
        ["qadir_warden"] = new(OpenHelms: "abc"),
        ["qadir_slinger"] = new(OpenHelms: "abc"),
        ["qadir_archer"] = new(OpenHelms: "abc"),
        ["qadir_scout"] = new(OpenHelms: "abc"),
        ["qadir_rider"] = new(OpenHelms: "abc"),
        ["qadir_runner"] = new(OpenHelms: "abc"),
        ["qadir_potter"] = new(OpenHelms: "abc"),
        ["qadir_fire"] = new(OpenHelms: "abc"),
        ["qadir_crew"] = new(OpenHelms: "abc"),
        ["qadir_cadet"] = new(OpenHelms: "abc"),
        ["qadir_provost"] = new(OpenHelms: "abc"),
        ["qadir_proofmaster"] = new(OpenHelms: "abc"),
        ["qadir_student"] = new(OpenHelms: "abc"),
        ["qadir_reader"] = new(OpenHelms: "abc"),
        ["qadir_astrologer"] = new(OpenHelms: "abc"),
        ["qadir_nomad"] = new(OpenHelms: "abc"),
        ["qadir_skirmisher"] = new(OpenHelms: "abc"),
        ["qadir_raider"] = new(OpenHelms: "abc"),
        // Brinemere: the paid companies show their faces, the house wardens do not; the halberd men sling their shields
        ["brine_recruit"] = new(OpenHelms: "abc"),
        ["brine_pike"] = new(OpenHelms: "abc"),
        ["brine_pikevet"] = new(OpenHelms: "abc"),
        ["brine_xbow"] = new(OpenHelms: "abc"),
        ["brine_xbowvet"] = new(OpenHelms: "abc"),
        ["brine_arbalest"] = new(OpenHelms: "abc"),
        ["brine_guard"] = new(OpenHelms: "abc"),
        ["brine_guardvet"] = new(OpenHelms: "abc"),
        ["brine_rider"] = new(OpenHelms: "abc"),
        ["brine_ridervet"] = new(OpenHelms: "abc"),
        ["brine_heir"] = new(OpenHelms: "abc"),
        ["brine_warden"] = new(OpenHelms: ""),
        ["brine_harbour"] = new(OpenHelms: ""),
        ["brine_sling"] = new(OpenHelms: "abc"),
        ["brine_punt"] = new(OpenHelms: "abc"),
        ["brine_reedwarden"] = new(OpenHelms: "abc"),
        // Tarn: open helms on the young and the hunters, closed on the Great Wardens, the Slayers and the priests
        ["crag_herdsman"] = new(OpenHelms: "abc"),
        ["crag_hireling"] = new(OpenHelms: "abc"),
        ["crag_halberdier"] = new(OpenHelms: "abc"),
        ["crag_oldcompany"] = new(OpenHelms: "abc", BackStandard: 1.15f),
        ["salt_watch"] = new(OpenHelms: "abc"),
        ["salt_wreck"] = new(OpenHelms: "abc"),
        ["salt_net"] = new(OpenHelms: "abc", Lance: 0.75f),
        ["salt_tide"] = new(OpenHelms: "abc", Lance: 0.45f, BackStandard: 1.1f),
        ["tarn_novice"] = new(OpenHelms: "abc"),
        ["tarn_pike"] = new(OpenHelms: "abc"),
        ["tarn_pikewarden"] = new(OpenHelms: "abc"),
        ["tarn_greatwarden"] = new(BackShield: true),
        ["tarn_lamp"] = new(OpenHelms: "abc"),
        ["tarn_lamplighter"] = new(OpenHelms: "abc"),
        ["tarn_bowbrother"] = new(OpenHelms: "abc"),
        ["tarn_harpooner"] = new(OpenHelms: "abc"),
        ["tarn_outrider"] = new(OpenHelms: "abc"),
        ["tarn_tracker"] = new(OpenHelms: "abc"),
        ["tarn_slayer3"] = new(OpenHelms: "abc"),
        ["tarn_slayer4"] = new(OpenHelms: ""),
        ["tarn_grandslayer"] = new(BackStandard: 1.15f),
        ["tarn_chaplain"] = new(OpenHelms: "abc"),
        ["tarn_gravespeaker"] = new(OpenHelms: ""),
        ["tarn_saint"] = new(OpenHelms: ""),
        ["tarn_gatewatch"] = new(OpenHelms: "abc"),
        ["tarn_passbill"] = new(OpenHelms: "abc"),
        ["tarn_halberd"] = new(OpenHelms: "abc"),
        ["tarn_passbow"] = new(OpenHelms: "abc"),
        ["tarn_arbalest"] = new(OpenHelms: "abc"),
        // the casters: every hat and hood shows the face
        ["order_pyre1"] = new(OpenHelms: ""),
        ["order_pyre2"] = new(OpenHelms: ""),
        ["order_pyre3"] = new(OpenHelms: ""),
        ["order_wolf1"] = new(OpenHelms: ""),
        ["order_wolf2"] = new(OpenHelms: ""),
        ["order_wolf3"] = new(OpenHelms: ""),
        ["order_wing1"] = new(OpenHelms: ""),
        ["order_wing2"] = new(OpenHelms: ""),
        ["order_wing3"] = new(OpenHelms: ""),
        ["order_pearl1"] = new(OpenHelms: ""),
        ["order_pearl2"] = new(OpenHelms: ""),
        ["order_pearl3"] = new(OpenHelms: "", BackStandard: 0.9f),
        ["mage_azure1"] = new(OpenHelms: "abc"),
        ["mage_azure2"] = new(OpenHelms: "abc"),
        ["mage_azure3"] = new(OpenHelms: "abc"),
        ["mage_azure4"] = new(OpenHelms: "abc"),
        ["mage_crimson1"] = new(OpenHelms: "abc"),
        ["mage_crimson2"] = new(OpenHelms: "abc"),
        ["mage_crimson3"] = new(OpenHelms: "abc"),
        ["mage_league1"] = new(OpenHelms: "abc"),
        ["mage_league2"] = new(OpenHelms: "abc"),
        ["mage_league3"] = new(OpenHelms: "abc"),
        ["mage_league4"] = new(OpenHelms: "abc"),
        ["mage_northern1"] = new(OpenHelms: "abc"),
        ["mage_northern2"] = new(OpenHelms: "abc"),
        ["mage_northern3"] = new(OpenHelms: "abc"),
        ["mage_northern4"] = new(OpenHelms: "abc"),
        ["mage_steppe1"] = new(OpenHelms: "abc"),
        ["mage_steppe2"] = new(OpenHelms: "abc"),
        ["mage_steppe3"] = new(OpenHelms: "abc"),
        ["mage_steppe4"] = new(OpenHelms: "abc"),
        ["mage_order1"] = new(OpenHelms: "abc"),
    };

    /// Colour of a kit's accent slot (13), for what is not the army's to recolour: the Oriflamme's red, the Marchers' ember, Vespra's crimson.
    public static Color? AccentOf(string kit) => kit switch
    {
        "brevon_oriflamme" => new Color(186, 38, 32),
        "brevon_beacon" or "brevon_ember" or "brevon_wildfire" => new Color(232, 116, 30),
        "eyrie_butcher" => new Color(170, 40, 34),
        _ when kit.StartsWith("mage_crimson", StringComparison.Ordinal) => new Color(176, 36, 44),
        // Vespra's crimson: the rosettes, the enamel, the pennons, the velvet
        _ when kit.StartsWith("vespra_", StringComparison.Ordinal) => new Color(176, 36, 44),
        _ => null,
    };

    /// The kits' pixel textures, where there are any: each a strip of square tiles, eight to a row, and the cell of the
    /// painted atlas (Shading.cs) each tile goes into. The Eyries' two go into the only cells left over, one at the end
    /// of Skar's row, so they come last.
    public static IEnumerable<(string Path, int[] Cells)> KitTextures()
    {
        var strips = new[] { ("brevon_tex.png", Enumerable.Range(112, 16).ToArray()), ("skar_tex.png", Enumerable.Range(104, 8).ToArray()), ("eyrie_tex.png", new[] { 103, 111 }) };
        foreach (var (file, cells) in strips)
            if (new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() }
                .Select(d => System.IO.Path.Combine(d, "Data", "meshes", file)).FirstOrDefault(File.Exists) is { } found)
                yield return (found, cells);
    }

    /// An Eyrie horse's own body, neck and head (its barding is "eyrie_" and its name); null for any other horse.
    public (Vert[] Body, Vert[] Neck, Vert[] Head)? OwnHorse(string barding)
    {
        string prefix;
        if (barding.StartsWith("eyrie_", StringComparison.Ordinal)) prefix = $"kit_eyriehorse_{barding[6..]}_";
        else if (barding.StartsWith("order_", StringComparison.Ordinal)) prefix = $"kit_orderhorse_{barding[6..]}_";
        else return null;
        return Parts.TryGetValue(prefix + "body", out var body) ? (body, Get(prefix + "neck"), Get(prefix + "head")) : null;
    }

    /// The kits a look takes its parts from: each modelled piece's own (`GearDef.Wears`), or its troop's one `Kit`.
    public static (string Body, string Helm, string Shield) KitsOf(Look look)
    {
        static string Of(string piece) => Gear.Find(piece)?.Wears ?? "";
        var (b, h, s) = (Of(look.BodyPiece), Of(look.HelmPiece), Of(look.ShieldPiece));
        return b.Length + h.Length + s.Length == 0 ? (look.Kit, look.Kit, look.Kit) : (b, h, s);
    }

    /// Dress the look in the first make of everything; other mixes are put together as they are asked for.
    void Wear(LookMeshes lm, Look look)
    {
        var (body, helm, shield) = KitsOf(look);
        string Packed(string kit) => Kits.ContainsKey(kit) && KitSlots.Any(slot => Parts.Keys.Any(k => k.StartsWith($"kit_{kit}_{slot}_a_", StringComparison.Ordinal))) ? kit : "";
        (body, helm, shield) = (Packed(body), Packed(helm), Packed(shield));
        if (body.Length + helm.Length + shield.Length == 0) return; // no such kit: the man keeps what he wears
        (lm.Kit, lm.HelmKit, lm.ShieldKit) = (body, helm, shield);
        if (body.Length > 0)
        {
            var traits = Kits[body];
            lm.TabardPanel = Array.Empty<Vert>();
            lm.HasPlume = false; lm.HasCape = false;
            // The mail pattern only takes to the mail slot, so plate and cloth keep their own surfaces.
            lm.ChestPat = lm.ShldPat = lm.SkirtPat = lm.LimbPat = lm.LegPat = PatMail;
            lm.BeltVarGroup = lm.ShldVarGroup = 0;
            lm.LanceBanner = traits.Lance;
            lm.LanceTop = traits.LanceTop;
            lm.BackStandard = traits.BackStandard;
            if (traits.BackShield) lm.BackShield = lm.HasShield = true;
        }
        PutOn(lm, 0);
        lm.Mixes = new LookMeshes?[KitMixes];
    }

    /// The same kit in another mix: the base-3 digits of `mix` pick each slot's make. A look with no kit is itself.
    public LookMeshes Mix(LookMeshes lm, int mix) => lm.Mixes is not { } made ? lm : made[mix] ??= PutOn(lm.Copy(), mix);

    LookMeshes PutOn(LookMeshes lm, int mix)
    {
        // Not every make has these.
        lm.Shoulders = lm.PauldronL = lm.PauldronR = lm.ShieldArms = Array.Empty<Vert>();
        foreach (var slot in KitSlots)
        {
            char make = "abc"[mix % 3];
            mix /= 3;
            string kit = slot == "helm" ? lm.HelmKit : slot == "shield" ? lm.ShieldKit : lm.Kit;
            string prefix = $"kit_{kit}_{slot}_{make}_";
            Vert[]? Part(string name) => Parts.GetValueOrDefault(prefix + name);
            lm.Helm = Part("helm") ?? lm.Helm;
            lm.Shoulders = Part("collar") ?? lm.Shoulders;
            lm.Chest = Part("chest") ?? lm.Chest;
            lm.Skirt = Part("skirt") ?? lm.Skirt;
            lm.Belt = Part("belt") ?? lm.Belt;
            lm.UArm = Part("uarm") ?? lm.UArm;
            lm.FArm = Part("farm") ?? lm.FArm;
            lm.PauldronL = Part("pad_l") ?? lm.PauldronL;
            lm.PauldronR = Part("pad_r") ?? lm.PauldronR;
            lm.Thigh = Part("thigh") ?? lm.Thigh;
            lm.Shin = Part("shin") ?? lm.Shin;
            if (lm.HasShield && Part("shield") is { } shield)
            {
                lm.Shield = shield;
                lm.ShieldKind = "shield_kit";
                lm.ShieldArms = Part("shieldarms") ?? lm.ShieldArms;
            }
            // In an open helm the man's own face shows in the hood or coif, his hair tucked in.
            if (slot == "helm" && kit.Length > 0)
            {
                lm.HoodOrCoif = Kits[kit].OpenHelms.Contains(make);
                lm.BareHead = Kits[kit].BareHeads.Contains(make);
                lm.FullEnclosedHelm = !lm.HoodOrCoif && !lm.BareHead;
            }
            // Arms go on a cloth breast, not on bare plate, mail or a smock.
            if (slot == "torso" && kit.Length > 0) lm.HasTabard = lm.Surcoat = Kits[kit].Breasts.Contains(make);
        }
        return lm;
    }

    /// A kit part's distance levels are its own coarser builds (`__far`, `__tiny`), never the automatic decimation.
    /// Only the closest men (detail 0.95 and up, `KitFullWithin`) get the whole model.
    void FarKitLevels()
    {
        foreach (var (name, near) in Parts)
            if (name.StartsWith("kit_", StringComparison.Ordinal) && Parts.TryGetValue(name + "__far", out var far))
            {
                var tiny = Parts.GetValueOrDefault(name + "__tiny") ?? far;
                lodLadders[near] = Enumerable.Range(0, LodLevels).Select(i => i < 2 ? tiny : far).ToArray();
            }
    }
}
