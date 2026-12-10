# Contact combat: what you see is what hits (CC0-CC9)

Plan, 2026-12-09. **Nothing here is built.** Owner's brief: an overhaul of how combat works and feels. There is no physics,
nothing registers whether a hit lands on armour or cloth, and attacks go straight through. Follows
`docs/urgent/COMBAT_REWORK.md` (CR, built), which gave swings timing and an angle sweep but no contact.

## Where things stand

| Part | Today |
|---|---|
| Hit test | 2D: the enemy's centre within reach and inside an angle (`SweepActive`, `Strike`). Men are circles of 0.375 m |
| Far from you (over 18 m) | One check, 45% through the swing (`HighFidelity`) |
| Blocking | 4-way guard and stamina, plus a dice roll that lets an idle man catch up to 88%. A shield covers the whole front |
| Armour | Coat kind against blow kind (`Armour.cs`) plus flat armour; one coat for the whole man |
| Hit location | Arrows only (head, body, horse, by height) |
| Drawing | Posed animation (`PuppetPoses.cs`) that never asks where anything is; follows through bodies and shields |
| Feedback | Hit sound by armour number; any damaging hit of yours bloodies the blade |

What we can build on: weapons already have length, mass and inertia from their parts (`Weapons.Shape`); every troop already
wears a body, helm, legs, feet and hands piece (`FighterKit`); `Windup -> Active -> Recover` is already the clock.

## The target

1. A weapon travels a real path through space. A man is a few simple shapes (head, torso, arms, legs), with a shield and a
   weapon of their own.
2. The first thing the weapon touches decides the blow. No hit without contact, no block unless something was in the way.
3. What it touched matters: where on the body, what covers that place, how fast the striking part was moving, at what angle.
4. The result is one of: **glance** (turned aside, carries on weakened), **stopped** (armour holds, only the shock gets
   through), **bite** (cuts or breaks in, the weapon stops), **through** (carries on into the next man).
5. The drawn weapon follows the sim's path and stops where the sim says it stopped. Sparks, blood and sound come from the
   same contact.

## Rules for every phase

- Headless and exact: no physics library, no MonoGame in the sim, seeded `rng` only, `ReplayExact` green.
- The sim owns the weapon path and the shapes. The renderer reads them; the sim never reads a drawn pose.
- The new rules sit behind `BattleOptions.Contact` until CC9, so every battle outside the test arenas plays as before.
- Budget: `--bench 1500` no more than 1.5 ms a tick above the CC0 baseline.
- Player controls stay (mouse flick, four directions, block, feint, dodge, bash).
- Each phase: its tests, look at captures yourself, commit.

## Design

**Shapes** (`Contact.cs`, headless): capsules and a sphere in the man's own frame, scaled by his size, moved by a handful
of states (standing, guard direction, crouched, staggered, mounted). Shields are a flat round or kite face with a size;
a weapon is a line from the hand, in two stretches (haft or grip, and the striking part).

**Paths** (`Data/strikes.json`): for each grip and direction, on foot and mounted, keys of hand position and weapon
direction over the swing. Start from the keys in `PuppetPoses.Keys`, then adjust. A guard is a path's resting pose.

**Contact:** each tick of `Active`, sweep the weapon from its last place to its next in a few sub-steps (the tip moves about
half a metre a tick), against the shapes of the men `Near` already finds. The earliest touch wins.

**Armour by region:** head = helm; torso = body; arms = hands and the body's sleeves; legs = legs, feet and a long coat's
skirt. Each region has a coat kind and flat armour.

**Weight of a blow:** from the weapon's mass and inertia, the speed of the point that touched (so the tip of a long weapon
bites and the haft does not), both bodies' movement and the angle against the surface. This replaces the pole and
greatsword sweet spots, `SpeedBonus` and `CleaveCap` with one calculation.

**The record:** each touch leaves a `Contact` (who, whom, point, region, material, outcome), as `Blows` does now.
The renderer, sound, effects and HUD read it.

**Far men:** the aim is one path for everyone. Rough count for 3,000 men with a tenth mid-swing: tens of thousands of
line-against-capsule tests a tick, which should fit the budget. CC0 measures it. If it does not fit, far men skip the
geometry and roll a region weighted by swing direction into the same armour and outcome rules.

## Phases

### CC0: measure and see
- Record `--bench 1500`, `--tiers 3`, `--agree 4 5`, and duel and battle lengths.
- Prototype the capsule test and time it at 1,500 a side. Decide one fidelity or two.
- A debug view drawing the shapes and weapon paths over the men (`IRONFIELD_HITSHAPES=1`).

### CC1: feedback tells the truth (today's rules)
- Sound, sparks and blood from coat kind against blow kind: no blood off plate that held, a ring from plate, a thud from
  padding. No change to damage or balance.

### CC2: armour by body region
- A `kind` on helm, legs, feet and hands in `Data/gear.json` (about 90 pieces); `UnitType` keeps coat and armour per region.
- Until CC3, the region is rolled, weighted by swing direction. Tune so the average blow does about what it does now.
- Show it: the troop and kit screens, the numbers over a man hit ("HELM", "STOPPED BY MAIL").

### CC3: contact in the duel arena
- `Contact.cs`, `Data/strikes.json`, one-handed swords, axes, spears and two-handers on foot.
- The weapon's first touch picks the man and the region. Swings last by weapon inertia (about 0.25-0.45 s instead of
  0.12-0.20 s) so they can be seen and answered.
- Tests: a high cut over a crouched man misses; a thrust past the shoulder misses; the same seed gives the same contacts.

### CC4: the drawing follows
- The weapon arm reaches the sim's hand place (third person, first person, soldiers). The weapon stops, skates or sticks
  where the contact says, and never replays through a man.
- **Owner's gate:** play 1v1 and 1v3 in the arena and judge the feel before anything else is built.

### CC5: shields and blades that are really there
- A shield blocks what hits its face. A parry or clash is two weapons meeting. A bash moves the shield aside.
- The idle-catch dice go: a man blocks by getting his guard or shield there in time, by tier and drill.

### CC6: the weight of a blow
- Glance, stopped, bite, through, from the calculation above. Knockback and stagger from momentum, not chance.
- A table test: every blow kind against every coat gives the outcome the table says (a sword does not cut plate; a mace
  hurts through it; a point finds mail's weakness).

### CC7: fighters who use it
- `BattleDuelAI.cs` and `BattleDuelLock.cs`: guard against the path coming in, strike where the foe is open or thinly
  covered, keep the distance their weapon wants. Skill by tier.

### CC8: everything else that touches a body
- Arrows, bolts and thrown gear against the same shapes; couched lances and braced spears; horses with their own shapes
  (replacing the 18% roll); shapes for the creatures.

### CC9: every battle, then balance
- Contact on everywhere; delete the old hit, block and cleave paths.
- Retune tiers, weapon numbers, `Troops.Toughness`, auto-resolve weights and lords' judgement until `--tiers`, `--agree`
  and `--pacing` are back in their targets. Expect this to be one of the largest phases.

## Risks

- **Crowds:** in a packed line a swept weapon meets friends and shields constantly. Friends are passed through, as now;
  if lines then stall, shorten the paths of close order (thrusts and overheads) rather than adding hidden hits.
- **Balance:** almost every number built on today's hit rate moves.
- **Feel:** longer swings slow the fight. CC4 is the point to change course cheaply.

## Left out

Ragdoll physics on living men, a rigid-body engine, free-hand weapon control, and lasting limb wounds.

## As built

Branch `contact-combat` (from `playtest`). The owner asked on 2026-12-09 for all phases in a row, so the CC4 playtest gate
does not hold work back; judge the feel in the duel arena whenever it suits.

### CC0 (2026-12-09)
- `Contact.cs` (capsules, weapon line, swept test), `Strikes.cs` + `Data/strikes.json` (paths), `BattleContact.cs` (a man as
  shapes). `IRONFIELD_HITSHAPES=1` draws them; `IRONFIELD_SHOTS_FROM=contact` stages two men at blows; `--bench-contact`.
- Baseline: `--bench 1500` mean 3.32 ms, p95 4.18. `--agree` (drill weight 5): higher tier wins 70/81/92/100/75% by gap.
  AI duel, same troop: `manor_foot` 65.7 s (6/20 done in 120 s), `iron_legionaries` 31.4 s (14/20).
  `CombatReworkCR2` already failed before this work (combo cancel check).
- **One fidelity for every man.** A sweep costs about 33 us and few men are mid-swing on any tick: 0.04 ms a tick at
  3,000 men with today's swing times. No far-man shortcut.

### CC1 (2026-12-09)
- `Armour.Bleeds` (coat, blow, share that got past) sets `Unit.Bled` in `Damage`. A blow that did not bleed rings (plate,
  scale), chinks (`Cue.MailHit`) or thuds (`Cue.PadHit`), throws no blood, leaves your blade clean and sparks on a kill.
  Applies to every battle; no number changed. Test `BlowsSoundTrue`.

### CC2 (2026-12-09)
- `kind` on every helm, legs, feet and hands piece in gear.json (bare ones have none). `Armour.Dress` gives each man four
  `Cover`s (head, torso, arm, leg): coat from the piece there, flat armour = his old total leaned towards where the
  pieces are; a bare head has none.
- `BattleOptions.Contact` (set only by quick-battle duels for now): a blow picks a part by swing direction (overheads go
  high, thrusts at the body) and meets its cover; a head wound is worth 1.3, a leg 0.8. Averaged over troops and blow kinds,
  a wound is 0.98 of the old one (test `ArmourByRegion`).
- Numbers over men say HEAD or STOPPED BY MAIL; the troop upgrade and armourer screens say what covers what.

### CC3 (2026-12-09)
- In an `Options.Contact` battle a man on foot swings a line against shapes (`Battle.SweepContact`): the first body
  touched takes the blow, where it was touched; `cleaves` weapons carry on. Shields and blades are left out of the sweep, so
  the old guard rules still decide a block (CC5). Riders and creatures keep the angle sweep (CC8).
- A swing lasts 0.25-0.45 s by the weapon's inertia (`ContactTimeOf`); a raised guard holds through it.
- A man steps into a blow by what his troop's reach asks beyond arm and weapon, never through the man he strikes, so every
  weapon reaches about its rated `Reach` (test `ContactReach`). Test `ContactLands`: a high cut clears a crouched head, a thrust
  past a shoulder misses, the same fight gives the same blows. Few cuts reach the legs yet.
- AI man against man now takes longer (`--bench-contact`: militia foot 47 s old, 110 s contact; legionaries rarely finish
  in 120 s): guards have time to match. Also found: a lone AI pair can drift apart and stop striking, with or without
  contact; left to CC7.

### CC4 (2026-12-09)
- A man who fights by contact (`Unit.SwingsPaths`) is drawn holding his weapon at the sim's pose (`Battle.HeldPose`): third
  person (`Puppet3D`, with a trail along the path) and first person (`FpRig`, lifted and held a little out to stay in view).
- A swing stops where the sim stopped it: the weapon sits at the contact, springs back if turned, and comes home from there,
  so the drawn blow never carries through a man or replays. It does not skate along a surface.
- **The owner's gate was passed over** (all phases asked for at once): judge 1v1 and 1v3 in the duel arena when it suits.

### CC5 (2026-12-09)
- By contact, a blow is blocked only when the sweep meets a shield or a held blade first; the idle-catch roll is not made.
  Parry, shield wear, stamina and guard break work as before (`BattleCombat.Caught`).
- A shield guards by its face (locked shields in a wall 15% bigger; knocked aside when staggered); a man behind a raised
  shield keeps his blade out of it. A blade on guard reaches 13 cm to either side and covers its own hilt (`ParryReach`);
  the side guards sit lower so a body-high cut meets them. Test `ContactBlocks` is the table of which guard catches what.
- A guard broken or a shield splintered lets the reduced blow through to what the swing would find.

### CC6 (2026-12-09)
- `BattleWeight.cs`: a contact blow's weight is the speed of the point that touched against the swing's usual tip speed, plus
  the two men closing (0.55-1.35 on damage); under 0.3 squareness it glances (0.45 of that, slides on).
- Outcomes (`BlowOutcome`): glance, stopped (blocked or the armour held), bite (the weapon stays), through (a kill, or a heavy
  blade still moving; each man takes 40% off). This replaces the pole and greatsword sweet spots, `SpeedBonus` and
  `CleaveCap` for contact blows.
- Stagger and shove come from the jolt (weapon mass x speed, blunt x1.6, over the man's bulk), with no roll.
- Not done: the weapon sliding along a surface, and shield wear by momentum (it follows damage, which carries the weight).

### CC7 (2026-12-09)
- Trained fighters (tier 3+) often pick the swing that would bite hardest where it lands, weighted at random, not into a
  raised guard and less into a shield held ready (`ThinnestWay`).
- A shield at rest sits lower and further left: it catches thrusts and cuts from one side; overheads and the other cut get in
  until it is raised.
- Fixed two stalls that were there before this work: a man over 8 m from his place was locked and released on alternate
  ticks (`TooFarFromPlace`), and a spent duellist never went in again (three seconds without a blow is now enough).
- Weapon distance is the spacing rules there already were. No low strikes were added, so legs are still seldom hit.
- Duels (20 seeds, 120 s limit, `--bench-contact`): militia 9/20 done old, 1/20 contact; legionaries 20/20 and 8/20. Left to
  CC9's retune.

### CC8 (2026-12-09)
- Riders swing by the saddle (or pole) paths, from saddle height, twisted toward their man and leaning up to 0.7 m.
- A mount is its own shapes along its heading (barrel, neck, legs: `Horse`), the rider above it with his legs down its sides;
  a creature is a body and a head. No more odds on whether a blow or arrow takes the horse.
- Arrows and thrown gear meet the same shapes (`Battle.Touches`): a shield met takes them (raised over chest and face when
  under fire), the head is worth its wound (and 1.2 on damage).
- A couched lance is a line from hand to point against the shapes; a braced point has to reach the horse.
- Creatures' own attacks (sweeps, bites, trampling) are as before. In the drawing a rider's blade can sit a little under
  the sim's line where his arm will not reach.

### CC9 (2026-12-09)
- Contact is on in every battle; `BattleOptions.Contact` is gone. Creatures keep their own sweeps and bites, so the old
  angle sweep and the guard roll remain for blows *from* them only.
- Retune, all in `BattleContact.ForceOn` and the constants beside it: man on man ×1.7, from the saddle ×1.4 more, on a mount
  ×0.5, on creatures ×1.45 (huge ×0.85), and 0.4% per point of Arms between the two (cap 30%). Arrows ×1.35 with 9 cm slack;
  couched lances take a man within 0.42 m and only a raised guard stops one.
- A striker stoops or leans down to a low foe (`DipOf`); the saddle paths cross the front of the horse.
- `--agree` higher tier wins by gap 1-5: 70/88/83/100/100% (before: 70/81/92/100/75). `--tiers` within a few points of before;
  mamluk pages still lose every fight to the IV riders above them (as before).
- **Not done:** `--pacing` was not rerun; lords' judgement and auto-resolve weights are untouched.
- New test failures left: `CrushBeatsShields` (Doomcleavers 42 kills, 44 without the crush) and `HigherTierWins` (Guild
  Alchemists tie Alchemists, 1 of 3).
- The CC4 owner's gate was passed over: judge it in a quick-battle duel.

### Drawing put back (2026-12-09)
- CC4's drawing (the model posed from the sim's path) is removed: once CC9 turned it on everywhere, the swings and guards
  looked wrong in battle, first person and the character creator, which has no sim behind it. `Puppet3D.cs` and `FpRig.cs`
  are as before CC0; their strips (`IRONFIELD_ANIM`) are pixel-identical.
- So the drawn blade no longer shows exactly where the sim's weapon touched or stopped. Any return to that must blend into
  the hand-made animations, not replace them.

## Open questions (defaults used until the owner says)

1. Which game should it feel like? Default: Bannerlord's directional fighting, with armour mattering about as much as in
   Kingdom Come.
2. Are slower, readable swings wanted (CC3)? Default: yes.
3. Keep the four swing directions? Default: yes.
4. Should wounds to a limb do anything (a slowed leg, a dropped shield)? Default: not in this plan.
