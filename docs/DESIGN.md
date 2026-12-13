# Ironfield design language: "Iron and Heraldry"

This document is the reference for how everything in Ironfield looks, reads and behaves, from a footman's sleeve to the
campaign map. The tokens it names live in code in `Style.cs`. When this document and the code disagree, fix one of them.

## 0. The player fantasy

> **You lead a free company in person. Every man you lose was someone you knew, and every honour on the banner is one
> you earned.**

This is the one main fantasy, and everything below serves it (the plan is `docs/archive/LEGACY.md`). The test for a feature: does it
make the player care more about *their* men, or let them see what they have built? Work that passes comes first.

## 1. Pillars

1. **Read the battle at a glance.** Side, troop type and state must be readable from the command camera at 60 m.
   Colour says *whose*, silhouette says *what*, and the HUD says *how they are doing*.
2. **Honest materials.** Cloth, quilting, mail, plate, leather and wood each have one look everywhere.
   A man's worth is visible: better troops wear more metal and brighter heraldry.
3. **Heraldry is identity.** A side is its colours and its charge (the emblem on shields, tabards and barding). The UI uses
   the same colours as the cloth.
4. **The world is solid; the soldiers are drawn.** The land, trees and rocks are low-poly 3D, flat-shaded and lit by one sun.
   People and horses are crisp pixel-art puppets. Never mix the two (no 2D trees, no 3D soldiers).
5. **The interface is a field kit.** Dark iron plates with a hairline edge, gold only for what matters to *you*,
   short uppercase words. The UI frames the battle; it never competes with it.

## 2. The world (3D)

- **Shape:** low-poly and faceted. Spheres are once-subdivided icosahedra with jittered radii, trunks are 6-sided prisms,
  pines are stacked 9-sided cones. There are no textures on props: colour comes from vertex colour and lighting only.
- **Light:** one warm sun (`World.SunDir`, high at about 53 degrees, ahead and to the right of your starting view) plus a cool sky and a
  warm ground bounce (hemispheric ambient). Unit sprites carry their own painted top-left shading (`Style.SpriteLight`). In game,
  the scene's sun and sky light set their overall brightness, so a man walking into a wood's shadow darkens.
- **Shadows:** everything casts real sun shadows (terrain, trees, soldiers and horses), softened with a 3x3 filter.
  Soft blob shadows stay under every unit as contact darkening.
- **Palette:** muted and natural. Meadow greens, drier yellow-greens on high ground, earth browns on slopes and the road,
  and stone greys. Saturated colour is reserved for heraldry (units, banners) so the armies pop against the land.
- **Atmosphere:** a gradient sky dome (pale horizon to deep zenith) with a sun disc, a soft glow and slow drifting clouds; fog that
  fades distance into the horizon colour, thinner on high ground and warmer toward the sun.
- **Life:** grass and leaves sway in one wind (waves across the field plus slow gusts); leaves glow when lit from behind.
  Rivers ripple and glint. Cloud shadows drift over the field. Rain darkens the ground and leaves standing water with a sheen;
  snow lies on what faces up.
- **The battle leaves marks** (`BattleScreen.Effects.cs`): blood and scuffs where men fall, dust where horse strikes home, and
  a trample map that wears the grass to earth where the fighting has been (the grass blades lie flat there too).
  Close up, the ground breaks into mottled grass, clover and dry stalks.
- **Grade:** a gentle final grade. Saturation stays just under neutral so heraldry outshouts the land, the contrast is slightly lifted,
  highlights are split-toned warm and shadows cool (the same rule as the sprite ramps), with a light vignette. The light is graded by
  hour and weather (`Sky.Grade`: gold at dusk, cool in rain, blue at night), and on High bright highlights glow. Values live in `Shading.cs`.
- **Readable ground:** the deployment ground is kept open. Woods frame the flanks and cue cavalry routes. The road is a
  strong line that orients you.

## 3. The soldiers (2D pixel puppets)

### Format
- **Density:** `Style.Px` = 0.03 m per pixel, so a man is about 58 px tall (2.5 times the first prototype's resolution).
  A part's metric size is fixed by the skeleton, so pixel sizes follow from it (a torso is 20x23 px, a sword 8x33).
- **Puppets:** about 15 parts per man on a 3D skeleton (`Puppet.cs`). Billboards (head, helmet, torso, tabard, boots) come in
  **front, side (facing right, mirrored for left) and back** views; limbs and weapons are axial strips; shields are world planes.
- **Proportions:** chunky and heroic. The head is about a quarter of the torso height and helmets are slightly oversized for
  readability. Weapons are true length (a pike is 2.7 m).

### Painting rules (`Painter.cs`)
- **Painted by code, not by hand:** every part is built from lit shapes (ellipse, tapered body, columns) so that all
  loadouts, tiers and sides come from one description. This keeps the style uniform as the troop list grows.
- **Light:** top-left, slightly from the front. Shading is **banded, not dithered**, in five tones per material:
  deep shadow, shadow, base, light, highlight.
- **Ramps are hue-shifted:** shadows lean cool (blue-violet), lights lean warm (cream). Never shade by darkening alone.
- **Outline:** a 1 px *selective* outline. Each edge pixel takes the darkest tone of the material it touches, darkened further,
  so a red tabard has a deep red edge and a steel helm a blue-grey one. No pure-black outlines.
- **Surface patterns** (applied in tone steps, so they always sit inside the ramp):

| Material | Pattern | Used for |
|---|---|---|
| Cloth | vertical fold lines every 6 px | tunics, hose, hoods, cloaks, caparisons |
| Quilt | diamond quilting every 4 px | gambesons (dyed in the side's colour) |
| Mail | 1 px checker | hauberks, chausses, aventails |
| Plate | contrast stretched one step (crisp highlights) | breastplates, helms, greaves, chanfrons |
| Wood | grain ticks | shafts, bows, round shields |
| Hair | diagonal strands | hair, manes, tails, plumes |
| Leather, brass, iron, skin | none | belts, saddles, fittings, faces |

### Sides and heraldry (`Style.Sides`)

| Palette | Cloth | Dark cloth | Trim | Charge | UI colour |
|---|---|---|---|---|---|
| 0 Azure (your company) | deep blue | navy | cream | chevron | bright blue |
| 1 Crimson (the enemy host) | crimson | oxblood | ochre | saltire | coral red |
| 2 Gold (you) | gold | umber | near-black | lozenge | gold |

- The **charge** is painted on kite and heater shields, tabards, caparisons and the horse's chest.
- **You are always gold**, so you can be found in any crowd.
- Future factions add a row: three cloth colours, a charge, and a UI colour that reads on the dark panels.

### Tiers you can see
Upgrading a company (in the campaign) must be **visible on the field**. Each step up the tree adds metal, then heraldry, then
full protection:

| Tier | Head | Body | Shield | Heraldry | Example |
|---|---|---|---|---|---|
| I (levy) | linen cap | dyed tunic | round wooden | painted quarters | Levies |
| II (regular) | kettle hat or hood | tunic or quilted gambeson | kite | charge on shield | Shieldmen, Spearrunners, Bowmen, Outriders |
| III (veteran) | nasal helm or kettle | mail | heater | tabard with charge | Men-at-Arms, Pikemen, Longbowmen, Lancers |
| IV (elite) | sallet, spangenhelm or great helm | mail, plate on the heaviest | heater, or none | tabard, often a cape; caparisoned destrier | Ironguard, Knights |
| V (champion) | sallet or great helm | plate (mail for some archers) | heater, or none | tabard, cape; plume on the heavy lines | Paladins, Banner Knights, Master Longbowmen |
| VI (household, the top) | great helm or sallet | plate | heater, or none | tabard, cape and plume | Iron Legionaries, Paladin Knights, Royal Yeomen |

Silhouettes also separate the lines: a **shield** means a line infantryman, a **long pole** a spearman (a longer one a pikeman),
a **bow** an archer, a **horse** cavalry, and a **plume** an officer, lancer or knight. Tier numerals (I-VI) appear on unit cards. Tiers V-VI use the same parts as tier IV and add
heraldry (tabard, then cape, then plume), so a high tier reads from across the field without new sprites. The Northmarch lines
keep fur, spangenhelms and round shields at every tier.

### Horses
- Coat parts are painted once in neutral grey and **tinted per horse** (bay, chestnut, black, grey, dun: `Style.Coats`),
  so a squadron never looks cloned.
- Gear is painted in the side's colours over the coat: a **saddle cloth** (coursers, warhorses) or a full **caparison**
  with crinet and a steel chanfron (destriers).

### Feedback on units
- Your blows land: the camera kicks and, on a hit, the moment holds for 45 ms (Settings: CAMERA SHAKE, HIT PAUSE).
- A banner whose bearer falls topples over and lies in the grass.
- Company flags (command view): overlapping flags step up, then shrink to a plain small flag; the chosen one is in front.
  A wavering company's flag shakes; a routed one droops grey. A chosen company's rings swell once; an order draws an arrow out
  to where it was sent and draws it in again over a second; a rider carrying an order flies a little flag.
- Hit: a brief red tint and a flinch (0.15 s). Routing: desaturated grey, arms up, weapon gone. Dead: a fall away from the blow, then the parts laid flat with blood and the weapon beside them.
- The player's own troops never fill the camera lens (friendly sprites within 6 m of the field camera are hidden).
- Magic and aura are rare and must read as awe (docs/archive/SPECTACLE.md): a great working gathers (sigil, column, dark sky) and lands
  in the battle's one slowed beat; each strong working has its own strike and aftermath (scars stay all battle); each aura
  tier shows clearly more than the last. Common spells keep a light touch so the great ones stand out. Off on Low quality
  and with CINEMATIC MOMENTS off.

## 4. Interface

The rules every screen must meet are in `docs/UI_STYLE.md`.

### Tokens (`Style.cs`)
- **Panel:** the "iron plate" (`Kit.PlateBody`, used by `Ui.Panel` and the battle HUD): a dark iron gradient, a black outer
  frame, an inner frame in the edge colour and a 1 px top light. Plates big enough to hold content also get a drop shadow,
  a hairline inset and four rivets. Modals are solid; HUD panels are slightly see-through. There is one plate; emphasis comes
  from the edge colour (gold for the main dialog of a screen), not from new shapes.
- **Kit colours (`Kit` in `UiKit.cs`):** `Iron`/`IronDark` (plates), `Rivet`, `Gilt`/`GiltDark` (gold trim, the chosen thing),
  `Parchment` (story text), `Night`/`Dusk`/`Ember` (painted scenes).
- **Colour roles:**
  - **Gold** (`Accent`) means *you*: your body, your selection, the highlighted choice, parries.
  - **Side colours** (`Friendly`, `Foe`) mean allegiance only.
  - **State colours:** `Ok` (steady, full), `Warn` (wavering, held fire), `Orange` (flanked), `Bad` (routing, wounds, defeat).
  - **Text and dim:** `Text` for content, `Dim` for labels and key hints.
- **Grid:** 4 px (`Style.Grid`) times the UI scale (1 at 720p, 2 at 1080p and up). Every margin and gap is a multiple.
- **Type:** one pixel face (`PixelFont`, sized centrally), mostly uppercase: caption x1 (12 px at 720p; labels, key
  hints), body x2, heading x3, title x5. Story prose (events, talk) is mixed case.
- **Interface scale:** a chosen scale is held to what the window can hold (`Settings.UiFor`); layouts assume 1280x720 units.

### Components
All widgets are extension methods on `Ui` in `UiKit.cs` (the UI lab, F3 on the title, shows every one).
- **The captain's book** (`MapScreen.Book.cs`): the management screens fill the screen under one tab strip (COMPANY,
  CAPTAIN, KIT, CAMP, QUESTS, LORDS, REALMS, MAP, CHRONICLE; each with its icon and key) with the purse and the one close
  button on its right; the sergeants (V) sit under COMPANY. A list that needs detail puts it in a pane on the right. Any screen is one click
  from any other; the rotate keys (Q/E) leaf through. Career, legend, orders and peerage are pages under CAPTAIN. A new
  management screen is a tab here, not a new modal.
- **Map HUD:** one bar across the top (day, war, renown, purse, men, food, speed); quest and next goal bottom left; a
  company strip bottom centre that grows into cards under the mouse; BOOK, find-me and ? over the minimap bottom right. The log
  shows three lines and fades after 8 s.
- **Case:** headings and buttons in capitals; sentences are drawn in sentence case (`Casing.cs`).
- **Ribbon title:** every dialog outside the book has its title on a cloth ribbon across its top edge, tinted by side when it belongs to one.
- **Buttons:** a bevelled iron button with a top light, a shade line and a drop shadow; its key hint sits on the right (dim).
  On hover or when active: a gold edge and a gold wash. `Gilded` is the larger gold-edged button for the main choices
  (leave, continue).
- **Tabs:** raised cards; the active one is lit and joins the gold line beneath.
- **Wells:** sunken boxes inside a dialog with a short coloured heading (`Well`), used to group a screen into parts.
- **Rows:** lists of things to buy, hire or promote are rows on a faint plate that lights under the mouse, with a portrait in
  a well tinted with the side's cloth, the name at body size, stats as icon + number, and the button on the right.
- **Readouts:** `Ring` (a value out of a whole: men of the limit, days of food, a skill), `Pips` (progress in steps: renown,
  places), `Gauge` (a bevelled bar), `TugBar` (two sides pulling: the battle balance), `Chart` (a line over time), and
  `Chip` (a small coloured tag with an icon: rank, stance, an event's effect).
- **Heraldry:** `Shield` and `Banner` draw a side's arms from `Style.Sides`; a realm, a town and an army always show theirs.
- **Unit card** (muster): index badge (gold when selected), tier numeral, order tag (HLD / CHG / ATK / FLW), a
  portrait from the troop's own sprites on its side's cloth, its name, men left, a strength gauge (side colour) and a morale
  gauge (state colour). A state chip sits above the card when it is not steady. In battle the command view's cards are small plates (key, arm, men, name, what it
  is doing, strength and morale) in rows along the bottom between the captain and the deck.
- **Battle HUD:** the balance as a tug bar between the two sides' shields (in deployment its word is a forecast, FAVOURED /
  EVEN / OUTMATCHED; once the fight is on it is WINNING / EVEN / LOSING; hover it for what it weighs); the feed as toasts with
  an icon per kind of news; the minimap in a plate with gilt corners; the player panel with gauges and a rally key; order keys
  with an icon each. **Two text sizes:** panels and labels draw at `Hud.Ui` (the window's scale less an eighth, so nine cards
  and the gauges fit at 720p); the writing that must be read mid-fight (the captain's health, who an order goes to) draws at
  `Hud.TextUi`, the size asked for in the settings (`Settings.HudTextUi`, at most a third over the panels). Low health is
  said in words (LOW HEALTH) and by a warning glyph in place of the heart, never by red alone. **Names and keys:** one name for
  a company on every card, ring and message (`Battle.CompanyLabel`: the troop's last word, numbered ARCHERS I, II... when
  several share it) and one key for it, fixed for the fight (`CompanyKeys`): a card's badge, the key press and F1 read the same
  list. A button is as wide as its word (`TW`), never cut to an ellipsis; orders that move a company say how far (BACK 20 M,
  ADVANCE 15 M).
- **Banners** (command view): a pole and a flag in the side colour with the company number (yours) or initial (theirs),
  and a morale strip beneath.
- **Order ring** (fight view): eight picture tiles clockwise from the top: Charge, Advance, Form on me, Spacing, Fall back,
  Fire/Hold, Hold, Follow me. The chosen tile grows and turns gold, its name shows in the middle.
- **Order deck** (command view): square picture buttons in three groups (fighting left, marching top right, the
  company's business under it); SHAPE fans the formations out above them. Gold = what the chosen companies are doing now; only what they can do is shown. Text lives on the hover card.
- **Two HUDs, never mixed:** the command view has the top plate, minimap, cards, captain's plate and deck; the fight view
  has bare vitals, the arm chips and the reticle. A widget belongs to one of them. Key hints in the fight view show for
  the first 20 s of a battle only, and not at all with CONTROL HINTS off (the opening strip, the camera keys and the F1 tag;
  alerts, prompts and what you have picked stay). A battle tip is a card under the balance bar and under your goals (laid out
  by their measured bottoms), one step at a time, only in the view it is about and never under an order ring; doing what a
  step asks moves it on. While a tip is up it owns ENTER and the START BATTLE button drops its ENTER badge (`EnterRoute`). The reserve is a tab at the end of the card
  dock in a fight (a tray over the captain in deployment). At night a pool of lamplight lies under places and your company on the map.
- **Crosshair:** four chevrons for the attack directions, each with a dark edge. Gold is your chosen direction; an incoming blow
  is a heavy red chevron with a second, pale one beyond it, so the two differ in shape as well as colour. The high-contrast mark
  (settings, SCREEN) draws every chevron brighter with a heavier edge and the ranged sight with a pale halo outside its dark one.
  In command view the order lines of the companies you have picked read first (a thin dark edge, a ring where they end) and the
  rest step back while you inspect.
- **Overlays** (menu, controls, result) dim the battle to 50% and centre one plate with a ribbon title. The result is an
  after-action report: the tally side against side, both sides' strength over the battle, and how it went.
- **Painted scenes:** the title (a dusk sky, the sun going down behind far peaks, a castle on its crag, a hamlet, and a company on
  the march along the near ridge under the colours of your last save; `TitleScreen.Scene.cs`) and the event dialog
  (a picture chosen by the event: a burning village, a court, a market town or the camp) are drawn from rectangles and discs.

### Screens
- **Title:** the dusk scene; down the left the name in bevelled gilt blocks over a sword, the menu as plain rows on a gilt spine
  (the chosen row takes a gold wash and an arrowhead; mouse, or W/S and Enter), and a card for the last save (captain, service,
  day, purse, men). With the scale on AUTO it draws at x2 from 1000 lines up, as the creator does.
- **Loading:** the title's picture carries on, the eye drifting along the march. The name stays; the sword under it is the
  measure of the work: the blade takes the light from the hilt out, the rest cold iron, sparks where the light ends. Under it
  the load's name and the stage now running; where the menu stood, a scroll unrolls with one word of counsel (a rule of the
  game, never a key). The work done, the light runs out to the point (a third of a second) and the map opens.
- **Party (P), the muster roll:** a card per company with its stacks to promote and its moves; open slots; the captain down
  the right. **Skills (K), the captain sheet:** the captain, a ring and a perk branch per skill, the record.
  **Realm (R):** a card per realm, the relations grid and the chronicle; the career ladder and your acts on a second tab.
- **Settlement:** the painted street; a building's business is a sheet down the right side, the building signs stacked
  beside it; the purse, errands and LEAVE beneath.
- **Battle results (campaign):** the after-action report: tally, spoils, each company's losses and XP, your career.

### Voice
- Orders and events are short and in the imperative or reporting voice: "HOLD POSITION!", "ENEMY HORSE ON THE FLANK!".
- Use numbers rather than adjectives where possible ("12/24", "+45% SPEED").
- A key hint always shows the *current* binding (from `controls.json`), never a hard-coded letter.

## 5. Motion

Motion has a job: it shows cause and effect, draws the eye to what changed, or makes a moment land. Nothing idles or wobbles
for its own sake on the HUD, and nothing bounces. All of it is in the view: the sim never knows (docs/archive/VISUALS.md section 3).

- **Curves:** `Ease` (Ease.cs). Windups ease in and hold at the top; strikes snap through and overshoot (`OutBack`); returns
  are `InOut`. Hit reactions are a `Kick` (fast out, slow back).
- **Men:** arms swing against the legs, the body bobs twice a stride and leans forward as it runs. Standing men breathe and
  shift their weight, each on his own phase (`Ease.Hash(Unit.Index)`), so a line never moves in step. The body leans into a
  swing and flinches away from a blow. The dead fall away from the killing blow (`Unit.DiedFrom`) in 0.45-0.75 s, stumbling
  back or crumpling at the knees, and lie along that line with their weapon beside them. Routers throw down weapon and shield.
  When the battle is won, the winners cheer.
- **Grips and stances** (`PuppetPoses.cs`, `Look.GripOf`): a man moves like the weapon in his hands. Two-handers swing wide with
  both hands on the grip; polearms thrust and chop; riders cut from the saddle; crossbows level at the shoulder and span at the
  feet; javelins are thrown overarm and slings whirl; casters raise the staff as a spell gathers. Legs bend at the knee: a shield
  wall crouches, the front two ranks of pikes set their points while the rear hold theirs up, front-rank shooters kneel, and a
  man turning on the spot steps round.
- **Idle life and falls:** a man with no foe within 25 m takes up an idle now and then (his weapon at rest, a look round, a roll of
  the shoulders); a standing horse tosses its head, paws or shifts back. A flinch leans away from where the blow came from
  (`Unit.HitFrom`). A man whose horse falls is pitched onto his hands. The dead fall by the blow (`Unit.DiedFall`): spun by a side
  cut, folded over a thrust, flung by a huge blow, slid from the saddle.
- **Horses:** a four-beat walk, a trot on diagonal pairs and a gallop that rocks front to back, the head nodding with the stride.
- **Camera:** transitions ease (smoothstep, 0.45 s). Facing changes ease too, so turning is a sweep. A battle opens with a 4.5 s
  sweep from over the far side down to your lines (any key skips it); when it is decided the field plays on at half speed for
  1.6 s while the camera rises, and then the result fades in.
- **Screens:** every new screen rises out of black (0.35 s); a campaign battle holds the black under a plate with its name,
  ground and weather. The title scene lives (the company marches, flags and grass move in the wind, clouds and geese drift, torches and windows
  flicker, a gleam crosses the name, a little parallax with the mouse); event
  pictures breathe (moon glow, clouds, fire flicker).
- **Interface:** panels fade in and rise a few pixels (120 ms in, 80 ms out); hover brightens over 80 ms; bars and counts slide
  to their new value. Text in the event feed holds for 4.5 s and fades over 1.5 s. Hit text holds for 1.2 s.
- **Check it:** the pose sheet shots (`pose-sheet`, `pose-sheet2`, `pose-horses`, `pose-grips`, `pose-shooters`, `pose-stances`,
  `pose-life`; `IRONFIELD_SHOTS_FROM=poses` or `=life`) freeze every pose in one still.

## 6. Campaign map (direction)

The campaign uses the same world language: low-poly 3D land under the same sun and fog, with armies shown as
**2D banner-bearer sprites** and company flags. A company's card on the campaign map is the same component as the battle
card, with an **upgrade** affordance that shows the next troops in the tree (portraits and tier numerals) and the XP and cost from
`troops.json`. Settlements are simple faceted 3D models in the world palette. Trees are drawn smaller than on the battlefield
(`World` `treeScale`) so towns stand out; chimneys smoke and marching parties raise dust. Day and night follow the clock (nights
kept readable). Labels cut by the screen edge slide in to stay whole.

## 7. Balance rules (battle)

These are the working numbers that keep a battle winnable and cavalry from being an auto-win. They live as named constants in
`Battle.cs` (`RoutAt`, `RallyAt`) and `BattleCombat.cs` (`MountedMeleeReach`) so the sim, the HUD and the tests cannot drift apart.

- **Routs are recoverable, not terminal.** A company breaks at 12 morale and rallies above 32, and a routing man gains morale
  once he is clear of the enemy (26 m). A man who has broken twice stays broken, so battles still resolve. The HUD's WAVERING
  warning uses `RallyAt`, so a company is never shown as steady while it is about to run.
- **A general heartens his whole army.** The captain who stands behind his line kept a permanent aura the player lost entirely
  in command view. A living general now gives every man +1.5 morale/s (+3 routing); being inside the aura adds more.
- **Reach is the counter to horses.** A troop's `reach` is its lance or pike. A rider's ordinary melee blow is capped at
  `MountedMeleeReach` (1.9 m), about a footman's, so a stalled charge is not free damage. Spears brace in any tight formation
  (`CanBrace`), not only on Hold, which the AI abandons the moment the lines meet.
- **The charge is a moment, not a state.** A couched lance is `10 + 4.2 x closing speed`, tramples `2.6 x closing`, horses
  lose more speed pushing through formed bodies, and the AI's cycle charge spends longer withdrawn. Arrows take the horse 55%
  of the time, where a footman's blade does 18%.
- **Fair rosters.** `Armies` builds the enemy host only 5% larger than yours at the same level, and `--balance` reports the
  win rate of even fights, so a systematic bias shows up as a number instead of a feeling.

## 8. Adding content

- **A troop:** add an entry to `Data/troops.json` (stats, tier, `upgradesTo`, look). The self-test checks the tree and that
  every look part has sprites.
- **A look part** (a new helmet, for example): add its name to the matching list in `Look`, paint its views in
  `SpriteSheet` from the shared materials (keep the metric size of the part it replaces), and add it to the tier table above.
- **A faction:** add a `Heraldry` row and a charge painter, and check that its UI colour reads on the slate panels.
- **A UI element:** build it from Panel, Bar, Text and Button, place it on the 4 px grid, and give it a colour role from
  section 4. Add no new colours without adding a token.
