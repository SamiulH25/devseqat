# Third person: animation overhaul (TP0-TP6; built 2026-12-02, awaiting the owner's call)

Owner's brief 2026-12-02: first person is the most immersive way to play; third person must be its equal.

## Where it stands

First person has a body of its own (`FpRig.cs`). Third person mostly shares one pose system with every soldier
(`PuppetPoses.cs`, `Puppet3D.cs`, `Motion.cs`).

| | First person | Third person, your captain |
|---|---|---|
| Hits, parries, blocks | Hands and head jolt by what happened and from which side; the blade drags as it bites | Camera shake and a generic flinch |
| Weight | Springs that overshoot, look sway, strafe lean, recoil | Critically damped carry-over: nothing overshoots or settles |
| Blows | Hand and blade paths in 3D, edge leading | Four numbers a key (`Key`: alpha, pitch, yaw, reach) |
| Body detail | Breath follows stamina, blood on the blade | Neither |
| Camera | Turns into swings, rolls with dodges | Mostly shake, kick and FOV punch |

Third person already has bounces, guard breaks, directional guards and leg IK. The gap is weight and contact more
than missing states.

## Rules for every phase

- Drawing only. The sim never reads a pose; `ReplayExact` stays green and balance does not move.
- Procedural: extend `Motion.cs` and `PuppetPoses.cs`. No authored clips (the Blockbench troll clips stay a preview).
- The sim's Windup / Active / Recover timing stays the truth: the weapon is at the man when the blow is.
- Your captain first. Soldiers get it in TP6, within the frame budget (`--bench-3d 1500`).
- Pose logic that can be tested stays headless (tests in `Tests/MotionTests.cs`).
- Each phase: look at captures yourself (no judge), `tools/check.sh`, commit.

## Phases

### TP0: a way to judge it
- Fix `IRONFIELD_ANIM`: on 2026-12-02, run on a desktop Wayland session (no `xvfb-run`), `anim-front.png` and
  `anim-side.png` came out black but for faint row lines. Cause not yet found.
- Add third-person captures through the real field camera (`IRONFIELD_SHOTS_FROM=thirdperson`): a strip of frames
  through each swing, a block, a parry, a clean hit given and taken, a dodge, start and stop, on foot and mounted.
- Keep a "before" set and record `--bench-3d 1500`.

### TP1: contact
- A third-person counterpart of `FpRig.Jolt`: a spring impulse on the captain's spine, shoulders, head and weapon arm,
  chosen from `Battle.PlayerHit` and the side the blow came from.
- The weapon checks and drags on flesh, stops on a shield or blade, and is flung on a guard break.
- The man you strike answers by direction and force.

### TP2: weight
- Underdamped springs where weight should carry through; blows and guards still arrive on time.
- Hips lead shoulders, shoulders lead the hand, in windup and strike.
- Plant and push at starts, stops and turns; lean into strafes and dodges; landing recoil.
- Tiredness shows: heavier breath, lower guard, slower return to ready.

### TP3: blows
- Hand, blade and edge paths in 3D for the captain by grip (one hand, two hand, pole) and direction, in place of the
  four-number keys, joining cleanly to guard, bounce and recover.
- Shield and off hand move with the blow. Then ranged: nock, draw, tremble, loose; crossbow span; javelin.

### TP4: camera
- Framing answers swings, guards and dodges (a small turn and roll, as `FpRig.Turn` and `Roll` do), scaled by the
  camera shake setting.
- The strike stays visible past your own back; check the duel (nearest zoom) and the default distance.

### TP5: detail and the saddle
- Blood on the blade and on the man, washed by rain and time.
- Mounted: the rider moves with the horse's gait, mounted cuts and the lance take the same contact and weight.

### TP6: everyone else
- Carry contact and weight to soldiers near the camera, gated by LOD, cheapest first.
- Check frame time against the TP0 numbers.

## Done when

Side by side, a swing, a parry and a hit taken read as strongly from behind the captain as through his eyes (the
owner's call), `tools/check.sh` passes and 1500 a side costs no noticeably more than before.

## As built (2026-12-02)

- **Layers** (`Motion.Body.cs`): underdamped springs read from the unit's own state (hit, guard taking a blow, bounce, clash,
  guard break, start, stop, dodge, landing), applied in `Puppet3D` to every man near enough to have carried joints
  (`Lod >= 0.36`, which is TP6's gate). Contact is read from the unit, not from `Battle.PlayerHit`, so soldiers get it too;
  only the flesh bite on your own blade comes from the screen (`Motion.Bite`).
- **Idle and gait**: breath (deeper and faster when tired), weight from leg to leg, glances, small gestures; heel-to-toe
  roll, more shoulder counter-turn and arm swing.
- **Soldiers (TP6)**: head, arms, hips, shoulders, breath and idle; no sprung spine (it broke `MotionFollowsFight`), and
  breath and tiredness only at rest. Momentum and contact on their spine stay with the pose code.
- **Blows**: curved paths between the same key poses for the captain only (`Puppet.Arc`; on soldiers they broke the no-snap rule of `MotionFollowsFight`), hips ahead of the hand, shield arm answering. The
  sim's timing is unchanged. Deviation from TP3: no separate 3D point paths per grip; the four-number keys remain.
- **Camera** (`BattleScreen.ThirdPerson.cs`): small turn and roll, by the camera shake setting; wider shoulder at blows.
- **Blood**: blade and chest stain, washed by time and rain.
- **Judging**: `IRONFIELD_SHOTS_FROM=thirdperson` saves six frames of each scenario (`tp-*.png`), one sim tick a drawn frame.
- **Not done**: the black `IRONFIELD_ANIM` sheet on a desktop Wayland session did not reproduce under `xvfb-run` (where it
  renders); not chased, since runs must not open a window. No separate rework of crossbow span or javelin paths. No lance-
  specific contact beyond the shared springs.
