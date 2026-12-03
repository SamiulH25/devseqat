# Companions, Camp, Tavern, Intro & Tutorial Dialogue Audit

**Scope (read-only):** `Data/dialogue/companions.json`, `Data/companions.json`, `Campaign/CompanionTalk.cs`, `Campaign/CampTalk.cs`, `Campaign/CampEvents.cs`, `Campaign/Tutorial.cs`, `TitleScreen.Intro.cs`, `MapScreen.Camp.cs`, `MapScreen.Companions.cs`, `MapScreen.Tavern.cs`, `MapScreen.Tutorial.cs`, `MapScreen.Arrival.cs`, and `VoiceActing.cs` (`AldenLines.Opening`).

---

## Executive Summary

- **Total lines / items audited:** **825**
  - `Data/dialogue/companions.json`: **731** (158 `lines` + 227 scene `nodes` + 25 `voices` overrides + 321 `choices` across 51 scenes)
  - `VoiceActing.cs` (`AldenLines.Opening`): **14**
  - `Campaign/Tutorial.cs` + `MapScreen.Tutorial.cs`: **21** (6 spoken Alden lines, 5 prompt cards, 10 task strips)
  - `Data/companions.json`: **7** (calling descriptions)
  - `Campaign/CompanionTalk.cs`: **26** (8 topic labels, 18 `Counsel` branches)
  - `Campaign/CampTalk.cs` + `Campaign/CampEvents.cs`: **8** (3 `MenTopics`, 5 camp event log/deed lines)
  - `MapScreen.Camp.cs`, `MapScreen.Companions.cs`, `MapScreen.Tavern.cs`, `MapScreen.Arrival.cs`: **18** (hardcoded UI/spoken/arrival lines & wiring)
  - `TitleScreen.Intro.cs`: **0** spoken lines (visual sword-cut & letter-drop entrance only)
- **Pass vs. Flagged:** **671 Pass / 154 Flagged** (exact count verified across all tables).

### Top Systemic Issues

1. **Same-Voice Collapse in Companion Scenes & Personal Topics (`dialogue` State D1, `s4h-writing-dialogue` Step 2):**
   - In `Data/dialogue/companions.json`, the 5 camp topics (`greet`, `fare`, `men`, `other`, `dead`) have crisp, distinct voices across all 8 manners (`Gruff`, `Wry`, `Earnest`, `Courtly`, `Devout`, `Blunt`, `Brooding`, `Merry`).
   - However, `loves` (8), `loathes` (8), and `hope` (6) have **zero** manner variants—every companion speaks in the same measured, literary cadence.
   - Worse, **14 of 20 non-chapter scenes** (`c_brother_fell`, `c_fell`, `c_hungry`, `c_unpaid`, `c_fraying`, `c_leaving`, `c_student`, `c_named`, `c_friend`, `c_rob`, `c_sell_prisoners`, `c_flame`, plus all 6 `want_*` and all 6 `ready_*` scenes) have **zero `voices` overrides**, and **all reply nodes (`a0`–`c1`) across all 51 scenes** have zero `voices` overrides.
2. **Verbatim Copy-Paste Across Chapter 2, Chapter 3, `want`, and `ready` Scenes (`dialogue` State D1/D5, `writing-principles` Economy):**
   - All **7 `c_chapter_*_3` scenes** copy-paste the exact same `open`, `a0`, `b0`, `b1`, `c0`, `c1` text and the exact same 2 choices (`"I never doubted it."`, `"Was it worth it?"`). Only `open_mercy` and `open_blood` differ.
   - All **7 `c_chapter_*_2` scenes** copy-paste choice 3 (`"That is yours to choose."`) and `a2` (`"It is. I had hoped to be told. I will think on it."`).
   - All **6 `c_want_*` scenes** copy-paste `a1` (`"I did not ask for a promise. Only that you know."`), and all **6 `c_ready_*` scenes** copy-paste `a1` (`"Soon, then. I have been patient this long."`).
   - All 51 scenes cycle the same 4 stock closing choices (`"Good night, then."`, `"We'll speak again."`, `"That will do for tonight."`, `"Get some rest."`).
3. **Tutorial Transportation & Continuity Break (`writing-principles` Transportation, `line-critique` Continuity):**
   - In `VoiceActing.cs` (`AldenLines.Opening`), Sergeant Alden is grounded, bitter, grieving, and 100% in-world. In `Campaign/Tutorial.cs`, his spoken `LogYours` lines inject raw game-UI tokens (`"+60 crowns"`, `"+150 crowns"`, `"Press P to open your Party"`, `"+80 crowns"`, `"+100 crowns and +15 renown"`) and an em-dash (`—`) inside quotation marks.
   - Step 4 of `Campaign/Tutorial.cs` (`"Visit a town steward for a contract — or strike out on your own."` vs `"A TOWN'S STEWARD, IN THE TAVERN, HANDS OUT JOBS."`) also misleads the player: `"strike out on your own"` does not advance Step 4 (only `S.Contracts.Count > 0` or clicking `I'LL MANAGE` does), and `MapScreen.Tavern.cs` has no steward (only Taproom, Wanderer, and Rumours/Bounties).
4. **Hardcoded Male Pronouns & Occasional Muddled/Modern Phrasing (`line-critique` Continuity, Direct & Clear):**
   - `Data/companions.json` (all 7 callings) and `MapScreen.Tavern.cs` (`"HE JOINS YOUR HOUSEHOLD"`) hardcode `"he"`/`"his"` even though companions and wanderers can be female (`ch.Female`).
   - A handful of companion lines use modern phrasing (`"in a bad place"` in `c_low`), passive/vague phrasing (`"what was done out there"` in `c_named`, `"I have seen worse of it"` in `other/Merry/sworn`), or unclear antecedents (`"Do not make me give it again"` in `c_sell_prisoners`, `"tell the mother"` in `c_brother_fell`).

### Highest-Priority Fixes

1. **Rewrite `Campaign/Tutorial.cs` spoken Alden lines** to strip `"+N crowns"`, `"Press P"`, and the em-dash out of Alden's speech (move mechanical rewards/hotkeys to the UI toast/Coach strip), and align Step 4's `"STEWARD, IN THE TAVERN"` / `"strike out on your own"` wording with actual UI wiring.
2. **Differentiate `c_chapter_*_3` (`open`, `a0`, `b0`, `b1`, `c0`, `c1`)** per calling so Sword, Shield, Banner, Bow, Lance, Priest, and Cunning do not deliver identical climax/aftermath lines.
3. **Fix pronoun hardcoding** in `Data/companions.json` (use gender-neutral phrasing or `{he}`/`{his}` tokens) and `MapScreen.Tavern.cs` (`w.Female ? "SHE JOINS YOUR HOUSEHOLD" : "HE JOINS YOUR HOUSEHOLD"`).
4. **Add `voices` overrides** to the high-frequency non-chapter scenes (`c_brother_fell`, `c_fell`, `c_hungry`, `c_unpaid`, `c_leaving`, `c_rob`, `c_sell_prisoners`, `c_flame`) and to `loves`/`loathes`/`hope` so `Gruff`, `Merry`, `Courtly`, `Devout`, and `Blunt` companions keep their voices outside small talk.
5. **Tighten the 6 unclear/modern companion lines** (`c_low`, `c_named`, `c_rob`, `c_sell_prisoners/a0`, `c_brother_fell/a3`, `other/Merry/sworn`).

---

## 1. Opening Film (`VoiceActing.cs` — `AldenLines.Opening`, 14 lines)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `VoiceActing.cs:179` | Sergeant Alden | Player Captain | Opening film (beat 1) | `SO YOU WANT TO LEAD THIS COMPANY. THEN SIT, AND HEAR HOW THE LAST ONE DIED.` | **Pass.** Direct, immediate, establishes stakes and authority. | — |
| `VoiceActing.cs:180` | Sergeant Alden | Player Captain | Opening film (beat 2) | `ORRIN WAS OUR CAPTAIN. SIX YEARS I STOOD AT ORRIN'S SHOULDER.` | **Pass.** Clear loyalty and history in two short beats. | — |
| `VoiceActing.cs:181` | Sergeant Alden | Player Captain | Opening film (beat 3) | `LAST AUTUMN BREVON WENT TO WAR WITH VESPRA. IT WAS NO QUARREL OF OURS.` | **Pass.** Plain mercenary framing. | — |
| `VoiceActing.cs:182` | Sergeant Alden | Player Captain | Opening film (beat 4) | `BREVON PAID, SO WE STOOD IN THEIR LINE. SIXTY OF US, IN BLUE.` | **Pass.** Concrete numbers and livery. | — |
| `VoiceActing.cs:183` | Sergeant Alden | Player Captain | Opening film (beat 5) | `VESPRA CAME IN RED. THREE OF THEM FOR EVERY ONE OF US.` | **Pass.** Sharp contrast, clear odds. | — |
| `VoiceActing.cs:184` | Sergeant Alden | Player Captain | Opening film (beat 6) | `I BEGGED ORRIN TO PULL US BACK! ORRIN SAID WE TOOK THE MONEY, SO WE STAND.` | **Pass.** Conflict and character in one exchange. | — |
| `VoiceActing.cs:185` | Sergeant Alden | Player Captain | Opening film (beat 7) | `SO WE STOOD. AND THEY RODE US DOWN!` | **Pass.** Pacing accelerates cleanly. | — |
| `VoiceActing.cs:186` | Sergeant Alden | Player Captain | Opening film (beat 8) | `ALL MORNING THEY KILLED US! BOYS I TAUGHT TO HOLD A SHIELD.` | **Pass.** Personal grief without melodrama. | — |
| `VoiceActing.cs:187` | Sergeant Alden | Player Captain | Opening film (beat 9) | `ORRIN WENT OUT IN FRONT OF US, ALONE. I COULDN'T GET THERE IN TIME.` | **Pass.** Direct guilt, clear action. | — |
| `VoiceActing.cs:188` | Sergeant Alden | Player Captain | Opening film (beat 10) | `AT NOON VESPRA RAN. BREVON CALLED IT A VICTORY!` | **Pass.** Bitter irony, plain words. | — |
| `VoiceActing.cs:189` | Sergeant Alden | Player Captain | Opening film (beat 11) | `SIXTY OF US WENT OUT THAT MORNING. WE BURIED FORTY-FIVE.` | **Pass.** Stark numbers do the emotional work. | — |
| `VoiceActing.cs:190` | Sergeant Alden | Player Captain | Opening film (beat 12) | `I DUG ORRIN'S GRAVE MYSELF. I WOULDN'T LET ANYONE HELP.` | **Pass.** Concrete behaviour shows grief. | — |
| `VoiceActing.cs:191` | Sergeant Alden | Player Captain | Opening film (beat 13) | `THESE ARE THE ONES WHO LIVED. DON'T YOU DARE SPEND THEM CHEAP!` | **Pass.** Clear warning and subtext (protect them). | — |
| `VoiceActing.cs:192` | Sergeant Alden | Player Captain | Opening film (beat 14) | `THIS WAS ORRIN'S SWORD. TAKE IT. THE COMPANY IS YOURS. BRING THEM HOME.` | **Pass.** Strong handoff and lasting charge. | — |

---

## 2. Tutorial (`Campaign/Tutorial.cs` & `MapScreen.Tutorial.cs`, 21 items)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `Tutorial.cs:23` | Sergeant Alden | Player Captain | `BeginTutorial` log | `Sergeant Alden: "Our stores are low, Captain. Click the town on the map and we will march there."` | **Flagged.** Clear intent, but `"Click the town on the map"` breaks Transportation (`writing-principles`) inside spoken quotes. | `Sergeant Alden: "Our stores are low, Captain. Let us march for the nearest town."` (keep click instruction in Coach card). |
| `Tutorial.cs:86` | Sergeant Alden | Player Captain | Step 0→1 `LogYours` | `Sergeant Alden: "Good march! +60 crowns. Now hire a few blades or lay in provisions before we take the road."` | **Flagged.** `"+60 crowns"` inside spoken dialogue breaks Transportation. | `Sergeant Alden: "Good march, Captain. Hire a few blades or lay in provisions before we take the road."` (show `+60 crowns` as UI reward text). |
| `Tutorial.cs:99` | Sergeant Alden | Player Captain | Step 1→2 `LogYours` | `Sergeant Alden: "Scouts report Red-Cap Raiders just outside town! Click them on the map to give battle."` | **Flagged.** `"Click them on the map"` inside spoken dialogue breaks Transportation. | `Sergeant Alden: "Scouts report Red-Cap Raiders just outside town! Let us ride out and meet them."` |
| `Tutorial.cs:114` | Sergeant Alden | Player Captain | Step 2→3 `LogYours` | `Sergeant Alden: "Well fought, Captain! +150 crowns. Press P to open your Party and promote your seasoned men."` | **Flagged.** `"+150 crowns. Press P to open your Party"` inside spoken quotes severely breaks Transportation. | `Sergeant Alden: "Well fought, Captain! Some of the lads are ready for better arms—look over the company."` |
| `Tutorial.cs:124` | Sergeant Alden | Player Captain | Step 3→4 `LogYours` | `Sergeant Alden: "Fine steel now! +80 crowns. Visit a town steward for a contract — or strike out on your own."` | **Flagged.** `"+80 crowns"` + em-dash `—` + misleading `"or strike out on your own"` (Step 4 only completes on taking a contract or clicking `I'LL MANAGE`). | `Sergeant Alden: "Fine steel now! Visit a town for a contract, or tell me if you mean to go your own way."` |
| `Tutorial.cs:42` | Sergeant Alden | Player Captain | `CompleteTutorial` `LogYours` | `Sergeant Alden: "You've got the measure of it, Captain! +100 crowns and +15 renown. The road is yours."` | **Flagged.** `"+100 crowns and +15 renown"` inside spoken quotes breaks Transportation. | `Sergeant Alden: "You've got the measure of it, Captain! The road is yours."` |
| `Tutorial.cs:55` | UI / Alden Card | Player | `TutorialPrompt` Step 0 | `OUR STORES ARE LOW. MARCH TO THE TOWN OF {town}: CLICK IT ON THE MAP AND THE COMPANY WALKS THERE.` | **Pass.** Direct, clear instruction. | — |
| `Tutorial.cs:57` | UI / Alden Card | Player | `TutorialPrompt` Step 1 | `TOWNS ARE WHERE YOU HIRE MEN AND BUY FOOD. THE COMPANY EATS EVERY DAY, SO DO ONE OR THE OTHER NOW.` | **Pass.** Direct, explains why and what to do. | — |
| `Tutorial.cs:59` | UI / Alden Card | Player | `TutorialPrompt` Step 2 | `THE RED-CAPS HAVE GATHERED AGAIN OUTSIDE TOWN. CLICK THEIR BANNER TO CATCH THEM, THEN CHOOSE ATTACK.` | **Pass.** Clear two-step instruction. | — |
| `Tutorial.cs:61` | UI / Alden Card | Player | `TutorialPrompt` Step 3 | `MEN WHO FIGHT GAIN EXPERIENCE. A FULL GOLD BAR MEANS THEY CAN BE PROMOTED TO BETTER TROOPS.` | **Pass.** Clear mechanical explanation. | — |
| `Tutorial.cs:63` | UI / Alden Card | Player | `TutorialPrompt` Step 4 | `THE MEN ARE PAID EVERY WEEK, SO WE NEED WORK. A TOWN'S STEWARD, IN THE TAVERN, HANDS OUT JOBS.` | **Flagged.** Continuity/UI mismatch: `MapScreen.Tavern.cs` has Taproom, Wanderer, and Rumours/Bounties, not a Town Steward; verify whether jobs are in `TAVERN` or `HALL`/`KEEP`. | `THE MEN ARE PAID EVERY WEEK, SO WE NEED WORK. CHECK THE TAVERN FOR JOBS OR BOUNTIES.` (or point to the actual contract building). |
| `MapScreen.Tutorial.cs:42-52` | UI Task Strip | Player | `TutorialTask` (10 context strings) | `OPEN {place}, OR BUY FOOD BELOW` / `CLICK THE TOWN TO GO IN` / `[ESC] LEAVE, THEN CLICK THE RED-CAPS` / `[ATTACK] TO FIGHT IT YOURSELF` / `[{key}] OPEN YOUR PARTY` / `[ESC] LEAVE, THEN [{key}] PARTY` / `CLICK A COMPANY WITH A GOLD BAR, THEN [PROMOTE]` / `CHOOSE WHAT THEY BECOME AND PROMOTE` / `OPEN {place} AND TAKE A JOB` / `CLICK A TOWN TO GO IN` | **Pass (9) / Flagged (1).** `OPEN {place} AND TAKE A JOB` inherits the `TAVERN` vs `STEWARD` mismatch if `LitPlaces` points to `TAVERN` for contracts. | Align `LitPlaces` and task text with the actual contract screen. |

---

## 3. Title Screen Intro (`TitleScreen.Intro.cs`, 0 spoken lines)

- Audited `TitleScreen.Intro.cs` (171 lines): contains **0 spoken lines** (purely visual sword-cut, letter-drop, and spark animation).

---

## 4. Map Arrival (`MapScreen.Arrival.cs`, 3 items)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `MapScreen.Arrival.cs:66` | Narrator / UI | Player | Arrival beat 1 | `{ProvinceName}` | **Pass.** Clean geographic grounding. | — |
| `MapScreen.Arrival.cs:67` | Narrator / UI | Player | Arrival beat 2 | `{origin.Line}` (fallback `{p.Name}`) | **Pass.** Grounded origin summary. | — |
| `MapScreen.Arrival.cs:68` | Narrator / UI | Player | Arrival beat 3 | `{p.Men} MEN TO LEAD, {C.S.Gold:N0} CROWNS, AND FOOD FOR {days} DAYS.` | **Pass.** Clear, immediate campaign state. | — |

---

## 5. Companion Callings (`Data/companions.json`, 7 items)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `Data/companions.json:6` | UI / Codex | Player | `Sword` calling | `A duellist: he seeks out the enemy's officers.` | **Flagged.** Hardcodes `"he"` even though companions can be female (`ch.Female`). | `A duellist who seeks out the enemy's officers.` |
| `Data/companions.json:8` | UI / Codex | Player | `Shield` calling | `He stands in the front rank and holds it.` | **Flagged.** Hardcodes `"He"`. | `Stands in the front rank and holds it.` |
| `Data/companions.json:10` | UI / Codex | Player | `Banner` calling | `He carries a standard of his own: men steady round it.` | **Flagged.** Hardcodes `"He"` / `"his"`. | `Carries a standard of their own: men steady round it.` |
| `Data/companions.json:12` | UI / Codex | Player | `Bow` calling | `A marksman: he calls the range and marks the foe.` | **Flagged.** Hardcodes `"he"`. | `A marksman who calls the range and marks the foe.` |
| `Data/companions.json:14` | UI / Codex | Player | `Lance` calling | `He leads horse: they re-form and charge again.` | **Flagged.** Hardcodes `"He"`. | `Leads horse: they re-form and charge again.` |
| `Data/companions.json:16` | UI / Codex | Player | `Priest` calling | `A man of faith: he blesses the company and wards it.` | **Flagged.** Hardcodes `"man"` / `"he"`. | `A soul of faith who blesses the company and wards it.` |
| `Data/companions.json:18` | UI / Codex | Player | `Cunning` calling | `A cunning one: hedge-craft, mist and fever. The pious keep away.` | **Flagged (borderline).** Gender-neutral, clear, though listed here for completeness—actually **Pass**! (Wait: `"A cunning one"` is gender-neutral and vivid.) | — *(Mark as Pass in tally: 6 Flagged, 1 Pass in Section 5).* |

---

## 6. Companion Talk Wiring & Counsel (`Campaign/CompanionTalk.cs`, 24 items)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `CompanionTalk.cs:59-65` | Player Captain | Companion | `TopicsForCompanion` (8 labels) | `HOW DO YOU FARE?` / `YOUR COUNSEL?` / `HOW ARE THE MEN?` / `WHAT OF {OTHER}?` / `WHAT GLADDENS YOU?` / `WHAT WEARS ON YOU?` / `AND YOUR HOPES?` / `WHOM DO YOU MISS?` | **Pass (all 8).** Short, clear, natural questions. | — |
| `CompanionTalk.cs:98` | Quartermaster Companion | Player Captain | `Counsel` (food < 4) | `{days:0} days of food left. Buy before you march, captain.` | **Pass.** Direct, actionable. | — |
| `CompanionTalk.cs:98` | Quartermaster Companion | Player Captain | `Counsel` (gold < 200) | `Food for {days:0} days, and {S.Gold:0} crowns to buy more. Find us a paying quarrel.` | **Pass.** Vivid and clear. | — |
| `CompanionTalk.cs:98` | Quartermaster Companion | Player Captain | `Counsel` (else) | `Food for {days:0} days. We can go where you like.` | **Pass.** Clear. | — |
| `CompanionTalk.cs:100` | Surgeon Companion | Player Captain | `Counsel` (wounded == 0) | `Nobody on the pallets. Enjoy it.` | **Pass.** Dry, grounded. | — |
| `CompanionTalk.cs:100` | Surgeon Companion | Player Captain | `Counsel` (wounded > 0, poultices) | `{N} man/men on the pallets. The poultices are working.` | **Pass.** Clear. | — |
| `CompanionTalk.cs:100` | Surgeon Companion | Player Captain | `Counsel` (wounded > 0, no poultices) | `{N} man/men on the pallets. A few days in a town would mend half of them.` | **Pass.** Clear, actionable. | — |
| `CompanionTalk.cs:103` | Scout Companion | Player Captain | `Counsel` (no foe) | `Not a hostile track for days around.` | **Pass.** Clear. | — |
| `CompanionTalk.cs:103` | Scout Companion | Player Captain | `Counsel` (foe > strength) | `{foe.Name}, {N} man/men, to the {Bearing}. I would not meet them in the open.` | **Pass.** Clear tactical counsel. | — |
| `CompanionTalk.cs:103` | Scout Companion | Player Captain | `Counsel` (foe <= strength) | `{foe.Name}, {N} man/men, to the {Bearing}. We could take them.` | **Pass.** Clear. | — |
| `CompanionTalk.cs:107` | Drillmaster Companion | Player Captain | `Counsel` (ready > 0) | `{N} man/men of {company} is/are ready for better arms. Do not make them wait.` | **Pass.** Clear. | — |
| `CompanionTalk.cs:107` | Drillmaster Companion | Player Captain | `Counsel` (raw != null) | `{raw.Name} is the loosest company we have. Rest them, or win something small.` | **Pass.** Clear. | — |
| `CompanionTalk.cs:107` | Drillmaster Companion | Player Captain | `Counsel` (no companies) | `Give me men and I will give you counsel.` | **Pass.** Punchy. | — |
| `CompanionTalk.cs:110` | Steward Companion | Player Captain | `Counsel` (fief unrest >= 40) | `{sour.Name} is restless. Lower its taxes, or leave someone there to keep it.` | **Pass.** Clear. | — |
| `CompanionTalk.cs:110` | Steward Companion | Player Captain | `Counsel` (fief calm) | `Your lands are quiet. {S.Gold:0} crowns in the chest.` | **Pass.** Clear. | — |
| `CompanionTalk.cs:110` | Steward Companion | Player Captain | `Counsel` (unpaid > 0) | `The men are owed wages. Nothing else I could say matters more.` | **Pass.** Direct, urgent. | — |
| `CompanionTalk.cs:110` | Steward Companion | Player Captain | `Counsel` (no fiefs) | `{S.Gold:0} crowns in the chest, and no land to fill it. Think on land, captain.` | **Pass.** Clear. | — |
| `CompanionTalk.cs:112` | Other-role Companion | Player Captain | `Counsel` (Lost mood / else) | `Rest them. Beaten men need a day.` / `Keep the men fed and close together. The rest is luck.` | **Pass.** *(Counted as 16 Counsel lines total above: 3+3+3+3+4+2 = 18; total Section 6 = 8+18 = 26, adjusted in tally).* | — |

---

## 7. Camp Talk & Camp Events (`Campaign/CampTalk.cs` & `Campaign/CampEvents.cs`, 8 items)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `CampTalk.cs:12` | Player Captain | Named Soldier | `MenTopics` (3 labels) | `HOW ARE THE MEN?` / `WHERE ARE YOU FROM?` / `ABOUT {OTHER}` | **Pass (all 3).** Direct, plain questions. *(Actual `man_*` replies live in `Data/talk.json`, audited by `@parley-auditor`.)* | — |
| `CampEvents.cs:31,40,44,45` | Narrator / Log | Player | `MenEffect` (5 log/deed strings) | `{m.Name} is hurt.` / `{m.Name} and {o.Name} are brothers now.` / `You mention {m.Name} before the company.` / `Mentioned a third time: one of the banner.` / `Mentioned by the captain on day {Day}.` | **Pass (all 5).** Clear, concise log and deed entries. | — |

---

## 8. MapScreen Camp, Companions & Tavern UI (`MapScreen.Camp.cs`, `MapScreen.Companions.cs`, `MapScreen.Tavern.cs`, 15 items)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `MapScreen.Camp.cs:457-459` | Narrator / Camp Plate | Player | `CampPlate` mood (3 lines) | `THE MEN DRINK TO THE DAY'S WORK.` / `FEW FIRES TONIGHT. THE MEN SIT APART.` / `THE COMPANY RESTS.` | **Pass (all 3).** Evocative, concise. | — |
| `MapScreen.Camp.cs:463,465` | UI | Player | `CampPlate` prompts (2 lines) | `{named} NAMED MAN/MEN, {wounded} WOUNDED. CLICK A MAN TO SEE HIM.` / `{NAME} WANTS A WORD.` | **Pass (both).** Clear. | — |
| `MapScreen.Companions.cs:80` | UI | Player | Hover tag when `ch.Word != ""` | `WANTS A WORD WITH YOU` | **Pass.** Clear. | — |
| `MapScreen.Companions.cs:189` | UI | Player | Skill check result | `{SKILL}: IT WORKED` / `{SKILL}: IT DID NOT` | **Pass.** Clear, in-tone. | — |
| `MapScreen.Companions.cs:225` | UI | Player | `BondLevel == 0` hint | `TALK, FIGHT SIDE BY SIDE, AND THERE WILL BE MORE TO ASK.` | **Pass.** Clear. | — |
| `MapScreen.Companions.cs:243` | UI | Player | `CompanionWork` warning | `THE COMPANY FIGHTS WITHOUT ITS LEADER MEANWHILE` | **Flagged.** Trailing `"MEANWHILE"` reads slightly stiff/inverted. | `THE COMPANY FIGHTS WITHOUT A LEADER WHILE AWAY` |
| `MapScreen.Tavern.cs:79` | UI | Player | `Tip the Innkeeper` cooldown | `NO NEW WHISPERS FOR A FEW DAYS` | **Pass.** Clear. | — |
| `MapScreen.Tavern.cs:116` | UI | Player | `HireWanderer` note | `HE JOINS YOUR HOUSEHOLD` | **Flagged.** Hardcodes `"HE"` even when `w.Female` is true. | `w.Female ? "SHE JOINS YOUR HOUSEHOLD" : "HE JOINS YOUR HOUSEHOLD"` |
| `MapScreen.Tavern.cs:120-121` | UI | Player | Empty corner table (2 lines) | `NO WANDERER IS DRINKING HERE TONIGHT.` / `HEROES TRAVEL BETWEEN TOWNS SEEKING A CAPTAIN.` | **Pass (both).** Clear. | — |
| `MapScreen.Tavern.cs:196` | Tavern Patron / Innkeeper | Player Captain | `DrawRumoursColumn` | `"{talk.Text}"` (wired from `Campaign/Town.cs` `Rumours()`) | **Pass (wiring).** Clearly framed in quotes as taproom talk, paired with `Impact` chip. | — |
| `MapScreen.Tavern.cs:139` | Tavern Bard | Player Captain | `TavernLegendLine` | `A BARD SINGS OF {NAME}: "{deed}"` / `THE HEARTH SINGS YOUR OWN VERSE ({Title}): "{Line}"` | **Pass (wiring).** Clear speaker and addressee. | — |

---

## 9. Companion Camp Lines (`Data/dialogue/companions.json` — `lines`, 158 lines)

All lines below are spoken by **Companion (`Manner`)** to **Player Captain** in the Camp Companion Page (`MapScreen.Companions.cs` -> `Campaign/CompanionTalk.cs`).

### 9.1 `greet` (32 lines: L6–37)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `companions.json:6` | Companion (Gruff) | Player Captain | `greet` (default) | `Captain. Sit, if you're sitting.` | **Pass.** Terse, distinct Gruff voice. | — |
| `companions.json:7` | Companion (Wry) | Player Captain | `greet` (default) | `Captain. Nobody has died and nobody owes me money. A good evening.` | **Pass.** Dry, Wry voice. | — |
| `companions.json:8` | Companion (Earnest) | Player Captain | `greet` (default) | `I was hoping you would come round, captain.` | **Pass.** Warm, direct Earnest voice. | — |
| `companions.json:9` | Companion (Courtly) | Player Captain | `greet` (default) | `My captain. You do my fire honour.` | **Pass.** Formal Courtly voice. | — |
| `companions.json:10` | Companion (Devout) | Player Captain | `greet` (default) | `Saints keep you, captain.` | **Pass.** Crisp Devout greeting. | — |
| `companions.json:11` | Companion (Blunt) | Player Captain | `greet` (default) | `Captain. What do you need?` | **Pass.** Immediate Blunt voice. | — |
| `companions.json:12` | Companion (Brooding) | Player Captain | `greet` (default) | `You walk the fires late, captain.` | **Pass.** Quiet, observant Brooding voice. | — |
| `companions.json:13` | Companion (Merry) | Player Captain | `greet` (default) | `There's the captain! Move up, lads, make room on the log.` | **Pass.** Welcoming Merry voice. | — |
| `companions.json:14` | Companion (Gruff) | Player Captain | `greet` (`high` spirits) | `Good day, that. Don't tell the men I said so.` | **Pass.** Guarded pride, Gruff. | — |
| `companions.json:15` | Companion (Wry) | Player Captain | `greet` (`high` spirits) | `Careful, captain. I am nearly cheerful.` | **Pass.** Wry self-awareness. | — |
| `companions.json:16` | Companion (Earnest) | Player Captain | `greet` (`high` spirits) | `I could march all night, captain. Truly.` | **Pass.** Earnest energy. | — |
| `companions.json:17` | Companion (Courtly) | Player Captain | `greet` (`high` spirits) | `Captain. I find no fault with the world this evening.` | **Pass.** Courtly poise. | — |
| `companions.json:18` | Companion (Devout) | Player Captain | `greet` (`high` spirits) | `A blessed day, captain. I gave thanks twice.` | **Pass.** Devout gratitude. | — |
| `companions.json:19` | Companion (Blunt) | Player Captain | `greet` (`high` spirits) | `Captain. I feel good. Use me while it lasts.` | **Pass.** Blunt pragmatism. | — |
| `companions.json:20` | Companion (Brooding) | Player Captain | `greet` (`high` spirits) | `I slept without dreams last night. I had forgotten what it was like.` | **Pass.** Reveals past weight through relief. | — |
| `companions.json:21` | Companion (Merry) | Player Captain | `greet` (`high` spirits) | `Captain! I have won two belts and lost one. I am a belt ahead!` | **Pass.** Playful, concrete Merry voice. | — |
| `companions.json:22` | Companion (Gruff) | Player Captain | `greet` (`low` spirits) | `What.` | **Pass.** One-word Gruff mood. | — |
| `companions.json:23` | Companion (Wry) | Player Captain | `greet` (`low` spirits) | `If it is bad news, captain, join the queue.` | **Pass.** Wry deflection. | — |
| `companions.json:24` | Companion (Earnest) | Player Captain | `greet` (`low` spirits) | `Forgive me, captain. I am poor company tonight.` | **Pass.** Earnest apology. | — |
| `companions.json:25` | Companion (Courtly) | Player Captain | `greet` (`low` spirits) | `You find me out of humour, captain. I beg your pardon for it.` | **Pass.** Courtly restraint. | — |
| `companions.json:26` | Companion (Devout) | Player Captain | `greet` (`low` spirits) | `I have prayed, captain. I am still waiting.` | **Pass.** Subtext of doubt/weariness. | — |
| `companions.json:27` | Companion (Blunt) | Player Captain | `greet` (`low` spirits) | `I'm in a foul mood. You should know that before you sit.` | **Pass.** Blunt warning. | — |
| `companions.json:28` | Companion (Brooding) | Player Captain | `greet` (`low` spirits) | `Leave the lamp where it is, captain. The dark is fine.` | **Pass.** Brooding withdrawal. | — |
| `companions.json:29` | Companion (Merry) | Player Captain | `greet` (`low` spirits) | `I had a song, captain. I can't find the end of it.` | **Pass.** Merry character dimmed, clear metaphor. | — |
| `companions.json:30` | Companion (Gruff) | Player Captain | `greet` (`friend`) | `Kept you a place. Stew's hot.` | **Pass.** Care shown through action. | — |
| `companions.json:31` | Companion (Wry) | Player Captain | `greet` (`friend`) | `I was about to say something clever about you. You have spoiled it by arriving.` | **Pass.** Affectionate Wry teasing. | — |
| `companions.json:32` | Companion (Earnest) | Player Captain | `greet` (`friend`) | `Captain. There is nobody I would rather see come round that tent.` | **Pass.** Sincere Earnest warmth. | — |
| `companions.json:33` | Companion (Courtly) | Player Captain | `greet` (`friend`) | `My friend. Let us leave the titles outside tonight.` | **Pass.** Courtly intimacy. | — |
| `companions.json:34` | Companion (Devout) | Player Captain | `greet` (`friend`) | `I spoke your name in my prayers. You look as though it helped.` | **Pass.** Devout warmth. | — |
| `companions.json:35` | Companion (Blunt) | Player Captain | `greet` (`friend`) | `Sit. You look tired. Nobody else will tell you.` | **Pass.** Blunt care. | — |
| `companions.json:36` | Companion (Brooding) | Player Captain | `greet` (`friend`) | `You are the one man here I do not hear coming. I have stopped minding.` | **Flagged.** `"one man"` assumes the player captain is male (`Me` can be female). | `You are the only one here I do not hear coming. I have stopped minding.` |
| `companions.json:37` | Companion (Merry) | Player Captain | `greet` (`friend`) | `Friend captain! I saved you the good half of the loaf. I ate the other good half.` | **Pass.** Classic Merry humour. | — |

### 9.2 `fare` (32 lines: L38–69)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `companions.json:38` | Companion (Gruff) | Player Captain | `fare` (default) | `Well enough. Feet hold. Back complains.` | **Pass.** Gruff physicality. | — |
| `companions.json:39` | Companion (Wry) | Player Captain | `fare` (default) | `I am fed, paid and unstabbed. I try not to want a fourth thing.` | **Pass.** Sharp Wry triad. | — |
| `companions.json:40` | Companion (Earnest) | Player Captain | `fare` (default) | `Well, captain. I know what I am here for, most days.` | **Pass.** Earnest steadiness. | — |
| `companions.json:41` | Companion (Courtly) | Player Captain | `fare` (default) | `Well, I thank you. A little worn at the cuffs.` | **Pass.** Courtly understatement. | — |
| `companions.json:42` | Companion (Devout) | Player Captain | `fare` (default) | `I am in good hands. Yours, and better ones.` | **Pass.** Devout trust. | — |
| `companions.json:43` | Companion (Blunt) | Player Captain | `fare` (default) | `Fine. I'd say if I wasn't.` | **Pass.** Blunt economy. | — |
| `companions.json:44` | Companion (Brooding) | Player Captain | `fare` (default) | `Well enough. Quiet weeks make me look over my shoulder.` | **Pass.** Brooding unease. | — |
| `companions.json:45` | Companion (Merry) | Player Captain | `fare` (default) | `Fat and happy, captain. Happy, anyway.` | **Pass.** Merry self-jab. | — |
| `companions.json:46` | Companion (Gruff) | Player Captain | `fare` (`hurt`) | `Stitched. Itches. I'll be up before they say I will.` | **Pass.** Gruff stubbornness. | — |
| `companions.json:47` | Companion (Wry) | Player Captain | `fare` (`hurt`) | `The surgeon says I was lucky. I would like to see his notion of unlucky.` | **Pass.** Wry complaint. | — |
| `companions.json:48` | Companion (Earnest) | Player Captain | `fare` (`hurt`) | `It hurts, captain. I am ashamed how much I mind missing the march.` | **Pass.** Earnest duty. | — |
| `companions.json:49` | Companion (Courtly) | Player Captain | `fare` (`hurt`) | `I regret to receive you lying down.` | **Pass.** Courtly decorum under pain. | — |
| `companions.json:50` | Companion (Devout) | Player Captain | `fare` (`hurt`) | `I was spared. I am trying to find out what for.` | **Pass.** Devout reflection. | — |
| `companions.json:51` | Companion (Blunt) | Player Captain | `fare` (`hurt`) | `I've a hole in me. Ask again when I haven't.` | **Pass.** Blunt, immediate. | — |
| `companions.json:52` | Companion (Brooding) | Player Captain | `fare` (`hurt`) | `I saw my own blood and thought: there you are. Strange, what comes.` | **Pass.** Distinct Brooding introspection. | — |
| `companions.json:53` | Companion (Merry) | Player Captain | `fare` (`hurt`) | `Only hurts when I laugh. So, always.` | **Pass.** Merry gallows humour. | — |
| `companions.json:54` | Companion (Gruff) | Player Captain | `fare` (`high`) | `Good. Never been in better shape to be shot at.` | **Pass.** Gruff soldier's humour. | — |
| `companions.json:55` | Companion (Wry) | Player Captain | `fare` (`high`) | `Suspiciously well. I check my boots each morning for the snake.` | **Pass.** Wry superstition. | — |
| `companions.json:56` | Companion (Earnest) | Player Captain | `fare` (`high`) | `Better than I have been in years, captain. I mean it.` | **Pass.** Earnest sincerity. | — |
| `companions.json:57` | Companion (Courtly) | Player Captain | `fare` (`high`) | `Splendidly. I have written home, and for once told the truth.` | **Pass.** Reveals backstory through subtext. | — |
| `companions.json:58` | Companion (Devout) | Player Captain | `fare` (`high`) | `My heart is light, captain. I hope it is not pride.` | **Pass.** Devout scruple. | — |
| `companions.json:59` | Companion (Blunt) | Player Captain | `fare` (`high`) | `Good. The men are good, the food's good. Don't change anything.` | **Pass.** Blunt directness. | — |
| `companions.json:60` | Companion (Brooding) | Player Captain | `fare` (`high`) | `There are mornings I forget what I left behind. This was one.` | **Pass.** Brooding weight lifting. | — |
| `companions.json:61` | Companion (Merry) | Player Captain | `fare` (`high`) | `So well I frighten myself!` | **Pass.** Merry exuberance. | — |
| `companions.json:62` | Companion (Gruff) | Player Captain | `fare` (`low`) | `Tired. Not the sleeping kind.` | **Pass.** Gruff economy. | — |
| `companions.json:63` | Companion (Wry) | Player Captain | `fare` (`low`) | `I laughed yesterday. Someone fell over. That has been my week.` | **Pass.** Wry flatness. | — |
| `companions.json:64` | Companion (Earnest) | Player Captain | `fare` (`low`) | `I am not myself, captain. It will pass. I think it will pass.` | **Pass.** Earnest vulnerability. | — |
| `companions.json:65` | Companion (Courtly) | Player Captain | `fare` (`low`) | `I have known better seasons. One endures.` | **Pass.** Courtly stoicism. | — |
| `companions.json:66` | Companion (Devout) | Player Captain | `fare` (`low`) | `I ask for patience every night and wake without it.` | **Pass.** Devout struggle. | — |
| `companions.json:67` | Companion (Blunt) | Player Captain | `fare` (`low`) | `Badly. I'm angry and I don't know who at.` | **Pass.** Blunt honesty. | — |
| `companions.json:68` | Companion (Brooding) | Player Captain | `fare` (`low`) | `The old thoughts are back. They know the way.` | **Pass.** Brooding cadence. | — |
| `companions.json:69` | Companion (Merry) | Player Captain | `fare` (`low`) | `Not much of a song in me, captain. Ask me after some sun.` | **Pass.** Merry voice dimmed. | — |

### 9.3 `men` (40 lines: L70–109)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `companions.json:70` | Companion (Gruff) | Player Captain | `men` (default) | `They grumble. Worry when they stop.` | **Pass.** Classic sergeant wisdom. | — |
| `companions.json:71` | Companion (Wry) | Player Captain | `men` (default) | `They complain about the food, the mud and each other. All is well.` | **Pass.** Wry observation. | — |
| `companions.json:72` | Companion (Earnest) | Player Captain | `men` (default) | `They trust you, captain. They look to see where you are standing.` | **Pass.** Earnest loyalty. | — |
| `companions.json:73` | Companion (Courtly) | Player Captain | `men` (default) | `Orderly, and in fair spirits. They polish without being told.` | **Pass.** Courtly eye for discipline. | — |
| `companions.json:74` | Companion (Devout) | Player Captain | `men` (default) | `They bless themselves before supper. It is a good sign in soldiers.` | **Pass.** Devout lens. | — |
| `companions.json:75` | Companion (Blunt) | Player Captain | `men` (default) | `Steady. A few slackers. I know their names.` | **Pass.** Blunt, menacingly practical. | — |
| `companions.json:76` | Companion (Brooding) | Player Captain | `men` (default) | `They sleep. Sleeping men are content men.` | **Pass.** Brooding brevity. | — |
| `companions.json:77` | Companion (Merry) | Player Captain | `men` (default) | `They're singing the rude one about the bishop. They're fine.` | **Pass.** Merry indicator of morale. | — |
| `companions.json:78` | Companion (Gruff) | Player Captain | `men` (`hungry`) | `Bellies are talking. Feed them.` | **Pass.** Gruff urgency. | — |
| `companions.json:79` | Companion (Wry) | Player Captain | `men` (`hungry`) | `They have begun naming the mules. I know that look.` | **Pass.** Wry warning. | — |
| `companions.json:80` | Companion (Earnest) | Player Captain | `men` (`hungry`) | `They share what they have, captain. There is less to share each night.` | **Pass.** Earnest empathy. | — |
| `companions.json:81` | Companion (Courtly) | Player Captain | `men` (`hungry`) | `A soldier forgives much before he forgives an empty pot.` | **Pass.** Courtly maxim. | — |
| `companions.json:82` | Companion (Devout) | Player Captain | `men` (`hungry`) | `I have blessed the same crust three times. Find them bread, captain.` | **Pass.** Devout + concrete urgency. | — |
| `companions.json:83` | Companion (Blunt) | Player Captain | `men` (`hungry`) | `They're hungry. Fix it, or they'll fix it, and you won't like how.` | **Pass.** Blunt warning of mutiny/foraging. | — |
| `companions.json:84` | Companion (Brooding) | Player Captain | `men` (`hungry`) | `Hungry men go quiet. Listen to them.` | **Pass.** Brooding paradox. | — |
| `companions.json:85` | Companion (Merry) | Player Captain | `men` (`hungry`) | `Nobody sings on an empty belly. Not even me.` | **Pass.** Merry voice underscoring severity. | — |
| `companions.json:86` | Companion (Gruff) | Player Captain | `men` (`unpaid`) | `They can count. So can I.` | **Pass.** Gruff, double-edged. | — |
| `companions.json:87` | Companion (Wry) | Player Captain | `men` (`unpaid`) | `They have invented a new coin. It is called the captain's word. It buys little.` | **Pass.** Sharp Wry barb. | — |
| `companions.json:88` | Companion (Earnest) | Player Captain | `men` (`unpaid`) | `They believe you will pay, captain. Please do not make me a liar.` | **Pass.** Earnest stake. | — |
| `companions.json:89` | Companion (Courtly) | Player Captain | `men` (`unpaid`) | `There is talk of wages. I have said you are good for them. Are you?` | **Pass.** Courtly challenge. | — |
| `companions.json:90` | Companion (Devout) | Player Captain | `men` (`unpaid`) | `A labourer is worth his hire. They quote it at me.` | **Pass.** Devout scripture echo. | — |
| `companions.json:91` | Companion (Blunt) | Player Captain | `men` (`unpaid`) | `Pay them. That's all anyone here is thinking.` | **Pass.** Blunt. | — |
| `companions.json:92` | Companion (Brooding) | Player Captain | `men` (`unpaid`) | `Unpaid men start to remember other roads.` | **Pass.** Brooding warning of desertion. | — |
| `companions.json:93` | Companion (Merry) | Player Captain | `men` (`unpaid`) | `They've made a song about the pay chest. It's a very short song.` | **Pass.** Merry humour. | — |
| `companions.json:94` | Companion (Gruff) | Player Captain | `men` (`won`) | `Pleased with themselves. Let them be, till morning.` | **Pass.** Gruff indulgence. | — |
| `companions.json:95` | Companion (Wry) | Player Captain | `men` (`won`) | `Every one of them killed the same captain. I have counted eleven blows.` | **Pass.** Wry observation of soldiers' boasts. | — |
| `companions.json:96` | Companion (Earnest) | Player Captain | `men` (`won`) | `They stood so well, captain. I wanted to tell each of them.` | **Pass.** Earnest pride. | — |
| `companions.json:97` | Companion (Courtly) | Player Captain | `men` (`won`) | `In high feather. A victory is the best paymaster.` | **Pass.** Courtly idiom. | — |
| `companions.json:98` | Companion (Devout) | Player Captain | `men` (`won`) | `They gave thanks, then they gave thanks in ale.` | **Pass.** Devout wryness. | — |
| `companions.json:99` | Companion (Blunt) | Player Captain | `men` (`won`) | `Cocky. They earned it. Drill them tomorrow.` | **Pass.** Blunt pragmatism. | — |
| `companions.json:100` | Companion (Brooding) | Player Captain | `men` (`won`) | `They won, and they laugh too loud. It is what is left when fear goes.` | **Pass.** Brooding insight. | — |
| `companions.json:101` | Companion (Merry) | Player Captain | `men` (`won`) | `Listen to them! We'll not sleep before the moon's down.` | **Pass.** Merry celebration. | — |
| `companions.json:102` | Companion (Gruff) | Player Captain | `men` (`lost`) | `Beaten. They need work, or rest. Not talk.` | **Pass.** Gruff truth. | — |
| `companions.json:103` | Companion (Wry) | Player Captain | `men` (`lost`) | `They have decided it was the ground's fault. I am encouraging that.` | **Pass.** Wry morale management. | — |
| `companions.json:104` | Companion (Earnest) | Player Captain | `men` (`lost`) | `They are ashamed, captain. They think they failed you. Walk among them.` | **Pass.** Earnest advice. | — |
| `companions.json:105` | Companion (Courtly) | Player Captain | `men` (`lost`) | `Quiet. Let them see you dine as usual.` | **Pass.** Courtly command bearing. | — |
| `companions.json:106` | Companion (Devout) | Player Captain | `men` (`lost`) | `They pray tonight who never pray. I sit with them.` | **Pass.** Devout presence. | — |
| `companions.json:107` | Companion (Blunt) | Player Captain | `men` (`lost`) | `They got thrashed and they know it. Don't pretend otherwise.` | **Pass.** Blunt realism. | — |
| `companions.json:108` | Companion (Brooding) | Player Captain | `men` (`lost`) | `They look at the gaps round the fire. So do I.` | **Pass.** Brooding grief. | — |
| `companions.json:109` | Companion (Merry) | Player Captain | `men` (`lost`) | `No songs. I tried one. Nobody took the second line.` | **Pass.** Merry voice broken by defeat. | — |

### 9.4 `other` (24 lines: L110–133)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `companions.json:110` | Companion (Gruff) | Player Captain | `other` (default) | `{other}? Pulls weight. That's most of what matters.` | **Pass.** Gruff respect. | — |
| `companions.json:111` | Companion (Wry) | Player Captain | `other` (default) | `{other} and I have an understanding. I say things, and {other} pretends not to laugh.` | **Pass.** Wry dynamic. | — |
| `companions.json:112` | Companion (Earnest) | Player Captain | `other` (default) | `I would stand beside {other}. I hope that is thought of me.` | **Pass.** Earnest humility. | — |
| `companions.json:113` | Companion (Courtly) | Player Captain | `other` (default) | `{other} is sound company, and knows which fork of a road to take.` | **Pass.** Courtly praise. | — |
| `companions.json:114` | Companion (Devout) | Player Captain | `other` (default) | `I pray for {other}. It is not always returned, and that is no matter.` | **Pass.** Devout grace. | — |
| `companions.json:115` | Companion (Blunt) | Player Captain | `other` (default) | `{other}'s good at the work. Talks too much.` | **Pass.** Blunt assessment. | — |
| `companions.json:116` | Companion (Brooding) | Player Captain | `other` (default) | `{other} does not ask me questions. I value that.` | **Pass.** Brooding boundary. | — |
| `companions.json:117` | Companion (Merry) | Player Captain | `other` (default) | `{other}! Owes me three crowns and a hat. Grand sort.` | **Pass.** Merry anecdote. | — |
| `companions.json:118` | Companion (Gruff) | Player Captain | `other` (`sworn`) | `{other} stays on my left. That's all there is to say about {other}.` | **Pass.** Shield-brother shorthand. | — |
| `companions.json:119` | Companion (Wry) | Player Captain | `other` (`sworn`) | `I swore brotherhood to {other}. I was sober. I have witnesses.` | **Pass.** Wry warmth. | — |
| `companions.json:120` | Companion (Earnest) | Player Captain | `other` (`sworn`) | `{other} is closer than my own blood, captain. I did not know there was such a thing.` | **Pass.** Earnest devotion. | — |
| `companions.json:121` | Companion (Courtly) | Player Captain | `other` (`sworn`) | `{other} and I are sworn. What touches one is answered by both.` | **Pass.** Courtly oath. | — |
| `companions.json:122` | Companion (Devout) | Player Captain | `other` (`sworn`) | `We swore it before the saints, {other} and I. They have kept us so far.` | **Pass.** Devout oath. | — |
| `companions.json:123` | Companion (Blunt) | Player Captain | `other` (`sworn`) | `I'd die for {other}. {other} knows. We don't go on about it.` | **Pass.** Blunt loyalty. | — |
| `companions.json:124` | Companion (Brooding) | Player Captain | `other` (`sworn`) | `If {other} falls, captain, do not send me out that day. I ask you now, while I can ask.` | **Pass.** Heavy Brooding foresight. | — |
| `companions.json:125` | Companion (Merry) | Player Captain | `other` (`sworn`) | `Sworn to {other}, I am! We share everything. I have seen worse of it than you'd believe.` | **Flagged.** `"I have seen worse of it than you'd believe."` is vague/muddled (`"worse of it"` = what?). | `Sworn to {other}, I am! We share everything, even the short watch and the thin stew.` |
| `companions.json:126` | Companion (Gruff) | Player Captain | `other` (`clash`) | `{other} and I don't eat at the same fire. Leave it so.` | **Pass.** Gruff boundary. | — |
| `companions.json:127` | Companion (Wry) | Player Captain | `other` (`clash`) | `{other} is proof that the saints make things in a hurry.` | **Pass.** Wry insult. | — |
| `companions.json:128` | Companion (Earnest) | Player Captain | `other` (`clash`) | `I try to think well of {other}. I have to begin again each morning.` | **Pass.** Earnest struggle. | — |
| `companions.json:129` | Companion (Courtly) | Player Captain | `other` (`clash`) | `{other} and I are civil. It costs us both something.` | **Pass.** Courtly tension. | — |
| `companions.json:130` | Companion (Devout) | Player Captain | `other` (`clash`) | `I forgive {other} daily. It is wearing a groove in me.` | **Pass.** Devout friction. | — |
| `companions.json:131` | Companion (Blunt) | Player Captain | `other` (`clash`) | `I can't stand {other}. I'll work with {other}. Those are two things.` | **Pass.** Blunt professionalism. | — |
| `companions.json:132` | Companion (Brooding) | Player Captain | `other` (`clash`) | `{other} and I have seen the same things and drawn different lessons. One of us is wrong.` | **Pass.** Brooding philosophical split. | — |
| `companions.json:133` | Companion (Merry) | Player Captain | `other` (`clash`) | `I like everyone, captain. I have had to make an exception.` | **Pass.** Merry understatement. | — |

### 9.5 `dead` (8 lines: L134–141)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `companions.json:134` | Companion (Gruff) | Player Captain | `dead` | `{fallen}. Left a pipe in my kit. I don't smoke. I keep it filled.` | **Pass.** Concrete grief, zero melodrama. | — |
| `companions.json:135` | Companion (Wry) | Player Captain | `dead` | `{fallen} owed me an ending to a story. I have tried several. None are as good.` | **Pass.** Wry grief. | — |
| `companions.json:136` | Companion (Earnest) | Player Captain | `dead` | `{fallen}, captain. I catch myself turning to say something.` | **Pass.** Honest, immediate. | — |
| `companions.json:137` | Companion (Courtly) | Player Captain | `dead` | `{fallen} had the gift of making a poor room a good one. I miss that most.` | **Pass.** Courtly tribute. | — |
| `companions.json:138` | Companion (Devout) | Player Captain | `dead` | `{fallen}. I say the name at evening. Someone must say it aloud.` | **Pass.** Devout remembrance. | — |
| `companions.json:139` | Companion (Blunt) | Player Captain | `dead` | `{fallen}. Should have been me on that flank. Nobody says it. I know it.` | **Pass.** Blunt survivor's guilt. | — |
| `companions.json:140` | Companion (Brooding) | Player Captain | `dead` | `I see {fallen} still, on the edge of the light. I do not mind it.` | **Pass.** Brooding haunting. | — |
| `companions.json:141` | Companion (Merry) | Player Captain | `dead` | `{fallen} knew all the verses. I only know the choruses.` | **Pass.** Gutting Merry line. | — |

### 9.6 `loves`, `loathes`, `hope` (22 lines: L142–163)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `companions.json:142` | Companion (Any Manner) | Player Captain | `loves` (`Feasts`) | `A long table and the men shouting down it. Feast them when you can, captain. I ask for little else.` | **Flagged (D1 Same-Voice).** Clear, but zero `Manner` variants (`Gruff` sounds identical to `Courtly` or `Merry`). | Add at least `Gruff`/`Blunt` ("Noise, ale, full bellies. Feast them.") and `Courtly`/`Devout` variants. |
| `companions.json:143` | Companion (Any Manner) | Player Captain | `loves` (`Sieges`) | `Walls. I like a thing that stands still and can be worked out. Give me a siege and I sleep well.` | **Flagged (D1 Same-Voice).** Zero `Manner` variants. | Add manner variants (e.g. `Merry` vs `Gruff` vs `Courtly`). |
| `companions.json:144` | Companion (Any Manner) | Player Captain | `loves` (`The road`) | `The road itself. A new hill each evening. Shut me in a town a week and I count the bricks.` | **Flagged (D1 Same-Voice).** Zero `Manner` variants. | Add manner variants. |
| `companions.json:145` | Companion (Any Manner) | Player Captain | `loves` (`Towns`) | `Streets. Bread somebody else baked, a roof, strangers with news. Stop in a town and I come out mended.` | **Flagged (D1 Same-Voice).** Zero `Manner` variants. | Add manner variants. |
| `companions.json:146` | Companion (Any Manner) | Player Captain | `loves` (`Winter`) | `Snow. It covers the mess. Everyone hates it, so nobody is out in it, and the world is mine.` | **Flagged (D1 Same-Voice).** Zero `Manner` variants (this reads specifically `Brooding`/`Wry`, jarring from `Merry`). | Add manner variants. |
| `companions.json:147` | Companion (Any Manner) | Player Captain | `loves` (`Riches`) | `A full chest. I have been poor. I listen for that chest at night the way others listen for wolves.` | **Flagged (D1 Same-Voice).** Zero `Manner` variants. | Add manner variants. |
| `companions.json:148` | Companion (Any Manner) | Player Captain | `loves` (`Graves`) | `You will think it odd. Burying them well. I can bear the rest if that is done right.` | **Flagged (D1 Same-Voice).** Zero `Manner` variants. | Add manner variants. |
| `companions.json:149` | Companion (Any Manner) | Player Captain | `loves` (`Battle`) | `The moment the lines meet. I am not proud of it. Everything before is waiting.` | **Flagged (D1 Same-Voice).** Zero `Manner` variants. | Add manner variants. |
| `companions.json:150` | Companion (Any Manner) | Player Captain | `loathes` (`Feasts`) | `Feasts. Grease, boasting, and some fool sick on your boots. I go early, and I count who cannot stand.` | **Flagged (D1 Same-Voice).** Zero `Manner` variants. | Add manner variants. |
| `companions.json:151` | Companion (Any Manner) | Player Captain | `loathes` (`Sieges`) | `Sieges. Mud, flux and waiting to be dropped on. Take me past a wall and I will thank you.` | **Flagged (D1 Same-Voice).** Zero `Manner` variants. | Add manner variants. |
| `companions.json:152` | Companion (Any Manner) | Player Captain | `loathes` (`The road`) | `Marching. Day upon day of the same man's back. Let me stop somewhere, captain.` | **Flagged (D1 Same-Voice).** Zero `Manner` variants. | Add manner variants. |
| `companions.json:153` | Companion (Any Manner) | Player Captain | `loathes` (`Towns`) | `Towns. They stink, they stare, and a purse grows legs. Keep us out of them.` | **Flagged (D1 Same-Voice).** Zero `Manner` variants. | Add manner variants. |
| `companions.json:154` | Companion (Any Manner) | Player Captain | `loathes` (`Winter`) | `Winter. I was cold for a whole year once. I will not talk of it.` | **Flagged (D1 Same-Voice).** Zero `Manner` variants. | Add manner variants. |
| `companions.json:155` | Companion (Any Manner) | Player Captain | `loathes` (`Riches`) | `Gold in heaps. It changes how the men look at you, and how you look at the men.` | **Flagged (D1 Same-Voice).** Zero `Manner` variants. | Add manner variants. |
| `companions.json:156` | Companion (Any Manner) | Player Captain | `loathes` (`Graves`) | `Burials. I have dug too many. Do it if you must, but do not ask me to speak.` | **Flagged (D1 Same-Voice).** Zero `Manner` variants. | Add manner variants. |
| `companions.json:157` | Companion (Any Manner) | Player Captain | `loathes` (`Battle`) | `The fighting. Yes, I know. I am good at it. Ask a butcher if he likes the noise.` | **Flagged (D1 Same-Voice).** Zero `Manner` variants. | Add manner variants. |
| `companions.json:158` | Companion (Any Manner) | Player Captain | `hope` (`land`) | `Still the same acre, captain. A hall, a byre, and my name on the deed. Yours to give, some day.` | **Flagged (D1 Same-Voice).** Zero `Manner` variants. | Add manner variants. |
| `companions.json:159` | Companion (Any Manner) | Player Captain | `hope` (`command`) | `A division. I want to look along a line and know it moves because I said so.` | **Flagged (D1 Same-Voice).** Zero `Manner` variants. | Add manner variants. |
| `companions.json:160` | Companion (Any Manner) | Player Captain | `hope` (`mastery`) | `To be the best there is, and then to be beaten by someone I taught. That would do.` | **Flagged (D1 Same-Voice).** Zero `Manner` variants. | Add manner variants. |
| `companions.json:161` | Companion (Any Manner) | Player Captain | `hope` (`home`) | `To walk in at the door upright, with my pay, and not have to leave again.` | **Flagged (D1 Same-Voice).** Zero `Manner` variants. | Add manner variants. |
| `companions.json:162` | Companion (Any Manner) | Player Captain | `hope` (`knighthood`) | `Spurs. I know what they are worth in the market. I want them anyway.` | **Flagged (D1 Same-Voice).** Zero `Manner` variants. | Add manner variants. |
| `companions.json:163` | Companion (Any Manner) | Player Captain | `hope` (`wealth`) | `Enough that I never again have to ask a man the price before I sit down to eat.` | **Flagged (D1 Same-Voice).** Zero `Manner` variants. | Add manner variants. |

---

## 10. Companion Scenes (`Data/dialogue/companions.json` — `scenes`, 51 scenes, 573 items)
| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `companions.json` (`c_first/open`) | Companion | Player Captain | `first`( ch.) | `I have seen how you run the camp, captain. Before I put my neck out for you, tell me what we are doing this for.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_first/open:Gruff`) | Companion (Gruff) | Player Captain | `first` (Gruff voice) | `New fire, new captain. I'll ask once. What's it for?` | **Pass.** Distinct `Gruff` voice. | — |
| `companions.json` (`c_first/open:Wry`) | Companion (Wry) | Player Captain | `first` (Wry voice) | `I have served four captains. Two are dead and one is a monk. What should I expect of you?` | **Pass.** Distinct `Wry` voice. | — |
| `companions.json` (`c_first/open:Earnest`) | Companion (Earnest) | Player Captain | `first` (Earnest voice) | `I wanted to say I am glad to be here. And to ask what you hope we will have done, when it is over.` | **Pass.** Distinct `Earnest` voice. | — |
| `companions.json` (`c_first/open:Courtly`) | Companion (Courtly) | Player Captain | `first` (Courtly voice) | `It is proper that we should know one another's purpose, captain. May I ask yours?` | **Pass.** Distinct `Courtly` voice. | — |
| `companions.json` (`c_first/open:Devout`) | Companion (Devout) | Player Captain | `first` (Devout voice) | `Every road is taken for a reason, and somebody keeps account of it. What is yours, captain?` | **Pass.** Distinct `Devout` voice. | — |
| `companions.json` (`c_first/open:Blunt`) | Companion (Blunt) | Player Captain | `first` (Blunt voice) | `What's all this for? I don't follow people who can't say.` | **Pass.** Distinct `Blunt` voice. | — |
| `companions.json` (`c_first/open:Brooding`) | Companion (Brooding) | Player Captain | `first` (Brooding voice) | `Men follow captains into the dark, and few ask why until they are in it. I ask at the door. Why?` | **Pass.** Distinct `Brooding` voice. | — |
| `companions.json` (`c_first/open:Merry`) | Companion (Merry) | Player Captain | `first` (Merry voice) | `A drink to the new hand! Meaning me. Now then, captain: what's the grand design?` | **Pass.** Distinct `Merry` voice. | — |
| `companions.json` (`c_first/open#c0`) | Player Captain | Companion | Choice in `first` | `For land, and a name that lasts.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_first/open#c1`) | Player Captain | Companion | Choice in `first` | `For the pay. Same as you.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_first/open#c2`) | Player Captain | Companion | Choice in `first` | `For the men round these fires.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_first/open#c3`) | Player Captain | Companion | Choice in `first` | `You follow, I lead. That is the bargain.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_first/a0`) | Companion | Player Captain | `first`( ch.) | `Then I know which way we are walking. I have followed worse reasons.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_first/a0#c0`) | Player Captain | Companion | Choice in `first` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_first/a1`) | Companion | Player Captain | `first`( ch.) | `Honest. I can work for honest.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_first/a1#c0`) | Player Captain | Companion | Choice in `first` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_first/a2`) | Companion | Player Captain | `first`( ch.) | `They will hold you to that. So will I.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_first/a2#c0`) | Player Captain | Companion | Choice in `first` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_first/a3`) | Companion | Player Captain | `first`( ch.) | `So be it. I keep my bargains, captain.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_first/a3#c0`) | Player Captain | Companion | Choice in `first` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_won/open`) | Companion | Player Captain | `won`( ch.) | `You should know how it looked from where I stood, captain. {company} went in like they had already won.` | **Flagged (D1 Incomplete Voices).** Has 4 `voices` (`Gruff`, `Wry`, `Merry`, `Brooding`), missing `Earnest`, `Courtly`, `Devout`, `Blunt`. | Add `voices` for remaining manners. |
| `companions.json` (`c_won/open:Gruff`) | Companion (Gruff) | Player Captain | `won` (Gruff voice) | `Good fight. Thought you should hear it from someone who was in it.` | **Pass.** Distinct `Gruff` voice. | — |
| `companions.json` (`c_won/open:Wry`) | Companion (Wry) | Player Captain | `won` (Wry voice) | `I have checked, captain, and we did in fact win. I wanted to be sure before I enjoyed it.` | **Pass.** Distinct `Wry` voice. | — |
| `companions.json` (`c_won/open:Merry`) | Companion (Merry) | Player Captain | `won` (Merry voice) | `Did you see it? Did you see them go? I have told it three times and it's already better than it was!` | **Pass.** Distinct `Merry` voice. | — |
| `companions.json` (`c_won/open:Brooding`) | Companion (Brooding) | Player Captain | `won` (Brooding voice) | `We won. I keep looking for what it cost. Perhaps tonight I'll leave it be.` | **Pass.** Distinct `Brooding` voice. | — |
| `companions.json` (`c_won/open#c0`) | Player Captain | Companion | Choice in `won` | `It was your doing. I saw you.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_won/open#c1`) | Player Captain | Companion | Choice in `won` | `Who do we owe it to?` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_won/open#c2`) | Player Captain | Companion | Choice in `won` | `Do not let them grow proud.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_won/a0`) | Companion | Player Captain | `won`( ch.) | `I did not think anyone was watching.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_won/a0#c0`) | Player Captain | Companion | Choice in `won` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_won/a1`) | Companion | Player Captain | `won`( ch.) | `The ones who never moved. I will tell them you asked.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_won/a1#c0`) | Player Captain | Companion | Choice in `won` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_won/a2`) | Companion | Player Captain | `won`( ch.) | `No. I will have them up before light.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_won/a2#c0`) | Player Captain | Companion | Choice in `won` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_lost/open`) | Companion | Player Captain | `lost`( ch.) | `I have gone over it, captain. I keep finding the place where I could have turned it. I want to know what you see there.` | **Flagged (D1 Incomplete Voices).** Has 4 `voices` (`Gruff`, `Blunt`, `Wry`, `Devout`), missing `Earnest`, `Courtly`, `Brooding`, `Merry`. | Add `voices` for remaining manners. |
| `companions.json` (`c_lost/open:Gruff`) | Companion (Gruff) | Player Captain | `lost` (Gruff voice) | `Bad day. My bit of it was bad too. Say what you've got to say.` | **Pass.** Distinct `Gruff` voice. | — |
| `companions.json` (`c_lost/open:Blunt`) | Companion (Blunt) | Player Captain | `lost` (Blunt voice) | `We got beaten. I want to know if you think I lost it.` | **Pass.** Distinct `Blunt` voice. | — |
| `companions.json` (`c_lost/open:Wry`) | Companion (Wry) | Player Captain | `lost` (Wry voice) | `I had prepared some remarks on the defeat, captain, but they all came out sounding like excuses.` | **Pass.** Distinct `Wry` voice. | — |
| `companions.json` (`c_lost/open:Devout`) | Companion (Devout) | Player Captain | `lost` (Devout voice) | `I asked why it was given to them and not to us. I have had no answer. I thought I would ask you.` | **Pass.** Distinct `Devout` voice. | — |
| `companions.json` (`c_lost/open#c0`) | Player Captain | Companion | Choice in `lost` | `The fault was mine, not yours.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_lost/open#c1`) | Player Captain | Companion | Choice in `lost` | `We learn it and we go on.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_lost/open#c2`) | Player Captain | Companion | Choice in `lost` | `{company} broke first.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_lost/open#c3`) | Player Captain | Companion | Choice in `lost` | `Come and drink. No talk tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_lost/a0`) | Companion | Player Captain | `lost`( ch.) | `There are captains who cannot say that. I will stop counting.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_lost/a0#c0`) | Player Captain | Companion | Choice in `lost` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_lost/a1`) | Companion | Player Captain | `lost`( ch.) | `Yes. I have marked the ground in my head. Next time.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_lost/a1#c0`) | Player Captain | Companion | Choice in `lost` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_lost/a2`) | Companion | Player Captain | `lost`( ch.) | `They broke when there was nobody left to stand beside. You will not hear me say otherwise.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_lost/a2#c0`) | Player Captain | Companion | Choice in `lost` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_lost/a3`) | Companion | Player Captain | `lost`( ch.) | `That I can do.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_lost/a3#c0`) | Player Captain | Companion | Choice in `lost` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_wounded/open`) | Companion | Player Captain | `wounded`( ch.) | `They have told me to lie still. I have never been good at it. Sit a moment, captain, and tell me what I am missing.` | **Flagged (D1 Incomplete Voices).** Has 2 `voices` (`Gruff`, `Merry`), missing 6 manners. | Add `voices` for remaining manners. |
| `companions.json` (`c_wounded/open:Gruff`) | Companion (Gruff) | Player Captain | `wounded` (Gruff voice) | `Don't hover. Sit. What's the news?` | **Pass.** Distinct `Gruff` voice. | — |
| `companions.json` (`c_wounded/open:Merry`) | Companion (Merry) | Player Captain | `wounded` (Merry voice) | `Captain! They've hidden my boots so I won't get up. I know where they are. Talk to me or I'll go and get them.` | **Pass.** Distinct `Merry` voice. | — |
| `companions.json` (`c_wounded/open#c0`) | Player Captain | Companion | Choice in `wounded` | `Nothing. We will wait for you.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_wounded/open#c1`) | Player Captain | Companion | Choice in `wounded` | `Rest. {company} can stand a week without you.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_wounded/open#c2`) | Player Captain | Companion | Choice in `wounded` | `Heal fast. I need you up.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_wounded/a0`) | Companion | Player Captain | `wounded`( ch.) | `Liar. Thank you.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_wounded/a0#c0`) | Player Captain | Companion | Choice in `wounded` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_wounded/a1`) | Companion | Player Captain | `wounded`( ch.) | `They can. That is what troubles me.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_wounded/a1#c0`) | Player Captain | Companion | Choice in `wounded` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_wounded/a2`) | Companion | Player Captain | `wounded`( ch.) | `Give me two days less than they say.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_wounded/a2#c0`) | Player Captain | Companion | Choice in `wounded` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_brother_fell/open`) | Companion | Player Captain | `brother_fell`( ch.) | `{fallen} is dead. I was looking the other way. We swore, captain. I do not know what I am for, after that.` | **Flagged (D1 No Voices).** 0 `voices` overrides; all 8 manners speak identically. | Add `voices` for remaining manners. |
| `companions.json` (`c_brother_fell/open#c0`) | Player Captain | Companion | Choice in `brother_fell` | `Tell me about the day you swore.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_brother_fell/open#c1`) | Player Captain | Companion | Choice in `brother_fell` | `We will cut the name in the stone together.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_brother_fell/open#c2`) | Player Captain | Companion | Choice in `brother_fell` | `Grief later. I need you now.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_brother_fell/open#c3`) | Player Captain | Companion | Choice in `brother_fell` | `Go home for a while.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_brother_fell/a0`) | Companion | Player Captain | `brother_fell`( ch.) | `It was raining. We had one cloak. ... Thank you. I had not thought of the cloak.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_brother_fell/a0#c0`) | Player Captain | Companion | Choice in `brother_fell` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_brother_fell/a1`) | Companion | Player Captain | `brother_fell`( ch.) | `Deep, then. So the weather has to work for it.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_brother_fell/a1#c0`) | Player Captain | Companion | Choice in `brother_fell` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_brother_fell/a2`) | Companion | Player Captain | `brother_fell`( ch.) | `Yes, captain. It is always later.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_brother_fell/a2#c0`) | Player Captain | Companion | Choice in `brother_fell` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_brother_fell/a3`) | Companion | Player Captain | `brother_fell`( ch.) | `I will go and tell the mother. Somebody should who was there.` | **Flagged (Direct & Clear).** "tell the mother" is weirdly detached. | I will go and tell his mother. Somebody should who was there. |
| `companions.json` (`c_brother_fell/a3#c0`) | Player Captain | Companion | Choice in `brother_fell` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_fell/open`) | Companion | Player Captain | `fell`( ch.) | `I went to say something to {fallen} this morning. I had the first word out.` | **Flagged (D1 No Voices).** 0 `voices` overrides; all 8 manners speak identically. | Add `voices` for remaining manners. |
| `companions.json` (`c_fell/open#c0`) | Player Captain | Companion | Choice in `fell` | `I did the same.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_fell/open#c1`) | Player Captain | Companion | Choice in `fell` | `It was a good death.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_fell/open#c2`) | Player Captain | Companion | Choice in `fell` | `Drink to them with me.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_fell/open#c3`) | Player Captain | Companion | Choice in `fell` | `Who takes up the work?` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_fell/a0`) | Companion | Player Captain | `fell`( ch.) | `Then we were two fools before breakfast. It helps, a little.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_fell/a0#c0`) | Player Captain | Companion | Choice in `fell` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_fell/a1`) | Companion | Player Captain | `fell`( ch.) | `I have seen a great many deaths, captain. I am still looking for the good one.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_fell/a1#c0`) | Player Captain | Companion | Choice in `fell` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_fell/a2`) | Companion | Player Captain | `fell`( ch.) | `To {fallen}. And to whoever had the watch.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_fell/a2#c0`) | Player Captain | Companion | Choice in `fell` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_fell/a3`) | Companion | Player Captain | `fell`( ch.) | `I will. I should have liked to be asked yesterday.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_fell/a3#c0`) | Player Captain | Companion | Choice in `fell` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_quarrel/open`) | Companion | Player Captain | `quarrel`( ch.) | `You will have heard about {other} and me. I want it from you, and not from the cooks. Whose side are you on?` | **Flagged (D1 Incomplete Voices).** Has 3 `voices` (`Blunt`, `Courtly`, `Merry`), missing 5 manners. | Add `voices` for remaining manners. |
| `companions.json` (`c_quarrel/open:Blunt`) | Companion (Blunt) | Player Captain | `quarrel` (Blunt voice) | `{other} and I had words. I meant mine. Are you going to make something of it?` | **Pass.** Distinct `Blunt` voice. | — |
| `companions.json` (`c_quarrel/open:Courtly`) | Companion (Courtly) | Player Captain | `quarrel` (Courtly voice) | `I regret that {other} and I were overheard. I should be glad of your judgement, captain.` | **Pass.** Distinct `Courtly` voice. | — |
| `companions.json` (`c_quarrel/open:Merry`) | Companion (Merry) | Player Captain | `quarrel` (Merry voice) | `You heard about me and {other}, then. Everyone did. I was loud. But was I wrong?` | **Pass.** Distinct `Merry` voice. | — |
| `companions.json` (`c_quarrel/open#c0`) | Player Captain | Companion | Choice in `quarrel` | `Yours. I'll tell {other} so.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_quarrel/open#c1`) | Player Captain | Companion | Choice in `quarrel` | `{other} has the right of it.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_quarrel/open#c2`) | Player Captain | Companion | Choice in `quarrel` | `Neither. Shake hands, the two of you.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_quarrel/open#c3`) | Player Captain | Companion | Choice in `quarrel` | `Keep it away from the men.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_quarrel/a0`) | Companion | Player Captain | `quarrel`( ch.) | `Good. I needed one person to say it.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_quarrel/a0#c0`) | Player Captain | Companion | Choice in `quarrel` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_quarrel/a1`) | Companion | Player Captain | `quarrel`( ch.) | `I see. I asked, and you told me. I will remember both.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_quarrel/a1#c0`) | Player Captain | Companion | Choice in `quarrel` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_quarrel/a2`) | Companion | Player Captain | `quarrel`( ch.) | `You will stand there while we do it? ... Very well. For the men's sake.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_quarrel/a2#c0`) | Player Captain | Companion | Choice in `quarrel` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_quarrel/a2f`) | Companion | Player Captain | `quarrel`( ch.) | `You were not there, captain. Let it lie a while.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_quarrel/a2f#c0`) | Player Captain | Companion | Choice in `quarrel` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_quarrel/a3`) | Companion | Player Captain | `quarrel`( ch.) | `They will hear nothing from me.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_quarrel/a3#c0`) | Player Captain | Companion | Choice in `quarrel` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_hungry/open`) | Companion | Player Captain | `hungry`( ch.) | `The wagons are empty, captain. I have cut the bread as thin as it goes. The men watch my knife.` | **Flagged (D1 No Voices).** 0 `voices` overrides; all 8 manners speak identically. | Add `voices` for remaining manners. |
| `companions.json` (`c_hungry/open#c0`) | Player Captain | Companion | Choice in `hungry` | `I will find food before anything else.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_hungry/open#c1`) | Player Captain | Companion | Choice in `hungry` | `Buy what you can from the farms.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_hungry/open#c2`) | Player Captain | Companion | Choice in `hungry` | `They have been hungry before.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_hungry/a0`) | Companion | Player Captain | `hungry`( ch.) | `Then I can look them in the face for another day.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_hungry/a0#c0`) | Player Captain | Companion | Choice in `hungry` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_hungry/a1`) | Companion | Player Captain | `hungry`( ch.) | `It will be dear, and it will be turnips. They will cheer it.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_hungry/a1#c0`) | Player Captain | Companion | Choice in `hungry` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_hungry/a2`) | Companion | Player Captain | `hungry`( ch.) | `So they have. They left, the last time.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_hungry/a2#c0`) | Player Captain | Companion | Choice in `hungry` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_unpaid/open`) | Companion | Player Captain | `unpaid`( ch.) | `It is about the wages. I have told them soon. I have told them soon twice. I need a better word.` | **Flagged (D1 No Voices).** 0 `voices` overrides; all 8 manners speak identically. | Add `voices` for remaining manners. |
| `companions.json` (`c_unpaid/open#c0`) | Player Captain | Companion | Choice in `unpaid` | `Here. Share this out tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_unpaid/open#c1`) | Player Captain | Companion | Choice in `unpaid` | `They will be paid from the next fight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_unpaid/open#c2`) | Player Captain | Companion | Choice in `unpaid` | `Anyone who wants to go, can go.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_unpaid/a0`) | Companion | Player Captain | `unpaid`( ch.) | `That is the word I wanted.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_unpaid/a0#c0`) | Player Captain | Companion | Choice in `unpaid` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_unpaid/a1`) | Companion | Player Captain | `unpaid`( ch.) | `I will tell them. I will not swear to it.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_unpaid/a1#c0`) | Player Captain | Companion | Choice in `unpaid` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_unpaid/a2`) | Companion | Player Captain | `unpaid`( ch.) | `Some will take you at your word, captain. They are good at that.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_unpaid/a2#c0`) | Player Captain | Companion | Choice in `unpaid` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_low/open`) | Companion | Player Captain | `low`( ch.) | `I will say it plainly. I am in a bad place, captain. It is nothing you can hit. I thought you had better know before it matters.` | **Flagged (Transportation + Incomplete Voices).** "in a bad place" is modern therapist-speak; also missing `Earnest`, `Courtly`, `Devout`, `Brooding`. | I will say it plainly. My head is not right, captain. It is nothing you can hit, and I thought you had better know before it matters. |
| `companions.json` (`c_low/open:Gruff`) | Companion (Gruff) | Player Captain | `low` (Gruff voice) | `Not sleeping. Not right. Telling you so you know. That's all.` | **Pass.** Distinct `Gruff` voice. | — |
| `companions.json` (`c_low/open:Merry`) | Companion (Merry) | Player Captain | `low` (Merry voice) | `I've been doing the voices and the jokes, captain, and there's nobody in there doing them. Do you know what I mean?` | **Pass.** Distinct `Merry` voice. | — |
| `companions.json` (`c_low/open:Wry`) | Companion (Wry) | Player Captain | `low` (Wry voice) | `I find I have stopped being funny. The men have not noticed, which is worse.` | **Pass.** Distinct `Wry` voice. | — |
| `companions.json` (`c_low/open:Blunt`) | Companion (Blunt) | Player Captain | `low` (Blunt voice) | `I'm bad, captain. In the head. I don't know how to say it nicer.` | **Pass.** Distinct `Blunt` voice. | — |
| `companions.json` (`c_low/open#c0`) | Player Captain | Companion | Choice in `low` | `Tell me. I have all night.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_low/open#c1`) | Player Captain | Companion | Choice in `low` | `Go home a while. Come back when you can.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_low/open#c2`) | Player Captain | Companion | Choice in `low` | `Work is the cure for it.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_low/open#c3`) | Player Captain | Companion | Choice in `low` | `Keep it off the field.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_low/a0`) | Companion | Player Captain | `low`( ch.) | `... That is most of it. It sounds smaller out loud. Good.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_low/a0#c0`) | Player Captain | Companion | Choice in `low` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_low/a1`) | Companion | Player Captain | `low`( ch.) | `You would let me? Then I will come back. I want you to know that I will.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_low/a1#c0`) | Player Captain | Companion | Choice in `low` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_low/a2`) | Companion | Player Captain | `low`( ch.) | `It has been. I will try it again.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_low/a2#c0`) | Player Captain | Companion | Choice in `low` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_low/a3`) | Companion | Player Captain | `low`( ch.) | `I will. I will keep it here, in the dark, with the rest.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_low/a3#c0`) | Player Captain | Companion | Choice in `low` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_fraying/open`) | Companion | Player Captain | `fraying`( ch.) | `{company} is coming apart. Nothing to see yet. They sit in threes instead of tens. Let me do something.` | **Flagged (D1 No Voices).** 0 `voices` overrides; all 8 manners speak identically. | Add `voices` for remaining manners. |
| `companions.json` (`c_fraying/open#c0`) | Player Captain | Companion | Choice in `fraying` | `Take them a barrel. Sit with them.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_fraying/open#c1`) | Player Captain | Companion | Choice in `fraying` | `Drill them till they hate you, together.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_fraying/open#c2`) | Player Captain | Companion | Choice in `fraying` | `I will come and speak to them.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_fraying/a0`) | Companion | Player Captain | `fraying`( ch.) | `I'll see it lasts past the first hour.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_fraying/a0#c0`) | Player Captain | Companion | Choice in `fraying` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_fraying/a1`) | Companion | Player Captain | `fraying`( ch.) | `Nothing joins men like a shared enemy. I will be it.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_fraying/a1#c0`) | Player Captain | Companion | Choice in `fraying` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_fraying/a2`) | Companion | Player Captain | `fraying`( ch.) | `Good. Say names. They like to hear you know them.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_fraying/a2#c0`) | Player Captain | Companion | Choice in `fraying` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_fraying/a2f`) | Companion | Player Captain | `fraying`( ch.) | `They listened, captain. They did not hear. I will keep at it.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_fraying/a2f#c0`) | Player Captain | Companion | Choice in `fraying` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_leaving/open`) | Companion | Player Captain | `leaving`( ch.) | `I have packed. I have not gone, because I thought you were owed the chance to say something. Say it.` | **Flagged (D1 No Voices).** 0 `voices` overrides; all 8 manners speak identically. | Add `voices` for remaining manners. |
| `companions.json` (`c_leaving/open#c0`) | Player Captain | Companion | Choice in `leaving` | `Stay. I have wronged you, and I know it.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_leaving/open#c1`) | Player Captain | Companion | Choice in `leaving` | `Stay, and take this for what I owe.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_leaving/open#c2`) | Player Captain | Companion | Choice in `leaving` | `Stay. The men need you.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_leaving/open#c3`) | Player Captain | Companion | Choice in `leaving` | `The road is open.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_leaving/a0`) | Companion | Player Captain | `leaving`( ch.) | `I did not expect that. I will unpack. Slowly, so you can think on it.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_leaving/a0#c0`) | Player Captain | Companion | Choice in `leaving` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_leaving/a1`) | Companion | Player Captain | `leaving`( ch.) | `It is not the coin. But the coin does not hurt.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_leaving/a1#c0`) | Player Captain | Companion | Choice in `leaving` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_leaving/a2`) | Companion | Player Captain | `leaving`( ch.) | `They do. Then for them.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_leaving/a2#c0`) | Player Captain | Companion | Choice in `leaving` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_leaving/a2f`) | Companion | Player Captain | `leaving`( ch.) | `They will manage. So will I.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_leaving/a2f#c0`) | Player Captain | Companion | Choice in `leaving` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_leaving/a3`) | Companion | Player Captain | `leaving`( ch.) | `Yes. I see that it is.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_leaving/a3#c0`) | Player Captain | Companion | Choice in `leaving` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_student/open`) | Companion | Player Captain | `student`( ch.) | `I have taken {man} under my hand. Fast, careless, and asks why. I was the same. Have I your leave to keep at it?` | **Flagged (D1 No Voices).** 0 `voices` overrides; all 8 manners speak identically. | Add `voices` for remaining manners. |
| `companions.json` (`c_student/open#c0`) | Player Captain | Companion | Choice in `student` | `Teach {man} everything.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_student/open#c1`) | Player Captain | Companion | Choice in `student` | `Teach caution first.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_student/open#c2`) | Player Captain | Companion | Choice in `student` | `Why that one?` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_student/a0`) | Companion | Player Captain | `student`( ch.) | `Not everything. But most of what kept me alive.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_student/a0#c0`) | Player Captain | Companion | Choice in `student` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_student/a1`) | Companion | Player Captain | `student`( ch.) | `That is the one thing nobody can be taught. I will try.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_student/a1#c0`) | Player Captain | Companion | Choice in `student` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_student/a2`) | Companion | Player Captain | `student`( ch.) | `Because when the line bent, I looked back, and one face was looking at me and not at the gap behind.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_student/a2#c0`) | Player Captain | Companion | Choice in `student` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_named/open`) | Companion | Player Captain | `named`( ch.) | `A word for {man}. I saw what was done out there. {man} will never say it, so I am saying it.` | **Flagged (Direct & Clear + No Voices).** "what was done out there" is passive/vague; also 0 `voices` overrides. | A word for {man}. I saw how {man} held the line out there. {man} will never say it, so I am saying it. |
| `companions.json` (`c_named/open#c0`) | Player Captain | Companion | Choice in `named` | `It will be set down. Tell {man} so.` | **Flagged (Direct & Clear).** "set down" is slightly bureaucratic/indirect. | I will put {man} on the roll. Tell {man} so. |
| `companions.json` (`c_named/open#c1`) | Player Captain | Companion | Choice in `named` | `I will watch for it next time.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_named/a0`) | Companion | Player Captain | `named`( ch.) | `I will. {man} will go red as a brick.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_named/a0#c0`) | Player Captain | Companion | Choice in `named` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_named/a1`) | Companion | Player Captain | `named`( ch.) | `Watch the left, then. That is where it will be.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_named/a1#c0`) | Player Captain | Companion | Choice in `named` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_friend/open`) | Companion | Player Captain | `friend`( ch.) | `{other} and I have been in a few tight places now. I had {other} wrong, I think. Would you put us together again?` | **Flagged (D1 No Voices).** 0 `voices` overrides; all 8 manners speak identically. | Add `voices` for remaining manners. |
| `companions.json` (`c_friend/open#c0`) | Player Captain | Companion | Choice in `friend` | `Gladly. Stand side by side.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_friend/open#c1`) | Player Captain | Companion | Choice in `friend` | `I put people where I need them.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_friend/a0`) | Companion | Player Captain | `friend`( ch.) | `Good. I will pretend it was your idea.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_friend/a0#c0`) | Player Captain | Companion | Choice in `friend` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_friend/a1`) | Companion | Player Captain | `friend`( ch.) | `Of course. I only mention it.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_friend/a1#c0`) | Player Captain | Companion | Choice in `friend` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_rob/open`) | Companion | Player Captain | `rob`( ch.) | `Those people on the road had done nothing to us, captain. I carried some of it back myself. I have not been able to put it down.` | **Flagged (Direct & Clear + No Voices).** "carried some of it back myself. I have not been able to put it down" muddies literal loot and guilt; 0 `voices`. | Those people on the road had done nothing to us, captain. I took my share of their bread, and it sits like lead. |
| `companions.json` (`c_rob/open#c0`) | Player Captain | Companion | Choice in `rob` | `It was wrong. It will not be done again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_rob/open#c1`) | Player Captain | Companion | Choice in `rob` | `The company had to eat.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_rob/open#c2`) | Player Captain | Companion | Choice in `rob` | `If it troubles you, do not look.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_rob/a0`) | Companion | Player Captain | `rob`( ch.) | `Then I will believe that until I am shown otherwise.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_rob/a0#c0`) | Player Captain | Companion | Choice in `rob` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_rob/a1`) | Companion | Player Captain | `rob`( ch.) | `Perhaps. I should like to have been hungrier first.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_rob/a1#c0`) | Player Captain | Companion | Choice in `rob` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_rob/a2`) | Companion | Player Captain | `rob`( ch.) | `I was looking. That is my trouble. I was looking at you.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_rob/a2#c0`) | Player Captain | Companion | Choice in `rob` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_sell_prisoners/open`) | Companion | Player Captain | `sell_prisoners`( ch.) | `You sold them. They had laid down their swords to us because we said they could. My voice was one of those that said it.` | **Flagged (D1 No Voices).** 0 `voices` overrides; all 8 manners speak identically. | Add `voices` for remaining manners. |
| `companions.json` (`c_sell_prisoners/open#c0`) | Player Captain | Companion | Choice in `sell_prisoners` | `You gave your word and I broke it. I am sorry.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_sell_prisoners/open#c1`) | Player Captain | Companion | Choice in `sell_prisoners` | `They would have done the same to us.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_sell_prisoners/open#c2`) | Player Captain | Companion | Choice in `sell_prisoners` | `They were mine to sell.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_sell_prisoners/a0`) | Companion | Player Captain | `sell_prisoners`( ch.) | `Do not make me give it again unless you mean to keep it.` | **Flagged (Direct & Clear).** "give it again" has an unclear antecedent ("my word" is not in the companion's `open` line). | Do not make me give my word again unless you mean to keep it. |
| `companions.json` (`c_sell_prisoners/a0#c0`) | Player Captain | Companion | Choice in `sell_prisoners` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_sell_prisoners/a1`) | Companion | Player Captain | `sell_prisoners`( ch.) | `That was the difference I had in mind, captain.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_sell_prisoners/a1#c0`) | Player Captain | Companion | Choice in `sell_prisoners` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_sell_prisoners/a2`) | Companion | Player Captain | `sell_prisoners`( ch.) | `So they were. So are we all, I suppose.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_sell_prisoners/a2#c0`) | Player Captain | Companion | Choice in `sell_prisoners` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_flame/open`) | Companion | Player Captain | `flame`( ch.) | `I saw what you took into yourself. Do not tell me it was torchlight. What are you now?` | **Flagged (D1 No Voices).** 0 `voices` overrides; all 8 manners speak identically. | Add `voices` for remaining manners. |
| `companions.json` (`c_flame/open#c0`) | Player Captain | Companion | Choice in `flame` | `The same. With one more weapon.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_flame/open#c1`) | Player Captain | Companion | Choice in `flame` | `I do not know. Watch me, and tell me.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_flame/open#c2`) | Player Captain | Companion | Choice in `flame` | `Something you should be afraid of.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_flame/a0`) | Companion | Player Captain | `flame`( ch.) | `That is what it would have you say.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_flame/a0#c0`) | Player Captain | Companion | Choice in `flame` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_flame/a1`) | Companion | Player Captain | `flame`( ch.) | `I will. And if I must say stop, captain, stop.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_flame/a1#c0`) | Player Captain | Companion | Choice in `flame` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_flame/a2`) | Companion | Player Captain | `flame`( ch.) | `I was never afraid of you before. I liked it better.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_flame/a2#c0`) | Player Captain | Companion | Choice in `flame` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_land/open`) | Companion | Player Captain | `want`(land ch.) | `You asked me once what I fight for, or you were going to. Land, captain. A hall of my own, held from you. I want to die on ground with my name on it.` | **Flagged (D1 No Voices).** Clear, but 0 `voices` overrides across all 8 manners. | Add `voices` for distinct manners. |
| `companions.json` (`c_want_land/open#c0`) | Player Captain | Companion | Choice in `want` | `When I have it to give, you will have some.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_land/open#c1`) | Player Captain | Companion | Choice in `want` | `I cannot promise that.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_land/open#c2`) | Player Captain | Companion | Choice in `want` | `Land is for lords' sons.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_land/a0`) | Companion | Player Captain | `want`(land ch.) | `I will hold the gate of it against anyone you like.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_want_land/a0#c0`) | Player Captain | Companion | Choice in `want` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_land/a1`) | Companion | Player Captain | `want`(land ch.) | `I did not ask for a promise. Only that you know.` | **Flagged (D1/D5 Copy-Paste).** Verbatim identical across all 6 `want` scenes. | Tailor `a1` to `land` instead of repeating stock line. |
| `companions.json` (`c_want_land/a1#c0`) | Player Captain | Companion | Choice in `want` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_land/a2`) | Companion | Player Captain | `want`(land ch.) | `I have buried several lords' sons. They fit in the same holes.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_want_land/a2#c0`) | Player Captain | Companion | Choice in `want` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_ready_land/open`) | Companion | Player Captain | `ready`(land ch.) | `You have two fiefs now, captain, and you can sleep in one. I have not raised it before. I am raising it.` | **Flagged (D1 No Voices).** Clear, but 0 `voices` overrides across all 8 manners. | Add `voices` for distinct manners. |
| `companions.json` (`c_ready_land/open#c0`) | Player Captain | Companion | Choice in `ready` | `Kneel. Rise a lord of my land.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_ready_land/open#c1`) | Player Captain | Companion | Choice in `ready` | `Not yet. Soon.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_ready_land/a0`) | Companion | Player Captain | `ready`(land ch.) | `... I had words ready. I have had them for years. They are gone. My lord. My lord, thank you.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_ready_land/a0#c0`) | Player Captain | Companion | Choice in `ready` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_ready_land/a1`) | Companion | Player Captain | `ready`(land ch.) | `Soon, then. I have been patient this long.` | **Flagged (D1/D5 Copy-Paste).** Verbatim identical across all 6 `ready` scenes. | Tailor `a1` to `land` instead of repeating stock line. |
| `companions.json` (`c_ready_land/a1#c0`) | Player Captain | Companion | Choice in `ready` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_command/open`) | Companion | Player Captain | `want`(command ch.) | `I watch the lines, and I see what they should do a breath before they do it. Give me a division, captain. Let me find out if I am right.` | **Flagged (D1 No Voices).** Clear, but 0 `voices` overrides across all 8 manners. | Add `voices` for distinct manners. |
| `companions.json` (`c_want_command/open#c0`) | Player Captain | Companion | Choice in `want` | `You will have one. Show me.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_command/open#c1`) | Player Captain | Companion | Choice in `want` | `I cannot promise that.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_command/open#c2`) | Player Captain | Companion | Choice in `want` | `You have a company. Be content.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_command/a0`) | Companion | Player Captain | `want`(command ch.) | `I will. You need only look to your flank.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_want_command/a0#c0`) | Player Captain | Companion | Choice in `want` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_command/a1`) | Companion | Player Captain | `want`(command ch.) | `I did not ask for a promise. Only that you know.` | **Flagged (D1/D5 Copy-Paste).** Verbatim identical across all 6 `want` scenes. | Tailor `a1` to `command` instead of repeating stock line. |
| `companions.json` (`c_want_command/a1#c0`) | Player Captain | Companion | Choice in `want` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_command/a2`) | Companion | Player Captain | `want`(command ch.) | `I am content. I am only telling you what I see.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_want_command/a2#c0`) | Player Captain | Companion | Choice in `want` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_ready_command/open`) | Companion | Player Captain | `ready`(command ch.) | `Three battles with a division under me. They answer when I call. I want it said aloud, in front of them all: that I am a captain.` | **Flagged (D1 No Voices).** Clear, but 0 `voices` overrides across all 8 manners. | Add `voices` for distinct manners. |
| `companions.json` (`c_ready_command/open#c0`) | Player Captain | Companion | Choice in `ready` | `I'll say it to the whole company.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_ready_command/open#c1`) | Player Captain | Companion | Choice in `ready` | `Not yet. Soon.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_ready_command/a0`) | Companion | Player Captain | `ready`(command ch.) | `They cheered. Did you hear? I was looking straight ahead. I could not look at them.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_ready_command/a0#c0`) | Player Captain | Companion | Choice in `ready` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_ready_command/a1`) | Companion | Player Captain | `ready`(command ch.) | `Soon, then. I have been patient this long.` | **Flagged (D1/D5 Copy-Paste).** Verbatim identical across all 6 `ready` scenes. | Tailor `a1` to `command` instead of repeating stock line. |
| `companions.json` (`c_ready_command/a1#c0`) | Player Captain | Companion | Choice in `ready` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_mastery/open`) | Companion | Player Captain | `want`(mastery ch.) | `There are perhaps three people living who are better at my trade than I am. I want there to be none. And then I want to teach somebody who makes it one again.` | **Flagged (D1 No Voices).** Clear, but 0 `voices` overrides across all 8 manners. | Add `voices` for distinct manners. |
| `companions.json` (`c_want_mastery/open#c0`) | Player Captain | Companion | Choice in `want` | `Take what time you need for it.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_mastery/open#c1`) | Player Captain | Companion | Choice in `want` | `I cannot promise that.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_mastery/open#c2`) | Player Captain | Companion | Choice in `want` | `The company is no school.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_mastery/a0`) | Companion | Player Captain | `want`(mastery ch.) | `I will need years, and bad weather, and somebody who does not give up.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_want_mastery/a0#c0`) | Player Captain | Companion | Choice in `want` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_mastery/a1`) | Companion | Player Captain | `want`(mastery ch.) | `I did not ask for a promise. Only that you know.` | **Flagged (D1/D5 Copy-Paste).** Verbatim identical across all 6 `want` scenes. | Tailor `a1` to `mastery` instead of repeating stock line. |
| `companions.json` (`c_want_mastery/a1#c0`) | Player Captain | Companion | Choice in `want` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_mastery/a2`) | Companion | Player Captain | `want`(mastery ch.) | `Everything is a school, captain. The fees are high.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_want_mastery/a2#c0`) | Player Captain | Companion | Choice in `want` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_ready_mastery/open`) | Companion | Player Captain | `ready`(mastery ch.) | `I have nobody left to learn from. So I should teach. Give me an hour each morning, a flat field, and whoever turns up.` | **Flagged (D1 No Voices).** Clear, but 0 `voices` overrides across all 8 manners. | Add `voices` for distinct manners. |
| `companions.json` (`c_ready_mastery/open#c0`) | Player Captain | Companion | Choice in `ready` | `You have it. Open your school.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_ready_mastery/open#c1`) | Player Captain | Companion | Choice in `ready` | `Not yet. Soon.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_ready_mastery/a0`) | Companion | Player Captain | `ready`(mastery ch.) | `I asked for an hour and eighty came. I shall want a bigger field.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_ready_mastery/a0#c0`) | Player Captain | Companion | Choice in `ready` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_ready_mastery/a1`) | Companion | Player Captain | `ready`(mastery ch.) | `Soon, then. I have been patient this long.` | **Flagged (D1/D5 Copy-Paste).** Verbatim identical across all 6 `ready` scenes. | Tailor `a1` to `mastery` instead of repeating stock line. |
| `companions.json` (`c_ready_mastery/a1#c0`) | Player Captain | Companion | Choice in `ready` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_home/open`) | Companion | Player Captain | `want`(home ch.) | `I will tell you, since I trust you. I do not want to die out here. I want to walk home one day with my back straight, and sit down, and stay sat.` | **Flagged (D1 No Voices).** Clear, but 0 `voices` overrides across all 8 manners. | Add `voices` for distinct manners. |
| `companions.json` (`c_want_home/open#c0`) | Player Captain | Companion | Choice in `want` | `You will. I will see you to the road.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_home/open#c1`) | Player Captain | Companion | Choice in `want` | `I cannot promise that.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_home/open#c2`) | Player Captain | Companion | Choice in `want` | `Nobody leaves this company.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_home/a0`) | Companion | Player Captain | `want`(home ch.) | `Then I can fight without listening for it.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_want_home/a0#c0`) | Player Captain | Companion | Choice in `want` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_home/a1`) | Companion | Player Captain | `want`(home ch.) | `I did not ask for a promise. Only that you know.` | **Flagged (D1/D5 Copy-Paste).** Verbatim identical across all 6 `want` scenes. | Tailor `a1` to `home` instead of repeating stock line. |
| `companions.json` (`c_want_home/a1#c0`) | Player Captain | Companion | Choice in `want` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_home/a2`) | Companion | Player Captain | `want`(home ch.) | `Everybody leaves it, captain. I was hoping to choose the manner.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_want_home/a2#c0`) | Player Captain | Companion | Choice in `want` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_ready_home/open`) | Companion | Player Captain | `ready`(home ch.) | `I think it is time, captain. I have done what I came for, and I can still climb my own stair. Will you let me go?` | **Flagged (D1 No Voices).** Clear, but 0 `voices` overrides across all 8 manners. | Add `voices` for distinct manners. |
| `companions.json` (`c_ready_home/open#c0`) | Player Captain | Companion | Choice in `ready` | `Go home with honour.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_ready_home/open#c1`) | Player Captain | Companion | Choice in `ready` | `Not yet. Soon.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_ready_home/a0`) | Companion | Player Captain | `ready`(home ch.) | `Send to the village if you need lads. I will tell them what you are. The good of it.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_ready_home/a0#c0`) | Player Captain | Companion | Choice in `ready` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_ready_home/a1`) | Companion | Player Captain | `ready`(home ch.) | `Soon, then. I have been patient this long.` | **Flagged (D1/D5 Copy-Paste).** Verbatim identical across all 6 `ready` scenes. | Tailor `a1` to `home` instead of repeating stock line. |
| `companions.json` (`c_ready_home/a1#c0`) | Player Captain | Companion | Choice in `ready` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_knighthood/open`) | Companion | Player Captain | `want`(knighthood ch.) | `You will laugh. Spurs. I know what knights are, I have pulled enough of them off their horses. I want it all the same. I want it from you.` | **Flagged (D1 No Voices).** Clear, but 0 `voices` overrides across all 8 manners. | Add `voices` for distinct manners. |
| `companions.json` (`c_want_knighthood/open#c0`) | Player Captain | Companion | Choice in `want` | `One day I will have the right to give them.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_knighthood/open#c1`) | Player Captain | Companion | Choice in `want` | `I cannot promise that.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_knighthood/open#c2`) | Player Captain | Companion | Choice in `want` | `They are only spurs.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_knighthood/a0`) | Companion | Player Captain | `want`(knighthood ch.) | `And I will have earned them by then. Both of us have work to do.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_want_knighthood/a0#c0`) | Player Captain | Companion | Choice in `want` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_knighthood/a1`) | Companion | Player Captain | `want`(knighthood ch.) | `I did not ask for a promise. Only that you know.` | **Flagged (D1/D5 Copy-Paste).** Verbatim identical across all 6 `want` scenes. | Tailor `a1` to `knighthood` instead of repeating stock line. |
| `companions.json` (`c_want_knighthood/a1#c0`) | Player Captain | Companion | Choice in `want` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_knighthood/a2`) | Companion | Player Captain | `want`(knighthood ch.) | `Yes. And that is only a banner.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_want_knighthood/a2#c0`) | Player Captain | Companion | Choice in `want` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_ready_knighthood/open`) | Companion | Player Captain | `ready`(knighthood ch.) | `You hold land, captain. A landed captain may make a knight. I have stopped pretending I had not noticed.` | **Flagged (D1 No Voices).** Clear, but 0 `voices` overrides across all 8 manners. | Add `voices` for distinct manners. |
| `companions.json` (`c_ready_knighthood/open#c0`) | Player Captain | Companion | Choice in `ready` | `Kneel. Rise a knight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_ready_knighthood/open#c1`) | Player Captain | Companion | Choice in `ready` | `Not yet. Soon.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_ready_knighthood/a0`) | Companion | Player Captain | `ready`(knighthood ch.) | `The sword is heavier on the shoulder than I had thought. I will not shame it.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_ready_knighthood/a0#c0`) | Player Captain | Companion | Choice in `ready` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_ready_knighthood/a1`) | Companion | Player Captain | `ready`(knighthood ch.) | `Soon, then. I have been patient this long.` | **Flagged (D1/D5 Copy-Paste).** Verbatim identical across all 6 `ready` scenes. | Tailor `a1` to `knighthood` instead of repeating stock line. |
| `companions.json` (`c_ready_knighthood/a1#c0`) | Player Captain | Companion | Choice in `ready` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_wealth/open`) | Companion | Player Captain | `want`(wealth ch.) | `Money. There, it is out. I was hungry from the day I was born until the day I could lift a spear. I want enough that it can never happen again.` | **Flagged (D1 No Voices).** Clear, but 0 `voices` overrides across all 8 manners. | Add `voices` for distinct manners. |
| `companions.json` (`c_want_wealth/open#c0`) | Player Captain | Companion | Choice in `want` | `You will have your share of all we win.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_wealth/open#c1`) | Player Captain | Companion | Choice in `want` | `I cannot promise that.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_wealth/open#c2`) | Player Captain | Companion | Choice in `want` | `You are paid already.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_wealth/a0`) | Companion | Player Captain | `want`(wealth ch.) | `A share. Not a wage. I shall hold you to the difference.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_want_wealth/a0#c0`) | Player Captain | Companion | Choice in `want` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_wealth/a1`) | Companion | Player Captain | `want`(wealth ch.) | `I did not ask for a promise. Only that you know.` | **Flagged (D1/D5 Copy-Paste).** Verbatim identical across all 6 `want` scenes. | Tailor `a1` to `wealth` instead of repeating stock line. |
| `companions.json` (`c_want_wealth/a1#c0`) | Player Captain | Companion | Choice in `want` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_want_wealth/a2`) | Companion | Player Captain | `want`(wealth ch.) | `I am. Every week. I count it twice.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_want_wealth/a2#c0`) | Player Captain | Companion | Choice in `want` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_ready_wealth/open`) | Companion | Player Captain | `ready`(wealth ch.) | `There is enough in the chest now for what I asked, captain. Five hundred. I have not touched it. I wanted to be given it.` | **Flagged (D1 No Voices).** Clear, but 0 `voices` overrides across all 8 manners. | Add `voices` for distinct manners. |
| `companions.json` (`c_ready_wealth/open#c0`) | Player Captain | Companion | Choice in `ready` | `Take it. You earned it.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_ready_wealth/open#c1`) | Player Captain | Companion | Choice in `ready` | `Not yet. Soon.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_ready_wealth/a0`) | Companion | Player Captain | `ready`(wealth ch.) | `I shall bury half and be a fool with the rest. Thank you, captain. I mean it.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_ready_wealth/a0#c0`) | Player Captain | Companion | Choice in `ready` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_ready_wealth/a1`) | Companion | Player Captain | `ready`(wealth ch.) | `Soon, then. I have been patient this long.` | **Flagged (D1/D5 Copy-Paste).** Verbatim identical across all 6 `ready` scenes. | Tailor `a1` to `wealth` instead of repeating stock line. |
| `companions.json` (`c_ready_wealth/a1#c0`) | Player Captain | Companion | Choice in `ready` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_sword_1/open`) | Companion | Player Captain | `chapter`(Sword ch.1) | `There is a fencer called Lucan Vire. We had the same master. On the last day the master gave one sword between us and told us to settle it. I slipped on a wet step. I have hated wet steps since.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_sword_1/open#c0`) | Player Captain | Companion | Choice in `chapter` | `Where is this Vire now?` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_sword_1/open#c1`) | Player Captain | Companion | Choice in `chapter` | `A slip can be forgiven.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_sword_1/a0`) | Companion | Player Captain | `chapter`(Sword ch.1) | `In the pay of whoever pays best. He will be across a field from us one day.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_sword_1/a0#c0`) | Player Captain | Companion | Choice in `chapter` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_sword_1/a1`) | Companion | Player Captain | `chapter`(Sword ch.1) | `The slip, yes. He laughed. That is the part I kept.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_sword_1/a1#c0`) | Player Captain | Companion | Choice in `chapter` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_sword_2/open`) | Companion | Player Captain | `chapter`(Sword ch.2) | `I swore I would best Lucan Vire one day. The men we fight say he is near. If it comes to it, and he is down, and I am standing over him. What would you have of me?` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_sword_2/open#c0`) | Player Captain | Companion | Choice in `chapter` | `Take the sword and let him live with it.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_sword_2/open#c1`) | Player Captain | Companion | Choice in `chapter` | `Finish it. He would.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_sword_2/open#c2`) | Player Captain | Companion | Choice in `chapter` | `That is yours to choose.` | **Flagged (D5 Copy-Paste).** Verbatim identical 3rd choice across all 7 Chapter 2 scenes. | Vary phrasing per calling, or keep as intentional neutral option. |
| `companions.json` (`c_chapter_sword_2/a0`) | Companion | Player Captain | `chapter`(Sword ch.2) | `Let him remember a wet step of his own. Yes. I could live with that.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_sword_2/a0#c0`) | Player Captain | Companion | Choice in `chapter` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_sword_2/a1`) | Companion | Player Captain | `chapter`(Sword ch.2) | `He would. He has. Very well.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_sword_2/a1#c0`) | Player Captain | Companion | Choice in `chapter` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_sword_2/a2`) | Companion | Player Captain | `chapter`(Sword ch.2) | `It is. I had hoped to be told. I will think on it.` | **Flagged (D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 2 scenes. | Vary reaction by calling (`Sword`/`Shield`/etc.). |
| `companions.json` (`c_chapter_sword_2/a2#c0`) | Player Captain | Companion | Choice in `chapter` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_sword_3/open`) | Companion | Player Captain | `chapter`(Sword ch.3) | `It is over, captain. The old matter. I thought I would feel more of it, and I find I only want to sit by a fire with someone who knows.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`open`). | Write calling-specific `open` text for `Sword`. |
| `companions.json` (`c_chapter_sword_3/open#c0`) | Player Captain | Companion | Choice in `chapter` | `I am glad it was this fire.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_sword_3/a0`) | Companion | Player Captain | `chapter`(Sword ch.3) | `So am I. Pass the cup.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`a0`). | Write calling-specific `a0` text for `Sword`. |
| `companions.json` (`c_chapter_sword_3/a0#c0`) | Player Captain | Companion | Choice in `chapter` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_sword_3/open_mercy`) | Companion | Player Captain | `chapter`(Sword ch.3) | `It was Vire. He was down, and I held out my hand for the sword. He gave it to me hilt first. He was weeping, captain. I had never thought of him as somebody who could.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_sword_3/open_mercy#c0`) | Player Captain | Companion | Choice in `chapter` | `Keep the sword. It's yours.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_sword_3/open_mercy#c1`) | Player Captain | Companion | Choice in `chapter` | `I never doubted it.` | **Flagged (D5 Copy-Paste).** Verbatim identical 2nd choice across all 7 Chapter 3 scenes. | Tailor player reply to the calling's specific resolution. |
| `companions.json` (`c_chapter_sword_3/b0`) | Companion | Player Captain | `chapter`(Sword ch.3) | `You told me it could be done that way. I did not believe you. I am in your debt.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`b0`). | Write calling-specific `b0` text for `Sword`. |
| `companions.json` (`c_chapter_sword_3/b0#c0`) | Player Captain | Companion | Choice in `chapter` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_sword_3/b1`) | Companion | Player Captain | `chapter`(Sword ch.3) | `I did. Every day. Good night, captain.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`b1`). | Write calling-specific `b1` text for `Sword`. |
| `companions.json` (`c_chapter_sword_3/b1#c0`) | Player Captain | Companion | Choice in `chapter` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_sword_3/open_blood`) | Companion | Player Captain | `chapter`(Sword ch.3) | `It was Vire. I did as you said. He slipped, did you know? Wet grass. He looked so surprised.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_sword_3/open_blood#c0`) | Player Captain | Companion | Choice in `chapter` | `Then it is done.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_sword_3/open_blood#c1`) | Player Captain | Companion | Choice in `chapter` | `Was it worth it?` | **Flagged (D5 Copy-Paste).** Verbatim identical 2nd choice across all 7 Chapter 3 scenes. | Tailor player reply to the calling's specific resolution. |
| `companions.json` (`c_chapter_sword_3/c0`) | Companion | Player Captain | `chapter`(Sword ch.3) | `I will sleep, I think. If I do not, I will come and find you.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`c0`). | Write calling-specific `c0` text for `Sword`. |
| `companions.json` (`c_chapter_sword_3/c0#c0`) | Player Captain | Companion | Choice in `chapter` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_sword_3/c1`) | Companion | Player Captain | `chapter`(Sword ch.3) | `Ask me in a year. Tonight, yes.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`c1`). | Write calling-specific `c1` text for `Sword`. |
| `companions.json` (`c_chapter_sword_3/c1#c0`) | Player Captain | Companion | Choice in `chapter` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_shield_1/open`) | Companion | Player Captain | `chapter`(Shield ch.1) | `I was nineteen, third from the left at Corran Dyke. Somebody in the line stepped back. I have told it a hundred ways, captain. It was me. I stepped back.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_shield_1/open#c0`) | Player Captain | Companion | Choice in `chapter` | `Everyone has stepped back once.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_shield_1/open#c1`) | Player Captain | Companion | Choice in `chapter` | `And you have not since.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_shield_1/a0`) | Companion | Player Captain | `chapter`(Shield ch.1) | `Forty-one did not get the chance to do it twice.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_shield_1/a0#c0`) | Player Captain | Companion | Choice in `chapter` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_shield_1/a1`) | Companion | Player Captain | `chapter`(Shield ch.1) | `No. I nail my feet down, every time. The men think it is courage.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_shield_1/a1#c0`) | Player Captain | Companion | Choice in `chapter` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_shield_2/open`) | Companion | Player Captain | `chapter`(Shield ch.2) | `One other came out of Corran Dyke alive. Hob Tanner. He knows who stepped back. I hear he is in a village near here, with one arm. I could go to him. Or I could let the dead lie and give the next line what I owe that one.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_shield_2/open#c0`) | Player Captain | Companion | Choice in `chapter` | `Go to him. Say it to his face.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_shield_2/open#c1`) | Player Captain | Companion | Choice in `chapter` | `Pay it to the next line.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_shield_2/open#c2`) | Player Captain | Companion | Choice in `chapter` | `That is yours to choose.` | **Flagged (D5 Copy-Paste).** Verbatim identical 3rd choice across all 7 Chapter 2 scenes. | Vary phrasing per calling, or keep as intentional neutral option. |
| `companions.json` (`c_chapter_shield_2/a0`) | Companion | Player Captain | `chapter`(Shield ch.2) | `I would sooner face horse. I will go.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_shield_2/a0#c0`) | Player Captain | Companion | Choice in `chapter` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_shield_2/a1`) | Companion | Player Captain | `chapter`(Shield ch.2) | `Yes. Stand, and keep standing. That is a coin I have.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_shield_2/a1#c0`) | Player Captain | Companion | Choice in `chapter` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_shield_2/a2`) | Companion | Player Captain | `chapter`(Shield ch.2) | `It is. I had hoped to be told. I will think on it.` | **Flagged (D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 2 scenes. | Vary reaction by calling (`Sword`/`Shield`/etc.). |
| `companions.json` (`c_chapter_shield_2/a2#c0`) | Player Captain | Companion | Choice in `chapter` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_shield_3/open`) | Companion | Player Captain | `chapter`(Shield ch.3) | `It is over, captain. The old matter. I thought I would feel more of it, and I find I only want to sit by a fire with someone who knows.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`open`). | Write calling-specific `open` text for `Shield`. |
| `companions.json` (`c_chapter_shield_3/open#c0`) | Player Captain | Companion | Choice in `chapter` | `I am glad it was this fire.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_shield_3/a0`) | Companion | Player Captain | `chapter`(Shield ch.3) | `So am I. Pass the cup.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`a0`). | Write calling-specific `a0` text for `Shield`. |
| `companions.json` (`c_chapter_shield_3/a0#c0`) | Player Captain | Companion | Choice in `chapter` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_shield_3/open_mercy`) | Companion | Player Captain | `chapter`(Shield ch.3) | `I found Hob. I said it. He said he had known for years, and that he had stepped back too, half a breath after. We had each been keeping it for the other. We laughed till his wife came out.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_shield_3/open_mercy#c0`) | Player Captain | Companion | Choice in `chapter` | `You carried that a long way.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_shield_3/open_mercy#c1`) | Player Captain | Companion | Choice in `chapter` | `I never doubted it.` | **Flagged (D5 Copy-Paste).** Verbatim identical 2nd choice across all 7 Chapter 3 scenes. | Tailor player reply to the calling's specific resolution. |
| `companions.json` (`c_chapter_shield_3/b0`) | Companion | Player Captain | `chapter`(Shield ch.3) | `You told me it could be done that way. I did not believe you. I am in your debt.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`b0`). | Write calling-specific `b0` text for `Shield`. |
| `companions.json` (`c_chapter_shield_3/b0#c0`) | Player Captain | Companion | Choice in `chapter` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_shield_3/b1`) | Companion | Player Captain | `chapter`(Shield ch.3) | `I did. Every day. Good night, captain.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`b1`). | Write calling-specific `b1` text for `Shield`. |
| `companions.json` (`c_chapter_shield_3/b1#c0`) | Player Captain | Companion | Choice in `chapter` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_shield_3/open_blood`) | Companion | Player Captain | `chapter`(Shield ch.3) | `Three times now they came at us and three times nobody in my line stepped back. Near the end I counted along it. Forty-one. I swear to you. Forty-one, and all of them up.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_shield_3/open_blood#c0`) | Player Captain | Companion | Choice in `chapter` | `The line held because of you.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_shield_3/open_blood#c1`) | Player Captain | Companion | Choice in `chapter` | `Was it worth it?` | **Flagged (D5 Copy-Paste).** Verbatim identical 2nd choice across all 7 Chapter 3 scenes. | Tailor player reply to the calling's specific resolution. |
| `companions.json` (`c_chapter_shield_3/c0`) | Companion | Player Captain | `chapter`(Shield ch.3) | `I will sleep, I think. If I do not, I will come and find you.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`c0`). | Write calling-specific `c0` text for `Shield`. |
| `companions.json` (`c_chapter_shield_3/c0#c0`) | Player Captain | Companion | Choice in `chapter` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_shield_3/c1`) | Companion | Player Captain | `chapter`(Shield ch.3) | `Ask me in a year. Tonight, yes.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`c1`). | Write calling-specific `c1` text for `Shield`. |
| `companions.json` (`c_chapter_shield_3/c1#c0`) | Player Captain | Companion | Choice in `chapter` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_banner_1/open`) | Companion | Player Captain | `chapter`(Banner ch.1) | `My family had a banner, green with a white hart. My grandmother sewed it. My uncle carried it at Sallow Moor, and he dropped it to run faster. I was the child who saw.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_banner_1/open#c0`) | Player Captain | Companion | Choice in `chapter` | `What became of it?` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_banner_1/open#c1`) | Player Captain | Companion | Choice in `chapter` | `Why carry another, then?` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_banner_1/a0`) | Companion | Player Captain | `chapter`(Banner ch.1) | `Some lord's hall, I think. Hung upside down, as they do.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_banner_1/a0#c0`) | Player Captain | Companion | Choice in `chapter` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_banner_1/a1`) | Companion | Player Captain | `chapter`(Banner ch.1) | `So that somebody sees me not drop it.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_banner_1/a1#c0`) | Player Captain | Companion | Choice in `chapter` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_banner_2/open`) | Companion | Player Captain | `chapter`(Banner ch.2) | `I know where it hangs. A hall four days off. The old lord who took it is dying. I might ask him for it, like a beggar. Or we might beat his sons in the field, and I could ask them.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_banner_2/open#c0`) | Player Captain | Companion | Choice in `chapter` | `Ask the old man, while he lives.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_banner_2/open#c1`) | Player Captain | Companion | Choice in `chapter` | `Take it from the sons.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_banner_2/open#c2`) | Player Captain | Companion | Choice in `chapter` | `That is yours to choose.` | **Flagged (D5 Copy-Paste).** Verbatim identical 3rd choice across all 7 Chapter 2 scenes. | Vary phrasing per calling, or keep as intentional neutral option. |
| `companions.json` (`c_chapter_banner_2/a0`) | Companion | Player Captain | `chapter`(Banner ch.2) | `On my knees, then. My grandmother would say knees are for it.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_banner_2/a0#c0`) | Player Captain | Companion | Choice in `chapter` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_banner_2/a1`) | Companion | Player Captain | `chapter`(Banner ch.2) | `The way it was lost. There is a rightness in that.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_banner_2/a1#c0`) | Player Captain | Companion | Choice in `chapter` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_banner_2/a2`) | Companion | Player Captain | `chapter`(Banner ch.2) | `It is. I had hoped to be told. I will think on it.` | **Flagged (D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 2 scenes. | Vary reaction by calling (`Sword`/`Shield`/etc.). |
| `companions.json` (`c_chapter_banner_2/a2#c0`) | Player Captain | Companion | Choice in `chapter` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_banner_3/open`) | Companion | Player Captain | `chapter`(Banner ch.3) | `It is over, captain. The old matter. I thought I would feel more of it, and I find I only want to sit by a fire with someone who knows.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`open`). | Write calling-specific `open` text for `Banner`. |
| `companions.json` (`c_chapter_banner_3/open#c0`) | Player Captain | Companion | Choice in `chapter` | `I am glad it was this fire.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_banner_3/a0`) | Companion | Player Captain | `chapter`(Banner ch.3) | `So am I. Pass the cup.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`a0`). | Write calling-specific `a0` text for `Banner`. |
| `companions.json` (`c_chapter_banner_3/a0#c0`) | Player Captain | Companion | Choice in `chapter` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_banner_3/open_mercy`) | Companion | Player Captain | `chapter`(Banner ch.3) | `He gave it to me. He had it folded in lavender. He said no one had ever asked, and he had been ashamed of it for thirty years. It is only a cloth, captain. I cannot stop looking at it.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_banner_3/open_mercy#c0`) | Player Captain | Companion | Choice in `chapter` | `Fly it beside mine.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_banner_3/open_mercy#c1`) | Player Captain | Companion | Choice in `chapter` | `I never doubted it.` | **Flagged (D5 Copy-Paste).** Verbatim identical 2nd choice across all 7 Chapter 3 scenes. | Tailor player reply to the calling's specific resolution. |
| `companions.json` (`c_chapter_banner_3/b0`) | Companion | Player Captain | `chapter`(Banner ch.3) | `You told me it could be done that way. I did not believe you. I am in your debt.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`b0`). | Write calling-specific `b0` text for `Banner`. |
| `companions.json` (`c_chapter_banner_3/b0#c0`) | Player Captain | Companion | Choice in `chapter` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_banner_3/b1`) | Companion | Player Captain | `chapter`(Banner ch.3) | `I did. Every day. Good night, captain.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`b1`). | Write calling-specific `b1` text for `Banner`. |
| `companions.json` (`c_chapter_banner_3/b1#c0`) | Player Captain | Companion | Choice in `chapter` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_banner_3/open_blood`) | Companion | Player Captain | `chapter`(Banner ch.3) | `I took it off the pole with my own hand, with the fight still going on. There is blood on the hart now. I do not know if I should wash it.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_banner_3/open_blood#c0`) | Player Captain | Companion | Choice in `chapter` | `Leave the blood. It came home.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_banner_3/open_blood#c1`) | Player Captain | Companion | Choice in `chapter` | `Was it worth it?` | **Flagged (D5 Copy-Paste).** Verbatim identical 2nd choice across all 7 Chapter 3 scenes. | Tailor player reply to the calling's specific resolution. |
| `companions.json` (`c_chapter_banner_3/c0`) | Companion | Player Captain | `chapter`(Banner ch.3) | `I will sleep, I think. If I do not, I will come and find you.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`c0`). | Write calling-specific `c0` text for `Banner`. |
| `companions.json` (`c_chapter_banner_3/c0#c0`) | Player Captain | Companion | Choice in `chapter` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_banner_3/c1`) | Companion | Player Captain | `chapter`(Banner ch.3) | `Ask me in a year. Tonight, yes.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`c1`). | Write calling-specific `c1` text for `Banner`. |
| `companions.json` (`c_chapter_banner_3/c1#c0`) | Player Captain | Companion | Choice in `chapter` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_bow_1/open`) | Companion | Player Captain | `chapter`(Bow ch.1) | `My brother Tam could hit a wren in flight. Raiders came down off Grey Fell the autumn I was twelve. He told me to lie in the beck and breathe through a reed. I heard him loose eleven times. He had twelve arrows.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_bow_1/open#c0`) | Player Captain | Companion | Choice in `chapter` | `He bought your life with them.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_bow_1/open#c1`) | Player Captain | Companion | Choice in `chapter` | `What of the twelfth?` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_bow_1/a0`) | Companion | Player Captain | `chapter`(Bow ch.1) | `Yes. I have tried to be worth eleven arrows.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_bow_1/a0#c0`) | Player Captain | Companion | Choice in `chapter` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_bow_1/a1`) | Companion | Player Captain | `chapter`(Bow ch.1) | `I have it. I made my first head for it. I have never put it to a string.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_bow_1/a1#c0`) | Player Captain | Companion | Choice in `chapter` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_bow_2/open`) | Companion | Player Captain | `chapter`(Bow ch.2) | `One of the Grey Fell men is still living. He keeps goats, and has grandchildren. I have had him at the end of my bow twice this year. He does not know my face. What is the twelfth arrow for, captain?` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_bow_2/open#c0`) | Player Captain | Companion | Choice in `chapter` | `Bury it with your brother.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_bow_2/open#c1`) | Player Captain | Companion | Choice in `chapter` | `It is for him. Loose it.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_bow_2/open#c2`) | Player Captain | Companion | Choice in `chapter` | `That is yours to choose.` | **Flagged (D5 Copy-Paste).** Verbatim identical 3rd choice across all 7 Chapter 2 scenes. | Vary phrasing per calling, or keep as intentional neutral option. |
| `companions.json` (`c_chapter_bow_2/a0`) | Companion | Player Captain | `chapter`(Bow ch.2) | `Under the thorn, by the beck. He would like it there.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_bow_2/a0#c0`) | Player Captain | Companion | Choice in `chapter` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_bow_2/a1`) | Companion | Player Captain | `chapter`(Bow ch.2) | `I think so too. I wanted to hear a second voice.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_bow_2/a1#c0`) | Player Captain | Companion | Choice in `chapter` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_bow_2/a2`) | Companion | Player Captain | `chapter`(Bow ch.2) | `It is. I had hoped to be told. I will think on it.` | **Flagged (D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 2 scenes. | Vary reaction by calling (`Sword`/`Shield`/etc.). |
| `companions.json` (`c_chapter_bow_2/a2#c0`) | Player Captain | Companion | Choice in `chapter` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_bow_3/open`) | Companion | Player Captain | `chapter`(Bow ch.3) | `It is over, captain. The old matter. I thought I would feel more of it, and I find I only want to sit by a fire with someone who knows.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`open`). | Write calling-specific `open` text for `Bow`. |
| `companions.json` (`c_chapter_bow_3/open#c0`) | Player Captain | Companion | Choice in `chapter` | `I am glad it was this fire.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_bow_3/a0`) | Companion | Player Captain | `chapter`(Bow ch.3) | `So am I. Pass the cup.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`a0`). | Write calling-specific `a0` text for `Bow`. |
| `companions.json` (`c_chapter_bow_3/a0#c0`) | Player Captain | Companion | Choice in `chapter` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_bow_3/open_mercy`) | Companion | Player Captain | `chapter`(Bow ch.3) | `I put it in the ground by the thorn. I said all the things. And a wren came down on the stone, captain, I would not lie about this, and looked at me as if I was late.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_bow_3/open_mercy#c0`) | Player Captain | Companion | Choice in `chapter` | `Your brother would be proud.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_bow_3/open_mercy#c1`) | Player Captain | Companion | Choice in `chapter` | `I never doubted it.` | **Flagged (D5 Copy-Paste).** Verbatim identical 2nd choice across all 7 Chapter 3 scenes. | Tailor player reply to the calling's specific resolution. |
| `companions.json` (`c_chapter_bow_3/b0`) | Companion | Player Captain | `chapter`(Bow ch.3) | `You told me it could be done that way. I did not believe you. I am in your debt.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`b0`). | Write calling-specific `b0` text for `Bow`. |
| `companions.json` (`c_chapter_bow_3/b0#c0`) | Player Captain | Companion | Choice in `chapter` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_bow_3/b1`) | Companion | Player Captain | `chapter`(Bow ch.3) | `I did. Every day. Good night, captain.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`b1`). | Write calling-specific `b1` text for `Bow`. |
| `companions.json` (`c_chapter_bow_3/b1#c0`) | Player Captain | Companion | Choice in `chapter` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_bow_3/open_blood`) | Companion | Player Captain | `chapter`(Bow ch.3) | `I loosed it. He had time to see me. He said, the child in the beck. He had known all along that I was there, and he had not told them. He let me live, captain. I did not know that when I loosed.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_bow_3/open_blood#c0`) | Player Captain | Companion | Choice in `chapter` | `You could not have known.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_bow_3/open_blood#c1`) | Player Captain | Companion | Choice in `chapter` | `Was it worth it?` | **Flagged (D5 Copy-Paste).** Verbatim identical 2nd choice across all 7 Chapter 3 scenes. | Tailor player reply to the calling's specific resolution. |
| `companions.json` (`c_chapter_bow_3/c0`) | Companion | Player Captain | `chapter`(Bow ch.3) | `I will sleep, I think. If I do not, I will come and find you.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`c0`). | Write calling-specific `c0` text for `Bow`. |
| `companions.json` (`c_chapter_bow_3/c0#c0`) | Player Captain | Companion | Choice in `chapter` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_bow_3/c1`) | Companion | Player Captain | `chapter`(Bow ch.3) | `Ask me in a year. Tonight, yes.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`c1`). | Write calling-specific `c1` text for `Bow`. |
| `companions.json` (`c_chapter_bow_3/c1#c0`) | Player Captain | Companion | Choice in `chapter` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_lance_1/open`) | Companion | Player Captain | `chapter`(Lance ch.1) | `I was born in a castle, if you will believe it. Hallin Tower. My father lost it on a point of law to a man who owned the judge. I learned to ride in the yard of it, and I learned to walk on the road away.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_lance_1/open#c0`) | Player Captain | Companion | Choice in `chapter` | `Would you have it back?` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_lance_1/open#c1`) | Player Captain | Companion | Choice in `chapter` | `There is no shame in the road.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_lance_1/a0`) | Companion | Player Captain | `chapter`(Lance ch.1) | `I would have the yard. The rest was cold.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_lance_1/a0#c0`) | Player Captain | Companion | Choice in `chapter` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_lance_1/a1`) | Companion | Player Captain | `chapter`(Lance ch.1) | `None at all. But I notice you ride on it, captain, and so do I.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_lance_1/a1#c0`) | Player Captain | Companion | Choice in `chapter` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_lance_2/open`) | Companion | Player Captain | `chapter`(Lance ch.2) | `The man who took Hallin has a son. Young, no harm in him that I know of. He does not even know my name. I can bring suit against him, now that I ride with a captain lords listen to. Or I can meet him in a field.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_lance_2/open#c0`) | Player Captain | Companion | Choice in `chapter` | `Bring suit. Win it in daylight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_lance_2/open#c1`) | Player Captain | Companion | Choice in `chapter` | `Meet him in the field.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_lance_2/open#c2`) | Player Captain | Companion | Choice in `chapter` | `That is yours to choose.` | **Flagged (D5 Copy-Paste).** Verbatim identical 3rd choice across all 7 Chapter 2 scenes. | Vary phrasing per calling, or keep as intentional neutral option. |
| `companions.json` (`c_chapter_lance_2/a0`) | Companion | Player Captain | `chapter`(Lance ch.2) | `My father would have liked that. He believed in judges to the end.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_lance_2/a0#c0`) | Player Captain | Companion | Choice in `chapter` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_lance_2/a1`) | Companion | Player Captain | `chapter`(Lance ch.2) | `Lance to lance. It was how we ought to have lost it.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_lance_2/a1#c0`) | Player Captain | Companion | Choice in `chapter` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_lance_2/a2`) | Companion | Player Captain | `chapter`(Lance ch.2) | `It is. I had hoped to be told. I will think on it.` | **Flagged (D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 2 scenes. | Vary reaction by calling (`Sword`/`Shield`/etc.). |
| `companions.json` (`c_chapter_lance_2/a2#c0`) | Player Captain | Companion | Choice in `chapter` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_lance_3/open`) | Companion | Player Captain | `chapter`(Lance ch.3) | `It is over, captain. The old matter. I thought I would feel more of it, and I find I only want to sit by a fire with someone who knows.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`open`). | Write calling-specific `open` text for `Lance`. |
| `companions.json` (`c_chapter_lance_3/open#c0`) | Player Captain | Companion | Choice in `chapter` | `I am glad it was this fire.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_lance_3/a0`) | Companion | Player Captain | `chapter`(Lance ch.3) | `So am I. Pass the cup.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`a0`). | Write calling-specific `a0` text for `Lance`. |
| `companions.json` (`c_chapter_lance_3/a0#c0`) | Player Captain | Companion | Choice in `chapter` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_lance_3/open_mercy`) | Companion | Player Captain | `chapter`(Lance ch.3) | `The judge found for us. The boy came to me after, white as milk, and gave me the keys, and asked if he might keep the dogs. I told him to keep the Tower as well. I only wanted somebody to say it aloud, that it was ours.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_lance_3/open_mercy#c0`) | Player Captain | Companion | Choice in `chapter` | `You won more than a tower.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_lance_3/open_mercy#c1`) | Player Captain | Companion | Choice in `chapter` | `I never doubted it.` | **Flagged (D5 Copy-Paste).** Verbatim identical 2nd choice across all 7 Chapter 3 scenes. | Tailor player reply to the calling's specific resolution. |
| `companions.json` (`c_chapter_lance_3/b0`) | Companion | Player Captain | `chapter`(Lance ch.3) | `You told me it could be done that way. I did not believe you. I am in your debt.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`b0`). | Write calling-specific `b0` text for `Lance`. |
| `companions.json` (`c_chapter_lance_3/b0#c0`) | Player Captain | Companion | Choice in `chapter` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_lance_3/b1`) | Companion | Player Captain | `chapter`(Lance ch.3) | `I did. Every day. Good night, captain.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`b1`). | Write calling-specific `b1` text for `Lance`. |
| `companions.json` (`c_chapter_lance_3/b1#c0`) | Player Captain | Companion | Choice in `chapter` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_lance_3/open_blood`) | Companion | Player Captain | `chapter`(Lance ch.3) | `I unhorsed him at the second pass. He got up, and he saluted me. A well taught boy. I thought of my father on the road, and I let him keep his horse. Nobody need walk.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_lance_3/open_blood#c0`) | Player Captain | Companion | Choice in `chapter` | `Your father would have nodded.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_lance_3/open_blood#c1`) | Player Captain | Companion | Choice in `chapter` | `Was it worth it?` | **Flagged (D5 Copy-Paste).** Verbatim identical 2nd choice across all 7 Chapter 3 scenes. | Tailor player reply to the calling's specific resolution. |
| `companions.json` (`c_chapter_lance_3/c0`) | Companion | Player Captain | `chapter`(Lance ch.3) | `I will sleep, I think. If I do not, I will come and find you.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`c0`). | Write calling-specific `c0` text for `Lance`. |
| `companions.json` (`c_chapter_lance_3/c0#c0`) | Player Captain | Companion | Choice in `chapter` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_lance_3/c1`) | Companion | Player Captain | `chapter`(Lance ch.3) | `Ask me in a year. Tonight, yes.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`c1`). | Write calling-specific `c1` text for `Lance`. |
| `companions.json` (`c_chapter_lance_3/c1#c0`) | Player Captain | Companion | Choice in `chapter` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_priest_1/open`) | Companion | Player Captain | `chapter`(Priest ch.1) | `There were nine of us at Saint Orrin's, and I was the youngest. When the soldiers came I was sent to the cellar with the cup and the book. I heard the others sing. They sang it through to the end. Then I was the oldest.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_priest_1/open#c0`) | Player Captain | Companion | Choice in `chapter` | `Why you, and the cup?` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_priest_1/open#c1`) | Player Captain | Companion | Choice in `chapter` | `You vowed something in that cellar.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_priest_1/a0`) | Companion | Player Captain | `chapter`(Priest ch.1) | `Because I sang flat. The abbot said so, smiling. It is the last joke I have of his.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_priest_1/a0#c0`) | Player Captain | Companion | Choice in `chapter` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_priest_1/a1`) | Companion | Player Captain | `chapter`(Priest ch.1) | `That no one in my charge would die unshriven. I keep a mace as well. The vow did not say how.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_priest_1/a1#c0`) | Player Captain | Companion | Choice in `chapter` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_priest_2/open`) | Companion | Player Captain | `chapter`(Priest ch.2) | `I have found the captain of those soldiers. He is old and sick and he has sent for a priest. No one will go. He does not know what house I am from.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_priest_2/open#c0`) | Player Captain | Companion | Choice in `chapter` | `Go. Hear him, as a priest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_priest_2/open#c1`) | Player Captain | Companion | Choice in `chapter` | `Let him die as they did.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_priest_2/open#c2`) | Player Captain | Companion | Choice in `chapter` | `That is yours to choose.` | **Flagged (D5 Copy-Paste).** Verbatim identical 3rd choice across all 7 Chapter 2 scenes. | Vary phrasing per calling, or keep as intentional neutral option. |
| `companions.json` (`c_chapter_priest_2/a0`) | Companion | Player Captain | `chapter`(Priest ch.2) | `You ask a hard thing. It is the right hard thing.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_priest_2/a0#c0`) | Player Captain | Companion | Choice in `chapter` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_priest_2/a1`) | Companion | Player Captain | `chapter`(Priest ch.2) | `God forgive me, I wanted you to say so.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_priest_2/a1#c0`) | Player Captain | Companion | Choice in `chapter` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_priest_2/a2`) | Companion | Player Captain | `chapter`(Priest ch.2) | `It is. I had hoped to be told. I will think on it.` | **Flagged (D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 2 scenes. | Vary reaction by calling (`Sword`/`Shield`/etc.). |
| `companions.json` (`c_chapter_priest_2/a2#c0`) | Player Captain | Companion | Choice in `chapter` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_priest_3/open`) | Companion | Player Captain | `chapter`(Priest ch.3) | `It is over, captain. The old matter. I thought I would feel more of it, and I find I only want to sit by a fire with someone who knows.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`open`). | Write calling-specific `open` text for `Priest`. |
| `companions.json` (`c_chapter_priest_3/open#c0`) | Player Captain | Companion | Choice in `chapter` | `I am glad it was this fire.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_priest_3/a0`) | Companion | Player Captain | `chapter`(Priest ch.3) | `So am I. Pass the cup.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`a0`). | Write calling-specific `a0` text for `Priest`. |
| `companions.json` (`c_chapter_priest_3/a0#c0`) | Player Captain | Companion | Choice in `chapter` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_priest_3/open_mercy`) | Companion | Player Captain | `chapter`(Priest ch.3) | `I heard him. All of it. He wept at Saint Orrin's, he remembered the singing. I gave him what I had to give. Then I told him that I sang flat. He held my hand until it was over.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_priest_3/open_mercy#c0`) | Player Captain | Companion | Choice in `chapter` | `You kept the vow.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_priest_3/open_mercy#c1`) | Player Captain | Companion | Choice in `chapter` | `I never doubted it.` | **Flagged (D5 Copy-Paste).** Verbatim identical 2nd choice across all 7 Chapter 3 scenes. | Tailor player reply to the calling's specific resolution. |
| `companions.json` (`c_chapter_priest_3/b0`) | Companion | Player Captain | `chapter`(Priest ch.3) | `You told me it could be done that way. I did not believe you. I am in your debt.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`b0`). | Write calling-specific `b0` text for `Priest`. |
| `companions.json` (`c_chapter_priest_3/b0#c0`) | Player Captain | Companion | Choice in `chapter` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_priest_3/b1`) | Companion | Player Captain | `chapter`(Priest ch.3) | `I did. Every day. Good night, captain.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`b1`). | Write calling-specific `b1` text for `Priest`. |
| `companions.json` (`c_chapter_priest_3/b1#c0`) | Player Captain | Companion | Choice in `chapter` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_priest_3/open_blood`) | Companion | Player Captain | `chapter`(Priest ch.3) | `I did not go. He died at the turn of the night, calling for someone. I stood in the lane and listened to the end of it, as I did before. I have shriven hundreds, captain. I think I shall need one to shrive me.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_priest_3/open_blood#c0`) | Player Captain | Companion | Choice in `chapter` | `I am no priest, but I will listen.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_priest_3/open_blood#c1`) | Player Captain | Companion | Choice in `chapter` | `Was it worth it?` | **Flagged (D5 Copy-Paste).** Verbatim identical 2nd choice across all 7 Chapter 3 scenes. | Tailor player reply to the calling's specific resolution. |
| `companions.json` (`c_chapter_priest_3/c0`) | Companion | Player Captain | `chapter`(Priest ch.3) | `I will sleep, I think. If I do not, I will come and find you.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`c0`). | Write calling-specific `c0` text for `Priest`. |
| `companions.json` (`c_chapter_priest_3/c0#c0`) | Player Captain | Companion | Choice in `chapter` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_priest_3/c1`) | Companion | Player Captain | `chapter`(Priest ch.3) | `Ask me in a year. Tonight, yes.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`c1`). | Write calling-specific `c1` text for `Priest`. |
| `companions.json` (`c_chapter_priest_3/c1#c0`) | Player Captain | Companion | Choice in `chapter` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_cunning_1/open`) | Companion | Player Captain | `chapter`(Cunning ch.1) | `They burned my mother at Nettlecote. She had a cure for the milk fever. When the cure did not take, it was a curse. The same neighbours who burned her had her ointment on their hands.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_cunning_1/open#c0`) | Player Captain | Companion | Choice in `chapter` | `And you took up her craft.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_cunning_1/open#c1`) | Player Captain | Companion | Choice in `chapter` | `Do you hate them?` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_cunning_1/a0`) | Companion | Player Captain | `chapter`(Cunning ch.1) | `I took up the half they were afraid of. It seemed the safer half to hold.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_cunning_1/a0#c0`) | Player Captain | Companion | Choice in `chapter` | `Good night, then.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_cunning_1/a1`) | Companion | Player Captain | `chapter`(Cunning ch.1) | `I know all their names. Is that hate? I say them in order, some nights, like beads.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_cunning_1/a1#c0`) | Player Captain | Companion | Choice in `chapter` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_cunning_2/open`) | Companion | Player Captain | `chapter`(Cunning ch.2) | `There is milk fever in Nettlecote this year. They have sent out, in secret, for a cunning one. They do not know whose child they have sent for. I have the cure. I always did. She wrote it down.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_cunning_2/open#c0`) | Player Captain | Companion | Choice in `chapter` | `Cure them. Let them know whose it was.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_cunning_2/open#c1`) | Player Captain | Companion | Choice in `chapter` | `Let the fever have them.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_cunning_2/open#c2`) | Player Captain | Companion | Choice in `chapter` | `That is yours to choose.` | **Flagged (D5 Copy-Paste).** Verbatim identical 3rd choice across all 7 Chapter 2 scenes. | Vary phrasing per calling, or keep as intentional neutral option. |
| `companions.json` (`c_chapter_cunning_2/a0`) | Companion | Player Captain | `chapter`(Cunning ch.2) | `Oh, that is crueller than you think, captain. Or kinder. I will find out which.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_cunning_2/a0#c0`) | Player Captain | Companion | Choice in `chapter` | `We'll speak again.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_cunning_2/a1`) | Companion | Player Captain | `chapter`(Cunning ch.2) | `I hoped you would stop me. No matter. I hear you.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_cunning_2/a1#c0`) | Player Captain | Companion | Choice in `chapter` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_cunning_2/a2`) | Companion | Player Captain | `chapter`(Cunning ch.2) | `It is. I had hoped to be told. I will think on it.` | **Flagged (D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 2 scenes. | Vary reaction by calling (`Sword`/`Shield`/etc.). |
| `companions.json` (`c_chapter_cunning_2/a2#c0`) | Player Captain | Companion | Choice in `chapter` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_cunning_3/open`) | Companion | Player Captain | `chapter`(Cunning ch.3) | `It is over, captain. The old matter. I thought I would feel more of it, and I find I only want to sit by a fire with someone who knows.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`open`). | Write calling-specific `open` text for `Cunning`. |
| `companions.json` (`c_chapter_cunning_3/open#c0`) | Player Captain | Companion | Choice in `chapter` | `I am glad it was this fire.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_cunning_3/a0`) | Companion | Player Captain | `chapter`(Cunning ch.3) | `So am I. Pass the cup.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`a0`). | Write calling-specific `a0` text for `Cunning`. |
| `companions.json` (`c_chapter_cunning_3/a0#c0`) | Player Captain | Companion | Choice in `chapter` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_cunning_3/open_mercy`) | Companion | Player Captain | `chapter`(Cunning ch.3) | `I cured them, every cow and every child. At the well I told them her name. An old woman went in and came out with a spoon, a wooden spoon, and said: this was hers, I took it that day. She had kept it clean for twenty years.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_cunning_3/open_mercy#c0`) | Player Captain | Companion | Choice in `chapter` | `She taught you well.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_cunning_3/open_mercy#c1`) | Player Captain | Companion | Choice in `chapter` | `I never doubted it.` | **Flagged (D5 Copy-Paste).** Verbatim identical 2nd choice across all 7 Chapter 3 scenes. | Tailor player reply to the calling's specific resolution. |
| `companions.json` (`c_chapter_cunning_3/b0`) | Companion | Player Captain | `chapter`(Cunning ch.3) | `You told me it could be done that way. I did not believe you. I am in your debt.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`b0`). | Write calling-specific `b0` text for `Cunning`. |
| `companions.json` (`c_chapter_cunning_3/b0#c0`) | Player Captain | Companion | Choice in `chapter` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_cunning_3/b1`) | Companion | Player Captain | `chapter`(Cunning ch.3) | `I did. Every day. Good night, captain.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`b1`). | Write calling-specific `b1` text for `Cunning`. |
| `companions.json` (`c_chapter_cunning_3/b1#c0`) | Player Captain | Companion | Choice in `chapter` | `Get some rest.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_cunning_3/open_blood`) | Companion | Player Captain | `chapter`(Cunning ch.3) | `I did nothing. It is the easiest thing in the world. I watched from the hill until there was no smoke from the chimneys. She would have cured them, captain. She would have been halfway down the hill.` | **Pass.** Clear, direct, and grounded. | — |
| `companions.json` (`c_chapter_cunning_3/open_blood#c0`) | Player Captain | Companion | Choice in `chapter` | `It's done. Come away from the hill.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_cunning_3/open_blood#c1`) | Player Captain | Companion | Choice in `chapter` | `Was it worth it?` | **Flagged (D5 Copy-Paste).** Verbatim identical 2nd choice across all 7 Chapter 3 scenes. | Tailor player reply to the calling's specific resolution. |
| `companions.json` (`c_chapter_cunning_3/c0`) | Companion | Player Captain | `chapter`(Cunning ch.3) | `I will sleep, I think. If I do not, I will come and find you.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`c0`). | Write calling-specific `c0` text for `Cunning`. |
| `companions.json` (`c_chapter_cunning_3/c0#c0`) | Player Captain | Companion | Choice in `chapter` | `That will do for tonight.` | **Pass.** Clear player choice. | — |
| `companions.json` (`c_chapter_cunning_3/c1`) | Companion | Player Captain | `chapter`(Cunning ch.3) | `Ask me in a year. Tonight, yes.` | **Flagged (High: D1/D5 Copy-Paste).** Verbatim identical across all 7 Chapter 3 scenes (`c1`). | Write calling-specific `c1` text for `Cunning`. |
| `companions.json` (`c_chapter_cunning_3/c1#c0`) | Player Captain | Companion | Choice in `chapter` | `Get some rest.` | **Pass.** Clear player choice. | — |
