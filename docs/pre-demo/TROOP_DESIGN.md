# Troop trees, designed by the owner

Status (2026-12-11): **Brevon is built and in game** (trees, names, models, Valour). Every other faction still has its
placeholder tree, to be replaced by trees the owner designs. Do not invent troops, names or branches without the
owner's say. Where this disagrees with `FACTION_TREES.md`, `TROOP_CUT.md` or `NOBILITY.md` about the shape of a tree,
this wins. How the models were made and the rules for the next ones: [`UNIT_MODELS.md`](UNIT_MODELS.md).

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

### The Marchers (subculture, agreed 2026-12-11)

Brevon's borderers: light horse with javelins, under the regional rule (I-III). Look: watch-fire (soot-black bell cap,
long russet hooded cloak with one blue stripe, leather and padding, a lantern or horn).

| I | II | III |
|---|---|---|
| Beacon Watch (foot, axe and shield) | Ember Scout (javelins) | Wildfire Outrider (javelins, shield) |

The Beacon Watch also trains into any of Brevon's main lines.

### Valour (the aura knights, 2026-12-11)

The owner: Oriflamme Knights are aura knights, and the tiers before them have lesser Valour so it grows with each
promotion. Rules in `BattleValourKnights.cs`; each man has his own pool, which refills after 6 s out of the blows.

| Troop | Rank | While it holds | Looks |
|---|---|---|---|
| Gilded Squire | I | takes 14% of a blow (7% of a shaft), blunts spells a little | faint ring, a few motes |
| Sunsteel Knight | II | takes 26% (13%), lit blade: +10% damage, some armour pierce | bright ring, low flames |
| Oriflamme Knight | III | takes 40% (20%), +20% damage, more pierce, cannot be thrown or cowed | tall fire, two rings, shaft of light |

The Oriflamme alone also has an aura on companies within 20 m (less shaken, morale returns).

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

### In game: the Blockbench kits (since 2026-12-10)

| Troop (id) | Kit (`brevon_...`) | Source |
|---|---|---|
| Bellcall Levy (`brevon_fyrd`) | levy | `gen_brevon_foot.js` |
| Hedge Spearmen (`shire_billmen`) | hedge | `gen_brevon_foot.js` |
| Bulwark Spearmen (`phalanx_pikemen`) | bulwark | `gen_brevon_foot.js` |
| Shire Blades (`manor_foot`) | shire | `gen_brevon_foot.js` |
| Stonewall Blades (`men_at_arms`) | stonewall | `gen_brevon_stonewall.js` |
| Belfry Crossbows (`town_crossbows`) | belfry | `gen_brevon_bows.js` |
| Rampart Arbalests (`crossbowmen`) | rampart | `gen_brevon_bows.js` |
| Spur Riders (`crown_squires`) | spur | `gen_brevon_riders.js` |
| Ironspur Sergeants (`brevon_lancers`) | ironspur | `gen_brevon_riders.js` |
| Warspur Lancers (`demi_lancers`) | warspur | `gen_brevon_riders.js` |
| Gilded Squires (`tourney_squires`) | squire | `gen_brevon_riders.js` |
| Sunsteel Knights (`banner_knights`) | sunsteel | `gen_brevon_riders.js` |
| Oriflamme Knights (`paladin_knights`) | oriflamme | `gen_brevon_oriflamme.js` |
| Beacon Watch (`march_watch`) | beacon | `gen_brevon_march.js` |
| Ember Scouts (`march_scouts`) | ember | `gen_brevon_march.js` |
| Wildfire Outriders (`border_outriders`) | wildfire | `gen_brevon_march.js` |

The ids are the old placeholders', so saves keep loading; each cut troop is in a successor's `was` list.

Decided while building (change if the owner wants otherwise):
- Brevon's noble line is all mounted, so a castle offers only Gilded Squires (no foot esquire).
- Ironspur Sergeants can be knighted into Sunsteel Knights (the one way from common to noble).
- Stonewall Blades and Bulwark Spearmen keep the Oath-ground doctrine at tier III.
- The three Knights of the Lily troops are untouched (tier up to VI) until knight subfactions are designed; they are
  now reached from Gilded Squires. Mages are untouched too.
- `Troops.MaxTier` is still 6: the other factions have not been redesigned.
- Armies the tests and balance runs build (`Armies.Lines`) borrow other peoples' troops above tier III.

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
- Not done: the horses.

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
