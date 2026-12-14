# Tooling: commands, shots and env vars

Moved out of CLAUDE.md (2026-12-10).

```bash
tools/check.sh                                           # build + rule checks + self-test; run before every commit
tools/check.sh --quick                                   # same without the self-test (while iterating)
dotnet build -c Release                                  # ~30 s cold, warnings are expected (CS0649 on JSON DTOs)
dotnet run -c Release --no-build -- --selftest           # THE test suite (headless; one process per core, ~2 min on 4); CI runs exactly this
dotnet run -c Release --no-build -- --selftest Parry     # one test by SelfTest method name
dotnet run -c Release -- --lab smoke --perf              # 6 live, 600 auto, 1 passive world + 1 career, 3 days; module timings + peak MiB
dotnet run -c Release -- --lab baseline --accept         # explicitly replace balance/lab/baseline.json with latest successful snapshot
dotnet run -c Release -- --lab smoke --compare           # same mode, seeds, days, rolls and pilot required; changed metrics in latest.json
# WARN = review threshold crossed, not a test failure. LOW_SAMPLE = missing value or fewer than five seeds.
dotnet run -c Release -- --lab progression --profile all --days 14 --perf
# --profile all runs each career seed seven times, once per profile, without repeating passive worlds or combat.
# average (default), cautious/aggressive (risk and reserves), mercenary (paid work), noble (court),
# trader (market routes), seeker (arcana; --seeker alias). Single profiles use the same seed sequence.
# Metrics are separate by profile. Schema 4 requires fresh baseline approval. --perf timings stay out of JSON.
dotnet run -c Release -- --lab quick                     # 12 live, 1200 auto, 2 passive worlds, 1 career; balance/lab/latest.json
dotnet run -c Release -- --lab resolve --rolls 500       # reuse matching live results; rolls per battle
dotnet run -c Release -- --lab combat --seed 7 --seeds 1 # one seed, both sides per matchup, refresh live cache
dotnet run -c Release -- --lab campaign --days 240       # passive worlds; progression instead for Pilot careers
dotnet run -c Release -- --lab progression --seeds 4 --days 280
# standard / deep run all modules at larger scales. --seeds overrides each active module's count.
# Bias = auto minus live in percentage points, from army A's perspective. Small samples are smoke tests.
dotnet run -c Release -- --lab tune --matrix tiers --seeds 5 --rolls 30
# Repeated rolls reuse army weights and stack shares. The lab uses the same Rules dice and loss rounding as
# campaign reports but skips per-roll reports, kill attribution and loot; LabMetrics checks aggregate parity.
# tuning.json ranks 18 models by mean absolute win and fallen-rate errors (equal weight, percentage points).
# Every third distinct matchup is held out; only the training winner is checked against current on holdout.
# LOW_SAMPLE below 5 seeds or 3 validation matches. No candidate is applied. A timeout invalidates ranking.
dotnet run -c Release -- --lab ratings                  # each troop's worth in tier 3 footmen under 6 AI styles (worst 2 dropped): balance/lab/ratings.csv
dotnet run -c Release -- --lab combat --matrix troops --list
dotnet run -c Release -- --lab resolve --matrix troops --offset 0 --limit 50 --basis upkeep
dotnet run -c Release -- --lab combat --matrix troops --troop brevon_fyrd --limit 10
dotnet run -c Release -- --lab combat --matrix factions --realm Qadir --basis cost --list
# core: original three; tiers: infantry ladder; factions: shared line roles at each tier, realm name fragment or culture;
# troops: all non-captain pairs including mirrors. --list previews without simulating. Use --limit for unfiltered troops.
# numbers: 16 each outside core; cost/upkeep: same budget rounded down (max 32), omit unpriced or zero-size sides.
# Offsets count eligible matches, starting at zero. Archive latest.json between batches. Unresolved lists seed and side.
# Campaign Health: daily observations, initial/weekly/final census, first warnings. Events within a day can be missed.
# MarketBasket is a quote for one of each good averaged across accessible towns, not actual transaction volume.
dotnet run -c Release -- --lab resolve --matrix siege --seeds 8 --workers 2 --perf
dotnet run -c Release -- --lab resolve --matrix terrain --seeds 128 --precision 20 --workers 4
dotnet run -c Release -- --lab combat --matrix magic --limit 5
dotnet run -c Release -- --lab resolve --matrix creatures --list
# Siege: A attacks a town (ladders, gate only, breach, low supplies); fixed sides, not mirrored.
# Terrain: horse vs spears on every layout with B choosing ground. Magic: two casters plus 16 infantry
# vs 18 infantry. Creatures: wild types vs infantry. These scenarios have fixed counts, no budget scaling.
# --workers 1..N (default 1, up to CPU count): in-process threads with dynamic work-stealing across battles,
# worlds, careers and tuning, sharing immutable map and terrain templates. Reports and tuning use original order.
# --precision PP (1..50): live A win-rate half-width target in percentage points, --seeds is the cap.
# Each seed contributes the mean across sides. Check at 8,16,32,... and cap. 95% per-matchup bounds assume
# independent seeds, spending error across all planned looks and Hoeffding/empirical Bernstein bounds.
# Not simultaneous across matchups or auto rolls. Incomplete matches have no interval. No early stop by default.
# balance/lab/summary.txt highlights gaps, world warnings and career pace. metrics.csv contains every metric.
# Timeouts log failures.json and replay the first into replay.json (10-second observations). Last failures persist.
dotnet run -c Release -- --lab replay 1                  # one-based index; exit 1 if timeout repeats
# resolve and tune cache by build and output Data JSON. Timeouts exit 1, invalid options exit 2.
dotnet run -- --balance 4                                # N headless campaigns+battles -> balance/*.csv (gitignored)
dotnet run -c Release -- --pacing 8                      # stand-in captain only: career stage days vs targets (~10 min)
dotnet run -- --replay [file]                            # replay replays/last-battle.json, check same outcome
dotnet run -c Release --no-build -- --trace out 21 260 120             # headless: an AI battle seen from above, an SVG every 10 s and out.txt, a line a company: how a fight falls apart
dotnet run -c Release --no-build -- --sim [preset|spec] [--seed N] [--layout Name] [--men N] [--f0 Name] [--f1 Name] [--mode team|behavior|morale|stamina] [--norout]  # interactive 2D top-down dot battle simulator (AI inspector, 4 color modes, 7 overlays; set IRONFIELD_SIM_SHOTS=/dir + IRONFIELD_SIM_FRAMES/STEP/WARMUP/ZOOM/FOLLOW for headless PNG/GIF capture)
dotnet run -- --write-controls                           # write default controls.json
dotnet run -c Release --no-build -- --sprites out.png torso.plate helm   # headless: chosen sprite parts 6x on one PNG (pixel-art check)
dotnet run -c Release --no-build -- --bake-sprites                      # paint parts the code has but Data/sprites lacks; keeps existing (maybe hand-edited) PNGs
dotnet run -c Release --no-build -- --bake-sprites --force helm.kettle  # repaint matching PNGs from code (no filter = all); --check lists PNGs that differ from the code
dotnet run -c Release --no-build -- --scenes out.png [filter]           # headless: every event page's picture on one PNG
dotnet run -c Release --no-build -- --banners out.png                   # headless: every banner shape, cloth and preset on one PNG
tools/sprite_tool.py show helm.kettle.f                                 # a part as a text grid with its legend (team colours starred); write KEY FILE, lint, team
dotnet run -c Release --no-build -- --portraits out.png [seed]   # headless: lords' and kin's painted faces 3x on one PNG (first four: one face in each mood)
dotnet run -c Release --no-build -- --sounds /tmp/snd [filter]   # headless: matching cues (all versions, near then far), beds and stereo music scores as 44.1 kHz WAV
dotnet run -c Release -- --bench 1500                    # headless 1500-a-side battle: ms per tick by stage (3000 men ~3.6 ms)
dotnet run -c Release -- --realms 8                      # snowball guard: N campaigns x 240 days, realm shares -> balance/realms.csv (~3 min)
dotnet run -c Release --no-build -- --tiers 3 [filter]          # TI0: every upgrade link against its parent at equal men, upkeep and places -> balance/tiers.csv (~3 min, all cores)
dotnet run -c Release --no-build -- --kit                       # KT4: every man's built numbers (base + skills + kit) vs balance/kit-before.csv -> balance/kit-after.csv
dotnet run -c Release --no-build -- --fields out/ [ground] [seeds]      # headless: battlefields from above, a PNG a ground (tile a seed) + fields.csv with measures and broken rules
dotnet run -c Release -- --grounds 24                    # same army both sides on each field layout, ground chosen by each in turn -> balance/grounds.csv (~2 min)
dotnet run -c Release -- --agree 4 5                     # fought vs auto-resolved: equal-Might fights by tier gap, at DrillWeight and at 5 (~2 min)
dotnet run -c Release --no-build -- --events 4                   # events: N campaigns x 240 days with the stand-in, how often each fired and which never -> balance/events.csv (~4 min)
dotnet run -c Release -- --arcana 4                      # magic and aura census (docs/archive/ARCANA.md AR0): N seeds x 240 days, seeking and plain stand-in -> balance/arcana.csv (~6 min)
dotnet run -c Release -- --campaign-bench 30             # headless campaign for N days: ms a day by tick stage (~76 ms on the 115-province map)
dotnet run -c Release --no-build -- --tester-saves [filter] # playtest saves test-01..12 (fresh start, sandbox, big battle, siege, circle, order, monsters, port, muster...) into the save folder (`IRONFIELD_SAVES` or the real one), named on LOAD (~2 min; TesterSaves.cs)
tools/playtest.py start NAME [--seed N|--scenario ID]; tools/playtest.py send NAME <command>   # agent playtest harness (docs/PLAYTEST_HARNESS.md)
tools/playtest.py fleet N --parallel P --brief "..."        # N claude agents, one headless session each, then playtest/REPORT.md
dotnet run -c Release --no-build -- --world-bench [seed] # headless: the campaign map's terrain and world meshes, ms and verts by stage, a checksum that must not change (~0.4 s)
dotnet run -c Release --no-build -- --relief out.png [layout] [px]  # headless: a layout's land as shaded relief with roads, cliffs, places (default 6, the 4x draft; ~3 s)
```

Rendering without a display (works in the cloud container, software GL via Mesa llvmpipe):
```bash
IRONFIELD_SAVES=/tmp/ifs IRONFIELD_SHOTS=/tmp/shots xvfb-run -a -s "-screen 0 1280x720x24" dotnet run -c Release --no-build
```
Press shots (marketing frames, HUD off): add `IRONFIELD_PRESS=seed` to the line above. Both AIs fight a quick battle and a run of
cinematic cameras fires (`BattleScreen.Press.cs`: drawn up, the captain, the horse, first contact, the melee close on a long lens and wide,
and every strong spell as it lands). Pick the field with `IRONFIELD_GROUND`/`IRONFIELD_LAYOUT`/`IRONFIELD_WEATHER`/`IRONFIELD_MEN`;
`IRONFIELD_MAGES=galdr_masters:0,crimson_crones:1[:count]` adds mage companies to a quick battle. Set `"TipsSeen"` in settings.json to skip the tip boxes.
Without it the run saves ~30 staged battle PNGs (field-view.png, command-overview.png, gallery-*.png, pose-sheet*.png, pose-horses.png...) and quits, with `render.txt` (sprite triangles, lines and marks drawn per shot, and the world's terrain triangles, tiles and draw calls; campaign shots write it too). `IRONFIELD_CAMPAIGN_SHOTS=/dir`
does the same for campaign screens (with one tavern town strip per culture by day and night, and `campaign-aura.png`: the captain sheet at an aura wall), `IRONFIELD_CREATOR_SHOTS=/dir` for each character creator step, `IRONFIELD_TITLE_SHOTS=/dir` for the title screen and the loading screen (`title.png`, `loading.png`; put a save in `IRONFIELD_SAVES` to see the card). `IRONFIELD_TOWN_ONLY=1` with `IRONFIELD_CAMPAIGN_SHOTS` saves only the settlement screen (`IRONFIELD_TOWN_CULTURE=crimson` picks the town of that people), the bare street (`town-street.png`, `castle-street.png`, `village-street.png`) and every tab at a town, a castle, a village and a fief (`town-*.png`, `castle-*.png`, `village-*.png`, `fief-*.png`, and with them `upgrade-tree.png` and `party-board.png`; about a minute). `IRONFIELD_STREET_ONLY=1` saves only the bare streets of a town, castle and village by day, dusk and night and the town in winter (`street-<people>-<place>-<when>.png`, ~15 s; `IRONFIELD_TOWN_CULTURE` paints all three as that people or subculture builds): the loop for street art. `IRONFIELD_TALK_ONLY=1` saves only the audiences (`talk-<what>-<people>-<hour>.png`: halls of every people, the menus, the field, a prisoner; ~1 min). `IRONFIELD_OPENING_ONLY=1` saves only the opening (`opening-film/fight/lesson/arrival/map-*.png`, ~2 min; docs/pre-demo/FIRST_HOUR.md). `IRONFIELD_BANNER_ONLY=1` with `IRONFIELD_CAMP_ONLY=1` saves only the banner workshop, a shot a drawer (`campaign-banner-*.png`); `IRONFIELD_SHOTS_FROM=banners` the presets on the field. `IRONFIELD_SAVES_ONLY=1` writes a few saves into `IRONFIELD_SAVES` and saves the save screens (`campaign-save-as.png`, `campaign-load.png`); title shots then add `title-load.png`. `IRONFIELD_EVENTS_ONLY=1` saves only the event book (`campaign-event-<name>.png`: a camp event with two faces, a lord's, a check, a barred choice, three outcome pages, one page a painted scene; ~20 s). `IRONFIELD_CAMP_ONLY=1` saves only the camp (`campaign-camp-day.png` after a won field, `-night`, `-lost` at dusk after a lost one, `campaign-man.png`, a man's page, `campaign-camp-event.png`, a camp event, then the C7 shots `campaign-book.png`, `campaign-cairn.png`, `campaign-cairn-event.png`, `campaign-end.png`; ~15 s). `IRONFIELD_PLACES=1` saves only close-ups of the settlement models, one per people and kind, a town, castle and village also `-rich` (every work built, walls at 3) and `-poor`, a town and castle `-siege` (a camp with every engine, the wall breached), a village `-raided` (with its smoke), and each `-field`: the assault's battlefield (or a fight in the village) built as that people builds, HUD off (`place-*.png`, ~3 min; a style id fragment such as `=steppe` narrows it, `=steppe:field` or `=1:siege` one variant). `IRONFIELD_ENCOUNTER_ONLY=1` saves only the encounter scene (`campaign-encounter-<brigands|brigands-night|lord|troll|dead|holdout>.png`, ~20 s). `IRONFIELD_MAP_ONLY=1` saves only the map (the overview, the land and its life, `campaign-lands-<Kind>.png` for each kind of country, `campaign-near.png` the camera at its closest, `campaign-fog.png` the edge of the explored land, on the draft `campaign-inn.png`; about 20 s). Fog of war is off in the other map shots except `map`, `night` and `fog`; `IRONFIELD_NOFOG=1` turns it off everywhere (street shots always do). Each run also writes `overflow.txt` (text that runs out of its panel; aim for none). ALSA/OpenAL "no audio" errors are harmless. Look at PNGs with the Read tool to check visual changes.

`python3 tools/unit_tree.py <troop png dir>` builds `dist/unit-tree.html`: every unit by realm and upgrade line, with notes boxes for style decisions (stored in the browser; "Download my notes" saves them as markdown). The pictures come from `IRONFIELD_TROOPS=/dir` for people, plus `IRONFIELD_TROOP_VIEWS=<creature ids>` with each `<id>_v1.png` copied to `<id>.png` for creatures. Needs ImageMagick.

Other env vars: `IRONFIELD_RES=1920x1080` (the window size, for shots at another size: start `xvfb-run` with a screen at least that big, `-s "-screen 0 1920x1080x24"`; the HUD has two text scales, so look at 1280x720 and 1920x1080 both), `IRONFIELD_SAVES` (save dir; settings go to its parent), `IRONFIELD_MAP_LAYOUT=5` (new campaigns on another layout: 6 the draft unmended, 5 the drawn world at its old size, 4 the last seeded map; the default is 7, the mended 4x draft, `Campaign.NewLayout`; the self-test pins its campaigns to 5 with `Campaign.TestLayout`, set in Program.cs), `IRONFIELD_QUALITY=High|Medium|Low`,
`IRONFIELD_LEVELS=4,2` (quick-battle army levels), `IRONFIELD_MEN=750` (quick-battle men a side; default half the Battle size setting), `IRONFIELD_WEATHER=hour,rain,fog`, `IRONFIELD_GROUND=river` or `=Hills,river` (a `TerrainParams` preset), `IRONFIELD_LAYOUT=Ridge` (a `FieldLayout`), `IRONFIELD_AURA=4,rose` (quick battle: captain aura and banner tier, and an order's motif),
`IRONFIELD_SHOTS_FROM=gunpowder` (a volley, its smoke, the loading; `gunpowder-*.png`), `IRONFIELD_SHOTS_FROM=hollow` (the Black Flame at work: a Hollow company burning the levies it fights, another gone hungry; `hollow-*.png`), shots pin `shotNoMouse` in galleries so a pointer parked at the screen's edge cannot scroll the camera away, `IRONFIELD_GALLERY=id,id,...` (with `IRONFIELD_GALLERY_PALETTE=n`; use with `IRONFIELD_SHOTS_FROM=roster`: your own line-up of troops in the battle view is the first picture saved, `gallery-custom.png`), `IRONFIELD_MAP_HOUR=11` (campaign shots: the map's hour; a new campaign starts at 01:00, night), `IRONFIELD_MAP_FIGURE=1` (debug: a party rider's size on the map, default 2.5; docs/pre-demo/WORLD_SCALE.md), `IRONFIELD_SHOTS_FROM=firstperson|fpanim|immersion|clash|hud|planning|magic|spectacle|spells|workings|poses|roster|life|beasts|captain|hunted|arrows|named` (shots: start at the melee clashes, the two battle views (`fight-*.png`, `command-*.png`, about a minute), the deployment planning shots, the magic, the spectacle, the workings scenes, the grip/shooter/stance pose sheets, the realms' new troops, the idle-and-falls sheet, the spiders, bears and wyverns, the enemy marking the captain, hunting him, the arrow scenes, or your named men in the fight), `IRONFIELD_DUMP_ATLAS=/x.png`, `IRONFIELD_ANIM=/dir` (soldier and monster animation strips, twelve frames a clip (`IRONFIELD_ANIM_COLS` more, `IRONFIELD_ANIM_ZOOM=2.2` closer), front and side, `AnimSheet.cs`; `IRONFIELD_ANIM_ONLY=name` filters clips; `tools/animgif.sh out.gif "stance " [secs] [front|side]` makes a looping GIF of them), `IRONFIELD_GPU_REPORT=1` (same as `--gpu-report`), `IRONFIELD_PERF_LOG=1` (prints live FPS, 1% low, frame latency P50/P95/P99/Max, update/draw/present/limit ms, stutters, GPU calls and GC pressure once a second; in-game `F8` cycles the native performance overlay Off/Compact/Full and `Shift+F8` saves a `perf-*.txt` report next to `settings.json`), `IRONFIELD_PIXEL_SCALE=1..4` (pins screen pixels per art pixel; normally the pixel-art grid of the map, creator and sheets is `Settings.PixelLines` (360) lines tall, the nearest whole scale: `Settings.PixelScaleFor`, `Shading.PixelScale`; the battle draws its men at the screen's own size, `BattleScreen.Draw.cs`), `IRONFIELD_LOD=0..1` (pins the battle's detail distances: 0 = the floor, 1 = full; normally they follow the frame rate, and shots draw at 1). `IRONFIELD_FACES=/dir` (portraits beside the figures made from them, men and women, `TroopSheet.Faces.cs`; `IRONFIELD_FACES_SEED`), `IRONFIELD_TROOPS=/dir` (every troop standing as a transparent PNG, `TroopSheet.cs`; add `IRONFIELD_TROOP_VIEWS=id1,id2` for 6-angle turnarounds; `IRONFIELD_TROOP_HEAD=1` frames the head close; `IRONFIELD_MESH_PACK=/path/pack.bin` previews an experimental mesh pack without overwriting Data; partial packs should be merged first with `tools/gltf/merge_pack.mjs`), `--bench-3d [n]` (3D mesh emission ms & tris across LOD tiers), `IRONFIELD_SYSTEM_CURSOR=1` (on Linux the game draws its own cursor, `ScreenHost.DrawCursor`, because SDL's system cursor can fail to show on Fedora/Wayland; this switches back to the system one). `--cursors out.png` writes a sheet of every cursor.

`tools/animgif.sh --all /tmp/anim-gifs [front|side]` exports individual clips at their staged speed (Python 3 + Pillow, after a Release build). Walks and runs cover whole strides or wingbeats. `IRONFIELD_ANIM_VIEW=front|side` selects the script's single-view PNG tiles and `clips.tsv` (name, frame count, duration in centiseconds). Without it, large sheets continue in `anim-front-2.png`, `anim-side-2.png`, etc.; clips longer than 32 columns wrap after 16 frames.

`IRONFIELD_SHOTS_FROM=bannercharge` with `IRONFIELD_SHOTS=/dir` captures 24 frames at 15 fps (`banners-charge-000.png` through `banners-charge-023.png`) of the mounted pennants in motion.

Default save/settings location: `$XDG_CONFIG_HOME|~/.config/Ironfield/` (ApplicationData); saves in `saves/<campaign>/` (docs/SAVES.md). Set `IRONFIELD_SAVES` when running so you do not touch real saves.


`--village [birth]` starts the village set piece with a ready-made captain (docs/SETPIECES.md); `IRONFIELD_SETPIECE_SHOTS=/dir` with it saves a frame a beat.
