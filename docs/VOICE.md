# Voices

Nobody in the game speaks words: people speak on instruments, a note a syllable. Overhauled 2026-12-01, because moods used to add and swap
instruments (Alden became a brass band when he shouted) and the same man changed instrument between lines. Recast 2026-12-08 on real
recordings without plucked strings (an angry man sounded like a guitar). Tried and rejected then: synthesised gibberish (too robotic to take
seriously in battle); recorded human voices need clips we do not have.

## Rules

1. **One person, one voice, for life.** `VoiceProfile` (VoiceProfile.cs) is made from who they are: people, birth, sex, temper, id. It never
   depends on mood, on how important a line is, or on rank. `SelfTest.VoicesForLife` holds this.
2. **Mood is delivery.** `VoiceSpeech.Delivery` moves pace, stress, loudness, melody, breath, shake and brightness, and pitch by at most
   2 semitones. No layers, no distortion, no change of scale.
3. **One instrument, two ways of playing it.** In Rage, Hostile and Grudge the same instrument is played harder (bank voice `<id>_hot`:
   buzz, tremolo, full blow). Skipped when the rough recording's nearest note is over 10 semitones from the speaker (high voices on the
   trombone, whose buzz is low only).
4. **One note off the keyboard.** A person speaks off a single zone (`ZoneFor`), one for calm and one for angry: crossing zones sounds
   like another man taking over.
5. **One renderer**, `VoiceSpeech` (VoiceSpeech.cs), for the films, talk and battle barks. `Render(who, FilmLine)` speaks a film's line whole;
   `Render(who, text, mood, maxWords)` speaks the opening of a long line, cut at a sentence or a comma (`Opening`), never mid-phrase.

## Who speaks on what (`VoiceProfile.Casts`)

No two peoples share an instrument, so you hear where someone is from.

| People | Noble (a lady: the same, 9 semitones higher) | Man (a woman: the same, higher) |
|---|---|---|
| Brevon (azure) | French horn | cellos |
| Skar (northern) | nyckelharpa | trombone |
| Vespra (crimson) | solo violin | violas |
| Qadir (southern) | oboe | clarinet |
| Naryn (steppe) | morin khuur | double bass |
| Brinemere (league) | trumpet | bass recorder |
| Tarn (order) | renaissance organ | tuba |
| Outlaws | shawm | shawm |
| Sergeant Alden | bassoon, his alone | |

The `say_*` voices are CC0 recordings (VSCO 2 CE, VCSL), fetched and packed by `tools/build_bank.py` (needs `curl`, `ffmpeg`, fluidsynth
and FluidR3_GM for the rest of the bank). Nyckelharpa, morin khuur and shawm are General MIDI voices with no rough recording.

Beasts, monsters and the dead have no instrument (their barks are text; they have their own cues).

- Subcultures speak as their people (`NormalizeCulture`). Each people has its own scale (`ScaleOf`).
- Noble = lords, their kin and knights. Companions and wanderers are commoners here, even when raised to a lordship, so the voice stays.
- A named man's people is fixed when he is named (`Soldier.People`, filled on old saves); a companion who rose keeps it (`Character.Ranks`).
- In battle `VoiceProfile.ForUnit` picks the voice from `Said.Speaker`. Companions and the enemy lord bring their map voice
  (`Company.HeroVoice`, `BattleOptions.EnemyVoice`; sound only, not kept in replays). Nameless men have one for the battle.

## Working on it

Listen: `--sounds /tmp/snd speech` writes `speech-<people>-<noble|lady|man|woman>`, `speech-mood-<mood>` (Alden saying one line in all eight
moods) and `speech-alden-NN` (every film line). Tests: `VoicesForLife`, `VoiceBankAndSpeech`, `FilmVoiced` (a line may not outlast its shot).
Slow instruments (choir, viols) are joined where their sound really starts (`Throat.Onset`) and levelled to one loudness.
