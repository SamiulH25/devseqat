using Microsoft.Xna.Framework;

namespace Ironfield;

/// Weapons put together from their parts (Data/meshes/weaponparts.bin, made by tools/gltf/blockbench/gen_weapon_parts.js;
/// recipes in Data/weapons.json; docs/archive/WEAPON_PARTS.md).
public sealed partial class MeshKit3D
{
    /// Models whose cutting side lies along +-Z; the rest cut along +-X.
    static bool EdgeZ(string key) => key is "weapon_scimitar" or "weapon_steppe_sabre" or "weapon_falchion" or "weapon_kriegsmesser" or "weapon_axe" or "weapon_boarding_axe" or "weapon_throwing_axe" or "weapon_tabarzin" or "weapon_warhammer" or "weapon_great_maul" or "weapon_daneaxe" or "weapon_halberd" or "weapon_glaive" or "weapon_atgeir" or "weapon_billhook" or "weapon_poleaxe" or "weapon_lucerne_hammer" or "weapon_hooked_lance";

    /// A "made_<weapon>" model for every recipe whose parts are all there.
    void ComposeWeapons(string packPath, List<Vert[]>? lodPending = null)
    {
        string path = Path.Combine(Path.GetDirectoryName(packPath)!, "weaponparts.bin");
        if (!File.Exists(path)) path = Path.Combine(AppContext.BaseDirectory, "Data", "meshes", "weaponparts.bin");
        if (!File.Exists(path)) return;
        ReadParts(path, buildLods: false);
        foreach (var w in Weapons.All)
        {
            var placed = Weapons.Place(w);
            if (placed.Count == 0 || placed.Any(p => !Parts.ContainsKey("wp_" + p.Part.Id))) continue;
            // Sword parts are drawn edge along X, and turned for a curved blade; axe and polearm heads already face right.
            bool turn = placed.Any(p => p.Part.Slot == "blade") && EdgeZ(MapWeapon(w.Art));
            var made = new List<Vert>();
            foreach (var (part, y, s, down) in placed)
                foreach (var v in Parts["wp_" + part.Id])
                {
                    float sy = down ? -s : s;
                    var pos = new Vector3(v.Pos.X, v.Pos.Y * sy + y, v.Pos.Z);
                    var n = Vector3.Normalize(new Vector3(v.Norm.X, v.Norm.Y / sy, v.Norm.Z));
                    if (turn) (pos, n) = (new(-pos.Z, pos.Y, pos.X), new(-n.Z, n.Y, n.X));
                    made.Add(new Vert(pos, n, v.U, v.V, v.R, v.G, v.B, v.MatId));
                }
            var verts = made.ToArray();
            Parts["made_" + w.Id] = verts;
            if (verts.Length >= 72)
            {
                if (lodPending != null) lodPending.Add(verts);
                else lodLadders[verts] = BuildLodLadder(verts);
            }
        }
    }
}
