# The Unkept: the monster general's campaign (plan)

Owner's brief (2026-12-01): a full campaign as a monster general, "think necromancer or demon lord", for the full release.
Takes up the idea noted on 2026-11-21 in `README.md` (playing the other side). Phase prefix **UK**. **Nothing is built.** The other release epic
is [`NAVAL.md`](NAVAL.md).

## The target

**You are what the other campaign was afraid of.** Same map, same realms, same battles, with a different reason to fight, a different
army and a different clock. A mercenary captain asks "can I afford this?". A monster general asks "how many can I take before they come for me?".

Ironfield's fantasy is that your company is your legacy. This campaign turns it over: **your army is made of other people's legacies.**
Every soldier had a name, and the best are the ones who nearly beat you.

It fails if it plays as the mercenary campaign with skeletons for spearmen. The test for every phase: *would this choice exist for a captain?*

## Two generals

| | **The Bone-caller** (necromancer) | **The Hollow King** (the demon lord) |
|---|---|---|
| Who | A ruined lector, crone or war-surgeon who buried too many in the Five-Year War | A knight who hit the Wall and took the Black Flame. What answers in the fire is the demon |
| Army | The dead: endless, slow, fearless, fragile without a will to hold them | The branded: living men who burn, fierce and short-lived, and things that come through the flame |
| Lives on | **Bodies**, from graves, battles, plague and villages | **Bargains**, from people who want something badly enough |
| Limit | **Grip**: how many dead your will can hold | **Fuel**: the flame must be fed or it feeds on you |
| Takes a seat by | Siege, hunger and what rises inside the walls | Corrupting its lord first, so the gate opens |
| Weak to | Daylight, Faith, the death of your callers | Time, loyalty, the orders, your own madness |
| Fights | From behind, casting and commanding | In front, blade alight, the strongest man on the field |
| Ends as | The lich of the Long Night | The crowned flame, or ash |

The Bone-caller is built first and whole; the Hollow King follows on the same frame. The **Kob king** (goblin warlord, also in the 2026-11-21
note) is a third that the frame must allow, not a promise.

**Lore.** `docs/LORE.md` says "there is no dark empire of monsters", and has no demons. Both stay true on Day 1: you are the first. The demon is the "something older and
hungrier than human will" that the Black Flame already feeds. The bible's deliberate mysteries (what drinks the Tide) stay unanswered. UK10 adds a
section on it. The owner's rulings hold: no dragons, no Wild Hunt, no taming (kobs' own wargs are theirs already).

## Where things stand (read in the code, 2026-12-01)

| There | What it gives us |
|---|---|
| `BattleCreatures.RaiseDead`, `MasterFalls` | Raising in battle, already written for either team ("The dead rise to fight for you!"), capped at `RaiseMax` 40. The last caller's death drops the host |
| Trait `raised` (drill 0.25, no sergeants, always formed, no urge) | The dead already fight differently |
| `Campaign/Undead.cs` | `Grave` fields with a count of dead, rising hosts, barrows, night walking |
| `Campaign/Crisis.cs` | A seat, marching hosts, realm-wide truce, towns sacked, an ending: our third act from the other side, though simple (a fallen town is sacked, never held) |
| `Campaign/Wells.cs`, `BattleTide.cs`, `Rites.cs`, Omen | Places of power, the Tide, rites with a price |
| `Campaign/BlackFlame.cs`, forms of order `hollow` | Pact, corruption at 25/50/75/100, madness, and an ending ("THE WORLD UNITES AGAINST YOU") that is where the Hollow King's campaign *starts* |
| `Wants`, `Talk`, `LordBonds`, `Grudges` | What each lord wants and fears: the bargain system's raw material |
| `Legends.cs`, `legends.json` | Your own finished captains, saved across campaigns |
| `Wildness` (The Wild) | A land that gets worse when men look away |
| Wild troops | skeleton, ghoul, wight, wraith, death knight, barrow king, drowned dead, kobs and the rest, drawn and tuned |

**What is in the way:**
- "The player" means a human captain in 169 lines that read `Captain.Contract` and 31 that test `PartyKind.Player` (Campaign and MapScreen files).
- `Hostile` and `SideOf` give a monster party side -3 and no faction, so monsters cannot own land, garrison or be at war as a realm.
- `Troops.Validate` forbids wild troops to upgrade; food, wages, recruits, towns, taverns, quests and events all assume a living man.
- `MasterFalls` would lose a player the whole battle in one arrow; `Raisable` refuses heroes and leaders, who are exactly whom we want.

## The frame: how it is built

| Question | Decision | Why |
|---|---|---|
| What is the player's side? | A real realm: a `FactionState` with a new `Nature` (`Living`, `Dead`, `Flame`, `Kob`), founded at the start | Land, garrisons, sieges, capture and the map colours then work. `Captain.Contract` is its id, the player its ruler |
| Diplomacy | A non-living realm is outside it: no truces, marriages, councils or tribute. Realms meet it through Dread | One gate in `Diplomacy.cs` |
| What may this general do? | `Campaign.May(Deed)`, one table by `Nature` (hire, court, tavern, contract, swear, marry, rite, raise, brand...). Screens and actions ask it | A single place instead of 200 scattered tests |
| Troops | New ladders in `Data/unkept.json`: what may be made from what body, at what price. `upgradesTo` and `Validate` stay as they are | The human tree is untouched |
| Saves | New fields with defaults (`CampaignState.Nature` = Living) | Old saves load; a living campaign must run bit-for-bit as before (`CampaignRun` compared at each phase) |
| Crisis | Off: you are the crisis. Barrows and wild hosts of your kind join, or rival you | |
| Difficulty | One campaign, with the opening sheltered by secrecy rather than by weak enemies | |

## UK0. Audit and spike: go or no-go

1. List every reader of `Captain.Contract`, `PartyKind.Player`, `Rank`, food, wages and recruits, sorted: works as is, gate by `May`, needs its own
   rule. Kept as a table at the end of this plan.
2. A debug start: a dead realm holding one barrow, 60 skeletons, the world as it is. Run 60 days with a stand-in.
3. A battle with the player casting behind 300 dead.

**Go only if** the 60 days run without a crash or a nonsense offer (a marriage, a wage), a seat can be taken and held by the dead realm,
the living campaign's numbers do not move, and the battle is fun enough that the owner wants another.

## UK1. The dead as an army (Bone-caller)

- **Bodies** replace gold and recruits. They lie in grave fields (`S.Graves`), fresh battlefields, plague pits and villages. A body has a kind: peasant, soldier, veteran,
  knight, beast, **named**. The kind sets what can be made of it.
- **The raising** (a camp screen that is a place: the open field by night, the bodies laid out, you choose):

| From | May rise as | Costs |
|---|---|---|
| peasant | skeleton, ghoul | little Grip |
| soldier | skeleton guard, bone archer (new) | |
| veteran | wight | a night, Tide |
| knight and his horse | death knight, bone rider (new) | a Well |
| many | a bone colossus (new, a great beast by the existing rule) | a hundred bodies |
| named, lord, champion | **a Thrall**, himself | see UK2 |

- **Grip:** the dead you can hold at once. It grows with your rank of power, Wells you own and callers who serve you. Past it, companies slip and walk off
  as wild hosts that do not care whose side they were on. Army size is a choice against danger, with no wage bill.
- **Rot:** hosts wear away by day, in the open, in summer; winter and fog keep them. They rest by day. You *can* march in the sun, and it
  costs you. The season becomes your calendar.
- **Wits from the will:** the dead have no sergeants. A company near you, a caller or a Thrall fights drilled; one far away only walks forward. Where you put your few minds
  *is* the battle plan. (A `WitsGrade` source, not a new AI.)
- In battle, raising is yours: a spell on the form keys with its own pool, so a grinding fight tips your way. `RaiseMax` becomes a
  budget for the player's side. The living see their dead stand up: morale.
- `MasterFalls` becomes graded for a player's host: losing a caller drops the dead *he* held. Your own fall costs the field, not the campaign (UK6).
- Tests: `GripHolds`, `BodiesSpent`, `DeadMarchByNight`, `RaisedInBattle`, `LivingUnchanged`.

## UK2. Thralls: the legacy turned over

- A lord, sergeant, champion or named man killed by you may be raised as himself: face, name, nature, house, arms, skills, what he thought of you. He leads a company.
- He remembers. Three ways to hold him: **break** (obedient, dull), **bind** (keen, and his hate strains your Grip), **persuade** (a bargain:
  let his daughter's town alone and he serves with all his wits).
- The living remember too: a widow's grief, a brother's vow, a realm sending its best to lay him to rest. Reuses bonds, feuds and grudges.
- Thralls talk at the dark camp: the companion page, with the dialogue engine (`CompanionTalk.cs`) and its own lines.
- The book of the fallen becomes your muster roll.
- A Thrall can be lost for good, freed by a priest, or let go by you: a real choice, with its own event and its own entry in your Legend.

## UK3. Dread: the clock

One number, 0-100, for what the living know and fear; it never falls quickly. It replaces rank as the spine of the campaign.

| Dread | The world | What it opens for you |
|---|---|---|
| 0-19 **Whisper** | Nobody believes it. Lords are busy with their wars. You may still walk into a village hooded | Grave robbing, plague, buying corpses, a cult |
| 20-39 **Rumour** | Tarn's watchers ride, hunters come, graves are guarded and bodies burnt | Barrows, a first seat, callers come to you |
| 40-59 **Terror** | Refugees, barred gates, knight orders march; villages pay tithes to be spared | Sieges, Thralls of rank, dead towns |
| 60-79 **The Grey Oath** | Realms at war with each other make peace one by one against you | Great works, the colossus, winter called early |
| 80+ **The Long Night** | Every realm left, one host | The end: yours or theirs |

- Deeds raise it by how many lived to tell. A host killed to the last man in a night raises little; a burned town a great deal. Secrecy is a skill the player can practise.
- **Realms crack differently:** each has its own answer by temper (Skar raids you, Vespra tries to buy you, Qadir studies you, Brinemere sells you bodies, Naryn
  will not sleep near you, Tarn never stops).
- War among the living is your harvest. You may *feed* it: forged letters, a murdered envoy, a spared army.
- **The living can win.** A coalition is led by someone, with a plan, a seat and a date. Kill the leader, break the oath or meet it in the field.

## UK4. The land under you

- Seats grow as places: barrow -> necropolis -> black citadel, in the painted street as buildings you click: ossuary, the well, the gaol, the watch-crows,
  the bell. Works, with no tabs pile.
- Each village and town you hold is one of three, changeable only toward worse: **tithed** (alive, pays bodies yearly, grows slowly), **kept** (alive, worked, hates you),
  **emptied** (all its bodies now, nothing ever again). The land's look follows: wildness wash, dead fields, crows, fog over the map.
- Owned Wells feed Grip and darken. Faith sites resist and must be broken by a rite with a price.
- The living under you act: cults that worship, cells that hide priests, a reeve who keeps the peace for you. Events at the `dark` moment.
- The dead hold walls, so garrisons are cheap but draw Grip: empire spreads your will thin. That is the snowball brake.

## UK5. Deeds only you can do

Replaces contracts, taverns and towns as the everyday content. At any hour of the campaign at least three of these are within a day's ride:

- Rob a grave field before its realm burns it. Follow two armies and wait.
- Send plague along a road (`Workings.cs`), with a caravan to carry it.
- Walk hooded into a town: listen, recruit the desperate, find a lord's want, poison a well. Discovery is a fight to the gate.
- Take a saint's bones; break a shrine; wake an old barrow king and make him kneel, or be refused.
- Raise the drowned dead from a wreck (with `NAVAL.md`: a fleet that needs no air, water or wind).
- Hunt a hunter. Turn a priest. Answer a prayer: someone in the dark asks for their child back.

Writing load is real: about 90 storylets, 40 Thrall and bargain talk topics, and barks. Write to `docs/LORE.md` and DESIGN's voice, and judge by "is it sad, or only grim?".

## UK6. The general's body

- The Bone-caller is a poor swordsman with great reach: a spell bar from `Data/forms.json` (new `craft` kind): raise, bone wall, grasping hands, rot, shroud (a moving night over your
  line), take his breath, and the great working *The Long Breath* (all the dead on the field at once). Costs life, Tide and Omen.
- He can ride a bone horse, stand in a litter carried by wights, and be **hunted**: the enemy hunts the captain already (`BattleHunt.cs`).
- **Death is not the end:** your life is in a thing (a phylactery) you hid in a place you chose. Fall, and you wake there with your power cut, Dread up and your host loose. If they find and burn it, then you
  die. Heroes look for it. Ironman-fair: a loss you can see coming.
- Power grows by rank of undeath (caller, barrow-lord, lich), each a one-way bargain that gives up something living: sleep, a companion's memory, your face
  (the portrait changes), daylight.

## UK7. Those who come for you

- **The heroes.** A free company led by a generated captain that grows as a player would: hires, levels, gets named men and gear, breaks its Walls. They are your antagonist
  with a face, seen early and often.
- **If you have a sealed Legend** (`legends.json`), the hero who rises may be *your own former captain's* heir, carrying the named relic under the banner you drew. Beat them and you can raise them.
- Tarn's knights, the Silver Lily, St. Bram's tokens: the orders get a real war. Priests turn the dead, silver, fire; battle answers that make you change your army.
- Each Act ends in a set battle: the Watch at the barrow, the crowned host of the Grey Oath, the last wall.

## UK8. The end

- **Win, Long Night:** no living realm holds a seat. **Win, the Quiet:** your price is paid another way (the person you began this to bring back) and you lie down; the hardest ending to reach.
- **Win, the Throne:** the living kneel and live, under a dead king.
- **Lose:** phylactery burnt; or Grip breaks and your own host takes you.
- Every ending seals a Legend, marked dark. In later *human* campaigns your lich can be the Long Night's lich, with your name, your banner and your Thralls. The two campaigns feed each other; this is the feature
  nobody else has, and it must ship with the first general.

## UK9. The Hollow King

On the same frame, after the Bone-caller is finished and played:

- **Start:** a knight at the Wall takes the pact; the prologue is the Black Flame's 100 that today closes the campaign.
- **Bargains** are the recruit system: every lord, sergeant and beggar has a want. Grant it, and they carry the brand. A branded lord keeps his seat, his realm and his smile until you call. You win
  realms from inside: who is branded is a web you see and they do not.
- **Fuel** falls daily; victories, bargains and burnt things feed it. Low, the flame takes choices from you (`MadDay`, grown up). High, your host burns men out in days. You cannot sit still.
- **Troops:** branded levies, ash-knights, the choir (casters), hounds of cinder, and one thing each great bargain lets through.
- **You** fight in front: black forms, aura unbound, duels that end with the beaten man kneeling branded.
- **Dread** works in reverse: secrecy is easy, betrayal loud. At the Grey Oath, a third of its lords are yours; the question is whether they dare.
- **Ends:** crowned; eaten; or refused (you break the crown with the last of yourself).

## UK10. Teach, tune, ship

Title screen: a second door in NEW CAMPAIGN, locked until the first human campaign ends or day 60 is reached, with a setting to open it at once. Its own creator (who were you, whom did you lose, where is it hidden), its own
first night (four lessons: raise, hold, night, hide), its own colours in the UI kit, map music and beds. Harness and stand-in for the dark campaign, `--balance` and `--realms` in dark mode, tester saves. LORE, README, DEVELOPING chapters.

Targets: a dark campaign runs 20-30 hours; a stand-in of middling skill reaches Terror by day 90 and wins one in three; no single tactic (empty every village; hide forever) wins more than half; the battle tick costs no more than
a living one of the same size.

## Order and size

`UK0` gate -> `UK1` -> `UK3` -> `UK6` -> **owner plays the first 40 days** -> `UK2` -> `UK4` -> `UK5` -> `UK7` -> `UK8` -> **Bone-caller done** -> `UK9` -> `UK10` (its Bone-caller half before UK9).

| Phase | Size | Main risk |
|---|---|---|
| UK0 | M | how deep the human captain goes |
| UK1 | L | mass of dead is dull to command |
| UK2 | L | writing |
| UK3 | L | a clock that frustrates |
| UK4 | L | screens |
| UK5 | XL | content volume; the "why would I" note in `BACKLOG.md` |
| UK6 | L | death rule fairness |
| UK7 | XL | rival AI that truly grows |
| UK8 | M | |
| UK9 | XL | a second whole game mode |
| UK10 | L | |

**Smallest version worth releasing:** UK0-UK8 with the Bone-caller and UK10. The Hollow King may follow as an update. Cut first: kept towns (tithed and emptied only), the Throne ending, the colossus. Do **not** cut
Thralls, Dread or the hero company: without them it is a reskin.

## For the owner

1. Bone-caller first, Hollow King second, Kob king not promised: agreed? (Recommended.)
2. How dark? Emptying villages and raising children's parents is in the theme. Recommended: the act is a choice, shown by its aftermath, never drawn; no child bodies.
3. Locked behind a first campaign, or open? (Recommended: locked by default with an open setting.)
4. May a human campaign's crisis be your own lich without asking? (Recommended: a checkbox on NEW CAMPAIGN, on by default.)

## UK0 audit table

Filled in by UK0.
