# Ironfield 3D Model Remake Plan (Blockbench Pipeline)

## Goal
Replace Ironfield's procedurally generated Three.js unit/monster/mount meshes (`Data/meshes/units3d.bin`, **286 modular parts**, 61,792 ratchet max tris) with hand-sculpted low-poly **Blockbench** kits that follow [STYLE.md](../tools/gltf/STYLE.md) and [MODELING.md](../tools/gltf/MODELING.md): cleaner silhouettes, zero floating boxes, flush topology-integrated heraldry/trims, and **lower triangle counts** than the current pack.

---

## Phase 0 — Hero Reference Base (Complete, Reference Only)
The four proof-of-concept kits in `tools/gltf/blockbench/` serve as the **visual & technical reference bar** (not yet overwriting `Data/meshes/units3d.bin`):

| Reference Kit | File | Proves | Live Renders |
| :--- | :--- | :--- | :--- |
| **Hero Paladin** | [hero_paladin.bbmodel](../tools/gltf/blockbench/reference/hero_paladin.bbmodel) | Sculpted Armet close helm, split `plume`, Gothic pauldrons, royal-blue surcoat + flush back chevron, clean dynamic-emblem heater shield, fullered longsword | [paladins_v0.png](file:///tmp/hero_troops3/paladins_v0.png), [fight-view.png](file:///tmp/hero_battle2/fight-view.png) |
| **Armored Ogre** | [hero_ogre.bbmodel](../tools/gltf/blockbench/reference/hero_ogre.bbmodel) | Strongman monster anatomy, battered iron skullcap, asymmetric pauldron, gut-plate, war-kilt, iron-banded club | [ogre_v0.png](file:///tmp/ogre_troops3/ogre_v0.png), [ogre_v1.png](file:///tmp/ogre_troops3/ogre_v1.png) |
| **Quadruped Troll** | [hero_troll.bbmodel](../tools/gltf/blockbench/reference/hero_troll.bbmodel) | Knuckle-walking quadruped rig (no weapons). Rig reference only: its bull horns and spiky hump copy another game's creature and are not to be used; the production troll is our own bog troll (slate back, drooping nose, tusks, torn ears) | [troll_v0.png](file:///tmp/qtroll_troops/troll_v0.png), [gallery-beasts-side.png](file:///tmp/qtroll_battle/gallery-beasts-side.png) |
| **Tier-1 Levy** | [hero_levy.bbmodel](../tools/gltf/blockbench/reference/hero_levy.bbmodel) | Ultra-light mass-infantry budgets, open-face hood cutout for modular human heads, laced V-collar tunic, leaf-blade spear, round shield | [commons_bowmen_v0.png](file:///tmp/levy_troops/commons_bowmen_v0.png), [manor_foot_v0.png](file:///tmp/levy_troops/manor_foot_v0.png) |

### Reference Rules Established
- **Scale & Axes:** 16 Blockbench units = 1.0 metre; `+Y` up, `+Z` forward.
- **Palette Slots:** Textures named `m0_...` through `m13_...` map directly to Ironfield's runtime material table (`UnitMatTable.Fill` / `FillBeast`).
- **Zero Floating Geometry:** Chevrons, trims, straps, buckles, and eye slits are cut cleanly into mesh topology (diagonal/V edge loops where needed, never flat boxes pasted over curves).
- **Dynamic Emblem Hygiene:** Front faces of shields and surcoats stay clean so `Puppet3D.cs` can stamp each faction's dynamic emblem without double-layering.

---

## Phase 1 — Productionize the Blockbench → IMSH Pipeline
Before bulk-authoring 286 parts, remove manual glue from [bbmodel_to_imsh.mjs](../tools/gltf/bbmodel_to_imsh.mjs):
1. **Convention-driven part export:** Read the target IMSH part name directly from each Blockbench root group name (e.g. `helm_greathelm`, `horse_body`, `spider_abdomen`), and read its pivot offset/rotation directly from the group's Blockbench `origin`/`rotation` so every `.bbmodel` is self-describing (no hardcoded `PART_MAP` entries).
2. **Manifest & audit integration:** Automatically run `mesh_audit.mjs` on compiled packs to enforce pivot envelopes (`headJoint`, `bodySpace`, `shieldFace`, `grip`, `unitBone`) and triangle ratchets.
3. **One-command build & preview:** Add `npm run build-bb` in `tools/gltf/package.json` to merge `tools/gltf/blockbench/production/**/*.bbmodel` onto the base pack into `/tmp/bb-preview.bin` (or install into `Data/meshes/units3d.bin` when promoted).
4. **Reference folder:** Move the 4 initial kits into `tools/gltf/blockbench/reference/` so production kits stay cleanly separated from reference prototypes.

---

## Phased Model Replacement (Ordered by Visual ROI)

| Phase | Module / Scope | Parts | Current Max Tris | Target Focus |
| :--- | :--- | :---: | :---: | :--- |
| **Phase 2** | **Mounts** | 18 | 7,760 | **Highest screen-time ROI.** Player Warhorse (`horse_body`, `horse_neck`, `horse_head`, legs, tail) + barded/half/scale/fur variants. Smooth rump/haunch topology so 3–4 band cel shading wraps cleanly in over-the-shoulder view. |
| **Phase 3** | **Monsters & Beasts** | 43 | 17,608 | Finalize **Ogre** (diagonal-edge-loop chest harness, no quad stair-step) & **Quadruped Troll** (dedicated clawed gorilla forearms), then remake **Spiders** (abdomen/head/segmented legs), **Bear**, **Wolf/Warg**, **Boar**, **Giants**, **Harpy**, **Griffon**, **Basilisk**, **Sand Wurm**, **Werewolf**. |
| **Phase 4** | **Helms & Headwear** | 67 | 11,846 | Core silhouettes that define unit tiers at 60 m: Armets, Greathelms (winged/horned/sun/visor), Sallets, Bascinets, Kettle helms, Spangenhelms, Caps, Hoods, Turbans/Steppe helms, and Plumes. *(Keep modular portrait-aligned human face parts unless refining hair/beards.)* |
| **Phase 5** | **Shields & Weapons** | 53 | 9,682 | Curved Heater, Kite, Pavise, Tower, Round, Kalkan shields + fullered Swords, Greatswords, Lances, Spears, Pikes, Halberds, Axes, Maces, Warhammers, Bows, Crossbows. |
| **Phase 6** | **Armor Bodies & Props** | 74 + 15 | 13,656 | Core & faction-specific Chests (Surcoats, Plate, Brigandine, Mail, Lamellar, Scale, Gambesons, Tunics), Pauldrons/Shoulders, Skirts/Faulds, Belts/Baldrics, Capes, Quivers, Banners. |
| **Phase 7** | **Articulated Limbs & Perf Pass** | 16 | 1,240 | Plate/mail/cloth/leather arms & legs with clean cuffs, couters, poleyns, and sabatons. Final `--bench-3d 1500` performance verification + full Hydrogen visual audit across battle, beast, and troop turnaround sheets. |

---

## Quality Gate for Every Phase
No phase is promoted into `Data/meshes/units3d.bin` until it passes all four checks:
1. **3-angle Blockbench inspection** (`front3q`, `side`, `rear3q`) — clean silhouette, outward normals, zero floating boxes.
2. **Live Ironfield render** via `IRONFIELD_MESH_PACK` (`IRONFIELD_TROOP_VIEWS` 6-angle turnarounds + `fight-view.png` / `gallery-beasts.png`).
3. **Budget & Audit pass** — `mesh_audit.mjs` clean and triangle count ≤ current manifest ratchet (`--bench-3d 1500` regression-free).
4. **Hydrogen visual audit** (or direct user sign-off) comparing before vs. after in-game shots before merging into `Data/meshes/units3d.bin`.

---

## Status (2026-11-30)
- **Authoring:** `tools/gltf/bb_kit.mjs` builds `.bbmodel` files from lofted rings and plates. `bb_barding.mjs` and `bb_brutes.mjs` write the kits in `blockbench/production/`; change the script, not the `.bbmodel`, or the next run overwrites the edit. Pivots come from the `.manifest.json` beside each model (this replaced Phase 1's plan to read them from groups). `build-bb` and the automatic audit are not built.
- **Mounts (Phase 2):** warhorse, camel and the first barding are in `units3d.bin`. The barding was then rebuilt (caparison, half, lamellar and pelt each with its own shape; the first version had lost the skirts and the steel), and **promoted 2026-11-30** (the pack before it: `tools/gltf/blockbench/units3d.before-phase3.bin.bak`). The earlier source is `mount_warhorse_barded.v1.bbmodel.bak`. Still over the ratchet: `horse_leg_up`, `horse_leg_hind_up`, `horse_tail` and all three camel parts; `horse_neck` and `horse_leg_hind_up` also break the unitBone envelope.
- **Beasts (Phase 3):** ogre, bog troll and the shared brute limbs were **promoted 2026-11-30**. New parts `ogre_forearm`, `troll_body`, `troll_head`, `troll_forearm` (giants keep `brute_body`/`brute_head`); `Mesh3D.cs` falls back to the brute parts when a pack lacks them, so the shipped pack still draws. The troll's slates are slot 10, recoloured in `DrawBrute3D`.
- **Beasts, second batch (2026-11-30):** spider, boar, werewolf (new part `werewolf_head`; falls back to the wolf's), basilisk and sand wurm are modelled in Blockbench through its MCP and **promoted 2026-11-30** with `units3d_tex.png`. Their `.bbmodel` in `blockbench/production/` is the source: edit it in Blockbench and export over it; no script writes it. The barding, ogre and troll are script-built (`bb_barding.mjs`, `bb_brutes.mjs`), not sculpted through the MCP. The sand wurm's head is drawn 0.30 m ahead of its last segment so the neck does not fill the mouth. Gotchas: manifests list meshes, not groups (the converter cannot read Blockbench 5 group names); the MCP's `flip_in_place` reports success but does nothing, so mirrored meshes are placed explicitly with reversed winding; concave quads tear, use triangles.
- **Painted textures (2026-11-30):** the five second-batch monsters carry UVs and painted 64x64 textures, and more modelled detail. Rules: a texture bigger than 16x16 is painted and must be 64x64, named `m<slot>_<what>_<base hex>` (`m11_torso_8a6440`). `bbmodel_to_imsh.mjs` writes texel / base colour into an 8x16-cell atlas beside the pack (`<pack>_tex.png`, 128 cells in all; a negative `aux` means cell 64 and on, and `Shading.FullAtlas` pads the older 64-cell atlases), so the game multiplies it over the palette slot and tinted variants keep their colours; a 16x16 texture stays a flat slot. The face's cell and UV (0 to 2 tiles) travel in the pack vertex's spare `aux` float (0 = unpainted: the v1 format and every other part are unchanged). `Mesh3D.PaintedUv` turns it into U >= 100, LOD slices keep it, and `unit3d.glsl` samples `PaintedTex` (full strength to 45 m, gone by 110 m). **The atlas and the pack belong together: pack with `--dir` (the whole folder) and promote both `units3d.bin` and `units3d_tex.png`**; a pack without its atlas draws unpainted. Geometry was placed with the MCP's mesh tools; UVs and pixels were laid through the MCP's `risky_eval`, because `auto_uv_mesh` overlaps its islands.
- **Phase 4 helms (built through the Blockbench MCP, promoted 2026-11-30):** all helms and the `plume` come from one file, `tools/gltf/blockbench/production/helms_kit.bbmodel`: shared pieces (bowls, shells, visors, crests, wraps) about the head joint, each on its own bench spot, put together per helm in `helms_kit.manifest.json` with `"mode": "own"` (a mesh's local coordinates; an entry may be `{mesh, slot, at, scale}`). It takes 12 atlas cells. See them with `IRONFIELD_TROOP_HEAD=1` beside `IRONFIELD_TROOPS`.
- **Phase 5 shields and weapons (built through the Blockbench MCP, promoted 2026-11-30; the pack before it: `tools/gltf/blockbench/units3d.before-phase5.bin.bak` and its `units3d_tex`):** all 53 parts come from `blockbench/production/arms_kit.bbmodel` and its `"mode": "own"` manifest, the same way. The converter now gives textures with the same pixels and base one shared atlas cell, so a kit copies the others' textures instead of painting them again (62 cells used), and a manifest `scale` with a negative axis mirrors a piece and keeps its faces outward. The scimitar, falchion and glaive now curve and cut along +Z, as `WeaponEdgeZ` expects; the old ones lay along X.
- **Phase 6 armour, batch 1 (built through the Blockbench MCP, promoted 2026-11-30; the pack before it is `units3d.before-phase6.bin.bak`, kept locally):** ten common chests (`chest_tunic`, `leather`, `brigandine`, `mail`, `surcoat`, `breastplate`, `plate`, `plate_fluted`, `plate_dark`, `plate_gilded`) from `production/armour_kit.bbmodel`, in body coordinates. Their manifest entries reuse one torso, a breast/back/plackart set and collars; each takes no more triangles than the part it replaces (the manifest ratchet is older and lower than the shipped pack, so the audit still reports them).
- **Phase 6 armour, batches 2 to 4 (same kit, promoted 2026-11-30):** 19 shoulders, 9 belts, 11 skirts, the other 25 chests, the cape and the quiver: every part in `armour_kit.bbmodel`. The Hollow Crown's plate is blackened steel broken open over a dark hollow with a brass cracked crown on the gap. Left as they were: the emblems (flat charges), `banner_pole` (loaded, never drawn: `Puppet3D.Banner` builds its own), `web_snare` and the two LOD figures. Triangles over the kit's armour 12.4k -> 10.6k; five parts are 1 to 8 triangles over the one they replace (jarl_scale, crag_plaid, belt_gilded, belt_plate, skirt_mail). Next: Phase 7 (arms and legs, performance, review).
- **Weapon edges (2026-11-30):** men held weapons flat at rest and in guard, the keyframed overhead turned straight swords a quarter turn, and a lance's pennon stood across its course. Edges now come from `Puppet.EdgeOf`; `great_maul` joined `WeaponEdgeZ`.
- **Boars were drawn as bears:** the skinned bear was chosen by `Look.Face == "bear"`, which boars share. It is now chosen by `Breed == "bear"` (`BattleScreen.Draw.cs`, `TroopSheet.cs`). Their roar cue in `BattleCombat.cs` still goes by face.
- **Wolf and bear:** the living ones draw from `wolf_skinned.skin` / `bear_skinned.skin`; their kit parts show only when dead, fled or ridden, so remaking those is low value. Harpy, griffon, wyvern and the giants' body and head are not started.
- **The audit** fails on the committed pack too (ratchets from before the 2026-11 armour work), so judge a phase by its own parts. `--bench-3d 1500` fields no beasts and one rider: it does not measure Phases 2 and 3.
