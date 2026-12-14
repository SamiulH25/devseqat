# The storyline

Act 1's opening is written; the rest of the act is not. The agreed Act 1 is in `pre-demo/ACT1.md`; its story fights are `SETPIECES.md`.

CAMPAIGN on the title screen plays the storyline; SANDBOX is the same world without it (`CampaignState.Story`; old saves
are sandbox). A story campaign has no tutorial: `Campaign.StartOpening` (Campaign/Opening.cs) puts you in your home village
with twelve neighbours and the raid is played at once (docs/SETPIECES.md).

The opening: the raid, the chief's judgement, the quarrel it starts, the goodbye, then the road to a town. The winter grain is always
lost; the neighbours who fell and your relative's wound carry into the campaign (`FinishStoryFight`).

## Data
`Data/quests/story.json`: `start`, `acts` (`id`, `title`), `people` (who speaks: `name`, `culture`, `female`, `age`), `steps`.

| Step field | Meaning |
|---|---|
| `id`, `act`, `title`, `task` | `task` is the line on the map card and the STORY page |
| `at` | marker on the nearest `town`, `castle` or `village` |
| `scene` | event raised when the step begins |
| `setPiece` | story fight played when the step begins; its `done` usually waits on the flag `FinishStoryFight` sets |
| `done` | conditions that must all hold (the events' language, `Campaign/EventConditions.cs`) |
| `do` | effects paid when done (the events' verbs, `Campaign/EventVerbs.cs`) |
| `next` | branches `{ "to", "when" }`; the first that holds is taken. None = the story ends. If none holds yet, the step waits |

Story conditions: `did:<signal>` counts since the step began (`won`, `lost`, `recruited`, `promoted`, `quest`, `talked`);
`answered:<event id>`; `flag:<name>` (set by a scene's choice) picks branches.
A new signal: add it to `Campaign.Signals` and call `Signal("name")` where the thing happens.

## Scenes and dialogue
A person with `family` (`relative`, `mother`, `father`) is the captain's own; story text can use `{kin}`, `{relation}`,
`{village}`, `{mother}`, `{father}`. A scene is an ordinary event in `Data/events/story.json` with no `moment`. `"speaker": "<person>"` puts that face at its head;
a speaker's event may have a single choice. A follow-up with `"days": [0, 0]` comes on the next page, so a conversation is a
chain of them.

## Code and checks
`Campaign/Story.cs` (model, `StoryTick`, `ValidateStory`), `MapScreen.Story.cs` (STORY tab of the quests screen, map card).
Test `StoryRuns`; shots `campaign-event-story*.png` with `IRONFIELD_EVENTS_ONLY=1`.
