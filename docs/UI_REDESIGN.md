# UI audit and redesign proposal (2026-12-07, branch `playtest`)

Status: built on `playtest`, 2026-12-07. The audit below describes the game **before** the work; see "As built" at the end.

## How it was checked

Headless screenshots from the `IRONFIELD_*_SHOTS` sets (about 390 frames) plus a clip script for the screens with no
shot hook (settings pages, quick battle, map key screens, pause menu), at 720p and 1080p with interface scale AUTO.
Frames were reviewed mostly as contact sheets; the battle films and pose galleries were only sampled.
Not seen: the battle pause menu, tournaments, fairs and gatherings, dice, the first-person HUD, 1440p, 4K, ultrawide,
and any hover or drag behaviour beyond what the staged shots show.

## Rating: 5.5 / 10

The art is good. The layout and information design are weak.

| Area | Score | Why |
|---|---|---|
| Painted scenes: title, loading, streets, camp, halls, talk, events | 8 | Distinct, atmospheric, clearly this game |
| Character creator | 7.5 | Clear steps, live captain, running ledger |
| Encounter screen | 7.5 | Both armies, odds and choices readable at once |
| Visual consistency (iron plates, gold, heraldry) | 7 | Coherent, but every screen has the same weight |
| Settings | 7 | Clean; each page scrolls with room to spare around it |
| Management panels: party, captain, kit, realms, lords, market, orders | 4 | Tiny dense text, large empty areas, no focal point |
| Settlement tabs | 4.5 | A good street is covered by a generic box |
| Map HUD | 4 | Eight scattered blocks, a 12-button text column |
| Battle command HUD | 4 | Five clusters of very small text; tip card sits over the field |
| Battle fight HUD | 6 | Mostly clean; tip card and key hints crowd it |
| Readability | 3.5 | Text is 7 px tall at 720p and about 11 px at 1080p |
| Robustness | 3 | Scale 2x at 720p destroys most panels |

## Defects found (worth fixing with or without a redesign)

1. **Interface scale is not clamped to the window.** `Settings.UiFor` returns the chosen value whatever the window size.
   At 720p with 2x the party, captain, quick battle, map HUD and title screens overlap until unreadable.
   `tools/clips/settings.json` uses exactly this, so trailer footage of those screens is affected too.
2. Household tab: the footer sentence runs off both screen edges.
3. Realms screen: "16 LORDS, 3 TOWNS, 16 CASTLES" leaves its card (`overflow.txt`).
4. Town KEEP, HALL tab: a blank panel with no empty-state line.
5. Names are cut ("SILVER..", "PALADIN..", "IRONWELL..") on cards that sit next to unused space.
6. The overflow check only catches text leaving a panel. It does not catch widgets overlapping, so defect 1 passes it.

## Why it reads badly

- **One container for everything.** A centred dark box with a ribbon and a CLOSE button serves a two-line summons and the
  whole party screen alike.
- **No type hierarchy.** One uppercase 5x7 font, nearly always at caption size, so headings, values and help look the same.
  The mixed-case prose in events and talk is clearly easier to read.
- **Fixed sizes.** Panels do not grow into large windows or reflow at large scales.
- **Everything shown at once.** Stats, rules text, key hints and locked choices share one level.
- **No shared navigation.** Each management screen is opened and closed on its own; the way to the next is memory of keys.

## Redesign: "the captain's table"

Keep the art direction: painted scenes, iron, gold for you, heraldry colours, pixel puppets. Replace the layout.

### 1. Foundations

- Type: three sizes only (body, heading, title), body never below 14 px at 720p and 21 px at 1080p.
  Mixed case for sentences, uppercase only for headings and buttons.
- Interface scale: clamp to what the window can hold (`min(chosen, fit)`), and offer only the sizes that fit.
- A small layout kit (row, column, grid, scroll list) in `Ui`, so widgets take space from their parent instead of fixed
  rectangles. Check: a shot-run test that no two widgets overlap, at every offered scale.
- Colour: gold means "yours or selected" only. Today it also marks headings, prices and borders.

### 2. One management shell

A full-screen book with a top tab strip replaces nine separate modals:

```
[Company] [Captain] [Kit] [Camp] [Quests] [Lords] [Realms] [Map]          crowns  men  food
+------------------+--------------------------------------+------------------------+
| LIST             | THE PICKED THING                      | ACTIONS               |
| (cards, scroll)  | large art, 4-6 key numbers            | 1 primary, 2-3 others |
|                  | detail behind fold-outs               |                       |
+------------------+--------------------------------------+------------------------+
```

- The existing keys (P K I C J L R M) open the book on that tab. Q and E move between tabs. Esc closes.
- Divisions become a mode of Company. Legend, Career, Orders and Peerage go under Captain.

### 3. Settlements

The street stays visible. A business opens as a side sheet on the right half, not a box over the buildings.
Places keep their signs; Food, Rest, Captives and Leave stay on the bottom bar.

### 4. Map HUD

- Top bar, one line: date, season, speed, crowns, upkeep, food, men, current war.
- Bottom left: the next goal or pinned quest (one card).
- Bottom right: minimap, with one BOOK button replacing the 12-button column.
- Bottom centre: the company strip, collapsed to icons until hovered.
- The log fades after a few seconds.

### 5. Battle HUD

- Command view: one bottom dock (company cards in the middle, orders on the right, captain on the left).
  Officers fold into the cards as division colour bands. Balance bar and speed stay at the top.
- Show only orders the selection can use; formations behind one button that opens a fan.
- Cards and floating markers one text size larger.
- Fight view: captain vitals and arm chips only. Key hints fade after first use.
- Tips: a slim strip above the dock, one sentence, dismissed by doing the action.

### 6. Event, talk, encounter, creator, title

Keep. Only apply the new type sizes.

## Order of work

Each phase ships and can be checked by shots on its own.

1. Fix defects 1-5. Small, no design decisions.
2. Type sizes, layout kit and overlap test, proved on one screen (Company).
3. The management shell; move the other screens in one at a time.
4. Map HUD.
5. Battle HUD.
6. Settlement side sheet.

## As built

Done: interface scale held to the window; panel notes wrap; the captain's book (`MapScreen.Book.cs`); the new map HUD;
the battle dock, SHAPE fan, tip strip and fading hints; the settlement side sheet; captions raised from 10.8 to 12 px at
720p and battle text scale from 0.75 to 0.875; a button-overlap check in shot runs (`Overflow.cs`).

Defect 4 was wrong: the blank HALL tab is one staged frame before the hall scene opens, not a fault in play.

Not done as proposed:

- No row/column layout kit in `Ui`; layouts are still hand-placed rectangles.
- Captions are 12 px at 720p, not the proposed 14 px floor, and sentences outside events and talk stay uppercase.
- The book does not use one list | detail | actions grid; each page keeps its own layout. Sergeants is its own tab.
- Officers do not fold into the company cards: officers' companies have no card, so the officer list stays on the right.
- Camp and the company scroll keep their painted layouts under the tab strip.
- Gold is still used for headings, prices and borders as well as selection.

## Second pass (2026-12-07): the rating of the first build

A Sonnet reviewer rated the first build 6.5 / 10 from the shots and listed 16 changes; they were made:

- Sentences are drawn in mixed case (`Casing.cs`: four words or more ending in a stop; names and key names kept), so the
  note above that sentences stay uppercase no longer holds. Story and talk prose is larger.
- Battle: tips at the top, a step at a time, matched to the view and hidden under the order rings; two-line officer cards;
  short enemy card (hold ALT for the kit); the reserve tray folds in battle; company cards in one row; fight view without
  the CTRL/ALT tags, with larger vitals icons and smaller friendly standards close by.
- Book: Sergeants folded under Company (V still opens it); tabs with icons and keys, one close button; Quests and Lords as
  list and detail; career ladder with the picked rank in full; skill track with perk nodes; atlas realm names and legend.
- Map HUD, armourer, contract board, siege panel, roll, kit, quick battle and settings fixes.

## Third pass (2026-12-07): the rest of that list

- Battle small text is a fifth larger (HUD font 11.6 -> 13.6). Officer cards, order buttons and spoken lines make room. This is still
  short of the reviewer's 10 px glyph height at 720p, which would not fit the layouts.
- In the fight the reserve is a tab at the end of the card dock (count led, reserve, horn); its list opens on hover.
- The order deck is three groups: fighting (left), marching (top right), the company's business (under it).
- A battle tip's step is also done by doing what it asks (`Tips.Did`); the deployment tip goes when the battle starts.

- Career: a rung ahead is a checklist with where you stand (`Campaign.RankChecks`). Quest detail shows a patron face made
  up from the patron's name (a patron is not a character). Talk replies are drawn a fifth larger.
- Armourer rows keep their stats in columns; the smith writes the cost or the reason over each button.
- At night a pool of light lies under each place and your company (`NightMarks`; screen-drawn, so it can lie over a tree).
- Realm names differing between shot sets is not a fault: the UI clip's save predates the 2026-11-22 rename, and a save keeps
  its realm names.

Checked by scripted input: picking a lord, a quest and a career rung; tip steps by ENTER, right click and pause. Not checked by
real input: hovering the reserve tab (its list was rendered forced open), card drag, SHAPE, 1440p and 4K.

