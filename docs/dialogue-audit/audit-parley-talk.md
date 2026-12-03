# Ironfield Parley, Lord Talk, Audience & Negotiation Dialogue Audit

**Scope:** Read-only audit of `Data/dialogue/parley.json`, `Data/talk.json`, `Campaign/Talk.cs`, `Campaign/Dialogue.cs`, `Campaign/Audience.cs`, `Campaign/Negotiation.cs`, `MapScreen.Talk.cs`, `MapScreen.Audience.Hall.cs`, `MapScreen.Encounter.cs`, and `MapScreen.Dialogs.cs`.  
**Criteria:** Every spoken line must be **direct and clear** (unambiguous intent, no muddy metaphors, clear speaker and addressee), voice-differentiated across tempers/cultures/breeds, free of exposition dumps or AI-tell phrasing, and consistent with underlying mechanics and pronoun/placeholder wiring.

---

## Executive Summary

- **Total Spoken / Choice Lines Audited:** **470**
  - `Data/dialogue/parley.json`: **173** lines (79 NPC/narrator node lines, 17 Sergeant interjections, 77 player choice labels across 26 scenes)
  - `Data/talk.json`: **231** lines (151 lord talk lines, 44 camp soldier lines, 36 battle bark lines)
  - `Campaign/Audience.cs`: **41** lines (30 `Spoken` topic lines, 7 `Pleas`, 4 `Sub` menu openers)
  - `Campaign/Talk.cs`: **25** hardcoded spoken/reaction lines (7 `CaptiveGreeting`, 16 `OriginReaction`, 2 `Court` outcomes) *(plus 3 uppercase steward notices in `SettlementWelcome`, dynamic `WarNews`/`LordsNews`, and `Negotiation.cs` system messages documented in the Wiring section)*
- **Pass vs. Flagged:**
  - **Pass:** **433** (92.1%) — Most lines are sharp, economical, medieval-grounded, and well-differentiated by temper and breed.
  - **Flagged:** **37** (7.9%) — **12 High-Severity** (broken mechanics, broken grammar/placeholders, wrong addressee, or gender bugs), **15 Medium-Severity** (male-defaulted captain/suitor pronouns, muddy idioms, or UI/stage-direction voice), **10 Low-Severity** (minor register slips, em-dash tells, or mild redundancy).

### Top Systemic Issues

1. **Male-Defaulted Captain & Female-Defaulted Suitor Pronouns (`parley.json`, `talk.json`, `Talk.cs`):**
   `Campaign.Captain.Female` can be true, and `Suitor(ch)` explicitly supports a female captain courting a male suitor (`ch.Female != Captain.Female`). However, at least **10 spoken lines** hardcode the player as `"a man"` / `"his"` (`parley_bandit_highwaymen`, `parley_bandit_reivers`, `lord_court`, `lord_court_ambitious`, `talk.json` L8/17/149, `Talk.cs` L199/209), `{you}` never resolves to `"my lady"`, and marriage/courting text (`talk.json` L159, `Talk.cs` L286-288, L550-553, L566-567) hardcodes `"her"` / `"She"` / `"daughter"`.
2. **Broken Placeholder / Grammar & Mechanics Mismatches (`parley.json`, `talk.json`, `Dialogue.cs`):**
   - `parley_hostile_reckless` (`duel_reckless`) uses `"Let's see what {you} has."` — `{you}` expands to `"captain"` (missing `"the"`) or `"my lord"`.
   - `parley_bandit_highwaymen` (`haggle_ok`) uses `"{realm} had riders there at noon"`, which resolves to `"my people"` for factionless bandits (`Faction == -1`).
   - `parley_caravan` (`caravan_toll`) says the caravan pays `"fifty crowns"`, but `Dialogue.cs` only deducts `goldCost` and has no `goldGain` — the player receives 0 crowns.
   - `talk.json` `ride` lines (L93, L95, L96) say **"three days"**, contradicting `Talk.cs` L61 (`"ride and fight beside you for seven days"`).
   - `talk.json` `hand` lines (L157, L158) put a comma before `{other}` (`"Welcome to {house}, {other}"`), producing `"Welcome to House X, The dowry is 200 crowns."`
3. **Addressee & Channel Confusion (`Audience.cs`, `parley.json`):**
   - `Audience.cs` `["free"]` says `"Give {him} {his} sword..."` (3rd person, as if speaking to a guard) followed by `"Go home."` (2nd person, speaking to the prisoner).
   - `Audience.cs` `Pleas[""]` is `"Ask it plainly."` (a UI stage direction) inside a list of first-person spoken pleas.
   - `parley_monster` (generic beasts) puts 3rd-person narrator prose (`"The wild host blocks the track..."`) inside the NPC speaker box.
4. **Occasional Muddy Idioms & Register Slips (`Audience.cs`, `parley.json`, `talk.json`):**
   - `Audience.cs` `["esquires"]`: `"Your young kinsmen want a war. Give them mine."` (ambiguous pronoun reference).
   - `Audience.cs` `Pleas["fear"]`: `"Look at my men, and think about the winter."` (obscure threat).
   - `parley_bandit_highwaymen` (`pay_full`): `"values his paint"` (anachronistic/unclear idiom).

### Highest-Priority Fixes

1. **Fix `parley_caravan` toll reward** (wire a `goldGain: 50` or remove the 50-crown claim) and **fix `ride` duration** in `talk.json` L93/95/96 (`"three days"` -> `"seven days"`).
2. **Fix broken placeholders & grammar:** `parley_hostile_reckless` (`{you} has`), `parley_bandit_highwaymen` (`{realm}` on a bandit), and `talk.json` L157-158 (`Welcome to {house}. {other}`).
3. **Fix addressee & UI-voice lines in `Audience.cs`:** `["free"]`, `["esquires"]`, `Pleas[""]`, and `Pleas["fear"]`.
4. **Add `{man/woman}` or neutral phrasing** across `parley.json`, `talk.json`, and `Talk.cs` for `Captain.Female` and male suitors.

---

## 1. Pre-Battle Parley (`Data/dialogue/parley.json`, `context: "parley"`)

### 1.1 Hostile Lords (`parley_grudge`, `parley_hostile`, and Temper Variants)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `parley.json:13` | Hostile Lord (grudge) | Player Captain | `parley_grudge.open` | `I know your face, {you}. My kin still ask why I let you ride off last time. Don't waste breath asking for terms.` | **Pass.** Direct, personal stakes, establishes grudge immediately. | — |
| `parley.json:16` | Player's Sergeant | Player Captain | `parley_grudge.open` interject | `{His} household men want this fight, captain. The levies behind them are looking at the horses.` | **Pass.** Tactical subtext (levies are shaky), informs Blunt check. | — |
| `parley.json:21` | Player Captain | Hostile Lord | `parley_grudge.open` (Bold) | `Keep the companies out of it. Step clear and settle it with me.` | **Pass.** Clear duel challenge. | — |
| `parley.json:27` | Player Captain | Hostile Lord | `parley_grudge.open` (Blunt) | `Half your line is looking for the road. Call it off before they break.` | **Pass.** Direct intimidation tied to sergeant's read. | — |
| `parley.json:36` | Player Captain | Hostile Lord | `parley_grudge.open` (Honourable, Merciful) | `Your dead earned their ground last time. Let us pass and save the living.` | **Pass.** Strong Merciful voice. | — |
| `parley.json:43` | Player Captain | Hostile Lord | `parley_grudge.open` (Sly) | `Two hundred and fifty crowns for your dead's kin. Take it and let us by.` | **Pass.** Clear blood-price offer. | — |
| `parley.json:51` | Hostile Lord (grudge) | Player Captain | `parley_grudge.duel_accept` | `About time. Step clear of your shields, {you}. My men can watch me square the tally.` | **Pass.** Crisp, fierce. | — |
| `parley.json:54` | Player's Sergeant | Player Captain | `parley_grudge.duel_accept` interject | `{He} is guarding {his} right ribs, captain. Keep {him} turning to {his} left.` | **Pass.** Concrete tactical tell. | — |
| `parley.json:59` | Player Captain | Hostile Lord (UI action) | `parley_grudge.duel_accept` (Bold) | `Draw and meet {him}.` | **Pass.** Clear action label. | — |
| `parley.json:64` | Player Captain | Hostile Lord (UI action) | `parley_grudge.duel_accept` (Blunt) | `Not today. Back to the companies.` | **Pass.** Direct refusal. | — |
| `parley.json:72` | Hostile Lord (grudge) | Player Captain | `parley_grudge.yield_reply` | `They'll hold for {realm} long enough to bury yours. Done talking, {you}. Sound the horn.` | **Pass.** Sharp retort. | — |
| `parley.json:76` | Player Captain | Own Men (UI action) | `parley_grudge.yield_reply` | `Back to the line.` | **Pass.** | — |
| `parley.json:83` | Hostile Lord (grudge) | Player Captain | `parley_grudge.honour_reply` | `They didn't break. I'll give you that much for saying it, {you}. Take the road. This settles nothing.` | **Pass.** Great subtext: grudging respect, unfinished business. | — |
| `parley.json:87` | Player Captain | Hostile Lord | `parley_grudge.honour_reply` | `We'll keep moving.` | **Pass.** | — |
| `parley.json:95` | Hostile Lord (grudge) | Player Captain | `parley_grudge.bribe_reply` | `Blood-silver spends sour, {you}, but widows still eat. Leave the purse in the grass and get out of my sight.` | **Pass.** Vivid, bitter, clear. | — |
| `parley.json:99` | Player Captain | (UI action) | `parley_grudge.bribe_reply` | `Drop the 250 crowns and pull out.` | **Pass.** | — |
| `parley.json:107` | Hostile Lord (grudge) | Player Captain | `parley_grudge.grudge_standdown` | `You've got an eye for shaky levies, {you}. Take the road before I change my mind.` | **Pass.** | — |
| `parley.json:111` | Player Captain | (UI action) | `parley_grudge.grudge_standdown` | `Pull the column past.` | **Pass.** | — |
| `parley.json:127` | Hostile Lord | Player Captain | `parley_hostile.open` | `My men have been standing in their harness since dawn, {you}. {realm} wants your head, so speak fast.` | **Flagged (Low — Grammar).** If `Faction == -1` (unlikely for lord, but possible), `{realm}` = `"my people"` + `"wants"`; if `Faction` is `"The Brevon"`, `"The Brevon wants your head"` works. Otherwise strong. | `My men have been standing in their harness since dawn, {you}. You're an enemy of {realm}, so speak fast.` |
| `parley.json:130` | Player's Sergeant | Player Captain | `parley_hostile.open` interject | `{He} keeps looking past us at the pack mules, captain. {He}'d rather take coin than casualties.` | **Pass.** Clear behavioural tell. | — |
| `parley.json:135` | Player Captain | Hostile Lord | `parley_hostile.open` (Bold) | `No need to spend two companies. Fight me yourself.` | **Pass.** | — |
| `parley.json:141` | Player Captain | Hostile Lord | `parley_hostile.open` (Honourable) | `Neither of us gains from a butcher's bill today. Let us pass.` | **Pass.** | — |
| `parley.json:150` | Player Captain | Hostile Lord | `parley_hostile.open` (Sly) | `One hundred and fifty crowns says your scouts missed us.` | **Pass.** Clever subtext. | — |
| `parley.json:156` | Player Captain | Hostile Lord | `parley_hostile.open` (Blunt, Ruthless) | `Remember my name on the road. Stand aside or bleed.` | **Pass.** | — |
| `parley.json:164` | Hostile Lord | Player Captain | `parley_hostile.duel_open` | `Cheaper than paying blood-money to the widows, I suppose. Come out here, {you}.` | **Pass.** | — |
| `parley.json:168` | Player Captain | (UI action) | `parley_hostile.duel_open` | `Meet {him} between the lines.` | **Pass.** | — |
| `parley.json:173` | Player Captain | Own Men | `parley_hostile.duel_open` | `Forget it. Let the companies settle it.` | **Pass.** | — |
| `parley.json:181` | Hostile Lord | Player Captain | `parley_hostile.pass_reply` | `I'd take a quiet road too, {you}, but I don't write {realm}'s writs. Form your men.` | **Pass.** | — |
| `parley.json:185` | Player Captain | Hostile Lord | `parley_hostile.pass_reply` | `Then we'll cut our way through.` | **Pass.** | — |
| `parley.json:192` | Hostile Lord | Player Captain | `parley_hostile.coin_reply` | `Fog's thick on the ridge anyway. Roll your banners and keep off the high road, {you}. We never saw you.` | **Pass.** Great bribery subtext. | — |
| `parley.json:196` | Player Captain | (UI action) | `parley_hostile.coin_reply` | `Pay the 150 crowns and march.` | **Pass.** | — |
| `parley.json:204` | Hostile Lord | Player Captain | `parley_hostile.charm_pass` | `Fair words, {you}, and {realm} has bigger fires to put out than yours. Move along.` | **Pass.** | — |
| `parley.json:208` | Player Captain | (UI action) | `parley_hostile.charm_pass` | `Ride on.` | **Pass.** | — |
| `parley.json:216` | Hostile Lord | Player Captain | `parley_hostile.ruthless_scare` | `I know what you did to the last company that stood in your way, {you}. Take the road.` | **Pass.** | — |
| `parley.json:220` | Player Captain | (UI action) | `parley_hostile.ruthless_scare` | `Clear the track.` | **Pass.** | — |
| `parley.json:237` | Greedy Lord | Player Captain | `parley_hostile_greedy.open` | `Every dead horse out here comes out of my rents, {you}. Tell me what your passage is worth before I blow the horn.` | **Pass.** Distinct Greedy voice. | — |
| `parley.json:240` | Player's Sergeant | Player Captain | `parley_hostile_greedy.open` interject | `{He}'s counting our wagons, captain. Silver will buy this road faster than steel.` | **Pass.** | — |
| `parley.json:245` | Player Captain | Greedy Lord | `parley_hostile_greedy.open` (Sly) | `Two hundred crowns, clean stamp, and we take the lower track.` | **Pass.** | — |
| `parley.json:251` | Player Captain | Greedy Lord | `parley_hostile_greedy.open` (Bold) | `You want my coin, come take it off my belt yourself.` | **Pass.** | — |
| `parley.json:257` | Player Captain | Greedy Lord | `parley_hostile_greedy.open` (Honourable) | `Your baggage train's light on oats. Take 80 crowns instead of a fight.` | **Pass.** Good Stewardship angle. | — |
| `parley.json:266` | Player Captain | Greedy Lord | `parley_hostile_greedy.open` (Blunt) | `You won't get a penny. Form up.` | **Pass.** | — |
| `parley.json:273` | Greedy Lord | Player Captain | `parley_hostile_greedy.toll_taken` | `Now there's a captain who understands ledger-work. Toss the purse and keep your men off the orchards.` | **Pass.** | — |
| `parley.json:277` | Player Captain | (UI action) | `parley_hostile_greedy.toll_taken` | `Pay 200 crowns and ride clear.` | **Pass.** | — |
| `parley.json:285` | Greedy Lord | Player Captain | `parley_hostile_greedy.duel_greedy` | `If it keeps my retainers intact, I'll strip your purse myself. Step forward, {you}.` | **Pass.** | — |
| `parley.json:289` | Player Captain | (UI action) | `parley_hostile_greedy.duel_greedy` | `Step out and draw.` | **Pass.** | — |
| `parley.json:294` | Player Captain | (UI action) | `parley_hostile_greedy.duel_greedy` | `Back to the lines.` | **Pass.** | — |
| `parley.json:302` | Greedy Lord | Player Captain | `parley_hostile_greedy.no_free_pass` | `Goodwill doesn't shoe a warhorse, {you}. If you're empty-handed, draw your steel.` | **Pass.** | — |
| `parley.json:306` | Player Captain | (UI action) | `parley_hostile_greedy.no_free_pass` | `Back to the lines.` | **Pass.** | — |
| `parley.json:313` | Greedy Lord | Player Captain | `parley_hostile_greedy.steward_deal` | `You've a clerk's eye for forage, {you}. Eighty crowns and a clear track, then.` | **Pass.** | — |
| `parley.json:317` | Player Captain | (UI action) | `parley_hostile_greedy.steward_deal` | `Pay 80 crowns and pass.` | **Pass.** | — |
| `parley.json:335` | Reckless Lord | Player Captain | `parley_hostile_reckless.open` | `We rode three leagues through mud just to catch you, {you}. Don't tell me you came out here to beg.` | **Pass.** Strong Reckless voice. | — |
| `parley.json:338` | Player's Sergeant | Player Captain | `parley_hostile_reckless.open` interject | `{He}'s spoiling for a scrap, captain. Talk won't cool {him} down, only steel or a dare.` | **Pass.** | — |
| `parley.json:343` | Player Captain | Reckless Lord | `parley_hostile_reckless.open` (Bold) | `Two banners watching, just you and me. Unless you'd rather hide behind your pikes.` | **Pass.** | — |
| `parley.json:349` | Player Captain | Reckless Lord | `parley_hostile_reckless.open` (Blunt) | `Save your breath and bring your horse.` | **Pass.** | — |
| `parley.json:354` | Player Captain | Reckless Lord | `parley_hostile_reckless.open` (Honourable) | `Your men marched hard. Give them a clean road instead of a ditch.` | **Pass.** | — |
| `parley.json:362` | Reckless Lord | Own Men & Player | `parley_hostile_reckless.duel_reckless` | `That's the first honest word I've heard all week. Clear a ring, lads. Let's see what {you} has.` | **Flagged (High — Broken Grammar).** `{you}` expands to `"captain"` or `"my lord"`, yielding `"Let's see what captain has."` (missing article) or 3rd-person `"my lord"`. | `That's the first honest word I've heard all week. Clear a ring, lads. Let's see what you're made of, {you}.` |
| `parley.json:366` | Player Captain | (UI action) | `parley_hostile_reckless.duel_reckless` | `Meet {him} in the ring.` | **Pass.** | — |
| `parley.json:371` | Player Captain | Own Men | `parley_hostile_reckless.duel_reckless` | `Changed my mind. Sound the charge.` | **Pass.** | — |
| `parley.json:379` | Reckless Lord | Player Captain | `parley_hostile_reckless.reckless_scoff` | `They didn't enlist to keep their boots dry, {you}. Back to your banner.` | **Pass.** | — |
| `parley.json:383` | Player Captain | (UI action) | `parley_hostile_reckless.reckless_scoff` | `Back to the line.` | **Pass.** | — |
| `parley.json:400` | Cautious Lord | Player Captain | `parley_hostile_cautious.open` | `Keep your scouts where I can see them, {you}. I've got the ridge and you've got wet boots. What are you offering?` | **Pass.** Grounded, tactical Cautious voice. | — |
| `parley.json:403` | Player's Sergeant | Player Captain | `parley_hostile_cautious.open` interject | `{He} hasn't committed {his} reserve yet, captain. {He} doesn't want a pitched fight if a cheaper way out exists.` | **Pass.** | — |
| `parley.json:408` | Player Captain | Cautious Lord | `parley_hostile_cautious.open` (Honourable) | `Give us the ford and we'll stay clear of {house}'s villages.` | **Pass.** | — |
| `parley.json:414` | Player Captain | Cautious Lord | `parley_hostile_cautious.open` (Sly) | `One hundred crowns for a quiet evening and no broken pikes.` | **Pass.** | — |
| `parley.json:420` | Player Captain | Cautious Lord | `parley_hostile_cautious.open` (Bold) | `Come down off that ridge and settle it blade to blade.` | **Pass.** | — |
| `parley.json:426` | Player Captain | Cautious Lord | `parley_hostile_cautious.open` (Blunt) | `Keep the ridge. We're coming up.` | **Pass.** | — |
| `parley.json:433` | Cautious Lord | Player Captain | `parley_hostile_cautious.cautious_truce` | `Fair enough. Keep your foragers off my barns and we'll let your column pass.` | **Pass.** | — |
| `parley.json:437` | Player Captain | Cautious Lord | `parley_hostile_cautious.cautious_truce` | `Agreed. Moving on.` | **Pass.** | — |
| `parley.json:445` | Cautious Lord | Player Captain | `parley_hostile_cautious.cautious_coin` | `Sensible. Drop the purse by the milestone and take the low road.` | **Pass.** | — |
| `parley.json:449` | Player Captain | (UI action) | `parley_hostile_cautious.cautious_coin` | `Pay 100 crowns and march.` | **Pass.** | — |
| `parley.json:457` | Cautious Lord | Player Captain | `parley_hostile_cautious.cautious_refuse` | `I don't gamble a company's command on a fencing match, {you}. Back to your line.` | **Pass.** | — |
| `parley.json:461` | Player Captain | (UI action) | `parley_hostile_cautious.cautious_refuse` | `Back to the lines.` | **Pass.** | — |
| `parley.json:478` | Honourable Lord | Player Captain | `parley_hostile_honourable.open` | `We meet under arms, {you}. I bear you no personal malice, but {realm} expects its borders held.` | **Pass.** Dignified, clear. | — |
| `parley.json:481` | Player's Sergeant | Player Captain | `parley_hostile_honourable.open` interject | `{He}'ll keep {his} word if we strike a clean bargain, captain. Don't try a cheap trick.` | **Pass.** | — |
| `parley.json:486` | Player Captain | Honourable Lord | `parley_hostile_honourable.open` (Honourable) | `Give us safe passage through the valley. You have my word we won't raid.` | **Pass.** | — |
| `parley.json:492` | Player Captain | Honourable Lord | `parley_hostile_honourable.open` (Bold) | `Spare both companies and meet me yourself before the banners.` | **Pass.** | — |
| `parley.json:498` | Player Captain | Honourable Lord | `parley_hostile_honourable.open` (Blunt) | `Then let the lines decide it cleanly.` | **Pass.** | — |
| `parley.json:505` | Honourable Lord | Player Captain | `parley_hostile_honourable.honour_pass` | `A captain's word still counts for something in {house}. Ride on, {you}, and keep your men disciplined.` | **Pass.** | — |
| `parley.json:509` | Player Captain | Honourable Lord | `parley_hostile_honourable.honour_pass` | `You have my word.` | **Pass.** | — |
| `parley.json:517` | Honourable Lord | Player Captain | `parley_hostile_honourable.honour_duel` | `So be it. Better one man's blood on the grass than fifty widows' tears. Step forward, {you}.` | **Pass.** | — |
| `parley.json:521` | Player Captain | (UI action) | `parley_hostile_honourable.honour_duel` | `Meet {him} cleanly.` | **Pass.** | — |
| `parley.json:526` | Player Captain | (UI action) | `parley_hostile_honourable.honour_duel` | `No. Back to the lines.` | **Pass.** | — |

### 1.2 Bandits (`highwaymen`, `poachers`, `reivers`, `corsairs`, `deserters`, `robbers`, generic)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `parley.json:543` | Highwayman Leader | Player Captain | `parley_bandit_highwaymen.open` | `Whoa there, captain. Nice horses you've got. Toll on this stretch of road is {price} crowns, payable before sunset.` | **Pass.** Clear, cocky road-agent voice. | — |
| `parley.json:546` | Player's Sergeant | Player Captain | `parley_bandit_highwaymen.open` interject | `They've got crossbows in the hedgerow, captain, but their front rank is light.` | **Pass.** | — |
| `parley.json:551` | Player Captain | Highwayman | `parley_bandit_highwaymen.open` (Sly) | `Half that, {halfprice} crowns, and you tell us which patrols are up ahead.` | **Pass.** | — |
| `parley.json:560` | Player Captain | Highwayman | `parley_bandit_highwaymen.open` (Honourable) | `Here is {price} crowns. Take it and let my column pass.` | **Pass.** | — |
| `parley.json:566` | Player Captain | Highwayman | `parley_bandit_highwaymen.open` (Bold) | `You're standing in my road. Step aside or get ridden down.` | **Pass.** | — |
| `parley.json:571` | Player Captain | Highwayman / Men | `parley_bandit_highwaymen.open` (Blunt) | `Talk's over. Draw steel.` | **Pass.** | — |
| `parley.json:578` | Highwayman Leader | Player Captain | `parley_bandit_highwaymen.haggle_ok` | `Sharp tongue for a soldier. Toss {halfprice} crowns in the ditch and watch the bridge two miles north — {realm} had riders there at noon.` | **Flagged (High — Broken Placeholder + Em-Dash).** Bandits have `Faction == -1`, so `{realm}` resolves to `"my people"` (`"my people had riders there at noon"`). Also uses an em-dash. | `Sharp tongue for a soldier. Toss {halfprice} crowns in the ditch and watch the bridge two miles north. Royal riders were there at noon.` |
| `parley.json:582` | Player Captain | (UI action) | `parley_bandit_highwaymen.haggle_ok` | `Pay {halfprice} crowns and ride on.` | **Pass.** | — |
| `parley.json:590` | Highwayman Leader | Player Captain | `parley_bandit_highwaymen.pay_full` | `Pleasure doing business with a captain who values his paint. Clear the road, lads.` | **Flagged (Medium — Muddy Idiom & Gender).** `"values his paint"` is an odd, unclear idiom for a medieval column, and assumes male (`his`). | `Pleasure doing business with a captain who values a quiet road. Clear out, lads.` |
| `parley.json:594` | Player Captain | (UI action) | `parley_bandit_highwaymen.pay_full` | `Pay {price} crowns and pass.` | **Pass.** | — |
| `parley.json:602` | Highwayman Leader | Player Captain | `parley_bandit_highwaymen.bluff_road` | `Big talk from a man with dusty boots. Let's see how fast those horses bleed!` | **Flagged (Medium — Gender).** Assumes `Captain` is male (`a man`). | `Big talk for someone with dusty boots. Let's see how fast those horses bleed!` |
| `parley.json:606` | Player Captain | (UI action) | `parley_bandit_highwaymen.bluff_road` | `Back to the line.` | **Pass.** | — |
| `parley.json:622` | Poacher Leader | Player Captain | `parley_bandit_poachers.open` | `Easy with the horses, captain. We were only tracking deer till your column walked into our bows. Drop {price} crowns for our trouble and we vanish.` | **Pass.** Distinct, wary woodsman voice. | — |
| `parley.json:625` | Player's Sergeant | Player Captain | `parley_bandit_poachers.open` interject | `They're woodsmen, captain. They don't want a shield wall, they just want a quick purse.` | **Pass.** | — |
| `parley.json:630` | Player Captain | Poacher | `parley_bandit_poachers.open` (Sly) | `Take {halfprice} crowns and keep your arrows pointed at the trees.` | **Pass.** | — |
| `parley.json:636` | Player Captain | Poacher | `parley_bandit_poachers.open` (Honourable) | `Here's {price} crowns. Go back to your snares.` | **Pass.** | — |
| `parley.json:642` | Player Captain | Poacher | `parley_bandit_poachers.open` (Blunt) | `Put the bows down or we'll hang you from those oaks.` | **Pass.** | — |
| `parley.json:649` | Poacher Leader | Player Captain | `parley_bandit_poachers.poach_half` | `Fair enough. Leave the coin by the stump and don't look back into the brush.` | **Pass.** | — |
| `parley.json:653` | Player Captain | (UI action) | `parley_bandit_poachers.poach_half` | `Drop {halfprice} crowns and march.` | **Pass.** | — |
| `parley.json:661` | Poacher Leader | Player Captain | `parley_bandit_poachers.poach_pay` | `Much obliged, captain. Safe road to you.` | **Pass.** | — |
| `parley.json:665` | Player Captain | (UI action) | `parley_bandit_poachers.poach_pay` | `Pay {price} crowns and pass.` | **Pass.** | — |
| `parley.json:682` | Reiver Leader | Player Captain | `parley_bandit_reivers.open` | `That's a fat baggage train for so few spears, southern captain. {price} crowns buys you the moor, or we take the mules too.` | **Flagged (Low — Assumption).** Calls the player `"southern captain"` even if the player's homeland is Northern/Steppe. | `That's a fat baggage train for so few spears, captain. {price} crowns buys you the moor, or we take the mules too.` |
| `parley.json:685` | Player's Sergeant | Player Captain | `parley_bandit_reivers.open` interject | `Border reivers, captain. They'll push if we look soft, or take silver if it's heavy enough.` | **Pass.** | — |
| `parley.json:690` | Player Captain | Reiver | `parley_bandit_reivers.open` (Bold) | `Step out from your ponies and try taking one mule yourself.` | **Pass.** | — |
| `parley.json:696` | Player Captain | Reiver | `parley_bandit_reivers.open` (Blunt) | `Look at my front rank's steel. Ride off while you still have horses.` | **Pass.** | — |
| `parley.json:704` | Player Captain | Reiver | `parley_bandit_reivers.open` (Sly) | `Take {price} crowns and go raid someone slower.` | **Pass.** | — |
| `parley.json:710` | Player Captain | Reiver | `parley_bandit_reivers.open` (Bold, Lionheart) | `I've broken better raiders than you. Clear the moor.` | **Pass.** | — |
| `parley.json:718` | Reiver Leader | Player Captain | `parley_bandit_reivers.reiver_dare` | `Ha! Finally a southron with teeth. Step out here, captain — winner keeps the road!` | **Flagged (Low — Assumption & Em-Dash).** `"southron"` assumes southern origin; em-dash. | `Ha! Finally a captain with teeth. Step out here, and winner keeps the road!` |
| `parley.json:722` | Player Captain | (UI action) | `parley_bandit_reivers.reiver_dare` | `Meet the reiver chief.` | **Pass.** | — |
| `parley.json:727` | Player Captain | (UI action) | `parley_bandit_reivers.reiver_dare` | `Back to the lines.` | **Pass.** | — |
| `parley.json:734` | Reiver Leader | Player Captain | `parley_bandit_reivers.reiver_pay` | `Smart man. Toss the silver and keep riding before my lads change their minds.` | **Flagged (Medium — Gender).** Assumes `Captain` is male (`Smart man`). | `Smart choice. Toss the silver and keep riding before my lads change their minds.` |
| `parley.json:738` | Player Captain | (UI action) | `parley_bandit_reivers.reiver_pay` | `Pay {price} crowns and ride on.` | **Pass.** | — |
| `parley.json:746` | Reiver Leader | Player Captain | `parley_bandit_reivers.reiver_fold` | `Easy, captain. Plenty of softer targets down the valley. We're riding.` | **Pass.** | — |
| `parley.json:750` | Player Captain | (UI action) | `parley_bandit_reivers.reiver_fold` | `Let them ride.` | **Pass.** | — |
| `parley.json:757` | Reiver Leader | Own Men | `parley_bandit_reivers.reiver_charge` | `Bright iron don't scare border men! Form up, lads!` | **Pass.** | — |
| `parley.json:761` | Player Captain | (UI action) | `parley_bandit_reivers.reiver_charge` | `Draw steel.` | **Pass.** | — |
| `parley.json:777` | Corsair Leader | Player Captain | `parley_bandit_corsairs.open` | `Far from the salt water, ain't we, captain? Tide's out, and our holds are empty. {price} crowns fills our casks and keeps your throats whole.` | **Pass.** Strong sea-raider voice. | — |
| `parley.json:780` | Player's Sergeant | Player Captain | `parley_bandit_corsairs.open` interject | `Sea-raiders on land, captain. Heavy axes, light on discipline.` | **Pass.** | — |
| `parley.json:785` | Player Captain | Corsair | `parley_bandit_corsairs.open` (Sly) | `Take {halfprice} crowns and buy your own ale at the next port.` | **Pass.** | — |
| `parley.json:791` | Player Captain | Corsair | `parley_bandit_corsairs.open` (Honourable) | `Here is {price} crowns. Take your crew back to the coast.` | **Pass.** | — |
| `parley.json:797` | Player Captain | Corsair | `parley_bandit_corsairs.open` (Blunt) | `You're out of your depth on dry land. Draw steel.` | **Pass.** | — |
| `parley.json:804` | Corsair Leader | Player Captain | `parley_bandit_corsairs.corsair_half` | `Half a cargo beats none when the wind's dead. Toss it over and clear the track.` | **Pass.** | — |
| `parley.json:808` | Player Captain | (UI action) | `parley_bandit_corsairs.corsair_half` | `Pay {halfprice} crowns and pass.` | **Pass.** | — |
| `parley.json:816` | Corsair Leader | Player Captain / Men | `parley_bandit_corsairs.corsair_pay` | `Fair winds to you, captain. Weigh anchor, lads!` | **Pass.** | — |
| `parley.json:820` | Player Captain | (UI action) | `parley_bandit_corsairs.corsair_pay` | `Pay {price} crowns and move on.` | **Pass.** | — |
| `parley.json:837` | Deserter Leader | Player Captain | `parley_bandit_deserters.open` | `Another captain with shiny spurs and unpaid boys behind him. Our old lord owed us six months' coin. You're paying {price} crowns of it.` | **Pass.** Bitter, grounded regular-soldier voice. | — |
| `parley.json:840` | Player's Sergeant | Player Captain | `parley_bandit_deserters.open` interject | `Old regulars, captain. They know how to lock shields, but they're sick of dying for nothing.` | **Pass.** | — |
| `parley.json:845` | Player Captain | Deserter | `parley_bandit_deserters.open` (Honourable) | `You know a disciplined line when you see one. Take {halfprice} crowns and go.` | **Pass.** | — |
| `parley.json:854` | Player Captain | Deserter | `parley_bandit_deserters.open` (Sly) | `Here's {price} crowns. Drink to the captains who don't pay.` | **Pass.** | — |
| `parley.json:860` | Player Captain | Deserter | `parley_bandit_deserters.open` (Blunt) | `I don't pay deserters. Form ranks!` | **Pass.** | — |
| `parley.json:867` | Deserter Leader | Player Captain | `parley_bandit_deserters.deserter_half` | `Least you don't talk down to us like the lords do. Toss the purse and keep your lads fed.` | **Pass.** | — |
| `parley.json:871` | Player Captain | (UI action) | `parley_bandit_deserters.deserter_half` | `Pay {halfprice} crowns and march.` | **Pass.** | — |
| `parley.json:879` | Deserter Leader | Player Captain | `parley_bandit_deserters.deserter_pay` | `Coin's coin. Move your column along before we remember how much we hate officers.` | **Pass.** | — |
| `parley.json:883` | Player Captain | (UI action) | `parley_bandit_deserters.deserter_pay` | `Pay {price} crowns and pass.` | **Pass.** | — |
| `parley.json:891` | Deserter Leader | Player Captain | `parley_bandit_deserters.deserter_angry` | `Don't talk discipline to men who bled for nothing! Full toll or steel!` | **Pass.** | — |
| `parley.json:895` | Player Captain | (UI action) | `parley_bandit_deserters.deserter_angry` | `Back to the lines.` | **Pass.** | — |
| `parley.json:911` | Robber Leader | Player Captain | `parley_bandit_robbers.open` | `Halt! Purses on the grass, swords after. {price} crowns and nobody gets poked today.` | **Pass.** | — |
| `parley.json:914` | Player's Sergeant | Player Captain | `parley_bandit_robbers.open` interject | `Half of them are carrying clubs and rusted bills, captain. They're loud, not brave.` | **Pass.** | — |
| `parley.json:919` | Player Captain | Robber | `parley_bandit_robbers.open` (Sly) | `Take {halfprice} crowns and get out of our sight.` | **Pass.** | — |
| `parley.json:925` | Player Captain | Robber | `parley_bandit_robbers.open` (Honourable) | `Here's {price} crowns. Buy yourselves boots.` | **Pass.** | — |
| `parley.json:931` | Player Captain | Robber | `parley_bandit_robbers.open` (Blunt) | `Come try taking our purses.` | **Pass.** | — |
| `parley.json:938` | Robber Leader | Player Captain / Men | `parley_bandit_robbers.robber_half` | `Right, hand it over quick! Back in the ditch, lads!` | **Pass.** | — |
| `parley.json:942` | Player Captain | (UI action) | `parley_bandit_robbers.robber_half` | `Pay {halfprice} crowns and pass.` | **Pass.** | — |
| `parley.json:950` | Robber Leader | Player Captain | `parley_bandit_robbers.robber_pay` | `Proper gentleman, you are. Safe travels, captain!` | **Flagged (Medium — Gender).** Assumes male (`Proper gentleman`). | `Generous sort, you are. Safe travels, captain!` |
| `parley.json:954` | Player Captain | (UI action) | `parley_bandit_robbers.robber_pay` | `Pay {price} crowns and ride on.` | **Pass.** | — |
| `parley.json:970` | Bandit Leader | Player Captain | `parley_bandit.open` | `We counted your men twice, captain. Road toll is {price} crowns if you want to keep your wagons intact.` | **Pass.** | — |
| `parley.json:973` | Player's Sergeant | Player Captain | `parley_bandit.open` interject | `Rough lot, captain. Coin buys them off, or steel clears them out.` | **Pass.** | — |
| `parley.json:978` | Player Captain | Bandit | `parley_bandit.open` (Sly) | `Half, {halfprice} crowns, and you let us by.` | **Pass.** | — |
| `parley.json:987` | Player Captain | Bandit | `parley_bandit.open` (Honourable) | `Take {price} crowns and clear the road.` | **Pass.** | — |
| `parley.json:993` | Player Captain | Bandit | `parley_bandit.open` (Blunt) | `Not a copper. Draw steel.` | **Pass.** | — |
| `parley.json:1000` | Bandit Leader | Player Captain | `parley_bandit.bandit_half` | `Keep it moving, then. Leave the silver on the stone.` | **Pass.** | — |
| `parley.json:1004` | Player Captain | (UI action) | `parley_bandit.bandit_half` | `Pay {halfprice} crowns and pass.` | **Pass.** | — |
| `parley.json:1012` | Bandit Leader | Player Captain | `parley_bandit.bandit_pay` | `Fair price for a whole skin. Ride on.` | **Pass.** | — |
| `parley.json:1016` | Player Captain | (UI action) | `parley_bandit.bandit_pay` | `Pay {price} crowns and pass.` | **Pass.** | — |
| `parley.json:1024` | Bandit Leader | Player Captain | `parley_bandit.bandit_refuse` | `Not buying your smooth talk, captain. Full purse or fight.` | **Pass.** | — |
| `parley.json:1028` | Player Captain | (UI action) | `parley_bandit.bandit_refuse` | `Pay {price} crowns and pass.` | **Pass.** | — |
| `parley.json:1034` | Player Captain | (UI action) | `parley_bandit.bandit_refuse` | `Draw steel.` | **Pass.** | — |

### 1.3 Caravans, Pilgrims & Monsters (`parley_caravan`, `parley_pilgrims`, `parley_monster_*`)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `parley.json:1049` | Caravan Master | Player Captain | `parley_caravan.open` | `Hold, captain! We're honest merchants out of {realm}. Our guards are paid to die for these crates, though we'd sooner talk.` | **Pass.** Clear stakes and willingness to deal. | — |
| `parley.json:1052` | Player's Sergeant | Player Captain | `parley_caravan.open` interject | `Wagons are heavy with grain and salt, captain. If we're fighting them, it's for loot.` | **Pass.** | — |
| `parley.json:1057` | Player Captain | Caravan Master | `parley_caravan.open` (Honourable) | `Keep your wagons moving. We've no quarrel with merchants.` | **Pass.** | — |
| `parley.json:1062` | Player Captain | Caravan Master | `parley_caravan.open` (Sly) | `Give us fifty crowns for escorting you past the ridge and we'll let you be.` | **Flagged (High — Broken Mechanic).** `Dialogue.cs` has no `goldGain` field; the player receives 0 crowns when `caravan_toll` resolves. | Either add `goldGain: 50` in `Dialogue.cs` or rewrite `caravan_toll` to match actual effect. |
| `parley.json:1067` | Player Captain | Caravan Master | `parley_caravan.open` (Blunt) | `Unhitch the mules. Those crates are ours.` | **Pass.** | — |
| `parley.json:1074` | Caravan Master | Player Captain | `parley_caravan.caravan_peace` | `May the saints keep your roads clear, captain. Safe march!` | **Pass.** | — |
| `parley.json:1078` | Player Captain | (UI action) | `parley_caravan.caravan_peace` | `Ride on.` | **Pass.** | — |
| `parley.json:1085` | Caravan Master | Player Captain | `parley_caravan.caravan_toll` | `Fifty crowns? Steep, captain, though cheaper than broken axles. Keep your lads back.` | **Flagged (High — Broken Mechanic).** Promises 50 crowns that are never awarded. | (See above: wire `goldGain: 50`.) |
| `parley.json:1089` | Player Captain | (UI action) | `parley_caravan.caravan_toll` | `Let them pass.` | **Pass.** | — |
| `parley.json:1105` | Pilgrim Elder | Player Captain | `parley_pilgrims.open` | `Peace on your banner, captain. We walk to the shrine with sore feet and little silver.` | **Pass.** | — |
| `parley.json:1108` | Player's Sergeant | Player Captain | `parley_pilgrims.open` interject | `Nothing worth taking here, captain. Just staffs and hymn books.` | **Pass.** | — |
| `parley.json:1113` | Player Captain | Pilgrim Elder | `parley_pilgrims.open` (Honourable) | `Walk in peace. Watch the woods ahead.` | **Pass.** | — |
| `parley.json:1118` | Player Captain | Pilgrim Elder | `parley_pilgrims.open` (Blunt) | `Step off the track so my horses can pass.` | **Pass.** | — |
| `parley.json:1125` | Pilgrim Elder | Player Captain | `parley_pilgrims.pilgrim_bless` | `The saints guard your company, captain. Go with our prayers.` | **Pass.** | — |
| `parley.json:1129` | Player Captain | (UI action) | `parley_pilgrims.pilgrim_bless` | `Part ways.` | **Pass.** | — |
| `parley.json:1136` | Pilgrim Elder | Player Captain | `parley_pilgrims.pilgrim_step` | `We'll take the verge, captain. May your road be dry.` | **Pass.** | — |
| `parley.json:1140` | Player Captain | (UI action) | `parley_pilgrims.pilgrim_step` | `Move on.` | **Pass.** | — |
| `parley.json:1156` | Goblin | Player Captain | `parley_monster_goblin.open` | `Tall-folk! Shiny boots! Drop {price} bright coins in the mud and we let your mules keep their ears!` | **Pass.** Distinct, chaotic goblin voice. | — |
| `parley.json:1159` | Player's Sergeant | Player Captain | `parley_monster_goblin.open` interject | `Goblins, captain. They're noisy when they outnumber you, and cowardly when they smell iron or silver.` | **Pass.** | — |
| `parley.json:1164` | Player Captain | (UI action) | `parley_monster_goblin.open` (Sly) | `Throw {halfprice} crowns into the ditch to make them scramble.` | **Pass.** | — |
| `parley.json:1173` | Player Captain | (UI action) | `parley_monster_goblin.open` (Honourable) | `Toss {price} crowns and march past while they count it.` | **Pass.** | — |
| `parley.json:1179` | Player Captain | (UI action) | `parley_monster_goblin.open` (Blunt) | `Clear the brush with steel.` | **Pass.** | — |
| `parley.json:1186` | Goblin | Goblins / Player | `parley_monster_goblin.goblin_scramble` | `Mine! No, mine! Run, tall-folk, before we bite!` | **Pass.** | — |
| `parley.json:1190` | Player Captain | (UI action) | `parley_monster_goblin.goblin_scramble` | `Throw {halfprice} crowns and ride past.` | **Pass.** | — |
| `parley.json:1198` | Goblin | Player Captain | `parley_monster_goblin.goblin_pay` | `Good shiny! Go, tall-folk, go!` | **Pass.** | — |
| `parley.json:1202` | Player Captain | (UI action) | `parley_monster_goblin.goblin_pay` | `Toss {price} crowns and march.` | **Pass.** | — |
| `parley.json:1210` | Goblin | Player Captain | `parley_monster_goblin.goblin_greedy` | `Not enough shiny! More coins or we poke the horses!` | **Pass.** | — |
| `parley.json:1214` | Player Captain | (UI action) | `parley_monster_goblin.goblin_greedy` | `Clear them out.` | **Pass.** | — |
| `parley.json:1230` | Troll | Player Captain | `parley_monster_troll.open` | `Little tin men make crunching noise. Give {price} shiny things or leave a horse, else I smash.` | **Pass.** | — |
| `parley.json:1233` | Player's Sergeant | Player Captain | `parley_monster_troll.open` interject | `A troll, captain. Slow-witted, but its hide turns arrows. Silver or fire, your call.` | **Pass.** | — |
| `parley.json:1238` | Player Captain | (UI action) | `parley_monster_troll.open` (Sly) | `Roll {price} crowns across the dirt so it chases the gleam.` | **Pass.** | — |
| `parley.json:1244` | Player Captain | Troll | `parley_monster_troll.open` (Bold) | `Come try your club against a pike line.` | **Pass.** | — |
| `parley.json:1251` | Troll | Player Captain | `parley_monster_troll.troll_pay` | `Ooooh. Shiny. Go away, tin men.` | **Pass.** | — |
| `parley.json:1255` | Player Captain | (UI action) | `parley_monster_troll.troll_pay` | `Leave {price} crowns and slip past.` | **Pass.** | — |
| `parley.json:1272` | Ogre | Player Captain | `parley_monster_ogre.open` | `Bellies are empty and your pack-mules smell sweet, captain. {price} crowns buys beef, or we eat yours.` | **Pass.** | — |
| `parley.json:1275` | Player's Sergeant | Player Captain | `parley_monster_ogre.open` interject | `Ogres hit like battering rams, captain, though they'll take coin if it buys a tavern's larder.` | **Pass.** | — |
| `parley.json:1280` | Player Captain | Ogre | `parley_monster_ogre.open` (Sly) | `Take {price} crowns and go raid someone's cattle.` | **Pass.** | — |
| `parley.json:1286` | Player Captain | Ogre | `parley_monster_ogre.open` (Blunt) | `You'll eat cold iron. Form up!` | **Pass.** | — |
| `parley.json:1293` | Ogre | Player Captain | `parley_monster_ogre.ogre_pay` | `Heavy purse. Good. Keep walking, little captain.` | **Pass.** | — |
| `parley.json:1297` | Player Captain | (UI action) | `parley_monster_ogre.ogre_pay` | `Pay {price} crowns and march.` | **Pass.** | — |
| `parley.json:1314` | Undead Speaker | Player Captain | `parley_monster_undead.open` | `Living tread on old stones. Turn your banners back from the barrow-road, or join the watch.` | **Pass.** Atmospheric, unambiguous threat. | — |
| `parley.json:1317` | Player's Sergeant | Player Captain | `parley_monster_undead.open` interject | `The dead don't tire and they don't take silver, captain. Only turning back or steel.` | **Pass.** | — |
| `parley.json:1322` | Player Captain | Undead | `parley_monster_undead.open` (Honourable) | `We disturb no graves today. We'll take another road.` | **Pass.** | — |
| `parley.json:1327` | Player Captain | Undead | `parley_monster_undead.open` (Honourable, Steadfast) | `We stood outnumbered before and never broke. Let us pass in silence.` | **Pass.** | — |
| `parley.json:1333` | Player Captain | Undead | `parley_monster_undead.open` (Bold) | `We march where we please. Draw steel!` | **Pass.** | — |
| `parley.json:1340` | Undead Speaker | Player Captain | `parley_monster_undead.undead_turn` | `Keep to the living roads, captain.` | **Pass.** | — |
| `parley.json:1344` | Player Captain | (UI action) | `parley_monster_undead.undead_turn` | `Pull the column back.` | **Pass.** | — |
| `parley.json:1359` | **Narrator (in Speaker slot)** | Player | `parley_monster.open` | `The wild host blocks the track ahead, watching your banners with hungry eyes.` | **Flagged (Medium — Speaker/Addressee Mismatch).** Rendered inside the NPC speech box (`Audience` panel) with a speaker bar, even though it's 3rd-person narration about beasts. | Acceptable as fallback if styled as observation, or move to Sergeant interject / bracketed note: `[The beasts block the track ahead, watching your banners.]` |
| `parley.json:1362` | Player's Sergeant | Player Captain | `parley_monster.open` interject | `No bargaining with beasts, captain. We can toss bait and slip around them, or form up and fight.` | **Pass.** | — |
| `parley.json:1367` | Player Captain | (UI action) | `parley_monster.open` (Sly) | `Drop bait and lead the column wide around them.` | **Pass.** | — |
| `parley.json:1372` | Player Captain | (UI action) | `parley_monster.open` (Bold) | `Stand fast and drive them off with steel.` | **Pass.** | — |
| `parley.json:1379` | **Narrator (in Speaker slot)** | Player | `parley_monster.beast_slip` | `They turn toward the scent in the brush, leaving the main track clear for now.` | **Flagged (Medium — Speaker/Addressee Mismatch).** 3rd-person narration in NPC speech slot. | `[They turn toward the scent in the brush, leaving the main track clear.]` |
| `parley.json:1383` | Player Captain | (UI action) | `parley_monster.beast_slip` | `Slip past quietly.` | **Pass.** | — |

---

## 2. Lord Court Opening Scenes (`Data/dialogue/parley.json`, `context: "lord"`)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `parley.json:1397` | Lord (Even) | Player Captain | `lord_court.open` | `Pull the door to behind you, {you}. Half the hall has ears and the other half has debts. What brings you to {house}?` | **Pass.** Strong subtext and court atmosphere. | — |
| `parley.json:1401` | Player Captain | Lord | `lord_court.open` (Honourable) | `My respects to {house}, and whatever word you have from the roads.` | **Pass.** | — |
| `parley.json:1407` | Player Captain | Lord | `lord_court.open` (Blunt) | `I've got wages due Friday. Where is the real work?` | **Pass.** | — |
| `parley.json:1413` | Player Captain | Lord | `lord_court.open` (Sly) | `If {house} needs something handled off the books, I keep quiet.` | **Pass.** | — |
| `parley.json:1424` | Lord (Even) | Player Captain | `lord_court.warm_end` | `First man through that door all week who didn't open with a bill, {you}. Take a bench. What's on your mind?` | **Flagged (Medium — Gender).** Assumes `Captain` is male (`First man`). | `First soul through that door all week who didn't open with a bill, {you}. Take a bench. What's on your mind?` |
| `parley.json:1428` | Player Captain | (UI action) | `lord_court.warm_end` | `Speak on council matters.` | **Pass.** | — |
| `parley.json:1435` | Lord (Even) | Player Captain | `lord_court.blunt_end` | `At least you don't dress it up, {you}. Half the marches are short spears, and I'm sick of paying companies that melt.` | **Pass.** | — |
| `parley.json:1439` | Player Captain | (UI action) | `lord_court.blunt_end` | `Get to the business.` | **Pass.** | — |
| `parley.json:1446` | Lord (Even) | Player Captain | `lord_court.sly_end` | `Lower your voice in this hall, {you}. Still, I know who to send for when the bailiffs won't do.` | **Pass.** | — |
| `parley.json:1450` | Player Captain | (UI action) | `lord_court.sly_end` | `Move to council matters.` | **Pass.** | — |
| `parley.json:1457` | Lord (Even) | Player Captain | `lord_court.sly_cold` | `Watch your tongue in {house}, {you}. Speak plain on council matters or leave.` | **Pass.** | — |
| `parley.json:1461` | Player Captain | (UI action) | `lord_court.sly_cold` | `Move to council matters.` | **Pass.** | — |
| `parley.json:1476` | Lord (Warm) | Player Captain | `lord_court_warm.open` | `Leave the cloak by the hearth, {you}. My steward kept a jug of the red aside for when your banner came back.` | **Pass.** | — |
| `parley.json:1480` | Player Captain | Lord | `lord_court_warm.open` (Honourable) | `Your hospitality does {house} credit. How fares the realm?` | **Pass.** | — |
| `parley.json:1486` | Player Captain | Lord | `lord_court_warm.open` (Blunt) | `Good wine, thank you. Let's talk road and spears before dark.` | **Pass.** | — |
| `parley.json:1492` | Player Captain | Lord | `lord_court_warm.open` (Sly) | `The steward's pouring well today. Who's been whispering in his ear?` | **Pass.** | — |
| `parley.json:1500` | Lord (Warm) | Player Captain | `lord_court_warm.warm_talk` | `Rougher than the court letters admit, {you}. Sit. I can speak plain with you.` | **Pass.** | — |
| `parley.json:1504` | Player Captain | (UI action) | `lord_court_warm.warm_talk` | `Tell me what you need.` | **Pass.** | — |
| `parley.json:1511` | Lord (Warm) | Player Captain | `lord_court_warm.warm_work` | `Always marching, {you}. Alright, lay your business on the table.` | **Pass.** | — |
| `parley.json:1515` | Player Captain | (UI action) | `lord_court_warm.warm_work` | `Open the ledger.` | **Pass.** | — |
| `parley.json:1522` | Lord (Warm) | Player Captain | `lord_court_warm.warm_gossip` | `Too many clerks and not enough riders, {you}. Keep it between these four walls.` | **Pass.** | — |
| `parley.json:1526` | Player Captain | (UI action) | `lord_court_warm.warm_gossip` | `Hear {him} out.` | **Pass.** | — |
| `parley.json:1541` | Lord (Cold) | Player Captain | `lord_court_cold.open` | `The guards can stay inside, {you}. You've got the time it takes this candle to gutter. Speak.` | **Pass.** | — |
| `parley.json:1545` | Player Captain | Lord | `lord_court_cold.open` (Honourable) | `I know we have rough water behind us. Hear me out fairly.` | **Pass.** | — |
| `parley.json:1551` | Player Captain | Lord | `lord_court_cold.open` (Blunt) | `I didn't ride here for a warm fire. We have business.` | **Pass.** | — |
| `parley.json:1557` | Player Captain | Lord | `lord_court_cold.open` (Sly) | `You don't have to like me to use what I know.` | **Pass.** | — |
| `parley.json:1565` | Lord (Cold) | Player Captain | `lord_court_cold.cold_fair` | `Fairness is cheap to ask for, {you}. Still, I'll listen before I judge.` | **Pass.** | — |
| `parley.json:1569` | Player Captain | (UI action) | `lord_court_cold.cold_fair` | `State your business.` | **Pass.** | — |
| `parley.json:1576` | Lord (Cold) | Player Captain | `lord_court_cold.cold_blunt` | `Then put it on the table and spare me the courtesies.` | **Pass.** | — |
| `parley.json:1580` | Player Captain | (UI action) | `lord_court_cold.cold_blunt` | `Get to the point.` | **Pass.** | — |
| `parley.json:1587` | Lord (Cold) | Player Captain | `lord_court_cold.cold_sly` | `Say what you're selling, {you}, and don't touch anything on the desk.` | **Pass.** | — |
| `parley.json:1591` | Player Captain | (UI action) | `lord_court_cold.cold_sly` | `Lay out the terms.` | **Pass.** | — |
| `parley.json:1606` | Greedy Lord | Player Captain | `lord_court_greedy.open` | `Mind the ink on the table, {you}. Tax tallies take half the morning, and free captains take the other half.` | **Pass.** | — |
| `parley.json:1610` | Player Captain | Greedy Lord | `lord_court_greedy.open` (Honourable) | `A realm that counts its silver keeps its garrisons fed.` | **Pass.** | — |
| `parley.json:1616` | Player Captain | Greedy Lord | `lord_court_greedy.open` (Sly) | `Coin moves faster when the right company clears the toll roads.` | **Pass.** | — |
| `parley.json:1622` | Player Captain | Greedy Lord | `lord_court_greedy.open` (Blunt) | `I'm here for work that pays, not a lecture on tallies.` | **Pass.** | — |
| `parley.json:1630` | Greedy Lord | Player Captain | `lord_court_greedy.greedy_nod` | `At least one soldier knows where his wages come from. What are you after, {you}?` | **Pass.** (`soldier` + `his` is generic, acceptable.) | — |
| `parley.json:1634` | Player Captain | (UI action) | `lord_court_greedy.greedy_nod` | `Discuss terms.` | **Pass.** | — |
| `parley.json:1641` | Greedy Lord | Player Captain | `lord_court_greedy.greedy_keen` | `Now you're talking sense, {you}. Pull up a stool and keep your voice low.` | **Pass.** | — |
| `parley.json:1645` | Player Captain | (UI action) | `lord_court_greedy.greedy_keen` | `Talk business.` | **Pass.** | — |
| `parley.json:1652` | Greedy Lord | Player Captain | `lord_court_greedy.greedy_dry` | `Fair enough. Every man has his price, {you}. Let's hear yours.` | **Pass.** | — |
| `parley.json:1656` | Player Captain | (UI action) | `lord_court_greedy.greedy_dry` | `Set the price.` | **Pass.** | — |
| `parley.json:1671` | Pious Lord | Player Captain | `lord_court_pious.open` | `Wipe the mud from your boots at the threshold, {you}. The chapel bell just rang, and I've little patience for blood-braggers.` | **Pass.** Distinct Pious voice. | — |
| `parley.json:1675` | Player Captain | Pious Lord | `lord_court_pious.open` (Honourable) | `My men bury their dead and keep their oaths. That's all I claim.` | **Pass.** | — |
| `parley.json:1681` | Player Captain | Pious Lord | `lord_court_pious.open` (Blunt) | `Prayers don't hold a ford, my lord. Spears do.` | **Flagged (Low — Gender/Title).** Hardcodes `"my lord"` even if the Pious lord is a lady (`ch.Female`). | `Prayers don't hold a ford. Spears do.` |
| `parley.json:1687` | Player Captain | Pious Lord | `lord_court_pious.open` (Sly) | `Even the saints use iron when the road turns dark.` | **Pass.** | — |
| `parley.json:1695` | Pious Lord | Player Captain | `lord_court_pious.pious_warm` | `Good. A captain who fears the saints won't burn a village out of spite. Speak freely, {you}.` | **Pass.** | — |
| `parley.json:1699` | Player Captain | (UI action) | `lord_court_pious.pious_warm` | `Speak on realm matters.` | **Pass.** | — |
| `parley.json:1706` | Pious Lord | Player Captain | `lord_court_pious.pious_stern` | `Spears break when the men behind them have rot in their bellies, {you}. Say what you came for.` | **Pass.** | — |
| `parley.json:1710` | Player Captain | (UI action) | `lord_court_pious.pious_stern` | `Get to business.` | **Pass.** | — |
| `parley.json:1717` | Pious Lord | Player Captain | `lord_court_pious.pious_wary` | `Mind how you quote scripture to justify your wages, {you}. Still, I will hear you.` | **Pass.** | — |
| `parley.json:1721` | Player Captain | (UI action) | `lord_court_pious.pious_wary` | `Continue.` | **Pass.** | — |
| `parley.json:1736` | Ambitious Lord | Player Captain | `lord_court_ambitious.open` | `Close the shutters, {you}. Half the court is busy watching yesterday's borders while tomorrow's are up for grabs.` | **Pass.** Sharp Ambitious voice. | — |
| `parley.json:1740` | Player Captain | Ambitious Lord | `lord_court_ambitious.open` (Honourable) | `A steady sword serves a lord who looks ahead.` | **Pass.** | — |
| `parley.json:1746` | Player Captain | Ambitious Lord | `lord_court_ambitious.open` (Sly) | `You want seats moved in {realm}. Tell me where my banner fits.` | **Pass.** | — |
| `parley.json:1752` | Player Captain | Ambitious Lord | `lord_court_ambitious.open` (Blunt) | `I don't play court chess. Just tell me who needs fighting.` | **Pass.** | — |
| `parley.json:1760` | Ambitious Lord | Player Captain | `lord_court_ambitious.amb_pleased` | `Good answer. A man who stays reliable while others scramble goes far in {house}.` | **Flagged (Medium — Gender).** Assumes `Captain` is male (`A man`). | `Good answer. A captain who stays reliable while others scramble goes far in {house}.` |
| `parley.json:1764` | Player Captain | (UI action) | `lord_court_ambitious.amb_pleased` | `Hear {his} plans.` | **Pass.** | — |
| `parley.json:1771` | Ambitious Lord | Player Captain | `lord_court_ambitious.amb_sharp` | `Direct. I like that in a captain. Come look at the map with me, {you}.` | **Pass.** | — |
| `parley.json:1775` | Player Captain | (UI action) | `lord_court_ambitious.amb_sharp` | `Step to the table.` | **Pass.** | — |
| `parley.json:1782` | Ambitious Lord | Player Captain | `lord_court_ambitious.amb_blunt` | `Even a blunt axe cuts timber if you swing it at the right tree, {you}. Speak.` | **Pass.** | — |
| `parley.json:1786` | Player Captain | (UI action) | `lord_court_ambitious.amb_blunt` | `Get to business.` | **Pass.** | — |

---

## 3. Lord Talk (`Data/talk.json`, L6–162)

### 3.1 Greetings (`topic: "greet"`)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `talk.json:6` | Lord (Warm) | Player Captain | `greet` (warm) | `Good to see your banner on the road, {you}. Pour yourself some wine.` | **Pass.** | — |
| `talk.json:7` | Lord (Warm) | Player Captain | `greet` (warm) | `The scouts spoke of your march, {you}. Pull up a bench by the fire.` | **Pass.** | — |
| `talk.json:8` | Lord (Warm, Honourable) | Player Captain | `greet` (warm, Honourable) | `A man who keeps his word is rare in this season. Welcome to {house}, {you}.` | **Flagged (Medium — Gender).** Assumes `Captain` is male (`A man... his word`). | `One who keeps their word is rare in this season. Welcome to {house}, {you}.` |
| `talk.json:9` | Lord (Warm, Greedy) | Player Captain | `greet` (warm, Greedy) | `My favourite captain. Tell me you've brought work that pays both of us, {you}.` | **Pass.** | — |
| `talk.json:10` | Lord (Warm, Pious) | Player Captain | `greet` (warm, Pious) | `The saints keep your road clear, {you}. Come in out of the wind.` | **Pass.** | — |
| `talk.json:11` | Lord (Warm, Generous) | Player Captain | `greet` (warm, Generous) | `Eat first, {you}. We can talk coin and spears after the trenchers are cleared.` | **Pass.** | — |
| `talk.json:12` | Lord (Warm, Loyal) | Player Captain | `greet` (warm, Loyal) | `A steady ally is worth two garrisons, {you}. Sit with me.` | **Pass.** | — |
| `talk.json:13` | Lord (Warm, Ambitious) | Player Captain | `greet` (warm, Ambitious) | `Good timing, {you}. The board is moving and I need captains I can count on.` | **Pass.** | — |
| `talk.json:14` | Lord (Even) | Player Captain | `greet` (even) | `{you}. What brings you to {house}?` | **Pass.** | — |
| `talk.json:15` | Lord (Even) | Player Captain | `greet` (even) | `Say your piece, {you}. My bailiff's waiting on the stairs.` | **Pass.** | — |
| `talk.json:16` | Lord (Even, Cautious) | Player Captain | `greet` (even, Cautious) | `Leave your escort by the gate, {you}. My guards stay by the door.` | **Pass.** | — |
| `talk.json:17` | Lord (Even, Ambitious) | Player Captain | `greet` (even, Ambitious) | `A captain with seasoned men behind him. Let's see if our roads run the same way.` | **Flagged (Medium — Gender).** Hardcodes `him` for `Captain`. | `You've seasoned men behind you. Let's see if our roads run the same way.` |
| `talk.json:18` | Lord (Even, Reckless) | Player Captain | `greet` (even, Reckless) | `Another free company. Can your lads take a charge, or only empty a larder?` | **Pass.** | — |
| `talk.json:19` | Lord (Even, Fickle) | Player Captain | `greet` (even, Fickle) | `You're here today, {you}. Let's see where the wind blows you by next week.` | **Pass.** | — |
| `talk.json:20` | Lord (Cold) | Player Captain | `greet` (cold) | `You. Keep it short.` | **Pass.** | — |
| `talk.json:21` | Lord (Cold, Cruel) | Player Captain | `greet` (cold, Cruel) | `I've strung up better men than you for taking up my morning, {you}.` | **Pass.** (`men` in plural works as general idiom.) | — |
| `talk.json:22` | Lord (Cold, Honourable) | Player Captain | `greet` (cold, Honourable) | `I owe you a hearing, {you}, and nothing more. Say what you came for.` | **Pass.** | — |
| `talk.json:23` | Lord (Cold, Cautious) | Player Captain | `greet` (cold, Cautious) | `Speak from across the table, {you}. And keep your hands in sight.` | **Pass.** | — |
| `talk.json:24` | Lord (Hostile) | Player Captain | `greet` (hostile) | `You've got nerve riding up to my banner without a truce.` | **Pass.** | — |
| `talk.json:25` | Lord (Hostile, Cruel) | Player Captain | `greet` (hostile, Cruel) | `Remember this hall, {you}. Next time I see you, it'll be over a pike.` | **Pass.** | — |
| `talk.json:26` | Lord (Hostile, Reckless) | Player Captain | `greet` (hostile, Reckless) | `Draw if you came to fight, {you}. Otherwise get off my grass.` | **Pass.** | — |
| `talk.json:27` | Lord (At War) | Player Captain | `greet` (war: true) | `{realm} and yours are at war, {you}. Keep your hands where I can see them.` | **Pass.** | — |
| `talk.json:28` | Lord (At War, Warm) | Player Captain | `greet` (war: true, warm) | `Our kings are at each other's throats, {you}, not us. Speak quick before the watch looks twice.` | **Pass.** | — |

### 3.2 Topics (`walls` through `hand`)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `talk.json:30` | Lord | Player Captain | `walls` (yes) | `You'll want to write this down, {you}. {other}` | **Pass.** | — |
| `talk.json:31` | Lord | Player Captain | `walls` (yes) | `My scouts count spears for their supper. {other}` | **Pass.** | — |
| `talk.json:32` | Lord | Player Captain | `hearts` (yes) | `You did not hear it at my table. {other}` | **Pass.** | — |
| `talk.json:33` | Lord | Player Captain | `hearts` (yes) | `Between us, {you}. {other}` | **Pass.** | — |
| `talk.json:34` | Lord | Player Captain | `deal` (yes) | `Then I have your hand on it. Do this and I will not be slow to pay.` | **Pass.** | — |
| `talk.json:35` | Lord | Player Captain | `deal` (yes) | `Forty days, {you}. After that I shall assume you were only talking.` | **Pass.** Matches `PromiseDays = 40`. | — |
| `talk.json:36` | Lord | Steward / Player Captain | `coffers` (yes) | `Count it twice, steward. No, let the captain watch. Well, {you}, I am in your debt and out of everyone else's.` | **Pass.** | — |
| `talk.json:37` | Lord | Player Captain | `coffers` (yes) | `That buys me a winter. Ask, when you need something.` | **Pass.** | — |
| `talk.json:38` | Lord | Player Captain | `repay` (yes) | `Then we are square. I prefer it.` | **Pass.** | — |
| `talk.json:39` | Lord | Player Captain | `repay` (yes) | `Paid in silver, when I had it marked down for blood. Good.` | **Pass.** | — |
| `talk.json:40` | Lord | Player Captain | `repay_loan` (yes) | `Every penny. My steward owes me a wager, {you}.` | **Pass.** | — |
| `talk.json:41` | Lord | Player Captain | `repay_loan` (yes) | `Good. I lend twice to people who pay once.` | **Pass.** | — |
| `talk.json:42` | Lord | Player Captain | `loan` (no) | `My purse stays shut, {you}. I have walls to mend.` | **Pass.** | — |
| `talk.json:43` | Lord | Player Captain | `loan` (no) | `Coin lent to soldiers gets buried with them. No.` | **Pass.** | — |
| `talk.json:44` | Lord | Player Captain | `loan` (yes) | `Sign there. My steward keeps the dates, and he never forgets one.` | **Pass.** | — |
| `talk.json:45` | Lord | Player Captain | `loan` (yes) | `Four hundred. Thirty days. I'd sooner not send anyone to ask.` | **Pass.** Matches `LoanCrowns = 400`, `LoanDays = 30`. | — |
| `talk.json:46` | Lord | Player Captain | `canvass` (yes) | `You argue it better than they would have. They have my vote.` | **Pass.** | — |
| `talk.json:47` | Lord | Player Captain | `canvass` (no) | `I know them better than you do, {you}. That is why the answer is no.` | **Pass.** | — |
| `talk.json:48` | Lord | Player Captain | `men` (yes) | `They are good lads. I know most of their mothers. Bring them back.` | **Pass.** | — |
| `talk.json:49` | Lord | Player Captain | `men` (yes) | `Take them. Feed them, and keep them out of the river fights.` | **Pass.** | — |
| `talk.json:50` | Lord | Player Captain | `passage` (yes) | `I'll put my seal to it. My neighbours may grumble, but they'll let you by.` | **Pass.** | — |
| `talk.json:51` | Lord | Player Captain | `passage` (yes) | `Keep to the roads and keep your banner furled.` | **Pass.** | — |
| `talk.json:52` | Lord | Player Captain | `word` (yes) | `I dine there on the feast day. I'll see that your name comes up before the wine does.` | **Pass.** | — |
| `talk.json:53` | Lord | Player Captain | `word` (yes) | `A letter goes tonight. I'll make you sound taller.` | **Pass.** | — |
| `talk.json:54` | Lord | Player Captain | `esquires` (yes) | `Younger sons, all of them. They eat like wolves and they can ride.` | **Pass.** | — |
| `talk.json:55` | Lord | Player Captain | `esquires` (yes) | `My cousin's boys have been begging for a war. Have them.` | **Pass.** | — |
| `talk.json:56` | Lord | Player Captain | `remounts` (yes) | `Take the bays. Leave the grey, she bites.` | **Pass.** | — |
| `talk.json:57` | Lord | Player Captain | `remounts` (yes) | `Choose from the lower paddock. Not the top one.` | **Pass.** | — |
| `talk.json:58` | Captive Lord | Player Captain | `free` (yes) | `No price? Then I owe you two things, and the first is an apology.` | **Pass.** | — |
| `talk.json:59` | Captive Lord | Player Captain | `free` (yes) | `I shall have to tell them how I came home. They won't believe it.` | **Pass.** | — |
| `talk.json:60` | Captive Lord | Player Captain | `parole` (yes) | `Half now, and my word for the rest. You won't see my banner against yours.` | **Pass.** | — |
| `talk.json:61` | Captive Lord | Player Captain | `parole` (no) | `I'll not swear to what I may have to break. Send to my house and wait.` | **Pass.** | — |
| `talk.json:62` | Lord | Player Captain | `ride` (yes) | `Saddle up, then. My men were getting fat.` | **Pass.** | — |
| `talk.json:63` | Lord | Player Captain | `council` (yes) | `When they read your name, I'll be standing. You have my word on it.` | **Pass.** | — |
| `talk.json:65` | Lord | Player Captain | `news` (yes) | `Word from the marches: {other}` | **Pass.** | — |
| `talk.json:66` | Lord (Warm) | Player Captain | `news` (yes, warm) | `Since it's you asking, {you}, here is what my riders saw: {other}` | **Pass.** | — |
| `talk.json:67` | Lord (Cautious) | Player Captain | `news` (yes, Cautious) | `Half the riders bring rumours, {you}, but here is what's verified: {other}` | **Flagged (Low — Register).** `"what's verified"` sounds modern/clinical. | `Half the riders bring rumours, {you}, but this much my own scouts saw: {other}` |
| `talk.json:68` | Lord (Reckless) | Player Captain | `news` (yes, Reckless) | `If you're looking for a fight, head where the smoke is: {other}` | **Pass.** | — |
| `talk.json:69` | Lord (Greedy) | Player Captain | `news` (yes, Greedy) | `Trade's stalled on half the roads because of this: {other}` | **Pass.** | — |
| `talk.json:70` | Lord (Hostile) | Player Captain | `news` (yes, hostile) | `I don't owe you intelligence. Still, you'll hear it at the next inn anyway: {other}` | **Pass.** | — |
| `talk.json:72` | Lord | Player Captain | `lords` (yes) | `Watch the banners around you, {you}. {other}` | **Pass.** | — |
| `talk.json:73` | Lord (Warm) | Player Captain | `lords` (yes, warm) | `Keep your eyes open in the halls, {you}. {other}` | **Pass.** | — |
| `talk.json:74` | Lord (Fickle) | Player Captain | `lords` (yes, Fickle) | `Oaths turn with the weather, {you}. Today's count: {other}` | **Pass.** | — |
| `talk.json:75` | Lord (Ambitious) | Player Captain | `lords` (yes, Ambitious) | `Know who's climbing and who's slipping: {other}` | **Pass.** | — |
| `talk.json:76` | Lord (Honourable) | Player Captain | `lords` (yes, Honourable) | `A man ought to know whose handshake holds: {other}` | **Pass.** | — |
| `talk.json:77` | Lord (Cruel) | Player Captain | `lords` (yes, Cruel) | `Soft lords don't keep their castles long. {other}` | **Pass.** | — |
| `talk.json:79` | Lord | Player Captain | `wants` (yes) | `If you're looking to make yourself useful to {house}: {other}` | **Pass.** | — |
| `talk.json:80` | Lord (Warm) | Player Captain | `wants` (yes, warm) | `Between us, {you}, {house} could use a hand with this: {other}` | **Pass.** | — |
| `talk.json:81` | Lord (Greedy) | Player Captain | `wants` (yes, Greedy) | `Nothing moves without silver, {you}. {other}` | **Pass.** | — |
| `talk.json:82` | Lord (Ambitious) | Player Captain | `wants` (yes, Ambitious) | `Help me clear this off my plate and I won't forget it: {other}` | **Pass.** | — |
| `talk.json:83` | Lord (Pious) | Player Captain | `wants` (yes, Pious) | `Do what's right by the people here, {you}. {other}` | **Pass.** | — |
| `talk.json:84` | Lord (Hostile) | Player Captain | `wants` (yes, hostile) | `My business isn't yours. Though if it keeps you out of my way: {other}` | **Pass.** | — |
| `talk.json:86` | Lord | Player Captain | `work` (yes) | `I've a writ that needs iron behind it. {other}` | **Pass.** | — |
| `talk.json:87` | Lord (Warm) | Player Captain | `work` (yes, warm) | `I'd sooner pay a captain I know than hire strangers off the gate. {other}` | **Pass.** | — |
| `talk.json:88` | Lord (Greedy) | Player Captain | `work` (yes, Greedy) | `Half on the wax, half when the job's done. Don't pad the muster roll. {other}` | **Pass.** | — |
| `talk.json:89` | Lord (Cautious) | Player Captain | `work` (yes, Cautious) | `Quiet work, no burning barns unless I sign for it. {other}` | **Pass.** | — |
| `talk.json:90` | Lord (Cruel) | Player Captain | `work` (yes, Cruel) | `Make an example of them. I don't pay for half-measures. {other}` | **Pass.** | — |
| `talk.json:91` | Lord (Honourable) | Player Captain | `work` (yes, Honourable) | `Keep the villagers out of it and bring me clean proof. {other}` | **Pass.** | — |
| `talk.json:93` | Lord | Player Captain | `ride` (yes) | `Three days, then. Keep your scouts ahead of my baggage.` | **Flagged (High — Mechanics Mismatch).** `Talk.cs` L61 states `"ride and fight beside you for seven days"`. | `Seven days, then. Keep your scouts ahead of my baggage.` |
| `talk.json:94` | Lord (Warm) | Player Captain | `ride` (yes, warm) | `Gladly, {you}. My horses need the road anyway.` | **Pass.** | — |
| `talk.json:95` | Lord (Reckless) | Player Captain | `ride` (yes, Reckless) | `Three days? Good. Find us someone worth hitting before the horses go stale.` | **Flagged (High — Mechanics Mismatch).** Says `"Three days"` vs `Talk.cs` L61 `"seven days"`. | `Seven days? Good. Find us someone worth hitting before the horses go stale.` |
| `talk.json:96` | Lord (Loyal) | Player Captain | `ride` (yes, Loyal) | `For {realm} and good steel, I'll ride beside your banner three days.` | **Flagged (High — Mechanics Mismatch).** Says `"three days"` vs `Talk.cs` L61 `"seven days"`. | `For {realm} and good steel, I'll ride beside your banner seven days.` |
| `talk.json:97` | Lord | Player Captain | `ride` (no) | `My own borders need watching, {you}. Ride your own road.` | **Pass.** | — |
| `talk.json:98` | Lord (Cautious) | Player Captain | `ride` (no, Cautious) | `I don't tie my banner to another captain's luck.` | **Pass.** | — |
| `talk.json:99` | Lord (Greedy) | Player Captain | `ride` (no, Greedy) | `Hay isn't free, {you}. My riders stay where they earn.` | **Pass.** | — |
| `talk.json:100` | Lord (Cold) | Player Captain | `ride` (no, cold) | `Find another fool to screen your flanks, {you}.` | **Pass.** | — |
| `talk.json:102` | Lord | Player Captain | `council` (yes) | `When the seals come out, {house} will stand behind your name.` | **Pass.** | — |
| `talk.json:103` | Lord (Warm) | Player Captain | `council` (yes, warm) | `You've earned a voice at that table, {you}. I'll see they hear it.` | **Pass.** | — |
| `talk.json:104` | Lord (Ambitious) | Player Captain | `council` (yes, Ambitious) | `You'll have my voice in council. Remember who carried you when the seats shift.` | **Pass.** | — |
| `talk.json:105` | Lord (Fickle) | Player Captain | `council` (yes, Fickle) | `Aye, I'll nod for you when the clerk calls your name. Don't make me look foolish.` | **Pass.** | — |
| `talk.json:106` | Lord | Player Captain | `council` (no) | `My house doesn't spend its credit on favours not yet earned.` | **Pass.** | — |
| `talk.json:107` | Lord (Cautious) | Player Captain | `council` (no, Cautious) | `Too many eyes in council, {you}. I'll keep my own counsel.` | **Pass.** | — |
| `talk.json:108` | Lord (Greedy) | Player Captain | `council` (no, Greedy) | `A seat's nod costs more than thin air, {you}.` | **Flagged (Low — Muddy Phrasing).** `"A seat's nod"` is slightly awkward for `"a council vote"`. | `My vote in council costs more than thin air, {you}.` |
| `talk.json:110` | Lord | Player Captain | `peace` (yes) | `The fields are empty and the tax rolls are thin. {other}` | **Pass.** | — |
| `talk.json:111` | Lord (Cautious) | Player Captain | `peace` (yes, Cautious) | `Another season of this and neither realm will have men left for harvest. {other}` | **Pass.** | — |
| `talk.json:112` | Lord (Pious) | Player Captain | `peace` (yes, Pious) | `Enough widows have knelt at my gate this winter. {other}` | **Pass.** | — |
| `talk.json:113` | Lord (Generous) | Player Captain | `peace` (yes, Generous) | `Let the farmers go home before frost. {other}` | **Pass.** | — |
| `talk.json:114` | Lord | Player Captain | `peace` (no) | `Talk peace after we've taken back what's ours.` | **Pass.** | — |
| `talk.json:115` | Lord (Reckless) | Player Captain | `peace` (no, Reckless) | `Peace? My young riders haven't even bloodied their lances yet.` | **Pass.** | — |
| `talk.json:116` | Lord (Cruel) | Player Captain | `peace` (no, Cruel) | `They haven't bled enough to beg yet, {you}.` | **Pass.** | — |
| `talk.json:117` | Lord (Loyal) | Player Captain | `peace` (no, Loyal) | `My king's banner is still in the field. I don't sheath while he rides.` | **Pass.** | — |
| `talk.json:119` | Lord | Player Captain | `defect` (yes) | `The crown's letters arrive late and its pay arrives never. Keep my lands whole, and {house} rides for you.` | **Pass.** | — |
| `talk.json:120` | Lord (Ambitious) | Player Captain | `defect` (yes, Ambitious) | `A dying tree drops its fruit. Tell your king {house} expects a seat at the high table.` | **Pass.** | — |
| `talk.json:121` | Lord (Fickle) | Player Captain | `defect` (yes, Fickle) | `A man changes coats when the roof leaks, {you}. Send the new wax.` | **Flagged (Low — Gender).** Speaker may be female (`ch.Female`). | `A lord changes coats when the roof leaks, {you}. Send the new wax.` |
| `talk.json:122` | Lord (Greedy) | Player Captain | `defect` (yes, Greedy) | `Your treasury pays on time; mine sends excuses. Draw up the parchment.` | **Pass.** | — |
| `talk.json:123` | Lord | Player Captain | `defect` (no) | `I swore before the altar, {you}. Don't bring that offer under my roof again.` | **Pass.** | — |
| `talk.json:124` | Lord (Honourable) | Player Captain | `defect` (no, Honourable) | `You ask me to sell an oath? Leave my hall before I call the gate.` | **Pass.** | — |
| `talk.json:125` | Lord (Loyal) | Player Captain | `defect` (no, Loyal) | `My father held this keep for {realm}, and so will I.` | **Pass.** | — |
| `talk.json:126` | Lord (Pious) | Player Captain | `defect` (no, Pious) | `An oath sworn on relics isn't traded like a mule, {you}.` | **Pass.** | — |
| `talk.json:128` | Lord | Player Captain | `demand` (yes) | `Count it and clear the road. {other}` | **Pass.** | — |
| `talk.json:129` | Lord (Cautious) | Player Captain | `demand` (yes, Cautious) | `I won't spend good retainers over a ditch. Take it and ride on. {other}` | **Pass.** | — |
| `talk.json:130` | Lord (Greedy) | Player Captain | `demand` (yes, Greedy) | `Cheaper than replacing horses. Take the silver and stay off my land. {other}` | **Pass.** | — |
| `talk.json:131` | Lord | Player Captain | `demand` (no) | `You'll take iron for toll on this road.` | **Pass.** | — |
| `talk.json:132` | Lord (Reckless) | Player Captain | `demand` (no, Reckless) | `Try and take it, {you}. My lads could use the boots.` | **Pass.** | — |
| `talk.json:133` | Lord (Honourable) | Player Captain | `demand` (no, Honourable) | `{house} doesn't buy its way past highwaymen, {you}. Draw.` | **Pass.** | — |
| `talk.json:135` | Lord | Player Captain | `gift` (yes) | `A heavy purse, {you}. {house} remembers its friends.` | **Pass.** | — |
| `talk.json:136` | Lord (Greedy) | Player Captain | `gift` (yes, Greedy) | `Good weight, clean stamp. Now we're talking the same tongue.` | **Pass.** | — |
| `talk.json:137` | Lord (Generous) | Player Captain | `gift` (yes, Generous) | `You shouldn't strip your own war-chest for me, {you}. Still, I thank you.` | **Pass.** | — |
| `talk.json:138` | Lord (Pious) | Player Captain | `gift` (yes, Pious) | `The parish poor-box will see a tenth of this, {you}. Thank you.` | **Pass.** | — |
| `talk.json:139` | Lord (Cold) | Player Captain | `gift` (yes, cold) | `Silver doesn't erase yesterday, {you}, though it helps me listen.` | **Pass.** | — |
| `talk.json:141` | Lord | Player Captain | `gift_horse` (yes) | `Clean hocks, good chest. She'll carry mail better than half my stables.` | **Pass.** | — |
| `talk.json:142` | Lord (Cautious) | Player Captain | `gift_horse` (yes, Cautious) | `Sound enough in the wind. My groom will see to her.` | **Pass.** | — |
| `talk.json:143` | Lord (Reckless) | Player Captain | `gift_horse` (yes, Reckless) | `Look at that shoulder. She'll break a shield wall before she tires.` | **Pass.** | — |
| `talk.json:144` | Lord (Generous) | Player Captain | `gift_horse` (yes, Generous) | `A fine mount, {you}. Better than any I've bred this year.` | **Pass.** | — |
| `talk.json:146` | Lord | Player Captain | `insult` (yes) | `Say it again outside the gate and see how far you get.` | **Pass.** | — |
| `talk.json:147` | Lord (Reckless) | Player Captain | `insult` (yes, Reckless) | `Keep your hand on your hilt, {you}. You just bought a fight.` | **Pass.** | — |
| `talk.json:148` | Lord (Cautious) | Player Captain | `insult` (yes, Cautious) | `Cheap talk, {you}. I've a long memory and plenty of ink.` | **Pass.** | — |
| `talk.json:149` | Lord (Cruel) | Player Captain | `insult` (yes, Cruel) | `Bold tongue for a man who still has to sleep on the road tonight.` | **Flagged (Medium — Gender).** Assumes `Captain` is male (`a man`). | `Bold tongue for someone who still has to sleep on the road tonight.` |
| `talk.json:150` | Lord (Honourable) | Player Captain | `insult` (yes, Honourable) | `You forget yourself, {you}. Do not expect my table again.` | **Pass.** | — |
| `talk.json:152` | Lord / Suitor | Player Captain | `court` (yes) | `The hall's open when you pass through again, {you}. {other}` | **Pass.** | — |
| `talk.json:153` | Lord / Suitor (Warm) | Player Captain | `court` (yes, warm) | `I'll save a seat near the hearth for your next ride through, {you}. {other}` | **Pass.** | — |
| `talk.json:154` | Lord / Suitor (Pious) | Player Captain | `court` (yes, Pious) | `Walk with me past the chapel before you mount, {you}. {other}` | **Pass.** | — |
| `talk.json:155` | Lord / Suitor (Ambitious) | Player Captain | `court` (yes, Ambitious) | `A house and a strong banner make good company, {you}. {other}` | **Pass.** | — |
| `talk.json:157` | Head of House | Player Captain | `hand` (yes) | `Then let the priests cry the banns. Welcome to {house}, {other}` | **Flagged (High — Punctuation/Concatenation).** `{other}` is `"The dowry is X crowns."` (starts with capital `T`), following a comma. | `Then let the priests cry the banns. Welcome to {house}. {other}` |
| `talk.json:158` | Head of House (Ambitious) | Player Captain | `hand` (yes, Ambitious) | `Two banners under one seal. Let the realm take note. Welcome to {house}, {other}` | **Flagged (High — Punctuation/Concatenation).** Same comma before `{other}`. | `Two banners under one seal. Let the realm take note. Welcome to {house}. {other}` |
| `talk.json:159` | Head of House (Generous) | Player Captain | `hand` (yes, Generous) | `Take her hand with my blessing, {you}. Keep her safe. {other}` | **Flagged (High — Gender).** Hardcodes `her` even when a female captain marries a male suitor. | `Take my kin's hand with my blessing, {you}. Keep them safe. {other}` |
| `talk.json:160` | Head of House | Player Captain | `hand` (no) | `{house} does not wed its kin to a captain without roots, {you}.` | **Pass.** | — |
| `talk.json:161` | Head of House (Greedy) | Player Captain | `hand` (no, Greedy) | `Show me rents and stone walls first, {you}. A banner alone won't feed a marriage.` | **Pass.** | — |
| `talk.json:162` | Head of House (Honourable) | Player Captain | `hand` (no, Honourable) | `Prove your name on the field and in council first, {you}. Not yet.` | **Pass.** | — |

### 3.3 Camp Soldiers & Battle Barks (`Data/talk.json`, L167–251)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `talk.json:167` | Named Soldier | Player Captain | `man_greet` | `Captain.` | **Pass.** | — |
| `talk.json:168` | Named Soldier | Player Captain | `man_greet` | `Pull up a log. The kettle's nearly hot.` | **Pass.** | — |
| `talk.json:169` | Named Soldier (Steady) | Player Captain | `man_greet` (Steady) | `All quiet on this watch, captain.` | **Pass.** | — |
| `talk.json:170` | Named Soldier (Bold) | Player Captain | `man_greet` (Bold) | `When do we strike camp?` | **Pass.** | — |
| `talk.json:171` | Named Soldier (Grim) | Player Captain | `man_greet` (Grim) | `Come to count heads? We're all here.` | **Pass.** | — |
| `talk.json:172` | Named Soldier (Merry) | Player Captain | `man_greet` (Merry) | `Captain. Have a tin. It's mostly boiled creek.` | **Pass.** | — |
| `talk.json:173` | Named Soldier (Pious) | Player Captain | `man_greet` (Pious) | `Saints keep you, captain.` | **Pass.** | — |
| `talk.json:174` | Named Soldier (Sly) | Player Captain | `man_greet` (Sly) | `Captain. If the quartermaster asks, I've been mending straps all evening.` | **Pass.** | — |
| `talk.json:175` | Named Soldier (Proud) | Player Captain | `man_greet` (Proud) | `Come to inspect the only clean mail in the company, captain?` | **Pass.** | — |
| `talk.json:176` | Named Soldier (Gentle) | Player Captain | `man_greet` (Gentle) | `Mind the boy asleep by the packs, captain.` | **Pass.** | — |
| `talk.json:177` | Named Soldier | Player Captain | `man_greet` (won) | `We gave {foe} something to chew on.` | **Pass.** | — |
| `talk.json:178` | Named Soldier (Proud) | Player Captain | `man_greet` (won, Proud) | `Did you see that push, captain? I was two paces off their standard.` | **Pass.** | — |
| `talk.json:179` | Named Soldier (Merry) | Player Captain | `man_greet` (won, Merry) | `They're already singing by the supply carts. Out of key, naturally.` | **Pass.** | — |
| `talk.json:180` | Named Soldier | Player Captain | `man_greet` (lost) | `We left good lads in that mud.` | **Pass.** | — |
| `talk.json:181` | Named Soldier (Bold) | Player Captain | `man_greet` (lost, Bold) | `Give me another crack at them tomorrow.` | **Pass.** | — |
| `talk.json:182` | Named Soldier (Grim) | Player Captain | `man_greet` (lost, Grim) | `Count us again at dawn. Two in the wagon won't make it.` | **Pass.** | — |
| `talk.json:183` | Named Soldier | Player Captain | `man_greet` (hurt) | `Looks worse through the bandage than it feels.` | **Pass.** | — |
| `talk.json:184` | Named Soldier (Grim) | Player Captain | `man_greet` (hurt, Grim) | `The surgeon says I'll keep the arm. He told Wat the same thing.` | **Pass.** | — |
| `talk.json:185` | Named Soldier (Gentle) | Player Captain | `man_greet` (hurt, Gentle) | `See to the younger ones first, captain.` | **Pass.** | — |
| `talk.json:186` | Named Soldier | Player Captain | `man_men` | `Fed, dry, and bored. You could ask for worse.` | **Pass.** | — |
| `talk.json:187` | Named Soldier | Player Captain | `man_men` | `They grumble about the boots. When they stop grumbling, worry.` | **Pass.** | — |
| `talk.json:188` | Named Soldier (Steady) | Player Captain | `man_men` (Steady) | `Steady. Nobody's looking over his shoulder.` | **Pass.** | — |
| `talk.json:189` | Named Soldier | Player Captain | `man_men` (hungry) | `The hardtack's gone and everyone knows it. Find us bread before they start foraging on their own.` | **Pass.** | — |
| `talk.json:190` | Named Soldier (Grim) | Player Captain | `man_men` (hungry, Grim) | `Hungry. I've seen men boil their sword-belts. We're not there yet.` | **Pass.** | — |
| `talk.json:191` | Named Soldier | Player Captain | `man_men` (unpaid) | `No coin again. They ask me where it went. I tell them I'm not the clerk.` | **Pass.** | — |
| `talk.json:192` | Named Soldier (Sly) | Player Captain | `man_men` (unpaid, Sly) | `Half the rear rank is trading spare hose for dice debts. You didn't hear it from me.` | **Pass.** | — |
| `talk.json:193` | Named Soldier | Player Captain | `man_men` (won) | `Light on their feet. A win puts more meat on them than three days' rest.` | **Pass.** | — |
| `talk.json:194` | Named Soldier (Merry) | Player Captain | `man_men` (won, Merry) | `Loud. Let them have their noise tonight, captain.` | **Pass.** | — |
| `talk.json:195` | Named Soldier | Player Captain | `man_men` (lost) | `Quiet. Nobody wants to say the missing names out loud yet.` | **Pass.** | — |
| `talk.json:196` | Named Soldier (Pious) | Player Captain | `man_men` (lost, Pious) | `We lit tallow for them by the cart. It settles the younger ones.` | **Pass.** | — |
| `talk.json:197` | Named Soldier | Player Captain | `man_men` (low) | `Thin. A few would slip into the brush tonight if the moon stayed under.` | **Pass.** | — |
| `talk.json:198` | Named Soldier (Merry) | Player Captain | `man_men` (low, Merry) | `Flat. I started a drinking song and nobody joined the chorus.` | **Pass.** | — |
| `talk.json:199` | Named Soldier | Player Captain | `man_men` (high) | `As tight as I've seen them. They'd wade a ford behind you right now.` | **Pass.** | — |
| `talk.json:200` | Named Soldier (Grim) | Player Captain | `man_men` (high, Grim) | `Too cheerful. Luck turns fast when men start bragging.` | **Pass.** | — |
| `talk.json:201` | Named Soldier | Player Captain | `man_home` | `{home}. Three cottages and a wet ditch. You'd trot through without looking.` | **Pass.** | — |
| `talk.json:202` | Named Soldier | Player Captain | `man_home` | `{home}. My mother still tells the priest I'm apprenticed to a wheelwright.` | **Pass.** | — |
| `talk.json:203` | Named Soldier (Pious) | Player Captain | `man_home` (Pious) | `{home}. My father laid the stone for the parish shrine with his own back.` | **Pass.** | — |
| `talk.json:204` | Named Soldier (Proud) | Player Captain | `man_home` (Proud) | `{home}. They'll know my name at the tavern there before I'm grey.` | **Pass.** | — |
| `talk.json:205` | Named Soldier (Grim) | Player Captain | `man_home` (Grim) | `{home}. Nothing left there worth the shoe-leather.` | **Pass.** | — |
| `talk.json:206` | Named Soldier (Gentle) | Player Captain | `man_home` (Gentle) | `{home}. My sister's still there. She pays the sexton a penny to write me twice a year.` | **Pass.** | — |
| `talk.json:207` | Named Soldier | Player Captain | `man_home` (far) | `{home} is a long road back. I stopped counting the miles.` | **Pass.** | — |
| `talk.json:208` | Named Soldier | Player Captain | `man_home` (near) | `{home}. Half a day's walk from here. I could smell the peat smoke if the wind shifted.` | **Pass.** | — |
| `talk.json:209` | Named Soldier | Player Captain | `man_tie` (Brothers) | `{other}? He dragged me out when the pike line folded. I owe him my hide.` | **Pass.** | — |
| `talk.json:210` | Named Soldier | Player Captain | `man_tie` (Kin) | `{other} is my cousin. His mother would skin me with a butter knife if I came home alone.` | **Pass.** | — |
| `talk.json:211` | Named Soldier | Player Captain | `man_tie` (Rivals) | `{other} calls out every man he drops. I keep my tally in my head. I'm ahead.` | **Pass.** | — |
| `talk.json:212` | Named Soldier (Proud) | Player Captain | `man_tie` (Rivals, Proud) | `{other}? Ask him who reached the breach first last week. Then ask me.` | **Pass.** | — |
| `talk.json:213` | Named Soldier | Player Captain | `man_tie` (Master) | `{other} is still green. Keeps his chin up too high. He'll learn if he lives.` | **Pass.** | — |
| `talk.json:214` | Named Soldier | Player Captain | `man_tie` (Lad) | `{other} showed me how to lock a shield rim. Still clips my ear when I drop it.` | **Pass.** | — |
| `talk.json:216` | Named Soldier | Nearby Men / Captain | `man_felled_captain` | `Their captain's down.` | **Pass.** | — |
| `talk.json:217` | Named Soldier (Steady) | Nearby Men | `man_felled_captain` (Steady) | `Their captain is down. Keep your dressing.` | **Pass.** | — |
| `talk.json:218` | Named Soldier (Bold) | Nearby Men | `man_felled_captain` (Bold) | `Their captain's down! Press them!` | **Pass.** | — |
| `talk.json:219` | Named Soldier (Grim) | Nearby Men | `man_felled_captain` (Grim) | `That's their captain. Next man.` | **Pass.** | — |
| `talk.json:220` | Named Soldier (Merry) | Nearby Men | `man_felled_captain` (Merry) | `Their captain! Somebody owes me a pint!` | **Pass.** | — |
| `talk.json:221` | Named Soldier (Pious) | Nearby Men | `man_felled_captain` (Pious) | `Their captain has fallen. Saints judge him.` | **Pass.** | — |
| `talk.json:222` | Named Soldier (Sly) | Nearby Men | `man_felled_captain` (Sly) | `Their captain's down. Remember where he fell.` | **Pass.** | — |
| `talk.json:223` | Named Soldier (Proud) | Nearby Men | `man_felled_captain` (Proud) | `I dropped their captain! Remember that!` | **Pass.** | — |
| `talk.json:224` | Named Soldier (Gentle) | Nearby Men | `man_felled_captain` (Gentle) | `Their captain is down. Let them yield.` | **Pass.** | — |
| `talk.json:225` | Named Soldier | Nearby Men | `man_felled_horse` | `Rider down.` | **Pass.** | — |
| `talk.json:226` | Named Soldier (Steady) | Nearby Men | `man_felled_horse` (Steady) | `Horseman down. Close the gap.` | **Pass.** | — |
| `talk.json:227` | Named Soldier (Bold) | Nearby Men | `man_felled_horse` (Bold) | `Pulled him straight out of the saddle!` | **Pass.** | — |
| `talk.json:228` | Named Soldier (Grim) | Nearby Men | `man_felled_horse` (Grim) | `Got the horseman. Next.` | **Pass.** | — |
| `talk.json:229` | Named Soldier (Merry) | Nearby Men | `man_felled_horse` (Merry) | `Came off that saddle like a sack of oats!` | **Pass.** | — |
| `talk.json:230` | Named Soldier (Pious) | Nearby Men | `man_felled_horse` (Pious) | `Rider down. Saints be praised.` | **Pass.** | — |
| `talk.json:231` | Named Soldier (Sly) | Nearby Men | `man_felled_horse` (Sly) | `Took his mount's legs. Never even looked down.` | **Pass.** | — |
| `talk.json:232` | Named Soldier (Proud) | Nearby Men | `man_felled_horse` (Proud) | `So much for his horse!` | **Pass.** | — |
| `talk.json:233` | Named Soldier (Gentle) | Nearby Men | `man_felled_horse` (Gentle) | `He's out of the saddle. Leave the horse be.` | **Pass.** | — |
| `talk.json:234` | Named Soldier | Nearby Men | `man_brother_down` | `{other}! They got {other}!` | **Pass.** | — |
| `talk.json:235` | Named Soldier (Steady) | Nearby Men | `man_brother_down` (Steady) | `{other} is down. Hold your ground.` | **Pass.** | — |
| `talk.json:236` | Named Soldier (Bold) | Nearby Men | `man_brother_down` (Bold) | `{other}! Break through to him!` | **Pass.** | — |
| `talk.json:237` | Named Soldier (Grim) | Nearby Men | `man_brother_down` (Grim) | `They killed {other}. They will pay for it.` | **Pass.** | — |
| `talk.json:238` | Named Soldier (Merry) | Nearby Men | `man_brother_down` (Merry) | `No. Not {other}.` | **Pass.** | — |
| `talk.json:239` | Named Soldier (Pious) | Nearby Men | `man_brother_down` (Pious) | `{other} is down. Saints keep him.` | **Pass.** | — |
| `talk.json:240` | Named Soldier (Sly) | Nearby Men | `man_brother_down` (Sly) | `{other}'s down. I marked the man who struck him.` | **Pass.** | — |
| `talk.json:241` | Named Soldier (Proud) | Nearby Men | `man_brother_down` (Proud) | `They dare touch {other}? Come on, then!` | **Pass.** | — |
| `talk.json:242` | Named Soldier (Gentle) | Nearby Men | `man_brother_down` (Gentle) | `{other}! Someone pull him back!` | **Pass.** | — |
| `talk.json:243` | Named Soldier | Rescuer / Nearby Men | `man_saved` | `Still breathing. Pull me up.` | **Pass.** | — |
| `talk.json:244` | Named Soldier (Steady) | Rescuer / Nearby Men | `man_saved` (Steady) | `On my feet. Back into the line.` | **Pass.** | — |
| `talk.json:245` | Named Soldier (Bold) | Rescuer / Nearby Men | `man_saved` (Bold) | `Still standing! Give me room!` | **Pass.** | — |
| `talk.json:246` | Named Soldier (Grim) | Rescuer / Nearby Men | `man_saved` (Grim) | `Not dead yet.` | **Pass.** | — |
| `talk.json:247` | Named Soldier (Merry) | Rescuer / Nearby Men | `man_saved` (Merry) | `Thought I'd seen my last sunrise. Not today.` | **Pass.** | — |
| `talk.json:248` | Named Soldier (Pious) | Rescuer / Captain | `man_saved` (Pious) | `Saints be thanked, and you, captain.` | **Pass.** | — |
| `talk.json:249` | Named Soldier (Sly) | Rescuer / Captain | `man_saved` (Sly) | `Good timing, captain. I owe you one.` | **Pass.** | — |
| `talk.json:250` | Named Soldier (Proud) | Rescuer / Captain | `man_saved` (Proud) | `I had my footing. Mostly. Thank you.` | **Pass.** | — |
| `talk.json:251` | Named Soldier (Gentle) | Rescuer / Captain | `man_saved` (Gentle) | `Thank you, captain. I thought I was done.` | **Pass.** | — |

---

## 4. Player Spoken Lines & Pleas (`Campaign/Audience.cs`)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `Audience.cs:13` | Player Captain | Lord | `Spoken["news"]` (2 lines) | `How goes the war?` / `What have your riders seen?` | **Pass.** | — |
| `Audience.cs:14` | Player Captain | Lord / Knight | `Spoken["walls"]` | `Whose walls are thin?` | **Pass.** | — |
| `Audience.cs:15` | Player Captain | Lord | `Spoken["hearts"]` | `Who is tired of their king?` | **Pass.** | — |
| `Audience.cs:16` | Player Captain | Lord / Kin | `Spoken["lords"]` | `Whom do you trust, and whom do you not?` | **Pass.** | — |
| `Audience.cs:17` | Player Captain | Lord | `Spoken["wants"]` | `What is it you want, {lord}?` | **Pass.** | — |
| `Audience.cs:18` | Player Captain | Lord | `Spoken["deal"]` | `I can help with that. You have my word.` | **Pass.** | — |
| `Audience.cs:19` | Player Captain | Lord | `Spoken["coffers"]` | `Here. Three hundred, and no interest.` | **Pass.** | — |
| `Audience.cs:20` | Player Captain | Lord | `Spoken["canvass"]` | `I need your vote for a friend of mine.` | **Pass.** | — |
| `Audience.cs:21` | Player Captain | Lord | `Spoken["repay"]` | `I owe you. Will silver settle it?` | **Pass.** | — |
| `Audience.cs:22` | Player Captain | Lord | `Spoken["repay_loan"]` | `I have your money.` | **Pass.** | — |
| `Audience.cs:23` | Player Captain | Lord | `Spoken["work"]` | `Is there work for my company?` | **Pass.** | — |
| `Audience.cs:24` | Player Captain | Lord | `Spoken["loan"]` | `I need four hundred crowns for a month.` | **Pass.** | — |
| `Audience.cs:25` | Player Captain | Lord | `Spoken["ride"]` | `Ride with me. You and all your men.` | **Pass.** | — |
| `Audience.cs:26` | Player Captain | Lord | `Spoken["men"]` | `Lend me a company for a fortnight.` | **Pass.** | — |
| `Audience.cs:27` | Player Captain | Lord | `Spoken["council"]` | `When the council hears my name, stand for me.` | **Pass.** | — |
| `Audience.cs:28` | Player Captain | Lord | `Spoken["passage"]` | `I need your seal, to cross your country unharmed.` | **Pass.** | — |
| `Audience.cs:29` | Player Captain | Lord | `Spoken["word"]` | `Speak of me to your king.` | **Pass.** | — |
| `Audience.cs:30` | Player Captain | Lord | `Spoken["esquires"]` | `Your young kinsmen want a war. Give them mine.` | **Flagged (Medium — Ambiguous Pronoun).** `"Give them mine"` sounds like `"give my kinsmen to them"` instead of `"send them to my war/company"`. | `Your young kinsmen want a war. Send them to ride with me.` |
| `Audience.cs:31` | Player Captain | Lord | `Spoken["remounts"]` | `My horses are spent. Let me have some of yours.` | **Pass.** | — |
| `Audience.cs:32` | Player Captain | Lord / Ruler | `Spoken["peace"]` | `This war has cost enough. End it.` | **Pass.** | — |
| `Audience.cs:33` | Player Captain | Lord | `Spoken["defect"]` | `Your king does not deserve you. Swear to mine.` | **Pass.** | — |
| `Audience.cs:34` | Player Captain | Hostile Lord | `Spoken["demand"]` | `Pay me, or fight me.` | **Pass.** | — |
| `Audience.cs:35` | Player Captain | Lord | `Spoken["gift"]` | `A hundred crowns, with my compliments.` | **Pass.** | — |
| `Audience.cs:36` | Player Captain | Lord | `Spoken["gift_horse"]` | `I brought you a horse. Mind the left side.` | **Pass.** | — |
| `Audience.cs:37` | Player Captain | Lord | `Spoken["insult"]` | `I have met swineherds with better manners.` | **Pass.** | — |
| `Audience.cs:38` | Player Captain | Suitor | `Spoken["court"]` | `Walk with me a while.` | **Pass.** | — |
| `Audience.cs:39` | Player Captain | Suitor / Head | `Spoken["hand"]` | `I would speak to your house of marriage.` | **Pass.** | — |
| `Audience.cs:40` | Player Captain | Captive Lord | `Spoken["free"]` | `Give {him} {his} sword and {his} horse. Go home.` | **Flagged (High — Addressee Mismatch).** Mixes 3rd person (`Give him his sword`, as if telling a guard) with 2nd person (`Go home.`, to the captive). | `Take your sword and your horse. Go home.` |
| `Audience.cs:41` | Player Captain | Captive Lord | `Spoken["parole"]` | `Half the ransom, and your word not to fight me.` | **Pass.** | — |
| `Audience.cs:45` | Player Captain | (UI instruction) | `Pleas[""]` | `Ask it plainly.` | **Flagged (High — Voice/Channel Mismatch).** Every other `Plea` is a first-person spoken line to the lord; this is a UI meta-instruction. | `I am asking plainly, without bribes or threats.` (or `Hear me out plainly.`) |
| `Audience.cs:46` | Player Captain | Lord | `Pleas["honour"]` | `You know what is right here. So do I.` | **Pass.** | — |
| `Audience.cs:47` | Player Captain | Lord | `Pleas["glory"]` | `They will sing about this.` | **Pass.** | — |
| `Audience.cs:48` | Player Captain | Lord | `Pleas["faith"]` | `The saints see what we do with our chances.` | **Pass.** | — |
| `Audience.cs:49` | Player Captain | Lord | `Pleas["fear"]` | `Look at my men, and think about the winter.` | **Flagged (Medium — Muddy Threat).** `"think about the winter"` is obscure as an intimidation plea in any season. | `Look at my spears, and think before you refuse.` |
| `Audience.cs:50` | Player Captain | Lord | `Pleas["gold"]` | `There is a purse of a hundred in it, whatever you answer.` | **Pass.** | — |
| `Audience.cs:51` | Player Captain | Lord | `Pleas["promise"]` | `Do this, and I will help you get what you want.` | **Pass.** | — |
| `Audience.cs:112-117` | Player Captain | Lord | `Sub` menu openers (4 lines) | `You owe me a favour.` / `I would ask a favour.` / `Tell me how things stand.` / `I came about money.` / `One more thing, before I go.` | **Pass.** | — |

---

## 5. Hardcoded Spoken Lines (`Campaign/Talk.cs`)

| Source | Who (Speaker) | To Whom (Addressee) | Context / Trigger | Line (verbatim) | Direct & Clear? / Dialogue Critique | Suggested Rewrite (if needed) |
|---|---|---|---|---|---|---|
| `Talk.cs:184` | Captive Lord (Cruel) | Player Captain | `CaptiveGreeting` (Cruel) | `Enjoy it. I keep a list.` | **Pass.** | — |
| `Talk.cs:184` | Captive Lord (Honourable) | Player Captain | `CaptiveGreeting` (Honourable) | `You beat me fairly. Name the terms, and I will keep them.` | **Pass.** | — |
| `Talk.cs:185` | Captive Lord (Greedy) | Player Captain | `CaptiveGreeting` (Greedy) | `Let us talk about the price. It is always a price.` | **Pass.** | — |
| `Talk.cs:185` | Captive Lord (Reckless) | Player Captain | `CaptiveGreeting` (Reckless) | `One more charge and it would be you in this tent.` | **Pass.** | — |
| `Talk.cs:186` | Captive Lord | Player Captain | `CaptiveGreeting` (Opinion >= 20) | `I never thought to see you from this side of the rope.` | **Pass.** | — |
| `Talk.cs:186` | Captive Lord | Player Captain | `CaptiveGreeting` (Opinion <= -20) | `Say what you came to say, and let me be.` | **Pass.** | — |
| `Talk.cs:186` | Captive Lord | Player Captain | `CaptiveGreeting` (Default) | `Your men feed me well enough. What do you want?` | **Pass.** | — |
| `Talk.cs:193` | Companion | Player Captain | `OriginReaction` (`drillmaster` / `sellsword`) | `Good to march under a captain who knows the ranks.` | **Pass.** | — |
| `Talk.cs:194` | Companion | Player Captain | `OriginReaction` (`surgeon`) | `The men say you sew up your own. I can respect that.` | **Pass.** | — |
| `Talk.cs:195` | Companion | Player Captain | `OriginReaction` (`sapper`) | `You know walls better than most engineers.` | **Pass.** | — |
| `Talk.cs:196` | Companion | Player Captain | `OriginReaction` (`lance`) | `I have seen you ride. Keep the horse ahead of us.` | **Pass.** | — |
| `Talk.cs:197` | Companion | Player Captain | `OriginReaction` (`bow`) | `Steady eye on the bow, captain.` | **Pass.** | — |
| `Talk.cs:198` | Companion | Player Captain | `OriginReaction` (`great`) | `That greatsword leaves little room to argue.` | **Pass.** | — |
| `Talk.cs:199` | Companion | Player Captain | `OriginReaction` (`pole`) | `A captain who fights in the pike line earns his men's trust.` | **Flagged (Low — Gender).** Hardcodes `his` for `Captain`. | `A captain who fights in the pike line earns the men's trust.` |
| `Talk.cs:203` | Lord | Player Captain | `OriginReaction` (`deserter`, homeland) | `Your old banner has not forgotten you.` | **Pass.** | — |
| `Talk.cs:204` | Lord | Player Captain | `OriginReaction` (`outlaw`) | `I know what roads you used to work.` | **Pass.** | — |
| `Talk.cs:205` | Lord | Player Captain | `OriginReaction` (`highborn` / `disinherited`) | `Your house's name still carries weight in the hall.` | **Pass.** | — |
| `Talk.cs:206` | Lord | Player Captain | `OriginReaction` (`tourney` / `hedge_knight`) | `I have heard of your lance in the lists.` | **Pass.** | — |
| `Talk.cs:207` | Lord | Player Captain | `OriginReaction` (`cloister` / `pilgrim`) | `A captain who keeps the faith is welcome at my fire.` | **Pass.** | — |
| `Talk.cs:208` | Lord | Player Captain | `OriginReaction` (`steward` / `guild`) | `A captain who can read a ledger is rare enough.` | **Pass.** | — |
| `Talk.cs:209` | Lord | Player Captain | `OriginReaction` (`lance`) | `You sit a warhorse like a man of rank.` | **Flagged (Medium — Gender).** Hardcodes `man` for `Captain`. | `You sit a warhorse like one of noble rank.` |
| `Talk.cs:210` | Lord | Player Captain | `OriginReaction` (`great`) | `Few captains swing a two-hander in the press.` | **Pass.** | — |
| `Talk.cs:211` | Lord | Player Captain | `OriginReaction` (homeland, not contracted) | `You were born to our hills. You should be flying our colours.` | **Pass.** | — |
| `Talk.cs:550` | Suitor | Player Captain | `Court` (failed) | `She is polite, and no more.` | **Flagged (High — Gender).** Hardcodes `She` even when `Captain.Female` is true and `ch` is a male suitor. | Use `{(ch.Female ? "She" : "He")} is polite, and no more.` |
| `Talk.cs:553` | Suitor | Player Captain | `Court` (3/3) | `She smiles: you may speak to her house.` | **Flagged (High — Gender).** Hardcodes `She`/`her` even when `ch` is male. | Use `{(ch.Female ? "She" : "He")} smiles: you may speak to {(ch.Female ? "her" : "his")} house.` |

---

## 6. Speaker / Addressee Wiring & UI Text (`Talk.cs`, `Dialogue.cs`, `Negotiation.cs`, `MapScreen.*.cs`)

- **`Campaign/Talk.cs`:**
  - **L171 (`Fill`):** `{you}` resolves to `"my lord"` when `Captain.Contract >= 0 && this.Rank >= Ironfield.Rank.Lord`, else `"captain"`. **Flagged (Low):** Never uses `"my lady"` when `Captain.Female` is true.
  - **L286-288 (`CannotAsk`):** Hardcodes `"COURT HER FIRST"`, `"NOBODY CAN GIVE HER HAND"`, `"YOU CALLED ON HER TODAY"` instead of checking `ch.Female`.
  - **L566-567 (`MarryInto`):** Memory string hardcodes `"married my daughter"` regardless of `ch.Female`.
  - **L219-221 (`SettlementWelcome`):** Uppercase steward/watch notices (`"THE STEWARD EYES YOU COLDLY: YOUR OLD BANNER REMEMBERS."`, etc.) — clear, atmospheric.
- **`Campaign/Dialogue.cs`:**
  - **L185-187 (`ChooseDialogue`):** Deducts `goldCost` on `action == "resolve_peace"`, but has no `goldGain` path for `parley_caravan.caravan_toll`.
  - **L133-146 (`FormatDialogueText`):** Calls `Fill` then replaces `{he}/{He}/{his}/{His}/{him}/{party}/{price}/{halfprice}`. Note: `parley_bandit_highwaymen.haggle_ok` uses `{realm}` on a bandit (`Faction == -1`), which falls back to `"my people"`.
- **`Campaign/Negotiation.cs`:**
  - Contains no spoken character dialogue; all strings are uppercase employer/UI status notices (`"THEY WILL HEAR NO MORE OF IT."`, `"AGREED: PAY RAISED TO ..."`, `"THE EMPLOYER LOST PATIENCE AND PULLED THE OFFER."`, `"THEY REFUSE — THEIR PATIENCE WEARS THIN."`). Clear and unambiguous.
- **`MapScreen.Talk.cs`:**
  - **L199-200:** Hardcodes `"Your sergeant, low: ..."` and ignores `ij.Who` (`DialogueInterject.Who`). Fine while all interjects are `"Sergeant"`, but would break if another interjector were added.
  - **L145:** On `action == "to_topics"`, `talkScene` is cleared without overwriting `talkSaid`, so the lord's closing court line remains visible above the topic menu — good continuity.
  - **L348, L366-367:** Properly branches `he`/`she` and `him`/`her` for `ch.Female`.
- **`MapScreen.Audience.Hall.cs`, `MapScreen.Encounter.cs`, `MapScreen.Dialogs.cs`:**
  - `MapScreen.Audience.Hall.cs`: Purely visual/layout; no spoken dialogue strings.
  - `MapScreen.Encounter.cs`: `FoeLine(e)` delegates to `Campaign.GrudgeOf`, `Nature.Line`, `Campaign.BandQuip`; buttons/tooltips (`CHALLENGE`, `TALK`, `PARLEY`) are clear.
  - `MapScreen.Dialogs.cs`: `MeetingPanel` (caravans/pilgrims), `SiegePanel`, `BeatPanel`, and `GameOverPanel` contain UI labels/notices only; all clear and properly wired.
