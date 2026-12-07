# Troop cut and faction pass (2026-12-07)

Status: built. Monster roster, mages and aura knights are a separate plan, still to be talked through.

## Rules

- One troop, one job. A branch in a tree is a choice of job, never two versions of the same one.
- A realm's main line is reliable everywhere. A subculture's troops are stronger in one situation and are recruited
  where those people live.
- A removed troop id is listed in `"was"` on its replacement (`Troops.Resolve`), so old saves load.

## What was done

- Cut from 510 troops to 354, then 11 outlaw troops added (365). The aim of about 18 a realm was **not** reached: realm
  cultures hold 32-41 each, counting their mages, knight order and noble troops.
- Seven subcultures keep their own troops, each with one trait (`BattleHome.cs`): Azure march (outrider), Crimson alpine
  (hillborn), Northern taiga (woodwise), Southern dune (sandborn), League fen (fenborn), Steppe salt (ironclad), Order
  warden (holdfast). The others recruit their parent culture's troops; the map keeps their names and places.
- Skar: no horses. Six cavalry troops ride war boars (III and below) and war bears (IV and up). Every Skar man but the
  mages has `bulk` 1.35: more life and damage, a bigger body, 1.35 places in a company, 1.3 times the cost.
- Qadir: the Collegium of Qadir, scholar-engineers. Fire, glass, camels and a paid household guard; no religion. Ids
  keep their old words (`ghazis`, `mamluk_foot`) so saves and tests hold; only the shown names changed.
- Outlaws: hedge spears and pikes, slingers, snaremen, moss troopers, horse bows, deck throwers, corsair crossbows, black
  guard, hired crossbows. A band fields up to four kinds (`Campaign/Bandits.cs` `FillOutlawCompanies`).

## Left open

- No new art for outlaws, Qadir or Skar men; only the beast mounts are new on screen. The flat (Low quality) sprites draw
  boar and bear mounts as wolves.
- Outlaw kinds differ by breed of band, not by region.
- Other faiths and the Chapter of Tarn were not touched.
- Self-test: `Calibration` (auto-resolve agrees 8 of 12, needs 9) and `MotionFollowsFight` (3 hand snaps, seen with the
  heavier clansmen) fail since this work. 17 other tests already failed before it.
