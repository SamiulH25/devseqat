# Troop trees, designed by the owner

Status: **gathering principles (2026-12-10); nothing built.** The current trees (`Data/troops.json`, `docs/TROOPS.md`) are
placeholders, to be replaced by trees the owner designs. Do not invent troops, names or branches without the owner's say.
Where this disagrees with `FACTION_TREES.md`, `TROOP_CUT.md` or `NOBILITY.md` about the shape of a tree, this wins.

## Core principles

**Tier V is the peak**, creatures included. Everything about troops gets reworked around this (today `Troops.MaxTier` = 6).

| Tree | Tiers | Notes |
|---|---|---|
| Common | I-IV | Lines stop at III, except one special line that reaches IV (e.g. cavalry for Brevon) |
| Noble | III-V | |
| Knight subfaction | III-V | Smaller bodies whose only goal is hunting monsters, hired by kingdoms like loyal mercenaries |
| Regional | I-III | Kept, under the common rules. The one IV line belongs to the realm's main tree |
| Outlaw | I-IV | Kept, under the common rules: only one special line reaches IV |
| Mage | III-V | Kept |

**XP to promote rises exponentially**, so tier V is rare and extremely strong. Proposed (to tune), tripling each step:

| Promotion | XP a man | Today, roughly |
|---|---|---|
| I to II | 60 | 60 |
| II to III | 180 | 150 |
| III to IV | 540 | 260 |
| IV to V | 1620 | 400 |

The knight subfactions **replace all eight orders** in `Data/orders.json`: the player has no real interaction with those,
so the new ones must give the player some.

## Brevon (shape, names and looks agreed)

The heavy cavalry faction. Motto: the front line holds them while the cavalry run down everything else.

| Line | I | II | III | IV | V |
|---|---|---|---|---|---|
| Recruit | Bellcall Levy | | | | |
| Spear | | Hedge Spearman | Bulwark Spearman | | |
| Sword | | Shire Blade | Stonewall Blade | | |
| Crossbow | | Belfry Crossbow | Rampart Arbalest | | |
| Sergeants: mailed cavalry (the special line) | | Spur Rider | Ironspur Sergeant | Warspur Lancer | |
| Noble: full-plate heavy cavalry | | | Gilded Squire | Sunsteel Knight | Oriflamme Knight |

The Bellcall Levy trains into spear, sword, crossbow or sergeant. The Oriflamme Knight is an **aura knight**.

### Brevon's look (agreed 2026-12-10)

Signature shape: the **bell** (flared bell helmets). Deep blue and white; gold only on nobles. Rank reads as
cloth, mail, plate, gold.

| Unit | Look |
|---|---|
| Bellcall Levy | undyed smock, blue hood, plain spear |
| Spearmen | bell helm, tall flat-bottomed shields that line up as a wall, winged spear |
| Blades | the same shields, broad heavy falchion |
| Crossbows | extra-wide helm brim, big shield painted like blue roof slates |
| Sergeants | mail to the knees, open bell helm, lance with a blue and white pennant |
| Gilded Squire, Sunsteel Knight | full polished plate, gold trim, armoured horse |
| Oriflamme Knight | gilded closed helm, tall crest, red and gold war banner on the lance, glowing aura |

Mock-up (spearman, sergeant, Oriflamme Knight): `.shots/brevon_mockup.png`, awaiting the owner's verdict. Its parts
were throwaway overrides, not in the repo; the real ones belong in `tools/blender/kit.py`. No aura glow yet.
Gotcha: a weapon with a recipe in `Data/weapons.json` is drawn as the composed `made_<weapon>` model, so replacing
`weapon_<name>` alone changes nothing.

### In game: the Blockbench kits (since 2026-12-10)

The whole Brevon tree is modelled. Each model is worn by a placeholder troop: names and stats are still the placeholders'.

| Tree | Kit (`brevon_...`) | Worn by | Source |
|---|---|---|---|
| Bellcall Levy | levy | `brevon_fyrd` * | `gen_brevon_foot.js` |
| Hedge Spearman | hedge | `shire_billmen` * | `gen_brevon_foot.js` |
| Bulwark Spearman | bulwark | `phalanx_pikemen` * | `gen_brevon_foot.js` |
| Shire Blade | shire | `manor_foot` | `gen_brevon_foot.js` |
| Stonewall Blade | stonewall | `men_at_arms` | `gen_brevon_stonewall.js` |
| Belfry Crossbow | belfry | `town_crossbows` | `gen_brevon_bows.js` |
| Rampart Arbalest | rampart | `crossbowmen` | `gen_brevon_bows.js` |
| Spur Rider | spur | `crown_squires` | `gen_brevon_riders.js` |
| Ironspur Sergeant | ironspur | `brevon_lancers` | `gen_brevon_riders.js` |
| Warspur Lancer | warspur | `demi_lancers` | `gen_brevon_riders.js` |
| Gilded Squire | squire | `tourney_squires` | `gen_brevon_riders.js` |
| Sunsteel Knight | sunsteel | `banner_knights` | `gen_brevon_riders.js` |
| Oriflamme Knight | oriflamme | `paladin_knights` | `gen_brevon_oriflamme.js` |

\* These three now fight with spears, as designed: the levy's axe became a spear (shield kept), the billmen's goedendag
and the pikemen's pike became spear and heater shield. `EnemySeesCaptain` and `Pillar3CombatFeel` use `march_watch`
(axe and shield) where they need a short weapon.

- Every man gets his own mix of three makes of each part; the captain, leaders and heroes wear set A.
- All in `tools/gltf/blockbench/`. `preview_brevon.js` renders kits to `.shots/brevon_blockbench/<kit>/` (and `tree.png`);
  `export_brevon_kits.js` writes `Data/meshes/brevon.bin` and `brevon_tex.png`. Run both in Blockbench (see their headers).
  Shared shapes: `bb_brevon_lib.js` (primitives), `bb_brevon_cloth.js` (hats, smocks, gambesons, hose).
- **No colours in the model** except linen, russet and the Oriflamme's red. Faces name slots the game fills from the
  army's banner. The game paints the company's arms on shields and cloth breasts; the levy's plank shields and the
  crossbowmen's slate shields keep their own paint. A rider's lance flies the company's banner, larger with rank.
- What a mesh cannot say is in `MeshKit3D.Kits`: which helms are open (the man's own face shows), which torsos take
  arms, a blade's edge, the banner's size, and the crossbowmen's shield slung on the back (looks only).
- Three hand-built detail levels, never auto-decimated: about 1,200-3,000 / 850-1,900 / 580-1,100 triangles a man.
  The full one is drawn only within 9 m of the camera.
- Not done: the Oriflamme's aura glow, the horses.

### Oriflamme Knight in Blockbench, with variants (2026-12-10)

The user chose Blockbench ("lets stick to block bench for now") and asked for variations. The knight (no horse) has
three of each part, any mix of them, about 3,300-3,600 triangles:

| Part | A | B | C |
|---|---|---|---|
| helm | great helm, red comb | beaked armet, plumes | winged bell helm, crown |
| torso | tabard over plate | plate, tassets, blue cloak | long halved surcoat |
| arms | layered shoulder plates | great bell pauldrons | striped sleeves, neck guards |
| legs | plain plate, pointed shoes | fluted plate, fan knees | mail, tall bell-topped boots |
| shield | heater | long kite | bell-shaped |
| lance (shaft paint; the flag is the company's) | white and gold | team and white | team and gold |

Source `tools/gltf/blockbench/gen_brevon_oriflamme.js` (shapes in `bb_brevon_lib.js`) ->
`production/brevon_oriflamme.bbmodel`, meshes named `<part>_<a|b|c>`; renders in `.shots/brevon_blockbench/oriflamme/`.

### Stonewall Blade variants (2026-12-10)

Same scheme as the knight, about 2,400-3,800 triangles. A common man: mail and cloth, no gold, no full plate.

| Part | A | B | C |
|---|---|---|---|
| helm | bell helm, face plate | mail coif, bell cap, bare face | great bell over the head |
| torso | banded surcoat | halved coat, crossed straps | riveted coat of plates |
| arms | mail sleeves | steel shoulder caps | quilted blue sleeves |
| legs | mail, turned-down boots | steel knees and shins | padded thighs, tall boots |
| shield | square wall shield | arched, white band | quartered, iron boss, pointed foot |
| weapon | falchion | arming sword | bell-headed mace |

Source `tools/gltf/blockbench/gen_brevon_stonewall.js` -> `production/brevon_stonewall.bbmodel`; renders in
`.shots/brevon_blockbench/stonewall/`. Variants are looks only (the mace does not change the troop's weapon stats).

## Names

A name has style as well as function. Each branch has its own flavour (Brevon: foot are named like walls, sergeants
share the spur, nobles are gold).

## Looks

Every faction is completely unique in weapons and armour, so each reads as itself on the field.

## Open questions

- Knight subfactions: how many, and what the player does with them (hire, join, hunt alongside).
