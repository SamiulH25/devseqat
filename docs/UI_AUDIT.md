# UI audit against `UI_STYLE.md` (2026-12-13, commit 78d41819)

From 1280x720 shots of the title, creator, campaign, town and battle screens. Not covered: the settings screen (read from
code only), save/load, the fair and auction, legends, hover and disabled states. Delete a row when it is fixed.

## Left over

| Where | Problem | Rules |
|---|---|---|
| Battle cards | Long troop names are cut to keep the numeral ("ARBALES.. I") | 2.8 |
| Battle result | One history line is cut at the edge | 2.8 |
| Creator | Four columns; seven tabs; story and ledger text | 2.2, 5.5 |

## Across many screens

- **Explanatory sentences** (1.2): inventory (`MapScreen.Inventory.cs:103,115,151`),
  fair (`MapScreen.Fair.cs:14,21,25`), town street blurb under the name, summons and
  rank popups, encounter hints.
- **Too many tabs** (5.5): book bar 9, lords 9, captain 6, creator 7.
- **Primary button** (2.3): no `Gilded` bottom right on kit, company board, lords; encounter's ATTACK is centre.
- **4 px grid** (2.4): widespread. `UiKit.cs` has 158 of 205 `ui.U(n)` values off grid and `MapScreen.Hud.cs` 147 of 244, so fixing the
  toolkit comes before fixing screens. Street painting files are art, not layout: the rule should say so.
- **Parchment cards** (5.4): contract board and its sheet, event popup, loading "word of counsel", the oath.
- **Said twice** (1.5): upgrade tree header repeats counts shown below; contract title and sum appear on both card and sheet.

## Already close

Market and armourer (rebuilt 2026-12-13 as a stall), fief and garrison, arena, company board, sparse town tabs (painted scenes, 2026-12-13), lords (portraits), own order (rebuilt), siege engines, tavern (the common room), household, legend (hung banners), upgrade at the top of a line (yard), creator lists, settings, controls, title, recruit, muster, for hire, elites, order chapter, orders, atlas, food, encounter, talk, order wheel.

## Suggested order

1. Toolkit: the 4 px grid.
2. Sentences into tooltips, everywhere.
