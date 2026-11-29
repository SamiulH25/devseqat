# The first hour: openings and the tutorial

Built 2026-11-29. What a new player sees, in order, and where each piece lives. Everything here can be skipped, and the
**Cinematics** setting turns off the maker's mark, the film at boot, the title's full entrance and the arrival.

| Piece | When | Files |
|---|---|---|
| Opening film (~90 s, 14 shots): a campfire, Alden's story as a flashback, the graves, the fire again | every launch (skipped by holding any key or mouse button for a second, `SkipHeld`; a tap does nothing; the same for the first fight's film), the title left alone 75 s, WATCH OPENING in the settings | `BattleScreen.Film.cs` (`FilmShot`, `BeginOpeningFilm`, `FilmUpdate`, `DrawFilm`), `ScreenHost.Opening.cs` (`Boot`, `PlayFilm`) |
| Maker's mark (4 s): a hammer strikes BY BOB2142 into an iron plate, letter by letter | every boot, before the film and the entrance; off with Cinematics; any key skips it | `TitleScreen.Maker.cs` (shots `title-maker-*.png`) |
| Title entrance (5 s): a blade cuts the black, the sword drives in, IRONFIELD drops letter by letter, the menu slides out | every boot and after the film; only the menu slides when coming back to the title | `TitleScreen.Intro.cs` (the time constants are at the top) |
| First fight: eight lessons, each done by doing it | a new campaign while `Settings.TutorialDone` is off | `BattleFirstFight.cs` (headless, `FirstFight.Step`), `BattleScreen.FirstFight.cs`, `Campaign/FirstFightSetup.cs`, `Coach.cs` (Alden's card) |
| Arrival: the map from high up down to the company | every new campaign | `MapScreen.Arrival.cs` |
| First march: five steps on the map | the rest of the tutorial | `Campaign/Tutorial.cs`, `MapScreen.Tutorial.cs`; deployment and shield wall in `BattleTutorialRibbon` |

## Rules it keeps

- No lesson moves on by a timer. `SelfTest.FirstFightLessons` stands still through each and checks it waits.
- The first fight costs nothing: it is fought with copies, is not a replay, and the captain is pulled up at half health.
  `BattleOptions.Lesson` holds back the enemy general and the battle's end until the last lesson.
- A captain with a bow or a thrust-only weapon borrows the plain sword for it.
- Cards name the bound keys (`ctl.First`); text in [brackets] is drawn as a key cap.
- While Alden teaches (`Tips.Taught`) the one-time tips on the same things count as seen, and the map's NEXT chip is hidden.
- New campaigns on screen begin at 08:00 (`ScreenHost.MorningStart`). Headless ones keep midnight.

## The writing

The opening film is a flashback, framed (`BattleScreen.FilmScenes.cs`). Tonight, at the company's fire, Sergeant Alden tells the
new captain (you, never drawn: your origin is not chosen yet, so the close shots are through your eyes, `FromSeat`) how they lost Captain Orrin. Last autumn: Brevon hired them against Vespra, Orrin would not
pull back, Vespra rode them down and lost all the same. That evening: forty-five graves, Orrin's among them. Tonight again: he offers Orrin's sword and the
company, and the title's sword cuts in. The first draft (2026-11-29) was told by hints and the owner found it confusing. So:

- Plain sentences. Every caption names its speaker, and every change of place or time has a card (`FilmShot.Card`, `Under`).
- The past is half drained of colour and browned (`PostMoment`, `PostToScreen` in `BattleScreen.Draw.cs`); tonight keeps its own.
- A line says what its shot shows. Names are explained the first time. Orrin's pronouns are never given.
- Alden is a grizzled veteran who watched his captain and 45 of 60 die: he is angry and grieving, never neutral (owner, 2026-11-29).
  What he says, how he feels it and each shot's length are one table, `AldenLines` (VoiceActing.cs); the shots take theirs with `Say`.
- He is spoken on instruments (`VoiceActing.Render`, played by `FilmVoice`): the bassoon is his, a cello doubles him in grief (slow,
  minor, falling, sagging and shaking), muted trombone and low brass in rage (hammered, climbing, rasping). A line's first sentence
  and the rest may differ. It follows the Voice volume. Listen: `--sounds /tmp/snd speech-alden`, which prints the lengths;
  `SelfTest.FilmVoiced` fails if a line outlasts its shot. Forty-five is also the number of graves (`GraveDressing`).
- Lesson cards say why, then what to press; no jokes that hide the instruction.

The camp and graves are posed fields: their battle is not ticked, only its clock (`FilmPosed`), men kneel by `Unit.Seated`, and
the tents, hearth and graves are `CampStage` props (`PropMesh`).

## Looking at it

`IRONFIELD_OPENING_ONLY=1 IRONFIELD_CAMPAIGN_SHOTS=/dir` saves every film shot, each lesson (played by a script), the arrival and
the map steps (`opening-*.png`, ~2 min). `IRONFIELD_TITLE_SHOTS` adds `title-intro-1..6.png`.
Not covered by the shots: sound, and how the timing feels in the hand.
