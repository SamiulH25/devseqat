# Weapons made of parts

Goal: many more weapons, and each people carrying its own. A weapon becomes a template plus parts (as Bannerlord does it,
https://moddocs.bannerlord.com/asset-management/weapon_smithing/) instead of one name and one hand-built model.
Nothing is built yet.

## Decided (owner, 2026-12-04)

- Troops first. No player forging in this plan.
- Bannerlord-style physics: stats come from the parts' mass and length, not from numbers typed on the weapon.
- Parts can be scaled, from the start.
- Models are made in Blockbench, through its MCP server (`http://localhost:3000/bb-mcp`; Blockbench must be running with the
  MCP plugin).

## Shape

| Template | Slots (build order) |
|---|---|
| Sword, sabre | grip 0, guard +1, blade +2, pommel -1 |
| Axe, mace, hammer | haft 0, head +1, butt -1 |
| Polearm, spear, lance | haft 0, head +1, langets or wings +2, butt -1 |
| Bow, crossbow (last) | grip 0, stave or stock, tips |

Each part: id, slot, template, length, mass, centre of mass, peoples that make it, tier, mesh, sprite, tags. A striking part
also has a blow kind (cut, pierce, blunt) and a damage factor for swing and thrust. A weapon recipe is a template, a part a
slot and a scale for each.

Derived from the recipe: reach (summed lengths), mass, centre of mass, inertia about the grip; from those, windup, recover,
swing and thrust damage and pierce. Scale changes length and mass, so it changes all of them. The formulas are ours:
the TaleWorlds page gives none. They are fitted so that today's weapons come out at today's numbers (`--kit` compares).

Tags replace matching on weapon names. As built (WP1): `Data/weapons.json` (grip, attack style, passives, kin, tags),
read through `Weapons.Of` (Weapons.cs). Names are still matched only for drawing and text: `Mesh3D.cs` (`MapWeapon`),
`SpriteSheet.cs`, `BattleCaptain.WeaponName`; WP3 replaces the drawing ones.

## Phases

1. **WP1 Tags (built 2026-12-04).** Replace name matching with data tags. No change in behaviour.
2. **WP2 Format and physics.** `Data/weapons.json` gains parts and recipes, the derived stats, today's weapons as recipes. `--kit`
   shows the drift.
3. **WP3 Swords from parts.** Blockbench parts with agreed anchor points (`tools/gltf/MODELING.md`, `grip` pivot;
   `bbmodel_to_imsh.mjs`), composed in 3D and in the sprites, with scaling.
4. **WP4 Axes, maces, polearms.** Then bows and crossbows.
5. **WP5 Many parts, a recipe a troop,** each people with its own. Optional per-man trim (drawing only).
6. **WP6 Balance** (`--tiers`, `TroopTree`).

## Open

- Does the captain's gear (`Data/gear.json`, quality, smith's marks) read recipes too? Assumed yes from WP2, with no new UI.
- Triangle budget: a composed weapon must fit the rig budget in `tools/gltf/parts.manifest.json`.
