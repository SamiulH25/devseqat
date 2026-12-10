# Developer guide

A detailed walk through the Ironfield code: how each system works, what its data looks like, and how to change it safely.

- **New here?** Read sections 1 to 3, then the section for the area you are changing.
- **Short on time?** `CLAUDE.md` is the one-page map and `docs/CODEMAP.md` lists every method with its line number.
- **Player-facing rules** (what the game does) are in `README.md`; the campaign design is in `docs/CAMPAIGN.md`.

Contents

1. [Quick start](#1-quick-start)
2. [Rules that must not be broken](#2-rules-that-must-not-be-broken)
3. [Project layout](#3-project-layout)
4. [The battle simulation](#4-the-battle-simulation)
5. [The campaign simulation](#5-the-campaign-simulation)
6. [Screens and interface](#6-screens-and-interface)
7. [Rendering and sound](#7-rendering-and-sound)
8. [Data files](#8-data-files)
9. [Testing](#9-testing)
10. [Worked examples](#10-worked-examples)
11. [Troubleshooting](#11-troubleshooting)
12. [Glossary](#12-glossary)

---

## 1. Quick start

```bash
dotnet build -c Release            # build (~30 s cold). CS0649 warnings on JSON classes are expected.
tools/check.sh                     # build + rule checks + full self-test. Must end "ALL CHECKS PASSED".
tools/check.sh --quick             # the same without the self-test, while you iterate
dotnet run -c Release --no-build -- --selftest Parry   # run one test by its method name
dotnet run -c Release --no-build   # play (needs a display)
```

To see the game without a display (works in a cloud container):

```bash
IRONFIELD_SAVES=/tmp/ifs IRONFIELD_SHOTS=/tmp/shots xvfb-run -a -s "-screen 0 1280x720x24" dotnet run -c Release --no-build
IRONFIELD_SAVES=/tmp/ifs IRONFIELD_CAMPAIGN_SHOTS=/tmp/cshots xvfb-run -a -s "-screen 0 1280x720x24" dotnet run -c Release --no-build
```

The first saves staged battle screenshots (`field-view.png`, `command-overview.png`, ...); the second saves every campaign
screen (`campaign-town.png`, `campaign-realm.png`, ...). Both quit when done. "No audio" errors from ALSA/OpenAL are harmless.
Always set `IRONFIELD_SAVES` so you never touch real save files.

**The change loop:** find the code (section 3 / `docs/CODEMAP.md`) -> make the smallest change -> add a test if you added
behaviour -> `tools/check.sh` -> if you added/moved methods or files, `git add` them and run `tools/codemap.sh` -> commit.

---

## 2. Rules that must not be broken

`tools/check.sh` enforces the first three automatically. The rest fail quietly, so read them.

| # | Rule | Why | Enforced by |
|---|---|---|---|
| 1 | Headless code (the battle and campaign sims, `Tests/`, `SelfTest.cs`, `Replay.cs`, `BalanceReport.cs`) never uses MonoGame graphics, audio or input. Only math types (`Vector2`, `MathHelper`...) from `Microsoft.Xna.Framework`. | `--selftest` and CI run with no window. | `tools/check.sh` |
| 2 | The battle sim uses only its own seeded `rng`. Never `Random.Shared`, `new Random()` without a seed, `DateTime`, `Stopwatch`. | Replays must reproduce a battle exactly. | `tools/check.sh` + `ReplayExact` test |
| 3 | `docs/CODEMAP.md` is regenerated after adding, renaming or moving methods/files. | Other sessions navigate by it. | `tools/check.sh` |
| 4 | Every value in `Balance` (`Campaign/CampaignState.cs`) has the same default as in `Data/campaign.json`. | The file wins at runtime; the default is what readers believe. | `BalanceMatchesData` test |
| 5 | Ground positions are `Vector2(X = world X, Y = world Z)`. Height comes from `Terrain.Height(pos)`. | Mixing Y and Z puts things in the sky. | - |
| 6 | Team 0 is the player's side, team 1 the enemy. Palette 3 is bandits. | Hard-coded in many places. | - |
| 7 | `AttackDir` is named from the attacker's side; a defender must block `Dirs.Mirror(swing)`. | Left/right flip between the two men. | Parry tests |
| 8 | Campaign faction names come from the instance `campaign.FactionNames[f]` and `Factions.Get(f)`, never a static list. | Realms founded in play get ids past `Data/factions.json`. | - |
| 9 | The career rank is derived (`Campaign.Rank`), never stored (the noble title it reads, `Captain.Peerage`, is). | It is read from the world's state. | - |
| 10 | MonoGame `Color * float` also scales alpha. Use `Color.Lerp` for tints. | Tints turn transparent. | - |
| 11 | User-facing text uses British spelling ("armour", "colour") and short plain sentences; UI text is UPPER CASE. | House style (`docs/DESIGN.md` "Voice"). | - |
| 12 | Never skip, weaken or delete a test to get green. If a sim change moves the printed numbers, that is fine; if a `Check` fails, fix the cause. | Tests are the only safety net. | review |

---

## 3. Project layout

One project, `Ironfield.csproj`, namespace `Ironfield`, file-scoped namespaces. Big classes are `partial` and split across
files by area. All `*.cs` files in the folder tree are compiled (SDK globbing), so a new file needs no project edit.

```
Program.cs              command-line switches (--selftest, --balance, --pacing, --replay, --bench, --write-controls), else start the game
ScreenHost.cs           the MonoGame Game: owns art, audio, settings, controls; switches Title / Map / Battle

── Battle simulation (headless) ── class Battle, partial ──────────────────────────────────────────────
Battle.cs               setup, deployment, the tick (Update), squads, reinforcements, Result, CheckEnd
BattleAI.cs             Think (infantry/archers), ThinkCav (cavalry), steering helpers, General (the AI commander)
BattleCombat.cs         TickAction, Strike, Hit, Damage, HitHorse, Kill, Shoot, UpdateArrows, Braces, Lances
BattleMove.cs           Move (steering, separation, terrain, wading, slope), Impact (collisions)
BattleMorale.cs         UpdateMorale (wavering, routing, rallying)
BattlePlayer.cs         UpdatePlayer (your own unit), ToggleMount, Rally
BattleCaptain.cs        captain moves (bash, weapon swap, calling a horse), fatigue, supply wagons, AI retreat
BattleSiege.cs          assaults: defenders on the wall, ladders and gate routing (Via), battering
BattleGrid.cs           spatial grid for neighbour queries (Near, Separate, NearestFar, NearestRouter)
BattleDivision.cs       divisions: Post, Stance, Goal (the pair), Temper, IssueGoal, Direct, Form/Engage/Flank/Harass
BattlePosts.cs          officers at posts: FrontLine, where each post lies (SpotOf), the officer's Brain by stance, AiCommand
BattleOfficers.cs       how well an officer keeps his stance by skill: Reaction, Notice, Dress (drift, closing gaps), Stagger, RestSpent
BattleTypes.cs          BattleOptions, Weather, BattleResult, CompanyResult, StackResult
Squad.cs                a company on the field: Order, Formation, slots
Units.cs                UnitType (a troop), Unit (one soldier), Mount, Look, enums
Troops.cs               loads Data/troops.json; Company / ArmySpec / DivisionSpec records; Armies (presets, Large, Divide)
Terrain.cs              heightmap, roads, rivers, foliage placement, siege wall geometry
Replay.cs               record and replay battles exactly

── Campaign simulation (headless) ── class Campaign, partial, in Campaign/ ────────────────────────────
Campaign.cs             construction, New(seed), relations, Tick, movement, encounters, Hourly/Daily/Weekly
CampaignBattle.cs       PrepareBattle, FinishBattle, AutoResolveEncounter, Retreat, Parley, Apply (results -> state)
CampaignActions.cs      your actions: recruit, hire, horses, gear, merge/split, contracts, rest
CampaignAI.cs           spawning lords and bandits, LordThink, BanditThink, refits, FactionAI
CampaignState.cs        ALL save data (plain classes), save/load, Rng, Balance (<- Data/campaign.json), Names
CampaignWar.cs          prisoners, officers, food and seasons, contracts board
CampaignSiege.cs        garrisons, besieging, assaults, capture
CampaignProgression.cs  "what to do next" hints
Career.cs               ranks, fealty, the realm council, founding a realm, winning and losing
Characters.cs           lords, companions, wanderers, opinion and memories
Companies.cs            troop stacks, promotion, honours, ledgers; Scaled(n) (army scale)
Divisions.cs            your divisions: make, assign, goals, leader temper and command, WithDivisions (into battle)
Diplomacy.cs            war exhaustion, peace terms, alliances, tribute, hosts, summons
Events.cs               events (storylets) from Data/events/*.json; EventConditions, EventVerbs, EventDirector; Threats (brigand kings, pretenders)
Fiefs.cs                prosperity, unrest, taxes, buildings, revolts, vassals, defection
Skills.cs               the captain's skill tree and perks
Rules.cs                static company math, Strength, AutoResolve, Army (campaign -> battle armies)
WorldMap.cs             world generation: provinces, rivers, roads, settlements
Pilot.cs                a scripted stand-in captain for headless pacing runs

── Screens (MonoGame) ─────────────────────────────────────────────────────────────────────────────────
TitleScreen.cs, SettingsScreen.cs, Tips.cs
MapScreen.cs            campaign map: 3D world, parties, camera, input, panel switch
MapScreen.Hud.cs        always-on map interface, tooltips, Modal(), Note()
MapScreen.Settlement.cs settlement panel, one method per tab (RecruitTab, MarketTab, ... FiefTab)
MapScreen.Party.cs      party, characters, skills, upgrade and divisions (V) panels
MapScreen.Realm.cs      realm panel (R): RankLadder, RealmColumn, KingDiplomacy; Vassals
MapScreen.Dialogs.cs    encounter, siege, results, event, beat, game over, menu panels
BattleScreen.cs         battle screen: setup, per-frame update, sounds, HUD sync
BattleScreen.Controls.cs field-view and command-view input, picking, camera
BattleScreen.Orders.cs  squad orders and drawn lines
BattleScreen.Draw.cs    render passes, sprites, particles, rain, order lines
BattleScreen.Shots.cs   staged screenshots (IRONFIELD_SHOTS)
Hud.cs                  battle 2D interface: layout, drawing and hit-testing
Hud.Divisions.cs        division cards, stance and post buttons, the officer's wheel, lines to posts, riders, sergeant pennants
Hud.Posts.cs            post zones on the field (deployment, and the officer you picked), dropping companies on them, the drag ghost
Ui.cs                   immediate-mode panel kit used by the campaign screens
Controls.cs             rebindable actions (Act enum), defaults, controls.json

── Rendering and sound ────────────────────────────────────────────────────────────────────────────────
World.cs (3D meshes), Shading.cs + GlslEffect.cs + Shaders/*.glsl (shader pipeline), Sky.cs (light by hour/weather),
Puppet.cs (units as part-sprite puppets), SpriteSheet.cs + Painter.cs (paint the sprite atlas in code), Art.cs (atlas upload),
PixelFont.cs (the HUD font), Style.cs (colours, heraldry, UI tokens), Verts.cs (growable vertex array), Audio.cs + AudioStreamer.cs (play sound & stream stereo music), AudioSynth*.cs + AudioBank.cs + MusicScore.cs (make cues, beds & scores), SoundDump.cs (`--sounds`)

── Tests and tools ────────────────────────────────────────────────────────────────────────────────────
SelfTest.cs             test runner (Run, RunOne), shared helpers, Check
Tests/BattleTests.cs    battle mechanics, troops, sprites, full battles, replays
Tests/CampaignTests.cs  map, saves, economy, sieges, war, stacks, cultures, characters, skills, balance data
Tests/CareerTests.cs    pilot, ranks, fiefs, diplomacy, events
BalanceReport.cs        --balance and --pacing reports; GpuReport.cs: --gpu-report; Bench.cs: --bench
tools/check.sh          the pre-commit check; tools/codemap.sh regenerates docs/CODEMAP.md
Data/*.json             troops, factions, campaign balance, events, names
```

---

## 4. The battle simulation

### 4.1 Data model

Tiers run I-VI (`Troops.MaxTier = 6`, refused above by `Troops.Validate`; tier VII was folded into VI on 2026-11-19).
Realm lines, drill, passives and weights read `Troops.MaxTier`; a few clamps to 7 remain where the array still has room
(`Style.Numerals`, `Squad.KillsByTier`) and are harmless.

| Type | File | What it is |
|---|---|---|
| `UnitType` | `Units.cs` | A troop from `Data/troops.json`: `Class` (Infantry, Archer, Skirmisher, Captain, Cavalry), `Tier`, `MaxHp`, `Damage`, `Armor`, `Reach`, `Windup`, `Recover`, `Speed`, `BlockChance`, `Range`, `Ammo`, `VsMounted`, `Pierce`, `Mount`, `Look`, `UpgradesTo`. Shared, never mutated in battle. Get one with `Troops.Get("shieldmen")`. |
| `Unit` | `Units.cs` | One soldier: `Type`, `Team`, `Squad`, `Pos`/`Vel`/`Wish` (ground plane), `Slot` (where formation wants him), `Hp`, `Morale` (starts 70), `Stamina`, `Action` (None, Windup, Recover, Block, Stagger), `Swing` (an `AttackDir`), `Routing`, `Fled`, `Dead`, `Active`. Riders also have `Horse`, `Speed`, `Heading`, `Couched`, `Cav` (a `CavState`). |
| `Squad` | `Squad.cs` | A company on the field: `Units`, `Order` (Hold, Follow, Charge), `Target` (a squad to charge, or null for nearest), `Anchor` (centre of the front rank), `Front`, `Columns`, `Formation` (Line, ShieldWall, Square, Wedge, Loose), `FireAtWill`, `Pressure` (recent flank hits), `Kills`, `Company` (the campaign link). `Slot(i, n)` gives a man's place. |
| `Company` / `ArmySpec` | `Troops.cs` | What the campaign sends in: `ArmySpec(Name, Level, Companies)`; each `Company(Troop, Count, Role, Id, Name, Morale, Traits, Allied, Mix, ...)`. `Mix` lists stacks when a company holds several troop types. |
| `BattleOptions` | `BattleTypes.cs` | Everything that is not the armies: `Cap` (most men on the field at once, default 400), perks (`IronWill`), `AutoPlayer` (AI also commands your side), `Ground` (terrain), `Palette`, `EnemyDamage` (difficulty), `Siege`, `Ladders`, `GateHp`, `Weather`. |
| `Weather` | `BattleTypes.cs` | `Hour`, `Rain`, `Fog`, `Snow`; derived `Spread` (arrow scatter), `MudFactor` (horse speed), `Vision` (archer range limit). |
| `BattleResult` | `BattleTypes.cs` | What goes back: `Winner` (0 you, 1 enemy), `Duration`, one `CompanyResult` per company (`Standing`, `Fled`, `Fallen`, `Kills`, `KillsByTier`, per-stack `Stacks`), the captain's and enemy leader's `LeaderFate`, `HorsesTaken`. |

### 4.2 Building a battle

- `new Battle(seed, playerArmy, enemyArmy, options)` is a normal battle. `Battle.Empty(seed)` is flat ground with just the
  two leaders: tests build scenarios on it with `AddSquad(team, type, n, anchor, columns, front)` and `Spawn(...)`.
- `Deploy(team, army, budget)`: the biggest companies take the field until the budget (half of `Options.Cap`) is used; the rest
  wait in `reserves`. Companies are grouped by role (`Armies.RoleOf`: infantry, spears, archers, horse) and placed by role.
  In a siege, team 1 goes on the wall (`DeployDefenders`).
- `Reinforce()` (every second) brings a reserve company on when the field has thinned to 60% of what started.

### 4.3 The tick: `Battle.Update(dt)`

Tests run it at a fixed `1/60` s. Each step, with the file it lives in:

| Step | Method | File |
|---|---|---|
| delayed direct orders to division companies that are due | `ApplyDirects` | `BattleDivision.cs` |
| record the frame for replays | `RecordFrame` | `Replay.cs` |
| rebuild the neighbour grid | `BuildGrid` | `BattleGrid.cs` |
| team centroids and squad bounding circles | `UpdateCentroids` | `Battle.cs` |
| AI generals, every 0.5 s (team 1 always; team 0 when `AutoPlayer` or it has AI squads) | `General` | `BattleAI.cs` |
| orders that arrive, the AI's stances, each officer's look | `UpdateDivisions` | `BattleDivision.cs`, `BattlePosts.cs` |
| siege gate battering | `Batter` | `BattleSiege.cs` |
| reinforcements, every 1 s | `Reinforce` | `Battle.cs` |
| called horse, supply wagons | `UpdateCalledHorse`, `Resupply` | `BattleCaptain.cs` |
| per squad: pressure decay, alive count, the company's wits, places in the ranks and slots, closing as a body, its order, rabble breaking ranks | `UpdateSquad` -> `Tactics`, `PlaceMen`, `Close`, `UpdateFormed`, `BreakRanks` | `Battle.cs`, `BattleTactics.cs`, `BattleRanks.cs`, `BattleDrill.cs` |
| per unit: decide (`UpdatePlayer` for you, `Think` for others), act, tire | `UpdatePlayer` / `Think` / `TickAction` / `Tire` | `BattlePlayer.cs` / `BattleAI.cs` / `BattleCombat.cs` / `BattleCaptain.cs` |
| move everyone | `Move` | `BattleMove.cs` |
| braced spears vs riders, couched lances | `Braces`, `Lances` | `BattleCombat.cs` |
| arrows in flight | `UpdateArrows` | `BattleCombat.cs` |
| morale | `UpdateMorale` | `BattleMorale.cs` |
| has a side lost? | `CheckEnd` (sets `Winner`) | `Battle.cs` |

**Staggered thinking (scale):** `ThinkNow(u)` lets a man within 6 m of an enemy, mid-action or routing think every tick,
one within 25 m (and every rider) every 2nd tick, and the rest every 4th, offset by `u.Index` so the work spreads evenly.
Morale runs every 2nd tick with `dt * 2`. Both are keyed on the tick counter, so replays stay exact. `--bench N` prints
ms per tick for each stage (through the `Probe` callback; the timing lives in `Bench.cs` because the sim may not read a clock).

Units do not move themselves in `Think`: they set `u.Wish` (desired velocity). `Move` turns wishes into motion with
separation, terrain and walls. Keep that split when adding behaviour.

### 4.4 Unit AI (`BattleAI.cs`)

`Think(u, dt)`:
1. A routing man runs away from the enemy centroid; past `MapRadius` he has fled.
2. A man mid-swing stands still (a rider keeps riding).
3. Find the nearest enemy (`Nearest`). Riders go to `ThinkCav`.
4. Foot: archers shoot from formation at their mark (`Mark`, BattleShooting.cs: the squad's target first, else the best man
   of any company in range; trained bows hold their shot at a man fighting their own side);
   a man of a ranked company that is not broken fights from the ranks (`FightFromRanks`, BattleRanks.cs): the front rank
   lunges a little (rabble far), the second rank less, the rest hold their places and step up when a man falls; a drilled man
   raises his guard against a blow he sees coming (`Guard`). Broken companies, mobs and beasts close and fight each for himself.

**Drill and order (docs/archive/MELEE.md, BattleDrill.cs).** `Squad.Drill` (0-1, from the troop tier, cohesion, officer, companion,
sergeant) is fixed for the battle and gives the `Grade` (Rabble < 0.30 < Trained < 0.56 < Veteran < 0.85 < Elite).
`Squad.Formed` (0-1) falls with a long run, losses, flank hits, a melee (rabble only) and bad ground, and comes back out of
contact (veterans also in it); under 0.4 the company is `Broken` until 0.55. Men read `Discipline = Drill x Formed`.
In `Hit`, `RankGuard` (ganged: worse; a friend at each shoulder: better) and `RankEdge` (a blow from a man in good order) scale
the block; a broken company's blows do x0.7 (`BrokenBlow`).

**Company wits (BattleTactics.cs, BattleWings.cs).** `Tactics(s)` runs `Wits(s)` every 2 s (rabble), 1 s (trained) or
0.5 s (veteran, elite), staggered by `Squad.Id`, and sets `Squad.Plan`: Refuse (wheel to face a flank threat), Flank (take a
pinned foe in the flank: `Close` walks the front to `FlankPoint`; or wrap: `Squad.Bend` swings the outer files of the
`Slot` forward), Reform, Regroup, RollUp, Pursue, Shelter (bows behind the foot). Horse: `HorseWits` and the rally
(`Squad.Rallying`, `RideToRally`); a veteran's or elite's charge goes round a foot company's front (`ChargeLane`).

`ThinkCav(u, s, enemy, d, dt)` is a small state machine on `u.Cav`:
- passing strikes at anything in reach; horse archers shoot from the saddle and skirmish when charging. A mounted shooter carries
  `Fighter.SaddleAmmo` (0.67) of a foot shooter's ammo, rides at `Fighter.SaddleHorsePace` (0.8) of his mount's speed, and scatters
  1.7x wider while mounted (`Battle.Loose`);
- not charging: hold the slot, but counter-charge anything within 15 m;
- `Charge`: aim 6 m past the target to ride through, couch the lance at speed; once through, `Withdraw`;
- `Withdraw`: ride away from the enemy mass for 4 s, then `Charge` again (veteran horse instead ride to the company's rally
  point and charge again together once 70 % are in, or after 15 s);
- `Melee`: bogged down (slow and close for 1.2 s) -> stand and hack for 5 s (rabble 8 s), then withdraw.

### 4.5 The AI general (`General(team)` in `BattleAI.cs`)

Runs every 0.5 s. In order: sound the retreat if beaten (`SoundRetreat`); sieges use `SiegeDefend`/`SiegeAttack` instead.
Otherwise:
- keep the smallest of three or more infantry companies back as a reserve, committing it 18 s after the charge or when a line
  company falls under half strength;
- form the infantry line facing the enemy; the outermost company swings wide for a flank; spears go wide on one flank;
- the line goes in company by company: each charges the company opposite it (`Opposite`) when it, or any enemy, is within
  16 m (spears 10 m, a hothead's 22 m), and 20 s after the first charge the rest go in; holding rabble near the enemy may
  break ranks on their own (`BreakRanks`);
- archers advance into range, shoot the softest company (`SoftTarget`), resupply from the wagon (`ArcherSupply`), and join the
  melee when the enemy is within 7 m or arrows are gone;
- horse waits on the other flank, then charges when the line does, after 35 s, or when the enemy is within 20 m, aiming
  at archers first, then spears, infantry, horse;
- the enemy captain leads from behind his line and joins the fight 12 s after the charge.

### 4.6 The damage path (`BattleCombat.cs`)

`TickAction` runs a swing: `Windup` -> `Strike` -> `Recover`. `Strike` finds targets in an arc (`InArc`) and calls
`Hit(attacker, target, dmg, ranged, lance)`. `Hit`, in order:

1. Enemy blows are scaled by `Options.EnemyDamage`. Archers shooting up at a wall lose 40%.
2. A mounted target: arrows and skirmishers hit the horse 55% of the time, others 18% -> `HitHorse`. A shaft on the horse does
   `HorseArrow` of its damage, less what the barding stops (`Armour.BardingStop`, half ignored by a full-pierce point).
3. Side of the hit: `SideOf` gives Front, Flank or Rear (a man fighting someone else sees a second foe as front only within
   about 40 degrees; not for beasts). A square has no flank. Loose ranks let 30% of arrows through.
4. **You, blocking:** a block in the mirrored direction within `ParryWindow` (0.35 s) is a parry (attacker staggers). Without a
   shield, a block from the wrong side halves the blow. With a shield, any block works at a stamina cost; at 0 stamina the guard breaks.
5. **AI, facing:** a man with his guard up (blocking, or between blows) or recovering from his own swing (at `RecoverGuard`,
   half) catches a blow on a roll of `BlockChance` x shield wall x guard side x `RankGuard` (friends at his shoulders), capped at
   `PassiveCap`; a caught blow costs stamina and at 0 the guard breaks.
6. **Chambering:** you striking into the enemy blow from the mirrored side turns it aside.
7. Multipliers: speed bonus (charges), high ground (+-15%), fatigue, officer traits, square vs arrows (+25%), wedge on charge
   (+15%), rear (x1.5) / flank (x1.2), `VsMounted` against riders. Flank and rear hits add `Squad.Pressure`.
8. `Damage` applies armour, then hp, morale shock and interrupts; at 0 hp, `Kill`. A weapon's blow on a man in kit goes
   through `CoatSoak`: his coat (`UnitType.Coat`: cloth, padded, leather, mail, scale, plate, from his body piece's `kind`)
   stops a share by the blow's kind (`BlowOf`: the weapon's `hits` (cut, pierce, blunt), a blade's or spear's thrust a point,
   a couched lance a point; table in `Armour.cs`; plate stops 65% of a cut, 45% of a point, 22% of a blunt blow; a padded coat 40% of a blunt blow), the weapon's `Pierce` halving
   that share, then half his flat armour (`FlatArmour`), never under `BlowFloor` (15%) of the blow. Creatures, spells, charges,
   engines and oil keep the flat armour alone.

Pace: after his recovery an AI foot soldier waits `SwingPause` before his next blow: 1.8 s less 0.01 s a point of Arms (his
troop's, times his own grit 0.85-1.15, more for a named veteran), at least 0.8 s, plus up to 0.4 s at random. Riders, heroes,
creatures and men fighting a creature keep the old 0-0.45 s. Against plate or scale a tier III+ swordsman thrusts 40% of the time (tier V+ 70%) unless the foe guards that way
(`SmartSwingDir`, BattleDuelAI.cs). Heavy weapons (maces, hammers, mauls, poleaxes) pay for it: slower swings, no more
damage than a sword of their weight, a two-handed hammer parries worse (`parry` 0.6-0.8), and little `pierce` (the blunt kind does the work).
Each of the six main peoples has a heavy branch off its tier III foot (IV-VI: brevon_maceguard, vespran_hammers, hammer_thegns,
gurz_bearers, pernach_guard, guild_hammers and their upgrades): it beats its plate- and scale-clad siblings and loses to Dane axes in mail. Equal companies of 60 now fight for 1.5-3 minutes (`MeleeLasts`).

### 4.7 Morale (`BattleMorale.cs`)

Every unit except leaders, each tick: near a living leader (`Options.AuraRadius`, default 12 m) morale rises; a living
general helps everyone a little. Squads under 40% strength lose morale; men out of contact recover. Routing men recover
once 26 m clear of the enemy (a man who breaks twice keeps running). Constants `RoutAt = 12` and `RallyAt = 32` are in `Battle.cs`.

### 4.8 End of battle

`CheckEnd` sets `Winner` when a side has no active, non-routing men (and no reserves that could still come). `Withdraw()` is
the player giving up: a loss, your men count as fled. `Result()` builds the `BattleResult`; companies still in reserve
come back as `Deployed: false` with no losses.

On screen the dead do not stay: a fallen man or horse rises as team-coloured wisps and is no longer drawn about 4 s after
`DiedAt` (`BattleScreen.Draw.cs`; shadows go sooner). Drawing only: the sim keeps the dead (`Unit.Dead`, `DeadHorses`).

### 4.9 Divisions (`BattleDivision.cs`, `BattlePosts.cs`)

A `Division` groups squads of one team under an officer (`Unit.Sergeant`), with a `Temper` (Bold, Steady, Cautious), a
`Skill` (1-10) and a `Goal`: a `Post` and a `Stance` (docs/archive/OFFICERS.md OF1). Division squads are left out of
`Commanded` (your orders) and of the AI general's `Led()`; the officer's `Brain` (BattlePosts.cs) gives their orders instead,
every 0.5-1 s by skill. He does what the stance says and never changes it himself (the general does: `AiCommand`).

- **Where a post lies:** `FrontLine(team)` is the middle, facing (toward the enemy's centroid) and the two ends of the side's
  line: the Front post's companies plus the foot the captain leads himself (not his guard, not bows or horse). Wings stand
  beside its ends (`WingSpot`), skirmishers `SkirmishAhead` (22 m) ahead (a screen `ScreenAhead`, 12 m), the reserve
  `ReserveBehind` (30 m) behind. The Front post stands where it was when the stance began (`Division.Spot` and each
  company's `Offsets`), so Hold and Advance keep the line as you drew it up. `SpotOf(d, goal)` is where a stance would put him.
- **Stances:** Front: Hold (stand; shields lock against horse; bows shoot), Advance (the spot walks at most 6 m ahead of where
  the line stands and halts 3 m from the foe), Charge (each company at the enemy nearest it, horse at soft prey). Wing: Guard
  (beside the line's end; meet a foe within `WingReach` and come back past `WingLeash`), Swing (the old flank: swing wide,
  come alongside, hit), Charge. Skirmish: Loose (shoot; `Phase` 1 behind the line while foot is within `LooseGiveWay`), Harass,
  Screen (give way round the nearer end). Reserve: Wait, Plug (`Plugs`: a line company half gone, pressed or running gets the
  nearest waiting company sent at its foe), Follow (by the captain).
- **Skill decides how well (OF2, `BattleOfficers.cs`), both sides alike:** `Reaction` (seconds between looks, 2 - 0.16 x skill),
  `Notice` (15 + 4 x skill m: shields lock against horse that near, a Guard wing meets a foe within 0.7 of it, Loose gives way
  at 10 + 0.4 of it), `LineSkill` (skill, +3 for a Drillmaster): under 5 his companies drift (`Division.Drift`, a random walk
  on the battle rng, capped), from 5 he closes his front rank to 3 m gaps (`Dress`) and Advance steps from his rearmost
  company, not his foremost; `Stagger` (0.08 x (10 - skill)^2 s between companies going in on Charge, nearest first,
  `Division.Sequence`; half for a Hothead); from skill 6 `RestSpent` pulls a company in contact under 40% of its men or
  under 35 nerve back `RestBack` m (`Division.Resting`) and swaps a fresh company from behind the line into its place
  (Stubborn: 30% and 25, and his shaken men gain 0.5 morale a look on Hold). The line faces the way the side deployed
  (+Z for team 0), so posts do not swing when companies wander.
- **The command view (OF4):** each officer's card reads `POST · STANCE · Situation(d)` (the middle dot is a glyph in
  `PixelFont`, char U+00B7; the map is 256 wide). While you deploy, and for the officer you picked, `Hud.PostZones` draws
  each wing, skirmish and reserve post as a dashed box where `SpotOf` puts it (sized by his companies), named; a front
  officer gets only the tag over his companies (their division rings already show them), and dropping counts on any of his
  companies. Drag a company card onto a zone or an officer's card, or pick companies and click a zone (not a company),
  to `Assign` them. AUTO-FILL (tray, deployment, `Battle.AutoFill`) gives your companies to posts that suit them (horse
  wings, bows skirmish, foot front then reserve), up to `DivisionFill` each, leaving you three. With an officer picked,
  keys 1-3 are his post's stances (shown on the buttons).
- **Keeping distance and the ring (`BattleSpacing.cs`, `BattleRing.cs`, 2026-11-28):** men used to be shoved into each other by their own friends and
  by a step forward with every blow, and crowded a lone captain. Now a man in reach of a foe weighs 20 times as much to a friend, the attack step
  stops at his fighting distance, and between blows he steps in or back to it. Round one foe the duel brain's men take places: `RingSwings` + 2 at his side,
  the rest waiting. Gotchas: men must still close in on beasts (exempt, or trolls beat 300 men); a fighting distance above a man's reach
  stalls the battle (a 1.2 m sidearm); ranked men must not queue (knocked back, they never got back to their places); an exhausted
  man clear of his foe stands to get his breath, or he paces for ever. Long weapons close to 65% of reach so the second rank's points tell.
  Hold off lengthens only the stagger of a blow just cut off (`HitStagger`), not a broken guard's.
- **Company sergeants (OF5, `BattleSergeants.cs`):** every company but beasts, the raised dead and swarms has a sergeant
  (`Squad.Sgt`: a named man first, then its best man by tier, then a man of the rear rank), appointed at its first look. Once a second (`tick % 60 == 30`)
  `UpdateSergeant` picks his task: RE-FORMING (broken or broke ranks), HOLDING THEM BACK (restless), RALLYING (a tenth of
  its men under 40 morale: men within 10 m of him under 55 gain 2.5 a second), DRESSING (Formed under 0.9). While he stands
  the ranks re-form 25 % quicker (`UpdateFormed`) and his men's urge falls faster (`UpdateUrge`, +0.1). When he falls the
  company loses `SergeantLoss` (0.25) drill, about a grade, kept in `SgtPenalty`, until another man steps up after
  `StepUpTime` (8 s elite to 24 s rabble) and it is given back. The card shows a plate across the portrait's foot (DRESSING, RALLYING, RE-FORMING,
  HOLDING, NO SERGEANT; RESTLESS wins over them); the hover card a line. No dice, so replays are untouched.
- **Saved names:** `DivisionSpec.Goal` and the campaign's `DivisionRecord.Goal` are strings read by `Goal.FromName`: "Post:Stance",
  or an old goal name mapped to the nearest post (Hold -> Front Hold, FlankLeft -> LeftWing Swing, Reserve -> Reserve Plug...).

- **Orders land at once** (docs/archive/OFFICERS.md OF0): `IssueGoal(d, goal)` sets `d.Pending` and `UpdateDivisions` swaps it in
  on the next tick; a newer goal replaces a pending one. `Direct(squad, act)` queues a plain order to one company the same
  way (given in a planning pause, they all go out when the battle runs on); when it lands the squad gets `Override = true` and its sergeant leaves it alone until the next goal.
- **Leaders:** `LeaderCheck` notices a dead sergeant (morale -8 for his men) and promotes the best man
  left after 10 s. His aura is in `UpdateMorale`.
- **Where divisions come from:** `ArmySpec.Divisions` (a list of `DivisionSpec`) plus `Company.Division`, read by
  `BuildDivisions` in the constructor (not in sieges). The campaign fills them from `CampaignState.Divisions`
  (`Campaign.WithDivisions`); `Armies.Divide` splits any big army into a horse wing and two foot battles (enemy lords and
  quick battles), filled to `Armies.DivisionFill` (6) so there is room to move companies in deployment, at most
  `Armies.DivisionCap` (8) each; each split division gets a nature (`DivisionSpec.Traits`); while the captain would still lead more than
  `Armies.CommandCap` (10), spare foot joins the battles and the bows get a division of their own. On posts (OF3): the horse
  rides both wings when there are 2+ companies and 60+ men (Left horse Veteran, Right horse Hothead), else the right; the
  battles stand on the front line; the bows skirmish (Loose); foot still over the cap waits as "The reserve" (Reserve:Wait).
  Every officer's skill is `Armies.OfficerSkill(army)` (average tier x 1.1 + level x 0.35, 1-9). The AI's stances come from
  `AiCommand(team)` / `AiStance`: Hold -> Charge when at blows or within 25 m, Hold -> Advance after its wait (by temper) or
  under arrows, Advance -> Charge within 20 m, Guard -> Swing once the line is at blows (or twice the wait), Wait -> Plug.
  Skirmishers: Loose -> Screen while enemy horse is within `HorseThreat` (60 m) and the lines are not locked, Loose -> Harass
  once the front line is at blows, and back to Loose when neither holds (Screen lets go at 75 m, so it does not flicker).
- **The command cap:** `Battle.Deploy` fields at most `CommandCap` companies the captain leads himself (`Leads`: not allied,
  not in a division, not an assault); the rest wait in `reserves` with `Held` set and march on (`Reinforce`) only when
  `OpenSlots(team)` > 0, i.e. one of his own companies is spent (no man standing unrouted), folded or split. Budget reserves
  (the field's man `Cap`) keep the old 60%-strength rule, and also need a free slot if the captain would lead them. Applies to
  both teams. Test `CommandCap`.
- **Sergeants that matter (docs/archive/SERGEANTS.md, `BattleCommand.cs`):** the tray (`ReservesOf`, `CallUp` (immediate at time 0
  and recorded in `Replay.Setup`, else a rider of `CallUpDelay` s, `Frame.CallUps`), `Assign` in deployment); horn plans
  (`SetHornPlan`, `SoundHorn`, `Division.Horn`/`PendingHorn`, `Frame.Horn`, `GoalOrder.Plan`); questions were dropped in
  docs/archive/OFFICERS.md OF0; `WitsGrade` = the better of a company's grade and its
  sergeant's (`SergeantGrade`); voice (`InVoice`, `VoiceReach` 25 m; moot while orders land at once); natures (`Division.Traits`, `Has`). UI in
  `Hud.Command.cs` (tray, division colours and boxes) and `Hud.Divisions.cs` (cards, horn route). Tests in
  `Tests/SergeantTests.cs`; shots with `IRONFIELD_SHOTS_FROM=sergeants`.
- **Company size:** campaign companies hold `Rules.Cap` places (22 x ArmyScale = 66, horse 16 x 3 = 48), a man taking
  `TierWeight(tier)` places, so 60-70 men of the line and fewer elites. `Armies.Large` (quick battles, bench, scale tests)
  sizes its companies the same way (`FullCount`); `Armies.Random` keeps its small base counts for the many small test battles.
- **Distance:** each side stands `Battle.Stand` (35 m) behind the old 30 m line, about 130 m apart; `MapRadius` grows by
  `Stand - 15` so the rear lines keep room, and the forest clearing's ring of woods moves out with it.
- **Replays:** posts and stances you give are recorded (`Frame.Goals`, `GoalOrder.Post`/`Stance`) and re-issued on playback; the AI's are recomputed. Direct orders
  are recorded when they land, as ordinary order changes.

### 4.10 Ground (docs/archive/TERRAIN.md)

The field has three layers on top of the height map. Each 2.5 m cell has a `GroundKind` (`TerrainGround.cs`, rules per
kind in `Data/ground.json`: pace for foot and horse, tiring, formation order, charge, reach, cover, stumbling). Line features
(`TerrainFeatures.cs`: hedges, fences, rails, planted stakes) block movement and give cover; `Feature.Stops(mounted)` says
who they stop. A field's shape comes from a `FieldLayout` (`TerrainLayouts.cs`) the seed (or the campaign) picks.
A battlefield river has one water level along its course (`River.Levels`, set by `Terrain.LevelRivers` from the uncut banks;
`World.RiverWater` draws the surface at it), and its bed is cut a set depth under that level (`Depth`, 0.3 m at a ford), not
under the local ground: cut below the ground, a field sloping across the river left its bed above the water in grid-sized
grass blocks. Its bridge lies square across the river where the road crosses (`BridgeTheRoad`); the road meets it at a slant.
The campaign map's rivers (`Levels` null) still cut `Carve` below the ground.

- **Moving and fighting:** `Move` reads the cell's pace and order; `Hit` reads slope (high ground) and the kind's reach and
  charge; `Tire` reads its fatigue. Arrows look along their flight for cover (`Covered`).
- **Sight** (`BattleSight.cs`): every 0.5 s each side works out which enemy companies it sees. Crests and woods hide;
  `Visible(s, team)` is what the AI and the HUD may use.
- **Pathing** (`BattlePath.cs`): only when the straight way is barred (`WayBlocked`), a company follows a cached flow field.
  `Via` -> `PathVia` steers each man. Houses close cells; hedges and fences close only the cells within a man's width
  (`Clearance`: 0.4 m on foot, 1 m for horse, past the feature's own thickness) and bar the steps between cells that cross
  their line (`EdgeBlocks`, read by `FlowField.Dir` too), so a gate narrower than a cell stays open. The screen's dotted order line (`Route`) builds its own field and never touches the
  battle's cache, so looking cannot change what happens.
- **The AI on the ground** (`BattleGround.cs`): `Survey` names the places worth holding (crest, knoll, wood edge, ford,
  bridge, hedge, village); the general holds good ground for a while (`HoldsGround`), keeps anchors dry (`DryAnchor`),
  picks firm going for horse (`HorseGoing`, `HorseFlank`), plants stakes; divisions snap to good ground and lie in ambush.
- **From the campaign** (`Campaign/Ground.cs`): `WorldMap.BattleGround` picks the layout from the map cell, `Province.Wet`
  (daily rain) and the season set `TerrainParams.Wet`/`Season`, and `Favour` puts the side that chose the ground on it.
- **On screen:** the ground line and order warnings (`Hud.Ground.cs`), the ground map (M), ground effects and sounds
  (`BattleScreen.GroundSteps`: splashes, mud, falling leaves; Splash, Squelch, Rustle and Hollow cues, played near the
  camera, so the sim stays silent about footsteps).
- **Tuning:** `--grounds n` fights the same army on both sides on each layout, twice a seed with the ground chosen by each
  side in turn. Layouts the chooser cannot change come out exactly even; a Ridge gives the chooser most fights.

### 4.11 Determinism and replays

`Replay.cs` records the seed, armies, options, start positions and, per frame, `dt`, the player's input and any orders
that changed. `Replay.Play()` reruns it; `--replay` checks the outcome matches. Anything in the sim that is not driven by
the seed and those inputs breaks this. Use `rng` (the battle's `Random(seed)`) for every roll, and do not iterate a
`Dictionary`/`HashSet` in a way whose order matters.

---

## 5. The campaign simulation

### 5.1 State and saving (`Campaign/CampaignState.cs`)

`CampaignState` (`campaign.S`) holds everything saved: `Hours`, `Gold`, `Parties`, `Settlements`, `Provinces`,
`Factions`, `Wars`, `Characters`, `Contracts`, `Pacts`, `Log`, the pending `Event`, `Captain` (your `CaptainState`), and
the `Rng` state. All plain public fields, serialised with System.Text.Json (`IncludeFields`). Anything not in
`CampaignState` is lost on save. Properties marked `[JsonIgnore]` are derived.

Key classes:
- `Party`: a band on the map (`Kind`: Player, Lord, Bandit, Garrison), `Pos`, `Goal`, `Companies`, `Prisoners`, `Food`, `Faction`.
- `CompanyRecord`: a company: `Name`, `Role`, `Cohesion`, `Stacks` (list of `TroopStack`), `Officer`, `Hero`, `Honours`, `Ledger`.
  `Men`, `Main` (largest stack) and `Type` are derived.
- `TroopStack`: `Troop` id, `Men`, `Wounded`, `Xp` pool. `Ready` = men the pool can promote.
- `Settlement`: `Kind` (Village, Town, Castle), `Faction`, `Owner` (party id or -1), `Recruits`, `Garrison`, `Mercenaries`,
  `Prosperity`, `Unrest`, `Buildings`, `Tax`.
- `FactionState`: `Ruler`, `Marshal`, `Objective`, council data, `Treasury`.

**Save versions:** `CampaignState.CurrentVersion` (now 4). Older saves are refused with a clear message, not migrated
(`RefuseOldSave` test). If you change the save shape in a way old saves cannot load: bump the version (old saves will then
be refused). Adding a new field with a sensible default does **not** need a bump: missing JSON fields keep their default.

`SaveFile(path)` writes a temp file first and keeps a `.bak`; `LoadFile(path)` falls back to the `.bak`. Where saves go is
`Saves` (Campaign/Saves.cs): a folder a campaign under `CampaignState.SaveDir` (`IRONFIELD_SAVES` if set), with rotating autosaves,
a quicksave, named saves, a `.meta` card and a map picture each. Layout and rules: docs/SAVES.md.

### 5.2 Randomness

The campaign uses `Rng` (in `CampaignState.cs`; its state is saved in `S.Rng`) through `campaign.rng`: `Float()`,
`Next(n)`, `Range(a, b)`, `Chance(p)`, `Pick(list)`. Use it, not `Random`, so a loaded save continues the same way.

### 5.3 Time (`Campaign.cs`)

`Tick(hours)` advances in 0.25 h steps and **stops early** when `Encounter` (a hostile party caught you or you it) or
`Arrived` (you reached a settlement) is set; the map screen shows that and clears it. Each step:

- `Hourly()` when the hour changes: AI thinking (`LordThink`, `BanditThink` in `CampaignAI.cs`), contracts, sieges, summons.
- `Daily()` when the day changes: healing, drill, food (`EatDaily`), `FactionAI`, sieges, diplomacy, events, then
  `FiefsDaily` and `CareerDaily` (rulers, councils, rank beats, win/loss).
- `Weekly()`: upkeep, income, garrisons, prisoners, desertion, relations.
- `Move(h)`: parties move toward their goal or chase target, at `Speed(p)` times road/terrain factor.
- `Encounters()`: a grid finds nearby pairs; `Clash(a, b)` makes AI fights resolve at once (auto-resolve) and a fight with
  you set `Encounter`.

Fields the map must show once and then clear: `Encounter`, `Arrived`, `Report`, `Beat`; and the saved `S.Event` (an event
waiting for your choice).

### 5.4 Battles from the campaign (`CampaignBattle.cs`, `Rules.cs`)

1. `PrepareBattle(enemy)` (or `PrepareAssault(settlement)` in `CampaignSiege.cs`) builds a `BattleSetup`: both armies via
   `Rules.Army(...)` (each `CompanyRecord` -> a battle `Company`, morale from cohesion, traits, honours), `BattleOptions`
   from your perks, gear, the weather (`Weather.For`), the ground (`WorldMap.BattleGround`), and a seed.
2. The screen fights it; `FinishBattle(result, setup)` -> `Apply(result, side0, side1, ...)`.
3. Or `AutoResolveEncounter()` -> `Rules.AutoResolve(...)`: compares `Might` (Strength x (1 + `DrillWeight` x drill), so drill
   counts as in a fought battle: `--agree N` measures it) with +-15% luck and a tier edge, spreads
   losses toward lower tiers, and produces the same `BattleResult` shape -> the same `Apply`.
4. `Apply` turns the result into state: fallen men become wounded or killed (by armour), XP into stack pools, loot, ransom,
   prisoners, renown, officers, honours, skills; returns a `BattleReport` for the results panel.

`CompanyResult.Id` == `CompanyRecord.Id`: that is how results find their company.

### 5.5 Player actions (`CampaignActions.cs` and the layer files)

Every action the UI can take is a public method on `Campaign` that **returns `string?`: null on success, otherwise the
reason, in UPPER CASE, shown to the player**. Check every precondition first and change nothing if one fails:

```csharp
public string? BuyHorses(Settlement s, int n)
{
    n = Math.Min(n, s.Horses);
    if (n <= 0) return "NO HORSES FOR SALE";
    if (S.Gold < n * HorsePrice) return $"NEEDS {n * HorsePrice} CROWNS";
    S.Gold -= n * HorsePrice;
    s.Horses -= n;
    Player.Horses += n;
    return null;
}
```

The UI calls it as `note = C.BuyHorses(s, 1) ?? "BOUGHT";`.

### 5.6 The layers

The campaign was built in steps F1-F9 (see `docs/archive/CAMPAIGN_OVERHAUL.md`); each layer is one file:

| Layer | File | Core ideas |
|---|---|---|
| Companies and stacks (F1) | `Companies.cs` | A company holds stacks of troop types; XP pools promote men one by one along upgrade lines; honours from history. |
| Cultures (F2) | `Factions.cs`, `Data/factions.json` | A realm's culture decides village recruits and promotion lines. |
| Companions as people | `Personality.cs`, `CompanionTalk.cs`, `Errands.cs`, `Memorial.cs` | Manner, tastes, spirits, bond, ambition; talk and words; errands and fief keepers; the stone. No dice. `Fit(ch)` is the one test of "able to serve". See docs/COMPANIONS.md |
| Characters (F3) | `Characters.cs` | Lords, companions, wanderers. Opinion = base (culture, traits) + memories that fade. `OpinionOf(a, b)`, `Remember(...)`. |
| Skills (F4) | `Skills.cs` | Skills rise by doing; a perk per 25 points. `Has("Perk")`, `Skill("Name")`, `Practise(...)`. |
| Career (F5) | `Career.cs` | Ranks FreeCompany -> SwornSword -> Vassal -> Lord -> Marshal -> King, derived from the world, except that Lord reads the granted title (count or higher: docs/PEERAGE.md). Thresholds are constants at the top of the file. The council every 14 days grants fiefs, elects a marshal, sets the objective, votes on war. |
| Fiefs (F6) | `Fiefs.cs` | Prosperity and unrest, taxes, buildings, revolts at unrest 70+, defection at 100; vassals with standing orders. |
| Diplomacy (F7) | `Diplomacy.cs` | War exhaustion, peace terms (`Terms`), alliances, tribute, hosts and summons. |
| Events | `Events.cs`, `EventConditions.cs`, `EventVerbs.cs`, `EventDirector.cs`, `Data/events/*.json` | Storylets drawn at moments by the director; choices pay costs, roll checks, apply verbs. See 8.3. |
| Houses, bonds, wants (LD0, LD2, LD4) | `Houses.cs`, `LordBonds.cs`, `Wants.cs` | Every lord has a house and kin; heirs come from the house. Bonds (kin, feud, friend, rival) add to `OpinionOf` and steer armies. Each lord wants one thing (`WantsDaily`); `HelpedWant` credits you when you bring it about. All on the kin dice `KRng`. |
| Talk, halls, marriage (LD3, LD5, LD6) | `Talk.cs`, `Data/talk.json` | `TopicsFor` lists what can be raised, `CannotAsk` why not, `Odds` the chance, `Say` rolls it and `Grant` applies it. Lines are data (see 8.6). |
| Favours and the audience | `Favours.cs`, `Audience.cs` | What lords owe, lend and do; the talk screen's spoken replies (docs/pre-demo/AUDIENCE.md) |
| The roll and the company (L1-L8, C1-C14) | `Roll.cs`, `Natures.cs`, `Ties.cs`, `RollChoices.cs`, `Camp.cs`, `CampEvents.cs`, `CampTalk.cs`, `Remembered.cs`, `Legacy.cs` | Up to six named men a company (`Soldier` in `CompanyRecord.Roll`), each one man of his stack: faces, a nature, ties, deeds. Fates come from the battle (`RollFought`) or the dice (`RollFates`); `SyncRoll` keeps the roll inside the stacks. Your hand: `ChooseSergeant`, `Mention`, `Arm`, `Pension`, `MoveMan`. The camp, its events and talk read the roll; the fallen go to `S.Fallen`, cairns and the book; `S.LastFight` keeps the last battle for the party screen. Own dice `RollRng`. |
| Pacing (F9) | `Pilot.cs`, `BalanceReport.cs` | A scripted captain plays headless; `--pacing` reports days per career stage. It also keeps the roll (chooses sergeants by nature, mentions the day's best man, pensions the old) and counts it. |

### 5.7 Balance values

Tunable numbers live in `Balance` (`CampaignState.cs`), read with `Balance.Get()` (in `Campaign` there is the shortcut `B`).
`Data/campaign.json` overrides them at runtime. Keep both identical (rule 4). Career thresholds (renown for ranks, council
days) are `const` in `Career.cs`, not in `Balance`.

**Army scale.** `Balance.ArmyScale` (3) multiplies every count of men in the campaign: company places (`Rules.Cap`), your men
limit, bands, garrisons, recruits, horses for sale. Base numbers in the code and in `campaign.json` stay at the old size; when you
write a new one:
- a count of men: `Scaled(n)` (in `Campaign`), e.g. `NewCompany(troop, "infantry", Scaled(20), 0)`;
- a price, reward or skill gain paid **per man** (wages, levies, loot, ransom, promotion, food), or worked out from
  `Rules.Strength` (which grows with men): wrap it in `Rules.PerMan(x)`, so a 3x army costs and earns what the old one did.
With `ArmyScale` set to 1 the campaign plays exactly as it did before the overhaul; compare `CampaignRun`'s printed pressure
line at 1 and 3 to find a value that was missed.

---

## 6. Screens and interface

### 6.1 `ScreenHost`

The MonoGame `Game`. `Mode` is Title, Map or Battle; `Update`/`Draw` call the current screen. It owns shared things:
`Art` (sprite atlas), `Font`, `Shading` (null if shaders failed), `Ctl` (controls), `Audio`, `Quality`, and the
`SettingsPanel` overlay. If the shader pipeline throws on the map, it falls back to `Quality.Low`.
Campaign battles go `MapScreen.OnBattle` -> `StartCampaignBattle` (autosaves) -> `BattleScreen.BeginCampaign` ->
... -> `FinishCampaignBattle` -> `Campaign.FinishBattle` -> `MapScreen.ShowResults`.

### 6.2 The `Ui` kit (campaign screens)

Immediate mode: every frame, panels are drawn and clicks tested in one pass. There is no retained widget tree.

| Call | Does |
|---|---|
| `ui.U(v)` | scale a design size by the UI scale (always wrap pixel sizes in it) |
| `ui.Panel(r)`, `ui.Rect(r, c)`, `ui.Frame(r, c, t)` | backgrounds and borders |
| `ui.Text(s, x, y, colour, scale)`, `TextC` (centred), `TextR` (right-aligned), `TW` (width) | pixel-font text; scale 2 normal, 1 small |
| `ui.Button(r, label, enabled, note, active)` | draws a button, returns true on the frame it is clicked |
| `ui.Hover(r)`, `ui.Clicked(r)` | hit tests |
| `ui.Bar(r, frac, colour)`, `ui.Portrait(type, box)` | bars and troop portraits |

In `MapScreen`, `Modal(w, h, title)` opens a centred dimmed panel and returns its rectangle; `note` is a string field that
`Note(r)` draws at the bottom of the panel (set it to an action's error, or a confirmation). `panel` (a `PanelKind`) says
which panel is open; set it to `PanelKind.None` to close. Colours come from `Style` (`Style.Text`, `Style.Dim`,
`Style.Accent`, `Style.Ok`, `Style.Warn`, `Style.Bad`, `Style.Foe`).

### 6.3 `MapScreen`

- `Update` handles keys (P party, K skills, L lords, R realm, ...), the camera, clicks on the world, and advances time.
- `Draw` renders the 3D map and parties, then `DrawUi()` (in `MapScreen.Hud.cs`) draws the HUD and whichever panel is open.
- The settlement screen is a street (`MapScreen.Street.cs`): the place painted across the screen at a scale set by the screen's
  height (`ui.S` swapped for the painting), its buildings clickable (`spots`, `Signs`). Each building holds a few tabs
  (`TownPlaces`, `CastlePlaces`, `VillagePlaces`); a click opens its business from below (`Business`) with those tabs on a rail.
  Tabs no building holds (REST, FOOD, FORAGE, CAPTIVES, HARBOUR) are errands on the bottom bar (`ErrandBar`). `tab == ""` is
  the bare street; Esc steps out of a building, then leaves. `TownTabs` picks the tabs a place has now; `TabBody` calls one
  method per tab: `RecruitTab(s, body)`, `MarketTab`, `TrainTab`, `RestTab`, ... To add a tab, add its name to `TownTabs`, to
  a building's list (or leave it out for an errand), and a `case` in `TabBody`.

### 6.4 `BattleScreen` and `Hud`

`BattleScreen` wraps a `Battle`: two views blended by an eased camera, **field** (third person, you fight) and **command**
(orbit camera and a cursor, you direct companies). They are two games with two HUDs that never show together
(docs/archive/PLAYTEST.md PT4, "As rebuilt"). Input in `BattleScreen.Controls.cs` (`FieldControls`, `CommandControls`), orders in
`BattleScreen.Orders.cs` (`Command(Cmd)`, drawn lines), the fight view's own orders in `BattleScreen.Fight.cs` (`ListenArm`:
number keys pick the arm that listens; `LookFoe`, `HoldKey`: orders go where you look), rendering in `BattleScreen.Draw.cs`.
`Hud.cs` holds what both views share (layout, hit tests, flags, hover cards); `Hud.Deck.cs` draws the command view (`TopBar`,
`CaptainPlate`, `Cards`, `OrderDeck`; `LayoutOrders` decides which buttons the chosen companies get, `Lit` which are gold,
`Info` each order's name, icon, key and hover line); `Hud.Fight.cs` the fight view (`Vitals`, `ArmChips`, `Wheel`, `OrderToast`).
The command view runs at the battle's speed (`Speeds`, x0.25 to x3); the sim keeps the captain's guard meanwhile
(`Battle.Guard`, `SelfGuard` in BattlePlayer.cs: he faces and blocks the nearest foe winding up at him, never parries or
strikes; test `CaptainKeepsGuard`). To add an order to the deck: a `Cmd`, an `Info` entry, a case in `BattleScreen.Command`,
and a line in `LayoutOrders` saying when it shows.

**First person** (`BattleScreen.FirstPerson.cs`, `FpRig.cs`, `Puppet3D.FirstPerson.cs`, `Hud.Perspective.cs`). `FpRig` is headless and
only reads the unit: each frame it finds the pose the sim asks for (a cut's path follows `SwingProgress`, so steel meets men when the
sim says so), carries a change of pose over on a spring, and adds sway, stride and recoil. Hands are in camera space and drawn with
a 62 degree lens of their own after clearing depth; `ReinHand` converts between the two lenses. `fpK` eases the camera from the
shoulder into the head; `FirstPersonView` looks along a direction, never at a point near the eye (a shake would whip the view round).
The wounds and the veil are screen drawing; nothing here may write to the sim (replays).

### 6.5 Controls

`Controls.cs`: the `Act` enum lists every bindable action; `Controls.Defaults` maps them to keys or mouse buttons; players
can rebind in `controls.json`. Read input with `ctl.Pressed(Act.X)`, `ctl.Down(Act.X)`. New actions should also appear
in the F1 help (`Hud.Help`). Some map keys (P, K, L, R) are hard-coded in `MapScreen.Update`.

---

## 7. Rendering and sound

There are no bought art, texture or pre-rendered WAV/OGG files. The images are the baked unit sprite PNGs, and battle units also use the generated modular mesh pack `Data/meshes/units3d.bin` (below); terrain meshes are built at startup, SFX and ambient beds are synthesised in code, and music renders live from compact JSON scores through a 61-voice micro-sample bank (`Data/audio/instruments.bank`).

- **Sprites:** `SpriteSheet.cs` paints every body part, for every look, view (front/side/back) and side colour, using
  `Painter.cs` materials (`SpriteSheet.Paint`), and the sheet packs them into a 1024x1024 atlas. Keys look like `helm.kettle.f/0`.
  A new `Look` part needs painting code here, then a bake.
- **Menu soldier pictures** come from the 3D models (`Portrait3D.cs`), not from the sprites; the 2D rig is the Low-quality / pixel-art-off path. A bake of 2D parts from the meshes was tried and reverted (2026-12-04): the 2D rig's proportions differ, so parts overlapped and gear shrank. Camp and other shots show 2D men unless run with `IRONFIELD_QUALITY=High`.
- **Sprites as PNGs:** the painting code is the pipeline and the PNGs in `Data/sprites/` are the product: `new SpriteSheet()`
  loads them (`SpriteBake.Load`) and paints from code only when no `manifest.json` is found (working directory first, so an
  edited PNG shows even with `--no-build`, then next to the game). Layout: `parts/KEY.png` one master per team part, painted
  in palette 0 (Azure); `neutral/KEY.png` horse and beast coats and men's faces; `sides/<standard|colorblind>/<p>/KEY.png` a
  palette's own copy where a colour swap cannot make it (the side's charge on tabards, shields, flags, caparisons, and a few
  colour clashes); `manifest.json` the parts in paint order and per scheme and palette the colour swap master -> side. Every
  other side's part is the master with its colours swapped, so a master edit reaches all nine sides as long as team cloth
  keeps the master's team colours. `--bake-sprites` writes only missing PNGs (hand edits survive) and always rewrites the
  manifest; `--force [filter]` repaints from code; `--check` lists PNGs that differ from what the code paints. A freshly
  baked set loads to exactly the painted atlas. Gotchas: keep a PNG's size (the rig reads metres from pixels; `SpritesBaked`
  fails otherwise); semi-transparent pixels load premultiplied; save 8-bit, not interlaced (`Png.Decode` refuses otherwise).
  `Puppet.cs` draws each unit as part sprites on a 3D skeleton, posed from its action state.
- **3D unit meshes:** `Data/meshes/units3d.bin` is the generated rigid modular part kit normally drawn in battle; `units3d_tex.png` beside it, if there, holds its painted textures (BLOCKBENCH_REMAKE_PLAN.md). `Mesh3D.cs` loads the
  custom IMSH triangle-soup format (position, normal, material-slot id, grayscale AO), `Puppet3D.cs`/`Unit3D.cs` place parts procedurally
  for every soldier and LOD tier, and `Shaders/unit3d.glsl` resolves material slots, procedural surface detail, outlines and palette swaps.
  The sprite puppet remains for fallback paths and some effects, but it is not the 3D authoring target. Authoring, pivot spaces, material slots,
  budgets and validation live in `tools/gltf/MODELING.md`; visual construction, silhouette, reference sheets and the game-render acceptance gate live in
  `tools/gltf/STYLE.md` and `tools/gltf/reference/`. Never treat it as ordinary character modelling: rigid parts, no skins, no animation,
  no textures, exact pivots, and triangle budgets that multiply through camera and shadow passes. `IRONFIELD_MESH_PACK=/path/pack.bin` previews an
  experimental pack in the real renderer without overwriting `Data/meshes`; it replaces the whole pack, so partial experiments should first be merged with
  `tools/gltf/merge_pack.mjs`.
- **World:** `World.cs` builds the terrain mesh, foliage, towns, water and the minimap from `Terrain`. The build has two
  halves: `new World(terrain)` makes every mesh and image with no GraphicsDevice (safe off the main thread; the campaign
  map's runs behind the loading screen), and `Upload(gd)` sends them to the GPU. The CPU half runs its rows and tiles in
  parallel (terrain and minimap rows, foliage and field tiles, road ribbons), each part built on its own `Mesh` and laid
  into the one mesh in the old order, so the result is the same to the byte. Ribbons and plots work each corner out once.
  `--world-bench [seed]` prints ms and vertices by stage and a `Checksum()` of the result: a faster build must keep the
  checksum (2026-11-15: 7.5 s -> 0.4 s on seed 11, same checksum on campaigns in all four seasons, battle fields and sieges).
  The ground colour asks `Terrain.WaterDepth`, which asks `River.Within`, an exact grid of the river's segments; a full
  `River.Dist` scans every segment (3.5 us a call) and was most of the old build time. `WorldMap.Height` uses it too.
  Drawing culls by box against the camera's (or the sun's) frustum: the terrain's index buffer is laid out in 32x32-cell
  blocks (`TerrainBlock`, `DrawTerrain`), foliage, fields and roads in 48 m tiles; tiles in view that sit next to each
  other in the buffer go out as one draw call. Water, features and the skirt are always drawn. The block layout changed
  the checksum once (2026-11-15); the triangles are the same. `World.RenderCost` (and `render.txt` in battle and campaign
  shots) gives terrain triangles drawn, tiles seen, draw calls and triangles for the camera and shadow passes: the open
  campaign map draws ~29k of its 228k terrain triangles and ~250 tiles in ~70 calls. Shots differ run to run (map life,
  clock), so compare render costs, not pixels.
- **Shaders:** plain GLSL in `Shaders/`, compiled at runtime by `GlslEffect.cs`. `Shading.cs` runs the pipeline (shadow map,
  scene target, post pass with FXAA). Quality High = shadows + post, Medium = no shadows, Low = fixed-function. GLSL rules
  are in the README "Shaders" section: render targets sample upside down on GL, vertex shaders end with `FIXUP_POSITION`,
  no MSAA (breaks Mesa/Xvfb).
- **Light:** `Sky.cs` sets sun, ambient and fog from the hour and weather.
- **Sound and music:** Everything runs at 44.1 kHz (`Synth.Rate = 44100`). `AudioSynth.cs` and its partials
  (`AudioSynth.Combat.cs`, `AudioSynth.Creatures.cs`, `AudioSynth.World.cs` — static class `Synth`, pure maths, headless)
  synthesise all 96 `Cue`s in 3–4 versions plus a muffled, echoing `Far` copy for world cues, and 16 looping ambient `Bed`s
  (battle wind, gallop, din, roar, march, rain; world birds, crickets, town, surf, river, forest, blizzard, tavern, forge,
  omen drone). Music is 68 hand-authored scores in `Data/music/*.json` (`MusicScore.cs` / `MusicLibrary`): front-end themes,
  7 cultural map suites (day, night, peace, host) plus winter and omen pieces, settlement interiors and sacred sites, 13
  four-stem adaptive battle suites (`Deploy`, `Skirmish`, `Melee`, `Crisis`), and 12 battle/campaign stingers. Scores render
  through `AudioBank.cs`, which loads the 61-voice multi-zone instrument bank (`Data/audio/instruments.bank`, built by
  `tools/build_bank.py`, with procedural oscillator fallback), and stream in 44.1 kHz stereo chunks through one
  `DynamicSoundEffectInstance` and shared `StereoHall` reverb (`AudioStreamer.cs`). `Audio.cs` (`AudioEngine`) synthesises
  cues and beds on background workers, sorts `Battle.Sounds` (cap 256, player cues protected) by listener distance with
  per-family caps, applies horn/spectacle sidechain ducking, scales beds by `Settings.AmbienceVolume` (`SetBed`), and drives
  contextual map/interior/battle music (`BattleScreen.Soundscape`, `MapScreen.Soundscape`). The sim emits cues with
  `Sound(Cue.X, pos)` into `Battle.Sounds`; buttons tick on hover (`Ui.OnHover`) and a page turns when a map screen opens.
  No audio device means silence, not a crash. `--sounds dir [filter]` writes matching cues, beds and stereo scores as WAV
  files to listen to; `SelfTest.SoundsMade` checks the bank, validates all 68 scores (`MusicLibrary.Validate`), and verifies
  levels and loop seams.
  Music is kept steady on purpose: `MusicDirector.cs` (headless, checked by `SelfTest.MapMusicSteady`) chooses the map's
  music and `AudioEngine.UpdateMapMusic` starts what it asks for. A town or hall screen's piece starts once it has stayed
  open 1.5 s, and another screen of the same visit takes over only after 6 s (flicking tabs used to swap the music every
  second); open-map pieces play to their end with 5–9 s of quiet between (the old 12–16 s left only the hissy beds);
  only dread lasting 6 s may cut one, never within 30 s of the last change; an enemy lord's host near (not brigands) only
  colours the next pick; after a visit under two minutes the map piece resumes where it was left (`AudioStreamer.PlayPiece`
  `startSec`); and a battle's victory/defeat piece plays out on the map. In the streamer every gain change is a ramp: a
  new piece fades in and each piece it replaces fades out from its own current gain, so a change mid-crossfade never
  clicks. Each score's
  `masterGain` was set so pieces sit near −20 dB RMS (measured from `--sounds` renders); keep new scores near that.
  Beds of raw noise must be band-limited and dark: plain white noise at 44.1 kHz reads as loud static (the old rain bed
  did), and so did noise bands above ~1.5 kHz (the old river at 680/1950 Hz and forest at 2.4 kHz, now 300/820 Hz and
  1.2 kHz under a low-pass).

Check visual changes with the screenshot commands in section 1 and look at the PNGs.

---

## 8. Data files

All in `Data/`. `troops.json`, `factions.json` and `events/*.json` carry `//` comments that explain their format; `campaign.json`
uses a `_comment` key instead. Keys match C# field names case-insensitively.

### 8.1 `troops.json`

`{ "mounts": [...], "troops": [...] }`. A troop:

```json
{ "id": "levies", "name": "Levies", "class": "Infantry", "culture": "common", "tier": 1,
  "upgradesTo": ["shieldmen", "spearrunners", "bowmen", "outriders"], "cost": 10, "upgradeXp": 60,
  "hp": 70, "damage": 16, "armor": 1, "reach": 1.6, "windup": 0.5, "recover": 0.7, "speed": 3.6, "block": 0.35,
  "look": { "head": "cap", "body": "tunic", "legs": "cloth", "feet": "boots", "hands": "skin", "shield": "round", "weapon": "axe" } }
```

Optional: `range`, `ammo`, `pierce`, `reload`, `vsMounted`, `mount` (a mount id), `leader`. Look values must be from the
lists in `Look` (`Units.cs`). `Troops.Validate` refuses broken data at load (missing links, upgrades that do not raise the
tier, unknown look parts, cavalry without a horse) and `TroopTree` checks every troop is reachable from `levies`.

### 8.2 `factions.json`

`cultures` (id, name, root troop, text) and the realms: name, palette, culture, and `lines` (the troop each role fields at
tiers I-VI, six troops (`Troops.MaxTier`); each must be an upgrade of the one before, or the same).

### 8.3 `events/*.json` (docs/pre-demo/EVENTS.md)

One file a theme (`road`, `camp`, `court`, `fief`, `war`, `faith`, `wild`, `town`, `sites`, `origins`, `traits`, `aura`, `fallen`,
`world`), each `{ "events": [ ... ] }`. A storylet:

```jsonc
{ "id": "ford_toll", "moments": ["road"], "when": ["river", "!in"], "cooldown": 40, "scene": "ford",
  "cast": { "lord": { "where": ["near", "!enemy"], "optional": true } },
  "title": "The Toll at the Ford", "text": "... {lord} ...",
  "choices": [
    { "label": "Pay the toll", "cost": ["gold:40"], "outcome": { "text": "...", "do": [] } },
    { "label": "Wade the shallows", "check": { "skill": "Logistics", "against": 30 }, "hint": "The river is running high.",
      "pass": { "text": "...", "do": ["cohesion:1"] }, "fail": { "text": "...", "do": ["horses:-2", "food:-2"] } },
    { "label": "Follow the dead man's map", "outcome": { "text": "...", "do": ["flag:map"], "then": { "id": "map_found", "days": [7, 10] } } } ] }
```

- **Moments** (`Campaign.Moments`): `road` (moving), `camp` (the evening, away from a place), `arrive`, `town` (six hours in a place),
  `battle` (just fought), `province` (a new one), `week`, and `site` (a site reached; `Sites.cs` raises it). The director
  (`EventDirector.cs`) checks hourly: after the quiet since the last event (`Balance.EventQuietMin/Max`, heavier events more) and
  under the weekly cap of drawn events (`EventWeekCap`), a moment's chance (`EventRoad`, `EventCamp`...) rising when overdue
  (`EventOverdue`) draws one that fits, by weight x freshness (its theme and itself seen lately) x fit (more conditions, more fit).
- **Conditions** (`when`, `needs`, a cast role's `where`, a follow-up's `when`): `[!]key[:arg][op number]`, op `< <= > >= = !=`.
  Global keys are `Campaign.GlobalConds` (`season:winter`, `gold>=100`, `trait:Lionheart`, `origin:poacher`, `in:town`, `land:Forest`,
  `chose:event.N` (1-based), `flag:x`, `omen>=12`...); role keys `Campaign.CastConds` (lord `near`/`friend`/`cold`/`hates_liege`,
  man `nature:Bold`/`tie:Rivals`/`veteran`/`hurt`, settlement `fief`/`unrest>=50`/`kind:Village`...).
- **Cast:** roles `lord`, `companion`, `man`, `other` (found from the man's ties), `settlement`, `site`, `band`, `company`; holes
  `{role}` plus `Campaign.FreeHoles` (`{realm}`, `{liege}`, `{rival}`, `{home}`, `{field}`, `{dead}`, `{fallen}`...). A role the code fills
  (`optional` with no `where`) is never searched for.
- **Choices:** `cost` (gold/food/horses, paid first, bars the choice if you cannot), `needs` (conditions; `why` overrides the
  reason shown), one `outcome`, or a `check` (`skill`, or `man`: man/other/companion, `nature`, `trait`; `against`) with `pass`/`fail`
  and optional `great`/`awful` (the outer `EventCheckEdge` of each side). Odds = clamp(0.5 + (score - against) / `EventCheckSpread`,
  `EventCheckFloor`); a skill scores 20 + the skill, a man 25 + battles, mentions, nature. The odds shown are the odds rolled.
- **Outcomes:** `text`, `do` (verbs, `Campaign.Verbs`: numbers like `gold:-50`, words like `quest`, `bounty`, `man_deed`), `deed`
  (for `man_deed`), `then` (a follow-up queued `days` later about the same cast, kept 10 days while its `when` waits).
- Events the code raises (`Campaign.CodeRaised`: burial, cairns, the Flame, the rival, envoys, brigand kings...) have no moments;
  `Force` raises one now or queues it ahead of everything drawn. `ValidateEvents` (test `EventsValidate`) refuses unknown keys,
  conditions, holes and verbs, a check without a hint, an unused verb.

### 8.4 `campaign.json`

Overrides for every `Balance` field (section 5.7), plus optional `Buildings`, `Honours` and `Skills` lists (built-in
defaults are used when empty). `BalanceMatchesData` fails if a number here differs from its C# default.

### 8.5 `names.json`

Name lists for lords, companies and places (`Names.Get()`).

### 8.6 `talk.json`

What lords say (`TalkLines`, read by `Campaign.Line`). Each entry in `lines` has a `topic` (an id from `Campaign.Topics`, or
`greet`) and `text`, and may narrow it with `mood` (warm, even, cold, hostile: from his opinion of you, as on his portrait),
`temper` (one of his traits), `outcome` (yes, no) and `war` (true: only when his realm fights yours). Among the lines that fit, those
naming his temper or the war come first, then those naming his mood; the pick among equals is fixed for the day. `{name}`, `{house}`, `{realm}`, `{you}` and
`{other}` (what the granted topic adds, such as the news) are filled in. `ValidateTalk` refuses unknown values and needs a
greeting for each mood and a yes line for every topic (and a no line for checked ones).

A named man's lines (the camp's talk, `CampTalk.cs`) use the topics `man_greet`, `man_men`, `man_home`, `man_tie`, may narrow by
`nature` and `when` (`Campaign.TalkWhens`: the company's food, pay, last fight, spirit), and fill `{man}`, `{other}`, `{company}`,
`{home}`. His lines in battle (`man_felled_*`, `man_brother_down`, `man_saved`) are read by `BattleNamed.Speak`. `CampTalk` validates them.

---

## 9. Testing

`dotnet run -c Release --no-build -- --selftest` runs everything (about 2 min on 4 cores, one process per core:
`SelfTestShards.cs`); CI runs exactly this. Tests are `static void` methods on the partial class `SelfTest`, spread over
`Tests/*.cs`, and listed in the `Tests` array in `SelfTest.cs`. A failing `Check(cond, "message")` fails that test only:
the run goes on, prints `FAILED name: why`, and the summary names every failure. `--selftest Name` runs one test by method
name (it does not need to be in `Tests`, but it must be to run in CI).

**Debug runs** (not in `Tests`, run by name; they print and check nothing): `TierSurvey` (every upgrade link fought against its
parent), `PilotTrace` (a stand-in captain's campaign with its log), `HoldoutTrace`, `WolfTrace`, `TrollTrace`,
`UndeadTrace`, `GraveTrace` (creatures, `Tests/CreatureTests.cs`) and `BeastTrace` (`Tests/MonsterTests.cs`).

The run prints a few numbers (battle times, losses). Those move whenever sim behaviour changes; that is expected. Only the
final `selftest ok` matters.

**Helpers in `SelfTest.cs`:**
- `Run(b, seconds)`: step a battle at 1/60 s.
- `Lancer(b)`: one galloping lancer for charge tests.
- `Scaled(army, k, idBase)`, `Ids(army, idBase)`: resize armies / give companies ids.
- `Days(c, n)`: let a campaign run n days, brushing aside encounters.
- `MakeWanderer(c, town)`: put a wanderer in a town.

**A battle test:**

```csharp
static void SpearsStopHorse()
{
    var b = Battle.Empty(7);
    var spears = b.AddSquad(1, Troops.Get("spearrunners"), 12, new(0, 0), 6, -Vector2.UnitY);
    var l = Lancer(b);                       // team 0, galloping at the spears
    Run(b, 6);
    Check(l.Dead || l.Hp < l.Type.MaxHp, "braced spears hurt a charging lancer");
}
```

**A campaign test:**

```csharp
static void HorsesCostGold()
{
    var c = Campaign.New(3);
    var town = c.S.Settlements.First(s => s.Kind == SettlementKind.Town && s.Horses > 0);
    float gold = c.S.Gold;
    Check(c.BuyHorses(town, 1) == null, "can buy a horse");
    Check(c.S.Gold == gold - c.HorsePrice, "a horse costs HorsePrice");
}
```

Both are real tests (`SpearsStopHorse` in `Tests/BattleTests.cs`, `HorsesCostGold` in `Tests/CampaignTests.cs`): copy them as a starting point.

Put battle tests in `Tests/BattleTests.cs`, campaign tests in `Tests/CampaignTests.cs`, career/realm/event tests in
`Tests/CareerTests.cs`, and add the call to `SelfTest.Run()`. Use fixed seeds so results are repeatable.

Battle-scale tests: `ScaleBattle` (600 a side, divided, deploys without overlaps, under 12 ms a tick, replays exactly),
`DivisionGoals` (orders land, direct orders, Hold never chases, Advance halts at contact, Guard beside the line, Swing, Loose gives way, Plug, a fallen sergeant, old names, replay), `OfficerSkill` (reaction, notice, together or piecemeal, drift, closing a gap, resting a spent company, natures) and `Couriers`; campaign:
`CampaignDivisions` (make, assign, post and stance, old goal names mapped, save, into battle, old saves); `PostsInDeployment`, `CompanySergeants`.

Other tools: `--balance N` writes CSVs of N headless campaigns and battles to `balance/` (gitignored); `--pacing N` runs the
stand-in captain and reports career stage days against targets (slow: ~10 min for 8).

---

## 10. Worked examples

### 10.1 Change a troop's stats
1. Edit the troop in `Data/troops.json`.
2. `tools/check.sh`. `TroopTree` fails if an upgrade is no longer better than what it upgrades from; fix the data, not the test.

### 10.2 Add a new troop
1. Add it to `Data/troops.json` with a higher `tier` than the troop it upgrades from, and add its id to that troop's `upgradesTo`.
2. If it belongs to a realm's line, add it to that realm's `lines` in `Data/factions.json`.
3. Use only existing look parts, or paint new ones in `SpriteSheet.cs` and add them to the arrays in `Look`.
4. `tools/check.sh`; render battle screenshots to see it.

### 10.3 Add a campaign action with a button
1. In `Campaign/CampaignActions.cs` (or the layer file it belongs to), add `public string? DoThing(Settlement s)`: check
   preconditions and return a reason string, then change state and return null.
2. In the right `MapScreen.*.cs` file, inside the panel or tab method:
   `if (ui.Button(new Rectangle(body.X, body.Y + ui.U(60), ui.U(200), ui.U(28)), "DO THING", canDo)) note = C.DoThing(s) ?? "DONE";`
3. Add a campaign test that calls `DoThing` and checks the state change and the failure reasons.
4. `tools/check.sh`, then campaign screenshots to see the button.

### 10.4 Add a balance value
1. Add the field with its default to `Balance` in `Campaign/CampaignState.cs`, with a `///` comment.
2. Add the same key and value to `Data/campaign.json`.
3. Read it as `B.MyValue` in `Campaign`, or `Balance.Get().MyValue` elsewhere.

### 10.5 Add a field to the save
1. Add a public field with a default on the right class in `CampaignState.cs` (e.g. `Party`, `Settlement`, `CaptainState`).
2. Existing saves load fine (the field keeps its default). Bump `CurrentVersion` only if old saves can no longer be read correctly; they will then be refused.
3. Extend `CampaignPersistence` if the field must survive a save/load round trip in a non-obvious way.

### 10.6 Pass something from the campaign into a battle
1. Add a field to `BattleOptions` (`BattleTypes.cs`).
2. Set it in `Campaign.PrepareBattle` (`CampaignBattle.cs`), and in `PrepareAssault` (`CampaignSiege.cs`) if it applies to sieges.
3. Read `Options.MyField` in the battle code. Replays store `Options`, so they keep working.

### 10.7 Add an event
1. Add a storylet to the fitting `Data/events/<theme>.json` (8.3): moments, conditions, cast, choices; prefer a check with a hint
   for any choice that should be able to go wrong.
2. A new condition: an entry in `GlobalConds` or `CastConds` (`EventConditions.cs`). A new verb: an entry in `Verbs` and a case in
   `ApplyEffect` (`EventVerbs.cs`). An event the code raises: its id in `CodeRaised` and `Force(id, pe)` where it happens.
3. `--selftest EventsValidate`, then `--events 4` to see it fire and that nothing dominates; shots with `IRONFIELD_EVENTS_ONLY=1`.

### 10.8 Change battle AI or combat
1. Find the step in the tick table (4.3); AI in `BattleAI.cs`, damage in `BattleCombat.cs`, morale in `BattleMorale.cs`.
2. Use `rng` for any randomness; set `u.Wish` instead of moving units directly.
3. Add or adjust a scenario test on `Battle.Empty(seed)`.
4. `tools/check.sh`. The printed battle times will move; `selftest ok` must remain. `CavalryBalance` and `Calibration`
   guard the overall balance: if they fail, the change shifted balance too far.

### 10.9 Add a key action
1. Add a value to `Act` in `Controls.cs` and a default binding in `Controls.Defaults`.
2. Read it with `ctl.Pressed(Act.MyAction)` in the screen.
3. List it in the F1 help (`Hud.Help`).

### 10.10 Add a sound
1. Add a value to `Cue` in `Audio.cs`, a case in `Synth.Make` (`AudioSynth.cs` or the matching `AudioSynth.*.cs` partial)
   that builds it from a `Random` (so each version differs), and its loudness in `Synth.Peak`.
2. Emit it from the sim with `Sound(Cue.MyCue, pos)` (its hearing range is in `BattleScreen.PlaySounds`).
3. Listen: `dotnet run -c Release --no-build -- --sounds /tmp/snd mycue` writes `cue-mycue.wav`.

---

## 11. Troubleshooting

| Symptom | Likely cause | Fix |
|---|---|---|
| `CHECK FAILED: headless files above use MonoGame graphics` | sim or test code references `GraphicsDevice`, `Texture2D`, `Keyboard`, ... | move the drawing/input part into a screen or `Hud` file; the sim exposes data, the screen reads it |
| `CHECK FAILED: battle sim above uses unseeded randomness` | `Random.Shared`, `new Random()`, `DateTime` in battle code | use the battle's `rng` |
| `CHECK FAILED: docs/CODEMAP.md is stale` | methods or files added/moved | `git add` new files, run `tools/codemap.sh`, commit the result |
| `selftest failed: replay reproduces...` (`ReplayExact`) | non-determinism in the sim | look for unordered collections, the clock, or rolls outside `rng` |
| `selftest failed: campaign.json and Balance defaults differ: X` | a balance value changed in one place | make `Data/campaign.json` and the `Balance` default the same |
| `troops.json: ...` exception at startup or in tests | `Troops.Validate` found broken troop data | read the message; it names the troop and the problem |
| a `Check` in `Calibration` or `CavalryBalance` fails | balance moved too far | revisit the change; do not loosen the check without the user's agreement |
| the build passes but a panel looks wrong | layout numbers | render campaign screenshots and look at the PNG |
| `no test named X` | `--selftest X` with a wrong method name | names are case-sensitive, see `docs/CODEMAP.md` under `Tests/` |
| `dotnet: command not found` | SDK missing | `apt-get install -y dotnet-sdk-10.0 xvfb` |
| shader errors on the map | GLSL problem | the game falls back to Low quality; fix the shader following the README "Shaders" rules |

---

## 12. Glossary

| Term | Meaning |
|---|---|
| captain | you, the player character (in battle `Battle.Player`; on the map `Campaign.Player` / `S.Captain`) |
| company | a unit of men under one name: `CompanyRecord` on the map, `Company` going into battle, `Squad` on the field |
| stack | the men of one troop type inside a company (`TroopStack`) |
| troop | a soldier type from `troops.json` (`UnitType`) |
| tier | a troop's rank, I-VI (`Troops.MaxTier`); upgrades always raise it |
| line | a culture's sequence of troops for one role across tiers (`factions.json`) |
| role | infantry, spears, archers or horse: decides where a company deploys |
| cohesion | a company's campaign-side steadiness (0-30); becomes battle morale |
| renown | your fame; gates ranks and men limit |
| realm / faction | a kingdom; id indexes `S.Factions` |
| fief | a settlement you hold (`Settlement.Owner == Player.Id`) |
| seat | a town or castle (a fief that is not a village) |
| encounter | a hostile party has met yours (`Campaign.Encounter`) |
| beat | a one-time career message for the map (`Campaign.Beat`) |
| pilot | the scripted stand-in captain used in headless runs |
| headless | runs with no window: the sims, tests and tools |
