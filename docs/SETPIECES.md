# Set pieces (story fights)

Story fights with no deployment, a goal that changes and a place that burns. Ordinary map battles stay deploy and fight.

Play the first one: `dotnet run -c Release -- --village [birth]` (birth id from `Data/origins.json`, default `yeoman`).
Nothing is saved. Enter leaves a won fight or retries a lost one; hold Backspace to leave.

Code: `BattleSetPiece.cs` (data and rules, headless), `BattleScreen.SetPiece.cs` (lines, marks, fire, end),
`ScreenHost.SetPiece.cs` (the command and its shots). Data: `Data/setpieces/<id>.json`. Test: `--selftest SetPieceVillage`.

## Data
Places are `[along, across]` the village in metres, `+along` being where the trouble comes from.
- `spots`: named places. `groups`: `team`, `troop`, `men`, `at` (spot), `off`, `joined` (follows from the start), `kin`.
  A team 0 group without `joined` waits until the captain comes within 6 m.
- `beats`, in order: `task`, `line` (said by the relative), `mark`, `do`, and either `until` (`joined`, `beaten` groups)
  or `choose` (marks; the first one reached sets its `flag` and runs its `do`).
- `do`: `spawn` a group, `fire` the house nearest a spot, `move` a group `to` a spot; `after` delays it by seconds.
- `ready`: a breather; the beat's raiders hold this many seconds, or until the captain goes to them.
- `tip`: what to do, with `{move}`, `{attack}`, `{block}`, `{all}`, `{charge}`, `{hold}` shown as keys. A nearby foe or idle
  companies override it. A `do` entry's `news` is a headline. Alerts and shouts are hidden.
- `{name}` and `{relation}` are the relative's.

## Shots
`IRONFIELD_SETPIECE_SHOTS=/dir` with `--village` walks the beats and saves one frame of each (~3 min under xvfb).

## Not done
- Not yet part of a campaign: nothing calls it from the story, and its outcome flags are not carried over.
- The relative cannot die in it; the "wounded" result is only shown.
