# UI audit against `UI_STYLE.md` (2026-12-13, commit 78d41819)

From 1280x720 shots of the title, creator, campaign, town and battle screens. Not covered: the settings screen (read from
code only), save/load, the fair and auction, legends, hover and disabled states. Delete a row when it is fixed.

## Broken (fix first)

| Where | Problem | Rule |
|---|---|---|
| Kit | Tooltip text runs out of its box and covers the gear slots | 2.8 |
| Arena | Names and descriptions cut: "YARD PIT BRAWL..", "SPAR THE YARD.." | 2.8 |
| Results, encounter, map | "NORTHGATE BANDIT CAM", "KINGDOM OF..", next-step toast "SEE A..", pinned quest ".." | 2.8 |
| Battle cards | "ARBALES. I", "ARBALE. II" | 2.8 |
| Battle result | One history line leaves its box (`overflow.txt`) | 2.8 |

## Screens that need a redesign

| Screen | Problem | Rules |
|---|---|---|
| Train (town), workshop, captives, harbour, rest, elders, train at top of line | One or two rows on an empty panel | 2.1, 2.6 |
| Keep: fief, garrison | Grid of word buttons; lower half empty | 1.1, 2.6 |
| Company board, notables | Small cards in a corner, a dense side column, the rest empty | 2.1, 2.6 |
| Lords | 13 near-identical rows and 9 tabs | 5.5, 5.6 |
| Household, legend, own order | Text on a blank panel; own order shows no figure | 1.1, 1.2, 2.6 |
| Upgrade (top of line) | One card in an empty half screen | 2.6 |
| Arena | Rows of words, several FIGHT/AUTO pairs, no picture | 1.1, 2.3 |
| Siege panel | Five sentences describing engines | 1.1, 1.2 |
| Tavern | Six boxed options and quoted paragraphs around a small painting | 1.2, 2.1, 2.2 |
| Creator | Four columns; paragraphs on every step; seven tabs | 1.2, 2.2, 5.5 |
| Controls overlay, settings | Walls of text; a sentence under each settings page | 1.2 (needs an exception or a redesign) |

## Across many screens

- **Explanatory sentences** (1.2): household and legend footers (`MapScreen.Realm.cs:134`), inventory (`MapScreen.Inventory.cs:103,115,151`),
  fair (`MapScreen.Fair.cs:14,21,25`), settings (`SettingsScreen.Rows.cs:11-15`), town street blurb under the name, summons and
  rank popups, encounter hints.
- **Too many tabs** (5.5): book bar 9, lords 9, captain 6, creator 7.
- **Primary button** (2.3): no `Gilded` bottom right on kit, company board, lords, siege; encounter's ATTACK is centre.
- **4 px grid** (2.4): widespread. `UiKit.cs` has 158 of 205 `ui.U(n)` values off grid and `MapScreen.Hud.cs` 147 of 244, so fixing the
  toolkit comes before fixing screens. Street painting files are art, not layout: the rule should say so.
- **Parchment cards** (5.4): contract board and its sheet, event popup, loading "word of counsel", the oath.
- **Said twice** (1.5): upgrade tree header repeats counts shown below; contract title and sum appear on both card and sheet.

## Already close

Market and armourer (rebuilt 2026-12-13 as a stall), title, recruit, muster, for hire, elites, order chapter, orders, atlas, food, encounter, talk, order wheel.

## Suggested order

1. Truncation and tooltip bugs.
2. Toolkit: grid and a tooltip that sizes to its text.
3. Keep, company board, lords, arena.
4. Sentences into tooltips, everywhere.
