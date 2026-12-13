# Banners: design anything, fly it everywhere

Plan, 2026-12-01. **Nothing in BN0-BN8 is built.** Owner's brief: overhaul how banners work, with massive customization and much
more radical designs. The owner chose (2026-12-01): a free layer stack plus hand-painted pixels; the whole standard customisable
(not braziers, back banners or wagon standards); designs reach shields and tabards, the map and fiefs, each company, and
enemies and realms; special parts are earned and both sides field a real standard. No stat bonuses from parts.

## Where things stand (read from the code, not run)

| Piece | Today | Problem |
|---|---|---|
| Design | `Heraldry` (Style.cs) + indices on `CaptainState`; `BannerPicker.cs` | fixed slots: one field, one division, one charge, one border, one cut |
| 2D | `Kit.Banner`, `MiniBanner`, `Shield` redraw it a cell at a time, every frame | three drawers that can disagree; costly for anything complex |
| 3D flag | `Puppet3D.Banner` takes palette + charge | custom colours, division, border and cut are lost |
| 3D charges | 8 of 28 have a mesh (`MeshKit3D.Emblems`); the rest are swapped in `EmblemOf` | a sword, tower or axe draws as a bar, a rose or crown as a sun |
| The standard | `BattleBanner.cs`: your side only, a gold HUD pennant | no object in the world; a routing bearer keeps it up |
| Elsewhere | `Style.Sides[...]` read directly for the map, fiefs, report, K and event screens | your design is not shown |
| Saves | `SaveMeta` keeps arms, field, trim | card and title lose the rest |

## The core: one design, one picture

- **`BannerDesign`** (headless, plain fields, JSON): base cloth, up to 16 layers, the paint layer, and the standard's parts.
  - A layer: shape id, x, y, width, height, rotation, mirror, colour, second colour, opacity (four steps, dithered), clip to the
    layer below, repeat (grid, ring, row). Layers reorder, copy, hide and lock.
  - Paint: a 64x96 grid of palette indices, run-length coded in the save (0 = see-through).
- **`BannerPainter`** (headless) rasterises a design to 64x96 pixels, without antialiasing. Everything shows this one picture.
- **Shading** (`BannerShade.cs`): charges are raised (ink line, shadow, lit and shaded edge; only solid, unclipped, non-field layers) and the cloth is draped (folds, weave, turned edge, a sleeve when hung). `Flag(..., plain: true)` gives the flat colours for code that reads them (`Livery`, the minimap swatch).
- **Generated arms** (`BannerPresets.Draw`): a hand-picked colour scheme, a calm ground, one large charge (bare, in a roundel or under three stars) on a cloth that keeps it whole. Add a charge to `Beasts`/`Things` only if it reads as a bold shape at menu size.
- **`BannerAtlas`** (drawing) holds the pictures of the designs in use, found by a content hash, repainted only when one changes.
- Colours: 32 tinctures for picking, plus the realm's own ("REALM" follows whom you serve). Colour-blind mode marks sides
  by a hem band in the side's colour, so a free design can never hide whose flag it is.
- Randomness through `Rng.Mix`; nothing here touches the sim's dice. Designs stay out of `BattleOptions` logic: the sim never
  reads one. They ride along in `BattleOptions`/`Company` so a replay shows them.

## Rules

- Men stay readable by side: shields and tabards take the *picture*, the rest of the cloth keeps the side's palette.
- Anything in the field must read at 360 lines: a design is always tested at 12 px and at full size in the shots.
- Old saves load: a missing design is built from `Arms`/`BannerField`/... (`BannerDesign.From(Heraldry)`), and must look the same.
- No part gives a bonus. No flag colour is locked: only the special parts are earned.
- No test is weakened; replays stay exact (`ReplayExact`).

## Phases

**BN0. The core.** `BannerDesign`, `BannerPainter`, `From(Heraldry)`, save fields (`CaptainState.Design`, `CompanyRecord.Design`,
`SaveMeta`), `--banners out.png` (headless sheet: every shape, every cloth, presets, big and tiny).
Tests: same design paints the same bytes; save round trip; an old save's banner keeps its look; a damaged design is
clamped, never a crash. Also fixes: flagship by company id in both places, the camp preview's palette, RESET TO REALM keeping
the charge.

**BN1. On the field.** The flag's cloth samples the atlas in `unit3d.glsl` (a negative-UV branch beside the `PaintedTex` one, so men
and cloth share a draw call), more strips so it folds, real alpha-cut silhouettes. `Puppet3D.Banner` takes a design; so do
the flank pennon, the retinue pennon, falling flags and flags of unseen companies. The 2D puppet path too (Low quality).
Check `--bench-3d 1500` before and after: no more than 5% slower.

**BN2. The shapes.** About 150, as data (`Data/banners.txt`) over painted masks, in families: ordinaries and divisions (40), beasts
(lion, boar, wolf, stag, bear, raven, eagle, serpent, wyvern, horse, hound, fish), weapons and tools, crowns and buildings,
sun, moon and weather, plants, hands, eyes and bones, knots and runes, steppe hooks, emirate stars and tilework, league marks and
cogs, order signs, flames, drips, claw marks, splatter, letters and numerals. Beasts are hand-set pixel masks at 32x32 with
a second-colour mask (claws, tongue, eye). Original drawings only, no real state's or game's arms.

**BN3. The standard itself.** Cloth (14): gonfalon, great square, pennon, long pennon, swallowtail, fork, streamer, flame-edged,
scalloped, torn, double-tail, vertical nobori-like strip, triangle, windsock. Hanging: from the pole, from a crossbar, between
two poles. Pole (plain, bound, gilt, bone, black iron), finial (about 24: spear, ball, hand, sun, crescent, eagle, horse, boar, skull,
horns, antlers, crown, relic, lantern...), crossbar ends, cords and tassels, horse tails, ribbons, bells, hem (plain, fringe, tassels, dags, rings),
wear (new to battle-torn). Meshes authored in `tools/gltf/parts/props.mjs` to the MODELING.md contract. Cloth motion differs
by shape: a windsock fills, a gonfalon swings, long tails whip.

**BN4. The workshop.** A full screen that replaces `BannerPicker` (creator and camp): the standard large and live in the wind (the battle
puppet in a render target, as `CreatorStage`), a canvas you drag, scale and turn layers on, the layer list, the shape drawers as
pictures, the paint tools (brush, line, fill, mirror, erase, pick), undo and redo, a library of 20+ presets, your saved designs
(shared by all campaigns), copy and paste as a text code to share, RANDOMISE that composes by culture. Previews at
true field size, on a shield and on a tabard. A first-time player can take a preset and leave in two clicks.

**BN5. Companies.** Each company: FOLLOW MINE (the automatic variant, as now), VARY (your design with its own charge, colours and cut) or ITS
OWN (a full design). Opened from the company's detail, the camp and the encounter. Renown keeps its place: streamers and
the fringe are drawn over any design. Honours become visible cloth: a named battle's streamer carries its own colour and mark.

**BN6. Everyone and everywhere.** Realms, great houses, knight orders, brigand breeds, goblins and the dead get authored or composed designs
(`Data/banners.txt`, house designs seeded from the house id). Your founded realm takes yours. Every direct `Style.Sides[...]`
shield or flag on a screen goes through `Campaign.DesignOf(party | faction | house | company)`. Map: your party's flag, flags on
holds and fiefs (`World.Flag`), the siege field's flags, town streets, the encounter, the report, the title and save cards.
Shields and tabards in battle: the picture on a decal over `shield_*` and the surcoat (cut to its cloth, `EmitWorn`; since 2026-12-01 only men in a surcoat wear arms on the body, never bare armour, leather or the belt apron), in place of `EmblemOf`.

**BN7. The standards fight.** Both sides have a bearer in the world under the full-size standard, with a small guard.
- A bearer who runs, or dies, drops it; it lies on the ground as an object.
- Either side may lift a fallen standard: its own men raise it, an enemy who holds it and gets back to his line has captured it.
- Down: the side's men lose heart as now, for both sides. Captured: it cannot be raised again this battle.
- The AI's guard defends its own and its bold companies go for yours; `Grudge` lords more so.
- Auto-resolve: a capture chance from the forecast, so fought and skipped battles both bring trophies.
- Leaderless bands have a rag on a pole and lose nothing by it.
Battle numbers move, so: `--balance 4` and `--agree 4 5` before and after; the existing banner test grows, it is not replaced.

**BN8. Earned parts and trophies.** A captured standard hangs in the camp and the keep's hall, and is remembered: whose, where, who took it.
Choose to keep it (a piece of it can be sewn on: a strip, a ring, its finial), ransom it to its lord (gold and regard), burn it (a
deed, a feud), or give it to your liege. Yours lost: the enemy holds it, named in the realm screen, until you beat him or pay.
About 40 earned parts, each from one deed shown on its tile: wyvern wing and troll skull finials (The Wild), order
relics, the Black Flame's tattered cloth, titles (a crown only for a crown), legends, a siege's mural crown, 10/25/50 battles.

## Order and size

BN0 -> BN1 -> BN2 -> BN4 gives the player the whole of the designer on the field; that is the first point worth playing. Then BN3, BN5, BN6,
BN7, BN8. Each lands alone, with shots looked at. BN2, BN4 and BN7 are large, the rest middling.

## Risks

- **Offensive or hidden designs:** single player, local files only; a pasted code is decoded strictly and size-capped.
- **Instanced men** (`InstancedMesh3D`) share one palette row; a decal needs an atlas cell per instance. If `iMeta` has no
  room, tabards and shields draw theirs as dynamic quads near the camera and fall back to a mean colour far off.
- **Full set of shapes before the workshop** would be a long blind build: BN2 ships in two halves, 60 then the rest after BN4.

## As built (2026-12-01)

BN0-BN8 are built; `--selftest BannerDesigns`, `BannersInCampaign`, `StandardsFought`, `StandardDeeds`. Where it differs from the plan:

- The library is about 350 shapes (275 hand-set in `Data/banners.txt`, the rest ordinaries, patterns and letters made in code), 25 cloths.
- The standard's parts are built in code in `Puppet3D.Banners.cs` (finials are the shapes, cut out), not meshes in `props.mjs`.
- A company is FOLLOW MINE or has a whole design of its own; there is no separate VARY (edit from the variant).
- Cloth hangs from the pole or a crossbar; no two-pole banner, and the windsock does not fill as a solid.
- Only their footmen are sent for a fallen standard (`SendForStandard`). Yours raise it when one is near but never break off for it: men
  who broke off on their own set whole companies charging (see `UpdateHunt`).
- A standard is captured where it lies (2.5 s with no foe within 4 m, or your captain at once); it is not carried back to the line.
- Auto-resolve: one in five, from the battle's seed.
- No bonuses from any part. Soldiers' clothes keep the side's palette; only shield and tabard faces carry the picture.
- The workshop's shape drawer is by clicking; designs over 24 in the book are not kept.
- The pieces of a captured standard are parts opened by the first and third captures, not cut from that standard's own cloth. Earned
  parts not yet bound to every deed the plan named: the mural crown, 40 parts in all.
- The field's texture holds 128 banners at once; past that the one unseen longest is repainted.

- Hung views (screens): a flown design's charges, drawn toward the pole, are moved to the middle together and a little up (`BannerPainter.Upright`), so the tails and the narrower box do not cut them. Realm arms (`BannerPresets.OfPalette`) are kept whole on their cloth both flown and hung.
