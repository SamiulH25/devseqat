# Monsters, magic and aura: making them part of the game

Status: **built (2026-12-08).** The owner asked for everything in the plan to be finished; what was only proposed was
decided while building and is listed under "As built". The targets in "Targets" have not been measured.

## The problem

A player who was not told would barely learn that monsters, magic or aura exist.

Measured 2026-12-07:
- Magic (`--arcana 1`, one campaign, 240 days, stand-in player): lords with a circle 3-6 of about 125; magic in 6 of 40
  and 3 of 35 battles; no circle ever hired; no town offering one at day 241; aura tier 2 seeking it, 1 not.
- Monsters (3 seeds, 90 days, Azure start, layout 7): 69-106 groups exist, but the nearest at the start is about 1190 map
  units away (player sight 205); goblins are over half of them. Spawns only keep away from the player.
- Armies: a new lord appears with 3-5 companies at 70-100% strength for 600 from the realm's chest (`SpawnLord`).
- Free lords hunt monsters near their patrols (`LordThink`). How often they kill them is **not counted yet**.

## Decided

Goals (owner):
1. Monsters, magic and aura are more common.
2. Each is easy to discover.

Lords and garrisons:
- A new lord starts small, with men moved out of the home garrison, never below a holding minimum.
- He recruits at villages and towns, and goes to war only when strong enough.
- Garrisons refill from their villages, so a struck village means a weaker army.
- The player manages a fief's garrison fully: recruit into it, train it, set a target size.
- A beaten realm stays weak for a while.

Monsters in the world:
- Lairs raid villages, cutting the recruits and income that feed lords.
- Lords answer only after real damage, and slowly, so the player can get there first.
- Villages and towns pay for the job.

Monster types:
- **Flying monsters are dropped for now** (wyvern, griffon, harpy): too janky to be fun. They may return if flight is
  rebuilt to move and animate fluidly. **Built 2026-12-07:** `Campaign.Flyers = false` stops their spawns (world,
  apex "Ashwing", quick battle); rigs, rules and data stay. Old saves keep flyers already on their map. The banner part
  and trophies won from them cannot be earned meanwhile. Tests that spawn them need `Flyers = true`.
- Leaping monsters, which jump into the middle of a formation, may stay. No other way over the line.
- Demons and more fantasy creatures are added. The `fo/1d-demons` imp, brute and great demon models are **not** reused.

The faction overhaul on `beta` and `fo/*` (2026-12-05) is **dropped**: this plan does not build on it. The branches are
kept, not deleted.

Demons, magic and aura (the world's own roots, deliberately **not Warhammer**):
- Demons are under the ground, not from another world. The old people could not kill them and bound them under stones.
- Each is one particular old thing with a name, a place and lesser creatures round it. No hordes from portals, no chaos
  gods, no mutation.
- Magic drinks the land's Tide, the same Tide that holds the bindings. The cost falls on the ground, later, not on the
  mage in the moment (no miscasts that summon things).
- A drained place goes bad slowly (springs fail, crops die, beasts flee, stones tilt) and then the thing wakes. Bad land
  means famine, empty villages and fewer recruits.
- Each waking is a hunt: rumours, signs, learning its weakness, then the fight.
- Aura is human, will hardened into the body. It owes nothing to the Tide, costs the land nothing, and works where magic
  fails.

Names (single folk words; no two-word names). Together they are **the Underlain**:

| Thing | Where | Look | Lesser creatures | Beaten by |
|---|---|---|---|---|
| **Sallow** | marsh, coast | vast, bloated, half in the water | **Sodlings** (drowned dead) | drawing it onto dry ground |
| **Harrock** | forest | tall, antlered, too many joints | **Whinners** (leaping hounds, named for their sound) | fire, aura to hold its charge |
| **Gorm** | highlands | slow mass of rock and iron | **Grubbers** (burrowing lurkers) | hammers, breaking its joints |

Extra creatures: **golem, minotaur, gargoyle** (grounded). Not hydra or treant for now.

## As built (2026-12-07)

Monsters within reach (`Campaign.KeepWildNear`, Campaign/Monsters.cs):
- A new campaign lays a wolf pack and a goblin hold about a day's march from you and bears within three. Later a missing
  one comes back beyond your sight (30% chance a day, one at a time).
- Measured, all 7 starts, 60 idle days: wolves within 91-359 units, goblins 81-324, bears 318-707 (a march-day is 198).

Left alone until they do harm (the cause of "monsters vanish": castle sallies killed new wolf packs within days, and
lords and brigands took the rest):
- Lords hunt a monster only once it has plundered their realm. Realms and orders that hunt monsters still do.
- Castle garrisons sally at monsters only once those have plundered that realm.
- The answer is slow: lords and castellans move only `HuntMusterDays` (4) after the plunder, then hunt for
  `HoldoutHuntDays`. Monster-hunting realms and orders do not wait.
- Brigands no longer go after monsters; lords and brigands do not fight monsters they merely pass.

Not checked: how a long war or the economy fares with more monsters alive.

Lords from garrisons (`SpawnLord(f, fromGarrison: true)`, `MarchOut`, Campaign/CampaignAI.cs):
- A lord raised during play takes only what one town or castle can spare above 40% of full companies, from the seat with
  most to spare; no seat with 24 men to spare, no new lord (and no charge). He then recruits at home as before, from the
  same village pools as the player, and joins sieges only when strong enough.
- World-start lords are unchanged: they come with their armies.
- Garrisons refill at most a sixth of a company a week, and towns now fill by their whole villages as castles did.
- Measured against the build before (2 seeds, 180 days): lords 122-127 (before 119-128), mean 183-210 men (189-233),
  garrisons 97-102 (92-106), no realm collapsing.

Your garrisons (`Campaign/Garrisons.cs`, GARRISON tab of your fief):
- RECRUIT takes up to 20 from the province's unstruck villages, paid at their price.
- KEEP AT normal, half or full sets the weekly refill's aim (the refill itself is still paid by the realm's chest, as
  before; it never removes men).
- Men on your walls drill: after about four weeks RAISE promotes them in place (same role, not noble or newly mounted).

Golem (first of the new models, awaiting the user's judgement): wild troop `golem`, parts `golem_*` in
`tools/blender/kit.py`, drawn on the brute rig with its own parts and no weapon. Arrows do little (the skeleton's `bones`
trait, so it also shares that hit sound). A few roam highlands, hills and badlands.

Minotaur and gargoyle (parts `minotaur_*`, `gargoyle_*` in `tools/blender/monsters.py`): the minotaur on the brute rig
with its own axe (rage, sweep, knockback, fear; hills, badlands, forest), the gargoyle on the werewolf rig, wings folded,
never flying (arrows do little; highlands, badlands). Gotcha: the beast palette paints no leather slot (7), it draws black.

Old monsters reworked (2026-12-07, `tools/blender/monsters.py`): Kobs, the dead, wolves, warg riders,
hill giants, werewolf, troll, Ettin. Boars and bears have parts in `kit.py`; spiders, basilisk and sand wurm were redone on 2026-12-08 (flyers are out).
Gotcha: speckle surface patterns and one-tone hides turn a monster to mud at game size; give the face its own lighter tone
and big eyes and tusks.

## Magic redone (agreed 2026-12-08, built the same day)

Today's spells are rejected: too many are numbers the player cannot see, several overlap, and on screen they are mostly
ground rings, tints and thin beams that men barely react to. Eighteen spells replace them. Each must change where men
can stand or what their bodies do.

Three kinds, six spells each.

| Kind | Spell | What the player sees |
|---|---|---|
| White (holy) | Mend | fallen men get back up |
| White | Ward | a dome that arrows strike |
| White | Unweave | the enemy's spell breaks apart |
| White | Rouse | fleeing men stop and turn back |
| White | Sunburst | a blinding flash; men stagger and shield their eyes |
| White | Hallow | glowing ground that burns the dead and demons |
| Wild (elements) | Fire | a burning front that spreads with the wind |
| Wild | Lightning | a strike that throws men down and scorches the ground |
| Wild | Gale | ranks knocked over, arrows blown aside |
| Wild | Heave | ground splits, men thrown, a ditch stays for the battle |
| Wild | Fog | a thick bank that hides companies |
| Wild | Hail | men crouch under shields and slow to a crawl |
| Black | Dread | men flinch and back away |
| Black | Mire | the ground swallows a charge |
| Black | Frenzy | men break ranks and attack their own side |
| Black | Rot | shields and armour crumble off men |
| Black | Leech | life drawn out of the enemy into the caster's men |
| Black | Raise | the fallen stand up and fight for the caster |

| Realm | Spells |
|---|---|
| Chapter of Tarn | Mend, Ward, Rouse, Hallow |
| Kingdom of Brevon | Ward, Unweave, Sunburst |
| Collegium of Qadir | Sunburst, Unweave, Lightning, Fog |
| The Skarlands | Gale, Lightning, Heave, Hail |
| Naryn Khaganate | Gale, Hail, Fire, Dread |
| League of Brinemere | Fire, Heave, Fog |
| Vespra Compact | Mire, Frenzy, Rot, Leech |
| Necromancers (outlaws) | Raise, Rot, Dread |

Casting drains the land. Black magic drains it twice as fast, and white realms think worse of whoever uses it. The
player may use black magic and pays the same price. Each people casts with its own colour and gesture. Knight orders
use aura, not these spells. Companion abilities of the "arms" tradition are not part of this.

**As built (2026-12-08):** looks in `Vfx.cs`, `Shaders/vfx.glsl`, `BattleScreen.SpellFx.cs`; rules in
`Data/abilities.json`, `BattleAbilities.cs`, `BattleSpells.cs`. A cast raises `begin:<id>` (the picture starts), a broken
one `fizzle` (it is taken back).

Decided while building (the owner delegated these):
- `tradition` stays for wells, rites and circles: white is `faith`, wild and black are `craft`. A new `school` field says
  which of the three a spell is. Tide, wells, spellbook and the circle's master stay.
- Doctrines are removed. Great workings are removed from the data (the engine still supports them; nothing is marked).
- Each mage line knows 1, 2, 3, 4 of its realm's spells by tier; the first it knows is in `troops.json` order.
- Black magic draws double Tide, raises more Omen, and each black cast costs 2 opinion with every lord of Tarn, Brevon and
  Qadir (at most 10 a battle). A craft circle may learn black spells.
- Spells that harm only foes (and Heave) may fall into a melee; Fire, Hail and Fog wait for ground clear of your men.
- Companions: Rouse (Priest), Fog (Cunning), Gale and Rot as second gifts. The relic casts Rouse.

Mages are an extreme threat, not one more unit (the owner, 2026-12-08). One full-power cast on 24 men standing packed
kills: Fire all of them (levies or men-at-arms), Lightning 20, Heave 16, Gale 10 levies, Leech 16 levies, Hail all levies
who stay under it. The answer to a mage is to move off the gathering, or reach him first.

Not as the table says yet: Fire does not spread with the wind; Gale does not blow arrows aside; Heave leaves slowing
broken ground, not a ditch; Hallow burns the dead only (there are no demons yet); each people has no gesture of its own.

## Valour (decided 2026-12-08; the owner chose the name and delegated the rest)

"Aura" is called **Valour** on screen (code names stay `Aura`). It answers magic: one man as dangerous as a mage, but only
in reach. Six deeds, **no new buttons** (the forms stayed out, docs/pre-demo/PATHS.md): they come from the Blade tiers and
the lit blade (hold ALT). Built in `BattleValour.cs`.

| Deed | When | What happens |
|---|---|---|
| Defy | tier I, not spent | spells take 40% (I) to 80% (V) less; your lit blade breaks a gathering cast |
| Stand | tier I, not spent | nothing throws or drives you; with the blade lit and you still (tier II), companies near you hold |
| Cleave | lit blade (II) | the struck man and up to three beside him are thrown back |
| Sunder | lit blade (II) | shields you meet break |
| Roar | a man felled by the lit blade | foes near reel, your running men turn back (every 12 s, costs 8) |
| Breakthrough | tier III, running, lit | men in your way fly aside (3 Valour each) |

All of it is drawn on the spell effects engine (`BattleScreen.ValourFx.cs`, remade 2026-12-08 at the owner's ask), with each
leader's own colour: one of eight deep ones (no white), a hidden attribute given at the start and never shown in a menu. It
replaced the order colours the same day (orders keep their motif marks); the Black Flame still burns its own purple.

Enemy champions have Defy and Stand. The Black Flame stays as it is. Knight orders use Valour, not spells.

## The Underlain, as built (2026-12-08)

Rules in `Campaign/Underlain.cs` (stones, drain, waking, bounties) and `BattleUnderlain.cs` (leap, lurk, weaknesses);
test `TheUnderlain`.
- Three binding stones, one troubled from the start. Casting near one drains it (black magic twice); it also creeps by
  itself. Quiet, stirring, failing, woken; only one walks at a time. A failing province gives no Tide and starves.
- Riding up to a stone reads its weakness. Beaten, the thing goes back under and the land heals.
- Nobody summons or bargains with them and no realm fields creatures (decided for the owner).
- Waking raises an event (`Data/events/underlain.json`); taverns talk of the stones, with each people's byword.
- Map: `MapLife.Bindings.cs` (carved stone that leans and splits; dead earth, trees, bones and a dry spring).
- Hallow burns the Underlain as it burns the dead.
- All six have their own skin, skeleton and clips (`SkinnedRig.cs`, `tools/blender/skinned.py`) and ragdoll when
  killed (`SkinnedRig.Ragdoll.cs`), then sink away. Men's bodies still stay on the field.
- Auto-resolve does not weigh their weaknesses.

## Common and easy to find, as built (2026-12-08)

- About one lord in three keeps a circle (`KeepsCircle`), small below tier V; he raises one from day 10.
- The town nearest your start offers a circle; chapel and well towns one week in three.
- Valour: first wall at 8 (was 15), woken by 4 wins (was 6).
- Three first-days events (`Data/events/firstdays.json`): tracks, a circle on the road, an old swordsman.
- Monsters leave tracks on the map (`MapLife.Tracks.cs`) and come farther for prey by night (`Prowl`).
- Fewer goblin holds (0.45 a wild province, was 0.7). Werewolves and spiders leap. Drakes: the wyvern's wingless kin.
- The party screen says where mages are hired when you have none.

Spell gaps closed: Fire creeps downwind (`Battle.WindDir`, from the seed), Gale carries arrows aside for 6 s, Heave
stops charges (no real trench: the terrain is not cut), and each people casts with its own gesture (`PuppetPoses.CastPose`).

Each people's mages carry their own sign on the staff (`focus_<culture>` parts in `tools/blender/monsters.py`).

## Targets (not measured)

All three seen by day 10; 1 battle in 3 with magic or Valour; 1 lord army in 3 with a mage or Valour fighter; first
Valour tier by day 15; a mage offered by day 20; one hunt a week for a player who looks.

## Left

- Only the rigged six ragdoll among monsters.
- The second way the owner had in mind for full lord armies (never said).
