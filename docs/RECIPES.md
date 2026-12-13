# Recipes

Moved out of CLAUDE.md (2026-12-10). How to add the common things.


- **Add a test:** write `static void Name()` in the matching `Tests/*Tests.cs` file using `Check(cond, "message")`, and add it to the `Tests` list in `SelfTest.cs`. Tests run in separate processes, in no fixed company, so a test must not lean on an earlier one's state.
  Scenario fields: `Battle.Empty(seed)` (flat terrain, two leaders) + `AddSquad`/`Spawn`, then loop `b.Update(1/60f)`.
- **Add/change a troop:** edit `Data/troops.json` (stats, `upgradesTo`, `look`, mount; `bulk` = a bigger man who takes more company places; a removed id goes in its replacement's `was` so saves load). `Troops.Validate` + `SelfTest.TroopTree`
  enforce: links exist, upgrades raise tier and are better, every troop reachable from `levies`. New look parts need painting
  code in `SpriteSheet.cs` (keys `part.variant.view/palette`), then `--bake-sprites` (`SelfTest.SpritesBaked` fails until baked).
  Then refresh the map of the trees: `python3 tools/troopmap.py --write` (docs/TROOPS.md, every troop, branch and bridge).
- **Change how a sprite part looks:** edit its PNG in `Data/sprites/parts/` (team parts, drawn in the Azure palette; other sides are a colour swap of it,
  so keep the master's team colours for team cloth) or `Data/sprites/neutral/` (horse coats, faces). Keep its size (the rig reads metres from pixels).
  Parts whose charge differs by side also have per-palette copies in `Data/sprites/sides/<scheme>/<p>/` (edit those too). Or change the painting code and
  `--bake-sprites --force <part>`. Doc: docs/DEVELOPING.md 7 "Sprites as PNGs".
- **Update or add 3D unit/weapon/mount/beast models (`Data/meshes/units3d.bin`):** first read `tools/gltf/MODELING.md` (the hard pivot/material/AO/budget contract), `tools/gltf/STYLE.md` (the visual construction/silhouette bible), the reference sheets in `tools/gltf/reference/`, and `tools/gltf/parts.manifest.json`.
  The modular parts are authored in Three.js under `tools/gltf/parts/*.mjs` (`bodies`, `limbs`, `heads`, `people`, `weapons`, `props`, `mounts`, `beasts`; shared primitives in `tools/gltf/geom.mjs`).
  Iterate with `cd tools/gltf && npm run check` (build + audit without touching Data), `npm run preview` (per-part pivot contact sheet) and real game renders. `IRONFIELD_MESH_PACK=/path/pack.bin` previews an experimental pack in the real renderer without overwriting Data; it replaces the whole pack, so partial experiments should first be merged with `node merge_pack.mjs overlay.bin merged.bin --audit`.
  `npm run build-all` audits and installs the pack; copy to `bin/Release/net10.0/Data/meshes/units3d.bin` when running `--no-build`, then inspect real game renders with `IRONFIELD_TROOPS` / `IRONFIELD_TROOP_VIEWS` and cost with `--bench-3d 1500`. Never accept a model only because the audit is clean.
- **Add a kit (a troop's own 3D model):** write a Blockbench generator like `tools/gltf/blockbench/gen_brevon_stonewall.js` (as many makes a slot as you like, named `a`, `b`, `c` and on, one character each; the game counts them and deals each man from all of them. An open or bare helm or a cloth breast goes in the kit's `KitTraits`, `"*"` for every make; `into()` names the game part; given a `sink` it returns `SLOTS`, `head` and the weapon's `grip`), add it to `KITS` in `export_brevon_kits.js` and `preview_brevon.js`, give it a row in `MeshKit3D.Kits` (open helms, arms on the breast, lance banner...), run the export in Blockbench, and name the kit in the troop's look (`"kit": "..."`). Textures name slots, not colours (`MATERIALS` there). The coarser `__far` and `__tiny` builds come from the same shapes; never decimate. A kit-only colour goes in `MeshKit3D.AccentOf`. Test `TroopKits`; doc docs/pre-demo/TROOP_DESIGN.md.
- **Give a troop more weapons:** `"arsenal": ["axe+round", "billhook", "spear"]` in its `look` (`Data/troops.json`), each `weapon` or `weapon+shield`, in the names a look uses (`none` for no shield; a two-handed weapon drops the shield by itself). List one twice to have it dealt twice as often. Every man is dealt one of these or the troop's `weapon` as he takes the field, and fights by it: damage, reach, speed of swing, pierce, parry and block are built from what he holds (`Troops.Stock`, `Battle.Spawn`). All must shoot or all fight hand to hand. Auto-resolve and the troop sheet still weigh the main weapon.
- **Add a count of men or a per-man price in the campaign:** armies are `Balance.ArmyScale` (3) times the base numbers. Write a count
  as `Scaled(n)` and anything paid per man or derived from `Rules.Strength` as `Rules.PerMan(x)` (docs/DEVELOPING.md 5.7).
  With ArmyScale 1 the campaign must play exactly as before; compare `--selftest CampaignRun`'s pressure line at 1 and 3.
- **Add a realm:** an entry in `Data/factions.json` (`palette` = a new `Style.Sides` entry in both `Standard()` and `ColorBlind()`,
  with its own `Emblem` charge; `home`; four six-troop `lines` (`Troops.MaxTier`) of its culture, common or kin troops), a culture (root, `kin`,
  `flavour`), its `relations`, and place/lord names in `Data/names.json`. New maps need a new `WorldMap.CurrentLayout`
  (existing layouts must keep their realm homes). `SelfTest.SevenRealms` checks heraldry and lines.
- **Add a piece of captain gear:** an entry in `Data/gear.json` (slot weapon/shield/body/helm/horse; a weapon needs `hits` (cut, pierce, blunt), a body piece `kind` (cloth, padded, leather, mail, scale, plate); look = an existing sprite part;
  horse = a mount id from troops.json, war boar and war bear included; `people` = realm cultures whose armourers stock it, else derived from the troops that wear it). `Gear.Validate` (run by `SelfTest.Armoury`) checks it.
- **Add a campaign balance value:** add the field with its default to `Balance` (CampaignState.cs) AND to `Data/campaign.json` (they must match; `SelfTest.BalanceMatchesData` fails otherwise).
- **Add a field to the save:** add a public field with a default on the class in `CampaignState.cs` (System.Text.Json, `IncludeFields`).
  Old saves still load (missing fields keep their default). There is no migration: bumping `CampaignState.CurrentVersion` makes
  older saves be refused (`SelfTest.RefuseOldSave`), so bump it only when old saves can no longer be read correctly.
- **Add a battle option from the campaign:** field on `BattleOptions`, set it in `Campaign.PrepareBattle`, read it in `Battle`.
- **Add a key action:** add to `Act` enum and `Controls.Defaults`; read with `ctl.Pressed(Act.X)`; list it in the F1 help (`Hud.Help`).
- **Add a campaign panel/button:** a method in the matching `MapScreen.*.cs` file using `Ui` (`ui.Button(...)` returns true on click); call the
  `Campaign` action and put a returned error string in the `note` field (drawn by `Note(r)`).
- **Add a shader parameter:** declare it in the effect's uniform list in `Shading.cs` (see `GlslEffect.Uniform`), use the name in
  the GLSL; set with `effect.Parameters["Name"].SetValue(...)`. GLSL rules: README "Shaders" section.
- **Add an event:** a storylet in the fitting `Data/events/<theme>.json`: `moments` (when the director may draw it), `when` (conditions,
  `Campaign.GlobalConds`), a `cast` (roles with `where` conditions, `Campaign.CastConds`), `weight`/`cooldown`/`once`/`heavy`, and choices
  with `cost`, `needs`, an `outcome`, or a `check` (`skill`/`man`/`trait`/`nature` against a number) with `pass`/`fail` (and `great`/`awful`);
  an outcome's `do` uses verbs from `Campaign.Verbs` and `then` queues a follow-up. Events the code raises are in `Campaign.CodeRaised`.
  A new condition or verb is an entry in its table plus its case. `--selftest EventsValidate` checks the files; `--events 4` shows the spread.
- **Add an origin:** an entry under `births`, `pasts` or `roads` in `Data/origins.json` with its `people` (a culture id). Births and pasts: `effects` (gold, renown, food, horses, opinion_realm, skill:Id:N, gear:id, wear:id, men:troop:N, free, buff:effect:days (a boon: an effect from effects.json tagged `origin`, 0 days = the whole campaign, never harmful)), `gifts` {key: value}, a `perk`, `age`, an `icon` from `Kit.IconNames`, and `lord`/`mate` lines. Roads: `weapon`/`side`/`shield`/`body`/`helm`/`horse`, skill floors in `effects`, `act`, `pros`/`cons`. Every past also needs a story event with `"when": ["origin:<id>", "day>=14"]` in `Data/events/origins.json`. A new gift key is a row in `Origins.GiftText` plus a `Gift("key")` read where the rule applies. `SelfTest.CharacterCreator` validates it.
- **Add a banner shape:** an entry in `Data/banners.txt` (`family id: ops`, drawn in a 100x100 box; the ops are listed at its top). **A part:** an entry in `BannerParts.cs`, `Earn` naming the deed (call `EarnBanner`). `--banners out.png` shows them, `--selftest BannerDesigns` checks them.
- **Add a camp event:** a storylet in `Data/events/camp.json` at the `camp` moment with a `man` cast (`where`: `nature:X`, `tie:Rivals`, `veteran`, `old`, `hurt`...;
  `other` is found from his ties), holes {man} {other} {company} {home}, verbs `man_deed` (with the outcome's `deed`), `man_hurt`, `man_leaves`, `tie` (needs `other`), `mention`.
- **Add a man's talk line:** an entry in `Data/talk.json` with topic `man_greet`/`man_men`/`man_home`/`man_tie`, optional `nature` and `when` (`Campaign.TalkWhens`); `SelfTest.CampTalk` validates it.
- **Add talk lines:** an entry in `Data/talk.json` `lines` (topic id from `Campaign.Topics` or `greet`; optional mood warm/even/cold/hostile, temper = a lord trait, outcome yes/no, `war`). The most fitting lines win; `ValidateTalk` (run by `SelfTest.TalkBondsWants`) refuses unknown keys and needs a greeting per mood and a yes line per topic. A new topic is an entry in `Campaign.Topics` plus cases in `TopicsFor`, `CannotAsk`, `Odds` (if checked) and `Grant`.
- **Add a set piece (a story fight):** `Data/setpieces/<id>.json` (fields in docs/SETPIECES.md), a test like
  `SelfTest.SetPieceVillage` that loads it, calls `Validate` and plays it through, and a way in (`--village` is in `Program.cs`).
- **Add a sound:** add a `Cue` in `Audio.cs`, a case in `Synth.Make` (`AudioSynth.cs` / `AudioSynth.Combat.cs` / `AudioSynth.Creatures.cs` / `AudioSynth.World.cs`) built from its `Random` and a level in `Synth.Peak`; emit from the sim with `Sound(Cue.X, pos)`; listen with `--sounds /tmp/snd [filter]`.
- **Add a music score:** add a score entry in `Data/music/*.json` using `AudioBank` voices (`Data/audio/instruments.bank`); `MusicLibrary.Validate` (checked in `SelfTest.SoundsMade`) verifies voices, stems, timing, levels and loop seams; listen with `--sounds /tmp/snd <score_id>`.

