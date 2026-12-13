# The storyline

Content is still a sample. The agreed Act 1 is in `pre-demo/ACT1.md`; its story fights are `SETPIECES.md`.

CAMPAIGN on the title screen plays the storyline; SANDBOX is the same world without it (`CampaignState.Story`; old saves
are sandbox). On a first game the five-step tutorial runs first, then the story starts.

**Built 2026-12-13: the systems only.** `Data/quests/story.json` and `Data/events/story.json` hold SAMPLE content that shows
each part once. The real story, its acts and its cast are not written yet.

## Data
`Data/quests/story.json`: `start`, `acts` (`id`, `title`), `people` (who speaks: `name`, `culture`, `female`, `age`), `steps`.

| Step field | Meaning |
|---|---|
| `id`, `act`, `title`, `task` | `task` is the line on the map card and the STORY page |
| `at` | marker on the nearest `town`, `castle` or `village` |
| `scene` | event raised when the step begins |
| `done` | conditions that must all hold (the events' language, `Campaign/EventConditions.cs`) |
| `do` | effects paid when done (the events' verbs, `Campaign/EventVerbs.cs`) |
| `next` | branches `{ "to", "when" }`; the first that holds is taken. None = the story ends. If none holds yet, the step waits |

Story conditions: `did:<signal>` counts since the step began (`won`, `lost`, `recruited`, `promoted`, `quest`, `talked`);
`answered:<event id>`; `flag:<name>` (set by a scene's choice) picks branches.
A new signal: add it to `Campaign.Signals` and call `Signal("name")` where the thing happens.

## Scenes and dialogue
A scene is an ordinary event in `Data/events/story.json` with no `moment`. `"speaker": "<person>"` puts that face at its head;
a speaker's event may have a single choice. A follow-up with `"days": [0, 0]` comes on the next page, so a conversation is a
chain of them.

## Code and checks
`Campaign/Story.cs` (model, `StoryTick`, `ValidateStory`), `MapScreen.Story.cs` (STORY tab of the quests screen, map card).
Test `StoryRuns`; shots `campaign-event-story*.png` with `IRONFIELD_EVENTS_ONLY=1`.
