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
    /// How many different dressings a look's men are dealt from. Each slot takes its own make from it, so every make of
    /// every slot is worn by somebody however many there are (one letter or digit each, so up to 62 a slot).
    public const int KitMixes = 1024;

    /// What a kit does that its meshes cannot say; makes are named a, b, c and on; "*" is every make. OpenHelms: the man's own face shows in them.
    /// Breasts: cloth torsos the company's arms are painted on. EdgeZ: a blade, its edge on +Z. Lance: how big the
    /// company's banner flies on it (0: none). BackShield: a shield slung on his back for looks, which he never fights with.
    /// BareHeads: "helms" that are only a band or a mask strap, so his whole head of hair shows.
    /// BackStandard: the company's banner flies from a pole on his back (how big; 0: none).
    public readonly record struct KitTraits(string OpenHelms = "", string Breasts = "", float Lance = 0, bool BackShield = false, string BareHeads = "", float LanceTop = 2.38f, float BackStandard = 0)
    {
        static bool Has(string set, char make) => set == "*" || (set?.Contains(make) ?? false);
        public bool Open(char make) => Has(OpenHelms, make);
        public bool Bare(char make) => Has(BareHeads, make);
        public bool Breast(char make) => Has(Breasts, make);
    }

    readonly Dictionary<string, char[]> makes = new();

    /// The makes a slot comes in: whatever the pack holds under `prefix` ("kit_{kit}_{slot}_"), `a` first.
    public char[] Makes(string prefix)
    {
        lock (makes)
            return makes.TryGetValue(prefix, out var had) ? had : makes[prefix] = Parts.Keys
                .Where(k => k.Length > prefix.Length + 1 && k.StartsWith(prefix, StringComparison.Ordinal) && k[prefix.Length + 1] == '_')
                .Select(k => k[prefix.Length]).Distinct().OrderBy(c => char.IsLower(c) ? 0 : char.IsUpper(c) ? 1 : 2).ThenBy(c => c).ToArray();
    }

    /// Forget the counted makes (a test that adds parts to the pack).
    public void CountMakesAgain() { lock (makes) makes.Clear(); }

    string SlotPrefix(LookMeshes lm, string slot) => $"kit_{(slot == "helm" ? lm.HelmKit : slot == "shield" ? lm.ShieldKit : lm.Kit)}_{slot}_";

    /// Which make of a slot a mix wears ('\0' when the kit has none). Mix 0 is the first of everything.
    public char MakeOf(LookMeshes lm, string slot, int mix)
    {
        var all = Makes(SlotPrefix(lm, slot));
        return all.Length == 0 ? '\0' : all[mix == 0 ? 0 : (uint)Rng.Mix(mix, Array.IndexOf(KitSlots, slot)) % all.Length];
    }

    /// Brevon's, Skar's, the Eyries', Vespra's and Qadir's troops (docs/pre-demo/TROOP_DESIGN.md).
    public static readonly IReadOnlyDictionary<string, KitTraits> Kits = new Dictionary<string, KitTraits>
    {
        ["brevon_levy"] = new(OpenHelms: "*"),
        ["brevon_hedge"] = new(OpenHelms: "*", Breasts: "b"),
        ["brevon_bulwark"] = new(OpenHelms: "b", Breasts: "*"),
        ["brevon_shire"] = new(OpenHelms: "*", Breasts: "bc"),
        ["brevon_stonewall"] = new(OpenHelms: "b", Breasts: "*"),
        ["brevon_belfry"] = new(OpenHelms: "*", Breasts: "b", BackShield: true),
        ["brevon_rampart"] = new(OpenHelms: "*", Breasts: "*", BackShield: true),
        ["brevon_spur"] = new(OpenHelms: "*", Breasts: "ac", Lance: 0.65f),
        ["brevon_ironspur"] = new(OpenHelms: "*", Breasts: "*", Lance: 0.75f),
        ["brevon_warspur"] = new(OpenHelms: "ab", Breasts: "c", Lance: 0.85f),
        ["brevon_squire"] = new(OpenHelms: "a", Breasts: "ac", Lance: 0.7f),
        ["brevon_sunsteel"] = new(Breasts: "c", Lance: 0.9f),
        ["brevon_oriflamme"] = new(Breasts: "ac", Lance: 1f),
        // the Marchers
        ["brevon_beacon"] = new(OpenHelms: "*"),
        ["brevon_ember"] = new(OpenHelms: "*"),
        ["brevon_wildfire"] = new(OpenHelms: "*"),
        // Skar: their axes lead with the edge
        ["skar_kinsman"] = new(OpenHelms: "bc", BareHeads: "a"),
        ["skar_treefeller"] = new(OpenHelms: "ac", BareHeads: "b"),
        ["skar_gatesplitter"] = new(OpenHelms: "*"),
        ["skar_reaver"] = new(OpenHelms: "*"),
        ["skar_sleet"] = new(OpenHelms: "*"),
        ["skar_hailbreaker"] = new(OpenHelms: "*"),
        ["skar_hamstringer"] = new(OpenHelms: "bc", BareHeads: "a"),
        ["skar_horsereaper"] = new(OpenHelms: "*"),
        ["skar_tusksworn"] = new(OpenHelms: "*"),
        ["skar_ironbristle"] = new(OpenHelms: "b"),
        ["skar_winterbear"] = new(OpenHelms: "ac"),
        // the Holtmen: masked, but for the half mask
        ["skar_snare"] = new(OpenHelms: "c"),
        ["skar_deadfall"] = new(OpenHelms: "c"),
        ["skar_widowmaker"] = new(OpenHelms: "c"),
        // the Eyries: faces show in all but the Butcherbirds' masks and two of the Stormwings' helms
        ["eyrie_eyas"] = new(OpenHelms: "*"),
        ["eyrie_kestrel"] = new(OpenHelms: "*"),
        ["eyrie_goshawk"] = new(OpenHelms: "*"),
        ["eyrie_peregrine"] = new(OpenHelms: "*"),
        ["eyrie_talon"] = new(OpenHelms: "*", Lance: 0.65f, LanceTop: 1.82f),
        ["eyrie_lancer"] = new(OpenHelms: "*", Lance: 0.75f, LanceTop: 1.82f),
        ["eyrie_shrike"] = new(OpenHelms: "*"),
        ["eyrie_butcher"] = new(OpenHelms: ""),
        ["eyrie_heir"] = new(OpenHelms: "*"),
        ["eyrie_gyrfalcon"] = new(OpenHelms: "*"),
        ["eyrie_stormwing"] = new(OpenHelms: "b"),
        // Vespra: caps, kettle hats and burgonets show a face; the Hollow's greathelms and crowned helms (and the Cadets' circlets, which
        // leave the whole head bare) do not. Blades lead with the edge; bills and partisans are thrust.
        ["vespra_militia"] = new(OpenHelms: "*"),
        ["vespra_ward"] = new(OpenHelms: "*"),
        ["vespra_greatsword"] = new(OpenHelms: "*", Breasts: "ac"),
        ["vespra_roseblade"] = new(OpenHelms: "*", Breasts: "ac"),
        ["vespra_billman"] = new(OpenHelms: "*", Breasts: "b"),
        ["vespra_partisan"] = new(OpenHelms: "*"),
        ["vespra_bowman"] = new(OpenHelms: "*"),
        ["vespra_longbow"] = new(OpenHelms: "*", Breasts: "b"),
        ["vespra_hobilar"] = new(OpenHelms: "*", Breasts: "b"),
        ["vespra_lancer"] = new(OpenHelms: "*", Breasts: "ab", Lance: 0.7f),
        ["vespra_cadet"] = new(BareHeads: "*", Breasts: "a"),
        ["vespra_squire"] = new(OpenHelms: "c"),
        ["vespra_knight"] = new(OpenHelms: ""),
        // Qadir: the face under the visor or veil is the soldier's own.
        ["qadir_levy"] = new(OpenHelms: "*"),
        ["qadir_gatefoot"] = new(OpenHelms: "*"),
        ["qadir_warden"] = new(OpenHelms: "*"),
        ["qadir_slinger"] = new(OpenHelms: "*"),
        ["qadir_archer"] = new(OpenHelms: "*"),
        ["qadir_scout"] = new(OpenHelms: "*"),
        ["qadir_rider"] = new(OpenHelms: "*"),
        ["qadir_runner"] = new(OpenHelms: "*"),
        ["qadir_potter"] = new(OpenHelms: "*"),
        ["qadir_fire"] = new(OpenHelms: "*"),
        ["qadir_crew"] = new(OpenHelms: "*"),
        ["qadir_cadet"] = new(OpenHelms: "*"),
        ["qadir_provost"] = new(OpenHelms: "*"),
        ["qadir_proofmaster"] = new(OpenHelms: "*"),
        ["qadir_student"] = new(OpenHelms: "*"),
        ["qadir_reader"] = new(OpenHelms: "*"),
        ["qadir_astrologer"] = new(OpenHelms: "*"),
        ["qadir_nomad"] = new(OpenHelms: "*"),
        ["qadir_skirmisher"] = new(OpenHelms: "*"),
        ["qadir_raider"] = new(OpenHelms: "*"),
        // Brinemere: the paid companies show their faces, the house wardens do not; the halberd men sling their shields
        ["brine_recruit"] = new(OpenHelms: "*"),
        ["brine_pike"] = new(OpenHelms: "*"),
        ["brine_pikevet"] = new(OpenHelms: "*"),
        ["brine_xbow"] = new(OpenHelms: "*"),
        ["brine_xbowvet"] = new(OpenHelms: "*"),
        ["brine_arbalest"] = new(OpenHelms: "*"),
        ["brine_guard"] = new(OpenHelms: "*"),
        ["brine_guardvet"] = new(OpenHelms: "*"),
        ["brine_rider"] = new(OpenHelms: "*"),
        ["brine_ridervet"] = new(OpenHelms: "*"),
        ["brine_heir"] = new(OpenHelms: "*"),
        ["brine_warden"] = new(OpenHelms: ""),
        ["brine_harbour"] = new(OpenHelms: ""),
        ["brine_sling"] = new(OpenHelms: "*"),
        ["brine_punt"] = new(OpenHelms: "*"),
        ["brine_reedwarden"] = new(OpenHelms: "*"),
        // Tarn: open helms on the young and the hunters, closed on the Great Wardens, the Slayers and the priests
        ["crag_herdsman"] = new(OpenHelms: "*"),
        ["crag_hireling"] = new(OpenHelms: "*"),
        ["crag_halberdier"] = new(OpenHelms: "*"),
        ["crag_oldcompany"] = new(OpenHelms: "*", BackStandard: 1.15f),
        ["salt_watch"] = new(OpenHelms: "*"),
        ["salt_wreck"] = new(OpenHelms: "*"),
        ["salt_net"] = new(OpenHelms: "*", Lance: 0.75f),
        ["salt_tide"] = new(OpenHelms: "*", Lance: 0.45f, BackStandard: 1.1f),
        // the outlaws: scavengers' rags, then loot, then spoils (the first helms of each are bare heads)
        ["bandit_rags"] = new(OpenHelms: "cdefg", BareHeads: "ab"),
        ["bandit_loot"] = new(OpenHelms: "bcdefg", BareHeads: "a"),
        ["bandit_spoils"] = new(OpenHelms: "abc", Lance: 0.45f),
        ["tarn_novice"] = new(OpenHelms: "*"),
        ["tarn_pike"] = new(OpenHelms: "*"),
        ["tarn_pikewarden"] = new(OpenHelms: "*"),
        ["tarn_greatwarden"] = new(BackShield: true),
        ["tarn_lamp"] = new(OpenHelms: "*"),
        ["tarn_lamplighter"] = new(OpenHelms: "*"),
        ["tarn_bowbrother"] = new(OpenHelms: "*"),
        ["tarn_harpooner"] = new(OpenHelms: "*"),
        ["tarn_outrider"] = new(OpenHelms: "*"),
        ["tarn_tracker"] = new(OpenHelms: "*"),
        ["tarn_slayer3"] = new(OpenHelms: "*"),
        ["tarn_slayer4"] = new(OpenHelms: ""),
        ["tarn_grandslayer"] = new(BackStandard: 1.15f),
        ["tarn_chaplain"] = new(OpenHelms: "*"),
        ["tarn_gravespeaker"] = new(OpenHelms: ""),
        ["tarn_saint"] = new(OpenHelms: ""),
        ["tarn_gatewatch"] = new(OpenHelms: "*"),
        ["tarn_passbill"] = new(OpenHelms: "*"),
        ["tarn_halberd"] = new(OpenHelms: "*"),
        ["tarn_passbow"] = new(OpenHelms: "*"),
        ["tarn_arbalest"] = new(OpenHelms: "*"),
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
        ["mage_azure1"] = new(OpenHelms: "*"),
        ["mage_azure2"] = new(OpenHelms: "*"),
        ["mage_azure3"] = new(OpenHelms: "*"),
        ["mage_azure4"] = new(OpenHelms: "*"),
        ["mage_crimson1"] = new(OpenHelms: "*"),
        ["mage_crimson2"] = new(OpenHelms: "*"),
        ["mage_crimson3"] = new(OpenHelms: "*"),
        ["mage_league1"] = new(OpenHelms: "*"),
        ["mage_league2"] = new(OpenHelms: "*"),
        ["mage_league3"] = new(OpenHelms: "*"),
        ["mage_league4"] = new(OpenHelms: "*"),
        ["mage_northern1"] = new(OpenHelms: "*"),
        ["mage_northern2"] = new(OpenHelms: "*"),
        ["mage_northern3"] = new(OpenHelms: "*"),
        ["mage_northern4"] = new(OpenHelms: "*"),
        ["mage_steppe1"] = new(OpenHelms: "*"),
        ["mage_steppe2"] = new(OpenHelms: "*"),
        ["mage_steppe3"] = new(OpenHelms: "*"),
        ["mage_steppe4"] = new(OpenHelms: "*"),
        ["mage_order1"] = new(OpenHelms: "*"),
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
        string Packed(string kit) => Kits.ContainsKey(kit) && KitSlots.Any(slot => Makes($"kit_{kit}_{slot}_").Length > 0) ? kit : "";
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
            lm.LanceBanner = look.Weapon.Contains("lance") ? traits.Lance : 0; // one kit may dress riders and foot alike
            lm.LanceTop = traits.LanceTop;
            lm.BackStandard = traits.BackStandard;
            if (traits.BackShield) lm.BackShield = lm.HasShield = true;
        }
        PutOn(lm, 0);
        lm.Mixes = new LookMeshes?[KitMixes];
    }

    /// The same kit in another mix, each slot's make drawn from all there are of it. A look with no kit is itself.
    public LookMeshes Mix(LookMeshes lm, int mix) => lm.Mixes is not { } made ? lm : made[mix] ??= PutOn(lm.Copy(), mix);

    LookMeshes PutOn(LookMeshes lm, int mix)
    {
        // Not every make has these.
        lm.Shoulders = lm.PauldronL = lm.PauldronR = lm.ShieldArms = Array.Empty<Vert>();
        foreach (var slot in KitSlots)
        {
            char make = MakeOf(lm, slot, mix);
            if (make == '\0') continue;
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
                lm.HoodOrCoif = Kits[kit].Open(make);
                lm.BareHead = Kits[kit].Bare(make);
                lm.FullEnclosedHelm = !lm.HoodOrCoif && !lm.BareHead;
            }
            // Arms go on a cloth breast, not on bare plate, mail or a smock.
            if (slot == "torso" && kit.Length > 0) lm.HasTabard = lm.Surcoat = Kits[kit].Breast(make);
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
