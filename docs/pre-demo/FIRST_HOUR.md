# The first hour: openings and the tutorial

Built 2026-11-29. What a new player sees, in order, and where each piece lives. Everything here can be skipped, and the
**Cinematics** setting turns off the maker's mark, the film at boot, the title's full entrance and the arrival.

> This is what the game plays today. New story direction (2026-12-13, `ACT1.md`) drops Alden, Orrin and the film.

| Piece | When | Files |
|---|---|---|
| Opening film (~87 s, 28 shots in 18 lines): Alden's rules of soldiering, cut fast, with his scrawled notes on the beasts | every launch (skipped by holding any key or mouse button for a second, `SkipHeld`; a tap does nothing; the same for the first fight's film), WATCH OPENING in the settings | `BattleScreen.Film.cs` (`FilmShot`, `BeginOpeningFilm`, `FilmUpdate`, `DrawFilm`), `ScreenHost.Opening.cs` (`Boot`, `PlayFilm`) |
| Maker's mark (4 s): a hammer strikes BY BOB2142 into an iron plate, letter by letter | every boot, before the film and the entrance; off with Cinematics; any key skips it | `TitleScreen.Maker.cs` (shots `title-maker-*.png`) |
| Title entrance (5 s): a blade cuts the black, the sword drives in, IRONFIELD drops letter by letter, the menu slides out | every boot and after the film; only the menu slides when coming back to the title | `TitleScreen.Intro.cs` (the time constants are at the top) |
| First fight: eight lessons, each done by doing it | a new campaign while `Settings.TutorialDone` is off | `BattleFirstFight.cs` (headless, `FirstFight.Step`), `BattleScreen.FirstFight.cs`, `Campaign/FirstFightSetup.cs`, `Coach.cs` (Alden's card) |
| Arrival: the map from high up down to the company | every new campaign | `MapScreen.Arrival.cs` |
| First march: five steps on the map | the rest of the tutorial | `Campaign/Tutorial.cs`, `MapScreen.Tutorial.cs`; deployment and shield wall in `BattleTutorialRibbon` |

## Rules it keeps

- No lesson moves on by a timer. `SelfTest.FirstFightLessons` stands still through each and checks it waits.
- The map screen takes `Campaign.Arrived` as soon as `Tick` returns, so `Tick` checks the first march after it moves. A test of
  a step must go through the real calls, not set the state by hand (setting `Arrived` hid a first march that never advanced).
- The first fight costs nothing: it is fought with copies, is not a replay, and the captain is pulled up at half health.
  `BattleOptions.Lesson` holds back the enemy general and the battle's end until the last lesson.
- A captain with a bow or a thrust-only weapon borrows the plain sword for it.
- Cards name the bound keys (`ctl.First`); text in [brackets] is drawn as a key cap.
- While Alden teaches (`Tips.Taught`) the one-time tips on the same things count as seen, and the map's NEXT chip is hidden.
- New campaigns on screen begin at 08:00 (`ScreenHost.MorningStart`). Headless ones keep midnight.

## The writing

Remade 2026-12-01: the owner asked for a film "a lot more dynamic, a lot more entertaining and less depressing, with notes on monsters".
The flashback it replaced (Orrin dead, forty-five graves) is gone; Orrin got rich and bought a vineyard. `BattleScreen.FilmScenes.cs` holds
the shot list: a stoneback charging, the camp (rule one, soup), the realms at war, the odd jobs (kobs, crag-wyrms, a brood-widow, the risen),
the answer to them (mages, aura knights, all of us at once against a hill giant), and the camp again: he offers the sword, the score stops, and
a stoneback is standing behind him. The title's sword cuts in.

- What Alden says, how he feels it and each line's length are one table, `AldenLines` (AldenLines.cs); the shots take theirs with `Say`, and
  `Span` lays one line over several hard cuts. Cuts fall on the beat of `battle_crimson` (122 bpm, 0.4918 s), which runs under all but the
  camp (`FilmShot.Music`, `Stems`), so keep lengths near multiples of it. `"silence"` stops the score.
- Alden is a veteran with a dry sense of humour: `Warm` (quick, lively) for jokes, `Rage` for the fights, `Dry` for the turns.
  The first fight keeps its bitter lines. He speaks on the bassoon and nothing else, whatever he feels (docs/VOICE.md; `VoiceSpeech.Render`, played by `FilmVoice`; the score ducks for him)
  and follows the Voice volume. Listen: `--sounds /tmp/snd speech-alden`. `SelfTest.FilmVoiced` fails if a line outlasts its shot.
- A beast's note (`FilmShot.Note`, `BattleScreen.FilmNotes.cs`): the picture stops, drains to grey round it, the lens shifts it aside and Alden
  scrawls on the picture by hand, stroke by stroke (`Hand`, a stroke alphabet), with an arrow to the part that matters. No boxes or cards: the
  owner found the parchment card generic (2026-12-01). Keep a remark to one joined sentence, two rows, true of the beast in play.
- Plain sentences. Every caption names its speaker. A line says what its shot shows. Keep captions to one line at 1280 wide.
- Orrin's pronouns are never given. You are never drawn (your origin is not chosen yet): the close camp shots are through your eyes, `FromSeat`.
- Lesson cards say why, then what to press; no jokes that hide the instruction.

Every fight is a real `Battle` staged in `BattleScreen.FilmBattles.cs`, a field a `Place`. `StageFilm` makes the camp and the first field at
once; the rest, and every field's `World` meshes, are made on background tasks (`filmSets`, `filmWorlds`) so a cut only uploads
(~15 ms). A film skipped cancels what is not yet made (`filmStop`). The camp is a posed field: its battle is not ticked, only its clock
(`FilmPosed`), men kneel by `Unit.Seated`, and the tents and hearth are `CampStage` props (`PropMesh`). Slow motion (`FilmShot.Run`) steps the
battle finer.

## Looking at it

`IRONFIELD_OPENING_ONLY=1 IRONFIELD_CAMPAIGN_SHOTS=/dir` saves every film shot, each lesson (played by a script), the arrival and
the map steps (`opening-*.png`, ~2 min). `IRONFIELD_TITLE_SHOTS` adds `title-intro-1..6.png`.
Not covered by the shots: sound, and how the timing feels in the hand.
