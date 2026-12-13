# UI style rules

Every screen, panel, dialog and HUD element follows these. They are rules, not suggestions: a change that breaks one is not
finished. `docs/DESIGN.md` gives the look and the reasons; this file says what is allowed. Where they disagree, this file wins.
A screen that needs an exception gets it from the user, and the exception is written under its rule.

## 1. Show, don't explain

1. **The thing itself is the menu.** Troops are chosen by their figures, a company by its banner, a place by its painting,
   gear by its model. A list of words is used only when there is nothing to picture.
2. **No explanatory sentences on a panel.** Not how a system works, not what a button does, not flavour under a heading.
   Explanations go on a hover tooltip.
3. **On a panel, only:** names, numbers, costs, button words, and one line saying why something is blocked.
4. **A label is at most 3 words.** A blocked reason or a toast is at most one line of 6 words.
5. **Say a thing once.** No number, name or state appears twice on one screen.
6. **A number is never alone and never wordy:** icon or unit beside it (`coin 340`, `12/24`), no "you have" or "of your".

## 2. Layout

1. **One subject a screen,** and it is the largest thing on it: at least half the panel's area.
2. **At most three blocks** besides the subject (for example: choices, facts, action).
3. **One primary action,** `Gilded`, bottom right. Every other action is a plain `Button`. Close or leave is in one place only.
4. **4 px grid:** every position, size and gap is `ui.U(n)` with `n` a multiple of 4. Gaps are 8 inside a block, 16 between blocks.
5. **Edges line up.** Blocks that sit side by side share a top and a height; stacked blocks share a left and right edge.
6. **No dead space and no crowding:** no empty area larger than a quarter of the panel; content keeps 8 from any frame.
7. **No box inside a box inside a box.** At most one `Well` level inside a plate.
8. **Designed at 1280x720 units** and checked there. Nothing overflows, clips or ends in an ellipsis (`overflow.txt` is empty).

## 3. Text

1. **Three sizes on a panel:** scale 3 the title or the one big number, scale 2 names and buttons, scale 1 everything else.
   Scale 5 is for the title screen only.
2. **Capitals** for headings, labels and buttons. Sentence case only for story and speech.
3. **Plain short words,** British spelling. No slogans, no clipped three-beat lines, no "Are you ready?" voice.
4. **Text never sits on art without a backing** (a gradient shade or a plate).

## 4. Colour

1. Only tokens from `Style` and `Kit`. A new colour is a new token first.
2. **Gold means chosen, yours or the primary action.** It is never decoration.
3. Side colours mean allegiance. `Ok` / `Warn` / `Bad` mean state. Neither is used for anything else.
4. A state is never shown by colour alone: add an icon, a shape or a word.
5. At most one accent hue besides gold on a screen, plus the faction's own cloth and banner.

## 5. Components

1. **Use the toolkit** (`UiKit.cs`, `Ui.cs`). No hand-built buttons, tabs, bars, chips or tooltips on a screen. Missing widget:
   add it to the toolkit, show it in the UI lab (F3), then use it.
2. **One component a job:** `Gauge` for an amount of a maximum, `Pips` for steps, `Ring` for a part of a whole, `Chip` for a
   tag, `Tooltip` for explanation, `Banner` / `Shield` for who.
3. **Every clickable thing** has a hover look, a disabled look and a click sound. A disabled thing says why on hover.
4. **No generic cards:** no parchment box with a drop shadow, inset border and coloured rule. A plate is iron (`Plate`);
   in-world writing is drawn on the thing it belongs to.
5. **Tabs:** at most 5. More means the screen is two screens, or the choices belong in the picture.
6. **Lists:** at most 6 rows visible; a row is one line of name and one of numbers, with its picture.

## 6. Pictures

1. Figures, banners, icons and paintings are drawn **at whole pixel scales**, never stretched or blurred.
2. Figures stand on ground with a shadow. Nothing floats on a flat fill.
3. A figure or emblem is large enough to tell apart from its neighbours: a choosable troop is at least 96 units tall.
4. Icons come from `ui.Icon`; an icon means the same thing on every screen.

## 7. Before a UI change is done

1. Shots at 1280x720 (`docs/TOOLING.md`), looked at, including the empty, blocked and full states.
2. **The squint test:** shrunk to a quarter, the subject and the primary action are still obvious.
3. **The mute test:** with the small text covered, a new player can still tell what the screen is for.
4. Every rule above checked; `overflow.txt` empty.
