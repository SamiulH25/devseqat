# Paths of power: aura and magic as ways to play (PA0-PA8; nothing built)

Owner's brief 2026-12-02: overhaul aura and magic and tie them to progression, so each is a truly viable path.
Builds on docs/archive/ARCANA.md (read its "As built").

## Why they are not paths yet

- No skill in `Campaign/Skills.cs` is about aura or magic: levelling the captain never advances either.
- Aura XP fills a pool that stops at a wall; the walls want duels and vigils. ARCANA's last census: Kindled day 59-120 for a
  plain captain, Aura Knight in 1 run of 8.
- Magic is something your company hires, not something you grow. Census: magic in about 1 battle in 13 (median).
- Breakthroughs give numbers and fixed forms, not choices.

## Shape (owner's decisions, 2026-12-02)

- **No Art path for a human captain.** The captain never casts. Magic stays the company's circle, which they command.
- **Any path is open** (read as: no lock; a captain may advance in both).
- **The forms go**: the U/I/O/L techniques, order and path forms, your own form and its aspects.

| Path | You are | Grows by | In battle |
|---|---|---|---|
| Blade | the champion | your own kills, parries, duels | aura blade and armour, passive choices |
| Banner | the commander | battles won, men kept alive | presence, company-wide effects, your circle |

- **A tree per path**: each tier (1-5) offers a choice of two, replacing flat gifts and forms.
- **Growth from play**: every battle moves a path visibly, auto-resolved ones too; walls become a choice of trials that the
  quest log tracks and the map points to.
- **Magic in progression**: Banner choices and skills deepen the circle (Will, prepared spells, doctrine).
- **Skills, orders, gear, companions** each have a hook per path; orders teach tree choices where they taught forms.
- **The world answers**: lords and champions on the same paths, at a rate the census checks.

## Phases

- PA0: census targets and baseline (`--arcana 4`).
- PA1: remove the forms (`Forms.cs`, `BattleForms.cs`, `OwnForm.cs`, `Data/forms.json`, HUD, keys, enemy champions' forms);
  old saves load.
- PA2: two path tracks, growth and trials. PA3: Blade tree. PA4: Banner tree, with the circle.
- PA5: skills, gear, orders, companions. PA6: enemies on paths. PA7: screens. PA8: balance (`--agree`, `--realms`).

Rules kept from ARCANA: deterministic, auto-resolve agrees, old saves play, `AuraBound` holds (no one-man army).

## Targets (proposed)

Each path: first tier by day 15, third by day 90, in a plain run played that way.
