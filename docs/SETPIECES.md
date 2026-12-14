# Set pieces (story fights)

Story fights with no deployment, a goal that changes and a place that burns. Ordinary map battles stay deploy and fight.

Play the first one: `dotnet run -c Release -- --village [birth]` (birth id from `Data/origins.json`, default `yeoman`).
Nothing is saved. Enter leaves a won fight or retries a lost one; hold Backspace to leave.

Code: `BattleSetPiece.cs` (data and rules, headless), `BattleScreen.SetPiece.cs` (lines, marks, fire, end),
`ScreenHost.SetPiece.cs` (the command and its shots). Data: `Data/setpieces/<id>.json`. Test: `--selftest SetPieceVillage`.

## Data
Places are `[along, across]` the village in metres, `+along` being where the trouble comes from.
- `spots`: named places. `groups`: `team`, `troop`, `men`, `at` (spot), `off`, `joined` (follows from the start), `kin`, `stays` (holds its post until you come),
  `yields` (cannot die: names the group that appears kneeling where he is struck down), `kneels` (that prisoner).
  A beat's `target` group is marked with `label`; a beat with only a `cut` ends with it. `do` also takes `follow` and `mend`.
  A team 0 group without `joined` waits until the captain comes within 6 m.
- `beats`, in order: `task`, `line` (said by the relative), `mark`, `do`, and either `until` (`joined`, `beaten` groups)
  or `choose` (marks; the first one reached sets its `flag` and runs its `do`).
- `do`: `spawn` a group, `fire` the house nearest a spot, `move` a group `to` a spot; `after` delays it by seconds.
- `cut`: shots shown before the beat is yours: `at` (a spot, `cart` or `kin`), `who`, `text`, `seconds`. The field runs
  slowly, ENTER skips, and the beat's clocks start when it ends.
- `limit` and `late`: seconds to `choose` in, and what happens if you do not. `if`: a beat played only when that flag is set.
- `cart` (top level): a `path` and the `seconds` to drive it. `do` can `roll` it, send it `away`, `hurt` the relative or make a
  group `leave`. Groups with `cart` walk with it; kill them before the end of the road and `grain_saved` is set.
- `ends` (top level): the won screen's lines, each with an optional `if` or `unless` flag.
- Each new thing asked of you (the beat's `tip`, your first block, idle companies) slows the field, darkens the edges and
  shows it in the middle of the screen.
- `ready`: a breather; the beat's raiders hold this many seconds, or until the captain goes to them.
- `tip`: what to do, with `{move}`, `{attack}`, `{block}`, `{all}`, `{charge}`, `{hold}` shown as keys. A nearby foe or idle
  companies override it. A `do` entry's `news` is a headline. Alerts and shouts are hidden.
- `{name}` and `{relation}` are the relative's.

- `nerve` (top level, 0.3): no raider breaks while more than this share of their group stands.

## Shots
`IRONFIELD_SETPIECE_SHOTS=/dir` with `--village` walks the beats and saves a frame of each cutscene shot, prompt and beat.
On Windows, start it on a separate desktop (`CreateDesktop` + `CreateProcess`) so no window shows.

## Not done
- The village fight has no `choose` beat now; `choose`, `limit` and `late` are unused and untested.
- The relative cannot die in it; a bad beating leaves them wounded for 14 days in the campaign (`Campaign/Opening.cs`).
