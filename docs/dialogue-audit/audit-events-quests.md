# Ironfield Dialogue Audit: Campaign Events, Quests, Errands, and Career Beats

**Scope:** Read-only audit of all 14 files under `Data/events/*.json` (`aura`, `camp`, `court`, `faith`, `fallen`, `fief`, `origins`, `road`, `sites`, `town`, `traits`, `war`, `wild`, `world` — 121 events total), `Campaign/Events.cs`, `Campaign/Quests.cs`, `Campaign/Errands.cs`, `Campaign/Career.cs`, `MapScreen.Event.cs`, and `MapScreen.Quests.cs`.

**Diagnostic Lenses Applied:**
- **Direct & Clear:** Unambiguous stakes, clear who is asking/telling whom what, no foggy or indirect phrasing.
- **`dialogue` / `s4h-writing-dialogue`:** Voice differentiation (D1), naturalness vs. woodenness (D2), exposition dumps (D3), subtext vs. on-the-nose (D4), multi-function/double-duty lines (D5), forward momentum.
- **`writing-principles`:** Trust the player, economy, reader reward channels (transportation, aesthetic, social simulation, flow, curiosity), punctuation tells.
- **`line-critique`:** Adversarial check for continuity/canon/number mismatches, choice-vs-outcome contradictions, and concrete cost to the player.

---

## Executive Summary

- **Total Entries Audited:** **172** table entries covering all 121 events across 14 `Data/events/*.json` files (prompts, choice-facing lines, hints, and character replies/outcomes) plus all dialogue, quest, errand, career-beat, and UI strings in `Events.cs`, `Quests.cs`, `Errands.cs`, `Career.cs`, `MapScreen.Event.cs`, and `MapScreen.Quests.cs`.
- **Pass:** **130** (76%) — concise, grounded, zero em-dashes, strong medieval register.
- **Flagged:** **42** (24%) — **8 High**, **11 Medium**, **23 Low**.

### Top Systemic Issues

1. **Indirect Narrator Summary Replaces Direct NPC Voice (D1 Identical Voices, Social Simulation):** Over 90% of NPC speech in `Data/events/*.json` is flattened into third-person summary (`"He says..."`, `"He asks..."`, `"They want to know..."`) in the exact same neutral narrator register. A Sly thief (`men_bread`), a Proud glory-hound (`men_first_charge`), a treacherous lord (`lord_plot`), a mocking rival (`lord_insult`), and the Black Flame tempter (`flame_bargain`) all sound identical because none of them ever speak a direct line.
2. **Continuity & Effect Mismatches (`line-critique` Continuity):** Several lines contradict the numbers or mechanics they trigger:
   - `Career.cs` `BeatText[Rank.SwornSword]` says `"A MONTH IN ONE REALM'S PAY"` while `SwornDays = 14` (a fortnight, as `Ladder` correctly states).
   - `origins.json` (`origin_outlaw`), `road.json` (`road_deserters`), and `traits.json` (`trait_steadfast`) promise **3** or **6** men in the prose, then grant `men:1` or `men:2` in `do`.
   - `Quests.cs` `RelicQuest` uses `.Replace("Lord ", "")` on `giver.Name`, which fails for `Lady`, `Count`, `Duke`, or `King` titles.
3. **Foggy Stakes & Blind Commitments (Direct & Clear):** Several events and quests ask the player to commit without knowing what is actually being asked or what the stakes are:
   - `court.json` (`lord_favour`, `lord_calls_favour`) asks the player to agree to `"do something for him"` or `"Ask what else would settle it"` before revealing what the errand is.
   - `aura.json` (`rival_end`) refuses to tell the player what the letter says, then offers two choices (`"Ride to him"` / `"Read it where you stand"`) that both execute the exact same `"rival_fate"` verb.
   - `Quests.cs` (`MoreTownOffers` `"escort"` and `"deliver"`) omits the caravan's destination until after acceptance, and `"Carry a ransom to {t.Name} and bring the captive's thanks"` implies a round-trip even though `QuestDone` completes on arrival.
4. **Stock "Remember / Forget" Closer Pattern (`writing-principles` Economy):** At least 12 outcomes end with variations of `"...will remember"` / `"...will not forget"`, which tells the player how NPCs feel instead of showing a concrete consequence.

### Highest-Priority Fixes

1. **`Campaign/Career.cs:599` (`BeatText[Rank.SwornSword]`):** Change `"A MONTH IN ONE REALM'S PAY"` to `"A FORTNIGHT IN ONE REALM'S PAY"` (and fix `"FULL REALM PAY (85%)"` in `Ladder` line 48, which contradicts itself).
2. **`Campaign/Quests.cs:49, 54, 133, 136`:** Name the escort destination in the offer, clarify `"deliver"` so it doesn't sound like a return trip, and fix `.Replace("Lord ", "")` title stripping.
3. **Count mismatches in `origins.json:65` (`origin_outlaw`), `road.json:78` (`road_deserters`), and `traits.json:16` (`trait_steadfast`):** Align prose headcount with `men:N` effects (or explain why only 1–2 join).
4. **`aura.json:82-86` (`rival_end`) & `court.json:26-28` (`lord_favour`):** Give `rival_end`'s choices distinct stakes/outcomes and give `lord_favour` a concrete hint of the favour before the player commits.
5. **Inject short direct quotes into key character-defining events** (`flame_bargain`, `lord_insult`, `lord_plot`, `men_going_home`, `men_soft`, `men_first_charge`, `men_bread`, `ford_toll`) to break the uniform narrator voice.

---

## 1. `Data/events/aura.json` (9 events)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `aura.json:7` (`aura_vigil`) | Narrator | Captain | Aura plateaued; prompt | `"Your aura has stopped growing. It has been the same for a long time now. The old knights say a night alone in a holy place can break that wall, or break you."` | **Pass.** Clear stakes and concrete metaphor ("wall"). | — |
| `aura.json:9-10` (`aura_vigil`) | Captain (choice) / Narrator | Self / Knights | Choices | `"Keep the vigil until dawn"` / `"Not tonight"` -> `"You sleep with the company. The wall will still be there tomorrow."` | **Pass.** Direct choices; tidy closer works here. | — |
| `aura.json:16` (`aura_grief`) | Narrator | Captain | Companion died; prompt | `"{companion} is dead. Something in your chest has gone hot and tight, and you can feel the wall you have been pushing against start to give."` | **Low.** If `companion` is optional/unset, fills as `"your companion"`; `"the wall"` assumes player saw `aura_vigil`. | `"{companion} is dead. Something in your chest goes hot and tight, and the wall holding your aura back begins to crack."` |
| `aura.json:18-19` (`aura_grief`) | Captain (choice) | Self | Choices | `"Let it break in anger"` / `"Mourn, and wait"` | **Pass.** Clear emotional and moral fork; hint explains Hollow Crown risk. | — |
| `aura.json:25` (`aura_mourned`) | Narrator | Captain | Follow-up 6–9 days after mourning | `"The worst of it has passed. One morning you notice the wall that held you back is gone. You cannot say exactly when it went."` | **Pass.** Quiet, earned payoff. | — |
| `aura.json:34` (`flame_bargain`) | Narrator (conveying Black Knight) | Captain | Campfire temptation; prompt | `"A knight in blackened mail sits down at your fire as if he were invited. He knows about your cracked core. He says there is a faster way past the wall, and a black iron circlet waiting for someone who will take it."` | **Medium (D1 Voice / Clarity).** `"cracked core"` is abstract jargon, and indirect `"He says..."` robs the tempter of a chilling voice. | `"A knight in blackened mail sits down at your fire uninvited. \"Your aura has stalled,\" he says, looking straight through you. \"I know a faster road past the wall, and an iron circlet waiting at the end of it.\""` |
| `aura.json:36-40` (`flame_bargain`) | Captain (choice) / Black Knight (conveyed) | Black Knight | Choice 3 fail reply | `"Before he leaves, he tells you that you will ask him back."` | **Low (D1 Voice).** Indirect summary (`"tells you that you will"`). Direct quote hits harder. | `"He knocks your sword aside without getting up. \"You will ask me back,\" he says, and walks into the dark."` |
| `aura.json:46-49` (`flame_rival`) | Narrator / Rival | Captain | Rival corrupted by Black Flame | `"{rival} rides into camp in black mail with something burning behind his eyes. He has found the faster way, and he is offering you the same."` / `"He laughs and claps you on the shoulder. Brothers again, he says."` | **Pass.** `"Brothers again, he says."` lands well. | — |
| `aura.json:55-58` (`flame_end`) | Narrator | Captain | Final Black Flame threshold | `"There is nothing left in you for the fire to burn. Behind your eyes the black iron circlet is waiting."` / `"Take the Hollow Crown"` / `"Burn out"` | **Medium (Direct & Clear).** `"Burn out"` has unclear stakes — does it kill the captain, strip aura, or end the curse? | Add a clear `hint` on `"Burn out"` or clarify: `"Refuse the crown and burn out"` (e.g., `"Your aura will die with the fire, and you with it"` or whatever `burn_out` does). |
| `aura.json:64-66` (`rival_meet`) | Narrator (conveying `{rival}`) | Captain | Chapter dinner; first meeting | `"When he finally comes over, he introduces himself as {rival} and says he has heard a lot about you."` / `"There will be lists at the next chapter, he says. He hopes to see you there."` | **Low (D1 Voice).** Generic indirect greeting (`"heard a lot about you"`). | `"When he finally comes over, he names himself {rival}. \"I've heard the brothers talk of you,\" he says, smiling too easily."` |
| `aura.json:73-76` (`rival_lists`) | Narrator | Captain | Tournament lists | `"The whole chapter has come out to watch. {rival} is already armed at the far end of the field."` / `"Fight in earnest"` / `"Yield to him with grace"` | **Pass.** Clear stakes and strong visual framing. | — |
| `aura.json:82-86` (`rival_end`) | Narrator (conveying Messenger) | Captain | Messenger from chapter house | `"There is news of {rival} from the chapter house, and the messenger will not tell you what it is until you have read the letter."` / `"Ride to him"` / `"Read it where you stand"` | **High (Direct & Clear / Fake Choice).** Contrived withholding (`"will not tell you"`), and both choices trigger the identical `"do": ["rival_fate"]`. Player has zero clue what the choice means. | `"A messenger from the chapter house holds out a sealed letter about {rival}. \"My orders are to put this in your hand, Captain.\""` (And differentiate the two choices or make it one clear action.) |

---

## 2. `Data/events/camp.json` (20 events)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `camp.json:8-12` (`men_blows`) | Narrator | Captain | Two rivals fighting at fire | `"{man} and {other} have finally come to blows over who struck first at the last fight. Half of {company} is standing round them, and the other half is taking bets."` | **Pass.** Vivid, clear stakes; note Choice 2 deed `"shook his hand afterwards"` slightly clashes if `{man}` was hurt badly. | — |
| `camp.json:18-21` (`men_wager`) | Narrator | Captain | Kill-count wager | `"{man} has bet {other} a month's pay that he will take more men down in the next fight than {other} will. The whole company has heard about it."` | **Pass.** Clear, punchy, good company texture. | — |
| `camp.json:27-30` (`men_side_by_side`) | `{man}` & `{other}` (conveyed) | Captain | Brothers in arms | `"{man} and {other} ask to stand together in the front rank of {company} from now on. If one of them goes down, they want the other to be the one who sees it."` | **Pass.** Moving and economical; Choice 2 `"The sergeant places the men"` is a great dry contrast. | — |
| `camp.json:36-42` (`men_lad_banner`) | `{other}` & `{man}` (conveyed) | Captain | Passing the banner | `"{other} thinks {man} is ready to carry {company}'s banner. {man} is not so sure, and he is looking at you."` | **Pass.** Clear nonverbal tension (`"looking at you"`). | — |
| `camp.json:48-51` (`men_old_story`) | `{man}` (conveyed) | New men / Captain | Veteran storytelling | `"{man} has the new men round him and is telling them about every field {company} has fought on. Some of it is even true."` | **Pass.** Warm, dry wit. | — |
| `camp.json:57-61` (`men_going_home`) | `{man}` (conveyed) | Captain | Old soldier retiring | `"{man} comes to your fire and asks to be let go. His knees are bad, his hands shake in the mornings, and there is a widow in {home} who would have him."` | **Low (D1 Voice).** Strong details, but a brief direct line from `{man}` would make his age and dignity land harder. | `"{man} stands by your fire, cap in hand. \"My knees are done, Captain, and there's a widow in {home} who'll have me. Give me leave to go.\""` |
| `camp.json:67-71` (`men_father`) | Carter (conveyed) | `{man}` / Captain | Dying father news | `"A carter brings word for {man}: his father is dying in {home}, and has asked for him."` | **Pass.** Crisp, unambiguous stakes. | — |
| `camp.json:77-81` (`men_wedding`) | `{man}` (conveyed) | Captain | In town | `"{man} has been seeing a girl in {settlement}, and wants to marry her before the company marches."` | **Pass.** Clear choices and outcomes. | — |
| `camp.json:87-90` (`men_wont_lie_still`) | Narrator / Surgeon | Captain | Hurt soldier | `"{man} is out of his blanket again with his arm still in its sling. The surgeon has given up shouting at him."` | **Pass.** Shows character through action. | — |
| `camp.json:96-99` (`men_oath`) | `{man}` (conveyed) | Captain / Company | Avenging a brother | `"{man} wants to swear before the company that he will take a life for the brother he lost."` | **Pass.** Clear, solemn tone. | — |
| `camp.json:105-111` (`men_bread`) | `{man}` (conveyed) | Captain | Sly soldier caught with crumbs | `"Bread has been going missing from the stores, and the quartermaster has found crumbs in {man}'s pack. {man} says he has no idea how they got there."` | **Medium (D1 Voice / Hint).** `{man}` is Sly — let him sound sly! Also Choice 3 hint `"A fox among hens."` warns against a check that actually *rewards* Sly on a pass. | `"...the quartermaster has found crumbs in {man}'s pack. \"Must've been mice, Captain,\" {man} says, not quite looking at you."` |
| `camp.json:117-120` (`men_song`) | `{man}` | Company / Captain | Merry soldier's song | `"{man} has made up a song about the company's last fight. The chorus is very rude about the enemy captain."` | **Pass.** Great dry tone. | — |
| `camp.json:126-129` (`men_prayers`) | `{man}` (conveyed) | Captain | Pious soldier | `"{man} wants a proper vigil for the men the company has lost, with candles, and the watch-prayer said all night long."` | **Pass.** Clear request and cost. | — |
| `camp.json:135-138` (`men_soft`) | `{man}` (conveyed) | Captain | Grim veteran | `"{man} says the new men are soft and will run at the first charge. He wants to drill them himself, his own way."` | **Low (D1 Voice).** Grim voice could be sharper directly quoted. | `"\"These new lads are soft,\" {man} says, spitting into the ash. \"They'll run at the first shout. Give them to me for a week.\""` |
| `camp.json:144-147` (`men_first_charge`) | `{man}` (conveyed) | Captain | Proud soldier | `"{man} says he has earned the place at the point of the next charge, and he wants everyone to hear you agree."` | **Low (D1 Voice).** Proud soldier asking publicly — direct speech makes the social pressure real. | `"{man} steps up where the whole fire can hear. \"I've earned the point of the next charge, Captain. Say so.\""` |
| `camp.json:153-156` (`men_nights_up`) | Narrator | Captain | Gentle soldier tending wounded | `"{man} has spent three nights with the wounded, holding their hands and changing their dressings. He has hardly slept."` | **Pass.** Shows Gentle nature without naming it. | — |
| `camp.json:162-167` (`men_scout`) | `{man}` (conveyed) | Captain | Bold soldier | `"{man} wants to go out alone tonight and see what lies over the next ridge."` | **Pass.** Clear risk and hint. | — |
| `camp.json:173-176` (`men_watch`) | Narrator / Captain (choice) | Captain / Company | Steady soldier | `"{man} has stood the night watch four nights running without a word of complaint. Nobody asked him to."` / `"Mention him before the company"` | **Low (Wording).** `"Mention him before the company"` sounds administrative. | `"Commend him before the ranks"` (or `"Name him before the company"`). |
| `camp.json:182-185` (`men_dice`) | `{man}` (conveyed) | Captain | Dice game | `"{man} is running a game of dice by the fire, and the stakes are getting high. He offers you a seat."` | **Pass.** Clear, economical. | — |
| `camp.json:191-194` (`men_companion_word`) | `{companion}` (conveyed) | Captain | Companion recommending `{man}` | `"{companion} has been watching {man} in the line, and thinks he deserves more than a spear and a ration. They ask you to make something of him."` / `"Mention him before the company"` | **Low (Wording).** Same `"Mention him"` phrasing; `"make something of him"` is slightly vague (a promotion? a commendation?). | `"...thinks he deserves more than a spear and a ration. \"Give him a word before the men,\" {companion} says."` / Choice: `"Commend him before the company"` |

---

## 3. `Data/events/court.json` (7 events)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `court.json:7-11` (`lord_calls_favour`) | Rider (for `{lord}`) | Captain | Lord you owe a favour to | `"A rider in {lord}'s colours finds you at the evening meal. He will not sit. His lord did you a kindness, he says, and has a use for one in return: two hundred crowns, before the week is out."` / `"Ask what else would settle it"` -> `"The rider has been told you might ask. He has the errand written down."` | **Medium (Direct & Clear).** Main prompt is crisp and tense (`"He will not sit"`). Choice 2 `"Ask what else would settle it"` forces a blind quest accept without telling you what the errand is. | Outcome 2: `"The rider pulls a sealed note from his belt. \"Ride to {settlement} and settle his business there, and the debt is square.\""` (Or name the errand type.) |
| `court.json:17-20` (`lord_pays_favour`) | Carter (for `{lord}`) | Captain | Lord who owes you | `"Two carts come up the track under {lord}'s banner. The carter says his lord dislikes being in anyone's debt and would like to know if this makes it even."` / `"Send them back; you would rather be owed"` -> `"The carter laughs. His lord bet you would say that."` | **Pass.** Crisp, clever, great character beat in Choice 2. | — |
| `court.json:26-29` (`lord_favour`) | `{lord}`'s rider (conveyed) | Captain | Friendly lord | `"{lord} sends a rider to your camp. He would take it kindly if your company could do something for him, and he does not need to say he will remember it."` / `"Hear what he wants"` -> `"He tells you over a cup of wine."` | **High (Direct & Clear / D5).** `"do something for him"` is completely foggy, and `"He tells you over a cup of wine"` never actually tells the player what he asked! Plus `"will remember it"` is stock phrasing. | `"{lord} sends a rider to your camp. \"My lord has work for a company he can trust,\" the man says. \"Ride to him and hear the terms.\""` |
| `court.json:35-41` (`lord_plot`) | `{lord}` (conveyed) | Captain | Lord who hates `{liege}` | `"{lord} takes you aside after dinner. He thinks {liege} is a fool who will lose the realm, and he would like to know whose side you would be on, if it came to it."` / Choice 3 pass: `"He names names. You know now which lords are with him, and so will {liege}."` | **Medium (Direct & Clear / Agency).** Good tension, but Choice 3 pass jumps straight to `{liege}` knowing (`"and so will {liege}"`) without the player choosing to inform `{liege}` — and there is no choice to actually back `{lord}`'s plot. | Choice 3 pass: `"He names three lords who are with him. You carry every name straight to {liege}."` (Or make Choice 2 clearly non-committal: `"Keep your own counsel"`.) |
| `court.json:47-50` (`lord_gift`) | `{lord}` (written note) | Captain | Near, friendly lord | `"{lord} has sent a groom with a horse, a good one, and a note in his own hand saying he hopes you will ride beside him in the next campaign."` | **Pass.** Clear, grounded, economical. | — |
| `court.json:56-62` (`lord_insult`) | `{lord}` (conveyed) | Captain (in hall) | Cold lord insults company | `"In front of half the hall, {lord} asks loudly which ditch you found your men in."` / `"Challenge him"` -> `"He refuses to fight a sellsword. The hall decides you won."` | **Medium (D1 Voice / Agency).** Direct quote for the insult would sting more. Also Choice 3 auto-resolves a duel refusal without a check. | `"In front of half the hall, {lord} raises his cup at you. \"Tell us, Captain, which ditch did you scrape these men out of?\""` |
| `court.json:68-72` (`liege_summons_feast`) | `{liege}` (summons) | Captain | Feast at court | `"{liege} is holding a feast for the lords of the {realm}. Your name is on the list, a long way down, but it is there."` | **Pass.** Sharp class/status subtext (`"a long way down, but it is there"`). | — |

---

## 4. `Data/events/faith.json` (6 events)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `faith.json:7-10` (`omen_crows`) | Narrator / Men | Captain | High omen; crows | `"Ever since the craft was worked in this camp, the crows have not left it. The men make the sign of the Grey Light and mutter."` / `"Tell them crows are crows"` | **Pass.** Grounded, clear, good contrast. | — |
| `faith.json:16-19` (`omen_fever`) | Narrator / Men | Captain | High omen; fever | `"Men are waking with fever and they blame the witchery. A few of them talk about leaving before the curse takes them all."` | **Pass.** Clear stakes (desertion/sickness). | — |
| `faith.json:25-28` (`omen_village`) | Narrator | Captain | High omen; village | `"Word of your company's craft has got here before you. The village has barred its gate, and the priest is ringing the bell."` | **Pass.** Strong visual & sound cue. | — |
| `faith.json:34-39` (`bone_caller_sign`) | Narrator | Captain | Omen >= 20; barrow | `"Your scouts found a barrow with its stones pulled aside from the inside. There are tracks going away from it that do not look like a living man's."` | **Pass.** Eerie, concrete (`"pulled aside from the inside"`). | — |
| `faith.json:45-48` (`lector_blessing`) | Lector of the Vigil (conveyed) | Captain | In town | `"A grey-robed Lector of the Vigil offers to bless the company before it marches. He mentions the cathedral roof fund as he does it."` | **Pass.** Great subtext (`"mentions the cathedral roof fund"`). | — |
| `faith.json:54-57` (`relic_prayer`) | Narrator / Men | Relic / Captain | Carrying relic | `"Some of the men have started sitting up with the relic you carry. They whisper to it about the fights to come."` | **Pass.** Atmospheric and concise. | — |

---

## 5. `Data/events/fallen.json` (3 events)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `fallen.json:7-11` (`bury_named`) | Narrator / Men | Captain | Named man killed | `"{fallen} fell in the fight. The men have wrapped him in his cloak and are waiting to hear what you want done with him."` | **Pass.** Clear, dignified, three distinct moral choices. | — |
| `fallen.json:17-20` (`cairn_visit`) | Narrator | Captain | Passing battle cairn | `"You ride past the stones over {dead}. Grass has grown up round them. The men of {company} have gone quiet."` | **Pass.** Strong restraint; Choice 1 outcome is earned. | — |
| `fallen.json:26-29` (`men_day_fell`) | Narrator / `{man}` | Captain | Anniversary of battle | `"{man} has not forgotten what day it is. A year ago {dead} fell at {field}, and he has kept their cups."` | **Pass.** Concrete object (`"kept their cups"`) carries the emotion. | — |

---

## 6. `Data/events/fief.json` (4 events)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `fief.json:7-13` (`fief_unrest`) | Reeve (letter) | Captain (Lord) | Unrest >= 50 | `"Your reeve writes from {settlement}. The people are muttering about your taxes and your absence. Someone has painted something rude on the church door."` | **Pass.** Clear, grounded, good hint on Choice 3. | — |
| `fief.json:19-23` (`famine`) | Narrator / Reeve | Captain (Lord) | Prosperity < 30 | `"The harvest failed in {settlement}. The children are thin, and the old are dying in their beds. The reeve begs for grain."` | **Pass.** Stark, clear stakes; `"Some of them do."` is chilling. | — |
| `fief.json:29-32` (`fief_rich`) | Merchants (conveyed) | Captain (Lord) | Prosperity >= 80 | `"The merchants of {settlement} have had their best year in a generation. They want to put up a market cross with your arms carved on it, if you will pay for half."` | **Pass.** Clear offer and sharp fiscal contrast in Choice 2. | — |
| `fief.json:38-41` (`fief_bandits`) | Reeve (conveyed) | Captain (Lord) | Bandits near fief | `"The {band} have been raiding round {settlement}. Your reeve wants to know what his lord means to do about it."` | **Pass.** Direct and clear. | — |

---

## 7. `Data/events/origins.json` (17 events)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `origins.json:7-11` (`origin_sellsword`) | Narrator | Captain | Old paymaster | `"You recognise the man at the next fire. He was paymaster of the last company you sold your sword to, and he left with its pay chest one night."` | **Pass.** Clear stakes and three distinct resolutions. | — |
| `origins.json:17-20` (`origin_hedge_knight`) | Narrator / Herald | Captain | In town | `"A herald in a faded tabard stops in front of your horse. He blew the trumpet the day you unhorsed three better-born men in a row, and he has been telling the story ever since."` | **Pass.** Good character detail. | — |
| `origins.json:26-29` (`origin_disinherited`) | Uncle (letter via nurse) | Captain | Disinherited origin | `"The man who took your inheritance has written to you. He offers gold if you will sign away your claim to the hall for good. He thought to send the letter by your old nurse."` | **Pass.** Strong subtext in sending the old nurse. | — |
| `origins.json:35-39` (`origin_deserter`) | Narrator | Captain | Deserter origin | `"One of the new men keeps looking at you. He stood in the same line as you on the morning you put down your spear and walked away."` | **Pass.** Tense, economical. | — |
| `origins.json:45-48` (`origin_deserter_again`) | Narrator | Captain | Follow-up if paid | `"The man you paid for his silence is back. The first purse is spent, and he has been thinking about what the story is worth to you."` | **Pass.** Clear extortion escalation. | — |
| `origins.json:54-57` (`origin_poacher`) | Narrator | Captain | Royal forest | `"This is a royal forest, and you know every deer path in it. So do the foresters, but there are only four of them."` | **Pass.** Punchy, clear. | — |
| `origins.json:63-67` (`origin_outlaw`) | Old band (conveyed) | Captain | Outlaw origin | `"Three of the men you used to rob the roads with step out of the trees. They kept the hoard you buried together, and they want to know whose side you are on now."` / `"Take them and the hoard"` -> `"Three good woodsmen and a chest of somebody else's silver."` | **High (Continuity / Number Mismatch).** Prompt and outcome both say **three** men join (`"Three good woodsmen"`), but `"do"` only grants `men:1`! | Change `"men:1"` in data to `men:3`, or adjust outcome: `"One of them takes your hand and steps into the column; the other two melt back into the trees with half the silver."` |
| `origins.json:73-78` (`origin_surgeon`) | Narrator | Captain | Village fever | `"The village by the road has a fever and nobody to treat it. Your hands still remember the work."` | **Pass.** Clear, tactile. | — |
| `origins.json:84-87` (`origin_drillmaster`) | Narrator | Captain | Drillmaster origin | `"The new men cannot keep step. Your old voice is still there, somewhere under the captain's manners."` | **Pass.** Strong character beat. | — |
| `origins.json:93-96` (`origin_pilgrim`) | Narrator | Captain | Pilgrim origin | `"A pilgrim on the road is wearing the same shell badge you brought back from the far shrine. When he sees yours, he takes your hand."` | **Pass.** Quiet, concrete. | — |
| `origins.json:102-107` (`origin_sapper`) | Narrator | Captain | Sapper origin; Hills | `"There is an abandoned working in the hillside. You can see from the props that they gave up on the vein too soon."` | **Pass.** Clear risk and hint. | — |
| `origins.json:113-119` (`origin_tourney`) | Young knight (conveyed) | Captain | Tourney origin; town | `"A young knight has been waiting at the gate for you. He has heard you were a champion of the lists, and he wants to see for himself."` / `"Take him into the company"` -> `"He came for a fight and goes away with a contract."` | **Medium (Clarity).** `"goes away with a contract"` sounds like he *left*, not that he joined your company! | `"He came looking for a bout and stays for a contract."` |
| `origins.json:125-129` (`origin_steward`) | Narrator | Captain | Steward origin; town | `"The old keys are still on your belt. The new steward of your old lord's hall never changed the locks."` / `"Sell the grain quietly"` -> `"Good money from a merchant who asks no questions."` | **Low (Clarity).** Choice 2 `"Sell the grain quietly"` could be clearer that you're sneaking into the granary to fence it. | `"Slip in at night and sell the grain to a fence"` |
| `origins.json:135-138` (`origin_highborn`) | Cousin (letter) | Captain | Highborn origin | `"A cousin you have not seen since you were children writes from court. She has the king's ear, and she would like a present."` | **Pass.** Crisp, cynical court voice. | — |
| `origins.json:144-147` (`origin_marcher`) | Shepherds (conveyed) | Captain | Marcher origin | `"There is smoke over a steading in the next valley. Raiders, the shepherds say. You grew up in country like this, and you know what happens next."` | **Pass.** Clear urgency. | — |
| `origins.json:153-156` (`origin_forge`) | Narrator | Captain | Forge origin; town | `"A swordsmith in the market is selling blades with your father's mark struck into them. They are bad blades, and your father never made them."` | **Pass.** Personal, concrete stakes. | — |
| `origins.json:162-165` (`origin_shore`) | Narrator | Captain | Shore origin; sea | `"You can smell the weather before anyone else in the column. A bad blow is coming in off the sea, and it will be here before dark."` | **Pass.** Grounded, clear. | — |

---

## 8. `Data/events/road.json` (15 events)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `road.json:7-13` (`ford_toll`) | Reeve (conveyed) | Captain | River ford | `"Someone has chained a boat across the ford, and there is a reeve on the far bank wanting a crown a head to let you cross. He says the ford belongs to his lord."` | **Low (D1 Voice).** Clear stakes, though a direct shout across the water would bring the reeve alive. | `"...there is a reeve on the far bank shouting across the water: \"A crown a head! This ford is my lord's!\""` |
| `road.json:19-24` (`broken_axle`) | Narrator | Captain | Road | `"The heaviest baggage wagon drops into a rut and the axle snaps clean through. The column backs up behind it."` | **Pass.** Crisp, clear. | — |
| `road.json:30-33` (`rain_march`) | Narrator | Captain | Autumn | `"It has been raining for three days, and the road has turned to mud. The men's feet have not been dry since the last town."` | **Pass.** Sensory, direct. | — |
| `road.json:39-42` (`snow_pass`) | Scouts (conveyed) | Captain | Winter | `"The snow came in overnight, and now the road has drifted over in places. The scouts say it is worse up ahead."` | **Pass.** Clear. | — |
| `road.json:48-53` (`summer_fever`) | Narrator | Captain | Summer | `"The heat has brought a fever into the camp. A handful of men are already shivering in their blankets, and the flies are everywhere."` | **Pass.** Clear. | — |
| `road.json:59-62` (`spring_floods`) | Narrator / Ferryman | Captain | Spring + river | `"The snowmelt has the river over its banks. The bridge is under a foot of brown water, and the ferryman wants double."` | **Pass.** Clear. | — |
| `road.json:68-72` (`road_peddler`) | Peddler (conveyed) | Captain | Road | `"A peddler with a mule and two wicker cases falls in beside the column. He has needles, salt, relic tokens, and a sword that he swears belonged to a saint."` | **Pass.** Good detail and humor in Choice 2 outcome. | — |
| `road.json:78-81` (`road_deserters`) | Deserters (conveyed) | Captain | At war | `"Six men in someone else's colours are sitting in the ditch. They walked away from a lord's army after it lost a fight, and they want to know whether you are hiring."` / `"Take them on"` | **High (Continuity / Number Mismatch).** Text says **Six men**, `"do"` only adds `men:2`! | Change `"Six men"` to `"A handful of men"` (or `"Two men"` / adjust `men:6` in data). |
| `road.json:87-90` (`province_boundary`) | Narrator | Captain | Entering enemy province | `"There is a boundary stone at the roadside, and the faces in the fields have gone hard. These people know which side your banner is on."` | **Pass.** Strong atmosphere and clear choice. | — |
| `road.json:96-101` (`night_alarm`) | Sentry | Camp / Captain | Night camp | `"A sentry shouts, and then the horse lines start screaming. By the time the torches are lit, whatever was out there has gone."` | **Pass.** Immediate, tense. | — |
| `road.json:107-110` (`lost_in_woods`) | Narrator | Captain | Forest | `"The road forked twice, and the guide chose wrong both times. The trees are thick on every side and there is no sun to steer by."` | **Pass.** Clear. | — |
| `road.json:116-121` (`hill_shepherds`) | Narrator | Captain | Hills | `"Hill shepherds watch the column go past from the high ground. They know every path and every gully, and they have no reason to love soldiers."` | **Pass.** Clear social dynamic. | — |
| `road.json:127-130` (`dying_stranger`) | Dying man | Captain | Road (once) | `"There is a man by the road with an arrow in his back and very little time left. He presses a folded leather map into your hand and tries to say something."` | **Low (Clarity).** `"tries to say something"` is a pure tease with no hint of what he's asking or warning about. | `"He presses a folded leather map into your hand. \"Don't let them...\" he starts, then coughs and goes still."` |
| `road.json:136-139` (`map_found`) | Narrator | Captain | Follow-up | `"The hills on the map have been getting familiar for days. This morning you know where you are. The mark is half a day off the road."` | **Pass.** Clear payoff. | — |
| `road.json:145-148` (`coast_wreck`) | Narrator / Captain (ship's) | Captain | Sea coast | `"A cog has gone up on the rocks in the night. There are barrels in the surf, and there are men in the water who are still alive."` / `"Eleven men alive, and their captain swears to St. Gerran that he will not forget it."` | **Low (Clarity / Continuity).** 11 men saved, `men:1` joins — slightly jarring without noting that 10 went home and 1 stayed, plus another `"will not forget it"` closer. | `"Eleven men dragged ashore. One of them, a lad with nowhere else to go, asks to march with you."` |

---

## 9. `Data/events/sites.json` (13 events)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `sites.json:9-12` (`site_ruin`) | Narrator | Captain | Ruin site | `"Nettles grow through the floor of what was once a hall. One corner of the roof still stands, and the cellar steps go down into the dark."` | **Pass.** Atmospheric, clear. | — |
| `sites.json:18-24` (`site_ruin_chapel`) | Narrator | Captain | Ruin chapel | `"Under the rubble there is a chapel the old builders made, with its altar still standing. Someone has been leaving candles here, and not long ago."` | **Pass.** Good detail (`"candles... not long ago"`). | — |
| `sites.json:30-34` (`site_shrine`) | Narrator | Captain | Shrine site | `"A roadside shrine of the Vigil, with a stone basin and a saint carved so long ago that his face has worn smooth. The men take off their helmets without being told."` | **Pass.** Strong showing (`"take off their helmets without being told"`). | — |
| `sites.json:40-43` (`site_shrine_pilgrims`) | Pilgrims (conveyed) | Captain | Shrine site | `"Twenty pilgrims are camped round the shrine, with no escort and no money left to hire one. They ask whether they can walk with the company as far as the next town."` | **Pass.** Clear request, clear cost (`food:-2`) and payoff (`men:2`). | — |
| `sites.json:49-52` (`site_stones`) | Narrator | Captain | Standing stones | `"A ring of standing stones that the older world raised, taller than a mounted man. The farmers plough round them. The air inside the ring feels thick."` | **Pass.** Concise, eerie. | — |
| `sites.json:58-62` (`site_battlefield`) | Narrator | Captain | Old battlefield | `"An old battlefield. The bones turn up whenever it rains, and the mounds the farmers have been ploughing round all these years are not natural."` | **Pass.** Clear. | — |
| `sites.json:68-72` (`site_mine`) | Narrator / Overseer | Captain | Silver mine | `"A silver mine cut into the hillside, its wagons and its miners covered in grey dust. The overseer counts your spears before he counts anything else."` / `"Ask the overseer what he will pay for an escort"` -> `"He pays something to see you go, which is close enough."` | **Medium (Choice vs. Outcome Mismatch).** Player chooses to offer an *escort*; outcome turns it into a *bribe to leave* without the player choosing extortion. | `"Offer the overseer an escort for his silver"` -> `"He pays you to leave his wagons alone, which is close enough for him."` (Or actually give an escort-related outcome.) |
| `sites.json:78-82` (`site_hermit`) | Narrator / Hermit | Captain | Hermit site | `"An old man lives in a hut of turf and stones and grows beans. He was a soldier once, and when he looks at your company he can see exactly what it is."` / `"He talks until the fire burns down. Most of it is about beans. The part that is not about beans is worth hearing."` | **Low (D5).** Charming, though a single concrete line of soldier's wisdom would make `learn:6` feel earned. | `"\"Keep your boots dry and your scouts sober,\" he says, stirring his pot. The rest is about beans, yet you march out wiser."` |
| `sites.json:88-91` (`site_watchtower`) | Narrator | Captain | Watchtower | `"An old watchtower with half its stair fallen. From the top a man can see three days' ride in every direction."` | **Pass.** Clear. | — |
| `sites.json:97-100` (`site_spring`) | Narrator | Captain | Healing spring | `"A spring the healers swear by. St. Mireille's companies camped by springs like this one when the fever came. The water is so cold it makes your teeth hurt."` | **Pass.** Concrete lore + sensory detail. | — |
| `sites.json:106-110` (`site_inn`) | Narrator / Innkeeper | Captain | Roadside inn | `"Smoke from the chimney, horses in the yard, and the innkeeper counting your men from the doorway. There is room in the barn for most of them, and beds for the rest if you pay."` | **Pass.** Clear options and costs. | — |
| `sites.json:116-122` (`site_toll`) | Narrator / Toll-keeper | Captain | Bridge toll | `"A bar across the road and a toll-keeper behind it. Traders wait on both banks, and every one of them has news from the other side."` | **Pass.** Clear. | — |
| `sites.json:128-134` (`site_mill`) | Narrator / Miller | Captain | Mill | `"The mill wheel turns, and the miller is standing in his door. He has flour to sell, and the price goes up as he counts how many men you have."` | **Pass.** Great silent characterization (`"price goes up as he counts"`). | — |

---

## 10. `Data/events/town.json` (5 events)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `town.json:7-10` (`tournament`) | Heralds | Town / Captain | Town at peace | `"The heralds of {settlement} are crying a tournament. There is prize money, and lords in the stands who might be looking for a captain."` | **Pass.** Clear stakes and hook. | — |
| `town.json:16-22` (`tavern_brawl`) | Narrator | Captain | In town/village | `"Some of your men got into a fight with the town watch. Tables are broken, the landlord wants paying, and two watchmen are in the stocks with your men's handiwork on their faces."` | **Pass.** Vivid, clear. | — |
| `town.json:28-31` (`smith_offer`) | Smith (conveyed) | Captain | Town | `"The town smith has seen the state of your men's blades. He will put an edge on every one of them for a fair price, if you have the time."` | **Pass.** Direct, clear. | — |
| `town.json:37-42` (`recruits_square`) | Narrator | Captain | In settlement | `"A crowd of young men are hanging around the well, watching your company. They look as if they would follow anyone who offered them a meal and a reason."` / `"Offer them both"` | **Low (Clarity).** `"Offer them both"` — what is "the reason"? Slightly vague choice label. | `"Offer them bread and a place in the line"` |
| `town.json:48-51` (`village_culture`) | Narrator | Captain | Foreign village | `"Your men have never seen people like the folk of {settlement}, with their strange food and strange gods. The villagers do not quite know what to make of your men either."` | **Pass.** Clear, respectful tone. | — |

---

## 11. `Data/events/traits.json` (5 events)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `traits.json:7-10` (`trait_lionheart`) | Minstrel (singing) | Tavern / Captain | Trait: Lionheart | `"A minstrel in the tavern is singing about a captain who stood alone in front of a charge. It takes you a verse and a half to realise the song is about you."` | **Pass.** Great reveal. | — |
| `traits.json:16-19` (`trait_steadfast`) | Farm lads (conveyed) | Captain | Trait: Steadfast | `"Six farm lads are waiting at the edge of the village. They heard you never break, and they want to stand in a line that holds."` / `"Take them on"` | **High (Continuity / Number Mismatch).** Text says **Six farm lads**, `"do"` only adds `men:2`! | Change `"Six farm lads"` to `"A pair of farm lads"` (or `"Two farm lads"`, or adjust `men:6`). |
| `traits.json:25-28` (`trait_merciful`) | Old woman (conveyed) | Captain | Trait: Merciful | `"An old woman brings you a loaf. You spared her son after the last fight, and she has walked from the next valley to say so."` | **Pass.** Moving, restrained. | — |
| `traits.json:34-37` (`trait_ruthless`) | Narrator | Captain | Trait: Ruthless | `"The village has barred its doors before you ride in. They have heard what you did the last time."` | **Pass.** Immediate consequence. | — |
| `traits.json:43-49` (`trait_coward`) | Men (implied) | Captain | Trait: Coward | `"The men stop talking when you walk past. You do not need to hear what they were saying about the last fight."` | **Pass.** Strong social tension. | — |

---

## 12. `Data/events/war.json` (7 events)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `war.json:7-10` (`battle_looting`) | Narrator | Captain | After battle | `"The fight is over, and {company} have scattered across the field turning over the dead. Some of the dead are still moving."` | **Pass.** Brutal, vivid, clear moral choice. | — |
| `war.json:16-20` (`battle_wounded_foe`) | Enemy knight (conveyed) | Captain | After battle | `"A knight of the enemy is pinned under his dead horse. His armour alone is worth a year's pay, and he is offering a ransom for his life."` | **Low (D1 Voice).** A desperate knight under a horse has a natural voice moment. | `"A knight of the enemy is pinned under his dead horse. \"A hundred crowns,\" he gasps, \"if you pull this beast off me.\""` |
| `war.json:26-29` (`battle_after_win`) | Men / Surgeon | Camp / Captain | After battle (named >= 3) | `"They are calling it a victory around the fires. The surgeon is calling it something else."` | **Low (Clarity / On-the-nose tease).** `"calling it something else"` is cute, but doesn't tell us what the surgeon is dealing with (e.g. a tent full of dying men). | `"They are calling it a victory around the fires. The surgeon, knee-deep in bloody rags, calls it a butcher's bill."` |
| `war.json:35-39` (`prisoners_trouble`) | Narrator | Captain | Prisoners >= 20 | `"The prisoner lines are long, and the guards are tired. Someone has already tried to slip his rope."` / `"Offer them service"` | **Low (Clarity).** `"Offer them service"` is slightly terse/ambiguous — offer them a place in your ranks. | `"Offer them a place in the ranks"` |
| `war.json:45-50` (`war_weary`) | Men / Farmers | Captain | Exhaustion >= 40 | `"The men talk about home a lot now. In the villages the farmers say the war has been going on longer than they can remember, and they are not far wrong."` | **Pass.** Clear; Choice 2 hint `"They have heard that one before."` is sharp. | — |
| `war.json:56-62` (`unpaid_men`) | Delegation (conveyed) | Captain | Unpaid >= 1 | `"The pay chest is empty and the men know it. A delegation from the ranks is waiting outside your tent."` | **Pass.** Clear stakes, tense. | — |
| `war.json:68-71` (`veterans_ask`) | Old hands of `{company}` | Captain | Veteran company | `"The old hands of {company} have fought together long enough to want their own colours, sewn with the names of their fields."` | **Pass.** Earned pride. | — |

---

## 13. `Data/events/wild.json` (4 events)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `wild.json:7-12` (`kob_tracks`) | Narrator | Captain | Hills | `"There are small bare footprints all over the mud of the track, and too many of them. The scouts found a cave mouth with bones outside it."` | **Pass.** Concrete, ominous. | — |
| `wild.json:18-23` (`weaver_road`) | Narrator | Captain | Forest | `"The logging road ahead is strung with webs from tree to tree, grey and thick as sailcloth. Something has been wrapped up in them, and it is about the size of a man."` | **Pass.** Clear visual and stakes. | — |
| `wild.json:29-34` (`grim_wolves`) | Narrator | Captain | Winter camp | `"Grim-wolves have been circling the camp since dusk. Every so often a pair of eyes catches the firelight and moves on. The horses will not settle."` | **Pass.** Clear. | — |
| `wild.json:40-46` (`unkept_village`) | Headman of `{settlement}` (conveyed) | Captain | Unkept village | `"The headman of {settlement} meets you on the road. The garrison left in spring, the woods have been coming closer ever since, and things come out of them at night."` | **Low (D1 Voice).** Great line; quoting the headman directly would give the frontier folk a voice. | `"The headman of {settlement} meets you on the road, cap twisted in his hands. \"The garrison left in spring, Captain. The woods are creeping in, and things come out at night.\""` |

---

## 14. `Data/events/world.json` (6 events)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `world.json:7-11` (`start_road`) | Narrator | Captain | Campaign start | `"The company is new. You are not. Before anyone handed you a captain's staff, you had already made a name for yourself somewhere. How?"` | **Pass.** Crisp, direct, strong opening. | — |
| `world.json:17-20` (`brigand_king`) | Narrator (conveying `{lord}`) | Captain | Brigand king rises | `"{lord} has gathered the outlaw bands of the country into one host and calls himself their king. Villages pay him or burn."` | **Pass.** Clear stakes (`"pay him or burn"`). | — |
| `world.json:26-32` (`pretender`) | `{lord}` (conveyed) | `{settlement}` / Captain | Pretender rises | `"{lord} says {settlement} was his grandfather's, and the rebels in the hills have given him a banner. Half the town wants to believe him."` | **Pass.** Clear political stakes. | — |
| `world.json:38-41` (`free_crown`) | Narrator | Captain | Captured town as free company | `"The gates are open and the keys are in your hand. Nobody holds your contract any more. You could give the town to the {realm}, or you could keep it for yourself."` | **Pass.** Clear, momentous fork. | — |
| `world.json:47-50` (`peace_offer`) | Envoy from `{lord}` (conveyed) | Captain | War peace offer | `"A rider under a white branch waits at the edge of the camp. {lord} is tired of the war, and you are the one he wants to end it with."` | **Pass.** Clear. | — |
| `world.json:56-60` (`bury_dead`) | Narrator | Captain | After heavy battle | `"The crows came down before the last of the wounded had been carried off. Too many men are lying in the open, and you know what happens to unburied dead where the Tide runs thick."` | **Pass.** Grounded in world lore (`Tide`). | — |

---

## 15. `Campaign/Events.cs`

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `Events.cs:264-283` (`Fill`) | Engine / Narrator | Player | Fallback role tokens | `"the town"`, `"a lord"`, `"brigands"`, `"the company"`, `"realm"`, `"your liege"`, `"the place"`, `"your companion"`, `"your rival"`, `"one of your men"`, `"his friend"`, `"the field"`, `"his village"` | **Pass.** Clean, grammatical fallbacks; `"your companion"` / `"one of your men"` prevent broken sentences. | — |
| `Events.cs:306, 312-314` (`ChoiceBlocked`) | UI / Engine | Player | Blocked choice reasons | `"NOT OPEN TO YOU"`, `"NEEDS {n:0} CROWNS"`, `"NEEDS {n:0} DAYS OF FOOD"`, `"NEEDS {n:0} HORSES"` | **Pass.** Direct, unambiguous. | — |
| `Events.cs:334-335` (`Choose`) | Engine | Player | Invalid event/choice | `"NO EVENT"`, `"NO SUCH CHOICE"` | **Pass.** Internal error strings. | — |

---

## 16. `Campaign/Quests.cs`

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `Quests.cs:27` (`RefreshElders`) | Village elders (board) | Captain | Clear wolf pack | `$"Drive off the {pack.Name} that take {v.Name}'s sheep."` | **Pass.** Direct, concrete. | — |
| `Quests.cs:29` (`RefreshElders`) | Village elders (board) | Captain | Clear goblins | `$"Drive off the {gob.Name} for {v.Name}."` | **Pass.** Direct. | — |
| `Quests.cs:33` (`RefreshElders`) | Village elders (board) | Captain | Rescue captive | `$"The {band.Name} took the headman's daughter from {v.Name}. Bring her home."` | **Pass.** Clear stakes and target. | — |
| `Quests.cs:36-37` (`RefreshElders`) | Village elders (board) | Captain | Grain chain (step 1 & 2) | `$"Fetch grain for {v.Name} from the market at {market.Name}."` -> `$"Bring {GrainDays} days of grain back to {v.Name}."` | **Pass.** Clear two-step chain; note `fetch` completes on arriving at `market`, then `bring` takes `GrainDays` food at `v`. | — |
| `Quests.cs:41` (`RefreshElders`) | Village elders (board) | Captain | Train militia | `$"Drill the militia of {v.Name} for {MilitiaHours} hours."` | **Low (Clarity).** Doesn't tell the player *how* (waiting/standing near the village for 12 hours). | `$"Stay by {v.Name} and drill its militia for {MilitiaHours} hours."` |
| `Quests.cs:49` (`MoreTownOffers`) | Town steward (board) | Captain | Escort caravan (offer) | `$"Escort a caravan out of {s.Name} to its market."` | **Medium (Direct & Clear).** Destination market is hidden until after you accept (`SetUp` line 77). Player cannot judge distance or war-zone risk before accepting. | Name the destination in the offer or note `"to a nearby market"` / pick destination up front. |
| `Quests.cs:54` (`MoreTownOffers`) | Town steward (board) | Captain | Deliver ransom | `$"Carry a ransom to {t.Name} and bring the captive's thanks."` | **Medium (Direct & Clear).** `"and bring the captive's thanks"` implies you must return to `s`, but `QuestDone` completes on arrival at `t`! | `$"Carry a ransom to {t.Name} and see the captive freed."` |
| `Quests.cs:68` (`SetUp`) | Log / Scout | Captain | Monster hunt accepted | `$"Quarry tracked: {QuarryHint(m)}"` | **Pass.** Clear. | — |
| `Quests.cs:72` (`SetUp`) | Steward / Engine | Captain | Caravan blocked | `"NO CARAVAN IS LEAVING"` | **Pass.** Clear. | — |
| `Quests.cs:77` (`SetUp`) | Steward / Contract | Captain | Escort accepted | `$"Escort the {car.Name} to {SettlementById(car.GoalSettlement).Name}."` | **Pass.** Clear once accepted. | — |
| `Quests.cs:111` (`QuestStepDone`) | Log | Captain | Next chain step | `$"Next: {next.Text}"` | **Pass.** Clear. | — |
| `Quests.cs:133` (`RelicQuest`) | Lord (giver) | Captain | Lost sword (ruin step) | `$"Find {giver.Name.Replace("Lord ", "")}'s father's sword in the {ruin.Name}."` | **High (Bug / Clunky Grammar).** `.Replace("Lord ", "")` fails on `Lady`, `Count`, `Duke`, `King`; double possessive (`X's father's sword`) is awkward. | Strip any title prefix cleanly and write: `$"Recover the sword of {name}'s father from the {ruin.Name}."` |
| `Quests.cs:136` (`RelicQuest`) | Lord (giver) | Captain | Lost sword (hermit step) | `$"Ask the {hermit.Name} where {giver.Name.Replace("Lord ", "")}'s father fell."` | **High (Bug / Grammar).** Same `.Replace("Lord ", "")` bug, plus `"the {hermit.Name}"` risks `"the The Hermit"` if `Name` includes `"The"`. | `$"Seek {hermit.Name} to learn where {name}'s father fell."` |

---

## 17. `Campaign/Errands.cs`

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `Errands.cs:14` (`ErrandList`) | UI / Companion | Captain | `scout` errand | `"RIDE AHEAD"` — `"The bands about you named, and two places worth a visit."` | **Low (Clarity).** `"two places worth a visit"` is slightly coy; `"Reveals two unseen sites"` is clearer. | `"The bands about you named, and two unseen places marked."` |
| `Errands.cs:15` (`ErrandList`) | UI / Companion | Captain | `buy` errand | `"BUY STORES"` — `"Eight days of food, bought where it is cheap."` | **Pass.** Clear (scales with `ErrandWorth`). | — |
| `Errands.cs:16` (`ErrandList`) | UI / Companion | Captain | `herbs` errand | `"GATHER HERBS"` — `"Poultices for ten days: wounds close half as fast again."` | **Pass.** Clear mechanical + fictional phrasing. | — |
| `Errands.cs:17` (`ErrandList`) | UI / Companion | Captain | `drill` errand | `"VISIT A DRILL YARD"` — `"Every man in your companies learns from it."` | **Low (Clarity).** `"learns from it"` is vague (means XP). | `"Every man in your companies gains drill experience."` |
| `Errands.cs:18` (`ErrandList`) | UI / Companion | Captain | `ledger` errand | `"CALL IN DEBTS"` — `"Coin owed you: more if you hold land."` | **Pass.** Clear. | — |
| `Errands.cs:19` (`ErrandList`) | UI / Companion | Captain | `recruit` errand | `"SPEAK FOR YOU IN A VILLAGE"` — `"Men from the nearest friendly village, if your companies have room."` | **Pass.** Clear condition (`"if your companies have room"`). | — |
| `Errands.cs:20` (`ErrandList`) | UI / Companion | Captain | `word` errand | `"CARRY WORD TO A LORD"` — `"The nearest lord who does not love you thinks better of you."` | **Low (Register).** `"does not love you"` feels slightly modern/arch. | `"The nearest cold lord thinks better of you."` |
| `Errands.cs:21` (`ErrandList`) | UI / Companion | Captain | `leave` errand | `"GO HOME A WHILE"` — `"A few days among their own people, and back in better heart."` | **Pass.** Clear. | — |
| `Errands.cs:34-40` (`CannotSend`) | UI / Engine | Captain | Errand blocked | `"WOUNDED"`, `"AWAY"`, `"NOT DURING A SIEGE"`, `"YOU HARDLY KNOW EACH OTHER YET"`, `"YOU DO NOT TRUST EACH OTHER YET"`, `"NEEDS {e.Cost} CROWNS"`, `"NO VILLAGE NEAR HAS MEN TO SPARE"`, `"NO LORD NEAR NEEDS WINNING"` | **Pass.** Direct, human, clear. | — |
| `Errands.cs:51, 71-104` (`Send`, `ErrandDaily`) | Log / Companion | Captain | Errand sent & return | `"{k.Name} rides out..."`, `"Near you: ..."`, `"The country is quiet."`, `"Marked: ..."`, `"{l.Name} heard him out, and thinks better of you."`, `"Rested, and glad of it."`, `"{k.Name} is back. {did}"` | **Pass.** Crisp, informative, zero fluff. | — |
| `Errands.cs:96, 99, 122, 206` (`Remember`) | Companion / Lord (memory) | Captain | Relationship memory | `"{k.Name} spoke well of you"`, `"you let me go home a while"`, `"you gave me {s.Name} to keep"`, `"you gave me what I wanted of life"` | **Pass.** Natural second-person memory lines. | — |
| `Errands.cs:114` (`CannotKeep`) | UI / Engine | Captain | Fief keeper blocked | `"NOT FIT FOR IT NOW"`, `"YOU MUST TRUST EACH OTHER FIRST"`, `"YOU HAVE NO FIEF WITHOUT A KEEPER"` | **Pass.** Clear. | — |
| `Errands.cs:154-163` (`AmbitionText`) | Companion (ambition) | Captain | Companion ambitions | `"land to hold from you"`, `"a division to lead, and the name of a captain"`, `"to be the best at the trade, and teach one who will be better"`, `"to go home one day with honour"`, `"to be made a knight"`, `"enough coin never to ask a man for any"` | **Pass.** Distinct, characterful, concrete. | — |
| `Errands.cs:166-175` (`CannotFulfil`) | UI / Engine | Captain | Ambition blocked | `"NOT TOLD YOU YET"`, `"GRANTED"`, `"MUST LEAD A DIVISION IN {CommandMet} BATTLES..."`, `"LEVEL {MasteryLevel} FIRST"`, `"NEEDS A STUDENT"`, `"{HomeBattles} BATTLES WITH YOU FIRST..."`, `"YOU HAVE NOBODY ELSE"`, `"THE SHARE IS {WealthShare} CROWNS"` | **Low (Clarity).** `"YOU HAVE NOBODY ELSE"` (for `"home"`) doesn't explain why having only 1 companion bars letting them go home. | `"NEEDS ANOTHER COMPANION TO STAY WITH YOU"` |
| `Errands.cs:187-194, 220` (`Fulfil`, `GoHome`) | Log | Captain | Ambition fulfilled | `"You name {k.Name} a captain before the whole company."`, `"{k.Name} opens a school among the tents..."`, `"You pay {k.Name} a full share: {WealthShare} crowns."`, `"{k.Name} hangs up the {calling} and goes home to {home.Name}. The village will speak well of you."` | **Pass.** Clear, earned payoffs. | — |

---

## 18. `Campaign/Career.cs`

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `Career.cs:45-53` (`Ladder`) | UI / Chronicle | Player | Rank ladder | `"FULL REALM PAY (85%), HALF-PRICE RECRUITS, A PERK"`, `"A HALL FOR THE COMPANY, WARS, GUARD 25"` | **Medium (Contradiction / Shorthand).** `"FULL REALM PAY (85%)"` contradicts itself (is it full or 85%?). `"GUARD 25"` is raw stat shorthand. | `"HIGHER REALM PAY (85%), HALF-PRICE RECRUITS, A PERK"` / `"A HALL FOR THE COMPANY, WARS, A GUARD OF 25"` |
| `Career.cs:80-105` (`NextRank`) | UI / Chronicle | Player | Next rank needs | `"SIGN WITH A REALM AND PROVE YOURSELF..."`, `"WIN THE COUNCIL'S VOTE, OR DECLARE INDEPENDENCE FROM A TOWN YOU HOLD"`, `"HOLD {Pct(WinShare)} OF THE PROVINCES..."` | **Pass.** Direct, clear. | — |
| `Career.cs:117-123` (`CanSwearFealty`) | UI / Engine | Player | Fealty blocked | `"SIGN WITH A REALM FIRST"`, `"YOU HAVE ALREADY SWORN"`, `"EARN SWORN SWORD FIRST..."`, `"NEEDS {VassalRenown:0} RENOWN..."`, `"THE REALM HAS NO RULER TO SWEAR TO"`, `"{ruler.Name} DOES NOT TRUST YOU..."` | **Pass.** Clear. | — |
| `Career.cs:135-136, 149-150` (`SwearFealty`, `LeaveRealm`) | Ruler / Log | Captain | Fealty & oathbreaking | `"you swore fealty to me"`, `"You swear fealty to {ruler.Name}..."`, `"you broke your oath to me"`, `"You renounce your oath to {ruler.Name}."` | **Pass.** Clear. | — |
| `Career.cs:284-298, 336, 365, 395-396` (`Council`) | Realm Council | Captain / Realm | Council beats & log | `"The host is to march on {obj.Name}."`, `"Nothing of note is decided."`, `"{seat.Name} is granted to you."`, `"You are elected marshal of the realm."`, `"The council votes for war on the {FactionNames[target]}..."` | **Pass.** Formal, clear, unambiguous. | — |
| `Career.cs:328, 335, 364, 528, 539, 568` (`Remember`) | Lords / Liege (memory) | Captain / Liege | Council & rebellion | `"the council passed me over"`, `"you won me land"`, `"you won me the staff"`, `"you rebelled against me"`, `"you rebelled against our liege"`, `"you gave me a realm worth serving"` | **Pass.** Sharp, characterful. | — |
| `Career.cs:434-436, 446-448, 459-461, 481-484, 587-589` | UI / Engine | Player | Action rejections | `"ONLY THE MARSHAL NAMES THE OBJECTIVE"`, `"A KING DECLARES WAR HIMSELF"`, `"YOU NEED A TOWN FOR A CAPITAL"`, `"ONLY A FREE COMPANY CLAIMS A CROWN THIS WAY"` | **Pass.** Clear. | — |
| `Career.cs:541` (`FoundRealm`) | Log | Captain | Independence declared | `$"You declare the {realm.Name}, free of the {FactionNames[old]}. {(followers.Count > 0 ? string.Join(", ", followers) + " ride with you." : "No lord follows you yet.")}"` | **Pass.** Strong, clear. | — |
| `Career.cs:599` (`BeatText[SwornSword]`) | Career Beat | Captain | Reaching Sworn Sword | `"A MONTH IN ONE REALM'S PAY. ITS VILLAGES' RECRUITS NOW COST YOU HALF, AND YOU MAY CHOOSE ONE PERK FREE (K)."` | **High (Continuity / Number Mismatch).** `SwornDays = 14` (a fortnight), NOT a month! (`Ladder` line 48 says `14 DAYS`). | `"A FORTNIGHT IN ONE REALM'S PAY. ITS VILLAGES' RECRUITS NOW COST YOU HALF, AND YOU MAY CHOOSE ONE PERK FREE (K)."` |
| `Career.cs:600-603` (`BeatText` Vassal–King) | Career Beat | Captain | Reaching Vassal, Lord, Marshal, King | `"YOU HAVE KNELT AND RISEN A VASSAL..."`, `"TWO FIEFS AND A NAME THE REALM KNOWS..."`, `"THE REALM'S HOSTS ARE YOURS TO LEAD..."`, `"YOU RULE IN YOUR OWN NAME..."` | **Pass.** Dignified, clear, and explains unlocked mechanics. | — |
| `Career.cs:626-636` (`CheckEnd`) | Career Beat / End | Captain | Victory & defeat | `"THE WAR IS WON"` / `$"THE {FactionNames[f].ToUpperInvariant()} HAS FALLEN: YOU HOLD NO TOWN OR CASTLE."` | **Pass.** Clear, triumphant / stark. | — |

---

## 19. `MapScreen.Event.cs` & `MapScreen.Quests.cs`

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `MapScreen.Event.cs:27-51` (`EventFaces`) | UI Wiring | Player | Portrait framing | Left: `pe.Soldier` or `pe.Lord`; Right: `pe.Other` or `pe.Companion`. Short name tag shown when both faces present. | **Pass.** Clean visual speaker/addressee wiring; note events with only `site`/`band`/`settlement` show no face. | — |
| `MapScreen.Event.cs:148` (`ChoiceRow`) | UI | Player | Skill check label | `$"TESTS {c.Check}"` | **Pass.** Clear. | — |
| `MapScreen.Event.cs:195-200` (`OutcomePage`) | UI | Player | Roll result tag | `"A GREAT SUCCESS"`, `"SUCCESS"`, `"DISASTER"`, `"FAILURE"` | **Pass.** Clear. | — |
| `MapScreen.Event.cs:220-222` (`OutcomePage`) | UI / Narrator | Player | Follow-up indicator | `"This is not the end of it."` / `"CONTINUE"` | **Pass.** Effective, restrained hook for queued follow-ups. | — |
| `MapScreen.Quests.cs:27-29` (`QuestsPanel`) | UI | Player | Empty quest tabs | `"YOU HOLD NO QUESTS. A TOWN'S STEWARD, A VILLAGE'S ELDERS AND THE LORDS YOU TALK TO HAVE WORK."`, `"NO OFFERS YET..."`, `"NOTHING FINISHED YET."` | **Pass.** Clear, directs player where to find work. | — |
| `MapScreen.Quests.cs:54-55, 60, 67` (`QuestRow`) | UI | Player | Hover hints | `"WALK AWAY FROM THIS JOB (-4 RENOWN; ANY ADVANCE RETURNED)."`, `"ON THE MAP'S CORNER. CLICK TO TAKE IT OFF."`, `"PUT THIS QUEST IN THE MAP'S CORNER."`, `$"LOOK AT {q.Where.ToUpperInvariant()} ON THE MAP."` | **Pass.** Direct, clear, tells exact penalty (`-4 RENOWN`). | — |
| `MapScreen.Quests.cs:91-94` (`QuestRow`) | UI | Player | Subtitle metadata | `" . RETURN TO ..."`, `" . RETURN TO ANY TOWN"`, `" . AT ..."`, `"C ADVANCE PAID"`, `" . MORE TO DO AFTER"` | **Pass.** Concise, scannable. | — |
