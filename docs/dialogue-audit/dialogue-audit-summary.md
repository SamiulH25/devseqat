# Ironfield Voice-Line & Dialogue Audit: Master Summary

**Scope:** Read-only, repo-wide audit of all spoken voice lines, barks, parley, lord talk, audience pleas, companion scenes, camp/tavern/tutorial dialogue, opening film lines, and campaign event/quest/career dialogue across Ironfield.

**Detailed Reports (all verified 100% complete against source files):**
1. [audit-barks.md](file:///home/bob2142/Projects/games/25d/Ironfield/docs/dialogue-audit/audit-barks.md) — Battle barks, named-soldier battle callouts, and FirstFight (`Data/dialogue/barks.json`, `BattleVoice.cs`, `Audio.Voice.cs`, `BattleNamed.cs`, `BattleOfficers.cs`, `BattleFirstFight.cs`, `BattleScreen.FirstFight.cs`, `VoiceActing.cs` `AldenLines.FirstFight`).
2. [audit-parley-talk.md](file:///home/bob2142/Projects/games/25d/Ironfield/docs/dialogue-audit/audit-parley-talk.md) — Pre-battle parley, lord talk, camp soldier talk, audience pleas, and negotiation (`Data/dialogue/parley.json`, `Data/talk.json`, `Campaign/Talk.cs`, `Campaign/Dialogue.cs`, `Campaign/Audience.cs`, `Campaign/Negotiation.cs`, `MapScreen.Talk.cs`, `MapScreen.Audience.Hall.cs`, `MapScreen.Encounter.cs`, `MapScreen.Dialogs.cs`).
3. [audit-companions-camp.md](file:///home/bob2142/Projects/games/25d/Ironfield/docs/dialogue-audit/audit-companions-camp.md) — Opening film, tutorial, companions, camp, and tavern (`Data/dialogue/companions.json`, `Data/companions.json`, `VoiceActing.cs` `AldenLines.Opening`, `Campaign/CompanionTalk.cs`, `Campaign/CampTalk.cs`, `Campaign/CampEvents.cs`, `Campaign/Tutorial.cs`, `TitleScreen.Intro.cs`, `MapScreen.Camp.cs`, `MapScreen.Companions.cs`, `MapScreen.Tavern.cs`, `MapScreen.Tutorial.cs`, `MapScreen.Arrival.cs`).
4. [audit-events-quests.md](file:///home/bob2142/Projects/games/25d/Ironfield/docs/dialogue-audit/audit-events-quests.md) — Campaign events, quests, errands, and career beats (all 14 files in `Data/events/*.json`, `Campaign/Events.cs`, `Campaign/Quests.cs`, `Campaign/Errands.cs`, `Campaign/Career.cs`, `MapScreen.Event.cs`, `MapScreen.Quests.cs`).

---

## Overall Audit Counts

| Audit Area | Report | Audited | Pass | Flagged | Flag Rate |
|---|---|---:|---:|---:|---:|
| Battle Barks & FirstFight | [audit-barks.md](file:///home/bob2142/Projects/games/25d/Ironfield/docs/dialogue-audit/audit-barks.md) | 470 | 423 | 47 | 10.0% |
| Parley, Lord Talk & Audience | [audit-parley-talk.md](file:///home/bob2142/Projects/games/25d/Ironfield/docs/dialogue-audit/audit-parley-talk.md) | 470 | 433 | 37 | 7.9% |
| Companions, Camp, Intro & Tutorial | [audit-companions-camp.md](file:///home/bob2142/Projects/games/25d/Ironfield/docs/dialogue-audit/audit-companions-camp.md) | 825 | 671 | 154 | 18.7% |
| Campaign Events, Quests & Career | [audit-events-quests.md](file:///home/bob2142/Projects/games/25d/Ironfield/docs/dialogue-audit/audit-events-quests.md) | 172 | 130 | 42 | 24.4% |
| **Total** | | **1,937** | **1,657** | **280** | **14.5%** |

### Repo-Wide Coverage Check
- **Uncovered spoken lines found & integrated:** `VoiceActing.cs` (`AldenLines.Opening` 14 lines via `BattleScreen.FilmScenes.cs`, and `AldenLines.FirstFight` 3 lines via `BattleScreen.FirstFight.cs`) was identified during the repo scan and audited in `audit-companions-camp.md` and `audit-barks.md`.
- **Remaining non-audited files verified non-spoken:** `BattleAlerts.cs`, `BattleMoments.cs`, `Tips.cs`, `Coach.cs`, `Campaign/Memorial.cs`, `Campaign/Oath.cs`, `Campaign/Orders.cs`, `Campaign/OrderPolitics.cs`, `Campaign/Peerage.cs`, `Campaign/Crisis.cs`, `Campaign/Legends.cs`, `Data/origins.json`, `Data/factions.json`, `Data/orders.json`, and `MapScreen.{Orders,Peerage,Memorial,Fallen,Contracts,Muster,Captain,Realm}.cs` contain UI alerts, chronicle/deed logs, epitaphs, or codex/origin descriptions rather than spoken character dialogue.

---

## Cross-Game Systemic Patterns

1. **Voice Collapse Outside Primary Pools (`dialogue` D1 / `s4h-writing-dialogue`):**
   - **Battle barks:** All 64 `Nature`-tagged lines (`Steady`, `Bold`, `Grim`, `Proud`, `Pious`, `Merry`, `Sly`) sit only in the generic (`culture: ""`) pool; `BattleBarks.Pick` (`BattleVoice.cs`) never selects a `Nature` line for any cultured troop.
   - **Companions:** While the 5 small-talk topics (`greet`, `fare`, `men`, `other`, `dead`) have strong 8-manner differentiation, `loves`/`loathes`/`hope` have zero manner variants, 14 of 20 non-chapter scenes and all reply nodes (`a0`–`c1`) lack `voices` overrides, and all 7 `c_chapter_*_3` scenes copy-paste the exact same `open`, `a0`, `b0`, `b1`, `c0`, `c1`, and 2 choices.
   - **Events:** Over 90% of NPC speech in `Data/events/*.json` is flattened into uniform third-person narrator summary (`"He says..."`, `"He asks..."`) rather than direct quoted speech.

2. **Continuity, Placeholder & Mechanics Mismatches (`line-critique` Continuity):**
   - **Time/Headcount/Reward bugs:** `Career.cs` `BeatText[SwornSword]` says `"A MONTH"` while `SwornDays = 14`; `talk.json` `ride` lines say `"three days"` vs `Talk.cs` `"seven days"`; `parley_caravan.caravan_toll` promises 50 crowns with no `goldGain` wired in `Dialogue.cs`; `origin_outlaw`, `road_deserters`, and `trait_steadfast` promise 3 or 6 men while granting `men:1` or `men:2`.
   - **Broken tokens & string ops:** `parley_hostile_reckless` (`"what {you} has"`), `parley_bandit_highwaymen` (`{realm}` on factionless bandits -> `"my people"`), `talk.json` `hand` (comma before `{other}`), and `Quests.cs` `RelicQuest` (`.Replace("Lord ", "")` fails on `Lady`, `Count`, `Duke`, `King`).
   - **Hardcoded male captain / female suitor pronouns:** Across `parley.json`, `talk.json`, `Talk.cs` (`Court`, `CannotAsk`, `MarryInto`, `OriginReaction`), `Data/companions.json`, and `MapScreen.Tavern.cs`, female captains (`Captain.Female`) and male suitors are misgendered.

3. **Transportation & Channel Leaks (`writing-principles`):**
   - **Tutorial UI leaks:** `Campaign/Tutorial.cs` injects `"+60 crowns"`, `"+150 crowns"`, `"Press P"`, and an em-dash inside Sergeant Alden's spoken quotes, and Step 4 references a Steward in the Tavern and `"strike out on your own"` (which does not advance Step 4). `BattleScreen.FirstFight.cs` mixes Alden's veteran voice with dry mouse-click instructions (`Step.Strike`, `Step.Command`).
   - **Hardcoded battle conditions:** Culture barks assume unverified map/unit state (`southern` `"noon sun"`/`"dunes"`/`"sand"`, `order` `"Hold the pass!"`, `azure`/`steppe` infantry shouting `"Ride over them!"`/`"Loose reins!"`, and hardcoded bows/bolts/javelins).

4. **Muddled Orders, Blind Commitments & Addressee Drift (Direct & Clear):**
   - **Muddled barks:** `"Take the shade!"` (`southern` `order_advance`), `"Close the ledger!"` (`league` `order_charge`), `"Tight charter!"` (`league` `order_form_here`), `"Scatter like sand"` (`southern` `form_loose`).
   - **Blind choices:** `aura.json` `rival_end` withholds the letter's news and maps both choices to identical `"rival_fate"`; `court.json` `lord_favour` asks for a blind favour; `Quests.cs` `escort` hides the destination and `deliver` implies a round-trip.
   - **Addressee/slot errors:** `Audience.cs` `["free"]` mixes 3rd-person (`"Give {him}..."`) with 2nd-person (`"Go home."`), `Pleas[""]` is a UI stage direction (`"Ask it plainly."`), `Pleas["fear"]` (`"think about the winter"`) is obscure, and `parley_monster` puts 3rd-person narration in the NPC speech box.

---

## Top Prioritized Fixes

### P0 — Broken Mechanics, Continuity & Grammar Bugs
1. **Fix `Dialogue.cs` / `parley_caravan.caravan_toll`** (wire `goldGain: 50` or remove the 50-crown claim) and **`talk.json` `ride`** (`"three days"` -> `"seven days"`).
2. **Fix `Career.cs:599`** (`"A MONTH"` -> `"A FORTNIGHT"`, and fix `"FULL REALM PAY (85%)"` at line 48) and **`Quests.cs:133,136`** (clean title stripping instead of `.Replace("Lord ", "")`; name escort destination in `MoreTownOffers`; clarify `deliver` ransom completion).
3. **Fix `origin_outlaw`, `road_deserters`, `trait_steadfast`** headcount mismatches (`men:1`/`2` vs prose 3/6 men) and **`aura.json` `rival_end`** duplicate `"rival_fate"` choices.
4. **Fix broken placeholders:** `parley_hostile_reckless` (`{you} has`), `parley_bandit_highwaymen` (`{realm}` on bandit), and `talk.json` `hand` (comma before `{other}`).
5. **Fix `Tutorial.cs` Step 4** (Steward-in-Tavern / `"strike out on your own"` mismatch) and strip `"+N crowns"` / `"Press P"` / em-dash from Alden's spoken quotes.

### P1 — Directness, Addressee & Pronoun Fixes
6. **Fix `Audience.cs`** `["free"]`, `["esquires"]`, `Pleas[""]`, `Pleas["fear"]`, and **`parley_monster`** NPC speech slot.
7. **Fix muddled tactical barks:** `southern` `order_advance` (`"Take the shade!"`), `league` `order_charge` (`"Close the ledger!"`), `league` `order_form_here` (`"Tight charter!"`), and `southern` `form_loose` (`"Scatter like sand"`).
8. **Fix hardcoded pronouns** for `Captain.Female` and male suitors across `parley.json`, `talk.json`, `Talk.cs`, `Data/companions.json`, and `MapScreen.Tavern.cs`.

### P2 — Voice Differentiation & Transportation Polish
9. **Enable `Nature` voices for cultured troops** in `BattleVoice.cs` (`BattleBarks.Pick`) and remove hardcoded terrain/time/mount/weapon assumptions in `barks.json`.
10. **Differentiate `c_chapter_*_3`** (and `c_chapter_*_2`, `c_want_*`, `c_ready_*`) in `Data/dialogue/companions.json`, and add `voices` overrides to `loves`/`loathes`/`hope` and key non-chapter scenes.
11. **Add brief direct NPC quotes** to high-impact `Data/events/*.json` scenes (`flame_bargain`, `lord_insult`, `lord_plot`, `men_bread`, `men_soft`, `men_first_charge`, `ford_toll`) and tighten `BattleScreen.FirstFight.cs` UI-manual lines into Alden's voice.
