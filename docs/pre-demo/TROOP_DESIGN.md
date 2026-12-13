# Troop trees, designed by the owner

Status (2026-12-11): **Brevon, Skar and Naryn are built and in game** (trees, names, models, rules). **Vespra's tree, faction
text, 13 models and Black Flame aura are in game** (Cragfolk not designed). Qadir's common and noble lines and 20 kits are in game; see below for the outstanding exceptions. Do not
invent troops, names or branches without the owner's say. Where this disagrees with `FACTION_TREES.md`, `TROOP_CUT.md` or
`NOBILITY.md` about the shape of a tree, this wins. How the models were made and the rules for the next ones:
[`UNIT_MODELS.md`](UNIT_MODELS.md).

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
- The three Knights of the Pyre troops are untouched (tier up to VI) until knight subfactions are designed; they are
  now reached from Gilded Squires. Mages are untouched too.
- `Troops.MaxTier` is still 6: the other factions have not been redesigned.
- Armies the tests and balance runs build (`Armies.Lines`) borrow other peoples' troops above tier III.

- Every man gets his own mix from all the makes of each part (three in the kits so far); the captain, leaders and heroes wear set A.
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

## Skar (agreed, modelled and in the game 2026-12-11)

The owner's pitch: Skar do not know what a front line is and do not care.
- Infantry is fast, tall and strong: cavalry in the form of a man.
- Little to nothing in archery; they rely on mercenary archers.
- The noble units are boar and bear cavalry: enormous charge damage, and they cost the enemy morale.
- All of Skar takes less damage from ranged weapons.

Where Brevon is named for what holds still, Skar is named for what comes at you: weather, falling things, beasts.

| Line | I | II | III | IV | V |
|---|---|---|---|---|---|
| Recruit | Horncall Kinsman | | | | |
| Great axes (the common line to IV) | | Treefeller | Gatesplitter | Avalanche Reaver | |
| Axe and shield | | Sleet Runner | Hailbreaker | | |
| Long axes | | Hamstringer | Horsereaper | | |
| Noble: boar, then bear riders | | | Tusksworn | Ironbristle Thane | Winterbear Jarl |

There is no archer line.

### The Holtmen (subculture, agreed 2026-12-11)

Skar's forest people: trap spearmen, under the regional rule (I-III). Spears and nets; they snare cavalry and big beasts
rather than shoot anything. Look: antler masks (bone and antler face masks, shaggy dark pine-green cloaks, no metal armour).

| I | II | III |
|---|---|---|
| Snare Setter | Deadfall Stalker | Widowmaker |

Look (agreed): the tusk is their shape (an upward hook in blades, cheek guards and shoulder pieces), where Brevon's is
the bell. Bare arms. Rank reads as hide, fur, iron, bone. Army colours come from the banner; hide, fur and bone stay natural.

| Troop | Look |
|---|---|
| Horncall Kinsman | rough tunic, one fur shoulder, hand axe, war horn at the hip |
| Treefeller | leather jerkin, wrapped forearms, long felling axe |
| Gatesplitter | mail shirt, half helm with tusk cheek guards, bearded great axe |
| Avalanche Reaver | white pelt hood and heavy mantle, a double-hooked axe as tall as he is |
| Sleet Runner | short hooded cloak, light round shield, hand axe |
| Hailbreaker | big iron-rimmed round shield, thick fur over mail |
| Hamstringer | light leathers, long hooked axe |
| Horsereaper | iron arm guard, long crescent blade to take a horse's legs |
| Tusksworn | boar-hide coat, tusked helm, on a boar |
| Ironbristle Thane | iron boar-face helm with a bristle crest, armoured boar |
| Winterbear Jarl | bear skull over the helm, white bearskin, bone and gold, on an armoured bear |

Models: all fourteen, three of every part, in `tools/gltf/blockbench/` (the owner approved the Gatesplitter and Winterbear
Jarl style, then asked for the rest). Every version of a part must show what the table says: the owner caught a
Gatesplitter whose jerkin hid its mail.

| File | Kits |
|---|---|
| `gen_skar.js` | shared pieces, `gatesplitter`, `winterbear` |
| `gen_skar_foot.js` | `kinsman`, `treefeller`, `reaver`, `hamstringer`, `horsereaper` |
| `gen_skar_shields.js` | `sleet`, `hailbreaker` |
| `gen_skar_riders.js` | `tusksworn`, `ironbristle` |
| `gen_skar_holt.js` | `snare`, `deadfall`, `widowmaker` |

`preview_skar.js` saves `production/skar_<kit>.bbmodel` and renders to `.shots/skar_blockbench/`; `export_skar_kits.js`
writes `Data/meshes/skar.bin` and `skar_tex.png` (row 13 of the kit atlas). Run both in Blockbench.

### In the game

Rules (`BattleSkar.cs`; numbers chosen while building, not by the owner):

| Pitch | Trait | What it does |
|---|---|---|
| Less damage from ranged weapons | `thickhide` | missiles do 30% less; every Skar man, mages and Wolfsworn included |
| Fast, tall, strong: cavalry in a man | `onrush` (and `bulk` 1.5) | 18% faster; a blow struck at the run does 40% more and throws the man back |
| Enormous charge damage | `goring` | lance and body impact x1.8; tier IV-V also carry Heavy charge |
| Costs the enemy morale | `fear` | foes within 8 m lose heart (tier V and up do not) |
| Holtmen snare riders and beasts | `netter` | a net every 11-15 s at a rider or huge beast within 9 m; held 2.5 s |
| Rely on mercenary archers | culture `hires` | the realm's bow line is Brinemere crossbows; each Skar town always offers some |

Troops reuse old ids (saves resolve cut troops through `was`): `clansmen`, `axemen`, `berserkers`, `ulfhednar`,
`raiders`, `hearthguard`, `spear_karls`, `skar_atgeir`, `storm_squires`, `reaver_horsemen`, `valkyrie_lancers`,
`taiga_trappers`, `holt_bowmen`, `frost_hunters`. XP 60 / 180 / 540 / 1620.

Decided while building (change if the owner wants otherwise):
- Skar's noble line is all mounted, so a castle offers only Tusksworn (no foot esquire).
- No common troop upgrades into the noble line.
- Avalanche Reavers (tier IV) keep the Blood-debt doctrine.
- The Wolfsworn and the mages keep their old trees until knight subfactions are designed.
- Holtmen are `bulk` 1.25, smaller than other Skar.
- Skar mercenaries never offer riders (all noble); they offer foot instead.

Not done: new boar and bear mount models (the old ones are used).

## Naryn (agreed, modelled and in the game 2026-12-11)

Agreed by the owner:

- No khan theming. They are **falconers**, a hunting people: **The Eyries of Naryn**.
- The tree and its names (agreed 2026-12-11):

  | Line | Tiers | Troops | Job |
  |---|---|---|---|
  | Recruit | I | Eyas Riders | Light, branches into the three lines |
  | Bows | II-IV | Kestrel Bows, Goshawk Bows, Peregrine Bows | Shoot on the move |
  | Lances | II-III | Talon Riders, Talon Lancers | Charge, pull out, charge again |
  | Blades | II-III | Shrikes, Butcherbirds | Stay in the melee, run down archers |
  | Noble | III-V | Hooded Heirs, Gyrfalcon Riders, Stormwings | Bow, then wing blade and ride-through |
- Every troop from tier I to V is cavalry (riders, not centaurs).
- The price: expensive, and fewer men in the field than even Skar.
- Nobles fight two ways. They open as horse archers; once the arrows are spent they switch to melee and **ride through**:
  the charge does not get stuck.
- Their own melee weapon, the **wing blade**: a long curved blade on a pole, held out to the side, cutting several men in
  one pass.
- Every horse archer, common or noble, has a melee fallback for when the arrows run out (nobles: the wing blade).
- The swords are thin and curved (the blade troops, and the archers' fallback at the hip).

Look (agreed 2026-12-11): the **wing** is their shape (Brevon's is the bell, Skar's the tusk): swept-back crests, shoulder
capes cut like folded wings, a thick falconer's glove on the left arm. Rank reads as leather, feathers, scale, silver.
Their horses are slim and fast with feather tassels; the nobles' horses wear wing-shaped armour. Both are new models
that go into the game with the troops.

| Troop | Look |
|---|---|
| Eyas Riders | leather cap with one feather, plain tunic, short spear |
| Kestrel Bows | leather hood, short feather shoulder cape, short bow |
| Goshawk Bows | beaked leather helm, striped feather cloak, longer bow, short blade |
| Peregrine Bows | steel beaked helm with dark cheek stripes, slate-grey cloak, great bow |
| Talon Riders | clawed shoulder guard, lance with a hooked head |
| Talon Lancers | scale coat, three-clawed lance head, feather streamers |
| Shrikes | pale cap with a dark feather crest, black eye mask, thin curved sword |
| Butcherbirds | steel helm, a black mask band and pale hooked beak, red feather comb and throat scarf, long thin curved sword with a thorn on its back |
| Hooded Heirs | gilded leather hood and plume, bow, plain wing blade |
| Gyrfalcon Riders | white feather cloak, winged helm, a hawk on the shoulder |
| Stormwings | silver feathered plate, two wings off the back rising a little over the helm (the owner found tall ones too much), a huge wing blade |

Models: three of every part, in `tools/gltf/blockbench/`: `gen_eyrie.js` (shared pieces, the horses, Eyas Riders,
Stormwings), `gen_eyrie_bows.js`, `gen_eyrie_lines.js` (lancers and blades) and `gen_eyrie_nobles.js` (Heirs, Gyrfalcon
Riders). `export_eyrie_kits.js` writes `Data/meshes/eyrie.bin` and `eyrie_tex.png`; `preview_eyrie.js` renders into
`.shots/eyrie_blockbench/`. Horses: bay or dun for the common riders, black for Peregrines, grey for nobles (Heirs with a
silver face and breast, the higher two fully armoured). Restyle (the owner found the black helmets hard to read and wanted
more styling): tall crests, coats in the army colour with a pale wing across the breast, folded-wing shoulders and
feather-hemmed horse cloth.

Model gotchas: a kit must stay under 4500 / 2600 / 1600 triangles (near / far / tiny), so feathers are two flat skins with
no edges; a lance's grip sits 0.48 m above its butt like the game's (`lance.grip.lift`), and a shorter lance needs
`LanceTop` in `Mesh3D.Kits.cs` or the pennant floats above the point. The texture atlas is nearly full: the two feather
textures use its last free cells (103, 111).

Horses (rebuilt 2026-12-11; the owner found the first ones stiff and donkey-like): `mount` in `gen_eyrie.js` builds each
horse from a few solids: a body from stations (z, top, bottom, half width) that is deep in the chest and tucked behind,
with the shoulder and haunch muscle standing out of it; a neck arched along the game's neck bone; a head hung from the poll
(deep jaw, straight nose, blunt muzzle, brow over the eye, pricked ears). The mane is strands draped over the crest with
barred feathers tied in (the fully armoured wear a crest of upright feathers instead); the saddle cloth, its feather hem, the
saddle and the girth are cut from the same body stations, so they follow it. `light` adds a silver face shell with a ridge
and crest and a bib of feathers; `full` adds banded lames down the neck, a wing folded over the shoulder and over the
haunch, and a crupper. The game draws the legs, tail and reins itself (`Puppet3D.DrawHorse3D`): the ones in the model are
only there to look at, and the exporter keeps just `hbody`, `hneck` and `hhead`. `NECK`, `POLL` and `MUZZLE` in `mount`
and in `export_eyrie_kits.js` are the same three points: change them together. `preview_eyrie_horses.js` renders the six
horses alone (side, front, back, head, from above, and with the kit's man up) into `.shots/eyrie_horses/<horse>/`. Triangles
of body, neck and head (near / far / tiny): about 1.8k / 1.2k / 0.5k for the plainest horse, 2.5k / 1.6k / 0.9k for the
fully armoured.

### In the game

Rules (`BattleEyries.cs`):

| What | How |
|---|---|
| All mounted | every troop is Cavalry, `muster` 2: a full company is 30 / 20 / 16 riders at tiers I / III / V |
| Cost | recruit 35; commons II / III / IV 60 / 95-100 / 140; nobles III / IV / V 120 / 180 / 270; XP 60 / 180 / 540 / 1620 |
| Arrows, then blade | a company changes weapon together when its last arrow is gone, or when told to hold fire and charge (`blade` on the troop) |
| Stays on them | `clings`: Shrikes and Butcherbirds do not wheel out of a melee |
| Ride-through | `ridethrough1`: past two men; `2`: clean through; `3`: those near the men passed also lose morale. Needs speed and the blade out |
| What stops it | a braced anti-horse weapon facing the rider, or a huge creature |
| Walls | a side with no foot companies at all dismounts for a siege (applies to any army) |

Troops reuse old ids (saves resolve cut troops through `was`): `steppe_herdsmen`, `herd_riders`, `steppe_bows`,
`kheshig_riders`, `grass_skirmishers`, `steppe_lancers`, `yurt_foot`, `yurt_guards`, `kheshig_youths`,
`noyan_squires`, `kheshig`. 20 old troops are gone.

Decided while building (change if the owner wants otherwise):
- The balance numbers above, and the six horses' hit points (125 to 200).
- The old half-price horses and double esquires are cut; being a small, dear army is the whole trade.
- Only anti-horse weapons stop a ride-through; any other braced foot are ridden past.
- The Sky line (Sky Riders, Sky Archers, Sky-Sworn, now promoted from Goshawk Bows), the mages (on foot) and the Salt
  Watch keep their old trees, as Skar's Wolfsworn do, until knight subfactions are designed.

Not done: khan-themed names outside the troops (origins such as "Raised as the Khan's Hostage").

## Vespra (names and look set by me at the owner's request, agreed by the owner 2026-12-11; models in game)

Said by the owner:

- The common tree is **very infantry-focused**. The **greatsword line is the one that reaches IV**; every other line,
  infantry or not, stops at III.
- The noble ("special") line is **corrupted infantry**, III-V. The corruption is the **Black Flame**
  (`Campaign/BlackFlame.cs`).
- They have **their own version of aura**, as Brevon has Valour, but it is mainly for infantry (no flame horse). Bonuses,
  and area damage in small amounts only.
- The price, a **blood tithe**: a corrupted man who is not in active combat slowly loses health, very slowly; in combat
  the loss stops ("think of it like a blood sacrifice").
- No "hunger" twist: the flame does not hit harder for having gone unfed (the owner, 2026-12-11).

### The tree (my names; "the looks and names are solid", the owner, 2026-12-11)

The common foot are named for the estate that raises them (Ward, Guild, Commons), the champion for the Rose, the flame line
for what it has become (Hollow). Every troop below is already in `Data/troops.json` at this tier, so the tree is the
placeholder tree cut down, with two renames.

| Line | Tiers | Troops | Job |
|---|---|---|---|
| Recruit | I | Civic Militia | A ward's levy with sword and buckler; branches into four lines |
| Swords | II-IV | Ward Swordsmen, Greatswords, Rose Blades | The line that reaches IV: the city's champions, with the two-hander |
| Bills | II-III | Guild Billmen, Guild Partisans | Pole arms in the guilds' colours |
| Bows | II-III | Commons Bowmen, Longbowmen | Longbows behind planted stakes |
| Horse | II-III | Hobilars, Ward Lancers | The only horse: a few lances, nothing past III |
| Noble | III-V | Signorial Cadets, Hollow Squires, Hollow Knights | Corrupted foot: the Black Flame |

Renamed: Vespra Partisans to **Guild Partisans**, Vespra Lancers to **Ward Lancers**. Cut from Vespra's tree: Compact
Knights, Zweihanders, Vespran Hammers, Poleaxe Condotta, Sword Brethren, Blademasters, Grand Blademasters, Rose
Swordmasters, Rose Mauls, Thorn Knights, Halberdiers, Heavy and Royal Halberdiers, Yeoman Archers, Master Longbowmen,
Royal Yeomen, Knights, Cataphracts, Iron Cataphracts, Compagnia Squires, and the Lords of the Hollow Crown (VI is gone;
what the order and the flame's ending need of it is open). Sworn Brothers and the Masters of the Order leave it too.
Tarn's placeholder tree also trains into Sworn Brothers and Hollow Squires: that link is Tarn's to settle when it is
designed. Mages are III-V (the Crimson Crone is cut).
Build notes: the Cragfolk are not designed.

### Vespra's look (my decision, for the owner to judge)

The **petal** is Vespra's shape (Brevon's is the bell, Skar's the tusk, Naryn's the wing): overlapping rounded lames on
shoulders, helm combs, shield rims and hems, like the layers of a rose. On the flame line the petals sharpen into
**thorns**: the rose is what the city shows, the thorn is what is under it.

Palette: **crimson** is the city (the company's colour fills tabards and sashes); **linen** is the commons (a white shirt
puffing through every slash); **polished steel edged in red enamel** is the champions; the flame line is **soot-black iron
seamed with ember**, with linen undersleeves, bone-pale tabard edges and silver rims so the black reads (rule 6a). Rank
reads: slashed cloth, then brigandine and coat of plates, then steel petals; on the flame line lacquered plate, then thorned
black iron, then black iron cracked with ember. The slashed sleeve is the common fashion (loud markets): red cloth cut to
show a linen puff. No feathers (the Eyries') and no gold (Brevon's): a red rosette is the cap badge. The common two-hander
is straight; the flame line carries the **flamberge**, because its wavy blade is the flame.

| Troop | Look |
|---|---|
| Civic Militia | felt bonnet with a red rosette, linen doublet slashed at the sleeves, ward sash, buckler and short sword |
| Ward Swordsmen | kettle hat, brigandine under a slashed doublet, round engraved rotella with a petal rim, arming sword |
| Greatswords | puffed beret with a rosette, coat of plates, big slashed sleeves, the two-hander carried on the shoulder |
| Rose Blades | burgonet with a comb of steel petals, half-plate with petal-lapped pauldrons edged in red enamel, straight two-hander |
| Guild Billmen | brimmed kettle hat, gambeson in the guild's colour, billhook |
| Guild Partisans | mail, brimmed kettle hat with a red tassel, partisan with a tasselled head |
| Commons Bowmen | cap, tunic, longbow, a bundle of stakes on the back |
| Longbowmen | cap with a rosette, gambeson, quiver and stakes |
| Hobilars | open kettle hat, gambeson, spear, the horse in a plain red cloth |
| Ward Lancers | sallet, half-plate with petal pauldrons, lance with a red pennon, the horse in a petal-edged cloth |
| Signorial Cadets | red velvet over lacquered half-plate, a thorn circlet on a bare head, kriegsmesser with a wavy edge |
| Hollow Squires | blackened plate with thorn-petal pauldrons, ember-lined slashes, a visored greathelm, flamberge |
| Hollow Knights | black iron seamed with ember, a closed helm crowned with thorns, a tabard torn at the hem like flame, flamberge with a thorn guard |

The flame is drawn by the game, not modelled (rule 16): III (Cadets) a few embers lifting off the man; IV (Squires) a dark
scorch ring at the feet with a violet rune, low black flames and embers; V (Knights) a crown of black flame over the helm
too. A foe the fire has caught burns small black flames until it goes out. While a company is unfed its men's flame sinks
to ash-grey smoke with a thin red mist, and their first blow brings the fire back (`BattleScreen.HollowFx.cs`).

### The Black Flame aura and the blood tithe (built 2026-12-11; mine, the numbers are for the owner to judge)

Rules in `BattleHollow.cs`, test `HollowFlame` (`Tests/VespraTests.cs`). Each man of the noble line carries about a tenth of
what the captain's Black Flame forms did (`Data/forms.json`; the captain's forms are not in this build, `BattleForms.cs` is
compiled out): troop traits `hollow1` (Signorial Cadets, III), `hollow2` (Hollow Squires, IV), `hollow3` (Hollow Knights, V),
named BLACK FLAME I-III on the troop card. Whoever fields these troops has it, Vespra or Tarn.

| Rank | Troop | What it gives, while the flame is lit |
|---|---|---|
| I | Signorial Cadets | **Smoulder.** A melee blow scorches the foe struck and the nearest man within 1.8 m of him: each burns 0.8 hp a second for 3 s, and the man beside also takes 10% of the blow outright (a greatsword's own sweep stands in for that from IV) |
| II | Hollow Squires | Smoulder at 1 hp/s and 12%, plus **Devour**: 6% of the damage a blow does comes back to him as health, plus **black fire underfoot**: foes within 1.5 m burn 0.8 hp a second |
| III | Hollow Knights | Smoulder at 1.2 hp/s and 15%, Devour 10%, underfoot fire out to 2 m at 1.2 hp/s, a **burst when he falls** (20 damage and a shake to up to 6 foes within 3.5 m, and they burn), and a **call**: foot companies whose centre is within 10 m hold and hit harder (`hollow_hold` effect: +5% damage, 30% less shock, a little nerve back; not horse, not archers) |

Burns never add: a foe has one fire, the hottest, and the flame's damage goes round armour (Valour's Defy blunts it as it
does a spell). Nothing here uses the battle's dice. Weight: 24 of a rank against 24 of the same troop without the flame, to
the death, leaves about 10-15 of the flame's standing (the owner asked for small bonuses; the tithe is the price and a mirror
match does not charge it). The first numbers I tried were double these and left 14-20 standing: too much.

**The tithe.** A company is *fed* while it is at blows (`Squad.InContact`) or any man of it was struck in the last 3 s, or a
man of it lands a blow; so the rear ranks of a fighting company do not bleed and a volley fed on counts as combat. Unfed for
5 s the flame turns on its own men: each loses 0.2% of his maximum health a second, down to a quarter of it and no further,
so idling weakens and never kills. Battle only (the company's march up to the enemy counts). The bleeding is not a wound: it
neither shakes his nerve nor feeds him. While a company is unfed none of the table above holds (no underfoot fire, no call);
its first blow brings the fire back, and that blow already smoulders. No "hunger" twist (the owner, 2026-12-11).
Auto-resolve rates the line up to +15% at rank III (`Rules.Strength`); it does not charge the tithe.

Not built: the company card's small "hungry flame" mark (the HUD files were being reworked by someone else at the time).

### In the game (2026-12-11)

Thirteen Blockbench kits, one per troop, three makes of every slot as for the others (UNIT_MODELS.md):

| Troop | Kit | Built in | Triangles a man, near / far / tiny |
|---|---|---|---|
| Civic Militia | `vespra_militia` | `gen_vespra.js` | 2137 / 1438 / 797 |
| Ward Swordsmen | `vespra_ward` | `gen_vespra.js` | 2377 / 1452 / 844 |
| Greatswords | `vespra_greatsword` | `gen_vespra.js` | 2211 / 1366 / 747 |
| Rose Blades | `vespra_roseblade` | `gen_vespra.js` | 2681 / 1888 / 902 |
| Guild Billmen | `vespra_billman` | `gen_vespra_pole.js` | 1611 / 1065 / 644 |
| Guild Partisans | `vespra_partisan` | `gen_vespra_pole.js` | 1957 / 1270 / 754 |
| Commons Bowmen | `vespra_bowman` | `gen_vespra_pole.js` | 1547 / 1179 / 791 |
| Longbowmen | `vespra_longbow` | `gen_vespra_pole.js` | 1961 / 1487 / 882 |
| Hobilars | `vespra_hobilar` | `gen_vespra_horse.js` | 1535 / 1004 / 612 |
| Ward Lancers | `vespra_lancer` | `gen_vespra_horse.js` | 3056 / 2098 / 1036 |
| Signorial Cadets | `vespra_cadet` | `gen_vespra_flame.js` | 2516 / 1673 / 836 |
| Hollow Squires | `vespra_squire` | `gen_vespra_flame.js` | 2855 / 1769 / 904 |
| Hollow Knights | `vespra_knight` | `gen_vespra_flame.js` | 3171 / 2092 / 1003 |

`gen_vespra_base.js` is what they share: the petal (`petals`, `hem`, `thorn`, `rosette`), soft caps, kettle hats, doublet,
brigandine, tabard, slashed and puffed sleeves, petal pauldrons, half-plate, plate arms and legs, and the poses
(`POSES.guard`, `.two`, `.pole`, made by two-bone IK from where the hands should be). `preview_vespra.js` renders them
(`.shots/vespra_blockbench/<kit>/`: `sets`, `sets_back`, `mixes`, `heads`; `tree.png` lays them all out);
`export_vespra_kits.js` writes `Data/meshes/vespra.bin`. The riders are modelled without the game's horse, as Brevon's are;
the horse stays the game's own.

What I decided while building (all open to the owner):

- **No pixels of its own.** The atlas has no free cell, so Vespra's four extra stuffs borrow pixels and take their colour
  from the game: `shirt` (a whiter linen), `bone` (the flame line's tabard edges), `ember` (seams, slits, the Hollow's
  sword hilts) and `char` (the flame line's black iron: darker than steel, lighter than the old `soot`, with a sheen
  borrowed from `steel`, because `soot` read as a hole; cloth stays `soot`). The exporter writes no texture file for a set
  with `own: []`.
- **Accent.** `MeshKit3D.AccentOf` gives every `vespra_*` kit the city's crimson (176, 36, 44) for the `red` stuff:
  rosettes, enamel, pennons, velvet. The company's colour is `blue`/`navy` (fills doublets, tabards, sashes), its second
  colour `white`.
- **Faces and heads** (`MeshKit3D.Kits`): every cap, kettle hat, burgonet and sallet leaves the face bare; the Cadets'
  circlets leave the whole head bare (`BareHeads`); of the Hollow Squires only make c (visor up) shows a face, the Knights'
  helms are all closed. The company's arms are painted on the tabard makes (`Breasts`): Greatswords a and c, Rose Blades a
  and c, Lancers a and b, Cadets a, and one make each of the Billmen, Longbowmen and Hobilars. Blades lead with the edge
  (`EdgeZ`); the partisan and the Hobilars' spear are thrust. The Lancers' banner flies at 0.7.
- **Two-handers are measured from the off hand.** The game (`Puppet3D`, `OffHandOffset`) puts a two-handed sword's second
  hand 0.24 m below the main hand, towards the pommel, and a polearm's 0.34 m above it. The first build had the left hand
  above the right, so it floated off the pommel (the owner: "the sword looks so bad in the units' hands"). Now the hilt is
  built from the off hand and the kit's grip frame sits the 3.84 units up, under the guard, where the main hand is.
- **Rose Blades:** the comb is seven petals lapped brow to nape, leaning back and rolled to alternate sides so it shows from
  in front, enamelled in crimson (make a) or the company's blue (make b); make c has a crimson crest instead.
- **The flamberge** snakes (a few waves, narrowing to the point); the Cadets' kriegsmesser has a straight back and a
  rippled edge; the Knights' guards are thorns.
- Triangle budgets (near < 4500, far < 2600, tiny < 1600) all hold, the heaviest being the Knights and Lancers.

Not built: the Cragfolk. The Hollow's fire is the game's to draw (rule 16): nothing of it is modelled but the seams, slits
and thorns.

Open, the owner's call: more foot lines; the Cragfolk.

## Qadir (kits, common lines and noble powder companies in game)

Twenty troop looks use `Data/meshes/qadir.bin`, including the Rimal, scholars and Fire Tower crew. Run
`tools/gltf/blockbench/export_qadir_kits.js` through Blockbench MCP to rebuild the pack. Powder Cadets, Powder
Provosts and Proofmasters keep the Household foot ids and draw a mace after one, two or three shots. Wall Runners and
Pot Throwers now carry fire pots. Qadir castles have one noble choice on foot. The castle recruits and AI households
use the ranged company role. Retired troop ids use the usual `was` aliases. The Burning Falcon order and original mage
progression remain.

In game (2026-12-12): a ball goes through any shield or testudo (it damages the shield and hits the man; open ranks can
still slip it); flash, smoke, tracer and a muzzle-loading pose; shot run `IRONFIELD_SHOTS_FROM=gunpowder`. The Fire Tower is
off the tree and bought in Qadir's towns (3000 crowns, one a town every 30 days, `Campaign/GreatBeast.cs`); AI lords no
longer field it.

Said by the owner (2026-12-11):

- The Collegium is an **academic, scientific faction**: science is one of their main weapons.
- The common tree **focuses on throwers of fire pots**: the infantry, archer and camel-rider lines reach tier III, and the
  **fire-pot throwers are the one line that reaches IV**. The infantry, archer and camel-rider lines **carry no fire
  pots**: pots belong to the fire-pot line alone.
- The noble tree is **neither cavalry nor fire-pot throwers**: they have discovered **gunpowder** and use it very, very
  rarely, because of the cost. It is a **single line**.
- The **Great Beast** (today's Fire Tower, a crewed platform on a pack beast) is a **rare recruit**, bought with a massive
  chunk of cash, and **sold only in Qadir's towns**.

### The tree (proposed in chat 2026-12-11; the owner went on to the look with no changes)

| Line | Tiers | Troops | Job |
|---|---|---|---|
| Recruit | I | Canal Levy | spear and round shield; branches into four lines |
| Infantry | II-III | Gate Foot, Canal Wardens | hold the line the pots work behind |
| Archers | II-III | Slingers, Tower Archers | cheap range |
| Camel riders | II-III | Camel Scouts, Caravan Riders | fast flank and screen |
| Fire pots | II-IV | Wall Runners, Pot Throwers, Fire Throwers | the army's weapon, the one line to IV |
| Gunners (noble) | III-V | Powder Cadets, Powder Provosts, Proofmasters | tiny companies, a few shots, then a sidearm |
| Rare recruit | | Fire Tower (the Great Beast) | off the tree, bought only in Qadir towns |

All but the gunners keep the names and ids they have today (saves hold). Numbers, mine, to tune with the balance report
once built:

- Fire-pot line: throws pots from tier II; 3 / 4 / 5 pots, then a
  knife. Proposed for IV, a doctrine "Glassfire": on order, every pot at once along a line, a wall of fire.
- Gunners: muster 4, so companies of about 14 / 12 / 11 men at III / IV / V (a foot company is 66 places; a man takes
  tier weight 1.15 / 1.3 / 1.45 times his muster); about 150 / 240 / 370 a man (the Eyries' nobles are 120 / 180 / 270);
  1 / 2 / 3 shots each, then a sidearm (the arrows-then-blade swap built for the Eyries, `UnitType.Blade`). A shot is flat,
  armour-breaking and loud. A castle's noble pool is already small (12 men, 3 more every 3 days). The Household foot ids
  (`ghulam_foot`, `faris_foot`, `mamluk_foot`) are already III-V and can carry them.
- Great Beast: a new `rare` stock, one at a time in each Qadir town that sells it, priced in the thousands of crowns (a
  campaign starts with 300), no promotion path. It keeps the name Fire Tower unless the owner prefers Great Beast.
- Cut: every tier IV and above outside the pot line and the gunners (Glass Guard, Maul Wrights, Awl Javelins, Horn Bows,
  Camel Lancers, the Household horse, the Falcon troops, all of V and VI). The mages keep their line for now (to retier
  III-V) and the Rimal (I-III) come later.
- Open rules, not answered (each optional): rain shortens blazes (the old Glassfire counter: weather exists, the blaze
  ignores it); camels scare horses (a counter to cavalry such as the Eyries, the pot line's weak side); a gunshot shocks
  the morale of men near its target.

### Qadir's look (my decision, for the owner to judge)

The **ring** is Qadir's shape (Brevon's is the bell, Skar's the tusk, the Eyries' the wing, Vespra's the petal): the thin
brass hoop of an astrolabe or armillary sphere. A hoop round the helm, round goggles, round shields engraved in rings, ring
pommels and ring buckles. It comes from the lore's instruments (astrolabe, lens, water clock) and is round and thin where the
others flare, spike, sweep and curl. The silhouette is **tall and narrow**: long straight coats to the shin, high collars, a
wound turban or a conical helm, the rings as horizontal marks across it.

Palette, four materials and the army's colour only as sash and hem (the owner's rule, recorded in `TROOP_CUT.md` after an
orange and cyan version was rejected; Qadir's own colour is ochre):

- **ink**: near-black blue wool, the college's coat; **ivory**: linen turbans, veils, undershirts, saddle cloths;
  **brass**: rings, buckles, tanks, lens frames, gun bands (duller and browner than Brevon's gold); **smoked glass**: dark
  lamellar and goggle lenses.
- Never: gold (Brevon's nobles), red (Vespra), feathers or falcons (the Eyries), bone or tusks (Skar), crescents, domes,
  minarets or arches (the mosque look the owner rejected: the Collegium has no temples, `TOWN3D.md`). Rule 6a: ink always has an ivory edge (collar, cuffs, hem piping)
  or a brass rim, and glass lamellar is rimmed in brass, so none of it vanishes into the dark.

Rank reads (rule 3) as linen, then wool, then glass, then brass, and as **rings on the head: none at I and II, one at III,
two at IV, three at V**, the same on every line. A gunner's rank also reads in his gun: one, two or three barrels, the
number of shots he has. The pots grow too: clay at II, glazed at III, glass flasks at IV (what burns inside is drawn by
the game).

Weapons, each its own (`Data/weapons.json` already has Qadir's `qadir_scimitar`, `qadir_spear`, `qadir_mace` and
`qadir_lance`): the scimitar for the foot, its stopper pommel swapped for the ring pommel (`pommel_ring`, which exists); a
short bow with brass-tipped horn limbs; spears bound in brass rings; pots; the **gonne**, a clockwork wheel-lock whose brass
wheel on the flank is a ring (and a clock-made gun is why it costs so much); the flanged mace (`qadir_mace`) as the gunners'
sidearm, an officer's weapon (not the tabarzin: the Eyries' axe already wears that head).

| Troop | Look |
|---|---|
| Canal Levy | ivory head-cloth wound once with a tail, undyed linen shirt under a short ink vest, ochre sash, a coil of rope and a waterskin, a plain round buckler with one painted ring, short spear |
| Gate Foot | tall wound ivory turban, ink padded coat to the knee, buttoned to a high collar piped in ivory, ochre sash and hem, a brass-rimmed round shield engraved in rings with the company's arms in its middle, ring-pommelled scimitar |
| Canal Wardens | as Gate Foot with one ring on the turban and a smoked-glass lamellar cuirass over the coat rimmed in brass; the shield engraved like an astrolabe, with a pointer |
| Slingers | ivory veil-hood, short ink coat with the sleeves rolled, a sling and a pouch of glass shot, no ring |
| Tower Archers | ivory turban with one ring, long ink coat slit at the sides, a quiver at the hip, a horn bow tipped in brass |
| Camel Scouts | ivory veil-turban, ink riding coat to the thigh, a buckler on the saddle, spear; the camel in an ivory cloth with an ochre hem and a ring pattern |
| Caravan Riders | as Scouts with one ring and a glass-lamellar yoke over the shoulders; the camel's cloth with a brass-ringed saddle bow |
| Wall Runners | ivory head-cloth with goggles pushed up on the brow, a leather apron over an ink shirt, thick gloves, a bandolier of three clay pots, one in hand with a smoking wick, ochre sash |
| Pot Throwers | goggles down (two round lenses), ivory hood with one ring, a studded leather apron over a short ink coat, four glazed pots on a bandolier, gauntlets |
| Fire Throwers | a conical lens helm with a smoked-glass visor of two round lenses and two rings, a long fire coat (ink piped in ivory, scorched pale at the hem), five glass flasks hung from a ring bandolier, brass-clasped gauntlets |
| Powder Cadets | ivory cap-hood with one ring, long ink coat piped in ivory, a belt of numbered charge tubes, goggles, a one-barrel gonne, a flanged mace at the belt |
| Powder Provosts | a conical helm with an open face and two rings, a glass-lamellar cuirass over the coat, a two-barrel gonne, a powder-flask bandolier, mace |
| Proofmasters | black-iron half armour banded in brass, a tall helm crowned with three stacked rings (an armillary), an ivory mantle with the Collegium's ring seal, a three-barrel gonne with brass bands, mace |
| Fire Tower | the beast in an ivory cloth with an ochre hem and the ring pattern; the platform rebuilt as a **walking observatory**: a railed brass deck, racks of glass flasks along the rails, an armillary ring-mount on the front post holding a lens and a mirror, an ivory awning over the crew; driver and crew share one kit, the Fire Throwers' dress with three rings |

Camels keep the game's model and take their cloth and tack from the kit; own camel parts only if it reads badly in game. The
beast is `GreatRig` (`Puppet3D.Beasts.cs`: body, legs and head from the shared kit); its platform is `kit.Howdah`, to be
replaced. Heraldry stays the Qadir star and sun (`BannerPresets.cs` `QADIR STAR`, palette 5, ochre). Later, in the same pass:
the mages in ink robes with ivory hoods and rings by tier, and the Rimal in black goat-hair and undyed wool with ivory veils
and no brass or rings (rule 5: a subculture wears its own material).

Drawn by the game, not modelled (rules 11-16): blazes and the glow of flasks, the gun's flash and a smoke puff drifting with
the wind (new), the company's sash and hem colour, its arms in the shield's centre, lance banners.

Build notes:

- 13 kits (one a troop) plus the Fire Tower's platform: `qadir_levy`, `gatefoot`, `warden`, `slinger`, `archer`, `scout`,
  `rider`, `runner`, `potter`, `fire`, `cadet`, `provost`, `proofmaster`. Follow the Eyries: `gen_qadir*.js`,
  `preview_qadir.js`, `export_qadir_kits.js` writing `Data/meshes/qadir.bin`, three makes of every slot, three levels each,
  budgets 4500 / 2600 / 1600 triangles (`TroopKits` test), traits in `Mesh3D.Kits.cs`, a `look.kit` on each troop.
- The atlas has no free cell: borrow pixels with a new base colour in the exporter's `materials` (ink from `navy`, ivory from
  `white` or `linen`, brass from `golddk`, glass from `steeldk`, aprons from `leather`), as the Eyries' slate borrows plume.
- New in the game: a `gonne` weapon (flat, armour-breaking, long reload, no friendly fire; a recipe in `Data/weapons.json`
  draws as `made_<weapon>`; a kit never carries a weapon), a gunshot cue synthesised in `AudioSynth.cs`, a smoke puff.
- Order: the two hero pieces first, as Brevon's Oriflamme Knight and Stonewall Blade were: the **Fire Throwers** (the pots,
  goggles, lens helm) and the **Proofmasters** (the gun, the rings). Show the owner renders before the rest (rule 18).

### Before the kit pass, and what to clear

The placeholder tree (42 troops to tier VI, `docs/TROOPS.md`); fire pots (`firepot` with the `burns` tag,
`BattleThrown.cs`: a blaze 2.2 m wide for 5 s that hurts foes in it a fifth of the thrower's blow every half second and
costs them 2 morale each time, never his own side; rain does nothing yet); Fire Towers (`BattleCrew.cs`: a driver on a
900-life pack beast and two crew who throw their own pots); camels; the Collegium's four spells (fog, lightning, sunburst,
unweave). Qadir was drawn by the shared Blender kit (`Data/meshes/kit.bin`: ivory turbans, night-blue coats, smoked
glass lamellar, lens helm, mirror shield), with no models of its own. Gunpowder had no weapon, shot, sound or model.

Since 2026-12-12 the Falcon troops and the Order of the Burning Falcon (with its three forms) are cut, and the mages are
Star Students III, Star-readers IV, Astrologers V (who now hold unweave; Sages of the Sun cut). Check the kin links to Vespra and Skar when those trees change.


Built 2026-12-12: the old branches are gone from `Data/troops.json` (saves map them to the survivors), lords' lines and the
castle's noble horse follow the tree, mages are III-V (War-witches hold frenzy), the Order of the Red Rose is cut with its
troops and forms, and the Hollow Crown's commanders are Hollow Knights. Cragfolk: still not designed. Qadir is done; the one
note left is gunshot morale damage (`../BACKLOG.md`).

## Names

A name has style as well as function. Each branch has its own flavour (Brevon: foot are named like walls, sergeants
share the spur, nobles are gold).

## Looks

Every faction is completely unique in weapons and armour, so each reads as itself on the field.

## Open questions

- Knight subfactions: how many, and what the player does with them (hire, join, hunt alongside).

## Brinemere, as built (2026-12-12)

The realm rarely attacks; its citizens trade, the fighting is paid for, and only the noble houses take the field themselves.
Signature shape: the **scallop shell**. Names chosen by the model at the owner's word.

| Line | Tiers (troop ids) |
|---|---|
| Pikes | Signed Men I (`charter_watch`), Quay Pikes II (`arsenal_spears`), Breakwater Pikes III (`league_pikes`) |
| Pavise crossbows | Wharf Crossbows II (`militia_crossbows`), Galley Crossbows III (`league_crossbows`), Seawall Arbalests IV (`pavisiers`) |
| Guard | Toll Guard II (`canal_foot`), Shellback Guard III (`canal_guards`) |
| Light horse | Strand Riders II (`light_horse`), Tide Outriders III (`stradiots`): javelins, no charge |
| Noble houses | House Heirs III (`guild_ensigns`), House Wardens IV (`patrician_guard`), Harbour Wardens V (`senate_guard`) |
| Fenmen | Reed Slingers I (`fen_skirmishers`), Puntsmen II (`fen_spears`), Eel Wardens III (`marsh_spears`): reed cloaks, slings |

The Brinemen have no line of their own. The mages and the Lantern Company are unchanged. Cut troops live on as `was` aliases.
The Fenmen hold five western villages (Malbosc, Lagunetta, Clairvaux, Castelmare, Pellestrina) in both world files.


## Tarn, as built (2026-12-12)

The Chapter of Tarn declares war on no realm (`"peaceable": true` in factions.json); it hunts monsters and defends itself.
Look: grey and blackened iron, the pointed arch, lamps; the company's colour on every man's surcoat, saddlecloth or cape.

| Line | I | II | III | IV | V |
|---|---|---|---|---|---|
| Pikes | Novices | Pike Brothers | Pikewardens | Great Wardens (door shield slung) | |
| Lamps | Novices | Lamp Brothers | Lamplighters | | |
| Bows | Novices | Bow Brothers | Harpooners | | |
| Horse | Novices | Outriders | Trackers | | |
| Slayers (noble) | | | Sworn Slayers | Slayers | Grand Slayers (company banner on his back) |
| Chaplains (mages; game tiers 4-6) | | Choir Novices | Chaplains | Gravespeakers | Saints Militant |
| Pass-Wardens | Gate Watch | Pass Bills / Pass Bows | Gate Halberds / Canyon Arbalests | | |

Survivors keep their ids; cut troops alias to them with `was`. Sworn Slayers still train into the Sun Brothers, Sworn
Brothers and Hollow Squires (the knight order's troops are unchanged). Choir Novices have no kit yet. Models:
`tools/gltf/blockbench/gen_tarn_demo.js`, `gen_tarn_common.js` (studies) -> `gen_tarn_kit.js` -> `export_tarn_kits.js` ->
`Data/meshes/tarn.bin`. A kit's `BackStandard` flies the company's banner from the man's back.
Gotcha: a kit with no open helm needs `new(OpenHelms: "")`; `new()` leaves the strings null.

## Cragfolk and Saltmen, as built (2026-12-12)

Both are subcultures: one short line each, whose first troop also trains into the realm's shared lines. Both stop at IV.

| Line | I | II | III | IV |
|---|---|---|---|---|
| Cragfolk (Vespra): hired halberds | Crag Herdsmen | Hill Hirelings | Crag Halberdiers | The Old Company |
| Saltmen (Naryn): coast raiders | Salt Watch (foot) | Wreck Riders | Net Riders | Tide Reavers |

- Cragfolk: slashed, puffed cloth in the company's colour, plumed hats, better steel with rank; the Old Company carry the
  clan standard (the company's banner) under a ram's skull. Summit Wardens are cut (`was` on the Old Company).
- Saltmen: light riders, deliberately not heavy cavalry (Brevon's job): sealskin, shell, bone, harpoons; a shark-jaw helm
  at IV; their ponies carry nets and floats. The `ironclad` trait is gone. Salt Cataphracts are cut (`was` on Tide Reavers).
  Nets and dragging are looks only: the harpoon fights as a spear (II) or hooked lance (III-IV).

## The knight orders (names and looks agreed, modelled and in the game 2026-12-12)

The orders are the only way to tier VI for soldiers (licensed troops, `Campaign/Licences.cs`). Exceptions still in the data:
mages, Tarn's old Sun Templars and your own order's Masters (not yet decided). Ids are unchanged.

| Order (mark) | Realm shape | IV | V | VI |
|---|---|---|---|---|
| Order of the Pyre (flame) | Brevon, flame | Pyre Squires | Pyre Knights | Pyre Wardens |
| The Wolfsworn (white wolf) | Skar, fang | Pelt Thegns | Wolfsworn | Winter Wolves |
| The Far Wing (open wing) | Naryn, wing | Watchers | Farsight Bows | Albatross Riders |
| The Pearl Company (pearl in a shell) | Brinemere, scallop | Pearl Pikes | Pearl Guard | Nacre Knights |

Looks settled 2026-12-12 after three rounds with the user: plain harness read as "just plate knights" and high spectacle
(great wings, stacked wolf heads, horses for tier VI) lost believability. The level wanted: real armour whose own pieces
(pauldrons, crest, hem, cloak, shield badge) take the order's shape, all of it worn. The Lily and bell themes were
rejected; the first order is now the Order of the Pyre (blackened plate, ember flames). Only the Far Wing rides.
Pale stuffs: blued steel and white feathers (Far Wing), nacre (Pearl), black iron, bone and fur (Wolfsworn). Cloth takes
the army's colour. Pelt Thegns keep the great axe (a hand axe made them weaker than the troop they upgrade from).
Models: `tools/gltf/blockbench/gen_orders.js` -> `export_orders.js` -> `Data/meshes/order.bin` (look with
`preview_orders.js`); armour pieces `order_<kit>_coat/_helm/_shield` in `Data/gear.json`. Banners and marks
(`BannerPresets.OfOrder`: flame, white wolf, spread wings, pearl shell), map figures (an order's army is led by its best man,
on foot if foot, with three followers; `MapScreen.UpdateBearers`) and a chapter house in the capital's town and castle street,
with its own CHAPTER sign (`tools/blender/town_orders.py`, `MapScreen.ChapterHouse`), are in. Pyre burns are orange, the Black
Flame's black (`BattleScreen.HollowFx.Scorched`).

### Order weapons and powers (2026-12-12, built)

| Order | IV weapon | V weapon | VI weapon | IV-V power | VI only |
|---|---|---|---|---|---|
| Pyre | mace, shield | flame-bladed sword, shield | flamberge, no shield | Burning blades (wounds keep burning, undead take double) | The pyre (enemy companies near lose heart) |
| Wolfsworn | bearded great axe | Skar great axe | bardiche | Beast-slayers (+60% on monsters, no fear of them) | Winter howl (first blows make a company waver) |
| Far Wing | recurve | horn bow | Naryn bow | Gallop-shot (steady from the saddle, +15% range) | Marking arrows (8 s: arrows bite a marked company harder) |
| Pearl Company | Brinemere pike | Brinemere sword, shield | Brinemere halberd | Paid in full | Pearl wall (arrow armour and no routing, neighbours too) |

Effects are in `Data/effects.json` (`scorch`, `vsDead`, `slayer`, `howl`, `range`, `mark`, `steady`, and the aura flags
`foes`, `once`); each troop names its own in `troops.json` `passives`. Test: `OrderPowers`. Pyre Knights (`arms` 80) and
Albatross Riders (`bowcraft` 100) carry typed skills so their new weapons still beat the tier below. Tuned on `--lab combat --matrix troops --basis cost` (3 seeds, so a rough read). Tier VI cost / typed skills: Pyre
Wardens 200 / arms 115; Winter Wolves 220 / arms 115; Nacre Knights 185 / arms 150; Albatross Riders 210 / arms 75,
riding 105, bowcraft 120. All four beat Senate Guard and Mamluk Foot (Nacre v Mamluk times out: neither side finishes).
Heavy horse (Oriflamme Knights, Valkyrie Lancers) still beats the Pyre and Wolves two-handers at any price or skill
tried (30% cheaper, arms 170): that is the weapon counter, left in place. Nacre Knights beat both; Albatross lose to
both. Kheshig horse archers beat all but the Albatross. Auto-resolve weights the new stats only through
`TraitWeight`.

## Decided 2026-12-12: bandits, your order, the main men (not built)

- **Bandits:** cut the outlaw tree (88 troops, many at V) to a common core (foot, bows, horse) and one signature line a
  region, about 25-30 troops, tiers I-IV with one special line at IV. Different through looted mismatched kit, dirty
  tactics, named bandit kings (own banner, a trophy) and local colour. The owner names the lines.
- **Your own order** (built 2026-12-12: realm screen, "DESIGN ITS LOOK"; `Campaign/OwnOrder.Design.cs`,
  `MapScreen.OrderDesign.cs`): you design its look at founding (name, banner, armour from the modelled pieces, one weapon, one power).
- **Main men** (built 2026-12-12: lords `SheetOf`, everyone else `Campaign.PersonFighter`; generated, none hand-written yet): no default "captain" template. Every lord, captain and leader is his own character: own skills, weapons,
  armour, body and face.
- **Bandit styling:** scavengers (peasant clothes under stolen realm armour, more and better loot at higher tiers); the
  shared mark is defaced heraldry (stolen shields and surcoats with the arms slashed or painted over); colours are earth
  (browns, greys, dirty linen) with one rag colour a bandit king, so bands can be told apart.

**Built 2026-12-12:** a brigand king has his own banner and rag colour (`Campaign.KingArms`/`RagOf`, `Unit.Rag`), and
beating him yourself yields his banner as a taken standard. Outlaws fight dirty (`Battle.Dirty`): +20% from the side or
behind, +25% on a reeling man. Local colour is the land's dye and its signature line.

### The bandit tree (agreed and built 2026-12-12)

25 troops; the cut ones live on as `was` aliases on the nearest survivor (old saves load). Code: `Campaign/Bandits.cs`
(`OutlawFoot`/`Bows`/`Horse`, `OutlawSignature`). Tarn's land has no line of its own and takes Brevon's.

| Common core | I | II | III |
|---|---|---|---|
| Foot | Cutthroats | Brigands | Marauders |
| Bows | (from Cutthroats) | Poachers | Forest Stalkers |
| Horse | (from Cutthroats) | Horse Thieves | Reiver Bows |

One signature line a realm, the only line there to reach IV:

| Realm | II | III | IV |
|---|---|---|---|
| Brevon | Deserters | Free Swords | Black Guard |
| Skarlands | Outlawed Karls | Wolfsheads | Bare-Sarks |
| Naryn | Lasso Men | Drag Riders | Bannerless Noyans |
| Vespra | Bravos | Knife Duellists | Masked Blades |
| Qadir | Dune Thieves | Camel Raiders | Salt-Road Lancers |
| Brinemere | Sea Rovers | Sea Corsairs | Dread Corsairs |

Every man draws his look from his sort's gear pool (`bandit_rags` I-II, `bandit_loot` III, `bandit_spoils` IV:
`tools/gltf/blockbench/gen_bandit_kit.js` through `export_bandit_kits.js`, written to `Data/meshes/bandit.bin`) and his
weapon from his troop's `arsenal`. The knotted rag on his arm takes the band's colour. Lost with the cut: the harpoon (no troop throws
it now) and the well-poisoners' javelin line.
