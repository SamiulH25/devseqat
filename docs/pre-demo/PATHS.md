# Paths of power: aura and magic as ways to play (built 2026-12-02; see "As built")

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

## As built (2026-12-02)

- Blade is the aura as before (tiers, walls, trials); Banner is new (`Campaign/Paths.cs`): tiers 1-5, XP from battles,
  a trial per tier, no aura needed. Both can be advanced. 20 gifts in `Gifts.cs`.
- First walls are nearer: Kindled after 15 XP or six seasoned wins.
- Forms, aspects, your own form and the ARCANA paths (Sword, Banner, Hearth) are out. Old "banner"/"hearth" saves get
  banner tiers. **`BattleForms.cs`, `Forms.cs`, `Campaign/OwnForm.cs`, `Data/forms.json` are still on disk**, excluded in
  the csproj; delete them and the exclusion.
- Hooks: Arms speeds Blade XP; Leadership, companions and earned banner honours speed Banner XP; the circle by the
  Hearth and Deep Circle gifts; an order's rank allows second gifts; the Black Flame sharpens the blade and corrupts.
- Enemies: order knights keep aura blade and armour; lords carry a banner (tier by their army's, to III).
- Left out: item-based path hooks, creator choices, map pointers for banner trials beyond the K sheet and trial card,
  and the PA8 balance passes (`--agree`, `--realms`, the day-15/day-90 targets) unless noted below.
