# Unit models: how we got here and the rules to keep

Written 2026-12-11, after Brevon's whole tree was modelled and put in the game. Read this before modelling another
faction. Tree shapes and names: [`TROOP_DESIGN.md`](TROOP_DESIGN.md).

## How we got here

1. **The trees came first.** The old trees were placeholders. The owner set the rules (tier V peak, who reaches IV),
   then Brevon's identity (heavy cavalry; the front line holds, the horse rides them down), then names with style as
   well as function, then a look. Models came only after that.
2. **Blender hero models, rejected.** Several rounds, each teaching a rule:
   - "i dont want chunky i basically want the current models but remastered": keep the game's proportions.
   - A pass that was mostly textures: "we need to do modelling work". The shapes themselves must change.
   - Models that ignored the agreed Brevon look: follow the design rules.
   - In game, "the triangle decimation completely fucked up the model": never auto-decimate.
3. **Blockbench, scripted.** "lets try block bench instead". Each model is a JavaScript generator run through
   Blockbench's MCP server, so a change is an edit and a rerun, and every detail level is built from the same code.
4. **The Oriflamme Knight and the Stonewall Blade** were the two test pieces: three makes of every part. Once those
   were approved in game, the rest of the tree followed the same pattern.
5. **In-game feedback** fixed the rest: the head under the helm is the game's own face, and the lance flies the
   company's own waving banner, not a flag modelled into the weapon.
6. **The Marchers** (the subculture line) were built last, showing the pattern carries to a different-looking people.

## Core principles

**Design**
1. One signature shape per faction. Brevon's is the **bell**: flared helmets, bell-mouthed boots, pauldrons and shields.
2. A fixed palette with a meaning. Brevon: deep blue and white, gold only on nobles.
3. Rank reads at a glance: **cloth, then mail, then plate, then gold**.
4. Each line has its own silhouette (wall shields, wide-brimmed crossbowmen, pennoned sergeants).
5. A subculture shares the bell and the blue accent but wears its own material. Marchers: soot-black caps, russet
   hooded cloaks with one blue stripe, leather, a lantern or horn.
6. A faction must not be mistakable for another.
6a. Contrast reads, darkness does not: no black helm on a dark body on a dark horse. A dark detail (a mask, a band)
    sits on something pale.

**Modelling**
7. Real geometry. Layered plates, rims, straps, folds: a flat surface with a painted detail does not count.
8. The game's proportions, not chunkier ones.
9. Three makes (a, b, c) of every slot (helm, torso, arms, legs, shield; **never the weapon**, see Gotchas), mixed per man, so a company of 60
   is not 60 clones. Captains, leaders and heroes wear set A.
10. Three detail levels, **each built by hand** from the same generator (`sink.level` 1 and 2). About 1,200-3,000 /
    850-1,900 / 580-1,100 triangles. The full one draws within 9 m.

**What belongs to the game, not the model**
11. Colours: faces name slots the game fills from the army's banner. Only linen, russet, soot and one accent per kit
    are fixed.
12. Arms: the game paints the company's heraldry on shields and cloth breasts.
13. Banners: lances fly the company's waving banner, larger with rank.
14. Faces: open helms show the man's own face.
15. Looks never change the fight. A kit is drawing only; armour and weapon stats come from the look's other names.
16. Power effects (Valour fire) are drawn by the game, not modelled.

**Working method**
17. Render it, look at it, then see it **in the game**. Several faults only showed there.
18. Show the owner renders and let them judge before building the next batch.

## The pipeline

All in `tools/gltf/blockbench/`.

| File | What it is |
|---|---|
| `bb_brevon_lib.js` | primitives and the pixel textures |
| `bb_brevon_cloth.js` | hats, smocks, gambesons, hose |
| `gen_brevon_*.js` | one generator per family of kits; `march` is the subculture |
| `preview_brevon.js` | renders kits to `.shots/brevon_blockbench/<kit>/` and `tree.png`; writes `production/*.bbmodel` |
| `export_brevon_kits.js` | writes `Data/meshes/brevon.bin` and `brevon_tex.png`; also cuts the other peoples' kits (below) |
| `gen_brinemere_helms.js`, `_figures.js`, `_tree.js` | Brinemere's studies (helms, the three showcase men, every line) |
| `gen_brinemere_kit.js`, `export_brinemere_kits.js` | cuts the studies into kits: `Data/meshes/brine.bin`, no texture file |
| `gen_cragfolk.js`, `gen_saltmen.js` | the Cragfolk's and Saltmen's studies |
| `gen_folk_kit.js`, `export_folk_kits.js` | cuts them into kits: `Data/meshes/crag.bin`, `salt.bin` (with the ponies' tack) |
| `gen_tarn_demo.js`, `gen_tarn_common.js` | Tarn's studies (the two tier V men; every other line) |
| `gen_tarn_kit.js`, `export_tarn_kits.js` | cuts the studies into kits: `Data/meshes/tarn.bin`, no texture file |
| `gen_vespra_base.js`, `gen_vespra*.js` | Vespra: the shared pieces (petals, caps, plate, poses), then the sword, pole and bow, horse and flame kits |
| `preview_vespra.js`, `export_vespra_kits.js` | its preview and its export (`Data/meshes/vespra.bin`, no texture file: `own: []`) |

To add a kit: write it in a generator, list it in `preview_brevon.js` and `export_brevon_kits.js`, run both through
Blockbench (headers give the line), add its traits to `MeshKit3D.Kits` (`Mesh3D.Kits.cs`), and name it in a troop's
`look.kit`. The `TroopKits` self-test fails for a kit nobody wears.

For another faction: copy the pattern with its own signature shape and palette. The exporter writes one mesh file and
the 16 texture cells in the game's atlas are all used, so a second faction needs either to reuse textures (as `soot`
borrows `steeldk`) or more atlas room.

## Gotchas

- A weapon with a recipe in `Data/weapons.json` is drawn as the composed `made_<weapon>` model, so replacing
  `weapon_<name>` alone changes nothing.
- **A kit never brings a weapon.** Every weapon is put together from parts (`Data/weapons.json`, meshes in
  `gen_weapon_parts.js` → `weaponparts.bin`). A new shape is a new part plus a recipe or make; the exporter drops a kit
  model's `weapon` / `blade` / `lance` slots (they remain only so the Blockbench previews hold something), and
  `WeaponRecipes` fails if a pack ships one.
- The preview script clears the open Blockbench project.
- A coif modelled too high covers the mouth.
- A shield with its own paint (planks, slates) must be marked so the arms are not painted over it.
- Where the game puts the hands decides where the weapon's wood goes: a two-handed sword's second hand is 0.24 m *below*
  the main hand and a polearm's 0.34 m *above* it (`OffHandOffset`, `Puppet3D`). Measure a two-hander from its off hand and
  put the grip frame at the main hand, 3.84 units up (`gen_vespra.js`), or the hand floats off the pommel.
- Declare every name a generator uses. An undeclared one can resolve to a global of Blockbench's own (`LV` did) and the
  build quietly skips whatever depends on it, with no error: the Rose Blades' comb did not exist for a day.
- Dark iron needs a sheen and a pale rim (`char` borrows `steel`'s pixels) or it renders as a silhouette.
- A set with no pixels of its own (`own: []`) writes no texture file; its extra stuffs name a texture to borrow (a key of
  the 16 painted ones, or `cellOf` picks the wrong cell).

## Armour as pieces (2026-12-12; every kit done)

- A converted kit is sold piece by piece: each has a `gear.json` row with `wears: "<kit>"`, `look` (the plain art name sprites
  and old models use), `people`, price and numbers. A body piece draws the kit's torso, arms and legs; a helm its helm; a shield
  its shield. `troops.json` names the piece ids in `body` / `head` / `shield` and has no `kit`; loading turns them into the art
  name plus `Look.BodyPiece` / `HelmPiece` / `ShieldPiece`. The captain who buys one is drawn in it (`MeshKit3D.KitsOf`).
- So rule 15 (looks never change the fight) holds only for unconverted kits.
- To convert a faction: add its rows, name them in its troops, drop `kit`. Numbers were copied from the plain piece each replaced.
- New kit: add its `gear.json` rows and name them in the troop; never give a troop `kit`. Read a troop's kit with
  `MeshKit3D.KitsOf(look).Body` (mount tack and `TroopSheet` do).
- Armoury rows show a piece's own model (`Ui.GearSprite` → `Portrait3D.Item`). Pieces of `common` troops (Hollow) are `troop`: not sold.
- Left to do: troops with no kit (knight orders, bandits, common troops, some casters) still wear plain pieces; delete those
  pieces and old models only once they have their own.
- Casters (2026-12-12): `gen_mages.js` / `export_mages.js` → `mage.bin`, kits `mage_<people><rank>` for every caster without a
  faction kit; sold as pieces like the rest. Their staff and `focus_<culture>` sign are unchanged.
