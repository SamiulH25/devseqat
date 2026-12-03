# Paths of power: aura and magic as ways to play (draft for the owner; nothing built)

Owner's brief 2026-12-02: overhaul aura and magic and tie them to progression, so each is a truly viable path.
Builds on docs/archive/ARCANA.md (read its "As built").

## Why they are not paths yet

- No skill in `Campaign/Skills.cs` is about aura or magic: levelling the captain never advances either.
- Aura XP fills a pool that stops at a wall; the walls want duels and vigils. ARCANA's last census: Kindled day 59-120 for a
  plain captain, Aura Knight in 1 run of 8.
- Magic is something your company hires, not something you grow. Census: magic in about 1 battle in 13 (median).
- Breakthroughs give numbers and fixed forms, not choices.

## Proposed shape

Three paths the captain commits to, each with its own growth, choices and battle verb:

| Path | You are | Grows by | In battle |
|---|---|---|---|
| Blade (aura) | the champion | your own kills, parries, duels | forms, aura blade and armour |
| Banner (aura) | the commander | battles won, men kept alive | presence and company-wide forms |
| Art (magic) | the master of a circle | spells cast, wells held, rites | you order the circle and cast yourself |

- **A tree per path**: each tier (1-5) offers a choice of two, replacing flat gifts.
- **Growth from play**: every battle moves your path visibly, auto-resolved ones too; walls become choices of trial that the
  quest log tracks and the map points to.
- **Skills feed paths**: path perks in the skill tree, bought with the same points as the rest.
- **Gear, orders, companions** each have a hook per path.
- **The world answers**: lords and champions on the same paths, at a rate the census checks.

## Phases

- PA0: census targets and baseline (`--arcana 4`).
- PA1: path choice (creator and first stirring), save fields, old saves mapped from `CaptainState.Path`.
- PA2: growth and trials. PA3: Blade tree. PA4: Banner tree. PA5: Art tree and the captain casting.
- PA6: skills, gear, orders, companions. PA7: enemies on paths. PA8: screens. PA9: balance (`--agree`, `--realms`).

Rules kept from ARCANA: deterministic, auto-resolve agrees, old saves play, `AuraBound` holds (no one-man army).

## Targets (proposed)

Each path: first tier by day 15, third by day 90, in a plain run of that path; a battle of every three shows its verb.

## Decisions wanted

1. Does the captain cast spells themself (Art), or only command a circle?
2. Is a path exclusive, or one main and one lesser?
3. Rebuild the tiers and forms, or keep today's 27 forms and hang the trees on them?
