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
2. **WP2 Format and physics (built 2026-12-04).** `Data/weapons.json` has `parts` and a `recipe` for every melee weapon.
   Deviation from "stats from parts alone": the plain weapons keep their `gear.json` numbers as the calibration, and only a
   make (a weapon with `base`) moves them by the ratio of its parts' shape to the base's (`Gear.Make`). So nothing drifts and
   `--kit` is unchanged by construction. A make has no gear row: it keeps the plain piece's id (spoils, saves).
3. **WP3 Swords from parts (built 2026-12-04).** All melee parts, not only swords, are meshes made in Blockbench by
   `tools/gltf/blockbench/gen_weapon_parts.js` (run through the MCP server; it also writes the `.bbmodel` and its manifest),
   packed with `bbmodel_to_imsh.mjs` into `Data/meshes/weaponparts.bin` and composed at load (`Mesh3D.Weapons.cs`,
   `made_<weapon>`; scale stretches along the weapon only). A separate pack, so `units3d.bin`'s triangle ratchet is untouched
   and the old `weapon_*` models stay as the fallback. Not done: the 2D sprites are still one picture per plain weapon, and a
   make is drawn with its base's.
4. **WP4 Axes, maces, polearms, bows, crossbows (built 2026-12-04).** Bows: `grip_bow` + a `limb` (placed twice, the
   lower one mirrored) + `bow_string` (the close figure drops it and draws its own; its ends follow the bow's length,
   `BowSpan`). Crossbows: a `stock` + a prod (slot `head`, which brings string, bolt and stirrup). A missile's make moves
   damage, windup and recover; range and ammunition stay the kind's.
5. **WP5 A recipe for each people (built 2026-12-04).** 38 makes in `Data/weapons.json` (`people` = realm culture,
   subcultures included); `Weapons.For` gives them to troops at load. A make's sprite is its base's. No new parts beyond
   WP3/WP4's; no per-man trim. Numbers were picked by trying each make's differences against the seeded scenario tests
   (owner, 2026-12-04): 8 are `"even"` (their own pierce, otherwise the plain numbers): `brevon_sword`, `naryn_axe`, `qadir_scimitar`, `skar_axe`, `vespra_greatsword`, `vespra_longbow`, `vespra_sword`, `tarn_pike`.
   A new or changed make can flip those seeded tests (RamAtGate, Roads, MotionFollowsFight, SiegeLaddersStairsAndHorse,
   MagesInTheWorld, Calibration, FiefLife): run them.
6. **WP6 Balance (checked 2026-12-04).** `--tiers 3` before and after the makes, 474 upgrade links, links where the
   higher tier loses: equal men 13 -> 12, equal upkeep 35 -> 34, equal places 21 -> 20. Nine links flipped to losing at
   upkeep or places (none at equal men) and twelve flipped back, all at three fights a link; nothing was retuned.
   `TroopTree` fails on the same eight upgrades as before this work.

## Left out

- 2D sprites: a make is drawn with its base's picture.
- Optional per-man trim (drawing only).
- First-person and mounted views were not looked at one by one.
- Player forging (the plan was troops first).

## Every weapon is built from parts (2026-12-12)

- Unit kits no longer carry weapon meshes. All troops draw `made_<weapon>`; kit weapons and their sidearm (`blade`) slot are gone.
- All weapons have a recipe, including thrown gear, club, staff and gonne.
- `looksOnly` recipes are drawing only: they weigh and strike as their base does (with no base, as before they had parts). Use it
  for a new shape that must not move balance. The ten newest weapons and the Salt, Cragfolk and Tarn special makes use it; those
  makes have no `people`, so only troops that name them carry them.
- Weapons no longer vary man to man within a company (kits' three weapon makes are gone).
- The culture focus (`focus_<culture>`, the mages' sign) is drawn only over the plain `staff`; it is still not a part.

