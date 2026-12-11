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

**Modelling**
7. Real geometry. Layered plates, rims, straps, folds: a flat surface with a painted detail does not count.
8. The game's proportions, not chunkier ones.
9. Three makes (a, b, c) of every slot (helm, torso, arms, legs, shield, weapon), mixed per man, so a company of 60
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
| `export_brevon_kits.js` | writes `Data/meshes/brevon.bin` and `brevon_tex.png` |

To add a kit: write it in a generator, list it in `preview_brevon.js` and `export_brevon_kits.js`, run both through
Blockbench (headers give the line), add its traits to `MeshKit3D.Kits` (`Mesh3D.Kits.cs`), and name it in a troop's
`look.kit`. The `TroopKits` self-test fails for a kit nobody wears.

For another faction: copy the pattern with its own signature shape and palette. The exporter writes one mesh file and
the 16 texture cells in the game's atlas are all used, so a second faction needs either to reuse textures (as `soot`
borrows `steeldk`) or more atlas room.

## Gotchas

- A weapon with a recipe in `Data/weapons.json` is drawn as the composed `made_<weapon>` model, so replacing
  `weapon_<name>` alone changes nothing.
- The preview script clears the open Blockbench project.
- A coif modelled too high covers the mouth.
- A shield with its own paint (planks, slates) must be marked so the arms are not painted over it.
