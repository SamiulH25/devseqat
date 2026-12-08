# Doctrines: what elite troops visibly do

Status: **three pilots built (2026-12-08): Oath-ground, Blood-debt, False flight.** The rest is not built.

## The problem
Tier IV-VI troops get passives from `BattleEffects.PassivesFor` / `SignatureOf`. They are mostly small stat changes that
cannot be seen, are listed by name only, follow the weapon rather than the people, and several signatures do not fit the
lore. (A duplicate `tireless` effect, found here, is fixed: the banner gift's is `banner_tireless` and duplicate ids are refused.)

## Decided (owner)
- A troop has one **doctrine**: a named behaviour you can see. It replaces the stat passives and culture signatures.
- It appears weak at tier IV and is full at VI.
- Men trigger it themselves; a few can also be ordered.
- One per people and arm (foot, missile, horse). Knight orders and outlaws have their own.

## Proposed rules
- Attack styles (`BattleStyles.cs`) stay: they are how a weapon hits, not a people's ability.
- Mages keep spells only. Subculture home traits (`BattleHome.cs`) stay as they are.
- Each doctrine has a trigger, a cost or counter, a pose or effect, one plain line (the same on every screen) and a card
  icon that lights while it works.
- Growth: IV the base act; V longer or more often; VI adds the twist in the last column.

## The peoples

| People, arm | Doctrine | Trigger and act | VI twist | Counter |
|---|---|---|---|---|
| Brevon foot | Oath-ground | Halted and formed: will not be pushed or knocked back, men step into gaps | Nearby companies cannot rout | Arrows, flanks |
| Brevon missile | Pavise wall | Halted under fire: plant shields, shoot from behind | Foot may shelter there too | Melee, they are slow to up stakes |
| Brevon horse | The Conroi | Charge knee to knee as one body (orderable) | Re-forms and charges again unordered | Braced spears, mud |
| Vespra foot | Paired steel | In melee, one man guards while his mate strikes | The guard takes the blow meant for him | Numbers, missiles |
| Vespra missile | Arrow storm | One massed high volley (orderable, once) | Staggers a charge | Spends arrows |
| Vespra horse | Iron tide | Ride through a company and out the other side | Foot they cross are scattered | Deep formations, pikes |
| Skar foot | Blood-debt | Sergeant or many neighbours fall: surge at the killers | No morale loss while surging | Can be baited out of line |
| Skar horse | Beast-rage | Wounded mounts go wild and keep fighting | Riderless beasts fight on | Missiles at range |
| Qadir foot | Glassfire | One flask thrown before contact | Leaves burning ground | Rain, loose order |
| Qadir missile | Measured volley | A called range: still target, each volley tighter | Picks out sergeants | Moving breaks the measure |
| Qadir horse | Water-clock | Relief charges: rear half goes in as the front pulls out | Fresh stamina on each turn | Being pinned |
| Naryn foot | Wolf ring | Surrounded or flanked: ring up, no rear | Ring can walk | Arrows |
| Naryn missile and horse | False flight | Charged: break away, loose backwards, turn (orderable) | Chasers lose formation and heart | Cavalry as fast, field edge |
| Brinemere foot | Paid in full | Hold while the side is winning or even; cost more, never waver | A coin horn: one rally (orderable) | Once the day turns, they walk |
| Brinemere missile | Counting fire | Ranks take turns: unbroken shooting | Switches to horse on its own | Short range rush |
| Brinemere horse | Hired lances | Wait, then strike only wavering companies, hard | The struck company routs sooner | Steady foes |
| Tarn foot | The Vigil | Chant: steadies neighbours, the Underlain and the dead falter | Their blows lay the dead for good | Silenced when engaged on two sides |
| Tarn missile | Grey watch | Hold shot, then loose all at close range | The volley breaks a beast's charge | Long-range shooting |
| Tarn horse | Last rite | Ride to a breaking friendly company and rally it by charging | Also ends fear and curses | Draws them out of place |

Skarlands has no common elite bow (the Holtmen's rangers keep woodwise only).

## Knight orders (from their creeds)

| Order | Doctrine | Act |
|---|---|---|
| Silver Lily | No brother left | Downed brothers are dragged back and can live |
| Red Rose | The open challenge | Seek out captains and champions and duel them in a cleared ring |
| Wolfsworn | The pack | Several fall on one foe; strongest against monsters |
| Burning Falcon | The stoop | Charge from high ground or at a run, never from behind |
| Eternal Sky | Second arrow | A miss marks the target; the next does not miss |
| Lantern | Lanterns up | No night or fog penalty for them or friends nearby |
| Tarn | Grey light | Magic fizzles near them |
| Hollow Crown | Burning within | Spend their own health for fury |
| Your own order | Chosen at founding | Any one of the above that fits its creed |

## Outlaws (dirty fighting, no growth)
- Foot: **Gang up**. Mob a lone or wounded man; flee when their chief falls.
- Missile: **First shot**. From cover, one deadly volley before they are seen.
- Horse: **Pick the bones**. Ride at wagons, archers and routers; will not meet a formed line.

## Build order (proposed)
1. Fix `tireless`; doctrine data and loader; one line shown on promotion screen, hover and card.
2. Three pilots to prove the feel: Oath-ground, Blood-debt, False flight.
3. The rest of the peoples, then orders, then outlaws; auto-resolve weight; tier tests; delete the old passives.

## As built: the pilots (`BattleDoctrine.cs`, test `Doctrines`)
- `UnitType.Doctrine` by people and arm; such a troop has no passives. Orders, mages and subcultures have none.
- **Oath-ground** (Brevon foot): on while holding, formed, not loose and not marching. No knock-back or charge shove;
  V adds `oath_ground` (shock); VI keeps companies within 20 m from breaking.
- **Blood-debt** (Skar foot): the sergeant or a tenth of the company (at least 4, close together) falls to a blade; 8/12/16 s
  surge, 35 s rest. It changes their order to charge the killers, yours included.
- **False flight** (Naryn mounted bows only; foot archers cannot outride a chase): automatic when a melee company closes
  within 14 m, or ordered (FLIGHT, key K); 5/6/7 s, 30 s rest. VI shakes the chaser at the turn. Replays record the order.
- Shown: line on the promotion screen and enemy hover card, tag on the company card, gold line (oath) or red ring (blood).
- Shots: `IRONFIELD_SHOTS_FROM=doctrines` (`doctrine-*.png`).
- Not done: balance measurement (`--tiers`), a pose for Skar and Naryn, auto-resolve weight (they still count by `StyleRank`).
- `testudo` and `ghost_riders` now have no troop; delete them with the other passives when all doctrines are built.
