# Living World & Single-Player Activities (plan)

Owner's brief (2026-12-01): There are too few single-player activities, and because AI lords only fight, patrol, refit, or sit alone in their halls, the world of Roven feels small. Build a connected suite of world-rooted activities — anchored by cultural **Tournaments** — that both **the player and the AI world** actively partake in.

> **Status (2026-12-01 — As Built: LW1–LW10):**
> - **LW1 (World Gatherings Spine):** `Campaign/Gatherings.cs`, `CampaignState.Gatherings` / `RealmChampions` / `WorldRng` / `NextGatheringId`, `Party.GatheringId`, seasonal 3–4 gathering scheduler, `LordThink` `"attend"` travel (`CampaignAI.cs`), `HallFolk` visiting-lord hook (`Talk.cs`), tavern gathering rumours (`Town.cs`), gilt map badges (`MapScreen.Gatherings.cs`), Realm Map World Calendar (`MapScreen.Atlas.cs`).
> - **LW2–LW3 (7-Culture Tournaments & 3D Lists Arena):** `Campaign/Tournaments.cs`, `MapScreen.Tournament.cs`, `World.Arena.cs` (timber lists ring, 6 heraldic pavilions flying attending lords' banners, central joust tilt rail), 8-entrant brackets with real AI lords, Order champions & sponsored companions, wagering, Reigning Champion titles, Brevon Patron / Vespra Favour / Skar Beast-Ring / Naryn Mounted Archery / Qadir Sun Games / Brinemere Free-Company Proving (+15% pay) / Tarn Pass Trials, auto-return to bracket between rounds (`MapScreen.Report.cs`), fief hosting.
> - **LW4 (Practice Arena & Tavern Dice):** `Campaign/Arena.cs`, `MapScreen.Arena.cs` (`ARENA` tab in towns/castles: Pit Brawl 1v3, Mounted Tilt, Archery Bout, Companion Sparring), **Crowns & Bones** 3-dice tavern game with cultural house rules & visiting-lord favour stakes (`MapScreen.Tavern.cs`).
> - **LW5–LW6 (Royal Hunts & Grand Feasts):** `Campaign/Hunts.cs` & `MapScreen.Fair.cs` (tracking approaches, playable hunt clearing battle with attending AI lords, trophy spoils, wildness drop, cultural reactions, AI hunt resolution); `Campaign/Feasts.cs` & `MapScreen.Talk.cs` (3D Hall filled with attending lords, Recite Deeds from `Legends.cs`, Present Gifts, Throw Down the Glove for Dawn Duels, fief hosting).
> - **LW7–LW9 (Trade Fairs, Smuggling, Vigils & Ruin Delves):** `Campaign/Fairs.cs` & `MapScreen.Fair.cs` (seasonal Fairs, 4-lot Live Auction bidding against AI lords, +35% exotic goods price surge in `Goods.cs`, wartime Blockade Running with stealth/picket skirmish); `Campaign/Vigils.cs`, `BattleArena.cs`, `World.Arena.cs`, `MapScreen.Event.cs` & `MapScreen.Gatherings.cs` (travelling Relic Processions, playable 3-wave dusk-to-dawn Night Vigils at standing-stone shrines with solo Aura breakthrough, and Small-Squad Ruin Delves against Kobs, Draugs, or Hollow Crown cells).
> - **LW10 (Verification):** `Tests/LivingWorldTests.cs` (`LivingWorldGatherings`, `LivingWorldTournaments`, `LivingWorldArenaAndDice`, `LivingWorldHuntsFeastsFairsVigils`), UI screenshots checked (`overflow.txt` 0 bytes), `tools/check.sh`.

> **Scope decisions:**
> - **In:** Shared World Gatherings & Calendar spine (AI lords visibly travel and participate), 7-culture Tournaments, Always-Available Arena & Tavern Dice, Royal Hunts, Grand Feasts / Tings / Councils, Great Trade Fairs / Live Auctions / Smuggling, Relic Processions & Night Vigils, and Small-Squad Ruin Delves & Named Manhunts.
> - **Out:** Arcane Tide Surges / Well contests (dropped per owner).

---

## Core Design Principle: One Living World Spine

Activities should **not** be isolated menu minigames. Every major activity runs on one shared **World Gathering** simulation:

1. **Scheduled & Seasonal:** 2–4 gatherings are announced or active across Roven at any time (tied to seasons and realm state: spring Lists, summer Naadam/Fairs, autumn Hunts/Fairs, winter Feasts/Tings/Vigils).
2. **AI Lords Travel & Compete:** Lords take an `"attend"` task in `LordThink` (`CampaignAI.cs`), visibly marching across the map to the host town, lodge, or shrine. Their departure leaves borders thinner — creating real strategic windows.
3. **The World Moves Without You:** If you are on the other side of Roven, the gathering still resolves with the attending AI lords. A real lord wins the tournament, claims the beast trophy, wins an auction relic, or suffers a wound/grudge. You hear about it in taverns and read it in the Chronicle — and meet the reigning champion later on the road.
4. **Pulls Players Into Existing Systems:** Every activity feeds directly into `Battle` / `Duels`, `Named Men` & `Companions`, `Audience` & `Favours`, `Goods` & `Armoury`, `Aura` & `Knight Orders`, `Legends`, `The Wild`, and `Fiefs`.

---

## Phases Overview

| Phase | Name | What It Delivers |
|---|---|---|
| **LW1** | World Gatherings & Calendar Spine | `WorldGathering` state, seasonal scheduler, map markers, World Calendar strip, tavern rumour hooks, AI lord `"attend"` travel, headless AI resolution, Chronicle news |
| **LW2** | Cultural Tournaments — Engine & Brackets | Full 8/16-entrant tournament system replacing the old `Town.cs` 1-fight stub; real AI lord & Order champion entrants; wagering; companion/sergeant entrants; titles, rivalries & fief hosting |
| **LW3** | Cultural Tournaments — 7 Realm Formats & Lists Arena | Distinct playable formats for all 7 realms (Lists, Rose Court, Blood-Ring, Naadam, Sun Games, Free-Company Proving, Pass Trials) + upgraded `Lists` 3D arena (palisades, pavilions, banners, tilt rail) |
| **LW4** | Always-Available Town Life: Arena & Tavern Dice | `ARENA` tab in every town/castle (spar companions/sergeants, pit brawls, bow/lance drills) + playable **Crowns & Bones** tavern dice game (wager coin, horses, or lord favours) |
| **LW5** | Royal Hunts & Great Beast Drives | Scheduled & fief-hosted beast hunts (`THE_WILD` hook), AI lords riding out to hunt, tracking beat, playable small-band hunt battle with Trophy Race, spoils & cultural taboos |
| **LW6** | Grand Feasts, Tings & Realm Assemblies | Multi-lord gatherings inside the 3D painted Audience Hall (`HallFolk` extended), Recite Deeds (`Legends`), House gifts, Dawn Duel challenges, hosting fief feasts |
| **LW7** | Great Trade Fairs, Live Auctions & Smuggling | Rotating seasonal Fairs, live bidding against AI lords for named gear/horses/relics/mercs, regional price surges, wartime blockade running / smuggling |
| **LW8** | Relic Processions & Night Vigils | Travelling pilgrim & Order relic columns on the map + playable dusk-to-dawn survival **Night Vigil** fights at shrines/barrows (solo option for Aura Wall breakthrough) |
| **LW9** | Small-Squad Ruin Delves & Named Manhunts | Playable captain + companions + named-men combat delves inside major `ruin`/`battlefield` sites (Kobs, Draugs, Hollow Crown) + multi-clue tavern manhunts for named outlaws/duellists |
| **LW10** | Balance, AI Pacing & Polish | Verify `--selftest`, `--realms`, `--pacing`, `--balance`, save round-trip, UI screenshot pass (`overflow.txt` clean), codemap & docs |

---

## LW1. World Gatherings & Calendar Spine

### Data Model (`Campaign/Gatherings.cs`, persisted in `CampaignState`)

```csharp
public enum GatheringKind { Tournament, Hunt, Feast, Fair, Pilgrimage }
public enum GatheringPhase { Announced, Open, Resolved }

public sealed class WorldGathering
{
    public int Id;
    public GatheringKind Kind;
    public GatheringPhase Phase;
    public string Culture = "";       // realm people id ("azure", "crimson", "northern", ...)
    public string Title = "";         // e.g. "The Grand Lists of Solstice"
    public int SettlementId = -1;     // host town/castle/village (or destination for Pilgrimage)
    public int HostCharId = -1;       // lord, ruler, or player (-2) hosting it
    public int TargetId = -1;         // Hunt: monster party id; Pilgrimage: procession party id or site id
    public float AnnouncedAt, OpensAt, EndsAt; // Campaign S.Hours
    public int Purse;                 // base coin prize / budget
    public bool PlayerHosted;
    public List<int> AttendingLords = new();   // Party ids of lords riding to or at the gathering
    public List<int> ArrivedLords = new();     // Party ids currently arrived
    public int WinnerCharId = -1;              // resolved champion / trophy taker
    public string Summary = "";                // Chronicle line when resolved
}
```

Added to `CampaignState`:
- `public List<WorldGathering> Gatherings = new();` (active + last ~12 resolved for history/chronicle)
- `public Dictionary<string, int> RealmChampions = new();` (people/faction id → reigning champion `Character.Id`)
- `public float NextGatheringAt;`

Added to `Party`:
- `public int GatheringId = -1;`

Added to `Character`:
- `public int TournamentWins, HuntTrophies;`

### Scheduling Rules (Deterministic via `Rng.Mix` / `Campaign.rng`)
- Target **2–4 active/announced gatherings** across Roven at all times (never more than 1 of the same kind in the same realm simultaneously, and never in a besieged settlement).
- Announcement window: **7–10 days** before `OpensAt` (long enough for both the player and nearby AI lords to ride there across the map). Open duration: **5–7 days**.
- **Seasonal weights:**
  - **Spring:** Brevon Lists, Relic Processions, Qadir Bazaars.
  - **Summer:** Naryn Grass Gatherings, Brinemere Free-Company Provings & Fairs, Tarn Pass Trials.
  - **Autumn:** Royal Hunts (before winter), Harvest Trade Fairs, Vespra Rose Courts.
  - **Winter:** Skar Midwinter Tings & Blood-Rings, Grand Feasts across realms, Night Vigils.

### AI Lord Attendance (`CampaignAI.cs` `LordThink`)
- When a gathering is `Announced`, eligible lords (same realm, or neutral peaceful neighbours for Fairs/Tournaments) are invited up to a cap (`4–8` lords depending on kind, **never more than ~35% of a realm's active lords** so war fronts stay healthy).
- Priority in `LordThink`: below `flee`, `ArmyThink`, `OrderMarches`, `siege`, `follow`, `reinforce`, `refit`, and active war defence of own invaded province; **above** `hall` and peacetime `patrol`.
- Trait affinities:
  - `Reckless` / `Proud` / `Ambitious` → strongly drawn to **Tournaments** and **Hunts**.
  - `Honourable` / `Pious` → drawn to **Feasts** and **Pilgrimages**.
  - `Cautious` / `Greedy` → drawn to **Fairs** and **Feasts**.
- On the map: lords show task `"attend"`, hover reads `"RIDING TO THE GRAND LISTS AT SOLSTICE"`. When within arrival radius of `SettlementId`, they add to `ArrivedLords` and hold there until the gathering ends (appearing inside the town's 3D `HallFolk`).
- If war breaks out on their border or the host town is besieged, lords immediately break off to defend — and a besieged gathering is cancelled with a Chronicle entry.

### Map & UI Visibility (`MapScreen.Hud.cs`, `MapScreen.Atlas.cs`, `Campaign/Town.cs`)
- **Map Markers:** Distinct heraldic pavilion/horn/goblet/scales/lantern badge above host settlements (subtle gold pulse when `Open`, muted banner with countdown `"IN 4D"` when `Announced`).
- **World Calendar Drawer (small strip on Realm Map `M` & toggleable HUD pill):** Lists active & upcoming gatherings across Roven with realm shield, kind, days left, known attending lords, and one-click `RIDE THERE`.
- **Tavern Rumours (`Town.cs` `Rumours`):** Automatically inject nearby/realm gatherings with `FOLLOW` support.

---

## LW2 & LW3. Cultural Tournaments & Contests of Arms

Replaces the current single-skirmish `PrepareTournament` stub in `Campaign/Town.cs` with a full tournament system (`Campaign/Tournaments.cs`, `MapScreen.Tournament.cs`).

### Entrant Roster (8 or 16 Contestants)
1. **Attending AI Lords** who arrived at the town (real stats via `LordChampion`, real `EnemyArms`, `PortraitPainter` face, `EnemyVoice`, `EnemyAura`, `EnemyForms`).
2. **Local Knight Order Champions** if a Chapter House is nearby (Silver Lily, Red Rose, Wolfsworn, Burning Falcon, Sky-Sworn, Lanterns, Knights of Tarn).
3. **Named Free Champions** generated deterministically for the host culture to fill remaining slots.
4. **The Player** + optionally **up to 2 Companions or Named Sergeants** you sponsor (small entry fee; they earn XP/Arms/Deeds, fight beside you in team rounds, and can advance through solo brackets — you might even face your own companion in the Final!).

### The 7 Cultural Formats (3 Rounds each, ~3–5 minutes total)

| Culture | Contest Name | Round 1 | Round 2 | Final | Signature Reward / Twist |
|---|---|---|---|---|---|
| **Brevon** (`azure`) | **The Grand Lists** | 4v4 Team Mélée (blunt steel, with your companions/sergeants) | Mounted Lance Tilt (`DuelMounted`) | 1v1 Champion's Bout | Crown a **Patron of the Lists** (+20 house opinion / courtship leap) |
| **Vespra** (`crimson`) | **The Rose Court** | 1v1 Blade Bout (no shields) | 1v1 Blade Bout | 1v1 Master's Duel (Red Rose judge) | Claim a **Favour** (`Owe +1`) from the finalist or legally settle a grudge |
| **Skar** (`northern`) | **The Blood-Ring** | 1v1 Axe & Shield Ring | 1v1 Shieldless Bout | Jarl's Champion **or** optional **Beast-Ring** (captured Crag-Bear) | Double renown & Jarl standing for taking the Beast-Ring |
| **Naryn** (`steppe`) | **The Grass Gathering** | **Mounted Archery Trial** (ride circuit hitting targets on timer) | 1v1 Unmounted Close Bout | 3v3 Mounted Skirmish | Pedigreed steppe warhorse prize; Free Banner / Saltman tension |
| **Qadir** (`southern`) | **The Sun Games** | Mounted Javelin / Lance Pass | 1v1 Curved-Blade Duel | 4v4 Oasis Guard Mélée | Highest coin purses & wager caps in Roven |
| **Brinemere** (`league`) | **Free-Company Proving** | 8v8 Company Drill Skirmish (your Named Men!) | 10v10 Tactical Hold | 12v12 Grand Proving vs Lanterns/Mercs | Raises contract pay +15% for 30 days & discounts Brinemere mercs |
| **Tarn** (`order`) | **The Pass Trials** | 1v2 Bridge Defence (no Craft, no horse) | 1v3 Endurance Bout | Hold the Pass vs Knight-Brother waves | Counts directly for **Aura Wall breakthrough** & Tarn favour |

### Tournament Loop & UI (`MapScreen.Tournament.cs`)
- **Tournament Tab (`TOURNAMENT`)** appears in the host town while `Open` (and `HOST TOURNEY` appears in your `FIEF` tab for landed players).
- **Bracket Screen:** Shows the 8/16-slot tree with real portraits, house shields, titles, and next-opponent scouting (weapon, Aura tier, traits, grudge status).
- **Wagering:** Before each round, wager `50 / 150 / 300` crowns on yourself (odds scale by opponent strength vs yours), or wager on AI bouts if you are wounded or spectating.
- **Playable Combat (`BattleOptions.Tournament = true`):**
  - Blunt weapons: nobody dies, no permanent maiming, Captain is never captured. Knocked-out men take light bruises (`Fallen / 3` wounded for 1 day).
  - **Upgraded `TerrainParams.Lists` Visuals (`BattleArena.cs` / `BattleScreen.Draw.cs`):** Timber palisade ring, coloured heraldic pavilions around the perimeter flying the **actual banners of attending lords**, sand/turf arena floor, central tilt rail during mounted jousts, and crowd roar audio on heavy hits/knockdowns.
  - **Mounted Archery Trial (Naryn):** Small dedicated arena mode spawning static & swinging straw/painted targets along a galloping ring with a 45-second timer and hit-score counter (reuses arrow physics + mounted riding directly!).
- **Outcomes & World Ripples:**
  - Purse (`350–900` crowns by town prosperity + wagers) + guaranteed cultural **Fine / Masterwork / Named** gear piece or pedigreed warhorse.
  - **Reigning Champion Title:** Saved in `S.RealmChampions[culture]`. Guards, lords, and tavern bards remark on it; beating the reigning champion grants bonus renown & a Legend verse (`Legends.cs`).
  - **Rivalries & Grudges:** Unhorsing a `Proud` or `Reckless` lord risks a grudge (`-10` opinion + `"Swore to unhorse you"`), while beating an `Honourable` lord earns respect (`+8` opinion).
  - **Hosting in Your Fief:** Costs `600` crowns, sets a 7-day `Announced` tournament at your town/castle, pulls neighbouring lords to your hall, boosts town prosperity (`+4`) and refreshes Castle Esquires.

---

## LW4. Always-Available Town Life: Practice Arena & Tavern Dice

So *every* town or castle visit has playable single-player content even between major gatherings.

### 1. The Yard / Practice Arena (`ARENA` Tab in Towns & Castles, `Campaign/Arena.cs`)
Instant, zero-risk blunted bouts in the 3D arena (cooldown: once per day per town for paid bouts; unlimited for free sparring):
- **Spar Your Household:** Pick any fit **Companion** or **Named Sergeant** to duel 1v1. Tests your current kit/weapons/Aura forms in real combat, trains `Arms`, and builds companion **Bond & Spirits** (`+2`).
- **Pit / Yard Brawl:** Enter a 1v3 or 6-man free-for-all against local sellswords & apprentices. Pays modest early-game coin (`30–120` crowns by standing) — giving a broke Free Company a scrappy way to pay wages without waiting for bandits.
- **Weapon & Riding Drills:** 45-second archery target gallery (`Bowcraft` XP) or mounted ring-tilting (`Riding` XP) — gives players an active, fun way to train captain skills directly.

### 2. Tavern Dice — "Crowns & Bones" (`MapScreen.Tavern.cs`, `Campaign/Arena.cs`)
A crisp 60-second dice minigame right inside the Tavern tab (no separate scene load):
- **Rules (Push-Your-Luck medieval 3-dice game, 3 rounds):** Roll 3 ivory/bone dice; triples ("Crowns") beat pairs ("Knights") beat high sum ("Levies"). One reroll of chosen dice per round, with a single raise/fold beat.
- **Cultural House Rules:** Brevon (*Abbot's Pair*: double 6s trigger bonus pot), Skar (*Oar-Cast*: high-risk double-or-nothing), Brinemere (*Doge's Ledger*: side-insurance), Qadir (*Sun-Roll*: exact-sum jackpots).
- **Opponents & Stakes:**
  - *Taproom Regulars:* Small coin (`20–80c`), safe way to kill time.
  - *Travelling Merchant:* High coin (`100–250c`) or a lot of rare `Goods`.
  - *Visiting Lord (when a lord is in town!):* Play for a **free Favour**, a **warhorse**, or **secret military intel** (winning against a `Cautious` lord earns respect; beating a `Greedy` lord stings their pride).

---

## LW5. Royal Hunts & Great Beast Drives (`Campaign/Hunts.cs`)

Ties directly into `THE_WILD.md` (`Wild.cs`, `Crisis.cs`, `Goods.cs`, `Monsters.cs`).

- **Trigger:** Spawns automatically when a province has a high-tier monster (`Crag-Bear`, `Great Boar`, `Stoneback`, `Brood-Widow`, `Crag-Wyrm`, `Werewolf`, or Legendary Apex) or when a landed player calls a Hunt from their `FIEF` tab (`300c`).
- **World Participation:** 3–5 lords ride to the nearest castle/village staging ground, then march together into the quarry's province. If unresolved by the player, the AI resolves the hunt: one lord claims the trophy (+renown, `HuntTrophies++`), or the beast mauls/wounds a lord and escapes!
- **Player Experience:**
  1. **Meet at the Hunting Lodge / Village:** See which lords joined and what quarry you're hunting (with `QuarryHint` weakness info from `WI4`).
  2. **The Track (1 quick tactical choice):** Your Scout companion or `poacher`/`marcher` origin unlocks the best approach:
     - *Dawn Ambush* (catches Stonebacks/Draugs in daylight; player deploys close on high ground).
     - *Smoke the Den* (forces spiders/boars/bears out panicked, `-15` starting morale).
     - *Ride It Down* (open clearing, cavalry allowed, fast trophy race).
  3. **Playable Hunt Battle:** Small-scale combat — your Captain, Companions, up to 8 handpicked hunters/named men, and small 4-man hunting retinues from the attending AI lords fighting alongside you against the apex quarry + its pack.
  4. **Trophy Race:** Whoever lands the killing blow claims the **Apex Trophy** (big renown, `Goods` spoil bundle, +15 host opinion, camp feast trigger, Smith mark ingredient).
- **Cultural Ripples:** Hunting **Grim-Wolves** angers Naryn lords (`-10`); slaying a **Crag-Bear** or **Stoneback** in Skar earns bonus Jarl standing (`+12`).

---

## LW6. Grand Feasts, Tings & Realm Councils (`Campaign/Feasts.cs`)

Solves the map-chasing friction of high politics by turning `MapScreen.Audience.Hall.cs` into a bustling court.

- **Trigger:** Called after a realm wins a war, celebrates a royal wedding, or enters winter truce (plus player-hosted Feasts in own castle/town for `450c`).
- **Cultural Flavours:** *Grand Feast* (Brevon), *Signorial Banquet* (Vespra), *Seasonal Ting* (Skar), *Oasis Majlis* (Qadir), *Great Kurultai* (Naryn), *Great Counting* (Brinemere), *Chapter Convocation* (Tarn).
- **World Participation:** 4–8 lords + marriageable kin physically travel to the host seat and stay 5–7 days. `Campaign.HallFolk(Settlement s)` is extended to include all lords currently in `ArrivedLords` — so when you walk into the 3D Hall, it is visibly packed with named lords and ladies you can click and converse with!
- **Feast Actions (1–2 per gathering, shown in a compact Hall Feast bar):**
  - **Recite Your Deeds:** Pick one of your real recorded verses from `Legends.cs` to tell the hall. Every lord present reacts according to their traits (Honourable lords love single combat & monster slaying; Reckless lords love outnumbered wins; Cautious lords admire sieges/defence) — lifting opinion across the room and earning renown.
  - **Toast a House / Give Spoils:** Present silver plate or a monster trophy to a noble house for immediate realm-wide standing & marriage courtship progress.
  - **Throw Down the Glove:** Publicly challenge a rival lord present in the hall → schedules an honourable **Dawn Duel** (`PrepareDuel`) outside the walls the next morning, watched by the court!
- **Wartime Opportunity:** Rival feasts are announced in rumours — raiding a realm's border while its lords are feasting at the capital is a real sandbox tactic.

---

## LW7. Great Trade Fairs, Live Auctions & Smuggling (`Campaign/Fairs.cs`, `MapScreen.Fair.cs`)

- **Great Trade Fairs:** Seasonal 7-day events rotating across major towns & ports (*Brinemere Salt Fair*, *Qadir Spice Bazaar*, *Vespra Steel Market*, *Brevon Abbey Fair*, *Naryn Horse Fair*). Extra caravans & merchant ships travel toward the Fair; bandits & corsairs patrol the approaches.
- **Regional Trade Surge:** During a Fair, the host region's staple goods sell at `-30%` while foreign/exotic goods buy at `+60%` — rewarding players who haul cargo across Tarn Pass or by sea and fight off ambushers along the way.
- **Live Auction (`FAIR` Tab):**
  - 4 rare lots per Fair: e.g., a **Masterwork/Named weapon or armour**, a **pedigreed regional warhorse**, a **Saint's Relic**, an **exotic monster-spoil crate**, or a **charter to hire a rare foreign/Ettin company**.
  - Turn-by-turn bidding against 2–3 attending AI lords (each has a hidden ceiling derived from their gold & traits). Outbidding a rival lord can earn grudges; winning gives immediate tangible upgrades and a true mid/late gold sink!
- **Wartime Smuggling / Blockade Running:**
  - When a town is **Besieged** (or under `Unrest >= 50`), approaching it offers **Run the Blockade** (delivering 5+ days of food or arms/armour `Goods`).
  - Uses a stealth/speed check (`Scout` companion, `Bayfolk`/`Fenmen` homeland, night hour bonus). Success pays **2.5× market value + huge town/lord favour**; getting caught launches a sharp **nighttime picket skirmish** (break through the besiegers' outpost or lose the cargo). Violates `no_rob`/`contract` vows if smuggling to your employer's enemy.

---

## LW8. Relic Processions & Night Vigils (`Campaign/Vigils.cs`)

Grounds Roven's faiths, saints, Knight Orders, and the Unquiet in active gameplay.

- **Relic Processions (`GatheringKind.Pilgrimage`):**
  - Periodically, a Vigil Abbey or Tarn Chapter spawns a visible **Procession Party** (pilgrims + Silver Lily / Tarn escort) marching from a town to a famous Saint's Shrine or Tarn Pass.
  - Bandits and Unquiet bands are drawn toward the procession. You can **Join & Escort** it on the map — arriving safely grants Faith standing, Order favour, full wound healing, `-Omen`, and reduces **Black Flame** madness.
- **Keep the Night Vigil (Playable Survival Battle):**
  - Available at any **Saint's Shrine**, **Haunted Battlefield**, or **Barrow** (`Sites.cs`), especially highlighted during winter or high wildness.
  - Choose **Solo Vigil** (just your Captain — counts directly for an **Aura Wall breakthrough**!) or **Watch with a Band** (Captain + up to 6 Companions / Named Men).
  - Launches a playable dusk-to-dawn battle on a small torch-lit shrine/cairn clearing (`BattleOptions.Vigil = true`): survive **3 escalating waves** of Risen & Draugs (~2–3 minutes) until the Grey Light of dawn rises (`Weather.Hour` brightens) and burns the remaining dead away.
  - Rewards: Saint's Relic / relic refill, high Aura XP, `Pious` company cohesion boost, local wildness drop, and a Legend verse (*"Held St. Bram's Hill till the Grey Light"*).

---

## LW9. Small-Squad Ruin Delves & Named Manhunts (`Campaign/Vigils.cs` / `Campaign/Town.cs`)

Turns static sites and generic bounties into tight personal skirmishes.

- **Ruin & Barrow Delves:**
  - Major `ruin` and `battlefield` sites offer **Delve with a Picked Band** alongside the quick search: enter a compact 3D combat encounter with just your **Captain, Companions, and up to 6 Named Men** (no full army) against one of 3 authored encounter templates:
    1. *Kob Warren* (Kob skirmishers, Hobs, and a Tasker/Shaman in ruined stonework).
    2. *Draug Vault* (Risen shield-wall + fast Draugs + Bone-caller).
    3. *Hollow Crown Cell* (2–3 black-armoured squires + a burning **Hollow Crown Knight** with Aura — rare drop of cursed/named steel and Black Flame lore!).
  - Rewards: Older-World named heirlooms, lost noble banners (returnable to a House for massive favour), relics, and gold.
- **Named Manhunts:**
  - Upgrades tavern leads (`Campaign/Town.cs`): infamous **Named Outlaw Captains**, **Rogue Hollow Crown Knights**, and **Wandering Red Rose Duellists** spawn on the map with a 2-step trail (follow clue at village/inn → corner them at their camp for a small-band ambush or 1v1 showdown with guaranteed fine/named weapon drop).

---

## Technical Architecture & Guardrails

### New Files (Clean, Modular — Respecting `CODE_HEALTH.md`)
- **Headless Campaign:**
  - `Campaign/Gatherings.cs` — `WorldGathering`, seasonal scheduler, AI `"attend"`, AI headless resolution, rumours, chronicle, `HallFolk` hook.
  - `Campaign/Tournaments.cs` — Brackets, 7 cultural formats, wagering, companion entrants, fief hosting, `PrepareTournamentRound`, `FinishTournamentRound`, `AutoTournament`.
  - `Campaign/Arena.cs` — Yard sparring, pit brawls, bow/lance drills, **Crowns & Bones** dice engine.
  - `Campaign/Hunts.cs` — Royal Hunts, tracking beats, playable hunt setup/finish, AI hunt resolution.
  - `Campaign/Feasts.cs` — Grand Feasts / Tings / Councils, hall actions (boast, gift, challenge dawn duel).
  - `Campaign/Fairs.cs` — Great Fairs, Live Auction engine vs AI lords, trade surges, blockade running.
  - `Campaign/Vigils.cs` — Relic Processions, Night Vigil wave-survival setup/finish, Ruin Delves, Named Manhunts.
- **Battle Engine Extensions (Small & Self-Contained):**
  - `BattleArena.cs` — Lists props/bounds, Mounted Archery target-ring mode (Naryn Naadam & Yard Drills), Night Vigil wave spawner & dawn timer.
  - `BattleTypes.cs` — Minimal flags on `BattleOptions`: `ArenaMode` (`None`, `Lists`, `Joust`, `ArcheryTrial`, `Vigil`, `Hunt`, `Delve`), `SpectatorBanners` (list of attending lord heraldries to fly around the arena).
- **UI Partials:**
  - `MapScreen.Gatherings.cs` — Map badges, Realm Map World Calendar strip, Hunt/Vigil/Delve modal cards.
  - `MapScreen.Tournament.cs` — Bracket tree, wagering bar, companion entrant picker, cultural flavour header.
  - `MapScreen.Arena.cs` — `ARENA` tab + inline **Crowns & Bones** tavern dice widget.
  - `MapScreen.Fair.cs` — `FAIR` Live Auction bidding UI & Blockade Run modal.

### Invariants & Tests
- **Determinism:** All scheduling, brackets, AI outcomes, auction ceilings, and dice rolls use `Rng.Mix` / `Campaign.rng` only (never `Random.Shared` or `DateTime`).
- **Save Compatibility:** All new state fields have safe defaults; old saves load and seamlessly begin scheduling gatherings on the next daily tick.
- **War & Economy Balance:** Attending lords capped at ≤35% of a realm's active lords and paused during home invasions; `--realms 4` snowball guard and `--pacing 4` career pacing must stay within existing targets.
- **SelfTest Suite (`Tests/LivingWorldTests.cs`):**
  - `GatheringsScheduleAndResolve`: gatherings spawn seasonally, AI lords travel & resolve cleanly without player intervention, Chronicle records winner.
  - `TournamentsAllCultures`: all 7 cultural formats build valid brackets, run playable/auto rounds, pay wagers & prizes, update `RealmChampions`, and support companion entrants & fief hosting.
  - `ArenaAndDice`: sparring, pit brawls, drills, and Crowns & Bones dice resolve deterministically with caps/cooldowns.
  - `HuntsFeastsFairsVigils`: Royal Hunt trophy race, Feast multi-lord `HallFolk` & Recite Deeds, Fair live auction vs AI lords, Smuggling check, Relic Procession, Night Vigil wave survival, and Ruin Delve.

---

## Settled Design Decisions (2026-12-01)

1. **Calendar density — 3 to 4 active/announced gatherings across Roven at once:** With 7 realms and a ~200-day career arc, 3–4 simultaneous gatherings (max 1 per realm, always at least 1 Tournament active or announced somewhere on the continent) guarantees a compelling destination within 3–6 days' ride without crowding out wars or making events feel spammy.
2. **All combat rounds use real opponents (grounded Ironfield combat):** Rather than arcade target-shooting mini-entities, Naryn's Round 1 is a **Mounted Archery Skirmish** (horseback bow bout with blunted arrows vs steppe riders), and the Yard (`ARENA`) offers real **Sparring**, **Mounted Tilt Practice**, **Archery Bouts**, and **Yard Brawls** — using 100% real battle physics, 3D puppets, first/third-person camera, and deterministic `--selftest` parity.
3. **Ruin Delves kept (no Tide Surges):** Major `ruin` and `battlefield` sites offer grounded small-squad fights (Captain + Companions + up to 6 Named Men vs Kobs, Draugs, or a Hollow Crown cell) — directly rewarding personal kit, Companions, Named Men, and Aura without any arcane Tide Surge mechanic.
4. **Build order:** LW1 (Gatherings spine + AI lord travel) → LW2–LW3 (7-culture Tournaments + upgraded Lists arena) → LW4 (Practice Arena & Tavern Dice) → LW5–LW6 (Royal Hunts & Grand Feasts) → LW7–LW9 (Trade Fairs/Auctions/Smuggling, Relic Processions & Night Vigils, Ruin Delves & Named Manhunts) → LW10 (tests, UI shots, `tools/check.sh`).

## Yards as built (2026-12-03)

Every people has its own yard: scenery, ground and one signature bout (`Campaign/ArenaDefs.cs`), which replaces the old
tilt drill everywhere but Brevon. Brawl, archery and spar are fought in all of them. Rules live in `BattleBout.cs`: a ring
(driven past it while staggered, or stepping out yourself, loses; the AI is otherwise held inside), first blood at two
thirds of strength, and a stamina ceiling that falls under the Qadiri sun. Tournaments use the host's scenery but keep
their own formats. Not built: walls with collision, a crowd, yard-specific rewards.
