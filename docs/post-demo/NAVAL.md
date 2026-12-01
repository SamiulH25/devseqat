# War at sea (plan)

Owner's brief (2026-12-01): full naval combat, for the full release, of the kind Bannerlord's War Sails brought to its game.
Phase prefix **NV**. **Nothing is built.** The other release epic is [`UNKEPT.md`](UNKEPT.md).

The genre's parts are shared (wind, oars, rams, hooks, boarding, fleets, blockades). Ships, peoples, places, art and rules here are
Roven's own (`docs/LORE.md`); nothing is copied from another game.

## The target

1. **A ship is a company.** A 60-70 man company crews one warship. Its veterans, banner, named men and honours go to sea with
   it. A ship has a name and a history of its own, and losing one is losing a place your men lived in.
2. **The player commands a fleet and fights on a deck,** in the same battle and the same two views as on land.
3. **Sea fights do not all go the same way.** A published review of War Sails complains that its battles "all tend to follow the
   same tedious pattern" (volleys, then boarding) and end in a brawl where friend and foe are hard to tell apart
   ([TheSixthAxis](https://www.thesixthaxis.com/2026/01/13/mount-blade-2-bannerlord-war-sails-review/)); a hands-on preview also
   says they mostly came down to smash and board
   ([Wccftech](https://wccftech.com/mount-and-blade-ii-bannerlord-war-sails-preview-and-impressions/)). This is our main design risk.
4. **The sea matters to the war:** AI lords sail, ports starve, coasts burn, trade pays.

## Where things stand (read in the code, 2026-12-01)

| There | What it gives us |
|---|---|
| `Campaign/Ships.cs`, `Campaign/WorldSea.cs` | Paid passage along fixed lanes; 27 lanes drawn in `world6.json`, 22 ports at their ends. Only the player sails; `Campaign.Encounters` and `Skirmishes` skip any party with a `Voyage`, `EventDirector` is silent at sea |
| `WorldMap.PlanBySea`, `Landness` | A water route planner and "is this water deep": free sailing needs no new world data |
| `Fortress.cs`, `BattleSiege.EnforceWall`, `Fortress.MayCross` | Precedent for men who may cross an edge only at certain places: the same shape as boarding planks |
| `Engines.cs`, `BattleEngines.cs` | Bolt and stone throwers with crews, aim marks and manning: ship engines |
| `FieldLayout.Shore`, `AtSea` | A beach to land on |
| `BattleGrid` (clamped to +-256 m) | A 512 m square of sea without touching the grid |
| `World.Ship`, `MapLife` | A small ship model, moored cogs, fishing boats |

**What is missing:** moving floors (men stand on `Terrain.Height(pos)`, called 58 times in 26 files), any wind, owned ships, AI at
sea. There is no sea serpent in the code: `THE_WILD.md` lists it in WI6, but not among what was built.

## Decisions taken in this plan

| Question | Decision | Why |
|---|---|---|
| Where do men on a ship live? | World positions. A ship is a rigid body, and each tick its motion is applied to everything aboard | Ranks, targets, arrows and the grid keep working unchanged. Ship-local positions would touch every distance in the sim |
| Roll and pitch | Drawing only; the sim's deck is flat | Cheap, steady to fight on, replays stay exact |
| Where may a man walk? | Inside his hull's polygon, and across a *link* (plank, lashing, beach) | One rule, modelled on `EnforceWall`. Routes between ships are a search over the links, with no flow field |
| Scale | One company a ship, at most 10 ships a side, set by the command cap | Warships drawn and simulated about 1.3x real size so 65 men fit |
| Physics | Arcade: heading, speed, wind, oars. No flooding simulation; a hull has hp and a list | Readable; deterministic |
| Hulls | Built in code from one `HullDef`, which gives both the deck polygon and the mesh | The picture and the walkable deck cannot disagree |
| Horses | Carried in the hold, never ridden at sea. They land with the men | |
| Passage for hire | Stays, for a company with no ships | |

## NV0. The spike: go or no-go

Before anything else, on a branch: flat water, two ships of 65 men, hand-steered, with a plank between them. Build `Ship`, the carry step,
`Battle.Floor(pos)` (the deck, else `Terrain.Height`) in the headless files and the puppet draw, and the edge rule.

**Go only if all hold:**
- No man leaves a hull except by a link or by being thrown, over 20 seeds.
- A formed company keeps its ranks while the ship turns at full rate (mean rank error within 1.5x of the same company on land).
- `ReplayExact` holds with ships; every land battle ends exactly as before (no ships: no code path taken).
- 10 ships and 650 men a side cost no more than 1.3x a land battle of the same size (`--bench`).
- A deck brawl is readable in shots: you can tell whose men are whose.

If the last fails, try wider hulls and fewer men a ship (40) first. If the first or second fails, **stop and bring it to the owner**:
the fallback is ships that fight moored (the deck freezes when hooks land).

## NV1. Ships that sail

- `Data/ships.json` and `ShipDef` (`Ships` registry with `Validate`, as `Engines`): hull, crew, oars, sail, draft, hold, engine mounts, upgrades.
- `BattleShips.cs`: wind (direction and strength from `BattleOptions.Weather`, steady with slow shifts from the battle's `rng`), sail trim,
  oars that tire the rowers, turning, leeway, shoals by draft.
- `BattleDecks.cs`: carry, floor, edges, links, men overboard. A man in mail sinks; a light man swims and may be pulled out, and a
  named man overboard uses the rescue that exists (`BattleRescue.cs`).
- A sea field: `TerrainParams.OpenSea`, `Coastal` (shoals and a shore), `Estuary` (a narrow channel), `Harbour` (a mole and quays).
- Tests: `DecksHold`, `ShipsSail`, `SeaReplayExact`.

## NV2. How a sea fight is decided

Six ways to win, each with an answer. Every people's fleet is good at two.

| Way | How | What answers it |
|---|---|---|
| **Board** | Hooks, then planks; take the stern and the colours come down | Cut the hooks, a higher deck, push off |
| **Ram** | Speed and angle; a glancing pass shears oars | Turn bow-on, stay under way, fend off |
| **Shoot** | Bows and engines; rake a ship from the stern | Close fast, mantlets, the wind gauge |
| **Burn** | Fire-pots and pitch; fire spreads along lashed ships | Crew told off to buckets, cut loose, rain |
| **Lash** | Bind your ships into one floating field and fight as on land | Fire, or leave them there and take the prize they guard |
| **Outsail** | Hold the wind, draw them over shoals, run for the edge | Faster hulls, fight in narrow water |

Rules that keep it from being one long brawl:
- **A ship is won by its colours, not by its last man.** The crew yields when the stern castle is held and its nerve is gone. Morale
  uses `UpdateMorale`, with a ship's state as a term.
- **Crew stations** are the central trade: how many row, how many fight, how many work the sail and the buckets. Three presets a ship
  (ROW, FIGHT, ALL HANDS), with fine control only in command view.
- **Planks are narrow** (3-4 men abreast), so a third ship on the far side is worth more than more men on one.
- **Aftermath lives in the fight:** a drifting wreck is an obstacle, a taken ship can be re-crewed and used the same battle, and a beaten
  captain may run.

Target, checked over 40 AI battles with mixed fleets: no one way decides more than half; median length 4-7 minutes; at least a
quarter end with a ship escaping or striking her colours before the decks are empty.

## NV3. The AI at sea

- The **helm**: a fleet line, wind gauge, ram approach, avoiding friends and shoals, pushing off when losing.
- The **fleet general**: picks one of the six ways from its hulls, wind, numbers and people, and may change its mind once.
- The **crew**: boarders by grade (rabble rush, veterans cross as a shield wall), defenders form at the planks. Reuses `BattleTactics` grades.
- **Never stuck:** a ship lashed to a dead fight frees itself within 10 s. Test `ShipsComeFree`; trace by `--trace` extended to hulls.

## NV4. Commanding and fighting

- **Command view:** ships are the pieces. Click sea: sail there. Click a foe: a small ring with RAM, BOARD, SHOOT, BURN, PASS CLOSE.
  Drag two of your own together: LASH. The wind is drawn on the water, and the arc you can shoot into on the sea.
- **Fight view:** you are on your deck. Take the helm (the use key) to steer and call the ram; leave it to fight, and your shipmaster sails on your
  last order. Man an engine with the code that exists. First across the plank gives your company heart.
- Divisions become **squadrons** with the same posts (van, wings, reserve), so nothing new is learned.
- Planning phase: draw up the fleet, choose which company crews which ship. Auto-crew button.
- Team colour on sails, shields on the rail, and a rim on men who stand on a foreign deck. This is the answer to "who is who".
- Quick battle gets SEA: field, wind, fleets. This is also the test bed for NV2 and NV3.

## NV5. The look and the sound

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

## NV6. Your fleet on the map

- `ShipRecord` (name, hull, hp, upgrades, where, whose, crew company, story) in the save; old saves load with none, so no version bump.
- **Free sailing:** click the sea with a fleet and go there by `PlanBySea`. Speed from hull, wind and load. Storms scatter and wear;
  keeping near a coast is slower and safer. Food and water run down faster at sea. Supplies set how far you dare go.
- **Embark and land** at ports; light hulls also at any beach. Ships left behind need a guard or a friendly harbour, or they may be taken or burnt.
- **The harbour** becomes a place on the painted street (`MapScreen.Street.cs`): shipwright, quay, sailors' tavern, harbourmaster. No
  tab pile. Buy, build, refit, rename, choose crews, all by clicking the ships drawn at the quay.
- **Sea legs:** a company grows used to the sea (0-3), shown on its card: landsmen are sick and slow on planks. No separate skill tree; the captain's existing
  skills cover it, plus a shipmaster companion calling.
- What the player can do at sea from day one with one small hull: carry cargo, hunt a corsair for a bounty, escort a merchant, fish a
  wreck, smuggle past a blockade. **This answers the "no real reason to interact" note in `BACKLOG.md`: each pays better than
  its land version and needs something the land game gives.**

## NV7. The world sails

- AI lords embark when the sea way is under 60% of the road's time and their realm has hulls; realms build fleets from port income.
- Merchants sail between ports (the caravans of `Roads.cs`), corsairs prey on them, realms hire hunters.
- Encounters at sea: `SeaEncounter` beside the land one on the same screen, painted with the real sea, hour and weather.
- **Auto-resolve** for fleets, calibrated against fought battles as `--agree` does on land. Hulls, crews and wind all weigh in.
- Guard: `--realms 8` and `--campaign-bench` before and after. Skar must not snowball; a tick may cost at most 10% more.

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

**Needs first:** `COMBAT_SHAPE.md` settled (both change how companies hold together) and the demo shipped.

## For the owner

1. One company a ship, 10 ships a side: agreed? (Recommended: yes.)
2. Fights at sea for a captain with no ships: passage ships get attacked too, and you fight on a hired cog? (Recommended: yes, rarely, once NV7 is in.)
3. May an AI realm take a coastal seat wholly by sea? (Recommended: yes, castles only, towns need an army ashore.)
