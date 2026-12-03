# Ironfield Battle Voice & Barks Audit
## Executive Summary
- **Total Spoken Lines Audited:** **470** (455 in `Data/dialogue/barks.json` across 43 topics; 12 in `BattleScreen.FirstFight.cs`; 3 `AldenLines.FirstFight` film lines in `VoiceActing.cs:197-199` wired at `BattleScreen.FirstFight.cs:40-42`)
- **Pass:** **423** (90.0%)
- **Flagged:** **47** (10.0%)
- **Audio Constraint Check:** `Audio.Voice.cs:15` enforces `maxWords = 12`. All 455 lines in `barks.json` are ≤ 10 words (0 overflows) and contain 0 em-dashes.

### Top Systemic Issues
1. **Dead Nature Voices on Cultured Troops (`BattleVoice.cs` + `barks.json`):** All 64 nature-tagged lines (`Steady`, `Bold`, `Grim`, `Proud`, `Pious`, `Merry`, `Sly`) exist *only* in the generic (`culture: ""`) pool. Every faction (`azure`, `northern`, `crimson`, `southern`, `steppe`, `league`, `order`, `bandit`) has 0 nature-tagged lines. Because `BattleBarks.Pick` (`BattleVoice.cs:44-63`) returns the culture pool whenever non-empty, cultured sergeants and named men **never** speak with their `Nature` on any of the 26 core battle topics.
2. **Transportation Breaches (Hardcoded Terrain, Weather, & Unit-Type Assumptions):** Several culture lines assume map or unit conditions that may not hold—e.g., `southern` referencing `"noon sun"`, `"dunes"`, or `"sand"` during night/rain/grass battles; `order` shouting `"Hold the pass!"` on open plains; `azure`/`steppe` `order_reckless` and `steppe` `waver_hold` assuming horses when spoken by infantry; and `order_fire`/`order_hold_fire` hardcoding bows, bolts, or javelins.
3. **Indirect/Muddled Orders & Same-Voice Templates:** A handful of tactical barks obscure the actual order (`"Take the shade!"` for advancing, `"Close the ledger!"` for charging, `"Tight charter!"` for forming up, `"Scatter like sand"` for loose formation), while `order_rebound_echo` and `order_move` repeat near-identical templates across cultures (`"By the Sun. Pass the word."` / `"By the vow. Pass the word."`).
4. **Tutorial Voice Break (`BattleScreen.FirstFight.cs`):** `LessonText` mixes Sergeant Alden's gritty veteran voice with dry mouse/click manual instructions (`Step.Strike`, `Step.Command`).

### Highest-Priority Fixes
1. **Fix `southern` `order_advance` (`"Take the shade!"`), `league` `order_form_here` (`"Tight charter!"`), `league` `order_charge` (`"Close the ledger!"`), and `southern` `form_loose` (`"Scatter like sand"`)** — these actively contradict or muddle the tactical command.
2. **Remove hardcoded time/weather/terrain/mount assumptions** in `southern` (`noon`, `sand`, `dunes`), `order` (`pass`), `azure`/`steppe` (`ride`, `saddle`), and `bandit_poachers` (`trees`).
3. **Allow `BattleBarks.Pick` or `barks.json` to blend culture + nature** (or add nature-tagged lines to each culture) so `Grim`, `Bold`, `Merry`, and `Steady` sergeants actually sound different in battle.

---
## 1. `Data/dialogue/barks.json` — All 455 Lines by Topic

### `order_hold` (21 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #1 | Company Sergeant / Division Leader (generic) | Own Company | Player issues Hold order / Hold stance | Shields tight! Hold the line! | Pass — direct, clear, functional. | — |
| barks.json #2 | Company Sergeant / Division Leader (generic, Steady) | Own Company | Player issues Hold order / Hold stance | Plant your boots. Let them break on us. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #3 | Company Sergeant / Division Leader (generic, Grim) | Own Company | Player issues Hold order / Hold stance | Stand fast. No step back. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #4 | Company Sergeant / Division Leader (generic, Bold) | Own Company | Player issues Hold order / Hold stance | Hold here. Let them come to our steel. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #5 | Company Sergeant / Division Leader (generic, Proud) | Own Company | Player issues Hold order / Hold stance | Show them how our line holds! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #6 | Company Sergeant / Division Leader (generic, Pious) | Own Company | Player issues Hold order / Hold stance | Stand firm. Heaven watches. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #116 | Company Sergeant / Division Leader (azure) | Own Company | Player issues Hold order / Hold stance | For the Crown! Hold the line! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #117 | Company Sergeant / Division Leader (azure) | Own Company | Player issues Hold order / Hold stance | Shields locked, yeomen! Stand fast! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #146 | Company Sergeant / Division Leader (northern) | Own Company | Player issues Hold order / Hold stance | Shield-wall, karls! Root like oak! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #147 | Company Sergeant / Division Leader (northern) | Own Company | Player issues Hold order / Hold stance | By iron and frost, we stand! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #176 | Company Sergeant / Division Leader (crimson) | Own Company | Player issues Hold order / Hold stance | For the Compact! Dress the pikes! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #177 | Company Sergeant / Division Leader (crimson) | Own Company | Player issues Hold order / Hold stance | Stand proud! Let them test our steel! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #206 | Company Sergeant / Division Leader (southern) | Own Company | Player issues Hold order / Hold stance | By the Sun, hold this ground. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #207 | Company Sergeant / Division Leader (southern) | Own Company | Player issues Hold order / Hold stance | Stand like stone in the dunes! | FLAG — Transportation / Mixed metaphor: dunes are shifting sand, not stone, and battles aren't always in deserts. | Stand like rock! Hold the ground! |
| barks.json #236 | Company Sergeant / Division Leader (steppe) | Own Company | Player issues Hold order / Hold stance | Hold the grass! Let them come! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #237 | Company Sergeant / Division Leader (steppe) | Own Company | Player issues Hold order / Hold stance | Under the open sky, stand. | FLAG — Indirect / Low urgency: poetic opener softens an urgent Hold command; lacks tactical bite. | Plant your heels! Hold the ground! |
| barks.json #266 | Company Sergeant / Division Leader (league) | Own Company | Player issues Hold order / Hold stance | Earn your silver! Hold the line! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #267 | Company Sergeant / Division Leader (league) | Own Company | Player issues Hold order / Hold stance | Contract holds. No step back. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #296 | Company Sergeant / Division Leader (order) | Own Company | Player issues Hold order / Hold stance | By our vow, stand fast. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #297 | Company Sergeant / Division Leader (order) | Own Company | Player issues Hold order / Hold stance | Hold the gate! Light endures! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #326 | Company Sergeant / Division Leader (bandit) | Own Company | Player issues Hold order / Hold stance | Hold up, don't lose the loot. | Pass — direct, clear, and distinct to speaker/culture. | — |

### `order_charge` (20 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #7 | Company Sergeant / Division Leader (generic) | Own Company | Player issues Charge order / Charge or Advance stance | Forward! Break their line! | Pass — direct, clear, functional. | — |
| barks.json #8 | Company Sergeant / Division Leader (generic, Bold) | Own Company | Player issues Charge order / Charge or Advance stance | With me! Drive them into the mud! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #9 | Company Sergeant / Division Leader (generic, Grim) | Own Company | Player issues Charge order / Charge or Advance stance | Advance. Finish it. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #10 | Company Sergeant / Division Leader (generic, Merry) | Own Company | Player issues Charge order / Charge or Advance stance | Come on, lads, first to their banner! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #11 | Company Sergeant / Division Leader (generic, Proud) | Own Company | Player issues Charge order / Charge or Advance stance | Sweep them from the field! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #118 | Company Sergeant / Division Leader (azure) | Own Company | Player issues Charge order / Charge or Advance stance | For Brevon! Break their line! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #119 | Company Sergeant / Division Leader (azure) | Own Company | Player issues Charge order / Charge or Advance stance | Iron forward! Drive them back! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #148 | Company Sergeant / Division Leader (northern) | Own Company | Player issues Charge order / Charge or Advance stance | Axes high! Break their shield-wall! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #149 | Company Sergeant / Division Leader (northern) | Own Company | Player issues Charge order / Charge or Advance stance | For the hearth! Cut them down! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #178 | Company Sergeant / Division Leader (crimson) | Own Company | Player issues Charge order / Charge or Advance stance | Red banners forward! Carve them! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #179 | Company Sergeant / Division Leader (crimson) | Own Company | Player issues Charge order / Charge or Advance stance | Show them Vespra's edge! Charge! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #208 | Company Sergeant / Division Leader (southern) | Own Company | Player issues Charge order / Charge or Advance stance | Like the desert wind! Charge! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #209 | Company Sergeant / Division Leader (southern) | Own Company | Player issues Charge order / Charge or Advance stance | Under the noon sun, strike! | FLAG — Transportation / Time-of-day mismatch: breaks immersion if battle occurs at night, dusk, or in rain. | Like desert wind! Strike now! |
| barks.json #238 | Company Sergeant / Division Leader (steppe) | Own Company | Player issues Charge order / Charge or Advance stance | Drums beat! Ride them down! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #239 | Company Sergeant / Division Leader (steppe) | Own Company | Player issues Charge order / Charge or Advance stance | Like wolves on the herd! Charge! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #268 | Company Sergeant / Division Leader (league) | Own Company | Player issues Charge order / Charge or Advance stance | Pikes forward! Close the ledger! | FLAG — Muddled metaphor: 'Close the ledger' sounds like stopping or settling accounts rather than driving into melee. | Pikes forward! Collect in blood! |
| barks.json #269 | Company Sergeant / Division Leader (league) | Own Company | Player issues Charge order / Charge or Advance stance | Push them off! Double pay for victory! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #298 | Company Sergeant / Division Leader (order) | Own Company | Player issues Charge order / Charge or Advance stance | For the Chapter! Smite them! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #299 | Company Sergeant / Division Leader (order) | Own Company | Player issues Charge order / Charge or Advance stance | In light and ash, forward! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #327 | Company Sergeant / Division Leader (bandit) | Own Company | Player issues Charge order / Charge or Advance stance | Cut 'em down! Take their boots! | Pass — direct, clear, and distinct to speaker/culture. | — |

### `order_reckless` (11 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #12 | Company Sergeant (generic) | Own Company | Player issues Reckless / All-out Charge order | All out! Cut them down! | Pass — direct, clear, functional. | — |
| barks.json #13 | Company Sergeant (generic, Bold) | Own Company | Player issues Reckless / All-out Charge order | No quarter! Break them now! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #14 | Company Sergeant (generic, Grim) | Own Company | Player issues Reckless / All-out Charge order | Drop ranks. Leave none standing. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #120 | Company Sergeant (azure) | Own Company | Player issues Reckless / All-out Charge order | No quarter! Ride over them! | FLAG — Unit-type mismatch: 'Ride over them!' assumes cavalry, but Azure infantry companies also speak this line. | No quarter! Crush their line! |
| barks.json #150 | Company Sergeant (northern) | Own Company | Player issues Reckless / All-out Charge order | To the ice with them! Charge! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #180 | Company Sergeant (crimson) | Own Company | Player issues Reckless / All-out Charge order | Two hands on the hilt. Cut through! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #210 | Company Sergeant (southern) | Own Company | Player issues Reckless / All-out Charge order | Mercy is spent! Cut them down! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #240 | Company Sergeant (steppe) | Own Company | Player issues Reckless / All-out Charge order | Loose reins! Trample them all! | FLAG — Unit-type mismatch: assumes mounted troops, but Steppe foot companies share this pool. | No mercy! Sweep them down! |
| barks.json #270 | Company Sergeant (league) | Own Company | Player issues Reckless / All-out Charge order | All in! Finish the job now! | FLAG — Flat / Same-voice: generic phrasing with no League mercenary/charter flavor. | All in! Bonus for the last blow! |
| barks.json #300 | Company Sergeant (order) | Own Company | Player issues Reckless / All-out Charge order | Purge the field! No quarter! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #328 | Company Sergeant (bandit) | Own Company | Player issues Reckless / All-out Charge order | Gut 'em all! Grab what shines! | Pass — direct, clear, and distinct to speaker/culture. | — |

### `order_follow` (11 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #15 | Company Sergeant (generic) | Own Company | Player issues Follow Captain order | On the captain! Keep pace! | Pass — direct, clear, functional. | — |
| barks.json #16 | Company Sergeant (generic, Steady) | Own Company | Player issues Follow Captain order | Close on the banner. Move. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #17 | Company Sergeant (generic, Bold) | Own Company | Player issues Follow Captain order | With the captain! Double time! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #121 | Company Sergeant (azure) | Own Company | Player issues Follow Captain order | Close on the banner, lads! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #151 | Company Sergeant (northern) | Own Company | Player issues Follow Captain order | With the jarl! Keep stride! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #181 | Company Sergeant (crimson) | Own Company | Player issues Follow Captain order | With the banner! Keep clean order! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #211 | Company Sergeant (southern) | Own Company | Player issues Follow Captain order | Follow the banner! Swift as wind! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #241 | Company Sergeant (steppe) | Own Company | Player issues Follow Captain order | Ride on the banner! Keep close! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #271 | Company Sergeant (league) | Own Company | Player issues Follow Captain order | Stay on the captain! Keep formation! | FLAG — Flat / Same-voice: indistinguishable from generic; lacks League voice. | On the captain! Keep the charter tight! |
| barks.json #301 | Company Sergeant (order) | Own Company | Player issues Follow Captain order | Follow the banner, brothers! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #329 | Company Sergeant (bandit) | Own Company | Player issues Follow Captain order | Stick on the boss! Move! | Pass — direct, clear, and distinct to speaker/culture. | — |

### `order_advance` (10 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #18 | Company Sergeant (generic) | Own Company | Player issues Advance order | Step forward! Keep your dressing! | Pass — direct, clear, functional. | — |
| barks.json #19 | Company Sergeant (generic, Steady) | Own Company | Player issues Advance order | Push up the line. Steady. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #20 | Company Sergeant (generic, Bold) | Own Company | Player issues Advance order | Forward, take the ground! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #122 | Company Sergeant (azure) | Own Company | Player issues Advance order | Steady, yeomen. Step forward. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #152 | Company Sergeant (northern) | Own Company | Player issues Advance order | Step in, brothers! Push them back! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #182 | Company Sergeant (crimson) | Own Company | Player issues Advance order | Forward! Keep the halberds level! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #212 | Company Sergeant (southern) | Own Company | Player issues Advance order | Press forward! Take the shade! | FLAG — Unclear / Confusing: 'Take the shade!' sounds like retreating to rest out of the sun, not advancing on an enemy. | Press forward! Take their ground! |
| barks.json #242 | Company Sergeant (steppe) | Own Company | Player issues Advance order | Push up! Claim the ridge! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #272 | Company Sergeant (league) | Own Company | Player issues Advance order | March up! Keep the pikes dressed! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #302 | Company Sergeant (order) | Own Company | Player issues Advance order | Step forward in faith! Steady! | Pass — direct, clear, and distinct to speaker/culture. | — |

### `order_fallback` (11 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #21 | Company Sergeant (generic) | Own Company | Player issues Fall Back order | Give ground! Keep your shields up! | Pass — direct, clear, functional. | — |
| barks.json #22 | Company Sergeant (generic, Steady) | Own Company | Player issues Fall Back order | Step back in order. Don't turn. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #23 | Company Sergeant (generic, Grim) | Own Company | Player issues Fall Back order | Fall back. Hold the ranks. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #123 | Company Sergeant (azure) | Own Company | Player issues Fall Back order | Give ground in order! Shields front! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #153 | Company Sergeant (northern) | Own Company | Player issues Fall Back order | Back slow, karls. Face the steel. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #183 | Company Sergeant (crimson) | Own Company | Player issues Fall Back order | Yield a pace! Keep your guard! | FLAG — Scope mismatch: falling back is a company withdrawal, not 'a pace'. | Give ground in order! Keep your guard! |
| barks.json #213 | Company Sergeant (southern) | Own Company | Player issues Fall Back order | Draw back like the tide! Shields up! | FLAG — Mixed culture imagery / Poetic: desert/sun culture using an ocean tide simile under fire. | Give ground together! Shields up! |
| barks.json #243 | Company Sergeant (steppe) | Own Company | Player issues Fall Back order | Wheel back! Draw them out! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #273 | Company Sergeant (league) | Own Company | Player issues Fall Back order | Orderly pull-back! Keep your pavises up! | FLAG — Wooden / Modernism (D2): 'Orderly pull-back' reads like a modern tactical manual. | Back in order! Keep your pavises up! |
| barks.json #303 | Company Sergeant (order) | Own Company | Player issues Fall Back order | Yield ground in order! Keep the vow! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #330 | Company Sergeant (bandit) | Own Company | Player issues Fall Back order | Back off! Live to spend it! | Pass — direct, clear, and distinct to speaker/culture. | — |

### `order_move` (10 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #24 | Company Sergeant (generic) | Own Company | Player issues Move to Mark order | You heard the captain. Dress there. | Pass — direct, clear, functional. | — |
| barks.json #25 | Company Sergeant (generic, Steady) | Own Company | Player issues Move to Mark order | Move to the mark. Keep ranks. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #26 | Company Sergeant (generic, Bold) | Own Company | Player issues Move to Mark order | Shift the line. Quick step. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #124 | Company Sergeant (azure) | Own Company | Player issues Move to Mark order | Dress on the mark, lads. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #154 | Company Sergeant (northern) | Own Company | Player issues Move to Mark order | Shift the wall. Move, karls. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #184 | Company Sergeant (crimson) | Own Company | Player issues Move to Mark order | Wheel to the mark. Dress clean. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #214 | Company Sergeant (southern) | Own Company | Player issues Move to Mark order | Shift the line. Quick feet. | FLAG — Same-voice / Near-duplicate: nearly identical to generic Bold 'Shift the line. Quick step.' | Wheel to the mark. Swiftly. |
| barks.json #244 | Company Sergeant (steppe) | Own Company | Player issues Move to Mark order | Shift like wind. To the mark. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #274 | Company Sergeant (league) | Own Company | Player issues Move to Mark order | Shift to the mark. Smartly now. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #304 | Company Sergeant (order) | Own Company | Player issues Move to Mark order | Dress to the mark, sworn brothers. | Pass — direct, clear, and distinct to speaker/culture. | — |

### `order_form_here` (9 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #27 | Company Sergeant (generic) | Own Company | Player issues Form Here / Rally on Captain order | Form on the captain! Close up! | Pass — direct, clear, functional. | — |
| barks.json #28 | Company Sergeant (generic, Steady) | Own Company | Player issues Form Here / Rally on Captain order | Dress on the banner. Shoulder to shoulder. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #125 | Company Sergeant (azure) | Own Company | Player issues Form Here / Rally on Captain order | Form on the captain! Iron front! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #155 | Company Sergeant (northern) | Own Company | Player issues Form Here / Rally on Captain order | Hearth-guard! Form on the banner! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #185 | Company Sergeant (crimson) | Own Company | Player issues Form Here / Rally on Captain order | Rally on the crimson! Form up! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #215 | Company Sergeant (southern) | Own Company | Player issues Form Here / Rally on Captain order | Gather on the captain! Close ranks! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #245 | Company Sergeant (steppe) | Own Company | Player issues Form Here / Rally on Captain order | Gather to the banner! Close up! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #275 | Company Sergeant (league) | Own Company | Player issues Form Here / Rally on Captain order | Dress on the captain! Tight charter! | FLAG — Muddled phrasing: a charter is a contract, not a physical formation; nobody shouts 'Tight charter!' to close ranks. | Dress on the captain! Close the files! |
| barks.json #305 | Company Sergeant (order) | Own Company | Player issues Form Here / Rally on Captain order | Form on the captain! Keep the watch! | Pass — direct, clear, and distinct to speaker/culture. | — |

### `order_skirmish` (3 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #29 | Division Leader (generic) | Division Companies | Player sets Division to Harass / Loose / Screen stance | Loose order. Harass their ranks. | Pass — direct, clear, functional. | — |
| barks.json #30 | Division Leader (generic, Sly) | Division Companies | Player sets Division to Harass / Loose / Screen stance | Bleed them from afar. Stay out of reach. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #31 | Division Leader (generic, Steady) | Division Companies | Player sets Division to Harass / Loose / Screen stance | Pick your marks and keep moving. | Pass — direct, clear, and distinct to speaker/culture. | — |

### `order_flank` (3 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #32 | Division Leader (generic) | Division Companies | Player sets Division to Swing / Flank stance | Wheel out! Take their flank! | Pass — direct, clear, functional. | — |
| barks.json #33 | Division Leader (generic, Sly) | Division Companies | Player sets Division to Swing / Flank stance | Hit them where their shields aren't. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #34 | Division Leader (generic, Bold) | Division Companies | Player sets Division to Swing / Flank stance | Turn their wing! Strike hard! | Pass — direct, clear, and distinct to speaker/culture. | — |

### `order_reserve` (2 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #35 | Division Leader (generic) | Division Companies | Player sets Division to Wait / Plug / Follow stance | Pull back and catch your breath. | Pass — direct, clear, functional. | — |
| barks.json #36 | Division Leader (generic, Steady) | Division Companies | Player sets Division to Wait / Plug / Follow stance | Dress the ranks. Wait for the call. | Pass — direct, clear, and distinct to speaker/culture. | — |

### `order_fire` (10 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #37 | Company Sergeant (Ranged) (generic) | Own Ranged Company | Player enables Fire at Will | Bows up! Fire at will! | Pass — direct, clear, functional. | — |
| barks.json #38 | Company Sergeant (Ranged) (generic, Steady) | Own Ranged Company | Player enables Fire at Will | Nock and loose. Pick your marks. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #39 | Company Sergeant (Ranged) (generic, Bold) | Own Ranged Company | Player enables Fire at Will | Let them fly! Keep it steady! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #126 | Company Sergeant (Ranged) (azure) | Own Ranged Company | Player enables Fire at Will | Span and loose! Fire at will! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #156 | Company Sergeant (Ranged) (northern) | Own Ranged Company | Player enables Fire at Will | Hunt them down! Loose at will! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #186 | Company Sergeant (Ranged) (crimson) | Own Ranged Company | Player enables Fire at Will | Longbows up! Darken the sky! | FLAG — Weapon assumption + Cliché: assumes longbows (fails for crossbows) and uses stock fantasy cliché 'Darken the sky!'. | Bows up! Loose in volleys! |
| barks.json #216 | Company Sergeant (Ranged) (southern) | Own Ranged Company | Player enables Fire at Will | Loose like hail! Pick your marks! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #246 | Company Sergeant (Ranged) (steppe) | Own Ranged Company | Player enables Fire at Will | Draw and loose! Circle them like hawks! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #276 | Company Sergeant (Ranged) (league) | Own Ranged Company | Player enables Fire at Will | Wind crossbows. Loose at will. | FLAG — Weapon assumption: assumes crossbows if League fields archers/skirmishers. | Bows and arbalests! Loose at will! |
| barks.json #306 | Company Sergeant (Ranged) (order) | Own Ranged Company | Player enables Fire at Will | Judgement from afar. Loose! | FLAG — Indirect / Melodramatic: abstract phrasing slows down a crisp fire order. | Mark your foes! Loose! |

### `order_hold_fire` (9 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #40 | Company Sergeant (Ranged) (generic) | Own Ranged Company | Player orders Hold Fire | Hold your shafts. Save the quiver. | FLAG — Weapon assumption: 'shafts'/'quiver' assumes bows when slingers/javelins/crossbows may use it. | Hold your shot. Save your ammo. |
| barks.json #41 | Company Sergeant (Ranged) (generic, Steady) | Own Ranged Company | Player orders Hold Fire | Ease bows. Wait for the word. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #127 | Company Sergeant (Ranged) (azure) | Own Ranged Company | Player orders Hold Fire | Hold your bolts. Wait the word. | FLAG — Weapon assumption: Azure also fields bowmen, not only crossbowmen. | Hold your shot. Wait the word. |
| barks.json #157 | Company Sergeant (Ranged) (northern) | Own Ranged Company | Player orders Hold Fire | Hold your shafts. Save the iron. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #187 | Company Sergeant (Ranged) (crimson) | Own Ranged Company | Player orders Hold Fire | Hold the string. Wait the signal. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #217 | Company Sergeant (Ranged) (southern) | Own Ranged Company | Player orders Hold Fire | Hold your javelins. Wait the call. | FLAG — Weapon assumption: Southern also fields archers/slingers. | Hold your shot. Wait the call. |
| barks.json #247 | Company Sergeant (Ranged) (steppe) | Own Ranged Company | Player orders Hold Fire | Save your arrows. Wait the drum. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #277 | Company Sergeant (Ranged) (league) | Own Ranged Company | Player orders Hold Fire | Hold your bolts. Bolts cost coin. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #307 | Company Sergeant (Ranged) (order) | Own Ranged Company | Player orders Hold Fire | Stay your bolts. Wait the word. | Pass — direct, clear, and distinct to speaker/culture. | — |

### `order_cast_hold` (1 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #42 | Company Sergeant (Mages) (generic) | Own Mage Company | Player orders Hold Casting | Hold your working. Wait for the word. | Pass — direct, clear, functional. | — |

### `order_cast_free` (1 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #43 | Company Sergeant (Mages) (generic) | Own Mage Company | Player enables Cast at Will | Unleash it! Cast at will! | Pass — direct, clear, functional. | — |

### `order_relieve` (2 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #44 | Company Sergeant (generic) | Fresh & Worn Companies | Player orders Relieve the Line | Fresh ranks forward! Pull the worn out! | FLAG — Clumsy phrasing: 'the worn out' reads awkwardly as a plural noun. | Fresh ranks forward! Pull the spent men back! |
| barks.json #45 | Company Sergeant (generic, Steady) | Fresh & Worn Companies | Player orders Relieve the Line | Step through. Take their place. | Pass — direct, clear, and distinct to speaker/culture. | — |

### `order_merge` (2 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #46 | Company Sergeant (generic) | Merged Companies | Player orders Fold / Merge Companies | Close up! Fold into the line! | Pass — direct, clear, functional. | — |
| barks.json #47 | Company Sergeant (generic, Steady) | Merged Companies | Player orders Fold / Merge Companies | Fill the gaps. One company now. | Pass — direct, clear, and distinct to speaker/culture. | — |

### `order_split` (2 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #48 | Company Sergeant (generic) | Split Company | Player orders Split Company | Split the ranks! Two wings! | Pass — direct, clear, functional. | — |
| barks.json #49 | Company Sergeant (generic, Steady) | Split Company | Player orders Split Company | Halve the line. Move. | Pass — direct, clear, and distinct to speaker/culture. | — |

### `order_rebound_echo` (19 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #50 | Second Company Sergeant / Corporal (generic) | Second Company / Line | 0.62–0.66s relay echo when multiple companies receive an order | Heard it. Pass it down. | Pass — direct, clear, functional. | — |
| barks.json #51 | Second Company Sergeant / Corporal (generic) | Second Company / Line | 0.62–0.66s relay echo when multiple companies receive an order | Down the line. Move. | Pass — direct, clear, functional. | — |
| barks.json #52 | Second Company Sergeant / Corporal (generic) | Second Company / Line | 0.62–0.66s relay echo when multiple companies receive an order | Aye, you heard the banner. | FLAG — Passive / Unclear intent: doesn't confirm movement or passing the order down. | Heard the banner! Moving! |
| barks.json #53 | Second Company Sergeant / Corporal (generic) | Second Company / Line | 0.62–0.66s relay echo when multiple companies receive an order | Pass the word. Moving now. | Pass — direct, clear, functional. | — |
| barks.json #128 | Second Company Sergeant / Corporal (azure) | Second Company / Line | 0.62–0.66s relay echo when multiple companies receive an order | Aye. Pass it down the line. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #129 | Second Company Sergeant / Corporal (azure) | Second Company / Line | 0.62–0.66s relay echo when multiple companies receive an order | Heard the horn. Move, lads. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #158 | Second Company Sergeant / Corporal (northern) | Second Company / Line | 0.62–0.66s relay echo when multiple companies receive an order | Heard it, brothers. Move. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #159 | Second Company Sergeant / Corporal (northern) | Second Company / Line | 0.62–0.66s relay echo when multiple companies receive an order | Pass the war-cry down. | FLAG — Vague: 'war-cry' obscures that a specific tactical order is being relayed. | Pass the word down! Move! |
| barks.json #188 | Second Company Sergeant / Corporal (crimson) | Second Company / Line | 0.62–0.66s relay echo when multiple companies receive an order | Word passed. Move with pride. | FLAG — Wooden / On-the-nose: passive 'Word passed' + telling 'Move with pride'. | Word's down the line. Dress and move! |
| barks.json #189 | Second Company Sergeant / Corporal (crimson) | Second Company / Line | 0.62–0.66s relay echo when multiple companies receive an order | For the Compact. Moving. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #218 | Second Company Sergeant / Corporal (southern) | Second Company / Line | 0.62–0.66s relay echo when multiple companies receive an order | By the Sun. Pass the word. | FLAG — Template echo / Low momentum: mirrors Order's 'By the vow. Pass the word.' with no action verb. | Heard it! Pass the word, move! |
| barks.json #219 | Second Company Sergeant / Corporal (southern) | Second Company / Line | 0.62–0.66s relay echo when multiple companies receive an order | Heard it. Moving swift. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #248 | Second Company Sergeant / Corporal (steppe) | Second Company / Line | 0.62–0.66s relay echo when multiple companies receive an order | The drum speaks. Pass it on. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #249 | Second Company Sergeant / Corporal (steppe) | Second Company / Line | 0.62–0.66s relay echo when multiple companies receive an order | Heard it, brothers. Riding. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #278 | Second Company Sergeant / Corporal (league) | Second Company / Line | 0.62–0.66s relay echo when multiple companies receive an order | Copy the banner. Pass it down. | FLAG — Modernism / Anachronism: 'Copy [the banner]' sounds like modern radio jargon. | Mark the banner! Pass it down! |
| barks.json #279 | Second Company Sergeant / Corporal (league) | Second Company / Line | 0.62–0.66s relay echo when multiple companies receive an order | Paid to move. Shift it, lads. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #308 | Second Company Sergeant / Corporal (order) | Second Company / Line | 0.62–0.66s relay echo when multiple companies receive an order | By the vow. Pass the word. | FLAG — Template echo / Low momentum: mirrors Southern's 'By the Sun. Pass the word.' with no action verb. | Heard it, brothers. Pass the word! |
| barks.json #309 | Second Company Sergeant / Corporal (order) | Second Company / Line | 0.62–0.66s relay echo when multiple companies receive an order | Heard it, sworn brothers. Move. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #331 | Second Company Sergeant / Corporal (bandit) | Second Company / Line | 0.62–0.66s relay echo when multiple companies receive an order | Yeah, heard it. Move. | Pass — direct, clear, and distinct to speaker/culture. | — |

### `form_wall` (11 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #54 | Company Sergeant (generic) | Own Company | Player orders Shield Wall formation | Lock shields! Make a wall! | Pass — direct, clear, functional. | — |
| barks.json #55 | Company Sergeant (generic, Steady) | Own Company | Player orders Shield Wall formation | Rim to rim. Nothing gets through. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #56 | Company Sergeant (generic, Grim) | Own Company | Player orders Shield Wall formation | Shield wall. Lean into it. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #130 | Company Sergeant (azure) | Own Company | Player orders Shield Wall formation | Iron wall! Lock shields tight! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #160 | Company Sergeant (northern) | Own Company | Player orders Shield Wall formation | Rim to rim! Make the shield-wall! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #190 | Company Sergeant (crimson) | Own Company | Player orders Shield Wall formation | Lock the front! Steel and shield! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #220 | Company Sergeant (southern) | Own Company | Player orders Shield Wall formation | Shields tight! A wall of bronze! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #250 | Company Sergeant (steppe) | Own Company | Player orders Shield Wall formation | Close shields! Hold the line! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #280 | Company Sergeant (league) | Own Company | Player orders Shield Wall formation | Pavises up! Lock the front! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #310 | Company Sergeant (order) | Own Company | Player orders Shield Wall formation | Sworn brothers, lock shields. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #332 | Company Sergeant (bandit) | Own Company | Player orders Shield Wall formation | Bunch up! Boards to the front! | Pass — direct, clear, and distinct to speaker/culture. | — |

### `form_square` (10 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #57 | Company Sergeant (generic) | Own Company | Player orders Square formation | Form square! Faces out! | Pass — direct, clear, functional. | — |
| barks.json #58 | Company Sergeant (generic, Steady) | Own Company | Player orders Square formation | Close the box. Watch all sides. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #59 | Company Sergeant (generic, Grim) | Own Company | Player orders Square formation | Square up. Keep the horse out. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #131 | Company Sergeant (azure) | Own Company | Player orders Square formation | Form square! Bills to every side! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #161 | Company Sergeant (northern) | Own Company | Player orders Square formation | Ring of oak! Watch every side! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #191 | Company Sergeant (crimson) | Own Company | Player orders Square formation | Civic square! Halberds all around! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #221 | Company Sergeant (southern) | Own Company | Player orders Square formation | Close the square! Spears to every wind! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #251 | Company Sergeant (steppe) | Own Company | Player orders Square formation | Circle tight! Watch all four winds! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #281 | Company Sergeant (league) | Own Company | Player orders Square formation | Pike square! Hedge every side! | FLAG — Awkward verb: 'Hedge every side!' is unclear compared to 'guard/face every side'. | Pike square! Points to every side! |
| barks.json #311 | Company Sergeant (order) | Own Company | Player orders Square formation | Form the chapter square! Stand all sides! | Pass — direct, clear, and distinct to speaker/culture. | — |

### `form_wedge` (10 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #60 | Company Sergeant (generic) | Own Company | Player orders Wedge formation | Form the wedge! Drive straight through! | Pass — direct, clear, functional. | — |
| barks.json #61 | Company Sergeant (generic, Bold) | Own Company | Player orders Wedge formation | Point forward! Split their line! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #62 | Company Sergeant (generic, Proud) | Own Company | Player orders Wedge formation | Boar's head! Punch a hole! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #132 | Company Sergeant (azure) | Own Company | Player orders Wedge formation | Crown wedge! Drive through them! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #162 | Company Sergeant (northern) | Own Company | Player orders Wedge formation | Boar-snout! Split their line! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #192 | Company Sergeant (crimson) | Own Company | Player orders Wedge formation | Point of steel! Drive straight in! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #222 | Company Sergeant (southern) | Own Company | Player orders Wedge formation | Spearhead! Pierce their center! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #252 | Company Sergeant (steppe) | Own Company | Player orders Wedge formation | Hawk's beak! Tear through them! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #282 | Company Sergeant (league) | Own Company | Player orders Wedge formation | Form the wedge! Punch their line! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #312 | Company Sergeant (order) | Own Company | Player orders Wedge formation | Spear of Tarn! Cleave their host! | Pass — direct, clear, and distinct to speaker/culture. | — |

### `form_loose` (10 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #63 | Company Sergeant (generic) | Own Company | Player orders Loose formation | Open ranks. Give the arrows room. | Pass — direct, clear, functional. | — |
| barks.json #64 | Company Sergeant (generic, Steady) | Own Company | Player orders Loose formation | Spread out. Don't bunch up. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #133 | Company Sergeant (azure) | Own Company | Player orders Loose formation | Open ranks. Mind the bolts. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #163 | Company Sergeant (northern) | Own Company | Player orders Loose formation | Open out, hunters. Don't bunch. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #193 | Company Sergeant (crimson) | Own Company | Player orders Loose formation | Open the files. Room to swing. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #223 | Company Sergeant (southern) | Own Company | Player orders Loose formation | Scatter like sand. Give room. | FLAG — Contradictory / Confusing: 'Scatter' means rout/break in battle; bad word for an ordered loose formation. | Open ranks! Give room! |
| barks.json #253 | Company Sergeant (steppe) | Own Company | Player orders Loose formation | Spread wide like the steppe. | FLAG — Poetic / Vague: lacks clear spacing/tactical intent. | Spread out! Give the horses room! |
| barks.json #283 | Company Sergeant (league) | Own Company | Player orders Loose formation | Open files. Don't give them a target. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #313 | Company Sergeant (order) | Own Company | Player orders Loose formation | Open ranks, brothers. Mind the shafts. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #333 | Company Sergeant (bandit) | Own Company | Player orders Loose formation | Spread out, don't catch an arrow. | Pass — direct, clear, and distinct to speaker/culture. | — |

### `form_line` (9 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #65 | Company Sergeant (generic) | Own Company | Player orders Line formation | Dress the line. Even front. | Pass — direct, clear, functional. | — |
| barks.json #66 | Company Sergeant (generic, Steady) | Own Company | Player orders Line formation | Back to line. Shoulders squared. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #134 | Company Sergeant (azure) | Own Company | Player orders Line formation | Dress the line. Two deep. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #164 | Company Sergeant (northern) | Own Company | Player orders Line formation | Dress the line, karls. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #194 | Company Sergeant (crimson) | Own Company | Player orders Line formation | Dress the ranks. Clean front. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #224 | Company Sergeant (southern) | Own Company | Player orders Line formation | Even line. Face the foe. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #254 | Company Sergeant (steppe) | Own Company | Player orders Line formation | Dress the banner. Even front. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #284 | Company Sergeant (league) | Own Company | Player orders Line formation | Dress the pikes. Straight line. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #314 | Company Sergeant (order) | Own Company | Player orders Line formation | Dress the line. Unbroken. | Pass — direct, clear, and distinct to speaker/culture. | — |

### `brace_call` (21 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #67 | Player Company Sergeant / Corporal (generic) | Own Infantry / Pikemen | Friendly infantry braces against oncoming cavalry | Horse! Spears up, brace! | Pass — direct, clear, functional. | — |
| barks.json #68 | Player Company Sergeant / Corporal (generic) | Own Infantry / Pikemen | Friendly infantry braces against oncoming cavalry | Cavalry incoming! Set your pikes! | Pass — direct, clear, functional. | — |
| barks.json #69 | Player Company Sergeant / Corporal (generic) | Own Infantry / Pikemen | Friendly infantry braces against oncoming cavalry | Brace! Plant the butt, hold steady! | Pass — direct, clear, functional. | — |
| barks.json #70 | Player Company Sergeant / Corporal (generic, Steady) | Own Infantry / Pikemen | Friendly infantry braces against oncoming cavalry | Steady, lads. Take them on the points. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #71 | Player Company Sergeant / Corporal (generic, Bold) | Own Infantry / Pikemen | Friendly infantry braces against oncoming cavalry | Let them ride onto our iron! Brace! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #72 | Player Company Sergeant / Corporal (generic, Grim) | Own Infantry / Pikemen | Friendly infantry braces against oncoming cavalry | Dig in. Stop the horse cold. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #135 | Player Company Sergeant / Corporal (azure) | Own Infantry / Pikemen | Friendly infantry braces against oncoming cavalry | Horse! Bills and pikes, brace! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #136 | Player Company Sergeant / Corporal (azure) | Own Infantry / Pikemen | Friendly infantry braces against oncoming cavalry | Cavalry! Plant butts and hold! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #165 | Player Company Sergeant / Corporal (northern) | Own Infantry / Pikemen | Friendly infantry braces against oncoming cavalry | Horse! Ash-shafts down, brace! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #166 | Player Company Sergeant / Corporal (northern) | Own Infantry / Pikemen | Friendly infantry braces against oncoming cavalry | Riders coming! Set your glaives! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #195 | Player Company Sergeant / Corporal (crimson) | Own Infantry / Pikemen | Friendly infantry braces against oncoming cavalry | Horse! Halberds low, brace! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #196 | Player Company Sergeant / Corporal (crimson) | Own Infantry / Pikemen | Friendly infantry braces against oncoming cavalry | Cavalry! Set the pikes, take them! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #225 | Player Company Sergeant / Corporal (southern) | Own Infantry / Pikemen | Friendly infantry braces against oncoming cavalry | Riders! Plant spears in the sand, brace! | FLAG — Terrain assumption: breaks transportation on grass, river, or snow maps. | Riders! Plant spears deep, brace! |
| barks.json #226 | Player Company Sergeant / Corporal (southern) | Own Infantry / Pikemen | Friendly infantry braces against oncoming cavalry | Horse incoming! Lower spears, hold! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #255 | Player Company Sergeant / Corporal (steppe) | Own Infantry / Pikemen | Friendly infantry braces against oncoming cavalry | Horse! Set spears, brothers, brace! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #256 | Player Company Sergeant / Corporal (steppe) | Own Infantry / Pikemen | Friendly infantry braces against oncoming cavalry | Riders coming! Dig heels and brace! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #285 | Player Company Sergeant / Corporal (league) | Own Infantry / Pikemen | Friendly infantry braces against oncoming cavalry | Horse! Charter pikes down, brace! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #286 | Player Company Sergeant / Corporal (league) | Own Infantry / Pikemen | Friendly infantry braces against oncoming cavalry | Cavalry! Plant the butt, earn your coin! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #315 | Player Company Sergeant / Corporal (order) | Own Infantry / Pikemen | Friendly infantry braces against oncoming cavalry | Horse! Set spears in faith, brace! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #316 | Player Company Sergeant / Corporal (order) | Own Infantry / Pikemen | Friendly infantry braces against oncoming cavalry | Hold the pass! Lower points, brace! | FLAG — Terrain assumption: 'Hold the pass!' breaks transportation on open fields or sieges. | Hold the ground! Lower points, brace! |
| barks.json #334 | Player Company Sergeant / Corporal (bandit) | Own Infantry / Pikemen | Friendly infantry braces against oncoming cavalry | Horse! Pointy ends up, brace! | Pass — direct, clear, and distinct to speaker/culture. | — |

### `brace_hit` (11 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #73 | Player Company Sergeant / Corporal (generic) | Own Infantry / Pikemen | Friendly braced spears/pikes stop a cavalry charge | Stopped them cold! Hold the points! | Pass — direct, clear, functional. | — |
| barks.json #74 | Player Company Sergeant / Corporal (generic) | Own Infantry / Pikemen | Friendly braced spears/pikes stop a cavalry charge | Horse down! Keep the spears low! | Pass — direct, clear, functional. | — |
| barks.json #75 | Player Company Sergeant / Corporal (generic, Bold) | Own Infantry / Pikemen | Friendly braced spears/pikes stop a cavalry charge | Broke their charge! Press them! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #137 | Player Company Sergeant / Corporal (azure) | Own Infantry / Pikemen | Friendly braced spears/pikes stop a cavalry charge | Stopped their horse! Keep the points low! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #167 | Player Company Sergeant / Corporal (northern) | Own Infantry / Pikemen | Friendly braced spears/pikes stop a cavalry charge | Gutted their charge! Hold the wood! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #197 | Player Company Sergeant / Corporal (crimson) | Own Infantry / Pikemen | Friendly braced spears/pikes stop a cavalry charge | Unhorsed! Keep the halberds steady! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #227 | Player Company Sergeant / Corporal (southern) | Own Infantry / Pikemen | Friendly braced spears/pikes stop a cavalry charge | Their charge breaks on our spears! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #257 | Player Company Sergeant / Corporal (steppe) | Own Infantry / Pikemen | Friendly braced spears/pikes stop a cavalry charge | Took their riders down! Hold! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #287 | Player Company Sergeant / Corporal (league) | Own Infantry / Pikemen | Friendly braced spears/pikes stop a cavalry charge | Stopped them dead! Keep the hedge up! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #317 | Player Company Sergeant / Corporal (order) | Own Infantry / Pikemen | Friendly braced spears/pikes stop a cavalry charge | Their pride breaks on our steel! | FLAG — Vague / Indirect: omits any mention of cavalry/horses, so the listener doesn't know a charge was just stopped. | Their horse breaks on our steel! Hold! |
| barks.json #335 | Player Company Sergeant / Corporal (bandit) | Own Infantry / Pikemen | Friendly braced spears/pikes stop a cavalry charge | Got the horse! Hack the rider! | Pass — direct, clear, and distinct to speaker/culture. | — |

### `rally_answer` (12 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #76 | Nearest Friendly Sergeant / Named Man (generic) | Captain & Nearby Men | 0.32s after Captain blows Rally or King's Charge | With the captain! Stand fast! | Pass — direct, clear, functional. | — |
| barks.json #77 | Nearest Friendly Sergeant / Named Man (generic, Bold) | Captain & Nearby Men | 0.32s after Captain blows Rally or King's Charge | Turn back! For the captain! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #78 | Nearest Friendly Sergeant / Named Man (generic, Steady) | Captain & Nearby Men | 0.32s after Captain blows Rally or King's Charge | Hold. The banner still flies. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #79 | Nearest Friendly Sergeant / Named Man (generic, Grim) | Captain & Nearby Men | 0.32s after Captain blows Rally or King's Charge | We hold. No step back. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #138 | Nearest Friendly Sergeant / Named Man (azure) | Captain & Nearby Men | 0.32s after Captain blows Rally or King's Charge | For the Crown! We hold! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #168 | Nearest Friendly Sergeant / Named Man (northern) | Captain & Nearby Men | 0.32s after Captain blows Rally or King's Charge | For hearth and iron! Stand! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #198 | Nearest Friendly Sergeant / Named Man (crimson) | Captain & Nearby Men | 0.32s after Captain blows Rally or King's Charge | Vespra never yields! Hold! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #228 | Nearest Friendly Sergeant / Named Man (southern) | Captain & Nearby Men | 0.32s after Captain blows Rally or King's Charge | Under the Sun, we do not break! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #258 | Nearest Friendly Sergeant / Named Man (steppe) | Captain & Nearby Men | 0.32s after Captain blows Rally or King's Charge | The banner rides! Turn back! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #288 | Nearest Friendly Sergeant / Named Man (league) | Captain & Nearby Men | 0.32s after Captain blows Rally or King's Charge | Stand! We don't get paid if we run! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #318 | Nearest Friendly Sergeant / Named Man (order) | Captain & Nearby Men | 0.32s after Captain blows Rally or King's Charge | The Chapter never breaks! Stand! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #336 | Nearest Friendly Sergeant / Named Man (bandit) | Captain & Nearby Men | 0.32s after Captain blows Rally or King's Charge | Back in! We ain't done yet! | Pass — direct, clear, and distinct to speaker/culture. | — |

### `flank_warn` (11 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #80 | Player Company Sergeant (generic) | Own Company & Captain | Friendly company under flank pressure (> 2) | Flank! Wheel the line! | Pass — direct, clear, functional. | — |
| barks.json #81 | Player Company Sergeant (generic) | Own Company & Captain | Friendly company under flank pressure (> 2) | They're on our flank! Turn shields! | Pass — direct, clear, functional. | — |
| barks.json #82 | Player Company Sergeant (generic, Steady) | Own Company & Captain | Friendly company under flank pressure (> 2) | Watch the wing! Close the gap! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #139 | Player Company Sergeant (azure) | Own Company & Captain | Friendly company under flank pressure (> 2) | Flank! Wheel the bills! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #169 | Player Company Sergeant (northern) | Own Company & Captain | Friendly company under flank pressure (> 2) | Wolves on our flank! Turn shields! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #199 | Player Company Sergeant (crimson) | Own Company & Captain | Friendly company under flank pressure (> 2) | Flank exposed! Wheel the halberds! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #229 | Player Company Sergeant (southern) | Own Company & Captain | Friendly company under flank pressure (> 2) | They turn our flank! Wheel spears! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #259 | Player Company Sergeant (steppe) | Own Company & Captain | Friendly company under flank pressure (> 2) | Watch the wing! Wheel to meet them! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #289 | Player Company Sergeant (league) | Own Company & Captain | Friendly company under flank pressure (> 2) | Flank! Wheel the pikes! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #319 | Player Company Sergeant (order) | Own Company & Captain | Friendly company under flank pressure (> 2) | Flank threatened! Turn the wall, brothers! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #337 | Player Company Sergeant (bandit) | Own Company & Captain | Friendly company under flank pressure (> 2) | They're round our side! Turn! | Pass — direct, clear, and distinct to speaker/culture. | — |

### `waver_hold` (11 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #83 | Player Company Sergeant (generic) | Own Shaken Company | Friendly company broken or average morale < 42 | Hold your nerve! Don't run! | Pass — direct, clear, functional. | — |
| barks.json #84 | Player Company Sergeant (generic, Grim) | Own Shaken Company | Friendly company broken or average morale < 42 | Stand. Running gets you cut down. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #85 | Player Company Sergeant (generic, Steady) | Own Shaken Company | Friendly company broken or average morale < 42 | Close the line. Stay together. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #140 | Player Company Sergeant (azure) | Own Shaken Company | Friendly company broken or average morale < 42 | Stand, yeomen! Don't shame the banner! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #170 | Player Company Sergeant (northern) | Own Shaken Company | Friendly company broken or average morale < 42 | No coward dies warm! Stand fast! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #200 | Player Company Sergeant (crimson) | Own Shaken Company | Friendly company broken or average morale < 42 | Hold your pride! Stand your ground! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #230 | Player Company Sergeant (southern) | Own Shaken Company | Friendly company broken or average morale < 42 | Steady! Honour lives in the stand! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #260 | Player Company Sergeant (steppe) | Own Shaken Company | Friendly company broken or average morale < 42 | Stay in the saddle. Stand, brothers. | FLAG — Unit-type mismatch: Steppe foot units also use this pool. | Hold your ground! Stand, brothers! |
| barks.json #290 | Player Company Sergeant (league) | Own Shaken Company | Friendly company broken or average morale < 42 | Keep your nerve! Hold the charter! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #320 | Player Company Sergeant (order) | Own Shaken Company | Friendly company broken or average morale < 42 | Remember your vow! Do not flee! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #338 | Player Company Sergeant (bandit) | Own Shaken Company | Friendly company broken or average morale < 42 | Don't bolt or they'll ride us down! | Pass — direct, clear, and distinct to speaker/culture. | — |

### `arrows_out` (2 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #86 | Player Ranged Sergeant (generic) | Own Company & Captain | All living units in ranged company hit 0 ammo | Quivers dry! Draw steel! | Pass — direct, clear, functional. | — |
| barks.json #87 | Player Ranged Sergeant (generic, Grim) | Own Company & Captain | All living units in ranged company hit 0 ammo | Last shaft gone. Blades out. | Pass — direct, clear, and distinct to speaker/culture. | — |

### `volley_call` (10 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #88 | Player Ranged Sergeant (generic) | Own Ranged Company | Friendly ranged company looses a volley | Draw. Loose! | Pass — direct, clear, functional. | — |
| barks.json #89 | Player Ranged Sergeant (generic) | Own Ranged Company | Friendly ranged company looses a volley | Volley! Rain on them! | Pass — direct, clear, functional. | — |
| barks.json #90 | Player Ranged Sergeant (generic, Steady) | Own Ranged Company | Friendly ranged company looses a volley | High arc. Let fly. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #141 | Player Ranged Sergeant (azure) | Own Ranged Company | Friendly ranged company looses a volley | Aim steady. Loose! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #171 | Player Ranged Sergeant (northern) | Own Ranged Company | Friendly ranged company looses a volley | Draw deep. Let fly! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #201 | Player Ranged Sergeant (crimson) | Own Ranged Company | Friendly ranged company looses a volley | Draw. Loose for Vespra! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #231 | Player Ranged Sergeant (southern) | Own Ranged Company | Friendly ranged company looses a volley | High arc. Rain upon them! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #261 | Player Ranged Sergeant (steppe) | Own Ranged Company | Friendly ranged company looses a volley | Sting them. Loose! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #291 | Player Ranged Sergeant (league) | Own Ranged Company | Friendly ranged company looses a volley | Level bows. Loose! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #321 | Player Ranged Sergeant (order) | Own Ranged Company | Friendly ranged company looses a volley | Loose in unison! | Pass — direct, clear, and distinct to speaker/culture. | — |

### `clash_cry` (10 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #91 | Player Company Sergeant (generic) | Own Company | First major melee clash of the battle (>= 3 engaged) | Here they come! Shields up! | Pass — direct, clear, functional. | — |
| barks.json #92 | Player Company Sergeant (generic, Bold) | Own Company | First major melee clash of the battle (>= 3 engaged) | Into them! Give no ground! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #93 | Player Company Sergeant (generic, Grim) | Own Company | First major melee clash of the battle (>= 3 engaged) | Steel meets steel. Hold! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #142 | Player Company Sergeant (azure) | Own Company | First major melee clash of the battle (>= 3 engaged) | Here they come! Brevon stands! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #172 | Player Company Sergeant (northern) | Own Company | First major melee clash of the battle (>= 3 engaged) | Iron meets iron! Skar stands! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #202 | Player Company Sergeant (crimson) | Own Company | First major melee clash of the battle (>= 3 engaged) | Blades up! Let them taste steel! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #232 | Player Company Sergeant (southern) | Own Company | First major melee clash of the battle (>= 3 engaged) | Steel shines at noon! Meet them! | FLAG — Time/Weather mismatch: breaks transportation at night, dusk, or in rain. | By the Sun! Meet their steel! |
| barks.json #262 | Player Company Sergeant (steppe) | Own Company | First major melee clash of the battle (>= 3 engaged) | Under the open sky! Into them! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #292 | Player Company Sergeant (league) | Own Company | First major melee clash of the battle (>= 3 engaged) | Here they come! Work the pikes! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #322 | Player Company Sergeant (order) | Own Company | First major melee clash of the battle (>= 3 engaged) | Light endures! Meet their steel! | Pass — direct, clear, and distinct to speaker/culture. | — |

### `victory_cheer` (11 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #94 | Player Company Sergeant (generic) | Own Company & Army | Enemy army breaks / pursuit begins | They break! Ride them down! | Pass — direct, clear, functional. | — |
| barks.json #95 | Player Company Sergeant (generic, Bold) | Own Company & Army | Enemy army breaks / pursuit begins | The field is ours! Huzzah! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #96 | Player Company Sergeant (generic, Merry) | Own Company & Army | Enemy army breaks / pursuit begins | They're running! Run them off! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #143 | Player Company Sergeant (azure) | Own Company & Army | Enemy army breaks / pursuit begins | They break! Ride them down for Brevon! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #173 | Player Company Sergeant (northern) | Own Company & Army | Enemy army breaks / pursuit begins | They flee! Send them to the ice! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #203 | Player Company Sergeant (crimson) | Own Company & Army | Enemy army breaks / pursuit begins | They break! The field belongs to Vespra! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #233 | Player Company Sergeant (southern) | Own Company & Army | Enemy army breaks / pursuit begins | They scatter like dust! Run them down! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #263 | Player Company Sergeant (steppe) | Own Company & Army | Enemy army breaks / pursuit begins | They run like sheep! Hunt them down! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #293 | Player Company Sergeant (league) | Own Company & Army | Enemy army breaks / pursuit begins | Contract paid in full! Run them off! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #323 | Player Company Sergeant (order) | Own Company & Army | Enemy army breaks / pursuit begins | They break before the Chapter! Ride them down! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #339 | Player Company Sergeant (bandit) | Own Company & Army | Enemy army breaks / pursuit begins | They're running! Everything's ours! | Pass — direct, clear, and distinct to speaker/culture. | — |

### `foe_brace` (13 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #97 | Enemy Sergeant / Brigand (generic) | Enemy Company | Enemy infantry braces against oncoming cavalry | Horse! Set spears! | Pass — direct, clear, functional. | — |
| barks.json #98 | Enemy Sergeant / Brigand (generic) | Enemy Company | Enemy infantry braces against oncoming cavalry | Brace the front! Take them! | Pass — direct, clear, functional. | — |
| barks.json #144 | Enemy Sergeant / Brigand (azure) | Enemy Company | Enemy infantry braces against oncoming cavalry | Horse! Bills up, hold fast! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #174 | Enemy Sergeant / Brigand (northern) | Enemy Company | Enemy infantry braces against oncoming cavalry | Horse! Set spears, karls! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #204 | Enemy Sergeant / Brigand (crimson) | Enemy Company | Enemy infantry braces against oncoming cavalry | Horse! Halberds down, brace! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #234 | Enemy Sergeant / Brigand (southern) | Enemy Company | Enemy infantry braces against oncoming cavalry | Horse! Plant spears, brace! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #264 | Enemy Sergeant / Brigand (steppe) | Enemy Company | Enemy infantry braces against oncoming cavalry | Riders! Spears out, brace! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #294 | Enemy Sergeant / Brigand (league) | Enemy Company | Enemy infantry braces against oncoming cavalry | Horse! Pikes down, brace! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #324 | Enemy Sergeant / Brigand (order) | Enemy Company | Enemy infantry braces against oncoming cavalry | Horse! Sworn spears, brace! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #340 | Enemy Sergeant / Brigand (bandit) | Enemy Company | Enemy infantry braces against oncoming cavalry | Horse! Sticks up, brace! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #360 | Enemy Sergeant / Brigand (bandit) | Enemy Company | Enemy infantry braces against oncoming cavalry | Riders! Get behind Big Tam! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #439 | Enemy Sergeant / Brigand (bandit_deserters) | Enemy Company | Enemy infantry braces against oncoming cavalry | Horse! You remember this bit! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #455 | Enemy Sergeant / Brigand (bandit_robbers) | Enemy Company | Enemy infantry braces against oncoming cavalry | Meet them, horse to horse! | Pass — direct, clear, and distinct to speaker/culture. | — |

### `foe_charge` (20 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #99 | Enemy Sergeant / Brigand (generic) | Enemy Company | Enemy company charges near Player (<= 36m) | Onward! Smash their line! | Pass — direct, clear, functional. | — |
| barks.json #100 | Enemy Sergeant / Brigand (generic) | Enemy Company | Enemy company charges near Player (<= 36m) | Charge! Take their banner! | Pass — direct, clear, functional. | — |
| barks.json #145 | Enemy Sergeant / Brigand (azure) | Enemy Company | Enemy company charges near Player (<= 36m) | For the Crown! Forward! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #175 | Enemy Sergeant / Brigand (northern) | Enemy Company | Enemy company charges near Player (<= 36m) | Axes out! Tear them down! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #205 | Enemy Sergeant / Brigand (crimson) | Enemy Company | Enemy company charges near Player (<= 36m) | Red banners! Forward! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #235 | Enemy Sergeant / Brigand (southern) | Enemy Company | Enemy company charges near Player (<= 36m) | For Qadir! Sweep them away! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #265 | Enemy Sergeant / Brigand (steppe) | Enemy Company | Enemy company charges near Player (<= 36m) | Drums beat! Sweep their line! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #295 | Enemy Sergeant / Brigand (league) | Enemy Company | Enemy company charges near Player (<= 36m) | Advance the pikes! Break them! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #325 | Enemy Sergeant / Brigand (order) | Enemy Company | Enemy company charges near Player (<= 36m) | For Tarn! Break them! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #341 | Enemy Sergeant / Brigand (bandit) | Enemy Company | Enemy company charges near Player (<= 36m) | Rush 'em! Strip 'em bare! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #359 | Enemy Sergeant / Brigand (bandit) | Enemy Company | Enemy company charges near Player (<= 36m) | All in! Last one gets no share! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #375 | Enemy Sergeant / Brigand (bandit_highwaymen) | Enemy Company | Enemy company charges near Player (<= 36m) | Collect the toll! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #376 | Enemy Sergeant / Brigand (bandit_highwaymen) | Enemy Company | Enemy company charges near Player (<= 36m) | Pull 'em off the road! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #391 | Enemy Sergeant / Brigand (bandit_poachers) | Enemy Company | Enemy company charges near Player (<= 36m) | Knives out! Gut and dress 'em! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #406 | Enemy Sergeant / Brigand (bandit_reivers) | Enemy Company | Enemy company charges near Player (<= 36m) | Ride 'em down! Mind the horses! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #407 | Enemy Sergeant / Brigand (bandit_reivers) | Enemy Company | Enemy company charges near Player (<= 36m) | Through 'em and home! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #422 | Enemy Sergeant / Brigand (bandit_corsairs) | Enemy Company | Enemy company charges near Player (<= 36m) | Board 'em! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #423 | Enemy Sergeant / Brigand (bandit_corsairs) | Enemy Company | Enemy company charges near Player (<= 36m) | Hooks and blades! Over the rail! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #438 | Enemy Sergeant / Brigand (bandit_deserters) | Enemy Company | Enemy company charges near Player (<= 36m) | Like they taught us! Forward! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #454 | Enemy Sergeant / Brigand (bandit_robbers) | Enemy Company | Enemy company charges near Player (<= 36m) | Lances! Earn your supper! | Pass — direct, clear, and distinct to speaker/culture. | — |

### `foe_taunt` (25 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #101 | Enemy Captain / Brigand (generic) | Player Captain | Enemy leader or brigand band closes on Player | Show me that steel, captain! | Pass — direct, clear, functional. | — |
| barks.json #102 | Enemy Captain / Brigand (generic, Proud) | Player Captain | Enemy leader or brigand band closes on Player | Step forward! Let both hosts watch! | FLAG — Stiff / Theatrical (D2): 'both hosts' is overly formal for a battlefield shout. | Step out! Show your men what you're worth! |
| barks.json #103 | Enemy Captain / Brigand (generic, Grim) | Player Captain | Enemy leader or brigand band closes on Player | Your banner falls today. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #104 | Enemy Captain / Brigand (generic, Bold) | Player Captain | Enemy leader or brigand band closes on Player | Come then. Let's see what you're made of. | FLAG — Cliché: stock action-movie taunt. | Come on, then! Cross steel with me! |
| barks.json #349 | Enemy Captain / Brigand (bandit) | Player Captain | Enemy leader or brigand band closes on Player | I want that one's coat! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #350 | Enemy Captain / Brigand (bandit) | Player Captain | Enemy leader or brigand band closes on Player | Who gets the horse? | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #351 | Enemy Captain / Brigand (bandit) | Player Captain | Enemy leader or brigand band closes on Player | Share and share alike, lads! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #367 | Enemy Captain / Brigand (bandit_highwaymen) | Player Captain | Enemy leader or brigand band closes on Player | Stand and deliver, captain! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #368 | Enemy Captain / Brigand (bandit_highwaymen) | Player Captain | Enemy leader or brigand band closes on Player | Toll's due! Count it out! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #369 | Enemy Captain / Brigand (bandit_highwaymen) | Player Captain | Enemy leader or brigand band closes on Player | Never robbed a whole army before! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #383 | Enemy Captain / Brigand (bandit_poachers) | Player Captain | Enemy leader or brigand band closes on Player | Aim for the plump one! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #384 | Enemy Captain / Brigand (bandit_poachers) | Player Captain | Enemy leader or brigand band closes on Player | I'll have the captain mounted! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #385 | Enemy Captain / Brigand (bandit_poachers) | Player Captain | Enemy leader or brigand band closes on Player | Stand still, it spoils the meat! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #398 | Enemy Captain / Brigand (bandit_reivers) | Player Captain | Enemy leader or brigand band closes on Player | Ours by sundown, all of it! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #399 | Enemy Captain / Brigand (bandit_reivers) | Player Captain | Enemy leader or brigand band closes on Player | That horse is wasted on you! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #400 | Enemy Captain / Brigand (bandit_reivers) | Player Captain | Enemy leader or brigand band closes on Player | Say goodbye to your byre! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #414 | Enemy Captain / Brigand (bandit_corsairs) | Player Captain | Enemy leader or brigand band closes on Player | Chains for the strong ones! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #415 | Enemy Captain / Brigand (bandit_corsairs) | Player Captain | Enemy leader or brigand band closes on Player | Nail his banner to the mast! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #416 | Enemy Captain / Brigand (bandit_corsairs) | Player Captain | Enemy leader or brigand band closes on Player | Over the side with him! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #430 | Enemy Captain / Brigand (bandit_deserters) | Player Captain | Enemy leader or brigand band closes on Player | They still salute you? Sweet! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #431 | Enemy Captain / Brigand (bandit_deserters) | Player Captain | Enemy leader or brigand band closes on Player | What's he pay you? Is it late? | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #432 | Enemy Captain / Brigand (bandit_deserters) | Player Captain | Enemy leader or brigand band closes on Player | I know that drill! Sloppy! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #446 | Enemy Captain / Brigand (bandit_robbers) | Player Captain | Enemy leader or brigand band closes on Player | Draw, sir, or be ridden over! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #447 | Enemy Captain / Brigand (bandit_robbers) | Player Captain | Enemy leader or brigand band closes on Player | I'll hang your shield in my hall! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #448 | Enemy Captain / Brigand (bandit_robbers) | Player Captain | Enemy leader or brigand band closes on Player | Your armour, sir, or your neck! | Pass — direct, clear, and distinct to speaker/culture. | — |

### `foe_grudge_taunt` (3 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #105 | Enemy Grudge Rival (generic) | Player Captain | Enemy leader with active Grudge closes on Player (<= 38m) | No quarter today. Only iron. | FLAG — Generic / Flat: doesn't sound personal enough for a named grudge rival. | No ransom today, captain. Only iron. |
| barks.json #106 | Enemy Grudge Rival (generic) | Player Captain | Enemy leader with active Grudge closes on Player (<= 38m) | I have waited for this field, captain! | Pass — direct, clear, functional. | — |
| barks.json #107 | Enemy Grudge Rival (generic) | Player Captain | Enemy leader with active Grudge closes on Player (<= 38m) | We settle our debt in steel! | FLAG — Stock fantasy cliché: 'settle our debt in steel' is generic. | You owe me blood, captain. Pay it! |

### `man_rally` (4 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #108 | Friendly Named Soldier (generic) | Captain & Nearby Men | Named soldier fighting beside Player (<= 14m) | The captain is with us! Hold! | Pass — direct, clear, functional. | — |
| barks.json #109 | Friendly Named Soldier (generic, Bold) | Captain & Nearby Men | Named soldier fighting beside Player (<= 14m) | Captain's here! Push them back! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #110 | Friendly Named Soldier (generic, Steady) | Captain & Nearby Men | Named soldier fighting beside Player (<= 14m) | Close on the banner. We're fine. | FLAG — Modernism / Under-dramatic: 'We're fine.' sounds casual and undercuts battle urgency. | Close on the banner. Hold your nerve! |
| barks.json #111 | Friendly Named Soldier (generic, Merry) | Captain & Nearby Men | Named soldier fighting beside Player (<= 14m) | Good timing, captain! | FLAG — Vague / Single-function: generic modern pleasantry; doesn't anchor the fight. | Just in time, captain! Watch your left! |

### `man_brother_reply` (4 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #112 | Friendly Named Brother (generic) | Named Brother ({other}) | 1.45s after brother fells an enemy captain or horseman | Right beside you, {other}! | Pass — direct, clear, functional. | — |
| barks.json #113 | Friendly Named Brother (generic, Bold) | Named Brother ({other}) | 1.45s after brother fells an enemy captain or horseman | Save one for me, {other}! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #114 | Friendly Named Brother (generic, Grim) | Named Brother ({other}) | 1.45s after brother fells an enemy captain or horseman | Keep your guard up, {other}. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #115 | Friendly Named Brother (generic, Merry) | Named Brother ({other}) | 1.45s after brother fells an enemy captain or horseman | Always showing off, {other}! | Pass — direct, clear, and distinct to speaker/culture. | — |

### `band_hail` (28 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #342 | Brigand Band Spokesman (bandit) | Player Captain (Campaign Map) | Brigand band hails Player when Might >= 80% of Player | That's a lot of boots for so few men. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #343 | Brigand Band Spokesman (bandit) | Player Captain (Campaign Map) | Brigand band hails Player when Might >= 80% of Player | Purses on the grass. Swords after. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #344 | Brigand Band Spokesman (bandit) | Player Captain (Campaign Map) | Brigand band hails Player when Might >= 80% of Player | We counted you twice. Took no time. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #345 | Brigand Band Spokesman (bandit) | Player Captain (Campaign Map) | Brigand band hails Player when Might >= 80% of Player | Leave the mules and walk. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #361 | Brigand Band Spokesman (bandit_highwaymen) | Player Captain (Campaign Map) | Brigand band hails Player when Might >= 80% of Player | Toll's gone up. It's everything. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #362 | Brigand Band Spokesman (bandit_highwaymen) | Player Captain (Campaign Map) | Brigand band hails Player when Might >= 80% of Player | The King's road. Our toll. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #363 | Brigand Band Spokesman (bandit_highwaymen) | Player Captain (Campaign Map) | Brigand band hails Player when Might >= 80% of Player | Stand and pay. Or lie down and pay. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #364 | Brigand Band Spokesman (bandit_highwaymen) | Player Captain (Campaign Map) | Brigand band hails Player when Might >= 80% of Player | Your carts look heavy. Let us help. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #377 | Brigand Band Spokesman (bandit_poachers) | Player Captain (Campaign Map) | Brigand band hails Player when Might >= 80% of Player | Two legs, no antlers. Still in season. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #378 | Brigand Band Spokesman (bandit_poachers) | Player Captain (Campaign Map) | Brigand band hails Player when Might >= 80% of Player | We've had a bead on you since the ford. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #379 | Brigand Band Spokesman (bandit_poachers) | Player Captain (Campaign Map) | Brigand band hails Player when Might >= 80% of Player | Deer run better than you lot. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #380 | Brigand Band Spokesman (bandit_poachers) | Player Captain (Campaign Map) | Brigand band hails Player when Might >= 80% of Player | Lord's deer, lord's men. All one to us. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #392 | Brigand Band Spokesman (bandit_reivers) | Player Captain (Campaign Map) | Brigand band hails Player when Might >= 80% of Player | We came for cattle. You'll do. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #393 | Brigand Band Spokesman (bandit_reivers) | Player Captain (Campaign Map) | Brigand band hails Player when Might >= 80% of Player | Our grandfathers robbed yours. Good days. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #394 | Brigand Band Spokesman (bandit_reivers) | Player Captain (Campaign Map) | Brigand band hails Player when Might >= 80% of Player | Nice horses. We'll ride them home. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #395 | Brigand Band Spokesman (bandit_reivers) | Player Captain (Campaign Map) | Brigand band hails Player when Might >= 80% of Player | Light your beacons. Nobody's coming. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #408 | Brigand Band Spokesman (bandit_corsairs) | Player Captain (Campaign Map) | Brigand band hails Player when Might >= 80% of Player | A fair tide, and you at the end of it. | FLAG — Cryptic / Meandering: unclear threat when hailing on an overland road. | Fair wind for us, bad day for you. |
| barks.json #409 | Brigand Band Spokesman (bandit_corsairs) | Player Captain (Campaign Map) | Brigand band hails Player when Might >= 80% of Player | The benches want rowers. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #410 | Brigand Band Spokesman (bandit_corsairs) | Player Captain (Campaign Map) | Brigand band hails Player when Might >= 80% of Player | Strike your colours, landsman. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #411 | Brigand Band Spokesman (bandit_corsairs) | Player Captain (Campaign Map) | Brigand band hails Player when Might >= 80% of Player | We sold a captain last month. Poor price. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #424 | Brigand Band Spokesman (bandit_deserters) | Player Captain (Campaign Map) | Brigand band hails Player when Might >= 80% of Player | Pay's late with your lot too, I'd wager. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #425 | Brigand Band Spokesman (bandit_deserters) | Player Captain (Campaign Map) | Brigand band hails Player when Might >= 80% of Player | I held a line like yours. Once. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #426 | Brigand Band Spokesman (bandit_deserters) | Player Captain (Campaign Map) | Brigand band hails Player when Might >= 80% of Player | Our sergeant ran first. Good man. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #427 | Brigand Band Spokesman (bandit_deserters) | Player Captain (Campaign Map) | Brigand band hails Player when Might >= 80% of Player | Same drill, captain. No lord to keep the winnings. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #440 | Brigand Band Spokesman (bandit_robbers) | Player Captain (Campaign Map) | Brigand band hails Player when Might >= 80% of Player | I had a manor once. Yours will do. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #441 | Brigand Band Spokesman (bandit_robbers) | Player Captain (Campaign Map) | Brigand band hails Player when Might >= 80% of Player | Kneel and I may ransom you. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #442 | Brigand Band Spokesman (bandit_robbers) | Player Captain (Campaign Map) | Brigand band hails Player when Might >= 80% of Player | Spurs I earned. The road I took. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #443 | Brigand Band Spokesman (bandit_robbers) | Player Captain (Campaign Map) | Brigand band hails Player when Might >= 80% of Player | A knight must eat, captain. | Pass — direct, clear, and distinct to speaker/culture. | — |

### `band_wary` (15 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #346 | Brigand Band Spokesman (bandit) | Player Captain (Campaign Map) | Brigand band backs off when Might < 80% of Player | Easy, now. Only looking. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #347 | Brigand Band Spokesman (bandit) | Player Captain (Campaign Map) | Brigand band backs off when Might < 80% of Player | Nobody said they'd have mail. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #348 | Brigand Band Spokesman (bandit) | Player Captain (Campaign Map) | Brigand band backs off when Might < 80% of Player | We could both use a different road. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #365 | Brigand Band Spokesman (bandit_highwaymen) | Player Captain (Campaign Map) | Brigand band backs off when Might < 80% of Player | Wrong coach, lads. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #366 | Brigand Band Spokesman (bandit_highwaymen) | Player Captain (Campaign Map) | Brigand band backs off when Might < 80% of Player | Road's free today. Off you go. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #381 | Brigand Band Spokesman (bandit_poachers) | Player Captain (Campaign Map) | Brigand band backs off when Might < 80% of Player | Too many dogs on this hunt. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #382 | Brigand Band Spokesman (bandit_poachers) | Player Captain (Campaign Map) | Brigand band backs off when Might < 80% of Player | Back in the trees, quiet. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #396 | Brigand Band Spokesman (bandit_reivers) | Player Captain (Campaign Map) | Brigand band backs off when Might < 80% of Player | Turn the herd. Not worth the riding. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #397 | Brigand Band Spokesman (bandit_reivers) | Player Captain (Campaign Map) | Brigand band backs off when Might < 80% of Player | There's easier beef over the hill. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #412 | Brigand Band Spokesman (bandit_corsairs) | Player Captain (Campaign Map) | Brigand band backs off when Might < 80% of Player | Wind's turned. Back to the boats. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #413 | Brigand Band Spokesman (bandit_corsairs) | Player Captain (Campaign Map) | Brigand band backs off when Might < 80% of Player | That's no merchant. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #428 | Brigand Band Spokesman (bandit_deserters) | Player Captain (Campaign Map) | Brigand band backs off when Might < 80% of Player | I ran from better odds than this. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #429 | Brigand Band Spokesman (bandit_deserters) | Player Captain (Campaign Map) | Brigand band backs off when Might < 80% of Player | They've a captain. We had one. Look at us. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #444 | Brigand Band Spokesman (bandit_robbers) | Player Captain (Campaign Map) | Brigand band backs off when Might < 80% of Player | This is beneath us. Another day. | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #445 | Brigand Band Spokesman (bandit_robbers) | Player Captain (Campaign Map) | Brigand band backs off when Might < 80% of Player | That's good steel they carry. | Pass — direct, clear, and distinct to speaker/culture. | — |

### `foe_jeer` (22 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #352 | Enemy Brigand (bandit) | Player Captain / Men | Brigand band jeers mid-fight (every 16s) | Mind the boots, they're mine! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #353 | Enemy Brigand (bandit) | Player Captain / Men | Brigand band jeers mid-fight (every 16s) | He's got rings! Check his fingers! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #354 | Enemy Brigand (bandit) | Player Captain / Men | Brigand band jeers mid-fight (every 16s) | Don't bleed on the cloak! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #355 | Enemy Brigand (bandit) | Player Captain / Men | Brigand band jeers mid-fight (every 16s) | Stop running, you're sweating in my shirt! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #370 | Enemy Brigand (bandit_highwaymen) | Player Captain / Men | Brigand band jeers mid-fight (every 16s) | That's the toll paid! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #371 | Enemy Brigand (bandit_highwaymen) | Player Captain / Men | Brigand band jeers mid-fight (every 16s) | Keep the change! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #372 | Enemy Brigand (bandit_highwaymen) | Player Captain / Men | Brigand band jeers mid-fight (every 16s) | Check the saddlebags! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #386 | Enemy Brigand (bandit_poachers) | Player Captain / Men | Brigand band jeers mid-fight (every 16s) | Got him through the haunch! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #387 | Enemy Brigand (bandit_poachers) | Player Captain / Men | Brigand band jeers mid-fight (every 16s) | Deer don't scream like that! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #388 | Enemy Brigand (bandit_poachers) | Player Captain / Men | Brigand band jeers mid-fight (every 16s) | My arrow! That one's mine! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #401 | Enemy Brigand (bandit_reivers) | Player Captain / Men | Brigand band jeers mid-fight (every 16s) | Catch the loose horse! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #402 | Enemy Brigand (bandit_reivers) | Player Captain / Men | Brigand band jeers mid-fight (every 16s) | Cows put up more fight! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #403 | Enemy Brigand (bandit_reivers) | Player Captain / Men | Brigand band jeers mid-fight (every 16s) | Rope him, he'll ransom! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #417 | Enemy Brigand (bandit_corsairs) | Player Captain / Men | Brigand band jeers mid-fight (every 16s) | You'll row nicely! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #418 | Enemy Brigand (bandit_corsairs) | Player Captain / Men | Brigand band jeers mid-fight (every 16s) | He sinks like ballast! | FLAG — Terrain mismatch: nautical metaphor feels odd when fighting far inland. | Down he goes! Haul him off! |
| barks.json #419 | Enemy Brigand (bandit_corsairs) | Player Captain / Men | Brigand band jeers mid-fight (every 16s) | Mind the goods, we sell those! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #433 | Enemy Brigand (bandit_deserters) | Player Captain / Men | Brigand band jeers mid-fight (every 16s) | Dress your ranks! Ha! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #434 | Enemy Brigand (bandit_deserters) | Player Captain / Men | Brigand band jeers mid-fight (every 16s) | Go home! I did! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #435 | Enemy Brigand (bandit_deserters) | Player Captain / Men | Brigand band jeers mid-fight (every 16s) | Two months' wages, that coat! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #449 | Enemy Brigand (bandit_robbers) | Player Captain / Men | Brigand band jeers mid-fight (every 16s) | My squire hits harder! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #450 | Enemy Brigand (bandit_robbers) | Player Captain / Men | Brigand band jeers mid-fight (every 16s) | Yield, you're worth more whole! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #451 | Enemy Brigand (bandit_robbers) | Player Captain / Men | Brigand band jeers mid-fight (every 16s) | Scratch the plate and you'll pay! | Pass — direct, clear, and distinct to speaker/culture. | — |

### `foe_waver` (15 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| barks.json #356 | Enemy Brigand (bandit) | Own Brigand Band | Brigand band drops below 50% strength | No purse is worth this! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #357 | Enemy Brigand (bandit) | Own Brigand Band | Brigand band drops below 50% strength | Who said they'd be easy? | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #358 | Enemy Brigand (bandit) | Own Brigand Band | Brigand band drops below 50% strength | I'm owed a share! I'm leaving! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #373 | Enemy Brigand (bandit_highwaymen) | Own Brigand Band | Brigand band drops below 50% strength | Let 'em pass! Let 'em pass! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #374 | Enemy Brigand (bandit_highwaymen) | Own Brigand Band | Brigand band drops below 50% strength | Back to the ditch! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #389 | Enemy Brigand (bandit_poachers) | Own Brigand Band | Brigand band drops below 50% strength | They're in the trees! Scatter! | FLAG — Terrain assumption: breaks transportation on treeless plains/hills. | They're closing in! Scatter! |
| barks.json #390 | Enemy Brigand (bandit_poachers) | Own Brigand Band | Brigand band drops below 50% strength | The warden never hit this hard! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #404 | Enemy Brigand (bandit_reivers) | Own Brigand Band | Brigand band drops below 50% strength | Over the border! Ride! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #405 | Enemy Brigand (bandit_reivers) | Own Brigand Band | Brigand band drops below 50% strength | Leave the beasts! Ride! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #420 | Enemy Brigand (bandit_corsairs) | Own Brigand Band | Brigand band drops below 50% strength | To the boats! Push off! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #421 | Enemy Brigand (bandit_corsairs) | Own Brigand Band | Brigand band drops below 50% strength | Cut the lines! Leave them! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #436 | Enemy Brigand (bandit_deserters) | Own Brigand Band | Brigand band drops below 50% strength | I've run before! I can run again! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #437 | Enemy Brigand (bandit_deserters) | Own Brigand Band | Brigand band drops below 50% strength | Not dying for free! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #452 | Enemy Brigand (bandit_robbers) | Own Brigand Band | Brigand band drops below 50% strength | Save the horses! | Pass — direct, clear, and distinct to speaker/culture. | — |
| barks.json #453 | Enemy Brigand (bandit_robbers) | Own Brigand Band | Brigand band drops below 50% strength | I'll not be taken by farmers! | Pass — direct, clear, and distinct to speaker/culture. | — |

---
## 2. `BattleScreen.FirstFight.cs` & `AldenLines.FirstFight` — Tutorial / First Fight Callouts (15 lines)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| VoiceActing.cs:197 (via BattleScreen.FirstFight.cs:40) | Sergeant Alden | Player Captain | FirstFight opening film shot 1 | RED-CAP BANDITS BURNED A MILL HERE LAST NIGHT. THE MILLER WAS STILL INSIDE! | Pass — direct, stark, establishes stakes and Alden's bitterness without exposition bloat. | — |
| VoiceActing.cs:198 (via BattleScreen.FirstFight.cs:41) | Sergeant Alden | Player Captain | FirstFight opening film shot 2 | LOOK AT THEM, CAPTAIN. HALF HAVE NEVER SEEN A MAN KILLED. | Pass — direct, concise, reveals both the greenness of the recruits and Alden's protective weight. | — |
| VoiceActing.cs:199 (via BattleScreen.FirstFight.cs:42) | Sergeant Alden | Player Captain | FirstFight opening film shot 3 | I LOST ONE CAPTAIN. I WON'T LOSE ANOTHER! STAY BY ME. | Pass — direct, emotionally grounded, carries clear tactical & personal intent. | — |
| BattleScreen.FirstFight.cs:89 | Sergeant Alden | Player Captain | FirstFight Step.Walk | ONE OF THEIR SCOUTS IS HIDING AHEAD OF US. WALK OUT TO THE GOLD RING AND HE'LL SHOW HIMSELF. | Pass — clear, direct, blends world framing with the gold-ring cue. | — |
| BattleScreen.FirstFight.cs:91 | Sergeant Alden | Player Captain | FirstFight Step.Strike | THERE HE IS. MOVE THE MOUSE LEFT, RIGHT OR UP TO CHOOSE YOUR SWING, THEN CLICK. HOLD THE CLICK FOR A HARDER BLOW. | FLAG — Voice break (D2/Mismatching style): pure UI-manual phrasing ('MOVE THE MOUSE... THEN CLICK') clashes with Alden's gritty voice, though mechanically clear. | THERE HE IS. PICK YOUR ANGLE AND STRIKE—HOLD FOR A HEAVIER BLOW. |
| BattleScreen.FirstFight.cs:93 | Sergeant Alden | Player Captain | FirstFight Step.Block | A SECOND SCOUT. DON'T ATTACK HIM YET. FACE HIM, HOLD YOUR GUARD UP, AND LET HIM HIT IT TWICE. | Pass — direct, clear, urgent. | — |
| BattleScreen.FirstFight.cs:95 | Sergeant Alden | Player Captain | FirstFight Step.Follow | WELL BLOCKED. NOW YOUR MEN. THEY'RE WAITING BEHIND YOU, SO ORDER THEM ALL TO FOLLOW YOU. | FLAG — Wordy / Slightly padded: 'THEY'RE WAITING BEHIND YOU, SO' slows a crisp command. | WELL BLOCKED. YOUR MEN ARE BEHIND YOU—CALL THEM TO FOLLOW. |
| BattleScreen.FirstFight.cs:97 | Sergeant Alden | Player Captain | FirstFight Step.Hold | YOU CAN ALSO SEND THEM TO A SPOT. LOOK AT THE GOLD RING WHILE YOU HOLD THE KEY, THEN LET GO. THEY'LL FORM UP THERE. | Pass — clear, direct instruction. | — |
| BattleScreen.FirstFight.cs:99 | Sergeant Alden | Player Captain | FirstFight Step.Command (!command) | THERE'S ANOTHER WAY TO GIVE ORDERS. OPEN THE COMMAND VIEW TO SEE THE WHOLE FIELD FROM ABOVE. | Pass — clear, direct. | — |
| BattleScreen.FirstFight.cs:101 | Sergeant Alden | Player Captain | FirstFight Step.Command (command) | THIS IS THE COMMAND VIEW. CLICK ONE OF YOUR COMPANIES, THEN RIGHT-CLICK THE GOLD RING TO SEND IT THERE. | FLAG — Voice break (D2): dry UI tutorial ('CLICK ONE OF YOUR COMPANIES, THEN RIGHT-CLICK') with zero Alden voice. | FROM UP HERE YOU SEE THE WHOLE LINE. PICK A COMPANY AND SEND IT TO THE RING. |
| BattleScreen.FirstFight.cs:103 | Sergeant Alden | Player Captain | FirstFight Step.Charge | HERE COME THE REST OF THE RED-CAPS. SEND EVERYONE AT THEM. | Pass — crisp, urgent, in-voice. | — |
| BattleScreen.FirstFight.cs:105 | Sergeant Alden | Player Captain | FirstFight Step.Win (far && command) | YOU CAN FIGHT BESIDE YOUR MEN TOO. LEAVE THE COMMAND VIEW AND JOIN THEM. | Pass — clear, direct. | — |
| BattleScreen.FirstFight.cs:106 | Sergeant Alden | Player Captain | FirstFight Step.Win (near / fight view) | KILL ENOUGH OF THEM AND THE REST WILL RUN. KEEP YOUR GUARD UP. | Pass — punchy, tactical, in-voice. | — |
| BattleScreen.FirstFight.cs:107 | Sergeant Alden | Player Captain | FirstFight Step.Done / Won | THEY'RE RUNNING. WELL FOUGHT, CAPTAIN. | Pass — earned, brief, in-voice. | — |
| BattleScreen.FirstFight.cs:128 | Sergeant Alden | Player Captain | FirstFight RaisedAt (Player < 50% HP) | YOU WENT DOWN, BUT I'VE GOT YOU. KEEP YOUR GUARD UP AND TRY AGAIN. | Pass — clear, supportive, fits veteran sergeant. | — |

---
## 3. Other Audited Files (Mechanics & Non-Spoken Strings)
- **`BattleVoice.cs`**: Dispatches `barks.json` topics (`SpeakSquadOrder`, `SpeakDivisionOrder`, `SpeakBrace`, `SpeakRally`, `SpeakVictory`, `BandBarks`, `CheckBattleBarks`, `QueueBrotherReply`). Contains no hardcoded spoken lines, only speaker-name fallbacks (`"Sergeant"` at line 104/188/253, `"Enemy Captain"` at line 322). Key finding: `PickSpeaker` / `BattleBarks.Pick` ignores `Nature` whenever a culture pool exists.
- **`Audio.Voice.cs`**: Acoustic speech synthesis & polyphony playback (`Speak`, `SpeakPcm`, cap 2 voices, `maxWords = 12`). Contains 0 dialogue strings.
- **`BattleNamed.cs`**: Loads `Data/talk.json` (`TalkLines.All`) for `man_felled_captain`, `man_felled_horse`, `man_brother_down`, `man_saved` (replaces `{man}` and `{other}` with `"him"` if empty). Hardcoded non-spoken UI alert at line 33: `$"{NameOf(u)} is hard pressed"`.
- **`BattleOfficers.cs`**: Contains 0 spoken lines. Battle log string at line 94: `$"{d.Name} pulls the {s.Name} back to get their breath..."`.
- **`BattleFirstFight.cs`**: Headless lesson state machine; contains 0 spoken lines.
