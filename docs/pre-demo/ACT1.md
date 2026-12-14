# Act 1: A Name Worth Hiring (agreed direction, 2026-12-13)

Designed with the owner. Work **paused 2026-12-13** after the village fight. It replaces the earlier opening story: for new
story work Sergeant Alden, Captain Orrin and the intro film do not exist. The code still plays them (`FIRST_HOUR.md`).

## Owner's decisions
- Start small: you and about twelve people from home, not an inherited company.
- The first named character is your relative, decided by your birth (`docs/FAMILY.md`).
- Story fights are spectacle, not the deploy-then-fight loop: set pieces (`docs/SETPIECES.md`). Ordinary map battles keep it.
- A story fight must be readable: breathers, what-to-do tips, headlines (from the owner's first play: "fun but chaotic").

## Shape
1. Your home village at dusk; your relative says raiders are coming. **Built** (`--village`). The lane fight is a feint: a
   second band drives off the winter grain, too far gone to catch, and your relative and the children are shut in a burning
   house. You break them out. (Dropped 2026-12-14, owner: a timed choice between the grain and your relative made no sense.)
   Longer since 2026-12-14 (owner: too short): a quiet opening scene, the lane, the south yards, the rescue, holding while the
   children get clear, the chief (marked, taken alive) and an aftermath scene before his judgement.
2. Judge the raiders' chief. Their spring died, so they stole to eat: first choice, first hint of the main story.
3. Leave home: the harvest is lost and the family cannot feed you all.
4. Paid jobs, recruit, send money home; the village does better or worse for it.
5. Grow to about 60 and win your name. The act ends with a letter from your mother: your own spring is failing.

## Built from the shape above
Steps 1 to 3, played by a new campaign (`Campaign/Opening.cs`, `Data/quests/story.json`, `Data/events/story.json`).
Chosen by Claude while the owner had not said (2026-12-13), change freely: you leave after a family quarrel over the
chief; the chief can be hanged, freed or taken along; you start at home with twelve neighbours and your relative.

## Still open
- Steps 4 and 5: paid jobs, money home, the village doing better or worse, growing to about 60, the mother's letter.
- Two more set pieces (a mid-act one, a night raid or bridge; the finale at home).
- The chief taken along is only a levy man; nothing later remembers him.
- A story campaign has no map lessons now (the old tutorial belongs to the old opening). Sandbox keeps them.
- The wider story (acts after 1) is undecided.

## State of the village fight
Test bot wins it with its health refilled, so difficulty is unmeasured. The owner played it once, before the breathers and
tips; the cutscenes, the rescue and the slow-motion prompts have not been played.
