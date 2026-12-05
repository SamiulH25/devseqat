# Battlefields: variety and consistency (BF0-BF8)

Owner's brief 2026-12-05: villages, hills, everything feels the same; the battle fields need more variety and more
consistency. BF0-BF5 and BF7 built (see "As built"); BF6 and BF8 open.

## What is wrong now

- One skeleton for every field: the same noise frequencies, calmed in the middle, with a rim 14-24 m high all round
  (`Terrain.RawHeight`).
- The fighting ground is empty: `Terrain.Core` bars trees and boulders from a central box about 100 x 180 m.
- Two woods flank the middle on nearly every field (`PlaceFoliage`).
- Roads, rivers, ridges and hedge fronts all run along X, parallel to the lines.
- One `FieldLayout` a field; they cannot be combined. Steppe, Tundra and Lists have none.
- Villages are at most 10 houses in a 60 x 26 m ellipse with a broken fence.
- The map gives only flags (kind, road near, river near, village near); directions are dropped.
- The seed mixes the hour and the enemy's id, so one spot is a different field each visit.

## Aims

1. **Variety:** two fields of one kind of country are told apart at a glance and played differently.
2. **True to the map:** the same spot is the same ground, with its road, river, woods and slopes lying as the map shows
   them, turned by the way the armies approach.
3. **Fair and sound:** every field passes the same checks: both sides can deploy, a way to each other exists, no side is
   handed the ground unless it chose it.

## Design

A field is built from four layers, described by a `FieldSpec` (headless data, kept in `TerrainParams` so replays carry it):

| Layer | Holds | Examples |
|---|---|---|
| Landform | the heights, one main form and maybe a minor one, at any angle | flat, rolling, valley, ridge, spur, plateau edge, slope, saddle, gully, terraces, dunes |
| Lines | polylines crossing the field | river, stream, road, crossroads, sunken lane, stone wall, hedge, ditch, dyke |
| Sites | placed groups that sit on the landform and face the lines | street village, green village, farmstead, mill, chapel, ruins, orchard, quarry, standing stones, abandoned camp |
| Cover | patches, allowed into the middle within limits | copse, wood edge, scrub, crops, boulder field, bog, snow drift |

- **Geography** comes from `Rng.Mix(world seed, map cell)`; weather, season and wetness stay as now.
- **Approach:** the field is rotated so each side comes from the way it marched; deployment stays at -Z / +Z, the land turns.
- **Choosing:** `Lands.All` lists, per kind of country, the weighted landforms, sites and cover it may use.
- **Checks** (run on every generated field, retry with the next sub-seed): flat enough ground to deploy both sides; a
  walkable way between them; open frontage at least a set share of the battle line; no house, wall or deep water in a
  deployment zone; height and cover difference between the halves within a limit, except for the chooser's edge.

## Phases

Each phase ends with `tools/check.sh` green, field images looked at, docs updated and a commit. Any change to generation
bumps `Terrain.Version` (old replays are then refused).

- **BF0 Look and measure.** `--fields out/ [ground] [seeds]`: headless top-down PNGs (height shading, ground kinds,
  features, deployment zones) and `fields.csv` (relief, cover share in the middle, open frontage, houses, difference
  between halves, likeness between seeds). Baseline of today's fields, plus a few in-battle shots. No game changes.
- **BF1 The field checks.** `TerrainChecks` with the rules above as one self-test over many seeds and every preset;
  record what today's generator fails.
- **BF2 FieldSpec and the builder.** Split generation into landform, lines, sites, cover; the 12 layouts become specs
  that give the same fields as now (checked by a height and ground checksum). Behaviour unchanged.
- **BF3 Landforms.** New forms at any angle and the rim replaced: horizon shaped by the landform, open on some sides,
  noise frequencies and strength set per kind of country. The empty `Core` box gives way to the checks.
- **BF4 Lines.** Rivers, roads, walls, hedges, lanes and ditches at any angle; bridges and fords placed for the armies'
  approach; pathing (`BattlePath`) and horse routes checked against each.
- **BF5 Sites.** Real villages (street, green, scattered) of 8-30 houses with lanes wide enough for companies, in the
  people's style (`Architecture`); farm, mill, chapel, ruins, orchard, quarry, stones. Streets and lanes must not trap men.
- **BF6 Cover and mix.** Per-country weighted tables in `Lands.All`; combinations (village on a stream below a ridge);
  rare features; season on the ground (snow, bare woods).
- **BF7 The map's truth.** Seed from the map cell; read road and river direction, slope, woods and nearby places from
  `WorldMap`; rotate by approach. Encounter backdrop, `GroundNote`, quick battle options and `IRONFIELD_LAYOUT` follow
  the spec. Same spot twice gives the same field (test).
- **BF8 The AI and balance.** The ground survey (`BattleGround.Places`) finds the new places without layout special
  cases; divisions use walls, lanes and gullies; `--grounds` and `--trace` runs per landform; auto-resolve's
  `GroundEdge` reads the spec; fix sides that win too often by ground.

## Order and risk

BF0-BF2 come first and change nothing the player sees. BF3-BF6 give the variety and can be judged one at a time. BF7
gives the map consistency. BF8 closes. The main risks are the AI and pathing around new obstacles (BF4, BF5) and frame
cost from more houses and cover (`--bench`, `render.txt`).

Sieges are out of scope: `SIEGES.md` owns the assault field; it should reuse the layers built here.

## Open questions

- May fields be uneven (one side clearly better off) when the map says so, or must they stay near even?
- Should the middle ever be blocked enough to force a fight through a gap, bridge or street?

## As built

**BF0-BF1 (2026-12-05).** `--fields` and `TerrainChecks` (frontage across the middle, blocked and slope of the two
deployment boxes, height gap, relief, cover, likeness of heights). Baseline over 13 grounds x 8 seeds at scale 1:

- Every field has a way across (98 m or more) and room to deploy. The old ground is too open rather than blocked.
- 28 of 104 break a rule: deployments on slopes over 0.45 (ridges, passes, knolls: Highlands up to 1.13), and 5 ridge
  fields with one side 6-10 m higher. `FieldsSound` holds these counts as a ceiling; BF3 should bring them to none.
- Images: ridges and passes lie dead straight on the axes, every road runs east-west across the middle, knolls are the
  same round bump, villages the same small oval, marsh rivers the same line.
- Cover in the middle averages 0-28%.

The two open questions are being built to these defaults until the owner says otherwise: a field may favour a side
moderately; the middle may be narrowed, but never to fewer than two ways through.

BF0's in-battle shots are left to BF3, the first phase that changes how a field looks.

**BF2-BF3 (2026-12-05).** Deviation: no separate identical-output refactor (BF2); it would have rewritten code BF3 changed
at once, so the layers are being split as each phase touches them. `TerrainForms.cs`: nine landforms (`Terrain.Form`, a
weighted list per ground, on their own stream) at slanted angles; the rolling noise is drawn out along a grain per field;
the rim is tall on some sides and nearly open on others; ridges and passes are tilted, passes wider; round hills capped to
a quarter of their radius; `ScatterMiddle` puts up to three copses, thickets or boulder heaps between the armies;
`EaseDeployments` wears down steep deployment ground and levels a gap over 5 m where nobody chose the field. No field of
the 104 breaks a rule (`FieldsSound` now demands it). `Terrain.Version` 3. Assaults keep their old ground. Ridge, pass,
two hills, fen and shore keep the Rolling form. Checked in the renderer (`IRONFIELD_GROUND=Highlands`, `Steppe`).

Full self-test before any terrain change: 17 of 391 already failing. After BF3 no new failures (`DesignedMap` fails alone
on the old code too).

**BF4 (2026-12-05).** `TerrainLines.cs`: the river turns up to 16 degrees; the road runs at any angle (across the river,
give or take 26 degrees, where there is one) and the bridge is found where the two really cross; hedge fields slant; new
dry-stone walls (`FeatureKind.Wall`, 1-3 short runs on open country, between the armies). A company line whose place
falls in the river now forms on the bank ahead (`DryAnchor`): before, an attacker could halt at the bridge for good.
`Terrain.Version` 4. Rule changed: solid things may stand within `MiddleDepth` (32 m) of the centre line; `Ground` and
`Layouts` check the deployment ground only. Left for later: sunken lanes, ditches, dykes, crossroads.

**BF5 (2026-12-05).** `TerrainSites.cs`: villages are strung along their street, ringed round a green or scattered crofts
(`Terrain.Plan`), 7-18 houses with lanes, yards and a broken boundary fence, on and along the road (which on a village
field keeps within 31 degrees of the battle line, or the village is cut off by the deployments); a house's drawn yaw is
carried in `Foliage.Dry`. Other open fields may have a farmstead, an orchard (settled country) or a ring of standing
stones (wild country). `Terrain.Version` 5. Checked in the renderer. Left for later: mill, chapel, ruins, quarry, camp.

**BF7 (2026-12-05).** `Campaign/FieldGeography.cs` (`WorldMap.FieldAt`): `TerrainParams.GroundSeed` comes from the world
seed and the 4-unit map square, so layout, land and houses are the same whenever you fight there (weather, wetness,
season and who holds it still change); `RoadBearing`, `RiverBearing` and `Uphill` turn the road, river and slope by the
approach (rounded to eighths, from you toward the foe). A river's turn is clamped to 23 degrees so it stays between the
armies. Only those lines turn: the rest of the land is the same from every side. Woods and nearby places are not yet
read from the map. Test `SameSpotSameField`. Assaults and quick battles are unchanged.

**BF8, first pass (2026-12-05).** `--grounds 12` against the old generator: choosers win 10-15 of 24 on every layout
(old: 7-15), battles run 109-166 s (old 111-192), one unfinished battle in all (Ridge; old had 6). Hedge fields slanted
by up to 0.25 rad left 4 of 24 unfinished, so the slant is 0.1 rad at most: why a company sticks on a steeper slant is
not yet traced. `Terrain.Version` 7.

**Audit fixes (2026-12-05).** A rendered audit rated the fields 4/10. Fixed: each layer draws from `Stream(seed, n)`
(`Rng.Mix`), as neighbouring `Random` seeds clustered (village plans were badly skewed); hill grounds also take open country,
so their landforms show; landforms stronger; a battlefield river has one water level in a levelled valley floor; sand and
dry earth are no longer tinted green; soft tundra snow; village houses in several builds with a barn and a well; menhirs,
rough drystone, leafy hedges; outskirts farm only on settled ground. Hedgerow fields keep gentler landforms and a village
one barn, or battles stuck. `--grounds 12`: 0 unfinished. Self-test: only the 17 old failures and `DesignedMap`.
`Terrain.Version` 9. Still weak: passes are hard to see (their sides lie out past the wide deployments).

Still open: BF6 (weighted tables in `Lands.All`, combined features, season on the ground); BF8's AI use of walls, gullies
and lanes, `GroundEdge` reading the new features, `--trace` per landform; mill, chapel, ruins, sunken lanes.

**Round 2 audit fixes.** `World.FieldDress.cs`: country cover and ground (drawing only); command view thins trunks with crowns and leaves bushes and hedges (their shadows were left behind); rivers meander more; thicker forest; taller twin hills. `Terrain.Version` 10. Ragged wood edges were tried and left battles unfinished.

**Round 3 audit fixes.** Terraces, dunes and gullies wander and break up; no spruce in dry lands, palms at oasis and desert, mud-brick houses there; red badlands; leafy bushes; coast grounds are shore or village; taller ridges (taller passes left battles stuck). `Terrain.Version` 11.

**Scenery overhaul (after round 4).** `World.Horizon.cs`: the land goes on past the edge into a skyline per country; `common.glsl` fog keeps it from washing white. Denser shorter grass, blade grain underfoot (no square flecks), flowers on stalks, irregular farm plots with furrows and hedge banks, village yards (beds, woodpiles, haystacks, barrels). Drawing only.

**Round 5 audit fixes.** The haze eases out over the field edge; far hills have two faces and snow; company-sized features in the open countries; crags on pass and twin-hill flanks. Lenient rating of the previous build: 7.2 (the one before it 6.85).

**Round 6 audit fixes.** Far land meets the field vertex for vertex; drifts of long grass, straw and bare earth; ridge, hill and pass flanks stony with pale crests. Lenient rating before these: 7.4.

**Field props.** `FieldProps3D.cs` and `Data/meshes/field_props.bin` (Blockbench): hedges and bushes of broken leafage, crags, outcrops and a few landmarks per country, set on the flanks since nothing in them is solid.

**Taller landforms.** Ridges, twin hills and passes are about half again as tall, with modelled crags on their flanks. `Terrain.Version` 12. `--grounds 12` leaves 3 of 288 unfinished (end-of-battle standoffs: an idle stand-in captain, or two horse no foot can catch), and the chooser edge on Ridge is 16 of 24.
