# The shape of combat: the film's fight in the game

Plan, 2026-11-29. **Nothing in CS1-CS8 is built.** The owner saw a film shot fall into thin, scattered companies and stray horse
("a cluster fuck"). The film's battles were restaged, and the owner asked that the main game fight like them. The aim: in any
field battle, whoever commands, you can see two lines, where they meet, who is winning, and the moment one breaks.

## Where things stand

Seen with `--trace out 21 260 120` (382 men against 374; seeds 5 and 9 alike).

| Cause found | Was | State |
|---|---|---|
| The general's companies and the Front divisions act apart | half the line 50 m ahead by 30 s | fixed in shared AI code (`General`, `BattleAI.cs`) |
| The general's places drift sideways | a company drifted 65 m sideways | fixed (places kept from the middle of those still in line) |
| Bows walk out alone | 58 men to 1 by 30 s | fixed (`BowsAhead`) |
| Foot chase loose horse | companies 40 m behind their own line | fixed (`FootGap`) |
| Riders scatter singly | 270 m across | better, about 160 m (`HorseLeash`); horse against horse still scatters |
| Men drawn without depth | stakes, arrows, arms over everyone | fixed (`DepthAB`, stakes as timber) |
| Companies drawn up on top of each other | wing horse in a line company by 30 s | open |
| Lines three ranks deep (`Ranks`: 31-80 men) | stringy from above | open |
| Lines break late and man by man | before: 0 running at every look; now: a handful from 60 s, 17 and 49 of 203 and 265 at 90 s, neither side beaten at 120 s | better, open |

These fixes are in the sim, so every AI-led battle in the game (the enemy's side, allies) already has them, uncommitted on
`combat-rework`. They have had three traces, one field layout and the self-test; no balance run. **What is not done:** your own
companies, the overlaps, depth, horse, the break, and the balance. CS1 decides whether what is there stays.

## Rules

- Deterministic: the sim's own `rng` only; replays stay exact (`ReplayExact`).
- Your orders win. Nothing here moves a company you ordered, except what it does inside the order (whom it goes for, its ranks).
- No test is weakened. The self-test fails 29 of 362 today and 30 of 362 at `5eb78396`; a phase may add none.
- Each phase lands alone, with traces before and after, so a bad one can be taken out.

## Phases

**CS1. Measure, then keep or drop the fixes.** Make `--trace` print four numbers a battle: overlap (share of men standing in
another company's block), stray (men more than 12 m past their company), contact (share of foot at blows while the lines are
engaged), and time from first contact to the first company running. Run 8 seeds x the layouts (Open, Ridge, WoodedFlank,
Hedgerows, Village, RiverLine) x 3 sizes, at `5eb78396` and now. Run `--balance 4`, `--agree 4 5`, `--tiers 3`, `--grounds 24` on
both. Keep the AI fixes if no number is worse past noise; retune or take out any that is. The targets of CS2-CS7 are set here.

**CS2. One plan for the line.** A `LinePlan` a side, made at deployment and kept: a middle, a facing, and a slot a company (foot
by width, wings past the ends, bows ahead or behind, reserve behind). The general, `HoldLine`, `GuardFlank`/`WingSpot` and `Form`
all take places from it instead of each working out its own. The middle moves forward at the pace of the slowest; the facing
turns only when the foe is more than 35 degrees off it. A lost company's slot closes up. Files: new `BattleLine.cs`;
`BattleAI.General`, `BattlePosts`, `BattleDivision.Form`. Test: no two companies of a side share ground while marching, on every layout.
Open: the swinging outer company (`wing`) and `HoldsGround` must become moves of the plan.

**CS3. Your companies too.** Inside your orders, the same manners: a charging company sticks to the foe in front and does not
chase loose horse; A-MOVE and ADVANCE by several companies keep them level; horse sent in comes back as a company (it already
reins in when its foe breaks, `HorseReinIn`). `FULL CHARGE` (`Squad.Reckless`) keeps the old freedom. Test: four companies told to
advance meet the foe within 2 s of one another, and an order to go for horse is still obeyed.

**CS4. Deeper lines.** The film's blocks are 14-16 files by 4-5 ranks and read as a body; the game's 60-man companies stand
about three deep. Raise the ranks (`Battle.Ranks`) for foot of 40 and up, and check `Wrap`, reach and bow ranks, deployment width
and the formation widgets with it. This shifts balance (fewer men strike at once, fights last longer), so it goes in alone.

**CS5. Horse that charge.** A company of horse gathers into its block before it gallops, hits on a front, and goes through or out
together; against horse the two pass, gather on their own side and turn. `RideToRally` stays the veterans' edge (a better spot,
sooner). No charge is aimed through trees, hedges or stakes while a clear lane lies within 30 degrees (`HorseGoing`). Tests:
`HorseRegroup` and `HigherTierWins` as they are, and riders within 40 m of their company's middle 80% of the time.

**CS6. The break.** Men run as a company, so you see it. Look first at why so few do: `RoutAt`, the dead counted
against morale, `Steadied`. Then: a company at half with foes on its flank breaks whole; the next one along is shaken; the side's
line turns when two in three are gone. Bound: the fight from contact to first break lasts 40-90 s at even odds. Auto-resolve is
recalibrated after it (`--agree`).

**CS7. The eye.** In the fight and command views: fewer loose arms and arrows near the lines (cap by patch), dust where horse go
in, dead under the men. Shots: `fight-*.png`, `command-*.png`, `IRONFIELD_SHOTS_FROM=clash`, a press run on each layout, looked at.
Cost: `--bench-3d 1500` and `--bench 1500` before and after (the depth write and timber stakes have not been timed yet).

**CS8. Balance and the record.** The CS1 runs again, the campaign's pacing (`--pacing 8`), quick-battle presets at every size,
sieges unchanged (`Wall != null` skips the field AI). Update README, DEVELOPING.md 4, CLAUDE.md; this plan to `docs/archive/`.

## Order, size, risk

CS1 first (a day of runs, decides the rest). CS2 and CS5 give most of what the owner sees. CS4 and CS6 move balance most: last,
one at a time, each with `--agree` after. If the demo is near, CS1 + CS2 + CS3 + CS7 is the set to ship.

## For the owner to decide

1. CS4: fights lasting longer with deeper lines, yes or no?
2. CS6: should lines break sooner than now (more chases), or only more visibly?
3. CS3: should your companies refuse to chase horse by default, or only with a standing rule you set?
