# War at sea (plan)

Owner's brief (2026-12-01): full naval combat, for the full release, of the kind Bannerlord's War Sails brought to its game.
Phase prefix **NV**. **Nothing is built.** The other release epic is [`UNKEPT.md`](UNKEPT.md).

**Started 2026-12-03** at the owner's call, ahead of the demo, on branch `naval` (worktree `.claude/worktrees/naval`, cut from
`combat-rework` at `a48148e7`). The code facts, the deck design and the phase code notes below were written that day against
that commit. Line numbers drift: check them with `docs/CODEMAP.md`.

The genre's parts are shared (wind, oars, rams, hooks, boarding, fleets, blockades). Ships, peoples, places, art and rules here are
Roven's own (`docs/LORE.md`); nothing is copied from another game.

## The target

1. **You command ships, and your own troops do the fighting** (owner, 2026-12-04). At sea your army is shared out among your
   ships. Each ship's fighting men are a mix of your troops, from whatever land companies, and take orders as **one**: the ship
   is the thing you command, not the companies. Ashore they are back in their own land companies. A ship's own crew are sailors
   who only drive her: never micromanaged, never fighting ashore, their health tied mostly, not wholly, to the ship's.
2. **The player commands a fleet and fights on a deck,** in the same battle and the same two views as on land.
3. **Sea fights do not all go the same way.** A published review of War Sails complains that its battles "all tend to follow the
   same tedious pattern" (volleys, then boarding) and end in a brawl where friend and foe are hard to tell apart
   ([TheSixthAxis](https://www.thesixthaxis.com/2026/01/13/mount-blade-2-bannerlord-war-sails-review/)); a hands-on preview also
   says they mostly came down to smash and board
   ([Wccftech](https://wccftech.com/mount-and-blade-ii-bannerlord-war-sails-preview-and-impressions/)). This is our main design risk.
4. **The sea matters to the war:** AI lords sail, ports starve, coasts burn, trade pays.

## Where things stand (read and run 2026-12-03)

### Campaign

| There | What it gives, or what is in the way |
|---|---|
| `Campaign/Ships.cs` | `Sail`, `Fare`, `CannotSail`, `Sailing`. `Party.Voyage` is a list of points walked at `Balance.ShipSpeed`; on arrival `GoTo(port)`. Only the player sails |
| `Campaign/WorldSea.cs`, `WorldDesigned.cs:375` | 27 lanes drawn in `world6.json`, 26 survive between 21 ports (`ShipTravel`). `PlanBySea` is private, caches a water grid, and returns just `[to]` when there is no way (so check `OverWater` too, as `DesignSeaLanes` does) |
| `Campaign.cs:360`, `:444`, `Skirmishes.cs:65` | A party with a `Voyage` only sails: no AI, no encounters, no skirmishes |
| `EventDirector.cs:26`, `:129`, `Remembered.cs:89` | Events are silent at sea |
| `CampaignActions.cs:11-13`, `Sites.cs:74` | Move, chase and go-to are refused while `Sailing`: free sailing must open these |
| `MapScreen.cs:449`, `:499`, `:893`, `:980` | Sound, camera and the ship drawn for your party only (`MapLife.Ship`) |
| `Rules.cs:93`, `:352`; `Companies.cs:122` | A company holds 66 places on foot, 48 mounted, mages 3 men. You have up to **11** companies (10 and the guard); AI parties 5 |
| `CampaignState.CurrentVersion` = 4 | New fields with defaults need no bump. Free sailing needs no new world data and no new map layout |

### Battle

| There | What it gives, or what is in the way |
|---|---|
| `Terrain.Height` (`Terrain.cs:555`) | Already adds `Wall.Lift(p)` on top of the baked ground: **a moving deck can be one more layer here**, and the sim, puppets, ragdolls, picking and camera follow without edits to their 80-odd call sites. Note the `IsFlat` early return: decks go before it, or `Battle.Empty` tests see none |
| `GroundAt`, `GroundDefAt`, `CoverAt`, `WaterDepth`, `PushOut` | The other terrain questions the sim asks (`BattlePath`, `BattleGround`, `BattleMove`, `BattleCombat`, `BattleSight`). Each must answer for a deck, or return the sea's value under it |
| `Unit.Lift`, `Battle.Apart` (`BattleAssault.cs:24`) | Men on different levels cannot strike each other: the same test can serve two hulls with no link |
| `BattleSiege.EnforceWall` (`:91`), called at `BattleMove.cs:91` | The edge rule's shape: compare with the position before the step, slide along the edge |
| `BattleGrid` (+-256 m), `MapRadius` (95 to about 230) | Room for the fleets. `MapRadius` is also where routers leave (`BattleAI.cs:39`) |
| `Battle.CheckEnd` (`Battle.cs:711`) | A side loses when no man is active and not routing. A routing man on a deck has nowhere to go: yielding needs its own rule |
| `Battle.Deploy`, `Reinforce`, `BattleOptions.Cap` = 400 by default | Ten crews of 66 pass that cap, and reinforcements walk on from the field's edge. At sea there are none: the cap must hold every crew |
| `Company.Mix`, `AddSquad` | A company can already spawn several troop types, largest stack first |
| `Units[0].Type` (about 50 uses in the sim), `Squad.Cavalry` (about 70) | **A whole company's behaviour is read from its first man.** A mixed crew would shoot, cast, brace and be targeted as its largest stack only. `CasterCompany` is such a test, and `Rules.Fits` and `BattleMerge` keep roles apart |
| `Unit.Home` (`Battle.Result`) | Results already count a man by the company he began in |
| `AddSquad`, `Spawn` (`Battle.cs:346`, `:401`) | A rider type always spawns mounted. I found **no way to field a company dismounted**; only the captain has `PlayerOnFoot` |
| `Weather` (`BattleTypes.cs:150`) | Hour, rain, fog, snow. No wind in the sim |
| `Replay.Frame` (`Replay.cs`) | Every order is recorded and replayed by hand; ship orders need the same, as a new nullable list (no version bump) |
| `Motion.Step` (`Motion.cs:60`) | Gait comes from the ground really covered: carried men would walk on the spot unless the carry is taken out |
| `Engines.cs`, `BattleEngines.cs` | Bolt and stone throwers with crews, aim marks and manning |
| `World.Ship` (`World.Water.cs`), `FieldLayout.Shore`, `AtSea` | A small ship model; a beach to land on |

**Baseline:** `--bench 650` (1316 men, 60 s, 16 cores): mean 1.38 ms a tick, p95 1.73. `ShipTravel` and `ReplayExact` pass.

**Neighbouring plans:** `COMBAT_SHAPE.md` (CS1-CS8) is not built. `SIEGES.md` has SE1-SE8 built and a rebuild in progress.
`FACTION_TREES.md` (planned) would change the troops that crew ships.

## Decisions taken in this plan

| Question | Decision | Why |
|---|---|---|
| Where do men on a ship live? | World positions. A vessel is a rigid body, and each tick its motion is applied to everything aboard | Ranks, targets, arrows and the grid keep working unchanged. Ship-local positions would touch every distance in the sim |
| How does anything know the deck's height? | A `Decks` layer on `Terrain`, asked by `Height` as `Wall` is | One change instead of a floor call at every site |
| The sea moves, and it counts | Swell heaves, pitches and rolls each hull in the sim; the deck is a tilted plane that changes every tick | Owner, 2026-12-04. Replaces the flat-deck rule |
| Where may a man walk? | Inside his hull's polygon, and across a *link* (plank, lashing, beach) | One rule, modelled on `EnforceWall`. Routes between ships are a search over the links, with no flow field |
| Names | The sim's class is `Vessel` (`World.Ship` is already a method). Sim files are `Battle*.cs` | `tools/check.sh` guards `Battle*.cs` as headless and deterministic |
| Land battles | No vessels: no new code path runs | `ReplayExact` and land results must not move |
| Scale | A ship is one command, at most 10 a side, set by the command cap. The war cog's hull is 37 x 13.4 m so 65 men fit with room to be boarded | Owner approved the cog's look and size, 2026-12-04; its castles stay, so raised decks and stairs are in scope |
| Crew | Sailors, the ship's own, who drive her without orders and do not do the fighting. Their health follows the hull's mostly, not wholly (arrows, fire and boarders can hurt the crew of a sound ship) | Owner, 2026-12-04 |
| Who you command | Ships. The fighting men aboard are a mix of your troops under one order | Owner, 2026-12-04 |
| Back ashore | Each man returns to his land company; losses, XP and named men's deeds count there (`Unit.Home`, as for folded companies) | Follows from the row above |
| Filling the ships | Shared out automatically, a balanced mix; the player may move men but never has to | No micromanagement |
| Record | A `ShipRecord` (name, hull, hp, story), not a `CompanyRecord`: a ship is not a land company | Owner, 2026-12-04 |
| Physics | Arcade: heading, speed, wind, oars, and a swell. No flooding simulation; a hull has hp and a list | Readable; deterministic |
| Hulls | Built in code from one `HullDef`, which gives both the deck polygon and the mesh | The picture and the walkable deck cannot disagree |
| Horses | Carried in the hold, never ridden at sea. They land with the men | |
| Ashore | Crews stay with their ships | Owner, 2026-12-04 |
| Company slots | Ships take none of your land company slots | Owner, 2026-12-04 |
| Passage for hire | Stays, for a company with no ships | |

## The carry: the part most likely to go wrong

Order in `Battle.Update`: sail the vessels, then carry, both **before `BuildGrid`**. Edges are enforced after `Move`, beside `EnforceWall`.

Everything aboard that holds a world position moves with the hull; every direction turns with it:

| Owner | Positions | Directions |
|---|---|---|
| `Unit` | `Pos`, `Slot`, `CastAim`, `DiedFrom`, `HitFrom` | `Vel`, `Wish`, `DodgeDir`, `LungeVel`, `Facing`, `Heading`, `ViewFacing` |
| `Squad` | `Anchor`, `FramePos`, `LastSeen`, `ReliefTo`, `CastAt`, `VolleyAim`, `RallyAt`, `FrontPos`, queued `OrderStep` points | `Front`, `FrameFront` |
| Others | stuck arrows, dropped standards (`BannerPos`), spell fields (`BattleAbilities`), engines (`Pos`, `Aim`, `Mark`, `Goal`), ring places (`BattleRing`) | engine `Front` |

This table is a starting list, not a proven one.

- One `Carry(Vessel)` method does all of it. A test (`CarryKnowsEveryPoint`) lists every `Vector2`/`Vector3` field of `Unit`, `Squad` and
  `Engine` by reflection and fails on one that is neither carried nor listed as exempt, so a later field cannot be forgotten.
- `Vel` stays deck-relative. Blows and lances then use relative speed for free; anything crossing between hulls (arrows, a man
  boarding) must add or remove the hull's velocity.
- `Motion` is given the carry and takes it out of `moved`.
- Flow fields (`BattlePath`) and `BattleGround` places are fixed in the world: neither runs in a sea battle.

## The moving sea (owner, 2026-12-04)

- **One wave function** of place, time and weather, with no state, drawn from the battle's seed. The sim and the water shader
  use the same numbers, so what you see is what you fight on, and replays stay exact.
- A hull samples it at a few points for heave, pitch and roll, smoothed by its size. `Terrain.Decks` returns the height of that
  tilted plane (and of the castles above it), so puppets, arrows, ragdolls, picking and the high-ground bonus
  (`BattleCombat.cs:675`) follow without changes. The carry stays flat: positions are 2D.
- What it does to the fight, with sea state from calm to storm:
  - men uphill of a foe on a rolling deck have the edge (the existing high-ground rule);
  - a heavy roll staggers men, less for sea legs and drill; shield walls loosen;
  - a man staggered or knocked back at a gate or low rail may go overboard;
  - bows and engines scatter more, worst at the top of the roll (as `Weather.Spread`);
  - planks and boarding bridges are harder to land, shift, and can break loose.
- First person and the close camera need a setting to damp the roll.
- Calm water must stay a fair fight: nobody goes over the side from swell alone.

## NV0. The spike: go or no-go

Two vessels on a moving sea, each of 65 men, hand-steered, with a plank between them. Quick and rough; kept only if it passes.

1. `BattleHulls.cs`: `Vessel` (position, heading, velocity, turn rate, hull polygon, deck height). Two hulls in code, no data file yet.
2. `Terrain.Decks`: `Height`, then the other terrain questions above, answer for a deck. Check that `World` does not bake decks into the ground mesh.
3. The wave function and each hull riding it (heave, pitch, roll), with a calm and a rough setting.
4. `BattleDecks.cs`: `CarryAll`, `EnforceDecks`, one plank link, `Apart` extended to unlinked hulls. A man pushed over the side is lost.
5. `Battle.AddVessel`, a mixed group of troops put aboard it under one order, riders spawned on foot.
6. Hand steering for the test: heading and speed set directly (no wind, no HUD orders beyond a debug key).
7. Draw: a plain deck mesh and water moved each frame, men on it, `Motion` told of the carry.
8. Tests `DecksHold`, `DeckRanksKeep`, `CarryKnowsEveryPoint`, `SeaReplayExact` (`Tests/NavalTests.cs`); a `--bench` fleet mode; shots `IRONFIELD_SHOTS_FROM=sea`.

**Go only if all hold:**
- In a rough sea a company can still form and fight; over 20 seeds the swell tilts a fight without deciding it on its own, and
  in a calm nobody goes over the side from the swell.
- No man leaves a hull except by a link or by being thrown, over 20 seeds.
- A formed company keeps its ranks while the vessel turns at full rate (mean rank error within 1.5x of the same company on land).
- `ReplayExact` holds with vessels; every land battle ends exactly as before.
- 10 vessels and 650 men a side cost no more than 1.3x the land baseline (mean 1.8 ms a tick on the machine above).
- A deck brawl is readable in shots: you can tell whose men are whose.

If the last fails, try wider hulls and fewer men a ship (40) first. If the first or second fails, **stop and bring it to the owner**:
the fallback is ships that fight moored (the deck freezes when hooks land).

### NV0 result (2026-12-04): built; cost is just over the limit

Code: `BattleHulls.cs` (`Sea`, `Vessel`, `Plank`), `BattleDecks.cs` (carry, edges, heel, `SeaSpike`), `BattleScreen.Sea.cs`
(placeholder drawing), `Tests/NavalTests.cs`.

| Go test | Result |
|---|---|
| Rough sea: companies fight, swell does not decide it | Pass. 20 seeds: dead 43 calm, 52 rough; 11.6 overboard a fight, 3.0 of them from swell alone; 31 board; no swell losses in calm |
| No man leaves a hull except by link or being thrown | Pass |
| Ranks hold in a full-rate turn | Pass |
| Replay | Partly. A sea fight repeats exactly from its seed and land replays are unchanged; hand steering is not recorded yet |
| 10 hulls and 650 men a side within 1.8 ms a tick | **Miss:** 1.93-1.95 ms (`--bench --fleet`, 16 cores). `think` is 1.15 of it |
| Readable in shots | Pass (`IRONFIELD_SHOTS_FROM=sea`) |

Rules as built: bulwarks hold every man except through the 3.2 m gate or off the plank, where a staggered man is lost. A roll
past 0.07 rise per metre can stagger and slide a man (`HeelRate`, less by tier). Bows scatter with the tilt (`DeckSpread`).

Found, not fixed:
- **Side bias:** in the mirror sea fight the second side is ahead about 16 of 20, calm or rough. On land a mirror fight also
  favours one side about 3 to 1, here the company added first. Found in NV1 (below).
- Not built: steering from the keyboard (tests and bench set `Speed`/`Turn`), and so no way to start a sea fight in the game;
  loosening shield walls; the carry of arrows, standards, spell fields, engines and ring places; real hulls and water.

## NV1. Ships that sail

- `Data/ships.json` and `HullDef` (a registry with `Validate`, as `Engines`): hull, crew, oars, sail, draft, hold, engine mounts, upgrades.
- `BattleSail.cs`: wind (new fields on `Weather`: direction and strength; slow shifts from the battle's `rng`), sail trim,
  oars that tire the rowers, turning, leeway, shoals by draft, hull against hull and shore.
- `BattleDecks.cs` finished: links, men overboard. A man in mail sinks; a light man swims and may be pulled out, and a
  named man overboard uses the rescue that exists (`BattleRescue.cs`).
- Ways across: a search over the links for a company's route (in place of `Via`).
- A sea field: `TerrainParams.OpenSea`, `Coastal` (shoals and a shore), `Estuary` (a narrow channel), `Harbour` (a mole and quays).
- `BattleOptions.Fleets` (serialised into replays); `Replay.Frame.ShipOrders`, recorded and played back.
- No reinforcements and no `MapRadius` rout at sea; the cap holds every crew.
- A table here of every system in `Battle.Update`, each marked "runs", "off" or "changed" aboard.
- Tests: `DecksHold`, `ShipsSail`, `SeaReplayExact`.

## NV1b. The mixed deck

The men aboard one ship are one `Squad` of mixed troops, each with `Unit.Home` set to his land company.

One company, several kinds of man. Needed before NV2.

- `Squad` answers by what its men are, not by its first man: `Shooters`, `Casters`, `Melee` and shield counts, refreshed in
  `UpdateSquad`. Every `Units[0].Type` use is gone through and marked "any man will do", "ask the part" or "off at sea".
- Land companies are one role each, so they must answer exactly as before (`ReplayExact`, `--selftest`).
- Aboard, one order, parts act by kind: melee take the rails and the planks, shooters hold the high deck and shoot until
  boarded, a mage stands with the shooters and casts by the rules that exist. Board sends the melee; shooters and mage stay aboard
  and join only if their own deck is boarded or the fight is nearly won.
- The card shows the crew's make-up. Morale, banner, sergeant and rout are the ship's.
- Tests: `MixedCrewFights` (the shooters shoot, the mage casts, the melee boards), `LandCompaniesUnchanged`.

## NV2. How a sea fight is decided

Six ways to win, each with an answer. Every people's fleet is good at two.

| Way | How | What answers it |
|---|---|---|
| **Board** | Hooks, then planks; take the stern and the colours come down | Cut the hooks, a higher deck, push off |
| **Ram** | Speed and angle; a glancing pass shears oars | Turn bow-on, stay under way, fend off |
| **Shoot** | Bows and engines; rake a ship from the stern | Close fast, mantlets, the wind gauge |
| **Burn** | Fire-pots and pitch; fire spreads along lashed ships | The crew fights the fire by itself (slower while fighting), cut loose, rain |
| **Lash** | Bind your ships into one floating field and fight as on land | Fire, or leave them there and take the prize they guard |
| **Outsail** | Hold the wind, draw them over shoals, run for the edge | Faster hulls, fight in narrow water |

Rules that keep it from being one long brawl:
- **A ship is won by its colours, not by its last man.** The crew yields when the stern castle is held and its nerve is gone. Morale
  uses `UpdateMorale`, with a ship's state as a term.
- **The crew runs itself.** It rows, works the sail and fights fires without orders. The trade is automatic: men who are fighting or
   dead are not rowing, so a ship in a melee or short of men is slow.
- **Planks are narrow** (3-4 men abreast), so a third ship on the far side is worth more than more men on one.
- **Aftermath lives in the fight:** a drifting wreck is an obstacle, a taken ship can be re-crewed and used the same battle, and a beaten
  captain may run.

Target, checked over 40 AI battles with mixed fleets: no one way decides more than half; median length 4-7 minutes; at least a
quarter end with a ship escaping or striking her colours before the decks are empty.

**Code:** `BattleBoarding.cs` (hooks, planks, colours), `BattleRam.cs`, `BattleFire.cs`; `UpdateMorale` gets the vessel's state;
`CheckEnd` gets a sea rule (struck colours, escape) before the land one; `BattleResult` reports vessels. Engines mount on hulls and ride the carry.

## NV3. The AI at sea

- The **helm**: a fleet line, wind gauge, ram approach, avoiding friends and shoals, pushing off when losing.
- The **fleet general**: picks one of the six ways from its hulls, wind, numbers and people, and may change its mind once.
- The **crew**: boarders by grade (rabble rush, veterans cross as a shield wall), defenders form at the planks. Reuses `BattleTactics` grades.
- **Never stuck:** a ship lashed to a dead fight frees itself within 10 s. Test `ShipsComeFree`; trace by `--trace` extended to hulls.

**Code:** `Battle.Update` calls a sea general in place of `General` and `UpdateDivisions`. Land-only systems that must not run
aboard: `BattlePath` flow fields, the `BattleGround` survey, cavalry AI, ambush sight; `BattleRing` places unless carried.

## NV1 to NV3 as built (2026-12-04)

Headless on their own (NV4 puts them in the game). Run one with `--naval [n]` (random AI fleets) or
`--trace out <seed> 0 0 Sea` (hulls, planks and men from above).

**Code:** `Data/ships.json` + `Hulls.cs` (16 hulls), `BattleSail.cs` (specs, wind, helm movement, fields, `OrderShip`),
`BattleBoarding.cs` (grapples, planks, cutting free, overboard, colours, taking over decks), `BattleRam.cs`, `BattleFire.cs`
(fire, sinking, engines, raking, morale), `BattleSeaAI.cs` (fleet general, helm, crew posts, never stuck, results),
`BalanceNaval.cs`, `BattleTrace.Sea.cs`.

**How to use it:** `BattleOptions.Naval` (a `NavalSpec`: field, swell, ships with hull, place and men) with two empty armies.
Wind is `Weather.Wind`/`WindDir`. `Battle.OrderShip` gives a ship `Move`, `Ram`, `Board`, `Lash`, `Shoot`, `Burn`, `Flee`
or `Hold`; orders are recorded in replays (`Replay.Frame.ShipOrders`).

**Rules:**
- A ship's sailors are a number (`Vessel.Crew`), never men on deck. Hull damage, arrows and fire cost sailors; fewer sailors
  mean slower oars and weaker fire fighting. Oars also slow while the deck is fought over.
- Colours come down when the boarders hold the stern and the defenders are outmatched or shaken, or none stand. A beaten
  fleet's ships strike. A taken ship gets some sailors from a ship lashed to her and can be sailed.
- A company whose ship is lost takes over an unmanned deck of its side that it stands on.
- A man overboard in cloth or leather is pulled out if a friendly hull is near; in mail, scale or plate he drowns.
- A deck's morale falls at 0.35 of the land rate (nowhere to run), plus fire, sinking and a holed hull.
- Ten minutes ends the fight; the side with more men standing wins.

| System in `Battle.Update` | At sea |
|---|---|
| `General`, `UpdateDivisions` | off (the sea general, `SeaGeneral`, instead) |
| Siege, reinforcements, rings, called horse, resupply, `UpdatePath`, urge | off |
| `MapRadius` rout | off (a ship escapes at `SeaRadius`) |
| `CheckEnd` | changed: time limit, beaten ships strike |
| `Via` | changed: a search over planks |
| Morale, shooting | changed: ship state; target ship's way led, sailors hit |
| Think, move, melee, arrows, abilities, sight, effects | runs |

**Measured** (`--naval 120`, AI against AI):

| Target | Result |
|---|---|
| No way decides more than half | Pass: board 46%, shoot 33%, outsail 10%, burn 8%, ram 1% |
| A quarter or more end with a ship struck or escaped | Pass: 90% |
| Median length 4-7 minutes | **Miss: 3.3 minutes**; about 1 in 9 reaches the 10 minute limit |
| 10 hulls, 650 men a side within 1.8 ms | Pass: 1.65 ms (`--bench --fleet`, 16 cores) |

Land battles trace line for line as before (`--trace`, seeds 5, 21, 77).

**The mirror-fight bias** (NV0): it follows which company was added first, not the side or hull (swapping creation order
swaps the winner). The likely cause is men being updated one after another, but that is not proven; it was left alone.
Random fleet fights come out 62 to 58.

**Left out or different from the plan above:**
- Sea fields are a `SeaField` enum with a depth function, not `TerrainParams`; no shore, mole or quay is drawn yet.
- Engines are an abstract count on the hull that shoots by itself; they are not crewed engines on the deck. No mantlets.
- A named man overboard follows the same rule as any man (the rescue needs the captain, who is not aboard until NV4).
- Hull upgrades wait for NV6. Spell fields, arrows in flight, standards and ring places are not carried with a hull.
- Ramming rarely decides a fight, and the AI almost never lashes its fleet together.
- The high-deck answer to boarding is only the existing high-ground rule; castles on decks are not built.

## NV4. Commanding and fighting

- **Command view:** ships are the pieces. Click sea: sail there. Click a foe: a small ring with RAM, BOARD, SHOOT, BURN, PASS CLOSE.
  Drag two of your own together: LASH. The wind is drawn on the water, and the arc you can shoot into on the sea.
- **Fight view:** you are on your deck. Take the helm (the use key) to steer and call the ram; leave it to fight, and your shipmaster sails on your
  last order. Man an engine with the code that exists. First across the plank gives your company heart.
- Divisions become **squadrons** with the same posts (van, wings, reserve), so nothing new is learned.
- Planning phase: draw up the fleet, draw up the line; the men are already shared out.
- Team colour on sails, shields on the rail, and a rim on men who stand on a foreign deck. This is the answer to "who is who".
- Quick battle gets SEA: field, wind, fleets. This is also the test bed for NV2 and NV3.

**Code:** `BattleScreen.Sea.cs`, `Hud.Sea.cs`; picking a deck uses `GroundPick`, which follows `Terrain.Height`; orders go
through `Replay`; keys in `Controls.cs`.

## NV4 as built (2026-12-04)

Play it: QUICK BATTLE, preset SEA FIGHT (or the SEA tab: waters, swell, wind, hull family, ships, men a ship).

**Code:** `BattleHelm.cs` (captain aboard, helm, first across, `PlaceShip`), `BattleScreen.SeaOrders.cs` (ship orders, the
ring, deployment, marks on the water), `Hud.Sea.cs` (ship plates, wind, ring and ship bar, sea minimap),
`QuickBattleConfig.Sea.cs` + `QuickBattleScreen.Sea.cs`. Test `SeaCaptain`; shots `IRONFIELD_SHOTS_FROM=sea`.

- From above, ships are the pieces (owner, 2026-12-04, after first play: selecting a ship picked her soldiers, and there was
  no clear way into a fight). Click a ship or her plate to choose her; none chosen means all. A chosen ship is ringed and has
  her own card; company badges, footprints and formation buttons are not shown.
- Right-click a foe: board her. The bar (BOARD, RAM, SHOOT, BURN, PASS CLOSE, HOLD, FLEE) changes how. Right-click water:
  sail there, keeping places. Right-click your own unchosen ship: lash to her.
- The fight opens in the command view, with the fleets 105 m apart.
- Second play (2026-12-04): ships circled alongside without hooking, so BOARD now steers straight in, hooks from 10 m and
  fends the hulls apart before the plank drops. A RAM that touches goes on to board. Rams hit from 1.5 m/s, about twice as
  hard, with a crash. The quick battle deals each troop type evenly over the ships, so every ship has bows; the ship card
  lists who is aboard.
- **You drive your flagship** (owner, 2026-12-04, third play: the order-only controls felt worse; settled by questions: drive
  the flagship, a key hooks on, weighty handling). Your captain sails the greatest ship of the side (most hull). The fight
  opens at its helm with a chase camera: W/S one notch faster or slower (down to backing), A/D turn, mouse looks, SPACE hooks on or
  cuts loose (not while foes hold the plank), hold LMB and the bows aboard loose at the point you look at (they hold their
  fire while you steer), 1/2/3 the other ships follow you / board the ship you look at / hold, F leads your people over a
  plank, or with none steps from helm to deck (F again takes the helm), TAB the command view. Left under way, she holds
  her course. Your flagship never hooks by herself while you steer; other ships still do on a BOARD order.
- Both hands on the oar: three in four arrows at the helmsman are turned (`HelmCover`).
- Hulls never stick: contact takes only the way that drives into the other hull.
- Code: `BattleHelm.cs` (`PlayerInput.Sail/Hook/Cross/Volley`, replayed), `BattleScreen.SeaSail.cs`, `Hud.DrawSailing`,
  `SeaOrder.Follow`. Tests `SeaCaptain`, `SeaHookAndCross`, `SeaBoards`. The earlier "stand at the stern and press E" helm
  is gone.
- No formations aboard (owner, 2026-12-04): a ship's people are never ranked, stand as a loose crowd (`Battle.Muster`), cross
  without a shield wall, and every melee man with a foe within 14 m on his own deck fights with the duel brain and the ring
  round a lone foe (`UseDuelAI`).
- Your ships take no orders from the AI, but their people post themselves: repel boarders, hold the plank, cross when the
  ship's order is board or lash.
- Deployment: right button places a ship, a drag turns her, behind the dashed line. Recorded in replays.
- From above the sails are furled to the yard; a man on a foreign deck is ringed in his side's colour.

**Feel pass** (owner, 2026-12-04, fourth play, with a War Sails video as inspiration only: control and play still felt
off; agreed order: motion and camera with ramming first, then one-key boarding, then a ship dial and target marker):

- Ships go 1.8 times and turn 1.35 times the `ships.json` figures (`Battle.SeaPace`, `SeaHandiness`), and gather way faster.
- The helm has notches (BACKING, STOPPED, SLOW, HALF, FULL): one press of W/S, one notch.
- Waves stand 1.6 times taller (`Sea.Swell`); the men's footing thresholds are scaled with them. Crests break white.
- Camera low off the starboard quarter, looking past the mast; field of view widens with speed; your own sail is furled.
- Wakes, bow spray, and on a ram foam, splinters, a camera jolt if it was your ship, and a banner (`BattleScreen.SeaFx.cs`).
- Rams: from 3 m/s closing, heavier hulls hit smaller ones harder, the struck ship lists (`Vessel.Jolt`), most of her men
  are thrown. The sim records each in `Battle.RamHits` for the screen.

Still to do from that agreement: one-key boarding; ship dial and target marker. After those: a manned ballista, ship models.

Squadrons, crewed deck engines, castle decks, shores and the steady camera came with the finishing pass below.

**Boarder and defender (owner, 2026-12-04).** Both crews used to charge. The ship whose hooks or ram caught the other is
the boarder (`Plank.By`, `Aggressor`): her people gather at the rail for `RailMuster` seconds, then go over. The caught ship
holds a line inboard of the plank (`Squad.HoldsRail`; how each man holds it is the deck brain below), and goes forward only when she has two men for each boarder. Your own
order to board makes your ship charge anyway. Test `SeaDefenderHolds`.

**The deck brain (owner, 2026-12-04: no land laws aboard).** A man aboard never runs the land AI: no ranks, company wits,
urges, charge closing or rings round a lone man (`Think` hands him to `ThinkDeck`, `BattleDeckAI.cs`; `Tactics`, `Close`,
`TipCompany` are off at sea). Blade to blade he still duels. What he does comes from his kit (`Battle.RoleOf`):
- *Shield*: first over the gangboards, `WaveGap` seconds a row; holds the far end until `Bridgehead` men are across, then
  hunts. Defending, stands at the head of each gangboard and steps no more than a pace out.
- *Reach* (past `LongReach`): crosses after the shields; defending, stands behind them and strikes past.
- *Blade*: crosses last; once across, goes past the front for bows and mages within 12 m.
- *Bow, mage*: never crosses while the fight is open (nearly won: they join). Stands along the far rail, shoots men on a
  gangboard first, then boarders, then the far deck; steps back from steel.
- *Broken*: makes for his own ship, or the end of the deck away from the enemy.
The order of crossing is `Unit.DeckRank` (`DealDeckRanks`). Crews are posted by the sea general (`CrewPosts`), so a test
with `NoAdmirals` has nobody sent across. Test `SeaDeckRoles`. Not done: no player order by kit; nobody swings by rope or
fights from a mast or castle.

**Heavy and committed (owner, 2026-12-04).** `Vessel.Heft` (by deck area) sets how fast a hull gathers and loses way
(`GatherWay`, `LoseWay`), how long the rudder takes to bite and come off (`Turn`), how long she skids (`Slip`), and who gives
way in a collision (`Shove`: way traded by weight, a blow off the middle swings her; a rammer is no longer stopped by
script). A ship sent to a point takes her way off early. Test `SeaWeight`.

**Boarding along the side (2026-12-04).** Grapples haul the caught hull abreast (out to the side, then along, swung to
lie parallel) before she is made fast; then gangboards are laid every `Plank.Width` where the sides lie close (`LaySide`), and
each man takes the nearest (`DeckVia`). Lashed hulls stop dead; carrying shared way through the lock raised fights that
ran out the clock, so it was left out. Test `SeaSideBoards`.

## NV5. The look and the sound

**Built (2026-12-04): sea water and sky.** The swell mesh (`BattleScreen.Sea.cs` `BuildSeaWater`) is drawn by the world's
water branch (`Shaders/world.glsl`), tagged by UV x = 4.9, and again in the men's depth pass; `World.DrawSky` draws the sky
and aims the sun shafts. Foam on crests comes from vertex alpha. Shots take the hour (and `,1` for rain) from
`IRONFIELD_WEATHER`, the water from `IRONFIELD_WATER`. The sky's far ranges also stand round the open sea.

**Style (owner, 2026-12-04):** chunky and heroic with a touch of fantasy: thick timber, big prows and figureheads, boarding
bridges. **Layout for boarding:** an open flat waist, a gate about 3.2 m wide in each bulwark where the plank or bridge falls,
stairs to any raised deck, clutter at the edges only. `gen_cog.js` (a Brevon war cog, hull 37 x 13.4 m, sized to stand a full 65 on the waist: waist 225 m², forecastle 70 m², sterncastle
97 m²) tries this. Its castles stand 2.3-2.7 m over the waist, so keeping them means raised decks and stairs in `Terrain.Decks`
(not in NV0, whose deck is one level).

**Boarding as it looks (2026-12-04):** `BattleScreen.Boarding.cs` (drawing and sound only; the sim lays the way across at once):
seven grapnels thrown a beat apart with their lines, gangboards swung up and slammed down in a ripple and arched over both
rails, spray and splinters, horn, cheer, shout and camera kick; `BoardingLift` raises a man on a board over the rails. The sim
adds only a knock to both hulls' list at the lash. Shots: `sea-hooks.png`, `sea-boards.png`, `sea-vault.png`.

**The wind and way (2026-12-04):** `Battle.TopSpeed` is the stronger of canvas and oars plus half the other (a longship in a
strong wind: about 55% faster running than beating), and a drawing sail gathers way up to twice as fast.

**Hull models and rig (2026-12-04, second pass: the owner found the first one bad; awaiting a verdict on this).**
`tools/gltf/blockbench/gen_ships.js` builds all 16 hulls of `Data/ships.json` in Blockbench: lofted planking with a pointed stem
and stern run on past the walkable deck, painted tiles (deck, strakes, tar, iron, rope, carving), baked shade, masts and rigging,
and each people's own fittings. It writes `Data/meshes/ships.bin`, `Data/meshes/ships_tex.png` (laid by `Shading.AddShipTiles`
into the painted atlas's free cells 104-127: keep those free) and `production/ships.bbmodel`. The deck outline is the sim's
(`Vessel.HalfAt`), so after changing a hull's size or the outline, run it again. Yards and sails are drawn live
(`BattleScreen.Sails.cs`): braced to the wind, filling and shaking with it, a lateen for the Qadir, a pennant down the wind;
the mast's place and height (7 + length x 0.12) must match the generator. Cost: about 21k triangles a ship, 3 ms CPU a frame for
6 ships; not measured on larger fleets. Brevon castles ride on posts with nobody on them (raised decks still need
`Terrain.Decks`). `gen_cog.js` and `gen_longship.js` are the older look tests.

- A hull generator with about 12 silhouettes a player can name at a glance, each people's own; sails carry the company's painted banner
  (`BannerPainter`), figureheads are earned parts.
- Water: wave field in the shader with a matching *visual* heave for ships, wake, foam at the ram, rain, spray, night lanterns.
- Damage you can read: torn sail, sheared oars, list, fire, sinking by the bow over about 20 s while men jump.
- Sound: oar drum, timber, hooks, ram, sail crack, sea beds by weather, a sea score.
- Shots: `IRONFIELD_SHOTS_FROM=sea`. Budget: 20 ships within the 3D budget of a siege (`--bench-3d`).

| Waters | Hulls | Good at |
|---|---|---|
| Skar (Fjordmen) | karve, longship, great drake | Lash, Board; may beach anywhere |
| Brevon (Bayfolk) | cog, castled cog, balinger | Shoot, Board from a high deck |
| Brinemere | lagoon barge, war galley, fire galley | Ram, Burn |
| Qadir (Marenites) | fast lateener, corsair galley, spice ship | Outsail, Ram |
| Naryn (Saltmen) | reed skiff, horse barge, salt galley | Shoot, Outsail; lands riders ready to ride |
| Vespra | river galley, hired crag-marines | Board, Shoot |
| Tarn | no fleet: pilgrim cogs and hired keels | Lash, Board |

**Code:** a hull mesh builder from `HullDef` (the `World` kit); water and wake in `Shaders/world.glsl` and `World.Water.cs`;
cues in `AudioSynth.World.cs`; scores in `Data/music/`.

**Bare screen at sea (owner, 2026-12-05: most of the UI should be diegetic or meta; sea battles first, clean with a hold
to see).** `Hud.Clean` (`Hud.Sea.cs`) hides every plate, card, list, bar and the minimap, and their click areas. What stays:
the order buttons while a ship is chosen, a ship's plate under the mouse, the helm's hook/board prompt, aim and wound marks,
order and ship cries, menus, planning and the pause box. State is read in the world: sails and wind streaks, fire, sinking,
stove-in planking by hull lost (`Scars3D`, `BattleScreen.Sea.cs`), men on deck, red screen edges under half health.
Holding INFO MODE (Alt) brings the whole HUD back; field command (Ctrl) does too. Land battles are unchanged. Shots
`sea-scars.png`, `sea-info.png`.

**Collisions (2026-12-05).** Every knock of timber is recorded by the sim (`Battle.SeaKnocks`, kinds Ram, Oars, Bump,
Ground, Lash) with its sound there (`Knocked`, `BattleRam.cs`; new cue `Scrape`, timber grinding). A bump or a grounding is
told at most every 1.2 s a hull; hulls at rest are silent. A hard bump rocks both hulls (a little, in the sim). The screen
answers each by kind (`KnockFelt`, `BattleScreen.SeaFx.cs`): fine spray, foam rings running out, planks and oar shafts that
tumble, splash down and float 6-11 s, camera kick on your own ship. Test `SeaKnocksHeard`; shots `sea-ram.png`,
`sea-ram-after.png`. Not done: no damage marks left on the hulls; shot striking water or hull is unchanged.

### Finishing NV0-NV5 (owner, 2026-12-05: "finish up to NV5")

Done 2026-12-05. Light-coated men also go over the side from a ship more than half sunk. Still not there: oars knocked off
stay on the hull model (only the broken shafts fly and float); no company or order uses a man's kit by choice; nobody
fights from a mast; the realms' fleets other than Brevon have no raised decks.

- [x] Sail devices (the company's arms), figureheads (her banner's finial), torn sails, night lanterns
- [x] List by damage, sinking by the bow (`Vessel.Ride`, test `SeaListsAndSinks`)
- [x] Oar drum (`Cue.OarStroke`), sail crack, open-sea bed by swell (`Bed.Swell`), sea score `battle_sea.json`
- [x] STEADY SEA VIEW setting; your named man caught at the rail (`ReachOver`); stuck arrows, spell fields and standards ride with the hull (test `SeaCatchesAndCarries`). Arrows in the air are not carried, which is right
- [x] Deck engines stand behind mantlets and loose only while manned (`BattleMounts.cs`; a man told off to each, `Unit.Gun`; yours winds twice as fast at the ship you face; mantlets turn 6 in 10 arrows; test `SeaEnginesNeedHands`). Balance after: Board 48%, Shoot 20%, Ram 15%
- [x] Brevon castles are walkable (`Vessel.Rise`, `foreCastle`/`aftCastle` in ships.json), broad stairs up to them (`Stairs3D`); gangboards only where decks are within 1.5 m (test `SeaCastlesStandHigh`)
- [x] Squadrons: post chosen ships VAN, LEFT WING, RIGHT WING or RESERVE (second row of the order bar; `BattleSquadrons.cs`, replayed; your own order clears the post; test `SeaSquadronsKeepPosts`)
- [x] Drawn shore, skerries, river banks, port town, quay, mole and beacon from `Battle.Depth`, built with the land battle's ground, trees and houses after flat facets and boxes were rejected (`BattleScreen.Coast.cs`; shots with `IRONFIELD_WATER=Coastal|Estuary|Harbour`)
- [x] The AI lashes its fleet more often (11 of 119 fleet choices, was 1; ramming decides 16%); 20 hulls: sim 2.7 ms a tick (`--bench --fleet`), drawing 6.6 ms a frame under xvfb after laying hulls across cores and culling those out of view (the game itself offers at most 12)

Not to be built: hull upgrades (NV6); a firing arc (the sim has none, the range circle is true); rail shields (the hull models carry them).

### Visual audit (2026-12-05, Sonnet auditor rated the stills 4/10; owner: "implement them all")

Before NV6. Tick when built, rendered, looked at and committed.

Contact: - [x] 1 hulls overlap (`Battle.Overlap`/`Unfoul`, test `SeaHullsStayApart`) - [x] 2 grapnels thin hemp and small hooks - [x] 9 oars drawn in game: row, run in, break (`BattleScreen.Oars.cs`)
- [x] 10 blood smaller at sea, stains ride the ship - [x] 11 leaps, sparks, splinters and splashes at the boards (no new man poses) - [x] 12 heavy timber, low white water, a lasting breach

Sea: - [x] 3 far clip, sheet and fog pushed out (`SeaFog`) - [x] 4 shores keep their colour in the same fog - [x] 5 crest foam in patches
(the glint bands are the sun's path and stay) - [x] 6 flecked waterline foam, broken wake
- [x] 18 deck lamps burn lower - [x] 19 three times the rain, and splashes - [x] 20 wind streaks and range rings only when info is held

Models: - [x] 13 castles planked to the floor with ports, stair handrails, turrets on the castled cog - [x] 14 a sail pattern a hull, wings on
the great drake - [x] 15 figureheads cut deep on a post (still the arms' silhouette, not a sculpted beast) - [x] 16 bolt ropes, reef points,
flapping torn cloth, ratlines - [x] 17 barrels, chests and spars along the sides (no rowers or steersman: that needs crew poses)

HUD and placing: - [x] 7 tags never over panels, wind word below the planning header (the "V" in DEPLOY was a misread) - [x] 8 `ClearBerth`
moves a ship fouling shore, mole or rock (test `SeaFleetsStartClear`) - [x] 21 order bar low on a bare screen, deploy camera frames both
fleets - [x] 24 helm camera keeps the captain in frame, smooth hurt edge

Shores: - [x] 22 jetties with steps, moored skiffs, cranes, folk, round bollards, rubble-footed mole, house sizes vary, wagons gone (the quay
face is still a straight line) - [x] 23 surf on shores and rocks, rocks and driftwood on the tide line, broken skerries with marram
(the trees are the land battles' own and unchanged)

### The audit loop (2026-12-05, owner: loop until the Sonnet audit gives 8/10): stopped short

The same prompt each round, rating the pre-audit stills (ORIGINAL) beside the current ones (NEW), 47 each.
The auditor was never told the target or earlier scores. Overall out of 10:

| round | original | new | commits |
|---|---|---|---|
| 1 | 4.5 | 4.8 | `daeca206`, `923ce0b4` and the round 1 work after it |
| 2 | 4.5 | 5.5 | `24ef6609` |
| 3 (committed as "round 3") | 3.8 | 4.5 | `f6dce909` |

Stopped: the same original stills scored 3.8 to 4.5 between runs, so the gain over them (+0.3, +1.0, +0.7) shows no climb, and 8
is not reachable by this kind of fix. **The ticks in the audit list above overstate what was done**: boarding, ramming,
night and the orders framing are not fixed. What the auditor still ranks worst, and what each needs:

- Boarding: men mid-leap, duels along the rail, falls overboard. New animation, and probably sim changes.
- Ramming and damage: the hull splitting, listing and flooding; splinters in place of cube spray.
- Ships: curved hulls, narrow stairs, less tiled decks. A remodel, not a parameter change.
- Crews: loose ranks, men at oars and sheets, clearer team colour.
- Smaller bugs: gaps in the team outlines, oar blades not reading, hard-edged dark shapes in the water,
  the harbour mole crowding the enemy cogs (check: may be perspective), ship tags over the HUD.

### The lenient rounds (2026-12-05)

The owner judged the auditor too harsh. The prompt now grades against a stylised indie game (7 = solid, 8 = very good), not AAA.
Both sets are scored on that scale each run, so these numbers do not compare with the harsh ones above; much of the rise is the scale.

| Run | Original | New |
|---|---|---|
| 1 | 7.0 | 7.5 |
| 2 (TIP box and deck view mis-staged) | 6.5 | 7.3 |
| 3 | 6.9 | 7.5 |

The target of 8 was **not reached**. Added across these rounds: men over the rail, higher leaps, ram spray, readable oar blades,
timber ship engines, moonlit hulls, team rings while boarding, wider surf, ringed outlines in command view, pale breach edges.
Still open per the auditor: murky night, melee sides hard to tell apart, noisy glitter in command view, weak ram impact, alike harbour houses.
Wind arrows and range arc showing only on hold-for-info is intended.
Shots and render scripts: `out/naval-audit/` (untracked).

## NV6. Your fleet on the map

- `ShipRecord` (name, hull, hp, upgrades, where, whose, story) in the save; old saves load with none, so no version bump.
  Hull and crew are repaired together at a port in one click, for a price.
- **Free sailing:** click the sea with a fleet and go there by `PlanBySea`. Speed from hull, wind and load. Storms scatter and wear;
  keeping near a coast is slower and safer. Food and water run down faster at sea. Supplies set how far you dare go.
- **Embark and land** at ports; light hulls also at any beach. Ships left behind need a guard or a friendly harbour, or they may be taken or burnt.
- **The harbour** becomes a place on the painted street (`MapScreen.Street.cs`): shipwright, quay, sailors' tavern, harbourmaster. No
  tab pile. Buy, build, refit, rename, repair, all by clicking the ships drawn at the quay.
- **Sea legs:** a company grows used to the sea (0-3), shown on its card: landsmen are sick and slow on planks. No separate skill tree; the captain's existing
  skills cover it, plus a shipmaster companion calling.
- What the player can do at sea from day one with one small hull: carry cargo, hunt a corsair for a bounty, escort a merchant, fish a
  wreck, smuggle past a blockade. **This answers the "no real reason to interact" note in `BACKLOG.md`: each pays better than
  its land version and needs something the land game gives.**

**Code:** free sailing reuses `Party.Voyage` filled from `PlanBySea` (made public, with an honest "no way" answer); open
`MoveTo`, `Chase` and `GoTo` at sea; `MapScreen.Street.cs` gets the harbour place, `HarbourTab` stays for passage. `ShipTravel`
still passes for passage.

## NV7. The world sails

- AI lords embark when the sea way is under 60% of the road's time and their realm has hulls; realms build fleets from port income.
- Merchants sail between ports (the caravans of `Roads.cs`), corsairs prey on them, realms hire hunters.
- Encounters at sea: `SeaEncounter` beside the land one on the same screen, painted with the real sea, hour and weather.
- **Auto-resolve** for fleets, calibrated against fought battles as `--agree` does on land. Hulls, crews and wind all weigh in.
- Guard: `--realms 8` and `--campaign-bench` before and after. Skar must not snowball; a tick may cost at most 10% more.

**Code:** `LordThink` and `ArmyThink` pick a sea way; the `Voyage` skips listed above become "at sea" rules; auto-resolve
(`Rules.AutoResolve`) gets hulls. Take a `--campaign-bench 30` and `--realms 8` baseline **before** the first change.

## NV8. Sea and land together

- **Blockade:** a siege of a port cuts its supplies only if its harbour is also closed. Relief can come by sea, and a fight breaks or keeps it.
- **Coastal raids:** land near a village, take it fast, and be gone before its lord comes; a landing battle on the Shore field when he is there.
- **Harbour assault:** ships against the mole and the sea gate as a second front of a siege. The owner ruled that ports fight as plain walled towns *for the
  demo* (2026-11-21, `SIEGES.md`); this is the release answer.
- Captured ships, figureheads and colours go into Legends, banner honours, the fallen book ("lost with the *Grey Heron*").

## NV9. Stories and terrors of the sea

- Sea events (`Data/events/sea.json`): a man overboard, plague ship, becalmed, mutiny, a wreck's last survivor.
- Corsair kings as sea threats beside brigand kings; a **corsair start** in the character creator (a Marenite or Fjordman past).
- The **sea serpent** left out of The Wild: closes a lane until hunted. It stays within the great-beast rule (200-300 ordinary men can
  win, at a heavy price).
- The drowned dead come over the rail at night. Seam with `UNKEPT.md`: the dead need no air.

## NV10. Teach, tune, ship

A first sea fight with Alden (one ship, three lessons: wind, hooks, colours), tips, README and DEVELOPING chapters, tester saves, harness
verbs, balance runs, controller pass.

## Order and size

`NV0` gate -> `NV1` -> `NV2`+`NV3` together in quick battle -> **owner plays it** -> `NV4` -> `NV5` -> `NV6` -> `NV7` -> `NV8` -> `NV9` -> `NV10`.

| Phase | Size | Main risk |
|---|---|---|
| NV0 | M | the whole epic |
| NV1 | L | edges and carry |
| NV2 | L | sameness |
| NV3 | XL | ships getting stuck; stupid fleets |
| NV4 | L | too many controls |
| NV5 | XL | art volume |
| NV6 | L | a fleet nobody needs |
| NV7 | XL | realm balance, tick cost |
| NV8 | L | depends on `SIEGES.md` being finished |
| NV9, NV10 | M each | |

**Smallest version worth releasing:** NV0-NV7 with four hull families (Skar, Brevon, Brinemere, Qadir; the rest borrow) and NV8's blockade. Cut
first: harbour assault, then Naryn, Vespra and Tarn hulls, then the serpent.

**Needs first:** nothing for NV0. `COMBAT_SHAPE.md` should be settled before NV2 and NV3 (both change how companies hold together).

## For the owner

1. (Settled 2026-12-04: you command ships.)
2. Fights at sea for a captain with no ships: passage ships get attacked too, and you fight on a hired cog? (Recommended: yes, rarely, once NV7 is in.)
3. May an AI realm take a coastal seat wholly by sea? (Recommended: yes, castles only, towns need an army ashore.)
