using Microsoft.Xna.Framework;

namespace Ironfield;

/// A kit: one troop's own set of parts, modelled together (Data/meshes/brevon.bin, made by
/// tools/gltf/blockbench/export_brevon_kits.js) and worn by naming it in the look (`"kit"` in Data/troops.json). Each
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
    public readonly record struct KitTraits(string OpenHelms = "", string Breasts = "", bool EdgeZ = false, float Lance = 0, bool BackShield = false);

    /// Brevon's troops (docs/pre-demo/TROOP_DESIGN.md).
    public static readonly IReadOnlyDictionary<string, KitTraits> Kits = new Dictionary<string, KitTraits>
    {
        ["brevon_levy"] = new(OpenHelms: "abc"),
        ["brevon_hedge"] = new(OpenHelms: "abc", Breasts: "b"),
        ["brevon_bulwark"] = new(OpenHelms: "b", Breasts: "abc"),
        ["brevon_shire"] = new(OpenHelms: "abc", Breasts: "bc", EdgeZ: true),
        ["brevon_stonewall"] = new(OpenHelms: "b", Breasts: "abc", EdgeZ: true),
        ["brevon_belfry"] = new(OpenHelms: "abc", Breasts: "b", BackShield: true),
        ["brevon_rampart"] = new(OpenHelms: "abc", Breasts: "abc", BackShield: true),
        ["brevon_spur"] = new(OpenHelms: "abc", Breasts: "ac", Lance: 0.65f),
        ["brevon_ironspur"] = new(OpenHelms: "abc", Breasts: "abc", Lance: 0.75f),
        ["brevon_warspur"] = new(OpenHelms: "ab", Breasts: "c", Lance: 0.85f),
        ["brevon_squire"] = new(OpenHelms: "a", Breasts: "ac", Lance: 0.7f),
        ["brevon_sunsteel"] = new(Breasts: "c", Lance: 0.9f),
        ["brevon_oriflamme"] = new(Breasts: "ac", Lance: 1f),
        // the Marchers
        ["brevon_beacon"] = new(OpenHelms: "abc", EdgeZ: true),
        ["brevon_ember"] = new(OpenHelms: "abc"),
        ["brevon_wildfire"] = new(OpenHelms: "abc"),
    };

    /// Colour of a kit's accent slot (13), for what is not the army's to recolour: the Oriflamme's red, the Marchers' ember.
    public static Color? AccentOf(string kit) => kit switch
    {
        "brevon_oriflamme" => new Color(186, 38, 32),
        "brevon_beacon" or "brevon_ember" or "brevon_wildfire" => new Color(232, 116, 30),
        _ => null,
    };

    /// The kits' pixel textures, which go in the last rows of the painted atlas (Shading.cs); null if not there.
    public static string? KitTexPath() => new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() }
        .Select(d => Path.Combine(d, "Data", "meshes", "brevon_tex.png")).FirstOrDefault(File.Exists);

    /// Dress the look in the kit's first make of everything; other mixes are put together as they are asked for.
    void Wear(LookMeshes lm, string kit)
    {
        if (!Parts.ContainsKey($"kit_{kit}_torso_a_chest") || !Kits.TryGetValue(kit, out var traits)) return; // no such kit: the man keeps what he wears
        lm.Kit = kit;
        lm.TabardPanel = Array.Empty<Vert>();
        lm.HasPlume = false; lm.HasCape = false;
        // The mail pattern only takes to the mail slot, so plate and cloth keep their own surfaces.
        lm.ChestPat = lm.ShldPat = lm.SkirtPat = lm.LimbPat = lm.LegPat = PatMail;
        lm.BeltVarGroup = lm.ShldVarGroup = 0;
        lm.WeaponEdgeZ = traits.EdgeZ;
        lm.LanceBanner = traits.Lance;
        if (traits.BackShield) lm.BackShield = lm.HasShield = true;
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
            string prefix = $"kit_{lm.Kit}_{slot}_{make}_";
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
            if (lm.Weapon.Length > 0) lm.Weapon = Part("weapon") ?? lm.Weapon;
            // In an open helm the man's own face shows in the hood or coif, his hair tucked in.
            if (slot == "helm") lm.FullEnclosedHelm = !(lm.HoodOrCoif = Kits[lm.Kit].OpenHelms.Contains(make));
            // Arms go on a cloth breast, not on bare plate, mail or a smock.
            if (slot == "torso") lm.HasTabard = lm.Surcoat = Kits[lm.Kit].Breasts.Contains(make);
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
