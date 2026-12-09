# NOBLE HOUSES: landless titles, ancestral seats, lords who are people, intrigue (plan)

Phase prefix: **NH**. Status: **planned, nothing built** (audit 2026-12-09). Follows `docs/PEERAGE.md` (titles, built),
`docs/archive/LORDS.md` (houses, bonds, wants, talk, built), `docs/pre-demo/AUDIENCE.md` (favours, built) and
`docs/pre-demo/NOBILITY.md` (noble troops, built). Owner's brief, 2026-12-09: landless nobility such as baronets; landed nobles with
ancestral seats held for years; every lord looks and is equipped differently and feels unique; deep political intrigue; close the
other gaps such as the noble troop tiers.

## Audit: what is there and what is missing

| Brief | Today | Gap |
|---|---|---|
| Landless nobility | `Peer` ladder is Knight, Baron, Count, Duke, Crown; a title is tied to seats (`PeerForSeats`). Knight is the only landless step, and it is just "has sworn". `Character.Knighted` for companions. | No hereditary landless titles; no bannerets, baronets or hedge knights as people; the player has nothing to be between "sworn" and "holds a castle". |
| Ancestral seats | `House` has no seat; `SeatOf(House)` is "whatever the head's party holds now". Titles are dealt by prestige at world start (`SeedPeers`); a seat changes hands and nobody minds. | No `House.Seat`, no years held, no claim when it is lost, no "of X" in a title, no loyalty to the soil. A founded or granted seat never becomes anyone's home. |
| Unique lords | `MakeLord` gives 2-3 traits, a name and a house. In battle a lord is `Options.EnemyLeader ?? UnitType.Captain` (`Battle.cs`:339), the same generic man; only duels use `LordChampion(e)` (captain shape by army tier). No face on the field, no kit, no arms on the shield except the army's banner. | Lords differ in a portrait and a voice and nowhere else. Nothing a player can recognise across the field or loot from a fallen lord that is his. |
| Political intrigue | Real parts exist: opinion and `Remember`, bonds (kin/feud/friend/rival), one want each, favours, council votes (fiefs, marshal, war), `Defections` (opinion under -30), `RaisePretender` from rebels, brigand kings, marriage as courting. | All of it is reactive and one-to-one. No secrets, no blocs, no plots, no claims, no succession law, no offices, no hostages or wards, no spies. The realm is a set of independent opinions, never a court. |
| Noble troop tiers | Faction trees (FT0-FT8) built a noble root and line per people: T3 esquires foot and horse, T4-T5 a foot and horse pair, T6 a spread. NOBILITY.md's gap list is out of date (it names T7, which no longer exists: `Troops.MaxTier` 6). | See the gap list below. |

### Noble troop gaps found in `Data/troops.json`

1. **No noble missile troop below T6** in any people. Nobles are foot and horse only until `fortress_bolters`, `royal_yeomen`, `falcon_eyes`, `sky_wolf_archers`, `doge_arbalesters`. Northern has none at all (its T6 are three foot, one rider, one skirmisher).
2. **Northern has no noble horse at T4-T5**: `storm_squires` (T3) jumps to `storm_riders` (T6). Its T4 and T5 are all foot (`northern_hearthguard`, `wolf_thegns`, `huscarl_thanes`, `wolfsworn`).
3. **League has only two noble troops at T4 and at T5** (a foot and a horse each) and no noble ranged until T6.
4. **No landless-retinue troop**: a baronet or banneret has no "household" arm of his own, so the noble stock gate has no troop for a landless noble's men.
5. **Scripted grants still bypass the gate** (household guard `GuardTroop`, order brothers, origin and event `men:`): listed in NOBILITY.md and never decided.
6. **Lords' retinues are one shape**: `CampaignAI` adds a noble company at 45% of a cap for every high-tier lord, whatever his house, people, title or want.
7. **Nobles have no social weight**: they serve any captain, never refuse, never demand precedence, ransom or a hearing. "Noble birth" gates promotion but never changes how nobles behave in your company.

## Decisions to take with the owner (before NH1)

- **Peoples differ.** Lore says Brinemere and Tarn have no hereditary titles, Qadir pays household guards instead of a host, the steppe has no landed dukes. Proposal: one engine, a row per people (`Data/nobility.json`) saying which titles exist, whether land is hereditary, how a ruler is chosen, what an "ancestral seat" is (steppe: a winter camp and a herd-ground; League: a chartered lease; Tarn: a hereditary pass-wardenship, brothers have none). Is that the right depth, or all seven on the Brevon model?
- **Heirs.** Does the player get an heir who plays on (see `Legacy.TakeCommand`, `HandOver`)? The seat, baronetcy and house politics are far richer if yes.
- **Scope of intrigue.** Plots can be the player's main loop or a layer of the existing loop. Proposal: a layer; the player can ignore it and be hurt by it, or play it.

## Phases

### NH0 - the lord as a sheet (data first, no drawing)
`LordProfile` derived from `Character` and never saved twice: house, people, peerage, age, wealth, traits, want. It holds: a **kit** (`CaptainKit`-shaped: weapon, shield, body, helm, horse from `gear.json` by peerage, wealth, trait and people; quality and smith's marks by house wealth), an **heirloom** (a named piece, held for generations by the house, passed down), a **fighting form** built by `Fighter.Build` from base + skills + kit (KIT.md), a **household** (a livery troop: his own retinue company, drawn from his people's noble line and sized by title and seats), and **arms** (`BannerDesign.From(Heraldry)`: house arms on shield, surcoat and horse cloth). Traits pick the weapon and manner: Reckless a two-hander and no shield, Honourable sword and shield, Cautious spear, Cruel a flail or mace, Pious a hammer and a relic. A test asserts that two lords of one people differ in at least three of face, arms, weapon, armour, mount.

### NH1 - lords on the field and on the map
`BattleOptions.EnemyLeader` becomes the lord's own `UnitType` from NH0 (a fallen lord's army sees his arms). Also allies and vassals fighting beside you. The map's rider, the encounter plate (kit card: his weapon, his heirloom, his household) and the hall painting use the same sheet. Defeated lords drop their own heirloom or make (C11's "culture lord drops" already exists: key it on the lord, not the people). Ransom, parole and the heirloom are what you take. Visual quality gate applies (`IRONFIELD_SHOTS_FROM` a new `lords` set, `--portraits`).

### NH2 - ancestral seats
`House.Seat` (settlement id), `House.SeatSince` (a year; the world starts with seats held 20-300 years, drawn from `House.Prestige` and the people), `House.Name` of the place ("Count of Marren"). The first seat a house holds when the world is made is its seat; a granted fief becomes a seat after a generation (a seeded 25 years). Effects: a lord fights harder to hold it (garrison morale, no defection while he holds it, he refuses to leave it undefended), losing it makes the house **dispossessed**: the heir keeps a claim, raises a rebel host or joins a rival (`RaisePretender` already exists), a tie to the soil in the audience ("my fathers sat at Marren"). Hall of ancestors in the castle screen (names, years, deeds from `Record`). The player's own fief is a seat once held long enough and passes to the heir. Seats of peoples without land (steppe) are a ground, not a wall.

### NH3 - landless nobility
New personal, hereditary or for-life titles between sworn and landed, with each people's words (`PeerWords` rows): **Knight Bachelor** (for life, the oath), **Banneret** (for life: leads a banner of men under a lord, a retinue cap), **Baronet** (hereditary, landless, bought or earned by renown and a deed, gives a coat of arms and a retinue cap, no vote). Landless nobles also exist as NPC people: younger sons, hedge knights, bannerets in a count's train (small parties of 8-30 men tied to a patron and a house, `Character.Kind "knight"`), a pool the player can **hire, take as companions, marry into, or offer a seat**, and that a lord can send to your service or take back. Player: a baronet's patent costs crowns and renown (`Patents` rows), gives a household guard, a pension in a realm's pay, a place at court without a vote, and the right to keep a banner. Heirs inherit a baronetcy. Needs: `Peer` gains `Banneret`, `Baronet` steps (do not renumber saved ints: put new steps behind a mapped field, bump nothing), `CannotSeekTitle` split in two paths (land and patent), UI in THE PEERAGE (`MapScreen.Peerage.cs`).

### NH4 - the court and offices
Per realm, named offices held by lords (Steward, Marshal (exists), Chancellor, Spymaster, Master of Horse, Warden of a march), voted or granted by the ruler, each with a perk for the realm and a want for the holder. Giving an office buys one lord and offends the rest who sought it (a `Remember` each). Offices are the currency of the council and of patronage. Player can hold one (a count or duke).

### NH5 - factions and secrets
Named **parties at court**, a few a realm by temper (`factions.json`'s `arcana`, `aggression`...): each lord belongs to one by want, trait and house; their opinion of you shifts with your party's standing. Each lord has 0-2 **secrets** (debt, a bastard, a heresy, a murder, a treason, a lost fief, a loveless marriage), learned by a spy, a tavern rumour, a companion's errand or an event; **leverage**: spend it to blackmail (a vote, a favour, an office), expose (opinion hit and a feud) or trade. Spy errands extend `Campaign/Errands.cs`.

### NH6 - plots, succession, claims
**Plots**: AI lords form plots against a ruler or rival (stages: grievance, allies, funds, strike), run weekly and visible only as hints until they break; the player can join, expose, or be the target. Outcomes: a coup, an assassination, a forced abdication, a pretender, a civil war that splits the realm's lords by faction. **Succession** by each people's law: primogeniture (Brevon), partible (Skar), election by colleges (Qadir), the Counting (Brinemere), tanist or khuriltai (Naryn), the chapter council (Tarn); when a ruler dies a dispute opens if there is no clear heir. **Claims**: each house holds claims (by blood, marriage, conquest); a claim is a casus belli, can be forged, bought or fabricated. **Marriage alliances**, **wards and hostages** (a lord's heir in your camp) and **fostering** make kin the tool. New events in `Data/events/intrigue.json`.

### NH7 - the noble troop gaps and noble behaviour
Close the gap list above: noble missile (T4-T5 foot-and-bow or crossbow branches, per people), northern noble horse at T4-T5, league T4-T5 variety, a landless retinue troop (`banner_men` per people); decide the scripted grants. Nobles in your company behave as nobles: a noble company expects a captain of rank (a morale line when you are a commoner free captain), demands ransom not death, asks for a hearing when slighted, and leaves if you shame its house. Tests `NobleBirth`, `NobleRecruits`, `TroopTree` guard the trees; run `--tiers` and `--agree` after.

## Build order and checks

NH0 -> NH1 (visible win early) -> NH2 -> NH3 -> NH4 -> NH5 -> NH6; NH7 can run beside NH3. After each: `tools/check.sh`, a targeted test per phase (`LordSheets`, `AncestralSeats`, `LandlessTitles`, `CourtOffices`, `SecretsAndLeverage`, `PlotsAndSuccession`), the `--realms 8` snowball guard (plots and seats must not make one realm swallow the rest) and `--events 4` for the new events. Saves: new fields with defaults, no version bump. Draw the sheets for NH1 and the hall of ancestors for NH2 and look at them yourself.
